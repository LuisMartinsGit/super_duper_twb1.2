// KeyBindingsTab.cs
// Settings > Keys. Every key of a match in two columns: the ones that can be
// changed with their key as a button, the fixed ones with theirs as plain text,
// so that the page is the whole reference.
//
// Press a key's button, then the new key; Esc lets go. A change is saved at once
// (KeyBindings), so Apply has nothing to do with this page.

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus
{
    public sealed class KeyBindingsTab
    {
        private const float Pad = 44f, Gap = 72f, Row = 41f, KeyW = 190f, KeyH = 33f;

        /// <summary>Shortcuts that cannot be changed.</summary>
        private static readonly (string Label, string Keys)[] Fixed =
        {
            ("Recall control group (twice: go to it)", "1 - 0"),
            ("Save selection as control group", "Ctrl + 1 - 0"),
            ("Add selection to control group", "Shift + 1 - 0"),
            ("Select all identical units", "Double-click"),
            ("Select all identical units on the map", "Ctrl + Double-click"),
            ("Sect powers", "F1 - F6"),
            ("Menu / cancel", "Esc"),
        };

        private readonly RectTransform _page;
        private readonly Action<string, bool> _say;
        private readonly Dictionary<KeyAction, SkinButton> _keys = new Dictionary<KeyAction, SkinButton>();
        private KeyAction? _asking;
        private int _letGoAt = -1;
        private Array _all;

        /// <summary>Esc belongs to this page: a key is being chosen, or was let go in this very frame.</summary>
        public bool TakesEscape => _asking != null || _letGoAt == Time.frameCount;

        public KeyBindingsTab(RectTransform page, float w, float h, Action<string, bool> say)
        {
            _page = page;
            _say = say;
            int total = KeyBindings.All.Length + Fixed.Length, half = (total + 1) / 2;
            float col = (w - Pad * 2f - Gap) * 0.5f, top = h - 52f;
            for (int i = 0; i < total; i++)
            {
                float x = i < half ? Pad : Pad + col + Gap, y = top - i % half * Row;
                bool free = i < KeyBindings.All.Length;
                string label = free ? KeyBindings.All[i].Label : Fixed[i - KeyBindings.All.Length].Label;
                Kit.Text(page, "Label", x, y, Loc.T(label), 16f, free ? Ink.Text : Ink.Dim, Face.Text, Side.Left, col - KeyW - 16f).Shrink();
                if (free)
                {
                    var action = KeyBindings.All[i].Action;
                    _keys[action] = Kit.Word(page, "Key_" + action, "", x + col - KeyW, y - KeyH * 0.5f, KeyW, KeyH, () => Ask(action), "btn", 15.5f);
                }
                else Kit.Text(page, "Keys", x + col - KeyW * 0.5f, y, Loc.T(Fixed[i - KeyBindings.All.Length].Keys), 15.5f, Ink.Dim,
                    Face.Bold, Side.Centre, KeyW).Shrink();
                if (i % half != half - 1 && i != total - 1) Kit.Rule(page, x, x + col, y - Row * 0.5f).color = Kit.Seen(new Color(1f, 1f, 1f, 0.22f));
            }
            Kit.Paragraph(page, "Hint", Pad, 66f, w - Pad * 2f - 330f, 44f,
                Loc.T("Press a key's button, then the new key. Esc lets go. A change is saved at once; the dim ones are fixed."),
                15f, Ink.Dim);
            Kit.Word(page, "ResetKeys", Loc.T("Back to the defaults"), w - Pad - 300f, 30f, 300f, 42f, ResetAll, "btn", 16f);
            Refresh();
        }

        public void Show(bool on)
        {
            _asking = null;
            if (_page.gameObject.activeSelf != on) _page.gameObject.SetActive(on);
            if (on) Refresh();
        }

        private void Refresh()
        {
            foreach (var pair in _keys)
            {
                bool asked = _asking == pair.Key;
                pair.Value.Label.text = asked ? Loc.T("Press a key") : KeyBindings.NameOf(KeyBindings.Get(pair.Key));
                pair.Value.Chosen = asked;
            }
        }

        private void Ask(KeyAction action)
        {
            _asking = action;
            Refresh();
        }

        private void ResetAll()
        {
            _asking = null;
            KeyBindings.ResetAll();
            Refresh();
            _say(Loc.T("Keys reset to their defaults."), false);
        }

        /// <summary>Every frame while the screen is open: the key that answers.</summary>
        public void Listen()
        {
            if (_asking == null || !UnityEngine.Input.anyKeyDown) return;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape))
            {
                _asking = null;
                _letGoAt = Time.frameCount;
                Refresh();
                return;
            }
            _all ??= Enum.GetValues(typeof(KeyCode));
            foreach (KeyCode key in _all)
            {
                // The press that asked is no answer.
                if (key >= KeyCode.Mouse0 && key <= KeyCode.Mouse6) continue;
                if (!UnityEngine.Input.GetKeyDown(key)) continue;

                if (KeyBindings.IsReserved(key))
                {
                    _say(string.Format(Loc.T("{0} is fixed and cannot be bound."), KeyBindings.NameOf(key)), true);
                    return;
                }
                var swapped = KeyBindings.Set(_asking.Value, key);
                _asking = null;
                Refresh();
                _say(swapped.HasValue
                    ? string.Format(Loc.T("{0} was in use: {1} took the old key."),
                        KeyBindings.NameOf(key), Loc.T(LabelOf(swapped.Value)))
                    : "", false);
                return;
            }
        }

        private static string LabelOf(KeyAction action)
        {
            foreach (var e in KeyBindings.All) if (e.Action == action) return e.Label;
            return action.ToString();
        }
    }
}
