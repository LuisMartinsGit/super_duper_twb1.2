// UnitDefSO.cs
// ScriptableObject authoring asset for a unit's base stats.
// Part of: Data/TechTree/Definitions/
//
// This is the editable, on-the-fly tuning source for unit stats. One .asset per
// unit lives under Assets/GameData/TechTree/Units/ and is referenced by the
// TechTreeCatalog. At load (and on each TryGetUnit while in catalog mode)
// TechTreeDB projects these fields into the runtime UnitDef the rest of the game
// already consumes, so editing a field in the Inspector — even during Play mode —
// changes the stats of the next-spawned unit, and the edit persists past Play mode.
//
// NOTE: fields mirror UnitDef exactly EXCEPT "name" is renamed "displayName" here,
// because ScriptableObject already defines a sealed `name` property.

using System.Collections.Generic;
using UnityEngine;

namespace TheWaningBorder.Data
{
    [CreateAssetMenu(fileName = "Unit_", menuName = "Waning Border/Unit Def", order = 0)]
    public class UnitDefSO : ScriptableObject
    {
        public string id;
        public string displayName;
        public string unitClass;
        public string description;

        public float hp = 100f;
        public float speed = 5f;
        public float trainingTime = 5f;

        public float damage = 10f;
        public string damageType = "melee";
        public string armorType = "infantry";
        public DefenseBlock defense = new DefenseBlock();
        public float attackCooldown;

        public float attackRange = 1.5f;
        public float minAttackRange;
        public float lineOfSight = 20f;
        public float aimTime;
        /// <summary>A Cannon's cone, degrees: see UnitDef.</summary>
        public float fireCone;

        public float radius = 0.5f;

        public string trajectory;
        public float projectileSpeed;

        public CostBlock cost = new CostBlock();
        public int populationCost;

        public int minBuildingLevel;

        public float buildSpeed;
        public float repairSpeed;
        public float gatheringSpeed;
        public float healsPerSecond;
        public float healRange;

        public float siegeRange;
        public float siegeCooldown;
        public float aoeRadius;

        /// <summary>Several targets at once: see UnitDef.</summary>
        public int multishotTargets;
        public float multishotCooldown;
        public string multishotOf;

        public string[] tags;
        public List<DamageBonus> bonusVsTags = new List<DamageBonus>();

        /// <summary>Melee damage per hit against a building (the torch,
        /// decision 79). See UnitDef.torchDamage.</summary>
        public float torchDamage;

        /// <summary>What this unit would rather shoot when it picks its own
        /// target (Combat_Pacing.md § Target preference): "Cavalry+Heavy",
        /// "Siege", "Hero", "Massed". Empty for almost every unit.</summary>
        public string[] preferTargets;

        public string[] abilities;

        public GameObject prefab;
        public int presentationId;
        public RuntimeAnimatorController animatorController;

        /// <summary>Build a fresh runtime UnitDef from this asset.</summary>
        public UnitDef ToDef()
        {
            var def = new UnitDef();
            ApplyTo(def);
            return def;
        }

