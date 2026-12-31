// BuildingActionLayouts.cs
// Fixed 4x4 ACTIONS-panel layouts for buildings that want an authored grid
// (Fortress, Hut/House, Gatherer's Hut/Guild, Barracks/Garrison — Alanthor;
// Fortress — Runai).
// EVERY building's menu is the same 4 x 4 grid (2026-11-18, developer: "all
// buildings should preserve the 4x4 action grid"; ActionsPanelPrefabBinder),
// so each layout is 16 slots, row-major, 4 per row:
//   row 0      the training row (a building that trains no units leaves it
//              blank) - except where a layout authors its units in rows of
//              their own (the Garrison: AuthoredTraining)
//   rows 1-2   research
//   row 3      free; its LAST cell (slot 15) is the building's level-up,
//              drawn by the panel - a layout leaves slot 15 empty.
//
// THE TRAINING ROW IS NOT AUTHORED HERE (2026-10-03). It is the building
// SO's trains[], culture-gated by CultureGate and level-gated by each unit's
// minBuildingLevel — the SO is the one list of who trains where. The Ledger
// and King Lexor used to be injected into the capital's row by this file;
// they are on the Fortress SO now.
//
// THE GATES ARE THE TECH SO's (2026-10-03, unification item 21). This file
// only says WHERE a tech sits in the grid; whether it shows and whether it is
// clickable is read from the tech's own TechDefSO:
//   * CULTURE — a tech whose `culture` the faction does not have is BLANK
//     (absent, not greyed). Pre-culture that hides every Alanthor tech; the
//     culture pick reveals them (TechCatalog.CultureAllows, the same test the
//     AI uses).
//   * LEVEL — `minBuildingLevel` against the host's BuildingUpgradeState.Level.
//     Un-met, the slot stays in place, greyed, with a "Requires Lv N" note.
//   * PREREQUISITES — the tech's `prerequisites`; the first un-researched one
//     greys the slot with a "Requires <tech>" note.
// There used to be a SECOND gate here, a per-slot faction AGE 0-3 read as
// FactionEra - 1. Nothing ever raises a faction past Age 1, so every slot
// pinned to Age 2/3 (the upper tool tiers, the surveys, Veilstone Walls,
// Shard Pylons) was invisible to players while the AI — which reads
// researchAt and minBuildingLevel — researched them freely. It is gone.
//
// CHAINS pin a tech ladder to ONE slot and show the current un-consumed tier.
// STARTING research (queuing) — not just completing it — CONSUMES the tech: a
// single tech's slot goes blank, a chain advances to the next tier. Cancelling
// a queued tech un-consumes it, so the button returns.
//
// _layouts applies to Alanthor culture (and culture-None pre-culture, where only
// the Age-0 slots show), _runaiLayouts to the Runai. Whatever has no layout of
// its own falls back to the panel's generic one (units in row 0, research from
// row 1) - on the same 4 x 4 grid.

using TheWaningBorder.Core.Localization;
using System.Collections.Generic;
using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Common;

namespace TheWaningBorder.UI.Data
{
    public enum ActionSlotKind : byte { Empty, Train, Tech, Chain }

    /// <summary>One authored grid cell. Placement only — every gate is the
    /// unit's or the tech's SO (see the header).</summary>
    public readonly struct ActionSlot
    {
        public readonly ActionSlotKind Kind;
        public readonly string Id;        // Train unit id / single Tech id
        public readonly int MinLevel;     // Train only: the unit SO's minBuildingLevel
        public readonly string[] Chain;   // Chain only: the tech ids, lowest tier first

        private ActionSlot(ActionSlotKind kind, string id, int minLevel, string[] chain)
        { Kind = kind; Id = id; MinLevel = minLevel; Chain = chain; }

        public static readonly ActionSlot Empty =
            new ActionSlot(ActionSlotKind.Empty, null, 0, null);
        public static ActionSlot Train(string id, int minLevel) =>
            new ActionSlot(ActionSlotKind.Train, id, minLevel, null);
        public static ActionSlot Tech(string id) =>
            new ActionSlot(ActionSlotKind.Tech, id, 0, null);
        public static ActionSlot ChainOf(params string[] tiers) =>
            new ActionSlot(ActionSlotKind.Chain, null, 0, tiers);
    }

