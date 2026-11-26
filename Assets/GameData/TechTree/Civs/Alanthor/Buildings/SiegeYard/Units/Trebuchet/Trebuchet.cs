using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Trebuchet unit - Alanthor culture long-range AoE siege engine
    /// (calculator 2026-08: Siege Yard Lv 3). Outranges every other engine
    /// and every tower, lobs ONE slow high-arc stone that bursts for AoE
    /// radius 6 (AOEShooterData, the old Catapult component), +80 vs
    /// Building — but it MUST UNPACK to fire: TrebuchetState (co-located
    /// TrebuchetComponents.cs) starts packed, TrebuchetDeploySystem flips
    /// Deployed after 3 s standing with a live target, and RangedCombatSystem
    /// refuses to aim/fire while Deployed == 0. Any movement packs it again.
    ///
    /// CatapultTag keeps the single-AOE-stone fire path (the non-catapult
    /// siege branch is a 3-bolt pierce volley) and routes the shot to the
    /// catapult FX presentation; the hang-time formula there gives the lob
    /// its slow 2-3 s flight.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class Trebuchet
    {
        // The SO's projectile speed is nominal; in practice the catapult
        // hang-time formula in RangedCombatSystem overrides high-arc
        // CatapultTag shots to a slow 2-3 s flight scaled by range.
        public const int PresentationID = 433;   // Trebuchet.prefab (Synty) on its SO; 348 was the procedural TrebuchetVisual

        /// <summary>Create Trebuchet using EntityManager.</summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        /// <summary>Create Trebuchet using EntityCommandBuffer for deferred creation.</summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_Trebuchet");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Siege, DamageType.Siege, ArmorType.Ranged);
            creator.AddComponent<SiegeTag>(entity);
            // Single lobbed AOE stone + catapult FX + hang-time flight (see
            // class doc) instead of the 3-bolt pierce volley.
            creator.AddComponent<CatapultTag>(entity);
            creator.AddComponent<TrebuchetShooterTag>(entity);

            // Siege ranged state — HIGH arc lob unless the SO names a trajectory.
            UnitSpine.Ranged(creator, entity, def, ShotTrajectory.High);

            // Splash — RangedCombatSystem copies this onto every stone as
            // AOEProjectile (the old Catapult pattern).
            creator.AddComponent(entity, new AOEShooterData { Radius = def.aoeRadius });

            // Deploy state: spawns PACKED — TrebuchetDeploySystem runs the
            // 3 s set-up once it stands with a live target.
            creator.AddComponent(entity, new TrebuchetState { Deployed = 0, Timer = 0f });

            // SO bonus-vs-tags (+80 vs Building). Design canon for this siege
            // unit, so it must survive a missing / ungenerated TechTreeCatalog
            // entry or an unparseable SO list: fall back to a hard +80 vs
            // Building when the parsed component comes back empty (Ballista
            // pattern).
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
