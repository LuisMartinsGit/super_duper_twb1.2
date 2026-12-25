// GameUIManager.cs
// Runtime host for the FINAL authored game UI (Assets/GameData/Scenes/Menus/
// GameUI prefabs, wired through Resources/GameUICatalog). Replaces the old
// IMGUI / UI Toolkit HUD stacks entirely (removed 2026-07-17): GameBootstrap
// adds this one component, it instantiates every assigned panel prefab and
// binds live game data to it.
//
// Panels are authored in the GameUI staging scene under a Screen-Space
// Overlay canvas with a 3840x2160 ScaleWithScreenSize scaler. The panel
// PREFABS do not carry that canvas (a stray staging canvas may sit on an
// inner node instead, e.g. the Synty background subtree) — so this manager
// builds ONE host canvas that mirrors the staging setup, parents every
// panel under it with authored rects intact, and strips any canvas found
// inside a panel. Anything left outside a canvas would not render at all.
//
// The resource / stats / selection-header panels are authored inside the
// scene's "BottonLeft" dock (a bottom-left container; the panels carry a
// 2x root scale), so their prefab root rects are relative to that box —
// the manager recreates the dock (BottomLeftDock* mirror constants) and
// spawns them under it. When moving a panel in the staging scene, APPLY
// the root transform override to the prefab or the runtime will keep
// using the stale authored rect.
//
// Wired panels:
// - RESOURCE PANEL: rows Supplies / Iron / Veilstone (bank), Religion Points and
//   Housing (FactionPopulation "Current/Max"), each row with an "amount"
//   TMP_Text child, refreshed 4x per second.
// - SELECTION HEADER: "SPR_Screenshot" Image gets the per-entity symbol
//   sprite (catalog entitySymbols), the single TMP label shows the entity
//   name, "Archer x 45" for a same-type group, or "45 units" for a mixed
//   group. Hidden while nothing is selected.
// - UNIT STATS PANEL: HP + attack-cooldown sliders/labels for the focused
//   selected unit; owns its refresh loop (UnitStatsPanelBinder, 10 Hz).
// - UNIT ROSTER: one clickable entry per distinct unit type in a mixed
//   selection; clicking pins the stats panel to that type
//   (UnitRosterPanelBinder + UnitRosterFocus).
// - MINIMAP: authored frame; the "Map" Image receives a translucent
//   elevation image generated from the loaded map's baked terrain, plus
//   the live layers ported from the retired MinimapRenderer — FoW dimming,
//   faction/resource/ritual blips, camera view rectangle, click-to-snap
//   and right-click move orders (MinimapPanelBinder).
// - ACTIONS PANEL: the AUTHORED 3x5 grid (GameUICatalog.actionsPanel,
//   ActionsPanelPrefabBinder) is the one actions panel for every selection:
//   the worker palette, unit formations and stances, and every building —
//   walls, gates, the Vault and the hut age-up choice included (2026-11-10).
//   The code-built ActionsPanelBinder / WorkerPanelBinder fallbacks are gone;
//   an unassigned catalog entry is a loud data error.
// - SELECTION HEADER UPGRADE BUTTON: bound only when the SelectionHeader
//   prefab AUTHORS a node named "…upgrade…". The building level-up itself is
//   a normal action in whichever actions panel is up (BuildingUpgradeAction);
//   the code-built pill that used to float off the header's right edge is
//   gone.
// - PAUSE MENU: code-built PauseMenuPanel (Esc) — resume / restart / main
//   menu / quit, and the owner of the Escape cascade for the whole HUD.
// - TOOLTIPS: every button in this stack hovers through the shared UITooltip.

