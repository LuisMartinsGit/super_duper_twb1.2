// LobbyMapPane.cs
// The left window of both lobbies: the map. Its name between two arrows, its
// picture with the starts on it, what is said about it, and under all that a small
// picture of every map there is, to go straight to one of them.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Maps;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus.Panels
{
    public sealed class LobbyMapPane
    {
        public const float X0 = MenuStage.Left, X1 = 736f;
        private const float Pad = 28f, W = X1 - X0, H = MenuStage.High - MenuStage.Low, In = W - Pad * 2f;
        private const float Tile = 53f, TileStep = 58.6f, StripH = Tile * 2f + 5.6f, AboutH = 58f;
        private const int PerRow = 10;

        /// <summary>The player wants another map, by its place in MapRegistry.</summary>
        public System.Action<int> Picked;

        public readonly MapPreviewWidget Preview;

        private readonly TMP_Text _name, _tag, _about;
        private readonly SkinButton _before, _after;
        private readonly List<(SkinTint Edge, CanvasGroup Group, Button Button)> _tiles = new List<(SkinTint, CanvasGroup, Button)>();
        private readonly ScrollRect _strip;
        private int _shown = -1;
        private bool _usable = true;

        /// <param name="pane">What it lies on; the stage itself when null.</param>
        public LobbyMapPane(MenuStage stage, RectTransform pane = null)
        {
            var win = Kit.Box(pane != null ? pane : stage.Middle, "Map", X0, MenuStage.Low, W, H);
            Kit.Window(win, false);
            float mid = W * 0.5f, top = H - 37f;
            _name = Kit.Text(win, "MapName", mid, top, "", 26f, Ink.Accent, Face.Title, Side.Centre, In - 96f).Shrink(0.55f);
            _tag = Kit.Text(win, "MapTag", mid, top - 27f, "", 15f, Ink.Dim, Face.Text, Side.Centre, In - 96f);
            _before = Arrow(win, "PrevMap", Pad + 18f, top - 9f, -90f, () => Step(-1));
            _after = Arrow(win, "NextMap", W - Pad - 18f, top - 9f, 90f, () => Step(+1));

            float y = Pad - 2f;
            _strip = Strip(win, Pad, y);
            y += StripH + 14f;
            _about = Kit.Paragraph(win, "About", Pad, y + AboutH, In, AboutH, "", 14.5f, Ink.Dim);
            _about.overflowMode = TextOverflowModes.Ellipsis;
            Preview = MapPreviewWidget.Make(win, Pad, In);
        }

        private static SkinButton Arrow(RectTransform win, string name, float x, float y, float turn, System.Action click)
        {
            // The piece points down.
            var b = Kit.Press(win, name, "round_dark", x, y, 0.8f, click);
            var a = Kit.Middle(b.transform, "Arrow", "arrow", 0f, 0f, 0.95f);
            var rt = a.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.localRotation = Quaternion.Euler(0f, 0f, turn);
            return b;
        }

        private void Step(int by)
        {
            int n = MapRegistry.Maps.Count;
            if (n > 0) Picked?.Invoke(((_shown + by) % n + n) % n);
        }

        /// <summary>False: another player chooses the map; here it is only shown.</summary>
        public bool Usable
        {
            set
            {
                if (_usable == value) return;
                _usable = value;
                Kit.SetActive(_before, value);
                Kit.SetActive(_after, value);
                Mark();
            }
        }

        public void Show(int index)
        {
            var maps = MapRegistry.Maps;
            if (maps.Count == 0) return;
            index = Mathf.Clamp(index, 0, maps.Count - 1);
            var info = MapInfoIndex.For(maps[index].SceneName);
            _name.text = MapPreviewWidget.DisplayName(index);
            string seats = string.Format(Loc.T("{0} players"), info == null ? "2–8" : info.PlayerCount.ToString());
            _tag.text = info == null || string.IsNullOrEmpty(info.SizeTag)
                ? seats : seats + "  ·  " + MenuStage.Sentence(Loc.T(info.SizeTag));
            // A map nothing is written about has its picture larger instead.
            bool said = info != null && !string.IsNullOrEmpty(info.Description);
            Kit.SetActive(_about, said);
            if (said) _about.text = Loc.T(info.Description);
            float low = Pad - 2f + StripH + 14f + (said ? AboutH + 12f : 4f);
            Preview.Room(low, H - 83f - low);
            Preview.Show(index);
            bool other = _shown != index;
            _shown = index;
            Mark();
            if (!other || _tiles.Count <= PerRow * 2) return;
            int rows = (_tiles.Count + PerRow - 1) / PerRow;
            _strip.verticalNormalizedPosition = 1f - Mathf.Clamp01((index / PerRow - 0.5f) / Mathf.Max(1f, rows - 2f));
        }

        // ── every map, small ──

        private ScrollRect Strip(RectTransform win, float x, float y)
        {
            var maps = MapRegistry.Maps;
            var scroll = Kit.Scroll(win, "Maps", x, y, In + 8f, StripH, out var content);
            int rows = Mathf.Max(2, (maps.Count + PerRow - 1) / PerRow);
            float tall = rows * TileStep - (TileStep - Tile);
            Kit.Tall(content, tall);
            for (int i = 0; i < maps.Count; i++)
            {
                int index = i;
                var info = MapInfoIndex.For(maps[i].SceneName);
                var rt = Kit.Box(content, "Map_" + maps[i].SceneName, i % PerRow * TileStep,
                    tall - Tile - i / PerRow * TileStep, Tile, Tile);
                var edge = rt.gameObject.AddComponent<Image>();
                var tint = rt.gameObject.AddComponent<SkinTint>().Set(Ink.Dim, 0.5f);
                var go = new GameObject("Picture", typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(rt, false);
                var pic = go.GetComponent<RawImage>();
                pic.raycastTarget = false;
                pic.texture = info != null ? info.Thumbnail : null;
                if (pic.texture == null) pic.color = UISkins.Current != null ? UISkins.Current.field : Color.black;
                else pic.uvRect = Middle(info.Aspect);
                var pr = pic.rectTransform;
                pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
                pr.offsetMin = Vector2.one * (1.5f * Kit.U); pr.offsetMax = -pr.offsetMin;
                Kit.Text(rt, "Seats", Tile - 4f, 9f, info != null ? info.PlayerCount.ToString() : "", 12f, Ink.Text,
                    Face.Bold, Side.Right).Halo(0.26f);

                var group = rt.gameObject.AddComponent<CanvasGroup>();
                var b = rt.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
                b.targetGraphic = edge;
                b.onClick.AddListener(() => { if (index != _shown) Picked?.Invoke(index); });
                var relay = UITooltip.Relay(rt.gameObject);
                relay.OnEnter = () => { if (_usable && index != _shown) tint.Set(Ink.Text, 0.9f); };
                relay.OnExit = Mark;
                UITooltip.Bind(rt.gameObject, MapPreviewWidget.DisplayName(i));
                _tiles.Add((tint, group, b));
            }
            return scroll;
        }

        /// <summary>The square in the middle of a map's own band, for a small picture.</summary>
        private static Rect Middle(float aspect)
        {
            aspect = aspect > 0f ? aspect : 1f;
            float s = aspect >= 1f ? 1f / aspect : aspect;
            return new Rect((1f - s) * 0.5f, (1f - s) * 0.5f, s, s);
        }

        private void Mark()
        {
            for (int i = 0; i < _tiles.Count; i++)
            {
                bool on = i == _shown;
                _tiles[i].Edge.Set(on ? Ink.Accent : Ink.Dim, on ? 1f : 0.35f);
                _tiles[i].Group.alpha = on ? 1f : Kit.Seen(_usable ? 0.74f : 0.35f);
                _tiles[i].Button.interactable = _usable;
            }
        }
    }
}
