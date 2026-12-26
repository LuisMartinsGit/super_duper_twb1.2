// MapPings.cs
// PLAYERS' MAP PINGS (developer, 2026-11-29).
//
// Three buttons in the sockets of the minimap's ring - yellow (a place to look at), red with
// crossed swords (a target to attack), blue with a shield (a place to defend).
// Clicking one arms it; the next left click, on the ground or on the minimap,
// pings that spot for the player's team. Right click or Esc puts it away.
//
// A ping shows for MapPings.asset `seconds` and fades:
//   * over the spot in the main view: a round seal in the ping's colour with its
//     picture;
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
using TheWaningBorder.UI.Skin;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.UI.World
{
    public sealed class MapPings : MonoBehaviour
    {
        private const float ReferenceHeight = 1080f;
        /// <summary>Under the HUD panels' own canvases, over the claim bars.</summary>
        private const int CanvasSortingOrder = 47;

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

        private RectTransform _markerRoot;
        private RectTransform _buttonRoot;
        private readonly Image[] _buttonGlow = new Image[3];
        private readonly List<Live> _live = new List<Live>();
        private int _armed = -1;
        private int _armedFrame;

        /// <summary>Called by GameUIManager once the HUD stands.</summary>
        public void Init()
        {
            _instance = this;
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

        private static Color ColourOf(MapPingKind kind)
        {
            var cfg = Cfg;
            return kind == MapPingKind.Attack ? cfg.attackColor
                 : kind == MapPingKind.Defend ? cfg.defendColor : cfg.referenceColor;
        }

        // ── The seal ────────────────────────────────────────────────────

        /// <summary>The seal over a pinged spot: a coin of the look's metal in
        /// the ping's colour, with its picture. Its size is in pixels at 1080
        /// lines; the marker canvas scales it.</summary>
        private static void BuildSeal(RectTransform parent, MapPingKind kind, float size)
        {
            RectTransform Middle(Image img, float side)
            {
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(side, side);
                return rt;
            }
            Middle(Kit.Piece(parent, "Face", Rounds[(int)kind]), size);
            var icon = Kit.Icon(parent, "Picture", Pictures[(int)kind], 0f, 0f, 1f);
            Middle(icon, size * 0.42f);
        }

        /// <summary>The pieces and pictograms of the three kinds.</summary>
        private static readonly string[] Rounds = { "round_gold_1", "round_red_1", "round_blue_1" };
        private static readonly string[] Pictures = { "flag", "battle", "defense" };

        private static readonly string[] ButtonTips =
        {
            "Ping: look here",
            "Ping: attack here",
            "Ping: defend here",
        };

        /// <summary>Three buttons in the sockets of the minimap's ring; the
        /// ring is drawn with their colours round them.</summary>
        private void EnsureButtons()
        {
            if (_buttonRoot != null) return;
            var minimap = MinimapPanelBinder.Active;
            if (minimap == null) return;
            _buttonRoot = Kit.Stage(minimap.transform, "MapPingButtons", 1f, 0f);
            for (int k = 0; k < 3; k++)
            {
                int kind = k;
                Vector2 at = MinimapPanelBinder.PingAt[k];
                const float r = MinimapPanelBinder.PingRadius;
                _buttonGlow[k] = Kit.Middle(_buttonRoot, "Armed", "soft", at.x, at.y);
                Kit.PlaceMiddle(_buttonGlow[k].rectTransform, at.x, at.y, r * 4f, r * 4f);
                _buttonGlow[k].color = ColourOf((MapPingKind)k);
                _buttonGlow[k].enabled = false;

                var hit = Kit.Middle(_buttonRoot, "Ping_" + (MapPingKind)k, "disc", at.x, at.y, ray: true);
                Kit.PlaceMiddle(hit.rectTransform, at.x, at.y, r * 2.3f, r * 2.3f);
                hit.color = Color.clear;
                var icon = Kit.Icon(_buttonRoot, "Picture", Pictures[k], at.x, at.y, 17f);
                var relay = UITooltip.Relay(hit.gameObject);
                relay.OnLeftClick = () => Arm(kind);
                relay.OnEnter = () => icon.rectTransform.localScale = Vector3.one * 1.18f;
                relay.OnExit = () => icon.rectTransform.localScale = Vector3.one;
                string tipText = "<b>" + Loc.T(ButtonTips[k]) + "</b>\n"
                    + Loc.T("Click, then click the ground or the minimap. Your team sees it for a few seconds. Right-click cancels.");
                UITooltip.Bind(hit.gameObject, tipText);
            }
        }

        private void PlaceButtons()
        {
            if (_buttonRoot != null) Kit.SetActive(_buttonRoot, !GameSettings.IsSpectating);
        }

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
            BuildSeal(live.Marker, ping.Kind, cfg.markerSize);

            var minimap = MinimapPanelBinder.Active;
            if (minimap != null && minimap.OverlayRect != null)
            {
                live.MapImage = Kit.Icon(minimap.OverlayRect, "MapPingIcon", Pictures[(int)ping.Kind], 0f, 0f, 1f);
                live.MapIcon = live.MapImage.rectTransform;
                Vector2 at = minimap.WorldToOverlay01(ping.Position);
                live.MapIcon.anchorMin = live.MapIcon.anchorMax = at;
                live.MapIcon.pivot = new Vector2(0.5f, 0.5f);
                live.MapIcon.anchoredPosition = Vector2.zero;
                live.MapIcon.sizeDelta = new Vector2(cfg.minimapIconSize, cfg.minimapIconSize);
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
