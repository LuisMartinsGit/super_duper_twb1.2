// ActionsPanelPrefabBinder.Skills.cs
// Tray A while units are selected: what they can do OF THEIR OWN - the skills
// they use by themselves (TheWaningBorder.Abilities.UnitSkills: Charge, Shield
// Wall, Parry, Reckless Attack ...) and the abilities they cast (UnitAbilityRows:
// a hero's, a Litharch's). What every unit can be told is next door in tray B,
// and looks different (ActionsPanelPrefabBinder.Controls.cs; developer,
// 2026-12-26: "a clear distinction ... between unit general controls and unit
// skill and ability buttons").
//
// EVERY KIND OF UNIT STANDS OVER ITS OWN SKILLS. A mixed selection is a row of
// coins - picture and number - and under each coin that kind's skills. Clicking
// a coin puts that kind on the card (UnitRosterFocus) and lights its column. One
// kind alone fills the tray: its skills large, with their names and what they
// are doing (developer, 2026-11-29: "the icons should stretch to fill").
//
// A SKILL BUTTON SAYS THREE THINGS:
//   * a dark dial sweeps over it while it recharges, with the seconds on top (a
//     skill that counts swings counts down the swings);
//   * it burns gold while its effect is running;
//   * the small SWITCH under it is its automatic use: lit, the unit uses it by
//     itself (the default). A click on the switch, or a right-click on the
//     skill, turns it off or on for every selected unit of that kind; a kind
//     that is part on, part off shows it half lit, and the click turns the rest
//     on first. A LEFT-CLICK on the skill uses it now where that is possible
//     (Volleys, the horns, the sprint, Ranging Shot, abilities), whatever the
//     switch says.
// A hero's lesser abilities cast themselves and cannot be switched: their
// switch is lit and does not answer.
//
// A UNIT HAS AT MOST THREE SKILLS (developer, 2026-11-29); only the Cannon has
// four, its own two and the Siege Yard's (2026-12-28). Galloping and the
// Full Gallop sprint are one research and one button: it sprints on a
// left-click, is gold while the rider gallops or sprints, and its switch turns
// both off or on.
//
// The switch itself is simulation state (UnitSkillSwitches) and changes only
// through the SetSkillAutoCast lockstep command; this file reads it.

