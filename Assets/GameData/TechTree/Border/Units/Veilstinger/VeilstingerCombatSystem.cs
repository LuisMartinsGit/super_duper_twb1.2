// VeilstingerCombatSystem.cs
// How a Veilstinger fights (docs/Design/Curse_And_Shardroot.md § "Links between the
// curse's creatures"). From very far, with two darts out of its lance: one at the enemy it
// is after (TargetingSystem's Target), one at the nearest other one, or both at the one
// there is. It stands still to shoot.
//
// Linked to others it does not shoot at anybody itself: the point over the group does it
// for all of them (VeilstingerLinkSystem). It only walks until one of them reaches
// somebody.
//
// The darts are ordinary projectiles (VeilstingerShot, ProjectileSystem). Every number
// about them is on the unit's SO.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using static TheWaningBorder.Core.MathUtil;

namespace TheWaningBorder.Border
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(TargetingSystem))]
    public partial struct VeilstingerCombatSystem : ISystem
    {
        /// <summary>The end of the lance when a dart leaves it (right, up, ahead), as the motion has it.</summary>
        private static readonly float3 Tip = new(0f, 3.8f, 0.6f);
        // The two darts leave together. The second flies higher and arrives a little later, so that
        // one sees two of them even when both go to the same enemy.
        private const float FirstArc = 0.04f, SecondArc = 0.22f, SecondSpeed = 0.85f;
        /// <summary>How far inside its reach it stops, so that a step back of the other does not
        /// set it walking again.</summary>
        private const float ComeNearer = 2f;

        // The patrol of the Patrol Defense scenario looks for its enemies here: its movement is
        // driven from outside, which TargetingSystem takes for a unit that is on its way.
        private const float ScenarioPatrolRange = 30f;

        private EntityQuery _enemies;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<VeilstingerState>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            _enemies = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<LocalTransform, FactionTag, Health>()
                .WithAny<UnitTag, BuildingTag>()
                .Build(ref state);
        }

        public void OnUpdate(ref SystemState state)
        {
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            float dt = SystemAPI.Time.DeltaTime;
            float time = (float)SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime);
            var em = state.EntityManager;
            var others = new Others();

            foreach (var (transform, target, veilState, link, damage, faction, health, entity) in SystemAPI
                .Query<RefRO<LocalTransform>, RefRW<Target>, RefRW<VeilstingerState>, RefRO<VeilstingerLink>, RefRO<Damage>, RefRO<FactionTag>, RefRO<Health>>()
                .WithAll<BorderUnitTag>()
                .WithEntityAccess())
            {
                if (health.ValueRO.Value <= 0) continue;
                ref var tgt = ref target.ValueRW;
                ref var vs = ref veilState.ValueRW;
                float3 pos = transform.ValueRO.Position;
                var side = faction.ValueRO.Value;
                if (vs.CooldownTimer > 0f) vs.CooldownTimer -= dt;

                bool holds = TransientState.Active<HoldPositionTag>(em, entity) || TargetingSystem.IsFixedMount(em, entity);
                bool patrols = holds && em.HasComponent<PatrolTag>(entity);
                if (patrols) tgt.Value = others.Nearest(em, _enemies, pos, side, Entity.Null, ScenarioPatrolRange, out _);

                if (tgt.Value != Entity.Null && (!em.Exists(tgt.Value) || em.GetComponentData<Health>(tgt.Value).Value <= 0))
                    tgt.Value = Entity.Null;

                // The point shoots for it. Whoever it is after, one of the group has reached
                // somebody: it stays where it is.
                if (link.ValueRO.Linked && link.ValueRO.Aim != Entity.Null)
                {
                    vs.Target1 = link.ValueRO.Aim;
                    vs.Target2 = Entity.Null;
                    vs.AimTimer = 0f;
                    if (!patrols && em.Exists(vs.Target1))
                        TargetGeometry.StopAndFace(ecb, em, entity, em.GetComponentData<LocalTransform>(vs.Target1).Position, dt);
                    continue;
                }
                if (tgt.Value == Entity.Null)
                {
                    vs.Target1 = vs.Target2 = Entity.Null;
                    vs.AimTimer = 0f;
                    continue;
                }

                vs.Target1 = tgt.Value;
                var body = TargetGeometry.Extent(em, tgt.Value);
                float d = body.SurfaceDistXZ(pos);
                // Shooting down reaches farther, shooting up less far (HeightAdvantage), as for every shooter.
                float reach = vs.MaxRange * HeightAdvantage.Multiplier(pos.y, body.Center.y);

                if (d < vs.MinRange)
                {
                    if (!holds) GoTo(em, ref ecb, entity, pos + math.normalizesafe(pos - body.Center) * (vs.MinRange - d + 3f));
                    continue;
                }
                if (d > reach)
                {
                    // Holding its place it keeps its aim, so that whoever steps back into reach is shot at once.
                    if (holds) continue;
                    vs.AimTimer = 0f;
                    GoTo(em, ref ecb, entity, body.ApproachPoint(pos, math.max(1f, reach - ComeNearer)));
                    continue;
                }

                if (!patrols) TargetGeometry.StopAndFace(ecb, em, entity, body.Center, dt);
                vs.AimTimer += dt;
                if (link.ValueRO.Linked || vs.AimTimer < vs.AimTimeRequired || vs.CooldownTimer > 0f) continue;

                vs.Target2 = others.Nearest(em, _enemies, pos, side, tgt.Value, reach, out _);
                Shoot(em, ref ecb, entity, side, pos, damage.ValueRO.Value, tgt.Value, FirstArc, 1f, time);
                Shoot(em, ref ecb, entity, side, pos, damage.ValueRO.Value,
                    vs.Target2 != Entity.Null ? vs.Target2 : tgt.Value, SecondArc, SecondSpeed, time);
                vs.CooldownTimer = vs.FireCooldown;
                vs.AimTimer = 0f;
            }
            others.Dispose();
        }

        private static void Shoot(EntityManager em, ref EntityCommandBuffer ecb, Entity self, Faction side, float3 pos, int damage,
            Entity at, float arc, float slower, float time)
        {
            float3 there = em.GetComponentData<LocalTransform>(at).Position;
            // From a wall-walk the wall bonus replaces the height (docs/Design/Combat_Pacing.md
            // § Fighting from a wall-walk). Each dart by the height of its own target.
            float high = CombatDamageHelper.AttackerHeightOrWallMult(em, self, HeightAdvantage.Multiplier(pos.y, there.y));
            var kind = em.HasComponent<DamageTypeData>(self) ? em.GetComponentData<DamageTypeData>(self).Value : DamageType.Ranged;
            float speed = TechCatalog.Unit("Veilstinger").projectileSpeed * slower;
            VeilstingerShot.Fire(em, ref ecb, VeilstingerShot.Muzzle(pos, there, Tip), at, self, side,
                math.max(1, (int)math.round(damage * high)), kind, speed, arc, time);
        }

        private static void GoTo(EntityManager em, ref EntityCommandBuffer ecb, Entity self, float3 there)
        {
            var dest = new DesiredDestination { Position = there, Has = 1 };
            if (em.HasComponent<DesiredDestination>(self)) ecb.SetComponent(self, dest);
            else ecb.AddComponent(self, dest);
        }

        /// <summary>
        /// Everybody who could be shot at, copied on first need and once a tick, with a grid over
        /// them: a shot asks for the nearest and must not look at the whole map (2026-10-16).
        /// The grid only narrows who is looked at.
        /// </summary>
        private struct Others
        {
            private const float Cell = 16f;
            private bool _taken;
            private NativeArray<Entity> _e;
            private NativeArray<LocalTransform> _at;
            private NativeArray<FactionTag> _side;
            private NativeArray<Health> _hp;
            private NativeParallelMultiHashMap<int, int> _grid;

            private static int Key(int x, int z) => (x * 73856093) ^ (z * 19349663);

            private void Take(EntityQuery q)
            {
                if (_taken) return;
                _e = q.ToEntityArray(Allocator.Temp);
                _at = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                _side = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                _hp = q.ToComponentDataArray<Health>(Allocator.Temp);
                _grid = new NativeParallelMultiHashMap<int, int>(math.max(1, _e.Length), Allocator.Temp);
                for (int i = 0; i < _e.Length; i++)
                    _grid.Add(Key((int)math.floor(_at[i].Position.x / Cell), (int)math.floor(_at[i].Position.z / Cell)), i);
                _taken = true;
            }

            public Entity Nearest(EntityManager em, EntityQuery q, float3 pos, Faction side, Entity not, float range, out float dist)
            {
                Take(q);
                int best = -1;
                float bestD = float.MaxValue;
                int x0 = (int)math.floor((pos.x - range) / Cell) - 1, x1 = (int)math.floor((pos.x + range) / Cell) + 1;
                int z0 = (int)math.floor((pos.z - range) / Cell) - 1, z1 = (int)math.floor((pos.z + range) / Cell) + 1;
                for (int cz = z0; cz <= z1; cz++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    if (!_grid.TryGetFirstValue(Key(cx, cz), out int i, out var it)) continue;
                    do
                    {
                        if (_hp[i].Value <= 0 || _e[i] == not || !Alliances.AreHostile(side, _side[i].Value)) continue;
                        float d = DistXZ(pos, _at[i].Position);
                        if (d > range || !StableOrder.Nearer(em, d, _e[i], bestD, best < 0 ? Entity.Null : _e[best])) continue;
                        // Whom the curse leaves alone (Age_1_Feraldis.md) it does not shoot in passing either.
                        if (em.HasComponent<CurseSpared>(_e[i])) continue;
                        best = i;
                        bestD = d;
                    } while (_grid.TryGetNextValue(out i, ref it));
                }
                dist = bestD;
                return best < 0 ? Entity.Null : _e[best];
            }

            public void Dispose()
            {
                if (!_taken) return;
                _e.Dispose();
                _at.Dispose();
                _side.Dispose();
                _hp.Dispose();
                _grid.Dispose();
            }
        }
    }
}
