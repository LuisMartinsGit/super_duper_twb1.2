using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using static TheWaningBorder.Core.Config.FeraldisConstants;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Feraldis Raider — LIGHT CAVALRY (design 2026-08-05 rev.2; was an
    /// uncontrollable infantry skirmisher). Fast harasser whose hits leave
    /// enemy BUILDINGS burning: it doesn't siege a structure down, it rides
    /// past and leaves it smouldering.
    ///
    /// ONE unit definition, TWO spawn paths:
    ///   * <see cref="Create"/>            — trained at the Pasture, player-controlled.
    ///   * <see cref="CreateUncontrolled"/> — the free wave a Feraldis House
    ///     spits out on build/upgrade, driven by FeraldisRaiderPatrolSystem.
    /// Keeping them one entity means a buff to the Raider is felt in both
    /// places, which is what the design always intended ("subset of the same
    /// Raider concept").
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class FeraldisRaider
    {
        public const int PresentationID = 341;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction, controllable: true));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction, controllable: true));

        /// <summary>House-spawned wave: identical unit, but the player can
        /// neither select nor command it.</summary>
        public static Entity CreateUncontrolled(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction, controllable: false));

        /// <summary>House-spawned wave (ECB variant).</summary>
        public static Entity CreateUncontrolled(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction, controllable: false));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position,
            Faction faction, bool controllable)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Raider");
            var e = UnitSpine.Identity(creator, def, PresentationID, position, faction, UnitClass.Melee);
            UnitSpine.Attack(creator, e, def);
            // House-spawned waves are FREE (docs/Design/Age_1_Feraldis.md:
            // "uncontrollable, do not consume population", Pop: 0). Only a
            // raider you actually trained costs a slot. The shared creation
            // path used to stamp 1 for both, so every House wave quietly taxed
            // the population budget — and, because those raiders counted
            // toward the AI's army floor, made the AI think it had recruited.
            creator.AddComponent(e, new PopulationCost { Amount = controllable ? def.populationCost : 0 });
            UnitSpine.CombatTypes(creator, e, def, DamageType.Melee, ArmorType.Cavalry);
            creator.AddComponent(e, UnitSpine.DefenseFrom(def));
            creator.AddComponent<CavalryTag>(e);

            // The signature: enemy structures it strikes keep burning.
            creator.AddComponent(e, new InflictsBuildingBurn
            {
                DamagePerSecond = RaiderBuildingDotPerSecond,
                Duration = RaiderBuildingDotDuration,
            });

            creator.AddComponent(e, new DesiredDestination { Has = 0 });
            creator.AddComponent<FeraldisRaiderTag>(e);
            creator.AddComponent<FeraldisUnitTag>(e);
            if (!controllable)
                creator.AddComponent<NotControllableTag>(e);

            return e;
        }
    }
}
