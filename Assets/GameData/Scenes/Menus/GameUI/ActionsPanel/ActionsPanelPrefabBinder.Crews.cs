// ActionsPanelPrefabBinder.Crews.cs
// A FERALDIS EXTRACTOR ON THE ACTIONS PANEL (docs/Design/Age_1_Feraldis.md
// § Slaves): the crew of this building, then the whole drove, one column for
// each resource in the shape the Market has.
//
//            col 0 This one     col 1 Supplies    col 2 Iron     col 3 Veilstone
//   row 0    [+] a slave        [+] a crew        [+]            [+]
//   row 1    [crew  3/4]        [supplies  12]    [iron  8]      [veilstone  4]
//   row 2    [-] a slave        [-] a crew        [-]            [-]
//
// Every click is a FeraldisOrder (lockstep). Read-only on the simulation.

using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.Feraldis;
using TheWaningBorder.UI.Data;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder
    {
        private static bool IsCrewed(EntityManager em, Entity e)
            => em.HasComponent<FactionTag>(e) && em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction
               && Drove.CanCrew(em, e) && Drove.ResourceOf(em, e) != DroveResource.None;

        private int RenderCrews(EntityManager em, in EntityActionInfo info)
        {
            var c = em.GetComponentData<ExtractorCrew>(_entity);
            var faction = OwnFaction(em);
            int idle = Drove.IdleCount(em, faction);
            string idleLine = string.Format(Loc.T("{0} slaves stand idle."), idle);

            string own = string.Format(Loc.T("{0} of {1} slaves at work, {2} wanted."), c.Count, c.Slots, c.Wanted)
                         + "\n" + FeraldisActions.CrewYieldLine(em, _entity)
                         + "\n" + Loc.T("Each slave brings in an equal share. Idle slaves walk in by themselves and replace the dead.")
                         + "\n" + idleLine;
            CrewColumn(em, 0, "Crew", ActionIcons.Unit(FeraldisEconomy.SlaveId, 1), Loc.T("This building's crew"), own,
                c.Count + "/" + c.Slots, c.Count >= c.Slots ? BadgeOn : c.Count == 0 ? BadgeDear : GameUIKit.TextMain,
                Loc.T("One more slave"), c.Wanted < c.Slots, FeraldisOp.CrewWanted, c.Wanted + 1,
                Loc.T("One slave fewer"), c.Wanted > 0, FeraldisOp.CrewWanted, c.Wanted - 1, _entity);

            for (var r = DroveResource.Supplies; r <= DroveResource.Veilstone; r++)
            {
                string key = r.ToString(), res = Loc.T(key);
                Drove.Count(em, faction, r, out int wanted, out int slots);
                var at = slots > 0 ? ExtractorOf(em, faction, r) : Entity.Null;
                string text = string.Format(Loc.T("{0} slaves on {1}, {2} places in all."), wanted, res, slots) + "\n" + idleLine;
                CrewColumn(em, (int)r, key, ActionIcons.Resource(key), res, text, wanted.ToString(),
                    wanted > 0 ? GameUIKit.TextMain : GameUIKit.TextDim,
                    string.Format(Loc.T("Send a crew to {0}"), res) + "</b>\n"
                        + Loc.T("The nearest idle slaves go; if none are idle, the nearest from the resource with the most.") + "<b>",
                    at != Entity.Null && wanted < slots, FeraldisOp.DroveShift, 1,
                    string.Format(Loc.T("Take a crew off {0}"), res), at != Entity.Null && wanted > 0, FeraldisOp.DroveShift, 0, at);
            }
            int used = 12;
            // Under the columns: what this building researches.
            int cell = 3 * PaletteCols;
            foreach (var p in BuildResearchPlan(em))
            {
                if (!p.HasValue || cell >= UpgradeCell) continue;
                FillSlot(_slots[cell++], p.Value.Button, p.Value.Cat, p.Value.ChainIds, p.Value.Click, em);
                used++;
            }
            used += RenderUpgradeSlot(em);
            RenderProgress(em, info);
            return used;
        }

        private void CrewColumn(EntityManager em, int col, string id, Texture2D icon, string title, string text, string badge, Color ink,
            string more, bool canMore, FeraldisOp moreOp, int moreArg, string less, bool canLess, FeraldisOp lessOp, int lessArg, Entity actor)
        {
            void Cell(int row, string sign, Texture2D s, string head, bool on, System.Action click)
                => FillSlot(_slots[col + row * PaletteCols], new ActionButton
                {
                    Id = "Drove_" + id + row, Label = sign, Icon = s,
                    Tooltip = "<b>" + head + "</b>\n" + text, Enabled = on, CanAfford = on,
                }, Category.Economy, null, on ? click : null, em);
            void Order(FeraldisOp op, int arg)
            {
                var now = EM(out bool ok);
                if (!ok || !now.Exists(actor)) return;
                CommandRouter.IssueFeraldisOrder(now, actor, Entity.Null, op, arg);
                _timer = RefreshInterval;
            }
            Cell(0, "+", ActionIcons.Plus(), more, canMore, () => Order(moreOp, moreArg));
            Cell(1, title, icon, title, true, null);
            SetBadge(_slots[col + PaletteCols], badge, ink);
            Cell(2, "-", ActionIcons.Minus(), less, canLess, () => Order(lessOp, lessArg));
        }

        /// <summary>Any extractor of the resource: the order names the resource by it.</summary>
        private Entity ExtractorOf(EntityManager em, Faction f, DroveResource r)
            => Drove.ResourceOf(em, _entity) == r ? _entity : Drove.Any(em, f, r);
    }
}
