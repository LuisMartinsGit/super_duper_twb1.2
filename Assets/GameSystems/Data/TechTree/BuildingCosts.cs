// BuildingCosts.cs -- holds the BuildCosts table. The file name does not
// match the type on purpose: 30+ design-doc and task links point at this
// path, same reasoning as BuildCommandPannel.cs.
// Static lookup table for building costs
// Provides quick access to costs without TechTreeDB lookup
// Part of: Data/

using System.Collections.Generic;
using Unity.Entities;
using TheWaningBorder.Core;

/// <summary>
/// The price the placement executor actually charged for this building
/// (CommandRouter.PlaceBuildingDirect), stamped on every peer at the same
/// tick. Refunds read it through <see cref="TheWaningBorder.Data.BuildCosts.TryGetPaid"/>:
/// a price that depends on the faction's state (the Hall's escalation, Deep
/// Foundations) cannot be recomputed later, because that state has moved on.
/// </summary>
public struct PaidBuildCost : IComponentData
{
    public Cost Value;
}

namespace TheWaningBorder.Data
{
    /// <summary>
    /// Static lookup for building construction costs.
    /// Used for quick UI cost display and affordability checks.
    /// For full building data, use TechTreeDB.
    /// </summary>
    public static class BuildCosts
    {
        // ═══════════════════════════════════════════════════════════════════════
        // COST DATABASE
        // ═══════════════════════════════════════════════════════════════════════
        
