// SkinPicker.cs
// A field to choose in: it shows the chosen option, and a list of all of them
// opens under it (or over it, where there is more room). One list at a time;
// Esc, or a click beside it, closes it.
//
// The texts it is given are shown as they are: whoever fills it translates them.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheWaningBorder.UI.Ingame;

namespace TheWaningBorder.UI.Skin
{
    [DisallowMultipleComponent]
    public sealed class SkinPicker : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private const float RowH = 27f, Rim = 7f, Off = 4f;
        private const int MostRows = 11;

        private static SkinPicker _open;
        private static int _closedAt = -1;

        /// <summary>Esc belongs to a list: one is open, or was closed in this very frame.</summary>
        public static bool TakesEscape => _open != null || _closedAt == Time.frameCount;

        private readonly List<string> _options = new List<string>();
        private int _index = -1;
        private float _size;
        private bool _in, _usable = true;
        private SkinImage _face;
        private Image _arrow;
        private TMP_Text _label;
        private Button _button;
        private RectTransform _list;

        /// <summary>The player chose another option.</summary>
        public System.Action<int> Picked;

        public int Index => _index;
        public int Count => _options.Count;
        public bool IsOpen => _open == this;

        internal void Bind(SkinImage face, Image arrow, TMP_Text label, float size)
        {
            _face = face;
            _arrow = arrow;
            _label = label;
            _size = size;
            _button = GetComponent<Button>();
            _button.onClick.AddListener(Toggle);
            Dress();
        }

        /// <summary>What there is to choose from. The same list again costs nothing.</summary>
        public SkinPicker Options(IReadOnlyList<string> options)
        {
            bool same = options.Count == _options.Count;
            for (int i = 0; same && i < options.Count; i++) same = options[i] == _options[i];
            if (same) return this;
            _options.Clear();
            for (int i = 0; i < options.Count; i++) _options.Add(options[i]);
            if (IsOpen) CloseOpen();
            _index = Mathf.Clamp(_index, -1, _options.Count - 1);
            Write();
            return this;
        }

        /// <summary>Shows an option as chosen, without telling anybody.</summary>
        public void Show(int index)
        {
            index = Mathf.Clamp(index, -1, _options.Count - 1);
            if (_index == index) return;
            _index = index;
            Write();
        }

        /// <summary>False: the choice is somebody else's, and only shown.</summary>
        public bool Usable
        {
            get => _usable;
            set
            {
                if (_usable == value) return;
                _usable = value;
                _button.interactable = value;
                if (!value && IsOpen) CloseOpen();
                Dress();
            }
        }

        private void Write()
        {
            if (_label != null) _label.text = _index >= 0 ? _options[_index] : "";
        }

        public void OnPointerEnter(PointerEventData e) { _in = true; Dress(); }
        public void OnPointerExit(PointerEventData e) { _in = false; Dress(); }

        private void OnDisable()
        {
            _in = false;
            if (IsOpen) CloseOpen();
        }

        private void Dress()
        {
            if (_face == null) return;
            _face.Show(_usable && (_in || IsOpen) ? "field_1" : "field_0");
            _face.Image.color = Kit.Seen(new Color(1f, 1f, 1f, _usable ? 1f : 0.45f));
            Kit.SetActive(_arrow, _usable);
        }

        private void Update()
        {
            if (IsOpen && UnityEngine.Input.GetKeyDown(KeyCode.Escape)) CloseOpen();
        }

        public void Toggle()
        {
            if (IsOpen) CloseOpen();
            else Open();
        }

        public static void CloseOpen()
        {
            if (_open == null) return;
            var was = _open;
            _open = null;
            _closedAt = Time.frameCount;
            if (was._list != null) Destroy(was._list.gameObject);
            was._list = null;
            was.Dress();
        }

