// ActionsPanelPrefabBinder.Controls.cs
// Tray B while units are selected: what EVERY unit can be told, whoever it is -
// orders, formation, stance. Three plain rows of segments, in the look's quiet
// metal: they are controls, not skills, and nothing in here recharges
// (developer, 2026-12-26). The formation chosen and the stance taken are lit,
// and their names stand at the end of their line.
//
// The order buttons do what their keys do (RTSInputManager): attack-move and
// patrol arm the next right-click, stop and delete act at once.

using System.Collections.Generic;
using TMPro;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Commands.Issuing;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder
    {
        private sealed class Segment
        {
            public SkinButton Face;
            public Image Icon;
            public TMP_Text Key;
        }

        private RectTransform _controlsRoot;
        private readonly Segment[] _orders = new Segment[4];
        private readonly Segment[] _shapes = new Segment[4];
        private readonly Segment[] _stances = new Segment[3];
        private TMP_Text _shapeName, _stanceName;

        // UNIT STANCES (docs/Design/Stances.md): every player command starts
        // Aggressive, so these are an override.
        private static readonly UnitStanceMode[] StanceOrder =
            { UnitStanceMode.Aggressive, UnitStanceMode.Defensive, UnitStanceMode.Hold };
        private static readonly string[] StanceLabels = { "Aggressive", "Standard", "Defensive" };
        private static readonly string[] StanceTips =
        {
            "<b>Aggressive</b>  [G]\nEngages any enemy it can see and pursues it, "
                + "then walks back to its post.",
            "<b>Standard</b>  [D]\nReturns fire: fights back against whatever attacks it, "
                + "if it can reach it from where it stands. Never pursues.",
            "<b>Defensive</b>  [H]\nCompletely passive: does not return fire and never "
                + "moves on its own. Your orders still work.",
        };

        private void BuildControls()
        {
            _controlsRoot = Kit.Fill(_trayB, "Controls");
            float top = MatchDock.AY + MatchDock.AH;
            Row("Orders", top - 14f, out _);
            Row("Formation", top - 84f, out _shapeName);
            Row("Stance", top - 154f, out _stanceName);

            _orders[0] = Seg("AttackMove", 0, top - 43f, "battle", KeyAction.AttackMove, RTSInputManager.ArmAttackMove,
                () => "<b>" + Loc.T("Attack-move") + "</b>\n" + Loc.T("Then right-click: they walk there and fight whatever they meet on the way."));
            _orders[1] = Seg("Patrol", 1, top - 43f, "flag", KeyAction.Patrol, RTSInputManager.ArmPatrol,
                () => "<b>" + Loc.T("Patrol") + "</b>\n" + Loc.T("Then right-click: they walk to and fro between here and there."));
            _orders[2] = Seg("Stop", 2, top - 43f, "block", KeyAction.Stop, RTSInputManager.StopSelection,
                () => "<b>" + Loc.T("Stop") + "</b>\n" + Loc.T("Drop what they are doing and stand where they are."));
            _orders[3] = Seg("Delete", 3, top - 43f, "skull_2", null, SelectionDelete.Run, SelectionDelete.Tip);
            _orders[3].Icon.color = new Color(1f, 0.60f, 0.48f, 1f);
            _orders[3].Key.text = "Del";

            string[] plans = { "form_box", "form_line", "form_wedge", "form_stagger" };
            for (int i = 0; i < 4; i++)
            {
                var shape = (FormationShape)i;
                string tip = Loc.T(FormationTips[i]);
                _shapes[i] = Seg("Formation_" + FormationLabels[i], i, top - 113f, null, null, () =>
                {
                    FormationInput.RequestShape(shape);
                    _timer = RefreshInterval;   // repaint the highlight now
                }, () => tip);
                var plan = Kit.Piece(_shapes[i].Face.transform, "Plan", plans[i]);
                Kit.PlaceMiddle(plan.rectTransform, 23f, 24f, 28f, 28f);
                _shapes[i].Icon.gameObject.SetActive(false);
                _shapes[i].Icon = plan;
            }

            string[] signs = { "attack", "shield", "fortress_2" };
            KeyAction[] keys = { KeyAction.AggressiveStance, KeyAction.DefensiveStance, KeyAction.HoldPosition };
            for (int i = 0; i < 3; i++)
            {
                var stance = StanceOrder[i];
                int k = i;
                _stances[i] = Seg("Stance_" + StanceLabels[i], i, top - 183f, signs[i], keys[i], () =>
                {
                    var em = EM(out bool ok);
                    if (!ok) return;
                    SelectionOrders.IssueStanceToOwnedUnits(em,
                        TheWaningBorder.Input.SelectionSystem.CurrentSelection, stance, GameSettings.LocalPlayerFaction);
                    _timer = RefreshInterval;   // repaint the highlight now
                }, () => StanceTip(k));
            }
        }

        private void Row(string name, float y, out TMP_Text value)
        {
            Kit.Text(_controlsRoot, name, MatchDock.BX + 10f, y, Loc.T(name), 14f, Ink.Dim, Face.Text, Side.Left, 80f);
            value = Kit.Text(_controlsRoot, name + "Value", MatchDock.BX + MatchDock.BW - 10f, y, "", 14f, Ink.Text, Face.Bold, Side.Right, 84f).Shrink();
        }

        private Segment Seg(string name, int i, float y, string icon, KeyAction? key, System.Action click, System.Func<string> tip)
        {
            const float K = 0.98f;
            float x = MatchDock.BX + 27f + i * 39.2f;
            var s = new Segment { Face = Kit.Press(_controlsRoot, name, "seg", x, y, K, click) };
            // Under the pointer it is lit; at rest and when unusable it is dark.
            s.Icon = Kit.Icon(s.Face.transform, "Icon", icon, 22.5f, 23.5f, 21f);
            s.Key = Kit.Text(s.Face.transform, "Key", 39f, 9.5f, key.HasValue ? KeyLabel(key.Value) : "", 10.5f, Ink.Dim, Face.Bold, Side.Right, 30f);
            if (key.HasValue)
            {
                var action = key.Value;
                UITooltip.Bind(s.Face.gameObject, () => WithKey(tip(), action));
            }
            else UITooltip.Bind(s.Face.gameObject, tip);
            return s;
        }

        private static string KeyLabel(KeyAction action)
        {
            string k = KeyBindings.Get(action).ToString();
            return k.Length <= 3 ? k : k.Substring(0, 3);
        }

        /// <summary>The key that does the same, as the player has bound it.</summary>
        private static string WithKey(string tip, KeyAction action)
        {
            if (tip == null) return null;
            // The stance tips name their default keys themselves.
            int a = tip.IndexOf("  [", System.StringComparison.Ordinal), nl = tip.IndexOf('\n');
            string key = "  [" + KeyBindings.Get(action) + "]";
            if (a >= 0 && (nl < 0 || a < nl))
            {
                int b = tip.IndexOf(']', a);
                return tip.Substring(0, a) + key + tip.Substring(b + 1);
            }
            return nl < 0 ? tip + key : tip.Substring(0, nl) + key + tip.Substring(nl);
        }

        private readonly int[] _stanceCounts = new int[3];
        private int _stanceTotal;

        private string StanceTip(int k)
        {
            string tip = Loc.T(StanceTips[k]);
            if (_stanceCounts[k] > 0 && _stanceCounts[k] < _stanceTotal)
                tip += "\n<i>" + _stanceCounts[k] + " / " + _stanceTotal + "</i>";
            return tip;
        }

        private void RenderControls(EntityManager em, List<Entity> sel)
        {
            Light(_orders[0], RTSInputManager.AttackMoveArmed);
            Light(_orders[1], RTSInputManager.PatrolArmed);
            Light(_orders[2], false);
            _orders[3].Face.Usable = SelectionDelete.Possible(em);

            // Nobody in the selection can walk (engines set up on a wall): no
            // formation to take.
            bool movable = false;
            for (int i = 0; sel != null && i < sel.Count && !movable; i++)
                movable = em.Exists(sel[i]) && em.HasComponent<MoveSpeed>(sel[i]);
            int current = (int)FormationInput.CurrentShape;
            for (int i = 0; i < _shapes.Length; i++)
            {
                _shapes[i].Face.Usable = movable;
                Light(_shapes[i], movable && i == current);
            }
            _orders[0].Face.Usable = _orders[1].Face.Usable = movable;
            Say(_shapeName, movable ? Loc.T(FormationLabels[current]) : "");

            // The stance every selected owned unit is on is lit; a mixed selection
            // lights none, and says so.
            System.Array.Clear(_stanceCounts, 0, _stanceCounts.Length);
            _stanceTotal = 0;
            var local = GameSettings.LocalPlayerFaction;
            for (int i = 0; sel != null && i < sel.Count; i++)
            {
                var e = sel[i];
                if (!em.Exists(e) || !em.HasComponent<UnitTag>(e) || em.HasComponent<BuildingTag>(e)) continue;
                if (!em.HasComponent<FactionTag>(e) || em.GetComponentData<FactionTag>(e).Value != local) continue;
                // An emplaced engine has no stance; one whose component has not
                // been attached yet reads its default.
                if (em.HasComponent<EmplacedEngineTag>(e)) continue;
                _stanceCounts[(int)StanceCommandHelper.Effective(em, e)]++;
                _stanceTotal++;
            }
            int all = -1;
            for (int k = 0; k < _stances.Length; k++)
            {
                bool on = _stanceTotal > 0 && _stanceCounts[k] == _stanceTotal;
                if (on) all = k;
                _stances[k].Face.Usable = _stanceTotal > 0;
                Light(_stances[k], on);
            }
            Say(_stanceName, all >= 0 ? Loc.T(StanceLabels[all]) : _stanceTotal > 0 ? Loc.T("mixed") : "");
        }

        private static void Light(Segment s, bool on)
        {
            s.Face.Chosen = on;
            s.Icon.color = on ? Color.white : Kit.Seen(new Color(1f, 1f, 1f, 0.68f));
        }
    }
}
