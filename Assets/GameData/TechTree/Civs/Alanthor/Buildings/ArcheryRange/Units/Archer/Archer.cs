using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Archer unit - ranged infantry.
    /// Attacks from a distance, retreats when enemies get too close.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Archer
    {
        private const int PresentationID = 202;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_Archer");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Ranged, DamageType.Ranged, ArmorType.Ranged);
            UnitSpine.Ranged(creator, e, def, ShotTrajectory.Low);
            return e;
        }
    }
}
