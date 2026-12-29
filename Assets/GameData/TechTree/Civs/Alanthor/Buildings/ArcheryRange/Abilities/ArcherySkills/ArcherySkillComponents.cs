// ArcherySkillComponents.cs
// The Archery Range's unit skills (decision 123, 2026-11-29: "Archer should
// have 2, Crossbowman 2 and Longbowman 2, all different"):
//   Archer       Double Shot, Arrow Shower
//   Crossbowman  Pavise, Charged Shot
//   Longbowman   Deploy Stakes, Choreographed Volleys
// One component per skill, stamped on the unit by its research (ArcherySkills.
// Grant). Every number is the granting tech's effectsList, copied here at the
// grant the way the Charge passive carries its tech's numbers; the runtime
// fields are below them. Deploy Stakes' state stays StakesState
// (AlanthorCombatPassives.cs), its stake is StakeTrap (DeployStakes/).

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Abilities
{
    /// <summary>Archer, Double Shot: every Every-th shot looses a second arrow
    /// at another enemy in range. With one enemy in range the count waits.</summary>
    public struct DoubleShotState : IComponentData
    {
        public byte Every;   // DoubleShotEveryShots
        public byte Count;   // shots since the last double
    }

    /// <summary>Archer, Arrow Shower: the archer drops Arrows arrows over
    /// Seconds on the patch round its target; each lands on an enemy unit in
    /// the patch past its armour. Then CooldownSeconds. The patch is marked
    /// TelegraphSeconds before the first of them falls (decision 137), so
    /// whoever sees it may leave.</summary>
    public struct ArrowShowerState : IComponentData
    {
        public byte Arrows;            // ArrowShowerArrows
        public float Seconds;          // ArrowShowerSeconds
        public float Radius;           // ArrowShowerRadius, metres
        public float CooldownSeconds;  // ArrowShowerCooldownSeconds
        public float TelegraphSeconds; // ArrowShowerTelegraphSeconds

        public float CooldownRemaining;
        public byte ArrowsLeft;        // > 0 = a shower is falling, or announced
        public float NextIn;
        public float3 Center;
    }

    /// <summary>Crossbowman, Pavise: after StillSeconds standing still he is
    /// behind his pavise and has Armor more armour against ranged attacks;
    /// moving takes it away.</summary>
    public struct PaviseState : IComponentData
    {
        public int Armor;              // PaviseRangedArmor
        public float StillSeconds;     // PaviseStillSeconds

        public byte Ready;
        public float StillTimer;
        public float LastX, LastZ;
    }

    /// <summary>Crossbowman, Charged Shot: when the cooldown is over his next
    /// shot takes twice as long to loose, hits DamagePct harder and passes
    /// through up to Pierce enemies in a line.</summary>
    public struct ChargedShotState : IComponentData
    {
        public float DamagePct;        // ChargedShotDamagePct
        public byte Pierce;            // ChargedShotPierce (enemies hit, the target included)
        public float CooldownSeconds;  // ChargedShotCooldownSeconds
        public float Corridor;         // ChargedShotCorridor, metres either side of the line
        public float Depth;            // ChargedShotDepth, metres past the target

        public float CooldownRemaining;
        /// <summary>0 = normal shots; 1 = winding the charged shot up (the
        /// extra shot-time is being waited out), the next shot is the charged one.</summary>
        public byte Phase;
    }

    /// <summary>On a projectile: the target's armour does not count against it
    /// (Arrow Shower's arrows).</summary>
    public struct IgnoresArmorShot : IComponentData { }

    /// <summary>On a projectile: the skill it was shot with. Nothing in the
    /// simulation reads it; it tells the screen which arrows shine
    /// (docs/Design/Art_Direction.md § 6.11, decision 137).</summary>
    public struct SkillShot : IComponentData
    {
        public const byte Double = 1, Shower = 2, Charged = 3, Volley = 4, Ranging = 5, Rapid = 6;
        public byte Kind;
    }
}
