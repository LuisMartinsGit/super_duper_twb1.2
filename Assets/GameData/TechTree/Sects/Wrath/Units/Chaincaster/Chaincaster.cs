using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Chaincaster unit - Flamewrought Chains sect ranged magic unit.
    /// Control-oriented caster with moderate range and lower damage.
    /// Uses ArcherState for ranged attack behavior; every value from the SO.
    /// The body is <see cref="UnitSpine"/>.
    /// </summary>
    public static class Chaincaster
    {
        private const int PresentationID = 380;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Sect_Chaincaster");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Magic, DamageType.Magic, ArmorType.Ranged);
            UnitSpine.Ranged(creator, entity, def);   // the SO's projectile profile
            creator.AddComponent<SectUniqueUnitTag>(entity);
            creator.AddComponent(entity, new UnitAbility { Id = AbilityId.ChainBind, CooldownDuration = 14f, CooldownRemaining = 0f, Range = 12f });
            return entity;
        }
    }
}
