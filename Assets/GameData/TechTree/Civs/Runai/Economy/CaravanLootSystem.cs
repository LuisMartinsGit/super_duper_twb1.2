// CaravanLootSystem.cs
// A caravan killed by an enemy gives a part of its cargo (lootShare) to the
// faction that killed it (docs/Design/Age_1_Runai.md §3.2, decision 154), the
// reward for raiding a trade road. Shown as a floating "+N" where the wagon fell.
//
// Same death hook as FeraldisRaidIncomeSystem: runs before DeathSystem and
// skips corpses already in their death animation, so each wagon pays once.
// A wagon its owner deleted pays nothing (DeleteDirect clears the last damager).

using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Economy;
using TheWaningBorder.Combat;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Runai
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(ProjectileSystem))]
    [UpdateAfter(typeof(MeleeCombatSystem))]
    [UpdateAfter(typeof(RangedCombatSystem))]
    [UpdateBefore(typeof(DeathSystem))]
    public partial class CaravanLootSystem : SystemBase
    {
        static readonly ComponentType[] QT_Dead =
        {
            ComponentType.ReadOnly<RunaiCaravan>(), ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LastDamagedByFaction>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.Exclude<DeathAnimationState>(),
        };
        static CachedEntityQuery QC_Dead;

        protected override void OnUpdate()
        {
            var em = EntityManager;
            var q = QC_Dead.Get(em, QT_Dead);
            if (q.IsEmpty) return;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (hps[i].Value > 0) continue;
                var e = ents[i];
                if (!TransientState.Active<LastDamagedByFaction>(em, e)) continue;
                var killer = em.GetComponentData<LastDamagedByFaction>(e).Value;
                var owner = em.GetComponentData<FactionTag>(e).Value;
                if (killer == owner || killer == Faction.Border || !Alliances.AreHostile(killer, owner)) continue;

                var c = em.GetComponentData<RunaiCaravan>(e);
                int part = (int)math.floor(c.Load * RunaiTradeSystem.Cfg.lootShare);
                var loot = RunaiFleet.CostOf(c.Good, part);
                // Paid once: the cargo leaves the wagon with the loot.
                c.Load = 0; c.Good = CaravanGood.None;
                em.SetComponentData(e, c);
                if (part <= 0 || loot.IsZero) continue;
                FactionEconomy.Add(em, killer, loot, IncomeSource.Loot);
                SimSignals.Gain(em.GetComponentData<LocalTransform>(e).Position, killer, loot);
            }
        }
    }
}
