using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Maps;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus
{
    /// <summary>
    /// Full-screen loading overlay shown during scene transitions.
    /// Persists across scene loads via DontDestroyOnLoad. The menus' picture
    /// (MenuStage), and at its foot the name of the map, a hint that changes
    /// every few seconds, and how far the loading has come.
    ///
    /// It keeps the look it was built in: the match puts its own on while it
    /// is still being loaded, and that must not show here.
    ///
    /// WHY THIS IS uGUI AND NOT IMGUI (2026-08-21)
    /// It used to draw in OnGUI, with a DefaultExecutionOrder and a
    /// GUI.depth of -1000 to force itself above the other IMGUI panels. That
    /// worked when the menus were IMGUI. They are not any more: the menus and
    /// the in-game HUD are authored uGUI, and a Screen Space Overlay canvas is
    /// composited AFTER all IMGUI, unconditionally — no depth or execution
    /// order can put OnGUI on top of it.
    ///
    /// So the overlay was being created, was holding timeScale at 0, was
    /// cycling its tips — and was invisible the whole time, behind the menu
    /// canvas the player was still looking at. "There is no loading screen
    /// when starting a skirmish" was exactly right, and the reason it looked
    /// like the game froze on the menu for a few seconds.
    ///
    /// It is now a canvas of its own at a sorting order nothing else uses, so
    /// it is above the menu, above the HUD, and above anything either of them
    /// grows later.
    /// </summary>
    public class LoadingScreen : MonoBehaviour
    {
        private static LoadingScreen _instance;

        /// <summary>Above every other canvas in the game. The authored UI
        /// lives in the low hundreds and the runtime prompts at 5000.</summary>
        private const int SortOrder = 32000;

        private const float BarW = 1080f;
        private const float TipCycleSeconds = 6f;
        private const float TipFadeSeconds  = 0.55f;

        private float _alpha = 1f;
        private float _fadeSpeed = 1.5f;
        private bool _fadingOut;
        #pragma warning disable 414
        private bool _sceneLoaded;
        #pragma warning restore 414
        private string _statusText = "Loading...";
        private float _progress;

        // Tip rotation state. Tips are loaded once from
        // Resources/UI/LoadingTips.json at startup. _tipIndex advances every
        // TipCycleSeconds. _tipFadeT is the cross-fade alpha (1 = current tip
        // fully visible, 0 = mid-swap).
        private List<string> _tips = new();
        private int _tipIndex;
        private float _tipTimer;
        private float _tipFadeT = 1f;

        // Built widgets.
        private CanvasGroup _group;
        private TMP_Text _name, _tipLabel, _statusLabel;
        private SkinBar _bar;
        private string _shownTip;
        private string _shownStatus;

        /// <summary>
        /// Show the loading screen and begin async scene load.
        /// </summary>
        public static void Show(string sceneName)
        {
            if (_instance != null) return;

            var go = new GameObject("LoadingScreen");
            _instance = go.AddComponent<LoadingScreen>();
            DontDestroyOnLoad(go);
            _instance._name.text = NameOf(sceneName);

            // Publish downward: lockstep's world-ready gate reads this rather
            // than reaching up into the UI for IsVisible. See
            // Core/PresentationState.
            TheWaningBorder.Core.PresentationState.LoadingOverlayVisible = true;

            _instance.StartCoroutine(_instance.LoadSceneRoutine(sceneName));
        }

        /// <summary>
        /// Called by game systems when initialization is complete.
        /// Triggers the fade-out.
        /// </summary>
        public static void NotifyReady()
        {
            if (_instance != null)
            {
                _instance._statusText = "Ready";
                _instance._fadingOut = true;
            }
        }

        /// <summary>
        /// Update the displayed status text. Bootstrap steps call this so the
        /// player sees "Loading world…", "Warming up prefabs…" etc. instead
        /// of the screen sitting at one label for the entire bootstrap.
        /// </summary>
        public static void SetStatus(string text)
        {
            if (_instance != null) _instance._statusText = text;
        }

        /// <summary>
        /// Optional progress fraction (0..1) for the status bar.
        /// </summary>
        public static void SetProgress(float t)
        {
            if (_instance != null) _instance._progress = Mathf.Clamp01(t);
        }

        /// <summary>
        /// True if a loading screen is currently active.
        /// </summary>
        public static bool IsActive => _instance != null && !_instance._fadingOut;

        /// <summary>
        /// True while ANY part of the loading screen is still on screen,
        /// including the fade-out. The simulation is held until this goes
        /// false: single-player through <c>Time.timeScale</c> below, and
        /// multiplayer through LockstepManager.IsWorldReady, which refuses to
        /// start tick 0 while this is true (timeScale cannot hold a lockstep
        /// match — the fixed-step driver pushes its own delta and ignores it).
        /// </summary>
        public static bool IsVisible => _instance != null;

        void Awake()
        {
            LoadTips();
            if (_tips.Count > 0)
                _tipIndex = Random.Range(0, _tips.Count);

            Build();
        }

        // ── Construction ────────────────────────────────────────────────

        private void Build()
        {
            UISkins.Use(UISkins.MenuCulture);
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortOrder;
            MenuStage.Scale(gameObject.AddComponent<CanvasScaler>());

            // A raycaster IS needed, even though nothing here is clickable:
            // CanvasGroup.blocksRaycasts only blocks what a raycaster on this
            // canvas would have hit, so without one every click sails through
            // to the menu still sitting underneath during the scene load.
            gameObject.AddComponent<GraphicRaycaster>();

            _group = gameObject.AddComponent<CanvasGroup>();
            _group.interactable = false;
            _group.blocksRaycasts = true;   // eat clicks aimed at the menu behind

            var root = (RectTransform)transform;
            var ground = Kit.Flat(root, "Ground", new Color(0.012f, 0.018f, 0.03f), ray: true).rectTransform;
            ground.anchorMin = Vector2.zero; ground.anchorMax = Vector2.one;
            ground.offsetMin = ground.offsetMax = Vector2.zero;
            MenuStage.Picture(root);
            MenuStage.Shade(root, false, 620f, 0.96f);

            var foot = Kit.Rect(root, "Foot");
            foot.anchorMin = foot.anchorMax = foot.pivot = new Vector2(0.5f, 0f);
            foot.sizeDelta = new Vector2(Kit.ScreenW, 420f) * Kit.U;
            float mid = Kit.ScreenW * 0.5f;
            _name = Kit.Text(foot, "Name", mid, 292f, "", 50f, Ink.Accent, Face.Title, Side.Centre, 1300f).Shrink(0.5f);
            Kit.Rule(foot, mid - 250f, mid - 16f, 244f);
            Kit.Rule(foot, mid + 16f, mid + 250f, 244f);
            Kit.Middle(foot, "Gem", "gem", mid, 244f);
            _tipLabel = Kit.Text(foot, "Tip", mid, 178f, "", 20f, Ink.Text, Face.Text, Side.Centre, BarW);
            _tipLabel.textWrappingMode = TextWrappingModes.Normal;
            _tipLabel.overflowMode = TextOverflowModes.Overflow;
            _tipLabel.rectTransform.sizeDelta = new Vector2(BarW, 84f) * Kit.U;
            _bar = Kit.Bar(foot, "Progress", mid - BarW * 0.5f, 88f, BarW, 9f, SkinText.Of(Ink.Accent), SkinText.Of(Ink.Accent));
            _statusLabel = Kit.Text(foot, "Status", mid, 58f, "", 15f, Ink.Dim, Face.Text, Side.Centre, BarW);
            Kit.Keep(root);
        }

        /// <summary>What the map is called; nothing for a scene that is not one.</summary>
        private static string NameOf(string sceneName)
        {
            var info = MapInfoIndex.For(sceneName);
            if (info != null && !string.IsNullOrEmpty(info.DisplayName)) return info.DisplayName;
            var maps = MapRegistry.Maps;
            for (int i = 0; i < maps.Count; i++)
                if (maps[i].SceneName == sceneName) return maps[i].DisplayName;
            return "";
        }

        // Load the tip rotation from Resources/UI/LoadingTips.json. The file
        // is shipped as a TextAsset; we parse the lightweight DTO via
        // JsonUtility and copy out the string[]. Failures fall back to an
        // empty tip list — the loading screen still functions, just with
        // an empty band above the progress bar.
        void LoadTips()
        {
            try
            {
                var asset = Resources.Load<TextAsset>("UI/LoadingTips");
                if (asset == null || string.IsNullOrEmpty(asset.text)) return;
                var dto = JsonUtility.FromJson<LoadingTipsDto>(asset.text);
                if (dto?.tips != null)
                {
                    for (int i = 0; i < dto.tips.Length; i++)
                        if (!string.IsNullOrWhiteSpace(dto.tips[i]))
                            _tips.Add(dto.tips[i]);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[LoadingScreen] Could not load tips: {e.Message}");
            }
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            // STEP 1: Set the overlay to "Starting" 0 % and DO NOTHING ELSE.
            // The coroutine just waits for a few frames so Unity has had every
            // opportunity to composite the newly-built canvas and present the
            // overlay on screen. No SceneManager work, no settings, no
            // AddComponent — pure idle.
            _statusText = "Starting";
            _progress = 0f;
            for (int i = 0; i < 5; i++) yield return null;

            // STEP 2: Once we KNOW the overlay is on screen, start the
            // async scene load. Hold activation so we get visible progress
            // during the disk read, then let activation fire and the staged
            // GameBootstrap coroutine takes over driving the bar (table:
            // 36 → 100 % across managers / world / terrain / spawn).
            _statusText = "Loading world…";
            _progress = 0.05f;
            yield return null;

            var op = SceneManager.LoadSceneAsync(sceneName);
            if (op == null)
            {
                // Scene missing from Build Settings (ship-gate exclusion or a
                // stale name). Without this guard the next line NREd and
                // stranded the player on a frozen overlay — Update re-stamps
                // timeScale = 0 every frame, so nothing could ever move again
                // (2026-08-17, Scenario_BuildingShowcase).
                Debug.LogError($"[LoadingScreen] Scene '{sceneName}' could not be loaded " +
                               "(not in Build Settings) — returning to the main menu.");
                _statusText = "Scene could not be loaded";
                float wait = 0f;
                while (wait < 2.5f) { wait += Time.unscaledDeltaTime; yield return null; }
                SceneManager.LoadScene(TheWaningBorder.Core.SceneNames.Menu);
                _instance = null;
                Destroy(gameObject);   // OnDestroy restores timeScale
                yield break;
            }
            op.allowSceneActivation = true;

            // Scene disk-read covers 5 → 35 % of the bar. After that the
            // GameBootstrap coroutine takes over driving 36 → 100 %, so we
            // must NOT slam to 100 % here — that would pop the bar to full
            // then snap back to 36 % the moment BootstrapCoroutine started.
            while (!op.isDone)
            {
                _progress = 0.05f + Mathf.Clamp01(op.progress / 0.9f) * 0.30f;
                _statusText = "Loading world…";
                yield return null;
            }

            _sceneLoaded = true;
            // Hand off — leave _statusText / _progress alone here. The
            // GameBootstrap.BootstrapCoroutine sets its own "Initialising
            // world…" / 36 % as its first frame, with no visible regression.
        }

        void Update()
        {
            // HOLD THE SIM PAUSED while any of the overlay is on screen —
            // the match must not tick (AI, curse, income, camera-blind
            // opening seconds) before the player can actually see it.
            // Re-stamped every frame so nothing else can un-pause early.
            //
            // This covers single-player. It does NOT cover lockstep: the
            // fixed-step rate manager pushes its own TimeData and never reads
            // timeScale, so a multiplayer match is held by
            // LockstepManager.IsWorldReady refusing to start tick 0 while
            // IsVisible is true.
            Time.timeScale = 0f;

            // Tip cycling — only when at least 2 tips exist (so a single
            // tip doesn't fade in and out every TipCycleSeconds).
            if (_tips.Count >= 2)
            {
                _tipTimer += Time.unscaledDeltaTime;
                if (_tipTimer >= TipCycleSeconds)
                {
                    _tipTimer = 0f;
                    _tipFadeT = 0f;
                    _tipIndex = (_tipIndex + 1) % _tips.Count;
                }
                if (_tipFadeT < 1f)
                    _tipFadeT = Mathf.Clamp01(_tipFadeT + Time.unscaledDeltaTime / TipFadeSeconds);
            }

            if (_fadingOut)
            {
                // UNSCALED time — the fade must progress while the sim is
                // paused (scaled dt is 0 here) or the pause never lifts.
                _alpha -= Time.unscaledDeltaTime * _fadeSpeed;
                if (_alpha <= 0f)
                {
                    _instance = null;
                    TheWaningBorder.Core.PresentationState.LoadingOverlayVisible = false;
                    Destroy(gameObject);
                    return;
                }
            }

            Redraw();
        }

        /// <summary>Push state into the widgets. Cheap: the texts are only
        /// re-assigned when the string actually changes, because setting
        /// TMP_Text.text rebuilds its mesh whether or not it differs.</summary>
        private void Redraw()
        {
            if (_group != null) _group.alpha = Mathf.Clamp01(_alpha);

            if (_tipLabel != null)
            {
                // Tips are stored in English (the JSON is the key source);
                // translated at render. Tip translations live in the tips
                // domain table.
                string tip = _tips.Count > 0 ? Loc.T(_tips[_tipIndex]) : string.Empty;
                if (tip != _shownTip) { _shownTip = tip; _tipLabel.text = tip; }
                _tipLabel.alpha = _tipFadeT;
            }

            if (_statusLabel != null)
            {
                // _statusText stays English in state; translate at render.
                string status = Loc.T(_statusText);
                if (status != _shownStatus) { _shownStatus = status; _statusLabel.text = status; }
            }

            if (_bar != null) _bar.Value = _progress;
        }

        void OnDestroy()
        {
            // The pause lifts the moment the overlay is completely gone —
            // and on ANY destruction path, so a scene teardown can never
            // strand the game frozen.
            if (_instance == this) _instance = null;
            TheWaningBorder.Core.PresentationState.LoadingOverlayVisible = false;
            GameSpeedControl.Apply();
        }

        // JSON DTO matching Resources/UI/LoadingTips.json. JsonUtility
        // needs concrete fields, not anonymous types — keep this minimal.
        [System.Serializable]
        private class LoadingTipsDto
        {
            public string[] tips;
        }
    }
}
