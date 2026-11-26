using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Feraldis Plunderer — the Raider Camp's output and the entire Feraldis
    /// economy. Free, uncontrollable, and deliberately pathetic in a fight.
    /// It is not a threat, it is a tax collector.
    ///
    /// Its value is <see cref="PlunderPurse"/>: while it is actually raiding
    /// (engaging an enemy, outside its owner's influence AND outside the
    /// curse's), it drains the victim's bank into its owner's. Feraldis does
    /// not gather — it takes.
    ///
    /// Design: docs/Design/Age_1_Feraldis.md § Raider Camp (2026-08-05 rev.3).
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Plunderer
    {
        /// <summary>
        /// Anything at all kills a Plunderer (2026-08-05 PM) — a stray arrow,
        /// one swing, a single tick of curse exposure. In exchange it gets a
        /// two-second berserk before it drops (FeraldisDeathInterceptor). The
        /// raid economy was winning games on its own; the raiders themselves
        /// now have to be *escorted* to survive contact rather than tanking
        /// their way through it.
        /// </summary>
        public const int PresentationID = 341;   // shares the raider visual

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Plunderer");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryLight);

            // Born with an (empty) destination so the patrol driver only ever
            // has to SET it — no structural change on a unit that spawns
            // continuously. Cheap insurance for the hottest spawn path in
            // the game.
            creator.AddComponent(e, new DesiredDestination { Has = 0 });
            creator.AddComponent<PlundererTag>(e);
            creator.AddComponent<FeraldisUnitTag>(e);
            // Reuses the existing uncontrollable-raider aggression driver.
            creator.AddComponent<FeraldisRaiderTag>(e);
            creator.AddComponent<NotControllableTag>(e);
            creator.AddComponent(e, new PlunderPurse());
            return e;
        }
    }
}
