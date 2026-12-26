// FarmCropField.cs
// The field on every Alanthor Farm's crop ring: what grows there, the tilled
// ground under it and the mill's water that runs through it
// (docs/Design/Age_1_Alanthor.md § The Farm, "The field's look").
//
//   WHERE  FarmRing is the one definition of the ring. A plant stands only on
//          FREE ring ground — not under a building, not on impassable ground,
//          not on the half of an overlap that is the nearer Farm's (two
//          rings are split straight down the middle, so the crop runs right
//          up to the bisector from both sides — no bare lens). Roads
//          are not obstacles for the yield, but the shaders keep every road
//          clear (the road mask), so roads stay visible.
//          FarmFieldLayout sets the plants out in rows; FarmCropField.Build.cs
//          asks for each whether it may stand.
//   WHAT   The land's own crops and earth, and its weather: FarmFieldSet, by
//          the land and weather of the resource nodes (ResourceNodeArt.At).
//   WHEN   A Farm's field starts as bare tilled soil the moment it is
//          finished and grows to ripe over growSeconds, faster with Workers
//          inside. A Farm first seen already finished (a loaded save, a
//          hostile Farm met later) shows ripe. A hostile Farm out of vision
//          keeps the field it had when last seen (Last_Seen_Buildings.md).
//          When the Farm falls its field withers and the ground closes over it.
//   WHO    Only Farms whose view is showing for the local player.
//   FEET   Round a unit the crop lies flat (FarmCropField.Feet.cs), and the
//          maps' tall grass gives way to the whole field (TallGrassMask).
//
// Presentation only: reads ECS state, never writes it. The per-Farm instance
// buffer and soil mesh are rebuilt only when the Farm appears or the things
// blocking its ring change (checked every rebuildInterval), never per frame;
// the per-frame work is one RenderMeshPrimitives for each version of a crop
// (six) and one soil RenderMesh per visible Farm, culled by its bounds.

using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Entities;

namespace TheWaningBorder.Rendering
{
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class FarmCropField : SystemBase
    {
        private FarmCropFieldConfig _cfg;
        private FarmCropFieldConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<FarmCropFieldConfig>());

        /// <summary>Editor probes: when set (0..1), every field shows this growth.</summary>
        public static float? DebugGrowthOverride;

        /// <summary>The free ground of the fields the player sees, a point for every square metre (world XZ): what else grows gives way there.</summary>
        public static IReadOnlyList<float2[]> ShownGround => _shownGround;
        /// <summary>Changes whenever ShownGround does.</summary>
        public static int ShownGroundVersion { get; private set; }
        private static readonly List<float2[]> _shownGround = new List<float2[]>();

        /// <summary>The plants of one mesh: where they are in the field's buffer.</summary>
        private struct Batch
        {
            public Mesh Near, Far;
            public int First, Count;
            public MaterialPropertyBlock Props;
        }

        private sealed class Field
        {
            public float3 Position;
            public quaternion Rotation;
            public bool Alive;            // its Farm stands
            public bool Finished;
            public float Growth;          // the field's own growth, 0..1
            public float ShownGrowth;     // what the player sees (frozen out of vision)
            public float There;           // 0..1: it comes when the Farm is finished and goes when it falls
            public bool Shown;            // drawn last frame
            // Built (FarmCropField.Build.cs)
            public bool Built;
            public uint Signature;
            public FarmFieldSet Set;
            public Material Crops, Soil;
            public GraphicsBuffer Instances;
            public readonly List<Batch> Batches = new List<Batch>();
            public Mesh SoilMesh;
            public readonly MaterialPropertyBlock SoilProps = new MaterialPropertyBlock();
            public float2[] Ground;       // its free square metres
            public Bounds Bounds;
            public Feet Trodden;          // FarmCropField.Feet.cs; null: nobody has walked there
        }

        private readonly Dictionary<Entity, Field> _fields = new Dictionary<Entity, Field>();
        private readonly List<Entity> _gone = new List<Entity>();
        private readonly List<Field> _leaving = new List<Field>();       // their Farms have fallen
        private readonly List<Field> _drawn = new List<Field>();
        private EntityQuery _farms;
        private float _sinceCheck;
        private bool _disabled;

