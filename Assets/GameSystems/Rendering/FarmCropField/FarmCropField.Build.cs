// FarmCropField.Build.cs
// Setting a field out, when what blocks its ring has changed: which plants may
// stand (FarmFieldLayout asks for hundreds, the yield's own blocked test
// answers), the mesh its soil lies on, and what its land wears.

using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Entities;
using TheWaningBorder.World.Roads;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    public partial class FarmCropField
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct CropInstance
        {
            public float4 PlaceTurn;   // its foot on the terrain, how far it is turned (rad)
            public float4 Nature;      // size, a number of its own 0..1, how much of the wind takes it, how flat it lies under feet
        }

        /// <summary>A building that may reach some ring: what the change check hashes.</summary>
        private struct Obstacle
        {
            public Entity Entity;
            public float2 Centre;
            public float Reach;        // how far from its centre it can block
        }

        private const string Folder = "FarmFields/";
        private const int BuildsAtOnce = 2;            // so many fields are set out in one frame, at most
        private const float Overlap = 0.45f;           // the soil reaches so far past the split between two Farms, metres: no seam
        private const float TallestPlant = 2.2f;       // metres

        private readonly List<Obstacle> _obstacles = new List<Obstacle>();
        // The yield's own blocked test (FarmRing.Field), so crop and pay never disagree.
        private readonly FarmRing.Field _ring = new FarmRing.Field();
        private readonly List<FarmFieldLayout.Plant> _plants = new List<FarmFieldLayout.Plant>();
        private readonly List<CropInstance> _scratch = new List<CropInstance>();
        private float _pavingHalf;                     // half of the paving a Farm stands on, metres (Roads.md § 4b)
        // Of the field being built: a grid of so many points a side, so far apart; 1 = something is in the way.
        private byte[] _hard = new byte[0];
        private int _side;
        private float _step;

        private static readonly ComponentType[] QT_Buildings =
        {
            ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<BuildingSize>(),
        };
        private CachedEntityQuery QC_Buildings;

        /// <summary>Set out again every field that something was built into, or out of. False: some are left for the next frame.</summary>
        private bool RefreshFields(EntityManager em, FarmCropFieldConfig cfg)
        {
            // Every footprint once, then per Farm only the ones that reach its ring.
            _obstacles.Clear();
            var q = QC_Buildings.Get(em, QT_Buildings);
            float outer = FarmRing.OuterRadius;
            using (var ents = q.ToEntityArray(Allocator.Temp))
            using (var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp))
            using (var sizes = q.ToComponentDataArray<BuildingSize>(Allocator.Temp))
                for (int i = 0; i < ents.Length; i++)
                {
                    float half = math.length(new float2(sizes[i].Width, sizes[i].Height)) * 0.5f;
                    _obstacles.Add(new Obstacle
                    {
                        Entity = ents[i],
                        Centre = xfs[i].Position.xz,
                        // A Farm blocks with its whole ring; walls are long, be generous.
                        Reach = math.max(em.HasComponent<FarmTag>(ents[i]) ? outer : 0f, half) + 2f,
                    });
                }

            var roads = ComponentConfig.Find<RoadNetworkConfig>();
            _pavingHalf = FarmRing.FootprintHalfMeters + (roads != null ? roads.alanthorPadMarginCells * BuildGrid.CellSize : 0f);
            var grid = PassabilityGrid.Instance;
            int gridGen = grid != null ? grid.MaskGeneration : 0, builds = 0;

            foreach (var kv in _fields)
            {
                var f = kv.Value;
                if (!f.Finished) continue;
                float2 c = f.Position.xz;

                // Signature of everything that can reach this ring: a building
                // placed, finished into the ring or destroyed changes it.
                uint sig = 2166136261u ^ (uint)gridGen;
                for (int i = 0; i < _obstacles.Count; i++)
                {
                    var o = _obstacles[i];
                    if (o.Entity == kv.Key) continue;
                    float reach = outer + o.Reach;
                    if (math.distancesq(o.Centre, c) > reach * reach) continue;
                    sig = (sig ^ (uint)o.Entity.Index) * 16777619u;
                    sig = (sig ^ (uint)o.Entity.Version) * 16777619u;
                    sig = (sig ^ math.hash(math.round(o.Centre * 4f))) * 16777619u;
                }
                sig = (sig ^ math.hash(math.round(c * 4f))) * 16777619u;
                sig = (sig ^ math.hash(math.round(f.Rotation.value * 64f))) * 16777619u;
                sig = (sig ^ (uint)TerrainUtility.TerrainVersion) * 16777619u;
                if (f.Built && sig == f.Signature) continue;
                if (builds == BuildsAtOnce) return false;

                builds++;
                f.Signature = sig;
                f.Built = true;
                Dress(f);
                if (f.Set == null) continue;
                _ring.Gather(em, c, kv.Key, FarmRing.Ghost.None);
                BuildSoil(f, cfg);
                Plant(f, cfg);
                f.Shown = false;                       // its ground may be another now: tell of it again
            }
            return true;
        }

        // ── The plants ────────────────────────────────────────────────────

        private void Plant(Field f, FarmCropFieldConfig cfg)
        {
            var tall = f.Set.tall;
            var low = f.Set.low;
            float outer = FarmRing.OuterRadius;
            float2 c = f.Position.xz;
            FarmFieldLayout.Axes(f.Rotation, out var right, out var back);
            _plants.Clear();
            FarmFieldLayout.Compute(c, right, back, outer - cfg.rimInset + cfg.rimRagged, new FarmFieldLayout.Settings
            {
                SluiceNear = cfg.sluiceNear,
                SluiceFar = cfg.sluiceFar,
                FirstRow = cfg.firstRow,
                RowGap = cfg.rowGap,
                RowSpacing = cfg.rowSpacing,
                Spacing = new float2(tall.spacing, low.spacing),
                AlongRow = new bool2(tall.alongRow, low.alongRow),
                Versions = new int2(tall.near.Length, low.near.Length),
                Size = new float2(cfg.sizeMin, cfg.sizeMax),
            }, _plants);

            bool Stands(float2 p)
            {
                // Inside the ragged rim, off the paving, on this Farm's side of a split, clear of what is in the way.
                float2 q = p - c;
                float rim = outer - cfg.rimInset + noise.cnoise(p * 0.9f) * cfg.rimRagged;
                if (math.lengthsq(q) > rim * rim || !FarmRing.InRing(c, p)) return false;
                if (math.max(math.abs(math.dot(q, right)), math.abs(math.dot(q, back))) < _pavingHalf - 0.25f) return false;
                if (_ring.NearerOtherFarm(p)) return false;
                float g = cfg.obstacleGap;
                return !Hard(q) && !Hard(q + new float2(g, 0f)) && !Hard(q - new float2(g, 0f)) && !Hard(q + new float2(0f, g)) && !Hard(q - new float2(0f, g));
            }

            // One buffer, mesh by mesh.
            _scratch.Clear();
            f.Batches.Clear();
            for (int crop = 0; crop < 2; crop++)
            {
                var kind = f.Set.CropOf(crop);
                for (int version = 0; version < kind.near.Length; version++)
                {
                    int first = _scratch.Count;
                    foreach (var p in _plants)
                        if (p.Crop == crop && p.Version == version && Stands(p.At))
                            _scratch.Add(new CropInstance
                            {
                                PlaceTurn = new float4(p.At.x, TerrainUtility.GetHeight(p.At.x, p.At.y), p.At.y, p.Turn),
                                Nature = new float4(p.Size, p.Seed, kind.wind, kind.lies),
                            });
                    if (_scratch.Count > first)
                        f.Batches.Add(new Batch { Near = kind.near[version], Far = kind.far[version], First = first, Count = _scratch.Count - first, Props = new MaterialPropertyBlock() });
                }
            }
            if (_scratch.Count == 0) return;

            if (f.Instances == null || f.Instances.count < _scratch.Count)
            {
                f.Instances?.Release();
                f.Instances = new GraphicsBuffer(GraphicsBuffer.Target.Structured, _scratch.Count, Marshal.SizeOf<CropInstance>());
            }
            f.Instances.SetData(_scratch);
            foreach (var b in f.Batches)
            {
                b.Props.SetBuffer(ID_Instances, f.Instances);
                b.Props.SetFloat(ID_First, b.First);
            }
        }

        /// <summary>Is something in the way at this place, metres from the Farm's middle, by the soil's grid.</summary>
        private bool Hard(float2 q)
        {
            int2 a = math.clamp((int2)math.floor(q / _step) + (_side - 1) / 2, 0, _side - 2);
            int i = a.y * _side + a.x;
            return (_hard[i] | _hard[i + 1] | _hard[i + _side] | _hard[i + _side + 1]) != 0;
        }

        // ── The soil ──────────────────────────────────────────────────────

        /// <summary>A grid over the ring that follows the terrain; the colour's alpha = free ground. Leaves in _hard what is in the way.</summary>
        private void BuildSoil(Field f, FarmCropFieldConfig cfg)
        {
            float2 c = f.Position.xz;
            float outer = FarmRing.OuterRadius, house = FarmRing.FootprintHalfMeters;
            // Whole steps to half a metre, so that the middle of every square metre is a point of the grid.
            int half = math.max(1, (int)math.round(0.5f / math.max(0.1f, cfg.soilGridMeters)));
            _step = 0.5f / half;
            int n = (int)math.ceil((outer + 0.5f) / _step);
            _side = n * 2 + 1;
            if (_hard.Length < _side * _side) _hard = new byte[_side * _side];
            var verts = new Vector3[_side * _side];
            var free = new Color32[_side * _side];
            var ground = new List<float2>(FarmRing.SampleCount);
            for (int z = 0; z < _side; z++)
                for (int x = 0; x < _side; x++)
                {
                    int i = z * _side + x;
                    float2 q = new float2(x - n, z - n) * _step, p = c + q;
                    verts[i] = new Vector3(p.x, TerrainUtility.GetHeight(p.x, p.y) + cfg.soilLift, p.y);
                    // Past the rim nothing is asked: the shader's edge ends before.
                    bool near = math.lengthsq(q) < (outer + 1f) * (outer + 1f);
                    bool others = near && _ring.NearerOtherFarm(p), hard = near && !others && _ring.IsBlocked(p);
                    _hard[i] = hard ? (byte)1 : (byte)0;
                    bool open = near && !hard && math.cmax(math.abs(q)) >= house
                        && (!others || !_ring.NearerOtherFarm(p - math.normalizesafe(q) * Overlap));
                    free[i] = new Color32(255, 255, 255, open ? (byte)255 : (byte)0);
                    // The yield's own points (FarmRing.SampleOffset).
                    bool middle = math.abs(x - n) % (2 * half) == half && math.abs(z - n) % (2 * half) == half;
                    if (middle && open && !others && FarmRing.InRing(c, p)) ground.Add(p);
                }
            f.Ground = ground.ToArray();

            var tris = new List<int>((_side - 1) * (_side - 1) * 6);
            for (int z = 0; z < _side - 1; z++)
                for (int x = 0; x < _side - 1; x++)
                {
                    int i0 = z * _side + x, i1 = i0 + 1, i2 = i0 + _side, i3 = i2 + 1;
                    if ((free[i0].a | free[i1].a | free[i2].a | free[i3].a) == 0) continue;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            if (f.SoilMesh == null) f.SoilMesh = new Mesh { name = "FarmSoil" };
            f.SoilMesh.Clear();
            f.SoilMesh.vertices = verts;
            f.SoilMesh.colors32 = free;
            f.SoilMesh.SetTriangles(tris, 0);
            f.SoilMesh.RecalculateNormals();
            f.SoilMesh.RecalculateBounds();

            FarmFieldLayout.Axes(f.Rotation, out var right, out _);
            f.SoilProps.SetVector(ID_FieldFrame, new Vector4(c.x, c.y, right.x, right.y));
            var bounds = f.SoilMesh.bounds;
            bounds.max += new Vector3(1f, TallestPlant, 1f);
            bounds.min -= new Vector3(1f, 0.2f, 1f);
            f.Bounds = bounds;
        }

        // ── What it wears ─────────────────────────────────────────────────

        private readonly Dictionary<NodeLand, FarmFieldSet> _sets = new Dictionary<NodeLand, FarmFieldSet>();
        private readonly Dictionary<(NodeLand, NodeWeather, int, bool), Material> _dressed = new Dictionary<(NodeLand, NodeWeather, int, bool), Material>();
        private static readonly int
            ID_WeatherMap = Shader.PropertyToID("_WeatherMap"), ID_ArrivalMap = Shader.PropertyToID("_ArrivalMap"), ID_Weather = Shader.PropertyToID("_Weather"),
            ID_Bounce = Shader.PropertyToID("_Bounce");

        /// <summary>The land the Farm stands in, and as much of its weather as there is over the field (as PaintedBuildingArt.At).</summary>
        private void Dress(Field f)
        {
            f.Set = null;
            var maps = ComponentConfig.Require<ResourceNodeVisualConfig>();
            if (maps == null) return;
            var look = ResourceNodeArt.At(f.Position, maps);
            float about = FarmRing.OuterRadius * 0.6f;
            int steps = 0;
            for (int i = 0; i < 9; i++)
            {
                var near = ResourceNodeArt.At((Vector3)f.Position + new Vector3((i % 3 - 1) * about, 0f, (i / 3 - 1) * about), maps);
                steps += near.Step;
                if (near.Weather != NodeWeather.Clear) look.Weather = near.Weather;
            }
            look.Step = (int)math.round(steps / 9f);

            if (!_sets.TryGetValue(look.Land, out var set))
            {
                _sets[look.Land] = set = Resources.Load<FarmFieldSet>(Folder + look.Land);
                if (set == null) Debug.LogError($"[FarmCropField] Resources/{Folder}{look.Land}.asset is missing: Waning Border > Art > Farm Fields makes it");
            }
            if (set == null) return;
            f.Set = set;
            f.Crops = Dressed(look, set.crops, true);
            f.Soil = Dressed(look, set.soil, false);
        }

        /// <summary>The clear material itself, or a copy with the weather on it.</summary>
        private Material Dressed(in ResourceNodeArt.Look look, Material clear, bool crops)
        {
            if (look.Weather == NodeWeather.Clear || look.Step == 0) return clear;
            var key = (look.Land, look.Weather, look.Step, crops);
            if (_dressed.TryGetValue(key, out var made)) return made;
            var weather = Resources.Load<FarmFieldWeatherSet>(Folder + look.Land + " " + look.Weather);
            if (weather == null) return _dressed[key] = clear;
            made = new Material(clear) { name = $"{clear.name} ({look.Weather} {look.Step})" };
            made.SetFloat(ID_Weather, look.Amount);
            made.SetTexture(ID_WeatherMap, crops ? weather.cropsPaint : weather.soilPaint);
            if (crops)
            {
                made.SetTexture(ID_ArrivalMap, weather.cropsArrival);
                made.SetVector(ID_Bounce, Vector4.Scale(clear.GetVector(ID_Bounce), weather.bounce));
            }
            return _dressed[key] = made;
        }

        private void ReleaseArt()
        {
            foreach (var kv in _dressed)
            {
                var clear = _sets[kv.Key.Item1];
                if (kv.Value != clear.crops && kv.Value != clear.soil) Object.Destroy(kv.Value);
            }
            _dressed.Clear();
            _sets.Clear();
        }
    }
}
