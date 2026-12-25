// UiClickSounds.cs
// The click of every button, in the menus and in a match
// (docs/Design/Sound_Effects.md).
//
// One listener for the whole interface instead of a component on each button:
// on a left press it asks the EventSystem what is under the pointer, and a
// button, toggle or dropdown that can be pressed makes its sound. A control
// whose name says it confirms or cancels makes that sound instead. Self-installing,
// so no scene or prefab has to carry it.

using System.Collections.Generic;
using TheWaningBorder.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Common
{
    public sealed class UiClickSounds : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode) return;
            if (FindAnyObjectByType<UiClickSounds>() != null) return;
            var go = new GameObject("[UiClickSounds]");
            go.AddComponent<UiClickSounds>();
            DontDestroyOnLoad(go);
        }

        private static readonly string[] CancelWords = { "cancel", "close", "back", "exit", "quit", "decline" };
        private static readonly string[] ConfirmWords = { "confirm", "accept", "start", "apply", "ok", "ready", "play" };

        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private PointerEventData _pointer;
        private EventSystem _pointerSystem;

        private void Update()
        {
            if (!UnityEngine.Input.GetMouseButtonDown(0)) return;
            var system = EventSystem.current;
            if (system == null) return;
            if (_pointer == null || _pointerSystem != system)
            {
                _pointer = new PointerEventData(system);
                _pointerSystem = system;
            }
            _pointer.position = UnityEngine.Input.mousePosition;
            _hits.Clear();
            system.RaycastAll(_pointer, _hits);
            if (_hits.Count == 0) return;

            // The topmost thing under the pointer is what takes the press.
            var control = _hits[0].gameObject.GetComponentInParent<Selectable>();
            if (control == null || !control.IsInteractable()) return;
            if (!(control is Button) && !(control is Toggle)
                && !control.GetType().Name.Contains("Dropdown")) return;

            GameSounds.Play(SoundFor(control.gameObject.name));
        }

        private static Sfx SoundFor(string controlName)
        {
            string name = controlName.ToLowerInvariant();
            for (int i = 0; i < CancelWords.Length; i++)
                if (name.Contains(CancelWords[i])) return Sfx.UiCancel;
            for (int i = 0; i < ConfirmWords.Length; i++)
                if (name.Contains(ConfirmWords[i])) return Sfx.UiConfirm;
            return Sfx.UiClick;
        }
    }
}
