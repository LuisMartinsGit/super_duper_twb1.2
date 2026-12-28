// CombatComponents.cs
// Components for combat, targeting, and damage systems
// Place in: Assets/GameSystems/Core/Components/Combat/

using Unity.Entities;

// ==================== Basic Combat Stats ====================

/// <summary>
/// Base damage output of an entity.
/// </summary>
public struct Damage : IComponentData
{
    public int Value;
}

/// <summary>
/// Attack speed cooldown management.
/// </summary>
public struct AttackCooldown : IComponentData
{
    public float Cooldown;  // Seconds between attacks
    public float Timer;     // Current countdown timer
}

// ==================== Targeting System ====================

/// <summary>
/// Current combat target.
/// </summary>
// ALWAYS PRESENT on combat units (factories add it with Null) — "no target"
// is Value == Entity.Null, never component absence. Do NOT RemoveComponent
// it: add/remove churn on transient components built 7,782 archetypes in one
// 76-minute match and crashed the EntityQueryManager's BlockAllocator (see
// TransientState.cs). Null the value instead, as CommandCleanup does.
public struct Target : IComponentData
{
    public Entity Value; // Entity.Null if no target
}

// ==================== Damage & Armor Type System ====================

/// <summary>
/// Categorizes a unit's or building's outgoing damage.
/// Used by CombatModifiers for damage-type vs armor-type modifier lookups.
/// </summary>
public enum DamageType : byte
{
    Melee  = 0,
    Ranged = 1,
    Siege  = 2,
    Magic  = 3,
    True   = 4
}

/// <summary>
/// Categorizes a unit's or building's incoming damage resistance profile.
/// Used by CombatModifiers for damage-type vs armor-type modifier lookups.
/// </summary>
public enum ArmorType : byte
{
    InfantryLight  = 0,
    InfantryHeavy  = 1,
    Ranged         = 2,
    Cavalry        = 3,
    Structure      = 4,
    StructureHuman = 5
}

/// <summary>
/// Tags an entity with its outgoing damage type.
/// Default: Melee if component is absent.
/// </summary>
public struct DamageTypeData : IComponentData
{
    public DamageType Value;
}

/// <summary>
/// Tags an entity with its armor type for incoming damage calculations.
/// Default: InfantryLight if component is absent.
/// </summary>
public struct ArmorTypeData : IComponentData
{
    public ArmorType Value;
}

/// <summary>
/// Parses the string forms used by the TechTree SOs / JSON ("melee",
/// "infantry_light", ...) into the combat enums. An empty string returns the
/// caller's fallback; an UNKNOWN one is a data bug, logged loudly, and also
/// falls back.
/// </summary>
public static class CombatTypeParse
{
    public static DamageType Damage(string s, DamageType fallback)
    {
        switch (s)
        {
            case "melee":  return DamageType.Melee;
            case "ranged": return DamageType.Ranged;
            case "siege":  return DamageType.Siege;
            case "magic":  return DamageType.Magic;
            case "true":   return DamageType.True;
            default:       return Unknown(s, "damage", fallback);
        }
    }

    static T Unknown<T>(string s, string kind, T fallback)
    {
        if (!string.IsNullOrEmpty(s))
            UnityEngine.Debug.LogError($"[CombatTypeParse] unknown {kind} type '{s}' in an SO - using {fallback}.");
        return fallback;
    }

    public static ArmorType Armor(string s, ArmorType fallback)
    {
        switch (s)
        {
            case "infantry":
            case "infantry_light":  return ArmorType.InfantryLight;
            case "infantry_heavy":  return ArmorType.InfantryHeavy;
            case "ranged":          return ArmorType.Ranged;
            case "cavalry":         return ArmorType.Cavalry;
            case "structure":       return ArmorType.Structure;
            case "structure_human": return ArmorType.StructureHuman;
            default:                return Unknown(s, "armour", fallback);
        }
    }
}

// ==================== Unit Tags & Bonus Damage (AoE4-style) ====================

