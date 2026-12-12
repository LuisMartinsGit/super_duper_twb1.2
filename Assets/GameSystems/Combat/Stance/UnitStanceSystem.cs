// UnitStanceSystem.cs
// Unit stances (docs/Design/Stances.md): stamps every new unit with its
// faction's default stance and the engagement record TargetingSystem leashes
// by, and publishes the stance tunables (UnitStanceSystem.asset) as the
// StanceSettings singleton the Bursted TargetingSystem reads.
//
// Managed on purpose: the default depends on whether the faction is
// human-controlled (GameSettings.IsFactionHumanControlled), which is filled
// from the lobby identically on every peer before the match starts, so the
// stamp is the same everywhere.

using Unity.Collections;
using Unity.Entities;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Core.Multiplayer;

namespace TheWaningBorder.Combat
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(TargetingSystem))]
    public partial class UnitStanceSystem : SystemBase
    {
        private EntityQuery _needQuery;
        private UnitStanceSystemConfig _cfg;

        protected override void OnCreate()
        {
            _needQuery = SystemAPI.QueryBuilder()
                .WithAll<UnitTag>()
                .WithNone<UnitEngagement>()
                .Build();
        }

        protected override void OnUpdate()
        {
            if (_cfg == null) _cfg = ComponentConfig.Require<UnitStanceSystemConfig>();
            if (_cfg == null) return;   // logged loudly by Require; TargetingSystem waits for the singleton

            var em = EntityManager;
            PublishSettings(em);

            if (_needQuery.IsEmpty) return;

            using var ents = _needQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                var e = ents[i];
                if (!em.Exists(e)) continue;

                // Default stance — only if nothing set one already (a scenario
                // that adds HoldPositionTag directly is on Hold).
                if (!TransientState.Active<UnitStance>(em, e))
                {
                    UnitStanceMode mode = DefaultFor(em, e);
                    if (TransientState.Active<HoldPositionTag>(em, e)) mode = UnitStanceMode.Hold;
                    TransientState.Set(em, e, new UnitStance { Value = mode });
                }

                // Stagger phase from the NETWORK id — the one identity every
                // lockstep peer agrees on. Unnetworked units only exist
                // outside lockstep, where the index is as good as anything.
                int key = em.HasComponent<NetworkedEntity>(e)
                    ? em.GetComponentData<NetworkedEntity>(e).NetworkId
                    : e.Index;
                int hp = em.HasComponent<Health>(e) ? em.GetComponentData<Health>(e).Value : 0;

                TransientState.Set(em, e, new UnitEngagement
                {
                    AutoTarget = Entity.Null,
                    LastHealth = hp,
                    // Far in the past: a fresh unit is not "under fire".
                    HitAt = -1e6f,
                    NextAcquireAt = 0f,
                    ScanPhase = (byte)(key & (TargetingSystem.AcquireStagger - 1)),
                });
            }
        }

        /// <summary>EVERY unit starts Aggressive — humans, AI and the curse
        /// alike (Stances.md §4, 2026-09-29). Aggressive is what claims
        /// ground under the ownership meter: an army that fights what walks
        /// into its territory holds it; one that only returns fire lets a
        /// raiding party stand there and drain it.</summary>
        private static UnitStanceMode DefaultFor(EntityManager em, Entity e)
            => UnitStanceMode.Aggressive;

        private void PublishSettings(EntityManager em)
        {
            int humans = 0;
            for (int f = 0; f < 8; f++)
                if (GameSettings.IsFactionHumanControlled((Faction)f)) humans |= 1 << f;
            var s = new StanceSettings
            {
                HumanFactionMask = humans,
                AggressiveLeash = _cfg.aggressiveLeash,
                FormationMeleeEngage = _cfg.formationMeleeEngage,
                RetaliationWindow = _cfg.retaliationWindow,
                ArriveEngageMetres = _cfg.arriveEngageMetres,
                LeashReacquireCooldown = _cfg.leashReacquireCooldown,
                UnderFireWindow = _cfg.underFireWindow,
                AssistRadius = _cfg.assistRadius,
                AssistWindow = _cfg.assistWindow,
            };
            if (SystemAPI.TryGetSingletonEntity<StanceSettings>(out var single))
                em.SetComponentData(single, s);
            else
                em.AddComponentData(em.CreateEntity(), s);
        }
    }
}
