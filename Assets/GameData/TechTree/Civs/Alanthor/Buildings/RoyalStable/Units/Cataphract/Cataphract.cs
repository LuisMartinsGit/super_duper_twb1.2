using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Cataphract unit - Alanthor culture heavy cavalry.
    /// Heavily armored mounted unit. Slower than light cavalry but very durable.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Cataphract
    {
        private const int PresentationID = 336;

        /// <summary>Create Cataphract using EntityManager.</summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        /// <summary>Create Cataphract using EntityCommandBuffer for deferred creation.</summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_Cataphract");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.Cavalry);

            // Heavy shock cavalry: +50% damage on a connecting charge. Read by
            // CombatDamageHelper while Charging is set.
            creator.AddComponent(entity, new TheWaningBorder.Abilities.InnateChargePct { Pct = 50f });
            creator.AddComponent<CavalryTag>(entity);

            // Royal Stable horn techs (War Horn / Full Gallop) are granted at spawn
            // when researched; TechEffectSystem back-fills cavalry already on the map.
            creator.AddComponent(entity, TheWaningBorder.Abilities.AbilityAssignment
                .BuildCavalryAbilities(faction, def != null ? def.abilities : null));
            creator.AddComponent(entity, default(TheWaningBorder.Abilities.AbilityCooldowns));

            return entity;
        }
    }
}