    /// <summary>A slot resolved against live state, ready to render.</summary>
    public struct ResolvedSlot
    {
        public bool Empty;
        public bool IsTrain;   // true = train a unit; false = queue research
        public ActionButton Button;
        /// <summary>All tier ids collapsed into this slot (chain slots only —
        /// lets the renderer show the active tier's research progress on the
        /// slot even while it already displays the successor tier).</summary>
        public string[] ChainIds;
    }

    public static class BuildingActionLayouts
    {
        public const int Cols = 4;
        public const int Rows = 4;
        public const int SlotCount = Cols * Rows;

        // ── Authored layouts (keyed by GetBuildingId) ──────────────────────
        // Row-major 4x4: slots 0-3 = training row, 4-11 = research rows,
        // 12-14 free, 15 = the level-up (drawn by the panel; keep it Empty).
        private static readonly Dictionary<string, ActionSlot[]> _layouts = new()
        {
            // FORTRESS — the capital (the Shelter in Age 0).
            //  Age 0: Stone Tools, Armed Scouts
            //  Alanthor (culture-gated on the SOs): Scouting Celestarii,
            //  Mason Guild
            //  Every culture, Fortress L3: Field Intelligence (Territory_Claims
            //  §7.4) - it had no cell in the 3 x 5 layout.
            //  Training row: from the Fortress SO (see the header).
            ["Fortress"] = new[]
            {
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,

                // Only Stone Tools is researched: the upper tool tiers are
                // granted by the Fortress's levels (decision 53, grantsTechs).
                ActionSlot.Tech("StoneTools"),
                ActionSlot.Tech("ArmedScouts"),
                ActionSlot.Tech("ScoutingCelestarii"),
                ActionSlot.Tech("MasonGuild"),
                // (No wall tech here: Battlements and Shielded Ramparts are
                // researched AT THE WALL HUB. Trade Charters is retired with
                // the Trading Outpost, decision 55.)

                ActionSlot.Tech("FieldIntelligence"),
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,

                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty,   // slot 15: the level-up
            },

            // HUT -> House (Alanthor) — trains nothing and researches nothing
            // (population is its product); the grid stays blank but for the
            // level-up in slot 15.
            ["Hut"] = new[]
            {
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty,   // slot 15: the level-up
            },

            // GATHERER'S HUT -> Guild (Alanthor) — one research, Iron
            // Reinforcements, Alanthor-gated on its SO (the hut has no
            // research in Age 0). Veilstone Walls and Shard Pylons, the two
            // magical tiers above it, were removed 2026-11-29 (decision 126).
            ["GatherersHut"] = new[]
            {
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Tech("IronReinforcements"),
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty,   // slot 15: the level-up
            },

            // BARRACKS -> Garrison (Alanthor), 2026-11-13. One row per thing:
            //  row 0  the building: Conscription and the three decision-71
            //         ladders (weapons, melee armour - army-wide -, speed),
            //         each ladder in ONE cell
            //  row 1  the Spearman and his skills
            //  row 2  the Swordsman and his
            //  row 3  free; the level-up in its last cell (slot 15) like every
            //         building (it sat in slot 0 of the 3 x 5 grid)
            // The units are authored in their rows, so this grid does not take
            // its top row from trains[] (AuthoredTraining).
            ["Barracks"] = new[]
            {
                // row 0: Conscription, then the three ladders
                ActionSlot.Tech("Conscription"),
                ActionSlot.ChainOf("StoneWeapons", "IronWeapons", "VeilstoneWeapons"),
                ActionSlot.ChainOf("PaddedGambeson", "MailHauberk", "PlateHarness"),
                ActionSlot.ChainOf("Drill", "ForcedMarch", "VeteranStride"),

                // row 1: the Spearman (L1) and his three skills
                ActionSlot.Train("Spearman", 0),
                ActionSlot.Tech("ShieldWall"),
                ActionSlot.Tech("Charge"),
                ActionSlot.Tech("Brace"),

                // row 2: the Swordsman (L2) and his two
                ActionSlot.Train("Alanthor_Swordsman", 2),
                ActionSlot.Tech("Parry"),
                ActionSlot.Tech("RecklessAttack"),
                ActionSlot.Empty,

                // row 3: free, then the level-up (slot 15)
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty,
            },

            // SIEGE YARD (decision 147, 2026-12-28). A column for each engine:
            //  row 0  the engines; shot damage
            //  row 1  the first skill of each; plating
            //  row 2  the second skill of each; range
            //  row 3  Field Repair; the level-up in slot 15
            // The last column is what every engine shares, a ladder a cell.
            ["Alanthor_SiegeYard"] = new[]
            {
                ActionSlot.Train("Alanthor_BatteringRam", 0),
                ActionSlot.Train("Alanthor_Catapult", 2),
                ActionSlot.Train("Alanthor_Trebuchet", 3),
                ActionSlot.ChainOf("StoneShotEngines", "IronShotEngines", "VeilstoneShot"),

                ActionSlot.Tech("SiegeScreens"),
                ActionSlot.Tech("RangingShot"),
                ActionSlot.Tech("CannonShrapnel"),
                ActionSlot.ChainOf("IronPlating", "VeilstonePlating", "ReinforcedPlating"),

                ActionSlot.Tech("IronShodRam"),
                ActionSlot.Tech("IncendiaryShot"),
                ActionSlot.Tech("CannonRapidFire"),
                ActionSlot.ChainOf("RangingMarks", "TorsionArms", "CounterweightTuning"),

                ActionSlot.Tech("FieldRepair"),
                ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty,   // slot 15: the level-up
            },
        };

