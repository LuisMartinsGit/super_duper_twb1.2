// GodsplinterComponents.cs
// The Godsplinter's own vocabulary. Co-located with its factory and its combat
// system, per the entity-folder rule.

using Unity.Entities;
using Unity.Mathematics;

/// <summary>What a Godsplinter is in the middle of. It stands still for the first two.</summary>
public enum GodsplinterAct : byte
{
    None = 0,
    /// <summary>The ball of light, from afar.</summary>
    Bombard = 1,
    /// <summary>The horn and then its weight, from near.</summary>
    Ram = 2,
    /// <summary>Its one flight, into a building and to its own end.</summary>
    Fly = 3,
}

/// <summary>
/// One Godsplinter's fighting (GodsplinterCombatSystem): the two big attacks on buildings, one
/// at a time, and beside them, on a clock of its own, the volley of its five prisms.
/// </summary>
public struct GodsplinterState : IComponentData
{
    // ── The big attacks ──
    public GodsplinterAct Act;
    /// <summary>Seconds since it began.</summary>
    public float ActTime;
    /// <summary>Which building it is meant for.</summary>
    public Entity ActTarget;
    /// <summary>Where on it the attack lands.</summary>
    public float3 ActAt;
    /// <summary>How many of its blows have landed, or 1 once the ball, or it itself, is on the way.</summary>
    public byte ActDone;
    public float BombardTimer;
    public float RamTimer;
    /// <summary>From the unit's SO: attackRange, siegeRange, attackCooldown, siegeCooldown,
    /// aoeRadius, projectileSpeed.</summary>
    public float BombardRange;
    public float RamRange;
    public float BombardCooldown;
    public float RamCooldown;
    public float BlastRadius;
    public float ShellSpeed;

    // ── The flight (its numbers are BorderSettings') ──
    /// <summary>Which way it goes (x, z), and how far it has come.</summary>
    public float2 FlyWay;
    public float FlyGone;

    // ── The volley ──
    /// <summary>1 while the prisms shoot, one after the other.</summary>
    public byte Volleying;
    /// <summary>Seconds since the volley began.</summary>
    public float VolleyTime;
    /// <summary>How many of its darts have left.</summary>
    public byte VolleyDone;
    public float VolleyTimer;
    /// <summary>Whom each prism shoots at. Named one by one, so that a saved world finds them again.</summary>
    public Entity V0, V1, V2, V3, V4;
    /// <summary>From the SOs: multishotTargets and multishotCooldown are its own; the dart's
    /// damage, kind, speed, reach and bonus are those of the unit named in multishotOf.</summary>
    public byte VolleyTargets;
    public float VolleyCooldown;
    public float VolleyRange;
    public int DartDamage;
    public float DartSpeed;
    public DamageType DartType;
    public BonusVsTags DartBonus;

    /// <summary>One dart a prism.</summary>
    public const int Prisms = 5;

    public Entity this[int i]
    {
        get => i switch { 0 => V0, 1 => V1, 2 => V2, 3 => V3, _ => V4 };
        set
        {
            switch (i)
            {
                case 0: V0 = value; break;
                case 1: V1 = value; break;
                case 2: V2 = value; break;
                case 3: V3 = value; break;
                default: V4 = value; break;
            }
        }
    }
}

/// <summary>The Godsplinter's ball of light: which look it has and which sound. It flies to the
/// place it was aimed at and bursts there, like any lobbed stone.</summary>
public struct GodsplinterProjectileTag : IComponentData { }
