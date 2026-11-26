using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Longbowman unit — Alanthor Archery Range Lv 3 tier.
    ///
    /// Very long range and damage but very slow rate of fire and fragile.
    /// Reuses ArcherState for the ranged-combat state machine — the
    /// Longbowman is a stat profile, not a new behaviour.
    ///
    /// One creator for both recipe ids: "Alanthor_Longbowman" is canonical,
    /// "Longbowman" is kept as an alias for reference stability (pid 205).
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Longbowman
    {
        // Stats come from the UnitDefSO (TechCatalog.Unit); tools/calculator is
        // a generated read-only view of the SOs, not a source.
        private const int PresentationID = 205;  // Crossbowman=204; sit next to it.

        /// <summary>Create Longbowman using EntityManager.</summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        /// <summary>Create Longbowman using EntityCommandBuffer for deferred creation.</summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_Longbowman");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Ranged, DamageType.Ranged, ArmorType.Ranged);
            creator.AddComponent<LongbowmanTag>(entity);      // task-110 distinguishing tag
            // Shared ranged state machine; projectile profile from the SO (design 2026-07-04).
            UnitSpine.Ranged(creator, entity, def, ShotTrajectory.High);
            return entity;
        }
    }
    // LongbowmanTag is defined in Core/Components/UnitComponents.cs (global namespace)
}
