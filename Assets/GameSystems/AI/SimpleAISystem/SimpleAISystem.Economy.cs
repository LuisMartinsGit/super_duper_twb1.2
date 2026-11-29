// SimpleAISystem.Economy.cs
// Always-on economy layer: worker floor, hut pipeline, research ladders, budget wrappers.
// Partial of SimpleAISystem.cs -- split 2026-08-12 for readability.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.World.Regions;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Data;
using TheWaningBorder.Data.AI;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.World.FogOfWar;
using TheWaningBorder.World.Terrain;
using UnityEngine;

namespace TheWaningBorder.AI
{
    public partial class SimpleAISystem : SystemBase
    {
        #region Cached queries

        // CreateEntityQuery registers a new query with the world on EVERY
        // call; these run per think tick. See Core/CachedEntityQuery.cs.

        static readonly ComponentType[] QT_UnitTypeIdFactionTag =
        {
            ComponentType.ReadOnly<UnitTypeId>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_UnitTypeIdFactionTag;

        static readonly ComponentType[] QT_BuildingTagFactionTagResearchQueueItem =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<ProductionQueueItem>(),
        };
        static CachedEntityQuery QC_BuildingTagFactionTagResearchQueueItem;

        static readonly ComponentType[] QT_FactionTagResearchQueueItem =
        {
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<ProductionQueueItem>(),
        };
        static CachedEntityQuery QC_FactionTagResearchQueueItem;

        #endregion

        /// <summary>
        /// THE WORKER RULE (2026-10-03, operator directive): three workers
        /// for the home territory plus one for every territory conquered —
        /// every culture, every age, every difficulty. Workers only build
        /// (Regions.md §4), and each held territory is more to build on.
        /// This is the ONE worker target: the worker floor, the goal list's
        /// build crew and the maintenance loop's DesiredWorkers all read it,
        /// so no path can hire past it. (It replaced economyWorkerFloor 6 +
        /// one per territory, the Feraldis floor, the per-age difficulty
        /// curve and an open-site-driven crew, which disagreed.)
        /// </summary>
        /// <summary>When each research first yielded to the army-first rule
        /// (decision 116). Per match.</summary>
        private static readonly System.Collections.Generic.Dictionary<(int, string), float> _researchYieldSince
            = new System.Collections.Generic.Dictionary<(int, string), float>();
        private static int _researchYieldEpoch = -1;

        private static int WorkerFloorFor(EntityManager em, Faction faction)
            => Cfg.economyWorkerFloor
               + Cfg.workersPerConqueredTerritory * math.max(0,
                   TheWaningBorder.World.Regions.TerritoryOwnership.CountOf(faction) - 1);



