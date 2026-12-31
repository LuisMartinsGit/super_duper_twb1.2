// ActionsPanelPrefabBinder.Caravans.cs
// THE RUNAI CARAVANS (docs/Design/Age_1_Runai.md §3.2-3.4, §7.2, §8.1).
//
// A CARAVAN SELECTED, tray A:
//
//            col 0         col 1         col 2         col 3
//   row 0    [Supplies]    [Iron]        [Veilstone]
//   row 1    [The Call]    [Return to Wagons]
//   row 3                                              [back to the army]
//
// The cargo it takes from its next loading on is lit; a click changes it for
// every selected caravan. The road is not here: it is a right-click on a
// Trading Post, a Mine or a Sanctuary (SelectionOrders.TryCaravanOrder).
//
// THESSARA'S CROSSING SELECTED, tray B beside its research, one column per
// resource: one more caravan / the resource and how many carry it / one fewer,
// and under it what those bring in a minute. One more takes a caravan from the
// resource with the most; one fewer gives it to the one with the fewest.
//
// Every click is a lockstep order (CommandRouter.IssueCaravanOrder).

using System.Collections.Generic;
using TMPro;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Runai;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder
    {
        private readonly List<Entity> _carts = new List<Entity>(12);

        // ── a caravan's own panel ────────────────────────────────────────

        /// <summary>The grid of the selected caravans. False: no caravan is what
        /// the player is reading.</summary>
        private bool RenderCaravanGrid(EntityManager em)
        {
            Kind kind = null;
            bool army = _kinds.Count > 1;
            foreach (var k in _kinds)
                if (RunaiFleet.IsCaravan(em, k.First) && (!army || k.Name == UnitRosterFocus.FocusedName)) { kind = k; break; }
            if (kind == null) return false;

            CaravanView.OwnCaravans(em, kind.Units, _carts);
            for (int i = 0; i < _slots.Length; i++) BlankSlot(_slots[i]);
            int n = 0;
            var faction = GameSettings.LocalPlayerFaction;
            float load = RunaiFleet.LoadMultiplier(faction);
            // One caravan is described with its own road, several by their number.
            RunaiFleet.Card card = default;
            bool one = _carts.Count == 1 && RunaiFleet.TryDescribe(em, _carts[0], out card);
            for (var g = CaravanGood.Supplies; g <= CaravanGood.Veilstone; g++)
            {
                int takes = 0;
                foreach (var c in _carts)
                    if (RunaiFleet.TryDescribe(em, c, out var its) && its.Next == g) takes++;
                bool all = takes == _carts.Count;
                string name = CaravanView.Name(g);
                string tip = "<b>" + name + "</b>\n" + (all
                    ? Loc.T(_carts.Count == 1 ? "This is what the caravan carries." : "This is what they all carry.")
                    : Loc.T("Carry this from the next loading on. What is on board now is still delivered."));
                if (one && card.Road > 0f)
                    tip += "\n" + string.Format(Loc.T("On its road of {0} m a trip pays {1}, whichever it carries: about {2} a minute."),
                        Mathf.RoundToInt(card.Road), Mathf.RoundToInt(RunaiFleet.Pay(card.Road) * load), Mathf.RoundToInt(card.PerMinute));
                var good = g;
                var slot = _slots[n++];
                FillSlot(slot, new ActionButton
                {
                    Id = "Caravan_" + CaravanView.Key(g), Label = name, Icon = ActionIcons.Resource(CaravanView.Key(g)),
                    Tooltip = tip, Enabled = true, CanAfford = true,
                }, Category.Economy, null, () => CarryOrder(good), em);
                slot.Face.Chosen = all;
                if (_carts.Count > 1) SetBadge(slot, takes + " / " + _carts.Count, all ? BadgeOn : takes > 0 ? GameUIKit.TextMain : GameUIKit.TextDim);
            }

            // The Call and Return to Wagons, below the cargo.
            int cell = PaletteCols;
            foreach (var row in kind.Rows)
                if (row.IsAbility && cell < 2 * PaletteCols) FillAbilitySlot(em, _slots[cell++], row.Ability);

            if (army)
                FillSlot(_slots[UpgradeCell], new ActionButton
                {
                    Id = "CaravanBack", Label = Loc.T("Back"), Tooltip = Loc.T("Back to everyone selected."),
                    Enabled = true, CanAfford = true,
                }, Category.Military, null, () => { UnitRosterFocus.FocusedName = null; _timer = RefreshInterval; }, em);
            return true;
        }

        /// <summary>One ability on a cell of the grid: its picture, a dark sweep while
        /// it recharges, and who would come (or how long they stay).</summary>
        private void FillAbilitySlot(EntityManager em, Slot slot, UnitAbilityRow a)
        {
            var tex = ActionIcons.Tech(a.Icon);
            FillSlot(slot, new ActionButton
            {
                Id = a.Icon, Label = a.Name, Icon = tex, Tooltip = a.Tooltip, Enabled = a.Ready || a.Left > 0f, CanAfford = a.Ready,
            }, Category.Military, null, a.Ready ? () => { UnitAbilityRows.Cast(a); _timer = RefreshInterval; } : (System.Action)null, em);
            if (a.Left > 0f)
            {
                slot.CooldownFill.fillAmount = a.Total > 0f ? Mathf.Clamp01(a.Left / a.Total) : 1f;
                SetBadge(slot, Mathf.CeilToInt(a.Left) + "s", GameUIKit.TextMain);
            }
            else SetBadge(slot, a.Badge, a.Ready ? BadgeOn : GameUIKit.TextDim);
        }

        private void CarryOrder(CaravanGood good)
        {
            var em = EM(out bool ok);
            if (!ok) return;
            CaravanView.OwnCaravans(em, TheWaningBorder.Input.SelectionSystem.CurrentSelection, _carts);
            foreach (var c in _carts) CommandRouter.IssueCaravanOrder(em, c, Entity.Null, CaravanOp.Good, (int)good);
            _timer = RefreshInterval;
        }

        /// <summary>Every frame: called soldiers are selected as soon as they are the player's.</summary>
        private void UpdateCall()
        {
            var em = EM(out bool ok);
            if (ok) CaravanView.Tick(em);
        }

        // ── Thessara's Crossing: one column per resource ─────────────────

        private sealed class TradeColumn
        {
            public Slot More, Good, Fewer;
            public TMP_Text Income;
        }

        private RectTransform _tradeRoot;
        private readonly TradeColumn[] _trade = new TradeColumn[3];
        private string _tradeCaption = "";

        private void BuildTrade()
        {
            _tradeRoot = Kit.Fill(_trayB, "GameUI_CaravansPanel");
            for (int c = 0; c < _trade.Length; c++)
            {
                string key = CaravanView.Key((CaravanGood)(c + 1));
                float x = MatchDock.BX + MatchDock.BW * (c + 0.5f) / _trade.Length;
                _trade[c] = new TradeColumn
                {
                    More = MakeCell(_tradeRoot, "More" + key, x, GridY, CellScale, mark: false),
                    Good = MakeCell(_tradeRoot, "Carry" + key, x, GridY - CellPitch, CellScale, mark: false),
                    Fewer = MakeCell(_tradeRoot, "Fewer" + key, x, GridY - 2f * CellPitch, CellScale, mark: false),
                    Income = Kit.Text(_tradeRoot, "Income" + key, x, GridY - 2.86f * CellPitch, "", 16f, Ink.Text, Face.Bold, Side.Centre, 54f).Shrink(),
                };
            }
            Kit.Text(_tradeRoot, "PerMinute", MatchDock.BX + MatchDock.BW * 0.5f, GridY - 3.24f * CellPitch, Loc.T("a minute"),
                13.5f, Ink.Dim, Face.Text, Side.Centre, 150f).Shrink();
        }

        /// <summary>Beside the Crossing's research: who carries what.</summary>
        private void RenderTrade(EntityManager em)
        {
            if (!em.HasComponent<ThessarasCrossingTag>(_entity)) return;
            var faction = OwnFaction(em);
            if (!RunaiFleet.TryGetSlots(em, faction, out var slots)) return;
            int fleet = RunaiFleet.Size(faction), alive = 0;
            for (int i = 0; i < slots.Length; i++) if (RunaiFleet.IsCaravan(em, slots[i].Caravan)) alive++;
            _tradeCaption = string.Format(Loc.T("Caravans {0} / {1}"), alive, fleet);
            _tray = TrayContent.Trade;

            RunaiFleet.ExpectedPerMinute(em, faction, out float s, out float ir, out float v);
            var crossing = _entity;
            for (int c = 0; c < _trade.Length; c++)
            {
                var col = _trade[c];
                var good = (CaravanGood)(c + 1);
                string name = CaravanView.Name(good), key = CaravanView.Key(good);
                int n = RunaiFleet.CountOf(em, faction, good);
                bool canMore = n < slots.Length, canFewer = n > 0;
                FillSlot(col.More, new ActionButton
                {
                    Id = "Trade_More" + key, Label = "+", Icon = ActionIcons.Plus(), Enabled = canMore, CanAfford = canMore,
                    Tooltip = "<b>" + string.Format(Loc.T("One more caravan on {0}"), name) + "</b>\n"
                        + Loc.T("It is taken from the resource most of them carry, and changes at its next loading."),
                }, Category.Economy, null, canMore ? () => TradeOrder(crossing, CaravanOp.OneMore, good) : (System.Action)null, em);
                FillSlot(col.Good, new ActionButton
                {
                    Id = "Trade_" + key, Label = name, Icon = ActionIcons.Resource(key), Enabled = true, CanAfford = true,
                    Tooltip = "<b>" + name + "</b>\n" + string.Format(Loc.T("{0} of {1} caravans carry it."), n, slots.Length)
                        + "\n" + Loc.T("A trip pays by the length of its road, and the same whichever it carries. Select a caravan and right-click a Trading Post, a Mine or a Sanctuary to give it that road."),
                }, Category.Economy, null, () => SelectCarrier(good), em);
                SetBadge(col.Good, n.ToString(), n > 0 ? GameUIKit.TextMain : GameUIKit.TextDim);
                FillSlot(col.Fewer, new ActionButton
                {
                    Id = "Trade_Fewer" + key, Label = "-", Icon = ActionIcons.Minus(), Enabled = canFewer, CanAfford = canFewer,
                    Tooltip = "<b>" + string.Format(Loc.T("One caravan fewer on {0}"), name) + "</b>\n"
                        + Loc.T("It goes to the resource the fewest of them carry, from its next loading on."),
                }, Category.Economy, null, canFewer ? () => TradeOrder(crossing, CaravanOp.OneFewer, good) : (System.Action)null, em);
                float perMinute = c == 0 ? s : c == 1 ? ir : v;
                Say(col.Income, perMinute >= 0.5f ? "+" + Mathf.RoundToInt(perMinute) : "0");
                col.Income.color = perMinute >= 0.5f ? BadgeOn : GameUIKit.TextDim;
            }
        }

        private void TradeOrder(Entity crossing, CaravanOp op, CaravanGood good)
        {
            var em = EM(out bool ok);
            if (!ok || !em.Exists(crossing)) return;
            CommandRouter.IssueCaravanOrder(em, crossing, Entity.Null, op, (int)good);
            _timer = RefreshInterval;
        }

        /// <summary>A click on the resource between plus and minus selects the
        /// caravans that carry it.</summary>
        private void SelectCarrier(CaravanGood good)
        {
            var em = EM(out bool ok);
            if (!ok || !RunaiFleet.TryGetSlots(em, OwnFaction(em), out var slots)) return;
            _carts.Clear();
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].Good == good && RunaiFleet.IsCaravan(em, slots[i].Caravan)) _carts.Add(slots[i].Caravan);
            if (_carts.Count == 0) return;
            TheWaningBorder.Input.SelectionSystem.ClearSelection();
            foreach (var c in _carts) TheWaningBorder.Input.SelectionSystem.AddToSelection(c);
            _timer = RefreshInterval;
        }
    }
}
