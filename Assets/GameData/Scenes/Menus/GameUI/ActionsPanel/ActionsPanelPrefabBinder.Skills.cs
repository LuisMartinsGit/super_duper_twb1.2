// ActionsPanelPrefabBinder.Skills.cs
// Unit mode: THE SELECTION'S AUTOMATIC SKILLS (2026-11-29). Every skill a
// selected military unit uses by itself (TheWaningBorder.Abilities.UnitSkills:
// Charge, Shield Wall, Parry, Reckless Attack, Deploy Stakes, Siege Screens,
// Ranging Shot, Choreographed Volleys, War Horn, Full Gallop) is a button on
// the units' panel:
//   * its icon is the icon of the research that grants it;
//   * a dark dial sweeps over it while it recharges, with the seconds left on
//     the strip under it; the cell turns gold while its effect is running;
//   * a gold frame and an "AUTO" tag mean the unit uses it by itself (the
//     default). RIGHT-CLICK switches that off or on for every selected unit
//     that has the skill - the frame goes, the tag reads "OFF" and the icon
//     dims. A selection that is part on, part off shows a dim frame and
//     how many are on;
//   * LEFT-CLICK uses a cast skill now (Volleys, the horns, Ranging Shot),
//     whether its automatic use is on or not.
//
// WHERE (developer, 2026-11-29: "the abilities go above the separator line"):
// in a strip of their own ABOVE the separator, in the empty top of the frame;
// the formations and the stances keep the grid below it. The strip's first
// row sits on the line and more stack above it for a mixed selection. With
// more than one row the SEPARATOR MOVES DOWN a row (developer, same day:
// "move the separator vertically so that the whole army skills fit"): the
// formations drop to the grid's middle row, directly above the stances.
//
// THE BUTTONS FILL THAT AREA (developer, 2026-11-29: "the icons should
// stretch to fill the entire upper portion of the panel"): the cells are
// square and as large as the count allows between the separator and the top
// of the frame - three skills are three large buttons, a whole army's are
// smaller ones (LayoutSkillArea picks the column count).
//
// THE HIGHLIGHTED UNIT (developer, same day: "when the whole army is
// selected, the player can still highlight units, the action UI should show
// the skills of the highlighted unit"): a click on a portrait of the roster
// (UnitRosterFocus.FocusedName) narrows the strip to that unit type - its
// skills, its cooldowns, and the switch and the cast go to that type only.
// Clicking the portrait again gives the whole selection back.
//
// A UNIT HAS AT MOST THREE SKILLS, so at most three buttons (developer, same
// day). Galloping and the Full Gallop sprint are one research and one button:
// it sprints on a left-click, is gold while the rider gallops or sprints, and
// its switch turns both off or on.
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
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Data;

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
        /// <summary>A unit never shows more than this many skills.</summary>
        private const int MaxSkillsPerUnit = 3;
        /// <summary>The strip above the separator: up to three rows of the
        /// grid's five columns (the third fits once the separator is lowered).</summary>
        private const int SkillStripRows = 3;
        private const int SkillStripCells = SkillStripRows * Cols;
        /// <summary>Clear of the frame's top border.</summary>
        private const float SkillAreaTopInset = 36f;
        /// <summary>A skill button grows to at most this many times the
        /// grid's own cell.</summary>
        private const float SkillCellMaxScale = 1.4f;

        /// <summary>What a skill cell adds to a slot: the autocast frame and
        /// tag, built the first time the slot shows a skill.</summary>
        private sealed class SkillChrome
        {
            public GameObject Frame;
            public Image[] Edges;
            public GameObject TagRoot;
            public Image TagBg;
            public TMP_Text Tag;
            public ActionSlotRightClick Relay;
            /// <summary>0 none, 1 on, 2 mixed. The frame pulses while 1.</summary>
            public byte Auto;
        }

        private readonly Dictionary<Slot, SkillChrome> _skillChrome = new Dictionary<Slot, SkillChrome>();

        /// <summary>One skill across the selection.</summary>
        private struct SkillRow
        {
            public UnitSkillInfo Info;      // the first holder's
            public int Holders, On;
            public Entity Caster;           // first holder that could cast it now
            public int CasterSlot;
            /// <summary>The button also stands for Galloping (the Full
            /// Gallop research's passive half).</summary>
            public bool WithGalloping;
        }

        private readonly List<UnitSkillInfo> _skillScratch = new List<UnitSkillInfo>(12);
        private readonly List<SkillRow> _skillRows = new List<SkillRow>(UnitSkills.Count);
        private bool _skillOverflowLogged;

        // The strip and its cells.
        /// <summary>Set by the refresh that drew skills; the strip is hidden
        /// by SetShown when a refresh did not (like the Vault's bars).</summary>
        private bool _skillsWanted;
        private RectTransform _skillArea;
        private GridLayoutGroup _skillLayout;
        private Slot[] _skillSlots;
        private readonly Vector3[] _corners = new Vector3[4];

        private static readonly Color AutoGold = new Color(1f, 0.82f, 0.30f, 1f);
        private static readonly Color AutoMixed = new Color(0.62f, 0.52f, 0.26f, 1f);
        private static readonly Color AutoMixedTag = new Color(0.93f, 0.86f, 0.62f, 1f);
        private static readonly Color AutoOffTag = new Color(0.72f, 0.70f, 0.66f, 1f);
        private static readonly Color ActiveTint = new Color(0.80f, 0.62f, 0.16f, 1f);

        // ── The strip above the separator ────────────────────────────────

        /// <summary>Called from Awake BEFORE any slot is bound: the strip's
        /// cells are pristine copies of the authored button, like the fourth
        /// row and the religion panel's.</summary>
        private void CreateSkillArea(GameObject template, Transform grid)
        {
            var go = new GameObject("SkillCells", typeof(RectTransform));
            _skillArea = (RectTransform)go.transform;
            _skillArea.SetParent(grid.parent, false);
            _skillArea.anchorMin = _skillArea.anchorMax = new Vector2(0.5f, 0.5f);
            _skillArea.pivot = Vector2.zero;
            GameUIKit.IgnoreLayout(go);

            _skillLayout = go.AddComponent<GridLayoutGroup>();
            // Centred in the area above the separator (LayoutSkillArea).
            _skillLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
            _skillLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
            _skillLayout.childAlignment = TextAnchor.MiddleCenter;
            _skillLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            _skillLayout.constraintCount = Cols;

            for (int i = 0; i < SkillStripCells; i++)
            {
                var clone = Instantiate(template, _skillArea);
                clone.name = "Skill_" + i;
            }
            go.SetActive(false);
        }

        private void BindSkillSlots()
        {
            if (_skillArea == null) return;
            _skillSlots = new Slot[_skillArea.childCount];
            for (int i = 0; i < _skillSlots.Length; i++)
            {
                _skillSlots[i] = BindSlot(_skillArea.GetChild(i));
                ClearSlot(_skillSlots[i]);
            }
        }

        /// <summary>No skills to show (not the unit mode, or a selection with
        /// none): the strip goes.</summary>
        private void HideSkillArea()
        {
            if (_skillArea != null && _skillArea.gameObject.activeSelf)
                _skillArea.gameObject.SetActive(false);
        }

        /// <summary>The strip is the whole area between the separator and
        /// the top of the frame, as wide as the grid; its <paramref name="n"/>
        /// cells are square and as large as fit, in whichever column count
        /// gives the largest.</summary>
        private void LayoutSkillArea(int n)
        {
            if (_skillArea == null || _gridRect == null || _gridLayout == null) return;
            var parent = _skillArea.parent as RectTransform;
            if (parent == null) return;

            _skillLayout.spacing = _spacingAuthored;

            _gridRect.GetWorldCorners(_corners);   // 0 bottom-left, 1 top-left, 2 top-right
            Vector3 gridTopLeft = parent.InverseTransformPoint(_corners[1]);
            Vector3 gridTopRight = parent.InverseTransformPoint(_corners[2]);
            float left = gridTopLeft.x + _gridLayout.padding.left;
            float bottom = gridTopLeft.y;
            if (_separatorRect != null && _separatorRect.gameObject.activeInHierarchy)
            {
                _separatorRect.GetWorldCorners(_corners);
                bottom = parent.InverseTransformPoint(_corners[1]).y;
            }
            bottom += _spacingAuthored.y * 0.5f;

            float width = Mathf.Max(gridTopRight.x - left,
                Cols * _cellAuthored.x + (Cols - 1) * _spacingAuthored.x);
            float height = Mathf.Max(parent.rect.yMax - SkillAreaTopInset - bottom, _cellAuthored.y);

            // The column count that gives the largest square cell.
            n = Mathf.Clamp(n, 1, SkillStripCells);
            float best = 0f; int bestCols = n;
            for (int c = 1; c <= n; c++)
            {
                int r = (n + c - 1) / c;
                float cell = Mathf.Min((width - (c - 1) * _spacingAuthored.x) / c,
                                       (height - (r - 1) * _spacingAuthored.y) / r);
                if (cell > best + 0.01f) { best = cell; bestCols = c; }
            }
            // ... but never more than a little larger than a formation button
            // (developer, 2026-11-29: "now they are too large, but that's the
            // correct idea").
            best = Mathf.Min(best, _cellAuthored.x * SkillCellMaxScale);
            var cellSize = new Vector2(best, best);
            if (_skillLayout.cellSize != cellSize) _skillLayout.cellSize = cellSize;
            if (_skillLayout.constraintCount != bestCols) _skillLayout.constraintCount = bestCols;

            var size = new Vector2(width, height);
            if (_skillArea.sizeDelta != size) _skillArea.sizeDelta = size;
            var pos = new Vector3(left, bottom, 0f);
            if (_skillArea.localPosition != pos) _skillArea.localPosition = pos;
        }

        /// <summary>
        /// More than one row of skills (a mixed army): the separator comes
        /// down one row so they all fit above it. The formations then take
        /// the grid's middle row, which is free unless the Shardroot's bearer
        /// is selected (its Enshrine / Drop live there) - with the bearer the
        /// separator stays where it is authored.
        /// </summary>
        private bool SkillsNeedLoweredSeparator(EntityManager em, List<Entity> sel)
        {
            if (_skillRows.Count <= Cols) return false;
            var local = GameSettings.LocalPlayerFaction;
            for (int i = 0; sel != null && i < sel.Count; i++)
            {
                var e = sel[i];
                if (!em.Exists(e) || !em.HasComponent<FactionTag>(e)
                    || em.GetComponentData<FactionTag>(e).Value != local) continue;
                if (TheWaningBorder.Entities.ShardrootEnshrine.IsBearer(em, e)) return false;
            }
            return true;
        }

        private void SetSeparatorLowered(bool lowered)
        {
            if (_separatorRect == null) return;
            var pos = new Vector2(_separatorPosAuthored.x,
                _separatorPosAuthored.y - (lowered ? _rowPitch : 0f));
            if (_separatorRect.anchoredPosition != pos) _separatorRect.anchoredPosition = pos;
        }

        // ── What the selection has ───────────────────────────────────────

        private readonly List<Entity> _skillSel = new List<Entity>(64);

        /// <summary>
        /// The units the strip speaks for: the whole selection, or - when the
        /// player highlighted a unit type on the roster - the selected units
        /// of that type only. (The roster's automatic tint, hero or majority,
        /// is not a highlight: only a click narrows the strip.)
        /// </summary>
        private List<Entity> SkillSelection(EntityManager em, List<Entity> sel)
        {
            string focus = UnitRosterFocus.FocusedName;
            if (focus == null || sel == null) return sel;
            _skillSel.Clear();
            for (int i = 0; i < sel.Count; i++)
            {
                var e = sel[i];
                if (!em.Exists(e) || !em.HasComponent<UnitTag>(e) || !em.HasComponent<Health>(e)) continue;
                if (EntityInfoExtractor.GetSelectionDisplayName(e, em) == focus) _skillSel.Add(e);
            }
            // The highlighted type left the selection: the whole of it again.
            return _skillSel.Count > 0 ? _skillSel : sel;
        }

        /// <summary>The skills of the owned units in the selection (or of its
        /// highlighted type), one row per skill, into <see cref="_skillRows"/>.</summary>
        private void CollectSkills(EntityManager em, List<Entity> sel)
        {
            _skillRows.Clear();
            sel = SkillSelection(em, sel);
            var local = GameSettings.LocalPlayerFaction;
            for (int i = 0; sel != null && i < sel.Count; i++)
            {
                var e = sel[i];
                if (!em.Exists(e) || !em.HasComponent<FactionTag>(e)
                    || em.GetComponentData<FactionTag>(e).Value != local) continue;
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
                    for (int r = 0; r < _skillRows.Count; r++)
                        if (_skillRows[r].Info.Id == info.Id) { at = r; break; }
                    var row = at >= 0 ? _skillRows[at]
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
                    if (at >= 0) _skillRows[at] = row; else _skillRows.Add(row);
                }
            }

            // In id order: a unit's skills keep their places whatever else
            // is selected with it.
            _skillRows.Sort((a, b) => ((int)a.Info.Id).CompareTo((int)b.Info.Id));
        }

        /// <summary>Draw the collected skills into the strip above the
        /// separator.</summary>
        private void RenderSkills(EntityManager em)
        {
            if (_skillSlots == null || _skillRows.Count == 0) return;
            _skillsWanted = true;
            if (!_skillArea.gameObject.activeSelf) _skillArea.gameObject.SetActive(true);

            int n = Mathf.Min(_skillRows.Count, _skillSlots.Length);
            LayoutSkillArea(n);
            if (_skillRows.Count > _skillSlots.Length && !_skillOverflowLogged)
            {
                _skillOverflowLogged = true;
                TWBLog.Log($"[GameUI] ActionsPanel: the selection has {_skillRows.Count} skills, " +
                    $"the strip holds {_skillSlots.Length} - the last ones are not drawn.");
            }
            for (int i = 0; i < n; i++) FillSkillCell(_skillSlots[i], _skillRows[i], em);
            for (int i = n; i < _skillSlots.Length; i++) ClearSlot(_skillSlots[i]);
        }

        private void FillSkillCell(Slot slot, SkillRow row, EntityManager em)
        {
            var info = row.Info;
            bool allOn = row.On == row.Holders, noneOn = row.On == 0;
            string name = Loc.T(info.Name);

            var b = new ActionButton
            {
                Id = "Skill_" + info.Id,
                Label = name,
                Tooltip = SkillTooltip(info, row, name),
                Enabled = true,
                CanAfford = true,
                Icon = ActionIcons.Tech(SkillIconKey(info)),
            };

            UnitSkillId id = info.Id;
            System.Action click;
            if (info.Manual)
            {
                Entity caster = row.Caster;
                int casterSlot = row.CasterSlot;
                click = () =>
                {
                    if (id == UnitSkillId.RangingShot)
                    {
                        if (!CommandRouter.IssueRangingShot(em, OwnFaction(em)))
                            PlayerNotificationSystem.NotifyError(Loc.T("Ranging Shot is not ready"));
                    }
                    else if (caster == Entity.Null || !em.Exists(caster)
                             || !CommandRouter.IssueUnitAbilitySlot(em, caster, casterSlot))
                        PlayerNotificationSystem.NotifyError(string.Format(Loc.T("{0} is not ready"), name));
                    _timer = RefreshInterval;
                };
            }
            else click = () => { };   // triggers by itself; the cell is not greyed

            FillSlot(slot, b, Category.Military, null, click, em);

            // Cooldown dial + the seconds under it; gold while it runs.
            if (info.Phase == UnitSkillPhase.Active)
            {
                foreach (var img in slot.TintBg) img.color = ActiveTint;
                if (info.Remaining > 0f)
                    SetBadge(slot, Mathf.CeilToInt(info.Remaining) + "s", AutoGold);
            }
            // (A swing count that no longer runs - the skill is off - is not shown.)
            else if (info.Phase == UnitSkillPhase.Recharging && info.Total > 0f
                     && !(noneOn && info.CountsSwings))
            {
                if (slot.CooldownFill != null)
                    slot.CooldownFill.fillAmount = Mathf.Clamp01(info.Remaining / info.Total);
                SetBadge(slot, info.CountsSwings
                        ? Mathf.RoundToInt(info.Total - info.Remaining) + "/" + Mathf.RoundToInt(info.Total)
                        : Mathf.CeilToInt(info.Remaining) + "s",
                    GameUIKit.TextMain);
            }

            // The autocast mark and the right-click that flips it.
            var chrome = SkillChromeOf(slot);
            chrome.Auto = (byte)(allOn ? 1 : noneOn ? 0 : 2);
            chrome.Frame.SetActive(!noneOn);
            var edge = allOn ? AutoGold : AutoMixed;
            foreach (var img in chrome.Edges) img.color = edge;
            chrome.TagRoot.SetActive(true);
            chrome.Tag.text = allOn ? Loc.T("AUTO")
                : noneOn ? Loc.T("OFF")
                : row.On + "/" + row.Holders;
            chrome.Tag.color = allOn ? AutoGold : noneOn ? AutoOffTag : AutoMixedTag;
            if (noneOn && slot.Icon != null && slot.Icon.enabled)
                slot.Icon.color = new Color(0.62f, 0.62f, 0.62f, 0.70f);

            // Part on, part off: a right-click turns the rest on first.
            bool turnOn = !allOn;
            bool withGalloping = row.WithGalloping;
            chrome.Relay.OnRight = () =>
            {
                var sel = SkillSelection(em, TheWaningBorder.Input.SelectionSystem.CurrentSelection);
                var faction = GameSettings.LocalPlayerFaction;
                TheWaningBorder.Core.Commands.Issuing.SelectionOrders.IssueSkillAutoCastToOwnedUnits(
                    em, sel, id, turnOn, faction);
                // One button, both halves of the Full Gallop research.
                if (withGalloping)
                    TheWaningBorder.Core.Commands.Issuing.SelectionOrders.IssueSkillAutoCastToOwnedUnits(
                        em, sel, UnitSkillId.Galloping, turnOn, faction);
                _timer = RefreshInterval;   // repaint the mark now
            };
        }

        /// <summary>The picture of a skill: its research's icon. The cavalry's
        /// Charge shares the infantry's.</summary>
        private static string SkillIconKey(in UnitSkillInfo info)
            => info.Id == UnitSkillId.Charge ? "Charge" : info.TechId;

        private static string SkillTooltip(in UnitSkillInfo info, in SkillRow row, string name)
        {
            var sb = new System.Text.StringBuilder(256);
            sb.Append("<b>").Append(name).Append("</b>  <color=#8FA8C0>")
              .Append(Loc.T("automatic skill")).Append("</color>");

            var tech = TechCatalog.GetTechnology(info.TechId);
            if (tech != null && !string.IsNullOrEmpty(tech.desc))
                sb.Append('\n').Append(Loc.T(tech.desc));

            sb.Append('\n');
            switch (info.Phase)
            {
                case UnitSkillPhase.Active:
                    sb.Append("<color=#E8C96A>").Append(Loc.T("In effect.")).Append("</color>");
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
                sb.Append("<color=#FFD24D>").Append(Loc.T("Automatic use: ON")).Append("</color>  ")
                  .Append(Loc.T("Right-click to turn it off."));
            else if (row.On == 0)
                sb.Append("<color=#B8B2A8>").Append(Loc.T("Automatic use: OFF")).Append("</color>  ")
                  .Append(Loc.T("Right-click to turn it on."));
            else
                sb.Append("<color=#9E8542>")
                  .Append(string.Format(Loc.T("Automatic use: ON for {0} of {1}"), row.On, row.Holders))
                  .Append("</color>  ").Append(Loc.T("Right-click to turn it on for all."));
            if (info.Manual) sb.Append('\n').Append(Loc.T("Left-click to use it now."));
            return sb.ToString();
        }

        // ── The autocast frame and tag ────────────────────────────────────

        private SkillChrome SkillChromeOf(Slot slot)
        {
            if (_skillChrome.TryGetValue(slot, out var c)) return c;
            c = new SkillChrome();
            var root = slot.Root.transform;

            var frame = GameUIKit.Rect(root, "autoFrame");
            GameUIKit.Stretch(frame);
            frame.offsetMin = new Vector2(3f, 3f);
            frame.offsetMax = new Vector2(-3f, -3f);
            const float T = 0.055f;   // edge thickness, as a share of the cell
            c.Edges = new[]
            {
                Edge(frame, "top",    new Vector2(0f, 1f - T), new Vector2(1f, 1f)),
                Edge(frame, "bottom", new Vector2(0f, 0f),     new Vector2(1f, T)),
                Edge(frame, "left",   new Vector2(0f, T),      new Vector2(T, 1f - T)),
                Edge(frame, "right",  new Vector2(1f - T, T),  new Vector2(1f, 1f - T)),
            };
            c.Frame = frame.gameObject;

            // The tag: a dark strip across the top of the cell with the state.
            c.TagBg = GameUIKit.Image(root, "autoTag", new Color(0f, 0f, 0f, 0.70f));
            var tr = c.TagBg.rectTransform;
            tr.anchorMin = new Vector2(0.10f, 0.745f);
            tr.anchorMax = new Vector2(0.90f, 0.975f);
            tr.offsetMin = tr.offsetMax = Vector2.zero;
            c.Tag = GameUIKit.Text(tr, "text", "", 14f, AutoGold, TextAlignmentOptions.Center, wrap: false);
            c.Tag.enableAutoSizing = true;
            c.Tag.fontSizeMin = 6f;
            c.Tag.fontSizeMax = 20f;
            c.Tag.fontStyle = FontStyles.Bold;
            c.Tag.raycastTarget = false;
            GameUIKit.Stretch(c.Tag.rectTransform);
            c.TagRoot = c.TagBg.gameObject;

            var host = slot.Button != null ? slot.Button.gameObject : slot.Root;
            c.Relay = host.GetComponent<ActionSlotRightClick>();
            if (c.Relay == null) c.Relay = host.AddComponent<ActionSlotRightClick>();

            _skillChrome[slot] = c;
            return c;
        }

        private static Image Edge(RectTransform frame, string name, Vector2 min, Vector2 max)
        {
            var img = GameUIKit.Image(frame, name, AutoGold);
            img.rectTransform.anchorMin = min;
            img.rectTransform.anchorMax = max;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            return img;
        }

        /// <summary>A slot that stops showing a skill loses the frame, the tag
        /// and the right-click (FillSlot, BlankSlot and ClearSlot call this).</summary>
        private void ResetSkillChrome(Slot slot)
        {
            if (!_skillChrome.TryGetValue(slot, out var c)) return;
            c.Auto = 0;
            c.Relay.OnRight = null;
            if (c.Frame.activeSelf) c.Frame.SetActive(false);
            if (c.TagRoot.activeSelf) c.TagRoot.SetActive(false);
        }

        /// <summary>Every frame: the gold frame of a skill on automatic
        /// breathes, so it reads as "this one runs by itself".</summary>
        private void PulseSkillFrames()
        {
            if (_skillChrome.Count == 0) return;
            float a = 0.76f + 0.24f * Mathf.Sin(Time.unscaledTime * 4.2f);
            foreach (var kv in _skillChrome)
            {
                var c = kv.Value;
                if (c.Auto != 1 || !c.Frame.activeInHierarchy) continue;
                var col = AutoGold; col.a = a;
                foreach (var img in c.Edges) img.color = col;
            }
        }
    }
}
