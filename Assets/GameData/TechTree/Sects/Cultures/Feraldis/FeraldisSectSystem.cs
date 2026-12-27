// FeraldisSectSystem.cs
// The parts of the Feraldis sects that run by themselves (docs/Design/Sects.md
// § 6): the Ash Pyre's heat, the Chain Altar forgetting, those an Ashblade set
// alight and the Chaincaster's root. The rest hangs on blows and deaths: FeraldisSects.cs.

using TheWaningBorder.Combat;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Sects
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(DeathSystem))]
    public partial class FeraldisSectSystem : SystemBase
    {
        private const float HeatInterval = 1f;
        private SimCadence.Periodic _heat;

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            bool heat = _heat.Due(dt, HeatInterval);
            if (dt <= 0f) return;
            var em = EntityManager;
            var cfg = FeraldisSects.Cfg;

            foreach (var grief in SystemAPI.Query<RefRW<AltarGrief>>())
                if (grief.ValueRO.Deaths > 0 && (grief.ValueRW.Left -= dt) <= 0f) grief.ValueRW = default;

            if (heat) Heat(em, cfg);
            Burn(em, dt);
            Root(em, cfg, dt);
        }

        private void Heat(EntityManager em, FeraldisSectsConfig cfg)
        {
            foreach (var (at, faction, hp, pyre) in SystemAPI
                         .Query<RefRO<LocalTransform>, RefRO<FactionTag>, RefRO<Health>>()
                         .WithAll<AshPyreTag>().WithNone<UnderConstruction>().WithEntityAccess())
            {
                if (hp.ValueRO.Value <= 0) continue;
                var owner = faction.ValueRO.Value;
                float2 centre = at.ValueRO.Position.xz, half = FeraldisSects.HalfSize(em, pyre);
                foreach (var (health, xf, theirs, unit) in SystemAPI
                             .Query<RefRW<Health>, RefRO<LocalTransform>, RefRO<FactionTag>>()
                             .WithAll<UnitTag>().WithEntityAccess())
                {
                    if (health.ValueRO.Value <= 0 || !Alliances.AreHostile(owner, theirs.ValueRO.Value)
                        || FeraldisSects.FromWalls(xf.ValueRO.Position.xz, centre, half) > cfg.pyreHeatReach) continue;
                    // Heat, not fire: what fire does to a unit does not count here.
                    int damage = DamageOverTime.ScaleTick(em, unit, false, cfg.pyreHeatPerSecond * HeatInterval);
                    ref var h = ref health.ValueRW;
                    DamageOverTime.Commit(em, unit, ref h, damage, true, owner);
                }
            }
        }

        private void Burn(EntityManager em, float dt)
        {
            var over = new NativeList<Entity>(Allocator.Temp);
            foreach (var (burn, health, unit) in SystemAPI.Query<RefRW<AshBurn>, RefRW<Health>>().WithEntityAccess())
            {
                ref var b = ref burn.ValueRW;
                b.Remaining -= dt;
                if (health.ValueRO.Value > 0)
                {
                    int whole = DamageOverTime.Accrue(em, unit, true, b.DamagePerSecond * dt, ref b.Accumulator);
                    ref var h = ref health.ValueRW;
                    DamageOverTime.Commit(em, unit, ref h, whole, true, b.Source);
                }
                if (b.Remaining <= 0f || health.ValueRO.Value <= 0) over.Add(unit);
            }
            for (int i = 0; i < over.Length; i++) em.RemoveComponent<AshBurn>(over[i]);
            over.Dispose();
        }

        private void Root(EntityManager em, FeraldisSectsConfig cfg, float dt)
        {
            var rooted = new NativeList<Entity>(Allocator.Temp);
            foreach (var (trait, target, at, faction, hp) in SystemAPI
                         .Query<RefRW<ChaincasterTrait>, RefRO<Target>, RefRO<LocalTransform>, RefRO<FactionTag>, RefRO<Health>>())
            {
                if (trait.ValueRO.Cooldown > 0f) { trait.ValueRW.Cooldown -= dt; continue; }
                var prey = target.ValueRO.Value;
                if (hp.ValueRO.Value <= 0 || !CanRoot(em, prey, faction.ValueRO.Value) || rooted.Contains(prey)) continue;
                float range = trait.ValueRO.Range;
                if (math.distancesq(em.GetComponentData<LocalTransform>(prey).Position.xz, at.ValueRO.Position.xz) > range * range) continue;
                trait.ValueRW.Cooldown = cfg.chaincasterRootCooldown;
                rooted.Add(prey);
            }
            for (int i = 0; i < rooted.Length; i++)
            {
                var d = TransientState.Active<SpellDebuff>(em, rooted[i]) ? em.GetComponentData<SpellDebuff>(rooted[i]) : default;
                d.SpeedReduction = 1f;
                d.TimeRemaining = math.max(d.TimeRemaining, cfg.chaincasterRootSeconds);
                TransientState.Set(em, rooted[i], d);
            }
            rooted.Dispose();
        }

        /// <summary>An enemy unit that is not held already; never a hero or a giant.</summary>
        private static bool CanRoot(EntityManager em, Entity prey, Faction by)
            => prey != Entity.Null && em.Exists(prey) && em.HasComponent<UnitTag>(prey) && em.HasComponent<LocalTransform>(prey)
               && em.HasComponent<FactionTag>(prey) && Alliances.AreHostile(by, em.GetComponentData<FactionTag>(prey).Value)
               && em.HasComponent<Health>(prey) && em.GetComponentData<Health>(prey).Value > 0
               && !em.HasComponent<GreatUnit>(prey) && !em.HasComponent<TheWaningBorder.Abilities.UniqueUnitTag>(prey)
               && !(TransientState.Active<SpellDebuff>(em, prey) && em.GetComponentData<SpellDebuff>(prey).SpeedReduction >= 1f);
    }
}
