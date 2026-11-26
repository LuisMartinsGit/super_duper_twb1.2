using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Siege Ram unit - Feraldis culture melee siege unit.
    /// Anti-structure melee siege weapon. Very high HP, slow, devastating vs buildings.
    /// Uses the melee pattern with SiegeTag.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class SiegeRam
    {
        private const int PresentationID = 340;

        /// <summary>Create SiegeRam using EntityManager.</summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        /// <summary>Create SiegeRam using EntityCommandBuffer for deferred creation.</summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_SiegeRam");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Siege, DamageType.Siege, ArmorType.InfantryHeavy);
            creator.AddComponent<SiegeTag>(e);
            creator.AddComponent<FeraldisUnitTag>(e);
            return e;
        }
    }
}