        // ─────────────────────────────────────────────────────────────────
        // MAINTENANCE LOOP (post build-order)
        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Once the build order is exhausted (StepIndex past the end), keep
        /// the AI productive: top up the army to the personality's maintenance
        /// floors (M4), counter-pick the replacement unit from enemy
        /// composition intel, and push every assembled wave at the best-scored
        /// enemy target.
        ///
        /// Without this loop, every non-Rush strategy ends its build order
        /// after age-up and the AI stops issuing orders entirely — no army
        /// growth, no attacks.
        ///
        /// ReplaceLostUnits already trains <c>LastMilitaryUnit</c> when the
        /// army falls short of <c>DesiredMilitary</c>, and "Worker" when
        /// workers are short of <c>DesiredWorkers</c>. We just bump those
        /// targets and steer <c>LastMilitaryUnit</c>.
        /// </summary>
        private void RunMaintenanceLoop(EntityManager em, Entity brainEntity, AIBrain brain,
            ref SimpleAIState aiState, AISettingsSO settings, AISettingsSO.PersonalityBlock personality,
            AIDifficultyProfile profile, float now)
        {
            Faction faction = brain.Owner;

            // Composition-driven training (AoE4 model): maintain a desired
            // melee/ranged mix and, on counter-comp tiers, skew it against the
            // observed enemy composition. Every replacement/growth train pulls
            // the army toward the mix instead of stamping one unit type.
            aiState.LastMilitaryUnit = new FixedString64Bytes(
                PickCompositionUnit(em, brainEntity, faction, now,
                    RoleBudget.For(personality.personality), profile.IntelFreshnessSeconds));

            // The army's veilstone claim follows the plan the pick just read
            // (on while a ladder line is behind or King Lexor is owed), and
            // the once-a-minute composition line is written here.
            UpdateArmyVeilstoneClaim(em, faction, now);

            // Raise the maintenance floors. Military floor comes from the
            // personality; the WORKER target follows the difficulty's per-age
            // curve (AoE4: villager targets rise with age and difficulty) —
            // the personality floor acts as a minimum. Never reduce.
            // The floor moves with the plan too, so a massing AI starts
            // wanting troops immediately rather than waiting for the sustain
            // loop to inch its target up one unit at a time.
            int floorWanted = math.clamp(
                (int)math.round(personality.militaryFloor * PlanProfileOf(faction).ArmyScale),
                1, math.max(1, profile.SustainArmyCap));
            if (aiState.DesiredMilitary < floorWanted)
                aiState.DesiredMilitary = floorWanted;
            // Workers follow THE WORKER RULE exactly (WorkerFloorFor) — set,
            // not ratcheted, so conquest raises it and losing ground lowers it.
            aiState.DesiredWorkers = WorkerFloorFor(em, faction);

            // PRODUCTION BUILDINGS — THE SATURATION RULE (2026-10-04,
            // Game_AI.md 5g). This used to grow every line toward a per-kind
            // target from the difficulty's productionBuildingTarget, weakest
            // line first. Every province now gets one production building
            // from its own build order (step 4); past that, this path asks
            // for the line the army plan needs most, and ProductionGate lets
            // it through only while the existing production is saturated and
            // the army is below its target. The first Barracks of a faction
            // with none is the opening, and always passes.
            {
                int total = CountFactionBuildings<BarracksTag>(em, faction)
                          + CountFactionBuildings<ArcheryRangeTag>(em, faction)
                          + CountFactionBuildings<RoyalStableTag>(em, faction)
                          + CountFactionBuildings<SiegeYardTag>(em, faction);
                string want = total == 0 ? "Barracks"
                    : ChooseNeededLine(em, faction, ExtraBlockedMask(faction, now), out _);
                if (want != null
                    && !TryBuildBuildingBudgeted(em, faction, want, AIBudgetCategory.Military, true, out string why)
                    && total > 0 && why != null
                    && !IsMoneyRefusal(why) && !IsCrewRefusal(why) && !why.StartsWith("production:"))
                    NoteExtraLinePlacementFailed(faction, want, why, now);
            }

            // (Gatherer's Hut growth moved to TickEconomy — the always-on
            // pipeline in the think loop, so it runs during the build order
            // too. Keeping it here starved stalled openers of supplies.)

            // PIVOTAL UNIQUES (2026-08-04): an aged-up Alanthor AI fields its
            // capital pieces — the Ledger automaton and King Lexor.
            // HeroTrainLimit's live-or-queued checks (the same gates the
            // player's training goes through) stop double-queueing, and both
            // re-train automatically after a death.
            if (aiState.AgeUpIssued != 0
                && FactionCultureOf(em, faction) == Cultures.Alanthor)
            {
                // Off the Fortress roster = disabled (the Ledger, 2026-11-17):
                // no training and no savings held for it.
                if (!TrainsUnit(em, "Fortress", "Ledger"))
                    AIPivotalReserve.Clear(faction, "Ledger");
                else if (!TheWaningBorder.Abilities.HeroTrainLimit.HasLiveOrQueuedLedger(em, faction))
                    TryTrainPivotalUnique(em, faction, "Ledger");
                else
                    AIPivotalReserve.Clear(faction, "Ledger");
                if (!TheWaningBorder.Abilities.HeroTrainLimit.HasLiveOrQueuedKingLexor(em, faction))
                    TryTrainPivotalUnique(em, faction, "King Lexor");
                else
                    AIPivotalReserve.Clear(faction, "King Lexor");
            }

            // SCOUT CORPS SCALES WITH THE STAKE (2026-08-31 intel-flow
            // directive): every attack now marches on sightings, and one
            // scout cannot keep a 25-territory map current — Yellow's single
            // scout famously never left the base while its army marched at
            // a Hall nobody had seen. Two at the floor, one more per three
            // held territories, capped at six.
            int scoutTarget = math.clamp(
                2 + TheWaningBorder.World.Regions.TerritoryOwnership.CountOf(faction) / 3,
                2, 6);
            // Count the QUEUE too: alive-only counting re-ordered a scout
            // every 2 s think tick until the first one spawned — 10-13
            // trained against a target of 2, draining the claim pot.
            if (CountScouts(em, faction)
                + AICommon.CountQueued(em, faction, "Scout") < scoutTarget)
                TryTrainUnit(em, faction, "Scout");

            // (Steady-state research moved to TickEconomy's always-on ladder
            // — 2026-08-04: the old walk here only ran post-build-order AND
            // stopped at the first unresearched tech even when the attempt
            // failed, so one unaffordable tech blocked the hut resource
            // researches behind it indefinitely.)

            // (Economy expansion via forward GathererHuts was removed with the
            // carry/dropoff mechanic: mined resources credit the bank directly,
            // so hut proximity to deposits no longer matters.)

            // SUSTAINED PRODUCTION (AoE4 habit: never idle the production
            // buildings). Once the current floor is satisfied, keep growing
            // the army while the bank affords it, raising DesiredMilitary so
            // ReplaceLostUnits maintains the larger force. Capped per
            // difficulty so the economy and the Hut headroom loop keep pace.
            // BURST (2026-08-04): with multiple production buildings the loop
            // queues up to one unit per trainer per tick — the parallel
            // buildings actually pump in parallel instead of growing the army
            // one unit per think tick regardless of capacity.
            // THE PLAN SHAPES THE TARGET UNDER THE CAP. A flat SustainArmyCap
            // is why every AI wanted the same army: massing and booming are
            // the same ambition with different excuses unless the target
            // actually moves. Boom stays deliberately thin, which is what
            // makes it punishable. Mass used to reach PAST the difficulty
            // cap; since the cap became a difficulty knob again (2026-10-05,
            // Game_AI.md 2 — Easy is restricted to a small army) it is a hard
            // ceiling here as it already was in the goal list (Goals.cs).
            int armyCap = math.clamp(
                (int)math.round(profile.SustainArmyCap * PlanProfileOf(faction).ArmyScale),
                1, math.max(1, profile.SustainArmyCap));

            // AGE 0 IS THE RACE (Combat_Pacing.md). The goal list already
            // clamps its floor to a garrison of 8 pre-era-2, but THIS
            // escalator kept raising DesiredMilitary toward the full cap
            // behind its back: measured on Veilmarch, 86.6% of every unit
            // alive was a Spearman, DesiredMilitary hit 99 against ~85
            // alive, and — because Pressure posture needs alive >=
            // DesiredMilitary — the desire perpetually outran the army, so
            // no faction EVER left Develop posture. Six 30-minute matches
            // recorded zero unit deaths. The cap follows the same rule as
            // the goals: garrison until era 2, then the plan's ceiling.
            if (FactionEra(em, faction) < 2)
                armyCap = math.min(armyCap, Age0ArmyCap(personality.personality));

            // THE ARMY KEEPS UP WITH THE GROUND (2026-10-05, Game_AI.md 3a).
            // The target only ever grew by one per unit bought, and the
            // escalator below stops under a savings hold — so a tier that
            // saves (the Fortress pot, the capital level) froze its target
            // near the opening floor, read its army as "at target", and put
            // every surplus into the economy while Easy, which saves for
            // nothing, climbed to 200. Expert lost to Easy in both seats of
            // a 1v1 with a third of its unit spend. The target is now at
            // least armyPerTerritory for every territory held, whatever the
            // saves; the holds then yield to the floor (ArmyEssential).
            if (FactionEra(em, faction) >= 2 && TerritoryOwnership.Ready && Cfg.armyPerTerritory > 0f)
            {
                int keepUp = math.min(armyCap,
                    (int)math.round(TerritoryOwnership.CountOf(faction) * Cfg.armyPerTerritory));
                if (aiState.DesiredMilitary < keepUp) aiState.DesiredMilitary = keepUp;
            }

            // THE CAP IS THE CAP, EVERY THINK (2026-10-05, Game_AI.md 2).
            // Several paths raise the target — a unit bought (+1), the wave's
            // strength gate, the curse hunt, the goal list — and with every
            // tier at 200 none of them could matter. With Easy at 60 they
            // did: its target read 83. Whatever raised it, the think ends
            // with the target inside the tier's cap.
            if (aiState.DesiredMilitary > armyCap) aiState.DesiredMilitary = armyCap;

            if (aiState.DesiredMilitary < armyCap
                && CountAliveMilitary(em, faction) >= aiState.DesiredMilitary)
            {
                // Pivotal savings hold: army GROWTH (beyond the floor) is
                // discretionary — it was eating every supply the instant it
                // arrived, so 500-supply lump sums never formed. BELOW the
                // claim gate the army outranks the pot (batch 18): the
                // thermostat note in Expansion.TickClaims — rebuilding to
                // MinArmyForNextClaim proceeds THROUGH holds, or the two
                // engines deadlock at gate-1 forever.
                // RESOURCE-AWARE (2026-10-03): the hold is tested per picked
                // unit, against ITS cost — a save short only on veilstone
                // no longer freezes supplies/iron infantry
                // (TryTrainUnitWithReason applies the same test).
                bool belowGate = CountAliveMilitary(em, faction) < Cfg.minArmyForNextClaim;
                // EVERY PRODUCTION BUILDING (decision 84): the burst counted the
                // Barracks and Archery Ranges only, and stopped at the first
                // refusal — a Stable with a full queue left every other line
                // idle ("parallel 1 buildings training (of 5)"). It counts all
                // four lines now, and a trainer-side refusal sends the order to
                // the plan's other rows (TrainOnOtherLines) instead of ending it.
                int trainers = CountMilitaryTrainers(em, faction);
                int burst = math.max(1, trainers);
                for (int t = 0; t < burst && aiState.DesiredMilitary < armyCap; t++)
                {
                    string unit = PickCompositionUnit(em, brainEntity, faction, now,
                        RoleBudget.For(personality.personality), profile.IntelFreshnessSeconds);
                    if (!belowGate && TechCatalog.TryGetUnit(unit, out var unitDef) && unitDef != null
                        && MilitaryHold(em, faction, unit, AICommon.ToCost(unitDef.cost)))
                        break;
                    if (!TryTrainUnitBudgeted(em, faction, unit, AIBudgetCategory.Military, out string burstBlock))
                    {
                        if (IsTrainerSideBlock(burstBlock) && TrainOnOtherLines(em, faction, unit, 1, out _) > 0)
                        {
                            aiState.DesiredMilitary++;
                            continue;
                        }
                        break;
                    }
                    aiState.DesiredMilitary++;
                    aiState.LastMilitaryUnit = new FixedString64Bytes(unit);
                }
            }

            // Attacks are owned by the wave layer (TickAttackWaves in the
            // think loop) — the old every-tick threshold launch here made
            // pacing an accident of the economy: one big army at ~20 min,
            // then whenever production happened to outrun the threshold.

            TickSiegeProgram(em, faction, now);
            if (aiState.Posture == AIPosture.Defend)
                TickEmergencyDefense(em, brainEntity, faction,
                    personality.personality, profile, now);
        }

        private readonly System.Collections.Generic.Dictionary<int, float> _nextEmergency
            = new System.Collections.Generic.Dictionary<int, float>();

        private void TickEmergencyDefense(EntityManager em, Entity brainEntity,
            Faction faction, AIPersonality personalityKind,
            AIDifficultyProfile profile, float now)
        {
            int key = (int)faction;
            if (_nextEmergency.TryGetValue(key, out float next) && now < next) return;
            _nextEmergency[key] = now + Cfg.emergencyRetrySeconds;

            if (!FactionEconomy.TryGetBank(em, faction, out var bank)
                || !em.HasComponent<FactionResources>(bank)) return;
            var res = em.GetComponentData<FactionResources>(bank);
            if (res.Supplies + res.Iron < Cfg.emergencyBankFloor) return;

            if (CountFactionBuildings<WatchTowerTag>(em, faction) < Cfg.emergencyTowerCap
                && TryBuildBuilding(em, faction, "Alanthor_Tower"))
                AILogger.Log(faction, "MILITARY",
                    "emergency defence: tower started (rich and under attack)");

            string unit = PickCompositionUnit(em, brainEntity, faction, now,
                RoleBudget.For(personalityKind), profile.IntelFreshnessSeconds);
            if (!string.IsNullOrEmpty(unit))
                TryTrainUnitBudgeted(em, faction, unit, AIBudgetCategory.Military);
        }

