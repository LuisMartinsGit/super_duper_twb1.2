// State of the Feraldis sects' unit traits (docs/Design/Sects.md § 6). Global
// namespace per project convention. The numbers are on FeraldisSects.asset.

using Unity.Entities;

/// <summary>Warbreaker: more damage for each ally close to it.</summary>
public struct WarbreakerTrait : IComponentData { }

/// <summary>Ashblade: whoever it strikes burns.</summary>
public struct AshbladeTrait : IComponentData { }

/// <summary>Nullblade: a building's armour does not stop it.</summary>
public struct NullbladeTrait : IComponentData { }

/// <summary>Chaincaster: roots an enemy now and then, and passes part of its
/// damage on to those beside its target.</summary>
public struct ChaincasterTrait : IComponentData
{
    public float Range;
    public float Cooldown;
}

/// <summary>A unit an Ashblade set alight. The victim burns, not the ground, so
/// it lights no blood.</summary>
public struct AshBurn : IComponentData
{
    public float DamagePerSecond;
    public float Remaining;
    public Faction Source;
    public float Accumulator;
}

/// <summary>On a fire that caught on blood: what of that blood (0..1) a giant
/// whose owner has an Ash Pyre can still drink out of it.</summary>
public struct BurningBlood : IComponentData
{
    public float Left;
}

// ── wards ─────────────────────────────────────────────────────────────

/// <summary>A War Drum beats close to this unit: it attacks faster. Its own clock
/// and not SectHaste's, so that a drum never makes a Blood Rain last longer.</summary>
public struct DrumBeat : IComponentData, IEnableableComponent
{
    public float Multiplier;
    public float TimeRemaining;
}

/// <summary>What took this unit's last health was no blow and no shot, but a
/// power, a fire or a ward: no enemy unit answers for it (Grudge Ward).</summary>
public struct SlainByNoHand : IComponentData, IEnableableComponent { }

// ── powers ────────────────────────────────────────────────────────────

/// <summary>Bloodfury on a giant: it fights without burning Glow.</summary>
public struct GlowSpared : IComponentData, IEnableableComponent
{
    public float TimeRemaining;
}

/// <summary>Ashen Veil: a cloud of smoke. Shots at a unit in it may miss,
/// whoever shoots and whoever stands there.</summary>
public struct SmokeCloud : IComponentData
{
    public float Radius;
    public float MissShare;
    public float TimeRemaining;
}

/// <summary>Walk the Pyre: fire cannot hurt this unit, and mends it while it
/// stands in burning ground.</summary>
public struct PyreWalker : IComponentData, IEnableableComponent
{
    public float TimeRemaining;
    public float MendPerSecond;
    public float Accumulator;
}

/// <summary>Sunder: a building without its armour. SiegeMultiplier is 1 but at level III.</summary>
public struct Sundered : IComponentData, IEnableableComponent
{
    public float TimeRemaining;
    public float SiegeMultiplier;
}

/// <summary>Seizure, landed: SeizureSystem hands the building over at the
/// start of the next step, when no command buffer still names it.</summary>
public struct SeizureOrder : IComponentData
{
    public Entity Building;
    public Faction Caster;
    public float HoldSeconds;
}

/// <summary>A building taken with Seizure.</summary>
public struct SeizedBuilding : IComponentData
{
    /// <summary>Seconds left to make its ground yours; 0 = it is yours for good.</summary>
    public float TimeLeft;
    /// <summary>1 = its owner could not build it: it trains, researches and levels nothing.</summary>
    public byte Foreign;
    /// <summary>What its old owner had put into it, for the bounty if it cannot be held.</summary>
    public int Supplies, Iron, Veilstone;
}

/// <summary>Final Hour: held up by a SectDeathWard until this runs out, then
/// dead if it is nearly so.</summary>
public struct FinalHour : IComponentData, IEnableableComponent
{
    public float TimeRemaining;
    public int BurstDamage;
    /// <summary>1 = its burst leaves blood.</summary>
    public byte Bleeds;
    public Faction Source;
}

/// <summary>One Chain: a part of what the others of its group suffer reaches this unit too.</summary>
public struct Chained : IComponentData, IEnableableComponent
{
    public int Group;
    public float TimeRemaining;
    public float Share;
    /// <summary>Most the chain may do to this unit in all, and what it has done.</summary>
    public int Cap;
    public int Taken;
    /// <summary>Its health when the chain last looked: what is missing since is what it
    /// suffered. Harm that came through a chain is taken off here, so it never runs on.</summary>
    public int LastHealth;
    public float Accumulator;
    public Faction Source;
}
