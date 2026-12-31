// ActionsPanelPrefabBinder.cs
// The two sunk trays of the match dock (docs/Design/UI_Skins.md): everything the
// selection can be told to do. GameUIManager puts it on "GameUI_ActionsPanel";
// it builds itself from the pieces of the look (UI/Skin/Kit.cs), so it changes
// with the player's age and culture. (Until 2026-12-26 it bound an authored
// Synty prefab; the class kept its name.)
//
//   tray A  what the selection can do OF ITS OWN
//           units      the skills and abilities, a column for every kind of unit
//                      (ActionsPanelPrefabBinder.Skills.cs)
//           a building what it is making (.Queue.cs) beside its 4 x 4 grid
//           Workers    the build palette, 4 x 4
//   tray B  what EVERY unit can be told: orders, formation, stance
//           (.Controls.cs) - or, while Workers are selected, the landmarks and
//           the sects' buildings (.ReligionPanel.cs), or the Vault's bars
//
// - WORKER: the build palette. Only buildings unlockable at the CURRENT
//   age are visible (era-locked entries are hidden outright, not greyed);
//   visible entries grey out when resources are missing. Special/choice
//   buildings never appear here (they come pre-filtered from
//   EntityActionExtractor.GetBuildingActions). The palette is four FIXED
//   category rows.
// - BUILDING: EVERY building's menu is the same 4 x 4 grid (2026-11-18,
//   developer: "all buildings should preserve the 4x4 action grid"): all
//   sixteen cells held in place (an empty cell is a mark on the tray, so
//   nothing slides along). Rows:
//     row 0     what the building makes or does: its trainable units, or its
//               own commands (wall / gate / hut conversions, Forge bays,
//               Reliquary powers, the Market's buy row, the Vault's deposits);
//               blank when it has none. More than four wrap onto row 1.
//     rows 1-2  research, from the first row after row 0's content. Tiered
//               research occupies ONE fixed cell per chain and advances to
//               the next tier the moment the current tier STARTS researching
//               (queued techs vanish from the extractor's list, so the
//               successor takes the same cell; cancelling brings the tier
//               back); an exhausted chain leaves its cell blank.
//     row 3     overflow of the rows above; its LAST cell (15) is always the
//               building's level-up (RenderUpgradeSlot).
//   A building with more than fifteen cells is PAGED: rows 0-2 show twelve
//   cells a page, row 3 starts with a page button (cycles the pages) and
//   still ends in the level-up. Authored layouts (BuildingActionLayouts),
//   the Market and the Vault place their cells themselves within the same
//   sixteen.
//
// Button tint follows the category color scheme:
//   green = economy, blue = defenses, brown = research,
//   red = military, purple = religion, gold = the Temple.
// Icons come from the catalog entitySymbols (by id/label) with the
// Resources/UI/Icons building textures as fallback; a flat pictogram is worn in
// the look's own metal (UISkins.Icon). Icon-less actions show a text caption.

