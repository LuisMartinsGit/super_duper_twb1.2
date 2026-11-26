using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Berserker unit — converted from workers at Fiendstone Keep.
    /// High attack and speed, no armor, low HP, impossible to heal.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Berserker
    {
        private const int PresentationID = 210;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Berserker");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryHeavy);
            creator.AddComponent<BerserkerTag>(e);
            creator.AddComponent<UnhealableTag>(e);
            // Frenzies on blood like the rest of the Feraldis roster
            // (docs/Design/Age_1_Feraldis.md). Also applies to Berserkers
            // converted from workers at the Fiendstone Keep — they come
            // through this same factory.
            creator.AddComponent<FeraldisUnitTag>(e);
            return e;
        }
    }
}
