// Kit.Controls.cs
// The controls of the menus, made of the pieces of a look like everything else:
// a field to choose in, a switch, a slider, a box to write in, a list that
// scrolls. None of them needs a prefab or a template in a scene.

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Skin
{
    public static partial class Kit
    {
        private static Button Plain(RectTransform rt, Graphic target)
        {
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            b.targetGraphic = target;
            return b;
        }

        /// <summary>A field that opens a list of options.</summary>
        public static SkinPicker Picker(Transform parent, string name, float x, float y, float w, float h, float size = 15f)
        {
            var rt = Box(parent, name, x, y, w, h);
            var face = Field(rt);
            Plain(rt, face);
            var arrow = Middle(rt, "Arrow", "arrow", w - 15f, h * 0.5f, 0.86f);
            var label = Text(rt, "Value", 11f, h * 0.5f, "", size, Ink.Text, Face.Text, Side.Left, w - 36f).Shrink();
            var p = rt.gameObject.AddComponent<SkinPicker>();
            p.Bind(face.GetComponent<SkinImage>(), arrow, label, size);
            return p;
        }

        /// <summary>A line with its name on the left and a switch on the right; the whole line throws it.</summary>
        public static SkinSwitch Switch(Transform parent, string name, string label, float x, float y, float w, float h,
            float size = 15f, bool word = true)
        {
            var rt = Box(parent, name, x, y, w, h);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Plain(rt, hit);
            float mid = h * 0.5f;
            var face = Middle(rt, "Switch", "switch_0", w - 21f, mid);
            TMP_Text say = word ? Text(rt, "Word", w - 48f, mid, "", size * 0.92f, Ink.Dim, Face.Text, Side.Right, 70f) : null;
            if (!string.IsNullOrEmpty(label))
                Text(rt, "Label", 0f, mid, label, size, Ink.Text, Face.Text, Side.Left, w - (word ? 124f : 50f)).Shrink();
            var s = rt.gameObject.AddComponent<SkinSwitch>();
            s.Bind(face.GetComponent<SkinImage>(), say != null ? say.GetComponent<SkinText>() : null, say);
            return s;
        }

        /// <summary>A groove, w points long, with a knob to drag; its figure stands to the right of it.</summary>
        public static SkinSlider Slider(Transform parent, string name, float x, float y, float w, float min, float max,
            string format = "{0}%", float size = 15f)
        {
            const float h = 24f, groove = 8f;
            var rt = Box(parent, name, x, y - h * 0.5f, w, h);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var run = Rect(rt, "Run");
            run.anchorMin = new Vector2(0f, 0.5f); run.anchorMax = new Vector2(1f, 0.5f);
            run.pivot = new Vector2(0.5f, 0.5f);
            run.sizeDelta = new Vector2(0f, groove * U);
            Nine(run, "Groove", "bar", BarPad, false);
            var fill = Piece(run, "Fill", "fill");
            fill.type = Image.Type.Sliced;
            fill.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0.9f);
            var fr = fill.rectTransform;
            fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one;
            fr.offsetMin = fr.offsetMax = Vector2.zero;
            var knob = Middle(rt, "Knob", "knob", 0f, 0f);
            knob.rectTransform.anchoredPosition = Vector2.zero;
            var figure = Text(rt, "Figure", w + 18f, h * 0.5f, "", size, Ink.Text, Face.Bold, Side.Left, 60f);
            var s = rt.gameObject.AddComponent<SkinSlider>();
            s.Bind(fr, knob.rectTransform, figure, min, max, format);
            return s;
        }

        /// <summary>A box to write a line in.</summary>
        public static TMP_InputField Input(Transform parent, string name, float x, float y, float w, float h,
            string text, int limit, float size = 17f)
        {
            var rt = Box(parent, name, x, y, w, h);
            var face = Field(rt);
            var area = Fill(rt, "Text Area");
            area.offsetMin = new Vector2(11f, 3f) * U;
            area.offsetMax = new Vector2(-11f, -3f) * U;
            area.gameObject.AddComponent<RectMask2D>();
            var line = Text(area, "Text", 0f, 0f, "", size);
            var lr = line.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
            lr.pivot = new Vector2(0.5f, 0.5f);
            lr.offsetMin = lr.offsetMax = Vector2.zero;
            line.alignment = TextAlignmentOptions.MidlineLeft;

            // TMP makes the caret when the box wakes, and only if it knows its text by then.
            rt.gameObject.SetActive(false);
            var input = rt.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = line;
            input.targetGraphic = face;
            input.transition = Selectable.Transition.None;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = limit;
            input.customCaretColor = true;
            input.caretColor = SkinText.Of(Ink.Accent);
            input.caretWidth = 3;
            var mark = SkinText.Of(Ink.Accent);
            mark.a = 0.32f;
            input.selectionColor = Seen(mark);
            input.text = text ?? "";
            rt.gameObject.AddComponent<FieldGlow>().Face = face.GetComponent<SkinImage>();
            rt.gameObject.SetActive(true);
            return input;
        }

        /// <summary>A window onto a longer list. The content grows downward from its upper edge:
        /// give it its height with Tall, and place its children from its lower left corner.</summary>
        public static ScrollRect Scroll(Transform parent, string name, float x, float y, float w, float h, out RectTransform content)
        {
            var rt = Box(parent, name, x, y, w, h);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var view = Fill(rt, "View");
            view.gameObject.AddComponent<RectMask2D>();
            content = Rect(view, "Content");
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(w, h) * U;

            var track = Box(rt, "Track", w - 4f, 0f, 3f, h);
            var ground = track.gameObject.AddComponent<Image>();
            ground.gameObject.AddComponent<SkinTint>().Set(Ink.Focus, 0.10f);
            var handle = Flat(track, "Handle", Color.white, ray: true);
            handle.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0.62f);
            handle.rectTransform.offsetMin = handle.rectTransform.offsetMax = Vector2.zero;
            handle.raycastPadding = new Vector4(-10f, 0f, -10f, 0f);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.transition = Selectable.Transition.None;
            bar.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;

            var s = rt.gameObject.AddComponent<ScrollRect>();
            s.viewport = view;
            s.content = content;
            s.horizontal = false;
            s.movementType = ScrollRect.MovementType.Clamped;
            s.scrollSensitivity = 40f;
            s.verticalScrollbar = bar;
            s.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return s;
        }

        /// <summary>How tall the content of a Scroll is, in points.</summary>
        public static void Tall(RectTransform content, float h)
            => content.sizeDelta = new Vector2(content.sizeDelta.x, h * U);

        /// <summary>A canvas of its own, at the match interface's size, for a panel no screen
        /// hosts. Gives the whole of it, and how many points high the screen is.</summary>
        public static RectTransform Overlay(Transform owner, string name, int order, out float high)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(owner, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            TheWaningBorder.UI.Common.HudCanvas.Configure(go.GetComponent<CanvasScaler>(),
                TheWaningBorder.UI.Common.HudCanvas.StagingReference);
            high = PointsHigh;
            return (RectTransform)go.transform;
        }

        /// <summary>The height of the screen in points of the match interface.</summary>
        public static float PointsHigh => Points(Screen.height);

        /// <summary>Screen pixels in points of the match interface.</summary>
        public static float Points(float pixels) => pixels
            / TheWaningBorder.UI.Common.HudCanvas.ScaleFactor(TheWaningBorder.UI.Common.HudCanvas.StagingReference) / U;

        /// <summary>Takes a finished panel off the list of what changes with the look: it keeps
        /// the one it was built in.</summary>
        public static void Keep(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<SkinTint>(true)) Object.Destroy(t);
            foreach (var t in root.GetComponentsInChildren<SkinText>(true)) Object.Destroy(t);
            foreach (var t in root.GetComponentsInChildren<SkinImage>(true)) Object.Destroy(t);
        }
    }

    /// <summary>A box to write in is lit while the pointer is on it and while it is written in.</summary>
    internal sealed class FieldGlow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        public SkinImage Face;
        private bool _in, _chosen;

        public void OnPointerEnter(PointerEventData e) { _in = true; Dress(); }
        public void OnPointerExit(PointerEventData e) { _in = false; Dress(); }
        public void OnSelect(BaseEventData e) { _chosen = true; Dress(); }
        public void OnDeselect(BaseEventData e) { _chosen = false; Dress(); }

        private void Dress()
        {
            if (Face != null) Face.Show(_in || _chosen ? "field_1" : "field_0");
        }
    }
}
