// CoreComponents.cs
// Fundamental components shared across all entity types
// Place in: Assets/GameSystems/Core/Components/Core/

using Unity.Entities;
using Unity.Mathematics;

// ==================== Enums ====================

/// <summary>
/// Whose floating health bars are drawn unprompted (docs: the Settings screen).
/// A selected unit always shows one; hovering shows one in every mode but None.
/// </summary>
public enum HealthBarMode : byte
{
    /// <summary>Every unit the player can see.</summary>
    Always = 0,
    /// <summary>Only the player's own units.</summary>
    Own = 1,
    /// <summary>The player's own units and their allies'.</summary>
    Friendly = 2,
    /// <summary>Anything visible that is HURT, friend or enemy — so a full-HP
    /// army is clean and the eye is drawn to what is taking damage.</summary>
    Smart = 3,
    /// <summary>Nothing but the current selection.</summary>
    None = 4,
}

/// <summary>What a drag-rectangle keeps when it covers both kinds of unit.
/// Ctrl or Alt overrides it and takes everything.</summary>
public enum DragSelectionPriority : byte
{
    /// <summary>Keep the workers, drop the soldiers.</summary>
    Economy = 0,
    /// <summary>Keep the soldiers, drop the workers. The genre default: you
    /// drag over your base to grab the army, not the workers.</summary>
    Military = 1,
    /// <summary>Keep everything the rectangle covered.</summary>
    Off = 2,
}

public enum Faction : byte
{
    Blue = 0,
    Red = 1,
    Green = 2,
    Yellow = 3,
    Purple = 4,
    Orange = 5,
    Teal = 6,
    White = 7,
    /// <summary>
    /// The Border — environmental hostile faction, hostile to all
    /// player factions. NOT a player slot; falls outside the 0..7 player
    /// color range so it's never picked up by lobby/AI slot iteration
    /// (LobbyConfig.Slots and player-color tables are length 8).
    /// </summary>
    Border = 8,
}

public static class Cultures
{
    public const byte None = 0;
    public const byte Runai = 1;
    public const byte Alanthor = 2;
    public const byte Feraldis = 3;
}

// ==================== Core Identity Components ====================

/// <summary>
/// Identifies which faction an entity belongs to.
/// </summary>
public struct FactionTag : IComponentData
{
    public Faction Value;
}

/// <summary>
/// Tracks the cultural progress of a faction (for Era 2+ content).
/// </summary>
/// <summary>A faction's culture for the rest of the match, on its bank
/// (CultureConfig.RecordCulture). It never goes back.</summary>
public struct FactionCultureRecord : IComponentData
{
    public byte Culture;
}

public struct FactionProgress : IComponentData
{
    public byte Culture;
}

/// <summary>
/// Links an ECS entity to its visual representation in the presentation layer.
/// </summary>
public struct PresentationId : IComponentData
{
    public int Id;
}

/// <summary>
/// "This entity already has a GameObject view." Added by
/// PresentationSpawnSystem the moment it spawns one.
///
/// It exists to make the spawn pass REACTIVE instead of a poll. The pass used
/// to sweep every PresentationId entity every frame to discover that nothing
/// was missing — true for almost the whole match. Its query now excludes this
/// tag, so in the steady state the query is EMPTY and the pass costs an
/// IsEmpty check.
///
/// It mirrors PresentationSpawnSystem's _spawnedEntities set exactly; that set
/// is still the authority, this is the ECS-side filter. A view unregistered
/// mid-life (the culture respawn) re-registers in the same frame, so the tag
/// tracks it without a gap.
/// </summary>
public struct PresentationViewSpawned : IComponentData, IEnableableComponent { }

/// <summary>
/// The entity's human-readable name, as shown in the selection header.
///
/// Stamped once at creation by <c>UnitFactory.Create</c> / <c>BuildingFactory.Create</c>
/// from the id the caller asked for, so it is always exact. Name resolution used
/// to be inferred after the fact from PresentationId (which several entities
/// legitimately SHARE, because it selects the visual — Outrider/Cataphract,
/// Caravan/Tinker) or from a tag-component ladder (which some buildings, e.g.
/// the chapels, never appear in) — both of which silently
/// produced the wrong name or the bare "Unit" / "Building" fallback.
///
/// FixedString64Bytes: unmanaged, blittable, Burst-safe in queries. The longest
/// current name ("Glassmark Arcanist") is well inside the 61-byte payload.
/// </summary>
public struct DisplayName : IComponentData
{
    public Unity.Collections.FixedString64Bytes Value;
}

// ==================== Common Stats ====================

/// <summary>
/// Health points for units and buildings.
/// </summary>
public struct Health : IComponentData
{
    public int Value;
    public int Max;
}

/// <summary>
/// Movement speed for mobile entities.
/// </summary>
public struct MoveSpeed : IComponentData
{
    public float Value;
}

/// <summary>
/// Physical radius for collision detection and unit spacing.
/// </summary>
public struct Radius : IComponentData
{
    public float Value;
}

/// <summary>
/// A unit too large to walk through: the Ledger on its five legs. Its size is its
/// <see cref="Radius"/>. Others walk round it (SteeringSystem), and it strikes from
/// the edge of its body, so that it reaches whoever can reach it
/// (MeleeCombatSystem.Reach). A unit without this tag is walked through and strikes
/// from its centre, however wide it is.
/// </summary>
public struct SolidBodyTag : IComponentData { }

/// <summary>Nothing to bleed: it leaves no blood on the ground, wounded or destroyed.</summary>
public struct BloodlessTag : IComponentData { }