        /// <summary>The Runai's own grids, keyed the same way.</summary>
        private static readonly Dictionary<string, ActionSlot[]> _runaiLayouts = new()
        {
            // FORTRESS (developer, 2026-12-29; docs/Design/Age_1_Runai.md § 7.1).
            //  row 0  Worker, Scout, Caravan Master (L2), Wayfinder (L3): the
            //         Fortress SO's trains[], like every training row
            //  row 1  the four techs of the Runai
            //  row 2  Field Intelligence (L3), every culture's
            //  row 3  the level-up in slot 15
            // The tool tiers come with the levels; Stone Tools and Armed Scouts
            // are the Shelter's, before the age-up.
            ["Fortress"] = new[]
            {
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,

                ActionSlot.Tech("Runai_ScoutingBalloons"),
                ActionSlot.Tech("Runai_Sandcutting"),
                ActionSlot.Tech("Runai_Wayfinding"),
                ActionSlot.Tech("Runai_DesertTrials"),

                ActionSlot.Tech("FieldIntelligence"),
                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,

                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
                ActionSlot.Empty,   // slot 15: the level-up
            },

            // THESSARA'S CROSSING (developer, 2026-12-30; docs/Design/Age_1_Runai.md
            // § 7.2). It trains nobody: its grid is the caravans' research, and who
            // carries what stands beside it (ActionsPanelPrefabBinder.Caravans.cs).
            //  row 0  how much they bring: how many, how full, how fast
            //  row 1  the wagon itself: its health, its archers, Hunker Down
            //  row 2  its soldiers: who and how many, how good
            ["ThessarasCrossing"] = new[]
            {
                ActionSlot.ChainOf("Runai_Caravans1", "Runai_Caravans2", "Runai_Caravans3"),
                ActionSlot.ChainOf("Runai_Loads1", "Runai_Loads2", "Runai_Loads3"),
                ActionSlot.ChainOf("Runai_SwiftWheels", "Runai_SwiftWheels2"),
                ActionSlot.Empty,

                ActionSlot.ChainOf("Runai_StrongAxles", "Runai_StrongAxles2"),
                ActionSlot.Tech("Runai_WagonArchers"),
                ActionSlot.Tech("Runai_HunkerDown"),
                ActionSlot.Empty,

                ActionSlot.ChainOf("Runai_Escort1", "Runai_Escort2", "Runai_Escort3"),
                ActionSlot.ChainOf("Runai_HardenedEscorts", "Runai_HardenedEscorts2"),
                ActionSlot.Empty, ActionSlot.Empty,

                ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty, ActionSlot.Empty,
            },
        };

