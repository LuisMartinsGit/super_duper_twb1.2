// ArcherySkillSystem.cs
// The clocks of the Archery Range skills (ArcherySkills.cs), every tick:
//   * Charged Shot and Arrow Shower cooldowns count down;
//   * an Arrow Shower waits out its warning (TelegraphSeconds, in NextIn) and
//     then drops its arrows, evenly over its seconds;
//   * the Pavise is up once its crossbowman has stood still long enough and
//     down the moment he moves (measured from his own sampled position).
// The skills trigger at the shot (RangedCombatSystem.Fire -> ArcherySkills);
// the Pavise's armour is read at the damage site (CombatDamageHelper).
//
// Deterministic: fixed sim step, query order.

using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using TheWaningBorder.Combat;

namespace TheWaningBorder.Abilities
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(RangedCombatSystem))]
    public partial class ArcherySkillSystem : SystemBase
    {
        private EntityQuery _showers;

        protected override void OnCreate()
        {
            RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            _showers = GetEntityQuery(ComponentType.ReadWrite<ArrowShowerState>(),
                ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<Health>(),
                ComponentType.Exclude<DeathAnimationState>());
        }

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            var em = EntityManager;

            foreach (var cs in SystemAPI.Query<RefRW<ChargedShotState>>())
            {
                float left = cs.ValueRO.CooldownRemaining;
                if (left > 0f) cs.ValueRW.CooldownRemaining = left > dt ? left - dt : 0f;
            }

            // Standing still = slower than this, from his own sampled position.
            float tol = AlanthorPassiveTuning.StillSpeed * dt;
            foreach (var (pv, xf) in SystemAPI.Query<RefRW<PaviseState>, RefRO<LocalTransform>>())
            {
                var v = pv.ValueRO;
                var p = xf.ValueRO.Position;
                float dx = p.x - v.LastX, dz = p.z - v.LastZ;
                v.LastX = p.x; v.LastZ = p.z;
                if (dx * dx + dz * dz > tol * tol)
                {
                    v.StillTimer = 0f;
                    v.Ready = 0;
                }
                else
                {
                    v.StillTimer += dt;
                    if (v.StillTimer >= v.StillSeconds) v.Ready = 1;
                }
                pv.ValueRW = v;
            }

            // Arrow Shower: cooldown, and the arrows of a falling one.
            if (_showers.IsEmptyIgnoreFilter) return;
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(World.Unmanaged);
            float time = (float)SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime);
            using var ents = _showers.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                var e = ents[i];
                var sh = em.GetComponentData<ArrowShowerState>(e);
                if (sh.CooldownRemaining <= 0f && sh.ArrowsLeft == 0) continue;
                if (sh.CooldownRemaining > 0f)
                    sh.CooldownRemaining = sh.CooldownRemaining > dt ? sh.CooldownRemaining - dt : 0f;

                if (sh.ArrowsLeft > 0)
                {
                    if (em.GetComponentData<Health>(e).Value <= 0) sh.ArrowsLeft = 0;
                    else
                    {
                        sh.NextIn -= dt;
                        if (sh.NextIn <= 0f)
                        {
                            int ordinal = sh.Arrows - sh.ArrowsLeft;
                            ArcherySkills.ShowerArrow(em, ref ecb, e, in sh, ordinal, time + ordinal * 0.001f);
                            sh.ArrowsLeft--;
                            sh.NextIn += sh.Arrows > 0 ? sh.Seconds / sh.Arrows : 0f;
                        }
                    }
                }
                em.SetComponentData(e, sh);
            }
        }
    }
}
