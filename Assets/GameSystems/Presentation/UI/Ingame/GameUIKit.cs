// GameUIKit.cs
// Construction helpers for the panels that are laid out by the layout groups
// (pause, victory, game review, saved games, tutorial, notices). They speak
// canvas units; the pieces, the colours and the letters come from the current
// look (UI/Skin, docs/Design/UI_Skins.md), so these panels change with the
// culture like the rest. A panel placed by hand uses Kit directly.

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    /// <summary>
    /// Pointer relay used by every code-built widget: left/right click
    /// callbacks plus hover enter/exit for tooltips. uGUI Buttons only
    /// surface left clicks, and the training-queue slots need right-click
    /// cancel, so everything routes through this instead.
    /// </summary>
    internal sealed class UiClickRelay : MonoBehaviour,
        IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public System.Action OnLeftClick;
        public System.Action OnRightClick;
        public System.Action OnEnter;
        public System.Action OnExit;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
                OnRightClick?.Invoke();
            else if (eventData.button == PointerEventData.InputButton.Left)
                OnLeftClick?.Invoke();
        }

        public void OnPointerEnter(PointerEventData eventData) => OnEnter?.Invoke();
        public void OnPointerExit(PointerEventData eventData) => OnExit?.Invoke();
    }

    internal static class GameUIKit
    {
        // The colours of the look that is on. Read them when they are needed:
        // a copy kept in a field is the old culture's after an age-up. Letters
        // made by Text() change over by themselves.
        public static Color Gold => SkinText.Of(Ink.Accent);
        public static Color TextMain => SkinText.Of(Ink.Text);
        public static Color TextDim => SkinText.Of(Ink.Dim);
        public static Color Bad => SkinText.Of(Ink.Bad);
        public static Color Good => SkinText.Of(Ink.Good);
        public static Color TextLocked => Color.Lerp(TextDim, Bad, 0.3f);
        public static Color BarGold => Gold;
        public static Color BarBg => Field(0f, 1f);

        /// <summary>The ground of the look, lifted toward its text colour.</summary>
        public static Color Field(float lift, float alpha)
        {
            var c = UISkins.Current != null ? UISkins.Current.field : new Color(0.03f, 0.04f, 0.06f);
            c = Color.Lerp(c, TextMain, lift);
            c.a = alpha;
            return c;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static Image Image(Transform parent, string name, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = Kit.Seen(color);
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Fill the parent rect completely.</summary>
        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>The framed window of the look round a panel's box, with the
        /// player's colour line in it. Returns the area that catches the mouse.</summary>
        public static Image PanelChrome(RectTransform panelRoot, bool pattern = false)
        {
            Kit.Window(panelRoot, pattern);
            return panelRoot.Find("Hit").GetComponent<Image>();
        }

        /// <summary>A quiet plate for something that only informs: a notice, a
        /// tooltip, one entry of a list.</summary>
        public static Image CardChrome(RectTransform panelRoot, bool raycast = false)
            => Kit.Card(panelRoot, raycast);

        /// <summary>
        /// A button with words on it. <paramref name="size"/> is in canvas units,
        /// like every size here. Kinds: "main" the one thing to do, "btn"
        /// anything else, "red" what takes something away, "pill" a small one.
        /// </summary>
        public static SkinButton Button(Transform parent, string name, string label, float size,
            System.Action click, string tooltip = null, string kind = "btn")
        {
            var rt = Rect(parent, name);
            var b = Kit.Word(rt, label, click, kind, size / Kit.U);
            if (tooltip != null) UITooltip.Bind(rt.gameObject, tooltip);
            return b;
        }

        /// <summary>A heading in the title face of the look.</summary>
        public static TMP_Text Title(Transform parent, string name, string text, float size,
            TextAlignmentOptions align = TextAlignmentOptions.Center, Ink ink = Ink.Accent)
        {
            var t = Text(parent, name, text, size, SkinText.Of(ink), align, wrap: false);
            t.GetComponent<SkinText>().Set(Face.Title, ink, size);
            return t;
        }

        /// <summary>The dark veil a window that stops play lies on.</summary>
        public static Image Scrim(Transform parent, float alpha = 0.72f)
        {
            var scrim = Image(parent, "scrim", new Color(0.01f, 0.012f, 0.02f, alpha), raycast: true);
            Stretch(scrim.rectTransform);
            return scrim;
        }

        /// <summary>
        /// Keep a node out of its parent's layout group. Several panels put a
        /// VerticalLayoutGroup on the same rect that carries the chrome, which
        /// otherwise stacks the background and the four border strips as if
        /// they were content rows — the frame collapses and the rows shift.
        /// </summary>
        public static void IgnoreLayout(GameObject go)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
        }

        /// <summary>
        /// Make a whole subtree invisible to the EventSystem.
        ///
        /// Anything that APPEARS ON HOVER has to do this. A raycast-target
        /// graphic switched on under the pointer becomes the new top hit, the
        /// widget beneath it gets a pointer-exit, the overlay switches off, the
        /// widget gets a pointer-enter — a flicker loop at frame rate. Hover
        /// highlights, selection tints and the tooltip itself are decoration
        /// and must never take input.
        /// </summary>
        public static void DisableRaycasts(GameObject root)
        {
            if (root == null) return;
            foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
        }

        public static TMP_Text Text(Transform parent, string name, string text,
            float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left,
            bool wrap = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.richText = true;
            tmp.raycastTarget = false;
            go.AddComponent<SkinText>().Set(Face.Text, Ink.Free, size);
            return tmp;
        }

        /// <summary>Vertical stack with a ContentSizeFitter — sections grow
        /// the panel upward from its bottom anchor.</summary>
        public static VerticalLayoutGroup VStack(RectTransform rt, float padding, float spacing)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
            v.spacing = spacing;
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static LayoutElement FixHeight(GameObject go, float height)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return le;
        }

        /// <summary>
        /// Pin an authored widget to the top center of its canvas and nudge it
        /// until its FULL bounds — children included — sit inside the screen,
        /// <paramref name="margin"/> below the top edge.
        ///
        /// Authored prefab roots here are 100x100 hubs whose real content is a
        /// nested instance hanging off them at an arbitrary offset (the culture
        /// pill sits +90 above its hub and is 160 tall, so anchoring the HUB to
        /// the top edge pushed most of the pill off-screen). Measuring the
        /// rendered bounds instead of trusting the root rect is the only way to
        /// place these reliably.
        ///
        /// Returns false while the layout has not resolved yet (degenerate
        /// bounds) so the caller can retry on a later frame. Assumes the widget
        /// is parented directly to the canvas — the correction is applied in
        /// canvas units.
        /// </summary>
        public static bool PinTopCenter(RectTransform target, float margin)
        {
            if (target == null) return false;
            var canvas = target.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            var canvasRect = (RectTransform)canvas.rootCanvas.transform;

            target.anchorMin = new Vector2(0.5f, 1f);
            target.anchorMax = new Vector2(0.5f, 1f);
            target.pivot = new Vector2(0.5f, 0.5f);

            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                canvasRect, target);
            if (bounds.size.x <= 1f || bounds.size.y <= 1f) return false;

            target.anchoredPosition += new Vector2(
                canvasRect.rect.center.x - bounds.center.x,
                (canvasRect.rect.yMax - margin) - bounds.max.y);
            return true;
        }

        /// <summary>
        /// Find a descendant by name, including inactive ones, case-insensitively.
        ///
        /// Single-sourced 2026-08-12: three panels carried their own copy and one
        /// of them (ReligionPanelBinder) compared with `==`, i.e. case-SENSITIVE.
        /// Since these lookups resolve authored prefab nodes by name, a node
        /// renamed with different casing bound fine in two panels and silently
        /// returned null in the third. Case-insensitive is the behaviour the
        /// majority used and the one that fails loudly rather than quietly.
        /// </summary>
        public static Transform FindDeep(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (string.Equals(t.name, name, System.StringComparison.OrdinalIgnoreCase))
                    return t;
            return null;
        }

    }
}
