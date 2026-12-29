// UnitSkillVfx.cs
// What every unit skill looks like (docs/Design/Art_Direction.md § 6.11,
// decision 137): all of it neon blue, and made of the same light.
//
//   Charge                 a wall of tiles forms before the man and goes with him;
//                          it flies apart with the blow he lands
//   Charge (riders), Galloping, Full Gallop
//                          a bow wave about the horse
//   Parry                  a ball of hexagons round the man while he is ready to
//                          parry and has somebody before him; the blow shatters it
//   Shield Wall            a tower shield of light before the man, shattered by the
//                          hit it takes
//   Pavise, Siege Screens  a standing shield, a sail over the engine
//   Reckless Attack        a blade that goes round as far as the blow reaches
//   Deploy Stakes          a circle and a wave where the stake goes in
//   Double Shot            both arrows shine and leave a trail
//   Arrow Shower           a circle that fills for as long as the warning lasts, and
//                          then the arrows
//   Charged Shot           light gathers at the crossbow; what leaves it is a lance
//   Choreographed Volleys  a sign under every bowman, and every arrow shines and
//                          leaves a trail while it lasts
//   Ranging Shot           a sight on the ground about what the engine aims at
//   War Horn               rings that run out from the rider who blew it
// The arrows themselves are ProjectileVisualSystem's (it asks SkillShot), the
// engine's own light is AetherEngine's.
//
// A guard is shown when it comes up, and from then on only while there is
// fighting: a line that waits is no wall of light.
//
// HOW IT STAYS CHEAP: nothing here is an object but the circles on the ground
// (a pool of projectors with one material). The shapes are drawn instanced
// (SkillLight). The skills are looked at a few times a second, what is shown of
// them goes with the units' views every frame.
//
// WHO SEES IT: your own and your allies' units always, others only on ground in
// your sight.
//
// Presentation only: it reads the simulation and writes nothing.
//
//   UnitSkillVfx.cs           what the units are doing
//   UnitSkillVfx.Carried.cs   what they carry with them
//   UnitSkillVfx.Moments.cs   what happens once, the circles, the shower

using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.World.FogOfWar;

