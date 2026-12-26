// Spawns and syncs visual GameObjects for arrow and laser projectile entities.
// Separate from PresentationSpawnSystem because projectiles:
// - Fly through the air (no terrain height snapping)
// - Are short-lived (~0.8s)
// - Don't need colliders or selection support

using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Transforms;

namespace TheWaningBorder.Rendering
{
    public partial class ProjectileVisualSystem : MonoBehaviour
    {
        private Unity.Entities.World _world;
        private EntityManager _em;
        private EntityQuery _projectileQuery;

        // Track spawned visuals. A null value = an entity deliberately given no
        // visual (catapult shots), remembered so the check does not repeat.
        private readonly Dictionary<Entity, PooledVisual> _visuals = new();
        private readonly List<Entity> _toRemove = new();

        // ── Pooling (2026-09-25) ──────────────────────────────────────────
        // Every arrow was an Instantiate on spawn and a Destroy ~0.8 s later,
        // every impact the same — a late-game volley is hundreds of each per
        // second, and both are among the most expensive calls Unity has.
        // Visuals are now recycled per template.
        private sealed class PooledVisual
        {
            public GameObject Go;
            public GameObject Template;
            public TrailRenderer Trail;   // cached: was a GetComponentInChildren per spawn
            public Vector3 RestScale;
            // The light on it (ProjectileVisualSystem.Arrows.cs).
            public byte Kind;             // SkillShot's, or EngineShot; 0: it has none
            public float Own;
            public Vector3 Last, Way;     // where it was a frame ago, and which way it flies
            public Vector3 From;          // where it left the bow
            public float Reach;           // metres round it that it hurts where it lands
            public bool Hidden;
        }

        private readonly Dictionary<GameObject, Stack<PooledVisual>> _pools = new();

        private struct PendingImpact { public PooledVisual Visual; public float ReturnAt; }
        private readonly List<PendingImpact> _liveImpacts = new();
        /// <summary>How long an impact plays before it is recycled (it was
        /// Destroy(impact, 3f)).</summary>
        private const float ImpactLifetime = 3f;

        private PooledVisual Rent(GameObject template)
        {
            if (_pools.TryGetValue(template, out var stack))
            {
                while (stack.Count > 0)
                {
                    var v = stack.Pop();
                    if (v.Go != null) return v;
                }
            }
            var go = Instantiate(template);
            return new PooledVisual
            {
                Go = go,
                Template = template,
                Trail = go.GetComponentInChildren<TrailRenderer>(true),
                RestScale = go.transform.localScale,
            };
        }

        private void Return(PooledVisual v)
        {
            if (v == null || v.Go == null) return;
            v.Go.SetActive(false);
            v.Go.transform.localScale = v.RestScale;
            if (!_pools.TryGetValue(v.Template, out var stack))
                _pools[v.Template] = stack = new Stack<PooledVisual>();
            stack.Push(v);
        }

        // Prefab templates (procedural fallback + authored MagicArsenal wrappers).
        private GameObject _arrowTemplate;
        // The ballista's large procedural bolt (2026-09-29).
        private GameObject _ballistaBoltTemplate;
        private GameObject _laserTemplate;        // generic laser (e.g. tower beams)
        private GameObject _veilstingerTemplate;  // arcane-purple SMALL missile, arcs in
        private GameObject _godsplinterTemplate;  // arcane-purple MEGA missile, straight beam
        private GameObject _impactTemplate;       // tiny arcane explosion, spawned on Veilstinger hit
        private GameObject _fireballTemplate;     // Synty catapult fire FX, scaled way down (Feraldis Firethrower)
        // A lobbed siege stone and its burst (SiegeStoneFx, decision 118).
        private GameObject _stoneTemplate;
        private GameObject _stoneImpactTemplate;
        private GameObject _ballTemplate;                   // the cannon on a wall
        private GameObject _cannonTemplate;                 // the Siege Yard's: a ball of light
        private GameObject _loadTemplate;                   // the Siege Yard's Catapult: what lies on its arm

        /// <summary>A stone or a cannon's ball: it bursts where it lands, and does not point along its flight.</summary>
        private bool IsStone(GameObject template) => template != null && (template == _stoneTemplate || template == _ballTemplate || template == _cannonTemplate || template == _loadTemplate);

