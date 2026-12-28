// VeilstingerComponents.cs
// The Veilstinger's own vocabulary, its shots' included (the Godsplinter shoots
// the same ones). Co-located with its factory and its systems, per the
// entity-folder rule.

using Unity.Entities;
using Unity.Mathematics;

/// <summary>One Veilstinger's shooting (VeilstingerCombatSystem).</summary>
public struct VeilstingerState : IComponentData
{
    /// <summary>Who its last darts went to. The second is Null while there is only one.</summary>
    public Entity Target1;
    public Entity Target2;
    public float AimTimer;
    public float AimTimeRequired;
    public float CooldownTimer;
    public float MinRange;
    public float MaxRange;
    /// <summary>Seconds between shots, from the unit's SO (attackCooldown).</summary>
    public float FireCooldown;
}

/// <summary>
/// The group a Veilstinger is linked to (docs/Design/Curse_And_Shardroot.md
/// § "Links between the curse's creatures"). On every Veilstinger from birth.
/// VeilstingerLinkSystem writes it; what is said about the group stands the same on
/// each of its members, so that whoever looks at one of them knows all of it.
/// </summary>
public struct VeilstingerLink : IComponentData
{
    /// <summary>The first of the group; it is its own. Null = it stands alone.</summary>
    public Entity Lead;
    /// <summary>Whom the point is about to shoot at. Null = nobody any of them can reach.</summary>
    public Entity Aim;
    /// <summary>Where the point hangs that they all shoot at.</summary>
    public float3 Point;
    /// <summary>How much the point has gathered: at 1 it shoots.</summary>
    public float Charge;
    /// <summary>How many the group has, itself included. 0 = it stands alone.</summary>
    public byte Count;

    public bool Linked => Count > 1;
}

/// <summary>A Veilstinger's dart, whoever shoots it: which look it has and which sound.</summary>
public struct VeilstingerProjectileTag : IComponentData { }

/// <summary>
/// The bonus a shot carries itself (TagBonus.OfShot): it is counted from the shot and not
/// from whoever shot it. The combined shot of a group has every member's bonus in it, and
/// the Godsplinter's darts have the Veilstinger's, not its own.
/// </summary>
public struct ShotBonus : IComponentData
{
    public BonusVsTags Of;
    public float Times;
}

/// <summary>A shot that leaps on from whom it hits (ProjectileSystem.Chain.cs).</summary>
public struct ChainShot : IComponentData
{
    /// <summary>How many it hits in all.</summary>
    public int Targets;
    /// <summary>How far (m) it leaps from one to the next.</summary>
    public float Reach;
    /// <summary>What is left of its damage after each leap.</summary>
    public float Keep;
    /// <summary>1 = it leaps to buildings as well.</summary>
    public byte Buildings;
}