using System.Collections.Generic;
using TMPro;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Skin;
using TheWaningBorder.UI.World;
using TheWaningBorder.UI.Data;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder : MonoBehaviour
    {
        private const float RefreshInterval = 0.15f;
        /// <summary>
        /// THE BUILD PALETTE IS FOUR CATEGORY ROWS (2026-10-22): Economy /
        /// Training / Defense / Special, one row each (BuildRowOf, BuildOrder).
        /// Every building menu uses the same sixteen cells.
        /// </summary>
        private const int WorkerRows = 4;

        /// <summary>Synthetic action id for the building level-up cell.</summary>
        private const string UpgradeActionId = "BuildingUpgrade";

        /// <summary>True while the trays are up.</summary>
        public static bool Active { get; private set; }

        private enum Category { Economy, Defense, Research, Military, Religion, Temple }

        private static readonly HashSet<string> EconomyBuildings = new()
        {
            "Hut", "GatherersHut", "Mine", "VeilstoneMine",
            "Runai_Sanctuary",
            "Feraldis_HuntingLodge", "Feraldis_LoggingStation",
            "Alanthor_Farm", "Alanthor_Market",
        };
        // The Feraldis blood buildings: purple, and side by side in the
        // palette's last row (developer, 2026-12-20). Not ReligionBuildings,
        // which is the list the worker's SECOND panel draws.
        private static readonly HashSet<string> RitualBuildings = new()
        {
            "Feraldis_BloodPool", "Feraldis_GreatForge",
        };
        // The Fortress sits in the Defense row of the build palette
        // (2026-10-22), so it is tinted with the row.
        private static readonly HashSet<string> DefenseBuildings = new()
        {
            "Palisade", "Alanthor_Wall", "Alanthor_Tower", "Feraldis_Tower", "Fortress",
            "Lookout",
        };

        // ── The build palette's four rows (2026-10-22) ────────────────────
        // Economy / Training / Special / Defense, one grid row each, in this
        // order within the row. An id the table does not name joins the row
        // its colour category implies, after the named ones, in catalog
        // order — so a new building is never dropped from the palette.
        // THE PALETTE IS 4 x 4 (2026-11-13, developer: square again now that
        // the Guild and the Mine are built from their node - NodeButton.cs;
        // it was 5 x 4 from 2026-11-11): economy (green) /
        // military (red) / three defensive (blue) + the Temple (gold) /
        // the sect buildings (purple), shown greyed until their sect is
        // adopted, so the grid never reflows as the match goes on.
        private enum BuildRow { Economy, Training, Defense, Special }

        private static readonly string[][] BuildOrder =
        {
            // Economy: Farm, House, Market (decision 55). The extractors -
            // Guild, Mine, Veilstone Mine - are not palette entries: they are
            // built from the button over their node (NodeButton.cs).
            // Feraldis list theirs as well (2026-12-20): they have no Farm or
            // Market, and their Veilstone Mine stands beside the curse.
            new[] { "Alanthor_Farm", "Hut", "Alanthor_Market", "GatherersHut", "Mine", "VeilstoneMine" },
            // Military: Garrison (Barracks), Archery Range, Royal Stable, Siege Yard
            new[] { "Barracks", "ArcheryRange", "Alanthor_RoyalStable", "Alanthor_SiegeYard",
                    "Feraldis_HallOfAxes", "Feraldis_Pasture", "Feraldis_SiegeYard",
                    "Runai_GrazingGrounds", "Runai_Arrowyard", "Runai_SiegeWorkshop" },
            // Defense (developer, 2026-11-18): Palisade, Watch Tower (the
            // Lookout id), Wall, Battle Tower (the Alanthor_Tower id). The
            // Fortress is never placed from here (decision 69). The Temple
            // left this row for the religion panel.
            new[] { "Palisade", "Lookout", "Alanthor_Wall", "Alanthor_Tower", "Feraldis_Tower",
                    "Fortress" },
            // Row 4, RESERVED for research buildings (developer, 2026-11-18:
            // "maybe a building with super advanced expensive tech, and a
            // blacksmith" - not decided). Empty for Alanthor; when buildings
            // land here they take the purple of the scheme. It holds only
            // what fits nowhere else today: the Feraldis War Totem, and the
            // Temple after an age-up that never raised one (RenderBuilder).
            // The landmarks, the Temple and the sect buildings are drawn in
            // the worker's second panel (ReligionPanel.cs), never here.
            new[] { "Feraldis_BloodPool", "Feraldis_GreatForge", "Feraldis_WarTotem", "TempleOfRidan" },
        };
        /// <summary>Columns of the build palette: 4 x 4 since 2026-11-13 (developer).</summary>
        private const int PaletteCols = 4;
        /// <summary>Cells the build palette may use.</summary>
        private const int PaletteSlotCount = PaletteCols * WorkerRows;

        // ── Every building menu's 4 x 4 grid (2026-11-18) ────────────────
        // The same square as the build palette.
        /// <summary>Columns of a building's menu.</summary>
        private const int BuildingCols = PaletteCols;
        /// <summary>Cells of a building's menu: 4 x 4.</summary>
        private const int BuildingCells = PaletteSlotCount;
        /// <summary>The bottom-right cell: always the building's level-up.</summary>
        private const int UpgradeCell = BuildingCells - 1;
        /// <summary>Cells a page shows when a building needs more than the
        /// fifteen before the level-up: rows 0-2, so pages keep their rows.</summary>
        private const int PageCells = 3 * BuildingCols;
        /// <summary>The page button: the first cell of row 3.</summary>
        private const int PagerCell = PageCells;

        private static BuildRow BuildRowOf(string id)
        {
            for (int r = 0; r < BuildOrder.Length; r++)
                if (System.Array.IndexOf(BuildOrder[r], id) >= 0) return (BuildRow)r;
            return BuildingCategory(id) switch
            {
                Category.Economy  => BuildRow.Economy,
                Category.Defense  => BuildRow.Defense,
                Category.Temple   => BuildRow.Defense,
                Category.Religion => BuildRow.Special,
                _                 => BuildRow.Training,
            };
        }

        /// <summary>Rank of an id inside its row: named ids first, in table
        /// order; unnamed ones after, keeping their incoming order.</summary>
        private static int BuildRankOf(string id, int row)
        {
            int i = System.Array.IndexOf(BuildOrder[row], id);
            return i >= 0 ? i : BuildOrder[row].Length;
        }
        private static readonly HashSet<string> ReligionBuildings = new()
        {
            "TempleOfRidan", "FiendstoneKeep", "VaultOfAlmierra", "ThessarasCrossing",
            // Sect buildings are religion (Religion.md §3.2), not military.
            "Sect_Reliquary", "Sect_MendingHall", "Sect_Stonehold", "Sect_Treasury",
            "Sect_MusterYard", "Sect_AshPyre", "Sect_Ruinworks", "Sect_ChainAltar",
        };
        // Everything else placeable (Barracks, ranges, siege yards, stables,
        // Longhouse = cultured Barracks, ...) falls through to Military.

        /// <summary>One cell: a piece of the look, a picture, a dark sweep for what
        /// is still to wait, a short number. An empty cell of a grid is a mark on
        /// the tray, so the grid keeps its shape.</summary>
        private sealed class Slot
        {
            public GameObject Root;
            public Button Button;
            public SkinButton Face;
            public Image Icon;
            public Image CooldownFill;
            public TMP_Text Caption;
            public System.Action Click;
            public string Tooltip;
            public string ActionId;
            public string[] ChainIds;       // techs collapsed into this slot
            public GameObject Empty;        // what an empty cell shows, if anything
            public string Kind;             // cell, round or hex
            public float Size;              // of the drawn field, in screen points
            /// <summary>A short number over the bottom of the cell, under the
            /// icon (the Market's rates, the Vault's bonuses; 2026-11-15).
            /// Hidden unless SetBadge shows it.</summary>
            public GameObject BadgeRoot;
            public TMP_Text Badge;
        }

        // ── the places in tray A, in screen points ──
        private const float CellPitch = 53f, CellScale = 0.96f, CellSize = 48f;
        private const float GridX = MatchDock.AX + 84f;             // middle of the first column
        private const float GridY = MatchDock.AY + MatchDock.AH - 29f;  // middle of the first row
        private const float SideX = MatchDock.AX + 27f;             // the queue, the row marks
        private const float RuleX = MatchDock.AX + 53f;             // the line beside them
        private const float CaptionY = MatchDock.AY + MatchDock.AH + 9f;

        /// <summary>What tray A is showing.</summary>
        private enum TrayMode { None, Palette, Building, Skills }

        private MatchDock _dock;
        private Slot[] _slots;                                       // the sixteen cells
        private RectTransform _trayA, _trayB, _gridRoot, _side, _rowMarks;
        private readonly SkinImage[] _rowMark = new SkinImage[WorkerRows];
        private TMP_Text _captionA, _captionSide, _captionB;
        private TrayMode _mode;

        private Dictionary<string, Sprite> _symbols;
        private static readonly Dictionary<Texture2D, Sprite> _spriteCache = new();
        private SelectionChangeDetector _detector;
        private float _timer;
        private Entity _entity;
        private bool _upgradeOverflowLogged;
        // The page a building with more than fifteen cells is showing; a new
        // selection starts on the first.
        private int _page;
        private Entity _pageEntity;

        public void Build(MatchDock dock, Dictionary<string, Sprite> symbols)
        {
            _dock = dock;
            _symbols = symbols;
            Active = true;

            _trayA = Kit.Fill(transform, "TrayA");
            _trayB = Kit.Fill(transform, "TrayB");
            _captionSide = Kit.Text(_trayA, "CaptionSide", MatchDock.AX + 3f, CaptionY, "", 13.5f, Ink.Dim, Face.Text, Side.Left, 54f);
            _captionA = Kit.Text(_trayA, "Caption", MatchDock.AX + 3f, CaptionY, "", 13.5f, Ink.Dim, Face.Text, Side.Left, 170f);
            _captionB = Kit.Text(_trayB, "Caption", MatchDock.BX + 3f, CaptionY, "", 13.5f, Ink.Dim, Face.Text, Side.Left, 160f);

            _gridRoot = Kit.Fill(_trayA, "Actions");
            _side = Kit.Fill(_gridRoot, "Side");
            var rule = Kit.Flat(_side, "Rule", Color.white);
            Kit.Place(rule.rectTransform, RuleX, MatchDock.AY + 12f, 1f, MatchDock.AH - 24f);
            rule.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0.3f);
            // What each row of the palette is for.
            _rowMarks = Kit.Fill(_side, "RowMarks");
            string[] marks = { "bag_1", "battle", "fortress_1", "fire" };
            for (int r = 0; r < WorkerRows; r++)
            {
                var m = Kit.Icon(_rowMarks, "Row" + r, marks[r], SideX, GridY - r * CellPitch, 21f);
                m.color = Kit.Seen(new Color(1f, 1f, 1f, 0.75f));
                _rowMark[r] = m.GetComponent<SkinImage>();
            }

            _slots = new Slot[PaletteSlotCount];
            for (int i = 0; i < _slots.Length; i++)
                _slots[i] = MakeCell(_gridRoot, "Cell" + i, GridX + (i % PaletteCols) * CellPitch,
                    GridY - (i / PaletteCols) * CellPitch, CellScale, mark: true);

            BuildQueue();
            BuildSkills();
            BuildControls();
            BuildReligionPanel();
            BuildVaultBars();
            BuildTrade();
            BuildNodeButton();
            SetMode(TrayMode.None);
            Show(false, false);
        }

        private void OnDestroy()
        {
            Active = false;
            DestroyNodeButton();
        }

        private void OnDisable()
        {
            if (_dock != null) _dock.TrayA = _dock.TrayB = false;
            HideNodeButton();
        }

        private void SetMode(TrayMode mode)
        {
            _mode = mode;
            Kit.SetActive(_gridRoot, mode == TrayMode.Palette || mode == TrayMode.Building);
            Kit.SetActive(_rowMarks, mode == TrayMode.Palette);
            Kit.SetActive(_skillsRoot, mode == TrayMode.Skills);
            Kit.SetActive(_queueRoot, mode == TrayMode.Building);
            bool side = mode == TrayMode.Building;
            Say(_captionSide, side ? Loc.T("Queue") : "");
            Say(_captionA, mode == TrayMode.Palette ? Loc.T("Build")
                : mode == TrayMode.Building ? Loc.T("Train and research")
                : mode == TrayMode.Skills ? Loc.T("Skills") : "");
            Kit.Place(_captionA.rectTransform, (side ? GridX - 24f : MatchDock.AX + 3f), CaptionY - 10f, 170f, 20f);
        }

        private static void Say(TMP_Text label, string text)
        {
            if (label.text != text) label.text = text;
        }

        /// <summary>Which trays are out. The dock grows and shrinks with them.</summary>
        private void Show(bool a, bool b)
        {
            Kit.SetActive(_trayA, a);
            Kit.SetActive(_trayB, b);
            _dock.TrayA = a;
            _dock.TrayB = b;
        }

        // The roster focus the skills were last drawn for: clicking a coin lights
        // its column at once, not at the next 0.15 s tick.
        private string _lastRosterFocus;

        private void Update()
        {
            if (_slots == null) return;
            bool changed = _detector.Poll();
            if (changed) UnitRosterFocus.FocusedName = null;
            if (!ReferenceEquals(_lastRosterFocus, UnitRosterFocus.FocusedName))
            {
                _lastRosterFocus = UnitRosterFocus.FocusedName;
                changed = true;
            }
            _timer += Time.unscaledDeltaTime;
            if (_timer >= RefreshInterval || changed)
            {
                _timer = 0f;
                Refresh();
            }
            // Every frame: it follows the cursor over nodes, not the palette tick.
            UpdateNodeButton();
            UpdateSkillClocks();
            UpdateCall();
        }

        private static EntityManager EM(out bool ok)
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            ok = world != null && world.IsCreated;
            return ok ? world.EntityManager : default;
        }

        private void Refresh()
        {
            var em = EM(out bool ok);
            _builderActions = null;
            _nodeDirty = true;
            if (!ok || GameSettings.IsSpectating) { Show(false, false); return; }

            _entity = FirstOwnedSelected(em);
            if (_entity == Entity.Null) { Show(false, false); return; }

            // A site makes nothing yet: the only thing to be told is to stop.
            if ((em.HasComponent<UnderConstruction>(_entity) || em.HasComponent<PlannedBuilding>(_entity))
                && !em.HasComponent<GathererHutConverting>(_entity))
            {
                SetMode(TrayMode.Building);
                BlankGrid();
                RenderQueue(em);
                Show(true, false);
                return;
            }

            _tray = TrayContent.None;
            int used;
            if (em.HasComponent<CanBuild>(_entity))
            {
                var info = EntityActionExtractor.GetActionInfo(_entity, em);
                if (info.Type != ActionType.BuildingPlacement
                    || info.Actions == null || info.Actions.Count == 0)
                { Show(false, false); return; }
                SetMode(TrayMode.Palette);
                used = RenderBuilder(em, info.Actions);
                _builderActions = info.Actions;
                ShowB(TrayContent.Sects);
                Show(used > 0, true);
                return;
            }

            used = RenderBuilding(em);
            if (used >= 0)
            {
                SetMode(TrayMode.Building);
                RenderQueue(em);
                ShowB(_tray);
                Show(true, _tray != TrayContent.None);
                return;
            }

            if (!RenderUnits(em)) { Show(false, false); return; }
        }

        // ── what tray B holds ──

        private enum TrayContent { None, Controls, Sects, Vault, Trade }
        private TrayContent _tray;

        private void ShowB(TrayContent what)
        {
            Kit.SetActive(_controlsRoot, what == TrayContent.Controls);
            Kit.SetActive(_sectsRoot, what == TrayContent.Sects);
            Kit.SetActive(_vaultRoot, what == TrayContent.Vault);
            Kit.SetActive(_tradeRoot, what == TrayContent.Trade);
            Say(_captionB, what == TrayContent.Controls ? Loc.T("Every unit")
                : what == TrayContent.Vault ? Loc.T("Vault bars")
                : what == TrayContent.Trade ? _tradeCaption
                : what == TrayContent.Sects ? SectsCaption : "");
        }

        private static readonly string[] FormationLabels = { "Box", "Line", "Wedge", "Stagger" };

        /// <summary>
        /// What each shape is actually for. The grid is four small plans and
        /// a name; without these there is nothing to tell a player why they
        /// would ever leave Box.
        /// </summary>
        private static readonly string[] FormationTips =
        {
            "<b>Box</b>\nCompact rectangle. The all-round default — good for moving a "
                + "mixed group without exposing a flank.",
            "<b>Line</b>\nWide, shallow rank. Maximises how many units can shoot or "
                + "engage at once; fragile if hit from the side.",
            "<b>Wedge</b>\nArrowhead. Concentrates the leading edge for a charge that "
                + "punches through a line.",
            "<b>Stagger</b>\nOffset rows. Spreads the group out so area damage and "
                + "siege hit fewer units at a time.",
        };
    }
}
