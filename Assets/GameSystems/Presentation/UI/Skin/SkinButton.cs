// SkinButton.cs
// How a button of the look answers the pointer: another version of its piece
// under it, a hair smaller while held down, a dead one when it cannot be used.
// The click itself is a plain UnityEngine.UI.Button on the same object, so the
// interface's click sounds hear it.

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Skin
{
    [DisallowMultipleComponent]
    public sealed class SkinButton : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private string _kind;
        private byte _rest, _over, _held, _off;
        private bool _in, _down, _chosen, _faint, _usable = true;
        private SkinImage _face;
        private Button _button;
        private Vector3 _scale = Vector3.one;
        private string[] _names;

        public TMP_Text Label;
        public Image Icon;

        public Button Button => _button;
        public RectTransform Rect => (RectTransform)transform;

        public SkinButton Bind(string kind, byte rest, byte over, byte held, byte off, SkinImage face = null)
        {
            _face = face != null ? face : GetComponent<SkinImage>();
            _button = GetComponent<Button>();
            _rest = rest; _over = over; _held = held; _off = off;
            _scale = transform.localScale;
            if (_kind == kind) Dress(); else Kind = kind;
            return this;
        }

        /// <summary>Its size at rest, for a button laid out by its scale.</summary>
        public Vector3 Scale
        {
            get => _scale;
            set { if (_scale == value) return; _scale = value; Dress(); }
        }

        /// <summary>Which piece it is: cell_red, round_violet, seg, btn ...</summary>
        public string Kind
        {
            get => _kind;
            set
            {
                if (_kind == value) return;
                _kind = value;
                _names = new[] { value + "_0", value + "_1", value + "_2", value + "_3" };
                Dress();
            }
        }

        /// <summary>Chosen or at work: it wears the version it has while held.</summary>
        public bool Chosen
        {
            get => _chosen;
            set { if (_chosen == value) return; _chosen = value; Dress(); }
        }

        /// <summary>Looks like one that cannot be used, but still answers: what the
        /// player cannot pay for yet.</summary>
        public bool Faint
        {
            get => _faint;
            set { if (_faint == value) return; _faint = value; Dress(); }
        }

        public bool Usable
        {
            get => _usable;
            set
            {
                if (_button != null && _button.interactable != value) _button.interactable = value;
                if (_usable == value) return;
                _usable = value;
                Dress();
            }
        }

        public void OnPointerEnter(PointerEventData e) { _in = true; Dress(); }
        public void OnPointerExit(PointerEventData e) { _in = _down = false; Dress(); }
        public void OnPointerDown(PointerEventData e) { _down = e.button == PointerEventData.InputButton.Left; Dress(); }
        public void OnPointerUp(PointerEventData e) { _down = false; Dress(); }

        private void OnDisable() { _in = _down = false; Dress(); }

        private void Dress()
        {
            if (_face == null || _names == null) return;
            byte s = !_usable ? _off : _chosen ? _held : _in ? _over : _faint ? _off : _rest;
            _face.Show(_names[s]);
            transform.localScale = _usable && _down ? _scale * 0.965f : _scale;
        }
    }
}