        /// <summary>Was this shot fired by a machine on a wall?</summary>
        private bool FromAWall(Entity shot)
        {
            if (!_em.HasComponent<ArrowProjectile>(shot)) return false;
            var shooter = _em.GetComponentData<ArrowProjectile>(shot).Shooter;
            return shooter != Entity.Null && _em.Exists(shooter) && _em.HasComponent<EmplacedEngineTag>(shooter);
        }
        /// <summary>How long a landed stone's smoke is left to thin out.</summary>
        private const float StoneSmokeSeconds = 3f;
        /// <summary>How long a stone's burst plays before it is recycled.</summary>
        private const float StoneImpactSeconds = 5f;

        /// <summary>Scale applied to the Synty catapult shot effect when it is
        /// reused as a Firethrower fireball. The authored effect is a siege
        /// boulder; the Firethrower hurls something a man can throw.</summary>
        private const float FirethrowerFxScale = 0.22f;

        // Tracks which projectile visuals should spawn an impact VFX when they
        // die, and at what visual scale. Set at spawn time so we don't have to
        // ask the ECS world after the entity is already destroyed. Scale 1
        // matches the authored Veilstinger impact size; siege shots (Godsplinter)
        // scale up so the blast visually reads as a wide-radius AOE.
        private readonly Dictionary<Entity, float> _impactScales = new();


        void Awake()
        {
            _arrowTemplate       = CreateArrowTemplate("ArrowTemplate", Cfg.arrow, Cfg.arrowPaint);
            _boltTemplate        = CreateArrowTemplate("BoltTemplate", Cfg.bolt, Cfg.boltPaint);
            _ballistaBolt = BallistaBoltVisual.BuildMesh();
            _ballistaBoltTemplate = CreateArrowTemplate("BallistaBoltTemplate", _ballistaBolt, Cfg.ballistaPaint);
            _veilstingerTemplate = LoadAuthoredTemplate("Prefabs/Border/Effects/VeilstingerLaser", "VeilstingerTemplate");
            _godsplinterTemplate = LoadAuthoredTemplate("Prefabs/Border/Effects/GodsplinterLaser", "GodsplinterTemplate");
            _impactTemplate      = LoadAuthoredTemplate("Prefabs/Border/Effects/VeilstingerImpact", "VeilstingerImpactTemplate");
            // Feraldis Firethrower reuses the Synty catapult fire effect.
            _fireballTemplate    = LoadAuthoredTemplate("Prefabs/Effects/FX_CatapultShot", "FirethrowerFxTemplate");
            SiegeStoneFx.Build(out _stoneTemplate, out _stoneImpactTemplate);
            _ballTemplate = SiegeStoneFx.Ball(_stoneTemplate);
            _cannonTemplate = SiegeStoneFx.Aether(_ballTemplate, Cfg.cannonPaint, Cfg.cannonBall);
            _loadTemplate = SiegeStoneFx.Load(_stoneTemplate);
            AddTrail(_ballTemplate);
            AddTrail(_cannonTemplate);
            AddTrail(_loadTemplate);
            // Generic laser falls back to the Veilstinger missile if present,
            // else to the procedural cylinder. Anything that still tags itself
            // LaserProjectileTag without a more-specific tag (e.g. building
            // turrets) gets a sensible arcane look rather than the old cylinder.
            _laserTemplate = _veilstingerTemplate != null
                ? _veilstingerTemplate
                : CreateLaserTemplate();
        }

        /// <summary>
        /// Load an authored prefab from Resources and keep an inactive scene
        /// instance as the template. Returns null if the resource isn't found —
        /// callers decide whether to fall back to a procedural template.
        /// </summary>
        private GameObject LoadAuthoredTemplate(string resourcePath, string templateName)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return null;

            var template = Instantiate(prefab);
            template.name = templateName;
            template.SetActive(false);
            DontDestroyOnLoad(template);
            return template;
        }

