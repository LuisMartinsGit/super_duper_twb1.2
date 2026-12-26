// SkinImage.cs
// A picture that belongs to the look: it names a piece (or a pictogram) and wears
// the current look's version of it, now and after every change.

using UnityEngine;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Skin
{
    [DisallowMultipleComponent]
    public sealed class SkinImage : MonoBehaviour
    {
        [SerializeField, HideInInspector] private string _piece;
        [SerializeField, HideInInspector] private bool _icon;
        private Image _image;

        public Image Image => _image != null ? _image : (_image = GetComponent<Image>());
        public string Piece => _piece;

        /// <summary>Wears a piece of the look. Cheap to call every refresh.</summary>
        public SkinImage Show(string piece, bool icon = false)
        {
            if (_piece == piece && _icon == icon) return this;
            _piece = piece;
            _icon = icon;
            Dress();
            return this;
        }

        private void OnEnable()
        {
            UISkins.Changed += Dress;
            Dress();
        }

        private void OnDisable() => UISkins.Changed -= Dress;

        private void Dress()
        {
            if (string.IsNullOrEmpty(_piece) || Image == null) return;
            var s = _icon ? UISkins.Icon(_piece) : UISkins.Piece(_piece);
            if (_image.sprite != s) _image.sprite = s;
            _image.enabled = s != null;
        }
    }
}
