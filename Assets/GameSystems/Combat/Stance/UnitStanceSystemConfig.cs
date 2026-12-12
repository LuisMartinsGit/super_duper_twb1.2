using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Combat
{
    /// <summary>
    /// Stance tunables for <see cref="UnitStanceSystem"/> — docs/Design/Stances.md
    /// §8. The asset is UnitStanceSystem.asset, beside UnitStanceSystem.cs.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Combat/UnitStanceSystem",
                     fileName = "UnitStanceSystem")]
    public sealed class UnitStanceSystemConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>How far (m) an AGGRESSIVE unit chases an auto-acquired
        /// target from its guard point before dropping it and walking home.
        /// Also the leash for every attack-move / patrol engagement, measured
        /// from where the unit acquired.</summary>
        public float aggressiveLeash;
        /// <summary>A FORMATION BREAKS BY CLASS (2026-11-03, Game_AI.md § 6x):
        /// a melee member of an attack-moving formation acquires only within
        /// this many metres (ranged and siege members: their weapon reach).</summary>
        public float formationMeleeEngage;

        /// <summary>A DEFENSIVE (or support) unit returns fire on an enemy
        /// that hit it within this long (s) — as long as that enemy is inside
        /// its own attack reach. It never moves to do so.</summary>
        public float retaliationWindow;

        /// <summary>Metres from the ordered point inside which a moving unit
        /// counts as arrived for acquisition: it engages by its stance and
        /// the move ends there (2026-12-12). 0 switches it off.</summary>
        public float arriveEngageMetres;

        /// <summary>After a leash breaks, no auto-acquisition for this long
        /// (s), so a fleeing target cannot tow the unit straight back out.</summary>
        public float leashReacquireCooldown;

        /// <summary>A unit hit within this long (s) counts as under fire: a
        /// marching attack-move formation member fights back.</summary>
        public float underFireWindow;

        /// <summary>ASSIST (Stances.md §1c): an idle Aggressive / Defensive
        /// unit within this distance (m, centre to centre) of a friend of its
        /// own faction that is being attacked goes for that friend's
        /// attacker.</summary>
        public float assistRadius;

        /// <summary>ASSIST: a unit counts as "being attacked" for this long (s)
        /// after it last lost health. Must exceed the acquisition stagger
        /// (TargetingSystem.AcquireStagger ticks) or a neighbour scanning on
        /// a later phase could miss the hit.</summary>
        public float assistWindow;
    }
}