        /// <summary>The grid of a building for a culture, or null when the panel's
        /// generic one is used (a building without a layout, and all of Feraldis).</summary>
        private static ActionSlot[] LayoutOf(string buildingId, byte culture)
        {
            var layouts = culture == Cultures.None || culture == Cultures.Alanthor ? _layouts
                : culture == Cultures.Runai ? _runaiLayouts : null;
            return layouts != null && layouts.TryGetValue(buildingId, out var slots) ? slots : null;
        }

        /// <summary>Layouts whose Train slots are authored in the grid: their
        /// top row is not filled from the building SO's trains[].</summary>
        private static readonly HashSet<string> AuthoredTraining = new HashSet<string> { "Barracks", "Alanthor_SiegeYard", "ThessarasCrossing" };

        public static bool HasLayout(string buildingId) =>
            buildingId != null && _layouts.ContainsKey(buildingId);

        /// <summary>Faction age = FactionEra.Value - 1, clamped 0..3. NOT a
        /// research gate (see the header); the stats panel's Upgrade button
        /// reads it to know whether the faction has a culture yet.</summary>
        public static int FactionAge(EntityManager em, Faction faction) =>
            System.Math.Max(0, System.Math.Min(3, EntityInfoExtractor.GetFactionEra(em, faction) - 1));

        /// <summary>
        /// Resolve a building's authored layout into 16 render-ready slots.
        /// Returns false (caller falls back to the classic panel) when the
        /// building has no layout in its culture.
        /// </summary>
        public static bool TryResolve(Entity entity, EntityManager em, out ResolvedSlot[] resolved)
        {
            resolved = null;
            string buildingId = EntityActionExtractor.GetBuildingIdPublic(entity, em);
            if (buildingId == null || !TechCatalog.IsReady) return false;

            Faction faction = GameSettings.LocalPlayerFaction;
            if (em.HasComponent<FactionTag>(entity))
                faction = em.GetComponentData<FactionTag>(entity).Value;

            byte culture = GetFactionCulture(em, faction);
            var slots = LayoutOf(buildingId, culture);
            if (slots == null) return false;

            // The Temple's research level is the highest adopted sect level
            // (decision 77); every other host's is its own level.
            int buildingLevel = TheWaningBorder.Entities.ResearchHostLevel.Of(em, entity);

            var research = FactionResearchState.Instance;
            Cost available = EntityActionExtractor.GetFactionResourcesAsCostPublic(em, faction);

            resolved = new ResolvedSlot[SlotCount];
            for (int i = 0; i < SlotCount; i++) resolved[i] = Blank;
            for (int i = 0; i < SlotCount && i < slots.Length; i++)
                resolved[i] = ResolveSlot(slots[i], entity, em, faction, culture, buildingLevel,
                    research, available);
            if (!AuthoredTraining.Contains(buildingId))
                ResolveTrainingRow(buildingId, entity, em, faction, culture, buildingLevel, available, resolved);
            return true;
        }

        /// <summary>
        /// Fill the top row from the building SO's trains[], in order: units
        /// this culture may not field are skipped (CultureGate), and a unit's
        /// minBuildingLevel locks its slot with a "Requires Lv N" note.
        /// </summary>
        private static void ResolveTrainingRow(string buildingId, Entity entity, EntityManager em,
            Faction faction, byte culture, int buildingLevel, Cost available, ResolvedSlot[] resolved)
        {
            for (int c = 0; c < Cols; c++) resolved[c] = Blank;
            if (!TechCatalog.TryGetBuilding(buildingId, out var def) || def.trains == null) return;

            int col = 0;
            foreach (var unitId in def.trains)
            {
                if (col >= Cols) break;
                if (string.IsNullOrEmpty(unitId)) continue;
                if (!CultureGate.CanFactionTrain(unitId, culture)) continue;
                if (CultureGate.IsSupersededByCulture(unitId, culture)) continue;
                int minLevel = TechCatalog.TryGetUnit(unitId, out var unit) ? unit.minBuildingLevel : 0;
                resolved[col++] = ResolveTrain(ActionSlot.Train(unitId, minLevel),
                    entity, em, faction, buildingLevel, available);
            }
        }

        // ── Slot resolution ────────────────────────────────────────────────

        private static readonly ResolvedSlot Blank = new ResolvedSlot { Empty = true };

