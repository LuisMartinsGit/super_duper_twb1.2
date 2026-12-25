using System;
using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Feraldis
{
    /// <summary>What sort of binding it is. The Relic SLOT is the wildcard and
    /// takes any kind but Path, which a ritual building gives (Rituals.asset).
    /// Utility, Attack and Wildcard are the runes of a great unit: each goes in the
    /// rune slot of its own name (GreatRunes).</summary>
    public enum BindingKind { Arms, Armour, Rune, Relic, Path, Utility, Attack, Wildcard }

    /// <summary>One binding. A field left at 0 does nothing.</summary>
    [Serializable]
    public sealed class BoundBinding
    {
        public string id;
        public string displayName;
        public string description;
        public BindingKind kind;
        /// <summary>Known from the start, without research.</summary>
        public bool known;
        public int researchIron;
        public int researchVeilstone;
        public float researchSeconds;
        public int fitIron;
        public int fitVeilstone;
        /// <summary>Glow a second while fighting.</summary>
        public float drain;

        // Passive
        public int armourMelee;
        public int armourRanged;
        public int armourSiege;
        public float speedMultiplier;
        public float damageMultiplier;
        public float extraGlow;
        public float thirstMultiplier;
        public float bleedDamagePerSecond;
        public float bleedSeconds;
        public bool siegeDamage;
        /// <summary>Share of a melee blow returned to the striker.</summary>
        public float thorns;
        public float hookRange;
        public float hookInterval;
        public float fireRadius;
        public float fireInterval;
        public int fireDamage;
        /// <summary>Share of the blood under the fire lost each pulse.</summary>
        public float fireBurnsBlood;

        // Great units (docs/Design/Age_1_Feraldis.md, amendment 2026-12-20)
        public float attackRateMultiplier;
        public float maxHealthMultiplier;
        /// <summary>Flat damage against buildings, past their armour.</summary>
        public int bonusVsBuilding;
        /// <summary>Metres added to a splash shot.</summary>
        public float splashRadius;
        /// <summary>Shots set blood alight where they land.</summary>
        public float igniteRadius;
        public float igniteDamagePerSecond;
        public float igniteSeconds;
        public int trampleDamage;
        public float auraRadius;
        public float auraAllyDamage;
        public float auraAllySpeed;
        public float auraAllyArmour;
        public float auraEnemySlow;

        // Relic ability
        public float castGlow;
        public float castCooldown;
        public float castSeconds;
        public float castSpeedMultiplier;
        public float castDamageMultiplier;
        public float castRadius;
        public int castDamage;
        /// <summary>Throws every hostile unit in castRadius this far past its edge.</summary>
        public float castPush;
        /// <summary>While active, hostile shots entering castRadius fly back at their shooter.</summary>
        public bool castReflects;

        // On death
        public float deathRadius;
        public int deathDamage;
        public float deathBlood;

        // Runes (docs/Design/Age_1_Feraldis.md § Runes). Every one is a clock.
        /// <summary>The first seconds of a fight drain no Glow.</summary>
        public float freeFightSeconds;
        /// <summary>Above 0, thirstMultiplier counts only this long after its prey dies.</summary>
        public float thirstSecondsAfterKill;
        /// <summary>Glow a second gained for each second rested, up to the cap.</summary>
        public float restRefillPerSecond;
        public float restRefillCap;
        /// <summary>Rested this long it moves at restSpeedMultiplier until it fights.</summary>
        public float restSpeedAfter;
        public float restSpeedMultiplier;
        /// <summary>Damage share gained per second of fighting, up to the cap.</summary>
        public float wrathPerSecond;
        public float wrathCap;
        /// <summary>Every blow lands again at this share after echoDelay.</summary>
        public float echoShare;
        public float echoDelay;
        /// <summary>Every holdInterval seconds its next blow holds the target for holdSeconds.</summary>
        public float holdInterval;
        public float holdSeconds;
        /// <summary>Damage share gained per minute alive, up to the cap.</summary>
        public float agePerMinute;
        public float ageCap;
        /// <summary>Falls wearing it: rises again at its building after reviveSeconds,
        /// at most once every reviveCooldown.</summary>
        public float reviveSeconds;
        public float reviveCooldown;
        // Cast riders
        /// <summary>Armour of every kind while the cast runs.</summary>
        public int castArmour;
        public float castHealPerSecond;
        /// <summary>When the cast ends it is back where it stood, with the health it had.</summary>
        public bool castReturns;
        /// <summary>The blast lands again at castEchoShare after castEchoDelay.</summary>
        public float castEchoDelay;
        public float castEchoShare;
        /// <summary>Holds every hostile unit in castRadius this long.</summary>
        public float castHoldSeconds;
        public bool castFillsGlow;
        /// <summary>Seconds after the cast with no Glow coming in.</summary>
        public float castStarveSeconds;
    }

    /// <summary>
    /// Every number of the Bound (docs/Design/Feraldis_The_Bound.md): the Glow
    /// rules and the list of bindings. No field initialisers: the values are in
    /// BoundBindings.asset beside this class.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Feraldis/BoundBindings", fileName = "BoundBindings")]
    public sealed class BoundBindingsConfig : ScriptableObject, IComponentConfig
    {
        public float baseGlow;
        public float baseRefill;
        public float refillPerForgeLevel;
        public float refillPerVeilstoneTerritory;
        public int veilstoneTerritoryCap;
        /// <summary>Seconds it still counts as fighting after the last blow.</summary>
        public float fightingLinger;

        /// <summary>Feeding (blood or health) goes on until this share of Max.</summary>
        public float feedUntilShare;
        public float drinkRadius;
        public float drinkInterval;
        /// <summary>Share of the blood under it taken each pulse.</summary>
        public float drinkShare;
        /// <summary>Glow from one pulse over fully soaked ground.</summary>
        public float glowPerDrink;
        /// <summary>Blood (0..1) under it below which there is nothing to drink.</summary>
        public float minimumBlood;

        public float burnHealthPerSecond;
        public float glowPerHealth;
        /// <summary>Furthest it may burn: share of maximum health.</summary>
        public float burnLimitShare;
        public float forgeRadius;
        public float forgeRestorePerSecond;

        public float stiffSpeed;
        public float stiffDamage;
        /// <summary>Share of Max at which a stiff Bound wakes.</summary>
        public float wakeShare;

        public float cleaveRadius;
        public float cleaveShare;
        public float hookSpeed;
        public float hookStopDistance;
        public float pushSpeed;
        /// <summary>Share of its speed a held unit loses.</summary>
        public float runeHoldSlow;

        public BoundBinding[] bindings;
    }
}
