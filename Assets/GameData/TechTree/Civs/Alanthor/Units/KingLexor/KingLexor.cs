using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using TheWaningBorder.Abilities;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// King Lexor — Alanthor hero cavalry (trained at the Fortress, one per player).
    /// Passive leadership aura (King's Call) buffs allied Alanthor units; active
    /// Liquid Courage (90% DR + attack, with the Veilshift Withdrawal + Life Cling
    /// aftermath chain). One-per-player limit + escalating respawn train-time are
    /// enforced at the training gate (see HeroTrainLimit / CommandRouter /
    /// TrainingSystem). Placeholder art (pid 251 -> capsule); stats placeholder.
    /// </summary>
    public static class KingLexor
    {
        // Stats come from the UnitDefSO (TechCatalog.Unit); tools/calculator is
        // a generated read-only view of the SOs, not a source.
        public const int PresentationID = 251;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("King Lexor");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.Cavalry);
            // The King rides as heavy cavalry: +50% on a connecting charge, on top
            // of the flat bonus his own King's Call aura grants.
            creator.AddComponent(entity, new InnateChargePct { Pct = 50f });

            // Hero / unique + abilities, from the SO 'abilities' field.
            creator.AddComponent(entity, new UniqueUnitTag { Kind = UniqueUnitKind.KingLexor });
            creator.AddComponent(entity, AbilityAssignment.Build(def.abilities));
            creator.AddComponent(entity, default(AbilityCooldowns));

            // Hero levels 1..10, earned from kills (docs/Design/Heroes.md §1).
            // He enters at 1 and climbs by fighting; Honour thy Pledge stays
            // hidden until he reaches 4.
            //
            // A returning king is overwritten by TrainingSystem immediately
            // after this returns (§5): the factory cannot know his record.
            UnitSpine.HeroLevelOne(creator, entity);

            return entity;
        }
    }
}
