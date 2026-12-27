// CurseBeaconVfx.cs
// Readability pass (2026-08-04, "the game is hard to read"):
//   * BEACONS — a shining vertical light column over every curse node
//     (SmallNode) and every well (BorderMainNode), so the objectives read
//     at a glance from any camera height.
//   * EMERGENCE PULSES — a pulsating ground ring at every place something
//     is about to rise: telegraphed corruptions (PendingCorruption) and
//     announced blood contaminations (BloodCurseSpawnSystem.Pending).
// Presentation-only: reads sim state, owns pooled primitive GameObjects,
// never writes to the ECS world. Mounted by GameBootstrap.

using System.Collections.Generic;
using TheWaningBorder.Core;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    public sealed class CurseBeaconVfx : MonoBehaviour
    {

        /// <summary>One cached query per constructed T — statics in a generic
        /// class are per-type, which is the lifetime a generic helper needs.
        /// See Core/CachedEntityQuery.cs.</summary>
        static class TaggedAt<T> where T : unmanaged, IComponentData
        {
            public static readonly ComponentType[] Types =
            {
                ComponentType.ReadOnly<T>(),
                ComponentType.ReadOnly<LocalTransform>(),
            };
            public static CachedEntityQuery Query;
        }


        #region Cached queries

        // CreateEntityQuery registers a NEW query with the world on every
        // call and this one was never disposed. See Core/CachedEntityQuery.cs.

        static readonly ComponentType[] QT_PendingCorruption =
        {
            ComponentType.ReadOnly<PendingCorruption>(),
        };
        static CachedEntityQuery QC_PendingCorruption;

        #endregion
        private const float PollInterval = 1f;
        private const float BeaconHeight = 26f;
        private const float BeaconRadiusNode = 0.5f;
        private const float BeaconRadiusWell = 1.1f;
        private const float PulseBaseRadius = 4f;

        private static readonly Color BeaconColor = new Color(0.75f, 0.4f, 1f, 0.55f);
        private static readonly Color PulseColor = new Color(0.8f, 0.35f, 1f, 0.6f);

        private float _nextPoll;
        private Material _mat;
        private Mesh _beam;
        private float _yaw;                            // of the camera, to which the beams are turned
        private readonly List<GameObject> _beacons = new();
        private readonly List<GameObject> _pulses = new();
        private int _beaconsUsed, _pulsesUsed;

        private Material Mat()
        {
            if (_mat != null) return _mat;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                      ?? Shader.Find("Particles/Standard Unlit")
                      ?? Shader.Find("Sprites/Default");
            _mat = new Material(shader) { name = "CurseBeaconMat" };
            _mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            _mat.SetInt("_ZWrite", 0);
            _mat.renderQueue = 3200;
            if (_mat.HasProperty("_Surface")) _mat.SetFloat("_Surface", 1);
            if (_mat.HasProperty("_BaseColor")) _mat.SetColor("_BaseColor", Color.white);
            _mat.EnableKeyword("_ALPHABLEND_ON");
            return _mat;
        }

        /// <summary>A beam of light: a strip, 2 high, that stands turned to the camera. Where it is half as bright as
        /// in its middle it is 1 across, as Unity's cylinder is, and it has no edge anywhere: it fades to its
        /// sides, comes out of nothing at its foot and goes into nothing at its top.</summary>
        private Mesh Beam()
        {
            if (_beam != null) return _beam;
            const int Across = 12;
            float[] height = { -1f, -0.86f, 0.3f, 1f }, light = { 0f, 1f, 1f, 0f };
            var at = new List<Vector3>();
            var colours = new List<Color>();
            var faces = new List<int>();
            for (int row = 0; row < height.Length; row++)
                for (int i = 0; i <= Across; i++)
                {
                    float x = i * 2f / Across - 1f;
                    at.Add(new Vector3(x, height[row], 0f));
                    colours.Add(new Color(1f, 1f, 1f, light[row] * (0.5f + 0.5f * Mathf.Cos(x * Mathf.PI))));
                    if (row == 0 || i == Across) continue;
                    int up = row * (Across + 1) + i, down = up - Across - 1;
                    faces.AddRange(new[] { down, up, up + 1, down, up + 1, down + 1 });
                }
            _beam = new Mesh { name = "Curse Beacon", hideFlags = HideFlags.DontSave };
            _beam.SetVertices(at);
            _beam.SetColors(colours);
            _beam.SetTriangles(faces, 0);
            _beam.RecalculateBounds();
            return _beam;
        }

        private void OnDestroy()
        {
            if (_beam != null) Destroy(_beam);
            if (_mat != null) Destroy(_mat);
        }

        private GameObject MakePrimitive(List<GameObject> pool, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            if (pool == _beacons) go.GetComponent<MeshFilter>().sharedMesh = Beam();
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Mat();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", color);
            mpb.SetColor("_Color", color);
            mr.SetPropertyBlock(mpb);
            go.transform.SetParent(transform, false);
            pool.Add(go);
            return go;
        }

        private GameObject Take(List<GameObject> pool, ref int used, Color color)
        {
            GameObject go = used < pool.Count ? pool[used] : MakePrimitive(pool, color);
            used++;
            if (!go.activeSelf) go.SetActive(true);
            return go;
        }

        private void Update()
        {
            // Pulse animation every frame (cheap — a few transforms).
            float pulse = 0.75f + 0.35f * Mathf.Sin(Time.time * 6f);
            for (int i = 0; i < _pulsesUsed && i < _pulses.Count; i++)
            {
                var t = _pulses[i].transform;
                var s = t.localScale;
                t.localScale = new Vector3(PulseBaseRadius * pulse, s.y, PulseBaseRadius * pulse);
            }

            var camera = PresentationState.GameplayCamera;
            if (camera != null && camera.transform.eulerAngles.y != _yaw)
            {
                _yaw = camera.transform.eulerAngles.y;
                for (int i = 0; i < _beaconsUsed && i < _beacons.Count; i++) _beacons[i].transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            }

            if (Time.time < _nextPoll) return;
            _nextPoll = Time.time + PollInterval;
            Rebuild();
        }

        private void Rebuild()
        {
            _beaconsUsed = 0;
            _pulsesUsed = 0;

            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) { Deactivate(); return; }
            var em = world.EntityManager;

            // ── Beacons: curse nodes + wells ──
            PlaceBeacons<SmallNodeTag>(em, BeaconRadiusNode);
            // One that fell out of sight still stands for the player as last seen, with its light.
            foreach (var ghost in LastSeenBuildings.Ghosts)
                if (ghost.View != null && ghost.View.TryGetComponent(out CursedNodeVisual seen) && !seen.Broken) PlaceBeacon(seen.TipAt, BeaconRadiusNode);
            PlaceBeacons<BorderMainNodeTag>(em, BeaconRadiusWell);

            // ── Emergence pulses: telegraphed corruptions ──
            var regQuery = QC_PendingCorruption.Get(em, QT_PendingCorruption);
            using (var regs = regQuery.ToEntityArray(Allocator.Temp))
            {
                for (int r = 0; r < regs.Length; r++)
                {
                    var buf = em.GetBuffer<PendingCorruption>(regs[r]);
                    for (int i = 0; i < buf.Length; i++)
                        PlacePulse(new Vector3(buf[i].Pos.x, buf[i].Pos.y + 0.3f, buf[i].Pos.z));
                }
            }

            // ── Emergence pulses: announced blood contaminations ──
            var pendingBlood = TheWaningBorder.Border.BloodCurseSpawnSystem.Pending;
            for (int i = 0; i < pendingBlood.Count; i++)
            {
                var p = pendingBlood[i].Pos;
                PlacePulse(new Vector3(p.x, p.y + 0.3f, p.z));
            }

            Deactivate();
        }

        private void PlaceBeacons<T>(EntityManager em, float radius) where T : unmanaged, IComponentData
        {
            var q = TaggedAt<T>.Query.Get(em, TaggedAt<T>.Types);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < xfs.Length; i++)
            {
                // A curse node stands where its resource node did, a cell beside its own
                // place, and shines from its heart until that breaks. In the fog there is
                // no heart to be seen, and the light stands on the ground.
                Vector3 from = xfs[i].Position;
                if (CursedNodeVisual.TryGet(ents[i], out var node))
                {
                    if (node.Broken) continue;
                    from = node.gameObject.activeInHierarchy ? node.TipAt : node.FootAt;
                }
                PlaceBeacon(from, radius);
            }
        }

        private void PlaceBeacon(Vector3 from, float radius)
        {
            var go = Take(_beacons, ref _beaconsUsed, BeaconColor);
            go.transform.SetPositionAndRotation(from + Vector3.up * (BeaconHeight * 0.5f), Quaternion.Euler(0f, _yaw, 0f));
            go.transform.localScale = new Vector3(radius, BeaconHeight * 0.5f, radius);
        }

        private void PlacePulse(Vector3 pos)
        {
            var go = Take(_pulses, ref _pulsesUsed, PulseColor);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(PulseBaseRadius, 0.12f, PulseBaseRadius);
        }

        private void Deactivate()
        {
            for (int i = _beaconsUsed; i < _beacons.Count; i++)
                if (_beacons[i].activeSelf) _beacons[i].SetActive(false);
            for (int i = _pulsesUsed; i < _pulses.Count; i++)
                if (_pulses[i].activeSelf) _pulses[i].SetActive(false);
        }
    }
}
