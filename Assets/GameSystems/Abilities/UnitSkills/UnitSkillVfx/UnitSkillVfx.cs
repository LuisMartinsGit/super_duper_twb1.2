// UnitSkillVfx.cs
// A small effect for every unit skill (developer, 2026-11-29: "I need unit
// skills to have a VFX. But nothing too strong or dramatic. There will be
// multiple instances on screen at once").
//
// WHAT EACH SKILL SHOWS
//   Charge, Galloping     dust kicked up behind the unit while it lasts
//   Shield Wall, Pavise,
//   Siege Screens         a thin pale ring at the feet when the guard comes up
//   Parry                 a glint at the chest when a blow is turned aside
//   Reckless Attack       a thin red ring the size of the sweep
//   Deploy Stakes         a puff of dust where the stake goes in
//   Double Shot           a glint at the bow on the double
//   Arrow Shower          a faint ring on the ground marking the patch, while it falls
//   Charged Shot          small glints gathering at the crossbow while it winds up
//   Ranging Shot          a glint over the engine when the aimed shot is loaded
//   Choreographed Volleys a glint over each bowman the volley reaches
// War Horn and the Full Gallop sprint keep the effects their ability cards
// already play (AbilityVfxPlayer).
//
// HOW IT STAYS CHEAP: there are no per-unit objects. Two particle systems for
// the whole match (dust puffs, glints), every dust or glint one to three
// particles emitted into them; a ring is a pooled ground decal (GroundDecals,
// so it follows slopes), at most a few dozen alive at once. The skill state is read a few
// times a second, per component, and an effect fires on the CHANGE (a skill
// coming up), never every frame for a state that simply holds.
//
// WHO SEES IT: your own and your allies' units always; another faction's only
// on ground in your sight.
//
// Presentation only: reads skill components, writes nothing the simulation
// reads. Colours, sizes and the overall strength are UnitSkillVfx.asset's.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.FogOfWar;

namespace TheWaningBorder.Rendering
{
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class UnitSkillVfx : SystemBase
    {
        private UnitSkillVfxConfig _cfg;
        private UnitSkillVfxConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<UnitSkillVfxConfig>());

        // One slot per watched state.
        private const int Charge = 0, ShieldWall = 1, Parry = 2, Reckless = 3, Stakes = 4, Screens = 5,
            Gallop = 6, Ranging = 7, Volleys = 8, DoubleShot = 9, Shower = 10, Pavise = 11, Charged = 12, Slots = 13;

        /// <summary>Units whose state was ON at the last look, and units that
        /// were looked at at all - an effect fires only for a unit that was
        /// seen OFF before, never for one met for the first time.</summary>
        private readonly HashSet<Entity>[] _on = new HashSet<Entity>[Slots];
        private readonly HashSet<Entity>[] _known = new HashSet<Entity>[Slots];
        private readonly HashSet<Entity>[] _onNext = new HashSet<Entity>[Slots];
        private readonly HashSet<Entity>[] _knownNext = new HashSet<Entity>[Slots];

        /// <summary>Editor probes: set to a ground point to play one of each
        /// effect there on the next look.</summary>
        public static float3? DebugDemoAt;
        private float _lifeMult = 1f;

        private const int MaxRings = 48;

        private struct LiveRing
        {
            public UnityEngine.Rendering.Universal.DecalProjector Decal;
            public Vector3 At;
            public float Size, Age, Life;
            public bool Grow;
        }

        private readonly List<LiveRing> _ringsLive = new List<LiveRing>();
        private ParticleSystem _puffs, _glints;
        private GameObject _root;
        private float _timer;
        private Faction _local;
        private bool _all;
        private uint _rng = 0x9E3779B9u;

        protected override void OnCreate()
        {
            for (int i = 0; i < Slots; i++)
            {
                _on[i] = new HashSet<Entity>();
                _known[i] = new HashSet<Entity>();
                _onNext[i] = new HashSet<Entity>();
                _knownNext[i] = new HashSet<Entity>();
            }
        }

        protected override void OnDestroy()
        {
            if (_root != null) Object.Destroy(_root);
            for (int i = 0; i < _ringsLive.Count; i++) GroundDecals.Return(_ringsLive[i].Decal);
            _ringsLive.Clear();
        }