/// <summary>Bit flags for the TechTree unit tags ("Infantry", "Heavy", ...).</summary>
[System.Flags]
public enum UnitTagBits : uint
{
    None      = 0,
    Infantry  = 1u << 0,
    Cavalry   = 1u << 1,
    Ranged    = 1u << 2,
    Siege     = 1u << 3,
    Heavy     = 1u << 4,
    Light     = 1u << 5,
    Building  = 1u << 6,
    Worker    = 1u << 7,
    Religious = 1u << 8,
    Ship      = 1u << 9,
}

/// <summary>
/// Tags this entity HAS (targets of others' bonus damage), from the unit
/// SO's tags list. Entities with BuildingTag implicitly count as Building
/// even without this component (see <see cref="TagBonus.Compute"/>).
/// </summary>
public struct UnitTagsData : IComponentData
{
    public uint Mask;
}

/// <summary>
/// What one melee hit of this unit does to a building — the AoE4 torch
/// (decision 79; docs/Design/Combat_Pacing.md § Buildings). From the unit
/// SO's torchDamage, stamped by UnitFactory on every unit that has an SO.
/// CombatDamageHelper.ScaleVsBuilding swaps it in for the unit's damage when
/// a melee hit lands on a building. A unit without it (no SO) hits a
/// building with its normal damage.
/// </summary>
public struct TorchDamage : IComponentData
{
    public int Value;
}

/// <summary>
/// Flat bonus damage vs target tags, from the unit SO's bonusVsTags list
/// (added after armor, armor-ignoring — see CombatModifiers). Up to four
/// (tag-mask, amount) pairs; unused slots have Mask == 0.
/// </summary>
public struct BonusVsTags : IComponentData
{
    public uint Mask0; public int Amount0;
    public uint Mask1; public int Amount1;
    public uint Mask2; public int Amount2;
    public uint Mask3; public int Amount3;

    public bool IsEmpty => Mask0 == 0 && Mask1 == 0 && Mask2 == 0 && Mask3 == 0;

    /// <summary>Sum of the bonus amounts whose tags the target carries ALL of:
    /// a single tag ("Cavalry") or a compound one ("Light+Infantry", 2026-11-17
    /// — the Archer's bonus is against LIGHT infantry, not the Swordsman).</summary>
    public int AmountAgainst(uint targetMask)
    {
        int bonus = 0;
        if (Mask0 != 0 && (Mask0 & targetMask) == Mask0) bonus += Amount0;
        if (Mask1 != 0 && (Mask1 & targetMask) == Mask1) bonus += Amount1;
        if (Mask2 != 0 && (Mask2 & targetMask) == Mask2) bonus += Amount2;
        if (Mask3 != 0 && (Mask3 & targetMask) == Mask3) bonus += Amount3;
        return bonus;
    }

    /// <summary>Add <paramref name="add"/> to every bonus this unit has (the
    /// building level-ups' "+N bonus damage", decision 71).</summary>
    public void AddToAll(int add)
    {
        if (Mask0 != 0) Amount0 += add;
        if (Mask1 != 0) Amount1 += add;
        if (Mask2 != 0) Amount2 += add;
        if (Mask3 != 0) Amount3 += add;
    }
}

/// <summary>Parses the TechTree SO/JSON tag strings into <see cref="UnitTagBits"/>.</summary>
public static class UnitTagParse
{
    public static uint Tag(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        switch (s.ToLowerInvariant())
        {
            case "infantry":  return (uint)UnitTagBits.Infantry;
            case "cavalry":   return (uint)UnitTagBits.Cavalry;
            case "ranged":    return (uint)UnitTagBits.Ranged;
            case "siege":     return (uint)UnitTagBits.Siege;
            case "heavy":     return (uint)UnitTagBits.Heavy;
            case "light":     return (uint)UnitTagBits.Light;
            case "building":  return (uint)UnitTagBits.Building;
            case "worker":    return (uint)UnitTagBits.Worker;
            case "religious": return (uint)UnitTagBits.Religious;
            case "ship":      return (uint)UnitTagBits.Ship;
            default:          return 0; // unknown tag — ignored
        }
    }

