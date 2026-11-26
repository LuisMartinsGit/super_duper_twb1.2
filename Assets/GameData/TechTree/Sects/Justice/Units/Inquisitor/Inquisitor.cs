// The Inquisitor — Sect of Justice's unit lever (task-063 spec, Lv I:
// "slow caster, cleanse 1 debuff from ally on cooldown"). A non-combat
// support caster: InquisitorCleanseSystem strips a debuff (CodexFrozen)
// from a nearby ally every CleanseCooldown seconds. Carries no Damage
// component so combat systems never enlist it. Trained at the Temple of
// Ridan once Justice is adopted.

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    public static class Inquisitor
    {
        public const int PresentationID = 406; // 388-403 taken; see PresentationSpawnSystem table

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            // No attack: identity, population, armour and defence only, all from the SO.
            var def = TechCatalog.Unit("Sect_Inquisitor");
            var entity = UnitSpine.Identity(creator, def, PresentationID, position, faction, UnitClass.Support);
            creator.AddComponent<InquisitorTag>(entity);
            creator.AddComponent(entity, new InquisitorState { CleanseCooldown = 0f });
            UnitSpine.Population(creator, entity, def);
            creator.AddComponent(entity, new ArmorTypeData { Value = CombatTypeParse.Armor(def.armorType, ArmorType.InfantryLight) });
            creator.AddComponent(entity, UnitSpine.DefenseFrom(def));

            return entity;
        }
    }
}