        void Start()
        {
            // A new match brings a new FactionResearchState, so a tier cached
            // from the last one would have an upgraded army firing on turn
            // one — and the stale event subscription would never fire again.
            ArrowTrailTiers.Reset();

            _world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (_world != null && _world.IsCreated)
            {
                _em = _world.EntityManager;
                _projectileQuery = _em.CreateEntityQuery(
                    ComponentType.ReadOnly<ArrowProjectile>(),
                    ComponentType.ReadOnly<LocalTransform>()
                );
            }
        }

        void LateUpdate()
        {
            if (_world == null || !_world.IsCreated) return;

            LookAround();
            CleanupDestroyed();
            RecycleFinishedImpacts();

            // ONE snapshot for spawn + sync — the query was copied twice.
            if (_projectileQuery == null) return;
            var entities = _projectileQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
            var transforms = _projectileQuery.ToComponentDataArray<LocalTransform>(Unity.Collections.Allocator.Temp);
            SpawnMissing(entities, transforms);
            SyncTransforms(entities, transforms);
            entities.Dispose();
            transforms.Dispose();
        }

        private void RecycleFinishedImpacts()
        {
            if (_liveImpacts.Count == 0) return;
            float now = Time.time;
            for (int i = _liveImpacts.Count - 1; i >= 0; i--)
            {
                if (now < _liveImpacts[i].ReturnAt) continue;
                Return(_liveImpacts[i].Visual);
                _liveImpacts[i] = _liveImpacts[_liveImpacts.Count - 1];
                _liveImpacts.RemoveAt(_liveImpacts.Count - 1);
            }
        }

        private void CleanupDestroyed()
        {
            _toRemove.Clear();

            foreach (var kvp in _visuals)
            {
                if (!_em.Exists(kvp.Key))
                    _toRemove.Add(kvp.Key);
            }

            foreach (var entity in _toRemove)
            {
                if (_visuals.TryGetValue(entity, out var pv))
                {
                    var go = pv?.Go;
                    bool shone = pv != null && pv.Kind != 0;
                    if (go != null) Lands(pv);
                    // Spawn impact VFX at projectile death — Veilstinger gets a
                    // tiny arcane pop at scale 1; Godsplinter shells reuse the
                    // same prefab scaled up so the explosion visually covers
                    // the full AOE radius (see _impactScales). The prefab plays
                    // its own particle/audio one-shot and self-destroys via its
                    // ParticleSystem lifetimes.
                    if (_impactScales.TryGetValue(entity, out var impactScale)
                        && _impactTemplate != null && go != null)
                    {
                        var impact = Rent(_impactTemplate);
                        impact.Go.transform.SetPositionAndRotation(go.transform.position, Quaternion.identity);
                        if (impactScale > 0f && !Mathf.Approximately(impactScale, 1f))
                            impact.Go.transform.localScale = Vector3.one * impactScale;
                        impact.Go.SetActive(true);
                        // Hand the impact ~3 s to play out then recycle it.
                        _liveImpacts.Add(new PendingImpact { Visual = impact, ReturnAt = Time.time + ImpactLifetime });
                    }

                    // A SIEGE STONE BURSTS WHERE IT WAS LAST SEEN, the frame its
                    // projectile died — the same frame the blast's damage landed.
                    // One that shone has burst in light (Lands).
                    if (pv != null && go != null && IsStone(pv.Template))
                    {
                        if (_stoneImpactTemplate != null && !shone)
                        {
                            var burst = Rent(_stoneImpactTemplate);
                            burst.Go.transform.SetPositionAndRotation(go.transform.position, Quaternion.identity);
                            burst.Go.SetActive(true);
                            SiegeStoneFx.Burst(burst.Go);
                            _liveImpacts.Add(new PendingImpact { Visual = burst, ReturnAt = Time.time + StoneImpactSeconds });
                        }
                        SiegeStoneFx.Land(go);
                        if (pv.Trail != null) pv.Trail.emitting = false;
                        TheWaningBorder.Audio.GameSounds.PlayAt(TheWaningBorder.Audio.Sfx.StoneImpact, go.transform.position);
                        _liveImpacts.Add(new PendingImpact { Visual = pv, ReturnAt = Time.time + StoneSmokeSeconds });
                        _visuals.Remove(entity);
                        _impactScales.Remove(entity);
                        continue;
                    }

                    // An arrow that landed keeps its trails and tip alive long
                    // enough to fade where it stopped, instead of vanishing.
                    // It stays out of the pool meanwhile, so the archer's next
                    // shot (even while this one is still fading) rents a
                    // different visual.
                    float fade = pv != null && IsArrow(pv.Template) ? ArrowTrailTiers.BeginFade(go) : 0f;
                    if (fade > 0f)
                        _liveImpacts.Add(new PendingImpact { Visual = pv, ReturnAt = Time.time + fade });
                    else
                        Return(pv);
                }
                _visuals.Remove(entity);
                _impactScales.Remove(entity);
            }
        }