    public static uint Mask(string[] tags)
    {
        if (tags == null) return 0;
        uint mask = 0;
        for (int i = 0; i < tags.Length; i++) mask |= Tag(tags[i]);
        return mask;
    }

    /// <summary>Build the runtime bonus component from the SO's bonusVsTags list
    /// (first four entries with a known tag; amounts rounded to ints).</summary>
    public static BonusVsTags Bonus(System.Collections.Generic.List<TheWaningBorder.Data.DamageBonus> list)
    {
        var result = default(BonusVsTags);
        if (list == null) return result;
        int slot = 0;
        for (int i = 0; i < list.Count && slot < 4; i++)
        {
            if (list[i] == null) continue;
            uint mask = 0;
            bool unknown = false;
            foreach (var part in (list[i].vsTag ?? "").Split('+'))
            {
                uint bit = Tag(part.Trim());
                if (bit == 0) { unknown = true; break; }
                mask |= bit;
            }
            if (unknown || mask == 0) continue;
            int amount = (int)System.Math.Round(list[i].amount);
            if (amount == 0) continue;
            switch (slot)
            {
                case 0: result.Mask0 = mask; result.Amount0 = amount; break;
                case 1: result.Mask1 = mask; result.Amount1 = amount; break;
                case 2: result.Mask2 = mask; result.Amount2 = amount; break;
                default: result.Mask3 = mask; result.Amount3 = amount; break;
            }
            slot++;
        }
        return result;
    }

    /// <summary>
    /// Build the runtime <see cref="TargetPreference"/> from the SO's
    /// preferTargets list (docs/Design/Combat_Pacing.md § Target preference).
    /// Each entry is one rule: tags joined by '+' (the candidate must carry
    /// ALL of them, e.g. "Cavalry+Heavy"), or the word "Hero" (any hero), or
    /// "Massed" (the candidate standing among the most enemies), or "Building"
    /// (the nearest building, before any unit). Up to four tag rules; unknown
    /// words are ignored like unknown tags.
    /// </summary>
    public static TargetPreference Preference(string[] entries)
    {
        var result = default(TargetPreference);
        if (entries == null) return result;
        int slot = 0;
        for (int i = 0; i < entries.Length; i++)
        {
            string e = entries[i];
            if (string.IsNullOrEmpty(e)) continue;
            string lower = e.Trim().ToLowerInvariant();
            if (lower == "hero" || lower == "heroes") { result.Heroes = 1; continue; }
            if (lower == "massed") { result.Massed = 1; continue; }
            if (lower == "building" || lower == "buildings") { result.Buildings = 1; continue; }
            if (slot >= 4) continue;
            uint mask = 0;
            bool bad = false;
            foreach (var part in e.Split('+'))
            {
                uint t = Tag(part.Trim());
                if (t == 0) { bad = true; break; }
                mask |= t;
            }
            if (bad || mask == 0) continue;
            switch (slot)
            {
                case 0: result.Mask0 = mask; break;
                case 1: result.Mask1 = mask; break;
                case 2: result.Mask2 = mask; break;
                default: result.Mask3 = mask; break;
            }
            slot++;
        }
        return result;
    }
}

/// <summary>
/// What an attacker would rather shoot (docs/Design/Combat_Pacing.md
/// § Target preference), from the unit SO's preferTargets list. Read by
/// TargetingSystem's auto-acquire: a preferred candidate INSIDE the unit's
/// own attack reach is taken over the nearest one. Ordered targets are never
/// touched. A unit without the component (almost all of them) acquires as
/// before.
/// </summary>
public struct TargetPreference : IComponentData
{
    /// <summary>Tag rules: a candidate matches a rule when it carries every
    /// tag in the mask. Unused slots are 0.</summary>
    public uint Mask0, Mask1, Mask2, Mask3;
    /// <summary>1 = any hero (HeroLevel) is preferred.</summary>
    public byte Heroes;
    /// <summary>1 = among candidates (preferred by the rules above, or any
    /// unit when there are no rules), the one standing among the most
    /// enemies wins — the splash engine's pick.</summary>
    public byte Massed;
    /// <summary>1 = a building in reach is taken before any unit: the Godsplinter's pick.</summary>
    public byte Buildings;

