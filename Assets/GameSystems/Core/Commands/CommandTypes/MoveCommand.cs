// MoveCommand.cs
// Move command component and execution logic

using Unity.Collections;
using TheWaningBorder.Core;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Navigation;

namespace TheWaningBorder.Core.Commands.Types
{
    /// <summary>
    /// ECS Component representing a move command for a unit.
    /// When attached to an entity, MovementSystem will process it.
    /// </summary>
    public struct MoveCommand : IComponentData, IEnableableComponent
    {
        /// <summary>The world position to move to</summary>
        public float3 Destination;
    }

    /// <summary>
    /// Helper class for executing move commands
    /// </summary>
    public static class MoveCommandHelper
    {

        // How far an off-navmesh move target may be from the navmesh and still
        // be pulled onto it. Beyond this the click is left as-is (the navmesh
        // confinement / fallback gate keep the unit on the surface anyway).
        internal const float MoveTargetSnapRadius = 30f;

        /// <summary>
        /// Execute a move command on a unit.
        /// Clears conflicting commands and sets up movement state.
        /// </summary>
        /// <param name="onWalk">The point lies on the walk of a wall (its height
        /// says so): it is not pulled onto the ground.</param>
        public static void Execute(EntityManager em, Entity unit, float3 destination,
            bool keepFormation = false, bool exactSlot = false, bool onWalk = false)
        {
            if (!em.Exists(unit)) return;
            // An emplaced engine is bolted to its wall deck: no move takes it.
            if (em.HasComponent<EmplacedEngineTag>(unit)) return;
            // Placed by an order: the idle form-up leaves it where it ends up.
            TransientState.SetFlag<PlacedByOrder>(em, unit);
            // (A unit on a wall-walk needs nothing of its own: the flow field
            // brings it to a lift and down, WallLiftSystem.)

            // task-112 M3: snap onto the nearest walkable cell on the cost
            // field via NavGridQuery -- replaces the legacy NavMeshManager
            // snap from M1/M2. NavGridQuery walks a deterministic
            // row-major ring around the click cell so two callers on
            // different machines pick the same snap target.
            // A FORMATION SLOT IS KEPT WHERE THE LAYOUT PUT IT (2026-11-13).
            // The snap moves a point to its cell's CENTRE. At the old 2 m
            // pitch every slot already was one; at a 1 m pitch the ranks that
            // stand half a step off (two men behind three) were pulled onto
            // their neighbours' cells and the stopped formation lost its
            // ranks. The plan has already put each slot on standable ground
            // (FormationMoveCommandHelper.ResolveSlot).
            if (!onWalk && !(exactSlot && NavGridQuery.IsWorldStandable(destination)))
            {
                NavGridQuery.SnapToWalkable(destination, out var snapped, out var snapOk);
                if (snapOk)
                    destination = snapped;
            }

            // Force FlowDesiredDir to stop so the follower doesn't sample a
            // stale cache slab pointing at the old goal until the new path
            // resolves. SteeringSystem reads FlowDesiredDir as its forward
            // bias -- with HasValue=0 it leaves the unit at rest, which is
            // the correct behaviour for "you clicked, but the new path
            // hasn't computed yet".
            if (TransientState.Active<FlowDesiredDir>(em, unit))
            {
                em.SetComponentData(unit, new FlowDesiredDir { HasValue = 0, Value = float3.zero });
            }

            // Clear conflicting commands
            ClearConflictingCommands(em, unit);

            // An individual move order detaches the unit from any formation
            // group it was travelling with. Stale group-speed overrides go
            // with it.
            //
            // keepFormation SKIPS that when the caller is a formation order
            // that is about to re-attach the very same three components. That
            // round trip cost six structural changes per unit PER ORDER — and
            // unlike the adds below (which only fire the first time, then
            // become plain SetComponentData), it fired every single time,
            // which is what made every group move order hitch.
            if (!keepFormation)
            {
                TransientState.Clear<FormationMemberState>(em, unit);
                TransientState.Clear<FormationSpeedOverride>(em, unit);
                // Out of the formation for good, so forget the slot too —
                // otherwise a later formation order would put this unit back
                // into a rank it has long since left.
                TransientState.Clear<FormationSlotMemory>(em, unit);
            }

            // Activate MoveCommand for MovementSystem to process
            TransientState.Set(em, unit, new MoveCommand { Destination = destination });

            // Also set DesiredDestination directly for immediate response
            if (!em.HasComponent<DesiredDestination>(unit))
                em.AddComponent<DesiredDestination>(unit);
            em.SetComponentData(unit, new DesiredDestination { Position = destination, Has = 1 });

            // Reset stuck/smoothing state so a previously-stuck unit immediately
            // accepts the new order instead of cancelling it on the next frame
            // (MovementSystem stuck recovery cancels DesiredDestination at counter > 30).
            if (TransientState.Active<StuckState>(em, unit))
                em.SetComponentData(unit, new StuckState { Counter = 0, LastAttempt = 0 });
            if (TransientState.Active<SmoothedDirection>(em, unit))
                em.SetComponentData(unit, new SmoothedDirection { Value = float3.zero });
            // Pre-warm: NavMeshPathRequestSystem picks up the new
            // DesiredDestination next frame and computes the path lazily.
            // The legacy MovementCache + flow-field/A* pre-warm shims are
            // gone with the navmesh migration (PR3).

            // Activate UserMoveOrder to prevent auto-targeting from overriding
            TransientState.SetFlag<UserMoveOrder>(em, unit);

            // Update guard point to new destination
            if (TransientState.Active<GuardPoint>(em, unit))
                em.SetComponentData(unit, new GuardPoint { Position = destination, Has = 1 });
                else
                    TransientState.Set(em, unit, new GuardPoint { Position = destination, Has = 1 });
        }

        /// <summary>
        /// Check if a move command can be executed
        /// </summary>
        public static bool CanExecute(EntityManager em, Entity unit)
        {
            if (!em.Exists(unit)) return false;
            
            // Buildings can't move, and neither can an emplaced engine
            if (em.HasComponent<BuildingTag>(unit)) return false;
            if (em.HasComponent<EmplacedEngineTag>(unit)) return false;
            
            return true;
        }

        /// <summary>Cancel whatever this unit was doing before the new order.
        /// Steps are shared via CommandCleanup — see that file for why the four
        /// order helpers clear different sets.</summary>
        private static void ClearConflictingCommands(EntityManager em, Entity unit)
        {
            CommandCleanup.ClearCombat(em, unit);
            CommandCleanup.ClearWorkOrders(em, unit);
            // A plain move replaces an attack-move or a patrol outright. Both
            // leave the unit an "active scanner", which bypasses the
            // UserMoveOrder shield, so without this the unit peeled off the
            // move to chase anything in sight. Runs before Execute sets
            // MoveCommand and UserMoveOrder, so clearing those here is safe.
            CommandCleanup.ClearMovement(em, unit);
            CommandCleanup.ClearPatrol(em, unit);
        }
    }
}