        private static readonly Dictionary<string, Cost> _byId = new()
        {
            // Era 1 - Core Buildings
            // The capital (the Shelter / Fortress). The starting one is
            // spawned for free by PlayerSpawnSystem (doesn't consult this
            // table). The most expensive thing in the game
            // (Territory_Claims.md §4). Synced from Fortress.asset like every
            // other entry.
            { "Fortress",       Cost.Of(supplies: 1200, iron: 1200, veilstone: 300) },
            { "Hut",            Cost.Of(supplies: 80) },                            // Population provider
            { "GatherersHut",   Cost.Of(supplies: 120, iron: 10) },                 // Gathering support building
            { "Barracks",       Cost.Of(supplies: 220, iron: 40) },                 // Military training
            { "ArcheryRange",   Cost.Of(supplies: 180, iron: 50) },                 // Ranged training

            // Era 1 - Religious/Magic Buildings
            // Balance 2026-07: choice-building costs reduced 30% (were
            // 300/100) alongside the age-up cost cut — docs/Design/Age_0.md.
            // 2026-07-25 techtree pass: 70 Veilstone restored (210 S + 70 V).
            { "TempleOfRidan",     Cost.Of(supplies: 210, veilstone: 70) }, // Temple of Ridan (choice building)
            { "Vault",          Cost.Of(supplies: 210, veilstone: 70) }, // Vault of Almiérra (alias)
            { "VaultOfAlmierra",Cost.Of(supplies: 210, veilstone: 70) }, // Vault of Almiérra

            // Era 1 - Advanced Buildings
            { "Keep",           Cost.Of(supplies: 210, veilstone: 70) }, // Fiendstone Keep (alias)
            { "FiendstoneKeep", Cost.Of(supplies: 210, veilstone: 70) }, // Fiendstone Keep
            
            // Runai Culture Buildings
            { "Runai_Outpost",           Cost.Of(supplies: 140, iron: 20) },
            { "Runai_TradeHub",          Cost.Of(supplies: 240, iron: 40) },
            { "Runai_TradingPost",       Cost.Of(supplies: 200, iron: 30) },
            { "ThessarasBazaar",            Cost.Of(supplies: 600, iron: 200, veilstone: 100) },
            { "Runai_SiegeWorkshop",     Cost.Of(supplies: 320, iron: 140, veilstone: 60) },
            { "Runai_Vault",             Cost.Of(supplies: 1500, iron: 250, veilstone: 200) },
            // Rows that only make the id known; SyncFromTechTree fills them from the
            // SOs (2026-12-29: without a row these four were built for nothing, while
            // the panel showed a price).
            { "ThessarasCrossing",       default },
            { "Runai_Arrowyard",         default },
            { "Runai_GrazingGrounds",    default },
            { "Runai_Sanctuary",         default },

            // Feraldis Culture Buildings
            { "Feraldis_BeastPen",       Cost.Of(supplies: 150, iron: 30) },
            { "Feraldis_HuntingLodge",   Cost.Of(supplies: 160, iron: 20) },
            { "Feraldis_LoggingStation", Cost.Of(supplies: 160, iron: 20) },
            { "Feraldis_Foundry",        Cost.Of(supplies: 200, iron: 80, veilstone: 30) },
            { "Feraldis_Tower",     Cost.Of(supplies: 120, iron: 60) },
            { "Feraldis_Longhouse",      Cost.Of(supplies: 260, iron: 100) },
            { "Feraldis_SiegeYard",      Cost.Of(supplies: 260, iron: 120, veilstone: 40) },
            // Cheap on purpose — the totem's real cost is the blood you had
            // to spill on the spot before you could plant it.
            { "Feraldis_WarTotem",       Cost.Of(supplies: 60, iron: 20) },
            { "Feraldis_Pasture",        Cost.Of(supplies: 200, iron: 60) },
            { "Feraldis_HallOfAxes",     Cost.Of(supplies: 180, iron: 50) },
            // The Great Forge (2026-10-12). Placeholder row only: SyncFromTechTree
            // overwrites it from the SO, and an id with no row here prices free.
            { "Feraldis_BloodPool",      Cost.Of(supplies: 150, iron: 100) },
            { "Feraldis_GreatForge",     Cost.Of(supplies: 400, iron: 150) },
            // SUPPLIES ONLY, deliberately. The Mine is the bootstrap for
            // ore income, so charging ore for it is circular — and for
            // Feraldis (whose Workers cannot gather at all) it was a hard
            // deadlock: the 2026-08-05 match had both Feraldis AIs sitting
            // on 13k-23k supplies and ZERO iron, unable to build anything.
            // Ore extractors are priced in IRON first (Regions.md §4,
            // 2026-08-30): supply-priced they duelled the 600-supply Hall for
            // the famine currency and expansion stopped — six of eight batch
            // matches with zero claims. Iron is the currency that piles up.
            { "Mine",                    Cost.Of(supplies: 100, veilstone: 10) },   // no iron since 2026-10-02
            { "VeilstoneMine",           Cost.Of(supplies: 100, veilstone: 10) },

            // Alanthor Culture Buildings
            { "Alanthor_Wall",           Cost.Of(supplies: 50, iron: 20) },
            { "Palisade",                Cost.Of(supplies: 50) },   // supplies only since 2026-10-02
            // The Lookout (2026-11-18): no placeholder figure - the row only
            // makes the id known; SyncFromTechTree fills it from Lookout.asset.
            { "Lookout",                 default },
            // Per CURTAIN MODULE (3 m), charged on the whole length when a
            // wall is laid; the SO's cost overrides these at load.
            { "Alanthor_WallSegment",    Cost.Of(supplies: 10, iron: 5) },
            { "PalisadeSegment",         Cost.Of(supplies: 6) },
            { "Alanthor_WallTower",      Cost.Of(supplies: 60, iron: 30) },
            { "Alanthor_WallGate",       Cost.Of(supplies: 40, iron: 15) },
            { "Alanthor_Tower",     Cost.Of(supplies: 140, iron: 70) },
            // Emplacements — docs/Design/Age_1_Alanthor.md § Ballista and
            // Trebuchet emplacements. No population cost: an emplacement is
            // ground you hold, not an army you can move.
            { "Alanthor_BallistaEmplacement",  Cost.Of(supplies: 140, iron: 80) },
            { "Alanthor_TrebuchetEmplacement", Cost.Of(supplies: 260, iron: 140, veilstone: 40) },
            // Alanthor_PracticeRange removed — the Practice Range is the
            // LEVELED Archery Range, not a separate placeable building.
            { "Alanthor_SiegeYard",      Cost.Of(supplies: 260, iron: 100, veilstone: 60) },
            { "Alanthor_RoyalStable",    Cost.Of(supplies: 220, iron: 80) },
            // Decision 55. Placeholder rows only: SyncFromTechTree overwrites
            // them from Farm.asset / Market.asset.
            { "Alanthor_Farm",           Cost.Of(supplies: 150, iron: 50) },
            { "Alanthor_Market",         Cost.Of(supplies: 250, iron: 100) },

            // Sect buildings — one per sect, unlocked by adopting that sect,
            // capped at 5 per faction (SectBuilding.CapPerFaction). Priced as a
            // mid-tier production building: cheap enough that a sect you commit
            // to is worth building out, dear enough that five of them is a real
            // investment rather than a formality.
            { "Sect_Reliquary",          Cost.Of(supplies: 300, iron: 120, veilstone: 40) },
            { "Sect_MendingHall",        Cost.Of(supplies: 260, iron: 90,  veilstone: 30) },
            // Stonehold is the tankiest non-Hall structure in the game, so it
            // pays for that in iron rather than being the cheapest wall available.
            { "Sect_Stonehold",          Cost.Of(supplies: 280, iron: 160, veilstone: 30) },
            { "Sect_Treasury",          Cost.Of(supplies: 300, iron: 110, veilstone: 60) },
            // The Burning Hours' four. Rows that only make the id known;
            // SyncFromTechTree fills them from the SOs (2026-12-30, decision 156:
            // without a row they were built for nothing).
            { "Sect_MusterYard",         default },
            { "Sect_AshPyre",            default },
            { "Sect_Ruinworks",          default },
            { "Sect_ChainAltar",         default },

            // task-063 phase 1: 12 old Sect_<UniqueBuilding> cost entries
            // removed alongside their creators. Phase 2 reintroduces sect-
            // unique buildings (Reliquary / Workshop Eternal / Oath-Stone / etc.)
            // — costs will land here when those creators are written.
        };