using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Common;
using TheWaningBorder.Core.Localization;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class GameUIManager : MonoBehaviour
    {
        private const float RefreshInterval = 0.25f;

        // Mirror of the staging scene's canvas (GameUI.unity): overlay,
        // ScaleWithScreenSize, 3840x2160. The MATCH MODE deliberately does not
        // mirror the staging scene — see HudCanvas for why match-width cannot
        // survive an ultrawide monitor.
        private static readonly Vector2 StagingReferenceResolution =
            HudCanvas.StagingReference;

        // Mirrors of the staging scene's layout containers (GameUI.unity).
        // Panel prefab root rects are authored RELATIVE to these boxes, so
        // the runtime must recreate them exactly. If a container moves or
        // resizes in the scene, update these to match (and run
        // tools/sync_gameui_prefabs.py to push panel overrides into the
        // prefabs).
        // "BottonLeft" dock: resource panel / unit stats / selection header /
        // unit roster (the roster's authored rect places it flush right of
        // the stats panel).
        private static readonly Vector2 BottomLeftDockCenter = new Vector2(750.5383f, 328.28113f);
        private static readonly Vector2 BottomLeftDockSize = new Vector2(1501.1f, 656.561f);

        /// <summary>
        /// SCREEN PIXELS the in-game HUD reserves along the BOTTOM edge of the
        /// screen — the tallest thing docked there is the bottom-left dock, and
        /// it clears the actions panel (440 canvas px) and the minimap too.
        ///
        /// Anything that draws its own overlay must stay above this, the same
        /// way anything pinning top-centre must clear
        /// <see cref="HUD.GameClockHUD.ReservedScreenHeight"/>.
        ///
        /// The conversion is exact rather than approximate: the host canvas is
        /// ScaleWithScreenSize in Expand mode, and HudCanvas.ScaleFactor is the
        /// same rule Unity applies for it. It used to divide by the reference
        /// WIDTH alone, which on a 32:9 screen overstated the reserved band by
        /// the full aspect difference — 875 px of a 1440 px screen.
        /// </summary>
        public static float ReservedBottomScreenHeight =>
            BottomLeftDockSize.y *
            HudCanvas.ScaleFactor(StagingReferenceResolution);

        private RectTransform _hostCanvasRect;
        private RectTransform _bottomLeftDock;
        private GameObject _resourcePanel;
        private ResourcePanelExpander _resourceExpander;
        private TMP_Text _supplies, _iron, _veilstone, _housing;

        // ── Religion Points as a resource (Religion.md §1) ──
        private TMP_Text _religion;
        private Image _religionRing;
        private string _religionTip;

        private GameObject _selectionHeader;
        private TMP_Text _selectionLabel;
        private Image _selectionPortrait;

        // "Upgrade to Lv N" button on the selection header (single owned
        // upgradeable building selected). Routes UpgradeBuildingCommandHelper.
        private GameObject _upgradeButton;
        private GameObject _deleteButton;
        private string _deleteTooltip;
        private Image _upgradeButtonBg;
        private TMP_Text _upgradeButtonLabel;
        private Entity _upgradeTarget;
        private string _upgradeTooltip;

        private GameObject _unitDetailsPanel;

        /// <summary>One stat cell of the details grid: [icon] TITLE + either
        /// a value text, a 5-diamond strength scale, or the health bar.</summary>
        private sealed class StatCell
        {
            public GameObject Root;
            public TMP_Text Value;
            public Image Icon;
            public Image[] Diamonds;
        }

        private StatCell _health, _attack, _range, _speed, _atkSpeed,
                         _armor, _armorType, _bonus, _sight;
        private RectTransform _healthBar, _healthFill;
        private Image _healthFillImage;

        private static readonly Color HealthGreen = new Color(0.36f, 0.72f, 0.33f);
        private static readonly Color HealthAmber = new Color(0.86f, 0.68f, 0.25f);
        private static readonly Color HealthRed   = new Color(0.78f, 0.22f, 0.18f);
        private static readonly Color DiamondOn   = new Color(0.909f, 0.835f, 0.627f, 1f);
        private static readonly Color DiamondOff  = new Color(0.909f, 0.835f, 0.627f, 0.16f);

        // 1-5 diamond thresholds, calibrated to the authored TechTree unit
        // ranges (damage 2-40, ranged range 10-40, speed 1.8-7.2).
        private static readonly float[] DamageBins = { 6f, 12f, 18f, 27f };
        private static readonly float[] RangeBins  = { 12f, 16f, 22f, 30f };
        private static readonly float[] SpeedBins  = { 3.5f, 4.8f, 5.6f, 6.4f };
        private readonly Dictionary<string, Sprite> _symbols =
            new Dictionary<string, Sprite>(System.StringComparer.OrdinalIgnoreCase);

        private float _timer;
        private SelectionChangeDetector _selectionDetector;

        // Cached queries — CreateEntityQuery per frame leaks into the world's
        // query registry.
        private static readonly ComponentType[] BankQueryTypes =
        {
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<TheWaningBorder.Economy.FactionResources>(),
        };
        private TheWaningBorder.Core.CachedEntityQuery _bankQuery;

        private void Start()
        {
            var catalog = Resources.Load<GameUICatalog>("GameUICatalog");
            if (catalog == null)
            {
                TWBLog.Log("[GameUI] Resources/GameUICatalog.asset missing — no game UI will show.");
                return;
            }
            // Code-built panels borrow the authored frames from here on.
            GameUIKit.Bind(catalog);

            // uGUI interactivity needs an EventSystem; game scenes are built
            // procedurally and have none of their own.
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }

            CreateHostCanvas();

            // Code-built HUD extras (no authored prefabs yet): the formations
            // strip and the spells bar. Both build their own subtrees under
            // the host canvas and self-hide when the selection is irrelevant.
            // The floating bottom-centre formations strip is gone
            // (2026-08-31): the four formation buttons live in the authored
            // actions panel's unit mode now — see
            // ActionsPanelPrefabBinder.RenderUnitFormations.
            _hostCanvasRect.gameObject.AddComponent<SpellsPanelBinder>();

            // Idle-builder button (2026-10-09): cycles the local player's
            // inactive builders, panning to each — hidden while spectating.
            SpawnCodeBuilt<IdleBuilderButton>("GameUI_IdleBuilders");
            // Every player's Score, top-right (docs/Design/Score.md).
            SpawnCodeBuilt<ScoreBoardHUD>("GameUI_ScoreBoard");

            // Replay playback bar — only while a replay is being watched
            // (docs/Design/Replays_And_Saves.md). Before the pause menu so the
            // menu's scrim covers it.
            if (TheWaningBorder.Core.Replay.ReplaySession.Watching)
                SpawnCodeBuilt<ReplayControlsPanel>("GameUI_ReplayControls");

            // Pause menu (Esc). Spawned on its own full-canvas host and last
            // in sibling order so its scrim covers every other panel; it also
            // owns the Escape cascade for the whole HUD.
            SpawnCodeBuilt<PauseMenuPanel>("GameUI_PauseMenu");

            // End-of-match screen — spawned after the pause menu so its scrim
            // covers it. Hidden until VictoryConditionSystem calls TryShow.
            SpawnCodeBuilt<VictoryPanel>("GameUI_VictoryScreen");

            // Post-game Muster Rolls (charts + map replay) — after the victory
            // screen so it covers it; hidden until MusterRollsPanel.Open().
            SpawnCodeBuilt<MusterRollsPanel>("GameUI_MusterRolls");

            // Tutorial coach — only for a match launched from the TUTORIAL
            // menu entry. It needs a canvas parent, so it is spawned here
            // rather than alongside the other managers in GameBootstrap.
            if (GameSettings.TutorialMissionActive)
                SpawnCodeBuilt<TutorialMissionPanel>("GameUI_TutorialMission");
            else if (GameSettings.TutorialActive)
                SpawnCodeBuilt<TutorialDirector>("GameUI_TutorialCoach");

            if (catalog.entitySymbols != null)
            {
                foreach (var entry in catalog.entitySymbols)
                {
                    if (entry != null && !string.IsNullOrEmpty(entry.key) && entry.sprite != null)
                        _symbols[entry.key] = entry.sprite;
                }
            }

            if (catalog.resourcePanel != null)
            {
                _resourcePanel = SpawnPanel(catalog.resourcePanel, "GameUI_ResourcePanel",
                    _bottomLeftDock);

                _supplies  = FindAmountLabel(_resourcePanel.transform, "Supplies");
                _iron      = FindAmountLabel(_resourcePanel.transform, "Iron");
                _veilstone = FindAmountLabel(_resourcePanel.transform, "Veilstone");
                _housing   = FindAmountLabel(_resourcePanel.transform, "Housing");
                BuildReligionRow(_resourcePanel.transform, catalog.hud);
                RegisterResourceIcons(_resourcePanel.transform);
                BindIncomeTooltips(_resourcePanel.transform);
                // Idle builders sit beside housing, inside the panel (2026-10-16).
                if (GameUIKit.FindDeep(_resourcePanel.transform, "Housing") is RectTransform housingRow)
                    IdleBuilderButton.Instance?.DockInto(housingRow);
                if (_supplies == null)
                    TWBLog.Log("[GameUI] ResourcePanel: no Supplies/amount label found — " +
                        "row names changed?");
            }
            else
            {
                TWBLog.Log("[GameUI] GameUICatalog.resourcePanel is unassigned.");
            }

            if (catalog.unitDetailsPanel != null)
            {
                _unitDetailsPanel = SpawnPanel(catalog.unitDetailsPanel, "GameUI_UnitDetailsPanel");
                _health    = BindCell(_unitDetailsPanel.transform, "Health");
                _attack    = BindCell(_unitDetailsPanel.transform, "Attack");
                _range     = BindCell(_unitDetailsPanel.transform, "Range");
                _speed     = BindCell(_unitDetailsPanel.transform, "Speed");
                _atkSpeed  = BindCell(_unitDetailsPanel.transform, "AttackSpeed");
                _armor     = BindCell(_unitDetailsPanel.transform, "Armor");
                _armorType = BindCell(_unitDetailsPanel.transform, "ArmorType");
                _bonus     = BindCell(_unitDetailsPanel.transform, "Bonus");
                _sight     = BindCell(_unitDetailsPanel.transform, "Sight");

                if (_health != null)
                {
                    foreach (var t in _health.Root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "bar") _healthBar = (RectTransform)t;
                        else if (t.name == "fill")
                        {
                            _healthFill = (RectTransform)t;
                            _healthFillImage = t.GetComponent<Image>();
                        }
                    }
                }
                _unitDetailsPanel.SetActive(false);
            }

            if (catalog.unitStatsPanel != null)
            {
                // Binds itself to the selection and refreshes at 10 Hz —
                // faster than this manager's 4 Hz loop, as the live attack
                // cooldown needs it.
                var statsPanel = SpawnPanel(catalog.unitStatsPanel, "GameUI_UnitStatsPanel",
                    _bottomLeftDock);
                statsPanel.AddComponent<UnitStatsPanelBinder>();
            }

            if (catalog.unitRosterPanel != null)
            {
                // Authored slot grid showing every selected unit; clicking a
                // slot drives UnitRosterFocus, which the stats panel reads.
                // Owns its own refresh loop.
                var rosterPanel = SpawnPanel(catalog.unitRosterPanel, "GameUI_UnitRosterPanel",
                    _bottomLeftDock);
                rosterPanel.AddComponent<UnitRosterPanelBinder>().Init(_symbols);
            }

            if (catalog.minimapPanel != null)
            {
                // Top-level authored rect (not in the bottom-left dock). The
                // binder fills the "Map" Image with a per-map elevation image
                // once the scene's baked terrain is ready.
                var minimap = SpawnPanel(catalog.minimapPanel, "GameUI_Minimap");
                minimap.AddComponent<MinimapPanelBinder>();
                // Territory takeovers as Synty bars floating over each
                // territory's centre (Territory_Claims.md §2).
                if (catalog.hud != null && catalog.hud.claimBarFrame != null)
                    gameObject.AddComponent<TheWaningBorder.UI.World.TerritoryClaimBars>().Init(
                        catalog.hud.claimBarFrame, catalog.hud.claimBarFill);
                else
                    TWBLog.Log("[GameUI] GameUICatalog.hud claim-bar sprites unassigned — no takeover bars.");
            }

            // The end of the hunt: with Field Intelligence researched, the
            // hostile soldiers and lifelines in every territory your army
            // stands in are marked (Territory_Claims.md § 7.4).
            gameObject.AddComponent<TheWaningBorder.UI.World.EndgameMarkers>();

            // (The per-territory economy panel and the Objectives panel were
            // removed 2026-11-17, developer: "Remove the objectives and the
            // resource overview panels".)
            // What is left in every visible resource node (Territory_Claims.md § 11.3).
            gameObject.AddComponent<TheWaningBorder.UI.World.NodeReserveBars>();
            // How many men are inside each garrisoned tower (n/max) — a
            // garrisoned unit has no body on the map (Age_1_Alanthor.md § Watch Tower).
            gameObject.AddComponent<TheWaningBorder.UI.World.GarrisonBadges>();
            // Glow of the Feraldis great units (Age_1_Feraldis.md, 2026-12-20).
            if (GameEdition.Allows(Cultures.Feraldis)) gameObject.AddComponent<GreatUnitPanel>();

            if (catalog.actionsPanel != null)
            {
                // The authored 3x5 actions grid (ActionsPanelPrefabBinder):
                // the ONE actions panel — worker palette, unit formations and
                // every building's actions, research and level-up, the special
                // buildings (walls, gates, Vault, hut age-up) included.
                // Parented into the bottom-left dock like the staging scene
                // so it aligns flush with the resource/stats/roster row.
                var actionsPanel = SpawnPanel(catalog.actionsPanel, "GameUI_ActionsPanel",
                    _bottomLeftDock);
                // The button that pops over a resource node is the hexagonal
                // age-up button of the special-building menu.
                var hexButton = catalog.specialBuildingMenu != null
                    ? catalog.specialBuildingMenu.GetComponentInChildren<Button>(true) : null;
                actionsPanel.AddComponent<ActionsPanelPrefabBinder>().Init(_symbols,
                    hexButton != null ? hexButton.gameObject : null);
                // Map pings: three buttons beside the minimap, the same
                // hexagon over the pinged spot (UI/World/MapPings).
                gameObject.AddComponent<TheWaningBorder.UI.World.MapPings>().Init(
                    hexButton != null ? hexButton.gameObject : null, transform);
            }
            else
                Debug.LogError("[GameUI] GameUICatalog.actionsPanel is unassigned - no actions panel. " +
                    "Assign Assets/GameData/Scenes/Menus/GameUI/ActionsPanel/ActionsPanel.prefab.");
            // Top-center choice flow: the controller is always code-spawned;
            // it drives the authored menus (special cluster, culture menu,
            // culture button pill). Menus spawn top-level under the host
            // canvas (SpawnPanel strips their staging canvases).
            if (catalog.notificationStack != null)
                SpawnPanel(catalog.notificationStack, "GameUI_Notifications");
            else
                // No authored stack: the notifier builds its own (it used to
                // log "no toasts" here and drop every notice the game posted).
                SpawnCodeBuilt<PlayerNotificationSystem>("GameUI_Notifications");

            if (catalog.planningModeHud != null)
                SpawnPanel(catalog.planningModeHud, "GameUI_PlanningMode");
            else
                TWBLog.Log("[GameUI] GameUICatalog.planningModeHud is unassigned.");

            // The drag-select frame: an authored 9-sliced frame on the host
            // canvas. SelectionSystem publishes the rect; this only draws it.
            if (catalog.selectionBox != null)
                SpawnPanel(catalog.selectionBox, "GameUI_SelectionBox");
            else
                TWBLog.Log("[GameUI] GameUICatalog.selectionBox is unassigned - no drag frame.");

            // NO OVERHEAD UI (2026-11-17, developer: "Remove the overhead UI"):
            // the top-centre landmark buttons and age-up pill (TopChoiceBar)
            // are gone — the landmarks are placed from the Worker's Age 0
            // build palette. catalog.specialBuildingMenu stays: its hexagonal
            // button is the art of the node / rubble button above.

            if (catalog.religionPanel != null)
            {
                var religion = SpawnPanel(catalog.religionPanel, "GameUI_ReligionPanel");
                religion.AddComponent<ReligionPanelBinder>();
            }

            if (catalog.selectionHeader != null)
            {
                _selectionHeader = SpawnPanel(catalog.selectionHeader, "GameUI_SelectionHeader",
                    _bottomLeftDock);

                _selectionLabel = _selectionHeader.GetComponentInChildren<TMP_Text>(true);
                // Hovering a selected monument's name reads its owner and its buff.
                if (_selectionLabel != null) _selectionLabel.raycastTarget = true;
                UITooltip.Bind(_selectionLabel != null ? _selectionLabel.gameObject : _selectionHeader, MonumentHeaderTooltip);
                foreach (var img in _selectionHeader.GetComponentsInChildren<Image>(true))
                {
                    if (string.Equals(img.name, "SPR_Screenshot",
                            System.StringComparison.OrdinalIgnoreCase))
                    {
                        _selectionPortrait = img;
                        img.preserveAspect = true;
                        break;
                    }
                }
                if (_selectionLabel == null)
                    TWBLog.Log("[GameUI] SelectionHeader: no TMP label found.");

                BuildUpgradeButton();
                BuildDeleteButton(catalog.hud != null ? catalog.hud.deleteIcon : null);
                _selectionHeader.SetActive(false);
            }

            // The resource panel's per-minute toggle (2026-10-16): the rate
            // stacks under each amount inside the panel's own width, so no
            // other dock panel moves (2026-11-18). Religion is included; its
            // rate shows only while religion is flowing.
            if (_resourcePanel != null)
            {
                _resourceExpander = _resourcePanel.AddComponent<ResourcePanelExpander>();
                _resourceExpander.Init(_supplies, _iron, _veilstone, _religion);
            }

            RefreshNow();
        }

        private void CreateHostCanvas()
        {
            var go = new GameObject("GameUI_Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            HudCanvas.Configure(
                go.GetComponent<CanvasScaler>(), StagingReferenceResolution);

            _hostCanvasRect = (RectTransform)go.transform;

            _bottomLeftDock = MakeDock("GameUI_BottomLeftDock",
                Vector2.zero, BottomLeftDockCenter, BottomLeftDockSize);
        }

        /// <summary>Full-canvas host for a code-built panel component; the
        /// component assembles its own visuals in Awake.</summary>
        private T SpawnCodeBuilt<T>(string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(_hostCanvasRect, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return go.AddComponent<T>();
        }

        private RectTransform MakeDock(string name, Vector2 anchor, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(_hostCanvasRect, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = center;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>
        /// Instantiate a panel prefab under the host canvas with its authored
        /// RectTransform intact, then remove any canvas the prefab carries —
        /// those are staging-scene artifacts (e.g. the Synty background node
        /// carries a stale World Space canvas which, left alive, renders the
        /// background alone and leaves sibling content outside any canvas,
        /// i.e. invisible).
        /// </summary>
        private GameObject SpawnPanel(GameObject prefab, string name,
            RectTransform parent = null)
        {
            var panel = Instantiate(prefab, parent != null ? parent : _hostCanvasRect, false);
            panel.name = name;

            // Authored prefab labels render through the localization table;
            // binder-driven labels are translated at their own call sites and
            // the component goes dormant on them (see LocAuthoredLabel).
            TheWaningBorder.Core.Localization.LocAuthored.Localize(panel);

            foreach (var stray in panel.GetComponentsInChildren<Canvas>(true))
            {
                // A negative override sort order marks a node authored to
                // render BEHIND its siblings (e.g. the UnitStatsPanel
                // background). Sorting dies with the canvas, so keep the
                // intent via sibling order instead.
                bool renderBehind = stray.overrideSorting && stray.sortingOrder < 0;

                // Dependents first — Canvas cannot be destroyed while a
                // scaler/raycaster still requires it.
                var scaler = stray.GetComponent<CanvasScaler>();
                if (scaler != null) DestroyImmediate(scaler);
                var raycaster = stray.GetComponent<GraphicRaycaster>();
                if (raycaster != null) DestroyImmediate(raycaster);
                var strayTransform = stray.transform;
                DestroyImmediate(stray);
                if (renderBehind) strayTransform.SetAsFirstSibling();
            }

            // Panels that sit DIRECTLY on the host canvas were placed by eye
            // against the staging scene's 3840x2160 frame, so a panel nudged
            // out to a corner may still be anchored to the canvas centre —
            // fine at 16:9, stranded (or off-screen) on an ultrawide. Restate
            // that placement as an offset from the edge it was authored
            // nearest. Panels in the bottom-left dock are exempt: the dock
            // itself is corner-anchored and they are authored relative to it.
            if (parent == null)
                HudCanvas.AnchorToScreenEdges(
                    (RectTransform)panel.transform, StagingReferenceResolution);

            return panel;
        }

        /// <summary>Stat cell = node named after the stat, containing an
        /// "icon" Image, plus an "amount" TMP and/or a "diamonds" node with
        /// five ordered diamond Images. Cells toggle off for entities that
        /// lack the stat.</summary>
        private static StatCell BindCell(Transform panelRoot, string cellName)
        {
            foreach (var t in panelRoot.GetComponentsInChildren<Transform>(true))
            {
                if (!string.Equals(t.name, cellName, System.StringComparison.OrdinalIgnoreCase))
                    continue;

                var cell = new StatCell { Root = t.gameObject };
                cell.Value = FindAmountLabel(panelRoot, cellName);
                foreach (var child in t.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == "icon")
                        cell.Icon = child.GetComponent<Image>();
                    else if (child.name == "diamonds")
                        cell.Diamonds = child.GetComponentsInChildren<Image>(true);
                }
                return cell;
            }
            return null;
        }

        /// <summary>Map a raw stat to a 1-5 strength level via thresholds.</summary>
        private static int StatLevel(float value, float[] bins)
        {
            int level = 1;
            for (int i = 0; i < bins.Length; i++)
                if (value > bins[i]) level++;
            return level;
        }

        private static void ShowDiamonds(StatCell cell, int level)
        {
            if (cell?.Diamonds == null) return;
            for (int i = 0; i < cell.Diamonds.Length; i++)
                cell.Diamonds[i].color = i < level ? DiamondOn : DiamondOff;
        }

        private static void SetCellActive(StatCell cell, bool active)
        {
            if (cell?.Root != null && cell.Root.activeSelf != active)
                cell.Root.SetActive(active);
        }

        /// <summary>
        /// Hand each resource row's icon to ResourceIcons, so tooltip prices
        /// can show the SAME picture inline instead of a letter.
        /// </summary>
        private static void RegisterResourceIcons(Transform panelRoot)
        {
            foreach (var row in panelRoot.GetComponentsInChildren<Transform>(true))
            {
                string res = row.name;
                if (res != TheWaningBorder.UI.Common.ResourceIcons.Supplies
                    && res != TheWaningBorder.UI.Common.ResourceIcons.Iron
                    && res != TheWaningBorder.UI.Common.ResourceIcons.Veilstone) continue;
                foreach (var img in row.GetComponentsInChildren<Image>(true))
                {
                    if (img.transform == row || img.sprite == null) continue;
                    TheWaningBorder.UI.Common.ResourceIcons.Register(res, img.sprite);
                    break;
                }
            }
        }

        /// <summary>
        /// RELIGION POINTS ARE A RESOURCE (docs/Design/Religion.md §1): the
        /// resource panel's fourth row. The prefab's old fourth resource row
        /// (authored for veilsteel, which was folded into veilstone on
        /// 2026-11-09) IS the Religion row now, so it wears the panel's own
        /// layout and type, with the Synty star as its icon and a round Synty
        /// ring around it that fills as curse kills bank points toward the next
        /// Religion Point.
        /// </summary>
        private void BuildReligionRow(Transform panelRoot, GameUICatalog.HudSet hud)
        {
            Transform source = null;
            foreach (var t in panelRoot.GetComponentsInChildren<Transform>(true))
                if (t.name == "Veilsteel") { source = t; break; }
            if (source == null || hud == null)
            {
                TWBLog.Log("[GameUI] ResourcePanel: no fourth resource row or HUD sprites — no Religion row.");
                return;
            }

            // The prefab row is reused, not cloned: there is no fourth resource to show.
            var row = source.gameObject;
            row.name = "Religion";
            row.transform.SetAsLastSibling();

            Image icon = null;
            foreach (var img in row.GetComponentsInChildren<Image>(true))
                if (img.transform != row.transform) { icon = img; break; }
            if (icon != null)
            {
                if (hud.religionIcon != null) icon.sprite = hud.religionIcon;
                icon.preserveAspect = true;

                if (hud.religionRing != null)
                {
                    // Track (the whole ring, dark) then the fill on top of it.
                    MakeRing(icon.rectTransform, "RingTrack", hud.religionRing,
                        new Color(0.12f, 0.1f, 0.16f, 0.75f), filled: false);
                    _religionRing = MakeRing(icon.rectTransform, "RingFill", hud.religionRing,
                        Color.white, filled: true);
                }
            }

            foreach (var label in row.GetComponentsInChildren<TMP_Text>(true))
                if (string.Equals(label.transform.name, "amount", System.StringComparison.OrdinalIgnoreCase))
                { _religion = label; break; }

            UITooltip.Bind(row, () => _religionTip);
            AddRowHoverArea(row.transform);
        }

        /// <summary>
        /// A transparent raycast target filling a resource row, behind its
        /// icon and labels, so hovering ANYWHERE on the row — icon, amount,
        /// rate or the gap between them — finds the row's tooltip (UITooltip
        /// walks up from whatever the pointer hits). Without it only the
        /// graphics themselves answered and the gaps showed nothing.
        /// </summary>
        private static void AddRowHoverArea(Transform row)
        {
            if (row == null || row.Find("HoverArea") != null) return;
            var hit = GameUIKit.Image(row, "HoverArea", new Color(0f, 0f, 0f, 0f), raycast: true);
            GameUIKit.Stretch(hit.rectTransform);
            hit.transform.SetAsFirstSibling();
        }

        private static Image MakeRing(RectTransform icon, string name, Sprite sprite, Color color, bool filled)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(icon, false);
            // A little larger than the icon, so the ring frames it.
            rt.anchorMin = new Vector2(-0.22f, -0.22f);
            rt.anchorMax = new Vector2(1.22f, 1.22f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (filled)
            {
                img.type = Image.Type.Filled;
                img.fillMethod = Image.FillMethod.Radial360;
                img.fillOrigin = (int)Image.Origin360.Top;
                img.fillClockwise = true;
                img.fillAmount = 0f;
            }
            return img;
        }

        /// <summary>Row node by name anywhere under the panel, then its
        /// "amount" TMP child (falls back to any TMP under the row).</summary>
        private static TMP_Text FindAmountLabel(Transform panelRoot, string rowName)
        {
            foreach (var t in panelRoot.GetComponentsInChildren<Transform>(true))
            {
                if (!string.Equals(t.name, rowName, System.StringComparison.OrdinalIgnoreCase))
                    continue;
                foreach (var label in t.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (string.Equals(label.transform.name, "amount",
                            System.StringComparison.OrdinalIgnoreCase))
                        return label;
                }
                return t.GetComponentInChildren<TMP_Text>(true);
            }
            return null;
        }

        private void Update()
        {
            // DELETE: the same order as the header's delete button.
            if (UnityEngine.Input.GetKeyDown(KeyCode.Delete) && !TypingInUi()) DeleteSelection();

            // 4 Hz for live data (bank amounts, HP) — but the selection
            // header/details must react the FRAME the selection changes, in
            // lockstep with the stats and roster panels' own detectors.
            _timer += Time.unscaledDeltaTime;
            bool selectionChanged = _selectionDetector.Poll();
            if (_timer < RefreshInterval && !selectionChanged) return;
            _timer = 0f;
            RefreshNow();
        }

        private void RefreshNow()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;

            RefreshResources(em);
            RefreshSelection(em);
        }

        private void RefreshResources(EntityManager em)
        {
            if (_supplies == null && _iron == null && _housing == null) return;

            // Observer perspective: the bar shows the VIEWED player's bank;
            // with nothing selected there is no perspective to show, so the
            // readouts blank rather than lying with some fixed faction's
            // numbers.
            var view = GameSettings.ViewFaction;
            if (view == null)
            {
                if (_supplies != null)  _supplies.text  = "-";
                if (_iron != null)      _iron.text      = "-";
                if (_veilstone != null) _veilstone.text = "-";
                if (_housing != null)   _housing.text   = "-";
                if (_religion != null)  _religion.text  = "-";
                if (_religionRing != null) _religionRing.fillAmount = 0f;
                _resourceExpander?.SetRate(_religion, 0f, fractional: true, onlyWhenPositive: true);
                _incomeKnown = false;
                return;
            }
            var faction = view.Value;
            var query = _bankQuery.Get(em, BankQueryTypes);

            using var entities = query.ToEntityArray(Allocator.Temp);
            using var tags = query.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var banks = query.ToComponentDataArray<TheWaningBorder.Economy.FactionResources>(Allocator.Temp);

            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i].Value != faction) continue;

                // THE WHOLE PICTURE: each amount carries the faction's net
                // income per minute; hovering the row splits it by source.
                _income = TheWaningBorder.World.TerritoryIncomeSystem.FactionIncomeForDisplay(em, faction);
                var net = FullNetRate(em, faction);
                SetAmount(_supplies,  banks[i].Supplies,  net.Supplies);
                SetAmount(_iron,      banks[i].Iron,      net.Iron);
                SetAmount(_veilstone, banks[i].Veilstone, net.Veilstone);

                // RED WHEN DRAINING (docs/Design/Veilstone_Economy.md §5): a
                // resource consumed faster than it is produced turns red.
                Tint(_supplies,  net.Supplies);
                Tint(_iron,      net.Iron);
                Tint(_veilstone, net.Veilstone);
                RefreshReligion(em, faction);

                if (_housing != null
                    && em.HasComponent<TheWaningBorder.Economy.FactionPopulation>(entities[i]))
                {
                    var pop = em.GetComponentData<TheWaningBorder.Economy.FactionPopulation>(entities[i]);
                    _housing.text = pop.Current + "/" + pop.Max;
                }
                return;
            }
        }

        // ── Income per minute on the resource bar ──
        private TheWaningBorder.World.TerritoryIncomeSystem.FactionIncome _income;
        private bool _incomeKnown;
        private readonly System.Text.StringBuilder _incomeSb = new System.Text.StringBuilder(256);

        // ── The rate on the bar: STEADY income, computed (2026-10-11) ──
        // 0.0.40 put the MEASURED rate on the bar (every credit of the last
        // minute). Steady sources pay in chunks (the Shelter's 200/min arrives
        // as whole payments), so a sliding window caught five or six of them
        // depending on when it was sampled and the number bounced; the
        // tooltip's "other" line (measured minus computed) went negative.
        // The bar now shows the exact computed rate again. Only income that
        // genuinely arrives in LUMPS is measured, and only for the tooltip:
        // Vault withdrawals, loot and curse-kill rewards over the last minute
        // of game time. Those sources only ever add, so it never reads
        // negative. Presentation only — the ledger is observation-only.
        private const float IncomeWindowSeconds = 60f;
        private const float IncomeMinWindowSeconds = 10f;
        /// <summary>Lifetime totals per lumpy source x resource
        /// ([source * 4 + resource]) at one moment.</summary>
        private struct IncomeSample { public double T; public float[] Totals; }
        private readonly System.Collections.Generic.List<IncomeSample> _incomeSamples =
            new System.Collections.Generic.List<IncomeSample>();
        private int _incomeSampleFaction = -1;
        /// <summary>Received over the window, [source * 4 + resource].</summary>
        private readonly float[] _lumpy = new float[3 * 4];
        private bool _lumpyKnown;

        /// <summary>Income that arrives in lumps, and the name the tooltip
        /// gives it. Each is named only when it actually paid in the window:
        /// loot and curse-kill payouts are Feraldis income, so an Age 0 or
        /// Alanthor faction only ever sees the Vault.</summary>
        private static readonly TheWaningBorder.Economy.IncomeSource[] LumpySources =
        {
            TheWaningBorder.Economy.IncomeSource.Vault,
            TheWaningBorder.Economy.IncomeSource.Loot,
            TheWaningBorder.Economy.IncomeSource.CurseKill,
        };
        private static readonly string[] LumpyNames = { "Vault withdrawals", "Loot", "Curse kills" };

        private static float[] LumpyTotals(int f)
        {
            var t = new float[LumpySources.Length * 4];
            for (int s = 0; s < LumpySources.Length; s++)
                for (int r = 0; r < TheWaningBorder.Economy.EconomyLedger.Resources; r++)
                    t[s * 4 + r] = TheWaningBorder.Economy.EconomyLedger.LifetimeIncomeOf(f, LumpySources[s], r);
            return t;
        }

        /// <summary>The bar's rate (steady, computed), after sampling the
        /// lumpy income for the tooltip.</summary>
        private TheWaningBorder.World.TerritoryYield FullNetRate(EntityManager em, Faction faction)
        {
            SampleLumpy(em, faction);
            return _income.Net;
        }

        private void SampleLumpy(EntityManager em, Faction faction)
        {
            int f = (int)faction;
            _lumpyKnown = false;
            if (f < 0 || f >= TheWaningBorder.Economy.EconomyLedger.Factions) return;

            double now = em.World.Time.ElapsedTime;
            var cur = new IncomeSample { T = now, Totals = LumpyTotals(f) };
            // A new viewed faction or a new match (time or a lifetime total
            // went backwards): start the window over.
            int n = _incomeSamples.Count;
            bool reset = _incomeSampleFaction != f || (n > 0 && now < _incomeSamples[n - 1].T);
            if (!reset && n > 0)
                for (int i = 0; i < cur.Totals.Length; i++)
                    if (cur.Totals[i] < _incomeSamples[n - 1].Totals[i]) { reset = true; break; }
            if (reset)
            {
                _incomeSamples.Clear();
                _incomeSampleFaction = f;
            }
            if (_incomeSamples.Count == 0 || now > _incomeSamples[_incomeSamples.Count - 1].T)
                _incomeSamples.Add(cur);
            while (_incomeSamples.Count > 2 && now - _incomeSamples[1].T >= IncomeWindowSeconds)
                _incomeSamples.RemoveAt(0);

            var first = _incomeSamples[0];
            if (now - first.T < IncomeMinWindowSeconds) return;
            // What arrived in the window, NOT scaled to a per-minute rate: a
            // single Vault withdrawal is an amount, not a pace.
            for (int i = 0; i < _lumpy.Length; i++)
                _lumpy[i] = UnityEngine.Mathf.Max(0f, cur.Totals[i] - first.Totals[i]);
            _lumpyKnown = true;
        }

        /// <summary>"1250 +100/min" — the bank, then the net rate small.</summary>
        private void SetAmount(TMP_Text label, int amount, float netPerMinute)
        {
            _incomeKnown = true;
            if (label == null) return;
            int rate = Mathf.RoundToInt(netPerMinute);
            string colour = rate > 0 ? "#9FE08A" : rate < 0 ? "#FF6A5E" : "#B8B8B8";
            label.textWrappingMode = TextWrappingModes.NoWrap;
            // The rate has its own line under the amount, shown only while the
            // panel is expanded (ResourcePanelExpander); without the expander
            // (no dock) it stays inline as before.
            if (_resourceExpander != null)
            {
                label.text = amount.ToString();
                _resourceExpander.SetRate(label, rate);
                return;
            }
            label.text = amount + " <size=50%><color=" + colour + ">"
                + (rate > 0 ? "+" : "") + rate + Loc.T("/min") + "</color></size>";
        }

        /// <summary>A hover tooltip on each resource row: net, produced (by
        /// source) and sold.</summary>
        private void BindIncomeTooltips(Transform panelRoot)
        {
            foreach (var row in panelRoot.GetComponentsInChildren<Transform>(true))
            {
                int r = row.name == TheWaningBorder.UI.Common.ResourceIcons.Supplies ? 0
                      : row.name == TheWaningBorder.UI.Common.ResourceIcons.Iron ? 1
                      : row.name == TheWaningBorder.UI.Common.ResourceIcons.Veilstone ? 2 : -1;
                if (r < 0) continue;
                string res = row.name;
                UITooltip.Bind(row.gameObject, () => IncomeTooltip(res, r));
                AddRowHoverArea(row);
            }
        }

        private static float Pick(TheWaningBorder.World.TerritoryYield y, int r)
            => r == 0 ? y.Supplies : r == 1 ? y.Iron : y.Veilstone;

        private string IncomeTooltip(string resource, int r)
        {
            if (!_incomeKnown || GameSettings.ViewFaction == null) return null;
            float net = Pick(_income.Net, r);

            // EVERY source on its own line (2026-10-11): "Guilds - 100",
            // named the way the viewed faction's culture names them.
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            byte culture = world != null && world.IsCreated
                ? CultureConfig.GetCompletedCulture(
                    world.EntityManager, GameSettings.ViewFaction.Value)
                : Cultures.None;
            var split = _income.TerritorySplit;
            float Part(int part) => split != null ? split[part * TheWaningBorder.World.TerritoryIncomeSystem.ResCount + r] : 0f;
            const int PE = TheWaningBorder.World.TerritoryIncomeSystem.PartEmpty;
            const int PX = TheWaningBorder.World.TerritoryIncomeSystem.PartExtractor;
            const int PS = TheWaningBorder.World.TerritoryIncomeSystem.PartSurvey;
            const int PC = TheWaningBorder.World.TerritoryIncomeSystem.PartClaim;
            const int PF = TheWaningBorder.World.TerritoryIncomeSystem.PartFortress;

            // The extractor that works this resource's nodes.
            string extractorId = r == 0 ? "GatherersHut" : r == 1 ? "Mine" : r == 2 ? "VeilstoneMine" : null;
            // The capital: its own income plus its level's share, one line.
            float capital = (r == 0 ? _income.CapitalSupplies : 0f) + Part(PF);
            float otherBuildings = Pick(_income.Buildings, r) - (r == 0 ? _income.CapitalSupplies : 0f);

            var sb = _incomeSb;
            sb.Clear();
            sb.Append("<b>").Append(Loc.T(resource)).Append(": ")
              .Append(net > 0.5f ? "+" : "").Append(Mathf.RoundToInt(net)).Append(Loc.T("/min")).Append("</b>");
            Line(sb, Plural(CulturedName(culture, "Fortress")), capital);
            if (extractorId != null) Line(sb, Plural(CulturedName(culture, extractorId)), Part(PX));
            Line(sb, Loc.T("Guild surveys"), Part(PS));
            Line(sb, Loc.T("Territory"), Part(PC));
            Line(sb, Loc.T("Unworked nodes"), Part(PE));
            Line(sb, Loc.T("Other buildings"), otherBuildings);
            // One-off income of the last minute, by source — only the sources
            // that actually paid, so a faction never sees one it cannot have.
            if (_lumpyKnown)
                for (int s = 0; s < LumpySources.Length; s++)
                {
                    int got = Mathf.RoundToInt(_lumpy[s * 4 + r]);
                    if (got <= 0) continue;
                    sb.Append('\n').Append(Loc.T(LumpyNames[s])).Append(' ')
                      .Append(Loc.T("(last minute)")).Append(" - ").Append(got);
                }
            // The rate line under the amount carries no "/min" (2026-11-18):
            // the tooltip is where it says what the number is.
            if (_resourceExpander != null && ResourcePanelExpander.Expanded)
                sb.Append("\n<i>").Append(Loc.T("The coloured number under the amount is the income per minute.")).Append("</i>");
            return sb.ToString();
        }

        /// <summary>"Guilds - 100" / "Trade inputs - -60"; nothing for a
        /// source that rounds to zero.</summary>
        private static void Line(System.Text.StringBuilder sb, string name, float perMinute)
        {
            int v = Mathf.RoundToInt(perMinute);
            if (v == 0) return;
            sb.Append('\n').Append(name).Append(" - ").Append(v);
        }

        /// <summary>A building as this culture calls it: its level-1 level
        /// asset's name (the Alanthor Gatherer's Hut is the Guild, the
        /// capital the Fortress), else the catalog name (the Age 0 Shelter).
        /// The QUIET catalog lookup, not BuildingUpgradeConfig.LevelDef: that
        /// one logs an ERROR for an Alanthor ladder with no level asset, and
        /// the Veilstone Mine had none at the time — so merely hovering the veilstone figure put
        /// a false "[BuildingLevels] … VeilstoneMine" error in every Alanthor
        /// match log (2026-10-16).</summary>
        private static string CulturedName(byte culture, string buildingId)
        {
            if (TechCatalog.TryGetBuildingLevel(culture, buildingId, 1, out var lvl)
                && !string.IsNullOrEmpty(lvl.displayName)) return Loc.T(lvl.displayName);
            return Loc.T(TheWaningBorder.Core.DisplayNames.ForBuilding(buildingId));
        }

        /// <summary>"Guild" -> "Guilds"; a single capital stays singular.</summary>
        private static string Plural(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            if (name == Loc.T("Fortress") || name == Loc.T("Shelter")) return name;
            return name.EndsWith("s") ? name : name + "s";
        }

        private static readonly Color DrainingRed = new Color(1f, 0.35f, 0.3f);
        private readonly System.Collections.Generic.Dictionary<TMPro.TMP_Text, Color> _amountColor =
            new System.Collections.Generic.Dictionary<TMPro.TMP_Text, Color>();

        /// <summary>Red while the net rate is negative, the label's authored
        /// colour otherwise.</summary>
        private void Tint(TMPro.TMP_Text label, float netPerMinute)
        {
            if (label == null) return;
            if (!_amountColor.TryGetValue(label, out var authored))
            {
                authored = label.color;
                _amountColor[label] = authored;
            }
            label.color = netPerMinute < -0.5f ? DrainingRed : authored;
        }

        private void RefreshReligion(EntityManager em, Faction faction)
        {
            if (_religion == null && _religionRing == null) return;
            int rp = TheWaningBorder.Economy.FactionReligionPointsHelper.GetBalance(em, faction);
            var (have, need) = TheWaningBorder.Economy.FactionReligionPointsHelper.PtsProgress(em, faction);
            if (_religion != null) _religion.text = rp.ToString();
            if (_religionRing != null) _religionRing.fillAmount = need > 0 ? Mathf.Clamp01((float)have / need) : 0f;

            // THE STEADY RELIGION INCOME, per minute (2026-11-18): computed
            // from what the faction holds and the cadences on the configs the
            // paying systems read — nothing here is a number of its own.
            //  - a standing Temple: one POINT every templeSecondsPerPoint
            //    (TempleReligionSystem, FactionReligionPoints.asset);
            //  - each held monument: one POINT every secondsPerPoint
            //    (MonumentSystem, MonumentSystem.asset);
            //  - each held Sanctum: one whole RP every secondsPerPoint
            //    (SanctumSystem, SanctumSystem.asset).
            // Points become RP on the ladder, so they are divided by what the
            // NEXT Religion Point costs. Curse kills and sect-unit damage are
            // lumps, not a rate, and are left out.
            var rpCfg = TheWaningBorder.Economy.FactionReligionPointsHelper.Cfg;
            bool temple = TheWaningBorder.Economy.SectQuery.HasStandingTemple(em, faction);
            float templePts = temple && rpCfg != null
                ? 60f / Mathf.Max(1, rpCfg.templeSecondsPerPoint) : 0f;
            int monuments = MonumentsHeldBy(em, faction);
            var monCfg = TheWaningBorder.Entities.MonumentSystemConfig.I;
            float monumentPts = monuments > 0 && monCfg != null && monCfg.secondsPerPoint > 0f
                ? monuments * 60f / monCfg.secondsPerPoint : 0f;
            int sanctums = TheWaningBorder.Economy.SanctumSystem.HeldBy(faction);
            var sanCfg = TheWaningBorder.Economy.SanctumSystemConfig.I;
            float sanctumRp = sanctums > 0 && sanCfg != null && sanCfg.secondsPerPoint > 0f
                ? sanctums * 60f / sanCfg.secondsPerPoint : 0f;
            float rpPerMinute = sanctumRp + (need > 0 ? (templePts + monumentPts) / need : 0f);
            _resourceExpander?.SetRate(_religion, rpPerMinute, fractional: true, onlyWhenPositive: true);

            // Feraldis earn points by drawing blood: every kill and every
            // sacrifice, Altar or not (Religion.md §7).
            bool blood = CultureConfig.GetCompletedCulture(em, faction) == Cultures.Feraldis;
            var sb = _incomeSb;
            sb.Clear();
            sb.Append("<b>").Append(Loc.T("Religion Points")).Append(": ").Append(rp);
            if (rpPerMinute >= 0.05f)
                sb.Append("   +").Append(FormatRate(rpPerMinute)).Append(Loc.T("/min"));
            sb.Append("</b>");
            if (templePts > 0f)
                sb.Append('\n').Append(Loc.T("Temple of Ridan")).Append(" - ")
                  .Append(string.Format(Loc.T("{0} points/min"), FormatRate(templePts)));
            if (monumentPts > 0f)
                sb.Append('\n').Append(string.Format(Loc.T("Monuments held ({0})"), monuments)).Append(" - ")
                  .Append(string.Format(Loc.T("{0} points/min"), FormatRate(monumentPts)));
            if (sanctumRp > 0f)
                sb.Append('\n').Append(string.Format(Loc.T("Sanctums held ({0})"), sanctums)).Append(" - ")
                  .Append(string.Format(Loc.T("{0} RP/min"), FormatRate(sanctumRp)));
            sb.Append('\n').Append(string.Format(blood
                    ? Loc.T("Drawing blood pays points: every kill and every slave sacrificed. {0}/{1} toward the next Religion Point.")
                    : Loc.T("Killing curse units and other players' units, and clearing cursed ground, pay points — {0}/{1} toward the next Religion Point."),
                    have, need));
            if (rpPerMinute >= 0.05f)
                sb.Append("\n<i>").Append(Loc.T("The coloured number under the amount is the income per minute.")).Append("</i>");
            sb.Append("\n<i>").Append(Loc.T("Spent on sect units, sect heroes and the Temple's trades.")).Append("</i>");
            _religionTip = sb.ToString();
        }

        /// <summary>"0.8" below ten, whole above — the rate line's format.</summary>
        private static string FormatRate(float v)
            => v < 10f
                ? (Mathf.Round(v * 10f) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                : Mathf.RoundToInt(v).ToString();

        /// <summary>How many monuments this faction holds right now.</summary>
        private static int MonumentsHeldBy(EntityManager em, Faction faction)
        {
            using var all = TheWaningBorder.Entities.Monument.All(em, Allocator.Temp);
            int n = 0;
            for (int i = 0; i < all.Length; i++)
                if (em.GetComponentData<MonumentState>(all[i]).Holder == faction) n++;
            return n;
        }

        /// <summary>
        /// Binds an upgrade Button AUTHORED into the SelectionHeader prefab
        /// (node name containing "upgrade"), if there is one.
        ///
        /// There is deliberately no code-built fallback any more: the old one
        /// was a pill hanging off the right edge of the header, outside every
        /// panel and without a tooltip. The building level-up now renders as a
        /// normal action inside whichever actions panel is up
        /// (BuildingUpgradeAction), so when the prefab ships no upgrade node
        /// the feature is still there — just in the grid where it belongs.
        /// </summary>
        private void BuildUpgradeButton()
        {
            foreach (var authored in _selectionHeader.GetComponentsInChildren<Button>(true))
            {
                if (!authored.gameObject.name.ToLowerInvariant().Contains("upgrade")) continue;
                _upgradeButton = authored.gameObject;
                _upgradeButtonBg = authored.GetComponent<Image>();
                _upgradeButtonLabel = authored.GetComponentInChildren<TMP_Text>(true);
                authored.onClick.AddListener(ClickUpgrade);
                UITooltip.Bind(_upgradeButton, () => _upgradeTooltip);
                _upgradeButton.SetActive(false);
                return;
            }
        }

        // ── Delete: cancel a plan or site, demolish a building, kill a unit ──
        // docs/Design/Planned_Buildings.md §4. One button for all of it, in
        // the selection header's top-right corner, Synty-framed.

        private const float DeleteButtonSize = 44f;
        private const float DeleteIconInset = 7f;

        private void BuildDeleteButton(Sprite icon)
        {
            var go = new GameObject("DeleteButton", typeof(RectTransform), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(_selectionHeader.transform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-6f, -6f);
            rt.sizeDelta = new Vector2(DeleteButtonSize, DeleteButtonSize);
            GameUIKit.IgnoreLayout(go);
            var bg = GameUIKit.ButtonChrome(rt, raycast: true);
            bg.color = GameUIKit.Danger;
            // The skull, centred with an even inset (2026-10-16; was a bold
            // "X" glyph that sat off-centre in the frame). The text X stays
            // only as the fallback when the catalog has no icon.
            if (icon != null)
            {
                var img = GameUIKit.Image(rt, "Icon", Color.white);
                img.sprite = icon;
                img.preserveAspect = true;
                img.raycastTarget = false;
                var irt = img.rectTransform;
                irt.anchorMin = Vector2.zero; irt.anchorMax = Vector2.one;
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.offsetMin = new Vector2(DeleteIconInset, DeleteIconInset);
                irt.offsetMax = new Vector2(-DeleteIconInset, -DeleteIconInset);
            }
            else
            {
                var label = GameUIKit.Text(rt, "Label", "X", 20f, Color.white, TextAlignmentOptions.Center, wrap: false);
                label.fontStyle = FontStyles.Bold;
                label.raycastTarget = false;
                GameUIKit.Stretch(label.rectTransform);
            }
            var button = go.GetComponent<Button>();
            button.targetGraphic = bg;
            button.onClick.AddListener(DeleteSelection);
            UITooltip.Bind(go, () => _deleteTooltip);
            _deleteButton = go;
            go.SetActive(false);
        }

        /// <summary>Shown while the selection holds anything of yours the
        /// button can remove; the tooltip names what it will do.</summary>
        /// <summary>The selected monument's owner, claim rule and revealed buff.</summary>
        private static string MonumentHeaderTooltip()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            var selection = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            if (world == null || !world.IsCreated || selection == null || selection.Count == 0) return null;
            var em = world.EntityManager;
            var first = selection[0];
            if (!em.Exists(first) || (!em.HasComponent<MonumentState>(first) && !em.HasComponent<CountingHouseState>(first))) return null;
            return EntityInfoExtractor.GetDisplayInfo(first, em).Description;
        }

        private void RefreshDeleteButton(EntityManager em, System.Collections.Generic.IReadOnlyList<Entity> selection)
        {
            if (_deleteButton == null) return;
            bool plans = false, sites = false, buildings = false, units = false;
            if (selection != null && !GameSettings.IsSpectating)
            {
                var me = GameSettings.LocalPlayerFaction;
                for (int i = 0; i < selection.Count; i++)
                {
                    var e = selection[i];
                    if (!TheWaningBorder.Core.Commands.CommandRouter.CanDelete(em, e)) continue;
                    if (em.GetComponentData<FactionTag>(e).Value != me) continue;
                    if (em.HasComponent<PlannedBuilding>(e)) plans = true;
                    else if (em.HasComponent<UnderConstruction>(e)) sites = true;
                    else if (em.HasComponent<BuildingTag>(e)) buildings = true;
                    else units = true;
                }
            }
            bool show = plans || sites || buildings || units;
            if (_deleteButton.activeSelf != show) _deleteButton.SetActive(show);
            if (!show) return;
            var sb = new System.Text.StringBuilder("<b>").Append(Loc.T("Delete")).Append("</b> (Del)");
            if (plans || sites) sb.Append('\n').Append(Loc.T("Cancel construction — everything paid is refunded"));
            if (buildings) sb.Append('\n').Append(Loc.T("Demolish the building — no refund"));
            if (units) sb.Append('\n').Append(Loc.T("Kill the unit"));
            _deleteTooltip = sb.ToString();
        }

        private void DeleteSelection()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || GameSettings.IsSpectating) return;
            var em = world.EntityManager;
            var selection = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            if (selection == null) return;
            var me = GameSettings.LocalPlayerFaction;
            // Copy first: a removal can change the selection under us.
            var targets = new System.Collections.Generic.List<Entity>(selection.Count);
            for (int i = 0; i < selection.Count; i++) targets.Add(selection[i]);
            foreach (var e in targets)
            {
                if (!TheWaningBorder.Core.Commands.CommandRouter.CanDelete(em, e)) continue;
                if (em.GetComponentData<FactionTag>(e).Value != me) continue;
                TheWaningBorder.Core.Commands.CommandRouter.IssueDelete(em, e);
            }
            RefreshNow();
        }

        /// <summary>True while a text field has the keyboard (chat, lobby name)
        /// — Delete there edits text, it does not destroy armies.</summary>
        private static bool TypingInUi()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var sel = es != null ? es.currentSelectedGameObject : null;
            return sel != null && (sel.GetComponent<TMP_InputField>() != null
                                   || sel.GetComponent<InputField>() != null);
        }

        private void ClickUpgrade()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            if (_upgradeTarget == Entity.Null) return;
            BuildingUpgradeAction.Execute(world.EntityManager, _upgradeTarget);
            RefreshNow();
        }

        /// <summary>
        /// Drives the AUTHORED header upgrade button when the prefab has one.
        /// All of the gating lives in BuildingUpgradeAction, shared with the
        /// two action panels, so header and grid can never disagree.
        /// </summary>
        private void RefreshUpgradeButton(EntityManager em, int count, Entity first)
        {
            if (_upgradeButton == null) return;

            _upgradeTarget = Entity.Null;
            var upgrade = count == 1
                ? BuildingUpgradeAction.Describe(em, first)
                : default;

            if (_upgradeButton.activeSelf != upgrade.Show)
                _upgradeButton.SetActive(upgrade.Show);
            if (!upgrade.Show) { _upgradeTooltip = null; return; }

            if (upgrade.Enabled) _upgradeTarget = first;
            _upgradeTooltip = upgrade.Tooltip;

            if (_upgradeButtonLabel != null)
            {
                string label = upgrade.Label.Replace('\n', ' ');
                if (_upgradeButtonLabel.text != label) _upgradeButtonLabel.text = label;
                _upgradeButtonLabel.color = upgrade.Enabled && upgrade.CanAfford ? GameUIKit.Gold : GameUIKit.TextDim;
            }
            if (_upgradeButtonBg != null)
                _upgradeButtonBg.color = !upgrade.Enabled ? GameUIKit.ButtonBgLocked
                    : upgrade.CanAfford ? GameUIKit.ButtonBg : GameUIKit.ButtonBgPoor;
        }

        private void RefreshSelection(EntityManager em)
        {
            if (_selectionHeader == null) return;

            var selection = TheWaningBorder.Input.SelectionSystem.CurrentSelection;

            int count = 0;
            string firstName = null;
            bool uniform = true;
            Entity firstEntity = Entity.Null;
            if (selection != null)
            {
                for (int i = 0; i < selection.Count; i++)
                {
                    var e = selection[i];
                    if (!em.Exists(e)) continue;
                    if (count == 0) firstEntity = e;
                    count++;
                    if (uniform)
                    {
                        var name = EntityInfoExtractor.GetSelectionDisplayName(e, em);
                        if (firstName == null) firstName = name;
                        else if (name != firstName) uniform = false;
                    }
                }
            }

            RefreshUnitDetails(em, count, uniform, firstEntity);
            RefreshUpgradeButton(em, count, firstEntity);
            RefreshDeleteButton(em, selection);

            if (count == 0)
            {
                if (_selectionHeader.activeSelf) _selectionHeader.SetActive(false);
                return;
            }
            if (!_selectionHeader.activeSelf) _selectionHeader.SetActive(true);

            // symbolKey stays the ENGLISH display name on purpose: the
            // GameUICatalog sprite table is keyed by it, so the icon lookup
            // must happen before translation. Only labelText is localized.
            string labelText;
            string symbolKey;
            if (uniform)
            {
                string shownName = TheWaningBorder.Core.Localization.Loc.T(firstName);
                labelText = count == 1 ? shownName : shownName + " x " + count;
                symbolKey = firstName;
            }
            else
            {
                labelText = string.Format(
                    TheWaningBorder.Core.Localization.Loc.T("{0} units"), count);
                symbolKey = "Mixed";
            }

            if (_selectionLabel != null) _selectionLabel.text = labelText;

            if (_selectionPortrait != null)
            {
                if (!_symbols.TryGetValue(symbolKey, out var sprite))
                    _symbols.TryGetValue("Unit", out sprite);
                if (sprite != null && _selectionPortrait.sprite != sprite)
                    _selectionPortrait.sprite = sprite;
            }
        }

        /// <summary>
        /// Stat chips for the selection. Shown for a single entity or a
        /// same-type group (stats of the first member — identical types share
        /// them); hidden for mixed groups and empty selections. Chips whose
        /// stat the entity lacks (e.g. Attack/Speed on buildings) hide
        /// individually.
        /// </summary>
        private void RefreshUnitDetails(EntityManager em, int count, bool uniform, Entity first)
        {
            if (_unitDetailsPanel == null) return;

            if (count == 0 || !uniform || first == Entity.Null)
            {
                if (_unitDetailsPanel.activeSelf) _unitDetailsPanel.SetActive(false);
                return;
            }
            if (!_unitDetailsPanel.activeSelf) _unitDetailsPanel.SetActive(true);

            var info = EntityInfoExtractor.GetDisplayInfo(first, em);

            // Health: full-width bar with cur/max overlaid, tinted by state.
            bool hasHealth = info.CurrentHealth.HasValue;
            SetCellActive(_health, hasHealth);
            if (hasHealth && _health?.Value != null)
                _health.Value.text = info.MaxHealth.HasValue
                    ? info.CurrentHealth.Value + "/" + info.MaxHealth.Value
                    : info.CurrentHealth.Value.ToString();
            if (hasHealth && _healthFill != null && _healthBar != null
                && info.MaxHealth.HasValue && info.MaxHealth.Value > 0)
            {
                float f = Mathf.Clamp01((float)info.CurrentHealth.Value / info.MaxHealth.Value);
                float inner = Mathf.Max(0f, _healthBar.rect.width - 4f);
                _healthFill.sizeDelta = new Vector2(inner * f, _healthFill.sizeDelta.y);
                if (_healthFillImage != null)
                    _healthFillImage.color = f >= 0.5f
                        ? Color.Lerp(HealthAmber, HealthGreen, (f - 0.5f) * 2f)
                        : Color.Lerp(HealthRed, HealthAmber, f * 2f);
            }

            // Attack: 5-diamond strength, icon follows the damage type.
            bool hasAttack = info.HasCombatStats && info.Attack.HasValue;
            SetCellActive(_attack, hasAttack);
            if (hasAttack)
            {
                ShowDiamonds(_attack, StatLevel(info.Attack.Value, DamageBins));
                if (_attack?.Icon != null && !string.IsNullOrEmpty(info.DamageTypeName)
                    && _symbols.TryGetValue("AttackType_" + info.DamageTypeName, out var typeIcon)
                    && typeIcon != null)
                    _attack.Icon.sprite = typeIcon;
            }

            // Range: 5-diamond strength; omitted entirely for melee.
            bool hasRange = hasAttack && info.RangeMax.HasValue && info.RangeMax.Value > 2f;
            SetCellActive(_range, hasRange);
            if (hasRange)
                ShowDiamonds(_range, StatLevel(info.RangeMax.Value, RangeBins));

            // Speed: 5-diamond strength.
            bool hasSpeed = info.Speed.HasValue && info.Speed.Value > 0f;
            SetCellActive(_speed, hasSpeed);
            if (hasSpeed)
                ShowDiamonds(_speed, StatLevel(info.Speed.Value, SpeedBins));

            // Attack speed as attacks per second.
            bool hasAtkSpeed = hasAttack && info.AttackCooldown.HasValue && info.AttackCooldown.Value > 0f;
            SetCellActive(_atkSpeed, hasAtkSpeed);
            if (hasAtkSpeed && _atkSpeed?.Value != null)
                _atkSpeed.Value.text = (1f / info.AttackCooldown.Value).ToString("0.#") + "/s";

            // Armor: per-type breakdown melee|ranged|siege|magic.
            bool hasArmor = info.Defense.HasValue;
            SetCellActive(_armor, hasArmor);
            if (hasArmor && _armor?.Value != null)
                _armor.Value.text = (info.DefenseMelee ?? 0) + "|" + (info.DefenseRanged ?? 0)
                    + "|" + (info.DefenseSiege ?? 0) + "|" + (info.DefenseMagic ?? 0);

            bool hasArmorType = !string.IsNullOrEmpty(info.ArmorTypeName);
            SetCellActive(_armorType, hasArmorType);
            if (hasArmorType && _armorType?.Value != null)
                _armorType.Value.text = info.ArmorTypeName;

            bool hasBonus = !string.IsNullOrEmpty(info.BonusVsText);
            SetCellActive(_bonus, hasBonus);
            if (hasBonus && _bonus?.Value != null)
                _bonus.Value.text = info.BonusVsText;

            bool hasSight = info.SightRadius.HasValue && info.SightRadius.Value > 0f;
            SetCellActive(_sight, hasSight);
            if (hasSight && _sight?.Value != null)
                _sight.Value.text = info.SightRadius.Value.ToString("0.#");
        }
    }
}
