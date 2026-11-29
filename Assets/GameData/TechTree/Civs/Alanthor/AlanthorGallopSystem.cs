// AlanthorGallopSystem.cs
// Galloping (docs/Design/Age_1_Alanthor.md § Galloping), per tick:
//   1. The clock. Moving at GallopMinSpeedPct of its own speed for
//      GallopAfterSeconds starts the gallop; slower than that for
//      GallopGraceSeconds ends it and the clock starts over. Measured from the
//      rider's own sampled position, never DesiredDestination (movement
//      consumes it — see AlanthorCombatPassiveSystem).
//   2. Trample. Every hostile unit within the rider's radius + TrampleReach
//      that this gallop has not hit yet takes TrampleDamagePct of the rider's
//      Damage (galloping bonus included), once. The gallop ends after
//      GallopMaxSeconds or TrampleMaxUnits trampled; a Spearman in reach is
//      not trampled, ends it at once and reflects TrampleSpearReflectPct of
//      the hit into the rider (decision 123).
//   3. Strike in passing. A galloping rider with no target of its own swings
//      at the nearest hostile unit in melee reach whenever its attack is ready,
//      through MeleeCombatSystem.Swing (the whole weapon pipeline), without
//      stopping, turning or taking that unit as its target. A rider WITH a
//      target is MeleeCombatSystem's.
// Damage taken and dealt are read at the damage sites (AlanthorGallop); the
// ride-through is SteeringSystem's, the no-auto-acquire is TargetingSystem's.
//
// Deterministic: fixed sim step, query order, ties broken by entity index.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;

