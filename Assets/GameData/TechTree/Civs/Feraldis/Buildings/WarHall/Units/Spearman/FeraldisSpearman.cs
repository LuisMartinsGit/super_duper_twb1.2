using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Feraldis Spearman — the Age 0 line-infantry chassis traded toward
    /// aggression: less HP, more attack (design 2026-08-05).
    ///
    /// Deliberately its OWN factory class rather than another id routed at
    /// the shared <see cref="Spearman"/> creator: that one reads the
    /// "Runai_Spearman" def, so reusing it would have silently given the
    /// Feraldis unit Runai stats.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class FeraldisSpearman
    {
        public const int PresentationID = 431;   // own Spearman.prefab on its SO (330 is the Runai Spearman)

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Spearman");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryHeavy);
            creator.AddComponent<SpearmanTag>(e);
            creator.AddComponent<FeraldisSpearmanTag>(e);
            creator.AddComponent<FeraldisUnitTag>(e);
            creator.AddComponent<ThrallTag>(e);
            return e;
        }
    }
}
