// WorldBar.cs
// The slim bar of everything that floats over the world: a dark groove with
// round ends and a coloured thread in it. Sizes are in the units of the canvas it
// hangs on (screen pixels, for the overlays), not in the panels' points.

using UnityEngine;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Skin
{
    public sealed class WorldBar : MonoBehaviour
    {
        /// <summary>Height at which the piece "fill" is drawn, in sheet pixels.</summary>
        private const float Drawn = 14f;

        private RectTransform _fill;
        private float _width, _height, _share = -1f;

        public Image Fill { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        public static WorldBar Make(RectTransform parent, string name, float width, float height)
        {
            var root = Kit.Rect(parent, name);
            root.pivot = new Vector2(0f, 0.5f);
            root.sizeDelta = new Vector2(width, height);
            var bar = root.gameObject.AddComponent<WorldBar>();
            bar._width = width;
            bar._height = height;
            float edge = Mathf.Max(1f, height * 0.18f);
            var groove = Piece(root, "Groove", height + 2f * edge);
            groove.color = Kit.Seen(new Color(0.015f, 0.02f, 0.025f, 0.86f));
            var gr = groove.rectTransform;
            gr.anchorMin = Vector2.zero; gr.anchorMax = Vector2.one;
            gr.offsetMin = Vector2.one * -edge; gr.offsetMax = Vector2.one * edge;
            bar.Fill = Piece(root, "Fill", height);
            bar._fill = bar.Fill.rectTransform;
            bar._fill.anchorMin = bar._fill.anchorMax = bar._fill.pivot = new Vector2(0f, 0.5f);
            bar.Set(1f);
            return bar;
        }

        private static Image Piece(RectTransform root, string name, float height)
        {
            var img = Kit.Piece(root, name, "fill");
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Mathf.Max(1f, Drawn / Mathf.Max(1f, height));
            return img;
        }

        /// <summary>Its left end, from the middle left of its parent.</summary>
        public WorldBar At(float x, float y)
        {
            Rect.anchorMin = Rect.anchorMax = new Vector2(0f, 0.5f);
            Rect.anchoredPosition = new Vector2(x, y);
            return this;
        }

        public void Set(float share)
        {
            share = Mathf.Clamp01(share);
            if (Mathf.Abs(share - _share) < 0.002f) return;
            _share = share;
            _fill.sizeDelta = new Vector2(share > 0.004f ? Mathf.Max(_height, _width * share) : 0f, _height);
        }

        public void Set(float share, Color color)
        {
            Set(share);
            if (Fill.color != color) Fill.color = color;
        }
    }
}
