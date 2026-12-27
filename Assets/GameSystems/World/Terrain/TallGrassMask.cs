// TallGrassMask.cs
// Where tall grass and the crystal over cursed ground give way. Two masks over
// the map, both read by the grass shader (TWB/Savannah/Tall Grass):
//   cut    r: nothing stands here: the PassabilityGrid cells a building is on,
//          copied twice a second, and the ground of every resource node in
//          sight (the blades before it would hide it) and of every Farm's
//          field in sight.
//          g: the crystal layer lies low (TWB/Curse/Layer): round every node
//          in sight, or what is low on it would drown.
//   press  trodden down: round every unit on screen, letting go over a second
//          and a half, so an army leaves a wake; and, for good, a lane along
//          the territory borders. Border lines and selection rings are decals,
//          and standing blades tear a decal to specks.
// Roads, plazas and cursed ground need nothing here: the shader reads the
// masks the ground overlays already build.
//
// Purely visual: it reads the simulation and changes nothing in it. A unit the
// player cannot see presses no grass: a wake in the fog would give it away.
// Sits on the Terrain of a map with tall grass (TerrainSavannahPass adds it).

using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Rendering;
using TheWaningBorder.World.Regions;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.World.Terrain
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(930)]   // after the views have followed the fog
    public sealed class TallGrassMask : MonoBehaviour
    {
        // PassabilityBuildingSync stamps buildings at this cadence too.
        private const float CutInterval = 0.5f;
        private const float PressInterval = 1f / 30f;
        private const float RiseSeconds = 1.6f;
        private const float NodeClearance = 3f;        // metres from a resource node's middle: its own 4 x 4 m and a step round it
        private const float BareClearance = 1.6f;      // and from that of a curse node on bare ground, half as wide
        private const float LowSlope = 1.2f;           // metres from where the crystal lies low to where it has its height, half of them outside the clearance
        private const int PressTexelsPerMetre = 2;

        // Metres from the middle: flat up to the first, standing again from the second.
        private static readonly float2 Lane = new float2(0.9f, 1.8f);
        private static readonly float2 Foot = new float2(0.45f, 1.4f);

        private static readonly int CutId = Shader.PropertyToID("_TWBGrassCut");
        private static readonly int CutOnId = Shader.PropertyToID("_TWBGrassCutOn");
        private static readonly int PressId = Shader.PropertyToID("_TWBGrassPress");
        private static readonly int PressOnId = Shader.PropertyToID("_TWBGrassPressOn");
        private static readonly int MaskStId = Shader.PropertyToID("_TWBGrassCutST");

        private static readonly ComponentType[] UnitTypes =
        {
            ComponentType.ReadOnly<PresentationId>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<UnitTag>(),
        };
        private CachedEntityQuery _units;

        private Texture2D _cut, _press;
        private byte[] _cells;                         // two a cell: cut, low
        private byte[] _low;
        private bool[] _cleared;
        private int _nodesSeen = -1, _curseSeen = -1, _fieldsSeen = -1;
        private NativeArray<byte> _lanes;
        private NativeList<float2> _feet;
        private bool _lanesDrawn;
        private float _nextCut, _nextPress, _pressedAt, _settledAt, _riseCarry;

        private void OnEnable()
        {
            if (_cut != null) Shader.SetGlobalFloat(CutOnId, 1f);
            if (_press != null) Shader.SetGlobalFloat(PressOnId, 1f);
        }

        private void OnDisable()
        {
            Shader.SetGlobalFloat(CutOnId, 0f);
            Shader.SetGlobalFloat(PressOnId, 0f);
        }

        private void OnDestroy()
        {
            if (_cut != null) Destroy(_cut);
            if (_press != null) Destroy(_press);
            if (_lanes.IsCreated) _lanes.Dispose();
            if (_feet.IsCreated) _feet.Dispose();
        }

        private void LateUpdate()
        {
            var grid = PassabilityGrid.Instance;
            if (grid == null || !grid.IsMaskReady || !grid.Cells.IsCreated || grid.Width <= 0 || grid.Height <= 0) return;

            if (Time.unscaledTime >= _nextCut)
            {
                _nextCut = Time.unscaledTime + CutInterval;
                UpdateCut(grid);
            }
            if (Time.unscaledTime >= _nextPress)
            {
                _nextPress = Time.unscaledTime + PressInterval;
                UpdatePress(grid);
            }
        }

        // ── Buildings ───────────────────────────────────────────────────

        private void UpdateCut(PassabilityGrid grid)
        {
            int w = grid.Width, h = grid.Height;
            bool changed = _cut == null || _cut.width != w || _cut.height != h;
            if (changed)
            {
                if (_cut != null) Destroy(_cut);
                _cut = Mask("TallGrassCut", w, h, TextureFormat.RG16);
                _cells = new byte[w * h * 2];
                float sx = 1f / (w * grid.CellSize), sz = 1f / (h * grid.CellSize);
                Shader.SetGlobalVector(MaskStId, new Vector4(sx, sz, -grid.Origin.x * sx, -grid.Origin.z * sz));
                Shader.SetGlobalTexture(CutId, _cut);
                Shader.SetGlobalFloat(CutOnId, 1f);
            }

            if (changed || _nodesSeen != ResourceNodeVisual.ShownVersion || _curseSeen != CursedNodeVisual.ShownVersion || _fieldsSeen != FarmCropField.ShownGroundVersion)
                MarkCleared(grid, w, h);

            var cells = grid.Cells;
            for (int i = 0; i < _low.Length; i++)
            {
                byte v = cells[i] == PassabilityGrid.BuildingBlocked || _cleared[i] ? (byte)255 : (byte)0;
                if (_cells[2 * i] == v && _cells[2 * i + 1] == _low[i]) continue;
                _cells[2 * i] = v;
                _cells[2 * i + 1] = _low[i];
                changed = true;
            }
            if (!changed) return;
            _cut.SetPixelData(_cells, 0);
            _cut.Apply(false, false);
        }

        /// <summary>The cells round every node the player sees, and under every field. What the fog hides cuts nothing: the gap would give it away.</summary>
        private void MarkCleared(PassabilityGrid grid, int w, int h)
        {
            _nodesSeen = ResourceNodeVisual.ShownVersion;
            _curseSeen = CursedNodeVisual.ShownVersion;
            _fieldsSeen = FarmCropField.ShownGroundVersion;
            if (_cleared == null || _cleared.Length != w * h) { _cleared = new bool[w * h]; _low = new byte[w * h]; }
            else
            {
                System.Array.Clear(_cleared, 0, _cleared.Length);
                System.Array.Clear(_low, 0, _low.Length);
            }
            foreach (var node in ResourceNodeVisual.Shown) ClearRound(node.transform.position, NodeClearance, grid, w, h);
            // One that has taken a resource node stands where that does.
            foreach (var node in CursedNodeVisual.All)
                if (node.OnBareGround && node.gameObject.activeInHierarchy) ClearRound(node.FootAt, BareClearance, grid, w, h);
            foreach (var field in FarmCropField.ShownGround)
                foreach (var metre in field)
                {
                    // Every cell the square metre covers.
                    int2 lo = (int2)math.floor((metre - 0.49f - grid.Origin.xz) / grid.CellSize), hi = (int2)math.floor((metre + 0.49f - grid.Origin.xz) / grid.CellSize);
                    for (int z = math.max(lo.y, 0); z <= math.min(hi.y, h - 1); z++)
                        for (int x = math.max(lo.x, 0); x <= math.min(hi.x, w - 1); x++) _cleared[z * w + x] = true;
                }
        }

        private void ClearRound(Vector3 middle, float metres, PassabilityGrid grid, int w, int h)
        {
            Vector3 at = (middle - (Vector3)grid.Origin) / grid.CellSize;
            float reach = metres / grid.CellSize, slope = LowSlope / grid.CellSize, end = reach + slope * 0.5f;
            for (int z = Mathf.Max(Mathf.FloorToInt(at.z - end), 0); z <= Mathf.Min(Mathf.CeilToInt(at.z + end), h - 1); z++)
                for (int x = Mathf.Max(Mathf.FloorToInt(at.x - end), 0); x <= Mathf.Min(Mathf.CeilToInt(at.x + end), w - 1); x++)
                {
                    float dx = x + 0.5f - at.x, dz = z + 0.5f - at.z, away = Mathf.Sqrt(dx * dx + dz * dz);
                    int i = z * w + x;
                    if (away <= reach) _cleared[i] = true;
                    _low[i] = (byte)Mathf.Max(_low[i], 255f * Mathf.Clamp01((end - away) / slope));
                }
        }

        private static Texture2D Mask(string name, int w, int h, TextureFormat format = TextureFormat.R8) => new Texture2D(w, h, format, false, true)
        {
            name = name,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };

        // ── Units and borders ───────────────────────────────────────────

        private void UpdatePress(PassabilityGrid grid)
        {
            float metresX = grid.Width * grid.CellSize, metresZ = grid.Height * grid.CellSize;
            int w = Mathf.RoundToInt(metresX * PressTexelsPerMetre), h = Mathf.RoundToInt(metresZ * PressTexelsPerMetre);
            if (_press == null || _press.width != w || _press.height != h)
            {
                if (_press != null) Destroy(_press);
                if (_lanes.IsCreated) _lanes.Dispose();
                _press = Mask("TallGrassPress", w, h);
                _lanes = new NativeArray<byte>(w * h, Allocator.Persistent);
                _lanesDrawn = false;
                _press.SetPixelData(_lanes, 0);
                _press.Apply(false, false);
                Shader.SetGlobalTexture(PressId, _press);
                Shader.SetGlobalFloat(PressOnId, 1f);
            }
            if (!_feet.IsCreated) _feet = new NativeList<float2>(256, Allocator.Persistent);

            var origin = new float2(grid.Origin.x, grid.Origin.z);
            bool redraw = false;
            if (!_lanesDrawn && TerritoryBorderCurves.CurvesReady)
            {
                _lanesDrawn = redraw = true;
                DrawLanes(origin, w, h);
            }

            GatherFeet(origin);
            if (_feet.Length > 0) _settledAt = Time.time + RiseSeconds + PressInterval * 2f;
            else if (!redraw && Time.time > _settledAt) return;      // nobody on screen, and the last wake has closed

            // Match time: while the game is paused the grass holds still too.
            _riseCarry += 255f * Mathf.Clamp(Time.time - _pressedAt, 0f, 0.25f) / RiseSeconds;
            _pressedAt = Time.time;
            int rise = (int)_riseCarry;
            _riseCarry -= rise;

            new PressJob
            {
                Texels = _press.GetRawTextureData<byte>(),
                Lanes = _lanes,
                Feet = _feet.AsArray(),
                Width = w,
                Height = h,
                Shape = Foot * PressTexelsPerMetre,
                Rise = rise,
            }.Run();
            _press.Apply(false, false);
        }

        /// <summary>The units on screen the player can see, in texels of the press mask.</summary>
        private void GatherFeet(float2 origin)
        {
            _feet.Clear();
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            var views = EntityViewManager.Instance;
            if (world == null || !world.IsCreated || views == null) return;

            var em = world.EntityManager;
            var query = _units.Get(em, UnitTypes);
            query.CompleteDependency();
            var entityHandle = em.GetEntityTypeHandle();
            var transformHandle = em.GetComponentTypeHandle<LocalTransform>(true);

            using var chunks = query.ToArchetypeChunkArray(Allocator.Temp);
            for (int c = 0; c < chunks.Length; c++)
            {
                var entities = chunks[c].GetNativeArray(entityHandle);
                var transforms = chunks[c].GetNativeArray(ref transformHandle);
                for (int i = 0; i < entities.Length; i++)
                {
                    float3 at = transforms[i].Position;
                    if (!ProceduralRigCulling.Visible(at, 3f)) continue;
                    // The view's own state, as UnitIndicatorSystem: the fog has already decided.
                    if (!views.TryGetView(entities[i], out var view) || view == null || !view.activeInHierarchy) continue;
                    _feet.Add((at.xz - origin) * PressTexelsPerMetre);
                }
            }
        }

        /// <summary>A lane along every territory border, from the curves the border decals are painted from.</summary>
        private void DrawLanes(float2 origin, int w, int h)
        {
            var loops = new List<List<Vector2>>();
            float2 shape = Lane * PressTexelsPerMetre;
            for (int r = 0; r < RegionMap.Count; r++)
            {
                if (!TerritoryBorderCurves.TryGetLoops(r, loops)) continue;
                foreach (var loop in loops)
                {
                    // A loop does not repeat its first point; a chain that ends on the map's rim is open.
                    bool closed = loop.Count > 2 && Vector2.Distance(loop[0], loop[loop.Count - 1]) < 4f;
                    for (int i = closed ? 0 : 1; i < loop.Count; i++)
                    {
                        float2 a = ((float2)loop[i == 0 ? loop.Count - 1 : i - 1] - origin) * PressTexelsPerMetre;
                        float2 b = ((float2)loop[i] - origin) * PressTexelsPerMetre;
                        int2 lo = math.max((int2)math.floor(math.min(a, b) - shape.y), 0);
                        int2 hi = math.min((int2)math.ceil(math.max(a, b) + shape.y), new int2(w - 1, h - 1));
                        float2 ab = b - a;
                        float along = math.max(math.lengthsq(ab), 1e-6f);
                        for (int y = lo.y; y <= hi.y; y++)
                            for (int x = lo.x; x <= hi.x; x++)
                            {
                                float2 p = new float2(x + 0.5f, y + 0.5f) - a;
                                byte v = Pressed(math.distance(p, ab * math.saturate(math.dot(p, ab) / along)), shape);
                                if (v > _lanes[y * w + x]) _lanes[y * w + x] = v;
                            }
                    }
                }
            }
        }

        private static byte Pressed(float distance, float2 shape) => (byte)(255f * math.saturate((shape.y - distance) / (shape.y - shape.x)));

        [BurstCompile]
        private struct PressJob : IJob
        {
            public NativeArray<byte> Texels;
            [ReadOnly] public NativeArray<byte> Lanes;
            [ReadOnly] public NativeArray<float2> Feet;
            public int Width, Height, Rise;
            public float2 Shape;

            public void Execute()
            {
                for (int i = 0; i < Texels.Length; i++) Texels[i] = (byte)math.max(Texels[i] - Rise, (int)Lanes[i]);

                for (int f = 0; f < Feet.Length; f++)
                {
                    float2 foot = Feet[f];
                    int2 lo = math.max((int2)math.floor(foot - Shape.y), 0);
                    int2 hi = math.min((int2)math.ceil(foot + Shape.y), new int2(Width - 1, Height - 1));
                    for (int y = lo.y; y <= hi.y; y++)
                        for (int x = lo.x; x <= hi.x; x++)
                        {
                            byte v = Pressed(math.distance(new float2(x + 0.5f, y + 0.5f), foot), Shape);
                            if (v > Texels[y * Width + x]) Texels[y * Width + x] = v;
                        }
                }
            }
        }
    }
}
