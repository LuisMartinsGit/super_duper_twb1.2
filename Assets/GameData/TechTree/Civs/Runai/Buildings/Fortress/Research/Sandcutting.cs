// Sandcutting.cs
// Sandcutting (docs/Design/Age_1_Runai.md § 7.1): everything the Runai build costs less.
// Read live wherever a building's price is made (BuildCosts.For: what the order charges,
// the panel shows and the AI reckons with) and where a repair is paid
// (BuildingRepairSystem). By how much is the tech's own number (Sandcutting.asset).
// What a site was paid at is stamped on it, so a refund never gives back more.

using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    public static class Sandcutting
    {
        public const string Tech = "Runai_Sandcutting";

        /// <summary>What <paramref name="faction"/> pays for a building, as a part of its price.</summary>
        public static float CostMultiplier(Faction faction)
        {
            var research = FactionResearchState.Instance;
            return research != null && research.HasResearched(faction, Tech)
                ? 1f + TechCatalog.TechEffect(Tech, "BuildingCost") / 100f : 1f;
        }
    }
}
