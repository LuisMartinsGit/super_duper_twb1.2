using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// The Siege Yard's CANNON (the Trebuchet's successor since 2026-12-26,
    /// decision 138; the id, this class and TrebuchetState keep the old
    /// name, as the cannon on the wall does). It outranges every other engine
    /// and every tower and fires ONE fast, flat ball that bursts over an area
    /// (AOEShooterData) and hits buildings hardest, but it MUST SET UP first:
    /// TrebuchetState (co-located TrebuchetComponents.cs) starts packed,
    /// TrebuchetDeploySystem flips Deployed once it has stood long enough with
    /// a live target, and RangedCombatSystem refuses to aim or fire while
    /// Deployed == 0. Any movement packs it again.
    ///
    /// CatapultTag keeps the single-AOE-ball fire path (the non-catapult
    /// siege branch is a 3-bolt pierce volley); a FLAT trajectory flies the
    /// SO's own projectileSpeed, with no hang time.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO, and
    /// the look from AetherEngine on its prefab.
    /// </summary>
    public static class Trebuchet
    {
        public const int PresentationID = 433;   // Trebuchet.prefab on its SO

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
            // One ball that bursts (see class doc) instead of the 3-bolt
            // pierce volley.
            creator.AddComponent<CatapultTag>(entity);
            creator.AddComponent<TrebuchetShooterTag>(entity);

            // Siege ranged state: a cannon shoots flat (the SO names it).
            UnitSpine.Ranged(creator, entity, def, ShotTrajectory.Flat);

            // Splash — RangedCombatSystem copies this onto every ball as
            // AOEProjectile (the old Catapult pattern).
            creator.AddComponent(entity, new AOEShooterData { Radius = def.aoeRadius });

            // Deploy state: spawns PACKED — TrebuchetDeploySystem runs the
            // set-up once it stands with a live target.
            creator.AddComponent(entity, new TrebuchetState { Deployed = 0, Timer = 0f });
            // The clocks of Shrapnel and Rapid Fire (CannonSkillSystem).
            creator.AddComponent(entity, new TheWaningBorder.Abilities.CannonSkills());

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
