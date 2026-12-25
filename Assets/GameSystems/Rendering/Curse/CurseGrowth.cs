// CurseGrowth.cs
// The crystal that stands on cursed ground (docs/Design/Art_Direction.md § 6.6):
//   blades      where grass stood, tall cut clusters; in drifts, as grass grows
//   shards      scattered over bare ground and frozen water
//   teeth       along the edge, thrust out over the clean ground
//   spires      big clusters where nobody can walk
//   overgrowth  each rock and shrub of the map's kit has its own crystal,
//               which breaks out of it as the curse climbs
//
// Nothing here moves with the curse. A 48 m square of the map is planted once,
// the first time the curse comes near it, and is then only drawn or not; the
// shader (TWB/Curse/Crystal) sizes every piece by the curse's field, so crystal
// comes up behind the front and is gone where the curse is lifted, on roads,
// under buildings and round units' feet. The teeth alone are listed anew with
// each field (CurseField.Teeth), on spots that never change.
//
// Drawn instanced (CurseDraws), without GameObjects. Presentation only.

using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    [DefaultExecutionOrder(2002)]   // after CurseField, which mounts it
    public sealed class CurseGrowth : MonoBehaviour
    {
        // What the shader sizes a piece by; TWBCurseCrystal.shader, _CurseKind.
        private enum Kind { Ground = 0, Edge = 1, Wall = 2, Overgrowth = 3 }

        private struct Prop { public Mesh Growth; public Matrix4x4 At; }

        private const int PlantPerFrame = 2;
        private static readonly int KindId = Shader.PropertyToID("_CurseKind");

        private CurseGrowthConfig _cfg;
        private CurseGrowthConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<CurseGrowthConfig>());

        private List<CurseDraws.Pieces>[] _planted;    // by the field's squares; null where nothing was planted yet
        private bool[] _cursed;
        private int[] _order;
        private readonly CurseDraws _standing = new CurseDraws(), _teeth = new CurseDraws();
        private List<Prop>[] _props;
        private int _version = -1;
        private bool _pending;
        private readonly MaterialPropertyBlock[] _kinds = new MaterialPropertyBlock[4];
        private readonly Dictionary<Mesh, List<Matrix4x4>> _sorted = new Dictionary<Mesh, List<Matrix4x4>>();

        private void Awake()
        {
            for (int i = 0; i < _kinds.Length; i++)
            {
                _kinds[i] = new MaterialPropertyBlock();
                _kinds[i].SetFloat(KindId, i);
            }
        }

        private void LateUpdate()
        {
            var field = CurseField.Instance;
            if (field == null || !field.Live || Cfg == null || _cfg.material == null) return;
            if (!field.Busy && (field.Version != _version || _pending)) Follow(field);
            Draw(_standing.All);
            Draw(_teeth.All);
        }

        private void Draw(List<CurseDraws.Pieces> all)
        {
            for (int i = 0; i < all.Count; i++)
            {
                bool big = all[i].Kind >= (int)Kind.Wall;
                var how = new RenderParams(_cfg.material)
                {
                    worldBounds = all[i].Bounds,
                    matProps = _kinds[all[i].Kind],
                    receiveShadows = true,
                    shadowCastingMode = big && _cfg.bigCastShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                };
                Graphics.RenderMeshInstanced(how, all[i].Mesh, 0, all[i].At);
            }
        }

        // ─── Following the field ──────────────────────────────────────────

        private void Follow(CurseField field)
        {
            int count = field.ChunksX * field.ChunksZ;
            if (_planted == null || _planted.Length != count)
            {
                _planted = new List<CurseDraws.Pieces>[count];
                _cursed = new bool[count];
                _order = CurseDraws.Order(field.ChunksX, field.ChunksZ);
                _standing.Begin();
                FindProps(field);
                // Units and buildings press crystal down as they press grass; a map
                // without tall grass has no one keeping that mask yet.
                var terrain = TerrainUtility.GetActiveTerrain();
                if (terrain != null && FindFirstObjectByType<TallGrassMask>() == null) terrain.gameObject.AddComponent<TallGrassMask>();
            }

            int planted = 0;
            bool changed = false;
            _pending = false;
            for (int i = 0; i < count; i++)
            {
                bool cursed = field.ChunkCursed(i);
                changed |= cursed != _cursed[i];
                _cursed[i] = cursed;
                if (!cursed || _planted[i] != null) continue;
                if (planted++ < PlantPerFrame) { _planted[i] = Plant(field, i); changed = true; }
                else _pending = true;
            }
            if (changed)
            {
                _standing.Begin();
                foreach (int i in _order)
                    if (_cursed[i] && _planted[i] != null)
                        foreach (var pieces in _planted[i]) _standing.Add(pieces);
                _standing.End();
            }
            if (field.Version == _version) return;
            _version = field.Version;
            SetTeeth(field);
        }

        private static float Rnd(ref Unity.Mathematics.Random r, Vector2 range) => Mathf.Lerp(range.x, range.y, r.NextFloat());

        private void Add(Mesh mesh, Matrix4x4 at)
        {
            if (mesh == null) return;
            if (!_sorted.TryGetValue(mesh, out var list)) _sorted[mesh] = list = new List<Matrix4x4>();
            list.Add(at);
        }

        /// <summary>Hand over what Add gathered, mesh by mesh.</summary>
        private void Flush(List<CurseDraws.Pieces> into, Kind kind)
        {
            foreach (var pair in _sorted)
            {
                if (pair.Value.Count == 0) continue;
                into.Add(new CurseDraws.Pieces(pair.Key, (int)kind, pair.Value.ToArray()));
                pair.Value.Clear();
            }
        }

        // ─── Planting a square ────────────────────────────────────────────

        private List<CurseDraws.Pieces> Plant(CurseField field, int index)
        {
            var planted = new List<CurseDraws.Pieces>();
            var terrain = TerrainUtility.GetActiveTerrain();
            var data = terrain != null ? terrain.terrainData : null;
            float x0 = field.Origin.x + index % field.ChunksX * CurseField.ChunkSize;
            float z0 = field.Origin.y + index / field.ChunksX * CurseField.ChunkSize;
            var grass = data != null ? new GrassMap(terrain, data, x0, z0) : null;
            float water = WaterPlane.Instance != null ? WaterPlane.Instance.waterLevel : float.NegativeInfinity;
            var rnd = new Unity.Mathematics.Random(math.hash(new int2(index, 0x5EED)) | 1u);

            // Blades stand where the grass stood.
            for (float z = 0f; z < CurseField.ChunkSize; z += _cfg.bladeSpacing)
                for (float x = 0f; x < CurseField.ChunkSize; x += _cfg.bladeSpacing)
                {
                    float px = x0 + x + rnd.NextFloat() * _cfg.bladeSpacing, pz = z0 + z + rnd.NextFloat() * _cfg.bladeSpacing;
                    float roll = rnd.NextFloat(), yaw = rnd.NextFloat() * 360f, r = rnd.NextFloat();
                    int pick = rnd.NextInt(1 << 20);
                    if (_cfg.blades.Length == 0 || grass == null) continue;
                    float drift = Drift(px, pz);
                    if (roll > _cfg.bladeShare * grass.At(px, pz) * Mathf.Lerp(0.45f, 1.2f, drift) || !field.Walkable(px, pz)) continue;
                    float w = Mathf.Lerp(_cfg.bladeWidth.x, _cfg.bladeWidth.y, drift), h = Mathf.Lerp(_cfg.bladeHeight.x, _cfg.bladeHeight.y, drift) * Mathf.Lerp(0.8f, 1.25f, r);
                    Add(_cfg.blades[pick % _cfg.blades.Length], Stand(px, pz, yaw, new Vector3(w, h, w), water));
                }
            // Shards break the bare ground, and the frozen water.
            for (float z = 0f; z < CurseField.ChunkSize; z += _cfg.shardSpacing)
                for (float x = 0f; x < CurseField.ChunkSize; x += _cfg.shardSpacing)
                {
                    float px = x0 + x + rnd.NextFloat() * _cfg.shardSpacing, pz = z0 + z + rnd.NextFloat() * _cfg.shardSpacing;
                    float roll = rnd.NextFloat(), yaw = rnd.NextFloat() * 360f, s = Rnd(ref rnd, _cfg.shardSize);
                    int pick = rnd.NextInt(1 << 20);
                    if (_cfg.shards.Length == 0 || roll > _cfg.shardShare || !field.Walkable(px, pz) || InMist(px, pz, water)) continue;
                    Add(_cfg.shards[pick % _cfg.shards.Length], Stand(px, pz, yaw, Vector3.one * s, water));
                }
            Flush(planted, Kind.Ground);

            // Big ones only where nobody can walk.
            for (float z = 0f; z < CurseField.ChunkSize; z += _cfg.spireSpacing)
                for (float x = 0f; x < CurseField.ChunkSize; x += _cfg.spireSpacing)
                {
                    float px = x0 + x + rnd.NextFloat() * _cfg.spireSpacing, pz = z0 + z + rnd.NextFloat() * _cfg.spireSpacing;
                    float roll = rnd.NextFloat(), yaw = rnd.NextFloat() * 360f, r = rnd.NextFloat();
                    int pick = rnd.NextInt(1 << 20);
                    if (_cfg.spires.Length == 0 || roll > _cfg.spireShare || field.Walkable(px, pz) || InMist(px, pz, water)) continue;
                    Add(_cfg.spires[pick % _cfg.spires.Length], Stand(px, pz, yaw, Vector3.one * Mathf.Lerp(_cfg.spireSize.x, _cfg.spireSize.y, r * r), water));
                }
            Flush(planted, Kind.Wall);

            if (_props[index] != null)
                foreach (var prop in _props[index]) Add(prop.Growth, prop.At);
            Flush(planted, Kind.Overgrowth);
            return planted;
        }

        /// <summary>0 where the blades stand low and thin, 1 where they stand tall and close.</summary>
        private float Drift(float x, float z)
        {
            float s = 1f / _cfg.bladeDrift;
            float n = Mathf.PerlinNoise(x * s + 31.7f, z * s + 11.3f) * 0.65f + Mathf.PerlinNoise(x * s * 2.4f + 7.1f, z * s * 2.4f + 3.9f) * 0.35f;
            return Mathf.Clamp01((n - 0.25f) * 2f);
        }

        /// <summary>Ground lost in a sea of mist (MistSea): crystal closes over water, but nothing lies on mist.</summary>
        private static bool InMist(float x, float z, float surface) => MistSea.Here && TerrainUtility.GetHeight(x, z) < surface;

        private Matrix4x4 Stand(float x, float z, float yaw, Vector3 scale, float water)
        {
            // Under water the root sits just below the surface, where the crystal sheet is.
            float y = Mathf.Max(TerrainUtility.GetHeight(x, z), water - 0.35f) - _cfg.sink;
            return Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f), scale);
        }

        private void SetTeeth(CurseField field)
        {
            _teeth.Begin();
            if (_cfg.teeth.Length == 0) return;
            float water = WaterPlane.Instance != null ? WaterPlane.Instance.waterLevel : float.NegativeInfinity;
            var teeth = field.Teeth;
            for (int i = 0; i < teeth.Length; i++)
            {
                var t = teeth[i];
                if (InMist(t.At.x, t.At.y, water)) continue;
                Add(_cfg.teeth[t.Pick % _cfg.teeth.Length], Stand(t.At.x, t.At.y, 0f, Vector3.one * (t.Size * _cfg.toothSize), water));
            }
            var along = new List<CurseDraws.Pieces>();
            Flush(along, Kind.Edge);
            foreach (var pieces in along) _teeth.Add(pieces);
            _teeth.End();
        }

        // ─── What the map brings ──────────────────────────────────────────

        private void FindProps(CurseField field)
        {
            _props = new List<Prop>[_planted.Length];
            var grows = new Dictionary<Mesh, Mesh>();
            foreach (var o in _cfg.overgrowth) if (o.of != null && o.growth != null) grows[o.of] = o.growth;
            if (grows.Count == 0) return;
            foreach (var filter in FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (filter.sharedMesh == null || !grows.TryGetValue(filter.sharedMesh, out var growth)) continue;
                int c = field.ChunkAt(filter.transform.position.x, filter.transform.position.z);
                if (c >= 0) (_props[c] ??= new List<Prop>()).Add(new Prop { Growth = growth, At = filter.transform.localToWorldMatrix });
            }
        }

        /// <summary>Whether grass grew round a point (0 bare, 1 full), for one square of the map.</summary>
        private sealed class GrassMap
        {
            private readonly bool[] _grows;
            private readonly int _x, _y, _w, _h;
            private readonly float _perX, _perZ, _atX, _atZ;

            public GrassMap(UnityEngine.Terrain terrain, TerrainData data, float x0, float z0)
            {
                int res = data.detailResolution, layers = data.detailPrototypes.Length;
                if (res <= 0 || layers == 0) return;
                _perX = res / data.size.x;
                _perZ = res / data.size.z;
                _atX = terrain.transform.position.x;
                _atZ = terrain.transform.position.z;
                _x = Mathf.Clamp(Mathf.FloorToInt((x0 - _atX) * _perX), 0, res - 1);
                _y = Mathf.Clamp(Mathf.FloorToInt((z0 - _atZ) * _perZ), 0, res - 1);
                _w = Mathf.Clamp(Mathf.CeilToInt((x0 + CurseField.ChunkSize - _atX) * _perX), _x + 1, res) - _x;
                _h = Mathf.Clamp(Mathf.CeilToInt((z0 + CurseField.ChunkSize - _atZ) * _perZ), _y + 1, res) - _y;
                _grows = new bool[_w * _h];
                for (int l = 0; l < layers; l++)
                {
                    var cells = data.GetDetailLayer(_x, _y, _w, _h, l);
                    for (int y = 0; y < _h; y++)
                        for (int x = 0; x < _w; x++)
                            if (cells[y, x] > 0) _grows[y * _w + x] = true;
                }
            }

            public float At(float x, float z)
            {
                if (_grows == null) return 0f;
                int cx = Mathf.FloorToInt((x - _atX) * _perX) - _x, cy = Mathf.FloorToInt((z - _atZ) * _perZ) - _y, n = 0, grown = 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int gx = cx + dx, gy = cy + dy;
                        if (gx < 0 || gy < 0 || gx >= _w || gy >= _h) continue;
                        n++;
                        if (_grows[gy * _w + gx]) grown++;
                    }
                // Tall grass is sown in clumps: with one cell in three taken the ground is full.
                return n > 0 ? Mathf.Clamp01(3f * grown / n) : 0f;
            }
        }
    }
}