        // ═══════════════════════════════════════════════════════════════════════
        // PUBLIC API
        // ═══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Try to get the cost for a building by ID.
        /// </summary>
        /// <param name="id">Building ID (e.g., "Barracks", "Hut")</param>
        /// <param name="cost">Output cost if found</param>
        /// <returns>True if the building was found</returns>
        public static bool TryGet(string id, out Cost cost) => _byId.TryGetValue(id, out cost);
        
        /// <summary>
        /// Get the cost for a building, or zero cost if not found.
        /// </summary>
        /// <param name="id">Building ID</param>
        /// <returns>Cost of the building, or zero cost if not in database</returns>
        public static Cost Get(string id)
        {
            return _byId.TryGetValue(id, out var cost) ? cost : default;
        }

        /// <summary>
        /// What <paramref name="faction"/> pays to place <paramref name="id"/>
        /// RIGHT NOW — the one price the executor charges
        /// (CommandRouter.PlaceBuildingDirect) and every display / affordability
        /// check should show. The table price with, in order:
        /// <list type="number">
        /// <item>the Hall's escalation (docs/Design/Regions.md §2 "No territory
        /// hopping"): base x (1 + step x N), N = the faction's live +
        /// under-construction Halls not counting the starting Fortress, step
        /// from TerritoryOwnership.asset;</item>
        /// <item>Deep Foundations (Fortitude): defensive structures -20%;</item>
        /// <item>Sandcutting (Runai): every building, by the tech's own number.</item>
        /// </list>
        /// Reads replicated simulation state only, so every lockstep peer
        /// prices the same order identically at its execution tick. An id
        /// missing from the table prices free — the executor's long-standing
        /// lenient fallback.
        /// </summary>
        public static Cost For(EntityManager em, Faction faction, string id)
        {
            if (!_byId.TryGetValue(id, out var cost)) return default;

            // A FALLEN KEYSTONE IS REBUILT FOR A SHARE OF ITS PRICE (decision
            // 69; developer 2026-11-17: "landmarks also cost resources to
            // rebuild" — every rebuild pays rubbleRebuildCostShare on
            // FortressFallSystem.asset). While its rubble lies, the only one
            // the faction may place is the rebuild (the router snaps it onto
            // the rubble), so the position is not needed here.
            if (TheWaningBorder.Entities.KeystoneRubbles.IsKeystone(id)
                && TheWaningBorder.Entities.KeystoneRubbles.TryFind(em, faction, id, out _, out _))
            {
                var fall = TheWaningBorder.Combat.FortressFallSystemConfig.I;
                cost = Scale(cost, fall != null ? fall.rubbleRebuildCostShare : 1f);
            }

            if (TheWaningBorder.World.Regions.TerritoryOwnership.IsClaimStructure(id))
            {
                float m = TheWaningBorder.World.Regions.TerritoryOwnership.HallCostMultiplier(em, faction);
                if (m != 1f) cost = Scale(cost, m);
            }

            float buildMult = TheWaningBorder.Economy.SectResearchEffects
                .BuildingCostMultiplier(faction, id);
            if (buildMult < 1f)
                cost = Cost.Of(
                    supplies:  (int)(cost.Supplies  * buildMult),
                    iron:      (int)(cost.Iron      * buildMult),
                    veilstone: (int)(cost.Veilstone * buildMult));

            float sand = TheWaningBorder.Entities.Sandcutting.CostMultiplier(faction);
            if (sand != 1f) cost = Scale(cost, sand);
            return cost;
        }

