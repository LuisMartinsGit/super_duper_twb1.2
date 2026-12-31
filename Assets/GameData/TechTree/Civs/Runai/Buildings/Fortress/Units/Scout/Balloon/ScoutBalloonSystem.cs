// ScoutBalloonSystem.cs
// Flies the balloons the Runai Scouts send, ends the ones whose time is up, and has
// every Scout of a side with Scouting Balloons leave one behind now and then.
// docs/Design/Age_1_Runai.md § 6.7
//
// An ended balloon gets Health 0 and is DeathSystem's from there on (ScoutBalloon.cs).

using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.World.Terrain;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Runai
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class ScoutBalloonSystem : SystemBase
    {
        public const string Tech = "Runai_ScoutingBalloons";

        private EntityQuery _balloons;
        private EntityQuery _scouts;

        protected override void OnCreate()
        {
            _balloons = GetEntityQuery(ComponentType.ReadWrite<ScoutBalloon>(), ComponentType.ReadWrite<Health>());
            _scouts = GetEntityQuery(ComponentType.ReadWrite<ScoutBalloonDrop>(), ComponentType.ReadOnly<Health>());
        }

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (!_balloons.IsEmptyIgnoreFilter) Fly(dt);
            if (!_scouts.IsEmptyIgnoreFilter) LeaveBehind(dt);
        }

        private void Fly(float dt)
        {
            float step = TechCatalog.Unit(RunaiScoutBalloon.Id).speed * dt;
            TerrainUtility.GetPlayableBounds(out var min, out var max);

            foreach (var (balloon, health, place) in SystemAPI
                .Query<RefRW<ScoutBalloon>, RefRW<Health>, RefRW<LocalTransform>>())
            {
                if (health.ValueRO.Value <= 0) continue;
                ref var b = ref balloon.ValueRW;
                bool ended;
                if (b.Hangs)
                {
                    b.TimeLeft -= dt;
                    ended = b.TimeLeft <= 0f;
                }
                else
                {
                    float3 p = place.ValueRO.Position + b.Heading * step;
                    ended = p.x < min.x || p.z < min.y || p.x > max.x || p.z > max.y;
                    if (!ended)
                    {
                        place.ValueRW.Position = RunaiScoutBalloon.OnGround(p);
                        place.ValueRW.Rotation = quaternion.LookRotationSafe(b.Heading, math.up());
                    }
                }
                if (!ended) continue;
                b.Ended = 1;
                health.ValueRW.Value = 0;
            }
        }

        private void LeaveBehind(float dt)
        {
            var research = FactionResearchState.Instance;
            if (research == null) return;
            var cfg = ComponentConfig.Require<ScoutBalloonSystemConfig>();
            if (cfg == null) return;
            var em = EntityManager;

            var due = new NativeList<Entity>(Allocator.Temp);
            foreach (var (drop, health, place, faction, scout) in SystemAPI
                .Query<RefRW<ScoutBalloonDrop>, RefRO<Health>, RefRO<LocalTransform>, RefRO<FactionTag>>()
                .WithEntityAccess())
            {
                if (health.ValueRO.Value <= 0 || !research.HasResearched(faction.ValueRO.Value, Tech)) continue;
                ref var d = ref drop.ValueRW;
                d.Seconds = math.min(d.Seconds + dt, cfg.dropSeconds);
                if (d.Seconds >= cfg.dropSeconds && !HangsOver(em, d.Last, place.ValueRO.Position, cfg.sameSpotRadius))
                    due.Add(scout);
            }

            // Each gets a network number as it is made, so in an order that is the same for everybody.
            StableOrder.Sort(em, due);
            for (int i = 0; i < due.Length; i++)
            {
                var scout = due[i];
                var made = RunaiScoutBalloon.Leave(em, em.GetComponentData<LocalTransform>(scout).Position,
                    em.GetComponentData<FactionTag>(scout).Value);
                em.SetComponentData(scout, new ScoutBalloonDrop { Last = made });
            }
            due.Dispose();
        }

        /// <summary>Is the last one it left still over this spot?</summary>
        private static bool HangsOver(EntityManager em, Entity last, float3 at, float radius)
            => last != Entity.Null && em.Exists(last) && em.HasComponent<ScoutBalloon>(last)
               && em.GetComponentData<Health>(last).Value > 0
               && math.distancesq(em.GetComponentData<LocalTransform>(last).Position.xz, at.xz) < radius * radius;
    }
}
