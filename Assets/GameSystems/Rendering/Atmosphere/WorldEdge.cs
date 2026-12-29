// WorldEdge.cs
// Where a map ends (docs/Design/Sky_And_Weather.md § 2). Its ground breaks off in cliffs
// that go down into the sea of mist the sky draws (Shaders/Sky/TWBSky.hlsl), a river that
// leaves the map falls over them, and where the map ends in open sea the sea goes on.
//
// Built once, when the match's terrain is there, off the heights along its border. Seen
// only: no collider, and nothing in the simulation knows of it. Ground a player has not
// explored hides its edge as it hides itself (FogOfWarShader.shader).

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    public sealed class WorldEdge : MonoBehaviour
    {
        private const float Sea = 1.5f;             // TWB/Savannah/Water: _Kind above this is a sea
        private static readonly int OpenSeaId = Shader.PropertyToID("_TWBSeaBeyond");
        private static readonly int KindId = Shader.PropertyToID("_Kind"), RockId = Shader.PropertyToID("_Rock"), FaceId = Shader.PropertyToID("_Face"), ReliefId = Shader.PropertyToID("_Relief"), FallId = Shader.PropertyToID("_Fall");

        private WorldEdgeConfig _cfg;
        private DayNightCycle _day;
        private TerrainData _of;
        private Material _material;
        private Mesh _cliff, _sea;
        private GameObject _cliffs, _open;

        void Awake()
        {
            _cfg = ComponentConfig.Require<WorldEdgeConfig>();
            _day = GetComponent<DayNightCycle>();
            if (_cfg == null || _cfg.shader == null || _day == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) enabled = false;
        }

        void OnDestroy() => Clear();

        void LateUpdate()
        {
            var land = _day.Land;
            if (land.Data != null && land.Data != _of) Build(land);
            if (_material == null || _day.Climate == null) return;
            _material.SetColor(RockId, _day.Climate.cliff);
            _material.SetVector(ReliefId, new Vector4(_cfg.faceMetres, _cfg.relief, _day.Climate.snows ? 1f : 0f, 0f));
            _material.SetVector(FallId, new Vector4(_cfg.fallSpeed, 0f, 0f, 0f));
        }

        private void Clear()
        {
            CoreUtils.Destroy(_cliffs);
            CoreUtils.Destroy(_open);
            CoreUtils.Destroy(_cliff);
            CoreUtils.Destroy(_sea);
            CoreUtils.Destroy(_material);
            _of = null;
            Shader.SetGlobalFloat(OpenSeaId, 0f);
        }

        private void Build(in Land land)
        {
            Clear();
            _of = land.Data;
            _material = CoreUtils.CreateEngineMaterial(_cfg.shader);
            _material.SetTexture(FaceId, _cfg.face);
            var water = WaterPlane.Instance != null ? WaterPlane.Instance.GetComponent<MeshRenderer>() : null;
            var wears = water != null ? water.sharedMaterial : null;
            bool sea = wears != null && wears.HasProperty(KindId) && wears.GetFloat(KindId) > Sea;

            _cliff = Cliff(land, sea);
            _cliffs = Holder("World Edge", _cliff, _material);
            if (!sea) return;
            _sea = Open(land, _cfg.seaReach);
            _open = Holder("Open Sea", _sea, wears);
            Shader.SetGlobalFloat(OpenSeaId, 1f);       // the fog of war asks (FogOfWarShader.shader)
        }

        private GameObject Holder(string named, Mesh mesh, Material material)
        {
            var go = new GameObject(named);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.allowOcclusionWhenDynamic = false;
            return go;
        }

        /// <summary>
        /// A band along the border, from the ground's rim down past the mist, and before it, where water leaves the
        /// map, a second one the water falls down in. uv: metres along the border, metres under the rim; uv2.x: 1 = water.
        /// </summary>
        private Mesh Cliff(in Land land, bool sea)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector4>();
            var triangles = new List<int>();
            float foot = _day.MistSea - _cfg.under, along = 0f;
            var r = land.Rect;
            var corners = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            var data = land.Data;
            int n = data.heightmapResolution - 1;       // the ground's own points: any others leave cracks along the rim
            float ground = land.Ground, level = land.Water;
            float HeightAt(Vector2 p) => ground + data.GetInterpolatedHeight(Mathf.InverseLerp(r.xMin, r.xMax, p.x), Mathf.InverseLerp(r.yMin, r.yMax, p.y));

            for (int side = 0; side < 4; side++)
            {
                Vector2 a = corners[side], b = corners[(side + 1) % 4], way = (b - a).normalized;
                var outward = new Vector3(way.y, 0f, -way.x);
                float length = Vector2.Distance(a, b);
                for (int band = 0; band < 2; band++)
                {
                    bool falls = band == 1;
                    if (falls && (sea || !land.HasWater)) break;
                    int last = -1;
                    for (int i = 0; i <= n; i++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, i / (float)n);
                        float height = HeightAt(p), top = falls ? level : height;
                        bool here = !falls || height < level - 0.05f;
                        if (!here) { last = -1; continue; }
                        // The water goes over right at the rim, or a slit is open there, and leans out
                        // further than the rock does, or it falls into it.
                        float s = along + length * i / n, leans = _cfg.leansOut + (falls ? _cfg.fallBefore : 0f);
                        int first = vertices.Count;
                        vertices.Add(new Vector3(p.x, top, p.y));
                        vertices.Add(new Vector3(p.x, Mathf.Min(foot, top - 1f), p.y) + outward * leans);
                        normals.Add(outward);
                        normals.Add(outward);
                        uvs.Add(new Vector4(s, 0f, falls ? 1f : 0f, top));
                        uvs.Add(new Vector4(s, top - Mathf.Min(foot, top - 1f), falls ? 1f : 0f, top));
                        if (last >= 0)
                        {
                            triangles.Add(last); triangles.Add(first); triangles.Add(last + 1);
                            triangles.Add(first); triangles.Add(first + 1); triangles.Add(last + 1);
                        }
                        last = first;
                    }
                }
                along += length;
            }
            var mesh = new Mesh { name = "World Edge", indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>The sea past the map's edge: a frame round it, in the water's own height.</summary>
        private static Mesh Open(in Land land, float reach)
        {
            var r = land.Rect;
            float[] xs = { r.xMin - reach, r.xMin, r.xMax, r.xMax + reach }, zs = { r.yMin - reach, r.yMin, r.yMax, r.yMax + reach };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int z = 0; z < 4; z++) for (int x = 0; x < 4; x++) vertices.Add(new Vector3(xs[x], land.Water, zs[z]));
            for (int z = 0; z < 3; z++)
                for (int x = 0; x < 3; x++)
                {
                    if (x == 1 && z == 1) continue;
                    int i = z * 4 + x;
                    triangles.AddRange(new[] { i, i + 4, i + 1, i + 1, i + 4, i + 5 });
                }
            var mesh = new Mesh { name = "Open Sea", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
