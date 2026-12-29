// BuildingConversion.cs
// A STANDING BUILDING THAT BECOMES ANOTHER (decision 150, 2026-12-29,
// developer: "wooden towers can be upgraded to battle towers";
// docs/Design/Age_0.md § Watch Tower). Today one: the Watch Tower (Lookout)
// into the Battle Tower (Alanthor_Tower).
//
//   * WHAT becomes what is data: canUpgradeTo on the building's SO. What the
//     new building needs beyond a plain one is a recipe in the table below,
//     which lives with that building's factory.
//   * WHO: the owner's culture has to be able to build the new one
//     (CultureGate), so only Alanthor, and only once aged up.
//   * PRICE and TIME are read off the two SOs: what the new building costs more
//     than the old one, and the new one's building time. Whatever makes that
//     building cheaper or faster to build (Deep Foundations) counts too.
//   * WHERE: only on ground its owner holds. A Watch Tower may stand anywhere,
//     and must not become a way round the rule for everything else.
//   * It is the SAME entity: its network number, whoever aims at it, its share
//     of health all stay. It comes out at the level the faction's buildings of
//     the new type have (docs/Design/Overview.md § Building levels).
//
// It runs as an item of the production queue (ProductionKind.Conversion) and
// is ordered by the same command as a level-up (UpgradeBuildingCommandHelper).
// Lockstep: Order, Complete and Refund run on every peer; Check only reads.

using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.World.Regions;

namespace TheWaningBorder.Buildings
{
    public static class BuildingConversion
    {
        /// <summary>What makes a building into each of these, by the new id. Its
        /// name, look, armour, health, sight and level are given in
        /// <see cref="Complete"/>.</summary>
        private static readonly Dictionary<string, Action<EntityManager, Entity>> Recipes =
            new Dictionary<string, Action<EntityManager, Entity>>
            {
                [WatchTower.BuildingId] = WatchTower.Become,
            };

        public static bool HasRecipe(string id) => id != null && Recipes.ContainsKey(id);

        /// <summary>What <paramref name="building"/> can be made into by its
        /// owner as things stand, or null.</summary>
        public static string TargetOf(EntityManager em, Entity building)
        {
            if (!em.Exists(building) || !em.HasComponent<FactionTag>(building)
                || em.HasComponent<UnderConstruction>(building)
                || TheWaningBorder.Sects.FeraldisSects.IsForeign(em, building)) return null;
            string from = BuildingIds.Of(building, em);
            if (from == null || !TechCatalog.TryGetBuilding(from, out var def) || def.canUpgradeTo == null) return null;

            byte culture = CultureConfig.GetCompletedCulture(em, em.GetComponentData<FactionTag>(building).Value);
            for (int i = 0; i < def.canUpgradeTo.Length; i++)
                if (HasRecipe(def.canUpgradeTo[i]) && CultureGate.CanFactionBuild(def.canUpgradeTo[i], culture))
                    return def.canUpgradeTo[i];
            return null;
        }

        /// <summary>May it be ordered now, into what and for how much?</summary>
        public static UpgradeBuildingResult Check(EntityManager em, Entity building, out string to, out Cost price)
        {
            price = default;
            to = TargetOf(em, building);
            if (to == null) return UpgradeBuildingResult.NotUpgradeable;
            var faction = em.GetComponentData<FactionTag>(building).Value;
            price = Price(BuildingIds.Of(building, em), to, SectResearchEffects.BuildingCostMultiplier(faction, to));

            if (UpgradeBuildingCommandHelper.IsUpgradeQueued(em, building)) return UpgradeBuildingResult.AlreadyUpgrading;
            if (CommandRouter.IsProductionQueueFull(em, building)) return UpgradeBuildingResult.QueueFull;
            var at = em.GetComponentData<LocalTransform>(building).Position;
            if (TerritoryOwnership.TerritoryRefusal(em, faction, to, at.x, at.z) != PlacementRefusal.None)
                return UpgradeBuildingResult.NotYourGround;
            return FactionEconomy.CanAfford(em, faction, price)
                ? UpgradeBuildingResult.Ok : UpgradeBuildingResult.CannotAfford;
        }