        // Per draw
        private static readonly int
            ID_Instances = Shader.PropertyToID("_CropInstances"), ID_First = Shader.PropertyToID("_First"), ID_Growth = Shader.PropertyToID("_Growth"),
            ID_There = Shader.PropertyToID("_There"), ID_FieldFrame = Shader.PropertyToID("_FieldFrame");
        // The same for every field
        private static readonly int
            ID_Plan = Shader.PropertyToID("_TWBFieldPlan"), ID_Sluices = Shader.PropertyToID("_TWBFieldSluices"), ID_Grow = Shader.PropertyToID("_TWBFieldGrow"),
            ID_Wind = Shader.PropertyToID("_TWBFieldWind"), ID_Sway = Shader.PropertyToID("_TWBFieldSway"), ID_Look = Shader.PropertyToID("_TWBFieldLook");

        protected override void OnCreate()
        {
            _farms = GetEntityQuery(ComponentType.ReadOnly<FarmTag>());
            // A headless run (harness, dedicated replay check) draws nothing.
            _disabled = SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;
        }

        protected override void OnDestroy()
        {
            foreach (var f in _fields.Values) Release(f);
            foreach (var f in _leaving) Release(f);
            _fields.Clear();
            _leaving.Clear();
            _drawn.Clear();
            TellGround();
            ReleaseArt();
        }

        protected override void OnUpdate()
        {
            if (_disabled || (_farms.IsEmptyIgnoreFilter && _fields.Count == 0 && _drawn.Count == 0)) return;
            var cfg = Cfg;
            if (cfg == null) return;

            var em = EntityManager;
            float dt = SystemAPI.Time.DeltaTime;
            Track(em, cfg, dt);

            // On a cadence, rebuild any field whose blocked set changed.
            _sinceCheck += UnityEngine.Time.unscaledDeltaTime;
            bool anyUnbuilt = false;
            foreach (var f in _fields.Values) if (f.Finished && !f.Built) { anyUnbuilt = true; break; }
            if (anyUnbuilt || _sinceCheck >= cfg.rebuildInterval)
                _sinceCheck = RefreshFields(em, cfg) ? 0f : cfg.rebuildInterval;

            // The fields whose Farm the player can see, and those that are going.
            var views = EntityViewManager.Instance;
            bool changed = false;
            _drawn.Clear();
            foreach (var kv in _fields)
            {
                var f = kv.Value;
                bool shown = f.Finished && f.Built && f.Set != null
                    && views != null && views.TryGetView(kv.Key, out var view) && view != null && view.activeInHierarchy;
                changed |= shown != f.Shown;
                f.Shown = shown;
                if (shown) _drawn.Add(f);
            }
            _drawn.AddRange(_leaving);
            if (changed || _drawn.Count != _shownGround.Count) TellGround();
            if (_drawn.Count == 0) return;

            Push(cfg);
            Tread(em, cfg, views);
            var cam = UnityEngine.Camera.main;
            Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
            foreach (var f in _drawn) Draw(f, cfg, cam != null && Vector3.Distance(eye, f.Bounds.center) > cfg.farDistance);
        }

