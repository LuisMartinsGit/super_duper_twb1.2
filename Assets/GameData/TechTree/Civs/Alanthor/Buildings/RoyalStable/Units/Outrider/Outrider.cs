using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Outrider — Alanthor light cavalry (2026-08-04, design: the Royal
    /// Stable's cheap fast slot under the Cataphract). Raids, screens and
    /// scouts; folds instantly against a braced line. Own presentation id
    /// (349); dedicated art lands in a later visual wave.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Outrider
    {
        public const int PresentationID = 349;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_Outrider");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.Cavalry);

            // Light cavalry: +30% damage on a connecting charge. Read by
            // CombatDamageHelper while Charging is set.
            creator.AddComponent(entity, new TheWaningBorder.Abilities.InnateChargePct { Pct = 30f });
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
