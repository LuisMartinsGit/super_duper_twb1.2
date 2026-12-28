// FeraldisHeroSystem.cs
// What lasts of the Feraldis sect heroes' abilities (docs/Design/Sects.md § 6).
// The rules themselves are in FeraldisHeroes.cs.

using TheWaningBorder.Combat;
using TheWaningBorder.Feraldis;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Sects
{
    /// <summary>Before RitualSystem: a giant that Up Again stands up must not have
    /// been written off by its building in between.</summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(RitualSystem))]
    public partial class FeraldisHeroSystem : SystemBase
    {
        private const float Pulse = 0.5f, Holds = 0.75f;
        /// <summary>Parts the account's time is kept in; the oldest is dropped whole.</summary>
        private const int AccountParts = 6;
        private SimCadence.Periodic _pulse, _second, _part;
        private EntityQuery _taken, _crumbling;

        protected override void OnCreate()
        {
            _taken = GetEntityQuery(ComponentType.ReadWrite<TakenOn>());
            _crumbling = GetEntityQuery(ComponentType.ReadWrite<Crumbling>(), ComponentType.ReadWrite<Health>());
        }

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            bool pulse = _pulse.Due(dt, Pulse), second = _second.Due(dt, 1f);
            bool part = _part.Due(dt, math.max(1f, FeraldisSects.Cfg.accountSeconds) / AccountParts);
            if (dt <= 0f) return;
            var em = EntityManager;

            FeraldisHeroes.RaiseFallen(em);
            if (!_taken.IsEmpty) CarryPain(em, dt);
            FeelPain(second);
            if (!_crumbling.IsEmptyIgnoreFilter) Crumble(em, dt);
            foreach (var (s, on) in SystemAPI.Query<RefRW<LooseStones>, EnabledRefRW<LooseStones>>())
                if ((s.ValueRW.TimeRemaining -= dt) <= 0f) on.ValueRW = false;
            foreach (var (s, on) in SystemAPI.Query<RefRW<StoodDown>, EnabledRefRW<StoodDown>>())
                if ((s.ValueRW.TimeRemaining -= dt) <= 0f) on.ValueRW = false;
            if (pulse) FeraldisHeroes.Loosen(em, Holds);
            if (part) AgeAccounts(em);
        }

        /// <summary>Take It On: what the other half of the damage came to goes to the bearer.</summary>
        private void CarryPain(EntityManager em, float dt)
        {
            using var ents = _taken.ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
            {
                var t = em.GetComponentData<TakenOn>(e);
                int now = em.GetComponentData<Health>(e).Value;
                float burned = FeraldisHeroes.Burned(em, e);
                float lost = math.max(0f, t.LastHealth - now - math.max(0f, burned - t.LastBurned));
                t.Accumulator += lost * t.Share / math.max(0.01f, 1f - t.Share);
                t.LastHealth = now;
                t.LastBurned = burned;
                t.TimeRemaining -= dt;
                int whole = (int)t.Accumulator;
                t.Accumulator -= whole;
                bool bears = FeraldisHeroes.Alive(em, t.Bearer);
                em.SetComponentData(e, t);
                if (bears && whole > 0 && !TransientState.Active<Invulnerable>(em, t.Bearer))
                {
                    var hp = em.GetComponentData<Health>(t.Bearer);
                    // Whoever struck the one is answerable for the other.
                    bool known = TransientState.Active<LastDamagedByFaction>(em, e);
                    DamageOverTime.Commit(em, t.Bearer, ref hp, whole, known,
                        known ? em.GetComponentData<LastDamagedByFaction>(e).Value : default);
                    em.SetComponentData(t.Bearer, hp);
                }
                if (t.TimeRemaining <= 0f || !bears || now <= 0) em.SetComponentEnabled<TakenOn>(e, false);
            }
        }

        private void FeelPain(bool second)
        {
            foreach (var (pain, health) in SystemAPI.Query<RefRW<PenitentPain>, RefRO<Health>>())
            {
                ref var p = ref pain.ValueRW;
                int now = health.ValueRO.Value;
                if (p.Seconds.Length == 0) p.Seconds.Add(0);
                if (p.Ready != 0 && now < p.LastHealth) p.Seconds[0] += p.LastHealth - now;
                p.LastHealth = now;
                p.Ready = 1;
                if (!second) continue;
                int most = math.clamp((int)FeraldisSects.Cfg.giveBackSeconds, 1, p.Seconds.Capacity);
                while (p.Seconds.Length >= most) p.Seconds.RemoveAt(p.Seconds.Length - 1);
                p.Seconds.InsertRange(0, 1);
                p.Seconds[0] = 0;
            }
        }

        private void AgeAccounts(EntityManager em)
        {
            foreach (var account in SystemAPI.Query<DynamicBuffer<AccountRow>>())
            {
                var rows = account;
                for (int i = rows.Length - 1; i >= 0; i--)
                {
                    var row = rows[i];
                    while (row.Parts.Length >= AccountParts) row.Parts.RemoveAt(row.Parts.Length - 1);
                    row.Parts.InsertRange(0, 1);
                    row.Parts[0] = 0;
                    if (row.Total == 0 || !em.Exists(row.Debtor)) rows.RemoveAt(i);
                    else rows[i] = row;
                }
            }
        }

        private void Crumble(EntityManager em, float dt)
        {
            using var ents = _crumbling.ToEntityArray(Allocator.Temp);
            foreach (var b in ents)
            {
                var c = em.GetComponentData<Crumbling>(b);
                var hp = em.GetComponentData<Health>(b);
                bool over = c.TimeRemaining <= dt;
                if (hp.Value > 0 && !TransientState.Active<Invulnerable>(em, b))
                {
                    if (c.PerSecond > 0f) c.Accumulator += c.PerSecond * math.min(dt, c.TimeRemaining);
                    else if (over) { FeraldisHeroes.BreakDown(em, b, c.Source); hp = em.GetComponentData<Health>(b); }
                    else c.Accumulator += hp.Value * dt / c.TimeRemaining;
                    int whole = (int)c.Accumulator;
                    c.Accumulator -= whole;
                    if (whole > 0 && hp.Value > 0)
                    {
                        DamageOverTime.Commit(em, b, ref hp, whole, true, c.Source);
                        em.SetComponentData(b, hp);
                    }
                }
                c.TimeRemaining -= dt;
                if (over || hp.Value <= 0) em.RemoveComponent<Crumbling>(b);
                else em.SetComponentData(b, c);
            }
        }
    }

    /// <summary>Up Again once more, between the last blow of a step and whoever
    /// takes note of the dead.</summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(ProjectileSystem))]
    [UpdateBefore(typeof(HeroLevelSystem))]
    [UpdateBefore(typeof(DeathSystem))]
    public partial class UpAgainSystem : SystemBase
    {
        protected override void OnUpdate() => FeraldisHeroes.RaiseFallen(EntityManager);
    }

    /// <summary>The Last Levy: Slaves leave and Warbreakers come at the very start of a
    /// step, when no command buffer of the last one still names a Slave.</summary>
    [UpdateInGroup(typeof(SimulationSystemGroup), OrderFirst = true)]
    [UpdateAfter(typeof(BeginSimulationEntityCommandBufferSystem))]
    public partial class LevySystem : SystemBase
    {
        private EntityQuery _orders;

        protected override void OnCreate()
        {
            _orders = GetEntityQuery(ComponentType.ReadOnly<LevyOrder>());
            RequireForUpdate(_orders);
        }

        protected override void OnUpdate()
        {
            using var ents = _orders.ToEntityArray(Allocator.Temp);
            foreach (var o in ents)
            {
                var order = EntityManager.GetComponentData<LevyOrder>(o);
                EntityManager.DestroyEntity(o);
                FeraldisHeroes.Arm(EntityManager, order);
            }
        }
    }
}
