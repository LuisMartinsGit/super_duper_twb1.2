using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Judicator unit - Shard Judgment sect melee infantry.
    /// Balanced heavy melee fighter that enforces trade route security.
    /// The body is <see cref="SectUnitSpine"/>.
    /// </summary>
    public static class Judicator
    {
        private const int PresentationID = 377;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var entity = SectUnitSpine.Create(creator, "Sect_Judicator", PresentationID, position, faction);
            creator.AddComponent<SectUniqueUnitTag>(entity);
            creator.AddComponent(entity, new UnitAbility { Id = AbilityId.Condemn, CooldownDuration = 20f, CooldownRemaining = 0f, Range = 10f });
            return entity;
        }
    }
}
