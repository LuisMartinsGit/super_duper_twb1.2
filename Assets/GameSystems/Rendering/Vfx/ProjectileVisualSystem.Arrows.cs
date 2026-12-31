// ProjectileVisualSystem.Arrows.cs
// Arrows, and the light on the shots that have some (docs/Design/
// Art_Direction.md § 6.9).
//
// An arrow has to be seen from the farthest the camera goes, where it is thinner
// than a pixel: its shader draws it thicker and longer the farther away it is, with
// a dark line round it. The sun's shadow map knows nothing of that, and one of its
// texels is as wide as a man: so an arrow throws no shadow there. A thin streak is
// laid on the ground where its shadow falls, hardly wider than the arrow.
//
// An ordinary arrow has no trail and no light. Those shot with a skill have both
// (SkillShot says which), and so has what the engines of the Siege Yard and the
// cannon on a wall shoot. A trail stays in the air when its arrow is gone.

using UnityEngine;
using UnityEngine.Rendering;
using Unity.Entities;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    public partial class ProjectileVisualSystem
    {
        /// <summary>After SkillShot's: it came out of an engine of the Siege Yard, or of the cannon on a wall.</summary>
        private const byte EngineShot = UnitSkillVfx.FromEngine;

        private static ProjectileVisualSystemConfig _cfg;
        private static ProjectileVisualSystemConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<ProjectileVisualSystemConfig>());

        private GameObject _boltTemplate;       // a crossbow's
        private Mesh _ballistaBolt;             // made in code (BallistaBoltVisual)
        private Light _sun;
        private float _sunAgain;
        private static Gradient _fades;
        private static AnimationCurve _narrows;

        // What every arrow of a frame asks: where the sun comes from, and how far away the camera is.
        private Vector3 _sunWay, _eye, _look;
        private float _spread;

        /// <summary>An arrow as its mesh is, half its length and half its shaft in metres; and what its paint makes of that
        /// from afar (TWBArrow.shader).</summary>
        private struct Stick
        {
            public float Long, Thick, Thin;
            public Vector2 Grows;
        }

        private Stick _ofArrow, _ofBolt, _ofBallista;
        private static readonly int ShaftId = Shader.PropertyToID("_Shaft"), ThinId = Shader.PropertyToID("_Thin"), LongId = Shader.PropertyToID("_Long");

        private static Stick Measure(Mesh mesh, Material paint)
            => mesh == null || paint == null || !paint.HasProperty(ShaftId) ? default
                : new Stick { Long = mesh.bounds.extents.z, Thick = paint.GetFloat(ShaftId), Thin = paint.GetFloat(ThinId), Grows = paint.GetVector(LongId) };

        /// <summary>Its length is 0 for what is no arrow.</summary>
        private Stick StickOf(GameObject template)
            => template == _arrowTemplate ? _ofArrow : template == _boltTemplate ? _ofBolt : template == _ballistaBoltTemplate ? _ofBallista : default;

        private bool IsArrow(GameObject template) => template != null && (template == _arrowTemplate || template == _boltTemplate);

        /// <summary>Shot flat by a man: out of a crossbow. What a building shoots flies as flat, and a shower's arrows fall as
        /// straight: those are a bow's.</summary>
        private bool FromACrossbow(Entity shot)
        {
            var arrow = _em.GetComponentData<ArrowProjectile>(shot);
            if (arrow.IsParabolic || (arrow.Shooter != Entity.Null && _em.Exists(arrow.Shooter) && _em.HasComponent<BuildingTag>(arrow.Shooter))) return false;
            return !_em.HasComponent<SkillShot>(shot) || _em.GetComponentData<SkillShot>(shot).Kind != SkillShot.Shower;
        }

        private GameObject _slingTemplate;      // the stone from a Worker's sling

        /// <summary>A Worker shoots with nothing else (Desert Trials, docs/Design/Age_1_Runai.md § 7.1).</summary>
        private bool FromASling(Entity shot)
        {
            var shooter = _em.GetComponentData<ArrowProjectile>(shot).Shooter;
            return shooter != Entity.Null && _em.Exists(shooter) && _em.HasComponent<WorkerTag>(shooter);
        }

        /// <summary>A slung stone in flight: it turns, and from afar it is drawn larger. It has no light and no trail: it is
        /// no skill.</summary>
        private void Slung(PooledVisual stone, Vector3 at)
        {
            stone.Go.transform.position = at;
            stone.Go.transform.localScale = stone.RestScale * Mathf.Max(1f, Cfg.slingSeen * SeenHigh(at) / Cfg.slingStone);
            SiegeStoneFx.Tumble(stone.Go, Time.deltaTime);
        }

        private static ProjectileVisualSystemConfig.Shine Of(byte kind) => kind switch
        {
            SkillShot.Double => Cfg.doubleShot,
            SkillShot.Shower => Cfg.shower,
            SkillShot.Charged => Cfg.charged,
            SkillShot.Volley => Cfg.volley,
            SkillShot.Ranging => Cfg.ranging,
            _ => Cfg.engine,
        };

        private GameObject CreateArrowTemplate(string title, Mesh mesh, Material paint)
        {
            var root = new GameObject(title);
            root.SetActive(false);
            DontDestroyOnLoad(root);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = root.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            AddTrail(root);
            return root;
        }

        /// <summary>The trail of a shot that shines; off until one does.</summary>
        private static void AddTrail(GameObject root)
        {
            if (root == null) return;
            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Cfg.trail;
            trail.minVertexDistance = 0.35f;
            trail.autodestruct = false;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.textureMode = LineTextureMode.Stretch;
            trail.enabled = false;
        }

        /// <summary>It has just left the bow: is it one that shines?</summary>
        private void Dress(PooledVisual shot, Entity entity, bool fromEngine)
        {
            shot.Kind = _em.HasComponent<SkillShot>(entity) ? _em.GetComponentData<SkillShot>(entity).Kind : fromEngine ? EngineShot : (byte)0;
            shot.Reach = _em.HasComponent<AOEProjectile>(entity) ? _em.GetComponentData<AOEProjectile>(entity).Radius : 0f;
            shot.Own = Mathf.Repeat(entity.Index * 0.6180340f, 1f);
            shot.Last = shot.From = shot.Go.transform.position;
            shot.Way = shot.Go.transform.forward;
            shot.Hidden = false;
            if (shot.Kind == 0) return;

            var shine = Of(shot.Kind);
            if (shot.Trail != null)
            {
                shot.Trail.sharedMaterial = Cfg.trail;
                shot.Trail.time = shine.seconds;
                shot.Trail.widthCurve = _narrows ??= AnimationCurve.Linear(0f, 1f, 1f, 0.15f);
                shot.Trail.widthMultiplier = shine.width;
                shot.Trail.colorGradient = _fades ??= Fades();
                shot.Trail.Clear();
                shot.Trail.enabled = shine.seconds > 0f;
            }
            if (shot.Kind != SkillShot.Charged) { if (UnitSkillVfx.InSight(shot.Last)) UnitSkillVfx.Loosed(shot.Kind, FeetOf(entity, shot.Last), shot.Way); return; }

            // The lance is its light. It goes through several men: the simulation shoots one at each of them, all along one
            // line, and only the one that flies farthest is to be seen.
            if (shot.Go.TryGetComponent<MeshRenderer>(out var mesh)) mesh.enabled = false;
            var shooter = _em.GetComponentData<ArrowProjectile>(entity).Shooter;
            float far = Reach(entity);
            foreach (var kv in _visuals)
            {
                var other = kv.Value;
                if (other == null || other == shot || other.Kind != SkillShot.Charged || !_em.Exists(kv.Key) || !_em.HasComponent<ArrowProjectile>(kv.Key)
                    || _em.GetComponentData<ArrowProjectile>(kv.Key).Shooter != shooter || (other.Last - shot.Last).sqrMagnitude > 9f) continue;
                var less = Reach(kv.Key) < far ? other : shot;
                less.Hidden = true;
                if (less.Trail != null) { less.Trail.Clear(); less.Trail.enabled = false; }
                if (less == shot) return;
            }
            if (UnitSkillVfx.InSight(shot.Last)) UnitSkillVfx.Loosed(shot.Kind, FeetOf(entity, shot.Last), shot.Way);
        }

        /// <summary>Where the one who shot it stands. (The simulation lets a shot leave from the middle of him.)</summary>
        private Vector3 FeetOf(Entity shot, Vector3 at)
        {
            if (_em.HasComponent<ArrowProjectile>(shot))
            {
                var shooter = _em.GetComponentData<ArrowProjectile>(shot).Shooter;
                if (shooter != Entity.Null && EntityViewManager.Instance != null && EntityViewManager.Instance.TryGetView(shooter, out var view) && view != null)
                    return view.transform.position;
            }
            return new Vector3(at.x, TerrainUtility.GetHeight(at.x, at.z), at.z);
        }

        private float Reach(Entity shot)
        {
            if (!_em.HasComponent<Projectile>(shot)) return 0f;
            var p = _em.GetComponentData<Projectile>(shot);
            return Unity.Mathematics.math.distancesq(p.Start, p.End);
        }

        private static Gradient Fades()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.55f, 0.35f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        /// <summary>It has landed: what breaks there. (Its trail stays, ArrowTrailTiers.BeginFade.)</summary>
        private static void Lands(PooledVisual shot)
        {
            if (shot.Kind != 0 && UnitSkillVfx.InSight(shot.Last)) UnitSkillVfx.Landed(shot.Kind, shot.Last, shot.Way, shot.Reach);
            shot.Kind = 0;
        }

        // ─── Every frame ──────────────────────────────────────────────────

        private void LookAround()
        {
            if (_sun == null && Time.unscaledTime >= _sunAgain)
            {
                _sunAgain = Time.unscaledTime + 2f;         // where there is none, it is not looked for in every frame
                _sun = RenderSettings.sun;
                if (_sun == null)
                    foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                        if (light.type == LightType.Directional) { _sun = light; break; }
            }
            _sunWay = _sun != null ? _sun.transform.forward : Vector3.down;
            if (_sunWay.y > -0.25f) { _sunWay.y = -0.25f; _sunWay.Normalize(); }        // a low sun would throw them across the map
            var camera = PresentationState.GameplayCamera;
            if (camera == null) { _spread = 0f; return; }
            _eye = camera.transform.position;
            _look = camera.transform.forward;
            _spread = 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            _ofArrow = Measure(Cfg.arrow, Cfg.arrowPaint);
            _ofBolt = Measure(Cfg.bolt, Cfg.boltPaint);
            _ofBallista = Measure(_ballistaBolt, Cfg.ballistaPaint);
        }

        /// <summary>So many metres of the world fit into the picture, from top to bottom, where that is.</summary>
        private float SeenHigh(Vector3 at) => Mathf.Max(1f, Vector3.Dot(at - _eye, _look)) * _spread;

        /// <summary>The streak below an arrow, where the sun throws its shadow.</summary>
        private void Streak(Vector3 at, Vector3 way, float scale, in Stick stick)
        {
            var cfg = Cfg;
            float above = at.y - TerrainUtility.GetHeight(at.x, at.z);
            if (above <= 0f || above >= cfg.shadowFades || !ProceduralRigCulling.Visible(at, 8f)) return;
            // As thick, and as long, as the shader draws it.
            float half = Mathf.Max(stick.Thick * scale, stick.Thin * SeenHigh(at));
            float reach = stick.Long * scale * (1f + Mathf.Min(stick.Grows.y, stick.Grows.x * (half / (stick.Thick * scale) - 1f)));
            Vector3 head = OnGround(at + way * reach, above), tail = OnGround(at - way * reach, above);
            Vector3 along = head - tail;
            float length = along.magnitude;
            if (length < 0.02f) { along = Vector3.forward * 0.02f; length = 0.02f; }
            float most = 5f * reach;                // a low sun draws it out
            if (length > most) { along *= most / length; length = most; }
            Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
            float wide = Mathf.Max(cfg.shadowWidth, cfg.shadowTimes * 2f * half);
            var place = new Matrix4x4();
            place.SetColumn(0, side * wide);
            place.SetColumn(1, Vector3.Cross(along, side).normalized);
            place.SetColumn(2, along + along * (wide / length));
            Vector3 middle = (head + tail) * 0.5f;
            place.SetColumn(3, new Vector4(middle.x, middle.y, middle.z, 1f));
            SkillLight.AddStreak(place, 1f - above / cfg.shadowFades);
        }

        private Vector3 OnGround(Vector3 at, float above)
        {
            Vector3 q = at + _sunWay * (above / -_sunWay.y);
            q.y = TerrainUtility.GetHeight(q.x, q.z) + 0.03f;
            return q;
        }

        /// <summary>The light of a shot that has some, where it is now.</summary>
        private void Shines(PooledVisual shot, Vector3 at, Quaternion turned)
        {
            bool seen = !shot.Hidden && UnitSkillVfx.InSight(at);
            var shine = Of(shot.Kind);
            float wider = Mathf.Max(1f, SeenHigh(at) / Mathf.Max(1f, Cfg.seenFrom)), flown = (at - shot.From).magnitude;
            bool left = flown > InTheBow;
            if (shot.Trail != null)
            {
                shot.Trail.widthMultiplier = shine.width * wider;
                shot.Trail.forceRenderingOff = !seen;
                if (!left || !shot.Trail.emitting) { shot.Trail.Clear(); shot.Trail.emitting = left; }      // from the bow on
            }
            if (!seen || !left) return;
            if (shot.Kind == SkillShot.Charged)
            {
                float drawn = Drawn(flown, LanceBehind * wider);
                SkillLight.Add(SkillShape.Lance, Matrix4x4.TRS(at, turned * Quaternion.Euler(0f, 0f, Time.time * 720f), new Vector3(wider, wider, wider * drawn)), 0f, shine.strength, shot.Own);
                SkillLight.Add(SkillShape.Glow, Matrix4x4.TRS(at, turned, new Vector3(shine.glow.x * wider, shine.glow.y * wider, shine.glow.z * wider * drawn)), 0f, shine.strength, shot.Own);
                return;
            }
            // A stone turns as it flies; the light about it does not.
            var along = shot.Way.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(shot.Way) : turned;
            bool stone = IsStone(shot.Template);
            float back = stone ? Cfg.stoneTail * shine.glow.z : 0f, grown = Drawn(flown, back + GlowBehind * shine.glow.z);      // it streams back from a stone
            SkillLight.Add(SkillShape.Glow, Matrix4x4.TRS(at - along * Vector3.forward * (back * grown), along, new Vector3(shine.glow.x * wider, shine.glow.y * wider, shine.glow.z * grown)), 0f, shine.strength, shot.Own);
            if (stone) SkillLight.Add(SkillShape.Orb, Matrix4x4.TRS(at, along, Vector3.one * (Cfg.stoneLight * wider)), 0f, shine.strength, shot.Own);
        }

        private const float InTheBow = 0.45f;                              // metres from the middle of the man who shoots
        private const float LanceBehind = 1.45f, GlowBehind = 0.74f;       // metres those two meshes reach back from their middle

        /// <summary>How much of a light that reaches so far back there is room for, 0..1: it comes out of the bow with its
        /// shot, and never stands behind the shooter.</summary>
        private static float Drawn(float flown, float behind) => Mathf.Clamp01(flown / Mathf.Max(0.1f, behind));

        /// <summary>The engine of the Siege Yard that shot this one; null when it was somebody else.</summary>
        private AetherEngine EngineOf(Entity shot)
        {
            if (!_em.HasComponent<ArrowProjectile>(shot)) return null;
            var shooter = _em.GetComponentData<ArrowProjectile>(shot).Shooter;
            return shooter != Entity.Null && EntityViewManager.Instance != null && EntityViewManager.Instance.TryGetView(shooter, out var view) && view != null
                && view.TryGetComponent<AetherEngine>(out var engine) ? engine : null;
        }

        /// <summary>The trails' and the arrows' materials, for the loading screen to draw once (EffectWarmUp).</summary>
        internal static void WarmUp(System.Collections.Generic.List<Material> meshed)
        {
            var cfg = Cfg;
            if (cfg == null) return;
            meshed.Add(cfg.arrowPaint);
            meshed.Add(cfg.boltPaint);
            meshed.Add(cfg.ballistaPaint);
            meshed.Add(cfg.trail);
        }
    }
}
