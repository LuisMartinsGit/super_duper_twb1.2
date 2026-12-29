// BuildingUpgradeAction.cs
// "Upgrade to Lv N" as a first-class ACTION rather than a floating pill.
//
// It used to be a code-built button hung off the right edge of the selection
// header — a widget in nobody's panel, in nobody's grid, with no tooltip and no
// cost readout. This turns it into the same shape every other action has
// (label / cost / tooltip / enabled / progress), so both action panels can
// render it in their own idiom:
//   - the authored 3x5 grid puts it in its last slot, tinted like a research
//     action, with the upgrade timer sweeping the radial cooldown fill;
//   - the code-built panel renders it as one of its wide rows.
// The header pill is gone.
//
// Everything the button decides — age gate, culture gate, cost, next level —
// comes from UpgradeBuildingCommandHelper, so this file adds no rules of its
// own; it only formats them.
//
// FACTION-WIDE (2026-10-19, docs/Design/Overview.md § Building levels): a
// level raises EVERY building of the type, so the tooltip says so and counts
// them, and while another building of the type is levelling this one shows
// that upgrade's progress, disabled, instead of offering a second one.
//
// A building without levels may BECOME another one instead (decision 150: the
// Watch Tower, a Battle Tower). The same button offers it, with that building's
// picture; its rules are BuildingConversion's. It is each building's own
// affair, so a click reaches every selected one, as far as the stores go.

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Buildings;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.World;
using TheWaningBorder.UI.Data;

namespace TheWaningBorder.UI.Ingame
{
    internal struct BuildingUpgradeInfo
    {
        public bool Show;
        public bool Enabled;
        /// <summary>The bank covers the price. An unaffordable upgrade is
        /// still Enabled (clickable, drawn as poor) so the click can say
        /// what is short instead of doing nothing (2026-10-11).</summary>
        public bool CanAfford;
        /// <summary>0..1 while an upgrade is running; -1 when none is.</summary>
        public float Progress;
        public string Label;
        public string Tooltip;
        public Cost Cost;
        /// <summary>The building it becomes; null for a level, which wears an
        /// arrow with its number.</summary>
        public Texture2D Icon;
    }

