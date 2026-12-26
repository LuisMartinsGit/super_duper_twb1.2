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
        private bool _without;          // hidden because the look has no such piece

        public Image Image => _image != null ? _image : (_image = GetComponent<Image>());
        public string Piece => _piece;

        /// <summary>Wears a piece of the look. Cheap to call every refresh.</summary>
        public SkinImage Show(string piece, bool icon = false)
        {
            if (_piece == piece && _icon == icon) return this;
            _piece = piece;
            _icon = icon;
            Dress(true);
            return this;
        }

        private void OnEnable()
        {
            UISkins.Changed += DressAgain;
            DressAgain();
        }

        private void OnDisable() => UISkins.Changed -= DressAgain;

        private void DressAgain() => Dress(false);

        /// <summary>A picture that its owner has switched off stays off when it is only dressed again
        /// (a health bar out of the pool has no shield to show). Named anew, it is shown.</summary>
        private void Dress(bool named)
        {
            if (string.IsNullOrEmpty(_piece) || Image == null) return;
            var s = _icon ? UISkins.Icon(_piece) : UISkins.Piece(_piece);
            if (_image.sprite != s) _image.sprite = s;
            if (s == null)
            {
                _without |= named || _image.enabled;
                _image.enabled = false;
            }
            else if (named || _without)
            {
                _without = false;
                _image.enabled = true;
            }
        }
    }
}