        private static ResolvedSlot ResolveSlot(ActionSlot slot, Entity building, EntityManager em,
            Faction faction,
            byte culture, int buildingLevel, FactionResearchState research, Cost available)
        {
            switch (slot.Kind)
            {
                case ActionSlotKind.Train:
                    // An authored unit cell obeys the same gates as the
                    // training row: a unit this culture cannot field is absent.
                    if (!CultureGate.CanFactionTrain(slot.Id, culture)) return Blank;
                    // The cell of an Age 0 unit offers its culture's unit
                    // (decision 121: the Militia's cell is the Spearman's).
                    var look = CultureGate.LookVariant(slot.Id, culture);
                    if (look != null) slot = ActionSlot.Train(look, slot.MinLevel);
                    else if (CultureGate.IsSupersededByCulture(slot.Id, culture)) return Blank;
                    return ResolveTrain(slot, building, em, faction, buildingLevel, available);

                case ActionSlotKind.Tech:
                    if (!CultureShows(slot.Id, culture)) return Blank;
                    // Started (queued) or done -> the single slot goes blank.
                    if (Consumed(slot.Id, em, faction, research)) return Blank;
                    return ResolveTech(slot.Id, em, faction, buildingLevel, research, available);

                case ActionSlotKind.Chain:
                    return ResolveChain(slot, em, faction, culture, buildingLevel, research, available);

                default:
                    return Blank;
            }
        }

        private static ResolvedSlot ResolveTrain(ActionSlot slot, Entity building, EntityManager em,
            Faction faction,
            int buildingLevel, Cost available)
        {
            string name = slot.Id;
            Cost cost = default;
            string effect = "";
            float trainTime = 0f;
            if (TechCatalog.TryGetUnit(slot.Id, out var unit))
            {
                name = EntityInfoExtractor.UnitNameFor(slot.Id, GetFactionCulture(em, faction));
                string cls = EntityActionExtractor.UnitClassLabel(unit);
                effect = string.IsNullOrEmpty(unit.description)
                    ? Loc.T(cls ?? "")
                    : (cls != null ? "<color=#b0a890>" + Loc.T(cls) + "</color>\n" : "")
                      + Loc.T(unit.description);
                // The real duration this building will charge, not the SO
                // base — same fix as the roster tooltip in
                // EntityExtractors.Training. Conscription, the building's
                // level, culture and the sect ladders all live in
                // TrainDuration and none of them were visible here.
                trainTime = TheWaningBorder.Training.TrainingSystem
                    .TrainDuration(em, building, slot.Id, faction);
                if (unit.cost != null)
                    cost = new Cost
                    {
                        Supplies = unit.cost.Supplies, Iron = unit.cost.Iron,
                        Veilstone = unit.cost.Veilstone,
                    };
            }

            string req = buildingLevel < slot.MinLevel
                ? string.Format(Loc.T("Requires Lv {0}"), slot.MinLevel) : null;
            bool locked = req != null;
            bool afford = !locked && FactionEconomy.CanAfford(em, faction, cost);

            return new ResolvedSlot
            {
                IsTrain = true,
                Button = new ActionButton
                {
                    Id = slot.Id, Label = name,
                    Tooltip = Tip(name, effect, cost, trainTime, req),
                    Cost = cost, Enabled = !locked, CanAfford = afford,
                    // A picture of the unit as it looks at this level.
                    Icon = ActionIcons.Unit(slot.Id,
                        GetFactionCulture(em, faction) == Cultures.None ? 0 : buildingLevel),
                },
            };
        }

