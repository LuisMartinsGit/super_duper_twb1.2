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
