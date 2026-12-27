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
            RunDown(em, dt);
            WalkFire(em, dt);
            Chains(em, dt);
            EndHours(em, cfg, dt);
        }

        // ── the powers that last ──────────────────────────────────────────

        private EntityQuery _chained, _fires;

        protected override void OnCreate()
        {
            _chained = GetEntityQuery(ComponentType.ReadWrite<Chained>(), ComponentType.ReadWrite<Health>());
            _fires = GetEntityQuery(ComponentType.ReadOnly<BurningGround>(), ComponentType.ReadOnly<LocalTransform>());
        }

        /// <summary>Those that do nothing but run out.</summary>
        private void RunDown(EntityManager em, float dt)
        {
            foreach (var (g, on) in SystemAPI.Query<RefRW<GlowSpared>, EnabledRefRW<GlowSpared>>())
                if ((g.ValueRW.TimeRemaining -= dt) <= 0f) on.ValueRW = false;
            foreach (var (d, on) in SystemAPI.Query<RefRW<DrumBeat>, EnabledRefRW<DrumBeat>>())
                if ((d.ValueRW.TimeRemaining -= dt) <= 0f) on.ValueRW = false;
            foreach (var (s, on) in SystemAPI.Query<RefRW<Sundered>, EnabledRefRW<Sundered>>())
                if ((s.ValueRW.TimeRemaining -= dt) <= 0f) on.ValueRW = false;
            var gone = new NativeList<Entity>(Allocator.Temp);
            foreach (var (s, cloud) in SystemAPI.Query<RefRW<SmokeCloud>>().WithEntityAccess())
                if ((s.ValueRW.TimeRemaining -= dt) <= 0f) gone.Add(cloud);
            for (int i = 0; i < gone.Length; i++) em.DestroyEntity(gone[i]);
            gone.Dispose();
        }

        /// <summary>Walk the Pyre: whoever stands in burning ground mends.</summary>
        private void WalkFire(EntityManager em, float dt)
        {
            using var fires = _fires.ToComponentDataArray<BurningGround>(Allocator.Temp);
            using var at = _fires.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            foreach (var (walker, on, health, xf) in SystemAPI
                         .Query<RefRW<PyreWalker>, EnabledRefRW<PyreWalker>, RefRW<Health>, RefRO<LocalTransform>>())
            {
                if ((walker.ValueRW.TimeRemaining -= dt) <= 0f) on.ValueRW = false;
                var hp = health.ValueRO;
                if (hp.Value <= 0 || hp.Value >= hp.Max) continue;
                bool inFire = false;
                for (int i = 0; i < fires.Length && !inFire; i++)
                    inFire = fires[i].TimeRemaining > 0f
                             && math.distancesq(at[i].Position.xz, xf.ValueRO.Position.xz) <= fires[i].Radius * fires[i].Radius;
                if (!inFire) continue;
                walker.ValueRW.Accumulator += walker.ValueRO.MendPerSecond * dt;
                int whole = (int)walker.ValueRO.Accumulator;
                walker.ValueRW.Accumulator -= whole;
                health.ValueRW.Value = math.min(hp.Max, hp.Value + whole);
            }
        }

        /// <summary>One Chain: what each of a group lost since the last look, in part to all the others.</summary>
        private void Chains(EntityManager em, float dt)
        {
            if (_chained.IsEmpty) return;
            using var ents = _chained.ToEntityArray(Allocator.Temp);
            using var links = _chained.ToComponentDataArray<Chained>(Allocator.Temp);
            using var healths = _chained.ToComponentDataArray<Health>(Allocator.Temp);
            var suffered = new NativeHashMap<int, int>(8, Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                suffered.TryGetValue(links[i].Group, out int sum);
                suffered[links[i].Group] = sum + math.max(0, links[i].LastHealth - healths[i].Value);
            }
            for (int i = 0; i < ents.Length; i++)
            {
                var c = links[i];
                var hp = healths[i];
                if (hp.Value > 0)
                {
                    int others = suffered[c.Group] - math.max(0, c.LastHealth - hp.Value);
                    c.Accumulator = math.min(c.Accumulator + others * c.Share, math.max(0, c.Cap - c.Taken) + 0.999f);
                    int whole = math.min((int)c.Accumulator, c.Cap - c.Taken);
                    if (whole > 0)
                    {
                        c.Accumulator -= whole;
                        if (!TransientState.Active<Invulnerable>(em, ents[i]))
                        {
                            c.Taken += whole;
                            DamageOverTime.Commit(em, ents[i], ref hp, whole, true, c.Source);
                            em.SetComponentData(ents[i], hp);
                        }
                    }
                }
                c.LastHealth = hp.Value;
                c.TimeRemaining -= dt;
                em.SetComponentData(ents[i], c);
                if (c.TimeRemaining <= 0f || hp.Value <= 0) em.SetComponentEnabled<Chained>(ents[i], false);
            }
            suffered.Dispose();
        }

        /// <summary>Final Hour runs out: whoever is nearly dead dies, and bursts.</summary>
        private void EndHours(EntityManager em, FeraldisSectsConfig cfg, float dt)
        {
            var over = new NativeList<Entity>(Allocator.Temp);
            foreach (var (hour, unit) in SystemAPI.Query<RefRW<FinalHour>>().WithEntityAccess())
                if ((hour.ValueRW.TimeRemaining -= dt) <= 0f) over.Add(unit);
            for (int i = 0; i < over.Length; i++)
            {
                var e = over[i];
                em.SetComponentEnabled<FinalHour>(e, false);
                // Another ward (Lifeline) that lasts longer still holds it up.
                if (TransientState.Active<SectDeathWard>(em, e))
                {
                    if (em.GetComponentData<SectDeathWard>(e).TimeRemaining > FeraldisSects.WardMargin + 0.5f) continue;
                    em.SetComponentEnabled<SectDeathWard>(e, false);
                }
                var hp = em.GetComponentData<Health>(e);
                if (hp.Value >= hp.Max * cfg.finalHourMercy) continue;
                hp.Value = 0;
                em.SetComponentData(e, hp);
                FeraldisSects.HourBurst(em, e, em.GetComponentData<FinalHour>(e));
            }
            over.Dispose();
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