        /// <summary>What <paramref name="to"/> costs more than <paramref name="from"/>,
        /// at a price multiplier of the owner's.</summary>
        private static Cost Price(string from, string to, float multiplier)
        {
            Cost a = BuildCosts.Get(from), b = BuildCosts.Get(to);
            return Cost.Of(More(a.Supplies, b.Supplies, multiplier), More(a.Iron, b.Iron, multiplier),
                More(a.Veilstone, b.Veilstone, multiplier));
        }

        private static int More(int from, int to, float multiplier) => (int)(math.max(0, to - from) * multiplier);

        /// <summary>Seconds it takes: as long as the new building takes to build.</summary>
        public static float Seconds(Faction faction, string to)
            => TechCatalog.Building(to).buildTime / SectResearchEffects.ConstructionSpeedMultiplier(faction, to);

        /// <summary>Pay for it and put it in the building's queue. Runs on every
        /// peer; an order that no longer holds is dropped unpaid.</summary>
        public static void Order(EntityManager em, Entity building)
        {
            if (Check(em, building, out string to, out Cost price) != UpgradeBuildingResult.Ok) return;
            var faction = em.GetComponentData<FactionTag>(building).Value;
            if (!FactionEconomy.Spend(em, faction, price, SpendCategory.Upgrades)) return;

            // A building that makes nothing has no queue until it needs one.
            if (!em.HasBuffer<ProductionQueueItem>(building)) em.AddBuffer<ProductionQueueItem>(building);
            if (!em.HasComponent<ProductionState>(building)) em.AddComponentData(building, default(ProductionState));
            em.GetBuffer<ProductionQueueItem>(building).Add(new ProductionQueueItem
            {
                Kind = ProductionKind.Conversion,
                Id = new FixedString64Bytes(to),
                PaidCostMultiplier = SectResearchEffects.BuildingCostMultiplier(faction, to),
            });
        }

        /// <summary>Give back exactly what a queued one was charged.</summary>
        public static void Refund(EntityManager em, Entity building, in ProductionQueueItem item)
        {
            if (!em.Exists(building) || !em.HasComponent<FactionTag>(building)) return;
            var price = Price(BuildingIds.Of(building, em), item.Id.ToString(), item.PaidCostMultiplier);
            if (!price.IsZero) FactionEconomy.Add(em, em.GetComponentData<FactionTag>(building).Value, price);
        }

        /// <summary>The time is up: the building is the other one from now on.
        /// Structural. Called by ProductionQueueSystem.</summary>
        public static void Complete(EntityManager em, Entity building, in ProductionQueueItem item)
        {
            string to = item.Id.ToString();
            if (TargetOf(em, building) != to) return;   // its owner cannot have it any more

            // What stands there cost both: the score and a raider's haul go by it.
            // (Without a stamp it is worth the new building's price as it is.)
            if (em.HasComponent<PaidBuildCost>(building))
            {
                var paid = em.GetComponentData<PaidBuildCost>(building);
                paid.Value += Price(BuildingIds.Of(building, em), to, item.PaidCostMultiplier);
                em.SetComponentData(building, paid);
            }

            Recipes[to](em, building);
            BuildingFactory.StampIdentity(em, building, to);

            // The new building's own stats, then the level: exactly as for one that
            // was built (BuildingLevelOneSeedSystem), with the share of health kept.
            var def = TechCatalog.Building(to);
            var hp = em.GetComponentData<Health>(building);
            float share = hp.Max > 0 ? (float)hp.Value / hp.Max : 1f;
            hp.Max = (int)def.hp;
            hp.Value = math.clamp((int)math.round(hp.Max * share), 0, hp.Max);
            em.SetComponentData(building, hp);
            em.SetComponentData(building, new LineOfSight { Radius = def.lineOfSight });

            if (em.HasComponent<BuildingUpgradeState>(building)) em.RemoveComponent<BuildingUpgradeState>(building);
            UpgradeBuildingCommandHelper.EnsureUpgradeStateBase(em, building);
            BuildingUpgradeSystem.ApplyLevel(em, building, (byte)math.clamp(
                (int)FactionBuildingLevels.LevelFor(em, building), 1, BuildingUpgradeConfig.MaxLevel));
        }
    }
}
