using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Nobleman unit - Alanthor elite heavy infantry (Garrison Lv 2 unlock).
    /// Duelist: bonus damage vs Infantry (the SO's bonusVsTags). Trained under id
    /// "Alanthor_Nobleman" (SO gates it at minBuildingLevel 2).
    /// Fix #219: EM/ECB share a single generic CreateInternal via IEntityCreator.
    /// </summary>
    public static class Nobleman
    {
        // Stats come from the UnitDefSO (TechCatalog.Unit); tools/calculator is
        // a generated read-only view of the SOs, not a source.
        private const int PresentationID = 346;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_Nobleman");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryHeavy);
            // Bonus-vs-tags from the SO (the duelist bonus is its data).
            creator.AddComponent(entity, UnitTagParse.Bonus(def.bonusVsTags));

            return entity;
        }
    }
}
