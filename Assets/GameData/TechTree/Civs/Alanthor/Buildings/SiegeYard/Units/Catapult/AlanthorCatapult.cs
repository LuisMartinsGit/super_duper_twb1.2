// AlanthorCatapult.cs
// Alanthor Siege Yard, unit 3 of 4 (Ballista / Battering Ram / Catapult /
// Trebuchet — roster settled 2026-08-27).
//
// This unit exists to split a job the Ballista used to do alone. The two are
// deliberately opposite halves of the siege tier:
//
//   Ballista  — FLAT bolt, single target, no splash, +30 vs Building.
//               Picks one hard thing and drills it.
//   Catapult  — LOBBED stone, AOE radius 3, bonus vs massed INFANTRY.
//               Picks one crowd and deletes it.
//
// Note the Catapult is the ANTI-UNIT piece, not a second wall-breaker: the
// Trebuchet already owns +80 vs Building, and giving the Catapult a building
// bonus too would make the Ballista and Trebuchet redundant with each other.
// Wide area damage, strong against units (design 2026-08-27).
//
// Naming: the class is AlanthorCatapult, not Catapult, because
// TheWaningBorder.Entities.Catapult is already the RUNAI catapult
// (Civs/Runai/Buildings/SiegeWorkshop/Units/Catapult/). The two are separate
// entities with separate ids, stats and prefabs that happen to share a
// player-facing word — see the id note in UnitFactory.
//
// Shots carry CatapultTag so CatapultVisual's arm driver and the lobbed shot
// FX stay in charge of the projectile presentation.

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Alanthor Catapult — lobbed area siege, trained at the Siege Yard.
    /// Trained under id "Alanthor_Catapult".
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class AlanthorCatapult
    {
        private const int PresentationID = 420;   // own pid (350 was Runai_Outpost's, so the catapult spawned without its art)

        /// <summary>Create via EntityManager (immediate).</summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        /// <summary>Create via EntityCommandBuffer (deferred).</summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_Catapult");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Siege, DamageType.Siege, ArmorType.Ranged);
            creator.AddComponent<SiegeTag>(entity);
            creator.AddComponent<CatapultTag>(entity);

            // Projectile profile: LOBBED stone unless the SO names a trajectory.
            // The arc is the whole point — it is what lets the Catapult fire
            // over its own infantry line.
            UnitSpine.Ranged(creator, entity, def, ShotTrajectory.High);

            // The splash IS the unit. Unlike the Ballista this must never be
            // omitted, so it is added unconditionally from the resolved radius.
            creator.AddComponent(entity, new AOEShooterData { Radius = def.aoeRadius });

            // Anti-infantry, NOT anti-building — see the header note. Falls back
            // to a hard +20 vs Infantry when the SO list is missing or
            // unparseable, so the unit never ships as a plain-damage lobber.
            var bonusVsTags = UnitTagParse.Bonus(def != null ? def.bonusVsTags : null);
            if (bonusVsTags.IsEmpty)
                bonusVsTags = new BonusVsTags
                {
                    Mask0 = (uint)UnitTagBits.Infantry,
                    Amount0 = 20,
                };
            creator.AddComponent(entity, bonusVsTags);

            return entity;
        }
    }
}