        /// <summary>The engine trained when no army plan is active. The plan
        /// itself names the siege role most behind (Ram, Catapult or
        /// Trebuchet — the Catapult is back at the Siege Yard since
        /// 2026-11-18).</summary>
        private const string SiegeUnitId = "Alanthor_BatteringRam";
        private readonly System.Collections.Generic.Dictionary<int, float> _nextSiegeTrain
            = new System.Collections.Generic.Dictionary<int, float>();

        private void TickSiegeProgram(EntityManager em, Faction faction, float now)
        {
            if (FactionEra(em, faction) < 2) return;
            if (CultureConfig.GetCompletedCulture(em, faction) != Cultures.Alanthor) return;

            if (CountFactionBuildings<SiegeYardTag>(em, faction) == 0)
            {
                // THE FIRST YARD IS A FLOOR (2026-11-10, Game_AI.md § 2e). It
                // used to obey the production rule alone (5g): a province's
                // step 4 or a saturation extra raised it only when the plan
                // needed siege MORE than any other line, which a 5 % siege
                // share never did — the 0.0.80 batch built no yard in most
                // matches, and walls (siege-only) stalled every war. Once the
                // faction stands siegeYardAfterTrainers other trainers, the
                // siege program raises its first yard past the gate. Further
                // yards still come from the production rule.
                int otherTrainers = CountLine(em, faction, 0) + CountLine(em, faction, 1) + CountLine(em, faction, 2);
                bool floor = Cfg.siegeYardAfterTrainers > 0 && otherTrainers >= Cfg.siegeYardAfterTrainers;
                // ...or as soon as veilstone is hoarded with one trainer up
                // (2026-11-11, overnight tuning): the Rush plans stand few
                // trainers, never reached the floor, and banked 5,000-6,300
                // veilstone with no Ram or Trebuchet to spend it on.
                if (!floor && otherTrainers >= 1
                    && FactionEconomy.TryGetResources(em, faction, out var syBank)
                    && syBank.Veilstone > Cfg.veilstoneHoardLine)
                    floor = true;
                bool yardOk;
                string yardWhy;
                _siegeYardFloor = floor;
                try { yardOk = TryBuildBuildingWithReason(em, faction, "Alanthor_SiegeYard", out yardWhy); }
                finally { _siegeYardFloor = false; }
                if (yardOk)
                {
                    AIPivotalReserve.Clear(faction, "SiegeYard");
                    AILogger.Log(faction, "MILITARY", "siege program: Siege Yard started");
                }
                else if (yardWhy != null && yardWhy.StartsWith("production:"))
                {
                    AIPivotalReserve.Clear(faction, "SiegeYard");
                }
                else if (TechCatalog.TryGetBuilding("Alanthor_SiegeYard", out var yard)
                         && yard != null)
                {
                    AIPivotalReserve.Set(faction, "SiegeYard", AICommon.ToCost(yard.cost));
                }
                return;
            }
            AIPivotalReserve.Clear(faction, "SiegeYard");

            // Throttled to one train order per retry window: the alive count
            // lags the queue, and an unthrottled floor check would stack six
            // catapults into the queue in one think burst.
            int key = (int)faction;
            if (_nextSiegeTrain.TryGetValue(key, out float next) && now < next) return;
            _nextSiegeTrain[key] = now + Cfg.siegeTrainRetrySeconds;

            // THE TRAIN IS EVERY ENGINE THE YARD UNLOCKS (2026-10-03). This
            // counted and trained Catapults only — and, being priced in
            // veilstone, the Catapult was refused by the Fortress savings
            // hold and passed over by the picker for whole matches: the
            // 0.0.33 batch ended with ONE Ballista per faction and no ram,
            // catapult or trebuchet anywhere. The army plan names the
            // siege ROLE most below its share — rams early and trebuchets
            // late against buildings, the Ballista against heroes / heavy
            // cavalry / engines and the Catapult against massed foot, by the
            // scouted enemy — and counts every engine alive and queued; the
            // army's veilstone earmark pays.
            var plan = GetArmyPlan(em, faction);
            string engine = plan.Active ? PlannedSiegeUnit(plan) : SiegeUnitId;
            if (engine == null) return;
            int siegeHeld = plan.Active ? PlannedSiegeCount(plan) : CountAliveByUnitId(em, faction, SiegeUnitId);
            // A walled victim raises the floor to what a breach needs (§ 6x).
            int floorWanted = math.max(Cfg.siegeTrainFloor, EngineDemand(faction));
            // ...but never past the siege cap's share of the army (decision 73):
            // siegeTrainFloor engines stay the minimum.
            if (plan.Active && Cfg.siegeMaxArmyShare > 0f)
                floorWanted = math.min(floorWanted, math.max(Cfg.siegeTrainFloor,
                    (int)math.floor(Cfg.siegeMaxArmyShare * math.max(plan.Army, Cfg.basicsFloor))));
            if (siegeHeld >= floorWanted) return;
            if (TryTrainUnitBudgeted(em, faction, engine, AIBudgetCategory.Military))
                AILogger.Log(faction, "MILITARY", $"siege program: {engine} queued ({siegeHeld + 1}/{floorWanted})");
        }

        /// <summary>Living units of one exact id, this faction.</summary>
        private static int CountAliveByUnitId(EntityManager em, Faction faction, string unitId)
        {
            var q = QC_UnitTypeIdFactionTag.Get(em, QT_UnitTypeIdFactionTag);
            var key = new FixedString64Bytes(unitId);   // no ToString per unit
            // ...and its culture's look variant (decision 121): an AI asks for
            // "Worker", an Alanthor queue holds "Alanthor_Worker".
            var alt = new FixedString64Bytes(TheWaningBorder.Data.CultureGate.LookVariant(unitId, Cultures.Alanthor) ?? unitId);
            int n = 0;
            using (var uids = q.ToComponentDataArray<UnitTypeId>(Allocator.Temp))
            using (var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp))
                for (int i = 0; i < uids.Length; i++)
                    if (facs[i].Value == faction && (uids[i].Value == key || uids[i].Value == alt))
                        n++;
            return n;
        }

        /// <summary>Ladder techs that raise income, paid from the Economy wallet.
        /// (The trade research is retired with the Trading Outpost, decision 55.)</summary>
        private static readonly string[] EconomyWalletTechs =
            { "DeepShafts", "RichSeams" };

        /// <summary>Research priority ladder for the always-on economy layer.
        /// The walk attempts every unresearched entry until ONE succeeds — the
        /// old walk stopped at the first unresearched tech even when the attempt
        /// FAILED (unaffordable), so one pricey early tech blocked everything
        /// behind it indefinitely.</summary>
        private static readonly string[] EconomyResearchLadder =
        {
            "StoneTools",                        // Fortress — gather speed (cheap opener)
            "DeepShafts",                        // Mine — raises worked iron and veilstone slots
            "ArmedScouts",                       // Fortress — arms scouts (attack gate)
            // Fortress (Alanthor) — the Celestar passive: idle scouts reveal
            // random patches (2026-10-19). Early, cheap intel; the scout
            // director parks a watcher at home so it fires.
            "ScoutingCelestarii",
            "Conscription", "StoneWeapons",      // Barracks — train speed / T1
            // The tier techs (StoneTippedArrows, Iron/Veilstone Tools) are
            // granted by building levels (decision 53), never researched.
            "Fletching",                         // Archery Range (Age 1) — range
            "MasonGuild",                        // Fortress (Alanthor) — building HP
            // The Vault's bars (decision 85): each Coffer opens a bar that
            // pays its own trickle once full, so they repay themselves.
            "SecondCoffer", "ThirdCoffer", "FourthCoffer",
            "RichSeams",                         // Mine — replaces Deep Shafts
        };

