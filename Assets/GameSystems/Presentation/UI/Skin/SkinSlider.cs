// SkinSlider.cs
// A value to drag along a groove, in whole steps, with its figure beside it.

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TheWaningBorder.UI.Skin
{
    [DisallowMultipleComponent]
    public sealed class SkinSlider : MonoBehaviour, IPointerDownHandler, IDragHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        private RectTransform _fill, _knob;
        private TMP_Text _figure;
        private float _min, _max, _value = float.NaN;
        private string _format;

        /// <summary>The player moved it. Set does not tell.</summary>
        public event System.Action<float> Changed;

        public float Value => float.IsNaN(_value) ? _min : _value;

        internal void Bind(RectTransform fill, RectTransform knob, TMP_Text figure, float min, float max, string format)
        {
            _fill = fill;
            _knob = knob;
            _figure = figure;
            _min = min;
            _max = max;
            _format = format;
            Set(min);
        }

        public void Set(float value)
        {
            value = Mathf.Clamp(Mathf.Round(value), _min, _max);
            if (_value == value) return;
            _value = value;
            float t = _max > _min ? (value - _min) / (_max - _min) : 0f;
            _fill.anchorMax = new Vector2(t, 1f);
            Kit.SetActive(_fill, t > 0.004f);
            _knob.anchorMin = _knob.anchorMax = new Vector2(t, 0.5f);
            if (_figure != null) _figure.text = string.Format(_format, Mathf.RoundToInt(value));
        }

        public void OnPointerDown(PointerEventData e) => Move(e);
        public void OnDrag(PointerEventData e) => Move(e);
        public void OnPointerEnter(PointerEventData e) => _knob.localScale = Vector3.one * 1.12f;
        public void OnPointerExit(PointerEventData e) => _knob.localScale = Vector3.one;

        private void Move(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var at)) return;
            float before = _value;
            Set(_min + (_max - _min) * Mathf.Clamp01((at.x - rt.rect.xMin) / Mathf.Max(1f, rt.rect.width)));
            if (before != _value) Changed?.Invoke(_value);
        }
    }
}