using System.Collections.Generic;
using TMPro;
using Unity.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Issuing;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    /// <summary>Hands a right-click on an action cell to the panel. The
    /// Button beside it keeps the left click.</summary>
    internal sealed class ActionSlotRightClick : MonoBehaviour, IPointerClickHandler
    {
        public System.Action OnRight;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Right) OnRight?.Invoke();
        }
    }

    public sealed partial class ActionsPanelPrefabBinder
    {
        /// <summary>A unit never shows more than this many automatic skills.</summary>
        private const int MaxSkillsPerUnit = 4;
        /// <summary>Kinds of unit the tray has room for; the rest of a wilder mix
        /// is still selected, only not drawn.</summary>
        private const int MaxKinds = 8;
        private const int MaxRowsPerKind = 8;
        /// <summary>Units of a kind asked for a ready ability before giving up.</summary>
        private const int CastersAsked = 16;

        /// <summary>One button: an automatic skill of a kind, or one of its abilities.</summary>
        private struct SkillRow
        {
            public UnitSkillInfo Info;      // the first holder's
            public int Holders, On;
            public Entity Caster;           // first holder that could cast it now
            public int CasterSlot;
            /// <summary>The button also stands for Galloping (the Full
            /// Gallop research's passive half).</summary>
            public bool WithGalloping;
            public bool IsAbility;
            public UnitAbilityRow Ability;
        }

        /// <summary>One kind of unit in the selection.</summary>
        private sealed class Kind
        {
            public string Name;
            public int Count;
            public Entity First;
            public readonly List<Entity> Units = new List<Entity>(16);
            public readonly List<SkillRow> Rows = new List<SkillRow>(MaxRowsPerKind);
        }

        private sealed class KindCoin
        {
            public SkinButton Face;
            public Image Icon, Column;
            public TMP_Text Count;
            public string Name;
        }

        private sealed class SkillCell
        {
            public RectTransform Root;
            public SkinButton Face, Switch;
            public Image Icon, Sweep;
            public TMP_Text Count, Name, State;
            public System.Action Use, Flip;
            public string Tooltip;
            public float Left, Total;       // seconds still to wait, running down between refreshes
            public bool Clock, Working;
        }

        private RectTransform _skillsRoot, _coinsRoot, _cellsRoot;
        private readonly KindCoin[] _coins = new KindCoin[MaxKinds];
        private readonly List<SkillCell> _cells = new List<SkillCell>(24);
        private TMP_Text _noSkills, _passive;
        private string _passiveTip;
        private readonly List<Kind> _kinds = new List<Kind>(MaxKinds);
        private readonly List<Kind> _kindPool = new List<Kind>();
        private readonly List<UnitSkillInfo> _skillScratch = new List<UnitSkillInfo>(12);
        private readonly List<UnitAbilityRow> _abilityScratch = new List<UnitAbilityRow>(MaxRowsPerKind);

        private void BuildSkills()
        {
            _skillsRoot = Kit.Fill(_trayA, "Skills");
            // What the little switches mean, once, at the end of the caption.
            var legend = Kit.Fill(_skillsRoot, "Legend");
            Kit.Middle(legend, "Switch", "switch_1", MatchDock.AX + MatchDock.AW - 96f, CaptionY - 0.5f, 0.56f);
            Kit.Text(legend, "Text", MatchDock.AX + MatchDock.AW - 3f, CaptionY, Loc.T("used by itself"), 13.5f, Ink.Dim, Face.Text, Side.Right, 82f).Shrink();

            _coinsRoot = Kit.Fill(_skillsRoot, "Coins");
            for (int i = 0; i < MaxKinds; i++)
            {
                var c = _coins[i] = new KindCoin();
                c.Column = Kit.Flat(_coinsRoot, "Column" + i, Color.white);
                c.Column.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0.13f);
                c.Face = Kit.Press(_coinsRoot, "Kind" + i, "coin", 0f, 0f, 0.9f, () => FocusKind(c.Name));
                c.Icon = Portrait(c.Face.transform, 24f * 0.9f, CoinR * 0.9f);
                c.Count = CoinCount(c.Face.transform);
                UITooltip.Bind(c.Face.gameObject, () => "<b>" + Loc.T(c.Name) + "</b>\n"
                    + Loc.T("Click to read this kind of unit on the left."));
            }
            // Named for the tutorial, which hides the abilities until they matter.
            _cellsRoot = Kit.Fill(_skillsRoot, "GameUI_SpellsPanel");
            _noSkills = Kit.Text(_skillsRoot, "None", MatchDock.AX + MatchDock.AW * 0.5f, MatchDock.AY + MatchDock.AH * 0.5f, "",
                15f, Ink.Dim, Face.Text, Side.Centre, 260f);
            _passive = Kit.Text(_skillsRoot, "Passive", MatchDock.AX + MatchDock.AW * 0.5f, MatchDock.AY + 15f, "",
                14f, Ink.Dim, Face.Text, Side.Centre, 272f).Shrink();
            _passive.raycastTarget = true;
            UITooltip.Bind(_passive.gameObject, () => _passiveTip);
        }

        private static void FocusKind(string name)
            => UnitRosterFocus.FocusedName = UnitRosterFocus.FocusedName == name ? null : name;

        // ── what the selection has ──

        /// <summary>The kinds of owned units in the selection, each with its skills
        /// and abilities, in the order they were selected.</summary>
        private void CollectKinds(EntityManager em, List<Entity> sel)
        {
            foreach (var k in _kinds) { k.Units.Clear(); k.Rows.Clear(); _kindPool.Add(k); }
            _kinds.Clear();
            var local = GameSettings.LocalPlayerFaction;
            for (int i = 0; sel != null && i < sel.Count; i++)
            {
                var e = sel[i];
                if (!em.Exists(e) || !em.HasComponent<UnitTag>(e) || em.HasComponent<BuildingTag>(e)
                    || !em.HasComponent<Health>(e) || !em.HasComponent<FactionTag>(e)
                    || em.GetComponentData<FactionTag>(e).Value != local) continue;
                string name = EntityInfoExtractor.GetSelectionDisplayName(e, em);
                Kind kind = null;
                foreach (var k in _kinds) if (k.Name == name) { kind = k; break; }
                if (kind == null)
                {
                    int last = _kindPool.Count - 1;
                    kind = last >= 0 ? _kindPool[last] : new Kind();
                    if (last >= 0) _kindPool.RemoveAt(last);
                    kind.Name = name;
                    kind.Count = 0;
                    kind.First = e;
                    _kinds.Add(kind);
                }
                kind.Count++;
                kind.Units.Add(e);
            }
            foreach (var k in _kinds) CollectSkills(em, k);
        }

        private void CollectSkills(EntityManager em, Kind kind)
        {
            foreach (var e in kind.Units)
            {
                _skillScratch.Clear();
                UnitSkills.Collect(em, e, _skillScratch);

                // Galloping rides on the Full Gallop button.
                int gallop = -1, sprint = -1;
                for (int k = 0; k < _skillScratch.Count; k++)
                {
                    if (_skillScratch[k].Id == UnitSkillId.Galloping) gallop = k;
                    else if (_skillScratch[k].Id == UnitSkillId.FullGallop) sprint = k;
                }
                bool merged = gallop >= 0 && sprint >= 0;
                if (merged)
                {
                    // Galloping now: the button is gold.
                    var s = _skillScratch[sprint];
                    if (_skillScratch[gallop].Phase == UnitSkillPhase.Active) s.Phase = UnitSkillPhase.Active;
                    _skillScratch[sprint] = s;
                    _skillScratch.RemoveAt(gallop);
                }

                int shown = 0;
                for (int k = 0; k < _skillScratch.Count && shown < MaxSkillsPerUnit; k++, shown++)
                {
                    var info = _skillScratch[k];
                    int at = -1;
                    for (int r = 0; r < kind.Rows.Count; r++)
                        if (kind.Rows[r].Info.Id == info.Id) { at = r; break; }
                    var row = at >= 0 ? kind.Rows[at]
                        : new SkillRow { Info = info, Caster = Entity.Null, CasterSlot = -1 };
                    row.Holders++;
                    if (info.On) row.On++;
                    if (merged && info.Id == UnitSkillId.FullGallop) row.WithGalloping = true;
                    if (row.Caster == Entity.Null && info.Manual && info.CardSlot >= 0
                        && AbilityQuery.CooldownRemaining(em, e, info.CardSlot) <= 0f)
                    {
                        row.Caster = e;
                        row.CasterSlot = info.CardSlot;
                    }
                    if (at >= 0) kind.Rows[at] = row; else kind.Rows.Add(row);
                }
            }
            // In id order: a unit's skills keep their places whatever else
            // is selected with it.
            kind.Rows.Sort((a, b) => ((int)a.Info.Id).CompareTo((int)b.Info.Id));

            // The abilities, below the skills. One button for the whole kind: it
            // casts with a unit that is ready, if any is.
            if (!UnitAbilityRows.Has(em, kind.First)) { AddShardrootRows(em, kind); return; }
            int first = kind.Rows.Count;
            for (int i = 0; i < kind.Units.Count && i < CastersAsked; i++)
            {
                _abilityScratch.Clear();
                UnitAbilityRows.Collect(em, kind.Units[i], _abilityScratch);
                foreach (var a in _abilityScratch)
                {
                    int at = -1;
                    for (int r = first; r < kind.Rows.Count; r++)
                        if (kind.Rows[r].Ability.Slot == a.Slot && kind.Rows[r].Ability.Serve == a.Serve) { at = r; break; }
                    if (at < 0)
                    {
                        if (kind.Rows.Count < MaxRowsPerKind) kind.Rows.Add(new SkillRow { IsAbility = true, Ability = a });
                    }
                    else if (!kind.Rows[at].Ability.Ready && a.Ready)
                        kind.Rows[at] = new SkillRow { IsAbility = true, Ability = a };
                }
            }
            AddShardrootRows(em, kind);
        }

        // ── drawing them ──

        /// <summary>Both trays for a selection of units. False: nothing of ours in it.</summary>
        private bool RenderUnits(EntityManager em)
        {
            var sel = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            CollectKinds(em, sel);
            if (_kinds.Count == 0) return false;

            // Runai caravans: their cargo and The Call, on the grid (Caravans.cs).
            // No orders tray beside them: nobody walks a caravan about.
            if (RenderCaravanGrid(em))
            {
                SetMode(TrayMode.Palette);
                Kit.SetActive(_side, false);
                Say(_captionA, Loc.T("Cargo and escort"));
                bool army = _kinds.Count > 1;
                if (army) RenderControls(em, sel);
                ShowB(army ? TrayContent.Controls : TrayContent.None);
                Show(true, army);
                return true;
            }

            // A Feraldis great unit has its runes: they use the grid (Runes.cs).
            if (RenderUnitGrid(em, sel))
            {
                SetMode(TrayMode.Palette);
                Kit.SetActive(_side, false);
                Say(_captionA, Loc.T("Runes"));
            }
            else
            {
                Kit.SetActive(_side, true);
                SetMode(TrayMode.Skills);
                PaintSkills(em);
            }
            RenderControls(em, sel);
            ShowB(TrayContent.Controls);
            Show(true, true);
            return true;
        }

        private void PaintSkills(EntityManager em)
        {
            int used = 0;
            bool army = _kinds.Count > 1;
            if (army) used = PaintArmy(em);
            else used = PaintOne(em, _kinds[0]);
            for (int i = used; i < _cells.Count; i++) Kit.SetActive(_cells[i].Root, false);
            if (!army) foreach (var c in _coins) { Kit.SetActive(c.Face, false); Kit.SetActive(c.Column, false); }
            Say(_noSkills, used == 0 && !army ? Loc.T("No skills of its own") : "");
        }

        /// <summary>A column for every kind: its coin, and its skills under it.</summary>
        private int PaintArmy(EntityManager em)
        {
            Say(_passive, "");
            int n = Mathf.Min(_kinds.Count, MaxKinds), rows = 1;
            for (int i = 0; i < n; i++) rows = Mathf.Max(rows, _kinds[i].Rows.Count);
            float pitch = Mathf.Min(52f, (MatchDock.AW - 12f) / n);
            float step = Mathf.Min(51f, (MatchDock.AH - 54f) / rows);
            float k = Mathf.Min(1f, Mathf.Min((pitch - 5f) / 47f, step / 51f));
            float x0 = MatchDock.AX + (MatchDock.AW - pitch * n) * 0.5f + pitch * 0.5f;
            float top = MatchDock.AY + MatchDock.AH;
            string lit = UnitRosterFocus.ResolveFocusName(UnitRosterFocus.BuildGroups(em));

            int used = 0;
            for (int i = 0; i < MaxKinds; i++)
            {
                var c = _coins[i];
                bool on = i < n;
                Kit.SetActive(c.Face, on);
                Kit.SetActive(c.Column, on && _kinds[i].Name == lit);
                if (!on) continue;
                var kind = _kinds[i];
                float x = x0 + pitch * i;
                c.Name = kind.Name;
                c.Face.Rect.anchoredPosition = new Vector2(x, top - 25f) * Kit.U;
                c.Face.Chosen = kind.Name == lit;
                Kit.Place(c.Column.rectTransform, x - pitch * 0.5f + 1f, MatchDock.AY + 4f, pitch - 2f, MatchDock.AH - 8f);
                CoinPicture(em, c.Icon, kind, 0.9f);
                Say(c.Count, kind.Count > 1 ? kind.Count.ToString() : "");
                for (int r = 0; r < kind.Rows.Count; r++)
                    PaintSkill(Cell(used++), kind, kind.Rows[r], x, top - 68f - (step - 51f * k) * 0f - r * step, 0.6f * k, false);
            }
            return used;
        }

        /// <summary>One kind of unit has the tray to itself.</summary>
        private int PaintOne(EntityManager em, Kind kind)
        {
            Say(_passive, UnitAbilityRows.Passives(em, kind.First, out _passiveTip) ?? "");
            int n = kind.Rows.Count;
            if (n == 0) return 0;
            int cols = n <= 6 ? 3 : 4, lines = (n + cols - 1) / cols;
            float k = lines == 1 ? 0.94f : cols == 3 ? 0.70f : 0.62f;
            float pitch = MatchDock.AW / Mathf.Max(3, Mathf.Min(n, cols));
            for (int i = 0; i < n; i++)
            {
                int inLine = Mathf.Min(cols, n - i / cols * cols);
                float x0 = MatchDock.AX + (MatchDock.AW - pitch * inLine) * 0.5f + pitch * 0.5f;
                float y = lines == 1 ? MatchDock.AY + 131f : MatchDock.AY + MatchDock.AH - 36f - i / cols * 94f;
                PaintSkill(Cell(i), kind, kind.Rows[i], x0 + pitch * (i % cols), y, k, true, lines == 1);
            }
            return n;
        }

        private void CoinPicture(EntityManager em, Image icon, Kind kind, float k)
        {
            Sprite face = Portraits.Unit(em, kind.First), sign = null;
            if (face == null && _symbols != null && !_symbols.TryGetValue(kind.Name, out sign)) _symbols.TryGetValue("Unit", out sign);
            Portraits.Seat(icon, face, sign, true, CoinR * k, 2f * CoinR * k);
        }

        // ── one skill ──

        private const float SkillField = 72f;            // the drawn field of a skill piece, in points

        private SkillCell Cell(int i)
        {
            while (_cells.Count <= i) _cells.Add(MakeSkillCell(_cells.Count));
            return _cells[i];
        }

        private SkillCell MakeSkillCell(int i)
        {
            var c = new SkillCell { Root = Kit.Rect(_cellsRoot, "Skill" + i) };
            Kit.PlaceMiddle(c.Root, 0f, 0f, 0f, 0f);
            c.Face = Kit.Press(c.Root, "Field", "skill", 0f, 0f, 1f, () => c.Use?.Invoke());
            c.Face.Bind("skill", 0, 0, 1, 2);
            c.Face.Rect.anchorMin = c.Face.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            float half = c.Face.Rect.sizeDelta.x / Kit.U * 0.5f;
            c.Icon = Kit.Icon(c.Face.transform, "ICON", null, half, half, 42f);
            c.Sweep = Kit.Piece(c.Face.transform, "Sweep", "box");
            c.Sweep.color = Kit.Seen(SweepShade);
            Kit.PlaceMiddle(c.Sweep.rectTransform, half, half, SkillField - 7f, SkillField - 7f);
            c.Sweep.type = Image.Type.Filled;
            c.Sweep.fillMethod = Image.FillMethod.Radial360;
            c.Sweep.fillOrigin = (int)Image.Origin360.Top;
            c.Sweep.fillClockwise = false;
            c.Sweep.fillAmount = 0f;
            c.Count = Kit.Text(c.Face.transform, "Count", half, half, "", 33f, Ink.Free, Face.Bold, Side.Centre, 60f);
            c.Count.color = Color.white;
            c.Count.Halo();
            c.Switch = Kit.Press(c.Root, "Switch", "switch", 0f, 0f, 1f, () => c.Flip?.Invoke());
            c.Switch.Bind("switch", 0, 0, 1, 1);
            c.Switch.Rect.anchorMin = c.Switch.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            // A finger's breadth round the switch, not only its few points of height.
            c.Switch.GetComponent<Image>().raycastPadding = new Vector4(0f, -4f, 0f, 0f);
            c.Name = Kit.Text(c.Root, "Name", 0f, 0f, "", 15.5f, Ink.Text, Face.Bold, Side.Centre, 94f).Shrink(0.66f);
            // A long name takes two lines before it takes a smaller hand.
            c.Name.textWrappingMode = TextWrappingModes.Normal;
            c.Name.lineSpacing = -14f;
            c.State = Kit.Text(c.Root, "State", 0f, 0f, "", 13.5f, Ink.Dim, Face.Text, Side.Centre, 92f).Shrink();
            foreach (var t in new[] { c.Name, c.State })
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            c.Face.gameObject.AddComponent<ActionSlotRightClick>().OnRight = () => c.Flip?.Invoke();
            UITooltip.Bind(c.Face.gameObject, () => c.Tooltip);
            UITooltip.Bind(c.Switch.gameObject, () => c.Tooltip);
            return c;
        }

        private void PaintSkill(SkillCell c, Kind kind, SkillRow row, float x, float y, float k, bool named, bool state = false)
        {
            Kit.SetActive(c.Root, true);
            c.Root.anchoredPosition = new Vector2(x, y) * Kit.U;
            var scale = new Vector3(k, k, 1f);
            c.Face.Scale = scale;
            float drop = (SkillField * 0.5f + 11f) * k;
            c.Switch.Scale = scale * 0.98f;
            c.Switch.Rect.anchoredPosition = new Vector2(0f, -drop) * Kit.U;
            Kit.SetActive(c.Name, named);
            Kit.SetActive(c.State, named && state);
            if (named)
            {
                c.Name.rectTransform.anchoredPosition = new Vector2(0f, -drop - (state ? 23f : 16f)) * Kit.U;
                c.Name.rectTransform.sizeDelta = new Vector2(94f, state ? 31f : 27f) * Kit.U;
                c.State.rectTransform.anchoredPosition = new Vector2(0f, -drop - 46f) * Kit.U;
            }
            if (row.IsAbility) PaintAbility(c, row.Ability);
            else PaintAutomatic(c, kind, row);
        }

        private void PaintAutomatic(SkillCell c, Kind kind, SkillRow row)
        {
            var info = row.Info;
            bool allOn = row.On == row.Holders, noneOn = row.On == 0;
            string name = Loc.T(info.Name);
            c.Tooltip = SkillTooltip(info, row, name);
            SetSkillIcon(c, SkillIconKey(info), noneOn && info.Phase != UnitSkillPhase.Active);

            UnitSkillId id = info.Id;
            Entity caster = row.Caster;
            int casterSlot = row.CasterSlot;
            c.Use = !info.Manual ? null : (System.Action)(() =>
            {
                var em = EM(out bool ok);
                if (!ok) return;
                if (id == UnitSkillId.RangingShot)
                {
                    if (!CommandRouter.IssueRangingShot(em, OwnFaction(em)))
                        PlayerNotificationSystem.NotifyError(Loc.T("Ranging Shot is not ready"));
                }
                else if (caster == Entity.Null || !em.Exists(caster)
                         || !CommandRouter.IssueUnitAbilitySlot(em, caster, casterSlot))
                    PlayerNotificationSystem.NotifyError(string.Format(Loc.T("{0} is not ready"), name));
                _timer = RefreshInterval;
            });

            // Part on, part off: a click turns the rest on first.
            bool turnOn = !allOn, withGalloping = row.WithGalloping;
            string kindName = kind.Name;
            c.Flip = () =>
            {
                var em = EM(out bool ok);
                if (!ok) return;
                var units = UnitsOfKind(em, kindName);
                var faction = GameSettings.LocalPlayerFaction;
                SelectionOrders.IssueSkillAutoCastToOwnedUnits(em, units, id, turnOn, faction);
                // One button, both halves of the Full Gallop research.
                if (withGalloping)
                    SelectionOrders.IssueSkillAutoCastToOwnedUnits(em, units, UnitSkillId.Galloping, turnOn, faction);
                _timer = RefreshInterval;   // repaint the switch now
            };
            Kit.SetActive(c.Switch, true);
            c.Switch.Usable = true;
            c.Switch.Chosen = !noneOn;
            c.Switch.GetComponent<Image>().color = allOn || noneOn ? Color.white : Kit.Seen(new Color(1f, 1f, 1f, 0.55f));

            // The dial and the seconds over it; gold while it runs. A swing count
            // that no longer runs - the skill is off - is not shown.
            bool active = info.Phase == UnitSkillPhase.Active;
            bool recharging = info.Phase == UnitSkillPhase.Recharging && info.Total > 0f && !(noneOn && info.CountsSwings);
            Clock(c, active, recharging, info.Remaining, info.Total, info.CountsSwings);
            Say(c.Name, name);
            Say(c.State, active ? Loc.T("at work")
                : recharging ? info.CountsSwings
                    ? string.Format(Loc.T("{0} more blows"), Mathf.RoundToInt(info.Remaining))
                    : string.Format(Loc.T("{0} seconds"), Mathf.CeilToInt(info.Remaining))
                : info.Manual ? Loc.T("click to use") : noneOn ? Loc.T("switched off") : Loc.T("ready"));
        }

        private void PaintAbility(SkillCell c, UnitAbilityRow a)
        {
            c.Tooltip = a.Tooltip;
            SetSkillIcon(c, a.Icon, false);
            c.Use = a.Ready ? () => { UnitAbilityRows.Cast(a); _timer = RefreshInterval; } : (System.Action)null;
            c.Flip = null;
            // It casts itself, and that is not the player's to change.
            Kit.SetActive(c.Switch, a.ByItself);
            c.Switch.Usable = false;
            c.Switch.GetComponent<Image>().color = Kit.Seen(new Color(1f, 1f, 1f, 0.6f));
            bool channel = a.Channel >= 0f;
            Clock(c, channel, !channel && a.Left > 0f, a.Left, a.Total, false);
            if (channel) { c.Sweep.fillAmount = 1f - a.Channel; c.Clock = false; }
            Say(c.Name, a.Name);
            Say(c.State, channel ? Loc.T("casting") : a.Left > 0f ? string.Format(Loc.T("{0} seconds"), Mathf.CeilToInt(a.Left))
                : a.State ?? (a.ByItself ? Loc.T("ready") : Loc.T("click to use")));
        }

        private void SetSkillIcon(SkillCell c, string key, bool dim)
        {
            Sprite s = UISkins.Icon(key);
            if (s == null)
            {
                var tex = ActionIcons.Tech(key);
                if (tex != null) s = PlainSprite(new ActionButton { Icon = tex });
                // A flat pictogram the Siege Yard shows for the same research.
                else if (_symbols != null && _symbols.TryGetValue(key, out var flat) && flat != null)
                    s = UISkins.TryIcon(flat.name, out var own) ? own : flat;
            }
            if (c.Icon.sprite != s) c.Icon.sprite = s;
            c.Icon.enabled = s != null;
            c.Icon.color = dim ? Kit.Seen(new Color(0.8f, 0.8f, 0.8f, 0.55f)) : Color.white;
        }

        private static void Clock(SkillCell c, bool working, bool recharging, float left, float total, bool counts)
        {
            c.Working = working;
            c.Face.Chosen = working;
            c.Left = left;
            c.Total = total;
            c.Clock = !counts && left > 0f;
            c.Sweep.fillAmount = recharging && total > 0f ? Mathf.Clamp01(left / total) : 0f;
            Say(c.Count, recharging ? (counts ? Mathf.RoundToInt(left) : Mathf.CeilToInt(left)).ToString()
                : working && left > 0f ? Mathf.CeilToInt(left).ToString() : "");
            if (c.Count.text.Length > 0) c.Icon.color = Kit.Seen(new Color(1f, 1f, 1f, 0.28f));       // the figure is what is read now
        }

        /// <summary>Every frame: the dials run on between two refreshes, and what is
        /// at work breathes.</summary>
        private void UpdateSkillClocks()
        {
            if (_mode != TrayMode.Skills) return;
            float breath = 0.90f + 0.10f * Mathf.Sin(Time.unscaledTime * 4.2f);
            for (int i = 0; i < _cells.Count; i++)
            {
                var c = _cells[i];
                if (!c.Root.gameObject.activeSelf) continue;
                c.Face.GetComponent<Image>().color = c.Working ? new Color(breath, breath, breath, 1f) : Color.white;
                if (!c.Clock) continue;
                c.Left = Mathf.Max(0f, c.Left - Time.deltaTime);
                if (!c.Working && c.Total > 0f) c.Sweep.fillAmount = c.Left / c.Total;
            }
        }

        private readonly List<Entity> _kindUnits = new List<Entity>(64);

        /// <summary>The selected units of one kind, as the selection stands now.</summary>
        private List<Entity> UnitsOfKind(EntityManager em, string name)
        {
            _kindUnits.Clear();
            var sel = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            for (int i = 0; sel != null && i < sel.Count; i++)
            {
                var e = sel[i];
                if (!em.Exists(e) || !em.HasComponent<UnitTag>(e) || !em.HasComponent<Health>(e)) continue;
                if (EntityInfoExtractor.GetSelectionDisplayName(e, em) == name) _kindUnits.Add(e);
            }
            return _kindUnits;
        }

        /// <summary>The picture of a skill: its research's icon. The cavalry's
        /// Charge shares the infantry's.</summary>
        private static string SkillIconKey(in UnitSkillInfo info)
            => info.Id == UnitSkillId.Charge ? "Charge" : info.TechId;

        private static string SkillTooltip(in UnitSkillInfo info, in SkillRow row, string name)
        {
            var sb = new System.Text.StringBuilder(256);
            sb.Append("<b>").Append(name).Append("</b>  ").Append(SkinText.Tag(Ink.Dim))
              .Append(Loc.T("automatic skill")).Append("</color>");

            var tech = TechCatalog.GetTechnology(info.TechId);
            if (tech != null && !string.IsNullOrEmpty(tech.desc))
                sb.Append('\n').Append(Loc.T(tech.desc));

            sb.Append('\n');
            switch (info.Phase)
            {
                case UnitSkillPhase.Active:
                    sb.Append(SkinText.Tag(Ink.Accent)).Append(Loc.T("In effect.")).Append("</color>");
                    break;
                case UnitSkillPhase.Recharging:
                    sb.Append("<color=#C08040>").Append(info.CountsSwings
                        ? string.Format(Loc.T("{0} more swings."), Mathf.RoundToInt(info.Remaining))
                        : string.Format(Loc.T("Recharging - {0}s."), Mathf.CeilToInt(info.Remaining)))
                      .Append("</color>");
                    break;
                default:
                    sb.Append(Loc.T("<color=#7FB069>Ready.</color>"));
                    break;
            }

            sb.Append('\n');
            if (row.On == row.Holders)
                sb.Append(SkinText.Tag(Ink.Accent)).Append(Loc.T("Automatic use: ON")).Append("</color>  ")
                  .Append(Loc.T("Right-click to turn it off."));
            else if (row.On == 0)
                sb.Append(SkinText.Tag(Ink.Dim)).Append(Loc.T("Automatic use: OFF")).Append("</color>  ")
                  .Append(Loc.T("Right-click to turn it on."));
            else
                sb.Append("<color=#9E8542>")
                  .Append(string.Format(Loc.T("Automatic use: ON for {0} of {1}"), row.On, row.Holders))
                  .Append("</color>  ").Append(Loc.T("Right-click to turn it on for all."));
            if (info.Manual) sb.Append('\n').Append(Loc.T("Left-click to use it now."));
            return sb.ToString();
        }
    }
}