        /// <summary>
        /// Feraldis variant of the ladder. Feraldis Gatherer's Huts are
        /// Raider Camps: they gather nothing, so every Survey on the shared
        /// ladder is dead weight for them. The Raiding line is the exact
        /// equivalent — it scales what their Plunderers steal, which IS the
        /// Feraldis economy. Without this split a Feraldis AI bought six
        /// techs that do nothing and never bought the six that matter.
        /// </summary>
        private static readonly string[] FeraldisEconomyResearchLadder =
        {
            // 2026-10-12 redesign (docs/Design/Age_1_Feraldis.md): the Raider
            // Camp and its Raiding line are retired. Slaves, the Forge and the
            // War Hall carry the economy and the army.
            "StoneTools",                        // Fortress — build speed (cheap opener)
            "Feraldis_IronChains",               // Fortress — crews earn more
            "ArmedScouts",                       // Fortress — arms scouts (attack gate)
            "StoneWeapons",                      // War Hall — weapon T1
            "Feraldis_Berserk",                  // War Hall — the Berserker's low-HP rage
            "Feraldis_PenExpansion",             // Fortress — more slaves
            "Feraldis_Bellows1",                 // Great Forge — cheaper bays
            "Feraldis_IronWeapons",              // War Hall — weapon T2
            "Feraldis_DraughtFurnaces",          // Great Forge — faster bays
            "Feraldis_VeilstoneChains",          // Fortress — crews earn more II
            "Feraldis_WarSmithing1",             // Great Forge — unlock veilstone tier
            "Feraldis_Hamstring",                // War Hall — melee slows
            "Feraldis_Bellows2",                 // Great Forge
            "Feraldis_VeilstoneWeapons",         // War Hall — weapon T3
            "Feraldis_FireOnTheMove",            // Engine Works
            "Feraldis_VeilsteelChains",          // Fortress — crews earn more III
            "Feraldis_WarSmithing2",             // Great Forge — unlock Shard tier
            "Feraldis_AlteredSelfPerception",    // War Hall
            "Feraldis_Overcharge",               // Engine Works
            "Feraldis_Bellows3",
            // No Fortress tool ladder (IronTools, ScoutingCelestarii,
            // VeilstoneTools): those techs are Alanthor-gated on their SOs, so
            // a Feraldis faction can never research them (audit 2026-10-03).
        };

        /// <summary>Ladder for this faction's culture (see above).</summary>
        private static string[] EconomyLadderFor(EntityManager em, Faction faction)
        {
            byte c = CultureConfig.GetCompletedCulture(em, faction);
            return c == Cultures.Feraldis ? FeraldisEconomyResearchLadder
                 : c == Cultures.Runai ? RunaiEconomyResearchLadder
                 : EconomyResearchLadder;
        }

        /// <summary>
        /// Runai (docs/Design/Age_1_Runai.md §7.2, §9): the whole economy is the
        /// haul, so the trade paths come first — more and faster wagons, then
        /// their escorts and durability — with the curse ladder threaded in at
        /// the Sanctuary and Scaling Hooks for the siege.
        /// </summary>
        private static readonly string[] RunaiEconomyResearchLadder =
        {
            "StoneTools", "ArmedScouts", "Conscription", "StoneWeapons",
            "Runai_SwiftWheels", "Runai_Caravan2", "Runai_Escort1", "Runai_VeiledPilgrims",
            "Runai_PackAnimals", "Runai_StrongAxles", "Runai_Caravan3", "Runai_MarketRights",
            "Runai_HunkerDown", "Runai_Escort2", "Runai_SwiftWheels2", "Runai_IronTools",
            "Runai_LongHaulTariffs", "Runai_ConsecratedGround", "Runai_HushedVeil",
            "Runai_WagonArchers", "Runai_Caravan4", "Runai_HardenedEscorts", "Runai_ScalingHooks",
            "Runai_Escort3", "Runai_Caravan5", "Runai_StrongAxles2", "Runai_HardenedEscorts2",
            "Runai_Communion", "Runai_RoadMarch", "Runai_EscortDuty", "Runai_VeilstoneTools",
            "Runai_Veilbound", "Runai_VoiceOfTheVeil", "Runai_VeilsteelTools",
        };

