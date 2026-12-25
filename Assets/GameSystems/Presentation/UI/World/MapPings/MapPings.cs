// MapPings.cs
// PLAYERS' MAP PINGS (developer, 2026-11-29).
//
// Three buttons beside the minimap - yellow (a place to look at), red with
// crossed swords (a target to attack), blue with a shield (a place to defend).
// Clicking one arms it; the next left click, on the ground or on the minimap,
// pings that spot for the player's team. Right click or Esc puts it away.
//
// A ping shows for MapPings.asset `seconds` and fades:
//   * over the spot in the main view: the hexagonal button a resource node
//     raises for its extractor (the Synty radial button), in the ping's colour
//     with its picture;
//   * on the minimap: the same picture, flashing, at the spot.
//
// WHO SEES IT: the sender, the sender's allies, and spectators. The ping itself
// travels as a lockstep command (CommandRouter.IssueMapPing) so it reaches
// every player at the same moment and is in the replay; it changes nothing in
// the simulation. Presentation only.

using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.UI.Ingame;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.UI.World
{
    public sealed class MapPings : MonoBehaviour
    {
        private const float ReferenceHeight = 1080f;
        /// <summary>Under the HUD panels' own canvases, over the claim bars.</summary>
        private const int CanvasSortingOrder = 47;
        /// <summary>The Synty hexagon's own side when its rect does not say.</summary>
        private const float HexNativeSize = 380f;
        /// <summary>Side of the picture inside the hexagon, in the hexagon's own units.</summary>
        private const float HexIconSize = 210f;

        private static MapPingsConfig _cfg;
        private static MapPingsConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<MapPingsConfig>());

        private static MapPings _instance;
        private static float _lastPingAt = -10f;

        /// <summary>A ping button is armed and waits for its spot: the mouse is
        /// the ping's (AimingInput.HoldsPointer).</summary>
        public static bool Armed => _instance != null && _instance._armed >= 0;

        /// <summary>The minimap click that placed a ping (or is about to) is
        /// not a camera jump.</summary>
        public static bool OwnsMinimapClick => Armed || Time.unscaledTime - _lastPingAt < 0.4f;

        private sealed class Live
        {
            public MapPingKind Kind;
            public Vector3 World;
            public float Born;
            public RectTransform Marker;
            public CanvasGroup MarkerGroup;
            public RectTransform MapIcon;
            public Image MapImage;
        }

        private GameObject _hexTemplate;
        private Transform _hud;
        private RectTransform _markerRoot;
        private RectTransform _buttonRoot;
        private readonly Image[] _buttonGlow = new Image[3];
        private readonly Sprite[] _icons = new Sprite[3];
        private readonly List<Live> _live = new List<Live>();
        private int _armed = -1;
        private int _armedFrame;

        /// <summary>Called by GameUIManager: the hexagonal button's template
        /// (may be null: a plain disc is drawn instead) and the HUD root.</summary>
        public void Init(GameObject hexTemplate, Transform hud)
        {
            _instance = this;
            _hexTemplate = hexTemplate;
            _hud = hud;

            var cfg = Cfg;
            _icons[0] = LoadIcon(cfg.referenceIcon);
            _icons[1] = LoadIcon(cfg.attackIcon);
            _icons[2] = LoadIcon(cfg.defendIcon);

            var go = new GameObject("MapPings-Canvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            _markerRoot = (RectTransform)go.transform;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private static Sprite LoadIcon(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var sprite = Resources.Load<Sprite>(path);
            if (sprite != null) return sprite;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null)
            {
                TWBLog.Log($"[MapPings] no picture at Resources/{path}.");
                return null;
            }
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Color ColourOf(MapPingKind kind)
        {
            var cfg = Cfg;
            return kind == MapPingKind.Attack ? cfg.attackColor
                 : kind == MapPingKind.Defend ? cfg.defendColor : cfg.referenceColor;
        }

        // ── A hexagon ────────────────────────────────────────────────────

        /// <summary>The Synty hexagon at <paramref name="size"/>, in the kind's
        /// colour, with its picture. Returns its Button (null when the
        /// fallback disc was drawn, which has none).</summary>
        private Button BuildHex(RectTransform parent, MapPingKind kind, float size, bool clickable)
        {
            Color colour = ColourOf(kind);
            Sprite picture = _icons[(int)kind];
            Transform iconHolder = parent;
            int iconSibling = -1;
            float iconSize = size * 0.55f;
            Button button = null;

            if (_hexTemplate != null)
            {
                var hex = Instantiate(_hexTemplate, parent, false).transform;
                hex.name = "Hex";
                hex.gameObject.SetActive(true);
                if (hex is RectTransform hr)
                {
                    float native = Mathf.Max(hr.rect.width, hr.sizeDelta.x);
                    if (native < 1f) native = HexNativeSize;
                    hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0.5f);
                    hr.pivot = new Vector2(0.5f, 0.5f);
                    hr.anchoredPosition = Vector2.zero;
                    hr.localRotation = Quaternion.identity;
                    float s = size / native;
                    hr.localScale = new Vector3(s, s, 1f);
                }
                foreach (var label in hex.GetComponentsInChildren<TMPro.TMP_Text>(true))
                    label.gameObject.SetActive(false);
                foreach (var fx in hex.GetComponentsInChildren<ParticleSystem>(true))
                    fx.gameObject.SetActive(false);
                // The art takes the ping's colour; white art takes it whole.
                foreach (var img in hex.GetComponentsInChildren<Image>(true))
                {
                    img.color = Color.Lerp(img.color, colour, 0.8f) * new Color(1f, 1f, 1f, 0f)
                                + new Color(0f, 0f, 0f, img.color.a);
                    img.raycastTarget = clickable && img.raycastTarget;
                }
                button = hex.GetComponentInChildren<Button>(true);
                if (button != null)
                {
                    button.onClick = new Button.ButtonClickedEvent();
                    button.interactable = clickable;
                    button.transition = Selectable.Transition.None;
                    var nav = button.navigation; nav.mode = UnityEngine.UI.Navigation.Mode.None; button.navigation = nav;
                }
                foreach (var anim in hex.GetComponentsInChildren<Animator>(true)) anim.enabled = false;

                var frame = GameUIKit.FindDeep(hex, "SPR_Frame");
                iconHolder = frame != null ? frame.parent : hex;
                iconSibling = frame != null ? frame.GetSiblingIndex() : -1;
                iconSize = HexIconSize;
            }
            else
            {
                var disc = new GameObject("Disc", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var drt = (RectTransform)disc.transform;
                drt.SetParent(parent, false);
                drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 0.5f);
                drt.sizeDelta = new Vector2(size, size);
                var dimg = disc.GetComponent<Image>();
                dimg.color = colour;
                dimg.raycastTarget = clickable;
                if (clickable) button = disc.AddComponent<Button>();
            }

            if (picture != null)
            {
                var iconGo = new GameObject("Picture", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var irt = (RectTransform)iconGo.transform;
                irt.SetParent(iconHolder, false);
                if (iconSibling >= 0) irt.SetSiblingIndex(iconSibling);
                irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.anchoredPosition = Vector2.zero;
                irt.sizeDelta = new Vector2(iconSize, iconSize);
                var icon = iconGo.GetComponent<Image>();
                icon.sprite = picture;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                // The pictures are light on a clear ground: white reads on every colour.
                icon.color = Color.white;
            }
            return button;
        }

        // ── The three buttons ────────────────────────────────────────────

        private static readonly string[] ButtonTips =
        {
            "Ping: look here",
            "Ping: attack here",
            "Ping: defend here",
        };

        private void EnsureButtons()
        {
            if (_buttonRoot != null || _hud == null) return;
            var minimap = MinimapPanelBinder.Active;
            if (minimap == null) return;

            var cfg = Cfg;
            var go = new GameObject("MapPingButtons", typeof(RectTransform));
            _buttonRoot = (RectTransform)go.transform;
            // Beside the minimap, on its canvas, so it scales with the HUD.
            _buttonRoot.SetParent(minimap.transform.parent, false);
            _buttonRoot.anchorMin = _buttonRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _buttonRoot.pivot = new Vector2(1f, 0f);
            _buttonRoot.sizeDelta = new Vector2(cfg.buttonSize, cfg.buttonSize * 3f + cfg.buttonGap * 2f);

            for (int k = 0; k < 3; k++)
            {
                int kind = k;
                var cell = new GameObject("Ping_" + (MapPingKind)k, typeof(RectTransform));
                var crt = (RectTransform)cell.transform;
                crt.SetParent(_buttonRoot, false);
                crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0f);
                crt.pivot = new Vector2(0.5f, 0f);
                crt.sizeDelta = new Vector2(cfg.buttonSize, cfg.buttonSize);
                // Yellow on top, then red, then blue.
                crt.anchoredPosition = new Vector2(0f, (2 - k) * (cfg.buttonSize + cfg.buttonGap));

                // A ring behind the armed button.
                var glowGo = new GameObject("Armed", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var grt = (RectTransform)glowGo.transform;
                grt.SetParent(crt, false);
                grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one;
                grt.offsetMin = new Vector2(-5f, -5f); grt.offsetMax = new Vector2(5f, 5f);
                var glow = glowGo.GetComponent<Image>();
                glow.sprite = Disc();
                glow.color = new Color(1f, 1f, 1f, 0.85f);
                glow.raycastTarget = false;
                glow.enabled = false;
                _buttonGlow[k] = glow;

                var button = BuildHex(crt, (MapPingKind)k, cfg.buttonSize, clickable: true);
                if (button != null) button.onClick.AddListener(() => Arm(kind));
                string tipText = "<b>" + Loc.T(ButtonTips[k]) + "</b>\n"
                    + Loc.T("Click, then click the ground or the minimap. Your team sees it for a few seconds. Right-click cancels.");
                var tipHost = button != null ? button.gameObject : cell;
                tipHost.AddComponent<UITooltipSource>().Text = () => tipText;
            }
        }

        private static Sprite _disc;
        private static Sprite Disc()
        {
            if (_disc != null) return _disc;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f;
                byte a = (byte)(Mathf.Clamp01((1f - d) * 12f) * 255f);
                px[y * n + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return _disc = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>The buttons stand to the left of the minimap, their foot on its foot.</summary>
        private void PlaceButtons()
        {
            if (_buttonRoot == null) return;
            var minimap = MinimapPanelBinder.Active;
            bool show = minimap != null && minimap.gameObject.activeInHierarchy && !GameSettings.IsSpectating;
            if (_buttonRoot.gameObject.activeSelf != show) _buttonRoot.gameObject.SetActive(show);
            if (!show) return;

            var corners = _corners;
            ((RectTransform)minimap.transform).GetWorldCorners(corners);
            // The plate turns: take the box around its corners.
            float left = Mathf.Min(Mathf.Min(corners[0].x, corners[1].x), Mathf.Min(corners[2].x, corners[3].x));
            float right = Mathf.Max(Mathf.Max(corners[0].x, corners[1].x), Mathf.Max(corners[2].x, corners[3].x));
            float bottom = Mathf.Min(Mathf.Min(corners[0].y, corners[1].y), Mathf.Min(corners[2].y, corners[3].y));
            float top = Mathf.Max(Mathf.Max(corners[0].y, corners[1].y), Mathf.Max(corners[2].y, corners[3].y));
            // The round frame reaches past the plate: stand clear of the circle
            // the plate's corners trace.
            float cx = (left + right) * 0.5f, cy = (bottom + top) * 0.5f;
            float radius = Mathf.Max(right - left, top - bottom) * 0.5f * 1.2f;
            float scale = _buttonRoot.lossyScale.x > 0f ? _buttonRoot.lossyScale.x : 1f;
            _buttonRoot.position = new Vector3(cx - radius - Cfg.buttonMargin * scale,
                                               cy - _buttonRoot.sizeDelta.y * 0.5f * scale, _buttonRoot.position.z);
        }

        private readonly Vector3[] _corners = new Vector3[4];

        private void Arm(int kind)
        {
            if (GameSettings.IsSpectating) return;
            _armed = _armed == kind ? -1 : kind;
            _armedFrame = Time.frameCount;
            for (int k = 0; k < 3; k++)
                if (_buttonGlow[k] != null) _buttonGlow[k].enabled = k == _armed;
        }

        private void Disarm()
        {
            _armed = -1;
            for (int k = 0; k < 3; k++)
                if (_buttonGlow[k] != null) _buttonGlow[k].enabled = false;
        }

        // ── Frame ────────────────────────────────────────────────────────

        private void Update()
        {
            EnsureButtons();
            while (SimSignals.TryDrainMapPing(out var ping)) Receive(ping);
            if (_armed >= 0 && Time.frameCount != _armedFrame) HandleArmedInput();
        }

        private void HandleArmedInput()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape) || UnityEngine.Input.GetMouseButtonDown(1))
            {
                AimingInput.SwallowCurrentPress();
                Disarm();
                return;
            }
            if (!UnityEngine.Input.GetMouseButtonDown(0)) return;

            Vector2 screen = UnityEngine.Input.mousePosition;
            var minimap = MinimapPanelBinder.Active;
            float3 spot;
            if (minimap != null && minimap.TryScreenToWorld(screen, out float wx, out float wz))
            {
                // Seen from above: where one way passes over another, the upper one.
                spot = new float3(wx, TheWaningBorder.World.Terrain.BridgeSurface.HasOverpass
                    ? TheWaningBorder.World.Terrain.TerrainUtility.GetSurfaceHeight(wx, wz, float.MaxValue)
                    : TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(wx, wz), wz);
            }
            else
            {
                // A click on any other part of the interface is that part's
                // (another ping button re-arms through its own handler).
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
                if (!GroundTargeting.TryGetMouseGround(out spot)) return;
            }

            AimingInput.SwallowCurrentPress();
            var kind = (MapPingKind)_armed;
            Disarm();
            Send(kind, spot);
        }

        /// <summary>Ping a spot for the local player's team.</summary>
        public static void Send(MapPingKind kind, float3 spot)
        {
            if (GameSettings.IsSpectating) return;
            if (Time.unscaledTime - _lastPingAt < Cfg.cooldownSeconds) return;
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            _lastPingAt = Time.unscaledTime;
            CommandRouter.IssueMapPing(world.EntityManager, GameSettings.LocalPlayerFaction, kind, spot);
        }

        private void Receive(in SimMapPing ping)
        {
            // The sender, the sender's allies, and anyone only watching.
            if (!GameSettings.IsSpectating)
            {
                var local = GameSettings.LocalPlayerFaction;
                if (ping.Sender != local && !Alliances.AreAllied(ping.Sender, local)) return;
            }
            if (_markerRoot == null) return;

            var cfg = Cfg;
            if (_live.Count >= Mathf.Max(1, cfg.maxLive)) Remove(0);

            var live = new Live
            {
                Kind = ping.Kind,
                World = new Vector3(ping.Position.x, ping.Position.y + cfg.markerLift, ping.Position.z),
                Born = Time.unscaledTime,
            };

            var go = new GameObject("MapPing_" + ping.Kind, typeof(RectTransform), typeof(CanvasGroup));
            live.Marker = (RectTransform)go.transform;
            live.Marker.SetParent(_markerRoot, false);
            live.Marker.anchorMin = live.Marker.anchorMax = Vector2.zero;
            live.Marker.pivot = new Vector2(0.5f, 0.5f);
            live.MarkerGroup = go.GetComponent<CanvasGroup>();
            live.MarkerGroup.blocksRaycasts = false;
            live.MarkerGroup.interactable = false;
            BuildHex(live.Marker, ping.Kind, cfg.markerSize, clickable: false);

            var minimap = MinimapPanelBinder.Active;
            if (minimap != null && minimap.OverlayRect != null && _icons[(int)ping.Kind] != null)
            {
                var mgo = new GameObject("MapPingIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                live.MapIcon = (RectTransform)mgo.transform;
                live.MapIcon.SetParent(minimap.OverlayRect, false);
                Vector2 at = minimap.WorldToOverlay01(ping.Position);
                live.MapIcon.anchorMin = live.MapIcon.anchorMax = at;
                live.MapIcon.pivot = new Vector2(0.5f, 0.5f);
                live.MapIcon.anchoredPosition = Vector2.zero;
                live.MapIcon.sizeDelta = new Vector2(cfg.minimapIconSize, cfg.minimapIconSize);
                live.MapImage = mgo.GetComponent<Image>();
                live.MapImage.sprite = _icons[(int)ping.Kind];
                live.MapImage.preserveAspect = true;
                live.MapImage.raycastTarget = false;
                live.MapImage.color = ColourOf(ping.Kind);
            }
            _live.Add(live);
        }

        private void Remove(int i)
        {
            var l = _live[i];
            if (l.Marker != null) Destroy(l.Marker.gameObject);
            if (l.MapIcon != null) Destroy(l.MapIcon.gameObject);
            _live.RemoveAt(i);
        }

        private void LateUpdate()
        {
            PlaceButtons();
            if (_live.Count == 0) return;

            var cfg = Cfg;
            var cam = PresentationState.GameplayCamera;
            float now = Time.unscaledTime;
            float scale = Screen.height / ReferenceHeight;
            float flashes = Mathf.Max(0.5f, cfg.minimapFlashesPerSecond);

            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var l = _live[i];
                float age = now - l.Born;
                if (age >= cfg.seconds) { Remove(i); continue; }
                float fade = cfg.fadeSeconds > 0f ? Mathf.Clamp01((cfg.seconds - age) / cfg.fadeSeconds) : 1f;

                if (l.Marker != null)
                {
                    bool on = false;
                    if (cam != null)
                    {
                        Vector3 sp = cam.WorldToScreenPoint(l.World);
                        on = sp.z > 0f;
                        if (on)
                        {
                            l.Marker.anchoredPosition = new Vector2(sp.x, sp.y);
                            // It lands with a small pop.
                            float pop = 1f + 0.35f * Mathf.Clamp01(1f - age / 0.25f);
                            l.Marker.localScale = new Vector3(scale * pop, scale * pop, 1f);
                        }
                    }
                    l.MarkerGroup.alpha = on ? fade : 0f;
                }

                if (l.MapIcon != null)
                {
                    // Upright whatever way the plate is turned.
                    l.MapIcon.rotation = Quaternion.identity;
                    bool flashOn = (age * flashes) % 1f < 0.6f;
                    var c = l.MapImage.color;
                    c.a = flashOn ? fade : 0.15f * fade;
                    l.MapImage.color = c;
                }
            }
        }
    }
}
