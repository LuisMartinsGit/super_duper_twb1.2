// ReligionPanelBinder.CastBar.cs
// THE CAST COLUMN (docs/Design/Religion_Menu.md § 0.6, 2026-11-19): sect powers
// are CAST from an always-visible column on the left edge of the screen - one
// row per adopted sect (the F-key row), its unlocked powers left to right -
// so firing one mid-battle never needs the religion menu.
//
// Only a power that can be cast (or is recharging) shows here; a locked one is
// the menu's business. Each button carries its picture and, while it recharges,
// the time left in LARGE type over a dial. The moment a power is ready again
// its button FLASHES TWICE. A dead Temple greys every button.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Economy;
using TheWaningBorder.Sects;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ReligionPanelBinder
    {
        // Screen points.
        private const float CastX = 28f, CastFirst = 76f, CastPitch = 48f, CastRowH = 56f, CastTop = 612f;

        /// <summary>The ready flash: this many seconds, two pulses in it.</summary>
        private const float FlashSeconds = 1.0f;

        private RectTransform _castRoot;
        private readonly CastRow[] _castRows = new CastRow[SectConfig.MaxAdoptedSects];

        private sealed class CastRow
        {
            public RectTransform Root, Line;
            public SkinImage Emblem;
            public readonly CastButton[] Buttons = new CastButton[3];
        }

        private sealed class CastButton
        {
            public SkinButton Face;
            public SkinImage Icon;
            public Image Dial, Flash;
            public TMP_Text Seconds;
        }

        /// <summary>Per power ("sect#slot"): whether it was ready at the last tick,
        /// and when its ready flash started.</summary>
        private readonly Dictionary<string, bool> _castWasReady = new Dictionary<string, bool>();
        private readonly Dictionary<string, float> _castFlashAt = new Dictionary<string, float>();
        /// <summary>Whether the readiness table has been seeded: nothing flashes on
        /// the first tick of a match or after a load.</summary>
        private bool _castSeeded;

        private static string CastKey(string sectId, int slot) => sectId + "#" + slot;

        private void BuildCastBar()
        {
            _castRoot = Kit.Stage(transform, "SectCastColumn", 0f, 0.5f);
            for (int r = 0; r < _castRows.Length; r++)
            {
                int index = r;
                float y = CastTop - CastRowH * r;
                var row = new CastRow { Root = Kit.Fill(_castRoot, "Row" + r) };
                var line = Kit.Shape(row.Root, "Line", "fade", Ink.Accent, 0f, 0f, 1f, 1f, 0.6f);
                row.Line = line.rectTransform;
                var well = Kit.Middle(row.Root, "Well", "round_dark_0", CastX, y, 0.76f, ray: true);
                UITooltip.Bind(well.gameObject, () => SectTooltip(index));
                row.Emblem = Kit.Icon(row.Root, "Sign", null, CastX, y, 20f).gameObject.AddComponent<SkinImage>();
                Kit.Text(row.Root, "Key", CastX, y - 23f, "F" + (r + 1), 13.5f, Ink.Text, Face.Bold, Side.Centre).Halo();

                for (int p = 0; p < 3; p++)
                {
                    int slot = p + 1;
                    float x = CastFirst + CastPitch * p;
                    var b = new CastButton { Face = Kit.Press(row.Root, "Power" + slot, "round_violet", x, y, 1f, () => CastFromColumn(index, slot)) };
                    var at = b.Face.transform;
                    // Everything over the face moves with it when it is pressed.
                    var half = b.Face.Rect.sizeDelta * 0.5f / Kit.U;
                    b.Icon = Kit.Icon(at, "Icon", null, half.x, half.y, 29f).gameObject.AddComponent<SkinImage>();
                    b.Dial = Kit.Dial(at, "Dial", "disc", half.x, half.y, 41f, new Color(0.01f, 0.02f, 0.03f, 0.74f));
                    b.Seconds = Kit.Text(at, "Seconds", half.x, half.y, "", 21f, Ink.Text, Face.Bold, Side.Centre).Halo();
                    b.Flash = Kit.Middle(at, "Flash", "disc", half.x, half.y);
                    Kit.PlaceMiddle(b.Flash.rectTransform, half.x, half.y, 43f, 43f);
                    b.Flash.color = new Color(1f, 0.97f, 0.85f, 0f);
                    UITooltip.Bind(b.Face.gameObject, () => PowerTooltip(index, slot));
                    row.Buttons[p] = b;
                }
                _castRows[r] = row;
            }
            _castRoot.gameObject.SetActive(false);
        }

        private void HideCastBar()
        {
            if (_castRoot != null && _castRoot.gameObject.activeSelf) _castRoot.gameObject.SetActive(false);
        }

        /// <summary>Which buttons stand in the column, and what is on them. Called
        /// from Refresh (0.25 s), after the row sects are known.</summary>
        private void RefreshCastBar()
        {
            if (!_unlocked || !_hasState) { HideCastBar(); return; }
            int lowest = -1;
            for (int r = 0; r < _castRows.Length; r++)
            {
                var row = _castRows[r];
                string sectId = _rowSect[r];
                var sect = sectId != null ? _state.Get(SectConfig.IndexOf(sectId)) : default;
                int last = 0;
                for (int p = 0; p < 3; p++)
                {
                    int slot = p + 1;
                    bool lit = sectId != null && sect.IsSlotUnlocked(slot);
                    Kit.SetActive(row.Buttons[p].Face, lit);
                    if (!lit) continue;
                    last = slot;
                    row.Buttons[p].Icon.Show(SectSigns.Power(
                        SectActivePowerHelper.CurrentSpec(_em, _faction, sectId, slot, out _).Name), true);
                }
                Kit.SetActive(row.Root, last > 0);
                if (last == 0) continue;
                lowest = r;
                row.Emblem.Show(SectSigns.Emblem(sectId), true);
                Kit.Place(row.Line, 0f, CastTop - CastRowH * r - 0.75f, CastFirst + CastPitch * (last - 1), 1.5f);
            }
            bool some = lowest >= 0;
            if (_castRoot.gameObject.activeSelf != some) _castRoot.gameObject.SetActive(some);
            if (some) SeatCastColumn(lowest);
        }

        /// <summary>The column stands at the middle of the left edge, and rises when its
        /// last row would reach the bottom panel.</summary>
        private void SeatCastColumn(int lowest)
        {
            float half = ((RectTransform)transform).rect.height * 0.5f / Kit.U;
            float foot = half + CastTop - CastRowH * lowest - 34f - Kit.ScreenH * 0.5f;
            _castRoot.anchoredPosition = new Vector2(0f, Mathf.Max(0f, MatchDock.Top + 24f - foot) * Kit.U);
        }

        /// <summary>Every frame: the dials, the times and the ready flashes.</summary>
        private void UpdateCastBar()
        {
            if (_castRoot == null || !_castRoot.gameObject.activeSelf || !_hasState || !TryWorld()) return;
            float now = Time.unscaledTime;
            for (int r = 0; r < _castRows.Length; r++)
            {
                string sectId = _rowSect[r];
                if (sectId == null) continue;
                for (int p = 0; p < 3; p++)
                {
                    var b = _castRows[r].Buttons[p];
                    if (!b.Face.gameObject.activeSelf) continue;
                    int slot = p + 1;
                    float rem = SectActivePowerHelper.CooldownRemaining(_em, _faction, sectId, slot);
                    bool ready = rem <= 0f && _templeStanding;
                    if (rem > 0f)
                    {
                        var spec = SectActivePowerHelper.CurrentSpec(_em, _faction, sectId, slot, out _);
                        float total = SectActivePowerHelper.EffectiveCooldown(_em, _faction, sectId, spec.Cooldown);
                        b.Dial.fillAmount = total > 0f ? Mathf.Clamp01(rem / total) : 1f;
                        string text = CooldownText(rem);
                        if (b.Seconds.text != text) b.Seconds.text = text;
                    }
                    else { b.Dial.fillAmount = 0f; if (b.Seconds.text.Length > 0) b.Seconds.text = ""; }
                    b.Face.Chosen = ready;
                    b.Face.Faint = !_templeStanding;
                    b.Icon.Image.color = Kit.Seen(new Color(1f, 1f, 1f, rem > 0f ? 0.25f : _templeStanding ? 1f : 0.35f));

                    string key = CastKey(sectId, slot);
                    bool seen = _castWasReady.TryGetValue(key, out bool wasReady);
                    // Ready again, or lit for the first time in a running match.
                    if (ready && (seen ? !wasReady : _castSeeded)) _castFlashAt[key] = now;
                    _castWasReady[key] = ready;

                    // Two pulses in FlashSeconds, bright at the first frame.
                    float t = _castFlashAt.TryGetValue(key, out float at) ? now - at : -1f;
                    float a = t >= 0f && t < FlashSeconds ? Mathf.Abs(Mathf.Sin(t / FlashSeconds * 2f * Mathf.PI)) : 0f;
                    var c = b.Flash.color; c.a = 0.8f * a; b.Flash.color = Kit.Seen(c);
                    b.Face.Scale = Vector3.one * (1f + 0.14f * a);
                }
            }
            _castSeeded = true;
        }

        /// <summary>"42" under a minute, "2:05" from a minute up.</summary>
        private static string CooldownText(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            return s >= 60 ? (s / 60) + ":" + (s % 60).ToString("00") : s.ToString();
        }

        private void CastFromColumn(int rowIndex, int slot)
        {
            string sectId = _rowSect[rowIndex];
            if (sectId != null && TryWorld()) BeginCast(sectId, slot);
        }
    }
}
