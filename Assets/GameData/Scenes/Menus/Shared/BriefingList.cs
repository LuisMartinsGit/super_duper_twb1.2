// BriefingList.cs
// A list on the left and what is said about the chosen entry on the right: the
// Tutorials and the Scenarios screen. Lines that begin with a number and a full
// stop are steps, and stand under each other with their number in a coin.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus
{
    internal sealed class BriefingList
    {
        private const float ListX1 = 640f, TextX0 = 672f, Pad = 34f, RowH = 58f, Pitch = 64f;

        /// <summary>The player pressed an entry.</summary>
        public System.Action<int> Pressed;

        private sealed class Row
        {
            public SkinTint Band, Edge;
            public SkinText Ink;
            public bool In;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly RectTransform _list, _sheet;
        private readonly TMP_Text _title;
        private readonly Image _picture;
        private readonly GameObject _frame;
        private readonly RectTransform _said;
        private readonly float _listW, _sheetW, _sheetH;
        private int _chosen = -1;

        public BriefingList(MenuStage stage, string heading, IReadOnlyList<(string Object, string Text)> entries)
        {
            var left = stage.Window("List", heading, MenuStage.Left, MenuStage.Low, ListX1, MenuStage.High);
            float h = MenuStage.High - MenuStage.Low, room = h - 104f;
            _listW = ListX1 - MenuStage.Left - Pad * 2f;
            Kit.Scroll(left, "Scroll", Pad, 28f, _listW + 10f, room, out _list);
            float tall = Mathf.Max(room, entries.Count * Pitch);
            Kit.Tall(_list, tall);
            for (int i = 0; i < entries.Count; i++) AddRow(i, entries[i].Object, entries[i].Text, tall - RowH - i * Pitch);

            _sheet = stage.Window("Briefing", null, TextX0, MenuStage.Low, MenuStage.Right, MenuStage.High);
            _sheetW = MenuStage.Right - TextX0;
            _sheetH = h;
            _title = MenuStage.Heading(_sheet, "", 46f, h - 58f, _sheetW - 92f, 32f);

            var frame = Kit.Box(_sheet, "Frame", 46f, h - 520f, _sheetW - 92f, 410f);
            Kit.Card(frame);
            _picture = Kit.Flat(frame, "Picture", Color.white);
            _picture.preserveAspect = true;
            var pr = _picture.rectTransform;
            pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
            pr.offsetMin = Vector2.one * (5f * Kit.U); pr.offsetMax = -pr.offsetMin;
            _frame = frame.gameObject;
            _frame.SetActive(false);
            _said = Kit.Rect(_sheet, "Said");
        }

        private void AddRow(int index, string name, string text, float y)
        {
            var rt = Kit.Box(_list, name, 0f, y, _listW, RowH);
            Kit.Tray(rt);
            var hit = Kit.Flat(rt, "Hit", Color.white, ray: true);
            var hr = hit.rectTransform;
            hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one;
            hr.offsetMin = Vector2.one * 4f; hr.offsetMax = Vector2.one * -4f;
            var r = new Row { Band = hit.gameObject.AddComponent<SkinTint>().Set(Ink.Focus, 0f) };
            var edge = Kit.Flat(rt, "Edge", Color.white);
            Kit.Place(edge.rectTransform, 2f, 5f, 2.4f, RowH - 10f);
            r.Edge = edge.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0f);
            r.Ink = Kit.Text(rt, "Label", 22f, RowH * 0.5f, text, 17f, Ink.Text, Face.Bold, Side.Left, _listW - 40f)
                .Shrink(0.7f).GetComponent<SkinText>();
            var b = hit.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            b.targetGraphic = hit;
            b.onClick.AddListener(() => Pressed?.Invoke(index));
            var relay = UITooltip.Relay(hit.gameObject);
            relay.OnEnter = () => { r.In = true; Dress(index); };
            relay.OnExit = () => { r.In = false; Dress(index); };
            _rows.Add(r);
        }

        private void Dress(int i)
        {
            if (i < 0 || i >= _rows.Count) return;
            bool on = i == _chosen;
            var r = _rows[i];
            r.Band.Set(on ? Ink.Accent : Ink.Focus, on ? 0.13f : r.In ? 0.07f : 0f);
            r.Edge.Set(Ink.Accent, on ? 1f : 0f);
            r.Ink.Colour(on ? Ink.Accent : Ink.Text);
        }

        /// <summary>Marks an entry as the chosen one and says what there is to say about it.</summary>
        public void Show(int index, string title, string text, Sprite picture = null)
        {
            int before = _chosen;
            _chosen = index;
            Dress(before);
            Dress(index);

            _title.text = title;
            _picture.sprite = picture;
            if (_frame.activeSelf != (picture != null)) _frame.SetActive(picture != null);

            Kit.Clear(_said);
            float w = _sheetW - 92f, top = _sheetH - (picture != null ? 548f : 124f);
            Kit.Place(_said, 46f, 0f, w, top);
            float y = top;
            foreach (var line in (text ?? "").Split('\n'))
            {
                if (line.Trim().Length == 0) { y -= 12f; continue; }
                int dot = line.IndexOf(". ", System.StringComparison.Ordinal);
                if (dot > 0 && dot < 3 && int.TryParse(line.Substring(0, dot), out int step))
                {
                    y -= 56f;
                    var coin = Kit.Middle(_said, "Coin", "coin_0", 22f, y + 28f, 1f);
                    var number = Kit.Text(coin.transform, "Step", 0f, 0f, step.ToString(), 17f, Ink.Accent, Face.Bold, Side.Centre);
                    var nr = number.rectTransform;
                    nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0.5f);
                    nr.anchoredPosition = Vector2.zero;
                    Kit.Text(_said, "Text", 62f, y + 28f, line.Substring(dot + 2), 21f, Ink.Text, Face.Text, Side.Left, w - 64f).Shrink();
                    continue;
                }
                var p = Kit.Paragraph(_said, "Text", 0f, y, w, 34f, line, 20f, Ink.Text);
                float h = Kit.HeightOf(p, line, w);
                p.rectTransform.sizeDelta = new Vector2(w, h) * Kit.U;
                y -= h + 6f;
            }
        }
    }
}
