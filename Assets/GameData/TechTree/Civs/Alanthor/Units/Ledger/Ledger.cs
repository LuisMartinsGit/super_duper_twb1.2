using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using TheWaningBorder.Abilities;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Ledger — Alanthor's automaton hero (trained at the Fortress, one per player).
    /// A hero like any other (docs/Design/Heroes.md §1): it fights, takes orders and
    /// levels from kills. Automate Facility casts itself on economy buildings in sight.
    /// </summary>
    public static class Ledger
    {
        public const int PresentationID = 250;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Ledger");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryHeavy);
            creator.AddComponent(entity, new DesiredDestination { Position = float3.zero, Has = 0 });

            creator.AddComponent<LedgerTag>(entity);
            creator.AddComponent<SolidBodyTag>(entity);
            creator.AddComponent<BloodlessTag>(entity);
            creator.AddComponent(entity, new UniqueUnitTag { Kind = UniqueUnitKind.Ledger });
            UnitSpine.HeroLevelOne(creator, entity);
            creator.AddComponent(entity, AbilityAssignment.Build(def.abilities));
            creator.AddComponent(entity, default(AbilityCooldowns));

            return entity;
        }
    }
}
