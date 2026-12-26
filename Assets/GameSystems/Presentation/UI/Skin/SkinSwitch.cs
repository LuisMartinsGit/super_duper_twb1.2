// SkinSwitch.cs
// Something that is on or off. The whole line it stands in can be pressed.

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;

namespace TheWaningBorder.UI.Skin
{
    [DisallowMultipleComponent]
    public sealed class SkinSwitch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private SkinImage _face;
        private SkinText _word;
        private TMP_Text _label;
        private Button _button;
        private bool _on, _in, _usable = true;

        /// <summary>The player threw it. SetOn does not tell.</summary>
        public event System.Action<bool> Changed;

        public bool IsOn => _on;

        internal void Bind(SkinImage face, SkinText word, TMP_Text label)
        {
            _face = face;
            _word = word;
            _label = label;
            _button = GetComponent<Button>();
            _button.onClick.AddListener(() => { SetOn(!_on); Changed?.Invoke(_on); });
            Dress();
        }

        public void SetOn(bool on)
        {
            if (_on == on) return;
            _on = on;
            Dress();
        }

        /// <summary>False: it is somebody else's to throw, and only shown.</summary>
        public bool Usable
        {
            get => _usable;
            set
            {
                if (_usable == value) return;
                _usable = value;
                _button.interactable = value;
                Dress();
            }
        }

        public void OnPointerEnter(PointerEventData e) { _in = true; Dress(); }
        public void OnPointerExit(PointerEventData e) { _in = false; Dress(); }
        private void OnDisable() => _in = false;

        private void Dress()
        {
            if (_face == null) return;
            _face.Show(_on ? "switch_1" : "switch_0");
            _face.Image.color = Kit.Seen(new Color(1f, 1f, 1f, _usable ? 1f : 0.5f));
            _face.transform.localScale = Vector3.one * (_in && _usable ? 1.07f : 1f);
            if (_word == null) return;
            _word.Colour(_on ? Ink.Accent : Ink.Dim);
            if (_label != null) _label.text = Loc.T(_on ? "On" : "Off");
        }
    }
}
