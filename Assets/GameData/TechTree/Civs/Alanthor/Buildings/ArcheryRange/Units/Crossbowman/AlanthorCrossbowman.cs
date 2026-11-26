using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Alanthor crossbowman — heavy ranged infantry trained at the Practice
    /// Range (Lv 2 unlock). Slow, thumping bolt; shines against high-HP /
    /// heavy-armor targets.
    ///
    /// The ONLY crossbowman in the game (calculator 2026-08): the legacy
    /// Age 0 "Crossbowman" was retired and its recipe id now aliases to this
    /// creator. TechTreeDB id is <c>"Alanthor_Crossbowman"</c>.
    ///
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class AlanthorCrossbowman
    {
        // Stats come from the UnitDefSO (TechCatalog.Unit); tools/calculator is
        // a generated read-only view of the SOs, not a source.
        private const int PresentationID = 335;

        /// <summary>
        /// Create Alanthor Crossbowman using EntityManager.
        /// </summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        /// <summary>
        /// Create Alanthor Crossbowman using EntityCommandBuffer for deferred creation.
        /// </summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_Crossbowman");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Ranged, DamageType.Ranged, ArmorType.Ranged);
            // Projectile profile (design 2026-07-04): trajectory + speed from the SO.
            UnitSpine.Ranged(creator, entity, def, ShotTrajectory.Flat);
            return entity;
        }
    }
}
