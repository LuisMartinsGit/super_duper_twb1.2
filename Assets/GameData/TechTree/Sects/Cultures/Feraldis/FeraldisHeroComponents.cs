// State of the four Feraldis sect heroes (docs/Design/Sects.md § 6, The heroes of
// the four). Global namespace per project convention. The numbers are on the
// ability cards' SOs and on FeraldisSects.asset.

using Unity.Collections;
using Unity.Entities;

/// <summary>A Wrecker stands near this building: part of its armour is gone.</summary>
public struct LooseStones : IComponentData, IEnableableComponent
{
    public float TimeRemaining;
    /// <summary>Share of its armour that is left.</summary>
    public float ArmourLeft;
}

/// <summary>Stay Down: this building does not shoot and trains and researches nothing.</summary>
public struct StoodDown : IComponentData, IEnableableComponent
{
    public float TimeRemaining;
}

/// <summary>Let It Fall: a building that crumbles away.</summary>
public struct Crumbling : IComponentData
{
    public float TimeRemaining;
    /// <summary>Health a second for a keystone, which only loses part of it;
    /// 0 = all it has goes, whatever is repaired meanwhile.</summary>
    public float PerSecond;
    public float Accumulator;
    public Faction Source;
}

/// <summary>Take It On, on a giant or hero: a part of what it suffers goes to a Penitent.</summary>
public struct TakenOn : IComponentData, IEnableableComponent
{
    public Entity Bearer;
    public float TimeRemaining;
    public float Share;
    /// <summary>Its health, and what of it was burned for Glow, at the last look.</summary>
    public int LastHealth;
    public float LastBurned;
    public float Accumulator;
}

/// <summary>What a Penitent suffered lately, by the second (Give Back).</summary>
public struct PenitentPain : IComponentData
{
    public FixedList64Bytes<int> Seconds;
    public int LastHealth;
    public byte Ready;

    public int Total
    {
        get
        {
            int sum = 0;
            for (int i = 0; i < Seconds.Length; i++) sum += Seconds[i];
            return sum;
        }
    }
}

/// <summary>On a Penitent: what one enemy did to his player lately, newest part
/// first (The Full Account).</summary>
[InternalBufferCapacity(0)]
public struct AccountRow : IBufferElementData
{
    public Entity Debtor;
    public FixedList32Bytes<int> Parts;

    public int Total
    {
        get
        {
            int sum = 0;
            for (int i = 0; i < Parts.Length; i++) sum += Parts[i];
            return sum;
        }
    }
}

/// <summary>The Last Levy, cast: LevySystem arms the Slaves at the start of the
/// next step, when no command buffer still names them.</summary>
public struct LevyOrder : IComponentData
{
    public Entity Hero;
    public int Most;
    public float Seconds;
}
