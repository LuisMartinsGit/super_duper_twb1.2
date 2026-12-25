// PaintedFooting.cs
// The ground round one painted building: a decal on the terrain alone
// (TWBPaintedFooting.shader, docs/Design/Art_Direction.md § 6.8), and the light
// its lamps throw there. On the building itself all lamps shine by its shader;
// the lights here are for the terrain, and leave out everything else.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedFooting
    {
        /// <summary>A light in the building's own space: place, light (linear, as strong as one metre away), reach.</summary>
        public struct Lamp { public Vector3 Place, Light; public float Reach, Strength; }

        private const float Beyond = 3.6f, Deep = 16f;          // metres past the walls; up and down from its foot

        private static readonly int GroundMapId = Shader.PropertyToID("_GroundMap"), NextMapId = Shader.PropertyToID("_NextMap"), BetweenId = Shader.PropertyToID("_Between");
        private static readonly int BurntSizeId = Shader.PropertyToID("_BurntSize"), BurntId = Shader.PropertyToID("_Burnt"), FadeId = Shader.PropertyToID("_Fade"), ReachId = Shader.PropertyToID("_Reach");
        private static readonly int PlaceId = Shader.PropertyToID("_Place"), AxesId = Shader.PropertyToID("_Axes"), WallsId = Shader.PropertyToID("_Walls");

        private Transform _building;
        private readonly DecalProjector _decal;
        private readonly Material _material;
        private readonly Light[] _lights;
        private readonly float[] _weight;
        private readonly int[] _chosen;
        private readonly float _faintest;

        public PaintedFooting(Transform building, PaintedBuildingArtConfig cfg, Bounds body)
        {
            _building = building;
            if (cfg.footing != null)
            {
                GroundDecals.EnsureTerrainReceives();
                _material = new Material(cfg.footing);
                float reach = Mathf.Min(16f, Mathf.Max(Mathf.Max(-body.min.x, body.max.x), Mathf.Max(-body.min.z, body.max.z)) + Beyond);
                _material.SetFloat(ReachId, reach);
                _material.SetVector(WallsId, new Vector4(Mathf.Max(-body.min.x, body.max.x), Mathf.Max(-body.min.z, body.max.z), 0f, 0f));
                // The burnt patch is painted for the 10 m plot of a fortress, with a metre round it.
                _material.SetVector(BurntSizeId, new Vector4((body.extents.x - PaintedBuildingMesh.Room + 1f) / 6f, (body.extents.z - PaintedBuildingMesh.Room + 1f) / 6f, 0f, 0f));
                var go = new GameObject("Ground");
                go.transform.SetParent(building, false);
                go.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                _decal = go.AddComponent<DecalProjector>();
                _decal.pivot = Vector3.zero;
                _decal.size = new Vector3(reach * 2f, reach * 2f, Deep);
                _decal.renderingLayerMask = GroundDecals.TerrainDecalLayerBit;
                _decal.material = _material;
            }
            _faintest = cfg.faintest;
            _lights = new Light[Mathf.Clamp(cfg.lampsOnGround, 0, 8)];
            _weight = new float[_lights.Length];
            _chosen = new int[_lights.Length];
            for (int i = 0; i < _lights.Length; i++)
            {
                var go = new GameObject("Lamp " + (i + 1));
                go.transform.SetParent(building, false);
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.ForcePixel;
                l.enabled = false;
                var more = go.AddComponent<UniversalAdditionalLightData>();
                more.renderingLayers = GroundDecals.TerrainDecalLayerBit;
                l.renderingLayerMask = (int)GroundDecals.TerrainDecalLayerBit;
                _lights[i] = l;
            }
        }

        public Material Material => _material;

        /// <summary>After it was moved or turned.</summary>
        public void Stand()
        {
            if (_material == null) return;
            Vector3 at = _building.position, right = -_building.right, back = -_building.forward;
            _material.SetVector(PlaceId, new Vector4(at.x, at.z, 0f, 0f));
            _material.SetVector(AxesId, new Vector4(right.x, right.z, back.x, back.z));
        }

        public void Ground(Texture2D now, Texture2D next, float between, float burnt)
        {
            if (_material == null) return;
            _material.SetTexture(GroundMapId, now);
            _material.SetTexture(NextMapId, next);
            _material.SetFloat(BetweenId, between);
            _material.SetFloat(BurntId, burnt);
        }

        public void Fade(float there)
        {
            if (_material != null) _material.SetFloat(FadeId, there);
            if (_decal != null) _decal.enabled = there > 0.004f;
        }

        public void MoveTo(Transform building)
        {
            _building = building;
            if (_decal != null) _decal.transform.SetParent(building, false);
            foreach (var l in _lights) l.transform.SetParent(building, false);
        }

        /// <summary>The lamps that light the ground most shine on it. there: how much of them.</summary>
        public void Shine(List<Lamp> lamps, float there = 1f)
        {
            int n = 0;
            for (int i = 0; i < lamps.Count; i++)
            {
                var l = lamps[i];
                float h = Mathf.Max(l.Place.z, 0.4f), near = h * h / (l.Reach * l.Reach);
                if (near >= 1f) continue;
                float window = 1f - near * near;
                float w = (l.Light.x + l.Light.y + l.Light.z) * window * window / (h * h);
                if (w < _faintest) continue;
                int at = n;
                while (at > 0 && _weight[at - 1] < w) at--;
                if (at >= _lights.Length) continue;
                for (int k = Mathf.Min(n, _lights.Length - 1); k > at; k--) { _weight[k] = _weight[k - 1]; _chosen[k] = _chosen[k - 1]; }
                _weight[at] = w;
                _chosen[at] = i;
                if (n < _lights.Length) n++;
            }
            for (int k = 0; k < _lights.Length; k++)
            {
                var l = _lights[k];
                if (l.enabled != k < n) l.enabled = k < n;
                if (k >= n) continue;
                var lamp = lamps[_chosen[k]];
                float most = Mathf.Max(lamp.Light.x, Mathf.Max(lamp.Light.y, lamp.Light.z));
                l.transform.localPosition = PaintedBuildingMesh.FromOwn(lamp.Place);
                l.color = new Color(lamp.Light.x / most, lamp.Light.y / most, lamp.Light.z / most).gamma;
                l.intensity = most * there;
                l.range = lamp.Reach;
            }
        }

        public void Destroy()
        {
            if (_decal != null) Object.Destroy(_decal.gameObject);
            if (_material != null) Object.Destroy(_material);
            foreach (var l in _lights) if (l != null) Object.Destroy(l.gameObject);
        }
    }
}
