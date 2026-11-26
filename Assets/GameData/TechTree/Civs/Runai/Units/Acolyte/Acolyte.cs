// Runai acolyte — performs the Conversion ritual at active veilstone nodes.
// Vulnerable channeling unit (spec §5.4). Mechanical difficulty of the
// ritual is enforced by RitualDefenseSystem's RitualDefenseRunaiIntensity
// multiplier (spec §5.5: node fights enslavement hardest), not by the
// acolyte itself being weaker than a scholar.

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using static TheWaningBorder.Core.Config.BorderConstants;

namespace TheWaningBorder.Entities
{
    public static class Acolyte
    {
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Runai_Acolyte");

            // Not UnitSpine.Body: the Acolyte has no Target, AttackCooldown or
            // Defense — it keeps only the SO's Damage.
            var entity = UnitSpine.Identity(creator, def, AcolytePresentationID, position, faction, UnitClass.Magic);
            creator.AddComponent<AcolyteTag>(entity);
            creator.AddComponent(entity, new Damage { Value = (int)def.damage });
            UnitSpine.Population(creator, entity, def);
            creator.AddComponent(entity, new DesiredDestination { Position = float3.zero, Has = 0 });

            UnitSpine.CombatTypes(creator, entity, def, DamageType.Magic, ArmorType.Ranged);

            return entity;
        }
    }
}
