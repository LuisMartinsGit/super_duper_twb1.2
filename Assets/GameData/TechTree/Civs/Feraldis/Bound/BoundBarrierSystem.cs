// BoundBarrierSystem.cs
// The Rune of Rebuke (docs/Design/Feraldis_The_Bound.md): carries the units it
// threw, and while its sphere stands turns every hostile shot that comes in
// from outside back at whoever fired it. Units walk through the sphere freely,
// and a shot fired from inside it is not turned.

using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Navigation;
using TheWaningBorder.World.Terrain;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(RangedCombatSystem))]
    [UpdateBefore(typeof(ProjectileSystem))]
    public partial class BoundBarrierSystem : SystemBase
    {
        /// <summary>The sphere's centre above the bearer's feet.</summary>
        public const float CentreHeight = 1.5f;

        private EntityQuery _bound, _knocked, _shots;

        protected override void OnCreate()
        {
            _bound = GetEntityQuery(ComponentType.ReadOnly<BoundTimers>(), ComponentType.ReadOnly<BoundLoadout>(),
                ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<LocalTransform>());
            _knocked = GetEntityQuery(ComponentType.ReadWrite<BoundKnocked>(), ComponentType.ReadWrite<LocalTransform>());
            _shots = GetEntityQuery(ComponentType.ReadWrite<Projectile>(), ComponentType.ReadWrite<ArrowProjectile>(), ComponentType.ReadOnly<LocalTransform>());
        }

        protected override void OnUpdate()
        {
            if (_bound.IsEmptyIgnoreFilter && _knocked.IsEmptyIgnoreFilter) return;
            CompleteDependency();
            Carry(EntityManager, SystemAPI.Time.DeltaTime);
            if (!_shots.IsEmptyIgnoreFilter) Reflect(EntityManager, SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime));
        }

        private void Carry(EntityManager em, float dt)
        {
            if (_knocked.IsEmptyIgnoreFilter) return;
            using var list = _knocked.ToEntityArray(Allocator.Temp);
            foreach (var e in list)
            {
                var k = em.GetComponentData<BoundKnocked>(e);
                var xf = em.GetComponentData<LocalTransform>(e);
                float step = math.min(k.Left, BoundBindings.Cfg.pushSpeed * dt);
                float2 to = xf.Position.xz + k.Direction * step;
                k.Left -= step;
                // Walls, buildings and cliffs stop it.
                bool blocked = !NavGridQuery.IsWalkableAt(to.x, to.y, out _, out _);
                if (!blocked)
                {
                    xf.Position = TerrainUtility.SnapToTerrain(new float3(to.x, xf.Position.y, to.y));
                    em.SetComponentData(e, xf);
                }
                if (blocked || k.Left <= 0.001f) em.RemoveComponent<BoundKnocked>(e);
                else em.SetComponentData(e, k);
            }
        }

        private void Reflect(EntityManager em, double now)
        {
            using var bearers = _bound.ToEntityArray(Allocator.Temp);
            foreach (var bearer in bearers)
            {
                if (em.GetComponentData<Health>(bearer).Value <= 0) continue;
                var relic = BoundBindings.Reflecting(em, bearer);
                if (relic == null) continue;
                var faction = em.GetComponentData<FactionTag>(bearer).Value;
                float3 centre = em.GetComponentData<LocalTransform>(bearer).Position + new float3(0f, CentreHeight, 0f);
                float r2 = relic.castRadius * relic.castRadius;

                using var shots = _shots.ToEntityArray(Allocator.Temp);
                foreach (var s in shots)
                {
                    var p = em.GetComponentData<Projectile>(s);
                    if (!Alliances.AreHostile(faction, p.Faction)) continue;
                    float3 at = em.GetComponentData<LocalTransform>(s).Position;
                    if (math.distancesq(at, centre) > r2 || math.distancesq(p.Start, centre) <= r2) continue;

                    var a = em.GetComponentData<ArrowProjectile>(s);
                    var shooter = a.Shooter;
                    bool there = shooter != Entity.Null && em.Exists(shooter) && em.HasComponent<LocalTransform>(shooter)
                        && em.HasComponent<Health>(shooter) && em.GetComponentData<Health>(shooter).Value > 0;
                    float3 home = there ? em.GetComponentData<LocalTransform>(shooter).Position : p.Start;
                    float speed = math.max(1f, math.distance(p.Start.xz, p.End.xz) / math.max(0.05f, p.FlightTime));

                    p.Start = at;
                    p.KeepStartHeight = 1;
                    p.End = home;
                    p.Target = there ? shooter : Entity.Null;
                    p.Faction = faction;
                    p.StartTime = now;
                    p.FlightTime = math.max(0.05f, math.distance(at, home) / speed);
                    a.Shooter = bearer;
                    a.Velocity = math.normalizesafe(home + new float3(0f, 1f, 0f) - at, -a.Velocity) * speed;
                    em.SetComponentData(s, p);
                    em.SetComponentData(s, a);
                }
            }
        }
    }
}