        private void TickEconomy(EntityManager em, Faction faction,
            ref SimpleAIState aiState, AISettingsSO.PersonalityBlock personality,
            AIDifficultyProfile profile, float now)
        {
            // A crew wedged on an order that goes nowhere is freed first.
            TickWorkerWatchdog(em, faction, now);

            // (2) Hut pipeline — one in flight at all times. The first few
            // huts are unconditional bootstrap; past that the ECONOMY WALLET
            // is the constraint (replaces the flat supplies reserve AND the
            // savings-mode hack: when the age gate or a Defend posture
            // tilts the weights, this pipeline throttles by itself).
            {
                int ghTotal = CountWorkingHuts(em, faction);   // depleted huts are not extractors
                bool started = false;

                // DIFFICULTY CAP. personality.gathererHutTarget was defined for
                // all four tiers (3/5/8/10) and read by NOTHING — the pipeline
                // grew on the economy wallet alone, which is how a Normal AI
                // whose profile says 5 ended a match with FIFTEEN huts.
                // Honouring it is also what makes the tiers differ
                // economically rather than only in reaction speed.

                // The cap GROWS through the match for gathering cultures.
                // A hut economy is supposed to keep spreading — the target is
                // an early-game figure, not a lifetime ceiling, and holding a
                // fixed number left Alanthor's economy plateauing at minute
                // ten while it had map and money to keep expanding. Doubles
                // over ~20 minutes.
                int hutCap;
                // Feraldis huts are Work Camps again since 2026-10-12 (supply
                // extractors staffed by slaves), so the cap grows for every
                // culture alike — the old Raider Camp hard cap is retired.
                {
                float growth = 1f + math.min(now / Cfg.hutCapDoublingSeconds, 1f);
                hutCap = (int)math.round(personality.gathererHutTarget * growth);
            }

                // AGE-UP PUSH: once it is time to advance, STOP FOUNDING HUTS
                // and let the supplies pile up (2026-08-18, log-proven).
                // Founding a hut costs ~120 supplies, so an AI that keeps
                // expanding spends its income exactly as fast as it arrives —
                // logged matches reached minute 6 with 10-12 huts and 62-158
                // supplies banked against a 700-supply age-up, and no
                // difficulty ever raised its choice building. The estate the
                // AI already owns keeps earning while it saves; expansion
                // resumes the moment the age-up is issued.
                // NOTE (2026-08-18): the hut pipeline is NO LONGER paused
                // while saving. Pausing it froze Expert at four huts, which
                // capped the very income the age-up is waiting on — the save
                // and the economy were fighting each other. The Advancement
                // bank floor (LeavesAdvancementFloorIntact) throttles hut
                // spending on its own: huts are bought from the surplus ABOVE
                // the floor, so the economy keeps growing while the age-up
                // money is untouchable.
                // The opening huts: the bootstrap count, never past the cap.
                int openingHuts = math.min(Cfg.hutPipelineFreeCount, hutCap);

                if (ghTotal >= hutCap) { /* at the difficulty's target */ }
                // THE TIER'S SHARE (Game_AI.md § 2c): a tier below Expert puts a hut
                // on only its share of the supply nodes it holds.
                else if (!ExtractorShareAllows(em, faction, "GatherersHut", -1, out _)) { }
                // THE HALL OUTRANKS THE NEXT HUT (2026-08-31, equal-win-rate
                // directive). The pipeline is exempt from the pivotal hold by
                // design — but the ECONOMY identity's own pipeline ate its
                // Hall fund forever: Green logged 73x "saving for region
                // (bank short)" and ZERO claims in a full batch, because a
                // hut costs 120 and fired the moment 120 existed while the
                // claim needed 600 in one lump. Past the bootstrap count the
                // next hut waits while a claim reservation is armed — a
                // territory is worth more than any single hut (base tick +
                // nodes + ground to build MORE huts on).
                else if (ghTotal >= Cfg.hutPipelineFreeCount
                         && AIPivotalReserve.Has(faction,
                             TheWaningBorder.AI.SimpleAISystem.ClaimReserveKey))
                { /* saving for a Hall — the claim comes first */ }
                // THE OPENING IS HUTS (2026-10-03, operator: "in the
                // beginning of the match, AI should prioritize the gatherer's
                // huts. it starves for supplies all game long"). The
                // bootstrap huts are bought straight from the bank, as many
                // as it covers in one think — the starting 400 supplies are
                // three huts, not three sites queued one at a time behind a
                // research tech, a Mine and the army floor.
                else if (ghTotal < openingHuts)
                {
                    int want = openingHuts - ghTotal;
                    for (int i = 0; i < want && TryBuildBuilding(em, faction, "GatherersHut"); i++)
                        started = true;
                }
                else if (CountFactionBuildingsUnderConstruction<GathererHutTag>(em, faction) == 0)
                {
                    started = TryBuildBuildingBudgeted(em, faction, "GatherersHut",
                        AIBudgetCategory.EconomyExpansion);
                }
                if (started)
                    AILogger.Log(faction, "ECONOMY",
                        $"GatherersHut started (working {CountWorkingHuts(em, faction)}, " +
                        $"inflight {CountFactionBuildingsUnderConstruction<GathererHutTag>(em, faction)})");

                // …AND THE BANK WAITS FOR THEM. Until the bootstrap huts are
                // placed, a savings reserve for the next one holds every
                // discretionary spender (research, army growth, ore
                // extractors, non-essential buildings), so the supplies trickle
                // in toward a hut instead of being spent the moment they land.
                // Not strict: the hold breathes on AIPivotalReserve's duty
                // cycle, so a faction that cannot reach a node never freezes.
                // Released the moment there is no free supply node to build on,
                // and Age 0 only — it is the opening, not a standing rule.
                //
                // The reserve is EVERY missing opening hut, not the next one
                // (batch 2026-10-03): a one-hut reserve is 120 against a
                // 400-supply start, so the hold never engaged and a house and
                // StoneTools went first. And it is armed for the first
                // openingHutGraceSeconds even before a node is visible — the
                // home nodes are under fog for the first think, which is
                // exactly when the starting bank used to go.
                int missingHuts = openingHuts - CountWorkingHuts(em, faction);
                if (missingHuts > 0
                    && FactionEra(em, faction) < 2
                    && (now < Cfg.openingHutGraceSeconds || HasFreeHutSite(em, faction))
                    && TechCatalog.TryGetBuilding("GatherersHut", out var hutDef) && hutDef != null)
                {
                    var c = AICommon.ToCost(hutDef.cost);
                    AIPivotalReserve.Set(faction, HutBootstrapReserveKey, new Cost
                    {
                        Supplies = c.Supplies * missingHuts,
                        Iron = c.Iron * missingHuts,
                        Veilstone = c.Veilstone * missingHuts,
                    });
                }
                else
                    AIPivotalReserve.Clear(faction, HutBootstrapReserveKey);
            }

            // (1) Worker floor — THE WORKER RULE (WorkerFloorFor): hire up
            // to it, never past it. Runs after the hut pipeline so the
            // opening huts are bought first. No savings hold applies: the
            // target is three workers plus one per conquered territory, a
            // build crew, not a spending sink.
            {
                int alive = CountAliveWorkers(em, faction);
                int queued = CountQueuedByPredicate(em, faction, isWorker: true);
                // NO CREW IS AN EMERGENCY (2026-10-05, Game_AI.md § 5i): with
                // every worker dead nothing can rebuild the economy, so the
                // first replacement goes bank-direct, past the wallets.
                if (alive + queued == 0)
                {
                    if (TryTrainUnitWithReason(em, faction, "Worker", out string crewWhy))
                        AILogger.Log(faction, "ECON", "no workers left — retraining one at once");
                    else if (!_nextCrewLog.TryGetValue(faction, out float crewLogAt) || now >= crewLogAt)
                    {
                        _nextCrewLog[faction] = now + System.Math.Max(1f, Cfg.econLogInterval);
                        AILogger.Log(faction, "ECON", $"no workers left — retrain blocked ({crewWhy})");
                    }
                }
                else if (alive + queued < WorkerFloorFor(em, faction))
                    TryTrainUnitBudgeted(em, faction, "Worker", AIBudgetCategory.EconomyExpansion);
            }

            // (3) MILITARY INFRASTRUCTURE + FLOOR (Military wallet).
            // The safety net fires EARLY and is no longer capped at one: it used
            // to require that no Barracks existed at all and to wait four
            // minutes, which is most of why two thirds of factions finished a
            // 30-minute match with no military production building whatsoever.
            // REDUNDANCY (Game_AI.md 6c) is the HOME FLOOR now (2026-10-04,
            // Game_AI.md 5g): the home territory's build order keeps
            // homeProductionPerLine of every line it can build, the Barracks
            // included, from homeProductionFloorAfterSeconds. The faction-wide
            // redundantBarracksCount floor that stood here was the same rule
            // stated twice, and is gone.

            if (FindFactionBuilding<BarracksTag>(em, faction) != Entity.Null)
            {
                int floor = math.min(profile.WaveBaseUnits + 2, profile.SustainArmyCap);
                if (aiState.DesiredMilitary < floor)
                    aiState.DesiredMilitary = floor;
                if (aiState.LastMilitaryUnit.IsEmpty)
                    aiState.LastMilitaryUnit = new FixedString64Bytes("Spearman");
            }

            // (4) Research — GH resource techs draw the Economy wallet, the
            // rest draw Advancement. Skips completed AND in-flight techs.
            // The walk CONTINUES past failures — but a step that fails every
            // tick forever must not fail silently (2026-08-11: the Survey
            // line stalled for 57 minutes and nothing said why), so the
            // first blocked step logs its reason about once a minute.
            var research = FactionResearchState.Instance;
            var ladder = EconomyLadderFor(em, faction);
            string firstBlocked = null, firstReason = null;
            bool queuedAny = false;
            for (int i = 0; i < ladder.Length; i++)
            {
                string techId = ladder[i];
                if (research != null && research.HasResearched(faction, techId))
                    continue;
                if (IsResearchInFlight(em, faction, techId))
                    continue;
                // Another culture's tech is never ours to buy: skip it, so the
                // log's "blocked at" names a step this faction could take.
                if (TechCatalog.TryGetTechnology(techId, out var tdef) && tdef != null
                    && !string.IsNullOrEmpty(tdef.culture)
                    && tdef.culture != CultureConfig.GetName(CultureConfig.GetCompletedCulture(em, faction)))
                    continue;
                // Income techs are economy spends; the rest advance.
                var cat = System.Array.IndexOf(EconomyWalletTechs, techId) >= 0
                    ? AIBudgetCategory.EconomyExpansion
                    : AIBudgetCategory.Advancement;
                if (TryResearchTechBudgetedWithReason(em, faction, techId, cat, out string reason))
                {
                    AILogger.Log(faction, "RESEARCH", $"{techId} queued");
                    queuedAny = true;
                    break;
                }
                if (firstBlocked == null) { firstBlocked = techId; firstReason = reason; }
            }

            if (!queuedAny && firstBlocked != null)
            {
                _ladderBlockTicks.TryGetValue(faction, out int ticks);
                if (++ticks >= 30)
                {
                    ticks = 0;
                    AILogger.Log(faction, "RESEARCH",
                        $"ladder blocked ~1 min at {firstBlocked} ({firstReason})");
                }
                _ladderBlockTicks[faction] = ticks;
            }
            else
            {
                _ladderBlockTicks.Remove(faction);
            }
        }

        /// <summary>Ticks the economy research ladder has queued nothing
        /// while at least one step was blocked — drives the throttled
        /// ladder-block log above.</summary>
        private static readonly System.Collections.Generic.Dictionary<Faction, int> _ladderBlockTicks
            = new System.Collections.Generic.Dictionary<Faction, int>();

        // ─────────────────────────────────────────────────────────────
        // ENDGAME RESEARCH SWEEP (era 2+)
        //
        // The EconomyResearchLadder is a hand-authored opener covering the
        // ~15 techs the early game lives on. Everything else — the armour
        // ladders, the Vault bond line, the Temple's masses, the
        // Stable / Siege Yard military trees, Keep emplacements — exists
        // only in each building def's research list. This sweep walks every
        // OWNED research-capable building and queues the first tech that is
        // unresearched, prereq-satisfied, culture-allowed, level-satisfied
        // by THAT building, affordable, and not already in flight — so the
        // AI eventually researches the whole tree (44+ techs) without a
        // hand-authored list per culture.
        //
        // Priority: the ladder keeps the early game. The sweep only fires
        // when the ladder has no affordable next step, or from era 3 on.
        // ─────────────────────────────────────────────────────────────


        /// <summary>Per-faction next-sweep time. Managed instance state is
        /// fine here: the AI runs host-only and every effect flows out as a
        /// CommandRouter command (same pattern as _missions).</summary>
        private readonly System.Collections.Generic.Dictionary<int, float> _nextResearchSweep
            = new System.Collections.Generic.Dictionary<int, float>();