namespace TheWaningBorder.Rendering
{
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class UnitSkillVfx : SystemBase
    {
        private static UnitSkillVfx _live;

        /// <summary>Editor probes: set to a ground point to have one of each shown there, side by side.</summary>
        public static float3? DebugDemoAt;

        private Faction _local;
        private bool _all;
        private float _sinceLook;
        private int _round;

        // What happened to whom a moment ago, so that no look tells it twice.
        private readonly Dictionary<(Entity, int), float> _lately = new Dictionary<(Entity, int), float>();
        private readonly Dictionary<Entity, Entity> _stakeOf = new Dictionary<Entity, Entity>();
        private const float Lately = 0.5f;
        private const int Parried = 0, Swept = 1, Heard = 2, Primed = 3, Showered = 4;

        protected override void OnCreate() => _live = this;

        protected override void OnDestroy()
        {
            if (_live == this) _live = null;
            DropCircles();
        }

        protected override void OnUpdate()
        {
            var cfg = SkillLight.Cfg;
            if (cfg == null) return;
            float dt = UnityEngine.Time.deltaTime;
            _sinceLook += dt;
            if (_sinceLook >= cfg.interval)
            {
                _round++;
                _local = GameSettings.LocalPlayerFaction;
                _all = GameSettings.IsSpectating;
                Look(cfg, _sinceLook + 0.04f);
                _sinceLook = 0f;
            }
            if (DebugDemoAt.HasValue) { Demo(cfg, DebugDemoAt.Value); DebugDemoAt = null; }
            Carry(cfg, dt);
            Showers(cfg, dt);
            Moments(dt);
            Circles(dt);
            SkillLight.Flush();
        }

        // ─── What the units are doing ─────────────────────────────────────

        /// <summary><paramref name="fresh"/>: whatever began less than so many seconds ago has not been looked at yet.</summary>
        private void Look(UnitSkillVfxConfig cfg, float fresh)
        {
            var em = EntityManager;
            float reach = cfg.fightReach * cfg.fightReach;

            // ── They move ────────────────────────────────────────────────
            foreach (var (charge, xf, own, e) in SystemAPI.Query<RefRO<FirstStrike>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
            {
                // A Ram pushes the same bow wave before it as a rider.
                bool rides = Rides(e) || charge.ValueRO.Skill == (byte)UnitSkillId.IronShodRam;
                var guise = rides ? Guise.Prow : Guise.Wall;
                float left = charge.ValueRO.WindowRemaining;
                if (left > 0f)
                {
                    var c = Hold(guise, e, own.ValueRO.Value, xf.ValueRO.Position);
                    if (c != null) c.Clock = left;
                }
                // It was over before its time was: the blow has landed.
                else if (_carried.TryGetValue((e, guise), out var c) && c.Clock > fresh + 0.08f)
                {
                    c.Clock = 0f;
                    Vector3 way = math.mul(xf.ValueRO.Rotation, math.forward());
                    if (rides) Burst(SkillShape.Flash, (Vector3)xf.ValueRO.Position + Vector3.up * 1.1f + way * 1.6f, way, cfg.lanceFlash, cfg.flashSeconds, 1f);
                    else Break(c, way);
                }
            }
            foreach (var (gallop, xf, own, e) in SystemAPI.Query<RefRO<GallopState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (gallop.ValueRO.Active != 0) Hold(Guise.Prow, e, own.ValueRO.Value, xf.ValueRO.Position);
            foreach (var (_, xf, own, e) in SystemAPI.Query<RefRO<TempDisarm>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Rides(e)) Hold(Guise.Prow, e, own.ValueRO.Value, xf.ValueRO.Position);

            // ── They guard themselves ────────────────────────────────────
            foreach (var (parry, target, xf, own, e) in SystemAPI.Query<RefRO<ParryState>, RefRO<Target>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
            {
                float left = parry.ValueRO.CooldownRemaining;
                float3 pos = xf.ValueRO.Position;
                if (left > 0f)
                {
                    // He has just turned one aside. If the ball was not there yet, it was there for that.
                    if (parry.ValueRO.CooldownSeconds - left >= fresh || !Once(e, Parried)) continue;
                    var c = Hold(Guise.Shell, e, own.ValueRO.Value, pos);
                    if (c == null || c.Gone >= 0f) continue;
                    c.There = 1f;
                    Break(c, Toward(target.ValueRO.Value, pos, xf.ValueRO.Rotation));
                }
                else if (Near(target.ValueRO.Value, pos, reach) && UnitSkills.IsOn(em, e, UnitSkillId.Parry)) Hold(Guise.Shell, e, own.ValueRO.Value, pos);
            }
            foreach (var (wall, target, xf, own, e) in SystemAPI.Query<RefRO<ShieldWallState>, RefRO<Target>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
            {
                float3 pos = xf.ValueRO.Position;
                if (wall.ValueRO.Ready != 0) Fighting(Hold(Guise.Shield, e, own.ValueRO.Value, pos), Near(target.ValueRO.Value, pos, reach));
                // He stands where he stood: so it was a hit that took it from him.
                else if (_carried.TryGetValue((e, Guise.Shield), out var c) && c.Gone < 0f && math.distancesq(c.Where, pos) < 0.04f)
                    Break(c, Toward(target.ValueRO.Value, pos, xf.ValueRO.Rotation));
            }
            foreach (var (pavise, target, xf, own, e) in SystemAPI.Query<RefRO<PaviseState>, RefRO<Target>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (pavise.ValueRO.Ready != 0) Fighting(Hold(Guise.Pavise, e, own.ValueRO.Value, xf.ValueRO.Position), Lives(target.ValueRO.Value));
            foreach (var (screens, xf, own, e) in SystemAPI.Query<RefRO<SiegeScreens>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (screens.ValueRO.Ready != 0) Fighting(Hold(Guise.Screens, e, own.ValueRO.Value, xf.ValueRO.Position), SystemAPI.HasComponent<Target>(e) && Lives(SystemAPI.GetComponent<Target>(e).Value));

            // ── They strike ──────────────────────────────────────────────
            foreach (var (reckless, xf, own, e) in SystemAPI.Query<RefRO<RecklessState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
            {
                float left = reckless.ValueRO.VulnerableRemaining;
                if (left <= 0f || reckless.ValueRO.VulnerableSeconds - left >= fresh || !Shown(own.ValueRO.Value, xf.ValueRO.Position) || !Once(e, Swept)) continue;
                Sweep(cfg, e, xf.ValueRO.Position, xf.ValueRO.Rotation, reckless.ValueRO.Radius);
            }
            foreach (var (stakes, own, e) in SystemAPI.Query<RefRO<StakesState>, RefRO<FactionTag>>().WithEntityAccess())
            {
                var stake = stakes.ValueRO.Stake;
                _stakeOf.TryGetValue(e, out var before);
                if (stake == before) continue;
                _stakeOf[e] = stake;
                if (stake == Entity.Null || !SystemAPI.HasComponent<LocalTransform>(stake)) continue;
                float3 at = SystemAPI.GetComponent<LocalTransform>(stake).Position;
                if (!Shown(own.ValueRO.Value, at)) continue;
                Circle(cfg.stakes, at, cfg.stakes.size, Entity.Null);
                Wave(at, cfg.stakes.size * 0.6f, 0.7f);
            }

            // ── They shoot ───────────────────────────────────────────────
            foreach (var (charged, bow, xf, own, e) in SystemAPI.Query<RefRO<ChargedShotState>, RefRO<ArcherState>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
            {
                if (charged.ValueRO.Phase == 0) continue;
                var c = Hold(Guise.Charging, e, own.ValueRO.Value, xf.ValueRO.Position);
                if (c == null) continue;
                c.Clock = bow.ValueRO.CooldownTimer;
                c.Total = math.max(c.Total, c.Clock);
            }
            foreach (var (_, xf, own, e) in SystemAPI.Query<RefRO<VolleyBuff>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Shown(own.ValueRO.Value, xf.ValueRO.Position)) Under(cfg.volley, e, cfg.volley.size);
            foreach (var (shower, own, e) in SystemAPI.Query<RefRO<ArrowShowerState>, RefRO<FactionTag>>().WithEntityAccess())
            {
                if (shower.ValueRO.ArrowsLeft == 0 || !Shown(own.ValueRO.Value, shower.ValueRO.Center) || !Once(e, Showered, shower.ValueRO.Seconds + shower.ValueRO.TelegraphSeconds)) continue;
                Rain(cfg, shower.ValueRO, SystemAPI.HasComponent<LocalTransform>(e) ? SystemAPI.GetComponent<LocalTransform>(e).Position : shower.ValueRO.Center);
            }
            foreach (var (_, target, own, e) in SystemAPI.Query<RefRO<NextShotBonus>, RefRO<Target>, RefRO<FactionTag>>().WithEntityAccess())
            {
                var at = target.ValueRO.Value;
                if (!Lives(at) || !Shown(own.ValueRO.Value, SystemAPI.GetComponent<LocalTransform>(at).Position)) continue;
                float wide = SystemAPI.HasComponent<Radius>(at) ? SystemAPI.GetComponent<Radius>(at).Value * 2.6f : 0f;
                Under(cfg.sight, at, math.max(cfg.sight.size, wide));
            }

            // A Cannon gathers for its Rapid Fire: whoever it aims at sees the sight on the ground.
            foreach (var (cannon, target, own) in SystemAPI.Query<RefRO<CannonSkills>, RefRO<Target>, RefRO<FactionTag>>())
            {
                var at = target.ValueRO.Value;
                if (!cannon.ValueRO.Busy || !Lives(at) || !Shown(own.ValueRO.Value, SystemAPI.GetComponent<LocalTransform>(at).Position)) continue;
                Under(cfg.sight, at, math.max(cfg.sight.size, SystemAPI.HasComponent<Radius>(at) ? SystemAPI.GetComponent<Radius>(at).Value * 2.6f : 0f));
            }

            // Riders a War Horn has reached: a ring rises about each.
            foreach (var (horn, xf, own, e) in SystemAPI.Query<RefRO<NextChargePct>, RefRO<LocalTransform>, RefRO<FactionTag>>().WithEntityAccess())
                if (Once(e, Heard, horn.ValueRO.TimeRemaining + 1f) && Shown(own.ValueRO.Value, xf.ValueRO.Position)) Wave(xf.ValueRO.Position, 1.5f, 1f);

            if (_lately.Count > 4096) _lately.Clear();
            if (_stakeOf.Count > 4096) _stakeOf.Clear();
        }

        private bool Rides(Entity e) => SystemAPI.HasComponent<ArmorTypeData>(e) && SystemAPI.GetComponent<ArmorTypeData>(e).Value == ArmorType.Cavalry;

        private bool Lives(Entity target) => target != Entity.Null && SystemAPI.HasComponent<LocalTransform>(target);

        private bool Near(Entity target, float3 pos, float reachSq)
            => Lives(target) && math.distancesq(SystemAPI.GetComponent<LocalTransform>(target).Position.xz, pos.xz) < reachSq;

        /// <summary>The way to whom he fights; ahead when that is nobody.</summary>
        private Vector3 Toward(Entity target, float3 pos, quaternion rotation)
        {
            Vector3 ahead = math.mul(rotation, math.forward());
            if (!Lives(target)) return ahead;
            Vector3 way = SystemAPI.GetComponent<LocalTransform>(target).Position - pos;
            way.y = 0f;
            return way.sqrMagnitude > 0.01f ? way.normalized : ahead;
        }

        /// <summary>True once for something that happened, false for the looks that still find it.</summary>
        private bool Once(Entity e, int what, float seconds = Lately)
        {
            float now = UnityEngine.Time.time;
            if (_lately.TryGetValue((e, what), out float until) && now < until) return false;
            _lately[(e, what)] = now + seconds;
            return true;
        }

        private bool Shown(Faction faction, float3 pos)
            => _all || !Alliances.AreHostile(_local, faction) || FogOfWarSystem.IsVisibleToFaction(_local, pos);

        /// <summary>Does the player see what happens there?</summary>
        internal static bool InSight(Vector3 at) => _live == null || _live._all || FogOfWarSystem.IsVisibleToFaction(_live._local, at);

        // ─── What others tell ─────────────────────────────────────────────

        /// <summary>After SkillShot's kinds: what an engine of the Siege Yard, or the cannon on a wall, has shot.</summary>
        internal const byte FromEngine = 100;

        /// <summary>A card has been cast (AbilityVfxPlayer). True when it is one of the unit skills: they are shown here,
        /// not by an effect of the card's own.</summary>
        public static bool Cast(in AbilityVfxSignals.Landed cast)
        {
            if (!UnitSkills.TrySkillOfCard(AbilityCatalog.IndexOf(cast.Card.Name), out var skill)) return false;
            var cfg = SkillLight.Cfg;
            if (_live == null || cfg == null || !VfxSpawn.TryVisibleView(cast.Caster, out var view)) return true;
            Vector3 at = view.transform.position;
            float reach = cast.Card.Radius;
            switch (skill)
            {
                case UnitSkillId.WarHorn:
                    for (int i = 0; i < 3; i++) _live.Wave(at, reach, 1f - 0.25f * i, 0.22f * i, 1.6f);
                    _live.Circle(cfg.horn, at, reach * 2f, cast.Caster);
                    break;
                case UnitSkillId.FullGallop:
                    _live.Wave(at, reach, 0.9f, 0f, 1.2f);
                    break;
                case UnitSkillId.ChoreographedVolleys:
                    _live.Wave(at, reach, 0.8f, 0f, 1.4f);
                    _live.Circle(cfg.volleys, at, reach * 2f, cast.Caster);
                    break;
            }
            return true;
        }

        /// <summary>A skill's shot has left the bow of the one who stands there. <paramref name="kind"/>: SkillShot's.</summary>
        internal static void Loosed(byte kind, Vector3 feet, Vector3 way)
        {
            var cfg = SkillLight.Cfg;
            if (_live == null || cfg == null) return;
            Vector3 at = feet + Vector3.up * cfg.gatherAt.y + new Vector3(way.x, 0f, way.z).normalized * cfg.gatherAt.z;     // where it is held
            switch (kind)
            {
                case SkillShot.Double:
                case SkillShot.Volley:
                    _live.Burst(SkillShape.Flash, at, way, cfg.bowFlash, cfg.flashSeconds, 0.9f);
                    break;
                case SkillShot.Charged:
                    _live.Burst(SkillShape.Flash, at, way, cfg.lanceFlash, cfg.flashSeconds * 1.3f, 1.2f);
                    _live.Burst(SkillShape.Ring, at + way * 0.4f, way, cfg.ringSize * 2.4f, cfg.flashSeconds * 1.4f, 1.1f);
                    break;
            }
        }

        /// <summary>And has landed. <paramref name="reach"/>: metres round it that it hurts there.</summary>
        internal static void Landed(byte kind, Vector3 at, Vector3 way, float reach)
        {
            var cfg = SkillLight.Cfg;
            if (_live == null || cfg == null) return;
            switch (kind)
            {
                case SkillShot.Charged:
                    _live.Burst(SkillShape.Flash, at, way, cfg.lanceFlash, cfg.flashSeconds * 1.2f, 1f);
                    _live.Burst(SkillShape.Orb, at, way, cfg.orbSize * 3f, cfg.flashSeconds, 0.8f);
                    break;
                case SkillShot.Ranging:
                    _live.Blast(cfg.blast, at, reach, cfg.blast.ranging);
                    break;
                case FromEngine:
                case SkillShot.Rapid:
                    _live.Blast(cfg.blast, at, reach, 1f);
                    break;
                default:
                    _live.Burst(SkillShape.Flash, at, Vector3.up, cfg.bowFlash, cfg.flashSeconds, 0.7f);
                    break;
            }
        }

        /// <summary>A charge has struck this one (UnitCombatVfx).</summary>
        internal static void ChargeHit(Vector3 feet, float high)
        {
            var cfg = SkillLight.Cfg;
            if (_live == null || cfg == null) return;
            Vector3 at = feet + Vector3.up * (high * 0.5f);
            _live.Burst(SkillShape.Flash, at, Vector3.up, cfg.lanceFlash, cfg.flashSeconds * 1.6f, 1f);
            _live.Burst(SkillShape.Orb, at, Vector3.up, cfg.lanceFlash * 0.7f, cfg.flashSeconds, 1f);
            _live.Wave(feet, cfg.chargeWave, 0.8f);
            _live.Splinters(cfg.blast, cfg.chargeSplinters, at, Vector3.up, 0.9f);
        }

        /// <summary>An engine of the Siege Yard has shot (AetherEngine).</summary>
        internal static void EngineShot(Vector3 at, Vector3 way, float strong)
        {
            var cfg = SkillLight.Cfg;
            if (_live == null || cfg == null) return;
            _live.Burst(SkillShape.Flash, at, way, cfg.engineFlash, cfg.flashSeconds * 1.5f, strong);
            _live.Burst(SkillShape.Orb, at, way, cfg.engineFlash * 0.42f, cfg.flashSeconds, strong);
            _live.Burst(SkillShape.Ring, at + way * 0.3f, way, cfg.engineFlash * 0.75f, cfg.flashSeconds * 1.6f, strong * 0.8f);
        }

        /// <summary>A Cannon has fired Shrapnel (AetherEngine): needles of light as far as it hurts.</summary>
        internal static void EngineShrapnel(Vector3 at, Vector3 way, float reach, float strong)
        {
            var cfg = SkillLight.Cfg;
            if (_live == null || cfg == null) return;
            _live.Fan(at, way, reach, cfg.flashSeconds * 2.2f, strong);
            _live.Fan(at, way, reach * 0.7f, cfg.flashSeconds * 1.5f, strong);
            _live.Burst(SkillShape.Orb, at, way, cfg.engineFlash * 0.6f, cfg.flashSeconds, strong);
            _live.Burst(SkillShape.Ring, at + way * 0.3f, way, cfg.engineFlash, cfg.flashSeconds * 1.6f, strong);
        }

        /// <summary>A ram has struck: its tip is there.</summary>
        internal static void EngineStrikes(Vector3 at, Vector3 way, float strong)
        {
            var cfg = SkillLight.Cfg;
            if (_live == null || cfg == null) return;
            // What breaks out does so sideways, along the wall it struck.
            var side = Vector3.Cross(Vector3.up, way);
            _live.Burst(SkillShape.Flash, at, side, cfg.engineFlash * 0.7f, cfg.flashSeconds * 1.3f, strong);
            _live.Burst(SkillShape.Flash, at, -side, cfg.engineFlash * 0.7f, cfg.flashSeconds * 1.3f, strong);
            _live.Burst(SkillShape.Ring, at - way * 0.1f, way, cfg.engineFlash, cfg.flashSeconds * 1.6f, strong);
            _live.Burst(SkillShape.Orb, at, way, cfg.engineFlash * 0.4f, cfg.flashSeconds, strong);
            _live.Splinters(cfg.blast, cfg.ramSplinters, at, -way, strong);
        }

        // ─── The loading screen, and the probes ───────────────────────────

        /// <summary>The materials of all of it, for the loading screen to draw once (EffectWarmUp).</summary>
        internal static void WarmUp(List<Material> meshed, List<Material> projected)
        {
            var cfg = SkillLight.Cfg;
            if (cfg == null) return;
            for (int i = 0; cfg.shapes != null && i < cfg.shapes.Length; i++) meshed.Add(cfg.shapes[i].material);
            projected.Add(cfg.ground);
        }

        /// <summary>One line on what is there now, for the probes.</summary>
        public static string Describe()
            => _live == null ? "not running" : $"{_live._carried.Count} carried, {_live._moments.Count} moments, {_live._circles.Count} circles, {_live._showers.Count} showers, {SkillLight.LastAdded} shapes in the last frame";
    }
}
