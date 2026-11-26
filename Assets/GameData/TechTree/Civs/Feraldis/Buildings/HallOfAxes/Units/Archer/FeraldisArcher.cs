using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Feraldis Archer — the Age 0 / Alanthor Archer with less range and less
    /// defense (design 2026-08-05 rev.2). Same bow, worse discipline: it
    /// opens Feraldis's range-for-violence ladder, where every tier throws
    /// less far and hurts more.
    ///
    /// Its own factory rather than another id pointed at the shared Archer
    /// creator, so the stat split is explicit and can diverge further.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class FeraldisArcher
    {
        public const int PresentationID = 428;       // own Archer.prefab (Archer Warrior variant) on its SO

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Archer");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Ranged, DamageType.Ranged, ArmorType.Ranged);
            creator.AddComponent<FeraldisUnitTag>(e);
            UnitSpine.Ranged(creator, e, def, ShotTrajectory.Low);
            return e;
        }
    }
}