        private void TickEndgameResearchSweep(EntityManager em, Faction faction, float now)
        {
            if (!TechCatalog.IsReady) return;

            // Era gate: the sweep is era-2+ behaviour.
            int era = 1;
            if (FactionEconomy.TryGetBank(em, faction, out var bank)
                && em.HasComponent<FactionEra>(bank))
                era = em.GetComponentData<FactionEra>(bank).Value;
            if (era < 2) return;

            // Throttle (~20 s per faction). The FIRST sweep is offset by
            // faction (2026-09-25), so eight brains do not all run their
            // sweep in the same second for the rest of the match.
            if (!_nextResearchSweep.ContainsKey((int)faction))
            {
                _nextResearchSweep[(int)faction] =
                    now + Cfg.researchSweepInterval * (((int)faction & 7) / 8f);
                return;
            }
            if (_nextResearchSweep.TryGetValue((int)faction, out float next) && now < next)
                return;
            // SURPLUS (2026-10-04, Game_AI.md 5e): an overflowing bank sweeps
            // more often and does not wait behind the authored ladder.
            bool overflowing = AIBudget.BankOverflowing(em, faction);
            bool veilstoneHeld = overflowing && AIBudget.IsMilitaryShort(faction, AIBudget.ResVeilstone);
            _nextResearchSweep[(int)faction] = now + (overflowing && Cfg.surplusResearchSweepInterval > 0f
                ? Cfg.surplusResearchSweepInterval : Cfg.researchSweepInterval);

            // Ladder priority: while the authored economy ladder still has an
            // affordable unresearched step, it keeps the wallet (era 2 only —
            // from era 3 the sweep runs regardless, and so does a surplus).
            if (!overflowing && era < 3 && LadderHasAffordableStep(em, faction)) return;

            // Pivotal savings hold: the sweep is a steady discretionary
            // drain (a tech every ~20 s) — it waits while the faction saves
            // toward a capital unique. RESOURCE-AWARE (2026-10-03): tested
            // per tech below, against that tech's cost, so a save short only
            // on veilstone still lets supplies/iron research through.

            var research = FactionResearchState.Instance;
            byte culture = CultureConfig.GetCompletedCulture(em, faction);

            // Walk every owned research-capable building (a ProductionQueueItem
            // buffer is the research-host marker).
            // HOST ORDER (2026-10-04, Game_AI.md 5e): the buildings
            // that train a unit the composition plan has a share for (their
            // techs improve the army being built), then the rest. Within a
            // tier the query order, as before.
            var q = QC_BuildingTagFactionTagResearchQueueItem.Get(em, QT_BuildingTagFactionTagResearchQueueItem);
            using var hosts = q.ToEntityArray(Allocator.Temp);
            using var hostFacs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            var plan = culture == Cultures.Alanthor ? GetArmyPlan(em, faction) : null;
            if (!AIPacing.ResearchTurn(em, faction)) return;   // Game_AI.md § 2a
            for (int tier = 0; tier < SweepHostTiers; tier++)
            for (int i = 0; i < hosts.Length; i++)
            {
                if (hostFacs[i].Value != faction) continue;
                var building = hosts[i];
                if (SweepHostTier(em, building, plan) != tier) continue;
                if (em.HasComponent<UnderConstruction>(building)) continue;
                if (CommandRouter.IsProductionQueueFull(em, building)) continue;

                string buildingId = TheWaningBorder.Entities.BuildingIds.Of(building, em);
                if (string.IsNullOrEmpty(buildingId)) continue;
                if (!TechCatalog.TryGetBuilding(buildingId, out var def)
                    || def == null || def.research == null) continue;

                // Host building level for minBuildingLevel gates (unstamped
                // buildings count as L1 — mirrors the research extractor).
                // The Temple's is the highest adopted sect level (decision 77).
                int level = TheWaningBorder.Entities.ResearchHostLevel.Of(em, building);
                bool isTemple = em.HasComponent<TempleOfRidanTag>(building);

                for (int t = 0; t < def.research.Length; t++)
                {
                    string techId = def.research[t];
                    if (!TechCatalog.TryGetTechnology(techId, out var tech) || tech == null)
                        continue;
                    // The player's Temple shows only what TempleOffer offers
                    // (Age_0.md § Temple of Ridan); the research command
                    // refuses the rest, so the sweep does not try.
                    if (isTemple && !TheWaningBorder.Entities.TempleOffer.OffersResearch(em, faction, techId))
                        continue;
                    if (research != null && research.HasResearched(faction, techId)) continue;
                    if (IsResearchInFlight(em, faction, techId)) continue;
                    if (!TechCatalog.CultureAllows(tech, culture)) continue;
                    if (tech.minBuildingLevel > level) continue;
                    if (research != null
                        && !research.MeetsPrerequisites(faction, tech.prerequisites)) continue;

                    if (!AIPacing.ResearchLevelAllowed(em, faction, tech.minBuildingLevel)) continue;

                    // Check-then-issue, mirroring TryResearchTech — the SPEND
                    // lives in ResearchCommandDirect on every peer
                    // (docs/Multiplayer_LAN_Readiness.md).
                    var cost = AICommon.ToCost(tech.cost);
                    if (!AIBudget.CanAffordLeavingSavings(em, faction, cost)) continue;

                    // VEILSTONE-HELD SURPLUS (Game_AI.md 5e): the surplus is
                    // supplies and iron — while the army waits on veilstone a
                    // tech that costs veilstone is not bought from it.
                    if (veilstoneHeld && cost.Veilstone > 0) continue;

                    // PIVOTAL HOLD (2026-08-31): the research sweep is the
                    // third bank drain — it waits its <=MaxHoldSeconds turn
                    // when the tech spends a resource the save is short on.
                    if (TheWaningBorder.AI.AIPivotalReserve.ShouldHold(em, faction, cost)) continue;
                    // Nor may it spend the army's veilstone earmark — the
                    // sweep reaches the 300-680 veilstone techs (masses,
                    // lances, plate) that one Swordsman's worth of income
                    // cannot keep up with (2026-10-03).
                    if (!AIBudget.LeavesMilitaryVeilstone(em, faction, cost)) continue;
                    // ARMY FIRST (2026-10-04, Game_AI.md 5f): the sweep yields
                    // to an army below its target that could spend the money
                    // (AIBudget.ArmyFirstYield).
                    // ...BUT NOT FOR EVER (decision 116): the army never reaches
                    // its target, so the dearer researches (every level 3 one,
                    // Fire Arrows among them) yielded for the whole match. A
                    // research that has yielded for researchArmyFirstMaxWaitSeconds
                    // is bought.
                    {
                        string armyFirst = AIBudget.ArmyFirstYield(em, faction, cost);
                        if (armyFirst != null)
                        {
                            if (_researchYieldEpoch != SimCadence.Epoch)
                            { _researchYieldEpoch = SimCadence.Epoch; _researchYieldSince.Clear(); }
                            var yk = ((int)faction, techId);
                            if (!_researchYieldSince.TryGetValue(yk, out float since))
                                _researchYieldSince[yk] = since = now;
                            if (Cfg.researchArmyFirstMaxWaitSeconds <= 0f
                                || now - since < Cfg.researchArmyFirstMaxWaitSeconds)
                            {
                                AIBudget.NoteArmyFirstYield(faction, "research " + techId, armyFirst);
                                continue;
                            }
                            _researchYieldSince.Remove(yk);
                            AILogger.Log(faction, "RESEARCH",
                                $"{techId} has yielded to the army for {now - since:0}s - bought now");
                        }
                    }

                    AIPacing.NoteResearch(em, faction);
                    TheWaningBorder.Core.Commands.CommandRouter.IssueResearch(
                        em, building, techId,
                        TheWaningBorder.Core.Commands.CommandSource.AI);
                    InvalidateThinkMemo();
                    AILogger.Log(faction, "RESEARCH", $"sweep: {techId} at {buildingId}");
                    if (overflowing) LogSurplus(faction, $"research {techId} at {buildingId}");
                    if (!AIPacing.ResearchTurn(em, faction)) return;
                    break; // one tech per building per sweep
                }
            }
        }

        /// <summary>True while the authored economy ladder still has an
        /// unresearched, not-in-flight entry the faction can afford right
        /// now — the signal that the early-game ladder keeps spending
        /// priority over the endgame sweep.</summary>
        private static bool LadderHasAffordableStep(EntityManager em, Faction faction)
        {
            var research = FactionResearchState.Instance;
            var ladder = EconomyLadderFor(em, faction);
            for (int i = 0; i < ladder.Length; i++)
            {
                string techId = ladder[i];
                if (research != null && research.HasResearched(faction, techId)) continue;
                if (IsResearchInFlight(em, faction, techId)) continue;
                if (!TechCatalog.TryGetTechnology(techId, out var def) || def == null) continue;
                if (AIBudget.CanAffordLeavingSavings(em, faction, AICommon.ToCost(def.cost))) return true;
            }
            return false;
        }

