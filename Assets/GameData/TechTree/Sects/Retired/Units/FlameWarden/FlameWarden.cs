using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// FlameWarden unit - Still Flame sect melee infantry.
    /// Fast melee fighter with moderate stats across the board.
    /// The body is <see cref="UnitSpine"/>.
    /// </summary>
    public static class FlameWarden
    {
        private const int PresentationID = 374;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Sect_FlameWarden");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryHeavy);
            creator.AddComponent<SectUniqueUnitTag>(entity);
            creator.AddComponent(entity, new UnitAbility { Id = AbilityId.Sanction, CooldownDuration = 10f, CooldownRemaining = 0f, Range = 6f });
            return entity;
        }
    }
}
