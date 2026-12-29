// AlanthorCombatPassiveSystem.cs
// Arms the Alanthor tech-tree combat passives. Every one of them is "ready"
// once a condition has held long enough — standing still (Shield Wall, Deploy
// Stakes, Siege Screens) or not having dealt damage recently (Charge). Spending
// them is the damage site's job (CombatDamageHelper), so this system only ever
// counts up and sets the Ready flag.
//
// Stillness is measured from the unit's own last sampled position rather than
// DesiredDestination, because movement consumes that component — a unit can be
// mid-step with no destination left. See the DesiredDestination arbitration
// note in the nav design docs.
//
// Throttled to 0.2 s: these are 1-3 second timers, so per-frame precision buys
// nothing and the query walk is O(units with the components).

using Unity.Burst;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;

namespace TheWaningBorder.Abilities
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct AlanthorCombatPassiveSystem : ISystem
    {
        private const float Interval = 0.2f;
        private SimCadence.Periodic _timer;

        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        public void OnUpdate(ref SystemState state)
        {
            float dt = _timer.DueStep(SystemAPI.Time.DeltaTime, Interval);
            if (dt <= 0f) return;

            float eps = AlanthorPassiveTuning.StillEpsilonSq;

            // ---- Charge: arm out of combat, activate on contact, expire ----
            // Three transitions, in the order they can happen in one tick:
            //   armed + engaged        -> activate (speed on, window opens)
            //   charging, window gone  -> expire  (speed off, must rearm)
            //   disengaged             -> count toward arming
            // The blow itself is spent at the damage site (CombatDamageHelper),
            // which zeroes Ready and the window; the speed it left behind is
            // taken off here, so every MoveSpeed write lives in one place.
            // A unit whose Charge was switched off (UnitSkillSwitches) stays
            // armed and never goes in.
            var switches = SystemAPI.GetComponentLookup<UnitSkillSwitches>(true);
            var xfs = SystemAPI.GetComponentLookup<LocalTransform>(true);
            var sizes = SystemAPI.GetComponentLookup<BuildingSize>(true);
            var radii = SystemAPI.GetComponentLookup<Radius>(true);
            var solids = SystemAPI.GetComponentLookup<SolidBodyTag>(true);
            foreach (var (fs, tgt, spd, myXf, unit) in SystemAPI
                .Query<RefRW<FirstStrike>, RefRO<Target>, RefRW<MoveSpeed>, RefRO<LocalTransform>>().WithEntityAccess())
            {
                var v = fs.ValueRO;
                bool engaged = tgt.ValueRO.Value != Entity.Null;

                // The charge goes in only from as far as the burst can carry the
                // unit within its window (ReachPct of it), so the first blow lands
                // inside it. From where the target was merely noticed, a long
                // run-up spent the window on the way.
                bool inReach = false;
                if (engaged && v.Ready != 0 && v.WindowRemaining <= 0f)
                {
                    bool solid = solids.HasComponent(unit);
                    float myRadius = solid && radii.TryGetComponent(unit, out var mr) ? mr.Value : 0f;
                    float burst = spd.ValueRO.Value * (1f + v.SpeedPct / 100f) * v.WindowSeconds;
                    float reach = MeleeCombatSystem.Reach(solid, myRadius) + burst * (v.ReachPct / 100f);
                    var targetExtent = TargetGeometry.Extent(tgt.ValueRO.Value, in xfs, in sizes, in radii);
                    inReach = targetExtent.SurfaceDistXZ(myXf.ValueRO.Position) <= reach;
                }

                if (v.WindowRemaining > 0f)
                {
                    v.WindowRemaining -= dt;
                    if (v.WindowRemaining <= 0f)
                    {
                        // Closed on nothing: drop the burst and start over.
                        v.WindowRemaining = 0f;
                        v.Ready = 0;
                        v.OutOfCombatTimer = 0f;
                    }
                }
                else if (v.Ready != 0 && inReach && v.SpeedBonus == 0f
                         && UnitSkills.IsOn(switches, unit, (UnitSkillId)v.Skill))
                {
                    // Near enough: the charge goes in.
                    v.WindowRemaining = v.WindowSeconds;
                    v.SpeedBonus = spd.ValueRO.Value * (v.SpeedPct / 100f);
                    spd.ValueRW = new MoveSpeed { Value = spd.ValueRO.Value + v.SpeedBonus };
                }
                else if (!engaged)
                {
                    v.OutOfCombatTimer += dt;
                    if (v.OutOfCombatTimer >= v.RearmSeconds) v.Ready = 1;
                }

                // The burst is over the moment the window is — whether it was
                // spent on a hit or simply ran out. Subtracting the exact
                // amount added keeps this idempotent against every other
                // speed layer (rank, tech, Full Gallop).
                if (v.WindowRemaining <= 0f && v.SpeedBonus != 0f)
                {
                    spd.ValueRW = new MoveSpeed { Value = spd.ValueRO.Value - v.SpeedBonus };
                    v.SpeedBonus = 0f;
                }

                fs.ValueRW = v;
            }

            // ---- Shield Wall / Deploy Stakes / Siege Screens: stationary timers ----
            foreach (var (sw, xf) in SystemAPI.Query<RefRW<ShieldWallState>, RefRO<LocalTransform>>())
            {
                var v = sw.ValueRO;
                Tick(ref v.StillTimer, ref v.Ready, xf.ValueRO.Position, dt, eps,
                    AlanthorPassiveTuning.ShieldWallStillSeconds, ref v.LastX, ref v.LastZ);
                sw.ValueRW = v;
            }

            // (Deploy Stakes is planted and triggered by StakeTrapSystem.)

            // ---- Swordsman: the parry's rest, the opening a reckless swing leaves ----
            foreach (var pr in SystemAPI.Query<RefRW<ParryState>>())
            {
                float left = pr.ValueRO.CooldownRemaining;
                if (left > 0f) pr.ValueRW.CooldownRemaining = left > dt ? left - dt : 0f;
            }
            foreach (var rk in SystemAPI.Query<RefRW<RecklessState>>())
            {
                float left = rk.ValueRO.VulnerableRemaining;
                if (left > 0f) rk.ValueRW.VulnerableRemaining = left > dt ? left - dt : 0f;
            }

            foreach (var (ss, xf) in SystemAPI.Query<RefRW<SiegeScreens>, RefRO<LocalTransform>>())
            {
                var v = ss.ValueRO;
                Tick(ref v.StillTimer, ref v.Ready, xf.ValueRO.Position, dt, eps,
                    AlanthorPassiveTuning.SiegeScreensStillSeconds, ref v.LastX, ref v.LastZ);
                ss.ValueRW = v;
            }

            // ---- One-shot / timed windows ----
            var ecb = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);
            foreach (var (nb, e) in SystemAPI.Query<RefRW<NextShotBonus>>().WithEntityAccess())
            {
                var v = nb.ValueRO; v.TimeRemaining -= dt; nb.ValueRW = v;
                if (v.TimeRemaining <= 0f) ecb.SetComponentEnabled<NextShotBonus>(e, false); // enableable: never removed (TransientState.cs)
            }
            foreach (var (vb, e) in SystemAPI.Query<RefRW<VolleyBuff>>().WithEntityAccess())
            {
                var v = vb.ValueRO; v.TimeRemaining -= dt; vb.ValueRW = v;
                if (v.TimeRemaining <= 0f) ecb.SetComponentEnabled<VolleyBuff>(e, false);
            }
            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }

        /// <summary>Advance a stationary timer; arm at <paramref name="required"/>,
        /// disarm the moment the owner moves.</summary>
        // (helper below)
        private static void Tick(ref float stillTimer, ref byte ready, float3 pos, float dt,
            float epsSq, float required, ref float lastX, ref float lastZ)
        {
            float dx = pos.x - lastX, dz = pos.z - lastZ;
            lastX = pos.x; lastZ = pos.z;

            if (dx * dx + dz * dz > epsSq)
            {
                stillTimer = 0f;
                ready = 0;
                return;
            }

            stillTimer += dt;
            if (stillTimer >= required) ready = 1;
        }
    }

    /// <summary>
    /// Ticks the per-faction cooldowns for the two building-fired Alanthor actives
    /// (Choreographed Volleys, Ranging Shot). Separate from the passive system
    /// because those clocks are managed statics, which Burst cannot touch.
    /// </summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class AlanthorActiveCooldownSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            TheWaningBorder.Abilities.AlanthorActiveHelper.Tick(SystemAPI.Time.DeltaTime);
        }
    }
}
