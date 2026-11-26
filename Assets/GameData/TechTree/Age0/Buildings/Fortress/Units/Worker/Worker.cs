using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Worker unit — can both construct buildings and mine resource
    /// deposits. Per docs/Design/Complete.md §2.2 ("Worker"), every
    /// Worker carries <see cref="CanBuild"/>,
    /// <see cref="WorkerTag"/>, and <see cref="WorkerState"/> so the same
    /// entity swaps between gather orders and build orders without
    /// re-training.
    /// </summary>
    public static class Worker
    {
        private const int PresentationID = 200;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => CreateAs(em, "Worker", PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => CreateAs(ecb, "Worker", PresentationID, position, faction);

        /// <summary>A worker body built from the SO <paramref name="unitId"/> - the
        /// Worker itself, or a worker variant with its own SO (the Tinker).</summary>
        public static Entity CreateAs(EntityManager em, string unitId, int presentationId, float3 position, Faction faction)
        {
            var e = EntityBuild.Done(CreateInternal(new EmCreator(em), unitId, presentationId, position, faction));
            TransientState.DisableWorkerOrders(em, e);
            return e;
        }

        public static Entity CreateAs(EntityCommandBuffer ecb, string unitId, int presentationId, float3 position, Faction faction)
        {
            var e = EntityBuild.Done(CreateInternal(new EcbCreator(ecb), unitId, presentationId, position, faction));
            TransientState.DisableWorkerOrders(ecb, e);
            return e;
        }

        private static Entity CreateInternal<TCreator>(TCreator creator, string unitId, int presentationId,
            float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit(unitId);

            // Not UnitSpine.Body: a Worker does not attack (no Target,
            // AttackCooldown or Defense) — it keeps only the SO's Damage.
            var entity = UnitSpine.Identity(creator, def, presentationId, position, faction, UnitClass.Economy);
            creator.AddComponent(entity, new Damage { Value = (int)def.damage });
            // Work rates are the SO's (decision 2026-11-17: "Make a worker
            // SO"); a zero is a data bug, loud at creation.
            if (def.buildSpeed <= 0f || def.repairSpeed <= 0f)
                UnityEngine.Debug.LogError($"[Worker] {unitId}.asset buildSpeed / repairSpeed must be above zero.");
            creator.AddComponent(entity, new CanBuild
            {
                Value = true,
                BuildRate = def.buildSpeed,
                RepairRate = def.repairSpeed,
            });
            UnitSpine.Population(creator, entity, def);
            // MovementSystem requires DesiredDestination; AI build dispatch
            // calls SetComponent on it. Bake here so newly trained Workers
            // can move without a structural-change side-effect at first
            // dispatch. (task-062 G-3)
            creator.AddComponent(entity, new DesiredDestination { Position = float3.zero, Has = 0 });

            // Add WorkerTag + WorkerState so the
            // same entity can be issued a gather order and MiningSystem
            // picks it up. Without these, gather right-clicks on a deposit
            // would no-op because the targeting/mining systems filter on
            // WorkerTag.
            // (declared in UnitComponents.cs)
            // Marks this worker a NON-COMBATANT: TargetingSystem skips
            // PassiveWorkerTag for auto-acquire and return-to-guard, so
            // workers never wander off to fight. Feraldis strips it —
            // their Workers are light infantry that also build.
            creator.AddComponent<PassiveWorkerTag>(entity);
            creator.AddComponent<WorkerTag>(entity);
            creator.AddComponent(entity, new WorkerState
            {
                AssignedDeposit = Entity.Null,
                GatherTimer = 0f,
                State = WorkerActivity.Idle,
                GatheringResource = 0,
                GatherSpeedMultiplier = 1.0f
            });

            UnitSpine.CombatTypes(creator, entity, def, DamageType.Melee, ArmorType.InfantryLight);

            // The work orders, pre-added (2026-10-15) so a worker keeps ONE
            // archetype for life instead of minting one per order it takes:
            // BuildCommand / BuildOrder / RepairOrder are enableable and are
            // DISABLED by Create right after this build commits (disabled
            // reads as absent everywhere — TransientState.Active, queries,
            // WithNone); the plan queue is an empty buffer, and an empty
            // queue is how every reader already spells "nothing queued".
            creator.AddComponent<TheWaningBorder.Core.Commands.Types.BuildCommand>(entity);
            creator.AddComponent<BuildOrder>(entity);
            creator.AddComponent<RepairOrder>(entity);
            creator.AddBuffer<QueuedBuildSite>(entity);

            return entity;
        }
    }
}
