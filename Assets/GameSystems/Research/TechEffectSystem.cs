// TechEffectSystem.cs
// Applies stat modifiers from researched technologies to faction entities.
// MonoBehaviour singleton - subscribes to FactionResearchState.OnTechCompleted.

using UnityEngine;
using Unity.Collections;
using Unity.Entities;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Research
{
    /// <summary>
    /// Listens for research completion events and applies the technology's stat
    /// modifiers to all existing entities of the researching faction.
    ///
    /// Uses MonoBehaviour (not ECS ISystem) because it needs managed singleton
    /// access (FactionResearchState, TechTreeDB) and event subscription.
    ///
    /// Newly spawned units receive tech effects at spawn time via TrainingSystem.
    /// </summary>
    public partial class TechEffectSystem : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ═══════════════════════════════════════════════════════════════

        void OnEnable()
        {
            var researchState = FactionResearchState.Instance;
            if (researchState != null)
            {
                researchState.OnTechCompleted += OnTechCompleted;
                _subscribed = true;
            }
        }

        void OnDisable()
        {
            var researchState = FactionResearchState.Instance;
            if (researchState != null)
            {
                researchState.OnTechCompleted -= OnTechCompleted;
            }
        }

        /// <summary>
        /// Late-subscribe: FactionResearchState may initialize after this component.
        /// Check each frame until subscribed, then stop checking.
        /// </summary>
        private bool _subscribed;

        void Update()
        {
            if (_subscribed) return;

            var researchState = FactionResearchState.Instance;
            if (researchState != null)
            {
                researchState.OnTechCompleted += OnTechCompleted;
                _subscribed = true;
            }
        }

        // ═══════════════════════════════════════════════════════════════
        // EVENT HANDLER
        // ═══════════════════════════════════════════════════════════════

        private void OnTechCompleted(Faction faction, string techId)
        {
            if (!TechCatalog.IsReady) return;

            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;

            // ── Behaviour techs (no stat-effects block; wired by id) ────────
            switch (techId)
            {
                // Warrior Priests is DATA now: its effectsList SETs the
                // Litharch's Damage and AttackCooldown (WarriorPriests.asset),
                // applied by ApplyGenericEffects below like any stat tech.
                case "ReinforcedWalls":
                    ApplyReinforcedWalls(em, faction);
                    break;
                case "MasonGuild":
                    ApplyMasonGuild(em, faction);
                    break;
                // The two BOUGHT wall levels, researched at the Wall Hub
                // (docs/Design/Age_1_Alanthor.md § The four wall levels).
                // Each re-clads EVERYTHING the faction owns, so a wall is
                // never a patchwork of levels. Lv1 (stone) has no tech —
                // AgeUpSystem grants it with the Alanthor culture pick.
                case "Battlements":
                    TheWaningBorder.Entities.AlanthorWall.PromoteFactionWalls(
                        em, faction, TheWaningBorder.Entities.WallTiers.Battlemented);
                    break;
                case "ShieldedRamparts":
                    TheWaningBorder.Entities.AlanthorWall.PromoteFactionWalls(
                        em, faction, TheWaningBorder.Entities.WallTiers.Shielded);
                    break;
                case "ScoutingCelestarii":
                    ApplyScoutingCelestarii(em, faction);
                    break;
                // ArmedScouts: data only (its effectsList SETs the Scout's
                // Damage) — applied by ApplyGenericEffects below.
                case "WarHorn":
                    GrantCavalryAbility(em, faction, "War Horn");
                    break;
                case "FullGallop":
                    GrantCavalryAbility(em, faction, "Full Gallop");
                    // Galloping (Age_1_Alanthor.md § Galloping).
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Cavalry,
                        (e) => TheWaningBorder.Abilities.AlanthorGallop.Grant(em, e));
                    break;
                case "Charge":
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Spearmen,
                        (e) => TransientState.Set(em, e,
                            TheWaningBorder.Abilities.AlanthorActiveHelper.ChargeFromTech("Charge")));
                    break;
                // The Royal Stable's own charge — the same passive on the
                // cavalry roster, per the Age 1 Alanthor stable tree.
                case "CavalryCharge":
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Cavalry,
                        (e) => TransientState.Set(em, e,
                            TheWaningBorder.Abilities.AlanthorActiveHelper.ChargeFromTech("CavalryCharge")));
                    break;
                // The Swordsman's three (2026-11-13).
                case "Parry":
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Swordsmen,
                        (e) => AddOrSet(em, e, TheWaningBorder.Abilities.AlanthorActiveHelper.ParryFromTech()));
                    break;
                case "Counter":
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Swordsmen,
                        (e) => AddOrSet(em, e, TheWaningBorder.Abilities.AlanthorActiveHelper.CounterFromTech()));
                    break;
                case "RecklessAttack":
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Swordsmen,
                        (e) => AddOrSet(em, e, TheWaningBorder.Abilities.AlanthorActiveHelper.RecklessFromTech()));
                    break;
                case "ShieldWall":
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Spearmen,
                        (e) => AddOrSet(em, e, new TheWaningBorder.Abilities.ShieldWallState
                        { Pct = 30f }));
                    break;
                // The Archery Range's skills, each on the unit that owns it
                // (decision 123: Archer Double Shot + Arrow Shower, Crossbowman
                // Pavise + Charged Shot, Longbowman Deploy Stakes +
                // Choreographed Volleys) - ArcherySkills.Grant decides.
                case "DoubleShot":
                case "ArrowShower":
                case "Pavise":
                case "ChargedShot":
                case "DeployStakes":
                case "ChoreographedVolleys":
                    TheWaningBorder.Abilities.ArcherySkills.GrantToFaction(em, faction);
                    break;
                case "SiegeScreens":
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Ram,
                        (e) => AddOrSet(em, e, new TheWaningBorder.Abilities.SiegeScreens
                        { Pct = 50f }));
                    break;
                // The rest of the Siege Yard's skills (decision 147). The
                // Cannon's two are read live by CannonSkillSystem.
                case "IronShodRam":
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Ram,
                        (e) => TransientState.Set(em, e, TheWaningBorder.Abilities.AlanthorActiveHelper
                            .ChargeFromTech("IronShodRam", TheWaningBorder.Abilities.UnitSkillId.IronShodRam)));
                    break;
                case TheWaningBorder.Abilities.IncendiaryShot.TechId:
                    GrantPassiveToUnits(em, faction, AlanthorPassiveTarget.Catapult,
                        (e) => AddOrSet(em, e, TheWaningBorder.Abilities.IncendiaryShot.FromTech()));
                    break;
                // The Runai Workers' sling; its numbers are the tech's effectsList,
                // applied by ApplyGenericEffects below.
                case TheWaningBorder.Entities.DesertTrials.Tech:
                    TheWaningBorder.Entities.DesertTrials.ArmFaction(em, faction);
                    break;
                case TheWaningBorder.Entities.WayfindingTech.Tech:
                    TheWaningBorder.Entities.WayfindingTech.Apply(em, faction);
                    break;
                case "FieldHospital":
                    // RETIRED (decision 125): the Healing Ward is no longer
                    // researched. A Litharch that serves the Sect of Renewal
                    // has it (LitharchServiceRules). The id is kept so an old
                    // replay that names it still plays.
                    break;
                // RangingShot is a building-fired active, not stamped state:
                // see AlanthorActiveHelper.
                case "RangingShot":
                    break;
                // The Gatherer's Hut Guild "survey" (resource) and
                // "reinforcement" (auto-repair / slow / stop) techs are read
                // live from FactionResearchState by TerritoryIncomeSystem (the
                // survey ladders scale a territory's deposit trickle) and
                // GathererHutReinforcementSystem — no one-shot application here.
                // The Temple heal ladder (HeightenedMasses/PiousMasses/
                // FervoredMasses), the Vault banking techs, Conscription, and
                // the Keep emplacements are read live from
                // FactionResearchState by their owning systems — no one-shot
                // application needed here.
            }

            var tech = TechCatalog.GetTechnology(techId);
            if (tech == null) return;

            // ── Generic target/op/stat effects (calculator model, Wave 2) ──
            // Runs regardless of the legacy six-field block; a tech with an
            // empty/absent effectsList is a harmless no-op here (ability
            // techs like Charge/WarHorn wait for their behavior wiring).
            ApplyGenericEffects(em, tech, faction);

            if (tech.effects == null || !tech.effects.HasAnyEffect)
            {
                return;
            }

            var effects = tech.effects;

            // Apply gather speed to workers
            if (effects.gatherSpeedMult != 0f)
            {
                ApplyWorkerEffects(em, faction, effects);
            }

            // Apply melee attack speed to melee combat units
            if (effects.meleeAttackSpeedMult != 0f)
            {
                ApplyMeleeAttackSpeedEffect(em, faction, effects.meleeAttackSpeedMult);
            }

            // Apply melee defense bonus
            if (effects.meleeDefenseAdd != 0)
            {
                ApplyMeleeDefenseEffect(em, faction, effects.meleeDefenseAdd);
            }

            // Flat damage bumps per damage type (Stone Weapons / Stone-Tipped Arrows)
            if (effects.meleeDamageAdd != 0)
            {
                ApplyDamageAddEffect(em, faction, DamageType.Melee, effects.meleeDamageAdd);
            }
            if (effects.rangedDamageAdd != 0)
            {
                ApplyDamageAddEffect(em, faction, DamageType.Ranged, effects.rangedDamageAdd);
            }

            // Archer range multiplier (Fletching)
            if (effects.archerRangeMult != 0f)
            {
                ApplyArcherRangeEffect(em, faction, effects.archerRangeMult);
            }
        }

    }
}