/// <summary>
/// Vision range for fog of war and target acquisition.
/// </summary>
public struct LineOfSight : IComponentData
{
    public float Radius;
}

// ==================== Movement & Navigation ====================

/// <summary>
/// Target position for pathfinding/movement.
/// </summary>
public struct DesiredDestination : IComponentData
{
    public float3 Position;
    public byte Has; // 0 = no destination, 1 = has destination
}

/// <summary>
/// Marker tag indicating the unit has an active user-issued move order.
/// Prevents auto-targeting systems from overriding player commands.
/// </summary>
public struct UserMoveOrder : IComponentData, IEnableableComponent { }

/// <summary>
/// The unit has been given an explicit order at least once (2026-10-22,
/// Navigation_And_Formations.md §2.13): a move, formation move, attack,
/// attack-move, patrol, stop or hold — from a player or the AI, through the
/// order helpers. Set by every helper's Execute and NEVER cleared: units stay
/// where they were placed. Only a freshly trained unit, walking to its rally
/// point (which is a plain destination, not an order), lacks it, and the idle
/// form-up may tidy only those — once, since its own formation move sets this.
/// </summary>
public struct PlacedByOrder : IComponentData, IEnableableComponent { }
/// <summary>
/// Marker tag for units executing an attack-move command.
/// Units with this tag auto-acquire targets while moving.
/// </summary>
public struct AttackMoveTag : IComponentData, IEnableableComponent { }

/// <summary>
/// Temporary speed override for formation movement.
/// When present, MovementSystem uses this speed instead of MoveSpeed.
/// Removed when destination is reached.
/// </summary>
public struct FormationSpeedOverride : IComponentData, IEnableableComponent
{
    public float Value;
}

/// <summary>
/// Position where a unit should return after combat or when idle.
/// </summary>
public struct GuardPoint : IComponentData, IEnableableComponent
{
    public float3 Position;
    public byte Has; // 0/1
}

/// <summary>
/// Per-unit smoothed movement direction for flow-field smoothing.
/// Prevents cell-boundary oscillation by lerping toward the raw flow field direction.
/// </summary>
public struct SmoothedDirection : IComponentData, IEnableableComponent
{
    public float3 Value;
}

/// <summary>
/// Tracks consecutive frames where movement was blocked by passability or slope.
/// Used by MovementSystem to detect stuck units and try alternate directions.
/// </summary>
public struct StuckState : IComponentData, IEnableableComponent
{
    /// <summary>Consecutive frames where movement was blocked.</summary>
    public byte Counter;
    /// <summary>Which perpendicular attempt was last tried (0=none, 1=left, 2=right).</summary>
    public byte LastAttempt;
}

/// <summary>
/// Rally point for newly trained units. Position is where the unit walks
/// to after spawning; TargetEntity is an optional follow-up action target
/// (currently used to point newly-trained workers at a specific resource
/// node so they auto-gather without a click). Entity.Null for plain
/// "walk here" rallies.
/// </summary>
public struct RallyPoint : IComponentData
{
    public float3 Position;
    public byte Has;
    public Entity TargetEntity;
}

/// <summary>
/// The LATCHED point a chaser is walking to, and what it was computed against.
///
/// A chase destination is the closest point on the target's surface pulled back
/// toward the chaser — so deriving it from the chaser's CURRENT position every
/// frame makes the goal slide sideways as the chaser does. Lateral movement can
/// then never close the gap: a unit that needs to walk AROUND an obstacle just
/// presses into it and spins, because every sidestep drags the destination
/// along. Combat MUST re-issue the destination every frame (TargetingSystem
/// clears DesiredDestination.Has on attackers), so the fix is not to stop
/// writing — it is to write the same STABLE point until the target actually
/// moves.
/// </summary>
public struct ChaseAnchor : IComponentData, IEnableableComponent
{
    /// <summary>Target this anchor was computed for.</summary>
    public Entity Target;
    /// <summary>Where that target was at the time. Recompute once it moves
    /// further than <see cref="RecomputeDistance"/>.</summary>
    public float3 TargetPos;
    /// <summary>The latched destination.</summary>
    public float3 Point;

    /// <summary>How far the target may drift before the anchor is re-derived.
    /// Comfortably under melee reach, so a shuffling target does not thrash the
    /// goal, but a target that walks away is followed promptly.</summary>
    public const float RecomputeDistance = 1.0f;
}

// ==================== Hold Position ====================

/// <summary>
/// Marker tag for units in hold position mode.
/// Units with this tag attack enemies within range but do NOT chase or move to pursue.
/// Cleared when any new command is issued (move, attack, gather, etc.).
/// </summary>
public struct HoldPositionTag : IComponentData, IEnableableComponent { }

// ==================== Patrol System ====================

/// <summary>
/// Marker tag for units executing a patrol command.
/// Units with this tag auto-acquire targets while patrolling (like AttackMoveTag).
/// </summary>
public struct PatrolTag : IComponentData { }

/// <summary>
/// A single waypoint in a patrol route.
/// </summary>
public struct PatrolWaypoint : IBufferElementData
{
    public float3 Position;
    public float WaitSeconds; // Optional pause at this waypoint
}

/// <summary>
/// Per-unit patrol state tracking.
/// </summary>
public struct PatrolAgent : IComponentData
{
    public int Index;      // Current waypoint index
    public byte Loop;      // 1 = loop, 0 = stop at end
    public float WaitTimer; // Countdown while waiting at a waypoint
}