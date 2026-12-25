// BoundComponents.cs
// State of a Bound: a Feraldis warrior moved by Glow and fitted with bindings.
// docs/Design/Feraldis_The_Bound.md (prototype).

using Unity.Entities;

/// <summary>A Bound's Glow, and what it is doing about running out of it.</summary>
public struct BoundGlow : IComponentData
{
    public float Value;
    public float Max;
    /// <summary>Glow a second, as last computed (shown on the panel).</summary>
    public float Refill;
    public float Drain;
    /// <summary>Maximum health burned for Glow; not healable away from a Great Forge.</summary>
    public float Burned;
    /// <summary>Part of a health point burned or restored so far.</summary>
    public float HealthAccumulator;
    /// <summary>Seconds left counting as "fighting".</summary>
    public float Fighting;
    public int LastHealth;
    public float DrinkTimer;
    /// <summary>1 from the moment it runs dry until it has fed enough.</summary>
    public byte Hungry;
    public byte Drinking;
    public byte Burning;
    public byte Stiff;
    /// <summary>The player's switch: may burn health when there is no blood.</summary>
    public byte Unravel;
    /// <summary>Speed and damage factors, written by BoundGlowSystem.
    /// UnitSpeedModifiers reads SpeedMult inside Burst jobs.</summary>
    public float SpeedMult;
    public float DamageMult;
}

/// <summary>What is fitted: index into BoundBindings.asset + 1; 0 = empty.</summary>
public struct BoundLoadout : IComponentData
{
    public byte Arms;
    public byte Armour;
    public byte Relic;
    // The three rune slots of a great unit (docs/Design/Age_1_Feraldis.md § Runes).
    public byte Utility;
    public byte Attack;
    public byte Wildcard;
}

/// <summary>Timers of the fitted bindings.</summary>
public struct BoundTimers : IComponentData
{
    public float Hook;
    public float Fire;
    public float RelicActive;
    public float RelicCooldown;
    /// <summary>1 once Unbinding has gone off.</summary>
    public byte Unbound;
}

/// <summary>Being dragged in by a Chain Hook.</summary>
public struct BoundHooked : IComponentData
{
    public Entity By;
    public float Remaining;
}

/// <summary>Being thrown clear by a Rune of Rebuke.</summary>
public struct BoundKnocked : IComponentData
{
    public Unity.Mathematics.float2 Direction;
    /// <summary>Metres still to go.</summary>
    public float Left;
}

/// <summary>A binding being researched for a faction.</summary>
public struct BoundResearch : IComponentData
{
    public Faction Faction;
    public byte Binding;
    public float Remaining;
}
