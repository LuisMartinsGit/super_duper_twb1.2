using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Nullblade unit - Unmaker's Grasp sect light melee infantry.
    /// Fast anti-Veilstone melee fighter.
    /// The body is <see cref="UnitSpine"/>.
    /// </summary>
    public static class Nullblade
    {
        private const int PresentationID = 381;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Sect_Nullblade");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryLight);
            creator.AddComponent<SectUniqueUnitTag>(entity);
            creator.AddComponent(entity, new UnitAbility { Id = AbilityId.VoidStrike, CooldownDuration = 20f, CooldownRemaining = 0f, Range = 0f });
            return entity;
        }
    }
}
