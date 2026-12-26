// SkinBar.cs
// A bar: a sunk track, and a rounded band that fills it from the left.

using UnityEngine;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Skin
{
    [DisallowMultipleComponent]
    public sealed class SkinBar : MonoBehaviour
    {
        private RectTransform _fill;
        private Image _image;
        private float _width, _value = -1f, _height;
        private bool _health;
        private Ink _ink = Ink.Free;

        public void Bind(RectTransform root, float width)
        {
            _width = width;
            _height = root.sizeDelta.y;
            _image = Kit.Piece(root, "Fill", "fill");
            _image.type = Image.Type.Sliced;
            _image.pixelsPerUnitMultiplier = Mathf.Max(1f, 14f / Mathf.Max(1f, _height));
            _fill = _image.rectTransform;
            _fill.anchorMin = _fill.anchorMax = new Vector2(0f, 0.5f);
            _fill.pivot = new Vector2(0f, 0.5f);
            _fill.anchoredPosition = Vector2.zero;
            Value = 0f;
        }

        /// <summary>The look's own colour of health.</summary>
        public SkinBar Health()
        {
            _health = true;
            return Follow();
        }

        /// <summary>One of the look's colours, also after the look changes.</summary>
        public SkinBar Tint(Ink ink)
        {
            _ink = ink;
            return Follow();
        }

        private SkinBar Follow()
        {
            UISkins.Changed -= Dress;
            UISkins.Changed += Dress;
            Dress();
            return this;
        }

        public void Colour(Color from, Color to) => _image.color = to;

        private void Dress()
        {
            if (_image == null || UISkins.Current == null) return;
            if (_health) _image.color = Color.Lerp(UISkins.Current.health, UISkins.Current.healthLight, 0.45f);
            else if (_ink != Ink.Free) _image.color = SkinText.Of(_ink);
        }

        private void OnDestroy() => UISkins.Changed -= Dress;

        public float Value
        {
            get => _value;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Abs(_value - value) < 0.0005f) return;
                _value = value;
                _fill.sizeDelta = new Vector2(value > 0.001f ? Mathf.Max(_height, _width * Kit.U * value) : 0f, _height);
            }
        }
    }
}
