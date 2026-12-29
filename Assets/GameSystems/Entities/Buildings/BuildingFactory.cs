using System;
using TheWaningBorder.Core;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Economy;
using TheWaningBorder.Core.Multiplayer;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Unified DISPATCH for creating buildings by id — one entry point, plus
    /// the cross-building queries (population, train-capability, choice-building
    /// gating) that need to answer for every id at once.
    ///
    /// The per-building creation code does NOT live here. Each building owns its
    /// own static class next to its data under
    /// Assets/GameData/TechTree/Buildings/&lt;Culture&gt;/&lt;Entity&gt;/, and the recipe
    /// table below just points at it. Adding a building = write its class in its
    /// folder, add one row here.
    ///
    /// Usage:
    ///   Entity building = BuildingFactory.Create(em, "Barracks", position, faction);
    /// </summary>
    public static class BuildingFactory
    {

        #region Cached queries

        /// <summary>One cached "buildings of tag T owned by a faction" query
        /// per T — statics in a generic class are per constructed type, which
        /// is exactly the lifetime a generic helper needs.</summary>
        static class FactionBuildings<T> where T : unmanaged, IComponentData
        {
            public static readonly ComponentType[] Types =
            {
                ComponentType.ReadOnly<T>(),
                ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<BuildingTag>(),
            };
            public static CachedEntityQuery Query;
        }

        // CreateEntityQuery registers a NEW query with the world on every
        // call and this one was never disposed. See Core/CachedEntityQuery.cs.

        static readonly ComponentType[] QT_ChoiceBuildingTagFactionTagBuildingTag =
        {
            ComponentType.ReadOnly<ChoiceBuildingTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<BuildingTag>(),
        };
        static CachedEntityQuery QC_ChoiceBuildingTagFactionTagBuildingTag;

        #endregion
        private readonly struct BuildingRecipe
        {
            public readonly Func<EntityManager, float3, Faction, Entity> CreateEm;
            // Null = this building has no ECB construction path (e.g. Alanthor_Wall
            // hubs are EntityManager-only); the ECB Create falls back to CreateDefault.
            public readonly Func<EntityCommandBuffer, float3, Faction, Entity> CreateEcb;
            public readonly int PresentationId;

            public BuildingRecipe(Func<EntityManager, float3, Faction, Entity> createEm,
                                  Func<EntityCommandBuffer, float3, Faction, Entity> createEcb,
                                  int presentationId)
            {
                CreateEm = createEm;
                CreateEcb = createEcb;
                PresentationId = presentationId;
            }
        }

        /// <summary>
        /// Single source of truth: id -> (EM ctor, ECB ctor, presentation id).
        /// Unknown ids fall back to CreateDefault / PID 100.
        /// </summary>
        private static readonly Dictionary<string, BuildingRecipe> Recipes = BuildRecipes();

        private static Dictionary<string, BuildingRecipe> BuildRecipes()
        {
            return new Dictionary<string, BuildingRecipe>
            {
                // The capital: the Shelter in Age 0, the Fortress from age-up.
                ["Fortress"]        = new BuildingRecipe(Fortress.Create, Fortress.Create, Fortress.PresentationID),
                ["Hut"]             = new BuildingRecipe(Hut.Create, Hut.Create, 102),
                ["GatherersHut"]    = new BuildingRecipe(GatherersHut.Create, GatherersHut.Create, 101),
                ["Barracks"]        = new BuildingRecipe(Barracks.Create, Barracks.Create, 510),
                ["ArcheryRange"]    = new BuildingRecipe(ArcheryRange.Create, ArcheryRange.Create, 511),
                ["TempleOfRidan"]   = new BuildingRecipe(TempleOfRidan.Create, TempleOfRidan.Create, 521),
                ["VaultOfAlmierra"] = new BuildingRecipe(VaultOfAlmierra.Create, VaultOfAlmierra.Create, 530),
                ["FiendstoneKeep"]  = new BuildingRecipe(FiendstoneKeep.Create, FiendstoneKeep.Create, 540),
                ["Alanthor_Wall"]   = new BuildingRecipe(AlanthorWall.CreateHub, null, AlanthorWall.HubPresentationID),
                // The palisade: its own building since 2026-10-02 (Age_0.md
                // § Palisade), on the same hub/segment machinery.
                ["Palisade"]        = new BuildingRecipe(AlanthorWall.CreatePalisadeHub, null, AlanthorWall.HubPresentationID),
                // The Lookout (2026-11-18, Age_0.md § Lookout): sight only,
                // every culture, every age, never converted at age-up.
                [Lookout.BuildingId] = new BuildingRecipe(Lookout.Create, Lookout.Create, Lookout.PresentationID),

                // Runai culture buildings
                ["Runai_Outpost"]      = new BuildingRecipe(RunaiOutpost.Create, RunaiOutpost.Create, 350),
                ["Runai_TradeHub"]     = new BuildingRecipe(TradeHub.Create, TradeHub.Create, 351),
                // (task-062 Q-39 — was missing, falling through to 100/default.)
                ["Runai_TradingPost"]  = new BuildingRecipe(TradingPost.Create, TradingPost.Create, 355),
                ["ThessarasBazaar"]    = new BuildingRecipe(ThessarasBazaar.Create, ThessarasBazaar.Create, 352),
                ["Runai_SiegeWorkshop"] = new BuildingRecipe(RunaiSiegeWorkshop.Create, RunaiSiegeWorkshop.Create, 353),
                ["Runai_Vault"]        = new BuildingRecipe(RunaiVault.Create, RunaiVault.Create, 365),
                // The 2026-10-13 redesign (docs/Design/Age_1_Runai.md): the
                // landmark, the mounted trainer and the Sanctuary.
                ["ThessarasCrossing"]    = new BuildingRecipe(ThessarasCrossing.Create, ThessarasCrossing.Create, ThessarasCrossing.PresentationID),
                ["Runai_GrazingGrounds"] = new BuildingRecipe(GrazingGrounds.Create, GrazingGrounds.Create, GrazingGrounds.PresentationID),
                ["Runai_Arrowyard"]      = new BuildingRecipe(Arrowyard.Create, Arrowyard.Create, Arrowyard.PresentationID),
                ["Runai_Sanctuary"]      = new BuildingRecipe(Sanctuary.Create, Sanctuary.Create, Sanctuary.PresentationID),

                // Alanthor culture buildings. The Practice Range is the LEVELED
                // Archery Range (not a placeable building).
                ["Alanthor_Tower"]         = new BuildingRecipe(WatchTower.Create, WatchTower.Create, 354),
                ["Alanthor_SiegeYard"]     = new BuildingRecipe(AlanthorSiegeYard.Create, AlanthorSiegeYard.Create, 357),
                // The emplacement pair: the platform is the building, the
                // engine standing on it is a separate immobile entity raised
                // by EmplacementCrewSystem (docs/Design/Age_1_Alanthor.md).
                ["Alanthor_BallistaEmplacement"]  = new BuildingRecipe(BallistaEmplacement.Create, BallistaEmplacement.Create, BallistaEmplacement.PresentationID),
                ["Alanthor_TrebuchetEmplacement"] = new BuildingRecipe(TrebuchetEmplacement.Create, TrebuchetEmplacement.Create, TrebuchetEmplacement.PresentationID),
                ["Alanthor_RoyalStable"]   = new BuildingRecipe(RoyalStable.Create, RoyalStable.Create, RoyalStable.PresentationID),
                // The Farm and the Market (Unification decision 55).
                [Farm.BuildingId]          = new BuildingRecipe(Farm.Create, Farm.Create, Farm.PresentationID),
                [Market.BuildingId]        = new BuildingRecipe(Market.Create, Market.Create, Market.PresentationID),

                // Feraldis culture buildings
                ["Feraldis_HuntingLodge"]   = new BuildingRecipe(HuntingLodge.Create, HuntingLodge.Create, 580), // 358 is the Healing Ward
                ["Feraldis_LoggingStation"] = new BuildingRecipe(LoggingStation.Create, LoggingStation.Create, 359),
                ["Feraldis_Longhouse"]      = new BuildingRecipe(Longhouse.Create, Longhouse.Create, 360),
                ["Feraldis_Tower"]          = new BuildingRecipe(TotemTower.Create, TotemTower.Create, 361),
                ["Feraldis_SiegeYard"]      = new BuildingRecipe(FeraldisSiegeYard.Create, FeraldisSiegeYard.Create, 362),
                ["Feraldis_Foundry"]        = new BuildingRecipe(FeraldisFoundry.Create, FeraldisFoundry.Create, 367),
                ["Feraldis_WarTotem"]       = new BuildingRecipe(WarTotem.Create, WarTotem.Create, WarTotem.PresentationID),
                ["Feraldis_Pasture"]        = new BuildingRecipe(Pasture.Create, Pasture.Create, Pasture.PresentationID),
                ["Feraldis_HallOfAxes"]     = new BuildingRecipe(HallOfAxes.Create, HallOfAxes.Create, HallOfAxes.PresentationID),
                // The Great Forge — one per faction (docs/Design/Age_1_Feraldis.md §4).
                [BloodPool.BuildingId]      = new BuildingRecipe(BloodPool.Create, BloodPool.Create, BloodPool.PresentationID),
                ["Feraldis_GreatForge"]     = new BuildingRecipe(GreatForge.Create, GreatForge.Create, GreatForge.PresentationID),
                ["Mine"]                    = new BuildingRecipe(Mine.Create, Mine.Create, Mine.PresentationID),
                // The veilstone half of the extraction pair (iron has the
                // Mine); without this, veilstone was the one territory
                // resource with no way to invest in it.
                ["VeilstoneMine"]           = new BuildingRecipe(VeilstoneMine.Create, VeilstoneMine.Create, VeilstoneMine.PresentationID),

                // Sect buildings — one per sect, capped at 5 per faction
                // (SectBuilding.CapPerFaction). Each trains its sect's unit and
                // sells its sect's research. Alanthor cluster shipped 2026-08-12;
                // the Runai and Feraldis eight land with their own pass.
                ["Sect_Reliquary"]          = new BuildingRecipe(Reliquary.Create, Reliquary.Create, Reliquary.PresentationID),
                ["Sect_MendingHall"]        = new BuildingRecipe(MendingHall.Create, MendingHall.Create, MendingHall.PresentationID),
                ["Sect_Stonehold"]          = new BuildingRecipe(Stonehold.Create, Stonehold.Create, Stonehold.PresentationID),
                ["Sect_Treasury"]          = new BuildingRecipe(Treasury.Create, Treasury.Create, Treasury.PresentationID),
                ["Sect_MusterYard"]         = new BuildingRecipe(MusterYard.Create, MusterYard.Create, MusterYard.PresentationID),
                ["Sect_AshPyre"]         = new BuildingRecipe(AshPyre.Create, AshPyre.Create, AshPyre.PresentationID),
                ["Sect_Ruinworks"]         = new BuildingRecipe(Ruinworks.Create, Ruinworks.Create, Ruinworks.PresentationID),
                ["Sect_ChainAltar"]         = new BuildingRecipe(ChainAltar.Create, ChainAltar.Create, ChainAltar.PresentationID),

                // Raise Anew (Sect of Renewal active power) — three PERMANENT
                // conjured fortifications, one per power level. Not placeable
                // (no BuildCosts / worker row) and never under construction;
                // they file with the ability, not under Buildings/. Routed
                // through this dispatcher so every peer agrees on the
                // NetworkedEntity id (MP harness catch #9).
                [RenewalTower.Id]           = new BuildingRecipe(RenewalTower.Create, RenewalTower.Create, RenewalTower.PresentationID),
                [RenewalFortification.Id]   = new BuildingRecipe(RenewalFortification.Create, RenewalFortification.Create, RenewalFortification.PresentationID),
                [RenewalFortress.Id]        = new BuildingRecipe(RenewalFortress.Create, RenewalFortress.Create, RenewalFortress.PresentationID),
            };
        }

        /// <summary>
        /// Create a building by its ID string.
        /// Automatically loads stats from TechTreeDB if available.
        /// </summary>
        /// <param name="em">EntityManager</param>
        /// <param name="buildingId">Building type: "Fortress", "Barracks", "Hut", "GatherersHut", etc.</param>
        /// <param name="position">World position to spawn at</param>
        /// <param name="faction">Faction the building belongs to</param>
        /// <returns>Created entity</returns>
        public static Entity Create(EntityManager em, string buildingId, float3 position, Faction faction)
        {
            // Build-grid snap (docs/Design/Build_Grid.md). This is the single
            // choke point every spawn path routes through — player placement,
            // AI, scenario seeding, bootstraps and lockstep replay — so
            // snapping HERE leaves no path that can author an off-grid
            // building. Wall SEGMENTS are the one deliberate exception and
            // never come through this dispatch; they are built directly by
            // AlanthorWall.CreateSegment/CreateInstance.
            position = BuildGrid.Snap(position, buildingId);

            // One structural change per spawn — see EntityBuild.
            using var build = EntityBuild.Begin(em);

            Entity entity;
            if (Recipes.TryGetValue(buildingId, out var recipe))
                entity = recipe.CreateEm(em, position, faction);
            else
                entity = CreateDefault(em, buildingId, position, faction);

            // Assign network ID for multiplayer lockstep synchronization
            EntityBuild.Add(em, entity, new NetworkedEntity
            {
                NetworkId = NetworkIdGenerator.GetNextId(),
                SpawnTick = NetworkIdGenerator.CurrentTick
            });

            EntityBuild.Add(em, entity, MakeDisplayName(buildingId));

            if (TryDefenseFor(buildingId, out var defense))
                EntityBuild.Add(em, entity, defense);

            return entity;
        }

        /// <summary>
        /// A building's armour, from its SO (decision 79). Stamped here, the
        /// one choke point every building spawn goes through, because all but
        /// a handful of the per-building factories never set a Defense at all
        /// — the armour on their SOs was data nothing read, and they fought
        /// at 0.
        /// </summary>
        private static bool TryDefenseFor(string buildingId, out Defense defense)
        {
            defense = default;
            if (!TechCatalog.TryGetBuilding(buildingId, out var def) || def == null || def.defense == null)
                return false;
            defense = new Defense
            {
                Melee = def.defense.melee,
                Ranged = def.defense.ranged,
                Siege = def.defense.siege,
                Magic = def.defense.magic,
            };
            return true;
        }

        /// <summary>
        /// Record the exact name of what was asked for. The selection UI used to
        /// re-derive this from a tag-component ladder, which several buildings
        /// never appear in, so they displayed as bare "Building". The id the caller passed is unambiguous.
        /// </summary>
        private static DisplayName MakeDisplayName(string buildingId)
            => new DisplayName { Value = TheWaningBorder.Core.DisplayNames.ForBuildingFixed(buildingId) };

        /// <summary>
        /// Give a standing building the look, the name and the armour of
        /// <paramref name="buildingId"/>: what <see cref="Create(EntityManager, string, float3, Faction)"/>
        /// stamps on a new one. For a building that becomes another
        /// (BuildingConversion); its network number stays its own.
        /// </summary>
        public static void StampIdentity(EntityManager em, Entity entity, string buildingId)
        {
            em.SetComponentData(entity, new PresentationId { Id = GetPresentationId(buildingId) });
            em.AddComponentData(entity, MakeDisplayName(buildingId));
            if (TryDefenseFor(buildingId, out var defense)) em.AddComponentData(entity, defense);
        }

        /// <summary>
        /// Create a building using EntityCommandBuffer for deferred creation.
        /// </summary>
        public static Entity Create(EntityCommandBuffer ecb, string buildingId, float3 position, Faction faction)
        {
            // Same build-grid snap as the EntityManager overload above.
            position = BuildGrid.Snap(position, buildingId);

            using var build = EntityBuild.Begin(ecb);

            Entity entity;
            if (Recipes.TryGetValue(buildingId, out var recipe) && recipe.CreateEcb != null)
                entity = recipe.CreateEcb(ecb, position, faction);
            else
                entity = CreateDefault(ecb, buildingId, position, faction);

            // Assign network ID for multiplayer lockstep synchronization
            EntityBuild.Add(ecb, entity, new NetworkedEntity
            {
                NetworkId = NetworkIdGenerator.GetNextId(),
                SpawnTick = NetworkIdGenerator.CurrentTick
            });

            EntityBuild.Add(ecb, entity, MakeDisplayName(buildingId));

            if (TryDefenseFor(buildingId, out var defense))
                EntityBuild.Add(ecb, entity, defense);

            return entity;
        }

        /// <summary>
        /// Get the PresentationId for a building type.
        /// </summary>
        public static int GetPresentationId(string buildingId)
        {
            if (Recipes.TryGetValue(buildingId, out var recipe)) return recipe.PresentationId;
            return 100;
        }

        /// <summary>
        /// Check if building type can train units.
        /// </summary>
        public static bool CanTrainUnits(string buildingId)
        {
            return buildingId switch
            {
                "Fortress" => true,
                "Barracks" => true,
                "TempleOfRidan" => true,
                "Runai_TradeHub" => true,
                "ThessarasBazaar" => true,
                "Runai_SiegeWorkshop" => true,
                "Alanthor_SiegeYard" => true,
                "Feraldis_Longhouse" => true,
                "Feraldis_SiegeYard" => true,
                _ => false
            };
        }

        /// <summary>
        /// The mutually exclusive LANDMARKS — building one IS the age-up
        /// (docs/Design/Age_0.md § Age-up by landmark, 2026-09-29). Thessara's
        /// Crossing (Runai) joins when the building exists.
        /// </summary>
        private static readonly HashSet<string> ChoiceBuildingIds = new()
        {
            "VaultOfAlmierra", "FiendstoneKeep", "ThessarasCrossing",
        };

        /// <summary>
        /// Returns true if the given building ID is one of the 3 choice buildings.
        /// </summary>
        public static bool IsChoiceBuilding(string buildingId) => ChoiceBuildingIds.Contains(buildingId);

        /// <summary>
        /// Check if a faction already has a choice building (built or under construction).
        /// Returns the building ID if one exists, null otherwise.
        /// Use this for "can the player place a SECOND choice building?" gating —
        /// for the age-up gate, see <see cref="GetCompletedFactionChoiceBuilding"/>.
        /// </summary>
        public static string GetFactionChoiceBuilding(EntityManager em, Faction faction)
        {
            var query = QC_ChoiceBuildingTagFactionTagBuildingTag.Get(em, QT_ChoiceBuildingTagFactionTagBuildingTag);
            var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);

            string result = null;
            for (int i = 0; i < entities.Length; i++)
            {
                var fac = em.GetComponentData<FactionTag>(entities[i]).Value;
                if (fac == faction)
                {
                    result = GetBuildingIdFromEntity(em, entities[i]);
                    break;
                }
            }
            entities.Dispose();
            return result;
        }

        /// <summary>
        /// Like <see cref="GetFactionChoiceBuilding"/>, but only returns a
        /// non-null result if the choice building is COMPLETED (no
        /// UnderConstruction component). Used by the age-up gate so players
        /// (and AI) can't research culture choice / advance era while the
        /// Vault / Keep is still being built.
        /// </summary>
        public static string GetCompletedFactionChoiceBuilding(EntityManager em, Faction faction)
        {
            var query = QC_ChoiceBuildingTagFactionTagBuildingTag.Get(em, QT_ChoiceBuildingTagFactionTagBuildingTag);
            var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);

            string result = null;
            for (int i = 0; i < entities.Length; i++)
            {
                var fac = em.GetComponentData<FactionTag>(entities[i]).Value;
                if (fac != faction) continue;
                if (em.HasComponent<UnderConstruction>(entities[i])) continue;
                result = GetBuildingIdFromEntity(em, entities[i]);
                break;
            }
            entities.Dispose();
            return result;
        }

        /// <summary>
        /// Construction progress (0..1) of the faction's landmark while it is
        /// being built — which IS the age-up progress (Age_0.md § Age-up by
        /// landmark). -1 when the faction has no landmark under construction.
        /// </summary>
        public static float GetFactionChoiceBuildingProgress(EntityManager em, Faction faction)
        {
            var query = QC_ChoiceBuildingTagFactionTagBuildingTag.Get(em, QT_ChoiceBuildingTagFactionTagBuildingTag);
            using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                if (em.GetComponentData<FactionTag>(entities[i]).Value != faction) continue;
                if (!em.HasComponent<UnderConstruction>(entities[i])) continue;
                var uc = em.GetComponentData<UnderConstruction>(entities[i]);
                return uc.Total > 0f ? math.saturate(uc.Progress / uc.Total) : 0f;
            }
            return -1f;
        }

        /// <summary>
        /// Count how many buildings of a given tag type a faction has (built or under construction).
        /// </summary>
        public static int GetFactionBuildingCount<T>(EntityManager em, Faction faction) where T : unmanaged, IComponentData
        {
            var query = FactionBuildings<T>.Query.Get(em, FactionBuildings<T>.Types);
            using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            using var factions = query.ToComponentDataArray<FactionTag>(Unity.Collections.Allocator.Temp);

            int count = 0;
            for (int i = 0; i < entities.Length; i++)
            {
                if (factions[i].Value == faction) count++;
            }
            return count;
        }

        /// <summary>
        /// True when the faction already owns its <c>maxPerFaction</c> of this
        /// building — finished, under construction or still a plan. Ids with
        /// no cap (0) never are. The count needs the building's tag, so a cap
        /// on an id missing from the switch below is a data bug, logged once.
        /// </summary>
        public static bool AtFactionCap(EntityManager em, Faction faction, string buildingId)
        {
            int max = TechCatalog.Building(buildingId).maxPerFaction;
            if (max <= 0) return false;
            int built;
            switch (buildingId)
            {
                case "Hut": built = GetFactionBuildingCount<HutTag>(em, faction); break;
                case "TempleOfRidan": built = GetFactionBuildingCount<TempleOfRidanTag>(em, faction); break;
                case "ThessarasCrossing": built = GetFactionBuildingCount<ThessarasCrossingTag>(em, faction); break;
                case BloodPool.BuildingId: built = GetFactionBuildingCount<BloodPoolTag>(em, faction); break;
                case "Feraldis_GreatForge": built = GetFactionBuildingCount<GreatForgeTag>(em, faction); break;
                // One Vault of Almierra per faction (Age_0.md § Vault, 2026-10-19).
                case "VaultOfAlmierra": built = GetFactionBuildingCount<VaultTag>(em, faction); break;
                // The House of Vaelith sect buildings, one each (Religion.md §3.2).
                case "Sect_Reliquary": built = GetFactionBuildingCount<ReliquaryTag>(em, faction); break;
                case "Sect_MendingHall": built = GetFactionBuildingCount<MendingHallTag>(em, faction); break;
                case "Sect_Stonehold": built = GetFactionBuildingCount<StoneholdTag>(em, faction); break;
                case "Sect_Treasury": built = GetFactionBuildingCount<TreasuryTag>(em, faction); break;
                case "Sect_MusterYard": built = GetFactionBuildingCount<MusterYardTag>(em, faction); break;
                case "Sect_AshPyre": built = GetFactionBuildingCount<AshPyreTag>(em, faction); break;
                case "Sect_Ruinworks": built = GetFactionBuildingCount<RuinworksTag>(em, faction); break;
                case "Sect_ChainAltar": built = GetFactionBuildingCount<ChainAltarTag>(em, faction); break;
                // Six Farms and one Market a player (decision 55).
                case Farm.BuildingId: built = GetFactionBuildingCount<FarmTag>(em, faction); break;
                case Market.BuildingId: built = GetFactionBuildingCount<MarketTag>(em, faction); break;
                // One Fortress per player, ever (decision 69).
                case "Fortress": built = GetFactionBuildingCount<HallTag>(em, faction); break;
                default:
                    if (_uncountedCapWarned.Add(buildingId))
                        UnityEngine.Debug.LogError(
                            $"[BuildingFactory] {buildingId} has maxPerFaction {max} but no tag to count it by — cap ignored.");
                    return false;
            }
            return built + PlannedBuildings.CountOf(em, faction, buildingId) >= max;
        }

        private static readonly System.Collections.Generic.HashSet<string> _uncountedCapWarned
            = new System.Collections.Generic.HashSet<string>();

        private static string GetBuildingIdFromEntity(EntityManager em, Entity entity)
        {
            if (em.HasComponent<VaultTag>(entity)) return "VaultOfAlmierra";
            if (em.HasComponent<FiendstoneKeepTag>(entity)) return "FiendstoneKeep";
            if (em.HasComponent<ThessarasCrossingTag>(entity)) return ThessarasCrossing.BuildingId;
            return null;
        }

        /// <summary>
        /// Default building creation for unknown types.
        /// </summary>
        private static Entity CreateDefault(EntityManager em, string buildingId, float3 position, Faction faction)
        {
            
            var entity = em.CreateEntity(
                typeof(PresentationId),
                typeof(LocalTransform),
                typeof(FactionTag),
                typeof(BuildingTag),
                typeof(Health),
                typeof(LineOfSight),
                typeof(Radius)
            );

            em.SetComponentData(entity, new PresentationId { Id = 100 });
            em.SetComponentData(entity, LocalTransform.FromPositionRotationScale(position, quaternion.identity, 1f));
            em.SetComponentData(entity, new FactionTag { Value = faction });
            em.SetComponentData(entity, new BuildingTag { IsBase = 0 });
            em.SetComponentData(entity, new Health { Value = 500, Max = 500 });
            em.SetComponentData(entity, new LineOfSight { Radius = 10f });
            var gridSize = BuildingSizeConfig.GetSize(buildingId);
            em.SetComponentData(entity, new Radius { Value = BuildingSizeConfig.GetLegacyRadius(gridSize) });
            em.AddComponentData(entity, new BuildingSize { Width = gridSize.x, Height = gridSize.y });

            return entity;
        }

        private static Entity CreateDefault(EntityCommandBuffer ecb, string buildingId, float3 position, Faction faction)
        {

            var entity = ecb.CreateEntity();

            ecb.AddComponent(entity, new PresentationId { Id = 100 });
            ecb.AddComponent(entity, LocalTransform.FromPositionRotationScale(position, quaternion.identity, 1f));
            ecb.AddComponent(entity, new FactionTag { Value = faction });
            ecb.AddComponent(entity, new BuildingTag { IsBase = 0 });
            ecb.AddComponent(entity, new Health { Value = 500, Max = 500 });
            ecb.AddComponent(entity, new LineOfSight { Radius = 10f });
            var gridSize = BuildingSizeConfig.GetSize(buildingId);
            ecb.AddComponent(entity, new Radius { Value = BuildingSizeConfig.GetLegacyRadius(gridSize) });
            ecb.AddComponent(entity, new BuildingSize { Width = gridSize.x, Height = gridSize.y });

            return entity;
        }

        // SECT BUILDINGS (task-063) live in their own branch beside the
        // cultures: Assets/GameData/TechTree/Buildings/Sects/<Building>/.
        // The Temple's chapels were removed 2026-11-18 (decision 80). The old roster's 24 creators are long deleted; the
        // remaining eleven sect-unique buildings (Workshop Eternal /
        // Oath-Stone / Crucible / Sepulchre / Tribunal / Sanctified Pyre /
        // Spire of Witness / War Forge / Furnace / Desecrator / Hollow Altar)
        // each get a folder there when they land — NOT a creator here.
        // SectUniqueBuildingTag is preserved for them.
    }
    // TempleTag and VaultTag are defined in BuildingComponents.cs (global namespace)
}