    public bool IsEmpty => Mask0 == 0 && Mask1 == 0 && Mask2 == 0 && Mask3 == 0 && Heroes == 0 && Massed == 0 && Buildings == 0;
    public bool HasRules => Mask0 != 0 || Mask1 != 0 || Mask2 != 0 || Mask3 != 0 || Heroes != 0;

    /// <summary>Is this one it would rather shoot? Without tag rules "Massed" speaks for any unit.</summary>
    public bool Wants(uint tags, bool hero, bool building)
        => building ? Buildings != 0 : HasRules ? Matches(tags, hero) : Massed != 0;

    /// <summary>Does a candidate with these tags match a rule?</summary>
    public bool Matches(uint tags, bool hero)
    {
        if (Heroes != 0 && hero) return true;
        if (Mask0 != 0 && (tags & Mask0) == Mask0) return true;
        if (Mask1 != 0 && (tags & Mask1) == Mask1) return true;
        if (Mask2 != 0 && (tags & Mask2) == Mask2) return true;
        if (Mask3 != 0 && (tags & Mask3) == Mask3) return true;
        return false;
    }
}

/// <summary>
/// Shared bonus-damage lookup for the combat systems: the attacker's
/// <see cref="BonusVsTags"/> against the target's tags. BuildingTag counts
/// as the Building tag implicitly so every building is a valid bonus target
/// without touching each factory.
/// </summary>
public static class TagBonus
{
    public static int Compute(Unity.Entities.EntityManager em, Unity.Entities.Entity attacker, Unity.Entities.Entity target)
    {
        if (attacker == Unity.Entities.Entity.Null || !em.Exists(attacker)) return 0;
        if (!em.HasComponent<BonusVsTags>(attacker)) return 0;
        if (target == Unity.Entities.Entity.Null || !em.Exists(target)) return 0;

        uint mask = 0;
        if (em.HasComponent<UnitTagsData>(target)) mask = em.GetComponentData<UnitTagsData>(target).Mask;
        if (em.HasComponent<BuildingTag>(target)) mask |= (uint)UnitTagBits.Building;
        if (mask == 0) return 0;

        return em.GetComponentData<BonusVsTags>(attacker).AmountAgainst(mask);
    }

    /// <summary>The bonus of a shot in flight: its own if it carries one (<see cref="ShotBonus"/>),
    /// else that of whoever shot it, as long as they live.</summary>
    public static int OfShot(Unity.Entities.EntityManager em, Unity.Entities.Entity shot, Unity.Entities.Entity shooter, Unity.Entities.Entity target)
    {
        if (shot == Unity.Entities.Entity.Null || !em.Exists(shot) || !em.HasComponent<ShotBonus>(shot))
            return Compute(em, shooter, target);
        uint mask = em.HasComponent<UnitTagsData>(target) ? em.GetComponentData<UnitTagsData>(target).Mask : 0;
        if (em.HasComponent<BuildingTag>(target)) mask |= (uint)UnitTagBits.Building;
        if (mask == 0) return 0;
        var own = em.GetComponentData<ShotBonus>(shot);
        return (int)Unity.Mathematics.math.round(own.Of.AmountAgainst(mask) * own.Times);
    }
}

// ==================== Command Components ====================
// Command types consolidated into TheWaningBorder.Core.Commands.Types namespace.
// See: Core/Commands/CommandTypes/AttackCommand.cs, BuildCommand.cs, GatherCommand.cs, HealCommand.cs
// Use: using TheWaningBorder.Core.Commands.Types;