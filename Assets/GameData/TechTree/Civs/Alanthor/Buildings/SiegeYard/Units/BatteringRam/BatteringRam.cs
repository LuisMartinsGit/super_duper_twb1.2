using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Battering Ram unit - Alanthor culture melee siege engine (calculator
    /// 2026-08: Siege Yard Lv 2). Melee range — it must physically touch the
    /// wall — with the highest anti-building damage per hit (+80 vs Building),
    /// and it CANNOT attack units: BuildingsOnlyAttacker (declared in the
    /// co-located BatteringRamComponents.cs) makes TargetingSystem skip every
    /// non-building candidate and MeleeCombatSystem drop a force-ordered
    /// non-building target instead of swinging.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class BatteringRam
    {
        public const int PresentationID = 347;

        /// <summary>Create Battering Ram using EntityManager.</summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        /// <summary>Create Battering Ram using EntityCommandBuffer for deferred creation.</summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_BatteringRam");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Siege, DamageType.Siege, ArmorType.Ranged);
            creator.AddComponent<SiegeTag>(entity);
            // Anti-structure ONLY — see class doc + BatteringRamComponents.cs.
            creator.AddComponent<BuildingsOnlyAttacker>(entity);

            // SO bonus-vs-tags (+80 vs Building). Design canon for the ram, so
            // it must survive a missing / ungenerated TechTreeCatalog entry or
            // an unparseable SO list: fall back to a hard +80 vs Building when
            // the parsed component comes back empty (Ballista pattern).
            var bonusVsTags = UnitTagParse.Bonus(def != null ? def.bonusVsTags : null);
            if (bonusVsTags.IsEmpty)
                bonusVsTags = new BonusVsTags
                {
                    Mask0 = (uint)UnitTagBits.Building,
                    Amount0 = 80,
                };
            creator.AddComponent(entity, bonusVsTags);

            return entity;
        }
    }
}