        /// <summary>
        /// <see cref="For(EntityManager, Faction, string)"/> at a known SITE —
        /// what the executor charges. One building's price depends on where it
        /// stands. Since decision 50 (2026-11-10) the place no longer changes
        /// the price. Kept as the one entry point placement code calls.
        /// </summary>
        public static Cost For(EntityManager em, Faction faction, string id, Unity.Mathematics.float3 position)
            => For(em, faction, id);

        /// <summary>Scale every resource, rounding to the nearest whole unit
        /// (1.5 x 450 is 675, never 674 from float truncation).</summary>
        private static Cost Scale(Cost c, float m) => Cost.Of(
            supplies:  (int)System.Math.Round(c.Supplies  * (double)m),
            iron:      (int)System.Math.Round(c.Iron      * (double)m),
            veilstone: (int)System.Math.Round(c.Veilstone * (double)m));

        /// <summary>
        /// What was actually paid for <paramref name="entity"/>: the
        /// <see cref="PaidBuildCost"/> the executor stamped at placement, or —
        /// for a building that never went through the executor (the starting
        /// Fortress, scenario-authored structures) — the table price. Refunds
        /// read this so an escalated Hall refunds from what it cost, not from
        /// whatever the NEXT Hall would cost.
        /// </summary>
        public static bool TryGetPaid(EntityManager em, Entity entity, string id, out Cost cost)
        {
            if (em.HasComponent<PaidBuildCost>(entity))
            {
                cost = em.GetComponentData<PaidBuildCost>(entity).Value;
                return true;
            }
            return TryGet(id, out cost);
        }
        
        /// <summary>
        /// Check if a building ID exists in the cost database.
        /// </summary>
        public static bool Exists(string id) => _byId.ContainsKey(id);
        
        /// <summary>
        /// Get all registered building IDs.
        /// </summary>
        public static IEnumerable<string> AllBuildingIds => _byId.Keys;
        
        /// <summary>
        /// Register a custom building cost at runtime.
        /// Useful for mods or dynamic content.
        /// </summary>
        public static void Register(string id, Cost cost)
        {
            _byId[id] = cost;
        }
        
        /// <summary>
        /// Register a custom building cost at runtime with individual values.
        /// </summary>
        public static void Register(string id, int supplies = 0, int iron = 0,
                                    int veilstone = 0)
        {
            _byId[id] = Cost.Of(supplies, iron, veilstone);
        }

