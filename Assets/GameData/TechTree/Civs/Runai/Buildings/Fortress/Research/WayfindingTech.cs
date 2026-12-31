// WayfindingTech.cs
// Wayfinding, the Fortress's tech (docs/Design/Age_1_Runai.md § 7.1; not the Wayfinder's
// ability of the same name): the Runai's buildings see further. The standing ones do so
// at once (Apply, when the tech is done), a new one when it is finished
// (SiteLineOfSightSystem), and one whose level brings a sight of its own keeps the share
// on top of it (BuildingUpgradeSystem). How much is the tech's own number
// (Wayfinding.asset).

using Unity.Collections;
using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    public static class WayfindingTech
    {
        public const string Tech = "Runai_Wayfinding";

        #region Cached queries

        static readonly ComponentType[] QT_Standing =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadWrite<LineOfSight>(),
            ComponentType.Exclude<UnderConstruction>(),
        };
        static CachedEntityQuery QC_Standing;

        #endregion

        /// <summary>How far a building of the faction sees, as a multiple of what it says of itself.</summary>
        public static float SightMultiplier(Faction faction)
        {
            var research = FactionResearchState.Instance;
            return research != null && research.HasResearched(faction, Tech) ? Multiplier : 1f;
        }

        /// <summary>The same for one building; a site gets it when it is finished.</summary>
        public static float SightMultiplier(EntityManager em, Entity building)
            => em.HasComponent<FactionTag>(building) && !em.HasComponent<UnderConstruction>(building)
                ? SightMultiplier(em.GetComponentData<FactionTag>(building).Value) : 1f;

        /// <summary>The tech is done: every standing building sees further from now on.</summary>
        public static void Apply(EntityManager em, Faction faction)
        {
            float more = Multiplier;
            using var all = QC_Standing.Get(em, QT_Standing).ToEntityArray(Allocator.Temp);
            for (int i = 0; i < all.Length; i++)
                if (em.GetComponentData<FactionTag>(all[i]).Value == faction)
                    em.SetComponentData(all[i], new LineOfSight
                    { Radius = em.GetComponentData<LineOfSight>(all[i]).Radius * more });
        }

        private static float Multiplier => 1f + TechCatalog.TechEffect(Tech, "LineOfSight") / 100f;
    }
}
