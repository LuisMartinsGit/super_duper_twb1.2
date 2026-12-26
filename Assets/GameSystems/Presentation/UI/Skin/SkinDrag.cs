// SkinDrag.cs
// Something to take a window by: it follows the pointer and stays on the screen.

using UnityEngine;
using UnityEngine.EventSystems;

namespace TheWaningBorder.UI.Skin
{
    public sealed class SkinDrag : MonoBehaviour, IDragHandler
    {
        public RectTransform Window;

        public void OnDrag(PointerEventData e)
        {
            var host = Window != null ? Window.parent as RectTransform : null;
            if (host == null) return;
            var canvas = Window.GetComponentInParent<Canvas>();
            float k = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
            Window.anchoredPosition += e.delta / k;
            Hold(Window);
        }

        /// <summary>Brings a window back inside what it lies on.</summary>
        public static void Hold(RectTransform window)
        {
            var host = window.parent as RectTransform;
            if (host == null) return;
            Vector2 room = host.rect.size, size = window.rect.size;
            // Where its lower left corner is, measured from the host's.
            Vector2 low = Vector2.Scale(window.anchorMin, room) + window.anchoredPosition - Vector2.Scale(window.pivot, size);
            var inside = new Vector2(
                Mathf.Clamp(low.x, 0f, Mathf.Max(0f, room.x - size.x)),
                Mathf.Clamp(low.y, 0f, Mathf.Max(0f, room.y - size.y)));
            window.anchoredPosition += inside - low;
        }
    }
}
