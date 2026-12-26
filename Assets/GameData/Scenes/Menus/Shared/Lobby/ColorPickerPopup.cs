// ColorPickerPopup.cs
// The twelve colours a player can wear, beside the coin they were opened from
// (docs/Design/Lobby_Setup.md). A colour somebody else has is crossed out and
// cannot be taken; the name of the one under the pointer stands below.
// A click beside it, or Esc, leaves everything as it was.

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus.Panels
{
    public sealed class ColorPickerPopup : MonoBehaviour
    {
        private const int Columns = 4;
        private const float Cell = 47f, Pad = 14f, Head = 36f, Foot = 30f;

        private static ColorPickerPopup _open;
        private static int _closedAt = -1;

        /// <summary>Esc belongs to it: it is open, or was closed in this very frame.</summary>
        public static bool TakesEscape => _open != null || _closedAt == Time.frameCount;

        private Action<int> _onPick;
        private TMP_Text _name;
        private int _current;

        /// <param name="owner">Anything on the canvas it is to open on.</param>
        /// <param name="anchorTo">What it opens beside: the colour coin of a seat.</param>
        /// <param name="currentIndex">The colour that player wears (FactionColors.ColorPool).</param>
        /// <param name="isTaken">True for colours another player wears.</param>
        /// <param name="onPick">Told the colour that was chosen; not told when nothing was.</param>
        public static ColorPickerPopup Open(Component owner, RectTransform anchorTo, int currentIndex,
            Func<int, bool> isTaken, Action<int> onPick)
        {
            var canvas = owner != null ? owner.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return null;
            if (_open != null) Destroy(_open.gameObject);

            var root = (RectTransform)canvas.rootCanvas.transform;
            var all = Kit.Fill(root, "ColorPickerPopup");
            all.SetAsLastSibling();
            var p = all.gameObject.AddComponent<ColorPickerPopup>();
            _open = p;
            p._onPick = onPick;
            p._current = currentIndex;
            p.Build(all, root, anchorTo, isTaken);
            return p;
        }

        private void Build(RectTransform all, RectTransform root, RectTransform anchorTo, Func<int, bool> isTaken)
        {
            var beside = Kit.Flat(all, "Beside", Color.clear, ray: true);
            beside.rectTransform.anchorMin = Vector2.zero; beside.rectTransform.anchorMax = Vector2.one;
            beside.rectTransform.offsetMin = beside.rectTransform.offsetMax = Vector2.zero;
            var relay = UITooltip.Relay(beside.gameObject);
            relay.OnLeftClick = Close;
            relay.OnRightClick = Close;

            int count = FactionColors.ColorCount, rows = (count + Columns - 1) / Columns;
            float w = Columns * Cell + Pad * 2f, h = rows * Cell + Head + Foot + Pad * 0.5f;

            // To the right of the coin, or to its left where the screen ends.
            Vector2 at = root.rect.size * 0.5f / Kit.U, room = root.rect.size / Kit.U;
            if (anchorTo != null)
            {
                Rect r = anchorTo.rect;
                Vector2 lo = root.InverseTransformPoint(anchorTo.TransformPoint(r.min));
                Vector2 hi = root.InverseTransformPoint(anchorTo.TransformPoint(r.max));
                lo = (lo - root.rect.min) / Kit.U;
                hi = (hi - root.rect.min) / Kit.U;
                at = new Vector2(hi.x + 6f + w < room.x ? hi.x + 6f : lo.x - 6f - w, (lo.y + hi.y) * 0.5f - h * 0.5f);
            }
            var card = Kit.Box(all, "Panel", Mathf.Clamp(at.x, 8f, room.x - w - 8f), Mathf.Clamp(at.y, 8f, room.y - h - 8f), w, h);
            Kit.Card(card, ray: true);
            Kit.Text(card, "Title", w * 0.5f, h - Head * 0.5f - 3f, MenuStage.Sentence(Loc.T("PLAYER COLOUR")), 16f,
                Ink.Accent, Face.Title, Side.Centre, w - 20f).Shrink();
            _name = Kit.Text(card, "ColorName", w * 0.5f, Foot * 0.5f + 4f, "", 14f, Ink.Dim, Face.Text, Side.Centre, w - 20f);
            Tell(_current);

            for (int i = 0; i < count; i++)
                Swatch(card, i, Pad + (i % Columns + 0.5f) * Cell, h - Head - (i / Columns + 0.5f) * Cell,
                    i != _current && isTaken != null && isTaken(i));
        }

        private void Swatch(RectTransform card, int index, float x, float y, bool taken)
        {
            bool mine = index == _current;
            var ring = Kit.Middle(card, "Swatch" + index, mine ? "coin_1" : taken ? "coin_2" : "coin_0", x, y, 1f, ray: true);
            var fill = Kit.Piece(ring.transform, "Fill", "disc");
            var c = FactionColors.ColorPool[index];
            c.a = taken ? 0.30f : 1f;
            fill.color = Kit.Seen(c);
            var fr = fill.rectTransform;
            fr.anchorMin = fr.anchorMax = fr.pivot = new Vector2(0.5f, 0.5f);
            fr.sizeDelta = Vector2.one * (34f * Kit.U);
            var relay = UITooltip.Relay(ring.gameObject);
            if (taken)
            {
                var cross = Kit.Text(ring.transform, "Taken", 0f, 0f, "\u00d7", 26f, Ink.Dim, Face.Text, Side.Centre);
                var xr = cross.rectTransform;
                xr.anchorMin = xr.anchorMax = new Vector2(0.5f, 0.5f);
                xr.anchoredPosition = Vector2.zero;
                relay.OnEnter = () => _name.text = Loc.T("Somebody has this one.");
                relay.OnExit = () => Tell(_current);
                return;
            }
            var b = ring.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            b.targetGraphic = ring;
            b.onClick.AddListener(() => { var pick = _onPick; Close(); pick?.Invoke(index); });
            relay.OnEnter = () => { ring.rectTransform.localScale = Vector3.one * 1.12f; Tell(index); };
            relay.OnExit = () => { ring.rectTransform.localScale = Vector3.one; Tell(_current); };
        }

        private void Tell(int index)
            => _name.text = Loc.T(FactionColors.ColorNames[Mathf.Clamp(index, 0, FactionColors.ColorCount - 1)]);

        private void Update()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private void Close()
        {
            _closedAt = Time.frameCount;
            if (_open == this) _open = null;
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_open == this) _open = null;
        }
    }
}