        private void Open()
        {
            CloseOpen();
            var canvas = GetComponentInParent<Canvas>();
            if (!_usable || _options.Count == 0 || canvas == null) return;
            _open = this;

            // Over everything on this canvas; what lies beside the list closes it.
            var root = (RectTransform)canvas.rootCanvas.transform;
            _list = Kit.Fill(root, "PickerList");
            _list.SetAsLastSibling();
            var beside = Kit.Flat(_list, "Beside", Color.clear, ray: true).rectTransform;
            beside.anchorMin = Vector2.zero; beside.anchorMax = Vector2.one;
            beside.offsetMin = beside.offsetMax = Vector2.zero;
            var relay = UITooltip.Relay(beside.gameObject);
            relay.OnLeftClick = CloseOpen;
            relay.OnRightClick = CloseOpen;

            // Where the field stands, in points from the canvas's lower left corner.
            var me = (RectTransform)transform;
            Rect all = root.rect, own = me.rect;
            Vector2 lo = root.InverseTransformPoint(me.TransformPoint(own.min));
            Vector2 hi = root.InverseTransformPoint(me.TransformPoint(own.max));
            lo = (lo - all.min) / Kit.U;
            hi = (hi - all.min) / Kit.U;
            Vector2 room = all.size / Kit.U;

            int shown = Mathf.Min(_options.Count, MostRows);
            float w = Mathf.Max(hi.x - lo.x, 96f), h = shown * RowH + Rim * 2f;
            bool under = lo.y - Off - h > 10f || lo.y > room.y - hi.y;
            float x = Mathf.Clamp(lo.x, 10f, Mathf.Max(10f, room.x - w - 10f));
            float y = Mathf.Clamp(under ? lo.y - Off - h : hi.y + Off, 10f, Mathf.Max(10f, room.y - h - 10f));

            var card = Kit.Box(_list, "List", x, y, w, h);
            Kit.Card(card, ray: true);
            RectTransform rows;
            float tall = _options.Count * RowH;
            if (_options.Count > shown)
            {
                var scroll = Kit.Scroll(card, "Scroll", 5f, Rim, w - 10f, h - Rim * 2f, out rows);
                Kit.Tall(rows, tall);
                // The chosen one in sight.
                scroll.verticalNormalizedPosition =
                    1f - Mathf.Clamp01((_index * RowH - h * 0.4f) / Mathf.Max(1f, tall - (h - Rim * 2f)));
            }
            else rows = Kit.Box(card, "Rows", 5f, Rim, w - 10f, tall);
            for (int i = 0; i < _options.Count; i++) Row(rows, i, tall - (i + 1) * RowH, w - 10f);
            Dress();
        }

        private void Row(RectTransform rows, int index, float y, float w)
        {
            bool chosen = index == _index;
            var rt = Kit.Box(rows, "Option", 0f, y, w, RowH);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var band = Kit.Flat(rt, "Band", Color.white).rectTransform;
            band.anchorMin = Vector2.zero; band.anchorMax = Vector2.one;
            band.offsetMin = new Vector2(2f, 1f) * Kit.U; band.offsetMax = new Vector2(-2f, -1f) * Kit.U;
            var tint = band.gameObject.AddComponent<SkinTint>().Set(Ink.Focus, chosen ? 0.10f : 0f);
            Kit.Text(rt, "Label", 14f, RowH * 0.5f, _options[index], _size, chosen ? Ink.Accent : Ink.Text,
                Face.Text, Side.Left, w - 24f).Shrink();

            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            b.targetGraphic = hit;
            b.onClick.AddListener(() =>
            {
                CloseOpen();
                if (index == _index) return;
                _index = index;
                Write();
                Picked?.Invoke(index);
            });
            var relay = UITooltip.Relay(rt.gameObject);
            relay.OnEnter = () => tint.Set(Ink.Focus, 0.20f);
            relay.OnExit = () => tint.Set(Ink.Focus, chosen ? 0.10f : 0f);
        }
    }
}
