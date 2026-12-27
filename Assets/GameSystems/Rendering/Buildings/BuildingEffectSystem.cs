// BuildingEffectSystem.cs
// Handles visual effects for building construction (a continuous Hovl dust loop),
// damaged buildings (Hovl smoke plume) and building destruction (inward
// collapse + dust cloud). The Hovl prefabs and their URP materials come from
// BuildingEffectSystem.asset beside this file.

using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Transforms;
using TheWaningBorder.World.Terrain;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// MonoBehaviour system that drives:
    /// 1. Construction dust — a looping Hovl dust cloud while workers raise a site
    /// 1b. Damage smoke — a Hovl plume on finished buildings below a health fraction
    /// 2. Destruction collapse — children fall inward + dust cloud when BuildingCollapseState present
    /// </summary>
    public class BuildingEffectSystem : MonoBehaviour
    {
        public static BuildingEffectSystem Instance { get; private set; }

        // ── Construction dust tracking ──
        private readonly Dictionary<Entity, float> _lastProgress = new();
        private readonly List<Entity> _scratch = new();
        private readonly Dictionary<Entity, GameObject> _constructionDust = new();
        private readonly Dictionary<Entity, float> _lastBuiltAt = new();

        // ── Damage smoke ──
        private readonly Dictionary<Entity, GameObject> _damageSmoke = new();
        private float _nextSmokePoll;

        private static BuildingEffectSystemConfig _cfg;
        private static BuildingEffectSystemConfig Cfg
            => _cfg != null ? _cfg : (_cfg = TheWaningBorder.Core.Settings.ComponentConfig.Require<BuildingEffectSystemConfig>());

        // ── Collapse tracking ──
        private readonly Dictionary<Entity, CollapseData> _collapsingBuildings = new();

        // ── Train-complete tracking (Busy 1→0 edge fires the sparkle) ──
        private readonly Dictionary<Entity, byte> _lastBusy = new();

        // ── Cached queries — CreateEntityQuery per frame leaks into the world's query registry. ──
        private static readonly ComponentType[] TrainedSparkleQueryTypes = {
            ComponentType.ReadOnly<ProductionState>(),
            ComponentType.ReadOnly<ProductionQueueItem>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<BuildingTag>() };
        private static readonly ComponentType[] ConstructionDustQueryTypes = {
            ComponentType.ReadOnly<UnderConstruction>(),
            ComponentType.ReadOnly<BuildingTag>() };
        private static readonly ComponentType[] DamageSmokeQueryTypes = {
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.Exclude<UnderConstruction>(),
            ComponentType.Exclude<BuildingCollapseState>() };
        private static readonly ComponentType[] CollapseQueryTypes = {
            ComponentType.ReadOnly<BuildingCollapseState>(),
            ComponentType.ReadOnly<BuildingTag>() };
        private TheWaningBorder.Core.CachedEntityQuery _trainedSparkleQuery;
        private TheWaningBorder.Core.CachedEntityQuery _constructionDustQuery;
        private TheWaningBorder.Core.CachedEntityQuery _collapseQuery;
        private TheWaningBorder.Core.CachedEntityQuery _damageSmokeQuery;

        private struct CollapseData
        {
            public float Duration;
            public float Elapsed;
            public Transform[] Children;
            public Vector3[] OriginalLocalPos;
            public Quaternion[] OriginalLocalRot;
            public Vector3[] OriginalLocalScale;
            public float MaxChildY;
            public ParticleSystem DustCloud;
            public ParticleSystem Debris;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;

            // Cleanup any active particles
            foreach (var fx in _damageSmoke.Values)
                if (fx != null) Destroy(fx);
            _damageSmoke.Clear();
            foreach (var fx in _constructionDust.Values)
                if (fx != null) Destroy(fx);
            _constructionDust.Clear();

            foreach (var data in _collapsingBuildings.Values)
            {
                if (data.DustCloud != null) Destroy(data.DustCloud.gameObject);
                if (data.Debris != null) Destroy(data.Debris.gameObject);
            }
            _collapsingBuildings.Clear();
        }

        void Update()
        {
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            if (EntityViewManager.Instance == null) return;

            var em = world.EntityManager;
            float dt = Time.deltaTime;

            UpdateConstructionDust(em);
            UpdateDamageSmoke(em);
            UpdateCollapseAnimations(em, dt);
            UpdateTrainedSparkles(em);
        }

        // ═══════════════════════════════════════════════════════════════
        // UNIT-TRAINED SPARKLE
        // ═══════════════════════════════════════════════════════════════

        // "Busy on a UNIT" goes 1 → 0 the frame the queue spawns it. We poll
        // all producing buildings, detect that edge, and fire a small sparkle
        // at the building's exit / rally point. The kind matters: the same
        // ProductionState goes idle when a research completes, and that gets
        // no sparkle.
        private void UpdateTrainedSparkles(EntityManager em)
        {
            var query = _trainedSparkleQuery.Get(em, TrainedSparkleQueryTypes);

            using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            using var states   = query.ToComponentDataArray<ProductionState>(Unity.Collections.Allocator.Temp);
            using var transforms = query.ToComponentDataArray<LocalTransform>(Unity.Collections.Allocator.Temp);

            var alive = new HashSet<Entity>(entities.Length);

            for (int i = 0; i < entities.Length; i++)
            {
                var entity  = entities[i];
                byte busy = 0;
                if (states[i].Busy != 0)
                {
                    var q = em.GetBuffer<ProductionQueueItem>(entity);
                    if (q.Length > 0 && q[0].Kind == ProductionKind.Train) busy = 1;
                }
                alive.Add(entity);

                _lastBusy.TryGetValue(entity, out byte prev);
                _lastBusy[entity] = busy;

                if (prev != 1 || busy != 0) continue; // only fire on the 1→0 edge
                if (LastSeenBuildings.IsFrozen(entity)) continue;

                // Spark position: rally point if set, else just outside the
                // building footprint on the +X/+Z corner — same exit anchor
                // TrainingSystem.SpawnUnit uses for the spawn itself.
                Vector3 anchor = transforms[i].Position;
                if (em.HasComponent<RallyPoint>(entity))
                {
                    var rp = em.GetComponentData<RallyPoint>(entity);
                    if (rp.Has != 0) anchor = rp.Position;
                }
                else if (em.HasComponent<BuildingSize>(entity))
                {
                    var bs = em.GetComponentData<BuildingSize>(entity);
                    float half = Mathf.Max(bs.Width, bs.Height) * 0.5f + 1f;
                    anchor = transforms[i].Position + new Unity.Mathematics.float3(half, 0f, half);
                }
                anchor.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(anchor.x, anchor.z) + 0.4f;

                Color accent = new Color(1f, 0.85f, 0.45f);
                if (em.HasComponent<FactionTag>(entity))
                    accent = FactionColors.Get(em.GetComponentData<FactionTag>(entity).Value);

                UnitTrainedSparkle.Spawn(anchor, accent);
            }

            // Drop entries for despawned trainers so the dict doesn't grow.
            if (_lastBusy.Count > entities.Length + 16)
            {
                var stale = new List<Entity>();
                foreach (var kvp in _lastBusy)
                    if (!alive.Contains(kvp.Key)) stale.Add(kvp.Key);
                for (int s = 0; s < stale.Count; s++) _lastBusy.Remove(stale[s]);
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // CONSTRUCTION DUST
        // ═══════════════════════════════════════════════════════════════

        private void UpdateConstructionDust(EntityManager em)
        {
            var cfg = Cfg;
            var query = _constructionDustQuery.Get(em, ConstructionDustQueryTypes);

            using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            using var constructions = query.ToComponentDataArray<UnderConstruction>(Unity.Collections.Allocator.Temp);

            var active = new HashSet<Entity>();
            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                var uc = constructions[i];
                float ratio = uc.Total > 0 ? Mathf.Clamp01(uc.Progress / uc.Total) : 1f;
                active.Add(entity);
                if (LastSeenBuildings.IsFrozen(entity)) continue;

                // "Being built" = progress moved since last frame. The dust
                // keeps going for constructionDustIdleSeconds after the last
                // movement, so the tick-stepped progress does not flicker it.
                if (_lastProgress.TryGetValue(entity, out float lastRatio) && ratio > lastRatio)
                    _lastBuiltAt[entity] = Time.time;
                _lastProgress[entity] = ratio;
                if (cfg == null || cfg.constructionDustPrefab == null) continue;

                bool building = _lastBuiltAt.TryGetValue(entity, out var at) && Time.time - at < cfg.constructionDustIdleSeconds;
                _constructionDust.TryGetValue(entity, out var dust);
                if (!building)
                {
                    if (dust != null) { FadeOut(dust, cfg.constructionDustFadeSeconds); _constructionDust.Remove(entity); }
                    continue;
                }
                if (!EntityViewManager.Instance.TryGetView(entity, out var bgo) || bgo == null) continue;
                // A prefab with an authored construction sequence raises its
                // own dust, group by group — and only where it says so.
                if (bgo.GetComponent<BuildingConstructionSequence>() != null) continue;
                // A painted building brings its own dust, smoke and collapse (Art_Direction.md § 6.8).
                if (PaintedBuilding.Shows(entity, bgo)) continue;
                if (dust != null && dust.transform.parent == bgo.transform) continue;
                if (dust != null) Destroy(dust);
                _constructionDust[entity] = SpawnEffect(cfg.constructionDustPrefab, cfg.constructionDustMaterial,
                    bgo.transform, bgo.transform.position, FootprintRadius(bgo) * cfg.constructionDustScalePerMetre,
                    loop: true);
            }

            // Finished / cancelled sites: stop their dust, forget them.
            _scratch.Clear();
            foreach (var e in _lastProgress.Keys)
                if (!active.Contains(e)) _scratch.Add(e);
            foreach (var e in _scratch)
            {
                _lastProgress.Remove(e);
                _lastBuiltAt.Remove(e);
                if (_constructionDust.TryGetValue(e, out var dust))
                {
                    if (dust != null) FadeOut(dust, cfg != null ? cfg.constructionDustFadeSeconds : 1f);
                    _constructionDust.Remove(e);
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // DAMAGE SMOKE
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// A looping Hovl smoke plume on every finished building below
        /// damageSmokeStartHealth, growing as health falls; it stops (and fades
        /// out) once repaired above damageSmokeStopHealth, or when the building
        /// starts to collapse — the collapse has its own dust. Polled, not per
        /// frame: health moves in hits, and the plume only changes size.
        /// </summary>
        private void UpdateDamageSmoke(EntityManager em)
        {
            var cfg = Cfg;
            if (cfg == null || cfg.damageSmokePrefab == null) return;
            if (Time.time < _nextSmokePoll) return;
            _nextSmokePoll = Time.time + cfg.damageSmokePollSeconds;

            var query = _damageSmokeQuery.Get(em, DamageSmokeQueryTypes);
            using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            using var healths = query.ToComponentDataArray<Health>(Unity.Collections.Allocator.Temp);

            var alive = new HashSet<Entity>();
            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                var h = healths[i];
                if (h.Max <= 0) continue;
                float frac = Mathf.Clamp01((float)h.Value / h.Max);
                bool has = _damageSmoke.TryGetValue(e, out var plume) && plume != null;

                bool want = has ? frac < cfg.damageSmokeStopHealth : frac < cfg.damageSmokeStartHealth;
                if (!want) continue;
                if (!EntityViewManager.Instance.TryGetView(e, out var bgo) || bgo == null) continue;
                if (PaintedBuilding.Shows(e, bgo)) continue;
                if (bgo.TryGetComponent<CursedNodeVisual>(out _)) continue;      // crystal does not burn
                alive.Add(e);
                if (LastSeenBuildings.IsFrozen(e)) continue;

                float radius = FootprintRadius(bgo);
                float hurt = 1f - frac / Mathf.Max(0.0001f, cfg.damageSmokeStartHealth);   // 0 at start, 1 at zero HP
                float scale = radius * cfg.damageSmokeScalePerMetre * (1f + cfg.damageSmokeExtraScaleAtZero * Mathf.Clamp01(hurt));

                // A level-up swaps the visual, destroying a plume parented to
                // the old one; a plume on a different parent is rebuilt too.
                if (!has || plume.transform.parent != bgo.transform)
                {
                    if (has) FadeOut(plume, cfg.damageSmokeFadeSeconds);
                    plume = SpawnEffect(cfg.damageSmokePrefab, cfg.damageSmokeMaterial, bgo.transform,
                                        RoofPoint(bgo), scale, loop: true);
                    _damageSmoke[e] = plume;
                }
                else SetWorldScale(plume.transform, scale);
            }

            _scratch.Clear();
            foreach (var kv in _damageSmoke)
                if (!alive.Contains(kv.Key)) _scratch.Add(kv.Key);
            foreach (var e in _scratch)
            {
                if (_damageSmoke[e] != null) FadeOut(_damageSmoke[e], cfg.damageSmokeFadeSeconds);
                _damageSmoke.Remove(e);
            }
        }

        /// <summary>Stop emitting, keep the live particles drifting, then
        /// destroy. Unparented first so a building that is being torn down
        /// does not take its smoke with it mid-air.</summary>
        private static void FadeOut(GameObject fx, float seconds)
        {
            if (fx == null) return;
            fx.transform.SetParent(null, true);
            foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>())
                ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            Destroy(fx, seconds);
        }

        /// <summary>The site-dust loop (the config's Hovl prefab) at one spot
        /// of a building, <paramref name="radius"/> metres wide — for
        /// BuildingConstructionSequence's rising groups. Null without a prefab.</summary>
        internal static GameObject SpawnConstructionDust(Transform parent, Vector3 position, float radius)
        {
            var cfg = Cfg;
            if (cfg == null || cfg.constructionDustPrefab == null) return null;
            return SpawnEffect(cfg.constructionDustPrefab, cfg.constructionDustMaterial, parent, position,
                radius * cfg.constructionDustScalePerMetre, loop: true);
        }

        /// <summary>Let a dust loop from <see cref="SpawnConstructionDust"/> die away.</summary>
        internal static void FadeOutEffect(GameObject fx)
        {
            var cfg = Cfg;
            FadeOut(fx, cfg != null ? cfg.constructionDustFadeSeconds : 1f);
        }

        // ── Shared helpers for the Hovl effects ──

        private static GameObject SpawnEffect(GameObject prefab, Material urpMaterial, Transform parent,
                                              Vector3 position, float worldScale, bool loop)
        {
            var fx = Instantiate(prefab, position, Quaternion.identity, parent);
            fx.name = prefab.name;
            SetWorldScale(fx.transform, worldScale);
            foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                main.loop = loop;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.simulationSpace = ParticleSystemSimulationSpace.World;   // smoke drifts off, it is not dragged along
            }
            if (urpMaterial != null)
                foreach (var r in fx.GetComponentsInChildren<ParticleSystemRenderer>())
                    r.sharedMaterial = urpMaterial;
            return fx;
        }

        /// <summary>Scale a child so its WORLD size is <paramref name="s"/>,
        /// whatever scale the building visual itself carries.</summary>
        private static void SetWorldScale(Transform t, float s)
        {
            var p = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.localScale = new Vector3(s / Mathf.Max(1e-4f, Mathf.Abs(p.x)),
                                       s / Mathf.Max(1e-4f, Mathf.Abs(p.y)),
                                       s / Mathf.Max(1e-4f, Mathf.Abs(p.z)));
        }

        /// <summary>Mesh bounds of a building visual — mesh renderers only (a
        /// world-space particle child such as the construction wave band has
        /// near-map-sized bounds, 2026-08-04).</summary>
        private static bool MeshBounds(GameObject go, out Bounds b)
        {
            b = default;
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return any;
        }

        /// <summary>Half the footprint's longer side, metres, clamped sane.</summary>
        private static float FootprintRadius(GameObject go)
            => MeshBounds(go, out var b) ? Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z), 1f, 10f) : 2f;

        /// <summary>Where a plume rises from: the top of the building, a
        /// little off centre so it reads as a broken roof, not a chimney.</summary>
        private static Vector3 RoofPoint(GameObject go)
        {
            if (!MeshBounds(go, out var b)) return go.transform.position + Vector3.up * 3f;
            return new Vector3(b.center.x + b.extents.x * 0.25f, b.max.y * 0.85f + b.min.y * 0.15f,
                               b.center.z - b.extents.z * 0.2f);
        }

        // ═══════════════════════════════════════════════════════════════
        // DESTRUCTION COLLAPSE
        // ═══════════════════════════════════════════════════════════════

        private void UpdateCollapseAnimations(EntityManager em, float dt)
        {
            // Detect new collapsing buildings
            var query = _collapseQuery.Get(em, CollapseQueryTypes);

            using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            using var collapses = query.ToComponentDataArray<BuildingCollapseState>(Unity.Collections.Allocator.Temp);

            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (_collapsingBuildings.ContainsKey(entity)) continue;
                // Destroyed out of sight: it stands until the spot is seen again.
                if (LastSeenBuildings.IsFrozen(entity)) continue;

                // Initialize collapse
                if (!EntityViewManager.Instance.TryGetView(entity, out var go) || go == null) continue;
                if (PaintedBuilding.Shows(entity, go)) continue;
                // A node of the curse falls to pieces of its own, without dust.
                if (go.TryGetComponent<CursedNodeVisual>(out var cursed)) { cursed.Break(); continue; }

                var data = new CollapseData();
                // Read original timer from the component (it's already been ticking in DeathSystem)
                data.Duration = 2.0f;
                data.Elapsed = 0f;

                int childCount = go.transform.childCount;
                data.Children = new Transform[childCount];
                data.OriginalLocalPos = new Vector3[childCount];
                data.OriginalLocalRot = new Quaternion[childCount];
                data.OriginalLocalScale = new Vector3[childCount];
                data.MaxChildY = 0.01f;

                for (int c = 0; c < childCount; c++)
                {
                    var child = go.transform.GetChild(c);
                    data.Children[c] = child;
                    data.OriginalLocalPos[c] = child.localPosition;
                    data.OriginalLocalRot[c] = child.localRotation;
                    data.OriginalLocalScale[c] = child.localScale;
                    if (child.localPosition.y > data.MaxChildY)
                        data.MaxChildY = child.localPosition.y;
                }

                // Compute building visual bounds for properly centered effects.
                // MESH renderers only (2026-08-04: same bug as construction dust
                // — a world-space particle child has near-map-sized bounds, and
                // encapsulating it centered a map-covering death cloud), and
                // clamped to a sane footprint regardless.
                Bounds buildingBounds = default;
                bool anyBounds = false;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer)
                        continue;
                    if (!anyBounds) { buildingBounds = r.bounds; anyBounds = true; }
                    else buildingBounds.Encapsulate(r.bounds);
                }
                if (!anyBounds)
                {
                    buildingBounds = new Bounds(go.transform.position + Vector3.up * data.MaxChildY * 0.5f,
                        Vector3.one * 3f);
                }

                // Dust cloud centered on the building's visual center, radius covers full footprint
                var dustPos = buildingBounds.center;
                float buildingRadius = Mathf.Min(10f,
                    Mathf.Max(buildingBounds.extents.x, buildingBounds.extents.z));
                float buildingHeight = Mathf.Min(20f, buildingBounds.size.y);
                data.DustCloud = CreateDustParticleSystem("CollapseDust", 4.0f, 6.0f, 400, buildingRadius);
                data.DustCloud.transform.position = dustPos;
                data.DustCloud.Emit(100);

                // Spawn rock/debris burst centered on building
                data.Debris = CreateDebrisParticleSystem("CollapseDebris", dustPos, buildingHeight);
                data.Debris.Emit(Random.Range(20, 35));

                _collapsingBuildings[entity] = data;
            }

            // Animate active collapses
            var finished = new List<Entity>();
            var keys = new List<Entity>(_collapsingBuildings.Keys);

            foreach (var entity in keys)
            {
                var data = _collapsingBuildings[entity];
                data.Elapsed += dt;
                _collapsingBuildings[entity] = data;

                float t = Mathf.Clamp01(data.Elapsed / data.Duration);

                // Emit continuous dust during collapse
                if (data.DustCloud != null && t < 0.9f)
                    data.DustCloud.Emit(Random.Range(12, 25));

                // Periodic debris bursts during collapse
                if (data.Debris != null && t < 0.7f && Random.value < 0.3f)
                    data.Debris.Emit(Random.Range(3, 8));

                // Animate children: upper pieces collapse first (reverse of construction)
                for (int c = 0; c < data.Children.Length; c++)
                {
                    if (data.Children[c] == null) continue;

                    float normalizedHeight = data.OriginalLocalPos[c].y / data.MaxChildY;

                    // Upper pieces start collapsing earlier
                    float threshold = (1f - normalizedHeight) * 0.5f;
                    float childT = Mathf.Clamp01((t - threshold) / (1f - threshold));

                    // Ease-in for accelerating fall
                    float eased = childT * childT;

                    // Drop downward
                    var pos = data.OriginalLocalPos[c];
                    pos.y -= eased * data.MaxChildY * 0.8f;

                    // Move inward toward center (XZ)
                    pos.x *= 1f - eased * 0.6f;
                    pos.z *= 1f - eased * 0.6f;

                    // Rotate randomly inward
                    float rotAngle = eased * Random.Range(15f, 45f);
                    var rot = data.OriginalLocalRot[c] * Quaternion.Euler(
                        rotAngle * Mathf.Sign(data.OriginalLocalPos[c].z),
                        0f,
                        -rotAngle * Mathf.Sign(data.OriginalLocalPos[c].x));

                    // Shrink
                    var scale = data.OriginalLocalScale[c] * (1f - eased * 0.5f);

                    data.Children[c].localPosition = pos;
                    data.Children[c].localRotation = rot;
                    data.Children[c].localScale = scale;
                }

                // Entity will be destroyed by DeathSystem when timer expires;
                // PresentationSpawnSystem.CleanupDestroyedEntities handles GO removal.
                if (!em.Exists(entity))
                {
                    if (data.DustCloud != null) Destroy(data.DustCloud.gameObject);
                    if (data.Debris != null) Destroy(data.Debris.gameObject);
                    finished.Add(entity);
                }
            }

            foreach (var e in finished)
                _collapsingBuildings.Remove(e);
        }

        // ═══════════════════════════════════════════════════════════════
        // PARTICLE SYSTEM FACTORY
        // ═══════════════════════════════════════════════════════════════

        // Shared soft-circle texture (generated once, reused by all particle systems)
        private static Texture2D _dustTexture;
        private static Material _dustMaterial;

        /// <summary>
        /// Generate a soft radial gradient texture for cloud-like particles.
        /// Produces a round, feathered circle with varying density — not a hard square.
        /// </summary>
        private static Texture2D GetDustTexture()
        {
            if (_dustTexture != null) return _dustTexture;

            const int res = 64;
            _dustTexture = new Texture2D(res, res, TextureFormat.RGBA32, false);
            _dustTexture.wrapMode = TextureWrapMode.Clamp;
            _dustTexture.filterMode = FilterMode.Bilinear;

            float center = (res - 1) * 0.5f;
            var pixels = new Color[res * res];

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);

                    // Soft falloff: dense center, feathered edges
                    // Uses a smooth cubic falloff for natural cloud density
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha * (3f - 2f * alpha); // smoothstep
                    alpha *= 0.92f; // High peak opacity for thick, visible clouds

                    // Slight noise-like variation from concentric rings
                    float ring = Mathf.Sin(dist * 12f) * 0.05f;
                    alpha = Mathf.Clamp01(alpha + ring);

                    pixels[y * res + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            _dustTexture.SetPixels(pixels);
            _dustTexture.Apply();
            return _dustTexture;
        }

        /// <summary>
        /// Get a shared alpha-blended particle material using the soft circle texture.
        /// </summary>
        private static Material GetDustMaterial()
        {
            if (_dustMaterial != null) return _dustMaterial;

            // Try URP particles shader first, then built-in
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                      ?? Shader.Find("Particles/Standard Unlit")
                      ?? Shader.Find("Standard");

            _dustMaterial = new Material(shader);
            _dustMaterial.mainTexture = GetDustTexture();
            _dustMaterial.color = Color.white; // Tint via particle color, not material

            // Enable alpha blending
            _dustMaterial.SetFloat("_Surface", 1); // URP: Transparent
            _dustMaterial.SetFloat("_Blend", 0);   // URP: Alpha blend
            _dustMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _dustMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _dustMaterial.SetInt("_ZWrite", 0);
            _dustMaterial.renderQueue = 3000; // Transparent queue

            // Enable keyword for built-in particles shader
            _dustMaterial.EnableKeyword("_ALPHABLEND_ON");

            return _dustMaterial;
        }

        /// <summary>
        /// Create a procedural dust cloud particle system.
        /// Particles are round, soft, semi-transparent puffs with varied sizes and rotation.
        /// </summary>
        private ParticleSystem CreateDustParticleSystem(string name, float lifetime, float size, int maxParticles,
            float buildingRadius = 2f)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();

            // Scale particle size relative to building footprint
            float effectiveSize = Mathf.Max(size, buildingRadius * 1.5f);

            // ── Main module ──
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime * 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(effectiveSize * 0.2f, effectiveSize * 2.0f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.08f; // Gentle upward drift
            main.loop = false;
            main.playOnAwake = false;

            // Varied dust tones: dense, opaque browns and tans
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.75f, 0.65f, 0.50f, 0.85f),  // Light tan, high alpha
                new Color(0.48f, 0.40f, 0.30f, 0.95f)   // Warm brown, near-opaque
            );

            // ── Emission: manual only ──
            var emission = ps.emission;
            emission.enabled = false;

            // ── Shape: hemisphere sized to cover the entire building footprint ──
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = Mathf.Max(buildingRadius * 1.2f, 2f);

            // ── Rotation over lifetime: slow tumble for organic feel ──
            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

            // ── Color over lifetime: fade in briefly then fade out ──
            var colorOverLife = ps.colorOverLifetime;
            colorOverLife.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] {
                    new GradientColorKey(new Color(0.70f, 0.60f, 0.45f), 0f),
                    new GradientColorKey(new Color(0.58f, 0.50f, 0.40f), 0.3f),
                    new GradientColorKey(new Color(0.45f, 0.40f, 0.35f), 1f)
                },
                new[] {
                    new GradientAlphaKey(0f, 0f),       // Fade in
                    new GradientAlphaKey(0.9f, 0.08f),  // Rapid peak — thick cloud
                    new GradientAlphaKey(0.7f, 0.5f),   // Hold strong
                    new GradientAlphaKey(0f, 1f)         // Fade out
                }
            );
            colorOverLife.color = gradient;

            // ── Size over lifetime: puffs expand as they rise ──
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(
                    new Keyframe(0f, 0.4f),
                    new Keyframe(0.3f, 0.8f),
                    new Keyframe(0.7f, 1.2f),
                    new Keyframe(1f, 1.5f)
                ));

            // ── Noise module: turbulence for natural billowing ──
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = new ParticleSystem.MinMaxCurve(0.3f);
            noise.frequency = 1.5f;
            noise.scrollSpeed = 0.5f;
            noise.damping = true;
            noise.octaveCount = 2;

            // ── Renderer: soft blended billboard with our circle texture ──
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = GetDustMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.minParticleSize = 0.01f;
            renderer.maxParticleSize = 20f;

            return ps;
        }

        // ═══════════════════════════════════════════════════════════════
        // DEBRIS / ROCK PARTICLE SYSTEM
        // ═══════════════════════════════════════════════════════════════

        private static Material _debrisMaterial;

        /// <summary>
        /// Create a shared opaque material for rock debris particles.
        /// </summary>
