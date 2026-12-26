// TerritoryClaimBars.cs
// TERRITORY TAKEOVERS, OVER THE TERRITORY (docs/Design/Territory_Claims.md §2).
// Ground changes hands by standing on it, over tens of seconds, so every
// takeover the local player is part of gets a large Synty-framed bar floating
// over that territory's centre — a health bar for the ground itself:
//
//   Claiming North Ford      your colour, filling      you are taking free ground
//   Taking   Red's Vale      THEIR colour, draining    your army is draining theirs
//   Locked   Red's Vale      their colour, full        raze its extractors first
//   Losing   Home Vale       your colour, draining     someone is draining yours
//   Decaying East Field      your colour, draining     nobody holds it any more
//   Contested West Ridge     dimmed, frozen            hostiles share it
//
// Replaces the minimap strip (2026-09-30): three 36 px rows above the minimap
// were unreadable, and they told you WHICH territory only by name.
//
// The bar is the meter itself (TerritoryOwnership.ValueOf), so what fills
// here is exactly what the claim system counts. Only takeovers the local
// player is part of are drawn, so it reveals nothing the fog hides.
// Presentation only.
//
// The anchor is the territory's CENTRE (TerritoryCentres — shared with the
// IncomeOverlay), not its Voronoi seed, which can sit near an edge.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.Skin;
using TheWaningBorder.World.Regions;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.UI.World
{
    public sealed class TerritoryClaimBars : MonoBehaviour
    {
        private const float UpdateInterval = 0.2f;
        /// <summary>Bar size at 1080p; scaled with the screen height.</summary>
        private const float BarWidth = 230f;
        private const float BarHeight = 9f;
        /// <summary>Under the floating health bars (50).</summary>
        private const int CanvasSortingOrder = 45;

        private static readonly Color CurseColor = new Color(0.62f, 0.35f, 0.85f);

        private sealed class Bar
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public WorldBar Meter;
            public TMP_Text Label;
        }

        private struct Entry
        {
            public int Territory;
            public string Text;
            public float Value;
            public Color Color;
        }

        private readonly Dictionary<int, Bar> _bars = new Dictionary<int, Bar>();
        private readonly List<Entry> _entries = new List<Entry>();
        private readonly HashSet<int> _live = new HashSet<int>();
        private RectTransform _canvasRoot;
        private float _next;

        private void Awake()
        {
            var go = new GameObject("TerritoryClaimBars-Canvas", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;
            _canvasRoot = (RectTransform)go.transform;
        }

        private void LateUpdate()
        {
            if (_canvasRoot == null) return;

            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + UpdateInterval;
                Collect();
                Sync();
            }
            Place();
        }

        // ── What to show ────────────────────────────────────────────────

        /// <summary>Every takeover the local player is part of.</summary>
        private void Collect()
        {
            _entries.Clear();
            if (!RegionMap.Ready || !TerritoryOwnership.Ready || GameSettings.IsSpectating) return;

            int me = (int)GameSettings.LocalPlayerFaction;
            for (int t = 0; t < RegionMap.Count; t++)
            {
                int holder = TerritoryOwnership.HolderOf(t);
                int challenger = TerritoryOwnership.ChallengerOf(t);
                bool claimed = TerritoryOwnership.IsClaimed(t);
                bool locked = TerritoryOwnership.IsLocked(t);
                bool contested = TerritoryOwnership.IsContested(t);
                float value = TerritoryOwnership.ValueOf(t);
                string name = RegionMap.NameOf(t);
                if (string.IsNullOrEmpty(name)) name = Loc.T("Territory") + " " + t;
                int pct = Mathf.FloorToInt(value);

                if (holder == me)
                {
                    // A contested meter MOVES (the stronger army pushes it,
                    // Territory_Claims.md § 2.2) — losing is shown first.
                    if (claimed && challenger != TerritoryOwnership.Natural && !locked)
                        Add(t, string.Format(Loc.T("Losing {0}  {1}%"), name, pct), value, ColorOf(me));
                    else if (contested)
                        Add(t, string.Format(Loc.T("Contested {0}  {1}%"), name, pct), value, Dim(ColorOf(me)));
                    else if (!claimed && value > 0f)
                        Add(t, string.Format(Loc.T("Claiming {0}  {1}%"), name, pct), value, ColorOf(me));
                    else if (claimed && value < 99.5f && !locked)
                        Add(t, string.Format(Loc.T("Decaying {0}  {1}%"), name, pct), value, ColorOf(me));
                }
                else if (challenger == me)
                {
                    if (locked)
                        Add(t, string.Format(Loc.T("{0} is locked — raze the buildings that lock it"), name),
                            100f, Dim(ColorOf(holder)));
                    else
                        Add(t, string.Format(Loc.T("Taking {0}  {1}%"), name, pct), value, ColorOf(holder));
                }
            }
        }

        private void Add(int territory, string text, float value, Color color)
            => _entries.Add(new Entry { Territory = territory, Text = text, Value = value, Color = color });

        /// <summary>One bar per listed territory: create, refresh, retire.</summary>
        private void Sync()
        {
            _live.Clear();
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                _live.Add(e.Territory);
                if (!_bars.TryGetValue(e.Territory, out var bar))
                    _bars[e.Territory] = bar = BuildBar(e.Territory);
                if (!bar.Root.gameObject.activeSelf) bar.Root.gameObject.SetActive(true);
                bar.Meter.Set(e.Value / 100f, e.Color);
                if (bar.Label.text != e.Text) bar.Label.text = e.Text;
            }
            foreach (var kv in _bars)
                if (!_live.Contains(kv.Key) && kv.Value.Root.gameObject.activeSelf)
                    kv.Value.Root.gameObject.SetActive(false);
        }

        // ── Where to show it ────────────────────────────────────────────

        /// <summary>Every frame: project each live bar's territory centre.</summary>
        private void Place()
        {
            var cam = Camera.main;
            if (cam == null || _bars.Count == 0) return;

            float scale = HudCanvas.WorldScale;
            foreach (var kv in _bars)
            {
                var root = kv.Value.Root;
                if (!root.gameObject.activeSelf) continue;
                int t = kv.Key;
                if (!TerritoryCentres.TryGet(t, out var centre)) continue;

                Vector3 sp = cam.WorldToScreenPoint(centre);
                bool visible = sp.z > 0f && sp.x > -BarWidth && sp.x < Screen.width + BarWidth
                               && sp.y > -BarHeight && sp.y < Screen.height + BarHeight;
                var cg = kv.Value.Group;
                cg.alpha = visible ? 1f : 0f;
                if (!visible) continue;
                root.position = new Vector3(sp.x, sp.y, 0f);
                root.localScale = Vector3.one * scale;
            }
        }

        // ── Building a bar ──────────────────────────────────────────────

        private Bar BuildBar(int territory)
        {
            var go = new GameObject("ClaimBar_" + territory, typeof(RectTransform), typeof(CanvasGroup));
            var rt = (RectTransform)go.transform;
            rt.SetParent(_canvasRoot, false);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(BarWidth, BarHeight);
            var cg = go.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // A soft shade, so that the words read on snow and on sand.
            var shade = Kit.Piece(rt, "Shade", "dusk");
            shade.color = Kit.Seen(new Color(0.02f, 0.03f, 0.04f, 0.62f));
            Middle(shade.rectTransform, 0f, 10f, BarWidth * 1.5f, 92f);
            var bar = new Bar { Root = rt, Group = cg, Meter = WorldBar.Make(rt, "Meter", BarWidth, BarHeight).At(0f, 0f) };
            // A lozenge of the look's metal at either end.
            for (int s = -1; s <= 1; s += 2)
            {
                var end = Kit.Piece(rt, "End", "lozenge");
                end.gameObject.AddComponent<SkinTint>().Set(Ink.Accent);
                Middle(end.rectTransform, s * (BarWidth * 0.5f + 5f), 0f, 11f, 11f);
            }
            bar.Label = GameUIKit.Text(rt, "Label", "", 20f, GameUIKit.TextMain, TextAlignmentOptions.Center, wrap: false);
            bar.Label.fontStyle = FontStyles.Bold;
            bar.Label.Halo(0.26f);
            Middle(bar.Label.rectTransform, 0f, 19f, BarWidth + 340f, 28f);
            go.SetActive(false);
            return bar;
        }

        private static void Middle(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static Color ColorOf(int side)
        {
            if (side == TerritoryOwnership.Curse) return CurseColor;
            if (side >= 0 && side < 8) return FactionColors.Get((Faction)side);
            return Color.gray;
        }

        private static Color Dim(Color c) => Color.Lerp(c, Color.gray, 0.55f);
    }
}
