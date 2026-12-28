// TargetingSystem.Commands.cs
// Combat-component init + player/AI AttackCommand processing + stale-command cleanup.
// Partial of TargetingSystem.cs -- split 2026-08-12 for readability.

using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using static TheWaningBorder.Core.MathUtil;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;

namespace TheWaningBorder.Combat
{
    public partial struct TargetingSystem : ISystem
    {
        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        private void InitializeCombatComponents(ref SystemState state, ref EntityCommandBuffer ecb)
        {
            // Initialize GuardPoint for units that don't have one
            // Skip border units — long-range hunters driven by BorderAISystem wave dispatch;
            // the 20m guard leash below would yank them home mid-march.
            foreach (var (transform, entity) in SystemAPI.Query<RefRO<LocalTransform>>()
                .WithAll<UnitTag>()
                .WithNone<GuardPoint>()
                .WithNone<BorderUnitTag>()
                .WithEntityAccess())
            {
                TransientState.Set(ecb, entity, new GuardPoint
                {
                    Position = transform.ValueRO.Position,
                    Has = 1
                });
            }

            // Initialize AttackCooldown for units that don't have one. Not for the two
            // creatures of the curse that fight by a system and a clock of their own: with
            // one, MeleeCombatSystem took them for melee fighters, walked them up to their
            // target and struck with them on top of what they shot (2026-12-28).
            foreach (var (tag, entity) in SystemAPI.Query<RefRO<UnitTag>>()
                .WithNone<AttackCooldown>()
                .WithNone<VeilstingerState>()
                .WithNone<GodsplinterState>()
                .WithEntityAccess())
            {
                ecb.AddComponent(entity, new AttackCooldown
                {
                    Cooldown = 1.5f,
                    Timer = 0f
                });
            }
        }

        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        private void ProcessAttackCommands(ref SystemState state, ref EntityCommandBuffer ecb)
        {
            var em = state.EntityManager;

            foreach (var (attackCmd, transform, entity) in SystemAPI
                .Query<RefRO<AttackCommand>, RefRO<LocalTransform>>()
                .WithAll<UnitTag>()
                .WithEntityAccess())
            {
                // Check if unit is actively moving by player command
                if (em.HasComponent<DesiredDestination>(entity))
                {
                    var dd = em.GetComponentData<DesiredDestination>(entity);
                    if (dd.Has != 0)
                    {
                        bool isReturningToGuard = false;
                        if (TransientState.Active<GuardPoint>(em, entity))
                        {
                            var gp = em.GetComponentData<GuardPoint>(entity);
                            if (gp.Has != 0)
                            {
                                var distToGuard = DistXZ(dd.Position, gp.Position);
                                isReturningToGuard = distToGuard < 1f;
                            }
                        }

                        if (!isReturningToGuard)
                        {
                            // Only strip AttackCommand if BOTH Target component and
                            // the AttackCommand's own target are null — prevents race
                            // where Target hasn't been set from AttackCommand yet.
                            var currentTarget = em.GetComponentData<Target>(entity);
                            if (currentTarget.Value == Entity.Null
                                && attackCmd.ValueRO.Target == Entity.Null)
                            {
                                TransientState.Clear<AttackCommand>(em, ecb, entity);
                                continue;
                            }
                        }
                    }
                }

                var target = attackCmd.ValueRO.Target;
                // Validate target exists
                if (target == Entity.Null || !em.Exists(target))
                {
                    HoldTheField(em, ref ecb, entity, transform.ValueRO.Position);
                    TransientState.Clear<AttackCommand>(em, ecb, entity);
                    continue;
                }
                // Validate target is alive
                if (em.HasComponent<Health>(target))
                {
                    var targetHealth = em.GetComponentData<Health>(target);
                    if (targetHealth.Value <= 0)
                    {
                        HoldTheField(em, ref ecb, entity, transform.ValueRO.Position);
                        TransientState.Clear<AttackCommand>(em, ecb, entity);
                        continue;
                    }
                }

                // Set guard point if not already set
                if (TransientState.Active<GuardPoint>(em, entity))
                {
                    var gp = em.GetComponentData<GuardPoint>(entity);
                    if (gp.Has == 0)
                    {
                        gp.Position = transform.ValueRO.Position;
                        gp.Has = 1;
                        ecb.SetComponent(entity, gp);
                    }
                }
                else
                {
                    TransientState.Set(ecb, entity, new GuardPoint
                    {
                        Position = transform.ValueRO.Position,
                        Has = 1
                    });
                }

                // Set target component (Target always present on combat units)
                ecb.SetComponent(entity, new Target { Value = target });

                // Clear destination when attacking
                if (em.HasComponent<DesiredDestination>(entity))
                {
                    ecb.SetComponent(entity, new DesiredDestination { Has = 0 });
                }
            }
        }
        /// <summary>
        /// An ORDERED target is gone (2026-10-22, Stances.md §2): the unit's
        /// guard point becomes where it stands, so it holds the field and
        /// takes on the rest of the enemy inside its leash instead of walking
        /// back to a stale point. An AUTO-acquired target (an attack-mover's
        /// or patroller's, UnitEngagement.AutoTarget) leaves the guard point
        /// alone: that is its march destination, and the march resumes.
        /// </summary>
        private static void HoldTheField(EntityManager em, ref EntityCommandBuffer ecb, Entity entity, float3 here)
        {
            if (TransientState.Active<UnitEngagement>(em, entity)
                && em.GetComponentData<UnitEngagement>(entity).AutoTarget != Entity.Null) return;
            if (TransientState.Active<AttackMoveCommand>(em, entity) || em.HasComponent<PatrolTag>(entity)) return;
            if (TransientState.Active<GuardPoint>(em, entity))
                ecb.SetComponent(entity, new GuardPoint { Position = here, Has = 1 });
            else
                TransientState.Set(ecb, entity, new GuardPoint { Position = here, Has = 1 });
        }

        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        private void CleanupStaleCommands(ref SystemState state, ref EntityCommandBuffer ecb)
        {
            var em = state.EntityManager;

            foreach (var (dd, staleTarget, entity) in SystemAPI
                .Query<RefRO<DesiredDestination>, RefRO<Target>>()
                .WithAll<AttackCommand>()
                .WithEntityAccess())
            {
                // Only clean up if unit has no active target
                if (staleTarget.ValueRO.Value != Entity.Null) continue;

                if (dd.ValueRO.Has == 0 && TransientState.Active<AttackCommand>(em, entity))
                {
                    TransientState.Clear<AttackCommand>(em, ecb, entity);
                }
            }
        }

        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        private void CleanupLastAttacker(ref SystemState state, ref EntityCommandBuffer ecb)
        {
            // Remove LastAttackerEntity ONLY when the attacker no longer exists,
            // not unconditionally. Earlier this stripped the component from every
            // entity each frame so combat systems had to re-add it on every hit
            // (4 archetype mutations per attacker per attack — measurable on a
            // 200-unit fight). Now the component sticks around as long as the
            // attacker entity is alive; combat systems still overwrite the value
            // when a new hit lands. (task-062 Q-12)
            var em = state.EntityManager;
            foreach (var (lastAttacker, entity) in SystemAPI.Query<RefRO<LastAttackerEntity>>()
                .WithEntityAccess())
            {
                if (!em.Exists(lastAttacker.ValueRO.Value))
                    TransientState.Clear<LastAttackerEntity>(em, ecb, entity);
            }
        }
    }
}