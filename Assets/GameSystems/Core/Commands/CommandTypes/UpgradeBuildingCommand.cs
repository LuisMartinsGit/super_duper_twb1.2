// Issues a building upgrade. Validates the request, captures base stats the
// first time the building is upgraded, deducts cost, and ENQUEUES the level-up
// on the building's production queue — the same queue its research sits in
// (ProductionQueueComponents).
//
// It used to stamp BuildingUpgrading directly, which is why an upgrade could
// not be lined up behind a research and why the two were displayed apart. The
// component still exists and still gates training and shooting, but
// ProductionQueueSystem adds it when the item reaches the head, not this file.
//
// One level-up in the queue at a time. Two would have to be priced before the
// first had applied, so the second's cost would be guesswork; refusing the
// click keeps AlreadyUpgrading meaning exactly what it always meant.
//
// A LEVEL IS FACTION-WIDE PER TYPE (2026-10-19, docs/Design/Overview.md §
// Building levels): the level read here is the faction's level for the
// building's type (FactionBuildingLevels), finishing it raises every building
// of the type, and only ONE level-up of a type may be queued or running per
// faction — a second building of the type refuses with UpgradingElsewhere.
//
// A BUILDING WITHOUT LEVELS MAY BECOME ANOTHER (decision 150, 2026-12-29: the
// Watch Tower into the Battle Tower). The same order asks for it, each building
// for itself; everything about it is BuildingConversion's.