        protected override void OnUpdate()
        {
            var cfg = Cfg;
            if (cfg == null) return;
            // Rings animate every frame; the skill state is read on the interval.
            TickRings(UnityEngine.Time.deltaTime);
            _timer += UnityEngine.Time.deltaTime;
            if (_timer < cfg.interval) return;
            _timer = 0f;
            if (_root == null) Build();

            // Editor probes: one of each effect, side by side.
            if (DebugDemoAt.HasValue)
            {
                float3 c = DebugDemoAt.Value;
                DebugDemoAt = null;
                _lifeMult = 8f;   // held long enough to be looked at
                Ring(c + new float3(-6f, 0f, 0f), cfg.ringSize, cfg.ringSeconds, cfg.guard);
                Ring(c + new float3(-3f, 0f, 0f), cfg.ringSize * 1.6f, cfg.ringSeconds, cfg.sweep);
                Ring(c + new float3(8f, 0f, 0f), 10f, 5f, cfg.shower, grow: false);
                Dust(c, 3);
                Glint(c + new float3(3f, 1f, 0f), cfg.glint, 1.4f);
                _lifeMult = 1f;
            }

            _local = GameSettings.LocalPlayerFaction;
            _all = GameSettings.IsSpectating;
            for (int i = 0; i < Slots; i++) { _onNext[i].Clear(); _knownNext[i].Clear(); }

            // ── While it lasts: dust ─────────────────────────────────────
            foreach (var (fs, xf, fac, e) in SystemAPI
                .Query<RefRO<FirstStrike>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
            {
                bool on = fs.ValueRO.WindowRemaining > 0f;
                Mark(Charge, e, on);
                if (on && Shown(fac.ValueRO.Value, xf.ValueRO.Position)) Dust(xf.ValueRO.Position, 1);
            }
            foreach (var (g, xf, fac, e) in SystemAPI
                .Query<RefRO<GallopState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
            {
                bool on = g.ValueRO.Active != 0;
                Mark(Gallop, e, on);
                if (on && Shown(fac.ValueRO.Value, xf.ValueRO.Position)) Dust(xf.ValueRO.Position, 1);
            }
            foreach (var (cs, xf, fac, e) in SystemAPI
                .Query<RefRO<ChargedShotState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
            {
                bool on = cs.ValueRO.Phase != 0;
                Mark(Charged, e, on);
                if (on && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                    Glint(xf.ValueRO.Position + Jitter(0.25f) + new float3(0f, 0.9f, 0f), cfg.glint, 0.6f);
            }

            // ── When it comes up: rings and glints ───────────────────────
            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<ShieldWallState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(ShieldWall, e, s.ValueRO.Ready != 0) && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                    Ring(xf.ValueRO.Position, cfg.ringSize, cfg.ringSeconds, cfg.guard);
            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<PaviseState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(Pavise, e, s.ValueRO.Ready != 0) && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                    Ring(xf.ValueRO.Position, cfg.ringSize, cfg.ringSeconds, cfg.guard);
            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<SiegeScreens>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(Screens, e, s.ValueRO.Ready != 0) && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                    Ring(xf.ValueRO.Position, cfg.ringSize * 1.8f, cfg.ringSeconds, cfg.guard);

            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<ParryState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(Parry, e, s.ValueRO.CooldownRemaining > 0f) && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                    Glint(xf.ValueRO.Position + new float3(0f, 0.9f, 0f), cfg.glint, 1.4f);
            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<RecklessState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(Reckless, e, s.ValueRO.VulnerableRemaining > 0f) && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                    Ring(xf.ValueRO.Position, math.max(cfg.ringSize, s.ValueRO.Radius * 2f), cfg.ringSeconds, cfg.sweep);

            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<StakesState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(Stakes, e, s.ValueRO.Stake != Entity.Null) && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                {
                    float3 fwd = math.mul(xf.ValueRO.Rotation, new float3(0f, 0f, 1f));
                    Dust(xf.ValueRO.Position + fwd * s.ValueRO.Forward, 3);
                }

            // Double Shot fires when its count goes back to nothing.
            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<DoubleShotState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(DoubleShot, e, s.ValueRO.Count == 0) && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                    Glint(xf.ValueRO.Position + new float3(0f, 1.0f, 0f), cfg.glint, 1.2f);

            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<ArrowShowerState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(Shower, e, s.ValueRO.ArrowsLeft > 0) && Shown(fac.ValueRO.Value, s.ValueRO.Center))
                    Ring(s.ValueRO.Center, s.ValueRO.Radius * 2f, math.max(cfg.ringSeconds, s.ValueRO.Seconds),
                        cfg.shower, grow: false);

            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<NextShotBonus>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(Ranging, e, true) && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                    Glint(xf.ValueRO.Position + new float3(0f, 1.6f, 0f), cfg.glint, 1.6f);
            foreach (var (s, xf, fac, e) in SystemAPI
                .Query<RefRO<VolleyBuff>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rose(Volleys, e, true) && Shown(fac.ValueRO.Value, xf.ValueRO.Position))
                    Glint(xf.ValueRO.Position + new float3(0f, 1.3f, 0f), cfg.glint, 1.2f);

            // The enableable ones (Ranging Shot, Volleys) are in the query only
            // while on: a unit not seen this pass is OFF and stays known.
            Carry(Ranging);
            Carry(Volleys);

            for (int i = 0; i < Slots; i++)
            {
                (_on[i], _onNext[i]) = (_onNext[i], _on[i]);
                (_known[i], _knownNext[i]) = (_knownNext[i], _known[i]);
            }
        }

        // ── Change detection ─────────────────────────────────────────────

        private void Mark(int slot, Entity e, bool on)
        {
            _knownNext[slot].Add(e);
            if (on) _onNext[slot].Add(e);
        }

        /// <summary>True on the look where <paramref name="on"/> became true
        /// for a unit that was seen with it off.</summary>
        private bool Rose(int slot, Entity e, bool on)
        {
            Mark(slot, e, on);
            return on && !_on[slot].Contains(e) && (_known[slot].Contains(e) || slot == Ranging || slot == Volleys);
        }

        private void Carry(int slot)
        {
            foreach (var e in _known[slot]) _knownNext[slot].Add(e);
        }

        private bool Shown(Faction faction, float3 pos)
            => _all || !Alliances.AreHostile(_local, faction) || FogOfWarSystem.IsVisibleToFaction(_local, pos);

        // ── The three pools ──────────────────────────────────────────────

        private float Rand01()
        {
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / (float)0x1000000;
        }

        private float3 Jitter(float r) => new float3((Rand01() - 0.5f) * 2f * r, 0f, (Rand01() - 0.5f) * 2f * r);

        private Color Faded(Color c, float mult = 1f)
        {
            c.a *= Cfg.opacity * mult;
            return c;
        }

        private void Dust(float3 at, int count)
        {
            var cfg = Cfg;
            for (int i = 0; i < count; i++)
            {
                var p = at + Jitter(0.35f);
                var ep = new ParticleSystem.EmitParams
                {
                    position = new Vector3(p.x, p.y + 0.1f, p.z),
                    velocity = new Vector3((Rand01() - 0.5f) * 0.4f, 0.35f + Rand01() * 0.3f, (Rand01() - 0.5f) * 0.4f),
                    startSize = cfg.puffSize * cfg.size * (0.7f + Rand01() * 0.6f),
                    startLifetime = cfg.puffSeconds * (0.8f + Rand01() * 0.4f) * _lifeMult,
                    startColor = Faded(cfg.dust),
                };
                _puffs.Emit(ep, 1);
            }
        }

        /// <summary>A ring on the ground: a projected decal from the shared
        /// pool (GroundDecals), so it lies on a slope instead of cutting
        /// through it. It widens a little and fades. At most MaxRings at
        /// once - past that the new one is simply not drawn.</summary>
        private void Ring(float3 at, float metres, float seconds, Color color, bool grow = true)
        {
            if (_ringsLive.Count >= MaxRings) return;
            float size = metres * (grow ? Cfg.size : 1f);
            var tint = Faded(color);
            var proj = GroundDecals.Rent(GroundDecals.Ring(0.12f), tint);
            if (proj == null) return;
            proj.fadeFactor = 0f;
            GroundDecals.Place(proj, new Vector3(at.x, at.y, at.z), size * (grow ? 0.6f : 1f));
            _ringsLive.Add(new LiveRing
            {
                Decal = proj, At = new Vector3(at.x, at.y, at.z), Size = size, Grow = grow,
                Life = seconds * _lifeMult,
            });
        }

        private void TickRings(float dt)
        {
            for (int i = _ringsLive.Count - 1; i >= 0; i--)
            {
                var r = _ringsLive[i];
                r.Age += dt;
                if (r.Age >= r.Life || r.Decal == null)
                {
                    GroundDecals.Return(r.Decal);
                    _ringsLive.RemoveAt(i);
                    continue;
                }
                float k = r.Age / r.Life;
                // In quickly, out slowly.
                r.Decal.fadeFactor = k < 0.15f ? k / 0.15f : 1f - (k - 0.15f) / 0.85f;
                if (r.Grow) GroundDecals.Place(r.Decal, r.At, r.Size * Mathf.Lerp(0.6f, 1.1f, k));
                _ringsLive[i] = r;
            }
        }

        private void Glint(float3 at, Color color, float scale)
        {
            var cfg = Cfg;
            var ep = new ParticleSystem.EmitParams
            {
                position = new Vector3(at.x, at.y, at.z),
                velocity = new Vector3(0f, 0.25f, 0f),
                startSize = cfg.glintSize * cfg.size * scale,
                startLifetime = cfg.glintSeconds * _lifeMult,
                startColor = Faded(color),
            };
            _glints.Emit(ep, 1);
        }

        private void Build()
        {
            _root = new GameObject("UnitSkillVfx");
            Object.DontDestroyOnLoad(_root);
            _puffs = Pool("Puffs", SoftDisc(), additive: false, horizontal: false, 600);
            _glints = Pool("Glints", SoftDisc(), additive: true, horizontal: false, 400);

            // A puff swells and thins; a glint shrinks.
            Shape(_puffs, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 1.5f)));
            Shape(_glints, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
        }

        private ParticleSystem Pool(string name, Texture2D tex, bool additive, bool horizontal, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.startSpeed = 0f;
            var emission = ps.emission; emission.enabled = false;
            var shape = ps.shape; shape.enabled = false;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = grad;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = horizontal ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            r.sortMode = ParticleSystemSortMode.None;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.material = ParticleMaterial(tex, additive);
            ps.Play();
            return ps;
        }

        private static void Shape(ParticleSystem ps, AnimationCurve curve)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, curve);
        }