    internal static class BuildingUpgradeAction
    {
        /// <summary>
        /// Describe the upgrade action for one selected building. Show=false
        /// for anything that is not an owned, finished, upgradeable building of
        /// the local faction, or for a faction that has not aged up yet
        /// (upgrades are culture-gated).
        /// </summary>
        public static BuildingUpgradeInfo Describe(EntityManager em, Entity building)
        {
            var info = new BuildingUpgradeInfo { Progress = -1f };

            if (building == Entity.Null || !em.Exists(building)) return info;
            bool levels = em.HasComponent<BuildingUpgradeable>(building);
            if (!levels && BuildingConversion.TargetOf(em, building) == null) return info;
            if (em.HasComponent<UnderConstruction>(building)) return info;
            if (!em.HasComponent<FactionTag>(building)) return info;

            var faction = em.GetComponentData<FactionTag>(building).Value;
            if (faction != GameSettings.LocalPlayerFaction) return info;

            if (TransientState.Active<BuildingUpgrading>(em, building))
            {
                var up = em.GetComponentData<BuildingUpgrading>(building);
                float pct = up.Total > 0f ? Mathf.Clamp01(up.Progress / up.Total) : 0f;
                info.Show = true;
                info.Progress = pct;
                info.Label = string.Format(Loc.T("Upgrading\n{0}%"), (int)(pct * 100f));
                info.Tooltip = "<b>" + Loc.T("Upgrade in progress") + "</b>\n"
                    + string.Format(Loc.T("{0}% complete"), (int)(pct * 100f));
                return info;
            }

            // A THIRD state, which did not exist while an upgrade was stamped
            // straight onto the building: queued behind a research and not
            // started. Without this the button would offer the level again and
            // charge for a second one.
            if (UpgradeBuildingCommandHelper.IsUpgradeQueued(em, building))
            {
                info.Show = true;
                info.Enabled = false;
                info.Label = Loc.T("Upgrade\nqueued");
                info.Tooltip = "<b>" + Loc.T("Upgrade queued") + "</b>\n"
                    + Loc.T("It starts when this building finishes what it is working on. "
                          + "Right-click its slot in the queue to cancel and refund.");
                return info;
            }

            if (!levels) return DescribeConversion(em, building, faction);

            string ladderId = UpgradeBuildingCommandHelper.ResolveBuildingId(em, building);

            // The type is levelling on ANOTHER building: one at a time per
            // type, faction-wide — show that one's progress, never a second.
            if (TheWaningBorder.Buildings.FactionBuildingLevels
                    .UpgradeInFlight(em, faction, ladderId, out var elsewhere)
                && elsewhere != building)
            {
                info.Show = true;
                info.Enabled = false;
                bool running = TransientState.Active<BuildingUpgrading>(em, elsewhere);
                if (running)
                {
                    var up = em.GetComponentData<BuildingUpgrading>(elsewhere);
                    float pct = up.Total > 0f ? Mathf.Clamp01(up.Progress / up.Total) : 0f;
                    info.Progress = pct;
                    info.Label = string.Format(Loc.T("Upgrading\n{0}%"), (int)(pct * 100f));
                }
                else info.Label = Loc.T("Upgrade\nqueued");
                info.Tooltip = "<b>" + Loc.T("Upgrading at another building of this type") + "</b>\n"
                    + Loc.T("A level-up raises every building of this type you own, so only one runs at a time. "
                          + "This one rises with it.");
                return info;
            }

            if (BuildingActionLayouts.FactionAge(em, faction) < 1)
                return info;   // pre-culture: nothing to upgrade into yet
            if (!UpgradeBuildingCommandHelper.TryGetNextCost(em, building,
                    out var cost, out byte nextLevel))
                return info;   // already max level

            bool canAfford = FactionEconomy.CanAfford(em, faction, cost);
            var available = EntityActionExtractor.GetFactionResourcesAsCostPublic(em, faction);

            info.Show = true;
            info.Enabled = true;
            info.CanAfford = canAfford;
            info.Cost = cost;
            info.Label = string.Format(Loc.T("Upgrade\nLv {0}"), nextLevel);
            // "\n" + Loc.T("Cost: ") is the marker the actions panels re-split
            // on (ExpandTooltip) — composer and splitter must always agree.
            info.Tooltip = "<b>" + string.Format(Loc.T("Upgrade to Level {0}"), nextLevel)
                + "</b>\n"
                + (NextLevelStats(em, building, nextLevel)
                   ?? Loc.T("Raises this building's stats and unlocks its next tier of units and research."))
                + GrantsLine(em, faction, ladderId, nextLevel)
                + "\n" + string.Format(
                    Loc.T("Applies to all {0} buildings of this type you own, and every one you build later."),
                    TheWaningBorder.Buildings.FactionBuildingLevels.CountOwned(em, faction, ladderId))
                + "\n" + Loc.T("Cost: ") + UIHelpers.FormatCostRich(cost, available)
                + (canAfford ? ""
                    : "\n" + Loc.T("<color=#C08040>Not enough resources.</color>"));
            return info;
        }

