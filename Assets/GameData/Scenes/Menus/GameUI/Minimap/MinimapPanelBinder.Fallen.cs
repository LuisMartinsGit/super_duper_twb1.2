// MinimapPanelBinder.Fallen.cs
// Where one's dead lie whom the spell being cast can bring back
// (UI/World/FallenMap.cs), over the plate and its dots, under the lines of the
// camera. It turns with the plate.

using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.UI.World;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class MinimapPanelBinder
    {
        private RawImage _fallen;

        private void ShowFallen()
        {
            float shown = FallenMap.Shown;
            if (shown <= 0f)
            {
                if (_fallen != null && _fallen.enabled) _fallen.enabled = false;
                return;
            }
            if (_fallen == null)
            {
                var go = new GameObject("Fallen", typeof(RectTransform), typeof(RawImage));
                var rect = (RectTransform)go.transform;
                rect.SetParent(_overlayRect, false);
                rect.SetAsFirstSibling();
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                _fallen = go.GetComponent<RawImage>();
                _fallen.raycastTarget = false;
            }
            _fallen.texture = FallenMap.Small;
            _fallen.color = new Color(1f, 1f, 1f, shown);
            _fallen.enabled = _fallen.texture != null;
        }
    }
}