namespace TheWaningBorder.Combat
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(MeleeCombatSystem))]
    public partial struct AlanthorGallopSystem : ISystem
    {
        private CombatLookups _lk;
        private EntityQuery _riders;
        private EntityQuery _victims;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            _lk = CombatLookups.Create(ref state);
            _riders = new EntityQueryBuilder(Allocator.Temp)
                .WithAllRW<GallopState>()
                .WithAll<LocalTransform, FactionTag>()
                .Build(ref state);
            _victims = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<UnitTag, LocalTransform, FactionTag, Health>()
                .WithNone<DeathAnimationState>()
                .Build(ref state);
            state.RequireForUpdate(_riders);
        }

        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            var em = state.EntityManager;

            using var riders = _riders.ToEntityArray(Allocator.Temp);
            int galloping = 0;

            // ── 1. The clock ─────────────────────────────────────────────
            for (int i = 0; i < riders.Length; i++)
            {
                var r = riders[i];
                var s = em.GetComponentData<GallopState>(r);
                bool alive = !em.HasComponent<Health>(r) || em.GetComponentData<Health>(r).Value > 0;
                var p = em.GetComponentData<LocalTransform>(r).Position;
                float speed = em.HasComponent<MoveSpeed>(r) ? em.GetComponentData<MoveSpeed>(r).Value : 0f;

                bool moving = false;
                if (alive && s.HasLast != 0 && speed > 0f)
                {
                    float dx = p.x - s.LastX, dz = p.z - s.LastZ;
                    float need = speed * (s.MinSpeedPct / 100f) * dt;
                    moving = dx * dx + dz * dz >= need * need;
                }
                s.LastX = p.x;
                s.LastZ = p.z;
                s.HasLast = 1;

                if (moving)
                {
                    s.MovingSeconds += dt;
                    s.StillSeconds = 0f;
                }
                else
                {
                    s.StillSeconds += dt;
                    if (!alive || s.StillSeconds >= s.GraceSeconds) s.MovingSeconds = 0f;
                }

                byte was = s.Active;
                // A gallop is short: past MaxSeconds it is over and the rider
                // must ride up to it again.
                if (was != 0 && s.MaxSeconds > 0f)
                {
                    s.ActiveSeconds += dt;
                    if (s.ActiveSeconds >= s.MaxSeconds) s.MovingSeconds = 0f;
                }
                // Switched off (UnitSkillSwitches): the rider never gallops.
                s.Active = (byte)(alive && s.AfterSeconds > 0f && s.MovingSeconds >= s.AfterSeconds
                                  && UnitSkills.IsOn(em, r, UnitSkillId.Galloping) ? 1 : 0);
                if (s.Active == 0) s.ActiveSeconds = 0f;
                em.SetComponentData(r, s);

                if (was != 0 && s.Active == 0 && em.HasBuffer<GallopTrampled>(r))
                    em.GetBuffer<GallopTrampled>(r).Clear();
                if (s.Active != 0) galloping++;
            }
            if (galloping == 0) return;

            // ── 2 + 3. Trample and strike in passing ─────────────────────
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            double elapsed = SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime);

            var meleeCfg = MeleeCombatSystemConfig.I;
            float flankMult = meleeCfg != null ? meleeCfg.flankDamageMultiplier : 1f;
            float frontArcCos = meleeCfg != null
                ? math.cos(math.radians(meleeCfg.frontArcHalfAngleDegrees))
                : -2f;

            using var vEnts = _victims.ToEntityArray(Allocator.Temp);
            using var vFacs = _victims.ToComponentDataArray<FactionTag>(Allocator.Temp);
            var hits = new NativeList<Entity>(Allocator.Temp);

            for (int i = 0; i < riders.Length; i++)
            {
                var r = riders[i];
                if (!em.Exists(r) || !em.HasComponent<GallopState>(r)) continue;
                var s = em.GetComponentData<GallopState>(r);
                if (s.Active == 0) continue;
                if (em.HasComponent<Health>(r) && em.GetComponentData<Health>(r).Value <= 0) continue;

                // Damage may have changed the world since the last rider.
                _lk.Update(ref state);

                var fac = em.GetComponentData<FactionTag>(r).Value;
                var pos = em.GetComponentData<LocalTransform>(r).Position;
                float myRadius = _lk.Radius.TryGetComponent(r, out var rr) ? rr.Value : 0f;
                float trampleReach = myRadius + s.TrampleReach;
                int damage = em.HasComponent<Damage>(r) ? em.GetComponentData<Damage>(r).Value : 0;

                bool canStrike = damage > 0
                    && em.HasComponent<AttackCooldown>(r)
                    && em.GetComponentData<AttackCooldown>(r).Timer <= 0f
                    && (!em.HasComponent<Target>(r) || em.GetComponentData<Target>(r).Value == Entity.Null)
                    && !CombatLookups.Active(in _lk.TempDisarm, r);

                var done = em.GetBuffer<GallopTrampled>(r);
                hits.Clear();
                Entity strike = Entity.Null;
                float best = float.MaxValue;

                for (int v = 0; v < vEnts.Length; v++)
                {
                    var e = vEnts[v];
                    if (e == r) continue;
                    if (!Alliances.AreHostile(fac, vFacs[v].Value)) continue;
                    if (_lk.Flying.HasComponent(e)) continue;
                    if (!_lk.Health.TryGetComponent(e, out var vh) || vh.Value <= 0) continue;

                    float d = _lk.Extent(e).SurfaceDistXZ(pos);
                    if (d <= trampleReach && !Contains(done, e)) hits.Add(e);

                    if (canStrike && d <= MeleeCombatSystem.MeleeRange
                        && !CombatLookups.Active(in _lk.Invulnerable, e)
                        && (d < best || (d == best && e.Index < strike.Index)))
                    {
                        best = d;
                        strike = e;
                    }
                }

                // Trample: a share of the rider's attack, with its galloping bonus.
                if (hits.Length > 0 && damage > 0)
                {
                    int trample = (int)math.round(damage * (s.TramplePct / 100f) * (1f + s.DealtPct / 100f));

                    // A SPEARMAN IN THE WAY (decision 123): he is not trampled.
                    // The gallop ends on him - the horse stops passing through
                    // units - and the rider takes the reflected hit.
                    Entity spear = Entity.Null;
                    for (int h = 0; h < hits.Length && spear == Entity.Null; h++)
                        if (em.HasComponent<UnitTypeId>(hits[h]) && AlanthorActiveHelper.IsSpearman(
                                em.GetComponentData<UnitTypeId>(hits[h]).Value.ToString()))
                            spear = hits[h];
                    if (spear != Entity.Null)
                    {
                        int back = (int)math.round(trample * (s.SpearReflectPct / 100f));
                        if (back > 0)
                            SpellDamage.Apply(em, r, back, DamageType.Melee,
                                em.GetComponentData<FactionTag>(spear).Value);
                        EndGallop(em, r);
                        continue;
                    }

                    int already = em.GetBuffer<GallopTrampled>(r).Length;
                    for (int h = 0; h < hits.Length; h++)
                    {
                        if (s.MaxTramples > 0 && already >= s.MaxTramples) break;
                        if (!em.Exists(hits[h])) continue;
                        if (SpellDamage.Apply(em, hits[h], trample, DamageType.Melee, fac) > 0)
                            CombatDamageHelper.TrackLastDamager(em, ecb, r, hits[h], elapsed);
                        em.GetBuffer<GallopTrampled>(r).Add(new GallopTrampled { Value = hits[h] });
                        already++;
                    }
                    // Spent: the trample is lost after that many units.
                    if (s.MaxTramples > 0 && already >= s.MaxTramples)
                    {
                        EndGallop(em, r);
                        continue;
                    }
                }

                // Strike in passing (the target may have died to the trample).
                if (strike != Entity.Null && em.Exists(strike)
                    && em.GetComponentData<Health>(strike).Value > 0)
                {
                    _lk.Update(ref state);
                    MeleeCombatSystem.Swing(em, ecb, in _lk, r, strike, elapsed, flankMult, frontArcCos);
                }
            }
            hits.Dispose();
        }

        /// <summary>The gallop is over now; the rider rides up to the next
        /// one from nothing.</summary>
        private static void EndGallop(EntityManager em, Entity r)
        {
            if (!em.Exists(r) || !em.HasComponent<GallopState>(r)) return;
            var s = em.GetComponentData<GallopState>(r);
            s.Active = 0;
            s.ActiveSeconds = 0f;
            s.MovingSeconds = 0f;
            em.SetComponentData(r, s);
            if (em.HasBuffer<GallopTrampled>(r)) em.GetBuffer<GallopTrampled>(r).Clear();
        }

        private static bool Contains(DynamicBuffer<GallopTrampled> buf, Entity e)
        {
            for (int i = 0; i < buf.Length; i++)
                if (buf[i].Value == e) return true;
            return false;
        }
    }
}
