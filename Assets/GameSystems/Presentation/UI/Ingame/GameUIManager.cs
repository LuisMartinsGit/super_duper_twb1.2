// GameUIManager.cs
// Runtime host of the in-match interface. GameBootstrap adds this one component;
// it builds ONE host canvas, puts every panel on it and binds live game data.
//
// THE LOOK is not here: every panel is built from the pieces of the current
// UISkin (UI/Skin, docs/Design/UI_Skins.md), and UISkinDirector changes it when
// the viewed side ages up. (Until 2026-12-26 this class instantiated authored
// Synty prefabs from GameUICatalog; the catalog still holds the entity symbols
// and the few prefabs that are left.)
//
// The canvas is 3840 x 2160, ScaleWithScreenSize, Expand - see HudCanvas for why
// match-width cannot survive an ultrawide monitor. Panels are placed in screen
// points hung from a corner (Kit.Stage).
//
// What is on it, by the names the tutorial finds them under:
// - GameUI_Dock (MatchDock), and on it GameUI_ResourcePanel (StoresPanel; its
//   numbers are GameUIManager.Stores.cs), GameUI_SelectionCard (SelectionCard)
//   and GameUI_ActionsPanel (ActionsPanelPrefabBinder: the two trays)
// - GameUI_Minimap (MinimapPanelBinder) with the map pings on its ring
// - GameUI_ReligionPanel (ReligionPanelBinder: menu, choice of a sect, casts)
// - GameUI_ScoreBoard (ScoreBoardHUD); the clock has a canvas of its own
//   (GameClockHUD), the crest in the top left corner is the pause menu's
// - notices, pause menu, victory, post-game, tutorial, replay controls
// - TOOLTIPS: every button in this stack hovers through the shared UITooltip.
// NO OVERHEAD UI and no Objectives or resource overview panels (2026-11-17,
// developer: "Remove the overhead UI").

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Skin;
using TheWaningBorder.Core.Localization;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class GameUIManager : MonoBehaviour
    {
        private const float RefreshInterval = 0.25f;

        /// <summary>
        /// SCREEN PIXELS the in-game HUD reserves along the BOTTOM edge of the
        /// screen: the dock, with the points on its joints.
        ///
        /// Anything that draws its own overlay must stay above this, the same
        /// way anything pinning top-centre must clear
        /// <see cref="GameClockHUD.ReservedScreenHeight"/>.
        ///
        /// The conversion is exact rather than approximate: the host canvas is
        /// ScaleWithScreenSize in Expand mode, and HudCanvas.ScaleFactor is the
        /// same rule Unity applies for it.
        /// </summary>
        public static float ReservedBottomScreenHeight =>
            (MatchDock.Top + 34f) * Kit.U * HudCanvas.ScaleFactor(HudCanvas.StagingReference);

        private RectTransform _hostCanvasRect;
        private readonly Dictionary<string, Sprite> _symbols =
            new Dictionary<string, Sprite>(System.StringComparer.OrdinalIgnoreCase);
        private float _timer;

        private void Start()
        {
            var catalog = Resources.Load<GameUICatalog>("GameUICatalog");
            if (catalog == null)
            {
                TWBLog.Log("[GameUI] Resources/GameUICatalog.asset missing — no game UI will show.");
                return;
            }
            // The look the match opens in, before the first panel is built.
            gameObject.AddComponent<UISkinDirector>();

            // uGUI interactivity needs an EventSystem; game scenes are built
            // procedurally and have none of their own.
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem",
                    typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }

            if (catalog.entitySymbols != null)
                foreach (var entry in catalog.entitySymbols)
                    if (entry != null && !string.IsNullOrEmpty(entry.key) && entry.sprite != null)
                        _symbols[entry.key] = entry.sprite;

            CreateHostCanvas();
            BuildDock();

            SpawnCodeBuilt<ScoreBoardHUD>("GameUI_ScoreBoard");
            SpawnCodeBuilt<MinimapPanelBinder>("GameUI_Minimap");
            // Map pings: three buttons on the minimap's ring, a sign over the
            // pinged spot (UI/World/MapPings).
            gameObject.AddComponent<TheWaningBorder.UI.World.MapPings>().Init();
            // Territory takeovers as bars floating over each territory's centre
            // (Territory_Claims.md §2).
            gameObject.AddComponent<TheWaningBorder.UI.World.TerritoryClaimBars>();
            // The end of the hunt: with Field Intelligence researched, the
            // hostile soldiers and lifelines in every territory your army
            // stands in are marked (Territory_Claims.md § 7.4).
            gameObject.AddComponent<TheWaningBorder.UI.World.EndgameMarkers>();
            // What is left in every visible resource node (Territory_Claims.md § 11.3).
            gameObject.AddComponent<TheWaningBorder.UI.World.NodeReserveBars>();
            // How many men are inside each garrisoned tower (n/max) — a
            // garrisoned unit has no body on the map (Age_1_Alanthor.md § Watch Tower).
            gameObject.AddComponent<TheWaningBorder.UI.World.GarrisonBadges>();
            // Glow of the Feraldis great units (Age_1_Feraldis.md, 2026-12-20).
            if (GameEdition.Allows(Cultures.Feraldis)) gameObject.AddComponent<GreatUnitPanel>();

            SpawnCodeBuilt<ReligionPanelBinder>("GameUI_ReligionPanel");
            SpawnCodeBuilt<PlayerNotificationSystem>("GameUI_Notifications");

            // The drag-select frame: SelectionSystem publishes the rect, this
            // only draws it. And the spots of a plan (Z).
            SpawnCodeBuilt<SelectionBoxBinder>("GameUI_SelectionBox");
            SpawnCodeBuilt<PlanningModeOverlay>("GameUI_PlanningMode");

            // Replay playback bar — only while a replay is being watched
            // (docs/Design/Replays_And_Saves.md). Before the pause menu so the
            // menu's scrim covers it.
            if (TheWaningBorder.Core.Replay.ReplaySession.Watching)
                SpawnCodeBuilt<ReplayControlsPanel>("GameUI_ReplayControls");

            // Tutorial coach — only for a match launched from the TUTORIAL
            // menu entry. It needs a canvas parent, so it is spawned here
            // rather than alongside the other managers in GameBootstrap.
            if (GameSettings.TutorialMissionActive)
                SpawnCodeBuilt<TutorialMissionPanel>("GameUI_TutorialMission");
            else if (GameSettings.TutorialActive)
                SpawnCodeBuilt<TutorialDirector>("GameUI_TutorialCoach");

            // Whom a multiplayer match waits for, and when it is lost.
            if (GameSettings.IsMultiplayer) SpawnCodeBuilt<NetworkNotice>("GameUI_Network");

            // Pause menu (Esc). After everything it has to cover: its scrim lies
            // over every other panel, and it owns the Escape cascade for the
            // whole HUD.
            SpawnCodeBuilt<PauseMenuPanel>("GameUI_PauseMenu");

            // End-of-match screen — spawned after the pause menu so its scrim
            // covers it. Hidden until VictoryConditionSystem calls TryShow.
            SpawnCodeBuilt<VictoryPanel>("GameUI_VictoryScreen");

            // Post-game Muster Rolls (charts + map replay) — after the victory
            // screen so it covers it; hidden until MusterRollsPanel.Open().
            SpawnCodeBuilt<MusterRollsPanel>("GameUI_MusterRolls");

            RefreshNow();
        }

        /// <summary>The bottom panel and its zones, each under the name the
        /// tutorial hides and shows it by.</summary>
        private void BuildDock()
        {
            var dock = SpawnCodeBuilt<MatchDock>("GameUI_Dock");
            T Zone<T>(string name) where T : Component => Kit.Fill(dock.Root, name).gameObject.AddComponent<T>();

            _stores = Zone<StoresPanel>("GameUI_ResourcePanel");
            _stores.Build(HousingTooltip, res => res == "Religion" ? _religionTip : IncomeTooltip(res, res == "Supplies" ? 0 : res == "Iron" ? 1 : 2));
            // Idle builders: a button under the people (2026-10-16), hidden
            // while spectating.
            Zone<IdleBuilderButton>("GameUI_IdleBuilders");
            Zone<SelectionCard>("GameUI_SelectionCard").Build(dock, _symbols);
            Zone<ActionsPanelPrefabBinder>("GameUI_ActionsPanel").Build(dock, _symbols);
        }

        private void CreateHostCanvas()
        {
            var go = new GameObject("GameUI_Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            HudCanvas.Configure(go.GetComponent<CanvasScaler>(), HudCanvas.StagingReference);
            _hostCanvasRect = (RectTransform)go.transform;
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

        private void Update()
        {
            // Delete cancels a plan or a site, demolishes a building, kills a unit.
            // In a text field it edits the text.
            if (UnityEngine.Input.GetKeyDown(KeyCode.Delete) && !TheWaningBorder.Input.KeyBindings.Typing) SelectionDelete.Run();

            _timer += Time.unscaledDeltaTime;
            if (_timer < RefreshInterval) return;
            _timer = 0f;
            RefreshNow();
        }

        private void RefreshNow()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            RefreshResources(world.EntityManager);
        }
    }
}
