using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using static TheWaningBorder.Core.Config.FeraldisConstants;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Feraldis Firethrower — hurls burning balls of fire. Where the shot
    /// lands on bloodsoaked ground, the BLOOD CATCHES FIRE: the pool is
    /// consumed and the whole patch burns, damaging everything in it
    /// (FeraldisIgnition, driven off the IgnitesBlood rider carried by each
    /// shot).
    ///
    /// This is the culture's release valve. Everything else in the Feraldis
    /// kit accumulates blood — frenzy ground, totem fuel — and the
    /// Firethrower spends it. On clean ground it is just a mediocre ranged
    /// attack, which is the point.
    ///
    /// Design: docs/Design/Age_1_Feraldis.md (2026-08-05 rev.2).
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Firethrower
    {
        public const int PresentationID = 344;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Firethrower");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Ranged, DamageType.Ranged, ArmorType.Ranged);
            creator.AddComponent<FeraldisUnitTag>(e);
            UnitSpine.Ranged(creator, e, def, ShotTrajectory.Low);

            // The signature. RangedCombatSystem copies this onto every shot,
            // so a fireball still ignites after its thrower is killed.
            creator.AddComponent(e, new IgnitesBlood
            {
                Radius = IgnitionRadius,
                DamagePerSecond = IgnitionDamagePerSecond,
                Duration = IgnitionSeconds,
            });
            return e;
        }
    }
}
