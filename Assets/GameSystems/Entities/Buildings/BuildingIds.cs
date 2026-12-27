// BuildingIds.cs
// Entity -> building id, the inverse of BuildingFactory's recipe table.
//
// This tag switch used to be a private helper inside
// UI/Panels/EntityExtractors.Names.cs, exposed through a GetBuildingIdPublic
// wrapper because the AI needed it too. Asking 'which building is this' is
// identity, not presentation -- and routing it through the UI layer meant
// SimpleAISystem named a panel helper to read its own economy.
//
// BuildingFactory maps id -> recipe; this maps entity -> id. They belong
// together, and a new building needs a row in both.

using Unity.Entities;

namespace TheWaningBorder.Entities
{
    /// <summary>Building identity, by the tag an entity carries.</summary>
    public static class BuildingIds
    {
        /// <summary>The tech-tree id of a building entity, or null when it
        /// carries no known building tag.</summary>
        public static string Of(Entity entity, EntityManager em)
        {
            // The capital is "Fortress" in both ages (the Shelter is only its
            // Age 0 NAME). It carries HallTag and FortressTag; either answers.
            if (em.HasComponent<FortressTag>(entity)
                || em.HasComponent<HallTag>(entity)) return "Fortress";
            if (em.HasComponent<BarracksTag>(entity)) return "Barracks";
            if (em.HasComponent<ArcheryRangeTag>(entity)) return "ArcheryRange";
            if (em.HasComponent<GathererHutTag>(entity)) return "GatherersHut";
            if (em.HasComponent<HutTag>(entity)) return "Hut";
            if (em.HasComponent<TempleOfRidanTag>(entity)) return "TempleOfRidan";
            if (em.HasComponent<VaultTag>(entity)) return "VaultOfAlmierra";
            if (em.HasComponent<FiendstoneKeepTag>(entity)) return "FiendstoneKeep";
            if (em.HasComponent<ReliquaryTag>(entity)) return "Sect_Reliquary";
            if (em.HasComponent<MendingHallTag>(entity)) return "Sect_MendingHall";
            if (em.HasComponent<StoneholdTag>(entity)) return "Sect_Stonehold";
            if (em.HasComponent<MusterYardTag>(entity)) return "Sect_MusterYard";
            if (em.HasComponent<AshPyreTag>(entity)) return "Sect_AshPyre";
            if (em.HasComponent<RuinworksTag>(entity)) return "Sect_Ruinworks";
            if (em.HasComponent<ChainAltarTag>(entity)) return "Sect_ChainAltar";
            if (em.HasComponent<TreasuryTag>(entity)) return "Sect_Treasury";
            // Runai culture buildings
            if (em.HasComponent<ThessarasCrossingTag>(entity)) return TheWaningBorder.Entities.ThessarasCrossing.BuildingId;
            if (em.HasComponent<GrazingGroundsTag>(entity)) return TheWaningBorder.Entities.GrazingGrounds.BuildingId;
            if (em.HasComponent<ArrowyardTag>(entity)) return TheWaningBorder.Entities.Arrowyard.BuildingId;
            if (em.HasComponent<RunaiSanctuaryTag>(entity)) return TheWaningBorder.Entities.Sanctuary.BuildingId;
            if (em.HasComponent<OutpostTag>(entity)) return "Runai_Outpost";
            if (em.HasComponent<TradeHubTag>(entity)) return "Runai_TradeHub";
            if (em.HasComponent<TradingPostTag>(entity)) return "Runai_TradingPost";
            if (em.HasComponent<BazaarTag>(entity)) return "ThessarasBazaar";
            if (em.HasComponent<SiegeWorkshopTag>(entity)) return "Runai_SiegeWorkshop";
            // Alanthor culture buildings
            if (em.HasComponent<EmplacementTag>(entity))
                return em.HasComponent<EmplacementCrew>(entity)
                       && em.GetComponentData<EmplacementCrew>(entity).EngineId == TheWaningBorder.Entities.EmplacedTrebuchet.Id
                    ? "Alanthor_TrebuchetEmplacement" : "Alanthor_BallistaEmplacement";
            if (em.HasComponent<WatchTowerTag>(entity)) return "Alanthor_Tower";
            if (em.HasComponent<LookoutTag>(entity)) return TheWaningBorder.Entities.Lookout.BuildingId;
            if (em.HasComponent<SiegeYardTag>(entity)) return "Alanthor_SiegeYard";
            if (em.HasComponent<RoyalStableTag>(entity)) return "Alanthor_RoyalStable";
            if (em.HasComponent<FarmTag>(entity)) return TheWaningBorder.Entities.Farm.BuildingId;
            if (em.HasComponent<MarketTag>(entity)) return TheWaningBorder.Entities.Market.BuildingId;
            // Feraldis culture buildings
            if (em.HasComponent<HuntingLodgeTag>(entity)) return "Feraldis_HuntingLodge";
            if (em.HasComponent<LoggingStationTag>(entity)) return "Feraldis_LoggingStation";
            if (em.HasComponent<LonghouseTag>(entity)) return "Feraldis_Longhouse";
            if (em.HasComponent<TotemTowerTag>(entity)) return "Feraldis_Tower";
            if (em.HasComponent<FerSiegeYardTag>(entity)) return "Feraldis_SiegeYard";
            if (em.HasComponent<WarTotemTag>(entity)) return "Feraldis_WarTotem";
            // 2026-10-12: the Hall of Axes was missing (its training panel showed
            // no units) and the Great Forge is new (docs/Design/Age_1_Feraldis.md).
            if (em.HasComponent<HallOfAxesTag>(entity)) return "Feraldis_HallOfAxes";
            if (em.HasComponent<BloodPoolTag>(entity)) return TheWaningBorder.Entities.BloodPool.BuildingId;
            if (em.HasComponent<GreatForgeTag>(entity)) return TheWaningBorder.Entities.GreatForge.BuildingId;
            if (em.HasComponent<PastureTag>(entity)) return "Feraldis_Pasture";
            if (em.HasComponent<MineTag>(entity)) return "Mine";
            if (em.HasComponent<VeilstoneMineTag>(entity)) return "VeilstoneMine";
            // Wall pieces — same mapping BuildCosts.IdOf uses for refunds.
            // These were MISSING here, and a to-completion batch made every
            // building ledger read "unknown 165" per faction: the endgame
            // wall doctrine raises a base wall segment by segment from ~23
            // minutes, and this switch was written before matches ran that
            // long. A hub-and-segment ring dwarfs every other count, so the
            // hole topped the buildings chart.
            if (em.HasComponent<WallTowerTag>(entity)) return "Alanthor_WallTower";
            if (em.HasComponent<WallGateTag>(entity)) return "Alanthor_WallGate";
            if (em.HasComponent<WallInstanceTag>(entity)
                || em.HasComponent<WallTag>(entity)
                || em.HasComponent<WallHubTag>(entity)
                || em.HasComponent<WallSegmentTag>(entity))
                return em.HasComponent<PalisadeTag>(entity) ? "Palisade" : "Alanthor_Wall";
            return null;
        }
    }
}
