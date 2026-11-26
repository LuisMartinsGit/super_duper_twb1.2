using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using static TheWaningBorder.Core.Config.FeraldisConstants;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Feraldis Suicidal — a walking bomb. No attack at all: it runs at the
    /// enemy soaking ranged fire (heavy ranged defense, deep HP pool) and
    /// detonates, leaving a large blood pool.
    ///
    /// The point of the unit is that BOTH outcomes feed Feraldis: reaching
    /// the line detonates it, and being shot down detonates it too. Enemy
    /// fire is converted into the bloodsoaked ground the rest of the army
    /// frenzies on and the War Totems drink.
    ///
    /// It carries Damage { 1 } and a very long AttackCooldown ON PURPOSE —
    /// this is what makes it CHARGE, and it took two passes to get right:
    ///   * MeleeCombatSystem's query requires Damage + AttackCooldown, and
    ///     that system is what re-issues the chase DesiredDestination every
    ///     frame. Without those components the unit acquires a target and
    ///     then stands still (TargetingSystem actively zeroes the
    ///     destination while an AttackCommand is present).
    ///   * TargetingSystem additionally refuses to AUTO-acquire for any unit
    ///     whose Damage.Value is 0 (the deliberate Litharch rule), so a
    ///     literal 0 left it inert until manually ordered.
    /// The nominal 1 damage is never dealt: the detonation trigger is
    /// wider than melee range, so it always blows up before it swings.
    /// Design: docs/Design/Age_1_Feraldis.md (2026-08-05).
    /// The rest of the body is <see cref="UnitSpine"/>, from the SO.
    /// </summary>
    public static class Suicidal
    {
        public const int PresentationID = 343;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_Suicidal");
            var e = UnitSpine.Identity(creator, def, PresentationID, position, faction, UnitClass.Melee);
            // See the class remarks: these two are what make it CHARGE.
            // Must be >= 1 or TargetingSystem never auto-acquires.
            creator.AddComponent(e, new Damage { Value = 1 });
            creator.AddComponent(e, new AttackCooldown { Cooldown = 99f, Timer = 0f });
            creator.AddComponent(e, new Target { Value = Entity.Null });
            UnitSpine.Population(creator, e, def);
            // Armor profile is the whole design: it shrugs off arrows on the
            // approach but is soft to anything that reaches it.
            UnitSpine.CombatTypes(creator, e, def, DamageType.Melee, ArmorType.InfantryHeavy);
            creator.AddComponent(e, UnitSpine.DefenseFrom(def));
            creator.AddComponent<SuicidalTag>(e);
            creator.AddComponent<FeraldisUnitTag>(e);
            creator.AddComponent(e, new SuicideCharge
            {
                TriggerRadius = SuicideTriggerRadius,
                BlastRadius = SuicideBlastRadius,
                BlastDamage = SuicideBlastDamage,
                BloodAmount = SuicideBloodAmount,
            });
            return e;
        }
    }
}
