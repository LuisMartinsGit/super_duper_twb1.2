// RunaiComponents.cs
// The simulation vocabulary of the Runai (docs/Design/Age_1_Runai.md): the
// caravan fleet and its soldiers, the Runai buildings' identity tags and the
// per-unit state the Runai combat specials keep. Global namespace, like every
// ECS component.

using Unity.Entities;
using Unity.Mathematics;

// ── Buildings ───────────────────────────────────────────────────────────

/// <summary>Thessara's Crossing — the Runai landmark and the home of their caravans (§2, §3.2).</summary>
public struct ThessarasCrossingTag : IComponentData { }

/// <summary>The Grazing Grounds — the Runai mounted trainer (§4.4).</summary>
public struct GrazingGroundsTag : IComponentData { }

/// <summary>A Runai Sanctuary, built atop a veilstone outcrop (§5).</summary>
public struct RunaiSanctuaryTag : IComponentData { }

/// <summary>The outcrop under a Sanctuary, resolved once when it is built.</summary>
public struct SanctuaryState : IComponentData
{
    public Entity Outcrop;
    /// <summary>Fractional religion points not yet paid.</summary>
    public float RpCarry;
}

// ── Units ───────────────────────────────────────────────────────────────

/// <summary>Every unit a Runai faction fields from its own rosters.</summary>
public struct RunaiUnitTag : IComponentData { }

/// <summary>What a caravan carries: one good at a time (§3.2).</summary>
public enum CaravanGood : byte { None = 0, Supplies = 1, Iron = 2, Veilstone = 3 }

/// <summary>It stands at one end of its road and is loaded, or drives to the other.</summary>
public enum CaravanLeg : byte { Loading = 0, Driving = 1 }

/// <summary>
/// One place in a faction's fleet (§3.2): a buffer on its bank entity, as long
/// as the fleet is large. The place outlives the wagon: what the caravan is to
/// carry and where it is to drive stand here, so its successor does the same.
/// </summary>
[InternalBufferCapacity(0)]
public struct RunaiFleetSlot : IBufferElementData
{
    /// <summary>The wagon on the road; Null until the next one is ready.</summary>
    public Entity Caravan;
    /// <summary>The far end of its road: a Trading Post, Mine or Sanctuary.</summary>
    public Entity Post;
    /// <summary>Seconds until a lost wagon has a successor.</summary>
    public float Timer;
    /// <summary>What it takes at the next loading.</summary>
    public CaravanGood Good;
    /// <summary>1 = the player named the post; 0 = it looks for its own road.</summary>
    public byte PostChosen;
}

/// <summary>A caravan's round (§3.2). The entity also carries CaravanTag.</summary>
public struct RunaiCaravan : IComponentData
{
    /// <summary>Its place in the fleet (RunaiFleetSlot).</summary>
    public int Slot;
    public CaravanLeg Leg;
    /// <summary>1 = from home to its post (or loading for it), 0 = the way back.</summary>
    public byte Outbound;
    /// <summary>The far end of the trip under way (the slot's post counts from the next one).</summary>
    public Entity Post;
    /// <summary>What is on board, how much of it (what the arrival pays), and
    /// what its loading was worth (Bigger Loads, the Caravan Master).</summary>
    public CaravanGood Good;
    public int Load;
    public float LoadMult;
    /// <summary>The road of the trip under way, metres.</summary>
    public float Road;
    /// <summary>Seconds it has stood loading.</summary>
    public float Waited;
    /// <summary>Seconds it has waited for its soldiers in this fight.</summary>
    public float FightWait;
    /// <summary>1 while it stands in mid-road (a fight, Hunker Down).</summary>
    public byte Halted;
    /// <summary>The way it faces (XZ): its soldiers' places turn with it.</summary>
    public float2 Heading;
    /// <summary>Its health at the last look, and who hit it last: its archers shoot back at that one.</summary>
    public int LastHp;
    public Entity Foe;
    public float ShotTimer;
    /// <summary>The caravan's speed before Waystations, the Caravan Master and Swift Wheels.</summary>
    public float BaseSpeed;
    /// <summary>Seconds of Caravan of Swords left (armed and toughened).</summary>
    public float Armed;
    /// <summary>Hunker Down: seconds left stopped and armoured; 0 = not hunkered.</summary>
    public float Hunker;
    /// <summary>1 once Hunker Down has fired this time below the threshold; re-armed above it.</summary>
    public byte HunkerSpent;
    /// <summary>The building it is driving to, the road path there (RoadGraphSystem), and where on it.</summary>
    public Entity To;
    public int PathId;
    public int PathIndex;
    /// <summary>Progress watchdog for the current trip: the nearest it has been
    /// to its goal, seconds without getting nearer, and 1 once it has left
    /// the road for the rest of the trip.</summary>
    public float BestDist;
    public float Stall;
    public byte OffRoad;
}

public enum EscortKind : byte { Guard = 0, Archer = 1, Rider = 2 }

/// <summary>A soldier of a caravan (docs/Design/Age_1_Runai.md §3.4). While The
/// Call holds it (§8.1) it is the player's; when the Call ends it walks back.</summary>
public struct RunaiEscort : IComponentData
{
    /// <summary>Its caravan's place in the fleet (RunaiFleetSlot).</summary>
    public int Slot;
    public EscortKind Kind;
    /// <summary>Seconds of The Call left; 0 = not called.</summary>
    public float Called;
    /// <summary>1 while it walks back to its caravan: it takes on nobody new.</summary>
    public byte Returning;
    /// <summary>1 while its foe is one who attacked them: it may be followed further.</summary>
    public byte Pursuing;
    /// <summary>Its health at the last look.</summary>
    public int LastHp;
}

/// <summary>RunaiTradeSystem drives this unit: a caravan, or one of its soldiers
/// while it is not called. It picks its foes and its ways; the targeting system
/// neither gives it a target nor walks it to its guard point.</summary>
public struct TradeDriven : IComponentData { }

/// <summary>A flying unit (§6.4): ignores pathfinding, targetable only by
/// ranged units, ballistas and buildings that shoot.</summary>
public struct FlyingTag : IComponentData { }

/// <summary>The Runai ranged trainer (§4).</summary>
public struct ArrowyardTag : IComponentData { }

/// <summary>A trader-warrior (§3.4): escorts one caravan of its depot.</summary>
public struct RunaiTraderWarrior : IComponentData
{
    public Entity Depot;
    public Entity Caravan;
}

/// <summary>Runai_CaravanMaster — one per faction (§6.1).</summary>
public struct CaravanMasterTag : IComponentData { }

/// <summary>Runai_WarWagon (§6.4). Also carries WarRigTag so the War Rig's
/// boarding machinery carries its squad.</summary>
public struct WarWagonTag : IComponentData { }

/// <summary>Runai_HorseArcher — gains FiresOnMove with Parthian Shot.</summary>
public struct HorseArcherTag : IComponentData { }

/// <summary>A decoy rider conjured by the Wayfinder's Mirage.</summary>
public struct MirageRiderTag : IComponentData { }

/// <summary>Per-unit memory the Runai specials read: how long the unit has
/// stood still (Wagon Laager) and how long since it last lost health (Remounts).</summary>
public struct RunaiUnitClock : IComponentData
{
    public float3 LastPos;
    public int LastHp;
    public float Still;
    public float Calm;
}