        /// <summary>The same code-built URP particle material the trained-unit
        /// sparkle uses (UnitTrainedSparkle), alpha-blended or additive.</summary>
/// <summary>One blended and one additive particle material as the skills make them, for the loading screen to
        /// draw once (EffectWarmUp). They are the caller's to destroy.</summary>
        internal static void WarmUp(List<Material> into, List<Material> owned)
        {
            foreach (bool additive in new[] { false, true })
            {
                var m = ParticleMaterial(Texture2D.whiteTexture, additive);
                into.Add(m);
                owned.Add(m);
            }
        }

        private static Material ParticleMaterial(Texture2D tex, bool additive)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                      ?? Shader.Find("Particles/Standard Unlit")
                      ?? Shader.Find("Standard");
            var mat = new Material(shader) { mainTexture = tex, color = Color.white };
            // URP's particle shader reads _BaseMap / _BaseColor; without them
            // the particle draws as a flat untextured quad.
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)(additive ? UnityEngine.Rendering.BlendMode.One
                                                   : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3100;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2 : 0);
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            return mat;
        }

        private static Texture2D SoftDisc()
        {
            const int res = 48;
            var t = new Texture2D(res, res, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (res - 1) * 0.5f;
            var px = new Color[res * res];
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d);
                    px[y * res + x] = new Color(1f, 1f, 1f, a * a);
                }
            t.SetPixels(px); t.Apply();
            return t;
        }
    }
}
