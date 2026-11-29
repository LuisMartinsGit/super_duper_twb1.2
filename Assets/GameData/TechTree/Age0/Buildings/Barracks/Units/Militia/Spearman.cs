using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Spearman unit - the Age 0 Militia (id "Spearman"); Alanthor's Spearman
    /// (AlanthorSpearman) is built here from its own SO.
    /// Anti-cavalry specialist: +15 flat damage vs Cavalry-tagged targets.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Spearman
    {
        // Stats come from the UnitDefSO (TechCatalog.Unit); tools/calculator is
        // a generated read-only view of the SOs, not a source.
        private const int PresentationID = 368;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => CreateAs(em, "Spearman", PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => CreateAs(ecb, "Spearman", PresentationID, position, faction);

        /// <summary>A body from the SO <paramref name="unitId"/>: this unit, or
        /// a culture's look variant of it (decision 121).</summary>
        public static Entity CreateAs(EntityManager em, string unitId, int presentationId, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), unitId, presentationId, position, faction));

        public static Entity CreateAs(EntityCommandBuffer ecb, string unitId, int presentationId, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), unitId, presentationId, position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, string unitId, int presentationId, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit(unitId);
            var entity = UnitSpine.Body(creator, def, presentationId, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.InfantryHeavy);
            creator.AddComponent<SpearmanTag>(entity);

            // SO bonus-vs-tags (+15 vs Cavalry). The anti-cavalry bonus is
            // design canon for the Spearman (calculator "Special"), so fall
            // back to a hard +15 vs Cavalry when the parsed component comes
            // back empty (missing/ungenerated catalog entry).
            var bonusVsTags = UnitTagParse.Bonus(def != null ? def.bonusVsTags : null);
            if (bonusVsTags.IsEmpty)
                bonusVsTags = new BonusVsTags
                {
                    Mask0 = (uint)UnitTagBits.Cavalry,
                    Amount0 = 15,
                };
            creator.AddComponent(entity, bonusVsTags);

            return entity;
        }
    }
}
