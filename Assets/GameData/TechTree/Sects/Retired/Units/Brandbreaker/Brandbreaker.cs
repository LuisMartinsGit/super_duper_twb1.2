using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Brandbreaker unit - Hollow Brand sect siege infantry.
    /// Anti-structure melee unit.
    /// The body is <see cref="UnitSpine"/>.
    /// </summary>
    public static class Brandbreaker
    {
        private const int PresentationID = 379;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Sect_Brandbreaker");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Siege, DamageType.Siege, ArmorType.InfantryHeavy);
            creator.AddComponent<SiegeTag>(entity);
            creator.AddComponent<SectUniqueUnitTag>(entity);
            creator.AddComponent(entity, new UnitAbility { Id = AbilityId.WarCry, CooldownDuration = 18f, CooldownRemaining = 0f, Range = 0f });
            return entity;
        }
    }
}
