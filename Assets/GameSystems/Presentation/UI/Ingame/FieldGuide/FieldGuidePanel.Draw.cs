// FieldGuidePanel.Draw.cs
// How the parts of a page are laid out, from its upper edge down. Every text says
// how tall it is once it is set, so a page fits its words in either language, and
// what is taller than the window scrolls.
//
// Pages are to be read, so nothing on them looks like something to press: no
// sunk fields but the keys of the keyboard.

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class FieldGuidePanel
    {
        private const float Deep = 4000f;                      // the body's own height: y counts down from its upper edge
        private const float Body = 18f, HeadSize = 21f, Between = 34f;
        private const float Disc = 50f, FigureW = 500f;

        private static float Y(float down) => Deep - down;

        private void Draw(GuidePage page)
        {
            if (_body != null)
            {
                _body.gameObject.SetActive(false);
                Destroy(_body.gameObject);
            }
            _body = Kit.Rect(_content, "Body");
            _body.anchorMin = _body.anchorMax = _body.pivot = new Vector2(0f, 1f);
            _body.anchoredPosition = Vector2.zero;
            _body.sizeDelta = new Vector2(PageW, Deep) * Kit.U;
            _content.anchoredPosition = Vector2.zero;

            Kit.Text(_body, "Title", 0f, Y(20f), page.Title, 29f, Ink.Accent, Face.Title, Side.Left, PageW).Shrink();
            float y = Words(page.Lede, 0f, 49f, PageW, 19f, Ink.Dim) + 27f;
            foreach (var part in page.Parts)
            {
                y = part.Kind switch
                {
                    GuideKind.Tiles => Tiles(part, y, false),
                    GuideKind.Steps => Tiles(part, y, true),
                    GuideKind.Points => Points(part.Items, part.Columns, 0f, PageW, y),
                    GuideKind.Keys => Keys(part, y),
                    GuideKind.Wheel => Beside(part, y, Wheel),
                    GuideKind.Meter => Beside(part, y, Meter),
                    GuideKind.HeroBar => Beside(part, y, HeroBar),
                    GuideKind.Columns => Columns(part, y),
                    _ => Note(part.Text, y),
                } + Between;
            }
            Kit.Tall(_content, y - Between + 8f);
        }

        // ── words ──

        /// <summary>A paragraph from height y down; gives back where it ends.</summary>
        private float Words(string text, float x, float y, float w, float size, Ink ink)
            => string.IsNullOrEmpty(text) ? y : y + Set(text, x, y, w, size, ink, out _);

        /// <summary>Sets a paragraph and gives back how tall it is.</summary>
        private float Set(string text, float x, float y, float w, float size, Ink ink, out TMP_Text t)
        {
            t = Kit.Paragraph(_body, "Text", x, Y(y), w, size * 1.5f, text, size, ink);
            t.lineSpacing = 4f;
            float h = Kit.HeightOf(t, text, w);
            t.rectTransform.sizeDelta = new Vector2(w, h + 2f) * Kit.U;
            return h;
        }

        private void Hair(float x, float y, float w, float alpha = 0.32f)
        {
            var line = Kit.Flat(_body, "Hair", Color.white);
            line.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, alpha);
            Kit.Place(line.rectTransform, x, Y(y), w, 1f);
        }

        /// <summary>What stands before a heading, its middle at x, y: a picture of the
        /// game's own, a piece of the look, a number or a pictogram in a round.</summary>
        private void Sign(GuideItem it, float x, float y, float size, int number = 0)
        {
            if (it.Picture != null)
            {
                var img = Kit.Flat(_body, "Picture", Color.white);
                img.preserveAspect = true;
                img.sprite = it.Picture;
                size *= 1.3f * FieldGuidePages.Closer(it.Picture);
                Kit.PlaceMiddle(img.rectTransform, x, Y(y), size, size);
                return;
            }
            if (it.Piece != null) { Kit.Middle(_body, "Piece", it.Piece, x, Y(y), size / 48f); return; }
            Kit.Middle(_body, "Round", "round_dark_0", x, Y(y), size / 48f);
            if (number > 0) Kit.Text(_body, "Number", x, Y(y), number.ToString(), size * 0.46f, Ink.Accent, Face.Bold, Side.Centre);
            else if (it.Icon != null) Kit.Icon(_body, "Icon", it.Icon, x, Y(y), size * 0.56f);
        }

        // ── parts ──

        /// <summary>Entries side by side, each a heading with its sign and what there is to
        /// say; as steps they are numbered and an arrow leads from one to the next.</summary>
        private float Tiles(GuidePart p, float y, bool steps)
        {
            int cols = Mathf.Max(1, p.Columns);
            float gap = steps ? 46f : 34f, w = (PageW - gap * (cols - 1)) / cols;
            for (int i = 0; i < p.Items.Length; i += cols)
            {
                float end = y;
                for (int c = 0; c < cols && i + c < p.Items.Length; c++)
                {
                    float x = c * (w + gap);
                    end = Mathf.Max(end, Tile(p.Items[i + c], x, y, w, steps ? i + c + 1 : 0));
                    if (!steps || c == 0) continue;
                    var arrow = Kit.Middle(_body, "Then", "arrow", x - gap * 0.5f, Y(y + 15f + Disc * 0.5f), 1.15f);
                    arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);
                }
                y = end + 28f;
            }
            return y - 28f;
        }

        private float Tile(GuideItem it, float x, float y, float w, int number)
        {
            Hair(x, y, w);
            if (it.Picture != null)      // a building is worth seeing: large, and its name under it
            {
                const float wide = 172f;
                Sign(it, x + wide * 0.5f - 6f, y + 14f + wide * 0.5f, wide / 1.3f);
                float under = y + wide + 32f;
                Kit.Text(_body, "Head", x, Y(under), it.Head, HeadSize, Ink.Text, Face.Bold, Side.Left, w).Shrink();
                return Words(it.Text, x, under + 18f, w, Body, Ink.Text);
            }
            float cy = y + 15f + Disc * 0.5f, hx = x + Disc + 14f, room = w - Disc - 14f;
            Sign(it, x + Disc * 0.5f, cy, Disc, number);
            bool two = !string.IsNullOrEmpty(it.Sub);
            Kit.Text(_body, "Head", hx, Y(cy - (two ? 11f : 0f)), it.Head, HeadSize, Ink.Text, Face.Bold, Side.Left, room).Shrink();
            if (two) Kit.Text(_body, "Sub", hx, Y(cy + 14f), it.Sub, 16.5f, Ink.Accent, Face.Text, Side.Left, room).Shrink();
            return Words(it.Text, x, cy + Disc * 0.5f + 11f, w, Body, Ink.Text);
        }

        /// <summary>Shorter entries, a small sign before each.</summary>
        private float Points(GuideItem[] items, int cols, float x0, float width, float y)
        {
            const float gap = 40f;
            float w = (width - gap * (cols - 1)) / cols;
            for (int i = 0; i < items.Length; i += cols)
            {
                float end = y;
                for (int c = 0; c < cols && i + c < items.Length; c++)
                {
                    var it = items[i + c];
                    bool face = it.Picture != null || !string.IsNullOrEmpty(it.Sub);      // somebody, or something, by name
                    float x = x0 + c * (w + gap), sign = face ? 84f : 32f, tx = x + sign + (face ? 20f : 14f), tw = w - (tx - x);
                    if (face) Sign(it, x + sign * 0.5f, y + 46f, it.Picture != null ? sign : sign * 0.8f);
                    else if (it.Icon != null) Kit.Icon(_body, "Icon", it.Icon, x + sign * 0.5f, Y(y + 14f), 28f);
                    Kit.Text(_body, "Head", tx, Y(y + 13f), it.Head, face ? HeadSize : 19.5f, Ink.Text, Face.Bold, Side.Left, tw).Shrink();
                    float at = y + 28f;
                    if (!string.IsNullOrEmpty(it.Sub))
                    {
                        Kit.Text(_body, "Sub", tx, Y(at + 10f), it.Sub, 18f, Ink.Accent, Face.Bold, Side.Left, tw).Shrink();
                        at += 25f;
                    }
                    end = Mathf.Max(end, Mathf.Max(Words(it.Text, tx, at, tw, Body, Ink.Dim), face ? y + 108f : 0f));
                }
                y = end + 24f;
            }
            return y - 24f;
        }

        /// <summary>What to press, and what it does; the first half of the lines on the left.</summary>
        private float Keys(GuidePart p, float y)
        {
            int cols = Mathf.Max(1, p.Columns), rows = (p.Items.Length + cols - 1) / cols;
            const float gap = 44f, high = 32f, least = 51f;
            float w = (PageW - gap * (cols - 1)) / cols, end = y;
            for (int c = 0; c < cols; c++)
            {
                float x = c * (w + gap), at = y, keys = 0f;
                var caps = new RectTransform[rows][];
                for (int r = 0; r < rows && c * rows + r < p.Items.Length; r++)
                {
                    var names = p.Items[c * rows + r].Keys;
                    caps[r] = new RectTransform[names.Length];
                    float kx = 0f;
                    for (int k = 0; k < names.Length; k++)
                    {
                        var cap = Kit.Box(_body, "Key", x + kx, 0f, 10f, high);
                        Kit.Tray(cap);
                        var t = Kit.Text(cap, "Name", 0f, high * 0.5f, names[k], 16.5f, Ink.Accent, Face.Bold);
                        float wide = Mathf.Max(high, t.GetPreferredValues().x / Kit.U + 20f);
                        cap.sizeDelta = new Vector2(wide, high) * Kit.U;
                        t.alignment = TextAlignmentOptions.Center;
                        Kit.Place(t.rectTransform, 0f, 0f, wide, high);
                        caps[r][k] = cap;
                        kx += wide + 7f;
                    }
                    keys = Mathf.Max(keys, kx);
                }
                for (int r = 0; r < rows && caps[r] != null; r++)
                {
                    // The words stand level with their keys, one line or three.
                    float tx = x + keys + 12f, h = Set(p.Items[c * rows + r].Text, tx, at, w - keys - 12f, Body, Ink.Text, out var said);
                    float tall = Mathf.Max(least, h + 18f), mid = at + tall * 0.5f;
                    said.rectTransform.anchoredPosition = new Vector2(tx, Y(mid - h * 0.5f)) * Kit.U;
                    foreach (var cap in caps[r])
                        cap.anchoredPosition = new Vector2(cap.anchoredPosition.x, Y(mid + high * 0.5f) * Kit.U);
                    at += tall;
                    if (r + 1 < rows && caps[r + 1] != null) Hair(x, at, w, 0.14f);
                }
                end = Mathf.Max(end, at);
            }
            return end;
        }

        /// <summary>A sentence apart, for what should be remembered.</summary>
        private float Note(string text, float y)
        {
            float end = Words(text, 20f, y + 4f, PageW - 24f, 19f, Ink.Text) + 4f;
            var edge = Kit.Flat(_body, "Edge", Color.white);
            edge.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0.85f);
            Kit.Place(edge.rectTransform, 2f, Y(end), 3f, end - y);
            return end;
        }

        // ── parts with a figure ──

        /// <summary>A figure on the left, and what there is to say about it on the right.</summary>
        private float Beside(GuidePart p, float y, System.Func<float, float> figure)
        {
            float low = figure(y);
            const float gap = 54f;
            return Mathf.Max(low, Points(p.Items, 1, FigureW + gap, PageW - FigureW - gap, y + 4f));
        }

        private float Wheel(float y)
        {
            // Spears on top, riders on the left, archers on the right.
            var at = new[] { new Vector2(250f, 84f), new Vector2(90f, 324f), new Vector2(410f, 324f) };
            var who = new[] { ("Alanthor_Spearman", "Spears"), ("Alanthor_Outrider", "Riders"), ("Alanthor_Archer", "Archers") };
            for (int i = 0; i < 3; i++)
            {
                Vector2 a = at[i], b = at[(i + 1) % 3], d = (b - a).normalized;
                Arrow(a + d * 112f + new Vector2(0f, y), b - d * 112f + new Vector2(0f, y));
            }
            for (int i = 0; i < 3; i++)
            {
                var img = Kit.Flat(_body, "Soldier", Color.white);
                img.preserveAspect = true;
                img.sprite = FieldGuidePages.UnitPicture(who[i].Item1, 1);
                img.enabled = img.sprite != null;
                float size = 160f * FieldGuidePages.Closer(img.sprite);
                Kit.PlaceMiddle(img.rectTransform, at[i].x, Y(y + at[i].y), size, size);
                Kit.Text(_body, "Name", at[i].x, Y(y + at[i].y + 96f), Loc.T(who[i].Item2), 19.5f, Ink.Text, Face.Bold, Side.Centre);
            }
            Kit.Text(_body, "How", FigureW * 0.5f, Y(y + 456f), Loc.T("Each arrow points at the one who loses."), 17f, Ink.Dim, Face.Text, Side.Centre);
            return y + 468f;
        }

        private void Arrow(Vector2 from, Vector2 to)
        {
            float long_ = Vector2.Distance(from, to), turn = -Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg;
            var line = Kit.Flat(_body, "Line", Color.white);
            line.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0.75f);
            var rt = line.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(from.x, Y(from.y)) * Kit.U;
            rt.sizeDelta = new Vector2(long_ - 6f, 2.5f) * Kit.U;
            rt.localEulerAngles = new Vector3(0f, 0f, turn);
            var head = Kit.Middle(_body, "Point", "arrow", to.x, Y(to.y), 1.25f);
            head.rectTransform.localEulerAngles = new Vector3(0f, 0f, turn + 90f);
        }

        private static Color Own => FactionColors.Get(GameSettings.ViewFactionOrLocal);

        private float Meter(float y)
        {
            Kit.Text(_body, "Name", 0f, Y(y + 12f), Loc.T("Every territory has a meter"), 19.5f, Ink.Text, Face.Bold, Side.Left, FigureW).Shrink();
            var bar = Kit.Bar(_body, "Meter", 0f, Y(y + 48f), FigureW, 17f, Own, Own);
            bar.Value = 0.66f;
            Kit.Text(_body, "None", 0f, Y(y + 75f), Loc.T("Empty: it changes hands"), 17f, Ink.Dim, Face.Text, Side.Left, FigureW * 0.48f).Shrink();
            Kit.Text(_body, "Full", FigureW, Y(y + 75f), Loc.T("Full: it is yours"), 17f, Ink.Dim, Face.Text, Side.Right, FigureW * 0.48f).Shrink();
            float at = y + 114f;
            at = Said("growth", Loc.T("Your soldiers alone: it rises, and faster with more of them."), at);
            at = Said("battle", Loc.T("Two armies: the stronger one pushes it its own way."), at);
            return Said("sandglass_1", Loc.T("Nobody: it stays as it is, unless the curse holds two nodes there."), at) - 16f;
        }

        /// <summary>A line under a figure, with its sign.</summary>
        private float Said(string icon, string text, float y)
        {
            Kit.Icon(_body, "Icon", icon, 15f, Y(y + 12f), 27f);
            return Mathf.Max(y + 26f, Words(text, 46f, y + 1f, FigureW - 46f, Body, Ink.Text)) + 16f;
        }

        private float HeroBar(float y)
        {
            Kit.Text(_body, "Name", 0f, Y(y + 12f), Loc.T("Every hero wears this bar, and everyone can read it"), 19.5f, Ink.Text, Face.Bold, Side.Left, FigureW).Shrink();
            float cy = y + 82f;
            var health = Kit.Bar(_body, "Health", 58f, Y(cy - 9f), 402f, 22f, Own, Own);
            health.Value = 0.74f;
            Kit.Bar(_body, "Experience", 54f, Y(cy + 14f), 390f, 9f, Color.white, Color.white).Tint(Ink.Accent).Value = 0.46f;
            Kit.Middle(_body, "Coin", "round_dark_0", 40f, Y(cy), 1.45f);
            Kit.Text(_body, "Level", 40f, Y(cy), "7", 32f, Ink.Text, Face.Bold, Side.Centre);
            float at = y + 148f;
            at = Said("crown_2", Loc.T("The coin: its level."), at);
            at = Said("heart_1", Loc.T("The thick bar: its health, in its owner's colour."), at);
            return Said("growth", Loc.T("The thin one: the way to its next level."), at) - 16f;
        }

        // ── the tech tree ──

        /// <summary>A name with its middle at y; a long one takes two lines.</summary>
        private void Name(string text, float x, float y, float w, float h, float size, Face face)
        {
            var t = Kit.Text(_body, "Name", x, Y(y), text, size, Ink.Text, face, Side.Left, w);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.rectTransform.sizeDelta = new Vector2(w, h) * Kit.U;
            t.Shrink(0.78f);
        }

        private float Columns(GuidePart p, float y)
        {
            int n = p.Tree.Count;
            const float gap = 26f;
            float w = Mathf.Min(270f, (PageW - gap * (n - 1)) / n), end = y;
            for (int i = 0; i < n; i++)
            {
                var col = p.Tree[i];
                float x = i * (w + gap), at = y + 82f;
                Hair(x, y, w);
                if (col.Picture != null) Sign(new GuideItem { Picture = col.Picture }, x + 32f, y + 42f, 50f);
                float left = col.Picture != null ? 70f : 0f;
                Name(col.Head, x + left, y + 42f, w - left, 58f, HeadSize, Face.Bold);
                foreach (var line in col.Lines)
                {
                    if (line.Head)
                    {
                        at += at > y + 82f ? 10f : 0f;
                        Kit.Text(_body, "Level", x, Y(at + 9f), line.Text, 15f, Ink.Accent, Face.Bold, Side.Left, w).Shrink();
                        at += 24f;
                    }
                    else if (line.Picture != null)
                    {
                        Sign(new GuideItem { Picture = line.Picture }, x + 25f, at + 25f, 40f);
                        Name(line.Text, x + 60f, at + 25f, w - 60f, 46f, 17f, Face.Text);
                        at += 54f;
                    }
                    else
                    {
                        Kit.Text(_body, "Line", x, Y(at + 9f), line.Text, 16f, Ink.Text, Face.Text, Side.Left, w).Shrink();
                        at += 23.5f;
                    }
                }
                end = Mathf.Max(end, at);
            }
            return end;
        }
    }
}
