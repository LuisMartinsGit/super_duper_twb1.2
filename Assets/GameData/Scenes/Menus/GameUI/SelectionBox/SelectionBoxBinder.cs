// SelectionBoxBinder.cs
// The rectangle drawn while units are being boxed in: a thin line in the look's
// accent over a dark one, so it reads on snow and on slate, with its four
// corners set. SelectionSystem publishes the rect; this only draws it.
//
// Nothing of it catches the mouse: it lies under the pointer for the whole
// drag, and a hit there would read as "over the interface" and end the very
// selection it is drawing.

using UnityEngine;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class SelectionBoxBinder : MonoBehaviour
    {
        // In canvas units: half a screen pixel at 1080 lines.
        private const float Line = 3f, Dark = 2f, Corner = 30f, CornerLine = 6f;

        private RectTransform _frame;
        private GameObject _corners;
        private Canvas _canvas;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
            _frame = Kit.Rect(transform, "Frame");
            _frame.anchorMin = _frame.anchorMax = _frame.pivot = Vector2.zero;

            Bar(_frame, "Ground", 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f, Ink.Accent, 0.09f);
            Edges(_frame, "Dark", Dark, Line + Dark * 2f, Ink.Dark, 0.6f);
            Edges(_frame, "Line", 0f, Line, Ink.Accent, 0.9f);

            var corners = Kit.Fill(_frame, "Corners");
            _corners = corners.gameObject;
            for (int i = 0; i < 4; i++)
            {
                float x = i & 1, y = i >> 1;
                float sx = x > 0f ? -1f : 1f, sy = y > 0f ? -1f : 1f;
                Span(corners, "Across", x, y, sx * -2f, sy * -2f, sx * Corner, sy * CornerLine);
                Span(corners, "Up", x, y, sx * -2f, sy * -2f, sx * CornerLine, sy * Corner);
            }
            _frame.gameObject.SetActive(false);
        }

        /// <summary>The four sides, w thick, standing out by that much.</summary>
        private static void Edges(RectTransform on, string name, float reach, float w, Ink ink, float alpha)
        {
            Bar(on, name + "Left", 0f, 0f, 0f, 1f, -reach, -reach, w - reach, reach, ink, alpha);
            Bar(on, name + "Right", 1f, 0f, 1f, 1f, reach - w, -reach, reach, reach, ink, alpha);
            Bar(on, name + "Low", 0f, 0f, 1f, 0f, w - reach, -reach, reach - w, w - reach, ink, alpha);
            Bar(on, name + "High", 0f, 1f, 1f, 1f, w - reach, reach - w, reach - w, reach, ink, alpha);
        }

        /// <summary>A bar from one corner of the frame, between two offsets.</summary>
        private static void Span(RectTransform on, string name, float ax, float ay, float x0, float y0, float x1, float y1)
            => Bar(on, name, ax, ay, ax, ay, Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Max(x0, x1), Mathf.Max(y0, y1), Ink.Accent, 1f);

        private static void Bar(RectTransform on, string name, float ax0, float ay0, float ax1, float ay1,
            float x0, float y0, float x1, float y1, Ink ink, float alpha)
        {
            var img = Kit.Flat(on, name, Color.white);
            img.gameObject.AddComponent<SkinTint>().Set(ink, alpha);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(ax0, ay0);
            rt.anchorMax = new Vector2(ax1, ay1);
            rt.offsetMin = new Vector2(x0, y0);
            rt.offsetMax = new Vector2(x1, y1);
        }

        private void LateUpdate()
        {
            bool shown = SelectionSystem.DragActive;
            if (_frame.gameObject.activeSelf != shown) _frame.gameObject.SetActive(shown);
            if (!shown) return;

            // SelectionSystem tracks the drag in raw pixels, y up; the canvas
            // scales with the screen, so divide by its scale factor.
            var r = SelectionSystem.DragRect;
            float scale = _canvas != null && _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            _frame.anchoredPosition = new Vector2(r.x, r.y) / scale;
            _frame.sizeDelta = new Vector2(r.width, r.height) / scale;
            bool room = Mathf.Min(r.width, r.height) / scale > Corner * 2.4f;
            if (_corners.activeSelf != room) _corners.SetActive(room);
        }
    }
}
