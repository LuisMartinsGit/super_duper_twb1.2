using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Feraldis AXE THROWER (code id `Feraldis_Hunter`, kept for reference
    /// stability — the code always described this unit as an axe thrower and
    /// the 2026-08-05 rev.2 design makes that its name).
    ///
    /// Shorter range than the Archer, much more damage, and its landed shots
    /// inflict Bleeding — which per the design rule is damage over time AND
    /// blood on the ground, so a line of Axe Throwers paints the field its
    /// own army frenzies on. Never retreats (no minimum range on its SO): it
    /// keeps throwing at point blank.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Hunter
    {
        private const int PresentationID = 338;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Hunter");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Ranged, DamageType.Ranged, ArmorType.InfantryLight);
            creator.AddComponent<FeraldisUnitTag>(e);
            UnitSpine.Ranged(creator, e, def, ShotTrajectory.Low);

            // The signature: every landed axe bleeds the target. Copied onto
            // each shot by RangedCombatSystem, so a thrown axe still bleeds
            // after its thrower dies.
            creator.AddComponent(e, new InflictsBleed
            {
                DamagePerSecond = TheWaningBorder.Core.Config.FeraldisConstants.AxeBleedDamagePerSecond,
                Duration = TheWaningBorder.Core.Config.FeraldisConstants.AxeBleedDuration,
            });
            return e;
        }
    }
}
