// UnitDef.cs
// Runtime unit definition, projected from its UnitDefSO
// Part of: Data/TechTree/Definitions/

using System;
using System.Collections.Generic;

namespace TheWaningBorder.Data
{
    /// <summary>
    /// Defines a unit type's base stats and attributes.
    /// Projected from its SO by TechCatalog (the SO is the only source).
    /// </summary>
    [Serializable]
    public class UnitDef
    {
        // ==================== Identity ====================
        public string id;
        public string name;
        public string unitClass;        // e.g., "melee", "ranged", "support", "siege"
        public string description;      // one or two player-facing sentences: what the unit is for
        
        // ==================== Core Stats ====================
        public float hp;
        public float speed;
        public float trainingTime;      // seconds to train
        
        // ==================== Combat Stats ====================
        public float damage;
        public string damageType;       // e.g., "melee", "ranged", "siege", "magic"
        public string armorType;        // e.g., "infantry", "cavalry", "structure_human"
        public DefenseBlock defense;
        public float attackCooldown;
        
        // ==================== Range & Vision ====================
        public float attackRange;
        public float minAttackRange;    // minimum attack range (for archers, siege)
        public float lineOfSight;
        /// <summary>Wind-up seconds between acquiring a target and releasing the
        /// shot. Was a per-factory DefaultAimTime constant in 16 unit factories
        /// until 2026-08-27.</summary>
        public float aimTime;
        /// <summary>Degrees of the cone before its muzzle, from side to side
        /// (a Cannon's, docs/Design/Combat_Pacing.md § The Cannon's cone): loaded,
        /// it shoots at once at a target inside it and has no aimTime. 0: it has
        /// no cone and aims.</summary>
        public float fireCone;

        // ==================== Spatial ====================
        /// <summary>Collision / selection radius in metres. Was a per-factory
        /// DefaultRadius constant in 29 unit factories until 2026-08-27 — the
        /// SO had no field for it, so no author could tune it.</summary>
        public float radius;

        // ==================== Projectile Profile (ranged units) ====================
        /// <summary>"low" (default shortbow arc) | "flat" (crossbow straight line) | "high" (longbow parabola).</summary>
        public string trajectory;
        /// <summary>Projectile speed override (m/s). 0 = combat system default.</summary>
        public float projectileSpeed;
        
        // ==================== Economy ====================
        public CostBlock cost;
        /// <summary>Population this unit occupies while it lives. Was the
        /// PopulationHelper.GetUnitPopulationCost id switch plus a literal in
        /// every unit factory until 2026-10-03 (unification item 34).</summary>
        public int populationCost;

        // ==================== Progression Gating ====================
        // Minimum level the trainer building must be to unlock this unit.
        // 0 / 1 = available immediately. 2 = needs L2 building, etc.
        public int minBuildingLevel;

        // ==================== Support Unit Fields ====================
        public float buildSpeed;        // for workers: construction progress (s) per second, per builder
        public float repairSpeed;       // for workers: HP restored per second, per repairer
        public float gatheringSpeed;    // for workers/gatherers
        public float healsPerSecond;    // for healers
        public float healRange;         // reach of the heal (Litharch)

        // ==================== Tags & Bonus Damage (AoE4-style) ====================
        /// <summary>Tags this unit HAS (targetable by others' bonus damage).</summary>
        public string[] tags;
        /// <summary>Flat bonus damage vs target tags (added after armor, ignores armor).</summary>
        public List<DamageBonus> bonusVsTags;
        /// <summary>What one melee hit of this unit does to a BUILDING (the
        /// AoE4 torch, decision 79): it replaces the unit's damage against
        /// buildings, less the building's melee armour. 0 = cannot burn.
        /// Ranged, siege and magic hits ignore it.</summary>
        public float torchDamage;
        /// <summary>Auto-acquire preference (Combat_Pacing.md § Target preference).</summary>
        public string[] preferTargets;

        // ==================== Abilities (data-driven ability system) ====================
        /// <summary>Ability card names attached to this unit (see AbilityCatalog).
        /// The unit factory builds a UnitAbilities component from these.</summary>
        public string[] abilities;

        // ==================== Siege Specials ====================
        // Optional second attack mode for siege-class units (currently the
        // Godsplinter). 0 = not used / keep the unit's built-in constants.
        /// <summary>Close-range direct siege attack range.</summary>
        public float siegeRange;
        /// <summary>Seconds between close-range siege attacks.</summary>
        public float siegeCooldown;
        /// <summary>Splash radius of the unit's AoE shots.</summary>
        public float aoeRadius;

        // ==================== Several Targets At Once ====================
        /// <summary>How many targets one attack goes at, one shot each: the Veilstinger's two
        /// darts, the Godsplinter's five. 0 = one, like everybody else.</summary>
        public int multishotTargets;
        /// <summary>Seconds between two such volleys, where the volley is not the unit's main
        /// attack (the Godsplinter's).</summary>
        public float multishotCooldown;
        /// <summary>Id of the unit whose shot the volley consists of, where it is not its own:
        /// damage, kind, speed, reach and bonus are read from that unit's SO.</summary>
        public string multishotOf;

        // ==================== Helpers ====================
        
        /// <summary>
        /// Returns true if this is a melee combat unit.
        /// </summary>
        public bool IsMelee => string.Equals(unitClass, "melee", StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(damageType, "melee", StringComparison.OrdinalIgnoreCase);
        
        /// <summary>
        /// Returns true if this is a ranged combat unit.
        /// </summary>
        public bool IsRanged => string.Equals(unitClass, "ranged", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(damageType, "ranged", StringComparison.OrdinalIgnoreCase);
        
        /// <summary>
        /// Returns true if this is a support unit (worker, healer, etc).
        /// </summary>
        public bool IsSupport => string.Equals(unitClass, "support", StringComparison.OrdinalIgnoreCase) ||
                                 buildSpeed > 0 || gatheringSpeed > 0 || healsPerSecond > 0;
        
        /// <summary>
        /// Returns true if this is a siege unit.
        /// </summary>
        public bool IsSiege => string.Equals(unitClass, "siege", StringComparison.OrdinalIgnoreCase) ||
                               string.Equals(damageType, "siege", StringComparison.OrdinalIgnoreCase);
    }
}