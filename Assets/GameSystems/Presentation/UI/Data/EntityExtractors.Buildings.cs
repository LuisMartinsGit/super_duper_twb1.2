// EntityExtractors.Buildings.cs
// Building-placement actions (worker palette, icons, culture/era/cap gating)
// plus hut age-up and wall-segment conversion action cells.

using System.Collections.Generic;
using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.UI.Common;

namespace TheWaningBorder.UI.Data
{
    public static partial class EntityActionExtractor
    {
        // Icon cache: loaded once from Resources/UI/Icons/Buildings/
        private static readonly Dictionary<string, UnityEngine.Texture2D> _buildingIconCache = new();

        /// <summary>
        /// Load a building icon from Resources/UI/Icons/Buildings/.
        /// Maps building IDs to icon filenames where they differ.
        /// Returns null if no icon exists for that building.
        /// </summary>
        private static UnityEngine.Texture2D GetBuildingIcon(string buildingId)
            => GetBuildingIcon(buildingId, Cultures.None, 0);

        /// <summary>
        /// The build menu's picture of a building: an isometric render of the
        /// model the player would get (Waning Border > Art > Render Building
        /// Icons writes them from the SOs, 2026-11-02) — the culture's level
        /// prefab at the faction's current level of the type
        /// (<c>&lt;id&gt;_&lt;Culture&gt;_L&lt;n&gt;</c>), else its L1, else the
        /// base SO's form (<c>&lt;id&gt;</c>). Null when no render exists.
        /// </summary>
        private static UnityEngine.Texture2D GetBuildingIcon(string buildingId, byte culture, int level)
        {
            string key = culture == Cultures.None ? buildingId : $"{buildingId}_{CultureConfig.Names[culture]}_L{level}";
            if (_buildingIconCache.TryGetValue(key, out var cached))
                return cached;

            UnityEngine.Texture2D tex = null;
            if (culture != Cultures.None)
            {
                string cultureName = CultureConfig.Names[culture];
                for (int l = System.Math.Max(level, 1); l >= 1 && tex == null; l--)
                    tex = UnityEngine.Resources.Load<UnityEngine.Texture2D>($"UI/Icons/Buildings/{buildingId}_{cultureName}_L{l}");
            }
            if (tex == null)
                tex = UnityEngine.Resources.Load<UnityEngine.Texture2D>($"UI/Icons/Buildings/{buildingId}");
            _buildingIconCache[key] = tex; // Cache even null to avoid repeated lookups
            return tex;
        }

