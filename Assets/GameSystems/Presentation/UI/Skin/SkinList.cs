// SkinList.cs
// A long list in a sunk field: headings that fold, lines that are chosen, lines
// that are ticked. Its owner writes it anew whenever what it shows has changed -
// Begin, Head / Line, End - and it uses its rows again.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Skin
{
    public sealed class SkinList : MonoBehaviour
    {
        /// <summary>What stands at the left end of a line.</summary>
        public enum Mark : byte { None, Chosen, Off, On }

        // In points.
        private const float Pad = 6f;
        private float _size = 14.5f;
        private float LineH => _size + 8.5f;
        private float HeadH => _size + 13.5f;

        private readonly List<SkinListRow> _rows = new List<SkinListRow>();
        private RectTransform _content;
        private float _w, _y;
        private int _used;

        public static SkinList Make(Transform parent, string name, float x, float y, float w, float h, float size = 14.5f)
        {
            var rt = Kit.Box(parent, name, x, y, w, h);
            Kit.Tray(rt);
            var list = rt.gameObject.AddComponent<SkinList>();
            list._size = size;
            var view = Kit.Scroll(rt, "Scroll", Pad, Pad, w - Pad * 2f, h - Pad * 2f, out list._content);
            // It goes with the list's own size: a page may leave it more room or less.
            var vr = (RectTransform)view.transform;
            vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one;
            vr.offsetMin = Vector2.one * (Pad * Kit.U); vr.offsetMax = -vr.offsetMin;
            var track = (RectTransform)view.verticalScrollbar.transform;
            track.anchorMin = new Vector2(1f, 0f); track.anchorMax = Vector2.one;
            track.offsetMin = new Vector2(-4f, 0f) * Kit.U; track.offsetMax = new Vector2(-1f, 0f) * Kit.U;
            list._w = w - Pad * 2f - 10f;
            return list;
        }

        public void Begin()
        {
            _used = 0;
            _y = 0f;
        }

        /// <summary>A heading; with a click it folds and shows which way it lies.</summary>
        public void Head(string text, System.Action click = null, bool open = true, Color? colour = null)
        {
            var r = Next(HeadH, click);
            Sized(r);
            float left = click != null ? 20f : 4f;
            Kit.Place(r.Text.rectTransform, left, 0f, _w - left, HeadH);
            r.Text.text = text;
            Colour(r, Ink.Accent, colour);
            r.Dress(false);
            Kit.SetActive(r.Arrow, click != null);
            r.Arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, open ? 0f : 90f);
            Kit.SetActive(r.Tick, false);
            r.Right.text = "";
        }

        public void Line(string text, System.Action click = null, Mark mark = Mark.None, string right = null,
            Ink ink = Ink.Text, Color? colour = null)
        {
            var r = Next(LineH, click);
            Sized(r);
            bool ticks = mark == Mark.On || mark == Mark.Off;
            float left = ticks ? 26f : 16f, room = string.IsNullOrEmpty(right) ? 0f : 118f;
            Kit.Place(r.Text.rectTransform, left, 0f, _w - left - room, LineH);
            Kit.Place(r.Right.rectTransform, _w - 116f, 0f, 112f, LineH);
            r.Text.text = text;
            r.Right.text = right ?? "";
            Colour(r, mark == Mark.Chosen || mark == Mark.On ? Ink.Accent : ink, colour);
            r.Dress(mark == Mark.Chosen);
            Kit.SetActive(r.Arrow, false);
            Kit.SetActive(r.Tick, ticks);
            if (ticks) r.TickSkin.Show(mark == Mark.On ? "check_1" : "check_0");
        }

        public void End()
        {
            for (int i = _used; i < _rows.Count; i++) Kit.SetActive(_rows[i], false);
            Kit.Tall(_content, _y + 4f);
        }

        private void Sized(SkinListRow r)
        {
            r.Text.fontSize = r.Text.fontSizeMax = _size * Kit.U;
            r.Text.fontSizeMin = _size * 0.86f * Kit.U;
        }

        private static void Colour(SkinListRow r, Ink ink, Color? colour)
        {
            r.Text.GetComponent<SkinText>().Colour(colour.HasValue ? Ink.Free : ink);
            if (colour.HasValue) r.Text.color = colour.Value;
        }

        private SkinListRow Next(float h, System.Action click)
        {
            if (_used == _rows.Count) _rows.Add(SkinListRow.Make(_content));
            var r = _rows[_used++];
            Kit.SetActive(r, true);
            var rt = (RectTransform)r.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, -_y * Kit.U);
            rt.sizeDelta = new Vector2(_w, h) * Kit.U;
            Kit.Place(r.Edge.rectTransform, 5f, 4f, 2.4f, h - 8f);
            Kit.PlaceMiddle(r.Tick.rectTransform, 14f, h * 0.5f, 17f, 17f);
            Kit.PlaceMiddle(r.Arrow.rectTransform, 10f, h * 0.5f, 13f, 13f);
            r.Click = click;
            _y += h;
            return r;
        }
    }

    /// <summary>One line of a SkinList; lit under the pointer when it can be pressed.</summary>
    [DisallowMultipleComponent]
    internal sealed class SkinListRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        public System.Action Click;
        public Image Edge, Tick, Arrow;
        public SkinImage TickSkin;
        public TMP_Text Text, Right;
        private SkinTint _band;
        private bool _in, _chosen;

        public static SkinListRow Make(Transform content)
        {
            var band = Kit.Flat(content, "Line", Color.white, ray: true);
            var r = band.gameObject.AddComponent<SkinListRow>();
            r._band = band.gameObject.AddComponent<SkinTint>().Set(Ink.Focus, 0f);
            r.Edge = Kit.Flat(r.transform, "Edge", Color.white);
            r.Edge.gameObject.AddComponent<SkinTint>().Set(Ink.Accent);
            r.Tick = Kit.Piece(r.transform, "Tick", "check_0");
            r.TickSkin = r.Tick.GetComponent<SkinImage>();
            r.Arrow = Kit.Piece(r.transform, "Arrow", "arrow");
            r.Text = Kit.Text(r.transform, "Text", 0f, 0f, "", 14.5f, Ink.Text, Face.Text, Side.Left, 100f).Shrink(0.86f);
            r.Right = Kit.Text(r.transform, "Right", 0f, 0f, "", 13.5f, Ink.Dim, Face.Text, Side.Right, 100f).Shrink();
            return r;
        }

        public void Dress(bool chosen)
        {
            _chosen = chosen;
            Kit.SetActive(Edge, chosen);
            Light();
        }

        private void Light() => _band.Set(_chosen ? Ink.Accent : Ink.Focus,
            Click == null ? 0f : _chosen ? 0.12f : _in ? 0.07f : 0f);

        public void OnPointerEnter(PointerEventData e) { _in = true; Light(); }
        public void OnPointerExit(PointerEventData e) { _in = false; Light(); }
        private void OnDisable() => _in = false;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Click?.Invoke();
        }
    }
}
