// ActionsPanelPrefabBinder.Runes.cs
// Unit mode: THE RUNES OF A GREAT UNIT (docs/Design/Age_1_Feraldis.md § Runes).
// With a Feraldis great unit of the player's selected, the middle row of the
// grid (between the formations and the stances) shows its three rune slots:
//
//   [Utility] [Attack] [Wildcard] [cast] [cast]        (a third cast button
//                                                       sits right of the formations)
//   * a slot button names the rune in it; a click opens that slot's six runes
//     in place of the grid, each with its price. Clicking one buys it and fits
//     it at once (the old rune is lost); Back returns without buying;
//   * a fitted rune that is an ability gets a cast button, which shows the
//     seconds it still runs or still recharges.
//
// A purchase or a cast goes to EVERY selected great unit of the player's; the
// buttons read the first one. Both are FeraldisOrders (lockstep commands): the
// executor re-checks the Great Forge, the price, the Glow and the cooldown.

using System.Collections.Generic;
using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Economy;
using TheWaningBorder.Feraldis;
using TheWaningBorder.UI.Common;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder
    {
        /// <summary>The rune slot whose choices are open; -1 = none.</summary>
        private int _runePage = -1;
        private Entity _runeUnit;

        private static readonly string[] RuneSlotTips =
        {
            "Runes of endurance: Glow, movement and staying alive.",
            "Runes of the blow: damage, wounds and holding the enemy.",
            "Runes that bend the rules: turned shots, borrowed Glow, a second life.",
        };

        private static bool OwnGreatUnit(EntityManager em, Entity e)
            => em.Exists(e) && em.HasComponent<GreatUnit>(e) && em.HasComponent<RuneState>(e)
               && em.HasComponent<FactionTag>(e)
               && em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction
               && em.GetComponentData<Health>(e).Value > 0;

        private static Entity FirstGreatUnit(EntityManager em, List<Entity> sel)
        {
            for (int i = 0; sel != null && i < sel.Count; i++)
                if (OwnGreatUnit(em, sel[i])) return sel[i];
            return Entity.Null;
        }

        /// <summary>Sends one rune order to every selected great unit of the player's.</summary>
        private void RuneOrder(EntityManager em, FeraldisOp op, int arg)
        {
            var sel = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            for (int i = 0; sel != null && i < sel.Count; i++)
                if (OwnGreatUnit(em, sel[i])) CommandRouter.IssueFeraldisOrder(em, sel[i], Entity.Null, op, arg);
            _timer = RefreshInterval;
        }

        /// <summary>"Rune of the Deep Well" reads "Deep Well" on a button.</summary>
        private static string RuneShort(BoundBinding b)
        {
            string n = Loc.T(b.displayName);
            if (n.StartsWith("Rune of the ", System.StringComparison.Ordinal)) return n.Substring(12);
            return n.StartsWith("Rune of ", System.StringComparison.Ordinal) ? n.Substring(8) : n;
        }

        /// <summary>The open slot's six runes instead of the grid. False when no
        /// page is open (the caller then draws the formations and stances).</summary>
        private bool RenderRunePage(EntityManager em, List<Entity> sel)
        {
            var unit = FirstGreatUnit(em, sel);
            if (unit != _runeUnit) { _runeUnit = unit; _runePage = -1; }
            if (unit == Entity.Null || _runePage < 0 || _slots.Length < 2) return false;

            int page = _runePage;
            var worn = BoundBindings.In(em.GetComponentData<BoundLoadout>(unit), GreatRunes.Slots[page]);
            var all = BoundBindings.Cfg.bindings;
            int cell = 0;
            for (int i = 0; i < all.Length && cell < _slots.Length - 1; i++)
            {
                var rune = all[i];
                if (!GreatRunes.IsRuneOf(rune, page)) continue;
                byte index = (byte)(i + 1);
                bool isWorn = index == worn;
                string refusal = isWorn ? null : GreatRunes.RefuseFit(em, unit, page, index);
                bool poor = refusal == "Not enough resources";
                var b = new ActionButton
                {
                    Id = "RuneFit_" + rune.id,
                    Label = isWorn ? RuneShort(rune) + "\n" + Loc.T("(worn)") : RuneShort(rune),
                    Tooltip = "<b>" + Loc.T(rune.displayName) + "</b>\n" + Loc.T(rune.description)
                              + (rune.castCooldown > 0f
                                  ? "\n" + string.Format(Loc.T("Glow {0:0}, recharges in {1:0} s."), rune.castGlow, rune.castCooldown)
                                  : "")
                              + (isWorn ? "\n" + Loc.T("Worn now.")
                                  : refusal != null && !poor ? "\n" + Loc.T(refusal)
                                  : "\n" + Loc.T("Buys it and fits it now. The rune in this slot is lost."))
                              + "\n" + Loc.T("Cost: "),
                    Cost = GreatRunes.Price(rune),
                    Enabled = !isWorn && (refusal == null || poor),
                    CanAfford = !poor,
                };
                int arg = GreatRunes.Arg(page, index);
                FillSlot(_slots[cell++], b, Category.Religion, null, () =>
                {
                    RuneOrder(em, FeraldisOp.RuneFit, arg);
                    _runePage = -1;
                }, em);
            }
            var back = new ActionButton
            {
                Id = "RuneBack", Label = Loc.T("Back"),
                Tooltip = Loc.T("Back to the unit's orders without buying a rune."),
                Enabled = true, CanAfford = true,
            };
            FillSlot(_slots[_slots.Length - 1], back, Category.Military, null, () =>
            {
                _runePage = -1;
                _timer = RefreshInterval;
            }, em);
            return true;
        }

        /// <summary>The three rune slots in the middle row, and a cast button
        /// for each fitted rune that is an ability.</summary>
        private void RenderRunes(EntityManager em, List<Entity> sel, bool lowered)
        {
            // The formations take the middle row when the separator is lowered
            // for a mixed selection's skills; the runes then take the top one.
            int row = lowered ? 0 : Cols;
            int spare = lowered ? 2 * Cols - 1 : Cols - 1;
            var unit = FirstGreatUnit(em, sel);
            if (unit == Entity.Null || _slots.Length < 2 * Cols) return;
            var l = em.GetComponentData<BoundLoadout>(unit);
            var rs = em.GetComponentData<RuneState>(unit);
            bool forge = GreatRunes.HasForge(em, GameSettings.LocalPlayerFaction);
            // Cast buttons: the two free cells of the row, then the one right of the formations.
            int[] castCells = { row + 3, row + 4, spare };
            int casts = 0;

            for (int i = 0; i < GreatRunes.Slots.Length; i++)
            {
                var rune = BoundBindings.Get(BoundBindings.In(l, GreatRunes.Slots[i]));
                string slotName = Loc.T(GreatRunes.SlotNames[i]);
                var b = new ActionButton
                {
                    Id = "RuneSlot_" + i,
                    Label = slotName + "\n" + (rune != null ? RuneShort(rune) : Loc.T("Empty")),
                    Tooltip = "<b>" + string.Format(Loc.T("{0} rune"), slotName) + "</b>\n" + Loc.T(RuneSlotTips[i]) + "\n"
                              + (rune != null ? Loc.T(rune.displayName) + ": " + Loc.T(rune.description)
                                  : Loc.T("No rune in this slot."))
                              + "\n" + (forge ? Loc.T("Click to choose a rune for this slot.")
                                  : Loc.T("Runes are bought while you own a Great Forge.")),
                    Enabled = true, CanAfford = true,
                };
                int page = i;
                FillSlot(_slots[row + i], b, Category.Religion, null, () =>
                {
                    _runePage = page;
                    _timer = RefreshInterval;
                }, em);

                if (!GreatRunes.Castable(rune) || casts >= castCells.Length) continue;
                string refusal = GreatRunes.RefuseCast(em, unit, i);
                float active = rs.Active(i), cool = rs.Cool(i);
                var c = new ActionButton
                {
                    Id = "RuneCast_" + i,
                    Label = active > 0f ? string.Format("{0}\n{1:0}", RuneShort(rune), active)
                          : cool > 0f ? string.Format("{0}\n({1:0})", RuneShort(rune), cool)
                          : RuneShort(rune),
                    Tooltip = "<b>" + Loc.T(rune.displayName) + "</b>\n" + Loc.T(rune.description) + "\n"
                              + string.Format(Loc.T("Glow {0:0}, recharges in {1:0} s."), rune.castGlow, rune.castCooldown)
                              + (refusal != null ? "\n" + Loc.T(refusal) : ""),
                    Enabled = refusal == null, CanAfford = true,
                };
                FillSlot(_slots[castCells[casts++]], c, Category.Military, null,
                    () => RuneOrder(em, FeraldisOp.RuneCast, page), em);
                if (active > 0f)
                    foreach (var img in _slots[castCells[casts - 1]].TintBg) img.color = GameUIKit.BarGold;
            }
        }
    }
}
