// FeraldisEconomyComponents.cs
// The Feraldis economy's ECS vocabulary — slaves, crews, errands.
// Canon: docs/Design/Age_1_Feraldis.md §3-5 (2026-10-12).

using Unity.Entities;

/// <summary>
/// A Feraldis slave: the Worker after age-up (converted in place by
/// FeraldisCultureRetrofitSystem) or a Feraldis_Slave trained at the
/// Fortress. Still a builder (keeps WorkerTag / CanBuild); counts against the
/// slave cap and the population; may staff an extractor or the Great
/// Forge, feed the Soulforge, and be sacrificed in the field.
/// </summary>
public struct SlaveTag : IComponentData { }

/// <summary>A cheap soldier of one of the four halls. It may be sacrificed, and it
/// bleeds in full whatever its health (FeraldisEconomy.asset thrallDeathBlood).</summary>
public struct ThrallTag : IComponentData { }

/// <summary>The Overseer — slaves near it work faster (§3.3). One per faction.</summary>
public struct OverseerTag : IComponentData { }

/// <summary>
/// A slave assigned to work at <see cref="Building"/> (a Work Camp, Mine,
/// Veilstone Mine or the Great Forge). It counts as crew while it stands
/// within the crew radius of that building; ordered away, it drops the
/// assignment (FeraldisCrewSystem).
/// </summary>
public struct StaffAssignment : IComponentData
{
    public Entity Building;
}

/// <summary>
/// Computed once a second on every staffable building of a Feraldis faction:
/// how many slaves crew it and the overseer bonus they get. Read by the
/// territory income tick (extractors) and the Great Forge (bays).
/// </summary>
public struct ExtractorCrew : IComponentData
{
    public int Count;
    public int Slots;
    /// <summary>The crew the player put here; dead slaves are replaced up to it.</summary>
    public int Wanted;
    /// <summary>Crew-weighted bonus from Overseers in range and the Chains research, ≥ 1.</summary>
    public float WorkMultiplier;
}

/// <summary>What a walk-to-and-act errand does when the unit arrives.</summary>
public enum FeraldisErrandKind : byte
{
    Staff = 1,       // slave → extractor / Forge: become crew
    MeltDown = 2,    // soldier → Great Forge: melted for a share of its cost
    Sacrifice = 3,   // retired 2026-12-20 (the Temple takes no sacrifices)
    Board = 4,       // infantry → War Rig: ride inside
    Offer = 5,       // slave → ritual building or Blood Pool: dies there
}

/// <summary>
/// A unit walking to <see cref="Building"/> to do <see cref="Kind"/> there.
/// FeraldisErrandSystem performs it on arrival and drops it if the unit is
/// re-ordered elsewhere.
/// </summary>
public struct FeraldisErrand : IComponentData
{
    public Entity Building;
    public FeraldisErrandKind Kind;
    /// <summary>Seconds the unit has been standing still without arriving.</summary>
    public float StuckSeconds;
}

/// <summary>
/// Every Feraldis-only order that travels as one lockstep command
/// (LockstepCommandType.FeraldisOrder). The arg rides above the low byte.
/// </summary>
public enum FeraldisOp : byte
{
    None = 0,
    Staff = 1,           // actor: slave, target: extractor or Great Forge
    MeltDown = 2,        // actor: soldier, target: Great Forge
    Sacrifice = 3,       // retired 2026-12-20, never valid
    FieldSacrifice = 4,  // actor: slave — dies where it stands, leaves blood
    ForgeAddBay = 5,     // actor: Great Forge
    ForgeSetRecipe = 6,  // actor: Great Forge, arg: bay * 8 + recipe
    ForgeUpgradeBay = 7, // actor: Great Forge, arg: bay
    TotemRite = 8,       // actor: War Totem, arg: rite
    RigLoad = 9,         // actor: infantry unit, target: War Rig
    RigUnload = 10,      // actor: War Rig
    Overcharge = 11,     // actor: War Rig (with the Overcharge tech)
    SanctuaryTrade = 12, // actor: Runai Sanctuary — RP for veilstone (Age_1_Runai.md §5.1)
    RitualDraw = 13,     // actor: ritual building — begin drawing its great unit
    RitualCancel = 14,   // actor: ritual building
    RitualPath = 15,     // actor: ritual building, arg: path byte (Rituals)
    Offer = 16,          // actor: slave, target: ritual building or Blood Pool
    CastRelic = 17,      // actor: great unit
    Unravel = 18,        // actor: great unit, arg: 1 = may burn its own health
    RuneFit = 19,        // actor: great unit, arg: GreatRunes.Arg(rune slot, binding) — buys and fits
    RuneCast = 20,       // actor: great unit, arg: rune slot
    CrewWanted = 21,     // actor: staffable building, arg: the crew it should have
    DroveShift = 22,     // actor: any extractor of the resource, arg: 1 = send a crew to it, 0 = take one off
}