        /// <summary>Every Farm: is it finished, how far has its field grown.</summary>
        private void Track(EntityManager em, FarmCropFieldConfig cfg, float dt)
        {
            foreach (var f in _fields.Values) f.Alive = false;
            foreach (var (xf, e) in SystemAPI.Query<RefRO<LocalTransform>>()
                         .WithAll<FarmTag, FactionTag>().WithNone<PlannedBuilding>().WithEntityAccess())
            {
                bool finished = !em.HasComponent<UnderConstruction>(e);
                if (!_fields.TryGetValue(e, out var f))
                {
                    // Met already finished: it has been growing out of our sight.
                    float grown = finished ? 1f : 0f;
                    _fields[e] = f = new Field { Finished = finished, Growth = grown, ShownGrowth = grown, There = grown };
                }
                f.Alive = true;
                f.Position = xf.ValueRO.Position;
                f.Rotation = xf.ValueRO.Rotation;
                if (finished && !f.Finished) { f.Finished = true; f.Growth = 0f; }
                if (!f.Finished) continue;

                f.There = math.min(1f, f.There + dt / math.max(0.01f, cfg.appearSeconds));
                if (f.Growth < 1f && dt > 0f)
                {
                    int slots = em.HasBuffer<WallGarrisonSlot>(e) ? em.GetBuffer<WallGarrisonSlot>(e).Length : 0;
                    float share = slots > 0 ? WallGarrison.OccupantCount(em, e) / (float)slots : 0f;
                    float rate = (1f + cfg.workerGrowthBonus * share) / math.max(1f, cfg.growSeconds);
                    f.Growth = math.min(1f, f.Growth + rate * dt);
                }
                if (!LastSeenBuildings.IsFrozen(e)) f.ShownGrowth = f.Growth;
            }

            _gone.Clear();
            foreach (var kv in _fields) if (!kv.Value.Alive) _gone.Add(kv.Key);
            foreach (var e in _gone)
            {
                var f = _fields[e];
                _fields.Remove(e);
                if (f.Shown) _leaving.Add(f); else Release(f);
            }
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                var f = _leaving[i];
                f.There -= dt / math.max(0.01f, cfg.vanishSeconds);
                if (f.There > 0f) continue;
                Release(f);
                _leaving.RemoveAt(i);
            }
        }

        /// <summary>The config, for both shaders; every frame, so it can be tuned live in Play mode.</summary>
        private void Push(FarmCropFieldConfig cfg)
        {
            Shader.SetGlobalVector(ID_Plan, new Vector4(FarmRing.OuterRadius, _pavingHalf, cfg.firstRow, cfg.rowSpacing));
            Shader.SetGlobalVector(ID_Sluices, new Vector4(cfg.sluiceNear, cfg.sluiceFar, cfg.sluiceStart, cfg.channelStop));
            Shader.SetGlobalVector(ID_Grow, new Vector4(cfg.sproutHeight, cfg.sproutWidth, cfg.ripenStart, cfg.footShade));
            Shader.SetGlobalVector(ID_Wind, new Vector4(cfg.windDirection.x, cfg.windDirection.z, cfg.windSpeed, cfg.gustSize));
            Shader.SetGlobalVector(ID_Sway, new Vector4(cfg.restingLean, cfg.sway, cfg.flutter, 0f));
            Shader.SetGlobalVector(ID_Look, new Vector4(cfg.variation, cfg.backlight, cfg.roadCutLow, cfg.roadCutHigh));
        }

        /// <summary>Soil and crop answer for the terrain, as the maps' tall grass does: rings and borders are drawn over them, and the
        /// lamps of a painted building light them.</summary>
        private const uint OnGround = 1u | GroundDecals.TerrainDecalLayerBit;

        private static void Draw(Field f, FarmCropFieldConfig cfg, bool afar)
        {
            // The ground opens first and closes last.
            float standing = math.smoothstep(0.4f, 1f, f.There), open = math.smoothstep(0f, 0.6f, f.There);
            foreach (var b in f.Batches)
            {
                b.Props.SetFloat(ID_Growth, DebugGrowthOverride ?? f.ShownGrowth);
                b.Props.SetFloat(ID_There, standing);
                WearFeet(b.Props, f);
                var rp = new RenderParams(f.Crops)
                {
                    worldBounds = f.Bounds,
                    matProps = b.Props,
                    shadowCastingMode = cfg.castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    receiveShadows = true,
                    renderingLayerMask = OnGround,
                };
                Graphics.RenderMeshPrimitives(rp, afar && b.Far != null ? b.Far : b.Near, 0, b.Count);
            }

            f.SoilProps.SetFloat(ID_There, open);
            var sp = new RenderParams(f.Soil)
            {
                worldBounds = f.Bounds,
                matProps = f.SoilProps,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                renderingLayerMask = OnGround,
            };
            Graphics.RenderMesh(sp, f.SoilMesh, 0, Matrix4x4.identity);
        }

        /// <summary>Tell whatever gives way to the fields which ground is theirs now.</summary>
        private void TellGround()
        {
            _shownGround.Clear();
            foreach (var f in _drawn) _shownGround.Add(f.Ground);
            ShownGroundVersion++;
        }

        private static void Release(Field f)
        {
            f.Instances?.Release();
            f.Instances = null;
            f.Batches.Clear();
            if (f.SoilMesh != null) Object.Destroy(f.SoilMesh);
            f.SoilMesh = null;
            ReleaseFeet(f);
        }
    }
}