        /// <summary>What the building becomes, what that one does at the level it
        /// will stand at, and what is in the way.</summary>
        private static BuildingUpgradeInfo DescribeConversion(EntityManager em, Entity building, Faction faction)
        {
            var verdict = BuildingConversion.Check(em, building, out string to, out var cost);
            bool here = verdict != UpgradeBuildingResult.NotYourGround;
            bool canAfford = FactionEconomy.CanAfford(em, faction, cost);
            byte level = FactionBuildingLevels.Get(em, faction, to);
            var def = TechCatalog.Building(to);
            var levelDef = TheWaningBorder.Core.Settings.BuildingUpgradeConfig.LevelDef(em, faction, to, level);
            string name = Loc.T(def.name);
            string stats = levelDef != null ? AttackLine(levelDef.attack, levelDef.lineOfSight)
                : AttackLine(def.attack, def.lineOfSight);

            return new BuildingUpgradeInfo
            {
                Progress = -1f,
                Show = true,
                Enabled = here,
                CanAfford = canAfford,
                Cost = cost,
                Label = name,
                Icon = ActionIcons.Building(to, CultureConfig.GetCompletedCulture(em, faction), level),
                Tooltip = "<b>" + string.Format(Loc.T("Upgrade to {0}"), name) + "</b>"
                    + (stats != null ? "\n" + stats : "")
                    + (def.garrisonSlots > 0 ? "\n" + string.Format(
                        Loc.T("Room for {0} foot soldiers, who shoot from inside"), def.garrisonSlots) : "")
                    + (level > 1 ? "\n" + string.Format(Loc.T("It stands at level {0} at once, like those you have."), level) : "")
                    + "\n" + string.Format(Loc.T("Done in {0:0} s, without a Worker. It keeps watch meanwhile."),
                        BuildingConversion.Seconds(faction, to))
                    + "\n" + Loc.T("Cost: ") + UIHelpers.FormatCostRich(cost,
                        EntityActionExtractor.GetFactionResourcesAsCostPublic(em, faction))
                    + (here ? "" : "\n" + Loc.T("<color=#C08040>Only in territory you own.</color>"))
                    + (canAfford ? "" : "\n" + Loc.T("<color=#C08040>Not enough resources.</color>")),
            };
        }