/// <summary>The dust and the debris, made now: the loading screen draws them once (EffectWarmUp).</summary>
        internal static void WarmUp(List<Material> into)
        {
            into.Add(GetDustMaterial());
            into.Add(GetDebrisMaterial());
        }

        private static Material GetDebrisMaterial()
        {
            if (_debrisMaterial != null) return _debrisMaterial;

            var shader = Shader.Find("Universal Render Pipeline/Lit")
                      ?? Shader.Find("Standard");

            _debrisMaterial = new Material(shader);
            _debrisMaterial.color = new Color(0.45f, 0.40f, 0.35f); // Dark stone
            if (_debrisMaterial.HasProperty("_Smoothness"))
                _debrisMaterial.SetFloat("_Smoothness", 0.15f);

            return _debrisMaterial;
        }

        /// <summary>
        /// Create a debris particle system that flings opaque rock chunks outward.
        /// Uses mesh rendering (small cubes) for solid-looking fragments.
        /// </summary>
        private ParticleSystem CreateDebrisParticleSystem(string name, Vector3 position, float buildingHeight)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();

            // ── Main module ──
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 2.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 10f);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(0.08f, 0.4f);
            main.startSizeZ = new ParticleSystem.MinMaxCurve(0.1f, 0.45f);
            main.startRotation3D = true;
            main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1.8f; // Heavy — rocks fall fast
            main.loop = false;
            main.playOnAwake = false;

            // Varied stone colors: greys, browns, tans
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.55f, 0.50f, 0.42f, 1f),  // Light stone
                new Color(0.35f, 0.30f, 0.25f, 1f)   // Dark stone
            );

            // ── Emission: manual only ──
            var emission = ps.emission;
            emission.enabled = false;

            // ── Shape: cone bursting upward and outward ──
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 50f;
            shape.radius = 1.5f;
            shape.position = new Vector3(0f, buildingHeight * 0.5f, 0f);

            // ── Rotation over lifetime: tumble in all axes ──
            var rotOverLife = ps.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.separateAxes = true;
            rotOverLife.x = new ParticleSystem.MinMaxCurve(-3f, 3f);
            rotOverLife.y = new ParticleSystem.MinMaxCurve(-3f, 3f);
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-3f, 3f);

            // ── Collision: bounce off ground (approximated by stopping at Y=0) ──
            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.bounce = 0.2f;
            collision.dampen = 0.4f;
            collision.lifetimeLoss = 0.3f;

            // ── Renderer: use mesh cubes for solid rock look ──
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = CreateDebrisMesh();
            renderer.material = GetDebrisMaterial();

            return ps;
        }

        /// <summary>
        /// Create a simple cube mesh for debris particles.
        /// </summary>
        private static Mesh _debrisMesh;
        private static Mesh CreateDebrisMesh()
        {
            if (_debrisMesh != null) return _debrisMesh;

            // Use a primitive cube mesh
            var tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _debrisMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tempCube);
            return _debrisMesh;
        }
    }
}