        private void SpawnMissing(Unity.Collections.NativeArray<Entity> entities,
            Unity.Collections.NativeArray<LocalTransform> transforms)
        {

            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (_visuals.ContainsKey(entity)) continue;

                // Template priority: specific (Godsplinter / Veilstinger) wins
                // over generic LaserProjectileTag, which wins over the default
                // arrow. Specific tags also opt the visual in for the impact-VFX
                // spawn on death, with a per-projectile scale.
                GameObject template;
                float impactScale = 0f; // 0 = no impact

                bool bolt = _em.HasComponent<BallistaBoltTag>(entity) && _ballistaBoltTemplate != null;
                // LOBBED SIEGE STONES (catapult, trebuchet, Keep emplacement)
                // are drawn per entity: the stone on screen is the projectile
                // that carries the damage (decision 118).
                bool stone = !bolt && _stoneTemplate != null
                    && (_em.HasComponent<TrebuchetStoneTag>(entity) || _em.HasComponent<CatapultShotTag>(entity));
                var engine = stone ? EngineOf(entity) : null;

                if (bolt)
                {
                    template = _ballistaBoltTemplate;
                }
                else if (stone)
                {
                    var own = FromAWall(entity) ? _ballTemplate : engine == null ? null : engine.shootsBalls ? _cannonTemplate : _loadTemplate;
                    template = own != null ? own : _stoneTemplate;
                }
                else if (_em.HasComponent<FirethrowerShotTag>(entity) && _fireballTemplate != null)
                {
                    // Feraldis Firethrower: the Synty catapult fire effect, way
                    // down in scale — a hurled fireball, not a boulder.
                    template = _fireballTemplate;
                }
                else if (_em.HasComponent<GodsplinterProjectileTag>(entity) && _godsplinterTemplate != null)
                {
                    template = _godsplinterTemplate;
                    // Scale the impact VFX to match the AOEProjectile.Radius so
                    // the blast visually covers the full splash zone. The base
                    // Veilstinger-impact prefab reads as roughly a 1.5 m pop,
                    // so AOE-radius / 1.5 gives a visual that fills the radius.
                    const float VeilstingerImpactBaseSize = 1.5f;
                    float aoeR = _em.HasComponent<AOEProjectile>(entity)
                        ? _em.GetComponentData<AOEProjectile>(entity).Radius
                        : 6f;
                    impactScale = Mathf.Max(1f, aoeR / VeilstingerImpactBaseSize);
                }
                else if (_em.HasComponent<VeilstingerProjectileTag>(entity) && _veilstingerTemplate != null)
                {
                    template = _veilstingerTemplate;
                    impactScale = 1f;
                }
                else if (_em.HasComponent<LaserProjectileTag>(entity))
                {
                    template = _laserTemplate;
                }
                else
                {
                    template = FromACrossbow(entity) ? _boltTemplate : _arrowTemplate;
                }
                bool isPlainArrow = IsArrow(template);

                // Pooled; placed BEFORE activation so a recycled trail or
                // particle system never samples its previous position. (The
                // per-spawn name was a string allocation per arrow — debug
                // naming only, dropped.)
                var pooled = Rent(template);
                var go = pooled.Go;
                if (isPlainArrow) ArrowTrailTiers.ResetAfterFade(go);   // meshes hidden by a previous landing
                go.transform.SetPositionAndRotation((Vector3)transforms[i].Position, transforms[i].Rotation);
                go.SetActive(true);

                // A trail sampled before the reposition would streak from the
                // template's origin (or its last flight) to the spawn point on
                // the first frame. ArrowTrailTiers.Apply clears it again for
                // the same reason, so an authored template that carries its
                // own trail is still handled here.
                var spawnTrail = pooled.Trail;
                if (spawnTrail != null) spawnTrail.Clear();
                if (stone) SiegeStoneFx.Launch(go);
                if (template == _loadTemplate) SiegeStoneFx.Lay(go, engine.Load);

                // The sound of the shot (docs/Design/Sound_Effects.md).
                var shot = stone && (template == _ballTemplate || template == _cannonTemplate) ? TheWaningBorder.Audio.Sfx.StoneImpact      // a cannon goes off
                         : stone ? TheWaningBorder.Audio.Sfx.StoneShot
                         : bolt ? TheWaningBorder.Audio.Sfx.BoltShot
                         : isPlainArrow ? TheWaningBorder.Audio.Sfx.ArrowShot
                         : TheWaningBorder.Audio.Sfx.CrystalShot;
                TheWaningBorder.Audio.GameSounds.PlayAt(shot, go.transform.position);

                // A plain arrow whatever the tier: no trail and no effect for a
                // head (developer, 2026-11-25: no effects on normal attacks).
                if (isPlainArrow) ArrowTrailTiers.ApplyArrow(go, spawnTrail, ArrowTrailTier.None);
                if (isPlainArrow || stone)
                {
                    // One shot with a skill, or by an engine of Alanthor, shines.
                    Dress(pooled, entity, engine != null || template == _ballTemplate);
                    // Dressed for this flight; now hide the trail for the
                    // spawn frame so the jump back to the bow draws nothing.
                    if (isPlainArrow) ArrowTrailTiers.HideForOneFrame(go, spawnTrail);
                    else if (spawnTrail != null) { spawnTrail.Clear(); spawnTrail.emitting = true; }
                }
                if (bolt) go.transform.localScale = Vector3.one;
                // What hits like an engine's shot is larger.
                if (isPlainArrow && _em.HasComponent<Projectile>(entity)
                    && _em.GetComponentData<Projectile>(entity).DmgType == DamageType.Siege)
                    go.transform.localScale = Vector3.one * Cfg.siegeScale;

                // Godsplinter shells are massive siege ordnance — scale 2× over
                // the base Veilstinger-derived missile template so they read as
                // distinct, threatening artillery rounds in flight.
                if (template == _godsplinterTemplate)
                {
                    go.transform.localScale = Vector3.one * 2.0f;
                }

                // Firethrower fireballs are the catapult FX at a fraction of
                // its authored size.
                if (template == _fireballTemplate)
                {
                    go.transform.localScale = Vector3.one * FirethrowerFxScale;
                }


                _visuals[entity] = pooled;
                if (impactScale > 0f) _impactScales[entity] = impactScale;
            }
        }

        private void SyncTransforms(Unity.Collections.NativeArray<Entity> entities,
            Unity.Collections.NativeArray<LocalTransform> transforms)
        {
            for (int i = 0; i < entities.Length; i++)
            {
                if (_visuals.TryGetValue(entities[i], out var pv) && pv != null && pv.Go != null)
                {
                    // Direct position sync — NO terrain height snapping
                    Vector3 at = transforms[i].Position;
                    if ((at - pv.Last).sqrMagnitude > 1e-4f) { pv.Way = (at - pv.Last).normalized; pv.Last = at; }
                    if (IsStone(pv.Template))
                    {
                        // A stone tumbles; it does not point along its flight.
                        pv.Go.transform.position = at;
                        SiegeStoneFx.Tumble(pv.Go, Time.deltaTime);
                        if (pv.Kind != 0) Shines(pv, at, Quaternion.identity);
                        continue;
                    }
                    pv.Go.transform.SetPositionAndRotation(at, transforms[i].Rotation);
                    var stick = StickOf(pv.Template);
                    if (stick.Long > 0f && !pv.Hidden) Streak(at, pv.Go.transform.forward, pv.Go.transform.localScale.x, stick);
                    if (pv.Kind != 0) Shines(pv, at, transforms[i].Rotation);
                }
            }
        }

        /// <summary>
        /// Creates a laser beam visual: a thin glowing cylinder elongated along the Z axis
        /// with a bright purple/violet emission glow.
        /// </summary>
        private GameObject CreateLaserTemplate()
        {
            var root = new GameObject("LaserTemplate");
            root.SetActive(false);
            DontDestroyOnLoad(root);

            // Laser beam core (thick elongated cylinder along Z axis)
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "BeamCore";
            beam.transform.SetParent(root.transform);
            beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            beam.transform.localPosition = Vector3.zero;
            beam.transform.localScale = new Vector3(0.14f, 0.7f, 0.14f);

            var beamCol = beam.GetComponent<Collider>();
            if (beamCol != null) Destroy(beamCol);

            // Laser glow (larger transparent cylinder halo)
            var glow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            glow.name = "BeamGlow";
            glow.transform.SetParent(root.transform);
            glow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            glow.transform.localPosition = Vector3.zero;
            glow.transform.localScale = new Vector3(0.30f, 0.7f, 0.30f);

            var glowCol = glow.GetComponent<Collider>();
            if (glowCol != null) Destroy(glowCol);

            // Purple laser colors (bright, high-energy)
            var coreColor = new Color(0.85f, 0.35f, 1.0f);
            var emissionColor = new Color(0.70f, 0.25f, 0.90f);
            var glowColor = new Color(0.55f, 0.15f, 0.75f, 0.5f);

            // Core material: bright purple with strong emission
            var beamRenderer = beam.GetComponent<Renderer>();
            if (beamRenderer != null)
            {
                var mat = new Material(
                    Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = coreColor;
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emissionColor * 5f);
                }
                beamRenderer.material = mat;
            }

            // Glow material: semi-transparent purple halo
            var glowRenderer = glow.GetComponent<Renderer>();
            if (glowRenderer != null)
            {
                var mat = new Material(
                    Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = glowColor;

                // Enable transparency
                if (mat.HasProperty("_Surface"))
                {
                    mat.SetFloat("_Surface", 1f); // Transparent
                    mat.SetFloat("_Blend", 0f);
                    mat.SetOverrideTag("RenderType", "Transparent");
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.renderQueue = 3000;
                }

                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", emissionColor * 2f);
                }

                glowRenderer.material = mat;
            }

            // Tip glow point (bright sphere at front)
            var tipGlow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            tipGlow.name = "TipGlow";
            tipGlow.transform.SetParent(root.transform);
            tipGlow.transform.localPosition = new Vector3(0f, 0f, 0.45f);
            tipGlow.transform.localScale = Vector3.one * 0.18f;

            var tipCol = tipGlow.GetComponent<Collider>();
            if (tipCol != null) Destroy(tipCol);

            var tipRenderer = tipGlow.GetComponent<Renderer>();
            if (tipRenderer != null)
            {
                var mat = new Material(
                    Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                mat.color = new Color(0.95f, 0.70f, 1.0f); // Bright white-lavender
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", new Color(0.90f, 0.50f, 1.0f) * 6f);
                }
                tipRenderer.material = mat;
            }

            return root;
        }

        void OnDestroy()
        {
            // Clean up all visuals
            foreach (var kvp in _visuals)
            {
                if (kvp.Value?.Go != null) Destroy(kvp.Value.Go);
            }
            _visuals.Clear();
            foreach (var li in _liveImpacts)
                if (li.Visual?.Go != null) Destroy(li.Visual.Go);
            _liveImpacts.Clear();
            foreach (var stack in _pools.Values)
                foreach (var v in stack)
                    if (v.Go != null) Destroy(v.Go);
            _pools.Clear();

            // The templates live outside the scene: nobody else takes them away.
            foreach (var template in new[] { _arrowTemplate, _boltTemplate, _ballistaBoltTemplate, _laserTemplate, _veilstingerTemplate, _godsplinterTemplate,
                         _impactTemplate, _fireballTemplate, _stoneTemplate, _stoneImpactTemplate, _ballTemplate, _cannonTemplate, _loadTemplate })
                if (template != null) Destroy(template);
            if (_ballistaBolt != null) Destroy(_ballistaBolt);
        }
    }
}