        /// <summary>
        /// Reverse-map a built building entity to its cost-table ID using the
        /// tag components that BuildingFactory stamped at creation time. Returns
        /// null if no known tag is present (e.g. legacy or sect-unique entities).
        ///
        /// Centralized here so SelfDestructSystem (refund-on-self-destruct),
        /// the raid income and future cost-aware
        /// readers all share one mapping. Wall-instance entities are mapped to
        /// the per-culture wall ID since BuildCosts keys them per culture.
        /// (task-063 phase 2d)
        /// </summary>
        public static string IdFromEntity(EntityManager em, Entity entity)
        {
            // Era 1 core. The capital carries HallTag + FortressTag.
            if (em.HasComponent<HallTag>(entity)) return "Fortress";
            if (em.HasComponent<HutTag>(entity)) return "Hut";
            if (em.HasComponent<GathererHutTag>(entity)) return "GatherersHut";
            if (em.HasComponent<BarracksTag>(entity)) return "Barracks";

            // Era 1 choice
            if (em.HasComponent<TempleOfRidanTag>(entity)
                || em.HasComponent<TempleTag>(entity)) return "TempleOfRidan";
            if (em.HasComponent<VaultTag>(entity)) return "VaultOfAlmierra";
            if (em.HasComponent<FiendstoneKeepTag>(entity)) return "FiendstoneKeep";
            if (em.HasComponent<ThessarasCrossingTag>(entity)) return "ThessarasCrossing";

            // Runai
            if (em.HasComponent<OutpostTag>(entity)) return "Runai_Outpost";
            if (em.HasComponent<TradeHubTag>(entity)) return "Runai_TradeHub";
            if (em.HasComponent<BazaarTag>(entity)) return "ThessarasBazaar";
            if (em.HasComponent<SiegeWorkshopTag>(entity)) return "Runai_SiegeWorkshop";
            if (em.HasComponent<ArrowyardTag>(entity)) return "Runai_Arrowyard";
            if (em.HasComponent<GrazingGroundsTag>(entity)) return "Runai_GrazingGrounds";
            if (em.HasComponent<RunaiSanctuaryTag>(entity)) return "Runai_Sanctuary";

            // Alanthor
            if (em.HasComponent<ReliquaryTag>(entity)) return "Sect_Reliquary";
            if (em.HasComponent<MendingHallTag>(entity)) return "Sect_MendingHall";
            if (em.HasComponent<StoneholdTag>(entity)) return "Sect_Stonehold";
            if (em.HasComponent<TreasuryTag>(entity)) return "Sect_Treasury";
            if (em.HasComponent<MusterYardTag>(entity)) return "Sect_MusterYard";
            if (em.HasComponent<AshPyreTag>(entity)) return "Sect_AshPyre";
            if (em.HasComponent<RuinworksTag>(entity)) return "Sect_Ruinworks";
            if (em.HasComponent<ChainAltarTag>(entity)) return "Sect_ChainAltar";
            if (em.HasComponent<EmplacementTag>(entity))
                return em.HasComponent<EmplacementCrew>(entity)
                       && em.GetComponentData<EmplacementCrew>(entity).EngineId == TheWaningBorder.Entities.EmplacedTrebuchet.Id
                    ? "Alanthor_TrebuchetEmplacement" : "Alanthor_BallistaEmplacement";
            if (em.HasComponent<WatchTowerTag>(entity)) return "Alanthor_Tower";
            if (em.HasComponent<LookoutTag>(entity)) return "Lookout";
            if (em.HasComponent<SiegeYardTag>(entity)) return "Alanthor_SiegeYard";
            if (em.HasComponent<FarmTag>(entity)) return "Alanthor_Farm";
            if (em.HasComponent<MarketTag>(entity)) return "Alanthor_Market";

            // Feraldis
            if (em.HasComponent<HuntingLodgeTag>(entity)) return "Feraldis_HuntingLodge";
            if (em.HasComponent<LoggingStationTag>(entity)) return "Feraldis_LoggingStation";
            if (em.HasComponent<WarbrandFoundryTag>(entity)) return "Feraldis_Foundry";
            if (em.HasComponent<LonghouseTag>(entity)) return "Feraldis_Longhouse";
            if (em.HasComponent<TotemTowerTag>(entity)) return "Feraldis_Tower";
            if (em.HasComponent<FerSiegeYardTag>(entity)) return "Feraldis_SiegeYard";
            if (em.HasComponent<WarTotemTag>(entity)) return "Feraldis_WarTotem";
            if (em.HasComponent<PastureTag>(entity)) return "Feraldis_Pasture";
            if (em.HasComponent<MineTag>(entity)) return "Mine";
            if (em.HasComponent<VeilstoneMineTag>(entity)) return "VeilstoneMine";
            if (em.HasComponent<BloodPoolTag>(entity)) return "Feraldis_BloodPool";

            // Walls / wall instances — map to the generic Alanthor wall ID; refund
            // here is small and identical across cultures, so a per-culture branch
            // is overkill until Phase 5 polish.
            if (em.HasComponent<WallTowerTag>(entity)) return "Alanthor_WallTower";
            if (em.HasComponent<WallGateTag>(entity)) return "Alanthor_WallGate";
            if (em.HasComponent<WallInstanceTag>(entity)
                || em.HasComponent<WallTag>(entity)
                || em.HasComponent<WallHubTag>(entity)
                || em.HasComponent<WallSegmentTag>(entity))
                return em.HasComponent<PalisadeTag>(entity) ? "Palisade" : "Alanthor_Wall";

            return null;
        }

        /// <summary>
        /// Synchronize costs from TechTreeDB (authoritative source).
        /// Call this after TechTreeDB is loaded to override hardcoded defaults.
        /// </summary>
        public static void SyncFromTechTree()
        {
            if (!TechCatalog.IsReady) return;

            // Copy keys to avoid modifying dictionary during iteration
            var keys = new System.Collections.Generic.List<string>(_byId.Keys);
            foreach (var id in keys)
            {
                if (TechCatalog.TryGetBuilding(id, out var def) && def.cost != null)
                {
                    _byId[id] = Cost.Of(
                        supplies: def.cost.Supplies,
                        iron: def.cost.Iron,
                        veilstone: def.cost.Veilstone
                    );
                }
            }
        }
    }
}