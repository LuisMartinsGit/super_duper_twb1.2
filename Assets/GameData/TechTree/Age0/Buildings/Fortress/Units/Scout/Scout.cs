using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using TheWaningBorder.Abilities;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Scout unit - fast reconnaissance unit.
    /// High movement speed and line of sight, low combat stats.
    /// Fix #219: EM/ECB share a single generic CreateInternal via IEntityCreator.
    /// </summary>
    public static class Scout
    {
        // Vision-only while its damage is 0 (Damage<=0 short-circuits
        // TargetingSystem, same gate as Litharch); with damage > 0 it targets
        // and fights like any melee unit.
        private const int PresentationID = 206;
        private const string ArmedScoutsTech = "ArmedScouts";

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => CreateAs(em, "Scout", PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => CreateAs(ecb, "Scout", PresentationID, position, faction);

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
            float damage = def.damage;

            // The ArmedScouts research arms the Scout (2026-10-03, unification
            // item 13). The Scout SO's damage is 0 — vision-only, which
            // short-circuits TargetingSystem — and the damage is the TECH's
            // data: ArmedScouts.asset SETs it (`unit:Scout Damage Set 2`).
            // Read here so EVERY spawn path comes out armed once researched.
            // Scouts alive when the research lands are armed by
            // TechEffectSystem's generic sweep from the same entry.
            bool armed = FactionResearchState.Instance != null &&
                         FactionResearchState.Instance.HasResearched(faction, ArmedScoutsTech);
            if (armed)
                damage = math.max(damage, TechCatalog.TechEffect(ArmedScoutsTech, "Damage"));

            // Not UnitSpine.Body: the Scout has no Defense component, and its
            // damage can come from the ArmedScouts tech.
            var entity = UnitSpine.Identity(creator, def, presentationId, position, faction, UnitClass.Scout);
            creator.AddComponent(entity, new Damage { Value = (int)damage });
            // MeleeCombatSystem's query requires AttackCooldown — without it an
            // armed scout acquires targets and swings but never deals damage.
            creator.AddComponent(entity, new AttackCooldown { Cooldown = def.attackCooldown, Timer = 0f });
            creator.AddComponent(entity, new Target { Value = Entity.Null });
            UnitSpine.Population(creator, entity, def);
            // MovementSystem's query requires DesiredDestination. AIScoutingBehavior
            // sets it via ecb.SetComponent<DesiredDestination> — that path NREs
            // without the component baked in. (task-062 G-3)
            creator.AddComponent(entity, new DesiredDestination { Position = float3.zero, Has = 0 });

            UnitSpine.CombatTypes(creator, entity, def, DamageType.Melee, ArmorType.InfantryLight);

            // Abilities from the SO 'abilities' field. Use Celestar is unlocked
            // by the (Alanthor-only) ScoutingCelestarii research; it is a
            // PASSIVE since 2026-10-19, run by CelestarPassiveSystem
            // (Abilities/UseCelestar/).
            creator.AddComponent(entity, new ScoutSightState { BaseLos = def.lineOfSight, LastHealth = (int)def.hp });
            var abilityList = new System.Collections.Generic.List<string>();
            if (def.abilities != null) abilityList.AddRange(def.abilities);
            bool celestar = FactionResearchState.Instance != null &&
                            FactionResearchState.Instance.HasResearched(faction, "ScoutingCelestarii");
            if (celestar && !abilityList.Contains("Use Celestar")) abilityList.Add("Use Celestar");
            creator.AddComponent(entity, AbilityAssignment.Build(abilityList.ToArray()));
            creator.AddComponent(entity, default(AbilityCooldowns));

            return entity;
        }
    }
}