        /// <summary>
        /// A wall piece's picture at a wall level: <c>&lt;id&gt;_L&lt;level&gt;</c>
        /// (Render Building Icons writes one per piece and level from the
        /// Wall_Lvl SOs and WallModuleArt.asset), else the base icon.
        /// </summary>
        private static UnityEngine.Texture2D GetWallIcon(string buildingId, int level)
        {
            string key = $"{buildingId}_L{level}";
            if (_buildingIconCache.TryGetValue(key, out var cached)) return cached;
            var tex = UnityEngine.Resources.Load<UnityEngine.Texture2D>($"UI/Icons/Buildings/{key}");
            if (tex == null) tex = GetBuildingIcon(buildingId);
            _buildingIconCache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Build the two action cells surfaced on a Gatherer's Hut with the
        /// age-up choice marker. Both cells share the same canonical cost
        /// (40 supplies + 30 iron) and the same 5-second timer — only the
        /// outcome differs. While mid-conversion (GathererHutConverting
        /// present and the marker stripped) the helper returns an empty
        /// list, so the panel collapses to a progress display only.
        /// (task-109 phase 2)
        /// </summary>
        private static List<ActionButton> GetHutAgeUpChoiceActions(Entity entity, EntityManager em)
        {
            var actions = new List<ActionButton>();

            // Mid-conversion → no buttons (cannot cancel in v1, per Phase 1
            // canonical design).
            if (em.HasComponent<GathererHutConverting>(entity))
                return actions;

            if (!em.HasComponent<GathererHutAgeUpChoice>(entity))
                return actions;

            Faction faction = GameSettings.LocalPlayerFaction;
            if (em.HasComponent<FactionTag>(entity))
                faction = em.GetComponentData<FactionTag>(entity).Value;

            var cost = TheWaningBorder.Core.Commands.Types.ConvertHutCommandHelper.ConversionCost;
            bool canAfford = !em.Equals(default(EntityManager))
                ? FactionEconomy.CanAfford(em, faction, cost)
                : true;
            Cost available = GetFactionResourcesAsCost(em, faction);

            actions.Add(new ActionButton
            {
                Id = "ConvertToWallHub",
                Label = Loc.T("Convert to Wall Hub"),
                Tooltip = BuildTooltip(
                    "Convert to Wall Hub",
                    "Replaces the hut with a Wall Hub. Adjacent hubs auto-link into wall segments.",
                    cost,
                    available,
                    trainingTime: TheWaningBorder.Core.Commands.Types.ConvertHutCommandHelper.ConversionDuration
                ),
                Cost = cost,
                Enabled = true,
                CanAfford = canAfford,
                Icon = null,
            });

            actions.Add(new ActionButton
            {
                Id = "ConvertToWatchTower",
                // The Alanthor_Tower is displayed "Battle Tower" since
                // 2026-11-18 ("Watch Tower" is the Lookout now).
                Label = Loc.T("Convert to Battle Tower"),
                Tooltip = BuildTooltip(
                    "Convert to Battle Tower",
                    "Replaces the hut with a stand-alone Alanthor Battle Tower (ranged defense).",
                    cost,
                    available,
                    trainingTime: TheWaningBorder.Core.Commands.Types.ConvertHutCommandHelper.ConversionDuration
                ),
                Cost = cost,
                Enabled = true,
                CanAfford = canAfford,
                Icon = null,
            });

            return actions;
        }

        /// <summary>
        /// Build the action cells surfaced when the player selects a wall
        /// instance. Per task-109 Phase 6 the action panel resolves an
        /// instance click to its parent segment and presents:
        ///   - "Convert to Gate (Nx)" — segment-level 3-instance conversion
        ///     (task-109 Phase 5 path). N is min(instance count, 5); a short
        ///     segment is allowed but the label communicates the shortened
        ///     gate width and the helper surfaces a warning suffix.
        ///   - "Convert to Tower"     — per-instance legacy conversion
        ///     (single-instance WallUpgradeState path; cost from BuildCosts).
        /// Mid-conversion (parent segment carries WallSegmentUpgradeState)
        /// the Gate button drops out — only the Tower stays. (task-109 phase 6)
        /// </summary>
        private static List<ActionButton> BuildSegmentConversionActions(Entity entity, EntityManager em)
        {
            var actions = new List<ActionButton>();
            if (!em.HasComponent<WallInstanceTag>(entity)) return actions;

            Faction faction = GameSettings.LocalPlayerFaction;
            if (em.HasComponent<FactionTag>(entity))
                faction = em.GetComponentData<FactionTag>(entity).Value;

            Cost available = GetFactionResourcesAsCost(em, faction);

            // A mounted module whose engine was destroyed sells a new one
            // (docs/Design/Age_1_Alanthor.md § Ballista and Cannon
            // emplacements). First in the list: it is the reason the player
            // clicked an empty emplacement.
            AddReplaceEquipmentAction(actions, em, entity, faction, available);

            // Resolve parent segment to derive the gate width label.
            Entity segment = Entity.Null;
            if (em.HasComponent<WallInstanceParent>(entity))
                segment = em.GetComponentData<WallInstanceParent>(entity).Segment;
            int segmentInstanceCount = 0;
            if (em.Exists(segment) && em.HasBuffer<WallInstanceRef>(segment))
                segmentInstanceCount = em.GetBuffer<WallInstanceRef>(segment).Length;
            int span = AlanthorWall.GateRegionSpan;
            int gateWidth = segmentInstanceCount > 0 ? System.Math.Min(segmentInstanceCount, span) : span;
            bool shortSegment = segmentInstanceCount > 0 && segmentInstanceCount < span;
            bool segmentConverting = em.Exists(segment) && em.HasComponent<WallSegmentUpgradeState>(segment);

            // What may be fitted HERE (docs/Design/Age_1_Alanthor.md § What a
            // module may become): a fitting needs a clear run of untouched
            // modules around it, and a tower needs masonry to stand on.
            int freeRun = AlanthorWall.FreeRunAround(em, entity);
            bool roomForFitting = freeRun >= AlanthorWall.FreeRunForTower && !AlanthorWall.BesideHub(em, entity);
            bool roomForGate = freeRun >= AlanthorWall.FreeRunForGate;
            byte tier = WallTiers.Of(em, entity);
            bool palisade = AlanthorWall.IsPalisade(em, entity);
            // A palisade is a fence: it converts to a GATE (you have to be
            // able to walk through your own wall) and to a HUB (so a fence can
            // still branch), and to nothing else — except the Feraldis Wooden
            // Wall, which also takes a wall TOWER (timberTower below). On the stone wall the level
            // decides the fittings: towers from Stone, a Ballista from
            // Battlemented, a Cannon from Shielded
            // (docs/Design/Age_1_Alanthor.md § The stone wall).
            bool masonry = !palisade && WallTiers.AllowsTowers(tier);

            // Gate cell — segment-level conversion. Drops out while the
            // segment is mid-conversion (no double-charge / double-stack).
            if (!segmentConverting && roomForGate)
            {
                var gateCost = TheWaningBorder.Core.Commands.Types
                    .ConvertSegmentToGateCommandHelper.ConversionCost;
                bool canAffordGate = !em.Equals(default(EntityManager))
                    ? FactionEconomy.CanAfford(em, faction, gateCost)
                    : true;
                string gateLabel = string.Format(Loc.T("Convert to Gate ({0}x)"), gateWidth);
                string gateSubtitle = shortSegment
                    ? string.Format(Loc.T("Short segment — the gatehouse will be built {0} modules wide."), gateWidth)
                    : Loc.T("One gatehouse, three modules wide. The sections beside this one are replaced by it; units path through the middle.");

                actions.Add(new ActionButton
                {
                    Id = "WallSegmentToGate",
                    Label = gateLabel,
                    Tooltip = BuildTooltip(
                        gateLabel,
                        gateSubtitle,
                        gateCost,
                        available,
                        trainingTime: TheWaningBorder.Core.Commands.Types
                            .ConvertSegmentToGateCommandHelper.ConversionDuration
                    ),
                    Cost = gateCost,
                    Enabled = true,
                    CanAfford = canAffordGate,
                    Icon = GetWallIcon(AlanthorWall.GateId, tier),
                });
            }

            // Tower cell — per-instance conversion. A timber palisade cannot
            // carry a tower, and neither can a module boxed in by other
            // fittings.
            // The Feraldis Wooden Wall is the one palisade that carries a tower
            // (docs/Design/Age_1_Feraldis.md § Walls): tower and gate, nothing
            // else. CanConvertToTower is the executor's same test.
            bool timberTower = palisade && !em.Equals(default(EntityManager))
                && WallTiers.PalisadeAllowsTowers(em, faction);
            if ((masonry || timberTower) && roomForFitting
                && TheWaningBorder.Data.BuildCosts.TryGet("Alanthor_WallTower", out var towerCost))
            {
                bool canAffordTower = !em.Equals(default(EntityManager))
                    ? FactionEconomy.CanAfford(em, faction, towerCost)
                    : true;
                actions.Add(new ActionButton
                {
                    Id = "WallInstanceToTower",
                    Label = Loc.T("Convert to Tower"),
                    Tooltip = BuildTooltip(
                        "Convert to Tower",
                        "Reinforces this wall section into a watchtower (ranged defense).",
                        towerCost,
                        available,
                        trainingTime: 10f
                    ),
                    Cost = towerCost,
                    Enabled = true,
                    CanAfford = canAffordTower,
                    Icon = GetWallIcon(AlanthorWall.TowerId, tier),
                });
            }

            // Emplacement cells — mount a war engine on this module's crown.
            // The platform and the engine standing on it stay two entities
            // (docs/Design/Age_1_Alanthor.md § Ballista and Cannon
            // emplacements); the module itself is still wall.
            if (masonry && roomForFitting && WallTiers.AllowsBallista(tier))
                AddEmplacementAction(actions, em, faction, available,
                    "WallToBallista", "Alanthor_BallistaEmplacement",
                    Loc.T("Mount Ballista"),
                    Loc.T("A bolt thrower on the wall: single targets, heavy against buildings. If the engine is destroyed the platform stays, and a new one can be bought with Replace Equipment."), tier);
            if (masonry && roomForFitting && WallTiers.AllowsTrebuchet(tier))
                AddEmplacementAction(actions, em, faction, available,
                    "WallToTrebuchet", "Alanthor_TrebuchetEmplacement",
                    Loc.T("Mount Cannon"),
                    Loc.T("A cannon on the wall: very long range, splash, slow. If the engine is destroyed the platform stays, and a new one can be bought with Replace Equipment."), tier);

            // NO PLACEHOLDER CELLS (2026-09-24). The panel used to fill the
            // gap with disabled "No room" / "No tower" cards explaining the
            // absence. A card the player cannot press is not information, it
            // is clutter, and a tooltip nobody hovers is the wrong place for a
            // rule. An empty action panel on a fence is the correct reading.
            // docs/Design/Age_1_Alanthor.md § The three wall levels.

            // Hub cell — the cell becomes a hub and its segment splits there,
            // so a new wall can be drawn off it (T / X junctions). Costs a hub.
            // A hub of the wall's own kind — so not on a palisade its owner
            // can no longer build (Alanthor / Runai after age-up).
            if (AlanthorWall.CanConvertInstanceToHub(em, entity)
                && WallTiers.CanBuild(em, faction, palisade)
                && TheWaningBorder.Data.BuildCosts.TryGet(AlanthorWall.HubIdFor(palisade), out var hubCost))
            {
                bool canAffordHub = !em.Equals(default(EntityManager))
                    ? FactionEconomy.CanAfford(em, faction, hubCost)
                    : true;
                actions.Add(new ActionButton
                {
                    Id = "WallInstanceToHub",
                    Label = Loc.T("Convert to Hub"),
                    Tooltip = BuildTooltip(
                        "Convert to Hub",
                        "Raises a wall hub on this section. New walls can be drawn from it, so the wall can branch.",
                        hubCost,
                        available,
                        trainingTime: 10f
                    ),
                    Cost = hubCost,
                    Enabled = true,
                    CanAfford = canAffordHub,
                    Icon = GetWallIcon(AlanthorWall.HubIdFor(palisade), tier),
                });
            }

            return actions;
        }

        /// <summary>One "mount an engine here" cell. Both emplacements are
        /// the same card with a different id, cost and engine.</summary>
        private static void AddEmplacementAction(List<ActionButton> actions, EntityManager em,
            Faction faction, Cost available, string actionId, string buildingId,
            string label, string subtitle, byte tier)
        {
            if (!TheWaningBorder.Data.BuildCosts.TryGet(buildingId, out var cost)) return;
            bool canAfford = !em.Equals(default(EntityManager))
                ? FactionEconomy.CanAfford(em, faction, cost) : true;
            actions.Add(new ActionButton
            {
                Id = actionId,
                Label = label,
                Tooltip = BuildTooltip(label, subtitle, cost, available, trainingTime: 12f),
                Cost = cost,
                Enabled = true,
                CanAfford = canAfford,
                Icon = GetWallIcon(buildingId, tier),
            });
        }

        /// <summary>
        /// The Replace Equipment card on an emplacement platform. Offered only
        /// while the engine is gone; while a paid restore runs the card turns
        /// into its countdown (not pressable — the order is already paid).
        /// Price and time are the engine SO's cost / trainingTime, read
        /// through <see cref="EmplacementEquipment"/>, the same numbers the
        /// executor charges.
        /// </summary>
        private static void AddReplaceEquipmentAction(List<ActionButton> actions, EntityManager em,
            Entity platform, Faction faction, Cost available)
        {
            if (em.Equals(default(EntityManager))) return;
            if (!em.HasComponent<EmplacementTag>(platform) || !em.HasComponent<EmplacementCrew>(platform)) return;
            if (!TechCatalog.IsReady) return;
            string engineId = EmplacementEquipment.EngineIdOf(em, platform);
            if (string.IsNullOrEmpty(engineId)) return;

            string label = Loc.T("Replace Equipment");
            if (EmplacementEquipment.IsRestoring(em, platform))
            {
                var crew = em.GetComponentData<EmplacementCrew>(platform);
                int left = (int)System.Math.Ceiling(crew.Restore);
                actions.Add(new ActionButton
                {
                    Id = "ReplaceEquipmentRestoring",
                    Label = string.Format(Loc.T("Restoring ({0}s)"), left),
                    Tooltip = Loc.T("The crew is raising a new engine on this platform."),
                    Enabled = false,
                    CanAfford = true,
                    Icon = null,
                });
                return;
            }
            if (!EmplacementEquipment.IsEmpty(em, platform)) return;

            var cost = EmplacementEquipment.CostOf(engineId);
            float seconds = EmplacementEquipment.SecondsOf(engineId);
            string engineName = TechCatalog.Unit(engineId).name;
            actions.Add(new ActionButton
            {
                Id = "ReplaceEquipment",
                Label = label,
                Tooltip = BuildTooltip(label,
                    string.Format(Loc.T("The {0} on this platform was destroyed. The crew raises a new one when the timer ends; no worker needed."),
                        Loc.T(engineName)),
                    cost, available, trainingTime: seconds),
                Cost = cost,
                Enabled = true,
                CanAfford = FactionEconomy.CanAfford(em, faction, cost),
                Icon = ActionIcons.Unit(engineId, 0),
            });
        }

        // Buildings the player can place via worker (excludes starting buildings and other-faction variants)
        //
        // task-109: Alanthor wall primitives — only "Alanthor_Wall" (hub) and "Alanthor_Tower"
        //           (standalone watch tower) are placeable. "Alanthor_WallTower" and
        //           "Alanthor_WallGate" are CONVERSION-ONLY (segment selection → Convert
        //           to Tower / Convert to Gate). They MUST NOT appear in this HashSet.
        //           See docs/Design/Age_1_Alanthor.md § Wall System (BFME2 hub-and-segment)
        //           and the static-ctor Debug.Assert guard below.
        private static readonly HashSet<string> BuildableBuildings = new()
        {
            // The age-up landmarks are in the Age 0 palette too (2026-11-17),
            // as well as the top bar; Workers build them.
            "VaultOfAlmierra", "FiendstoneKeep", "ThessarasCrossing",
            "Hut", "GatherersHut", "Barracks", "ArcheryRange",
            // BOTH extractors. The Veilstone Mine was absent from this set
            // and so was never offered, despite having an asset, a factory
            // recipe, a footprint, an upgrade ladder and its own placement
            // refusal message — every part except the one that shows it.
            "Mine", "VeilstoneMine",
            "TempleOfRidan",
            // The FORTRESS (Territory_Claims.md §4): how ground with no
            // resource node is locked. One per territory, enforced at placement.
            "Fortress",
            // The two walls are different buildings (2026-10-02): the
            // Palisade is every culture's in Age 0 and Feraldis's after; the
            // Stone Wall (Alanthor_Wall) is Alanthor's from the age-up.
            "Palisade",
            "Alanthor_Wall",
            // The Lookout (2026-11-18, Age_0.md § Lookout): sight only, every
            // culture, every age.
            "Lookout",
            // Runai culture buildings
            // The 2026-10-13 redesign (docs/Design/Age_1_Runai.md §4): the
            // Grazing Grounds, the Wagonworks (Runai_SiegeWorkshop) and the
            // Sanctuary. The Outpost, Trade Hub, chain Trading Post and
            // Thessara's Bazaar are retired (CultureGate.IsRetiredBuilding).
            "Runai_GrazingGrounds", "Runai_Arrowyard", "Runai_SiegeWorkshop", "Runai_Sanctuary",
            // Alanthor culture buildings. Alanthor_PracticeRange retired (it is
            // the LEVELED Archery Range).
            "Alanthor_Tower", "Alanthor_SiegeYard", "Alanthor_RoyalStable",
            // The Farm and the Market (Unification decision 55).
            "Alanthor_Farm", "Alanthor_Market",
            // NO emplacement platforms (2026-09-25): emplacements are
            // WALL-MOUNT ONLY — Mount Ballista / Mount Cannon on a masonry
            // curtain module's panel. The free-standing platforms are
            // guarded out by the static-ctor asserts below.
            // Feraldis culture buildings (2026-10-12, docs/Design/Age_1_Feraldis.md):
            // the Hall of Axes (it was never offered), the Rig Yard (Pasture),
            // the Engine Works (Feraldis_SiegeYard), the War Totem and the Great
            // Forge. The Longhouse and the Totem Tower are retired — the
            // Berserker trains at the War Hall again.
            "Feraldis_HallOfAxes", "Feraldis_Pasture", "Feraldis_SiegeYard",
            "Feraldis_WarTotem", "Feraldis_GreatForge", "Feraldis_BloodPool",
            // Sect buildings — one per sect, one of each per faction,
            // only offered once that sect is adopted. Both gates are enforced
            // in GetBuildingActions; CommandRouter.IssuePlaceBuilding is the
            // authoritative cap. docs/Design/Sects.md section 1.
            "Sect_Reliquary", "Sect_MendingHall", "Sect_Stonehold", "Sect_Treasury",
            "Sect_MusterYard", "Sect_AshPyre", "Sect_Ruinworks", "Sect_ChainAltar"
        };

        /// <summary>
        /// Sect building id -> the sect that unlocks it. A sect building is
        /// offered only to a faction that has adopted its sect, and never more
        /// than SectBuilding.CapPerFaction times.
        /// </summary>
        private static readonly Dictionary<string, string> SectBuildingOwner = new()
        {
            { "Sect_Reliquary",   SectConfig.Antiquity },
            { "Sect_MendingHall", SectConfig.Renewal },
            { "Sect_Stonehold",   SectConfig.Fortitude },
            { "Sect_Treasury",   SectConfig.Prosperity },
            { "Sect_MusterYard",  SectConfig.War },
            { "Sect_AshPyre",  SectConfig.Ash },
            { "Sect_Ruinworks",  SectConfig.Ruin },
            { "Sect_ChainAltar",  SectConfig.Wrath },
        };

        /// <summary>Current count of a faction's sect buildings, by id.</summary>
        private static int SectBuildingCount(EntityManager em, string buildingId, Faction faction)
        {
            if (em.Equals(default(EntityManager))) return 0;
            switch (buildingId)
            {
                case "Sect_Reliquary":   return BuildingFactory.GetFactionBuildingCount<ReliquaryTag>(em, faction);
                case "Sect_MendingHall": return BuildingFactory.GetFactionBuildingCount<MendingHallTag>(em, faction);
                case "Sect_Stonehold":   return BuildingFactory.GetFactionBuildingCount<StoneholdTag>(em, faction);
                case "Sect_Treasury":   return BuildingFactory.GetFactionBuildingCount<TreasuryTag>(em, faction);
                case "Sect_MusterYard":  return BuildingFactory.GetFactionBuildingCount<MusterYardTag>(em, faction);
                case "Sect_AshPyre":  return BuildingFactory.GetFactionBuildingCount<AshPyreTag>(em, faction);
                case "Sect_Ruinworks":  return BuildingFactory.GetFactionBuildingCount<RuinworksTag>(em, faction);
                case "Sect_ChainAltar":  return BuildingFactory.GetFactionBuildingCount<ChainAltarTag>(em, faction);
                default: return 0;
            }
        }

        // task-109: defensive boot-time guard. If a future PR accidentally adds
        // "Alanthor_WallTower" or "Alanthor_WallGate" to BuildableBuildings, this
        // static constructor will fire a Debug.Assert at first class touch (which
        // happens during the first build-action extraction on the local player
        // worker). Keeping the assertion close to the HashSet declaration makes
        // the contract self-documenting.
        static EntityActionExtractor()
        {
            UnityEngine.Debug.Assert(
                !BuildableBuildings.Contains("Alanthor_WallTower"),
                "task-109: Alanthor_WallTower must remain conversion-only (segment → Convert to Tower). Do not add it to BuildableBuildings.");
            UnityEngine.Debug.Assert(
                !BuildableBuildings.Contains("Alanthor_WallGate"),
                "task-109: Alanthor_WallGate must remain conversion-only (segment → Convert to Gate). Do not add it to BuildableBuildings.");
            UnityEngine.Debug.Assert(
                !BuildableBuildings.Contains("Alanthor_BallistaEmplacement"),
                "Emplacements are wall-mount only (Mount Ballista on a masonry curtain module). Do not add Alanthor_BallistaEmplacement to BuildableBuildings.");
            UnityEngine.Debug.Assert(
                !BuildableBuildings.Contains("Alanthor_TrebuchetEmplacement"),
                "Emplacements are wall-mount only (Mount Cannon on a masonry curtain module). Do not add Alanthor_TrebuchetEmplacement to BuildableBuildings.");
        }

        // Cached queries — CreateEntityQuery per frame leaks into the world's query registry.
        private static readonly Unity.Entities.ComponentType[] HallCultureQueryTypes =
            { typeof(HallTag), typeof(FactionTag), typeof(FactionProgress) };
        private static TheWaningBorder.Core.CachedEntityQuery _hallCultureQuery;

        private static List<ActionButton> GetBuildingActions()
        {
            var actions = new List<ActionButton>();
            var faction = GameSettings.LocalPlayerFaction;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            EntityManager em = (world != null && world.IsCreated) ? world.EntityManager : default;

            // Check if faction already has a landmark (Vault/Keep)
            string existingChoice = null;
            if (!em.Equals(default(EntityManager)))
                existingChoice = BuildingFactory.GetFactionChoiceBuilding(em, faction);

            // Determine local faction's culture from the capital's FactionProgress
            byte factionCulture = Cultures.None;
            if (!em.Equals(default(EntityManager)))
            {
                factionCulture = CultureConfig.GetCompletedCulture(em, faction);
            }

            // Get faction era for era gating
            int factionEra = !em.Equals(default(EntityManager))
                ? EntityInfoExtractor.GetFactionEra(em, faction)
                : 1;

            // Get current resources for rich tooltip coloring
            Cost available = GetFactionResourcesAsCost(em, faction);

            // Per-faction caps — counted once so we don't re-query inside the
            // building loop. The Fortress has no per-faction cap: it is one
            // per TERRITORY, which is a question about a position and cannot be
            // answered from a button. Temple of Ridan caps at 1.
            int templeCount = !em.Equals(default(EntityManager))
                ? BuildingFactory.GetFactionBuildingCount<TempleOfRidanTag>(em, faction) : 0;
            const int TempleCap = 1;
            var landmarksListed = new List<string>(3);

            if (TechCatalog.IsReady)
            {
                foreach (var building in TechCatalog.GetAllBuildings())
                {
                    // Only show buildings the player can actually place
                    if (!BuildableBuildings.Contains(building.id)) continue;

                    // EVERY EXTRACTOR IS LISTED (2026-11-13): the Gatherer's
                    // Hut, Mine, Veilstone Mine and Runai Sanctuary are built
                    // from the button over their node, which reads its price,
                    // tooltip and locks from this list; the palette itself
                    // leaves them out (ActionsPanelPrefabBinder.RenderBuilder).

                    // THE LANDMARKS ARE IN THE AGE 0 PALETTE (2026-11-17,
                    // developer: "Add the vault and the other two age buildings
                    // (disabled) to the builder age 0 UI"): all three show until
                    // one is placed; one this build does not ship is greyed.
                    // They, the Temple and the sect buildings are drawn in the
                    // worker's SECOND build panel, the religion panel
                    // (2026-11-18, ActionsPanelPrefabBinder.ReligionPanel.cs).
                    // After the age-up none is offered here — a fallen one is
                    // rebuilt from the button over its rubble (decision 69).
                    bool isLandmark = BuildingFactory.IsChoiceBuilding(building.id);
                    if (isLandmark)
                    {
                        if (existingChoice != null || factionCulture != Cultures.None) continue;
                        landmarksListed.Add(building.id);
                    }

                    // A LOCKED cell the palette still shows (2026-11-02: the
                    // build palette is a fixed 4 x 4 and must not reflow) -
                    // the reason goes to the tooltip, the button is greyed.
                    string lockReason = isLandmark && !LandmarkAvailable(building.id)
                        ? Loc.T("Unavailable in this edition.") : null;

                    // Temple of Ridan: one per faction.
                    if (building.id == "TempleOfRidan" && templeCount >= TempleCap)
                        lockReason = Loc.T("Already built - one Temple per faction.");

                    // Six Farms, one Market (decision 55): shown greyed at the cap.
                    if ((building.id == TheWaningBorder.Entities.Farm.BuildingId
                         || building.id == TheWaningBorder.Entities.Market.BuildingId)
                        && !em.Equals(default(EntityManager))
                        && BuildingFactory.AtFactionCap(em, faction, building.id))
                        lockReason = string.Format(Loc.T("Limit reached - {0} per faction."), building.maxPerFaction);

                    // Sect buildings (Religion.md §3.2): shown for every sect of
                    // this culture's cluster that the edition offers (and for
                    // any other sect once adopted); adopt the sect to unlock it,
                    // a standing Temple to raise it, a cap per faction.
                    if (SectBuildingOwner.TryGetValue(building.id, out var owningSect))
                    {
                        if (em.Equals(default(EntityManager))) continue;
                        bool adopted = SectQuery.IsAdopted(em, faction, owningSect);
                        // EVERY in-edition sect building after the age-up
                        // (2026-11-18): the worker's religion panel is one
                        // column per culture's sect cluster, so a sect not
                        // yet adopted - any cluster's - shows locked with
                        // its reason instead of being left out. A cluster
                        // the edition strips is drawn by the panel as a
                        // greyed placeholder (ActionsPanelPrefabBinder.ReligionPanel.cs).
                        bool offered = SectConfig.IsInEdition(owningSect)
                            && factionCulture != Cultures.None;
                        if (!adopted && !offered) continue;
                        if (!adopted)
                            lockReason = string.Format(Loc.T("Adopt the Sect of {0} first (Religion menu, R)."),
                                SectInfo.ShortName(owningSect));
                        else if (!SectQuery.HasStandingTemple(em, faction))
                            lockReason = Loc.T("Needs a standing Temple of Ridan.");
                        else if (SectBuildingCount(em, building.id, faction)
                                 >= TheWaningBorder.Entities.SectBuilding.CapPerFaction)
                            lockReason = string.Format(Loc.T("Limit reached - {0} per faction."),
                                TheWaningBorder.Entities.SectBuilding.CapPerFaction);
                    }

                    // The Palisade is not culture-prefixed but is still gated:
                    // Alanthor and Runai lose it at age-up, Feraldis keep it
                    // (docs/Design/Age_0.md § Palisade). Same test the
                    // executors apply.
                    if (building.id == AlanthorWall.PalisadeHubId
                        && (em.Equals(default(EntityManager)) || !WallTiers.CanBuild(em, faction, palisade: true)))
                        continue;

                    // Culture gating: the runtime rule CommandRouter also
                    // enforces (CultureGate.CanFactionBuild) — no Archery Range
                    // for a Feraldis slave, no Feraldis building for Alanthor,
                    // and no retired id (the stand-alone Longhouse).
                    if (!isLandmark
                        && !TheWaningBorder.Data.CultureGate.CanFactionBuild(building.id, factionCulture))
                        continue;

                    // Gatherer's Huts stay buildable for every culture, all game
                    // (directive 2026-07-04: Alanthor huts don't despawn in Age 1
                    // and remain buildable throughout).

                    // The Runai Hut is the Waystation (Age_1_Runai.md §4.3): buildable anywhere.

                    var cost = building.cost != null ? new Cost
                    {
                        Supplies = building.cost.Supplies,
                        Iron = building.cost.Iron,
                        Veilstone = building.cost.Veilstone
                    } : default;
                    // Show what THIS faction would be charged (the executor's
                    // price): Deep Foundations. Ids the cost table does not carry
                    // keep the catalog figure.
                    if (!em.Equals(default(EntityManager))
                        && TheWaningBorder.Data.BuildCosts.Exists(building.id))
                        cost = TheWaningBorder.Data.BuildCosts.For(em, faction, building.id);

                    bool canAfford = !em.Equals(default(EntityManager))
                        ? FactionEconomy.CanAfford(em, faction, cost)
                        : true;

                    // Era gating: show button disabled with requirement text instead of hiding
                    bool eraLocked = building.minEra > 0 && building.minEra > factionEra;
                    string requirement = eraLocked
                        ? string.Format(Loc.T("Requires: Era {0}"), building.minEra) : null;
                    if (lockReason != null)
                        requirement = lockReason + (requirement != null ? "\n" + requirement : "");

                    // The Temple also costs a Religion Point (Religion.md §2),
                    // which is earned by killing the curse.
                    if (building.id == "TempleOfRidan" && !em.Equals(default(EntityManager))
                        && FactionReligionPointsHelper.Cfg.templeRp > 0)
                    {
                        int rpCost = FactionReligionPointsHelper.Cfg.templeRp;
                        bool rpOk = FactionReligionPointsHelper.CanAfford(em, faction, rpCost);
                        canAfford &= rpOk;
                        requirement = string.Format(factionCulture == Cultures.Feraldis
                                ? Loc.T("Costs {0} Religion Point — earned by drawing blood: kills and sacrifices")
                                : Loc.T("Costs {0} Religion Point — earned by killing curse units"), rpCost)
                            + (requirement != null ? "\n" + requirement : "");
                    }

                    // A wall is paid per 3 m module on top of its hubs: say so,
                    // with the module's own price.
                    if (AlanthorWall.IsWallHubId(building.id))
                    {
                        var mod = TheWaningBorder.Core.Commands.CommandRouter.WallModuleCost(
                            building.id == AlanthorWall.PalisadeHubId);
                        string modText = mod.Iron > 0
                            ? string.Format("{0} S + {1} I", mod.Supplies, mod.Iron)
                            : string.Format("{0} S", mod.Supplies);
                        requirement = string.Format(Loc.T("Price shown is per hub. Each 3 m of wall costs {0} more."), modText)
                            + (requirement != null ? "\n" + requirement : "");
                    }

                    // After age-up a building is offered under the name it will
                    // carry once raised — its culture's level-1 name (Hut ->
                    // House, Barracks -> Garrison, Shelter -> Fortress), since
                    // BuildingCultureAutoLevelSystem bumps it to level 1. Age 0
                    // keeps the SO name.
                    string buildingName = EntityInfoExtractor.CulturedBuildName(building.id, factionCulture)
                        ?? building.name;

                    string tooltip = BuildTooltip(
                        building.id == "Alanthor_Wall"
                            ? WallTiers.DisplayName(WallTiers.LevelFor(em, faction)) : buildingName,
                        building.role,
                        cost,
                        available,
                        requirement: requirement,
                        description: building.description
                    );

                    // The stone wall is named for the level this faction's wall
                    // stands at: Stone, Battlemented or Shielded
                    // (docs/Design/Age_1_Alanthor.md § The stone wall).
                    string label = building.id == "Alanthor_Wall"
                        ? WallTiers.DisplayName(WallTiers.LevelFor(em, faction))
                        : buildingName;

                    actions.Add(new ActionButton
                    {
                        Id = building.id,
                        Label = Loc.T(label),
                        Tooltip = tooltip,
                        Cost = cost,
                        Enabled = !eraLocked && lockReason == null,
                        CanAfford = canAfford && !eraLocked && lockReason == null,
                        ShownWhenLocked = lockReason != null && !eraLocked,
                        // The stone hub is drawn at the faction's WALL level.
                        Icon = building.id == AlanthorWall.HubId && !em.Equals(default(EntityManager))
                            ? GetWallIcon(building.id, WallTiers.LevelFor(em, faction))
                            : GetBuildingIcon(building.id, factionCulture,
                            factionCulture == Cultures.None || em.Equals(default(EntityManager)) ? 0
                                : TheWaningBorder.Buildings.FactionBuildingLevels.Get(em, faction, building.id))
                    });
                }
            }

            // A landmark this edition strips from the data (the demo ships no
            // Feraldis or Runai content) is still shown, greyed, so the Age 0
            // palette always shows the three choices.
            if (existingChoice == null && factionCulture == Cultures.None)
            {
                foreach (var (id, name) in LandmarkSlots)
                {
                    if (landmarksListed.Contains(id)) continue;
                    actions.Add(new ActionButton
                    {
                        Id = id,
                        Label = Loc.T(name),
                        Tooltip = BuildTooltip(Loc.T(name), null, default, available,
                            requirement: Loc.T("Unavailable in this edition.")),
                        Enabled = false,
                        CanAfford = false,
                        ShownWhenLocked = true,
                        Icon = GetBuildingIcon(id, factionCulture, 0),
                    });
                }
            }

            actions.RemoveAll(a => !TheWaningBorder.Tutorial.TutorialMissionState.AllowsBuilding(a.Id));
            return actions;
        }

        /// <summary>The three age-up landmarks, in palette order.</summary>
        private static readonly (string id, string name)[] LandmarkSlots =
        {
            ("VaultOfAlmierra", "Vault of Almiérra"),
            ("FiendstoneKeep", "Fiendstone Keep"),
            ("ThessarasCrossing", "Thessara's Crossing"),
        };

        /// <summary>The landmark can be placed in this build: it ages up into
        /// a culture this edition ships (the executor re-checks).</summary>
        private static bool LandmarkAvailable(string id)
        {
            byte c = TheWaningBorder.Work.LandmarkAgeUp.CultureOf(id);
            return c != Cultures.None && !CultureConfig.IsComingSoon(c)
                && TheWaningBorder.Tutorial.TutorialMissionState.AllowsBuilding(id);
        }

    }
}
