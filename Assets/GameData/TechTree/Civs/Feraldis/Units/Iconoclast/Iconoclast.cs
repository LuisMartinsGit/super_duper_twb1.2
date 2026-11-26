// Feraldis Iconoclast — the high-value Lv 3 unit whose attacks bypass
// Veilstone node invulnerability (spec refinement #1). Every other unit's
// damage to a node is refunded by NodeInvulnerabilitySystem; an
// Iconoclast attack is the only path to Destroyed.
//
// Slow + hard-hitting + heavy HP. Trained at a fully-leveled Feraldis
// Longhouse (minBuildingLevel on its UnitDefSO). The body is UnitSpine;
// everything comes from the SO.

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using static TheWaningBorder.Core.Config.BorderConstants;

namespace TheWaningBorder.Entities
{
    public static class Iconoclast
    {
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Iconoclast");
            var e = UnitSpine.Body(creator, def, IconoclastPresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryHeavy);
            creator.AddComponent<IconoclastTag>(e);
            // THE CORRUPTOR (design 2026-08-05 rev.5). This unit is Feraldis's
            // Temple-trained answer to the Alanthor Scholar, and it now
            // finally does something: CorruptionRitualSystem reads CorruptorTag
            // to channel a well open. The old "Iconoclast aura" it was
            // originally specced for was never implemented — nothing in the
            // codebase read IconoclastTag at all — so the tag is kept purely
            // for reference stability and CorruptorTag carries the behaviour.
            creator.AddComponent<CorruptorTag>(e);
            creator.AddComponent<FeraldisUnitTag>(e);
            creator.AddComponent(e, new DesiredDestination { Position = float3.zero, Has = 0 });
            return e;
        }
    }
}
