using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Ballista unit - Alanthor culture siege weapon (Siege Yard Lv 1). It
    /// COEXISTS with the Alanthor Catapult (AlanthorCatapult.cs): the Siege
    /// Yard trains all four engines — Ballista, Battering Ram, Catapult,
    /// Trebuchet (unification decision 32, 2026-10-03). Fires a single
    /// FLAT heavy bolt — no AOE, no lob — with a bonus vs Building and a slow
    /// reload (both on the SO). Shots carry CatapultShotTag (via CatapultTag) so the visual
    /// prefab's CatapultVisual arm driver + shot FX stay in charge of the
    /// projectile presentation until dedicated ballista art lands.
    ///
    /// Trained under id "Alanthor_Ballista". "Alanthor_Catapult" is its own
    /// unit, not an alias of this one.
    /// </summary>
    public static class Ballista
    {
        // (History: 338 was its own Synty ballista model, Ballista.prefab beside this
        // file). It shared 337 — the catapult model — until 2026-09-07.
        // 385: its OWN procedural visual (BallistaVisual beside this file).
        // It sat on 338 until 2026-09-29, which the Feraldis Hunter also uses
        // — the catalog's last-loaded prefab won, and every ballista rendered
        // as a human archer.
        public const int PresentationID = 385;

        /// <summary>
        /// Create Ballista using EntityManager.
        /// </summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        /// <summary>
        /// Create Ballista using EntityCommandBuffer for deferred creation.
        /// </summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Alanthor_Ballista");
            var entity = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Siege, DamageType.Siege, ArmorType.Ranged);
            creator.AddComponent<SiegeTag>(entity);
            // Keeps the single-shot fire path (the non-catapult siege branch
            // in RangedCombatSystem is a 3-bolt volley) and routes the shot
            // to the CatapultVisual-driven presentation.
            creator.AddComponent<CatapultTag>(entity);
            creator.AddComponent<BallistaShooterTag>(entity);

            // Siege ranged state — FLAT bolt unless the SO names a trajectory.
            UnitSpine.Ranged(creator, entity, def, ShotTrajectory.Flat);

            // NO AOEShooterData: the ballista is a single-target bolt.

            // Bonus-vs-tags from the SO (its anti-building bonus is its data).
            creator.AddComponent(entity, UnitTagParse.Bonus(def.bonusVsTags));

            return entity;
        }
    }
}
