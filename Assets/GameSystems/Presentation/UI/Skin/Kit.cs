// Kit.cs
// Building with the pieces of a look. Everything is placed in screen points: a
// 1920 x 1080 screen, x to the right, y UP from its lower left corner - the same
// numbers the pieces were drawn with (tools/ui_skins/geo.py). The canvas counts
// twice as many, so a piece drawn at double size lies on it one to one.

using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Skin
{
    public enum Side : byte { Left, Centre, Right }

    public static partial class Kit
    {
        /// <summary>Canvas units in a screen point.</summary>
        public const float U = 2f;
        public const float ScreenW = 1920f, ScreenH = 1080f;

        // The windows' clear margin round their edge, in points (tools/ui_skins/look.py).
        private const float WinPad = 26f, TipPad = 14f, TrayPad = 4f, BtnPad = 8f, PillPad = 6f, FieldPad = 5f, BarPad = 3f;

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(Transform parent, string name)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>A whole 1920 x 1080 screen hung from one corner of the real one
        /// (0/0 lower left, 1/1 upper right): its children keep their distance to
        /// that corner on every monitor.</summary>
        public static RectTransform Stage(Transform parent, string name, float cornerX, float cornerY)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(cornerX, cornerY);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(ScreenW, ScreenH) * U;
            return rt;
        }

        /// <summary>Puts a rect at x, y (its lower left corner), w x h points, inside a parent
        /// whose own lower left corner is ox, oy.</summary>
        public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y) * U;
            rt.sizeDelta = new Vector2(w, h) * U;
            return rt;
        }

        public static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
            => Place(Rect(parent, name), x, y, w, h);

        /// <summary>Puts the middle of a rect at x, y and lets it grow and shrink from there.</summary>
        public static RectTransform PlaceMiddle(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y) * U;
            rt.sizeDelta = new Vector2(w, h) * U;
            return rt;
        }

        // ── pictures ──

        public static Image Flat(Transform parent, string name, Color color, bool ray = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = Seen(color);
            img.raycastTarget = ray;
            return img;
        }

        // The game blends in linear light. The looks were drawn, and the alphas in this
        // code chosen, by eye on pictures blended in the screen's own values. In the game
        // the same alpha of black darkens less, and the same alpha of gold glows far more.

        /// <summary>The colour with the alpha that looks in the game as this one does on a
        /// drawing: a dark one as if it lay on the world, a light one on a panel. Every
        /// half-clear colour of the interface goes through here; tools/ui_skins/pack.py has
        /// done the same to the pieces.</summary>
        public static Color Seen(Color c)
        {
            if (c.a <= 0f || c.a >= 1f || QualitySettings.activeColorSpace != ColorSpace.Linear) return c;
            float light = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            float t = Mathf.SmoothStep(0f, 1f, (light - 0.16f) / 0.2f);
            c.a = Mathf.Lerp(Share(light, 0.5f, c.a), Share(light, 0.07f, c.a), t);
            return c;
        }

        /// <summary>The same for the alpha of a whole group, or of an icon that is dimmed.</summary>
        public static float Seen(float alpha) => Seen(new Color(1f, 1f, 1f, alpha)).a;

        private static float Share(float light, float ground, float alpha)
        {
            float under = Mathf.GammaToLinearSpace(ground), most = Mathf.GammaToLinearSpace(light) - under;
            if (Mathf.Abs(most) < 0.002f) return alpha;
            return Mathf.Clamp01((Mathf.GammaToLinearSpace(ground + (light - ground) * alpha) - under) / most);
        }

        /// <summary>A piece of the look, by name.</summary>
        public static Image Piece(Transform parent, string name, string piece, bool ray = false)
        {
            var img = Flat(parent, name, Color.white, ray);
            img.gameObject.AddComponent<SkinImage>().Show(piece);
            return img;
        }

        /// <summary>A piece at its own size, its lower left corner at x, y.</summary>
        public static Image At(Transform parent, string name, string piece, float x, float y, bool ray = false)
        {
            var img = Piece(parent, name, piece, ray);
            var s = img.sprite != null ? img.sprite.rect.size / U : Vector2.one;
            Place(img.rectTransform, x, y, s.x, s.y);
            return img;
        }

        /// <summary>A piece at k times its own size, its middle at x, y.</summary>
        public static Image Middle(Transform parent, string name, string piece, float x, float y, float k = 1f, bool ray = false)
        {
            var img = Piece(parent, name, piece, ray);
            var s = img.sprite != null ? img.sprite.rect.size / U : Vector2.one;
            PlaceMiddle(img.rectTransform, x, y, s.x * k, s.y * k);
            return img;
        }

        /// <summary>A pictogram in the look's metal, its middle at x, y.</summary>
        public static Image Icon(Transform parent, string name, string icon, float x, float y, float size)
        {
            var img = Flat(parent, name, Color.white);
            img.preserveAspect = true;
            if (icon != null) img.gameObject.AddComponent<SkinImage>().Show(icon, true);
            PlaceMiddle(img.rectTransform, x, y, size, size);
            return img;
        }

        /// <summary>A white shape (a ring, a lozenge, a dot) in one of the look's colours.</summary>
        public static Image Shape(Transform parent, string name, string piece, Ink ink, float x, float y, float w, float h, float alpha = 1f)
        {
            var img = Piece(parent, name, piece);
            PlaceMiddle(img.rectTransform, x, y, w, h);
            img.gameObject.AddComponent<SkinTint>().Set(ink, alpha);
            return img;
        }

        private static Image Nine(Transform parent, string name, string piece, float pad, bool ray, bool tiled = false)
        {
            var img = Piece(parent, name, piece, ray);
            img.type = tiled ? Image.Type.Tiled : Image.Type.Sliced;
            img.fillCenter = true;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-pad, -pad) * U;
            rt.offsetMax = new Vector2(pad, pad) * U;
            return img;
        }

        /// <summary>The window: edge, the player's line in it, its pattern. Fills its
        /// parent; the points on its corners stand above it.</summary>
        public static Image Window(RectTransform root, bool pattern = true)
        {
            var img = Nine(root, "Window", "win", WinPad, false, true);
            NoLayout(img.gameObject);
            if (pattern)
            {
                var p = Piece(root, "Pattern", "pat");
                p.preserveAspect = true;
                p.color = Seen(new Color(1f, 1f, 1f, 0.55f));
                var pr = p.rectTransform;
                pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
                pr.offsetMin = new Vector2(14f, 14f) * U; pr.offsetMax = new Vector2(-14f, -14f) * U;
                NoLayout(p.gameObject);
            }
            var line = Nine(root, "PlayerLine", "win_pl", WinPad, false, true);
            line.fillCenter = false;
            line.gameObject.AddComponent<SkinTint>().Player();
            NoLayout(line.gameObject);
            // What catches the mouse is the window itself, not its shadow.
            var hit = Flat(root, "Hit", Color.clear, ray: true);
            var hr = hit.rectTransform;
            hr.anchorMin = Vector2.zero; hr.anchorMax = Vector2.one; hr.offsetMin = hr.offsetMax = Vector2.zero;
            hr.SetAsFirstSibling();
            NoLayout(hit.gameObject);
            return img;
        }

        /// <summary>The quiet frame of a hint or a notice.</summary>
        public static Image Card(RectTransform root, bool ray = false)
        {
            var img = Nine(root, "Card", "tip", TipPad, ray);
            NoLayout(img.gameObject);
            return img;
        }

        /// <summary>A sunk field: what lies in it can be pressed.</summary>
        public static Image Tray(RectTransform root, bool ray = false)
        {
            var img = Nine(root, "Tray", "tray", TrayPad, ray);
            NoLayout(img.gameObject);
            return img;
        }

        /// <summary>The box one writes in, over the whole of a rect; catches the mouse.</summary>
        public static Image Field(RectTransform root) => Nine(root, "Field", "field_0", FieldPad, true);

        /// <summary>The groove a bar runs in, over the whole of a rect; catches the mouse.</summary>
        public static Image Groove(RectTransform root) => Nine(root, "Groove", "bar", BarPad, true);

        public static void NoLayout(GameObject go)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
        }

        /// <summary>A line with its two end pieces.</summary>
        public static Image Rule(Transform parent, float x0, float x1, float y)
        {
            var img = Piece(parent, "Rule", "rule");
            img.type = Image.Type.Sliced;
            Place(img.rectTransform, x0 - 5f, y - 6f, x1 - x0 + 10f, 12f);
            return img;
        }

        public static Image Stile(Transform parent, float x, float y0, float y1)
        {
            var img = Piece(parent, "Stile", "vrule");
            img.type = Image.Type.Sliced;
            Place(img.rectTransform, x - 7f, y0 - 6f, 14f, y1 - y0 + 12f);
            return img;
        }

        // ── words ──

        /// <summary>A line of text whose middle is at height y; x is its left end, its middle or
        /// its right end. w is the room it has (0: as much as it needs).</summary>
        public static TMP_Text Text(Transform parent, string name, float x, float y, string text, float size,
            Ink ink = Ink.Text, Face face = Face.Text, Side side = Side.Left, float w = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            t.raycastTarget = false;
            t.richText = true;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = w > 0f ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
            t.fontSize = size * U;
            go.AddComponent<SkinText>().Set(face, ink, size * U);
            t.alignment = side == Side.Left ? TextAlignmentOptions.Left
                : side == Side.Right ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
            t.text = text ?? "";
            float room = w > 0f ? w : 400f, h = size * 1.5f;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(side == Side.Left ? 0f : side == Side.Right ? 1f : 0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y) * U;
            rt.sizeDelta = new Vector2(room, h) * U;
            return t;
        }

        /// <summary>Lets a label shrink a little rather than lose its end.</summary>
        public static TMP_Text Shrink(this TMP_Text t, float share = 0.72f)
        {
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = t.fontSize * share;
            return t;
        }

        /// <summary>Letters that float over the world on a canvas of screen pixels: the
        /// bold face with a dark edge, as large to the eye on every screen. Their
        /// owner sets position, words and colour.</summary>
        public static TMP_Text Floating(Transform canvas, string name, float size)
        {
            float px = size * Screen.height / 1080f;
            var t = Text(canvas, name, 0f, 0f, "", size, Ink.Free, Face.Bold, Side.Centre);
            t.fontSize = px;
            t.rectTransform.sizeDelta = new Vector2(20f, 1.5f) * px;
            return t.Halo();
        }

        /// <summary>For figures that stand on the world or over a picture: a dark edge
        /// round the letters (SkinText.Halo).</summary>
        public static TMP_Text Halo(this TMP_Text t, float width = 0.22f)
        {
            if (t.TryGetComponent(out SkinText s)) s.Halo(width);
            return t;
        }

        public static TMP_Text Paragraph(Transform parent, string name, float x, float top, float w, float h, string text,
            float size, Ink ink = Ink.Text, Face face = Face.Text)
        {
            var t = Text(parent, name, x, top, text, size, ink, face, Side.Left, w);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.rectTransform.pivot = new Vector2(0f, 1f);
            t.rectTransform.sizeDelta = new Vector2(w, h) * U;
            return t;
        }

        /// <summary>How tall a text stands when it is w wide, in points.</summary>
        public static float HeightOf(TMP_Text t, string text, float w)
            => t.GetPreferredValues(text, w * U, 100000f).y / U;

        // ── things to press ──

        /// <summary>A field of the look that can be pressed: a cell, a segment, a round, a coin.
        /// kind_0 at rest, kind_1 under the pointer, kind_2 when it cannot be used.</summary>
        public static SkinButton Press(Transform parent, string name, string kind, float x, float y, float k, System.Action click)
        {
            var img = Middle(parent, name, kind + "_0", x, y, k, ray: true);
            // The shadow round a piece does not catch the mouse.
            var pad = img.rectTransform.sizeDelta * 0.08f;
            img.raycastPadding = new Vector4(pad.x, pad.y, pad.x, pad.y);
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            b.targetGraphic = img;
            if (click != null) b.onClick.AddListener(() => click());
            return img.gameObject.AddComponent<SkinButton>().Bind(kind, 0, 1, 1, 2);
        }

        /// <summary>
        /// A small picture that can be pressed and has no button round it: the
        /// cross that closes, the way to the Temple. The mouse finds a round
        /// place a little larger than the picture, which grows under it.
        /// </summary>
        public static GameObject Touch(Transform parent, string name, Graphic picture, float x, float y, float size,
            System.Action click)
        {
            var hit = Middle(parent, name, "disc", x, y, ray: true);
            PlaceMiddle(hit.rectTransform, x, y, size, size);
            hit.color = Color.clear;
            var relay = TheWaningBorder.UI.Ingame.UITooltip.Relay(hit.gameObject);
            relay.OnLeftClick = click;
            if (picture != null)
            {
                relay.OnEnter = () => picture.rectTransform.localScale = Vector3.one * 1.18f;
                relay.OnExit = () => picture.rectTransform.localScale = Vector3.one;
            }
            return hit.gameObject;
        }

        /// <summary>The cross that closes a window.</summary>
        public static GameObject Close(Transform parent, float x, float y, float size, System.Action click)
        {
            var cross = Text(parent, "Cross", x, y, "\u00d7", size, Ink.Accent, Face.Text, Side.Centre, 0f);
            return Touch(parent, "Close", cross, x, y, size * 1.5f, click);
        }

        /// <summary>A dial that empties as time runs out: a disc cut like a pie
        /// from the top. Its fillAmount is the share still to wait.</summary>
        public static Image Dial(Transform parent, string name, string piece, float x, float y, float size, Color color)
        {
            var img = Piece(parent, name, piece);
            PlaceMiddle(img.rectTransform, x, y, size, size);
            img.color = Seen(color);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Radial360;
            img.fillOrigin = (int)Image.Origin360.Top;
            img.fillClockwise = false;
            img.fillAmount = 0f;
            return img;
        }

        /// <summary>A button with words on it. kind: btn, main (the one to press) or red.</summary>
        public static SkinButton Word(Transform parent, string name, string text, float x, float y, float w, float h,
            System.Action click, string kind = "btn", float size = 18f)
        {
            var rt = Box(parent, name, x, y, w, h);
            return Word(rt, text, click, kind, size);
        }

        public static SkinButton Word(RectTransform rt, string text, System.Action click, string kind = "btn", float size = 18f)
        {
            bool pill = kind == "pill";
            var img = Nine(rt, "Face", kind + "_0", pill ? PillPad : BtnPad, false);
            NoLayout(img.gameObject);
            var hit = rt.gameObject.GetComponent<Image>();
            if (hit == null) hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            b.targetGraphic = hit;
            if (click != null) b.onClick.AddListener(() => click());
            var label = Text(rt, "Label", 0f, 0f, text, size, kind == "red" ? Ink.Text : Ink.Accent, Face.Bold, Side.Centre);
            var lr = label.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
            lr.pivot = new Vector2(0.5f, 0.5f);
            lr.offsetMin = new Vector2(10f, 0f) * U; lr.offsetMax = new Vector2(-10f, 0f) * U;
            label.Shrink();
            var sb = rt.gameObject.AddComponent<SkinButton>();
            sb.Label = label;
            sb.Icon = null;
            return pill ? sb.Bind(kind, 0, 1, 1, 2, img.GetComponent<SkinImage>())
                        : sb.Bind(kind, 0, 1, 2, 3, img.GetComponent<SkinImage>());
        }

        /// <summary>A track and what fills it, w x h points, its left end at x, its middle at y.</summary>
        public static SkinBar Bar(Transform parent, string name, float x, float y, float w, float h, Color from, Color to)
        {
            var rt = Box(parent, name, x, y - h * 0.5f, w, h);
            var back = Nine(rt, "Back", "bar", BarPad, false);
            back.pixelsPerUnitMultiplier = Mathf.Max(1f, 8f / h);
            var bar = rt.gameObject.AddComponent<SkinBar>();
            bar.Bind(rt, w);
            bar.Colour(from, to);
            return bar;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }

        public static void SetActive(Component c, bool on)
        {
            if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }
    }
}
