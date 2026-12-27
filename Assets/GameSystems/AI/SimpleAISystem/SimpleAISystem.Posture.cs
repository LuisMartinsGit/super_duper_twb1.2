// SimpleAISystem.Posture.cs
// Posture evaluation and base defence.
// Partial of SimpleAISystem.cs -- split 2026-08-12 for readability.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;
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

        static readonly ComponentType[] QT_BuildingTagFactionTagHealthLastAttackerEntityLocalTransform =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LastAttackerEntity>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_BuildingTagFactionTagHealthLastAttackerEntityLocalTransform;

        static readonly ComponentType[] QT_BuildingTagFactionTagHealth =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_BuildingTagFactionTagHealth;

        static readonly ComponentType[] QT_CanBuildFactionTag =
        {
            ComponentType.ReadOnly<CanBuild>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_CanBuildFactionTag;

        #endregion

        // ─────────────────────────────────────────────────────────────────
        // POSTURE + DEFENSE RESPONSE + RETREAT (M4 / M6)
        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Evaluate and act on the AI's posture each think tick:
        ///   Defend  — ThreatMap spike near the Hall: recall the fielded army,
        ///             dispatch an idle worker to repair damaged buildings.
        ///   Rebuild — army below half its desired size: hold attacks.
        ///   Pressure— army at/above desired size: attack with smaller waves.
        ///   Develop — everything else.
        /// Also runs the M6 retreat check while an attack wave is out.
        /// </summary>
        private readonly System.Collections.Generic.HashSet<int> _guardingRubble
            = new System.Collections.Generic.HashSet<int>();
        private readonly System.Collections.Generic.Dictionary<int, float> _rubbleRecallAt
            = new System.Collections.Generic.Dictionary<int, float>();

        /// <summary>
        /// Decision 69's fall clock is running for this faction: every
        /// keystone (Fortress, Temple, landmark, sect buildings) is down and at
        /// least one lies as rubble.
        /// <paramref name="rubble"/> is the heap to guard (the Fortress's
        /// first).
        /// </summary>
        private bool FallClockRunning(EntityManager em, Faction faction, out float3 rubble)
        {
            rubble = default;
            TheWaningBorder.Entities.KeystoneRubbles.All(em, faction, _fallScratch);
            if (_fallScratch.Count == 0) return false;
            if (TheWaningBorder.Entities.KeystoneRubbles.AnyFinished(em, faction)) return false;
            rubble = _fallScratch[0].pos;
            return true;
        }
        private readonly System.Collections.Generic.List<(string id, float3 pos)> _fallScratch
            = new System.Collections.Generic.List<(string id, float3 pos)>();

        private void EvaluatePosture(EntityManager em, Faction faction,
            ref SimpleAIState aiState, AISettingsSO settings, AISettingsSO.PersonalityBlock personality)
        {
            var prevPosture = aiState.Posture;
            Entity hall = FindFactionBuilding<HallTag>(em, faction);
            if (hall == Entity.Null || !em.HasComponent<LocalTransform>(hall))
            {
                aiState.Posture = AIPosture.Rebuild; // no base: just rebuild
                if (prevPosture != AIPosture.Rebuild)
                    AILogger.Log(faction, "POSTURE",
                        $"{prevPosture} -> Rebuild (no Hall standing)");
                // THE FALL CLOCK RUNS (decision 69: Fortress, Temple and
                // landmark all down): the rebuild is free, so the fight is
                // keeping the Workers and the site alive until one stands.
                // Every army comes home to the rubble — once on entering,
                // again whenever enemies reach it.
                if (FallClockRunning(em, faction, out float3 rubble))
                {
                    int threat = TacticalQuery.EnemyStrengthInRadius(em, faction, rubble, 30f);
                    bool first = _guardingRubble.Add((int)faction);
                    float now = _thinkNow;
                    if (first || (threat > 0 && (!_rubbleRecallAt.TryGetValue((int)faction, out float t) || now >= t)))
                    {
                        _rubbleRecallAt[(int)faction] = now + 15f;
                        AILogger.Log(faction, "POSTURE",
                            $"Fortress fallen: every army guards the rubble at ({rubble.x:0},{rubble.z:0}) (enemy strength {threat})");
                        DisbandAllMissions(faction);
                        DefendBase(em, faction, rubble, settings, includeCurse: true, recallField: true);
                    }
                }
                return;
            }
            _guardingRubble.Remove((int)faction);
            float3 hallPos = em.GetComponentData<LocalTransform>(hall).Position;

            int aliveMil = CountAliveMilitary(em, faction);

            // Defend triggers on enemies PHYSICALLY inside the base (tight
            // 30 u probe around the Hall), not on the ambient threat map —
            // a static border garrison parked 40 u away was keeping factions
            // in Defend permanently, freezing their build orders at every
            // LaunchAttack step (total stagnation). The threat map still
            // drives scout routing and target risk.
            int enemyInBase = TacticalQuery.EnemyStrengthInRadius(em, faction, hallPos, 30f);
            // THE ARMY COMES HOME FOR AN ARMY (decision 68): entering Defend
            // disbands every mission, so it takes defendRecallMinStrength of
            // enemy — a raiding party is the towers', the home guard's and the
            // economy defence's. The 0.0.90 bar was about two soldiers.
            int recallBar = math.max(settings.defendThreatThreshold / 2, Cfg.defendRecallMinStrength);
            if (enemyInBase > recallBar)
            {
                // COMMAND FOLLOW-THROUGH: the recall + repair dispatch fires
                // once on ENTERING Defend, not every think tick — re-issuing
                // attack-moves each tick was resetting units mid-order.
                bool entering = aiState.Posture != AIPosture.Defend;
                aiState.Posture = AIPosture.Defend;
                if (entering)
                {
                    AILogger.Log(faction, "POSTURE",
                        $"{prevPosture} -> Defend (enemy strength {enemyInBase} inside the base ring)");
                    // All hands home: standing missions are void when the
                    // base itself is under attack (the imperative exception
                    // to command follow-through).
                    // …except under the all-in (Game_AI.md § 6n): the home
                    // guard defends, the field army keeps attacking.
                    bool allIn = AllInArmed(faction);
                    if (!allIn) DisbandAllMissions(faction);
                    else AILogger.Log(faction, "ALL-IN",
                        "base under attack — the home guard defends, the army stays in the field");
                    DefendBase(em, faction, hallPos, settings, recallField: !allIn);
                }
                return;
            }

            // OUTLYING BUILDING UNDER ATTACK (2026-07-12: "AI is not
            // assigning defenders — they rely on auto-acquire while the base
            // burns"). The Hall probe above only covers 30 u; a GathererHut
            // or Barracks being razed across the base triggered nothing.
            // A building counts as under attack when it is damaged, its
            // last attacker still exists, and enemy strength is STILL
            // present around it (so long-healed scars don't lock Defend).
            //
            // SCOPED TO THE HOME AREA (2026-09-03). The scan used to cover
            // every building the faction owned, map-wide — so a razed border
            // outpost 400 u away disbanded every mission and recalled a
            // 138-unit army from the enemy capital, over and over (Blue
            // entered Defend 35 times in one logged match, flapping every
            // 40-70 s while holding a 135-vs-29 army lead it never used).
            // You do not recall the army for a hut: distant outposts defend
            // themselves with auto-acquire or are lost, which is correct RTS
            // play. The home economy stays fully covered.
            // A REAL ATTACK, NOT A RAIDER (decision 68, 2026-11-16): one soldier
            // hitting a hut put the AI in Defend, disbanded every mission and
            // recalled the army (Red: 38 times in 44 minutes, never one wave).
            // Now the enemy round the building must weigh what the Hall ring
            // asks (recallBar); a smaller raid is the economy defence's
            // (SimpleAISystem.EconomyDefence.cs) and the army stays out.
            if (TryFindAttackedBuilding(em, faction, hallPos,
                    settings.defendRadius * 2.5f, out float3 attackedPos)
                && TacticalQuery.EnemyStrengthInRadius(em, faction, attackedPos, 25f) > recallBar)
            {
                bool entering = aiState.Posture != AIPosture.Defend;
                aiState.Posture = AIPosture.Defend;
                if (entering)
                {
                    AILogger.Log(faction, "POSTURE",
                        $"{prevPosture} -> Defend (building under attack at ({attackedPos.x:0},{attackedPos.z:0}))");
                    // Under the all-in (§ 6n) the field army stays out.
                    bool allIn = AllInArmed(faction);
                    if (!allIn) DisbandAllMissions(faction);
                    // Rally at the ATTACKED building, not the Hall — the
                    // defenders converge on the actual fight.
                    DefendBase(em, faction, attackedPos, settings, includeCurse: true, recallField: !allIn);
                }
                return;
            }

            // (Per-mission retreat lives in UpdateMissions — the old global
            // CheckRetreat pulled EVERY army home when one was outmatched.)

            // REBUILD IS A REAL LOSS (2026-11-10, decision 45). It used to mean
            // "below half the desired army", and the desired army is an
            // aspiration (Expert aims for 300), so every tier spent about half
            // the match in Rebuild without having lost anything. Now the army
            // must ALSO be below half of its own recent peak.
            int peak = TrackArmyPeak(faction, aliveMil);
            if (aiState.DesiredMilitary > 0 && aliveMil < aiState.DesiredMilitary / 2
                && aliveMil * 2 < peak)
            {
                aiState.Posture = AIPosture.Rebuild;
                if (prevPosture != AIPosture.Rebuild)
                    AILogger.Log(faction, "POSTURE",
                        $"{prevPosture} -> Rebuild (army {aliveMil} below half of desired {aiState.DesiredMilitary})");
                return;
            }

            aiState.Posture = aliveMil >= math.max(personality.attackThreshold, aiState.DesiredMilitary)
                ? AIPosture.Pressure
                : AIPosture.Develop;
            if (aiState.Posture != prevPosture)
                AILogger.Log(faction, "POSTURE",
                    $"{prevPosture} -> {aiState.Posture} (army {aliveMil}, desired {aiState.DesiredMilitary})");
        }

        // The army's recent peak, decaying toward the live count by
        // rebuildPeakDecayPerMinute of the gap each minute (decision 45).
        private readonly System.Collections.Generic.Dictionary<int, (float peak, float at)> _armyPeak =
            new System.Collections.Generic.Dictionary<int, (float, float)>();

        private int TrackArmyPeak(Faction faction, int alive)
        {
            float now = TheWaningBorder.Core.SimClock.Now;
            int k = (int)faction;
            if (!_armyPeak.TryGetValue(k, out var s) || now < s.at) s = (alive, now);
            float minutes = (now - s.at) / 60f;
            float peak = s.peak;
            if (peak > alive)
                peak = alive + (peak - alive) * math.pow(math.saturate(1f - Cfg.rebuildPeakDecayPerMinute), minutes);
            peak = math.max(peak, alive);
            _armyPeak[k] = (peak, now);
            return (int)math.round(peak);
        }

        /// <summary>Find a damaged own building whose attacker still exists
        /// AND still has enemy presence nearby — the "outpost under attack"
        /// signal for the defense posture. Deterministic entity-order scan;
        /// returns the first match.</summary>
        private static bool TryFindAttackedBuilding(EntityManager em, Faction faction,
            float3 hallPos, float maxRange, out float3 pos)
        {
            pos = default;
            float maxRangeSq = maxRange * maxRange;
            var bq = QC_BuildingTagFactionTagHealthLastAttackerEntityLocalTransform.Get(em, QT_BuildingTagFactionTagHealthLastAttackerEntityLocalTransform);
            using var ents = bq.ToEntityArray(Allocator.Temp);
            using var facs = bq.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = bq.ToComponentDataArray<Health>(Allocator.Temp);
            using var atk = bq.ToComponentDataArray<LastAttackerEntity>(Allocator.Temp);
            using var xfs = bq.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                // Home-area scope — see the call site.
                float hdx = xfs[i].Position.x - hallPos.x;
                float hdz = xfs[i].Position.z - hallPos.z;
                if (hdx * hdx + hdz * hdz > maxRangeSq) continue;
                if (hps[i].Value <= 0 || hps[i].Value >= hps[i].Max) continue;
                if (atk[i].Value == Entity.Null || !em.Exists(atk[i].Value)) continue;
                // Live fight check: enemies still near the building (a scar
                // from minutes ago must not pin the AI in Defend).
                if (TacticalQuery.EnemyStrengthInRadius(em, faction, xfs[i].Position, 25f) <= 0)
                    continue;
                pos = xfs[i].Position;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Defend response (M4): recall every fielded military unit that is
        /// outside the defend radius back to the Hall (attack-move, so it
        /// fights through), and put an idle worker on the most-damaged
        /// completed building.
        /// </summary>
        // Instance, not static: registering the defence as a mission needs
        // the per-faction mission list, which is instance state.
        /// <param name="includeCurse">True when the defence answers a building
        /// under attack: the attacker may be the curse, and a curse raid used
        /// to enter Defend, disband every mission and dispatch NO defender
        /// (the threat search skipped Border units) — Blue lost 13 huts that
        /// way (2026-10-05, Game_AI.md § 5i). The Hall-ring entry keeps the
        /// old rule: curse units idling near home are not an assault.</param>
        /// <param name="recallField">False under the all-in (Game_AI.md § 6n):
        /// units away from home — and any still serving a mission — are left
        /// where they are; only those at home defend.</param>
        private void DefendBase(EntityManager em, Faction faction, float3 hallPos, AISettingsSO settings,
            bool includeCurse = false, bool recallField = true)
        {
            float defendRadiusSq = settings.defendRadius * settings.defendRadius;

            // The actual threat: nearest ENEMY unit inside the defend ring.
            // (2026-08-04 playtest: "AI was under attack and had defenders,
            // but it didn't use them" — home units got no order and stood on
            // auto-aggro while archers picked the base apart from range.)
            var q = QC_UnitTagFactionTagLocalTransform.Get(em, QT_UnitTagFactionTagLocalTransform);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var tags = q.ToComponentDataArray<UnitTag>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            bool threatFound = false;
            float threatD2 = defendRadiusSq;
            float3 threatPos = hallPos;
            // The intruder itself, not just where it stands: UpdateMissions
            // reads a null Target as "objective destroyed" and disbands the
            // mission on its next tick, so a defence with no Target would be
            // dissolved before it fought anything.
            Entity threatEnt = Entity.Null;
            for (int i = 0; i < ents.Length; i++)
            {
                // Allies do not count as a threat near the Hall; the curse is
                // excluded here as before. docs/Design/Teams.md
                if (!Alliances.AreHostile(faction, facs[i].Value)
                    || (facs[i].Value == Faction.Border && !includeCurse)) continue;
                float dx = xfs[i].Position.x - hallPos.x;
                float dz = xfs[i].Position.z - hallPos.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < threatD2)
                {
                    threatD2 = d2; threatPos = xfs[i].Position;
                    threatEnt = ents[i]; threatFound = true;
                }
            }

            // HOME DEFENCE IS AN ARMY TOO.
            //
            // Both loops below used to hand out one attack-move PER UNIT, and
            // Defend disbands every mission on entry — so the moment the AI was
            // attacked at home it stopped having armies at all and fought the
            // defence as N independent units, each walking to its own nearest
            // enemy. That is the same defect the tactical layer exists to fix,
            // on the one occasion the AI can least afford it.
            //
            // Collect instead, then dispatch each group as one body, and
            // register the defenders as a mission so SimpleAISystem.Tactics
            // concentrates them like any other army.
            var recalled = new System.Collections.Generic.List<Entity>();
            var defenders = new System.Collections.Generic.List<Entity>();

            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                if (!IsCombatClass(tags[i].Class)) continue;
                // Ritualists are never recalled. This recall is unconditional
                // — no busy/committed check at all — so it was the harshest of
                // the draft sites: a Corruptor or Scholar part-way through the
                // walk to a well got dragged home the instant the brain
                // flipped to Defend, and the endgame system re-dispatched it
                // 5 s later. Defending the base must not cost you the verb.
                if (IsVerbUnit(em, ents[i])) continue;
                // Already answering an attack on the economy: it has its own
                // fight (SimpleAISystem.EconomyDefence.cs).
                if (IsEconResponder(ents[i])) continue;
                // Manning a wall or walking into a tower (Game_AI.md § 6s):
                // the post IS its part of the defence.
                if (IsWallPosted(ents[i])) continue;
                float dx = xfs[i].Position.x - hallPos.x;
                float dz = xfs[i].Position.z - hallPos.z;
                bool home = dx * dx + dz * dz <= defendRadiusSq;

                if (!home)
                {
                    // Fielded army: recall toward the base, as a body.
                    if (recallField) recalled.Add(ents[i]);
                    continue;
                }
                // Under the all-in a mission member passing home keeps its mission.
                if (!recallField && IsEnrolledInMission(faction, ents[i])) continue;

                // HOME defenders ENGAGE the intruder — but never yank a unit
                // already fighting (Target set) or already ordered.
                if (!threatFound) continue;
                Entity e = ents[i];
                if (em.HasComponent<Target>(e)
                    && em.GetComponentData<Target>(e).Value != Entity.Null) continue;
                if (TransientState.Active<AttackMoveTag>(em, e)) continue;
                if (TransientState.Active<AttackCommand>(em, e)) continue;
                if (TransientState.Active<UserMoveOrder>(em, e)) continue;
                defenders.Add(e);
            }

            if (recalled.Count > 0)
                CommandRouter.IssueFormationAttackMove(
                    em, recalled, hallPos, FormationShape.Box, CommandSource.AI);

            if (threatFound && defenders.Count > 0)
            {
                CommandRouter.IssueFormationAttackMove(
                    em, defenders, threatPos, FormationShape.Box, CommandSource.AI);

                // Register the defence as a mission so the tactical layer picks
                // ONE priority target for it and keeps it together, instead of
                // every defender chasing whatever is nearest to itself.
                // Everything already home counts: the recalled units join on
                // arrival, through the same reinforcement path a wave uses.
                var defence = new Mission
                {
                    Type = MissionType.Attack,
                    Phase = MissionPhase.Direct,
                    Target = threatEnt,
                    TargetPos = threatPos,
                    StagePos = hallPos,
                    StartTime = TheWaningBorder.Core.SimClock.Now,
                };
                defence.Members.AddRange(defenders);
                MissionsFor(faction).Add(defence);
            }

            // Repair: most-damaged completed building gets one idle worker.
            Entity worst = Entity.Null;
            float worstFrac = 0.85f; // only bother below 85% HP
            var bq = QC_BuildingTagFactionTagHealth.Get(em, QT_BuildingTagFactionTagHealth);
            using var bEnts = bq.ToEntityArray(Allocator.Temp);
            using var bFacs = bq.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var bHps = bq.ToComponentDataArray<Health>(Allocator.Temp);
            for (int i = 0; i < bEnts.Length; i++)
            {
                if (bFacs[i].Value != faction) continue;
                if (bHps[i].Max <= 0 || bHps[i].Value <= 0) continue;
                if (em.HasComponent<UnderConstruction>(bEnts[i])) continue;
                float frac = bHps[i].Value / (float)bHps[i].Max;
                if (frac < worstFrac && !TheWaningBorder.Sects.FeraldisWards.RepairBarred(em, bEnts[i])) { worstFrac = frac; worst = bEnts[i]; }
            }
            if (worst == Entity.Null) return;

            var cq = QC_CanBuildFactionTag.Get(em, QT_CanBuildFactionTag);
            using var cEnts = cq.ToEntityArray(Allocator.Temp);
            using var cFacs = cq.ToComponentDataArray<FactionTag>(Allocator.Temp);
            for (int i = 0; i < cEnts.Length; i++)
            {
                if (cFacs[i].Value != faction) continue;
                if (AICommon.IsCommittedWorker(em, cEnts[i])) continue; // building/repairing already
                CommandRouter.IssueRepair(em, cEnts[i], worst, CommandSource.AI);
                break;
            }
        }

        // ─────────────────────────────────────────────────────────────────
        // THE WALL GUARD (2026-10-07, developer: "Turtle defends its walls
        // with the army"; docs/Design/Game_AI.md § 3b). A personality with a
        // wallGuardShare posts that share of its idle standing army just
        // inside the home ring's gates — the ring's built gate links — so the
        // army meets an attacker at the wall rather than at the Fortress.
        // Round-robin over the gates in plan order, units by entity index,
        // so the same unit keeps the same post; only a unit farther than
        // wallGuardArriveMeters from its post is ordered (an attack-move, so
        // it fights what it meets). Defend posture owns the army and skips
        // it; posted units stay draftable by the next wave.
        // ─────────────────────────────────────────────────────────────────

        private readonly System.Collections.Generic.Dictionary<int, float> _nextWallGuard
            = new System.Collections.Generic.Dictionary<int, float>();
        private int _wallGuardEpoch = -1;
        private readonly System.Collections.Generic.List<float3> _guardPosts
            = new System.Collections.Generic.List<float3>();
        private readonly System.Collections.Generic.List<Entity> _guardIdle
            = new System.Collections.Generic.List<Entity>();
        private readonly System.Collections.Generic.List<Entity> _guardGroup
            = new System.Collections.Generic.List<Entity>();

        private void TickWallGuard(EntityManager em, Entity brainEntity, Faction faction,
            in SimpleAIState aiState, AISettingsSO.PersonalityBlock personality, float now)
        {
            if (personality == null || personality.wallGuardShare <= 0f) return;
            if (aiState.Posture == AIPosture.Defend) return;
            // THE ALL-IN (Game_AI.md § 6n): no gate posts — the idle army is
            // the wave's (posted units were always draftable; this stops the
            // posting order pulling them back to the ring between waves).
            if (AllInArmed(faction)) return;
            if (_wallGuardEpoch != SimCadence.Epoch) { _wallGuardEpoch = SimCadence.Epoch; _nextWallGuard.Clear(); }
            int fk = (int)faction;
            if (_nextWallGuard.TryGetValue(fk, out float at) && now < at) return;
            _nextWallGuard[fk] = now + math.max(1f, Cfg.wallGuardIntervalSeconds);

            if (!em.HasComponent<AIWallPlan>(brainEntity) || !em.HasBuffer<AIWallPlanSlot>(brainEntity)) return;
            var buf = em.GetBuffer<AIWallPlanSlot>(brainEntity, true);
            if (buf.Length < 3) return;

            // The home ring is chain 0's (AIWallPlanner.CollectWallTerritories
            // lists the home first); its centre is the inward reference.
            byte home = buf[0].Chain;
            float3 centre = float3.zero;
            int ringSlots = 0;
            for (int i = 0; i < buf.Length; i++)
                if (buf[i].Chain == home) { centre += buf[i].Position; ringSlots++; }
            if (ringSlots < 3) return;
            centre /= ringSlots;

            _guardPosts.Clear();
            for (int i = 0; i < buf.Length; i++)
            {
                var s = buf[i];
                if (s.Chain != home || (s.Flags & AIWallPlanner.FlagGateAfter) == 0) continue;
                if ((s.Flags & (AIWallPlanner.FlagDead | AIWallPlanner.FlagHubBuilt)) != AIWallPlanner.FlagHubBuilt) continue;
                int j = -1;
                for (int k = i + 1; k < buf.Length && j < 0; k++)
                    if (buf[k].Chain == home && (buf[k].Flags & AIWallPlanner.FlagDead) == 0) j = k;
                for (int k = 0; k < i && j < 0; k++)
                    if (buf[k].Chain == home && (buf[k].Flags & AIWallPlanner.FlagDead) == 0) j = k;
                if (j < 0 || (buf[j].Flags & AIWallPlanner.FlagHubBuilt) == 0) continue;
                float3 mid = (s.Position + buf[j].Position) * 0.5f;
                float3 inward = centre - mid; inward.y = 0f;
                float len = math.length(inward);
                float3 post = len > 1e-3f
                    ? mid + inward / len * math.min(len, math.max(0f, Cfg.wallGuardInsetMeters))
                    : mid;
                post.y = TerrainUtility.GetHeight(post.x, post.z);
                _guardPosts.Add(post);
            }
            if (_guardPosts.Count == 0) return;

            // The idle standing army: not on a mission, not holding a claim or
            // answering an economy raid, not fighting, not under a player's order.
            var enrolled = _scratchEnrolled;   // pooled, cleared per use
            enrolled.Clear();
            foreach (var m in MissionsFor(faction))
                foreach (var member in m.Members)
                    enrolled.Add(member);
            _guardIdle.Clear();
            var roster = OwnCombatRoster(em, faction);
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    Entity e = roster.E[i];
                    if (roster.UnderConstruction(i) || roster.Verb(i)) continue;
                    if (IsClaimSquadMember(e) || roster.NoControl(i)) continue;
                    if (enrolled.Contains(e)) continue;
                    if (TransientState.Active<AttackCommand>(em, e)) continue;
                    if (TransientState.Active<UserMoveOrder>(em, e)) continue;
                    _guardIdle.Add(e);
                }
            }
            if (_guardIdle.Count == 0) return;
            _guardIdle.Sort((a, b) => a.Index.CompareTo(b.Index));
            int posted = math.min(_guardIdle.Count,
                (int)math.ceil(_guardIdle.Count * math.saturate(personality.wallGuardShare)));

            float arrive2 = Cfg.wallGuardArriveMeters * Cfg.wallGuardArriveMeters;
            int ordered = 0;
            for (int p = 0; p < _guardPosts.Count; p++)
            {
                _guardGroup.Clear();
                for (int k = p; k < posted; k += _guardPosts.Count)
                {
                    var u = _guardIdle[k];
                    if (em.HasComponent<LocalTransform>(u)
                        && math.distancesq(em.GetComponentData<LocalTransform>(u).Position.xz, _guardPosts[p].xz) <= arrive2)
                        continue;
                    _guardGroup.Add(u);
                }
                if (_guardGroup.Count == 0) continue;
                AICommon.IssueGroupOrder(em, _guardGroup, _guardPosts[p], attackMove: true);
                ordered += _guardGroup.Count;
            }
            if (ordered > 0)
                AILogger.Log(faction, "POSTURE",
                    $"WALL GUARD: {ordered} unit(s) to the ring's {_guardPosts.Count} gate(s) " +
                    $"({posted} of {_guardIdle.Count} idle posted)");
        }
    }
}
