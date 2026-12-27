// RitualComponents.cs
// State of the Feraldis ritual buildings and the great units drawn from them.
// docs/Design/Age_1_Feraldis.md, amendment 2026-12-20.

using Unity.Entities;
using Unity.Mathematics;

public enum RitualStage : byte
{
    Idle = 0,
    /// <summary>Paid for; slaves are walking in to be sacrificed.</summary>
    Gathering = 1,
    /// <summary>Every slave has died; the great unit is being raised.</summary>
    Ritual = 2,
}

/// <summary>On every ritual building of a Feraldis faction (added by RitualSystem).</summary>
public struct RitualHall : IComponentData
{
    public RitualStage Stage;
    /// <summary>Seconds of ritual left.</summary>
    public float Left;
    /// <summary>Slaves sacrificed for the unit being drawn.</summary>
    public int Given;
    /// <summary>The living great unit; one per building.</summary>
    public Entity Unit;
    /// <summary>The path built onto this building: index + 1, 0 = none. On a
    /// borrowing building it names another building's path (Rituals.Borrow),
    /// 0 = its relic.</summary>
    public byte Path;
    public byte Rank;
    /// <summary>The path and seconds of the rank under construction; 0 = none.</summary>
    public byte RankPath;
    public float RankLeft;
    /// <summary>1 while its great unit lies dead: the building takes sacrifices
    /// to bring it back (Rituals.Needed).</summary>
    public byte Fallen;
    /// <summary>Population held for its great unit while it is being drawn or lies
    /// dead (PopulationSyncSystem adds it to the faction's count).</summary>
    public int Reserved;
    /// <summary>Rune of the Second Life: seconds of the free ritual owed to a
    /// unit that fell wearing it, the runes it wore, and seconds until the
    /// rune may work again.</summary>
    public float RebornIn;
    public float SecondLife;
    public byte RuneUtility;
    public byte RuneAttack;
    public byte RuneWildcard;
}

/// <summary>The clocks of a great unit's runes (GreatRunes).</summary>
public struct RuneState : IComponentData
{
    // Per rune slot (Utility, Attack, Wildcard): seconds its cast is still
    // running, and seconds until it may be cast again.
    public float Active0, Active1, Active2;
    public float Cool0, Cool1, Cool2;
    /// <summary>Seconds it has fought without a rest, and rested without a fight.</summary>
    public float FightTime;
    public float RestTime;
    /// <summary>Seconds alive.</summary>
    public float Age;
    /// <summary>Seconds left of the thirst a kill gives.</summary>
    public float Thirst;
    public Entity Prey;
    /// <summary>Seconds until the next blow may hold its target.</summary>
    public float Beat;
    /// <summary>A blow or blast that lands again when its clock runs out.</summary>
    public Entity EchoTarget;
    public int EchoDamage;
    public float EchoLeft;
    public int WailDamage;
    public float WailRadius;
    public float WailLeft;
    /// <summary>Where it stood and the health it had when it cast the Returning Hour.</summary>
    public float3 ReturnTo;
    public int ReturnHealth;
    /// <summary>Seconds with no Glow coming in at all.</summary>
    public float Starved;

    public float Active(int i) => i == 0 ? Active0 : i == 1 ? Active1 : Active2;
    public float Cool(int i) => i == 0 ? Cool0 : i == 1 ? Cool1 : Cool2;
    public void SetActive(int i, float v) { if (i == 0) Active0 = v; else if (i == 1) Active1 = v; else Active2 = v; }
    public void SetCool(int i, float v) { if (i == 0) Cool0 = v; else if (i == 1) Cool1 = v; else Cool2 = v; }
}

/// <summary>A unit drawn by a ritual. It dies with its building.</summary>
public struct GreatUnit : IComponentData
{
    public Entity Home;
    /// <summary>Glow a second, its share of the faction's income.</summary>
    public float Refill;
    public float3 LastPosition;
    /// <summary>What it counts for on a territory meter; apart from its population.</summary>
    public byte ClaimWeight;
    public byte AtHome;
    // What the Keep's research gives it (RitualSystem writes them).
    /// <summary>Glow it can hold beyond its own store.</summary>
    public float GlowStore;
    /// <summary>Glow it draws from blood, times this.</summary>
    public float BloodShare;
    /// <summary>Metres further it drinks from.</summary>
    public float DrinkReach;
    /// <summary>Health it may spend on fighting without Glow.</summary>
    public float BurnCap;
}

/// <summary>A Bound's own numbers, before its bindings.</summary>
public struct BoundBase : IComponentData
{
    public Defense Defense;
    public DamageType DamageType;
    public int MaxHealth;
    public float Cooldown;
    public float AoeRadius;
    /// <summary>Glow a second while fighting, bindings aside.</summary>
    public float Drain;
    /// <summary>The loadout the numbers were last worked out for.</summary>
    public BoundLoadout Worn;
    public byte Ready;
}

/// <summary>The Blood Pool building.</summary>
public struct BloodPoolTag : IComponentData { }

public struct BloodPoolState : IComponentData
{
    /// <summary>Blood in store, in sacrificed lives.</summary>
    public float Stored;
}

/// <summary>The curse never picks this as a target (docs/Design/Age_1_Feraldis.md,
/// 2026-12-20): Feraldis slaves and their Veilstone Mines.</summary>
public struct CurseSpared : IComponentData { }

/// <summary>Seconds a Hut has been working on its next slave.</summary>
public struct HutSlaveClock : IComponentData
{
    public float Seconds;
}

/// <summary>A Veilstone Mine raised beside cursed veilstone rather than on a
/// clean outcrop. It pays from the outcrop, whoever holds the ground.</summary>
public struct CurseMine : IComponentData
{
    public Entity Outcrop;
    /// <summary>Veilstone earned but not yet a whole unit.</summary>
    public float Owed;
}