        // ─────────────────────────────────────────────────────────────
        // BUDGETED SPEND WRAPPERS (M-A): wallet pre-check, real purchase,
        // spend record. The real bank/CommandRouter path is unchanged.
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// The Advancement allocation is a REAL FLOOR in the bank, not just an
        /// entitlement (2026-08-18, log-proven).
        ///
        /// The three wallets are accounting over ONE shared bank, so a weight
        /// of 0.68 to Advancement meant nothing on its own: an Expert AI
        /// earning 16 supplies/SECOND showed 391 supplies of Advancement
        /// entitlement against an actual bank of 70, because Military and
        /// Economy simply spent the shared pool first. Over five minutes it
        /// earned ~4,800 supplies and banked 70 — its 210-supply Shrine was
        /// never affordable at any instant.
        ///
        /// Now a non-Advancement purchase must leave the bank still covering
        /// what Advancement has been allocated. The weights finally mean what
        /// they say, without pausing the economy: huts and workers keep being
        /// bought out of the surplus above the floor, which is what actually
        /// grows the income that pays for the age-up.
        /// </summary>
        private static bool LeavesAdvancementFloorIntact(EntityManager em, Faction faction,
            AIBudgetCategory cat, Cost cost)
        {
            if (cat == AIBudgetCategory.Advancement) return true;
            int floor = AIBudget.WalletSupplies(faction, AIBudgetCategory.Advancement);
            if (floor <= 0) return true;
            if (!FactionEconomy.TryGetResources(em, faction, out var res)) return true;
            return res.Supplies - cost.Supplies >= floor;
        }

        /// <summary>
        /// Which wallet a build-order purchase is charged to.
        ///
        /// The authored build order used to spend BANK-DIRECT, consulting no
        /// wallet at all (2026-08-18): its `BuildBuilding:Barracks` step
        /// bought a second Barracks out of the shared bank moments after the
        /// maintenance loop had already bought one THROUGH the Military
        /// wallet, and the same step class outspent the age-up all match. That
        /// is why Military and Advancement appeared to share a wallet — the
        /// build order was outside the budget entirely, so its purchases came
        /// out of everybody's money.
        /// </summary>
        private static AIBudgetCategory CategoryForBuilding(string buildingId)
        {
            if (BuildingFactory.IsChoiceBuilding(buildingId)) return AIBudgetCategory.Advancement;
            switch (buildingId)
            {
                case "Barracks":
                case "ArcheryRange":
                case "Alanthor_SiegeYard":
                case "Feraldis_SiegeYard":
                case "Runai_SiegeWorkshop":
                case "Alanthor_Tower":
                case "Feraldis_Tower":
                case "Alanthor_RoyalStable":
                    return AIBudgetCategory.Military;
                default:
                    return AIBudgetCategory.EconomyExpansion;
            }
        }


        private static bool TryTrainUnitBudgeted(EntityManager em, Faction faction,
            string unitId, AIBudgetCategory cat)
            => TryTrainUnitBudgeted(em, faction, unitId, cat, out _);

        /// <summary>As above, reporting WHICH gate refused. The budget window
        /// is a distinct answer from the training pre-flight's -- "the faction
        /// is rich but this category's share is spent" and "there is no
        /// trainer" call for opposite fixes, and the army-floor log could not
        /// tell them apart (2026-09-12).</summary>
        private static bool TryTrainUnitBudgeted(EntityManager em, Faction faction,
            string unitId, AIBudgetCategory cat, out string blockReason)
        {
            bool ok = TryTrainUnitBudgetedStandIn(em, faction, unitId, cat, out blockReason);
            if (ok && cat == AIBudgetCategory.Military) NoteUnitOrdered(faction);   // the rate governor
            return ok;
        }

        private static bool TryTrainUnitBudgetedStandIn(EntityManager em, Faction faction,
            string unitId, AIBudgetCategory cat, out string blockReason)
        {
            if (TryTrainUnitBudgetedOnce(em, faction, unitId, cat, out blockReason)) return true;

            // A UNIT THE MONEY CANNOT PAY FOR ALWAYS HAS A STAND-IN OF ITS OWN
            // TYPE (decision 81, 2026-11-19, developer: "Make sure that if a
            // unit can't be trained due to lack of resources, it always has a
            // fallback of the same unit type"). Every AI military order comes
            // through here, so every path obeys it: the unit's own line steps
            // down its fallback chain (compositionRoles fallbackUnitId: Swordsman
            // -> Spearman, Crossbowman / Longbowman -> Archer, Cataphract ->
            // Outrider, Trebuchet / Catapult -> Battering Ram) until one can be
            // paid for. Each line's last unit costs no veilstone. A stand-in
            // passes the basics cap: it fills the role's place, not the basics'.
            // A refusal that is not money (queue, trainer, population) ends it:
            // the stand-ins share their trainer, so they would be refused too.
            // The 0.0.90 batch is the case: Blue on Highfold, 70,000 supplies,
            // pop 191/300 and none of its 11 trainers working while the plan
            // asked for Crossbowmen and Trebuchets it had no veilstone for.
            if (cat != AIBudgetCategory.Military || !IsMoneyRefusalForUnit(blockReason)) return false;
            string firstBlock = blockReason;
            string standIn = unitId;
            const int MaxLineDepth = 4;   // loop bound, not tuning
            for (int d = 0; d < MaxLineDepth; d++)
            {
                standIn = LineFallbackOf(standIn);
                if (standIn == null) break;
                bool ok;
                string why;
                _trainingStandIn = true;
                _standInFor = unitId;
                try { ok = TryTrainUnitBudgetedOnce(em, faction, standIn, cat, out why); }
                finally { _trainingStandIn = false; _standInFor = null; }
                if (ok)
                {
                    blockReason = null;
                    string pair = unitId + ">" + standIn;
                    if (!_lastStandIn.TryGetValue(faction, out string prev) || prev != pair)
                    {
                        _lastStandIn[faction] = pair;
                        AILogger.Log(faction, "MILITARY",
                            $"{unitId} unaffordable ({firstBlock}) — {standIn} stands in, same line " +
                            "(repeats suppressed until the pair changes)");
                    }
                    return true;
                }
                if (!IsMoneyRefusalForUnit(why)) break;
            }
            blockReason = firstBlock;
            return false;
        }

        /// <summary>True while TryTrainUnitBudgeted trains a same-line stand-in
        /// (decision 81): the basics cap lets it through.</summary>
        private static bool _trainingStandIn;

        /// <summary>The role unit the current stand-in replaces. The army
        /// plan counts the order against that role for the rest of the think
        /// (NoteArmyPlanTrained), so the next picks move on to the other roles
        /// instead of every order becoming the same stand-in.</summary>
        private static string _standInFor;

        private static readonly System.Collections.Generic.Dictionary<Faction, string> _lastStandIn
            = new System.Collections.Generic.Dictionary<Faction, string>();

        /// <summary>A refusal for lack of resources (the category's budget, the
        /// bank, a savings hold, or King Lexor's veilstone) — the refusals a
        /// cheaper unit of the same line can get past.</summary>
        private static bool IsMoneyRefusalForUnit(string why)
            => why != null
               && (why.StartsWith(AIBudgetCategory.Military + " budget short")
                   || why == "bank short"
                   || why.StartsWith("pivotal hold")
                   || why == "veilstone saved for King Lexor");

        /// <summary>The unit that stands in for <paramref name="unitId"/> when it
        /// cannot be paid for: its compositionRoles fallback, only inside its
        /// own line (infantry, ranged, cavalry, siege). Null at the line's end.</summary>
        private static string LineFallbackOf(string unitId)
        {
            var rows = Cfg.compositionRoles;
            if (rows == null || string.IsNullOrEmpty(unitId)) return null;
            for (int r = 0; r < rows.Length; r++)
            {
                if (rows[r] == null || rows[r].unitId != unitId) continue;
                string fb = rows[r].fallbackUnitId;
                if (string.IsNullOrEmpty(fb) || fb == unitId) return null;
                return RoleClassOf(fb) == RoleClassOf(unitId) ? fb : null;
            }
            return null;
        }

