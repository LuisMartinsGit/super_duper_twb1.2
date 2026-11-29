// Litharch.cs
// Support healer unit - can heal friendly units

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Litharch - Era 1 support unit specialized in healing.
    /// Trained at the Temple of Ridan.
    ///
    /// Abilities:
    /// - Heals friendly units over time
    /// - Light combat capability for self-defense
    ///
    /// Fix #219: the two Create overloads share one generic CreateInternal via IEntityCreator.
    /// </summary>
    public static class Litharch
    {
        // ═══════════════════════════════════════════════════════════════════════
        // CONSTANTS
        // ═══════════════════════════════════════════════════════════════════════

        public const int PresentationID = 207;

        // Damage starts at 0 per Complete.md §3.2 "Warrior priests": the
        // Litharch has no melee attack until the Temple tech unlocks it.
        // Combined with the Damage<=0 short-circuit in TargetingSystem,
        // this keeps Litharchs from autonomously pursuing and engaging
        // enemies in their LOS — they stay in the back ranks healing.

        // ═══════════════════════════════════════════════════════════════════════
        // FACTORY
        // ═══════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Create a Litharch entity using EntityCommandBuffer for deferred creation.
        /// </summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => CreateAs(ecb, "Litharch", PresentationID, position, faction);

        /// <summary>
        /// Create a Litharch entity using EntityManager (immediate).
        /// Calls EntityManager directly so the returned Entity is a real
        /// (non-deferred) handle. The earlier "build via ECB then Playback"
        /// version returned the deferred handle (Index=-1), which crashed any
        /// caller that subsequently asked EntityManager about it
        /// (TrainingSystem.SpawnUnit's rally-point lookup tripped this for
        /// AI-trained Litharchs).
        /// </summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => CreateAs(em, "Litharch", PresentationID, position, faction);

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
                UnitClass.Support, DamageType.Magic, ArmorType.Ranged);

            // MovementSystem's query requires DesiredDestination. AIMilitaryManager
            // issues movement via SetComponent<DesiredDestination>; without
            // this baked in, AI-trained Litharchs sat at the spawn point as
            // paperweights. (task-062 G-3)
            creator.AddComponent(entity, new DesiredDestination { Position = float3.zero, Has = 0 });

            creator.AddComponent<LitharchTag>(entity);

            // Healer capability
            creator.AddComponent(entity, new CanHeal
            {
                HealRate = def.healsPerSecond,
                HealRange = def.healRange
            });

            // Healer-specific state
            creator.AddComponent(entity, new LitharchState
            {
                HealTarget = Entity.Null,
                HealTimer = 0f,
                IsHealing = 0,
                SearchTimer = 0f
            });

            // Cleanse (Territory_Claims.md §6.9.7), from the SO's abilities.
            creator.AddComponent(entity, TheWaningBorder.Abilities.AbilityAssignment.Build(def.abilities));
            creator.AddComponent(entity, default(TheWaningBorder.Abilities.AbilityCooldowns));

            return entity;
        }
    }
}