        /// <summary>"\nGrants: Iron Weapons, Iron Plate, ..." — the techs the
        /// next level grants (BuildingLevelDefSO.grantsTechs, decision 53), or
        /// "" when it grants none.</summary>
        private static string GrantsLine(EntityManager em, Faction faction, string ladderId, byte nextLevel)
        {
            var levelDef = TheWaningBorder.Core.Settings.BuildingUpgradeConfig.LevelDef(em, faction, ladderId, nextLevel);
            if (levelDef?.grantsTechs == null || levelDef.grantsTechs.Length == 0) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var id in levelDef.grantsTechs)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(TechCatalog.TryGetTechnology(id, out var t) && t != null ? Loc.T(t.name) : id);
            }
            return sb.Length > 0 ? "\n" + Loc.T("Grants: ") + sb : "";
        }

        /// <summary>
        /// The next level's own numbers when the building's SO authors them
        /// (BuildingDef.levels — the Watch Tower's range / fire rate / sight /
        /// targets ladder), else null for the generic line.
        /// </summary>
        private static string NextLevelStats(EntityManager em, Entity building, byte nextLevel)
        {
            // The level SO first (Alanthor), else BuildingDef.levels.
            TheWaningBorder.Data.BuildingAttack a = null;
            float sight = 0f;
            var faction = em.GetComponentData<FactionTag>(building).Value;
            var levelDef = TheWaningBorder.Core.Settings.BuildingUpgradeConfig.LevelDef(em, faction,
                UpgradeBuildingCommandHelper.ResolveBuildingId(em, building), nextLevel);
            if (levelDef != null) { a = levelDef.attack; sight = levelDef.lineOfSight; }
            else
            {
                string id = TheWaningBorder.Entities.BuildingIds.Of(building, em);
                if (string.IsNullOrEmpty(id) || !TechCatalog.TryGetBuilding(id, out var def)
                    || def?.levels == null) return null;
                foreach (var l in def.levels)
                    if (l != null && l.level == nextLevel) { a = l.attack; sight = l.lineOfSight; break; }
            }
            return AttackLine(a, sight);
        }

        /// <summary>How far, how fast and at how many it shoots, and how far it
        /// sees; null for one that does not shoot.</summary>
        private static string AttackLine(TheWaningBorder.Data.BuildingAttack a, float sight)
        {
            if (a == null || !a.enabled) return null;

            string line = string.Format(Loc.T("Range {0:0} m, fires every {1:0.0} s"), a.range, a.cooldown);
            if (sight > 0f)
                line += ", " + string.Format(Loc.T("sight {0:0} m"), sight);
            line += "\n" + (a.maxTargets > 1
                ? string.Format(Loc.T("Shoots {0} targets at once"), a.maxTargets)
                : Loc.T("Shoots one target"));
            if (a.siegeShotDamage > 0)
                line += " " + string.Format(Loc.T("+ a ballista bolt ({0} siege damage)"), a.siegeShotDamage);
            return line;
        }

        /// <summary>Have each of these become what it can, as far as the stores
        /// reach: each pays for itself, and one notice says what is in the way
        /// of the rest.</summary>
        public static void Convert(EntityManager em, List<Entity> buildings)
        {
            // In lockstep the stores are only debited when the orders are carried
            // out, so what this click has already spent is kept count of here.
            Cost left = default, missing = default;
            int able = 0, begun = 0;
            bool abroad = false;
            for (int i = 0; i < buildings.Count; i++)
            {
                var verdict = BuildingConversion.Check(em, buildings[i], out _, out var cost);
                if (verdict == UpgradeBuildingResult.NotYourGround) abroad = true;
                if (verdict != UpgradeBuildingResult.Ok && verdict != UpgradeBuildingResult.CannotAfford) continue;
                if (able++ == 0)
                    left = EntityActionExtractor.GetFactionResourcesAsCostPublic(em,
                        em.GetComponentData<FactionTag>(buildings[i]).Value);
                if (cost.Supplies > left.Supplies || cost.Iron > left.Iron || cost.Veilstone > left.Veilstone)
                {
                    missing = cost;
                    continue;
                }
                if (UpgradeBuildingCommandHelper.Execute(em, buildings[i]) != UpgradeBuildingResult.Ok) continue;
                begun++;
                left = Cost.Of(left.Supplies - cost.Supplies, left.Iron - cost.Iron, left.Veilstone - cost.Veilstone);
            }

            if (begun < able)
                PlayerNotificationSystem.NotifyError(begun == 0
                    ? UIHelpers.CantAfford(em, GameSettings.LocalPlayerFaction, missing)
                    : string.Format(Loc.T("Not enough resources for all of them: {0} of {1} are being upgraded"), begun, able));
            else if (able == 0 && abroad)
                PlayerNotificationSystem.NotifyError(Loc.T("You can only build in your own territory"));
        }

        /// <summary>Route the upgrade and surface the refusal reason.</summary>
        public static void Execute(EntityManager em, Entity building)
        {
            if (building == Entity.Null || !em.Exists(building)) return;

            switch (UpgradeBuildingCommandHelper.Execute(em, building))
            {
                case UpgradeBuildingResult.CannotAfford:
                    PlayerNotificationSystem.NotifyError(
                        UpgradeBuildingCommandHelper.TryGetNextCost(em, building, out var cost, out _)
                            ? UIHelpers.CantAfford(em, em.GetComponentData<FactionTag>(building).Value, cost)
                            : Loc.T("Not enough resources to upgrade"));
                    break;
                case UpgradeBuildingResult.NoCulture:
                    PlayerNotificationSystem.NotifyError(
                        Loc.T("Choose a culture before upgrading buildings"));
                    break;
                case UpgradeBuildingResult.AlreadyMaxLevel:
                    PlayerNotificationSystem.NotifyError(
                        Loc.T("Building is already at max level"));
                    break;
                case UpgradeBuildingResult.QueueFull:
                    PlayerNotificationSystem.NotifyError(Loc.T("Production queue full"));
                    break;
                case UpgradeBuildingResult.UpgradingElsewhere:
                    PlayerNotificationSystem.NotifyError(
                        Loc.T("Another building of this type is already upgrading"));
                    break;
            }
        }
    }
}