        private static ResolvedSlot ResolveTech(string techId, EntityManager em, Faction faction,
            int buildingLevel, FactionResearchState research, Cost available)
        {
            TechCatalog.TryGetTechnology(techId, out var tech);
            string name = tech != null ? tech.name : techId;
            string effect = tech != null
                ? Loc.T(string.IsNullOrEmpty(tech.desc) ? tech.effect : tech.desc) : "";
            float time = tech != null ? tech.researchTime : 0f;
            Cost cost = tech != null && tech.cost != null ? new Cost
            {
                Supplies = tech.cost.Supplies, Iron = tech.cost.Iron,
                Veilstone = tech.cost.Veilstone,
            } : default;

            // The SO's gates, in the order a player can act on them.
            string req = null;
            int minLevel = tech != null ? tech.minBuildingLevel : 0;
            if (buildingLevel < minLevel)
                req = string.Format(Loc.T(tech != null && tech.researchAt == "TempleOfRidan"
                    ? "Requires sect level {0}" : "Requires Lv {0}"), minLevel);
            else if (tech?.prerequisites != null)
            {
                foreach (var prereq in tech.prerequisites)
                {
                    if (string.IsNullOrEmpty(prereq)) continue;
                    if (research != null && research.HasResearched(faction, prereq)) continue;
                    TechCatalog.TryGetTechnology(prereq, out var pre);
                    req = string.Format(Loc.T("Requires {0}"), Loc.T(pre != null ? pre.name : prereq));
                    break;
                }
            }

            bool locked = req != null;
            bool afford = !locked && FactionEconomy.CanAfford(em, faction, cost);

            return new ResolvedSlot
            {
                IsTrain = false,
                Button = new ActionButton
                {
                    Id = techId, Label = name,
                    Tooltip = Tip(name, effect, cost, time, req),
                    Cost = cost, Enabled = !locked, CanAfford = afford,
                    Icon = ActionIcons.Tech(techId),
                },
            };
        }

        private static ResolvedSlot ResolveChain(ActionSlot slot, EntityManager em, Faction faction,
            byte culture, int buildingLevel, FactionResearchState research, Cost available)
        {
            // Active tier = first not yet consumed (researched OR queued). Once
            // every tier is consumed the slot goes blank.
            int idx = -1;
            for (int i = 0; i < slot.Chain.Length; i++)
                if (!Consumed(slot.Chain[i], em, faction, research)) { idx = i; break; }
            if (idx < 0) return Blank;

            // A tier this culture cannot research ends the chain there (the
            // Alanthor tool tiers after Stone Tools, for anyone else).
            string tier = slot.Chain[idx];
            if (!CultureShows(tier, culture)) return Blank;

            var resolved = ResolveTech(tier, em, faction, buildingLevel, research, available);
            resolved.ChainIds = (string[])slot.Chain.Clone();
            return resolved;
        }

        // ── Helpers ────────────────────────────────────────────────────────

        /// <summary>The tech SO's culture gate — the same test the AI uses.
        /// An unknown id shows (its button then reads as a bare id, which is
        /// louder than a silently missing slot).</summary>
        private static bool CultureShows(string techId, byte culture)
            => !TechCatalog.TryGetTechnology(techId, out var tech)
               || TechCatalog.CultureAllows(tech, culture);

        /// <summary>A tech is "consumed" once it is researched OR merely queued
        /// (started). Cancelling a queued tech un-consumes it.</summary>
        private static bool Consumed(string techId, EntityManager em, Faction faction,
            FactionResearchState research)
        {
            if (research != null && research.HasResearched(faction, techId)) return true;
            return EntityActionExtractor.IsTechQueued(em, faction, techId);
        }

        private static string Tip(string name, string effect, Cost cost, float time, string requirement)
        {
            var sb = new System.Text.StringBuilder(128);
            // Every part through Loc.T: the "\n" + Loc.T("Cost: ") marker is
            // the one ActionsPanelPrefabBinder.ExpandTooltip splits on, so an
            // untranslated "Cost: " left the cost icons out in Portuguese.
            sb.Append("<b>").Append(Loc.T(name)).Append("</b>");
            if (!string.IsNullOrEmpty(effect)) sb.Append('\n').Append(effect);
            if (time > 0f) sb.Append('\n').Append(string.Format(Loc.T("Time: {0}s"), time.ToString("0")));
            if (!cost.IsZero) sb.Append("\n" + Loc.T("Cost: "));   // icon line rendered by the panel
            if (!string.IsNullOrEmpty(requirement)) sb.Append('\n').Append(requirement);
            return sb.ToString();
        }

        // Cached queries — CreateEntityQuery per frame leaks into the world's query registry.
        private static readonly ComponentType[] CultureQueryTypes =
        {
            ComponentType.ReadOnly<HallTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<FactionProgress>(),
        };
        private static TheWaningBorder.Core.CachedEntityQuery _cultureQuery;

        private static byte GetFactionCulture(EntityManager em, Faction faction)
        {
            return CultureConfig.GetCompletedCulture(em, faction);
        }
    }
}
