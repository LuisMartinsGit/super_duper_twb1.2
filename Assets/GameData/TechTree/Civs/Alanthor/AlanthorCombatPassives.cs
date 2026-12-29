// AlanthorCombatPassives.cs
// Components for the Alanthor tech-tree combat passives (Garrison Charge and
// Shield Wall, Archery Range Deploy Stakes, Siege Yard Ranging Shot and Siege
// Screens). Each is granted by its research tech and read at the single damage
// choke point in CombatDamageHelper.ApplyBonusDamageOnHit.
//
// They share one shape: a readiness flag armed by a condition (out of combat,
// or standing still) and spent by the first hit that qualifies. The arming is
// ticked by AlanthorCombatPassiveSystem; the spending happens at the damage
// site via ECB, exactly like the Ignite / VoidStrike one-shot charges.

using Unity.Entities;

namespace TheWaningBorder.Abilities
{
    /// <summary>
    /// Garrison "Charge" tech (and the Royal Stable's cavalry version, and the
    /// Battering Ram's Iron-Shod Ram).
    ///
    /// Three phases, not one. The unit ARMS after RearmSeconds with no
    /// target; arming alone does nothing. It ACTIVATES once its target is
    /// near enough for the burst to carry it there (ReachPct) —
    /// gaining +SpeedPct% move speed for a WindowSeconds window — and it
    /// SPENDS the window on the first blow it lands, which deals +Pct%. A
    /// charge that closes on nothing expires: the speed comes off and the
    /// unit must spend another RearmSeconds out of combat to arm again.
    ///
    /// Every number is the granting tech's (Charge / CavalryCharge
    /// effectsList), stamped here by AlanthorActiveHelper.ChargeFromTech so
    /// the Burst-compiled arming system reads data, not constants
    /// (2026-10-03, unification item 29).
    ///
    /// Ready alone used to be the whole model — armed forever once out of
    /// combat, with no speed and no window — so the tech read as a flat damage
    /// bonus on the opening blow rather than as a charge.
    /// </summary>
    public struct FirstStrike : IComponentData, IEnableableComponent
    {
        public float Pct;              // 30 = +30% on the opening blow
        public float SpeedPct;         // 50 = +50% move speed while charging
        public float WindowSeconds;    // to land the blow once the charge goes in
        public float RearmSeconds;     // out of combat before it arms again
        public float ReachPct;         // 70 = goes in from 70% of the way the burst covers, so the blow lands inside the window
        public byte Skill;             // UnitSkillId: whose switch and button it is
        public byte Ready;             // 1 = armed or mid-charge (see Window)
        public float OutOfCombatTimer; // seconds since this unit last dealt damage
        public float WindowRemaining;  // >0 = charging; the blow must land inside it
        public float SpeedBonus;       // move speed ADDED while charging, for exact removal
    }

    /// <summary>
    /// Garrison "Parry" tech (Swordsman, 2026-11-13). The swordsman turns one
    /// melee blow aside completely, then needs CooldownSeconds before he can
    /// do it again. Ready while CooldownRemaining is 0.
    /// </summary>
    public struct ParryState : IComponentData
    {
        public float CooldownSeconds;
        public float CooldownRemaining;
    }

    /// <summary>Garrison "Counter" tech (Swordsman). ReflectPct% of every melee
    /// blow that lands on him is paid back into whoever struck it.</summary>
    public struct CounterState : IComponentData
    {
        public float ReflectPct;
    }

    /// <summary>
    /// Garrison "Reckless Attack" tech (Swordsman). Every Every-th swing also
    /// hits all hostile units within Radius of him, and leaves him open: for
    /// VulnerableSeconds he takes VulnerablePct% more damage.
    /// </summary>
    public struct RecklessState : IComponentData
    {
        public byte Every;
        public byte Count;
        public float Radius;
        public float VulnerablePct;
        public float VulnerableSeconds;
        public float VulnerableRemaining;
    }

    /// <summary>Garrison "Shield Wall" tech. While stationary, the first incoming
    /// attack is reduced by Pct%; rearms after StillRequired seconds standing.</summary>
    public struct ShieldWallState : IComponentData
    {
        public float Pct;        // 30 = the hit lands at 70%
        public byte Ready;
        public float StillTimer;
        public float LastX, LastZ; // last sampled position, for stillness detection
    }

    /// <summary>
    /// Archery Range "Deploy Stakes" tech, the LONGBOWMAN's (decision 123,
    /// 2026-11-29: "the stakes skill should be exclusive to longbowmen and
    /// place actual stakes in between the ranks"). A longbowman who has stood
    /// still for StillSeconds plants a stake Forward metres in front of him -
    /// a StakeTrap entity (DeployStakes/StakeTrap.cs) that hurts enemy units
    /// crossing it, in proportion to their speed. He pulls it up when he
    /// walks off. Numbers from DeployStakes.asset, copied at the grant.
    ///
    /// Until that date this was a hidden charge: the first charging rider to
    /// hit an archer was blunted and partly reflected, on a cooldown, with
    /// nothing on the ground. That mechanic is gone.
    /// </summary>
    public struct StakesState : IComponentData
    {
        public float StillSeconds;     // StakesStillSeconds
        public float DamagePerSpeed;   // StakesDamagePerSpeed: damage = victim MoveSpeed x this
        public float Radius;           // StakesRadius, metres
        public float Forward;          // StakesForward, metres in front of the bowman

        public float StillTimer;
        public float LastX, LastZ;
        public byte HasLast;
        /// <summary>The planted stake, Entity.Null while none stands.</summary>
        public Entity Stake;
    }

    /// <summary>Siege Yard "Siege Screens" tech, the Battering Ram's. Continuous while the engine is
    /// stationary: incoming RANGED damage is reduced by Pct%. Not a one-shot —
    /// Ready simply tracks whether the engine is currently planted.</summary>
    public struct SiegeScreens : IComponentData
    {
        public float Pct;        // 50
        public byte Ready;
        public float StillTimer;
        public float LastX, LastZ; // last sampled position, for stillness detection
    }

    /// <summary>Siege Yard "Ranging Shot" active. The next shot deals +Pct% damage.
    /// Applied by the ability cast (which requires the engine to have been
    /// stationary), consumed by the shot that lands.</summary>
    public struct NextShotBonus : IComponentData, IEnableableComponent
    {
        public float Pct;              // 100 = double damage
        public float TimeRemaining;
    }

    /// <summary>Choreographed Volleys — faction-wide archer fire-rate buff. While
    /// present the unit's attack cooldown is divided by Mult.</summary>
    public struct VolleyBuff : IComponentData, IEnableableComponent
    {
        public float Mult;             // 2 = double fire rate
        public float TimeRemaining;
    }

    /// <summary>Shared tuning for the passives above.</summary>
    public static class AlanthorPassiveTuning
    {
        public const float ShieldWallStillSeconds = 3f;  // stationary
        public const float SiegeScreensStillSeconds = 1f;
        public const float StillEpsilonSq = 0.01f;       // squared XZ movement tolerance
        /// <summary>The same tolerance as a speed (0.1 m per 0.2 s), for the
        /// systems that sample every tick.</summary>
        public const float StillSpeed = 0.5f;
    }
}