        private static bool TryTrainUnitBudgetedOnce(EntityManager em, Faction faction,
            string unitId, AIBudgetCategory cat, out string blockReason)
        {
            blockReason = null;
            if (!TechCatalog.TryGetUnit(unitId, out var def) || def == null)
            { blockReason = "no catalog def for " + unitId; return false; }
            var cost = AICommon.ToCost(def.cost);
            // A combat unit the army needs (ArmyEssential) — or any combat
            // unit on an armyBeforeSaves tier — ignores the lump-sum
            // reservation; it still has to fit the bank.
            bool honour = !(cat == AIBudgetCategory.Military && ArmyOutranksSaves(faction));
            if (!AIBudget.TryAfford(faction, cat, cost, 0f, honour))
            {
                blockReason = $"{cat} budget short for {unitId}";
                // RECORD THE REFUSAL (2026-10-03, the AI silent-failure
                // pattern): the composition picker passes this unit over
                // while the bank cannot pay for it, and the brain learns
                // WHICH resource the army is short of (AIBudget readers:
                // walls yield, claims favour outcrops).
                if (cat == AIBudgetCategory.Military)
                {
                    RecordUnaffordable(faction, unitId);
                    AIBudget.NoteMilitaryShort(em, faction, cost);
                }
                return false;
            }
            if (!TryTrainUnitWithReason(em, faction, unitId, out blockReason)) return false;
            AIBudget.RecordSpend(faction, cat, cost);
            return true;
        }

        /// <summary>Ticks a capital unique has been blocked, per
        /// faction — drives the throttled block log below.</summary>
        private static readonly System.Collections.Generic.Dictionary<Faction, int> _uniqueBlockTicks
            = new System.Collections.Generic.Dictionary<Faction, int>();

        /// <summary>Train a capital pivotal unique (Ledger / King
        /// Lexor). Deliberately NOT budget-windowed: a 600-supply one-off
        /// starves inside the Advancement window's weighted share, and the
        /// HeroTrainLimit caller-side gate already makes this a one-time
        /// spend. Every silent pre-flight failure surfaces in the log about
        /// once a minute with its reason (2026-08-11: the hero never
        /// trained and the log could not say why).</summary>
        private static void TryTrainPivotalUnique(EntityManager em, Faction faction, string unitId)
        {
            if (TryTrainUnitWithReason(em, faction, unitId, out string reason))
            {
                _uniqueBlockTicks.Remove(faction);
                AIPivotalReserve.Clear(faction, unitId);
                // A capital unique is army spending: it pays out of the
                // army's veilstone earmark first.
                if (TechCatalog.TryGetUnit(unitId, out var paid) && paid != null)
                    AIBudget.DebitMilitaryVeilstone(faction, AICommon.ToCost(paid.cost).Veilstone);
                AILogger.Log(faction, "MILITARY", $"Capital: queued {unitId}");
                return;
            }

            // Bank short — reserve the cost so the discretionary spenders
            // stop eating the lump sum (see AIPivotalReserve).
            if (reason == "bank short"
                && TechCatalog.TryGetUnit(unitId, out var def) && def != null)
            {
                AIPivotalReserve.Set(faction, unitId, AICommon.ToCost(def.cost));
            }

            _uniqueBlockTicks.TryGetValue(faction, out int ticks);
            if (++ticks >= 30)
            {
                ticks = 0;
                AILogger.Log(faction, "MILITARY",
                    $"Capital: {unitId} blocked ~1 min ({reason})");
            }
            _uniqueBlockTicks[faction] = ticks;
        }

        private bool TryBuildBuildingBudgeted(EntityManager em, Faction faction,
            string buildingId, AIBudgetCategory cat, bool honourReservation = true)
            => TryBuildBuildingBudgeted(em, faction, buildingId, cat, honourReservation, out _);

        /// <summary>As above, reporting why it refused ("wallet short" or
        /// the placement reason) — so a caller that logs the cause never has
        /// to re-run the site search to learn it.</summary>
        private bool TryBuildBuildingBudgeted(EntityManager em, Faction faction,
            string buildingId, AIBudgetCategory cat, bool honourReservation, out string reason)
        {
            reason = null;
            if (!TechCatalog.TryGetBuilding(buildingId, out var def) || def == null)
            { reason = "no catalog def"; return false; }
            var cost = AICommon.ToCost(def.cost);

            // THE FIRST BUILDING OF A LINE IS A SAVINGS GOAL (2026-11-14,
            // Game_AI.md § 6ab.2). The first Archery Range, Royal Stable and
            // Siege Yard are asked for HERE, by the goal list - the home floor
            // (DevelopHomeProduction) sits behind the home's resource and tower
            // steps and only ever placed the second of each. They were refused
            // "wallet short" behind every soldier, then held as "extra"
            // production until the Barracks was saturated: the first Range
            // stood at minute 13. A line with no building yet has its price
            // held back (unit purchases included) and is bought straight from
            // the bank the moment the bank covers it.
            int firstLine = FirstOfLine(em, faction, buildingId);
            if (firstLine < 0 && AIPivotalReserve.Has(faction, FirstTrainerReserveKey)
                && !AnyLineUnstarted(em, faction))
                AIPivotalReserve.Clear(faction, FirstTrainerReserveKey);
            if (firstLine > 0)
            {
                if (!AIBudget.CanAffordLeavingSavings(em, faction, cost))
                {
                    AIPivotalReserve.Set(faction, FirstTrainerReserveKey, cost, strict: true);
                    reason = "bank short (saving for the line's first trainer)";
                    return false;
                }
                AIPivotalReserve.Clear(faction, FirstTrainerReserveKey);
                bool placedFirst;
                _firstTrainerPass = true;
                try { placedFirst = TryBuildBuildingWithReason(em, faction, buildingId, out reason); }
                finally { _firstTrainerPass = false; }
                if (placedFirst)
                {
                    AIBudget.RecordSpend(faction, cat, cost);
                    AILogger.Log(faction, "PRODUCTION", $"first {buildingId}: bought from the bank ahead of the wallet");
                }
                return placedFirst;
            }

            if (!AIBudget.TryAfford(faction, cat, cost,
                    TheWaningBorder.Core.SimClock.Now, honourReservation))
            { reason = "wallet short"; return false; }
            if (!TryBuildBuildingWithReason(em, faction, buildingId, out reason)) return false;
            AIBudget.RecordSpend(faction, cat, cost);
            return true;
        }

        /// <summary>True only while the first building of a line is placed -
        /// ProductionGate lets it through (it is not "extra" production).</summary>
        private bool _firstTrainerPass;

        /// <summary>The line index (1 Range, 2 Stable, 3 Siege Yard) when this
        /// is a trainer the aged-up Alanthor faction has none of, built or
        /// rising; -1 otherwise. The Barracks (line 0) is the opening's.</summary>
        private static int FirstOfLine(EntityManager em, Faction faction, string buildingId)
        {
            for (int l = 1; l < LostTrainerLines.Length; l++)
            {
                if (LostTrainerLines[l] != buildingId) continue;
                if (CultureConfig.GetCompletedCulture(em, faction) != Cultures.Alanthor || !HasAgedUp(em, faction)) return -1;
                return CountLine(em, faction, l) == 0 ? l : -1;
            }
            return -1;
        }

        private static bool AnyLineUnstarted(EntityManager em, Faction faction)
        {
            for (int l = 1; l < LostTrainerLines.Length; l++)
                if (CountLine(em, faction, l) == 0) return true;
            return false;
        }

        private static bool TryResearchTechBudgetedWithReason(EntityManager em, Faction faction,
            string techId, AIBudgetCategory cat, out string blockReason)
        {
            blockReason = null;
            if (!TechCatalog.TryGetTechnology(techId, out var def) || def == null)
            { blockReason = "no catalog def"; return false; }
            var cost = AICommon.ToCost(def.cost);
            if (!AIBudget.TryAfford(faction, cat, cost))
            { blockReason = $"{cat} wallet short"; return false; }
            if (!TryResearchTechWithReason(em, faction, techId, out blockReason)) return false;
            AIBudget.RecordSpend(faction, cat, cost);
            return true;
        }

        /// <summary>True while any of this faction's buildings already holds
        /// <paramref name="techId"/> in its research queue — the guard that
        /// stops the ladder re-buying an in-flight tech every tick.</summary>
        private static bool IsResearchInFlight(EntityManager em, Faction faction, string techId)
        {
            var key = new FixedString64Bytes(techId);   // no ToString per slot
            var q = QC_FactionTagResearchQueueItem.Get(em, QT_FactionTagResearchQueueItem);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                var buf = em.GetBuffer<ProductionQueueItem>(ents[i]);
                for (int j = 0; j < buf.Length; j++)
                {
                    // The buffer carries level-ups too now; only a research
                    // item can BE this tech.
                    if (buf[j].Kind != ProductionKind.Research) continue;
                    if (buf[j].Id == key) return true;
                }
            }
            return false;
        }
    }
}