using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Core.Commands.Types
{
    public static class UpgradeBuildingCommandHelper
    {

        #region Cached queries

        // CreateEntityQuery registers a new query with the world on every call
        // and this one was never disposed. See Core/CachedEntityQuery.cs.
        static readonly ComponentType[] HallProgressTypes =
        {
            ComponentType.ReadOnly<HallTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<FactionProgress>(),
        };
        static CachedEntityQuery _hallProgressQuery;

        #endregion

        /// <summary>
        /// Try to start an upgrade on <paramref name="building"/>. Returns a
        /// result code so callers (UI, AI) can show the appropriate
        /// feedback. Captures base stats on first call so the upgrade
        /// system can recompute idempotently.
        /// </summary>
        public static UpgradeBuildingResult Execute(EntityManager em, Entity building,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (!em.Exists(building)) return UpgradeBuildingResult.NotUpgradeable;
            if (!em.HasComponent<BuildingUpgradeable>(building))
            {
                var verdict = TheWaningBorder.Buildings.BuildingConversion.Check(em, building, out _, out _);
                if (verdict == UpgradeBuildingResult.Ok) CommandRouter.IssueBuildingUpgrade(em, building, source);
                return verdict;
            }
            if (em.HasComponent<UnderConstruction>(building)) return UpgradeBuildingResult.UnderConstruction;
            if (TheWaningBorder.Sects.FeraldisSects.IsForeign(em, building)) return UpgradeBuildingResult.NotUpgradeable;
            // Queued OR running: both are "already upgrading" to the player.
            if (IsUpgradeQueued(em, building)) return UpgradeBuildingResult.AlreadyUpgrading;
            // Research and level-ups share the 16-slot production cap.
            if (CommandRouter.IsProductionQueueFull(em, building))
                return UpgradeBuildingResult.QueueFull;

            // Identify the building type via PresentationId — same lookup the
            // factory uses, so we don't need a parallel string registry.
            string buildingId = ResolveBuildingId(em, building);
            if (string.IsNullOrEmpty(buildingId)) return UpgradeBuildingResult.NotUpgradeable;

            // Owner culture: read from the Hall's FactionProgress (any culture
            // unlocks upgrades for that faction's buildings — even non-Hall ones).
            if (!em.HasComponent<FactionTag>(building)) return UpgradeBuildingResult.NoCulture;
            var faction = em.GetComponentData<FactionTag>(building).Value;

            // The faction's level for this type — every building of it
            // stands there.
            byte currentLevel = CurrentLevel(em, faction, buildingId);
            if (currentLevel >= BuildingUpgradeConfig.MaxLevel)
                return UpgradeBuildingResult.AlreadyMaxLevel;

            if (!FactionHasCulture(em, faction)) return UpgradeBuildingResult.NoCulture;

            // One level-up of a type at a time, faction-wide.
            if (TheWaningBorder.Buildings.FactionBuildingLevels
                    .UpgradeInFlight(em, faction, buildingId, out _))
                return UpgradeBuildingResult.UpgradingElsewhere;

            byte targetLevel = (byte)(currentLevel + 1);

            // Cost lookup + affordability CHECK only — the SPEND lives in
            // ApplyDirect, the path every peer executes. Spending here (on
            // the issuing peer alone) forked the faction banks, which feed
            // the desync checksum (docs/Multiplayer_LAN_Readiness.md).
            if (!TryGetLevelCost(em, building, faction, buildingId, targetLevel, out var cost))
                return UpgradeBuildingResult.NotUpgradeable;
            if (!FactionEconomy.CanAfford(em, faction, cost)) return UpgradeBuildingResult.CannotAfford;

            // Validation stays on the issuing peer; the spend + state
            // mutation route through CommandRouter so both land on every
            // peer in multiplayer. Without this the upgrade existed on one
            // peer and the remote silently dropped level-gated Train
            // commands.
            CommandRouter.IssueBuildingUpgrade(em, building, source);
            return UpgradeBuildingResult.Ok;
        }

        /// <summary>
        /// Apply the upgrade state mutation on THIS peer: capture base stats
        /// once, stamp the in-progress timer. The target level is recomputed
        /// from local state so every peer derives the same result from the
        /// same command stream. Re-entry safe: no-ops when already upgrading
        /// or at max level. Validates affordability again and SPENDS here —
        /// this is the executor every peer runs (single-player direct path
        /// and lockstep replay alike), so the debit stays identical on all
        /// banks and the desync checksum holds
        /// (docs/Multiplayer_LAN_Readiness.md). A short bank rejects the
        /// whole command everywhere: no stats captured, no timer stamped.
        /// </summary>
        public static void ApplyDirect(EntityManager em, Entity building)
        {
            if (!em.Exists(building)) return;
            if (!em.HasComponent<BuildingUpgradeable>(building))
            {
                TheWaningBorder.Buildings.BuildingConversion.Order(em, building);
                return;
            }

            // UPGRADEABLE DOES NOT IMPLY RESEARCH-CAPABLE. The Royal Stable,
            // the Watch Tower and the Siege Yard have no research list, so
            // their factories never gave them a queue — refusing the upgrade
            // for want of a buffer would have killed level-ups on exactly
            // those three. Give them one on demand instead: "upgradeable
            // implies queueable" is then true by construction, and a future
            // upgradeable building cannot regress it the same way. Every peer
            // runs this executor, so the structural change is identical
            // everywhere.
            if (!em.HasBuffer<ProductionQueueItem>(building))
                em.AddBuffer<ProductionQueueItem>(building);
            if (!em.HasComponent<ProductionState>(building))
                em.AddComponentData(building, default(ProductionState));

            if (IsUpgradeQueued(em, building)) return;
            if (CommandRouter.IsProductionQueueFull(em, building)) return;

            string buildingId = ResolveBuildingId(em, building);
            if (string.IsNullOrEmpty(buildingId)) return;
            if (!em.HasComponent<FactionTag>(building)) return;
            var faction = em.GetComponentData<FactionTag>(building).Value;

            // Faction-wide: a level-up of this type already queued on another
            // building (two commands landing in the same tick) wins; this one
            // is dropped unpaid, identically on every peer.
            if (TheWaningBorder.Buildings.FactionBuildingLevels
                    .UpgradeInFlight(em, faction, buildingId, out _))
                return;

            byte currentLevel = CurrentLevel(em, faction, buildingId);
            if (currentLevel >= BuildingUpgradeConfig.MaxLevel) return;
            byte targetLevel = (byte)(currentLevel + 1);

            // Cost lookup + SPEND — after the re-entry guards above so a
            // duplicate command can never double-charge.
            if (!TryGetLevelCost(em, building, faction, buildingId, targetLevel, out var cost)) return;
            if (!FactionEconomy.Spend(em, faction, cost, TheWaningBorder.Economy.SpendCategory.Upgrades)) return;

            // Capture base stats once. After this they NEVER change — the
            // upgrade system always recomputes scaled values from base, so
            // re-applying a level (save/load, frame race) can't double-bump.
            EnsureUpgradeStateBase(em, building);

            // Enqueue. The DURATION is worked out when the item reaches the
            // head (ProductionQueueSystem), not here — an item that waits
            // behind a research should still take whatever an upgrade takes at
            // the moment it starts. Level is recorded so the refund matches
            // this charge exactly.
            em.GetBuffer<ProductionQueueItem>(building).Add(new ProductionQueueItem
            {
                Kind  = ProductionKind.BuildingUpgrade,
                Id    = default,
                Level = targetLevel,
            });
        }

        /// <summary>
        /// Stamp a BuildingUpgradeState carrying the building's captured base
        /// stats, if it has none yet. The ONE base-capture path: a player's
        /// upgrade, the lobby's start-age promotion and the scenarios that
        /// pre-level a building all go through it, so every later
        /// BuildingUpgradeSystem.ApplyLevel scales the same stats the same way.
        /// </summary>
        public static void EnsureUpgradeStateBase(EntityManager em, Entity building)
        {
            if (em.HasComponent<BuildingUpgradeState>(building)) return;

            int baseHp = em.HasComponent<Health>(building)
                ? em.GetComponentData<Health>(building).Max : 0;
            float baseAtkCd = em.HasComponent<BuildingRangedAttack>(building)
                ? em.GetComponentData<BuildingRangedAttack>(building).Cooldown : 0f;
            int basePop = em.HasComponent<PopulationProvider>(building)
                ? em.GetComponentData<PopulationProvider>(building).Amount : 0;

            em.AddComponentData(building, new BuildingUpgradeState
            {
                Level                  = 0,
                BaseHpMax              = baseHp,
                BaseAttackCooldown     = baseAtkCd,
                BasePopulationProvider = basePop,
            });
        }

        /// <summary>
        /// Is a level-up already queued or running on this building — or its
        /// turning into another? One at a time — see the file header.
        /// </summary>
        public static bool IsUpgradeQueued(EntityManager em, Entity building)
        {
            if (TransientState.Active<BuildingUpgrading>(em, building)) return true;
            if (!em.HasBuffer<ProductionQueueItem>(building)) return false;
            var q = em.GetBuffer<ProductionQueueItem>(building);
            for (int i = 0; i < q.Length; i++)
                if (q[i].Kind == ProductionKind.BuildingUpgrade || q[i].Kind == ProductionKind.Conversion) return true;
            return false;
        }

        /// <summary>
        /// Hand back what a queued level-up was charged. Used when the item is
        /// cancelled, and when it reaches the head to find the level already
        /// applied from elsewhere (an age-up auto-level, a scenario
        /// promotion) — <paramref name="pricedLevel"/> is the level the item
        /// recorded, so the refund is the exact figure that was taken.
        /// </summary>
        public static void RefundQueued(EntityManager em, Entity building, byte pricedLevel)
        {
            if (!em.Exists(building) || !em.HasComponent<FactionTag>(building)) return;
            string id = ResolveBuildingId(em, building);
            if (string.IsNullOrEmpty(id)) return;
            var owner = em.GetComponentData<FactionTag>(building).Value;
            if (!TryGetLevelCost(em, building, owner, id, pricedLevel, out var cost)) return;
            FactionEconomy.Add(em, owner, cost);
        }

        // ──────────────────────────────────────────────────────────────────
        // HELPERS
        // ──────────────────────────────────────────────────────────────────

        /// <summary>The faction's current level for a type — what every
        /// building of the type stands at (FactionBuildingLevels).</summary>
        private static byte CurrentLevel(EntityManager em, Faction faction, string buildingId)
            => TheWaningBorder.Buildings.FactionBuildingLevels.Get(em, faction, buildingId);

        /// <summary>
        /// The price of the type's next level-up: the level's own price
        /// (BuildingUpgradeConfig — the level SO first). The check, the spend,
        /// the refund and the UI all price through here, so a refund hands
        /// back exactly what was charged.
        /// </summary>
        private static bool TryGetLevelCost(EntityManager em, Entity building, Faction faction,
            string buildingId, byte level, out Cost cost)
        {
            cost = default;
            if (!BuildingUpgradeConfig.TryGetCost(em, faction, buildingId, level, out cost)) return false;
            // Charter of Works (Prosperity): extractor levels cost less.
            float m = TheWaningBorder.Economy.SectResearchEffects.LevelCostMultiplier(faction, buildingId);
            if (m < 1f)
                cost = Cost.Of((int)(cost.Supplies * m), (int)(cost.Iron * m),
                               (int)(cost.Veilstone * m));
            return true;
        }

        /// <summary>
        /// Map building entity -> upgrade-system-known id ("Fortress" / "Barracks"
        /// / "Hut"). Uses the marker tag components rather than presentation
        /// id so the lookup keeps working through any future re-skinning.
        /// </summary>
        public static string ResolveBuildingId(EntityManager em, Entity e)
        {
            if (em.HasComponent<HallTag>(e))         return "Fortress";
            if (em.HasComponent<BarracksTag>(e))     return "Barracks";
            if (em.HasComponent<ArcheryRangeTag>(e)) return "ArcheryRange";
            if (em.HasComponent<HutTag>(e))          return "Hut";
            if (em.HasComponent<GathererHutTag>(e))  return "GatherersHut";
            // The iron Mine levels L1-L3 for every culture (2026-10-19,
            // Civs/<Culture>/Buildings/Mine/Mine_Lvl1..3). The
            // Veilstone Mine levels for Feraldis (Age_1_Feraldis.md, 2026-12-27).
            if (em.HasComponent<VeilstoneMineTag>(e))
                return TheWaningBorder.Feraldis.FeraldisEconomy.IsFeraldisOwned(em, e) ? "VeilstoneMine" : null;
            if (em.HasComponent<MineTag>(e))         return "Mine";
            // Choice-building simple upgrades (design 2026-07-04). The Keep is
            // NOT here — it levels via wings (KeepWingSystem), not this ladder.
            if (em.HasComponent<VaultTag>(e))        return "VaultOfAlmierra";
            // Alanthor culture ladders (calculator 2026-08).
            if (em.HasComponent<RoyalStableTag>(e))  return "Alanthor_RoyalStable";
            if (em.HasComponent<WatchTowerTag>(e))   return "Alanthor_Tower";
            if (em.HasComponent<SiegeYardTag>(e))    return "Alanthor_SiegeYard";
            // The Farm levels L1-L3 (decision 57): Civs/Alanthor/Buildings/Farm/Farm_Lvl1..3.
            if (em.HasComponent<FarmTag>(e))         return TheWaningBorder.Entities.Farm.BuildingId;
            // Feraldis ladders (2026-10-12, docs/Design/Age_1_Feraldis.md): the
            // Hall of Axes, Rig Yard, Engine Works and Great Forge level L1-L3;
            // their level SOs are Civs/Feraldis/Buildings/<Building>/<Building>_LvlN.
            if (em.HasComponent<HallOfAxesTag>(e))   return "Feraldis_HallOfAxes";
            if (em.HasComponent<PastureTag>(e))      return "Feraldis_Pasture";
            if (em.HasComponent<FerSiegeYardTag>(e)) return "Feraldis_SiegeYard";
            if (em.HasComponent<GreatForgeTag>(e))   return TheWaningBorder.Entities.GreatForge.BuildingId;
            // Runai ladders (2026-10-13, docs/Design/Age_1_Runai.md): Grazing
            // Grounds, Wagonworks and Sanctuary.
            if (em.HasComponent<GrazingGroundsTag>(e))  return TheWaningBorder.Entities.GrazingGrounds.BuildingId;
            if (em.HasComponent<ArrowyardTag>(e))       return TheWaningBorder.Entities.Arrowyard.BuildingId;
            if (em.HasComponent<SiegeWorkshopTag>(e))   return "Runai_SiegeWorkshop";
            if (em.HasComponent<RunaiSanctuaryTag>(e))  return TheWaningBorder.Entities.Sanctuary.BuildingId;
            // The palisade hub's ONE cultured level (2026-10-13): the Feraldis
            // Wooden Wall, Civs/Feraldis/Buildings/Palisade/Palisade_Lvl1, which
            // the age-up auto-L1 applies. No culture authors a level 2, so it
            // is never upgradeable (docs/Design/Age_1_Feraldis.md § Walls).
            if (em.HasComponent<PalisadeTag>(e) && em.HasComponent<WallHubTag>(e))
                return TheWaningBorder.Entities.AlanthorWall.PalisadeHubId;
            return string.Empty;
        }

        /// <summary>
        /// Faction has picked a culture iff its Hall carries FactionProgress.Culture
        /// other than Cultures.None. Reading from the Hall avoids a separate
        /// per-faction lookup table.
        /// </summary>
        private static bool FactionHasCulture(EntityManager em, Faction faction)
        {
            var query = _hallProgressQuery.Get(em, HallProgressTypes);
            using var ents = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (em.GetComponentData<FactionTag>(ents[i]).Value != faction) continue;
                if (em.GetComponentData<FactionProgress>(ents[i]).Culture != Cultures.None) return true;
            }
            return false;
        }

        /// <summary>
        /// Return the next level's cost (or default if no further levels).
        /// UI uses this to render "Upgrade — 200s 50i 15c" labels.
        /// </summary>
        public static bool TryGetNextCost(EntityManager em, Entity building, out Cost cost, out byte nextLevel)
        {
            cost = default;
            nextLevel = 0;
            if (!em.Exists(building) || !em.HasComponent<BuildingUpgradeable>(building)) return false;
            if (TheWaningBorder.Sects.FeraldisSects.IsForeign(em, building)) return false;

            if (!em.HasComponent<FactionTag>(building)) return false;
            var faction = em.GetComponentData<FactionTag>(building).Value;
            string id = ResolveBuildingId(em, building);
            byte current = CurrentLevel(em, faction, id);
            if (current >= BuildingUpgradeConfig.MaxLevel) return false;

            nextLevel = (byte)(current + 1);
            return TryGetLevelCost(em, building, faction, id, nextLevel, out cost);
        }
    }
}
