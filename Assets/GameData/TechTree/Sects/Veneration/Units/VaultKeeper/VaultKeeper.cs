using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// VaultKeeper unit - Quiet Vault sect melee infantry.
    /// Defensive melee unit that guards trade routes and vaults.
    /// The body is <see cref="SectUnitSpine"/>.
    /// </summary>
    public static class VaultKeeper
    {
        private const int PresentationID = 375;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var entity = SectUnitSpine.Create(creator, "Sect_VaultKeeper", PresentationID, position, faction);
            creator.AddComponent<SectUniqueUnitTag>(entity);
            creator.AddComponent(entity, new UnitAbility { Id = AbilityId.Safeguard, CooldownDuration = 18f, CooldownRemaining = 0f, Range = 0f });
            return entity;
        }
    }
}
