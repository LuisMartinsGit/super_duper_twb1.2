// MapPreviewWidget.cs
// The picture of a map in the lobbies, with what lies on it: the starts, which
// can be pressed to place a player, and the outcrops, iron and cursed ground the
// map was authored with. Under it, how many there are of each.
//
// Thumbnails are baked SQUARE with a rectangular map letterboxed in the middle
// (MapInfoBaker.GetMapBounds), and every mark is baked against that same square.
// What is shown is the map, not the square: the picture is cut to the map's band,
// its frame takes the map's shape, and the marks are carried over from the one to
// the other.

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
    public sealed class MapPreviewWidget : MonoBehaviour
    {
        // The look of the match: veilstone cyan, the curse purple (docs/Design/Art_Direction.md).
        public static readonly Color StartsColor = new Color(0.910f, 0.722f, 0.290f);
        private static readonly Color VeilstoneColor = new Color(0.45f, 0.88f, 1f);
        private static readonly Color IronColor = new Color(0.86f, 0.87f, 0.90f);
        private static readonly Color CurseColor = new Color(0.80f, 0.48f, 1f);

        private const float Rim = 5f, StartK = 0.64f, LegendH = 26f;

        private struct Start
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Fill;
            public TMP_Text Number;
            public SkinImage Ring;
        }

        private RectTransform _frame, _marks, _legend;
        private RawImage _picture;
        private float _w, _h, _room, _foot, _aspect = 1f;
        private readonly List<Start> _starts = new List<Start>();
        private readonly List<RectTransform> _signs = new List<RectTransform>();
        private int _startCount;

        /// <summary>
        /// What is to be said of one start: whose colour it wears, and the number of the
        /// player on it (empty: nobody's).
        /// </summary>
        public delegate void StartStateProvider(int startIndex, out Color tint, out string holderLabel);

        public StartStateProvider StartState;

        /// <summary>The player pressed a start. Null: starts are only shown.</summary>
        public System.Action<int> OnStartClicked;

        /// <summary>A preview w points wide, its left end at x. How much height it has: Room.</summary>
        public static MapPreviewWidget Make(Transform parent, float x, float w)
        {
            var rt = Kit.Box(parent, "MapPreview", x, 0f, w, w);
            var p = rt.gameObject.AddComponent<MapPreviewWidget>();
            p._w = w;
            p._frame = Kit.Rect(rt, "Frame");
            Kit.Card(p._frame);
            var go = new GameObject("Picture", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(p._frame, false);
            p._picture = go.GetComponent<RawImage>();
            p._picture.raycastTarget = false;
            var pr = p._picture.rectTransform;
            pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
            pr.offsetMin = new Vector2(Rim, Rim) * Kit.U;
            pr.offsetMax = new Vector2(-Rim, -Rim) * Kit.U;
            p._marks = Kit.Fill(pr, "Marks");
            p._legend = Kit.Box(rt, "Legend", 0f, 0f, w, LegendH);
            return p;
        }

        /// <summary>Its room: h points from y upward. The picture is as large as the map's shape
        /// allows in it, over a line with the counts where the map has any.</summary>
        public void Room(float y, float h)
        {
            var rt = (RectTransform)transform;
            Kit.Place(rt, rt.anchoredPosition.x / Kit.U, y, _w, h);
            _room = h;
        }

        /// <summary>Fill every part of it for a map of MapRegistry.</summary>
        public void Show(int mapIndex)
        {
            var maps = MapRegistry.Maps;
            if (maps.Count == 0) return;
            var info = MapInfoIndex.For(maps[Mathf.Clamp(mapIndex, 0, maps.Count - 1)].SceneName);

            var thumb = info != null ? info.Thumbnail : null;
            _picture.texture = thumb;
            _picture.enabled = thumb != null;      // without a picture it would draw white
            _foot = Legend(info) ? LegendH : 0f;
            _h = _room - _foot;
            Fit(info != null ? info.Aspect : 1f);

            int used = 0;
            if (info != null)
            {
                Signs(info.CurseNodes, CurseColor, 11f, ref used);
                Signs(info.VeilstoneNodes, VeilstoneColor, 9f, ref used);
                Signs(info.IronDeposits, IronColor, 8f, ref used);
            }
            for (int i = used; i < _signs.Count; i++) Kit.SetActive(_signs[i], false);

            var starts = info != null && info.PlayerStarts != null ? info.PlayerStarts : new Vector2[0];
            _startCount = starts.Length;
            for (int i = 0; i < starts.Length; i++)
            {
                if (i == _starts.Count) _starts.Add(MakeStart(i));
                var at = Remap(starts[i]);
                _starts[i].Rect.anchorMin = _starts[i].Rect.anchorMax = at;
                _starts[i].Rect.anchoredPosition = Vector2.zero;
                _starts[i].Root.SetActive(true);
                _starts[i].Rect.SetAsLastSibling();
            }
            for (int i = starts.Length; i < _starts.Count; i++) _starts[i].Root.SetActive(false);
            RefreshStartMarkers();
        }

        private void Fit(float aspect)
        {
            _aspect = aspect > 0f ? aspect : 1f;
            float w = Mathf.Min(_w, _h * _aspect), h = w / _aspect;
            Kit.Place(_frame, (_w - w) * 0.5f, _foot + (_h - h) * 0.5f, w, h);
            float band = Band();
            _picture.uvRect = _aspect >= 1f
                ? new Rect(0f, band, 1f, 1f - 2f * band)
                : new Rect(band, 0f, 1f - 2f * band, 1f);
        }

        /// <summary>The clear band on each side of the map, as a share of the square picture.</summary>
        private float Band() => _aspect >= 1f ? (1f - 1f / _aspect) * 0.5f : (1f - _aspect) * 0.5f;

        /// <summary>A point of the baked square as a point of the map.</summary>
        private Vector2 Remap(Vector2 p)
        {
            float band = Band();
            if (band <= 0f) return p;
            float span = 1f - 2f * band;
            return _aspect >= 1f
                ? new Vector2(p.x, Mathf.Clamp01((p.y - band) / span))
                : new Vector2(Mathf.Clamp01((p.x - band) / span), p.y);
        }

        private void Signs(Vector2[] points, Color color, float size, ref int used)
        {
            if (points == null) return;
            foreach (var p in points)
            {
                if (used == _signs.Count)
                {
                    var under = Kit.Piece(_marks, "Sign", "lozenge");
                    under.color = Kit.Seen(new Color(0f, 0f, 0f, 0.72f));
                    var over = Kit.Piece(under.transform, "Face", "lozenge");
                    var or = over.rectTransform;
                    or.anchorMin = Vector2.zero; or.anchorMax = Vector2.one;
                    or.offsetMin = new Vector2(1.6f, 1.6f) * Kit.U; or.offsetMax = new Vector2(-1.6f, -1.6f) * Kit.U;
                    _signs.Add(under.rectTransform);
                }
                var rt = _signs[used++];
                rt.anchorMin = rt.anchorMax = Remap(p);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(size + 4f, size + 4f) * Kit.U;
                rt.GetChild(0).GetComponent<Image>().color = color;
                Kit.SetActive(rt, true);
            }
        }

        // ── the starts ──

        private Start MakeStart(int index)
        {
            var hit = Kit.Middle(_marks, "Start", "coin_0", 0f, 0f, StartK, ray: true);
            var s = new Start
            {
                Root = hit.gameObject,
                Rect = hit.rectTransform,
                Ring = hit.GetComponent<SkinImage>(),
            };
            s.Fill = Kit.Piece(s.Rect, "Colour", "disc");
            var fr = s.Fill.rectTransform;
            fr.anchorMin = fr.anchorMax = fr.pivot = new Vector2(0.5f, 0.5f);
            fr.sizeDelta = Vector2.one * (34f * StartK * Kit.U);
            s.Number = Kit.Text(s.Rect, "Number", 0f, 0f, "", 13f, Ink.Free, Face.Bold, Side.Centre).Halo(0.24f);
            var nr = s.Number.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0.5f);
            nr.anchoredPosition = new Vector2(0f, 0.5f) * Kit.U;
            s.Number.color = Color.white;

            var b = hit.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            b.targetGraphic = hit;
            b.onClick.AddListener(() => OnStartClicked?.Invoke(index));
            var relay = UITooltip.Relay(hit.gameObject);
            var ring = s.Ring;
            var rect = s.Rect;
            relay.OnEnter = () => { if (OnStartClicked == null) return; ring.Show("coin_1"); rect.localScale = Vector3.one * 1.14f; };
            relay.OnExit = () => { ring.Show("coin_0"); rect.localScale = Vector3.one; };
            return s;
        }

        /// <summary>Colours and numbers the starts anew, after a player moved or changed colour.</summary>
        public void RefreshStartMarkers()
        {
            for (int i = 0; i < _startCount && i < _starts.Count; i++)
            {
                Color tint = StartsColor;
                string holder = string.Empty;
                StartState?.Invoke(i, out tint, out holder);
                bool held = !string.IsNullOrEmpty(holder);
                _starts[i].Fill.color = held ? tint : new Color(0f, 0f, 0f, 0f);
                _starts[i].Number.text = held ? holder : "–";
                _starts[i].Number.alpha = held ? 1f : Kit.Seen(0.65f);
            }
        }

        // ── the counts ──

        private bool Legend(MapInfo info)
        {
            Kit.Clear(_legend);
            if (info == null) return false;
            var parts = new List<(Color, string, int)>
            {
                (VeilstoneColor, "VEILSTONE", info.VeilstoneNodes?.Length ?? 0),
                (IronColor, "IRON", info.IronDeposits?.Length ?? 0),
                (CurseColor, "CURSE", info.CurseNodes?.Length ?? 0),
            };
            parts.RemoveAll(p => p.Item3 == 0);
            if (parts.Count == 0) return false;
            float x = 0f;
            var line = Kit.Rect(_legend, "Line");
            foreach (var (color, word, count) in parts)
            {
                var sign = Kit.Middle(line, "Sign", "lozenge", x + 5f, 8f);
                sign.color = color;
                var t = Kit.Text(line, "Word", x + 15f, 8f, MenuStage.Sentence(Loc.T(word)) + "  " + count, 13.5f, Ink.Dim);
                x += 15f + t.preferredWidth / Kit.U + 22f;
            }
            Kit.Place(line, (_w - (x - 22f)) * 0.5f, 0f, x - 22f, LegendH);
            return true;
        }

        // ── what the lobbies ask about a map ──

        public static string DisplayName(int mapIndex)
        {
            var maps = MapRegistry.Maps;
            var info = MapInfoIndex.For(maps[mapIndex].SceneName);
            return info != null && !string.IsNullOrEmpty(info.DisplayName)
                ? info.DisplayName
                : maps[mapIndex].DisplayName;
        }

        public static int MaxPlayers(int mapIndex)
        {
            var maps = MapRegistry.Maps;
            var info = MapInfoIndex.For(maps[Mathf.Clamp(mapIndex, 0, maps.Count - 1)].SceneName);
            return info != null ? Mathf.Clamp(info.PlayerCount, 2, 8) : 8;
        }
    }
}
