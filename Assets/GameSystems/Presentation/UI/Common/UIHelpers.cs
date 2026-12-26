// The words of costs and refusals, the same in every panel.

using UnityEngine;

namespace TheWaningBorder.UI.Common
{
    /// <summary>
    /// Shared utility functions for UI systems.
    /// </summary>
    public static class UIHelpers
    {
        /// <summary>
        /// Format a cost as a compact string.
        /// </summary>
        public static string FormatCost(TheWaningBorder.Core.Cost cost)
        {
            var sb = new System.Text.StringBuilder(64);
            
            void Add(string resource, string letters, int value)
            {
                if (value > 0)
                {
                    if (sb.Length > 0) sb.Append("  ");
                    sb.Append(ResourceIcons.Tag(resource) ?? letters).Append(' ').Append(value);
                }
            }

            Add(ResourceIcons.Supplies, "S", cost.Supplies);
            Add(ResourceIcons.Iron, "Fe", cost.Iron);
            Add(ResourceIcons.Veilstone, "Cr", cost.Veilstone);

            return sb.Length == 0 ? "Free" : sb.ToString();
        }

        /// <summary>
        /// Format a cost with rich text coloring.
        /// Resources the player cannot afford are shown in red; affordable ones in the given color hex.
        /// </summary>
        /// <summary>
        /// The "you cannot afford this" notice, naming what is short:
        /// "Not enough resources - need 30 more iron, 10 more veilstone"
        /// (2026-10-11; it used to be a bare "Not enough resources"). Falls
        /// back to the bare line when the bank cannot be read.
        /// </summary>
        public static string CantAfford(Unity.Entities.EntityManager em, Faction faction,
                                        TheWaningBorder.Core.Cost cost)
        {
            string head = TheWaningBorder.Core.Localization.Loc.T("Not enough resources");
            if (!TheWaningBorder.Economy.FactionEconomy.TryGetResources(em, faction, out var bank))
                return head;
            var sb = new System.Text.StringBuilder();
            void Short(int need, int have, string name)
            {
                int missing = need - have;
                if (missing <= 0) return;
                sb.Append(sb.Length == 0 ? "" : ", ")
                  .Append(string.Format(TheWaningBorder.Core.Localization.Loc.T("{0} more {1}"), missing, name));
            }
            Short(cost.Supplies, bank.Supplies, TheWaningBorder.Core.Localization.Loc.T("supplies"));
            Short(cost.Iron, bank.Iron, TheWaningBorder.Core.Localization.Loc.T("iron"));
            Short(cost.Veilstone, bank.Veilstone, TheWaningBorder.Core.Localization.Loc.T("veilstone"));
            return sb.Length == 0 ? head
                : head + " - " + TheWaningBorder.Core.Localization.Loc.T("need") + " " + sb;
        }

        /// <summary>The population-cap notice with the numbers and the way
        /// out: "Population cap reached (40/40) - build more housing".</summary>
        public static string PopulationCapped(Unity.Entities.EntityManager em, Faction faction)
        {
            string tail = TheWaningBorder.Core.Localization.Loc.T("build more housing");
            if (TheWaningBorder.Economy.FactionEconomy.TryGetBank(em, faction, out var bank)
                && em.HasComponent<TheWaningBorder.Economy.FactionPopulation>(bank))
            {
                var pop = em.GetComponentData<TheWaningBorder.Economy.FactionPopulation>(bank);
                return string.Format(TheWaningBorder.Core.Localization.Loc.T("Population cap reached ({0}/{1}) - {2}"),
                    pop.Current, pop.Max, tail);
            }
            return TheWaningBorder.Core.Localization.Loc.T("Population cap reached") + " - " + tail;
        }

        public static string FormatCostRich(TheWaningBorder.Core.Cost cost, TheWaningBorder.Core.Cost available, string affordHex = "#b8e6b8")
        {
            if (cost.IsZero) return "Free";

            var sb = new System.Text.StringBuilder(128);

            // The resource panel's own icon in front of each amount (letters
            // only until the panel has registered its sprites — ResourceIcons).
            // The icon keeps its colours; the NUMBER turns red when short.
            void Add(string resource, string letters, int needed, int have)
            {
                if (needed <= 0) return;
                if (sb.Length > 0) sb.Append("  ");
                string hex = have >= needed ? affordHex : "#ff5555";
                sb.Append(ResourceIcons.Tag(resource) ?? letters)
                  .Append($"<color={hex}> {needed}</color>");
            }

            Add(ResourceIcons.Supplies, "S", cost.Supplies, available.Supplies);
            Add(ResourceIcons.Iron, "Fe", cost.Iron, available.Iron);
            Add(ResourceIcons.Veilstone, "Cr", cost.Veilstone, available.Veilstone);

            return sb.ToString();
        }
    }
}