        /// <summary>
        /// Copy this asset's fields into an existing UnitDef in place (no allocation).
        /// Used by TechTreeDB to refresh the cached def so live Inspector edits apply
        /// to the next-spawned unit.
        /// </summary>
        public void ApplyTo(UnitDef def)
        {
            def.id             = id;
            def.name           = string.IsNullOrEmpty(displayName) ? id : displayName;
            def.unitClass      = unitClass ?? "";
            def.description    = description ?? "";
            def.hp             = hp;
            def.speed          = speed;
            def.trainingTime   = trainingTime;
            def.damage         = damage;
            def.damageType     = string.IsNullOrEmpty(damageType) ? "melee" : damageType;
            def.armorType      = string.IsNullOrEmpty(armorType) ? "infantry" : armorType;
            def.defense        = CloneDefense(defense);
            def.attackCooldown = attackCooldown;
            def.attackRange    = attackRange;
            def.minAttackRange = minAttackRange;
            def.lineOfSight    = lineOfSight;
            def.aimTime        = aimTime;
            def.fireCone       = fireCone;
            def.radius         = radius;
            def.trajectory     = trajectory ?? "";
            def.projectileSpeed = projectileSpeed;
            def.cost           = CloneCost(cost);
            def.populationCost = populationCost;
            def.minBuildingLevel = minBuildingLevel;
            def.buildSpeed     = buildSpeed;
            def.repairSpeed    = repairSpeed;
            def.gatheringSpeed = gatheringSpeed;
            def.healsPerSecond = healsPerSecond;
            def.healRange      = healRange;
            def.tags           = tags == null ? System.Array.Empty<string>() : (string[])tags.Clone();
            def.bonusVsTags    = bonusVsTags;   // read-only at runtime -> reference copy
            def.torchDamage    = torchDamage;
            def.preferTargets  = preferTargets == null ? System.Array.Empty<string>() : (string[])preferTargets.Clone();
            def.abilities      = abilities == null ? System.Array.Empty<string>() : (string[])abilities.Clone();
            def.siegeRange     = siegeRange;
            def.siegeCooldown  = siegeCooldown;
            def.aoeRadius      = aoeRadius;
            def.multishotTargets  = multishotTargets;
            def.multishotCooldown = multishotCooldown;
            def.multishotOf       = multishotOf ?? "";
        }

        /// <summary>Populate this asset's fields from a runtime UnitDef (used by the generator).</summary>
        public void CopyFrom(UnitDef def)
        {
            id             = def.id;
            displayName    = def.name;
            unitClass      = def.unitClass;
            description    = def.description;
            hp             = def.hp;
            speed          = def.speed;
            trainingTime   = def.trainingTime;
            damage         = def.damage;
            damageType     = def.damageType;
            armorType      = def.armorType;
            defense        = CloneDefense(def.defense);
            attackCooldown = def.attackCooldown;
            attackRange    = def.attackRange;
            minAttackRange = def.minAttackRange;
            lineOfSight    = def.lineOfSight;
            aimTime        = def.aimTime;
            fireCone       = def.fireCone;
            radius         = def.radius;
            trajectory     = def.trajectory ?? "";
            projectileSpeed = def.projectileSpeed;
            cost           = CloneCost(def.cost);
            populationCost = def.populationCost;
            minBuildingLevel = def.minBuildingLevel;
            buildSpeed     = def.buildSpeed;
            repairSpeed    = def.repairSpeed;
            gatheringSpeed = def.gatheringSpeed;
            healsPerSecond = def.healsPerSecond;
            healRange      = def.healRange;
            tags           = def.tags == null ? System.Array.Empty<string>() : (string[])def.tags.Clone();
            bonusVsTags    = def.bonusVsTags ?? new List<DamageBonus>();
            torchDamage    = def.torchDamage;
            preferTargets  = def.preferTargets == null ? System.Array.Empty<string>() : (string[])def.preferTargets.Clone();
            abilities      = def.abilities == null ? System.Array.Empty<string>() : (string[])def.abilities.Clone();
            siegeRange     = def.siegeRange;
            siegeCooldown  = def.siegeCooldown;
            aoeRadius      = def.aoeRadius;
            multishotTargets  = def.multishotTargets;
            multishotCooldown = def.multishotCooldown;
            multishotOf       = def.multishotOf ?? "";
        }

        internal static DefenseBlock CloneDefense(DefenseBlock d) => d == null
            ? new DefenseBlock()
            : new DefenseBlock { melee = d.melee, ranged = d.ranged, siege = d.siege, magic = d.magic };

        internal static CostBlock CloneCost(CostBlock c) => c == null
            ? new CostBlock()
            : new CostBlock { Supplies = c.Supplies, Iron = c.Iron, Veilstone = c.Veilstone};
    }
}
