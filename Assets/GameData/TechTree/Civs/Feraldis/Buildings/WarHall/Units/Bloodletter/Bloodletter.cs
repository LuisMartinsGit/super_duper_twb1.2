using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using static TheWaningBorder.Core.Config.FeraldisConstants;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Feraldis Bloodletter — low HP, low per-hit damage, high mobility.
    /// Its swing is a whirl: every enemy inside WhirlRadius is struck and
    /// left Bleeding. Built to open many small wounds at once, which is
    /// how Feraldis turns a skirmish into the blood its army frenzies on.
    ///
    /// Design: docs/Design/Age_1_Feraldis.md (2026-08-05).
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Bloodletter
    {
        public const int PresentationID = 342;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Bloodletter");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryLight);
            creator.AddComponent<BloodletterTag>(e);
            creator.AddComponent<FeraldisUnitTag>(e);
            creator.AddComponent(e, new WhirlAttack
            {
                Radius = WhirlRadius,
                BleedDamagePerSecond = BleedDamagePerSecond,
                BleedDuration = BleedDuration,
            });
            return e;
        }
    }
}
