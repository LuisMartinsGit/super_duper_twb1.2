// MenuStage.cs
// What every screen of the front end stands on: the picture behind it, which
// moves a little with the pointer, the glimmer that rises out of the valley, and
// a canvas counted in the same points as the match's interface (UI/Skin/Kit.cs).
// A menu's canvas takes no notice of the HUD scale: that is about the match.
//
// A screen is one component on an empty object of its scene. In Awake it asks for
// a stage and builds itself on it; the scene itself holds only that object, the
// camera and the event system. docs/Design/UI_Skins.md

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus
{
    public sealed class MenuStage : MonoBehaviour
    {
        /// <summary>The picture, in Resources: the loading screen shows it too.</summary>
        public const string PicturePath = "UI/southood";

        // The frame every screen after the first keeps to, in points.
        public const float Left = 96f, Right = 1824f, Low = 122f, High = 958f;
        private const float TitleY = 1016f, FootY = 40f, FootH = 52f;

        private const float DriftX = 13f, DriftY = 8f, Overscan = 1.045f, FadeIn = 0.22f;
        private const int Glimmers = 34;

        /// <summary>The whole canvas.</summary>
        public RectTransform Whole { get; private set; }
        /// <summary>1920 x 1080 points in the middle of it, always wholly in sight.</summary>
        public RectTransform Middle { get; private set; }

        /// <summary>What Esc does here.</summary>
        public System.Action Escape;

        private TMP_Text _title, _word;
        private RectTransform _picture;
        private CanvasGroup _group;
        private float _shown, _wordUntil;

        private struct Glimmer
        {
            public RectTransform Rect;
            public Image Image;
            public Color Colour;
            public float X, Y, Rise, Sway, Phase, Life, Age;
        }

        private Glimmer[] _glimmers;

        /// <summary>The stage of a screen. dim: how dark the picture lies behind it, 0 to 1.
        /// order: above 0 for a screen that opens over another.</summary>
        public static MenuStage Raise(GameObject host, float dim, int order = 0)
        {
            UISkins.Use(UISkins.MenuCulture);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            // What was chosen on the screen before is not what Enter presses here.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

            var go = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            go.transform.SetParent(host.transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            Scale(go.GetComponent<CanvasScaler>());

            var stage = go.AddComponent<MenuStage>();
            stage.Whole = (RectTransform)go.transform;
            stage.Set(dim);
            return stage;
        }

        /// <summary>3840 x 2160 units for the shorter side of the screen, whatever its shape.</summary>
        public static void Scale(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Kit.ScreenW, Kit.ScreenH) * Kit.U;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        /// <summary>The picture, filling its parent whatever that one's shape.</summary>
        public static void Picture(RectTransform parent)
        {
            var sprite = Resources.Load<Sprite>(PicturePath);
            if (sprite == null)
            {
                Debug.LogError("[MenuStage] Resources/" + PicturePath + " is missing - the menus have no picture.");
                return;
            }
            var img = Kit.Flat(parent, "Picture", Color.white);
            img.sprite = sprite;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }

        /// <summary>Darkness from one edge of a rect inward: the feet of a picture, the ground under a title.</summary>
        public static void Shade(RectTransform parent, bool top, float h, float alpha)
        {
            var img = Kit.Piece(parent, top ? "ShadeTop" : "ShadeFoot", "shade");
            img.type = Image.Type.Sliced;
            img.gameObject.AddComponent<SkinTint>().Set(Ink.Field, alpha);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            // A little over the edges, where the piece itself thins out.
            rt.sizeDelta = new Vector2(4f, h + 2f) * Kit.U;
            rt.anchoredPosition = new Vector2(0f, top ? 2f : -2f) * Kit.U;
            // The piece is dark at its foot; for the upper edge it stands on its head.
            if (top) rt.localScale = new Vector3(1f, -1f, 1f);
        }

        private void Set(float dim)
        {
            var far = Kit.Fill(Whole, "Far");
            var back = Kit.Flat(far, "Ground", new Color(0.012f, 0.018f, 0.03f), ray: true).rectTransform;
            back.anchorMin = Vector2.zero; back.anchorMax = Vector2.one;
            back.offsetMin = back.offsetMax = Vector2.zero;
            _picture = Kit.Fill(far, "Drift");
            _picture.localScale = Vector3.one * Overscan;
            Picture(_picture);
            Light(far);

            if (dim > 0f)
            {
                var night = Kit.Fill(Whole, "Night");
                var img = night.gameObject.AddComponent<Image>();
                img.raycastTarget = false;
                night.gameObject.AddComponent<SkinTint>().Set(Ink.Field, dim);
                Shade(night, true, 300f, dim * 0.75f);
            }
            Shade(Whole, false, 260f, 0.62f);

            Middle = Kit.Rect(Whole, "Screen");
            Middle.anchorMin = Middle.anchorMax = Middle.pivot = new Vector2(0.5f, 0.5f);
            Middle.sizeDelta = new Vector2(Kit.ScreenW, Kit.ScreenH) * Kit.U;
            _group = Middle.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
        }

        // ── the glimmer ──

        /// <summary>A canvas of its own: it moves every frame, and the screen in front of it must not be
        /// built anew for that.</summary>
        private void Light(RectTransform far)
        {
            var sky = Kit.Fill(far, "Glimmer");
            sky.gameObject.AddComponent<Canvas>();
            _glimmers = new Glimmer[Glimmers];
            for (int i = 0; i < Glimmers; i++)
            {
                var img = Kit.Piece(sky, "Mote", "soft");
                _glimmers[i].Rect = img.rectTransform;
                _glimmers[i].Rect.anchorMin = _glimmers[i].Rect.anchorMax = Vector2.zero;
                _glimmers[i].Image = img;
                Begin(ref _glimmers[i], Random.value);
            }
        }

        private static void Begin(ref Glimmer g, float lived)
        {
            // The crystals' blue on the left of the valley, the sky's violet on its right.
            g.X = Random.value;
            g.Colour = Color.Lerp(new Color(0.52f, 0.86f, 1f), new Color(0.93f, 0.70f, 1f), g.X * 1.2f + Random.Range(-0.25f, 0.25f));
            g.Y = Random.Range(-0.04f, 0.52f);
            g.Rise = Random.Range(0.010f, 0.030f);
            g.Sway = Random.Range(5f, 20f);
            g.Phase = Random.Range(0f, 6.28f);
            g.Life = Random.Range(9f, 19f);
            g.Age = g.Life * lived;
            float size = Random.Range(3.5f, 11f);
            g.Rect.sizeDelta = new Vector2(size, size) * Kit.U;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), now = Time.unscaledTime;
            if (_shown < 1f && _group != null)
            {
                _shown = Mathf.Min(1f, _shown + dt / FadeIn);
                float t = 1f - (1f - _shown) * (1f - _shown);
                _group.alpha = t;
                Middle.anchoredPosition = new Vector2(0f, (t - 1f) * 9f * Kit.U);
            }
            if (_word != null && _wordUntil > 0f && now > _wordUntil)
            {
                _wordUntil = 0f;
                _word.text = "";
            }
            Drift(dt, now);
            if (Escape != null && UnityEngine.Input.GetKeyDown(KeyCode.Escape)
                && !SkinPicker.TakesEscape && !Panels.ColorPickerPopup.TakesEscape) Escape();
        }

        private void Drift(float dt, float now)
        {
            if (_picture != null)
            {
                Vector2 at = UnityEngine.Input.mousePosition;
                float x = Mathf.Clamp(at.x / Mathf.Max(1, Screen.width) * 2f - 1f, -1f, 1f);
                float y = Mathf.Clamp(at.y / Mathf.Max(1, Screen.height) * 2f - 1f, -1f, 1f);
                var to = new Vector2(-x * DriftX + Mathf.Sin(now * 0.11f) * 5f, -y * DriftY) * Kit.U;
                _picture.anchoredPosition = Vector2.Lerp(_picture.anchoredPosition, to, 1f - Mathf.Exp(-dt * 2.2f));
            }
            if (_glimmers == null) return;
            Vector2 room = Whole.rect.size;
            for (int i = 0; i < _glimmers.Length; i++)
            {
                ref var g = ref _glimmers[i];
                g.Age += dt;
                if (g.Age >= g.Life) Begin(ref g, 0f);
                float t = g.Age / g.Life;
                g.Rect.anchoredPosition = new Vector2(
                    g.X * room.x + Mathf.Sin(now * 0.45f + g.Phase) * g.Sway * Kit.U,
                    (g.Y + g.Rise * g.Age) * room.y);
                var c = g.Colour;
                c.a = Mathf.Sin(t * Mathf.PI) * (0.42f + 0.22f * Mathf.Sin(now * 1.7f + g.Phase * 3f));
                g.Image.color = Kit.Seen(c);
            }
        }

        /// <summary>The tables of names are in capitals (they are translation keys); the screens are not.</summary>
        public static string Sentence(string s)
            => string.IsNullOrEmpty(s) ? "" : char.ToUpperInvariant(s[0]) + s.Substring(1).ToLowerInvariant();

        // ── what the screens after the first have in common ──

        /// <summary>The name of the screen, upper left.</summary>
        public void Title(string text)
        {
            if (_title == null)
            {
                _title = Kit.Text(Middle, "Title", Left, TitleY, "", 40f, Ink.Accent, Face.Title);
                _title.rectTransform.sizeDelta = new Vector2(1500f, 64f) * Kit.U;
                _title.Shrink(0.5f);
                _title.richText = false;      // a lobby's name is somebody's typing
            }
            _title.text = text;
        }

        /// <summary>The way back, lower left.</summary>
        public SkinButton Back(string text, System.Action click, float w = 230f)
            => Kit.Word(Middle, "BackButton", text, Left, FootY, w, FootH, click, "btn", 18f);

        /// <summary>The way on, lower right.</summary>
        public SkinButton On(string text, System.Action click, float w = 300f)
            => Kit.Word(Middle, "StartButton", text, Right - w, FootY, w, FootH, click, "main", 21f);

        /// <summary>A word to the player between the two; for some seconds, or until the next one.</summary>
        public void Say(string text, bool bad = false, float seconds = 0f)
        {
            if (_word == null)
            {
                if (string.IsNullOrEmpty(text)) return;
                _word = Kit.Text(Middle, "Word", (Left + Right) * 0.5f, FootY + FootH * 0.5f, "", 17f,
                    Ink.Text, Face.Text, Side.Centre, 1090f);
                _word.textWrappingMode = TextWrappingModes.Normal;
                _word.overflowMode = TextOverflowModes.Overflow;
                _word.rectTransform.sizeDelta = new Vector2(1090f, 66f) * Kit.U;
            }
            _word.GetComponent<SkinText>().Colour(bad ? Ink.Bad : Ink.Text);
            _word.text = text ?? "";
            _wordUntil = seconds > 0f ? Time.unscaledTime + seconds : 0f;
        }

        /// <summary>A window of the screen, x0..x1 by y0..y1 points, with its name on the upper edge.</summary>
        public RectTransform Window(string name, string title, float x0, float y0, float x1, float y1, bool pattern = true)
        {
            var rt = Kit.Box(Middle, name, x0, y0, x1 - x0, y1 - y0);
            Kit.Window(rt, pattern);
            if (!string.IsNullOrEmpty(title)) Heading(rt, title, 30f, y1 - y0 - 34f, x1 - x0 - 60f);
            return rt;
        }

        /// <summary>A heading inside a window: the words, and a line under them to the end of the column.</summary>
        public static TMP_Text Heading(Transform parent, string text, float x, float y, float w, float size = 20f)
        {
            var t = Kit.Text(parent, "Heading", x, y, text, size, Ink.Accent, Face.Title, Side.Left, w).Shrink();
            Kit.Rule(parent, x, x + w, y - size * 0.92f);
            return t;
        }

        /// <summary>The quiet line that says what a control is, and the smaller one that explains it.</summary>
        public static void Caption(Transform parent, string label, string hint, float x, float y, float w, float size = 16f)
        {
            bool two = !string.IsNullOrEmpty(hint);
            Kit.Text(parent, "Label", x, y + (two ? size * 0.55f : 0f), Loc.T(label), size, Ink.Text, Face.Bold, Side.Left, w).Shrink();
            if (two) Kit.Text(parent, "Hint", x, y - size * 0.65f, Loc.T(hint), size * 0.82f, Ink.Dim, Face.Text, Side.Left, w).Shrink();
        }
    }
}
