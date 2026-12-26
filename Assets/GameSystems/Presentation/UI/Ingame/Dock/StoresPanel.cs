// StoresPanel.cs
// The left end of the dock: the people (and who among them stands idle), then
// what is in store and what comes in a minute. Read only, but for the idle
// button. GameUIManager writes the numbers four times a second; the rows keep
// their old names (Housing, Supplies, Iron, Veilstone, Religion), because the
// tutorial finds and hides them by name.

using TMPro;
using UnityEngine;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class StoresPanel : MonoBehaviour
    {
        public sealed class Row
        {
            public RectTransform Root;
            public TMP_Text Amount, Rate;
            public SkinText AmountInk, RateInk;
        }

        public TMP_Text Housing { get; private set; }
        public SkinText HousingInk { get; private set; }
        public Row Supplies { get; private set; }
        public Row Iron { get; private set; }
        public Row Veilstone { get; private set; }
        public Row Religion { get; private set; }
        public RectTransform HousingRow { get; private set; }

        public void Build(System.Func<string> housingTip, System.Func<string, string> tip)
        {
            HousingRow = Kit.Box(transform, "Housing", 14f, 188f, 106f, 50f);
            Kit.Icon(HousingRow, "icon", "home", 18f, 36f, 21f);
            Housing = Kit.Text(HousingRow, "amount", 35f, 36f, "", 20f, Ink.Text, Face.Bold, Side.Left, 72f).Shrink();
            HousingInk = Housing.GetComponent<SkinText>();
            Hover(HousingRow, 0f, 24f, 106f, 26f, housingTip);

            Supplies = MakeRow("Supplies", 0, "res_Supplies", 28f, tip);
            Iron = MakeRow("Iron", 1, "res_Iron", 28f, tip);
            Veilstone = MakeRow("Veilstone", 2, "res_Veilstone", 28f, tip);
            Religion = MakeRow("Religion", 3, null, 25f, tip);
            foreach (var n in new[] { "Supplies", "Iron", "Veilstone" })
            {
                var s = UISkins.Piece("res_" + n);
                if (s != null) ResourceIcons.Register(n, s);
            }
        }

        private Row MakeRow(string name, int i, string piece, float size, System.Func<string, string> tip)
        {
            float y = 160f - 41f * i;
            var root = Kit.Box(transform, name, 14f, y - 20f, 106f, 40f);
            if (piece != null)
            {
                var img = Kit.Piece(root, "icon", piece);
                img.preserveAspect = true;
                Kit.PlaceMiddle(img.rectTransform, 19f, 20f, size, size);
            }
            else Kit.Icon(root, "icon", "candle", 19f, 20f, size);
            var row = new Row
            {
                Root = root,
                Amount = Kit.Text(root, "amount", 42f, 28f, "", 20f, Ink.Text, Face.Bold, Side.Left, 64f).Shrink(),
                Rate = Kit.Text(root, "rate", 42f, 10.5f, "", 14.5f, Ink.Good, Face.Text, Side.Left, 64f),
            };
            row.AmountInk = row.Amount.GetComponent<SkinText>();
            row.RateInk = row.Rate.GetComponent<SkinText>();
            Hover(root, 0f, 0f, 106f, 40f, () => tip(name));
            return row;
        }

        private static void Hover(RectTransform row, float x, float y, float w, float h, System.Func<string> tip)
        {
            var hit = Kit.Flat(row, "HoverArea", Color.clear, ray: true);
            Kit.Place(hit.rectTransform, x, y, w, h);
            hit.transform.SetAsFirstSibling();
            UITooltip.Bind(hit.gameObject, tip);
        }

        /// <summary>The number under an amount: what a minute brings or costs.</summary>
        public static void SetRate(Row row, float perMinute, bool fractional = false, bool onlyWhenPositive = false)
        {
            if (row == null) return;
            string text;
            float shown;
            if (fractional && Mathf.Abs(perMinute) < 10f)
            {
                shown = Mathf.Round(perMinute * 10f) / 10f;
                text = shown.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            }
            else
            {
                shown = Mathf.RoundToInt(perMinute);
                text = ((int)shown).ToString();
            }
            if (shown > 0f) text = "+" + text;
            if (onlyWhenPositive && shown <= 0f) text = "";
            if (row.Rate.text != text) row.Rate.text = text;
            row.RateInk.Colour(shown > 0f ? Ink.Good : shown < 0f ? Ink.Bad : Ink.Dim);
        }

        public static void SetAmount(Row row, string text, bool draining)
        {
            if (row == null) return;
            if (row.Amount.text != text) row.Amount.text = text;
            row.AmountInk.Colour(draining ? Ink.Bad : Ink.Text);
        }
    }
}
