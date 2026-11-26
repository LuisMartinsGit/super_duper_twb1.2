// SectUnitSpine.cs
// Shared body for the sect units and sect heroes (docs/Design/Religion.md §4,
// Sects.md §4). Every number comes from the unit's SO (CLAUDE.md "Factories
// hold no numbers"); each unit file adds only its trait, each hero file its
// hero kit. UnitFactory's dispatcher then adds tags, bonus-vs-tags and the
// transient pre-add set, as for every unit.

using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    public static class SectUnitSpine
    {
        /// <summary>The common unit body from the SO <paramref name="unitId"/>.
        /// A "ranged"/"magic" class unit gets the archer attack loop.</summary>
        public static Entity Create<TCreator>(TCreator creator, string unitId, int presentationId,
            float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit(unitId);
            bool ranged = def.IsRanged || def.attackRange > 2f;

            var e = UnitSpine.Body(creator, def, presentationId, position, faction,
                ranged ? UnitClass.Ranged : UnitClass.Melee,
                ranged ? DamageType.Ranged : DamageType.Melee, ArmorType.InfantryHeavy);
            if (ranged) UnitSpine.Ranged(creator, e, def, ShotTrajectory.Low);
            return e;
        }

        /// <summary>
        /// The hero kit on top of the body: unique tag (heroes earn XP through
        /// UniqueUnitTag — HeroLevelSystem), the sect, the SO's abilities, and
        /// hero level 1 (Heroes.md §1).
        /// </summary>
        public static void AddHeroKit<TCreator>(TCreator creator, Entity e, string unitId,
            int uniqueKind, string sectId)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit(unitId);
            creator.AddComponent(e, new UniqueUnitTag { Kind = uniqueKind });
            creator.AddComponent(e, new SectHeroTag { SectIndex = (byte)SectConfig.IndexOf(sectId) });
            creator.AddComponent(e, AbilityAssignment.Build(def.abilities ?? System.Array.Empty<string>()));
            creator.AddComponent(e, default(AbilityCooldowns));
            UnitSpine.HeroLevelOne(creator, e);
        }
    }
}
