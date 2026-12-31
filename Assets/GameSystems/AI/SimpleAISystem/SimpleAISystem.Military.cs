// SimpleAISystem.Military.cs
// Army missions, attack waves, reinforcement and corrupted-patch reclaim.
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

        static readonly ComponentType[] QT_BuildingTagFactionTagLocalTransform =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_BuildingTagFactionTagLocalTransform;

        static readonly ComponentType[] QT_UnitTagFactionTagLocalTransform =
        {
            ComponentType.ReadOnly<UnitTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_UnitTagFactionTagLocalTransform;

        static readonly ComponentType[] QT_SmallNodeTagLocalTransformHealth =
        {
            ComponentType.ReadOnly<SmallNodeTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_SmallNodeTagLocalTransformHealth;

        /// <summary>Buildings that shoot — the stage point keeps out of their
        /// range (OpenStageToward, 2026-11-18).</summary>
        static readonly ComponentType[] QT_BuildingGuns =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<BuildingRangedAttack>(),
        };
        static CachedEntityQuery QC_BuildingGuns;

        #endregion

        // ─────────────────────────────────────────────────────────────────
        // ARMY MISSIONS (AoE4-style encounters)
        //
        // Military is organized into persistent missions instead of a single
        // fire-and-forget blob: each mission owns its members, its objective,
        // and its own lifecycle (success -> regroup home; outmatched ->
        // retreat just that army; timeout -> disband). A small fast RAID
        // party harasses the enemy economy while the main ATTACK army pushes
        // the scored objective — mirroring the army/encounter structure of
        // the Relic-lineage RTS AIs (CoH / AoE4).
        //
        // Managed state: the AI runs host-only, nothing here replicates;
        // every effect flows out as ordinary unit commands.
        // ─────────────────────────────────────────────────────────────────

        private enum MissionType : byte { Attack, Raid }

        // Attack-mission phases (AoE4-plus: forward staging). Direct missions
        // march straight at the objective; staged missions (Hard+) first form
        // up at a point near the target on the home side, then commit at full
        // strength — fixing AoE4's documented always-rally-at-homebase habit.
        // Mustering (2026-09-07): forming up near home before the march —
        // see musterDistance. Every attack now runs Mustering -> Staging ->
        // Striking; Direct is kept for raids.
        private enum MissionPhase : byte { Direct = 0, Staging = 1, Striking = 2, Mustering = 3 }

        private sealed class Mission
        {
            public MissionType Type;
            /// <summary>The Sanctum territory this wave was sent to take, or -1
            /// (decision 68). Arriving is not enough: the army holds there until
            /// the Sanctum is ours, then leaves its garrison and moves on.</summary>
            public int SanctumTerritory = -1;
            public MissionPhase Phase;
            public Entity Target;
            public float3 TargetPos;
            public float3 StagePos;
            public float3 MusterPos;
            /// <summary>Next time the tactics layer may log an ignored skirmish.</summary>
            public float IgnoreLogAt;
            public float StartTime;
            /// <summary>When the current leg began — muster, stage or strike.
            /// Its own clock, so a long muster does not eat the stage timeout.</summary>
            public float LegStartTime;
            /// <summary>How long this muster may wait for stragglers: the
            /// base wait plus the farthest member's walk to the muster point
            /// (MusterBudget), capped. 0 = the base wait alone.</summary>
            public float MusterWait;
            public float NextRegroupTime;
            /// <summary>Sim time the mission is over if its objective still
            /// stands: launch (or the last chain) + missionTimeoutSeconds +
            /// the march at missionMarchSpeedForTimeout. A flat clock from
            /// launch ran out on a 1024 m map before the army arrived
            /// (2026-10-05: 87 units stood down at 480 s, 0 on the objective).
            /// 0 = the flat clock (missions that never set it).</summary>
            public float Deadline;
            /// <summary>TryBreachWall: where the army last stood and since
            /// when it has not moved, and whether it is on a wall piece.</summary>
            public float3 LastCentroid;
            public float StalledSince;
            /// <summary>Re-paths issued after a stall with no wall to breach (§ 6x).</summary>
            public int Repaths;
            public float LastRepathAt;
            public bool Breaching;
            /// <summary>THROUGH THE BREACH (2026-11-10): the objective the army
            /// had before a wall stopped it. When the breached piece falls the
            /// army resumes it instead of chaining onto the next wall piece.</summary>
            public bool HasResume;
            public Entity ResumeTarget;
            public float3 ResumePos;

            // ── Tactical state (SimpleAISystem.Tactics.cs). ──
            /// <summary>What the whole army is killing right now, so the
            /// tactical layer only re-orders everyone when this CHANGES —
            /// re-issuing every tick resets the chase and the army never
            /// reaches anybody.</summary>
            public Entity Focus;
            /// <summary>True while the army is in contact. The edges matter:
            /// entering is when it stops marching and starts concentrating,
            /// leaving is when it must be put back on the march as one body
            /// rather than left as idle units standing where the fight ended.
            /// </summary>
            public bool Engaged;
            public float NextTacticsTime;
            // THE ENGAGEMENT LEDGER (decision 100, SimpleAISystem.Tactics.cs):
            // health this army has lost and hostile health it has destroyed
            // since the current engagement began, read off the last health
            // seen for every member and every hostile unit in the fight.
            public float LedgerStart, LedgerLost, LedgerDestroyed;
            public readonly System.Collections.Generic.Dictionary<Entity, int> LedgerOwn
                = new System.Collections.Generic.Dictionary<Entity, int>();
            public readonly System.Collections.Generic.Dictionary<Entity, int> LedgerFoe
                = new System.Collections.Generic.Dictionary<Entity, int>();
            /// <summary>Until then the army marches past weak hostiles: it
            /// broke off a fight that was not paying.</summary>
            public float IgnoreFoesUntil;
            public float NextHarassAnswerAt;

            // ── In-fight skills (SimpleAISystem.Tactics.cs, Game_AI.md § 6e). ──
            /// <summary>Fast melee detached to hit the enemy's side / rear.
            /// Empty when no flank is out.</summary>
            public readonly System.Collections.Generic.List<Entity> Flankers
                = new System.Collections.Generic.List<Entity>();
            /// <summary>0 none, 1 swinging round to FlankPoint, 2 striking.</summary>
            public byte FlankPhase;
            public float3 FlankPoint;
            public float FlankStart;
            public float NextFlankTime;
            /// <summary>Falling back to regroup on FallbackPos (a friendly
            /// tower / Fortress, or toward the capital) after reading the
            /// fight as lost; re-engages when the odds turn.</summary>
            public bool FallingBack;
            public float3 FallbackPos;
            public float FallbackStart;
            /// <summary>Times this army has held at its staging ground with
            /// the odds still against it (Game_AI.md § 6h).</summary>
            public int FallbackHolds;
            /// <summary>Retreats this mission has made from its objective;
            /// past fallbackMaxHolds it gives the objective up instead of
            /// re-engaging (TickFallback, 2026-10-28).</summary>
            public int Retreats;            /// <summary>Waypoints round the curse for the current march (§ 6k);
            /// empty = a straight march.</summary>
            public readonly System.Collections.Generic.List<float3> Route
                = new System.Collections.Generic.List<float3>();
            public int RouteIdx;
            public bool RouteAttack;
            /// <summary>The reinforcement stream was pointed at the staging
            /// ground and must be pointed back at the objective.</summary>
            public bool StreamAtStaging;

            // ── Many armies (Game_AI.md § 6f). ──
            /// <summary>The wave this army launched with (0 = none / a lone
            /// army). Sister armies of one group stage, then strike together.</summary>
            public int Group;
            /// <summary>The wave's main body: the one army whose objective
            /// the reinforcement stream (aiState.WaveTarget) follows.</summary>
            public bool Primary;
            /// <summary>A reinforcement column on its way to join an army —
            /// the only kind of mission TryMergeIntoArmy absorbs.</summary>
            public bool Column;
            /// <summary>A column's next look at where the army is now.</summary>
            public float NextFollowTime;
            /// <summary>When this army finished staging and began waiting
            /// for its sisters (0 = not yet).</summary>
            public float ReadyAt;
            /// <summary>The building the siege engines were last ordered onto
            /// by name (AimSiegeAt). Engines are aimed only once the army body
            /// stands at the building (siegeAimArmyRadius); until then they
            /// stay behind the front in the formation's attack-move.</summary>
            public Entity SiegeAimed;

            public readonly System.Collections.Generic.List<Entity> Members
                = new System.Collections.Generic.List<Entity>();
        }

        /// <summary>A ranked income objective (RankIncomeTargets).</summary>
        private struct IncomeTarget
        {
            public Entity Ent;
            public float3 Pos;
            public float Score;
            public string What;
            public Faction Owner;
            /// <summary>An extractor (Gatherer's Hut, Mine, Veilstone Mine) —
            /// where the income is made.</summary>
            public bool Extractor;
        }
        private readonly System.Collections.Generic.List<IncomeTarget> _scratchIncome
            = new System.Collections.Generic.List<IncomeTarget>();
        private int _nextArmyGroup;







        /// <summary>Has this faction ever SEEN this ground? Attack orders
        /// dispatch only at known positions (2026-08-31 directive: armies
        /// were marching on Halls nobody had scouted — the doctrine layers
        /// bypassed the fog-honest intel path). IsRevealed is explored-map
        /// memory, not live vision: knowing where a base IS survives the
        /// scout that found it. Fail-open without a fog manager.</summary>
        private static bool IsKnownGround(Faction faction, float3 pos)
            => AICommon.IsKnownGround(faction, pos);

        /// <summary>
        /// The victim's nearest KNOWN Hall — from OUR sighting buffer, not
        /// the live entity table (2026-08-31 intel-flow directive). The army
        /// marches at what the scouts REPORTED; the report ages, the enemy
        /// moves, the building may be rubble on arrival — that uncertainty
        /// is the game working as intended, and the arrival logic handles
        /// the empty site. Returns the sighting's entity when it still
        /// exists (normal objective) or Null for a location-only march.
        /// </summary>
        private static bool TryNearestHallSighting(EntityManager em, Entity brainEntity,
            Faction victim, float3 origin, out float3 pos, out float age, out Entity ent)
        {
            pos = default; age = 0f; ent = Entity.Null;
            if (brainEntity == Entity.Null
                || !em.HasBuffer<EnemySightingRecord>(brainEntity)) return false;
            var buf = em.GetBuffer<EnemySightingRecord>(brainEntity);
            float bestD2 = float.MaxValue;
            double now = 0;
            bool found = false;
            for (int i = 0; i < buf.Length; i++)
            {
                var s = buf[i];
                if (s.OwnerFaction != victim || s.Category != IntelCategory.Hall) continue;
                float dx = s.Position.x - origin.x, dz = s.Position.z - origin.z;
                float d2 = dx * dx + dz * dz;
                if (d2 >= bestD2) continue;
                bestD2 = d2;
                pos = s.Position;
                age = (float)(TheWaningBorder.Core.SimClock.Now - s.LastSeenTime);
                ent = (s.Enemy != Entity.Null && em.Exists(s.Enemy)) ? s.Enemy : Entity.Null;
                found = true;
            }
            return found;
        }

        /// <summary>
        /// Decision 86: the nearest remembered keystone of <paramref name="victim"/>
        /// — its capital (HallTag), Temple of Ridan, landmark (ChoiceBuildingTag)
        /// or a sect building — from this brain's sightings. Only what was seen.
        /// </summary>
        private static bool TryNearestKeystoneSighting(EntityManager em, Entity brainEntity,
            Faction victim, float3 origin, out float3 pos, out Entity ent, out string what)
        {
            pos = default; ent = Entity.Null; what = null;
            if (brainEntity == Entity.Null || !em.HasBuffer<EnemySightingRecord>(brainEntity)) return false;
            var buf = em.GetBuffer<EnemySightingRecord>(brainEntity);
            float bestD2 = float.MaxValue;
            for (int i = 0; i < buf.Length; i++)
            {
                var s = buf[i];
                if (s.OwnerFaction != victim) continue;
                string kind = null;
                if (s.Category == IntelCategory.Hall) kind = "capital";
                else if (s.Enemy != Entity.Null && em.Exists(s.Enemy))
                {
                    if (em.HasComponent<TempleOfRidanTag>(s.Enemy)) kind = "Temple";
                    else if (em.HasComponent<ChoiceBuildingTag>(s.Enemy)) kind = "landmark";
                    else if (TheWaningBorder.Economy.SectConfig.SectIdForBuilding(TheWaningBorder.Data.BuildCosts.IdFromEntity(em, s.Enemy)) != null) kind = "sect building";
                }
                if (kind == null) continue;
                if (s.Enemy != Entity.Null && em.Exists(s.Enemy) && em.HasComponent<Health>(s.Enemy)
                    && em.GetComponentData<Health>(s.Enemy).Value <= 0) continue;
                float dx = s.Position.x - origin.x, dz = s.Position.z - origin.z;
                float d2 = dx * dx + dz * dz;
                if (d2 >= bestD2) continue;
                bestD2 = d2; pos = s.Position; what = kind;
                ent = s.Enemy != Entity.Null && em.Exists(s.Enemy) ? s.Enemy : Entity.Null;
            }
            return what != null;
        }

        /// <summary>
        /// Decision 90 (developer: "The AI players should know the starting
        /// position of the other players"): the victim's capital at its start
        /// position — start positions are public, shown to everyone in the
        /// lobby — when none of its keystones has been seen.
        /// </summary>
        private static bool TryVictimStartCapital(EntityManager em, Faction faction, Faction victim,
            float3 origin, out float3 pos, out Entity ent, out string what)
        {
            pos = default; what = null;
            ent = FindEnemyStartHall(em, faction, origin, victim);
            if (ent == Entity.Null || !em.HasComponent<LocalTransform>(ent)) { ent = Entity.Null; return false; }
            pos = em.GetComponentData<LocalTransform>(ent).Position;
            what = "capital (its start position)";
            return true;
        }

        /// <summary>
        /// Is <paramref name="f"/> still a player (2026-12-12)? Not eliminated,
        /// and it has its Fortress or any finished keystone - the same test
        /// EliminationSystem applies (decision 69). It used to be "has a
        /// Fortress", so a war ended the moment the victim's Fortress fell
        /// while its Temple or a sect building kept it alive: Red's armies
        /// called Purple "out of the game" four minutes before it fell and
        /// wandered off (developer's match, 2026-12-12).
        /// </summary>
        private static bool InTheGame(EntityManager em, Faction f)
        {
            if (TheWaningBorder.Core.EliminationSystem.IsEliminated(em, f)) return false;
            return FindFactionBuilding<HallTag>(em, f) != Entity.Null
                || TheWaningBorder.Entities.KeystoneRubbles.AnyFinished(em, f);
        }

        /// <summary>
        /// THE KILL (2026-12-12): the tier's largest wave does not apply
        /// against a war victim whose Fortress is down, nor against the prey
        /// of a hunt ("all-in on it"). A Normal faction with 230 soldiers
        /// sent 90 at a time at a beaten enemy and left the rest at home.
        /// </summary>
        private bool WaveCapLifted(EntityManager em, Faction faction)
        {
            if (HuntedPrey(faction, out _)) return true;
            return TryGetWarVictim(em, faction, out var v) && v != faction
                && FindFactionBuilding<HallTag>(em, v) == Entity.Null;
        }

        /// <summary>Board score: territories weigh 8 (they are the economy),
        /// standing military 1. Negative when the faction is out of the game
        /// (<see cref="InTheGame"/>).</summary>
        private static int BoardScore(EntityManager em, Faction f)
        {
            if (!InTheGame(em, f)) return -1;
            return TheWaningBorder.World.Regions.TerritoryOwnership.CountOf(f) * 8
                 + CountAliveMilitary(em, f);
        }

        /// <summary>The hostile faction holding a REAL lead (see
        /// <see cref="LeadMargin"/>), or the caller when nobody does.</summary>
        private static Faction LeadingHostileFaction(EntityManager em, Faction mine)
        {
            Faction best = mine; int bestScore = -1, second = -1;
            for (int i = 0; i < GameSettings.TotalPlayers; i++)
            {
                var f = (Faction)i;
                if (f == mine || !Alliances.AreHostile(mine, f)) continue;
                int score = KnownBoardScore(em, mine, f);   // § 6v: what we have seen
                if (score < 0) continue;
                if (score > bestScore) { second = bestScore; bestScore = score; best = f; }
                else if (score > second) second = score;
            }
            if (bestScore < 0) return mine;
            // My own standing counts toward "second": a leader ahead of every
            // rival but behind ME is my problem to keep, not to attack.
            second = math.max(second, KnownBoardScore(em, mine, mine));
            return bestScore >= Cfg.leadMargin * math.max(1, second) ? best : mine;
        }

        /// <summary>The hostile faction with the LEAST on the board — the
        /// closeout target. Caller when no hostile Hall remains.</summary>
        private static Faction WeakestHostileFaction(EntityManager em, Faction mine)
        {
            Faction worst = mine; int worstScore = int.MaxValue;
            for (int i = 0; i < GameSettings.TotalPlayers; i++)
            {
                var f = (Faction)i;
                if (f == mine || !Alliances.AreHostile(mine, f)) continue;
                int score = KnownBoardScore(em, mine, f);   // § 6v: what we have seen
                if (score < 0 || score >= worstScore) continue;
                worstScore = score;
                worst = f;
            }
            return worst;
        }

        /// <summary>
        /// The enemy's nearest EXPANSION Hall — any Hall that is not their
        /// starting one (lowest NetworkId; ids are sequential from spawn).
        /// Null when they hold no expansion, which is when the home base
        /// becomes the target. The starve-then-storm doctrine's picker.
        /// </summary>
        private static Entity FindNearestExpansionHall(EntityManager em, Faction victim,
            Faction attacker, float3 origin, out float3 pos)
        {
            pos = default;
            var q = QC_HallTagFactionTagLocalTransform.Get(em, QT_HallTagFactionTagLocalTransform);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            // Pass 1: the home Hall is the lowest NetworkId this faction owns.
            long homeNid = long.MaxValue;
            int count = 0;
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != victim) continue;
                count++;
                long nid = em.HasComponent<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(ents[i])
                    ? em.GetComponentData<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(ents[i]).NetworkId
                    : long.MaxValue - 1;
                if (nid < homeNid) homeNid = nid;
            }
            if (count <= 1) return Entity.Null;   // nothing to starve

            // Pass 2: nearest Hall that is NOT home.
            Entity best = Entity.Null;
            float bestD2 = float.MaxValue;
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != victim) continue;
                long nid = em.HasComponent<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(ents[i])
                    ? em.GetComponentData<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(ents[i]).NetworkId
                    : long.MaxValue - 1;
                if (nid == homeNid) continue;
                if (!IsKnownGround(attacker, xfs[i].Position)) continue;
                float dx = xfs[i].Position.x - origin.x;
                float dz = xfs[i].Position.z - origin.z;
                float d2 = dx * dx + dz * dz;
                if (d2 >= bestD2) continue;
                bestD2 = d2;
                best = ents[i];
                pos = xfs[i].Position;
            }
            return best;
        }

        /// <summary>Nearest hostile building to a point, or Null. The chain
        /// target for a won assault — buildings are the lifelines the victory
        /// check counts, so razing them is what ENDS a match.</summary>
        /// <summary>A mission's deadline: the flat missionTimeoutSeconds plus
        /// the march from <paramref name="from"/> to <paramref name="to"/>
        /// at missionMarchSpeedForTimeout (0 = the flat clock).</summary>
        private float DeadlineFor(float now, float3 from, float3 to)
        {
            float t = math.max(1f, Cfg.missionTimeoutSeconds);
            if (Cfg.missionMarchSpeedForTimeout > 0f)
                t += math.distance(from.xz, to.xz) / Cfg.missionMarchSpeedForTimeout;
            return now + t;
        }

        /// <summary>Does <paramref name="owner"/>'s capital stand in territory
        /// <paramref name="r"/>? The AI walls its home territory and only
        /// that (AIWallPlanner.CollectWallTerritories), so this is "walled
        /// ground" for every doctrine that must not march into a wall.</summary>
        private static bool IsWalledGround(EntityManager em, Faction owner, int r)
        {
            if (r == RegionMap.None) return false;
            Entity hall = FindFactionBuilding<HallTag>(em, owner);
            if (hall == Entity.Null || !em.HasComponent<LocalTransform>(hall)) return false;
            var p = em.GetComponentData<LocalTransform>(hall).Position;
            if (RegionMap.RegionAt(p.x, p.z) != r) return false;
            // ...AND A WALL ACTUALLY STANDS THERE (2026-10-05, Game_AI.md 6f).
            // The capital's territory read as walled from the first second,
            // and on Mirror Marches the whole Age 0 economy sits in it — so
            // every early income building was unreachable by rule while the
            // ground was in fact open. Walled means wall pieces of the owner
            // stand in the territory; until they do, its holdings are fair.
            return HasWallPiecesIn(em, owner, r);
        }

        /// <summary>Does <paramref name="owner"/>'s capital stand in territory
        /// <paramref name="r"/> (walled or not)? Its holdings there are the
        /// MAIN BASE, which every doctrine leaves until the surrounding
        /// holdings are gone (2026-10-07, Game_AI.md § 6h).</summary>
        private static bool IsCapitalTerritory(EntityManager em, Faction owner, int r)
        {
            if (r == RegionMap.None) return false;
            Entity hall = FindFactionBuilding<HallTag>(em, owner);
            if (hall == Entity.Null || !em.HasComponent<LocalTransform>(hall)) return false;
            var p = em.GetComponentData<LocalTransform>(hall).Position;
            return RegionMap.RegionAt(p.x, p.z) == r;
        }

        /// <summary>Does <paramref name="owner"/> have any wall piece
        /// (palisade or stone — both carry WallInstanceTag) standing in
        /// territory <paramref name="r"/>?</summary>
        private static bool HasWallPiecesIn(EntityManager em, Faction owner, int r)
        {
            var q = QC_WallPieceFactionHealthXf.Get(em, QT_WallPieceFactionHealthXf);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < facs.Length; i++)
            {
                if (facs[i].Value != owner) continue;
                if (RegionMap.RegionAt(xfs[i].Position.x, xfs[i].Position.z) == r) return true;
            }
            return false;
        }

        /// <summary>
        /// The victim's nearest KNOWN eco or military building on ground
        /// that does not hold its capital (see IsWalledGround), skipping
        /// razed sightings and ground a timed-out mission blacklisted.
        /// </summary>
        private bool TryNearestUnwalledSighting(EntityManager em, Entity brainEntity, Faction faction,
            Faction victim, float3 origin, float now, out float3 pos, out Entity ent, out string what)
        {
            pos = default; ent = Entity.Null; what = null;
            if (!em.HasBuffer<EnemySightingRecord>(brainEntity)) return false;
            var buf = em.GetBuffer<EnemySightingRecord>(brainEntity);
            float bestD2 = float.MaxValue;
            for (int i = 0; i < buf.Length; i++)
            {
                var s = buf[i];
                if (s.OwnerFaction != victim) continue;
                if (s.Category != IntelCategory.EcoBuilding && s.Category != IntelCategory.MilitaryBuilding) continue;
                if (s.Enemy != Entity.Null && !em.Exists(s.Enemy)) continue;   // razed since
                int r = RegionMap.RegionAt(s.Position.x, s.Position.z);
                if (IsWalledGround(em, victim, r)) continue;
                var (cx, cz) = WaveCell(s.Position);
                if (_waveBlocked.TryGetValue(((int)faction, cx, cz), out float until) && now < until) continue;
                float dx = s.Position.x - origin.x, dz = s.Position.z - origin.z;
                float d2 = dx * dx + dz * dz;
                if (d2 >= bestD2) continue;
                bestD2 = d2;
                pos = s.Position;
                ent = s.Enemy != Entity.Null && em.Exists(s.Enemy) ? s.Enemy : Entity.Null;
                what = s.Category == IntelCategory.EcoBuilding ? "eco building" : "military building";
            }
            return bestD2 < float.MaxValue;
        }

        /// <summary>
        /// THE ENEMY'S INCOME (2026-10-05, Game_AI.md 6f). Every known
        /// hostile building outside its owner's walls, ranked by what it is
        /// worth to the enemy: extractors first (the Gatherer's Hut, Mine and
        /// Veilstone Mine are where income is made),
        /// military buildings next, houses and the rest last — minus the
        /// target scorer's charges for distance, the garrison seen there
        /// and the age of the report. <paramref name="victim"/> equal to
        /// the caller means any hostile. Razed, walled, blacklisted and
        /// unseen ground is skipped. Highest score first.
        /// </summary>
        private void RankIncomeTargets(EntityManager em, Entity brainEntity, Faction faction,
            Faction victim, float3 origin, float now, float risk, AISettingsSO settings,
            System.Collections.Generic.List<IncomeTarget> into)
        {
            into.Clear();
            if (!em.HasBuffer<EnemySightingRecord>(brainEntity)) return;
            var buf = em.GetBuffer<EnemySightingRecord>(brainEntity);
            float simNow = (float)TheWaningBorder.Core.SimClock.Now;
            for (int i = 0; i < buf.Length; i++)
            {
                var s = buf[i];
                if (s.OwnerFaction == Faction.Border || !Alliances.AreHostile(faction, s.OwnerFaction)) continue;
                if (victim != faction && s.OwnerFaction != victim) continue;
                if (s.Category != IntelCategory.EcoBuilding && s.Category != IntelCategory.MilitaryBuilding) continue;
                if (s.Enemy == Entity.Null || !em.Exists(s.Enemy)) continue;        // razed since
                if (em.HasComponent<UnderConstruction>(s.Enemy)) continue;
                int r = RegionMap.RegionAt(s.Position.x, s.Position.z);
                if (IsWalledGround(em, s.OwnerFaction, r)) continue;
                if (WaveTargetBlocked(faction, s.Position, now)) continue;
                if (!IsKnownGround(faction, s.Position)) continue;

                float weight; string what; bool extractor = false;
                Entity e = s.Enemy;
                if (s.Category == IntelCategory.MilitaryBuilding) { weight = Cfg.incomeWeightMilitary; what = "military building"; }
                else if (em.HasComponent<VeilstoneMineTag>(e)) { weight = Cfg.incomeWeightExtractor; what = "veilstone mine"; extractor = true; }
                else if (em.HasComponent<MineTag>(e) || em.HasComponent<IronMineTag>(e)) { weight = Cfg.incomeWeightExtractor; what = "mine"; extractor = true; }
                else if (em.HasComponent<GathererHutTag>(e)) { weight = Cfg.incomeWeightExtractor; what = "gatherer's hut"; extractor = true; }
                else if (em.HasComponent<HutTag>(e)) { weight = Cfg.incomeWeightHouse; what = "house"; }
                else { weight = Cfg.incomeWeightHouse; what = "eco building"; }

                // WORKERS ARE HIGH-VALUE TARGETS (2026-10-07, Game_AI.md §
                // 3b): an extractor with the owner's workers seen round it is
                // worth more — the army that razes it kills the builders too.
                float workerBonus = 0f;
                if (extractor && Cfg.incomeWorkerBonus > 0f)
                {
                    int workers = KnownWorkersNear(buf, s.OwnerFaction, s.Position, simNow);
                    if (workers > 0) workerBonus = Cfg.incomeWorkerBonus * math.min(workers, math.max(1, Cfg.incomeWorkerMaxCounted));
                }

                float dx = s.Position.x - origin.x, dz = s.Position.z - origin.z;
                // THE SURROUNDING HOLDINGS BEFORE THE MAIN BASE (2026-10-07,
                // Game_AI.md § 6h): anything in its owner's capital territory
                // ranks below every holding outside it.
                float mainBase = IsCapitalTerritory(em, s.OwnerFaction, r) ? Cfg.incomeCapitalPenalty : 0f;
                float score = weight * 100f - mainBase + workerBonus
                              - math.sqrt(dx * dx + dz * dz) * settings.travelCostPerMeter
                              - s.EstStrength * settings.riskPerDefenseStrength * risk
                              - math.max(0f, simNow - s.LastSeenTime) * settings.intelAgePenaltyPerSecond;
                into.Add(new IncomeTarget { Ent = e, Pos = s.Position, Score = score, What = what,
                    Owner = s.OwnerFaction, Extractor = extractor });
            }
            into.Sort((x, y) =>
            {
                int c = y.Score.CompareTo(x.Score);
                return c != 0 ? c : x.Ent.Index.CompareTo(y.Ent.Index);
            });
        }

        /// <summary>Hostile workers of <paramref name="owner"/> this faction has
        /// seen within incomeWorkerRadius of <paramref name="pos"/>, no older
        /// than incomeWorkerMaxAgeSeconds (Game_AI.md § 3b).</summary>
        private static int KnownWorkersNear(DynamicBuffer<EnemySightingRecord> buf, Faction owner,
            float3 pos, float simNow)
        {
            float r2 = Cfg.incomeWorkerRadius * Cfg.incomeWorkerRadius;
            int n = 0;
            for (int i = 0; i < buf.Length; i++)
            {
                var w = buf[i];
                if (w.Category != IntelCategory.Worker || w.OwnerFaction != owner) continue;
                if (simNow - w.LastSeenTime > Cfg.incomeWorkerMaxAgeSeconds) continue;
                float dx = w.Position.x - pos.x, dz = w.Position.z - pos.z;
                if (dx * dx + dz * dz <= r2) n++;
            }
            return n;
        }

        // ─────────────────────────────────────────────────────────────────
        // INDEPENDENT RAIDS (2026-10-07, developer: "Rush ditches walls
        // completely; focuses on harassing enemy economic buildings";
        // docs/Design/Game_AI.md § 3b). A personality with raidIntervalSeconds
        // sends a raid party at the enemy's extractors on its OWN timer, not
        // only as a split off a wave at launch: the fastest idle units above
        // the standing floor, at the best-ranked income target
        // (RankIncomeTargets — extractors first, the surrounding holdings
        // before the capital, the war's victim while a war is on) that the
        // party can take. A raid whose objective falls moves on to the next
        // extractor within raidChainRadius before it heads home.
        // ─────────────────────────────────────────────────────────────────

        private readonly System.Collections.Generic.Dictionary<int, float> _nextRaidAt
            = new System.Collections.Generic.Dictionary<int, float>();
        /// <summary>Per (faction, target): until when a raid on that target is
        /// refused, set when a raid gave it up (2026-10-28). Without it the
        /// next raid went straight back to the hut that had just repelled the
        /// last one, every raidIntervalSeconds, for the rest of the match.</summary>
        private readonly System.Collections.Generic.Dictionary<(int, Entity), float> _raidRepelled
            = new System.Collections.Generic.Dictionary<(int, Entity), float>();
        private int _raidEpoch = -1;
        private readonly System.Collections.Generic.List<Entity> _raidScratch
            = new System.Collections.Generic.List<Entity>();

        /// <summary>The raid party's size: raidPartySize x the personality's
        /// raidPartyScale.</summary>
        private static int RaidPartySize(AISettingsSO.PersonalityBlock personality)
            => math.max(1, (int)math.round(Cfg.raidPartySize
                * math.max(0.1f, personality != null && personality.raidPartyScale > 0f ? personality.raidPartyScale : 1f)));

        private void TickRaids(EntityManager em, Entity brainEntity, Faction faction, ref SimpleAIState aiState,
            AISettingsSO settings, AISettingsSO.PersonalityBlock personality, float now)
        {
            if (personality == null || !personality.raidingEnabled || personality.raidIntervalSeconds <= 0f) return;
            // THE WHOLE ARMY, NO EXCEPTIONS (decision 111): no raiding parties.
            if (Cfg.sendWholeArmy) return;
            if (GameSettings.TutorialActive) return;
            if (GameSettings.IsPassiveAI(faction)) return;
            if (_raidEpoch != SimCadence.Epoch) { _raidEpoch = SimCadence.Epoch; _nextRaidAt.Clear(); _raidRepelled.Clear(); }
            int fk = (int)faction;
            if (_nextRaidAt.TryGetValue(fk, out float at) && now < at) return;
            // Nothing sent: look again after the wave retry; something sent:
            // the personality's interval.
            _nextRaidAt[fk] = now + math.max(1f, Cfg.waveRetrySeconds);

            // Age 0 is for the age-up (Age_0.md § The AI and the age-up), and
            // a base under attack keeps its army.
            if (!HasAgedUp(em, faction)) return;
            if (aiState.Posture == AIPosture.Defend) return;
            // NO RAIDS WHILE THE ARMY IS THE WEAKER ONE (decision 105): the
            // raiders are soldiers the army needs to become the stronger.
            if (Cfg.waveVsArmyRatio > 0f)
            {
                int foe = KnownFieldArmy(em, brainEntity, faction, out _);
                if (foe > 0 && OwnArmyPower(em, faction) < foe * Cfg.waveVsArmyRatio) return;
            }

            var missions = MissionsFor(faction);
            int liveRaids = 0;
            for (int i = 0; i < missions.Count; i++)
                if (missions[i].Type == MissionType.Raid && missions[i].Members.Count > 0) liveRaids++;
            if (liveRaids >= math.max(1, Cfg.raidMaxConcurrent)) return;

            Entity myHall = FindFactionBuilding<HallTag>(em, faction);
            if (myHall == Entity.Null || !em.HasComponent<LocalTransform>(myHall)) return;
            float3 origin = em.GetComponentData<LocalTransform>(myHall).Position;

            // ── The party: idle, fastest first, never below the standing floor. ──
            var enrolled = _scratchEnrolled;   // pooled, cleared per use
            enrolled.Clear();
            foreach (var m in missions)
                foreach (var member in m.Members)
                    enrolled.Add(member);
            var idle = _raidScratch;
            idle.Clear();
            int standing = 0;
            var roster = OwnCombatRoster(em, faction);
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    Entity e = roster.E[i];
                    if (roster.UnderConstruction(i) || roster.Verb(i)) continue;
                    if (IsClaimSquadMember(e) || roster.NoControl(i)) continue;
                    if (enrolled.Contains(e)) continue;
                    standing++;
                    if (TransientState.Active<AttackCommand>(em, e)) continue;
                    if (TransientState.Active<UserMoveOrder>(em, e)) continue;
                    idle.Add(e);
                }
            }
            int size = RaidPartySize(personality);
            int floor = StandingArmyFloor(em, faction, ProfileOf(faction), aiState.DesiredMilitary);
            if (math.min(idle.Count, standing - floor) < size) return;
            idle.Sort((a, b) =>
            {
                float sa = em.HasComponent<MoveSpeed>(a) ? em.GetComponentData<MoveSpeed>(a).Value : 0f;
                float sb = em.HasComponent<MoveSpeed>(b) ? em.GetComponentData<MoveSpeed>(b).Value : 0f;
                int c = sb.CompareTo(sa);
                return c != 0 ? c : a.Index.CompareTo(b.Index);
            });
            if (idle.Count > size) idle.RemoveRange(size, idle.Count - size);

            // ── The target: the best extractor (then house) the party can take. ──
            Faction victim = TryGetWarVictim(em, faction, out var warOn) ? warOn : faction;
            RankIncomeTargets(em, brainEntity, faction, victim, origin, now, personality.riskMultiplier,
                settings, _scratchIncome);
            int pick = -1;
            for (int pass = 0; pass < 2 && pick < 0; pass++)
                for (int i = 0; i < _scratchIncome.Count && pick < 0; i++)
                {
                    var t = _scratchIncome[i];
                    if (t.What == "military building") continue;
                    if ((pass == 0) != t.Extractor) continue;
                    if (RaidAlreadyOn(missions, t.Ent)) continue;
                    if (_raidRepelled.TryGetValue(((int)faction, t.Ent), out float until) && now < until) continue;
                    if (!AIEngagement.AssessAssault(em, faction, idle, t.Pos).ShouldFight) continue;
                    pick = i;
                }
            if (pick < 0) return;
            var top = _scratchIncome[pick];

            var raid = new Mission
            {
                Type = MissionType.Raid,
                Target = top.Ent,
                TargetPos = top.Pos,
                StartTime = now,
                LegStartTime = now,
                Deadline = DeadlineFor(now, origin, top.Pos),
                LastCentroid = origin,
            };
            raid.Members.AddRange(idle);
            missions.Add(raid);
            // Muster, stage, strike — as a wave does (PutOnTheRoad), so the
            // party arrives as one body and not as five single runners.
            PutOnTheRoad(em, raid, origin, now);
            _nextRaidAt[fk] = now + personality.raidIntervalSeconds;
            AILogger.Log(faction, "WAVE",
                $"RAID: {raid.Members.Count} fast unit(s) at {top.Owner}'s {top.What} " +
                $"({top.Pos.x:0},{top.Pos.z:0}); next raid in {(int)personality.raidIntervalSeconds}s");
        }

        /// <summary>A raid gave its target up: no raid on it for
        /// raidRepelledSeconds.</summary>
        private void NoteRaidRepelled(Faction faction, Mission raid, float now)
        {
            if (raid.Type != MissionType.Raid || raid.Target == Entity.Null) return;
            _raidRepelled[((int)faction, raid.Target)] = now + math.max(0f, Cfg.raidRepelledSeconds);
        }

        private static bool RaidAlreadyOn(System.Collections.Generic.List<Mission> missions, Entity target)
        {
            if (target == Entity.Null) return false;
            for (int i = 0; i < missions.Count; i++)
                if (missions[i].Type == MissionType.Raid && missions[i].Target == target) return true;
            return false;
        }

        /// <summary>A raid whose objective fell: the next extractor (then
        /// house) within raidChainRadius of it, the war's victim's only while
        /// a war is on. False when nothing is left to harass there.</summary>
        private bool TryChainRaid(EntityManager em, Entity brainEntity, Faction faction, Mission raid,
            AISettingsSO settings, float now)
        {
            if (Cfg.raidChainRadius <= 0f) return false;
            Faction victim = TryGetWarVictim(em, faction, out var warOn) ? warOn : faction;
            RankIncomeTargets(em, brainEntity, faction, victim, raid.TargetPos, now, 1f, settings, _scratchIncome);
            float r2 = Cfg.raidChainRadius * Cfg.raidChainRadius;
            var missions = MissionsFor(faction);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < _scratchIncome.Count; i++)
                {
                    var t = _scratchIncome[i];
                    if (t.What == "military building" || (pass == 0) != t.Extractor) continue;
                    if (math.distancesq(t.Pos.xz, raid.TargetPos.xz) > r2) continue;
                    if (RaidAlreadyOn(missions, t.Ent)) continue;
                    float3 from = math.lengthsq(raid.LastCentroid) > 1e-4f ? raid.LastCentroid : raid.TargetPos;
                    raid.Target = t.Ent;
                    raid.TargetPos = t.Pos;
                    raid.StartTime = now;
                    raid.LegStartTime = now;
                    raid.Deadline = DeadlineFor(now, from, t.Pos);
                    March(em, faction, raid, t.Pos, true, from);
                    AILogger.Log(faction, "WAVE",
                        $"RAID: objective down — on to {t.Owner}'s {t.What} at ({t.Pos.x:0},{t.Pos.z:0})");
                    return true;
                }
            return false;
        }

        private readonly System.Collections.Generic.Dictionary<int, float> _incomeReconAt
            = new System.Collections.Generic.Dictionary<int, float>();
        private readonly System.Collections.Generic.Dictionary<int, int> _incomeReconLeg
            = new System.Collections.Generic.Dictionary<int, int>();

        /// <summary>
        /// THE SCOUTS GO WHERE THE INCOME IS (2026-10-05, Game_AI.md 6f). An
        /// income-targeting tier cannot hit what it has not seen, and the
        /// zone director explores outward from home: in the v15 smoke match
        /// Expert's scouts spent nine minutes in its own corner and reported
        /// the first enemy eco building at minute 18. While fewer than
        /// incomeReconMinKnown hostile income buildings are known, this files
        /// a recon request every incomeReconIntervalSeconds at the nearest
        /// hostile START position (public knowledge) and then at points
        /// incomeReconSpreadMeters around it — the ground its economy grows
        /// into — so the scout director (which serves recon requests before
        /// exploration) walks the enemy's holdings early. Never overrides a
        /// request already filed.
        /// </summary>
        private void TickIncomeRecon(EntityManager em, Faction faction, ref SimpleAIState aiState,
            in AIDifficultyProfile profile, Entity brainEntity, float now)
        {
            if (!profile.IncomeTargeting || aiState.HasReconRequest != 0) return;
            int fk = (int)faction;
            if (_incomeReconAt.TryGetValue(fk, out float at) && now < at) return;
            _incomeReconAt[fk] = now + math.max(10f, Cfg.incomeReconIntervalSeconds);

            int known = 0;
            if (em.HasBuffer<EnemySightingRecord>(brainEntity))
            {
                var buf = em.GetBuffer<EnemySightingRecord>(brainEntity);
                for (int i = 0; i < buf.Length; i++)
                {
                    var s = buf[i];
                    if (s.Category != IntelCategory.EcoBuilding) continue;
                    if (s.OwnerFaction == Faction.Border || !Alliances.AreHostile(faction, s.OwnerFaction)) continue;
                    if (s.Enemy == Entity.Null || !em.Exists(s.Enemy)) continue;
                    known++;
                }
            }
            if (known >= math.max(1, Cfg.incomeReconMinKnown)) return;

            Entity myHall = FindFactionBuilding<HallTag>(em, faction);
            if (myHall == Entity.Null || !em.HasComponent<LocalTransform>(myHall)) return;
            float3 home = em.GetComponentData<LocalTransform>(myHall).Position;
            Entity start = FindEnemyStartHall(em, faction, home);
            if (start == Entity.Null || !em.HasComponent<LocalTransform>(start)) return;
            float3 sp = em.GetComponentData<LocalTransform>(start).Position;

            // Leg 0 the start itself, then the ring around it: toward home
            // (the ground between us, where its forward holdings are), then
            // the two flanks, then the far side.
            _incomeReconLeg.TryGetValue(fk, out int leg);
            _incomeReconLeg[fk] = leg + 1;
            float3 toHome = home - sp; toHome.y = 0f;
            float len = math.length(toHome);
            float3 dir = len > 1f ? toHome / len : new float3(1f, 0f, 0f);
            float3 side = new float3(-dir.z, 0f, dir.x);
            float r = math.max(0f, Cfg.incomeReconSpreadMeters);
            float3 p = (leg % 5) switch
            {
                0 => sp,
                1 => sp + dir * r,
                2 => sp + side * r,
                3 => sp - side * r,
                _ => sp - dir * r,
            };
            aiState.ReconTarget = p;
            aiState.HasReconRequest = 1;
            AILogger.Log(faction, "SCOUT",
                $"income recon: {known} hostile income building(s) known — " +
                $"scouting the enemy's holdings at ({p.x:0},{p.z:0})");
        }

        /// <summary>Compass bearing of <paramref name="p"/> from <paramref name="from"/>, degrees.</summary>
        private static float BearingDeg(float3 from, float3 p)
            => math.degrees(math.atan2(p.x - from.x, p.z - from.z));

        private static float BearingDiff(float a, float b)
        {
            float d = math.abs(a - b) % 360f;
            return d > 180f ? 360f - d : d;
        }

        /// <summary>
        /// MANY ARMIES, MANY DIRECTIONS (2026-10-05, Game_AI.md 6f). Up to
        /// <paramref name="want"/> further objectives for the wave's sister
        /// armies: the victim's income targets (RankIncomeTargets), each on
        /// an approach bearing — as seen from the victim's capital, or from
        /// home when its capital is unknown — at least armySeparationDegrees
        /// from every objective already chosen, at least armySeparationMeters
        /// from it, and a fight the army's share could take (unless the wave
        /// is overdue). The victim is the owner of the main objective.
        /// </summary>
        private void PickSisterTargets(EntityManager em, Entity brainEntity, Faction faction,
            float3 originPos, Entity mainTarget, float3 mainPos, Faction waveVictim, float now,
            System.Collections.Generic.List<Entity> idle, int bodies, int want,
            float risk, AISettingsSO settings, System.Collections.Generic.List<IncomeTarget> into)
        {
            into.Clear();
            Faction victim = waveVictim;
            if (mainTarget != Entity.Null && em.Exists(mainTarget) && em.HasComponent<FactionTag>(mainTarget))
                victim = em.GetComponentData<FactionTag>(mainTarget).Value;
            RankIncomeTargets(em, brainEntity, faction, victim, originPos, now, risk, settings, _scratchIncome);
            if (_scratchIncome.Count == 0) return;

            // Bearings are read from the victim's capital when the scouts
            // have reported it; otherwise from home, which still spreads
            // the approaches.
            float3 reference = originPos;
            if (victim != faction && TryNearestHallSighting(em, brainEntity, victim, originPos,
                    out float3 hallPos, out _, out _))
                reference = hallPos;

            var bearings = new System.Collections.Generic.List<float> { BearingDeg(reference, mainPos) };
            var positions = new System.Collections.Generic.List<float3> { mainPos };
            float sep2 = Cfg.armySeparationMeters * Cfg.armySeparationMeters;
            // A provisional share — the first 1/bodies of the draft — stands
            // in for each sister army's strength in the assessment.
            int share = math.max(1, idle.Count / math.max(1, bodies));
            var probe = new System.Collections.Generic.List<Entity>(share);
            for (int i = 0; i < share && i < idle.Count; i++) probe.Add(idle[i]);

            for (int i = 0; i < _scratchIncome.Count && into.Count < want; i++)
            {
                var t = _scratchIncome[i];
                bool apart = true;
                for (int k = 0; k < positions.Count && apart; k++)
                {
                    float dx = t.Pos.x - positions[k].x, dz = t.Pos.z - positions[k].z;
                    if (dx * dx + dz * dz < sep2) apart = false;
                    else if (BearingDiff(BearingDeg(reference, t.Pos), bearings[k]) < Cfg.armySeparationDegrees) apart = false;
                }
                if (!apart) continue;
                // NEVER WAIVED (2026-10-05): overdue used to skip this, and an
                // overdue Expert split 34 units into 11 + 11 + 12 against a
                // defender with 80 — a blob that is overdue goes as a blob.
                var a = AIEngagement.AssessAssault(em, faction, probe, t.Pos);
                if (!a.ShouldFight) continue;
                into.Add(t);
                bearings.Add(BearingDeg(reference, t.Pos));
                positions.Add(t.Pos);
            }
        }

        /// <summary>Does this mission's objective steer the reinforcement
        /// stream (aiState.WaveTarget)? The wave's primary army does; any
        /// other only while no primary army is alive.</summary>
        private static bool OwnsWaveTarget(System.Collections.Generic.List<Mission> missions, Mission mission)
        {
            if (mission.Primary) return true;
            for (int i = 0; i < missions.Count; i++)
                if (missions[i].Primary && missions[i] != mission) return false;
            return true;
        }

        /// <summary>STRIKE TOGETHER (Game_AI.md 6f): true when every sister
        /// army of <paramref name="mission"/>'s group has staged (or is
        /// already striking), or the wait has run past armySyncTimeoutSeconds.</summary>
        private bool GroupReadyToStrike(System.Collections.Generic.List<Mission> missions, Mission mission, float now)
        {
            for (int i = 0; i < missions.Count; i++)
            {
                var s = missions[i];
                if (s == mission || s.Group != mission.Group || s.Column || s.Type != MissionType.Attack) continue;
                if (s.Phase == MissionPhase.Striking || s.ReadyAt > 0f) continue;
                return now - mission.ReadyAt > Cfg.armySyncTimeoutSeconds;
            }
            return true;
        }

        /// <summary>
        /// Put an attack mission on the road: muster outside the gate, march
        /// to a stage point on its own origin→objective line, strike (the
        /// commit in UpdateMissions) — or strike direct when the objective
        /// is close. Sets the deadline, files the mission, logs the motive.
        /// </summary>
        private void DispatchArmy(EntityManager em, Faction faction, Mission attack, float3 originPos,
            float now, string doctrine, int ofBodies)
        {
            float3 targetPos = attack.TargetPos;
            PutOnTheRoad(em, attack, originPos, now);
            MissionsFor(faction).Add(attack);
            // A wave launched with no war on starts one on its objective's
            // owner (§ 6i), so the next wave comes back to the same enemy.
            if (attack.Target != Entity.Null && em.Exists(attack.Target)
                && em.HasComponent<FactionTag>(attack.Target))
            {
                var owner = em.GetComponentData<FactionTag>(attack.Target).Value;
                if (owner != Faction.Border && Alliances.AreHostile(faction, owner))
                    CommitWarVictim(em, faction, owner, now);
            }
            // THE MOTIVATION LINE (2026-08-31 audit directive): every launch
            // says what it attacks and WHY, so a march without a credible
            // motive is visible in the log rather than only on the map.
            AILogger.Log(faction, "WAVE",
                (ofBodies > 1 ? (attack.Primary ? "main army: " : "sister army: ") : "") +
                $"objective ({targetPos.x:0},{targetPos.z:0}) [{doctrine}] " +
                $"army {attack.Members.Count}, " +
                (attack.Phase == MissionPhase.Mustering
                    ? $"mustering at ({attack.MusterPos.x:0},{attack.MusterPos.z:0}), " +
                      $"staging at ({attack.StagePos.x:0},{attack.StagePos.z:0})"
                    : "striking direct"));
        }

        /// <summary>
        /// The road itself — muster outside the gate, march to a stage point
        /// on the origin→objective line, strike (the commit in UpdateMissions),
        /// or strike direct when the objective is close. Shared by the attack
        /// waves and, since 2026-10-28, the raids: a raid used to be a bare
        /// formation attack-move from wherever its five fastest units stood,
        /// and the formation plan only enrols units already near the centroid,
        /// so most of them walked to the target alone — the trickle of single
        /// units in attack-move the player saw instead of an army.
        /// </summary>
        private void PutOnTheRoad(EntityManager em, Mission mission, float3 originPos, float now)
        {
            float3 targetPos = mission.TargetPos;
            float3 fromTarget = originPos - targetPos;
            fromTarget.y = 0f;
            float approachDist = math.length(fromTarget);
            // A TIER THAT STRAGGLES (Game_AI.md § 2a) skips all of what follows:
            // every soldier walks at the objective at his own speed.
            if (ProfileOf(_thinkFaction).ArmyStraggles)
            {
                mission.Phase = MissionPhase.Striking;
                mission.LegStartTime = now;
                AICommon.IssueGroupOrder(em, mission.Members, targetPos, attackMove: true, Cfg.waveArrivedRadius);
                mission.Deadline = DeadlineFor(now, originPos, targetPos);
                mission.LastCentroid = originPos;
                mission.StalledSince = now;
                return;
            }
            // STAGING IS FOR EVERYONE (2026-08-30 directive — was Hard+ via
            // personality.forwardStaging, and the default headless tier is
            // Normal, so batch armies attack-moved across the whole map).
            // The approach leg is a plain formation MARCH, not an attack-
            // move: an attack-moving army peels at every skirmish it passes
            // and arrives as stragglers. It forms up at the stage point,
            // then strikes as one body (the commit in TickMissions).
            if (approachDist > Cfg.stagingDistance * 2f)
            {
                Faction roadFaction = MissionFaction(em, mission);
                mission.StagePos = OpenStageToward(em, roadFaction, targetPos,
                    fromTarget / approachDist, originPos, approachDist);
                // MUSTER FIRST (2026-09-07). The army was dispatched from
                // wherever it stood, and the formation plan makes members
                // only of units already close to the centroid — so a base
                // full of rally points sent most of the army to the stage
                // point one by one. Form up outside the gate, THEN march.
                // Same shape the curse waves get from spawning compact.
                // ON OPEN GROUND (2026-11-18): the point musterDistance out
                // fell inside the base's ring of buildings, where the army had
                // no room to form and collapsed to a point (OpenMusterToward).
                mission.Phase = MissionPhase.Mustering;
                mission.MusterPos = OpenMusterToward(em, roadFaction, originPos,
                    -fromTarget / approachDist, mission.Members.Count);
                mission.LegStartTime = now;
                mission.MusterWait = MusterBudget(em, mission.Members, mission.MusterPos);
                CommandRouter.IssueFormationMove(
                    em, mission.Members, mission.MusterPos, FormationShape.Box, CommandSource.AI);
            }
            else
            {
                mission.Phase = MissionPhase.Striking;
                mission.LegStartTime = now;
                // Round the curse like every other leg (decision 99).
                March(em, MissionFaction(em, mission), mission, targetPos, true, originPos);
            }
            mission.Deadline = DeadlineFor(now, originPos, targetPos);
            mission.LastCentroid = originPos;
            mission.StalledSince = now;
        }

        static readonly ComponentType[] QT_WallPieceFactionHealthXf =
        {
            ComponentType.ReadOnly<WallInstanceTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_WallPieceFactionHealthXf;
        private readonly System.Collections.Generic.List<Entity> _breachFoot =
            new System.Collections.Generic.List<Entity>();

        /// <summary>
        /// THE WALL IN THE WAY (2026-10-05, Game_AI.md 6a). A striking army
        /// that has stood still short of its objective for
        /// wallBreachAfterSeconds, with a hostile wall piece within
        /// wallBreachRadius, is stopped by that wall: the Wall Rule
        /// (Combat_Pacing.md) lets only siege hurt it. With siege along, the
        /// engines are set on the nearest piece and the rest attack-move to
        /// it (the raze chain then presses on through the breach); with none,
        /// the mission ends now instead of standing under the towers for the
        /// rest of its clock.
        /// </summary>
        private void TryBreachWall(EntityManager em, Faction faction, ref SimpleAIState aiState,
            Mission mission, float3 centroid, float now)
        {
            if (mission.Breaching) return;
            float ar = Cfg.waveArrivedRadius;
            if (math.distancesq(centroid.xz, mission.TargetPos.xz) <= ar * ar) return;
            if (math.distancesq(centroid.xz, mission.LastCentroid.xz) > 36f)
            {
                mission.LastCentroid = centroid;
                mission.StalledSince = now;
                return;
            }
            if (now - mission.StalledSince < math.max(5f, Cfg.wallBreachAfterSeconds)) return;

            Entity best = Entity.Null;
            float3 bestPos = default;
            float bestD2 = Cfg.wallBreachRadius * Cfg.wallBreachRadius;
            {
                var q = QC_WallPieceFactionHealthXf.Get(em, QT_WallPieceFactionHealthXf);
                using var ents = q.ToEntityArray(Allocator.Temp);
                using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
                using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                for (int i = 0; i < ents.Length; i++)
                {
                    if (hps[i].Value <= 0f || !Alliances.AreHostile(faction, facs[i].Value)) continue;
                    float d2 = math.distancesq(xfs[i].Position.xz, centroid.xz);
                    if (d2 >= bestD2) continue;
                    bestD2 = d2;
                    best = ents[i];
                    bestPos = xfs[i].Position;
                }
            }
            mission.StalledSince = now;
            mission.LastCentroid = centroid;
            if (best == Entity.Null)
            {
                // STALLED ON TERRAIN, NOT A WALL (2026-11-03, § 6x). Orange on
                // Fiendstone sat seven minutes on a shelf under a mountain with
                // nothing to breach. Once: re-path to the objective (a fresh
                // route round the curse and the flow field); then the deadline.
                if (mission.Repaths < 1 && now - mission.LastRepathAt > math.max(10f, Cfg.stallRepathSeconds))
                {
                    mission.Repaths++;
                    mission.LastRepathAt = now;
                    AILogger.Log(faction, "WAVE",
                        $"stalled at ({centroid.x:0},{centroid.z:0}) with no wall in reach — re-pathing to the objective");
                    March(em, faction, mission, mission.TargetPos, true, centroid);
                }
                return;
            }

            int siege = 0;
            _breachFoot.Clear();
            for (int i = 0; i < mission.Members.Count; i++)
            {
                var e = mission.Members[i];
                if (!em.Exists(e)) continue;
                if (em.HasComponent<SiegeTag>(e)) siege++; else _breachFoot.Add(e);
            }
            if (siege < math.max(1, Cfg.wallBreachMinSiege))
            {
                mission.Deadline = now;
                // THE NEXT WAVE BRINGS ENGINES (2026-11-04, § 6x): remembered
                // for wallEnginesMemorySeconds; TryLaunchAttack drafts every
                // idle engine and holds until wallBreachMinSiege stand ready.
                // Red on Broken Oath sent waves 7, 8 and 9 at Green's ring
                // without one, each ending here within a minute.
                _wallBlockedAt[(int)faction] = now;
                _engineDemand[(int)faction] = math.max(1, Cfg.wallBreachMinSiege);
                AILogger.Log(faction, "WAVE",
                    $"wall in the way at ({bestPos.x:0},{bestPos.z:0}) and no siege in the army — " +
                    $"mission ends ({mission.Members.Count} alive); the next wave waits for engines");
                return;
            }
            mission.Breaching = true;
            mission.HasResume = true;
            mission.ResumeTarget = mission.Target;
            mission.ResumePos = mission.TargetPos;
            mission.Target = best;
            mission.TargetPos = bestPos;
            aiState.WaveTarget = bestPos;
            mission.Deadline = now + math.max(1f, Cfg.missionTimeoutSeconds);
            for (int i = 0; i < mission.Members.Count; i++)
            {
                var e = mission.Members[i];
                if (em.Exists(e) && em.HasComponent<SiegeTag>(e))
                    CommandRouter.IssueAttack(em, e, best, CommandSource.AI);
            }
            if (_breachFoot.Count > 0)
                CommandRouter.IssueFormationAttackMove(em, _breachFoot, bestPos, FormationShape.Box, CommandSource.AI);
            AILogger.Log(faction, "WAVE",
                $"wall in the way — breaching at ({bestPos.x:0},{bestPos.z:0}) with {siege} siege engine(s), " +
                $"{_breachFoot.Count} covering");
        }

        /// <summary>The nearest hostile player building within
        /// <paramref name="radius"/> of <paramref name="around"/> that this
        /// faction has SEEN (sighting memory) or sees now, and that its war
        /// allows (§ 6i). FOG-HONEST SINCE 2026-10-25 (§ 6v): this read the
        /// live table with no fog test at all, so a 90 m chain radius
        /// "pressed on" to buildings no unit had ever seen — and with no war
        /// filter, to a third faction's (Purple's waves on Blue chained 26
        /// times onto buildings round its own side of the map).</summary>
        private Entity FindNearestHostileBuilding(EntityManager em, Entity brainEntity, Faction faction,
            float3 around, float radius, out float3 pos)
        {
            pos = default;
            FillSeen(em, brainEntity);
            var q = QC_BuildingTagFactionTagLocalTransform.Get(em, QT_BuildingTagFactionTagLocalTransform);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            Entity best = Entity.Null;
            float bestD2 = radius * radius;
            for (int i = 0; i < ents.Length; i++)
            {
                if (!Alliances.AreHostile(faction, facs[i].Value)) continue;
                // A wave's follow-up objective is a PLAYER's building, never
                // the curse's (Game_AI.md § 6a, 2026-10-05): Red's raid on a
                // stray eco building "pressed on" to the curse nodes 30 m
                // away, six times, and fed 6-7 units at a time into
                // garrisons it never assessed. Curse nodes fall only to the
                // margin-checked paths (first-RP hunt, reclaim, curse clear,
                // claim curse assault).
                if (facs[i].Value == Faction.Border) continue;
                // A plain wall piece is not an objective (2026-11-10): the
                // chain runs only once the army is inside, and inside only the
                // wall pieces that fight back -- a tower or an emplacement --
                // are worth killing.
                if (IsPlainWallPiece(em, ents[i])) continue;
                float dx = xfs[i].Position.x - around.x;
                float dz = xfs[i].Position.z - around.z;
                float d2 = dx * dx + dz * dz;
                if (d2 >= bestD2) continue;
                if (!SeenOrVisible(faction, ents[i], xfs[i].Position)) continue;   // § 6v
                if (!WarAllows(em, faction, facs[i].Value)) continue;              // § 6i
                bestD2 = d2;
                best = ents[i];
                pos = xfs[i].Position;
            }
            return best;
        }


        /// <summary>A wall hub, segment piece or gate that carries neither a
        /// tower nor an emplacement: nothing on it shoots back.</summary>
        internal static bool IsPlainWallPiece(EntityManager em, Entity e)
        {
            bool wall = em.HasComponent<WallInstanceTag>(e) || em.HasComponent<WallHubTag>(e)
                        || em.HasComponent<WallSegmentTag>(e);
            return wall && !em.HasComponent<WallTowerTag>(e) && !em.HasComponent<EmplacementTag>(e);
        }

        /// <summary>The mission's siege engines ordered onto <paramref name="target"/>
        /// by name. Left on attack-move, an engine auto-acquires the nearest
        /// building -- after a breach, the next wall piece.
        ///
        /// SIEGE IS A SPEARHEAD THE ARMY PROTECTS (2026-11-18): the engines
        /// used to be aimed at every "pressing on" building the moment it was
        /// picked, and drove off alone ahead of the body. They are aimed only
        /// once the army's centroid stands within siegeAimArmyRadius of the
        /// building's edge; until then they ride at the rear of the
        /// formation's attack-move (FormationMoveCommandHelper.RankSiege).
        /// TickSiegeAim retries every think tick while striking.</summary>
        private static void AimSiegeAt(EntityManager em, Mission mission, Entity target, bool force = false)
        {
            if (target == Entity.Null || !em.Exists(target) || IsPlainWallPiece(em, target)) return;
            if (!em.HasComponent<LocalTransform>(target)) return;
            float3 at = ArmyCentroid(em, mission, out int counted);
            if (counted == 0) return;
            if (force) { AimSiegeNow(em, mission, target); return; }
            float3 tp = em.GetComponentData<LocalTransform>(target).Position;
            float edge = 0f;
            if (em.HasComponent<BuildingSize>(target))
            {
                var bs = em.GetComponentData<BuildingSize>(target);
                edge = math.max(bs.Width, bs.Height) * 0.5f;
            }
            float reach = math.max(0f, Cfg.siegeAimArmyRadius) + edge;
            if (math.distancesq(at.xz, tp.xz) > reach * reach) return;
            AimSiegeNow(em, mission, target);
        }

        private static void AimSiegeNow(EntityManager em, Mission mission, Entity target)
        {
            mission.SiegeAimed = target;
            for (int i = 0; i < mission.Members.Count; i++)
            {
                var e = mission.Members[i];
                if (em.Exists(e) && em.HasComponent<SiegeTag>(e))
                    CommandRouter.IssueAttack(em, e, target, CommandSource.AI);
            }
        }

        /// <summary>A striking army that has reached its building aims its
        /// engines at it (once per building; see AimSiegeAt).</summary>
        private static void TickSiegeAim(EntityManager em, Mission mission)
        {
            if (mission.Target == Entity.Null || mission.Target == mission.SiegeAimed) return;
            if (!em.Exists(mission.Target) || !em.HasComponent<BuildingTag>(mission.Target)) return;
            bool anySiege = false;
            for (int i = 0; i < mission.Members.Count && !anySiege; i++)
                anySiege = em.Exists(mission.Members[i]) && em.HasComponent<SiegeTag>(mission.Members[i]);
            if (!anySiege) return;
            AimSiegeAt(em, mission, mission.Target);
        }

        /// <summary>The faction a mission fights for — read off its first
        /// living member; the faction being thought for otherwise.</summary>
        private static Faction MissionFaction(EntityManager em, Mission mission)
        {
            for (int i = 0; i < mission.Members.Count; i++)
            {
                var e = mission.Members[i];
                if (em.Exists(e) && em.HasComponent<FactionTag>(e))
                    return em.GetComponentData<FactionTag>(e).Value;
            }
            return _thinkFaction;
        }

        // ── Held for the next army (2026-11-18, Game_AI.md § 6z) ──────────
        //
        // A soldier the muster gate left out ("stays home") was drafted again
        // by ReinforceActiveWave within one tick and walked after the army as
        // a column. Held here until the next wave launches.
        private readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.HashSet<Entity>> _heldForNextWave
            = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.HashSet<Entity>>();
        private int _heldEpoch = -1;

        /// <summary>
        /// ENGINES ARE A SHARE OF THE BODY THAT MARCHES (decision 96,
        /// 2026-11-20, developer: "too many battering rams, should be 1 per
        /// every 20 soldiers max"). A wave or reinforcement group takes at most
        /// siegeMaxArmyShare of its soldiers in siege engines, and never fewer
        /// than siegeTrainFloor when it has any; the engines over that stay
        /// home. The last-listed engines are the ones left.
        /// </summary>
        private static void TrimSiegeToShare(EntityManager em, System.Collections.Generic.List<Entity> body)
        {
            float share = Cfg.siegeMaxArmyShare;
            if (share <= 0f) return;
            int engines = 0;
            for (int i = 0; i < body.Count; i++)
                if (em.Exists(body[i]) && em.HasComponent<SiegeTag>(body[i])) engines++;
            int allowed = math.max(Cfg.siegeTrainFloor, (int)math.floor(share * (body.Count - engines)));
            for (int i = body.Count - 1; i >= 0 && engines > allowed; i--)
            {
                if (!em.Exists(body[i]) || !em.HasComponent<SiegeTag>(body[i])) continue;
                body.RemoveAt(i);
                engines--;
            }
        }

        private System.Collections.Generic.HashSet<Entity> HeldForNextWave(Faction f)
        {
            if (_heldEpoch != SimCadence.Epoch)
            {
                _heldEpoch = SimCadence.Epoch;
                _heldForNextWave.Clear();
            }
            if (!_heldForNextWave.TryGetValue((int)f, out var set))
            {
                set = new System.Collections.Generic.HashSet<Entity>();
                _heldForNextWave[(int)f] = set;
            }
            return set;
        }

        /// <summary>Host-only scratch set for the "who already serves in a
        /// mission" tests (wave draft, reinforcement sweep) — one HashSet per
        /// call used to be allocated. Cleared at each use; never held across
        /// a call.</summary>
        private readonly System.Collections.Generic.HashSet<Entity> _scratchEnrolled =
            new System.Collections.Generic.HashSet<Entity>();
        private readonly System.Collections.Generic.List<Entity> _regroupBody =
            new System.Collections.Generic.List<Entity>(32);

        private readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<Mission>> _missions
            = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<Mission>>();

        /// <summary>Ground a wave marched to and could not resolve, keyed by
        /// faction and a 40 m cell, held until the stored match time.
        ///
        /// THE SAME HOLE AS `_siteBlocked` IN THE CLAIM PLANNER (2026-09-12):
        /// a mission times out, its army walks home, nothing anywhere records
        /// that the trip failed, so the next wave scores the same sighting
        /// highest and marches to the same place. Yellow spent ninety minutes
        /// doing exactly this. A timeout is evidence; store it.</summary>
        private readonly System.Collections.Generic.Dictionary<(int faction, int cx, int cz), float> _waveBlocked
            = new System.Collections.Generic.Dictionary<(int, int, int), float>();

        /// <summary>Two mission timeouts. Long enough that the army fights
        /// somewhere else first, short enough that a real base does not become
        /// permanently invisible to the target scorer.</summary>
        private static float WaveBlockSeconds => Cfg.waveBlockSeconds;

        /// <summary>40 m cell — a base is bigger than one building, so
        /// blocking a single position would just pick its neighbour.</summary>
        private static (int, int) WaveCell(float3 p)
            => ((int)math.floor(p.x / 40f), (int)math.floor(p.z / 40f));

        private bool WaveTargetBlocked(Faction f, float3 p, float now)
        {
            var (cx, cz) = WaveCell(p);
            if (!_waveBlocked.TryGetValue(((int)f, cx, cz), out float until)) return false;
            if (now < until) return true;
            _waveBlocked.Remove(((int)f, cx, cz));
            return false;
        }

        /// <summary>Per faction: the 40 m cell of the unseen wave objective it
        /// is holding for, and since when (Game_AI.md 6a — the hold for intel
        /// is bounded by waveIntelHoldMaxSeconds).</summary>
        private readonly System.Collections.Generic.Dictionary<int, (int cx, int cz, float Since)> _waveIntelHold
            = new System.Collections.Generic.Dictionary<int, (int, int, float)>();

        /// <summary>Seconds this faction's waves have been holding for intel
        /// on <paramref name="target"/>'s cell (0 the first time; a new cell
        /// restarts the clock).</summary>
        private float NoteWaveIntelHold(Faction f, float3 target, float now)
        {
            var (cx, cz) = WaveCell(target);
            if (_waveIntelHold.TryGetValue((int)f, out var h) && h.cx == cx && h.cz == cz)
                return now - h.Since;
            _waveIntelHold[(int)f] = (cx, cz, now);
            return 0f;
        }

        /// <summary>Is <paramref name="p"/> a player start position (within
        /// startHallKnownRadius of a start marker)? Start positions are public
        /// knowledge — the lobby shows them to everyone.</summary>
        private static bool IsStartPosition(float3 p)
        {
            var starts = TheWaningBorder.World.MapMarkers.MapMarkerRegistry.PlayerStarts;
            if (starts == null) return false;
            float r2 = Cfg.startHallKnownRadius * Cfg.startHallKnownRadius;
            for (int i = 0; i < starts.Count; i++)
            {
                var sm = starts[i];
                if (sm == null) continue;
                var sp = sm.WorldPosition;
                float dx = p.x - sp.x, dz = p.z - sp.z;
                if (dx * dx + dz * dz <= r2) return true;
            }
            return false;
        }

        private readonly System.Collections.Generic.Dictionary<int, float> _reinforceContactLogAt
            = new System.Collections.Generic.Dictionary<int, float>();

        /// <summary>Is the faction's field army (a non-column attack mission)
        /// in a fight right now? (§ 6n: reinforcement packets wait for it.)</summary>
        private bool WaveInContact(Faction faction)
        {
            var missions = MissionsFor(faction);
            for (int i = 0; i < missions.Count; i++)
                if (missions[i].Type == MissionType.Attack && !missions[i].Column && missions[i].Engaged)
                    return true;
            return false;
        }

        private System.Collections.Generic.List<Mission> MissionsFor(Faction f)
        {
            int key = (int)f;
            if (!_missions.TryGetValue(key, out var list))
            {
                list = new System.Collections.Generic.List<Mission>();
                _missions[key] = list;
            }
            return list;
        }
        // ─────────────────────────────────────────────────────────────────
        // LAUNCH ATTACK
        // ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Send all idle military (battalion leaders + loose units, not members)
        /// to attack-move toward the best-scored enemy target (AI plan M2):
        /// candidates come from the brain's intel buffer and are scored by
        /// TargetScorer (type value - defense risk - travel - staleness), with
        /// the legacy nearest-by-priority ladder as fallback when the AI has
        /// no intel yet. Returns false (blocks the build order) until at least
        /// <paramref name="minUnits"/> idle units are available, while the
        /// posture forbids attacking, or while the chosen assault target needs
        /// a recon pass first (scout-then-strike, M3).
        /// </summary>
        /// <summary><paramref name="launchedSize"/> reports how many bodies
        /// actually marched. THE LOG USED TO CARRY ONLY THE THRESHOLD, so
        /// every readout of "wave size" in this project was really a readout
        /// of the launch bar, and a wave of 40 and a wave of 4 logged the same
        /// number whenever the bar was 4 (operator question, 2026-09-12:
        /// "what does wave size 6 mean?" -- it meant nothing about the wave).
        /// </summary>

        /// <summary>
        /// The best known estimate of what defends <paramref name="pos"/>
        /// (Game_AI.md 6a, the strength-gated wave): the larger of the live
        /// read (hostile army + static defences in the assess radius,
        /// AIEngagement) and what the scouts reported there -- the strongest
        /// garrison recorded around a sighted building, or the sum of the
        /// mobile sightings, whichever is larger -- plus the static defences.
        /// Mobile sightings older than opportunityMaxAgeSeconds no longer
        /// describe the place and are ignored. Pure reads, no iteration order
        /// dependence (the buffer is walked in index order).
        /// </summary>
        private static int KnownDefenceAt(EntityManager em, Entity brainEntity, Faction faction,
            float3 pos, in EngagementAssessment live)
        {
            // FOG-HONEST (2026-10-25, Game_AI.md § 6v): the live assessment
            // counts only while the objective is in vision; otherwise what the
            // scouts reported there, plus the static defences of a place whose
            // buildings have been seen.
            bool inView = VisibleNow(faction, pos);
            int best = inView ? live.EnemyPower : 0;
            if (!em.HasBuffer<EnemySightingRecord>(brainEntity)) return best;
            var sbuf = em.GetBuffer<EnemySightingRecord>(brainEntity);
            float simNow = (float)TheWaningBorder.Core.SimClock.Now;
            float r = AIEngagement.DefaultAssessRadius;
            float r2 = r * r;
            int garrison = 0, mobile = 0;
            bool baseSeen = false;
            for (int i = 0; i < sbuf.Length; i++)
            {
                var s = sbuf[i];
                if (!Alliances.AreHostile(faction, s.OwnerFaction)) continue;
                float dx = s.Position.x - pos.x, dz = s.Position.z - pos.z;
                if (dx * dx + dz * dz > r2) continue;
                if (s.Category == IntelCategory.MilitaryUnit)
                {
                    if (simNow - s.LastSeenTime <= Cfg.opportunityMaxAgeSeconds)
                        mobile += math.max(0, s.EstStrength);
                }
                bool building = s.Category == IntelCategory.Hall || s.Category == IntelCategory.MilitaryBuilding
                    || s.Category == IntelCategory.EcoBuilding || s.Category == IntelCategory.Wall;
                if (building && s.EstStrength > garrison)
                    garrison = s.EstStrength;   // a building's tally IS its garrison
                baseSeen |= building;
            }
            int scouted = math.max(garrison, mobile) + (inView || baseSeen ? live.EnemyStaticPower : 0);
            return math.max(best, scouted);
        }

        /// <param name="strengthGate">Past strengthWaveAfterSeconds the wave
        /// launches only when the army's power reaches strengthWaveRatio x the
        /// best known defence at the objective, overdue or not (Game_AI.md
        /// 6a).</param>
        private readonly System.Collections.Generic.Dictionary<int, float> _fieldArmyHoldSince
            = new System.Collections.Generic.Dictionary<int, float>();
        private int _fieldArmyEpoch = -1;
        private readonly System.Collections.Generic.List<Entity> _ownArmyScratch
            = new System.Collections.Generic.List<Entity>();

        /// <summary>The strongest hostile FIELD ARMY this brain has seen in the
        /// last waveVsArmySightingSeconds: per hostile faction, the summed
        /// strength of its soldiers sighted and still alive (decision 105).</summary>
        private static int KnownFieldArmy(EntityManager em, Entity brainEntity, Faction faction, out Faction owner)
        {
            owner = faction;
            if (!em.HasBuffer<EnemySightingRecord>(brainEntity)) return 0;
            var buf = em.GetBuffer<EnemySightingRecord>(brainEntity);
            float simNow = (float)TheWaningBorder.Core.SimClock.Now;
            float maxAge = math.max(1f, Cfg.waveVsArmySightingSeconds);
            System.Span<int> sums = stackalloc int[16];
            for (int i = 0; i < buf.Length; i++)
            {
                var srec = buf[i];
                if (srec.Category != IntelCategory.MilitaryUnit) continue;
                int o = (int)srec.OwnerFaction;
                if (o < 0 || o >= sums.Length || o >= GameSettings.TotalPlayers) continue;
                if (!Alliances.AreHostile(faction, srec.OwnerFaction)) continue;
                if (simNow - srec.LastSeenTime > maxAge) continue;
                if (srec.Enemy == Entity.Null || !em.Exists(srec.Enemy)) continue;
                if (em.HasComponent<RunaiEscort>(srec.Enemy)) continue;   // it guards a wagon, it fields no army
                sums[o] += math.max(0, srec.EstStrength);
            }
            int best = 0;
            for (int o = 0; o < sums.Length; o++)
                if (sums[o] > best) { best = sums[o]; owner = (Faction)o; }
            return best;
        }

        /// <summary>The power of every soldier the faction has, home and away.</summary>
        private int OwnArmyPower(EntityManager em, Faction faction)
        {
            var roster = OwnCombatRoster(em, faction);
            _ownArmyScratch.Clear();
            for (int i = 0; i < roster.Count; i++)
                if (!roster.UnderConstruction(i) && !roster.Verb(i)) _ownArmyScratch.Add(roster.E[i]);
            return AIEngagement.PowerOf(em, _ownArmyScratch);
        }

        private bool TryLaunchAttack(EntityManager em, Entity brainEntity, Faction faction, int minUnits,
            bool strengthGate, ref SimpleAIState aiState, AISettingsSO settings, AISettingsSO.PersonalityBlock personality,
            AIDifficultyProfile profile, float now, out int launchedSize)
        {
            launchedSize = 0;
            // TUTORIAL: the AI never takes the offensive. The tutorial is a
            // real match on the shipped map, so without this the coach was
            // walking a first-time player through worker allocation while a
            // full attack wave arrived — they lose the base before reaching
            // the chapter that explains soldiers.
            //
            // Only OFFENSIVE missions are suppressed. The AI still builds,
            // researches and defends itself, so the "Take the fight out" step
            // has a real enemy that fights back when the player attacks it.
            if (GameSettings.TutorialActive) return false;

            // AGE 0 IS FOR THE AGE-UP (2026-10-02, docs/Design/Age_0.md § The
            // AI and the age-up): before it has aged up, only an Aggressive or
            // Rush AI attacks, and only ONCE — then it saves for its landmark
            // like everyone else.
            if (!HasAgedUp(em, faction))
            {
                var p = em.GetComponentData<AIBrain>(brainEntity).Personality;
                if (!AttacksInAge0(p) || aiState.WaveNumber >= 1) return false;
            }

            // Difficulty knob: no offensive missions before the tier's first-
            // attack time (AoE4: first Hardest attack ≈ 8 min, later on lower
            // tiers). Defense (posture engine) is unaffected.
            if (now < FirstAttackEarliest(em, faction, profile)) return false;

            // Only DEFEND holds the army home. Rebuild used to hold too, and
            // it is the batch-proven hour-long wave freeze: Rebuild means
            // "army below desired", and with desired armies of 90-160 that is
            // the PERMANENT state of a healthy faction — Red (the rusher!)
            // logged "wave 1 BLOCKED, posture Rebuild" from 360 s to 1624 s
            // while 50+ soldiers stood at home. Relentless cadence directive
            // (2026-08-30): a wave launches with what exists; rebuilding
            // happens behind it, not instead of it.
            // A wave is OVERDUE when none has launched for a full cadence
            // window. Overdue waves stop being choosy: the engagement and
            // recon holds below are quality filters, and a filter that holds
            // the army past the cadence IS the "armies trained but never
            // used" bug, so an overdue wave attacks the best target it has.
            bool overdue = now - aiState.WaveStartTime > Cfg.waveOverdueSeconds
                           || aiState.WaveSkipped != 0;   // a second skip is not allowed
            // …except for a personality that only attacks when it is sure to
            // win (Defensive, Game_AI.md § 3b): its waves are never overdue.
            if (personality != null && personality.noOverdueRelease) overdue = false;

            // DEFEND HOLDS THE ARMY HOME — BUT NOT FOREVER (2026-08-31
            // balance investigation). Under sustained raiding a victim sits
            // in Defend permanently, and a permanent wave veto is the
            // passive-victim loop: Green logged ZERO waves in eight matches
            // while being farmed for 242 kills. Past the overdue window the
            // veto yields — a counter-raid at the raider's own ground is
            // usually the best defence there is.
            // THE ALL-IN (§ 6n): home is the home guard's; the army goes.
            bool allIn = AllInArmed(faction);
            // A hostile ascension or dominion countdown is a game already lost
            // unless it is broken: the all-in goes under any strength floor
            // (iteration 2, 2026-11-17 — every BrokenOath all-in held at
            // "strength under the floor" while Purple's Temple ran out the clock).
            // ...ALL-IN OR NOT (decision 114): the countdown outranks every
            // gate on the wave - posture, the growing size bar, the Sanctum
            // claim head count, the field-army comparison, the strength test.
            bool countdownRush = Cfg.allInCountdownIgnoresFloor && HostileCountdownRunning(em, faction);
            bool kingLeads = _kingLeads != Entity.Null;
            // ALLIES STRIKE TOGETHER (decision 114): an allied computer
            // opponent's wave just left - ours leaves now, for the same
            // objective, without waiting to grow.
            Faction rallyAlly = faction; float3 rallyPos = default;
            bool rally = !kingLeads && !countdownRush && aiState.WaveActive == 0
                && TryAlliedRally(faction, now, out rallyAlly, out rallyPos);
            if (aiState.Posture == AIPosture.Defend && !overdue && !allIn && !kingLeads && !countdownRush)
                return false;

            // Pressure posture commits with a slightly smaller wave.
            if (aiState.Posture == AIPosture.Pressure)
                minUnits = math.max(2, minUnits - 1);

            // Need a Hall to know where the army is staging from (used as the
            // "origin" for picking the closest enemy). If no Hall exists we
            // can't pick a target meaningfully — fail silently.
            Entity myHall = FindFactionBuilding<HallTag>(em, faction);
            if (myHall == Entity.Null) return false;
            if (!em.HasComponent<LocalTransform>(myHall)) return false;
            float3 originPos = em.GetComponentData<LocalTransform>(myHall).Position;

            // Find idle military: any UnitTag with a combat class, this faction,
            // no active commands, not currently a battalion *member* (members
            // follow their leader; we issue to the leader only).
            var roster = OwnCombatRoster(em, faction);

            // Units already enrolled in a living mission are never re-drafted.
            var enrolled = _scratchEnrolled;   // pooled, cleared per use
            enrolled.Clear();
            // THE WHOLE ARMY, NO EXCEPTIONS (decision 111): with no wave out,
            // every soldier is drafted - raiders, claim squads, Sanctum and
            // monument squads, economy responders, wall posts, units in a
            // fight. Only a unit inside a tower stays (StripOtherDuties takes
            // the drafted off their old duty once the wave is formed).
            bool everyone = Cfg.sendWholeArmy && aiState.WaveActive == 0;
            if (!everyone)
                foreach (var m in MissionsFor(faction))
                    foreach (var member in m.Members)
                        enrolled.Add(member);

            var idleMilitary = new System.Collections.Generic.List<Entity>();
            // STANDING ARMY (Game_AI.md 6a): every draftable combat unit not
            // already serving a mission — fighting at home and walking
            // included. The tier's standing floor is kept out of it.
            int standing = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                Entity e = roster.E[i];
                if (roster.UnderConstruction(i)) continue;
                if (roster.Verb(i)) continue;   // ritualists are not army
                if (everyone ? IsTowerPosted(e) : IsClaimSquadMember(e)) continue;   // holding ground for a claim
                // Uncommandable bodies (Feraldis House Raiders) cannot be sent
                // anywhere — FeraldisRaiderPatrolSystem owns them and
                // overrides any order the same frame. Drafting them inflates
                // the wave's apparent strength with units that never march.
                if (roster.NoControl(i)) continue;
                // THE MISSION ROSTER IS THE AUTHORITY ON WHO IS BUSY
                // (2026-09-12). This used to exclude anything carrying a move
                // order of any kind, and that quietly starved every wave:
                //
                //   * a mission that times out sends its whole army home with
                //     a formation ATTACK-MOVE, so the release path re-tagged
                //     every member and kept them ineligible for the length of
                //     the walk home -- on Veilmarch, minutes;
                //   * ordinary AI repositioning sets MoveCommand, so a unit
                //     walking anywhere at all was unavailable.
                //
                // Yellow had 137 units and could not find the EIGHT idle it
                // needed to launch. Moving is not busy. Fighting is busy, and
                // a player's own order is untouchable; everything else is a
                // body this brain already owns and may re-task.
                if (enrolled.Contains(e)) continue;          // serving already
                standing++;
                if (!everyone && TransientState.Active<AttackCommand>(em, e)) continue;  // in a fight
                if (TransientState.Active<UserMoveOrder>(em, e)) continue;  // player's
                idleMilitary.Add(e);
            }

            // A WAVE IS A PUSH, NOT A FEEDER (2026-10-05, Game_AI.md 6a): on
            // a tier with waveMinArmyFraction the wave is at least that share
            // of the standing army, so frequent waves stay real pushes.
            if (profile.WaveMinArmyFraction > 0f && !allIn)
                minUnits = math.max(minUnits,
                    (int)math.ceil(standing * math.saturate(profile.WaveMinArmyFraction)));

            // THE STANDING FLOOR IS NEVER DRAFTED (2026-10-05, developer:
            // "Having less time between attacks in higher difficulties should
            // not come at the cost of army count"). A wave draws only the
            // surplus above the tier's standing floor; the units nearest home
            // stay.
            int floor = StandingArmyFloor(em, faction, profile, aiState.DesiredMilitary);
            _lastFloorKept = 0;
            _lastFloor = floor;
            if (floor > 0)
            {
                int canDraft = math.max(0, standing - floor);
                if (idleMilitary.Count > canDraft)
                {
                    _lastFloorKept = idleMilitary.Count - canDraft;
                    // Farthest from home first; the tail (nearest home) stays.
                    var dist = new System.Collections.Generic.Dictionary<Entity, float>(idleMilitary.Count);
                    for (int i = 0; i < idleMilitary.Count; i++)
                    {
                        var u = idleMilitary[i];
                        dist[u] = em.HasComponent<LocalTransform>(u)
                            ? math.distancesq(em.GetComponentData<LocalTransform>(u).Position, originPos) : 0f;
                    }
                    idleMilitary.Sort((a, b) =>
                    {
                        int c = dist[b].CompareTo(dist[a]);
                        return c != 0 ? c : a.Index.CompareTo(b.Index);
                    });
                    idleMilitary.RemoveRange(canDraft, _lastFloorKept);
                }
            }

            // The Shardbound King marches with the wave, whatever the floor.
            if (kingLeads)
            {
                idleMilitary.Remove(_kingLeads);
                idleMilitary.Insert(0, _kingLeads);
            }

            // ENGINES WITH EVERY WAR WAVE (decision 86): the Fortress falls only
            // to siege, so while a war is on the siege program keeps
            // keystoneSiegeMin engines and every idle one marches. The wave
            // never waits for them.
            if (Cfg.keystoneSiegeMin > 0 && TryGetWarVictim(em, faction, out _))
            {
                _engineDemand.TryGetValue((int)faction, out int demandNow);
                _engineDemand[(int)faction] = math.max(demandNow, Cfg.keystoneSiegeMin);
                for (int i = 0; i < roster.Count; i++)
                {
                    Entity e = roster.E[i];
                    if (!em.HasComponent<SiegeTag>(e) || idleMilitary.Contains(e)) continue;
                    if (roster.UnderConstruction(i) || roster.NoControl(i) || enrolled.Contains(e)) continue;
                    if (TransientState.Active<AttackCommand>(em, e) || TransientState.Active<UserMoveOrder>(em, e)) continue;
                    idleMilitary.Add(e);
                }
            }

            // ENGINES FOR A WALLED VICTIM (2026-11-04, § 6x).
            if (_wallBlockedAt.TryGetValue((int)faction, out float wallAt)
                && now - wallAt <= math.max(0f, Cfg.wallEnginesMemorySeconds))
            {
                int needEngines = math.max(1, Cfg.wallBreachMinSiege);
                int siegeIn = 0;
                for (int i = 0; i < idleMilitary.Count; i++)
                    if (em.HasComponent<SiegeTag>(idleMilitary[i])) siegeIn++;
                int engAlive = 0, engEnrolled = 0, engFighting = 0, engHeld = 0;
                if (siegeIn < needEngines)
                    for (int i = 0; i < roster.Count; i++)
                    {
                        Entity e = roster.E[i];
                        if (!em.HasComponent<SiegeTag>(e) || idleMilitary.Contains(e)) continue;
                        engAlive++;
                        if (roster.UnderConstruction(i) || roster.NoControl(i)) { engHeld++; continue; }
                        if (TransientState.Active<AttackCommand>(em, e)) { engFighting++; continue; }
                        if (TransientState.Active<UserMoveOrder>(em, e)) { engHeld++; continue; }
                        if (enrolled.Contains(e))
                        {
                            // AN ENGINE GOES WHERE THE WALL IS (§ 6x): pulled out of
                            // any mission that is not fighting right now (a spent
                            // wave holding a tower, a column still at home).
                            if (!ReleaseEngineFromMissions(faction, e)) { engEnrolled++; continue; }
                        }
                        if (siegeIn >= needEngines) continue;
                        idleMilitary.Add(e);   // the floor never keeps an engine home
                        siegeIn++;
                    }
                if (siegeIn < needEngines)
                {
                    _engineDemand[(int)faction] = needEngines;
                    if ((int)(now / 120f) != (int)((now - Cfg.waveRetrySeconds) / 120f))
                        AILogger.Log(faction, "WAVE",
                            $"wave {aiState.WaveNumber + 1} HELD — the last wave met a wall with no engines; " +
                            $"waiting for {needEngines} ({siegeIn} ready; {engAlive} other engine(s): " +
                            $"{engFighting} fighting, {engEnrolled} in a fighting mission, {engHeld} held; " +
                            "the siege program trains more)");
                    return false;
                }
            }

            TrimSiegeToShare(em, idleMilitary);

            // THE TIER'S LARGEST WAVE (Game_AI.md § 2): Easy never brings a big army.
            if (profile.MaxWaveUnits > 0 && !WaveCapLifted(em, faction))
            {
                minUnits = math.min(minUnits, profile.MaxWaveUnits);
                if (idleMilitary.Count > profile.MaxWaveUnits)
                    idleMilitary.RemoveRange(profile.MaxWaveUnits, idleMilitary.Count - profile.MaxWaveUnits);
            }

            // The wave's minimum is in population, like the army (decision 115).
            int idlePop = PopulationOf(em, idleMilitary);
            if (idlePop < minUnits)
            {
                // THE FORWARD PERSONALITIES COMMIT THEIR CLAIM SQUADS (decision
                // 84): the next try drafts them.
                if (AIPersonalityLookup.TryGet(em, faction, out var fwd)
                    && (fwd == AIPersonality.Rush || fwd == AIPersonality.Aggressive))
                    ReleaseClaimSquadsForWave(faction, minUnits - idlePop,
                        $"the wave is short ({idlePop} of {minUnits} population)");
                return false; // wait for the army
            }

            // WAVES GROW WITH THE GAME (2026-11-16, decision 68 f, developer: "the
            // wave size over time must have an upwards trend!!"). In the decision-68
            // batches the median wave sat at 25 soldiers from minute 20 to 65: a wave
            // left as soon as ten were idle, so the army bled away in waves the size
            // of its last refill and never grew past ~45.
            // COUNTED IN POPULATION, CAPPED BY NOTHING BUT POPULATION (developer's
            // math: farm workers, builders and scouts leave ~240 of the 300 for the
            // army, and cavalry, rams and engines cost 2-5 each, so a head count
            // against a share of the cap was an arbitrary ceiling). The wave's
            // population must reach waveMinPopBase + waveMinPopPerMinute x minutes
            // played — OR the faction has no population left to grow into
            // (waveFullPopSlack free slots or fewer), when everything drafted goes.
            // Only the Shardbound King's escort is exempt. THE ALL-IN TOO (run 4:
            // armed at minute 22 in every AI, it launched 77 of 104 waves as soon
            // as 12 soldiers stood idle, a wave a minute — the trickle that kept
            // every army at ~45): it commits more of the army, not smaller waves.
            // A RUSH ATTACKS WITH WHAT IT HAS (decision 84): until
            // rushWaveGrowthFromSeconds the Rush AI's waves skip the growing
            // population bar; the plain minimum above still holds.
            bool rushEarly = now < Cfg.rushWaveGrowthFromSeconds
                && AIPersonalityLookup.TryGet(em, faction, out var rushWho) && rushWho == AIPersonality.Rush;
            if (!kingLeads && !rushEarly && !countdownRush && !rally && Cfg.waveMinPopPerMinute > 0f)
            {
                int wavePop = idlePop;
                int needPop = (int)(Cfg.waveMinPopBase + Cfg.waveMinPopPerMinute * now / 60f);
                // The bar stops rising at a share of the army the faction can
                // house (decision 115): past that it asked for more than a
                // late army could ever be, and nothing left home.
                if (Cfg.waveMinPopCapShare > 0f)
                    needPop = math.min(needPop,
                        (int)(HousableArmyPopulation(em, faction) * Cfg.waveMinPopCapShare));
                PopulationHelper.TryGetFactionPopulation(faction, out int popUsed, out int popMax);
                bool full = popMax > 0 && popMax - popUsed <= Cfg.waveFullPopSlack;
                bool trimmed = profile.MaxWaveUnits > 0 && idleMilitary.Count >= profile.MaxWaveUnits;
                if (wavePop < needPop && !full && !trimmed)
                {
                    if ((int)(now / 120f) != (int)((now - Cfg.waveRetrySeconds) / 120f))
                        AILogger.Log(faction, "WAVE",
                            $"wave {aiState.WaveNumber + 1} growing — {idleMilitary.Count} soldiers, {wavePop} population " +
                            $"of the {needPop} a wave needs at minute {(int)(now / 60f)} (population {popUsed}/{popMax})");
                    return false;
                }
            }

            // THE SANCTUM WAVE IS A CLAIM (iteration 2, 2026-11-17): on the
            // Sanctum road a wave short of the claim's head count reached the
            // Sanctum and could not take it ("25 soldiers, the claim needs 30"
            // in every iteration-1 match), so it grows to the claim plus
            // sanctumWaveMargin first — unless population is full or the tier trims it.
            if (!kingLeads && !allIn && !countdownRush && !rally && Cfg.victoryPlanEnabled && VictoryPlanOf(faction).Path == VictoryPath.Sanctums)
            {
                int needHeads = TerritoryOwnership.SanctumClaimUnits + math.max(0, Cfg.sanctumWaveMargin);
                PopulationHelper.TryGetFactionPopulation(faction, out int sUsed, out int sMax);
                bool sFull = sMax > 0 && sMax - sUsed <= Cfg.waveFullPopSlack;
                bool sTrim = profile.MaxWaveUnits > 0 && idleMilitary.Count >= profile.MaxWaveUnits;
                if (idleMilitary.Count < needHeads && !sFull && !sTrim)
                {
                    if ((int)(now / 120f) != (int)((now - Cfg.waveRetrySeconds) / 120f))
                        AILogger.Log(faction, "WAVE",
                            $"wave {aiState.WaveNumber + 1} growing for a Sanctum claim — {idleMilitary.Count} of {needHeads} soldiers");
                    return false;
                }
            }

            // M2: scored target selection from intel; legacy ladder fallback.
            Entity target = ChooseAttackTargetScored(
                em, brainEntity, faction, originPos, settings, personality, now,
                out float intelAge, out IntelCategory category);
            bool scored = target != Entity.Null;

            // Wells are never plain-army targets (2026-07-12): the culture's
            // ritualist works them with the army as escort (per-culture
            // endgame systems). A scored BorderNode pick is discarded here —
            // raw waves at wells only fed the crystal spread.
            if (scored && category == IntelCategory.BorderNode)
            {
                target = Entity.Null;
                scored = false;
            }

            if (!scored)
                target = ChooseAttackTarget(em, brainEntity, faction, originPos);
            float3 targetPos = target != Entity.Null
                && em.HasComponent<LocalTransform>(target)
                ? em.GetComponentData<LocalTransform>(target).Position
                : default;

            // GANG UP ON THE LEADER (2026-08-31, equal-win-rate directive).
            // Attack-the-nearest let the strongest faction snowball
            // uncontested: Red won six of the first seven decided matches
            // while its victims fought whoever happened to be adjacent. The
            // wave's designated victim is now the STRONGEST hostile faction
            // — territory weighs heaviest, because territory is the economy
            // — which makes every lead a magnet for pressure from the whole
            // table. The starve doctrine below then picks WHICH of the
            // leader's holdings to hit.
            // …but ONLY against a REAL lead, and never in the closeout
            // (2026-08-31 rev.2). Unconditional gang-up produced 12 quits in
            // 12 matches: any marginal leader absorbed three-way pressure and
            // dropped back, a rubber band that stabilised the table into
            // permanent war. Now: a faction 35%+ ahead of second place draws
            // the table's aggression; otherwise waves fight their own wars —
            // and past the closeout time they hunt the WEAKEST instead, so
            // late games converge on eliminations rather than equilibrium.
            bool sightingObjective = false;

            // OPPORTUNITY OUTRANKS DOCTRINE (2026-08-31 directive: "if they
            // see a stray Hall or resource building it should be targeted").
            // Sightings carry VALUE (category) and STRENGTH (the garrison
            // around a building when it was seen); a high-value report with
            // next to no defense is taken the moment it is known — fresh
            // reports only, since a stray report going on four minutes old
            // describes a base that may have grown teeth.
            // Closeout state is computed FIRST because it gates the
            // opportunity hijack below (2026-09-03): a finishing push must
            // not be diverted to a stray eco hut — in the logged 51-minute
            // match, exactly ONE of Blue's 8 launches used closeout doctrine
            // because the opportunity block ran first and overwrote it.
            int hostiles = 0;
            for (int i = 0; i < GameSettings.TotalPlayers; i++)
            {
                var f = (Faction)i;
                if (f != faction && Alliances.AreHostile(faction, f)
                    && FindFactionBuilding<HallTag>(em, f) != Entity.Null)
                    hostiles++;
            }
            bool closeout = hostiles <= 1 || now > Cfg.closeoutAfterSeconds;
            // FINISH THE BEATEN (§ 6u): no stray-building detour, no income
            // ranking — the wave goes for the beaten victim's capital.

            bool opportunity = false;
            if (!closeout && em.HasBuffer<EnemySightingRecord>(brainEntity))
            {
                var sbuf = em.GetBuffer<EnemySightingRecord>(brainEntity);
                float simNow = (float)TheWaningBorder.Core.SimClock.Now;
                int bestVal = 0; float bestD2 = float.MaxValue;
                EnemySightingRecord pick = default;
                for (int i = 0; i < sbuf.Length; i++)
                {
                    var s = sbuf[i];
                    if (!Alliances.AreHostile(faction, s.OwnerFaction)) continue;
                    if (!WarAllows(em, faction, s.OwnerFaction)) continue;   // § 6i
                    int val = s.Category == IntelCategory.Hall ? 2
                            : s.Category == IntelCategory.EcoBuilding ? 1 : 0;
                    if (val == 0) continue;
                    if (s.EstStrength > Cfg.strayDefenseMax) continue;
                    if (simNow - s.LastSeenTime > Cfg.opportunityMaxAgeSeconds) continue;
                    float dx = s.Position.x - originPos.x, dz = s.Position.z - originPos.z;
                    float d2 = dx * dx + dz * dz;
                    if (val < bestVal || (val == bestVal && d2 >= bestD2)) continue;
                    bestVal = val; bestD2 = d2; pick = s;
                }
                if (bestVal > 0)
                {
                    target = (pick.Enemy != Entity.Null && em.Exists(pick.Enemy))
                        ? pick.Enemy : Entity.Null;
                    targetPos = pick.Position;
                    scored = false;
                    sightingObjective = true;
                    opportunity = true;
                    _lastDoctrine = $"opportunity: stray " +
                        (pick.Category == IntelCategory.Hall ? "capital" : "eco building") +
                        $" of {pick.OwnerFaction}, garrison {pick.EstStrength}, " +
                        $"sighted {(int)(simNow - pick.LastSeenTime)}s ago";
                }
            }

            Faction waveVictim = faction;   // the wave's designated victim (6f sisters)
            if (!opportunity)
            {
                // A DUEL IS ALWAYS THE CLOSEOUT (2026-08-31 rev.3): with one
                // hostile side left there is nobody else to police, and the
                // clock threshold alone armed too late under batch CPU
                // contention (the AI clock runs slow when six matches share
                // a machine) — 11 of 12 matches quit with duels unresolved.
                // (hostiles/closeout computed above the opportunity block.)
                _lastDoctrine = "own war (no real lead)";
                // THREAT x OPPORTUNITY / DISTANCE, PLUS THE BORDER (2026-11-03,
                // § 6x): the fixed "weakest / leader" ladder sent 68 % of wars at
                // someone other than the nearest neighbour.
                Faction victim = ScoredVictim(em, faction, closeout, out string victimWhy);
                if (victim != faction && victimWhy != null && _victimLast != victim)
                {
                    _victimLast = victim;
                    AILogger.Log(faction, "VICTIM", victimWhy);
                }
                // ONE WAR AT A TIME (§ 6i): the war already on outranks the
                // doctrine's pick of the moment.
                victim = CommitWarVictim(em, faction, victim, now);
                // Its soldiers stand on its Sanctums: its capital (Game_AI.md § 6aa).
                bool strikeHome = VictoryStrikeHome(faction, out Faction strikeVictim);
                if (strikeHome) victim = strikeVictim;
                waveVictim = victim;
                if (victim != faction && TryShardrootObjective(em, faction, victim, out Entity hEnt, out float3 hPos))
                {
                    // § 6p: the holder itself — carrier, Shardbound King or
                    // the enshrining Temple (the ascension's clock is on).
                    target = hEnt;
                    targetPos = hPos;
                    scored = false;
                    sightingObjective = true;
                    _lastDoctrine = $"{victim} holds the Shardroot — everyone against it";
                }
                else if (victim != faction && Cfg.warTargetsKeystones
                    && (TryNearestKeystoneSighting(em, brainEntity, victim, originPos,
                            out float3 kPos, out Entity kEnt, out string kWhat)
                        || TryVictimStartCapital(em, faction, victim, originPos,
                            out kPos, out kEnt, out kWhat)))
                {
                    // THE CAPITAL AND THE RELIGION BUILDINGS (decision 86,
                    // developer: "The capital and the religion buildings"): the
                    // war goes for what ends the victim — its Fortress, Temple,
                    // landmark and sect buildings — not its outlying huts.
                    target = kEnt;
                    targetPos = kPos;
                    scored = false;
                    sightingObjective = true;
                    _lastDoctrine = $"war on {victim}: its {kWhat}";
                }
                else if (victim != faction)
                {
                    // The KNOWN world only: the victim's Hall as the scouts
                    // last reported it. No sighting means the scouts owe us
                    // intel before the army owes anyone a march.
                    // THE HOLDINGS OUTSIDE THE WALLS FIRST (2026-10-05,
                    // Game_AI.md 6a). Every capital on a developed board sits
                    // behind 150-240 wall pieces and the Wall Rule keeps
                    // infantry off them, so a wave sent at a Hall stood under
                    // the towers until its clock ran out (M6: 87 units, 480 s,
                    // 3 kills). The victim's eco and military buildings on
                    // ground without its capital are what pay for that wall;
                    // they are reachable, and the raze chain presses on from
                    // there. The Hall is the objective only when nothing else
                    // of the victim's is known.
                    // GO FOR THE THROAT (§ 6i): a beaten victim's outlying
                    // buildings are what it rebuilds; its Hall is what ends it.
                    // (8-player batch 2026-10-07: seven AIs at war with one
                    // faction for an hour, every wave sent at a rebuilt hut
                    // outside its walls, the Fortress untouched until 69 min.)
                    bool crippled = closeout && Cfg.crippledTerritories > 0
                        && TerritoriesHeld(victim) <= Cfg.crippledTerritories;
                    if (crippled) _lastDoctrine = $"closeout: {victim} is beaten — for the throat";
                    if (strikeHome)
                    {
                        crippled = true;
                        _lastDoctrine = $"{victim} holds its Sanctums with its army — for its capital";
                    }
                    if (!crippled && TryNearestUnwalledSighting(em, brainEntity, faction, victim, originPos, now,
                            out float3 uPos, out Entity uEnt, out string uWhat))
                    {
                        target = uEnt;
                        targetPos = uPos;
                        scored = false;
                        sightingObjective = true;
                        _lastDoctrine = (closeout
                            ? $"closeout: war on {victim} ({PreyReason(faction, victim) ?? "the war's target"})"
                            : $"{victim} leads the board")
                            + $", {uWhat} outside its walls";
                    }
                    else if (TryNearestHallSighting(em, brainEntity, victim, originPos,
                            out float3 sPos, out float sAge, out Entity sEnt))
                    {
                        target = sEnt;          // may be Null: location march
                        targetPos = sPos;
                        scored = false;
                        sightingObjective = true;
                        _lastDoctrine = (closeout
                            ? $"closeout: war on {victim} ({PreyReason(faction, victim) ?? "the war's target"})"
                            : $"{victim} leads the board")
                            + $", Hall sighted {(int)sAge}s ago";
                    }
                    else if (closeout)
                    {
                        // FINISH ANYWAY (2026-09-03). In the closeout, "no
                        // sighting" used to fall through to the generic target
                        // ladder — whose first rung is enemy WORKERS — so the
                        // "kill the weakest" wave marched at a random midfield
                        // worker while Blue logged "want Red but no Hall
                        // sighting — scouts first" seven times and never
                        // finished a 135-vs-29 board. Start positions are
                        // public knowledge (the start-hall fallback already
                        // exists for exactly this), so the killing push goes
                        // to the nearest hostile start Hall.
                        Entity sh = FindEnemyStartHall(em, faction, originPos, victim);
                        if (sh == Entity.Null
                            && TryVictimGround(em, victim, originPos, new float3(float.MaxValue),
                                   out float3 vgPos, out string vgWhat))
                        {
                            target = Entity.Null;     // a location march: what holds it is fought there
                            targetPos = vgPos;
                            scored = false;
                            sightingObjective = true;
                            _lastDoctrine = $"closeout: no sighting of {victim} — marching on {vgWhat}";
                        }
                        else if (sh != Entity.Null && em.HasComponent<LocalTransform>(sh))
                        {
                            target = sh;
                            targetPos = em.GetComponentData<LocalTransform>(sh).Position;
                            scored = false;
                            sightingObjective = true;
                            _lastDoctrine = $"closeout: no sighting of {victim} — " +
                                "marching on the nearest hostile start Hall";
                        }
                        else
                        {
                            aiState.HasReconRequest = 1;
                            aiState.ReconTarget = originPos;
                            AILogger.Log(faction, "WAVE",
                                $"closeout wants {victim} but no Hall stands at any start — scouts first");
                        }
                    }
                    else if (TryVictimGround(em, victim, originPos, new float3(float.MaxValue),
                                 out float3 vgPos2, out string vgWhat2))
                    {
                        target = Entity.Null;
                        targetPos = vgPos2;
                        scored = false;
                        sightingObjective = true;
                        _lastDoctrine = $"{victim} leads the board, no sighting — marching on {vgWhat2}";
                    }
                    else
                    {
                        aiState.HasReconRequest = 1;
                        aiState.ReconTarget = originPos;   // director picks the zone
                        AILogger.Log(faction, "WAVE",
                            $"want {victim} but no Hall sighting — scouts first");
                    }
                }

                // THE ENEMY'S INCOME, NOT THE NEAREST THING (2026-10-05,
                // Game_AI.md 6f). On an income-targeting tier the main
                // objective is the most valuable known income building of
                // the victim (any hostile when nobody leads) — an extractor
                // outside its walls before a house, a house before a march
                // on the capital. The late-game finishing doctrine (past
                // closeoutAfterSeconds) keeps precedence; the hostile-count
                // closeout does NOT, because a duel is "closeout" from the
                // first second and the smoke match showed Expert marching
                // blind on the start Hall for 25 minutes with the doctrine
                // never firing. The opportunity hijack above is already an
                // income strike.
                if (profile.IncomeTargeting && now <= Cfg.closeoutAfterSeconds)
                {
                    RankIncomeTargets(em, brainEntity, faction, victim, originPos, now,
                        personality != null ? personality.riskMultiplier : 1f, settings, _scratchIncome);
                    if (_scratchIncome.Count > 0)
                    {
                        var top = _scratchIncome[0];
                        target = top.Ent;
                        targetPos = top.Pos;
                        scored = false;
                        sightingObjective = true;
                        _lastDoctrine = $"income: {top.Owner}'s {top.What}" +
                            (victim != faction ? $" ({victim} leads the board)" : "");
                    }
                }
            }

            // (Starve-then-storm now emerges from the sighting picker: the
            // NEAREST known Hall of the victim is naturally the border
            // expansion, so waves eat outward income first without any
            // omniscient expansion lookup — 2026-08-31 intel-flow rev.)

            // ── CAN WE ACTUALLY WIN THERE? ──────────────────────────────
            // The wave gate above is a COUNT ("do I have minUnits idle"),
            // which says nothing about what is waiting. Assess the objective:
            // hostile army AND hostile buildings, because a Hall is a
            // multi-target gun on 2400 HP and used to score zero
            // (AIEngagement). Refusing here keeps the army home to grow
            // instead of feeding it in piecemeal — the "attacks next to the
            // enemy Hall and is always outnumbered" report, 2026-08-18.
            // A SANCTUM IS A WAVE OBJECTIVE (decision 68, 2026-11-16): the
            // dedicated Sanctum army is gone. A held Sanctum under threat or just
            // lost comes first; otherwise a Sanctum worth more than the base
            // target (the victory plan and distance decide) takes the wave.
            int sanctumT = -1;
            if (!kingLeads
                && TrySanctumObjective(em, faction, originPos,
                       target != Entity.Null || sightingObjective, targetPos, idleMilitary.Count, now,
                       out int sT, out float3 sanctumPos, out string sWhy))
            {
                target = Entity.Null;     // a location march: what holds it is fought there
                targetPos = sanctumPos;
                scored = false;
                sightingObjective = true;
                sanctumT = sT;
                _lastDoctrine = sWhy;
            }
            // ALLIES STRIKE TOGETHER (decision 114): the ally's objective.
            if (rally)
            {
                target = Entity.Null;
                targetPos = rallyPos;
                scored = false;
                sightingObjective = true;
                sanctumT = -1;
                _lastDoctrine = $"with {rallyAlly}: its wave marches on this objective";
            }

            // Nothing scored, nothing sighted: there is no war to march to.
            if (target == Entity.Null && !sightingObjective) return false;

            // NO BLIND DISPATCH (2026-08-31 directive). Whatever picked the
            // objective, the army does not march on ground nobody has seen:
            // the wave converts into a recon request instead, and the scout
            // director earns the intel first.
            //
            // ...BUT NEVER FOR LONG (2026-10-05, Game_AI.md 6a). Yellow, the
            // last strong side on SunderedCrown, held 193 units at home for
            // the rest of the match logging "holding — no intel on (75,75)"
            // every think: the scouts could not get through the curse to the
            // last enemy's START position — ground every player knows. A
            // start position is public knowledge, so the wave advances at
            // once; any other unseen objective holds for recon at most
            // waveIntelHoldMaxSeconds, then the army advances itself and
            // fights what it meets on the way (the tactical layer engages
            // the curse like anyone else). Recon keeps running alongside.
            bool blindAdvance = false;
            if (!IsKnownGround(faction, targetPos))
            {
                aiState.ReconTarget = targetPos;
                aiState.HasReconRequest = 1;
                bool publicStart = IsStartPosition(targetPos);
                float heldFor = NoteWaveIntelHold(faction, targetPos, now);
                if (!publicStart && heldFor < Cfg.waveIntelHoldMaxSeconds)
                {
                    AILogger.Log(faction, "WAVE",
                        $"holding — no intel on ({targetPos.x:0},{targetPos.z:0}); recon requested");
                    return false;
                }
                blindAdvance = true;
                AILogger.Log(faction, "WAVE",
                    $"advancing without intel on ({targetPos.x:0},{targetPos.z:0}) after {(int)heldFor}s" +
                    (publicStart ? " (a start position: public knowledge)" : " (recon timed out)"));
            }
            else _waveIntelHold.Remove((int)faction);

            // A CAPITAL IS LEFT ALONE UNTIL ITS OWNER STARTS IT (Game_AI.md § 2): a new
            // player can lose outer buildings to Easy, not the game.
            if (profile.SpareCapitals != 0 && !kingLeads
                && TryCapitalAt(em, faction, targetPos, target, out Faction capitalOwner)
                && TheWaningBorder.Core.Diagnostics.FactionPressureLedger.PressureOn(faction, capitalOwner, Cfg.spareCapitalMemorySeconds, now) <= 0f)
            {
                if (TryNearestUnwalledSighting(em, brainEntity, faction, capitalOwner, originPos, now,
                        out float3 outerPos, out Entity outerEnt, out string outerWhat))
                {
                    target = outerEnt;
                    targetPos = outerPos;
                    _lastDoctrine = $"sparing {capitalOwner}'s capital: {outerWhat}";
                }
                else
                {
                    AILogger.Log(faction, "WAVE", $"wave {aiState.WaveNumber + 1} held — only {capitalOwner}'s capital is known, and it has not attacked us");
                    return false;
                }
            }

            // SIZED AGAINST THE ARMY IT HAS SEEN (decision 105, 2026-11-20). A
            // Rush launched as soon as twenty stood idle: 23 and then 29
            // soldiers into a player it had itself logged at 47, each wave
            // destroyed in turn. The wave waits at home, and the army target
            // rises, while it is weaker than the strongest hostile FIELD ARMY
            // sighted lately — not the defence at the objective, which is the
            // hold decision 91 removed — bounded by waveVsArmyMaxHoldSeconds
            // and by a full population. A Rush's first wave goes regardless.
            if (Cfg.waveVsArmyRatio > 0f && !kingLeads && !countdownRush && !rally && !profile.AttacksBlind)
            {
                if (_fieldArmyEpoch != SimCadence.Epoch) { _fieldArmyEpoch = SimCadence.Epoch; _fieldArmyHoldSince.Clear(); }
                int fk = (int)faction;
                bool firstRush = aiState.WaveNumber == 0
                    && AIPersonalityLookup.TryGet(em, faction, out var firstWho) && firstWho == AIPersonality.Rush;
                int foe = KnownFieldArmy(em, brainEntity, faction, out Faction foeOwner);
                int mine = AIEngagement.PowerOf(em, idleMilitary);
                float needPower = foe * Cfg.waveVsArmyRatio;
                PopulationHelper.TryGetFactionPopulation(faction, out int faPop, out int faMax);
                bool faFull = faMax > 0 && faMax - faPop <= Cfg.waveFullPopSlack;
                if (!firstRush && !faFull && foe > 0 && mine < needPower)
                {
                    if (!_fieldArmyHoldSince.TryGetValue(fk, out float since)) _fieldArmyHoldSince[fk] = since = now;
                    if (now - since < Cfg.waveVsArmyMaxHoldSeconds)
                    {
                        int perUnit = math.max(1, mine / math.max(1, idleMilitary.Count));
                        int want = CountAliveMilitary(em, faction)
                                   + math.max(1, (int)math.ceil((needPower - mine) / perUnit));
                        want = math.min(want, math.max(1, profile.SustainArmyCap));
                        if (aiState.DesiredMilitary < want) aiState.DesiredMilitary = want;
                        if ((int)(now / 60f) != (int)((now - Cfg.waveRetrySeconds) / 60f))
                            AILogger.Log(faction, "WAVE",
                                $"wave {aiState.WaveNumber + 1} growing — strength {mine} ({idleMilitary.Count} soldiers) " +
                                $"against {foeOwner}'s field army of {foe} seen in the last {Cfg.waveVsArmySightingSeconds:0}s " +
                                $"(needs x{Cfg.waveVsArmyRatio:0.00}; goes anyway in {Cfg.waveVsArmyMaxHoldSeconds - (now - since):0}s)");
                        return false;
                    }
                    AILogger.Log(faction, "WAVE",
                        $"wave {aiState.WaveNumber + 1} goes short — strength {mine} against {foeOwner}'s {foe} " +
                        $"after {now - since:0}s of growing");
                }
                _fieldArmyHoldSince.Remove(fk);
            }

            var assault = AIEngagement.AssessAssault(em, faction, idleMilitary, targetPos);

            // THE PUSH DECIDES IN THE FIELD (decision 91): with waveStrengthHolds
            // off, a wave that has its size is not held at home for reading
            // weaker than the defence (the skip, the late strength test, the
            // all-in floor, the unfavourable and overdue holds). 31 holds and 15
            // timeouts against 3 objectives razed in the measured match.
            bool strengthHolds = Cfg.waveStrengthHolds;
            if (!strengthHolds) strengthGate = false;

            // A WAVE MAY BE SKIPPED, ONCE (2026-11-04, developer: "may skip a wave
            // if it believes the army is much weaker than target and wait 3
            // minutes, but it can never skip two waves"). This replaced the strength
            // gate, which could hold an army indefinitely.
            if (strengthHolds && !kingLeads && !profile.AttacksBlind && aiState.WaveSkipped == 0)
            {
                int knownNow = KnownDefenceAt(em, brainEntity, faction, targetPos, assault);
                if (assault.MyPower < knownNow * Cfg.waveSkipStrengthRatio)
                {
                    aiState.WaveSkipped = 1;
                    aiState.WaveSkipUntil = now + Cfg.waveSkipSeconds;
                    AILogger.Log(faction, "WAVE",
                        $"wave {aiState.WaveNumber + 1} SKIPPED — strength {assault.MyPower} " +
                        $"({idleMilitary.Count} units) vs known defence {knownNow} at " +
                        $"({targetPos.x:0},{targetPos.z:0}); the next goes in {Cfg.waveSkipSeconds:0}s, whatever it faces");
                    return false;
                }
            }

            // The strength ratio every late test reads: the config's, by the
            // tier's strengthWaveRatioScale (Game_AI.md § 2) and the
            // personality's riskMultiplier (the same appetite for risk the
            // target scorer reads).
            float gateRatio = Cfg.strengthWaveRatio
                              * math.max(0.1f, ProfileOf(faction).StrengthWaveRatioScale)
                              * math.max(0.1f, personality != null ? personality.riskMultiplier : 1f);

            // THE LATE WAVE IS A STRENGTH TEST (2026-10-04, Game_AI.md 6a).
            // Past strengthWaveAfterSeconds the army goes when its power beats
            // the best known defence by strengthWaveRatio (scaled by the
            // personality's riskMultiplier, the same appetite for risk the
            // target scorer reads) -- and not before, overdue or not.
            if (strengthGate && !kingLeads)
            {
                int known = KnownDefenceAt(em, brainEntity, faction, targetPos, assault);
                float ratio = gateRatio;
                float need = known * ratio;
                // An army at the population ceiling cannot grow into the
                // ratio, so it goes with everything it has -- what the old
                // full-population rule asked for, kept as the release valve.
                PopulationHelper.TryGetFactionPopulation(faction, out int sgPop, out int sgMax);
                bool atCeiling = sgMax > 0 && sgPop >= sgMax;
                // THE ALL-IN (§ 6n) holds only against an objective that
                // outweighs the army allInMaxEnemyRatio times over.
                // ...AND NEVER UNDER A REAL FLOOR (2026-11-02, § 6n). "Everything"
                // was 7 units at 471 power into a 1,140 tower nest, seven waves
                // in a row, in the 2026-11-02 YielLymwerra match. The all-in
                // launches short of the full test, but not under
                // allInStrengthFloor of it; held, it raises the army target.
                bool allInGo = allIn && (countdownRush || known < assault.MyPower * math.max(1f, Cfg.allInMaxEnemyRatio)
                               && assault.MyPower >= need * math.max(0f, Cfg.allInStrengthFloor));
                if (assault.MyPower < need && !atCeiling && !allInGo && !countdownRush && !rally)
                {
                    // At least as large as the defence demands, so the army
                    // the faction keeps growing is the one that can win.
                    int perUnit = math.max(1, assault.MyPower / math.max(1, idleMilitary.Count));
                    int want = CountAliveMilitary(em, faction)
                               + math.max(1, (int)math.ceil((need - assault.MyPower) / perUnit));
                    // ...never past the tier's army cap (Game_AI.md 2): this
                    // is how Easy's "cap of 60" read 83 in the v16 pair.
                    want = math.min(want, math.max(1, profile.SustainArmyCap));
                    if (aiState.DesiredMilitary < want) aiState.DesiredMilitary = want;
                    if ((int)(now / 120f) != (int)((now - Cfg.waveRetrySeconds) / 120f))
                        AILogger.Log(faction, "WAVE",
                            $"wave {aiState.WaveNumber + 1} HELD at {(int)now}s — strength " +
                            $"{assault.MyPower} ({idleMilitary.Count} idle) vs known defence {known} " +
                            $"at ({targetPos.x:0},{targetPos.z:0}) needs x{ratio:0.00} = {need:0}" +
                            (allIn ? $" (all-in floor {need * Cfg.allInStrengthFloor:0})" : ""));
                    return false;
                }
                AILogger.Log(faction, "WAVE", assault.MyPower >= need
                    ? $"strength {assault.MyPower} beats known defence {known} x{ratio:0.00} — launching"
                    : atCeiling
                    ? $"strength {assault.MyPower} short of {need:0} but population is full " +
                      $"({sgPop}/{sgMax}) — launching with everything"
                    : $"ALL-IN: strength {assault.MyPower} short of {need:0} but known defence {known} " +
                      $"is under x{Cfg.allInMaxEnemyRatio:0.0} — launching with everything");
            }
            else if (strengthHolds && allIn && !assault.ShouldFight && !countdownRush
                     && assault.Ratio > math.max(1f, Cfg.allInMaxEnemyRatio))
            {
                AILogger.Log(faction, "WAVE",
                    $"ALL-IN hold — assault at ({targetPos.x:0},{targetPos.z:0}) reads {assault.Ratio:0.00} " +
                    $"against, past x{Cfg.allInMaxEnemyRatio:0.0}");
                return false;
            }
            else if (strengthHolds && allIn && !assault.ShouldFight && !countdownRush && Cfg.allInStrengthFloor > 0f
                     && assault.MyPower < assault.EnemyPower * gateRatio * Cfg.allInStrengthFloor)
            {
                // The same floor before the late strength gate opens (§ 6n).
                AILogger.Log(faction, "WAVE",
                    $"ALL-IN hold — strength {assault.MyPower} under the floor " +
                    $"{assault.EnemyPower * gateRatio * Cfg.allInStrengthFloor:0} at ({targetPos.x:0},{targetPos.z:0})");
                return false;
            }
            else if (allIn && !assault.ShouldFight)
                AILogger.Log(faction, "WAVE",
                    $"ALL-IN — attacking at ratio {assault.Ratio:0.00} (committed)");
            else if (strengthHolds && target != Entity.Null && !assault.ShouldFight && !overdue && !kingLeads && !profile.AttacksBlind)
            {
                AILogger.Log(faction, "WAVE",
                    $"hold — assault at ({targetPos.x:0},{targetPos.z:0}) unfavourable: " +
                    $"mine {assault.MyPower} vs {assault.EnemyPower} " +
                    $"(army {assault.EnemyMobilePower} + defences {assault.EnemyStaticPower}), " +
                    $"ratio {assault.Ratio:0.00}");
                return false;
            }
            else if (strengthHolds && !assault.ShouldFight && !kingLeads && !profile.AttacksBlind && Cfg.waveOverdueMaxRatio > 0f && assault.Ratio > Cfg.waveOverdueMaxRatio)
            {
                // OVERDUE IS NOT SUICIDAL (2026-10-05, Game_AI.md 6a). The
                // overdue release used to override the assessment outright:
                // Expert sent its first wave, 13 units, into a base it had
                // read at 1,790 power against its 701 (ratio 2.34) and lost
                // the lot at minute 15. Past the cap the wave keeps holding
                // and the army keeps growing; the strength gate takes over
                // past strengthWaveAfterSeconds.
                AILogger.Log(faction, "WAVE",
                    $"overdue, but the assault at ({targetPos.x:0},{targetPos.z:0}) reads {assault.Ratio:0.00} " +
                    $"against, past the overdue cap {Cfg.waveOverdueMaxRatio:0.00} — holding");
                return false;
            }
            else if (!assault.ShouldFight)
                AILogger.Log(faction, "WAVE",
                    $"overdue — attacking anyway at ratio {assault.Ratio:0.00} " +
                    $"(cadence beats caution past {(int)Cfg.waveOverdueSeconds}s)");

            // PURSUE THE CURSE (2026-08-04): when the corridor to the enemy
            // is buried under deep crust, a wave dies mid-field without ever
            // fighting (log-proven stall — both armies bleeding out between
            // the bases). The blocking anchor IS the objective — but the
            // anchor an army can actually KILL depends on culture: only
            // Feraldis breaks wells (rev.2 same day: wells are untargetable
            // for everyone else); Age 0 / Alanthor / Runai waves reroute
            // onto the nearest live SmallNode instead — its death collapses
            // its held crust (the tether) all the same.
            bool rerouted = false;
            if (CurseBlocksCorridor(em, originPos, targetPos))
            {
                float3 mid = (originPos + targetPos) * 0.5f;
                Entity anchor;
                float3 anchorPos;
                if (IsFeraldisCulture(em, faction))
                    anchor = FindNearestActiveWell(em, mid, out anchorPos);
                else
                    anchor = FindNearestSmallNode(em, faction, mid, out anchorPos);
                if (anchor != Entity.Null)
                {
                    target = anchor;
                    targetPos = anchorPos;
                    scored = false;
                    rerouted = true;
                    AILogger.Log(faction, "WAVE",
                        $"corridor cursed — wave rerouted to the curse anchor at ({anchorPos.x:0},{anchorPos.z:0})");
                }
            }

            // M3 scout-then-strike: assault targets (halls / military
            // buildings) with stale intel get a recon pass first — march in
            // blind and the army may walk into a fresh garrison.
            // ANTI-STAGNATION: only when a living scout exists to serve the
            // request — with all scouts dead this gate deadlocked the build
            // order at its LaunchAttack step forever.
            if (scored && !overdue && !blindAdvance
                && (category == IntelCategory.Hall || category == IntelCategory.MilitaryBuilding)
                && intelAge > settings.reconMaxIntelAge
                && CountScouts(em, faction) > 0)
            {
                aiState.ReconTarget = targetPos;
                aiState.HasReconRequest = 1;
                return false;
            }

            // ── Raid split (AoE4-style harass encounter) ──
            // With enough surplus beyond the wave threshold, peel off the
            // fastest few units as a raid party aimed at the enemy ECONOMY
            // (workers / eco buildings) while the main army takes the scored
            // objective. Two simultaneous pressure points instead of one blob.
            var missions = MissionsFor(faction);
            int raidSize = RaidPartySize(personality);
            if (!rerouted && personality.raidingEnabled && !Cfg.sendWholeArmy
                && idleMilitary.Count >= minUnits + raidSize + Cfg.raidSurplus)
            {
                Entity raidTarget = ChooseAttackTargetScored(
                    em, brainEntity, faction, originPos, settings, personality, now,
                    out _, out _, ecoOnly: true);
                if (raidTarget != Entity.Null && raidTarget != target
                    && em.HasComponent<LocalTransform>(raidTarget))
                {
                    // Fastest units make the raid party.
                    idleMilitary.Sort((a, b) =>
                    {
                        float sa = em.HasComponent<MoveSpeed>(a) ? em.GetComponentData<MoveSpeed>(a).Value : 0f;
                        float sb = em.HasComponent<MoveSpeed>(b) ? em.GetComponentData<MoveSpeed>(b).Value : 0f;
                        return sb.CompareTo(sa);
                    });
                    float3 raidPos = em.GetComponentData<LocalTransform>(raidTarget).Position;
                    var raid = new Mission
                    {
                        Type = MissionType.Raid,
                        Target = raidTarget,
                        TargetPos = raidPos,
                        StartTime = now,
                    };
                    for (int i = 0; i < raidSize && idleMilitary.Count > 0; i++)
                    {
                        Entity u = idleMilitary[0];
                        idleMilitary.RemoveAt(0);
                        raid.Members.Add(u);
                    }
                    // One formation, not a per-unit stream (AICommon.IssueGroupOrder).
                    AICommon.IssueGroupOrder(em, raid.Members, raidPos, attackMove: true);
                    missions.Add(raid);
                }
            }

            // ── Main attack mission(s) ──
            // The army marches through the FORMATION pipeline (virtual leader,
            // type-ranked slots, slowest-member speed) — the same machinery
            // player group orders use (DispatchArmy).
            //
            // MANY ARMIES, MANY DIRECTIONS (2026-10-05, Game_AI.md 6f). A tier
            // with concurrentArmies above one splits the draft into that many
            // bodies: the main army takes the objective chosen above, each
            // sister army an income objective of the same victim on its own
            // approach bearing (PickSisterTargets), and the group stages,
            // then strikes together (GroupReadyToStrike). The units nearest
            // each objective form its army. Fewer armies launch when the
            // draft cannot give each armyMinUnits, or when no second
            // objective separates enough from the first.
            var sisters = new System.Collections.Generic.List<IncomeTarget>();
            int armies = math.max(1, profile.ConcurrentArmies);
            // A MAIN ARMY AND RAIDING PARTIES, NOT EQUAL THIRDS (2026-11-04). Expert split
            // a 92-unit wave into three armies of 30: each met the defence alone and
            // retreated, and it could not beat a passive stand-in in an hour.
            // ...and no raiding parties while a hostile countdown runs: the
            // whole wave goes at the clock (iteration 2, 2026-11-17).
            if (armies > 1 && !rerouted && !Cfg.sendWholeArmy && !HostileCountdownRunning(em, faction)
                && idleMilitary.Count >= math.max(1, Cfg.sisterMinWaveUnits))
                PickSisterTargets(em, brainEntity, faction, originPos, target, targetPos, waveVictim, now,
                    idleMilitary, armies, armies - 1,
                    personality != null ? personality.riskMultiplier : 1f, settings, sisters);
            int bodies = 1 + sisters.Count;
            int group = bodies > 1 ? ++_nextArmyGroup : 0;
            int share = (int)math.floor(idleMilitary.Count * math.saturate(Cfg.sisterArmyShare));

            var pool = new System.Collections.Generic.List<Entity>(idleMilitary);
            if (kingLeads) pool.Remove(_kingLeads);   // the main army's, below
            var launched = new System.Collections.Generic.List<Mission>(bodies);
            for (int k = 0; k < sisters.Count; k++)
            {
                var t = sisters[k];
                float3 tp = t.Pos;
                pool.Sort((a, b) =>
                {
                    float da = em.HasComponent<LocalTransform>(a)
                        ? math.distancesq(em.GetComponentData<LocalTransform>(a).Position, tp) : float.MaxValue;
                    float db = em.HasComponent<LocalTransform>(b)
                        ? math.distancesq(em.GetComponentData<LocalTransform>(b).Position, tp) : float.MaxValue;
                    int c = da.CompareTo(db);
                    return c != 0 ? c : a.Index.CompareTo(b.Index);
                });
                var sister = new Mission
                {
                    Type = MissionType.Attack,
                    Target = t.Ent,
                    TargetPos = t.Pos,
                    StartTime = now,
                    Group = group,
                };
                for (int i = 0; i < share && pool.Count > 0; i++)
                {
                    sister.Members.Add(pool[0]);
                    pool.RemoveAt(0);
                }
                launched.Add(sister);
            }
            var attack = new Mission
            {
                Type = MissionType.Attack,
                Target = target,
                TargetPos = targetPos,
                StartTime = now,
                Group = group,
                Primary = true,
                SanctumTerritory = sanctumT,
            };
            if (kingLeads) attack.Members.Add(_kingLeads);   // at the head
            attack.Members.AddRange(pool);
            launched.Add(attack);
            launchedSize = idleMilitary.Count;
            // A wave of our own choosing calls the allies (a joiner does not).
            if (!rally && !kingLeads) PostRally(faction, targetPos, now);
            if (everyone) StripOtherDuties(faction, idleMilitary, launched);
            if (_lastFloor > 0)
                AILogger.Log(faction, "WAVE",
                    $"standing floor {_lastFloor} kept ({standing - launchedSize} standing at home, " +
                    $"{_lastFloorKept} idle held back; wave {launchedSize}, min {minUnits})");
            if (bodies > 1)
                AILogger.Log(faction, "WAVE",
                    $"wave of {bodies} armies against {waveVictim}: " +
                    string.Join(", ", sisters.ConvertAll(s => $"{s.What} at ({s.Pos.x:0},{s.Pos.z:0})")) +
                    $" and the main objective at ({targetPos.x:0},{targetPos.z:0})");

            // The main army is dispatched LAST so it sits after its sisters
            // in the list; columns come later still (TryMergeIntoArmy).
            for (int k = 0; k < launched.Count; k++)
            {
                var a = launched[k];
                string doctrine = a.Primary ? _lastDoctrine
                    : $"income: {sisters[k].Owner}'s {sisters[k].What}, a second direction";
                DispatchArmy(em, faction, a, originPos, now, doctrine, bodies);
            }

            // Remember where this wave went so newly-finished units can be
            // fed into it (ReinforceActiveWave). Without this a wave was a
            // one-shot: everything trained after launch stood in the base
            // until the NEXT wave's larger minimum was met, so armies
            // trickled away at the front while reinforcements idled at home.
            // WHILE STAGING, reinforcements rally to the STAGE POINT — sent
            // at the objective they attack-moved straight past the forming
            // army into the enemy alone. The staging commit repoints this.
            // The MAIN army's objective (6f): sisters never steer the stream.
            aiState.WaveTarget = attack.Phase == MissionPhase.Mustering
                ? attack.StagePos : targetPos;
            aiState.WaveActive = 1;
            aiState.WaveStartTime = now;
            // This was the next wave the held soldiers waited for.
            HeldForNextWave(faction).Clear();

            return true;
        }






        /// <summary>
        /// Feed idle military into the wave that is already out.
        ///
        /// A wave used to be a single draft: units finished after it left had
        /// no way to join, so the front thinned while fresh troops stood at
        /// home waiting for a next wave whose minimum kept GROWING
        /// (WaveBaseUnits + WaveNumber * WaveGrowthUnits). That is the shape
        /// of "wave N BLOCKED, posture Rebuild" repeating for 18 minutes.
        ///
        /// The wave stays reinforceable until nothing of ours is still
        /// attack-moving — at which point it is over, won or lost.
        /// </summary>
        /// <summary>The endgame commitment mode: one hostile left standing,
        /// or the match has run past the closeout clock. Shared by the wave
        /// target picker (skip opportunity hijacks, start-hall fallback) and
        /// the wave lifetime leash.</summary>
        private bool CloseoutArmed(EntityManager em, Faction faction, float now)
        {
            if (now > Cfg.closeoutAfterSeconds) return true;
            int hostiles = 0;
            for (int i = 0; i < GameSettings.TotalPlayers; i++)
            {
                var f = (Faction)i;
                if (f != faction && Alliances.AreHostile(faction, f)
                    && FindFactionBuilding<HallTag>(em, f) != Entity.Null)
                    hostiles++;
            }
            return hostiles <= 1;
        }

        private void ReinforceActiveWave(EntityManager em, Faction faction,
            ref SimpleAIState aiState, float now)
        {
            if (aiState.WaveActive == 0) return;
            if (now < aiState.NextReinforceTime) return;
            aiState.NextReinforceTime = now + Cfg.reinforceInterval;

            // Age out a wave that has overstayed its welcome, whatever its
            // members are doing. Releasing the army is what lets the NEXT wave
            // draft it — a wave that never retires starves every wave after it.
            //
            // NOT DURING THE CLOSEOUT (2026-09-03): the wall clock retired a
            // WINNING wave mid-siege (Blue's wave 6 went "SPENT (lifetime)" at
            // 43:28 with the enemy base half-razed; the next launch had to
            // re-clear the 11-idle bar, 64 s of zero pressure). A killing push
            // gets double the leash instead of the axe.
            float lifetime = CloseoutArmed(em, faction, now)
                ? Cfg.waveMaxLifetime * 2f : Cfg.waveMaxLifetime;
            if (now - aiState.WaveStartTime > lifetime)
            {
                aiState.WaveActive = 0;
                AILogger.Log(faction, "WAVE",
                    $"wave {aiState.WaveNumber} SPENT (lifetime) — army released for the next wave " +
                    $"(now {now:F0}s, started {aiState.WaveStartTime:F0}s, lifetime {lifetime:F0}s)");
                return;
            }

            var roster = OwnCombatRoster(em, faction);

            // Collected, then sent as ONE formation. Issuing an attack-move
            // per unit made every reinforcement its own little war: each walked
            // the whole way alone and arrived alone, feeding the enemy army one
            // unit at a time. Reinforcement is the dispatch layer's job, so it
            // dispatches a body.
            var reinforcements = new System.Collections.Generic.List<Entity>();

            // ALREADY SERVING (2026-09-12). A column dispatched to muster
            // moves with IssueFormationMove -- a plain MOVE, which sets no
            // attack tag -- so on the very next pass those units read as idle,
            // were drafted AGAIN, counted again in `sent`, and spawned ANOTHER
            // column to the same place. Green's log is the signature:
            // "reinforced with 16" six times over with 1 committed. That was
            // never 98 reinforcements, it was the same sixteen re-drafted, each
            // draft resetting their march. The mission roster already knows who
            // is serving; ask it.
            var serving = _scratchEnrolled;    // pooled, cleared per use
            serving.Clear();
            foreach (var mission in MissionsFor(faction))
                for (int mi = 0; mi < mission.Members.Count; mi++)
                    serving.Add(mission.Members[mi]);

            var heldHome = HeldForNextWave(faction);
            int committed = 0, sent = 0, arrived = 0, standing = 0;
            for (int i = 0; i < roster.Count; i++)
            {
                var e = roster.E[i];
                if (roster.UnderConstruction(i)) continue;
                // Free bodies are not the standing army (see CountAliveMilitary).
                if (roster.Plunderer(i)) continue;
                // Ritualists carry the culture verb — never draft them.
                if (roster.Verb(i)) continue;
                if (IsClaimSquadMember(e)) continue;   // holding ground for a claim
                // Nor uncommandable raiders: ordering them is a no-op that
                // still counts as "sent", which kept spent waves alive.
                if (roster.NoControl(i)) continue;

                // ARRIVAL IS A PLACE, NOT A MOOD (2026-09-12). This test used
                // to sit BELOW the busy check, so a unit that marched in on an
                // attack-move or was fighting at the objective was counted as
                // "committed" and never as "arrived" -- `arrived` only ever
                // counted bodies standing on the target with nothing left to
                // do. Whole matches reported "0 on the objective" while the
                // battle was happening there. Count the ground first.
                float dx = roster.P[i].x - aiState.WaveTarget.x;
                float dz = roster.P[i].z - aiState.WaveTarget.z;
                bool atObjective =
                    dx * dx + dz * dz <= Cfg.waveArrivedRadius * Cfg.waveArrivedRadius;
                if (atObjective) arrived++;
                // The standing army (Game_AI.md 6a): not serving, not out at
                // the objective. The floor below is kept out of it.
                if (!atObjective && !serving.Contains(e)
                    && !TransientState.Active<UserMoveOrder>(em, e)) standing++;

                // SAME AVAILABILITY RULE AS THE FRESH-WAVE DRAFT (Game_AI.md
                // 6a): fighting is busy, a roster is busy, the player's order
                // is untouchable, and walking is none of those. An
                // AttackMoveTag with no mission behind it is an orphan -- a
                // survivor of a timed-out mission walking home -- and those
                // are precisely the bodies this reinforcement wants.
                if (TransientState.Active<AttackCommand>(em, e)) { committed++; continue; }
                if (TransientState.Active<UserMoveOrder>(em, e)) continue;
                if (TransientState.Active<BuildCommand>(em, e)) continue;

                // Serving in a live mission: marching, mustering or fighting
                // with a body that already has orders. Drafting it again is
                // what created the duplicate columns.
                if (serving.Contains(e)) { committed++; continue; }

                // Idle and already standing on the objective: nothing left
                // here to fight, and re-ordering it would keep the wave alive
                // forever.
                if (atObjective) continue;

                // (Left out by a timed-out muster: they leave with the next
                // reinforcement group, decision 91.)

                reinforcements.Add(e);
                sent++;
            }

            // THE ARMY IS DEAD: its replacement leaves at once (Game_AI.md § 6z).
            // TickAttackWaves launches it this same tick, with a fresh target.
            bool armyAlive = false;
            foreach (var mission in MissionsFor(faction))
                if (mission.Type == MissionType.Attack && mission.Phase != MissionPhase.Direct
                    && mission.Members.Count > 0) { armyAlive = true; break; }
            if (!armyAlive)
            {
                aiState.WaveActive = 0;
                // Never sooner than the tier's own time between waves.
                aiState.NextWaveTime = math.max(now,
                    aiState.WaveStartTime + ProfileOf(faction).AttackWaveIntervalSeconds);
                aiState.ArmyDiedAt = now;
                AILogger.Log(faction, "WAVE",
                    $"wave {aiState.WaveNumber} is over ({arrived} on the objective) — the next army goes now");
                return;
            }

            // THE ARMY IS GONE, A COLUMN IS NOT: the largest column carries on as
            // the army, and the other columns now follow it (Game_AI.md § 6z).
            PromoteColumnIfArmyGone(faction);

            // THE NEXT ARMY (2026-11-04, developer; 2026-11-18). While the army
            // lives, soldiers gather at home. When waveReinforceSeconds has
            // passed since the last army, or the population cap is reached,
            // they leave as the NEXT ARMY (below) — never as a column after
            // this one.
            var tierNow = ProfileOf(faction);
            if (tierNow.ReinforceMode == 2) return;   // this tier sends none
            PopulationHelper.TryGetFactionPopulation(faction, out int popNow, out int popCap);
            bool capped = tierNow.ReinforceMode == 0 && popCap > 0 && popNow >= popCap - 2;
            bool due = now >= aiState.NextReinforceArmyTime;
            if (!capped && !due) return;

            // THE STANDING FLOOR IS NEVER SENT (Game_AI.md 6a).
            int homeFloor = StandingArmyFloor(em, faction, ProfileOf(faction), aiState.DesiredMilitary);
            int canSend = math.max(0, standing - homeFloor);
            if (homeFloor > 0 && reinforcements.Count > canSend)
                reinforcements.RemoveRange(canSend, reinforcements.Count - canSend);

            if (tierNow.MaxWaveUnits > 0 && !WaveCapLifted(em, faction)
                && reinforcements.Count > tierNow.MaxWaveUnits)
                reinforcements.RemoveRange(tierNow.MaxWaveUnits, reinforcements.Count - tierNow.MaxWaveUnits);

            TrimSiegeToShare(em, reinforcements);

            // Too few to be an army: they wait, whichever trigger fired. At the
            // population cap every death is replaced at once, and each small group
            // left as its own column (72 in an hour on Trine Hollow), so there the
            // group is larger (2026-11-04, developer).
            if (reinforcements.Count < (capped ? Cfg.reinforceCapMinGroup : Cfg.reinforceMinGroup)) return;

            // REINFORCEMENT GROUPS JOIN THE ARMY IN THE FIELD (decision 91,
            // 2026-11-19, restoring the 2026-11-04 rule the 2026-11-18 change
            // removed). Measured across builds: with groups (16 Nov) one army,
            // fed 22 times in a match, razed its way to two capitals; without
            // them (18 Nov on) every wave was a separate army that stalled 70-
            // 130 m short of a capital and none ever fell. A group is a formed
            // body of at least reinforceMinGroup (never a lone soldier): it
            // musters at home, marches in formation on the army's objective and
            // merges into the army on arrival (TryMergeIntoArmy).
            // A group still mustering takes the newcomers: one body leaves.
            foreach (var waiting in MissionsFor(faction))
            {
                if (!waiting.Column || waiting.Phase != MissionPhase.Mustering || waiting.Engaged) continue;
                waiting.Members.AddRange(reinforcements);
                CommandRouter.IssueFormationMove(
                    em, reinforcements, waiting.MusterPos, FormationShape.Box, CommandSource.AI);
                aiState.NextReinforceArmyTime = now + tierNow.AttackWaveIntervalSeconds;
                AILogger.Log(faction, "COLUMN",
                    $"{reinforcements.Count} more join the group of {waiting.Members.Count} still mustering");
                return;
            }

            Entity myHall = FindFactionBuilding<HallTag>(em, faction);
            float3 from = myHall != Entity.Null && em.HasComponent<LocalTransform>(myHall)
                ? em.GetComponentData<LocalTransform>(myHall).Position
                : roster.P[0];
            float3 fromTarget = from - aiState.WaveTarget;
            fromTarget.y = 0f;
            float approachDist = math.length(fromTarget);

            var column = new Mission
            {
                Type = MissionType.Attack,
                Column = true,
                Target = Entity.Null,
                TargetPos = aiState.WaveTarget,
                StartTime = now,
                LegStartTime = now,
                Deadline = DeadlineFor(now, from, aiState.WaveTarget),
                LastCentroid = from,
                StalledSince = now,
            };
            column.Members.AddRange(reinforcements);
            if (approachDist > Cfg.stagingDistance * 2f)
            {
                column.Phase = MissionPhase.Mustering;
                column.StagePos = OpenStageToward(em, faction, aiState.WaveTarget, fromTarget / approachDist, from, approachDist);
                column.MusterPos = StandableToward(
                    from - (fromTarget / approachDist) * Cfg.musterDistance, from);
                column.MusterWait = MusterBudget(em, column.Members, column.MusterPos);
                CommandRouter.IssueFormationMove(
                    em, column.Members, column.MusterPos, FormationShape.Box, CommandSource.AI);
            }
            else
            {
                column.Phase = MissionPhase.Striking;
                March(em, faction, column, aiState.WaveTarget, true, from);
            }
            MissionsFor(faction).Add(column);
            aiState.NextReinforceArmyTime = now + tierNow.AttackWaveIntervalSeconds;
            AILogger.Log(faction, "WAVE",
                $"reinforcement group of {reinforcements.Count} leaves for wave {aiState.WaveNumber} " +
                $"({(capped ? "population cap reached" : "timer")}; {committed} committed, {arrived} on the objective)");
        }
        /// <summary>
        /// Per-think-tick mission upkeep (AoE4-style encounter lifecycle):
        ///   * prune dead/missing members; empty missions disband.
        ///   * objective destroyed -> regroup the army home (attack-move, so
        ///     it fights through) and disband.
        ///   * mission locally outmatched -> retreat THAT army only (M6),
        ///     cooldown-gated per faction.
        ///   * stale missions (timeout) disband so members become draftable.
        /// </summary>
        private void UpdateMissions(EntityManager em, Entity brainEntity, Faction faction,
            ref SimpleAIState aiState, AISettingsSO settings, float now)
        {
            var missions = MissionsFor(faction);
            if (missions.Count == 0) return;

            Entity hall = FindFactionBuilding<HallTag>(em, faction);
            bool hasHall = hall != Entity.Null && em.HasComponent<LocalTransform>(hall);
            float3 hallPos = hasHall ? em.GetComponentData<LocalTransform>(hall).Position : default;

            for (int m = missions.Count - 1; m >= 0; m--)
            {
                var mission = missions[m];

                // Prune dead members.
                for (int i = mission.Members.Count - 1; i >= 0; i--)
                    if (!em.Exists(mission.Members[i]))
                        mission.Members.RemoveAt(i);
                if (mission.Members.Count == 0)
                {
                    if (mission.Column)
                        AILogger.Log(faction, "COLUMN",
                            $"died before merging, {now - mission.StartTime:0}s after leaving");
                    missions.RemoveAt(m);
                    continue;
                }

                // A COLUMN'S OBJECTIVE IS THE ARMY (Game_AI.md § 6z): it merges
                // when it reaches the army, and otherwise walks to where the army
                // is now. Decided first, so reaching a stale position never sends
                // it off on a war of its own.
                Mission columnMain = mission.Column && mission.Type == MissionType.Attack
                    ? MainArmyOf(missions) : null;
                if (columnMain != null)
                {
                    float3 columnAt = ArmyCentroid(em, mission, out int columnCounted);
                    if (columnCounted > 0)
                    {
                        if (TryMergeIntoArmy(em, missions, m, columnAt, hasHall, hallPos)) continue;
                        TickColumnFollow(em, faction, mission, columnMain, columnAt, now);
                    }
                }

                FollowCaravan(em, faction, missions, mission, ref aiState);

                // A location march (Target == Null) is 'down' only on
                // ARRIVAL — the point of marching at a memory is finding out
                // what is really there (2026-08-31 intel-flow directive).
                bool objectiveDown;
                if (mission.Target != Entity.Null)
                    objectiveDown = !em.Exists(mission.Target);
                else
                {
                    float adx = 0f, adz = 0f;
                    int alive = 0;
                    for (int i = 0; i < mission.Members.Count; i++)
                    {
                        if (!em.HasComponent<LocalTransform>(mission.Members[i])) continue;
                        var mp = em.GetComponentData<LocalTransform>(mission.Members[i]).Position;
                        adx += mp.x; adz += mp.z; alive++;
                    }
                    if (alive > 0) { adx /= alive; adz /= alive; }
                    float ddx = adx - mission.TargetPos.x, ddz = adz - mission.TargetPos.z;
                    objectiveDown = alive > 0 && ddx * ddx + ddz * ddz < 30f * 30f;
                }
                if (columnMain != null) objectiveDown = false;
                // A SANCTUM IS TAKEN BY STANDING ON IT (decision 68): the wave
                // holds there until the claim lands, then garrisons it
                // (TickSanctumArmies) and moves on.
                if (objectiveDown && mission.SanctumTerritory >= 0 && SanctumStillToTake(faction, mission.SanctumTerritory))
                    objectiveDown = false;
                // A mission that never set its deadline (the posture defence)
                // keeps the flat clock.
                bool timedOut = mission.Deadline > 0f
                    ? now > mission.Deadline
                    : now - mission.StartTime > Cfg.missionTimeoutSeconds;
                // A FIGHTING ARMY DOES NOT TIME OUT (decision 86): its clock
                // runs on while it is engaged.
                if (timedOut && Cfg.noTimeoutWhileFighting && mission.Engaged && mission.Members.Count > 0)
                {
                    timedOut = false;
                    if (mission.Deadline > 0f) mission.Deadline = now + 30f;
                    else mission.StartTime = now - Cfg.missionTimeoutSeconds + 30f;
                }

                // GO FOR THE THROAT (2026-08-30). A razed objective used to
                // read as "Success: regroup home" — and that single line is
                // why no batch match ever ENDED: the army killed its one
                // target building and marched home with the enemy base
                // standing open around it. Batch-proven: 1,852 deaths and 94
                // waves in six hour-long matches, zero eliminations. A won
                // assault now CHAINS: while another enemy building stands
                // near the kill, the same army presses on to it. The per-
                // mission retreat check below still pulls it out when the
                // ground turns hostile, and the chain re-arms the timeout so
                // a razing spree is never cut off mid-base.
                if (objectiveDown && !timedOut && mission.Type == MissionType.Attack)
                    NoteWarProgress(faction);
                // THROUGH THE BREACH (2026-11-10, developer: "after a wall is
                // breached the AI gets stuck trying to kill every segment").
                // The breached piece is down, so the inside is open: the army
                // goes back to the objective the wall was keeping it from,
                // its engines ordered onto that objective by name (an ordered
                // target is never overridden by auto-acquire, which would
                // otherwise grind the next wall piece).
                if (objectiveDown && mission.Breaching && mission.HasResume && mission.Type == MissionType.Attack)
                {
                    mission.Breaching = false;
                    mission.HasResume = false;
                    bool alive = mission.ResumeTarget != Entity.Null && em.Exists(mission.ResumeTarget);
                    float3 resumePos = mission.ResumePos;
                    mission.Target = alive ? mission.ResumeTarget : Entity.Null;
                    mission.TargetPos = resumePos;
                    if (OwnsWaveTarget(missions, mission)) aiState.WaveTarget = resumePos;
                    mission.StalledSince = now;
                    mission.StartTime = now;
                    mission.LegStartTime = now;
                    mission.Deadline = DeadlineFor(now, mission.LastCentroid, resumePos);
                    mission.Phase = MissionPhase.Striking;
                    March(em, faction, mission, resumePos, true, mission.LastCentroid);
                    // THROUGH THE BREACH the engines are aimed at once (force):
                    // left on attack-move inside the wall line they would grind
                    // the next wall piece — the 2026-11-10 stuck-on-segments bug.
                    if (alive) AimSiegeAt(em, mission, mission.Target, force: true);
                    AILogger.Log(faction, "WAVE",
                        $"wall breached — through to the objective at ({resumePos.x:0},{resumePos.z:0})");
                    continue;
                }
                if (objectiveDown && !timedOut && mission.Type == MissionType.Attack)
                {
                    // On the ground and in vision now, so the local query is
                    // honest: chain onto whatever hostile building stands
                    // near the site...
                    Entity nextT = FindNearestHostileBuilding(
                        em, brainEntity, faction, mission.TargetPos, Cfg.razeChainRadius, out float3 nextPos);
                    // THE CLOCK FIRST (iteration 2, 2026-11-17): while a hostile
                    // Temple runs the ascension countdown, a fallen objective
                    // chains to that Temple, not the next building beside it
                    // (iteration-2 Moatwatch: Red's 70 razed Yellow's huts and
                    // mines while the Temple ran out the clock).
                    if (HostileCountdownRunning(em, faction)
                        && AIShardroot.Locate(em, faction, out Entity cdE, out float3 cdP) == AIShardroot.Where.Hostile
                        && cdE != Entity.Null && em.Exists(cdE))
                    { nextT = cdE; nextPos = cdP; }
                    // ...and an EMPTY site sends the army to the next
                    // scouted threat instead of home: march (formation
                    // move), and strike on contact via the staging commit.
                    // THE FINISHER (2026-09-05). The hour-long elimination
                    // probe razed 146 and 180 buildings off the two victims
                    // and still ended 4-alive: the chain only follows Halls
                    // and military buildings, while VictoryConditionSystem
                    // keeps a faction alive on ANY hall OR military building
                    // OR worker — so the rebuild loop (territory income ->
                    // new Hall -> razed -> repeat) never terminated. In the
                    // closeout, the chain therefore also accepts the WEAKEST
                    // victim's ECO BUILDINGS and WORKERS from the sighting
                    // buffer — deny the rebuild, then take the last lifeline.
                    // Sightings only: no omniscient worker hunt.
                    bool chainCloseout = now > Cfg.closeoutAfterSeconds;
                    Faction chainVictim = chainCloseout
                        ? WeakestHostileFaction(em, faction) : faction;
                    // THE NEXT INCOME BUILDING BEFORE THE NEXT HALL (2026-10-07,
                    // Game_AI.md § 6h): an empty site chains to the best known
                    // enemy economic building outside a capital territory
                    // before the Hall / military sightings below.
                    if (nextT == Entity.Null && !chainCloseout)
                    {
                        RankIncomeTargets(em, brainEntity, faction, faction, mission.TargetPos, now, 1f,
                            settings, _scratchIncome);
                        for (int k = 0; k < _scratchIncome.Count; k++)
                        {
                            var it = _scratchIncome[k];
                            if (!WarAllows(em, faction, it.Owner)) continue;   // § 6i
                            int ir = RegionMap.RegionAt(it.Pos.x, it.Pos.z);
                            if (IsCapitalTerritory(em, it.Owner, ir)) continue;
                            nextT = it.Ent;
                            nextPos = it.Pos;
                            AILogger.Log(faction, "WAVE",
                                $"site empty — the next income building: {it.Owner}'s {it.What}");
                            break;
                        }
                    }
                    if (nextT == Entity.Null && em.HasBuffer<EnemySightingRecord>(brainEntity))
                    {
                        var buf = em.GetBuffer<EnemySightingRecord>(brainEntity);
                        float bd2 = float.MaxValue;
                        for (int i = 0; i < buf.Length; i++)
                        {
                            var sg = buf[i];
                            if (!Alliances.AreHostile(faction, sg.OwnerFaction)) continue;
                            if (sg.OwnerFaction == Faction.Border) continue;   // players only (above)
                            if (!WarAllows(em, faction, sg.OwnerFaction)) continue;   // § 6i
                            bool lifeline = sg.Category == IntelCategory.Hall
                                || sg.Category == IntelCategory.MilitaryBuilding;
                            bool finisher = chainCloseout
                                && sg.OwnerFaction == chainVictim
                                && (sg.Category == IntelCategory.EcoBuilding
                                    || sg.Category == IntelCategory.Worker
                                    || sg.Category == IntelCategory.Caravan);
                            if (!lifeline && !finisher) continue;
                            float sdx = sg.Position.x - mission.TargetPos.x;
                            float sdz = sg.Position.z - mission.TargetPos.z;
                            float sd2 = sdx * sdx + sdz * sdz;
                            if (sd2 < 40f * 40f || sd2 >= bd2) continue;  // not where we stand
                            bd2 = sd2;
                            nextPos = sg.Position;
                            nextT = (sg.Enemy != Entity.Null && em.Exists(sg.Enemy))
                                ? sg.Enemy : Entity.Null;
                        }
                        if (bd2 < float.MaxValue)
                        {
                            mission.Deadline = DeadlineFor(now, mission.TargetPos, nextPos);
                            mission.Breaching = false;
                            mission.StalledSince = now;
                            mission.Target = nextT;
                            mission.TargetPos = nextPos;
                            // Repoint the REINFORCEMENT stream too — it steers
                            // by aiState.WaveTarget, and leaving it on the dead
                            // objective sent 17 fresh units to a building razed
                            // 42 s earlier (log-proven), where they idled,
                            // never "arrived", and were re-dispatched forever.
                            // Only the wave's MAIN army steers it (6f).
                            if (OwnsWaveTarget(missions, mission)) aiState.WaveTarget = nextPos;
                            mission.StartTime = now;
                            mission.LegStartTime = now;
                            mission.Phase = MissionPhase.Staging;
                            AILogger.Log(faction, "WAVE",
                                $"site empty — marching to next scouted threat at ({nextPos.x:0},{nextPos.z:0})");
                            March(em, faction, mission, nextPos, false, mission.LastCentroid);
                            mission.StagePos = nextPos;
                            continue;
                        }
                    }
                    // AN ARMY BEFORE A BUILDING (2026-11-18): a visible hostile
                    // army near ours or near the next building is the next
                    // objective — pressing on past it handed the enemy a free
                    // hit on the march and on the engines.
                    if (nextT != Entity.Null
                        && TryHostileArmyNear(em, faction, mission, nextPos, out float3 foeAt, out int foeCount))
                    {
                        // Already fighting it: the tactics layer owns the army;
                        // the next building is decided after the fight.
                        if (mission.Engaged) continue;
                        float3 armyAt = ArmyCentroid(em, mission, out int armyCounted);
                        if (armyCounted == 0) armyAt = mission.TargetPos;
                        mission.Deadline = DeadlineFor(now, armyAt, foeAt);
                        mission.Breaching = false;
                        mission.StalledSince = now;
                        mission.Target = Entity.Null;
                        mission.TargetPos = foeAt;
                        if (OwnsWaveTarget(missions, mission)) aiState.WaveTarget = foeAt;
                        mission.StartTime = now;
                        mission.LegStartTime = now;
                        mission.Phase = MissionPhase.Striking;
                        March(em, faction, mission, foeAt, true, armyAt);
                        AILogger.Log(faction, "WAVE",
                            $"objective down — a hostile army of {foeCount} at ({foeAt.x:0},{foeAt.z:0}) " +
                            $"comes before the next building at ({nextPos.x:0},{nextPos.z:0})");
                        continue;
                    }
                    if (nextT != Entity.Null)
                    {
                        mission.Deadline = DeadlineFor(now, mission.TargetPos, nextPos);
                        mission.Breaching = false;
                        mission.StalledSince = now;
                        mission.Target = nextT;
                        mission.TargetPos = nextPos;
                        // Same reinforcement repoint as the site-empty chain.
                        if (OwnsWaveTarget(missions, mission)) aiState.WaveTarget = nextPos;
                        mission.StartTime = now;
                        mission.LegStartTime = now;
                        mission.Phase = MissionPhase.Striking;
                        March(em, faction, mission, nextPos, true, mission.LastCentroid);
                        AimSiegeAt(em, mission, nextT);
                        AILogger.Log(faction, "WAVE",
                            $"objective down — pressing on to the next building at " +
                            $"({nextPos.x:0},{nextPos.z:0})");
                        continue;
                    }
                }

                // A RAID MOVES ON (Game_AI.md § 3b): the next extractor near
                // the one it razed, before it heads for safe ground.
                if (objectiveDown && !timedOut && mission.Type == MissionType.Raid
                    && TryChainRaid(em, brainEntity, faction, mission, settings, now))
                    continue;

                // THE WAR GOES ON (§ 6i): an attack whose objective fell, with
                // nothing scouted near it, marches on the war victim's next
                // held ground instead of going home.
                if (objectiveDown && !timedOut && mission.Type == MissionType.Attack
                    && mission.Members.Count >= math.max(1, Cfg.reclaimMinSquadSize)
                    && TryGetWarVictim(em, faction, out Faction warVictim)
                    && TryVictimGround(em, warVictim, mission.LastCentroid, mission.TargetPos,
                           out float3 vgNext, out string vgNextWhat))
                {
                    mission.Deadline = DeadlineFor(now, mission.TargetPos, vgNext);
                    mission.Breaching = false;
                    mission.StalledSince = now;
                    mission.Target = Entity.Null;
                    mission.TargetPos = vgNext;
                    if (OwnsWaveTarget(missions, mission)) aiState.WaveTarget = vgNext;
                    mission.StartTime = now;
                    mission.LegStartTime = now;
                    mission.Phase = MissionPhase.Striking;
                    March(em, faction, mission, vgNext, true, mission.LastCentroid);
                    AILogger.Log(faction, "WAVE",
                        $"objective down — the war goes on: marching on {vgNextWhat} ({vgNext.x:0},{vgNext.z:0})");
                    continue;
                }

                // (The finishing press, § 6u, is removed with the "beaten"
                // verdict — decision 87. A fighting army no longer times out at
                // all, decision 86.)
                bool failureNoted = false;

                if (objectiveDown || timedOut)
                {
                    if (objectiveDown && !timedOut && mission.Type == MissionType.Attack)
                        AILogger.Log(faction, "WAVE",
                            $"no player objective — returning ({mission.Members.Count} alive, " +
                            $"last objective at ({mission.TargetPos.x:0},{mission.TargetPos.z:0}))");
                    // A TIMEOUT IS EVIDENCE, NOT JUST AN EXPIRY. Whatever was
                    // wrong with this ground -- unreachable, too well held,
                    // never actually there -- is still wrong in ten seconds,
                    // and the scorer has no other way to learn it.
                    if (timedOut && !objectiveDown)
                    {
                        if (mission.Type == MissionType.Attack && !failureNoted) NoteWarFailure(faction, faction);
                        var (bcx, bcz) = WaveCell(mission.TargetPos);
                        _waveBlocked[((int)faction, bcx, bcz)] = now + WaveBlockSeconds;
                        AILogger.Log(faction, "WAVE",
                            $"mission timed out at ({mission.TargetPos.x:0},{mission.TargetPos.z:0}) " +
                            $"after {now - mission.StartTime:F0}s with {mission.Members.Count} alive — " +
                            $"that ground is off the target list for {WaveBlockSeconds:F0}s");
                    }

                    // NOT HOME (2026-10-07, Game_AI.md § 6h). An attack that
                    // finished takes an undefended enemy economic building
                    // near it first; otherwise every ending army holds the
                    // nearest safe own ground (a Fortress, tower or held
                    // territory) — the capital only when nothing nearer
                    // serves — and its units are free for the next wave.
                    int endPower = 0;
                    for (int i = 0; i < mission.Members.Count; i++)
                        endPower += AITactics.LiveStrength(em, mission.Members[i]);
                    float3 endAt = mission.LastCentroid;
                    if (math.lengthsq(endAt) < 1e-4f) endAt = mission.TargetPos;
                    if (mission.Type == MissionType.Attack && !timedOut
                        && TryFindSoftTarget(em, faction, endAt, endPower, now,
                            out float3 softPos, out Entity softEnt, out string softWhat))
                    {
                        mission.Target = softEnt;
                        mission.TargetPos = softPos;
                        mission.Deadline = DeadlineFor(now, endAt, softPos);
                        mission.StartTime = now;
                        mission.LegStartTime = now;
                        mission.Phase = MissionPhase.Striking;
                        if (OwnsWaveTarget(missions, mission)) aiState.WaveTarget = softPos;
                        March(em, faction, mission, softPos, true, endAt);
                        AILogger.Log(faction, "WAVE",
                            $"objective done — on to {softWhat} at ({softPos.x:0},{softPos.z:0})");
                        continue;
                    }
                    float3 refuge = RefugeFor(em, faction, endAt, endPower, out string refugeWhat);
                    CommandRouter.IssueFormationAttackMove(
                        em, mission.Members, refuge, FormationShape.Box, CommandSource.AI);
                    AILogger.Log(faction, "WAVE",
                        $"mission over — {mission.Members.Count} hold {refugeWhat} at ({refuge.x:0},{refuge.z:0})");
                    missions.RemoveAt(m);
                    continue;
                }

                // Army centroid (used by staging commit AND the retreat check).
                float3 sum = float3.zero;
                for (int i = 0; i < mission.Members.Count; i++)
                {
                    if (!em.HasComponent<LocalTransform>(mission.Members[i])) continue;
                    sum += em.GetComponentData<LocalTransform>(mission.Members[i]).Position;
                }
                float3 centroid = sum / mission.Members.Count;
                TickRoute(em, mission, centroid);   // § 6k: the next waypoint round the curse

                // MUSTER GATE (2026-11-17, developer: "Armies must muster
                // completely near their base, then march in formation"): the
                // army leaves only when ALL of it stands at the muster point
                // (musterGatherFraction 1). When the wait runs out, whoever has
                // not arrived is LEFT OUT of this army — it stays home for the
                // next one — rather than trailing the march as a straggler.
                if (mission.Phase == MissionPhase.Mustering)
                {
                    // In a fight (the tactics layer owns it, 2026-10-17): no
                    // muster re-orders and no departure until it disengages.
                    if (mission.Engaged) continue;
                    float gatherRadius = GatherRadius(mission.Members.Count);
                    float fraction = FractionWithin(em, mission, mission.MusterPos, gatherRadius);
                    bool musterTimedOut = now - mission.LegStartTime
                        > math.max(Cfg.musterTimeoutSeconds, mission.MusterWait);
                    if (fraction >= Cfg.musterGatherFraction || musterTimedOut)
                    {
                        // THE ARMY LEAVES WHEN MOST OF IT STANDS READY (decision
                        // 95, 2026-11-20). It used to wait for every soldier and,
                        // when the wait ran out, march without the absent ones:
                        // half the musters of batch 24 timed out and left a
                        // median of 17 soldiers at home. Whoever is not at the
                        // muster point when the army goes is left out of it,
                        // never trailing it as a straggler, and the next
                        // reinforcement group is due at once: they follow as a
                        // formed body (ReinforceActiveWave) and merge in the field.
                        int left = 0;
                        float r2 = gatherRadius * gatherRadius;
                        // ...unless the whole army goes (decision 111): nobody is
                        // left out, the late ones march with the order below.
                        for (int i = Cfg.sendWholeArmy ? -1 : mission.Members.Count - 1; i >= 0; i--)
                        {
                            var u = mission.Members[i];
                            if (!em.HasComponent<LocalTransform>(u)) continue;
                            var up = em.GetComponentData<LocalTransform>(u).Position;
                            float ddx = up.x - mission.MusterPos.x, ddz = up.z - mission.MusterPos.z;
                            if (ddx * ddx + ddz * ddz <= r2) continue;
                            mission.Members.RemoveAt(i);
                            left++;
                        }
                        if (left > 0)
                        {
                            // ...AND WAIT FOR THE NEXT GROUP (decision 105): sent
                            // after it at once they were a body of four or eleven
                            // walking into the enemy alone. They stay home and
                            // leave with the next reinforcement group at its time.
                            AILogger.Log(faction, "WAVE",
                                $"{left} unit(s) not at the muster point stay for the next group" +
                                (musterTimedOut ? " (muster timed out)" : ""));
                        }
                        if (mission.Members.Count == 0) continue;
                        mission.Phase = MissionPhase.Staging;
                        mission.LegStartTime = now;
                        March(em, faction, mission, mission.StagePos, false, centroid);
                        AILogger.Log(faction, "WAVE",
                            $"mustered {(int)(fraction * 100)}% — marching on the stage point " +
                            $"({mission.StagePos.x:0},{mission.StagePos.z:0})" +
                            (musterTimedOut ? " (muster timed out)" : ""));
                    }
                    else RegroupStragglers(em, faction, mission, now, attackMove: false);
                    continue;
                }

                // Forward-staging commit: once the army has gathered at the
                // staging point (or staging times out — stragglers must not
                // stall the push), strike the objective as one formation.
                if (mission.Phase == MissionPhase.Staging && mission.Engaged)
                {
                    // Ambushed on the march (2026-10-17): the tactics layer is
                    // fighting it out; the march re-orders below would drag the
                    // army past its attackers again. It resumes on disengage.
                }
                else if (mission.Phase == MissionPhase.Staging)
                {
                    float sx = centroid.x - mission.StagePos.x;
                    float sz = centroid.z - mission.StagePos.z;
                    bool gathered = sx * sx + sz * sz <= Cfg.stagingGatherRadius * Cfg.stagingGatherRadius
                        && FractionWithin(em, mission, centroid, GatherRadius(mission.Members.Count)) >= Cfg.musterGatherFraction;
                    bool stageTimedOut = now - mission.LegStartTime > Cfg.stagingTimeoutSeconds;
                    // STRIKE TOGETHER (2026-10-05, Game_AI.md 6f): a staged
                    // army of a many-army wave holds at its stage point until
                    // every sister has staged, at most armySyncTimeoutSeconds,
                    // so the victim is hit from every direction at once.
                    if (gathered && !stageTimedOut && mission.Group != 0)
                    {
                        if (mission.ReadyAt <= 0f)
                        {
                            mission.ReadyAt = now;
                            AILogger.Log(faction, "WAVE",
                                $"staged at ({mission.StagePos.x:0},{mission.StagePos.z:0}) — " +
                                "waiting for the sister armies");
                        }
                        if (!GroupReadyToStrike(missions, mission, now))
                        {
                            RegroupStragglers(em, faction, mission, now, attackMove: false);
                            continue;
                        }
                    }
                    if (gathered || stageTimedOut)
                    {
                        mission.Phase = MissionPhase.Striking;
                        mission.LegStartTime = now;
                        // THE STRIKE LEG GOES ROUND THE CURSE TOO (decision 99,
                        // 2026-11-20): it was a straight attack-move from the
                        // stage point, the one leg the route planner never saw.
                        March(em, faction, mission, mission.TargetPos, true, centroid);
                        // Reinforcements now flow to the front, not the
                        // (abandoned) form-up ground — the main army's front (6f).
                        if (OwnsWaveTarget(missions, mission)) aiState.WaveTarget = mission.TargetPos;
                    }
                    else RegroupStragglers(em, faction, mission, now, attackMove: false);
                }
                else if (mission.Phase == MissionPhase.Striking && !mission.Engaged)
                {
                    RegroupStragglers(em, faction, mission, now, attackMove: true);
                    // The body has reached its building: now the engines.
                    TickSiegeAim(em, mission);
                }
                if (mission.Phase == MissionPhase.Striking && mission.Type == MissionType.Attack)
                    TryBreachWall(em, faction, ref aiState, mission, centroid, now);

                // REINFORCEMENTS GATHER AT THE STAGING GROUND (2026-10-07,
                // Game_AI.md § 6h) while the main army falls back, and follow
                // the objective again once it moves on.
                if (OwnsWaveTarget(missions, mission))
                {
                    if (mission.FallingBack)
                    {
                        aiState.WaveTarget = mission.FallbackPos;
                        mission.StreamAtStaging = true;
                    }
                    else if (mission.StreamAtStaging)
                    {
                        aiState.WaveTarget = mission.TargetPos;
                        mission.StreamAtStaging = false;
                    }
                }

                // Per-mission retreat: compare local strength at the army's
                // centroid. Raids disengage more readily (they harass, they
                // don't trade).
                if (aiState.RetreatCooldown > 0f || !hasHall) continue;
                if (ProfileOf(faction).FightsToDeath) continue;   // Game_AI.md § 2a

                // Don't retreat from our own base defense.
                float dxh = centroid.x - hallPos.x, dzh = centroid.z - hallPos.z;
                if (dxh * dxh + dzh * dzh < settings.defendRadius * settings.defendRadius) continue;

                int myStr = TacticalQuery.FactionStrengthInRadius(em, faction, centroid, 30f);
                // Defences count. Without the static term this check judged a
                // fight under an enemy Hall as if the Hall were scenery, so a
                // wave dying to a garrison plus tower fire never read as
                // losing and never disengaged (2026-08-18).
                int enemyStr = TacticalQuery.EnemyStrengthInRadius(em, faction, centroid, 30f)
                             + AIEngagement.StaticDefencePower(em, faction, centroid, 30f);
                if (myStr <= 0) continue;
                float ratio = mission.Type == MissionType.Raid
                    ? settings.retreatStrengthRatio * 0.65f
                    : AllInRetreatRatio(faction, settings.retreatStrengthRatio);
                if (enemyStr <= myStr * ratio) continue;
                if (BesiegingVictim(em, faction, mission.Members, centroid)) continue;   // decision 86

                // Retreat (2026-10-07, Game_AI.md § 6h): to the nearest safe
                // ground — never deeper toward the enemy — or a staging point
                // straight away from it; the tactical fall-back then owns the
                // army (regroup, reinforce, re-engage or retarget). The
                // mission is kept, so the reinforcement stream follows it.
                if (mission.FallingBack) continue;
                float3 hostileAt = centroid;
                AITactics.LivePowerAround(em, faction, centroid, AITactics.Cfg.powerRadius, _tacticsScratch, out _, out _, out float3 hc, out int hcount); if (hcount > 0) hostileAt = hc;
                if (!TryFindSafeGround(em, faction, centroid, hostileAt, myStr, allowDeeper: false,
                        out float3 safe, out string safeWhat))
                {
                    float2 away = math.normalizesafe(centroid.xz - hostileAt.xz);
                    if (math.lengthsq(away) < 1e-4f) away = math.normalizesafe(hallPos.xz - centroid.xz);
                    float2 sp = centroid.xz + away * AITactics.Cfg.fallbackDistance;
                    safe = new float3(sp.x, centroid.y, sp.y);
                    safeWhat = "to a staging point away from the enemy";
                }
                mission.FallingBack = true;
                mission.FallbackPos = safe;
                mission.FallbackStart = now;
                mission.FallbackHolds = 0;
                mission.Retreats++;
                mission.Engaged = false;
                mission.Focus = Entity.Null;
                mission.Deadline = math.max(mission.Deadline,
                    now + AITactics.Cfg.fallbackTimeout * (AITactics.Cfg.fallbackMaxHolds + 1));
                March(em, faction, mission, safe, false, centroid);
                AILogger.Log(faction, "TACTICS",
                    $"retreat (strength {myStr} vs {enemyStr}) — {mission.Members.Count} fall back " +
                    $"{safeWhat} at ({safe.x:0},{safe.z:0})");
                aiState.RetreatCooldown = settings.retreatCooldownSeconds;
            }
        }

        /// <summary>The gather radius for an army of this size: the configured
        /// radius plus the formation's own footprint, which grows with the
        /// square root of the head count (a 40-unit box stands ~10 m across
        /// by itself, and would never test as "gathered" inside 12 m).</summary>
        private float GatherRadius(int count)
            => Cfg.stagingGatherRadius + 1.5f * math.sqrt(math.max(1, count));

        /// <summary>Share of a mission's members within <paramref name="radius"/>
        /// of a point.</summary>
        private static float FractionWithin(EntityManager em, Mission mission, float3 point, float radius)
        {
            int inside = 0, counted = 0;
            float r2 = radius * radius;
            for (int i = 0; i < mission.Members.Count; i++)
            {
                var u = mission.Members[i];
                if (!em.HasComponent<LocalTransform>(u)) continue;
                var p = em.GetComponentData<LocalTransform>(u).Position;
                float dx = p.x - point.x, dz = p.z - point.z;
                counted++;
                if (dx * dx + dz * dz <= r2) inside++;
            }
            return counted == 0 ? 1f : (float)inside / counted;
        }

        /// <summary>
        /// Fold stragglers back into the formation. A member travelling on
        /// its own — no FormationMemberState, an order still in flight — is
        /// one the plan's cohesion gate left out (too far from the centroid
        /// when the leg was ordered) or one stuck-recovery dropped. Re-issuing
        /// the leg's order to everyone not fighting re-plans around the whole
        /// army: those now close enough become members, the rest keep
        /// converging and get folded in on a later sweep. This is what the
        /// curse shepherd does every few seconds, and it is why a wave reads
        /// as a body.
        /// </summary>
        private void RegroupStragglers(EntityManager em, Faction faction, Mission mission,
            float now, bool attackMove)
        {
            // A falling-back army is being walked AWAY on purpose; folding
            // its "stragglers" back toward the objective would undo that.
            if (mission.FallingBack) return;
            if (ProfileOf(faction).ArmyStraggles) return;   // Game_AI.md § 2a
            if (now < mission.NextRegroupTime) return;
            mission.NextRegroupTime = now + Cfg.regroupInterval;

            // Re-forming is not free: it re-plans the WHOLE army, and every
            // sweep that fired on a single stray (a unit the stuck recovery
            // had just released, a straggler a few metres out) made the
            // formation stop and re-slot every regroupInterval. Only a real
            // share of the army travelling loose justifies it; one or two
            // strays catch up on their own orders.
            int loose = AICommon.CountLooseMembers(em, mission.Members);
            if (loose == 0) return;
            if (loose < math.max(2f, mission.Members.Count * Cfg.regroupLooseFraction)) return;

            // Pooled: the router copies what it keeps (CommandRouter.Formation).
            var body = _regroupBody;
            body.Clear();
            for (int i = 0; i < mission.Members.Count; i++)
            {
                var u = mission.Members[i];
                if (em.HasComponent<Target>(u) && em.GetComponentData<Target>(u).Value != Entity.Null) continue;
                body.Add(u);
            }
            if (body.Count < 2) return;

            float3 dest = mission.Phase == MissionPhase.Mustering ? mission.MusterPos
                        : mission.Phase == MissionPhase.Staging ? mission.StagePos
                        : mission.TargetPos;
            // ON A ROUTE ROUND THE CURSE THE ARMY RE-FORMS ON ITS CURRENT LEG
            // (decision 99): re-planned straight at the destination, the
            // regroup threw the detour away and the army cut through the curse.
            if (mission.Route.Count > 0 && mission.RouteIdx < mission.Route.Count)
            {
                dest = mission.Route[mission.RouteIdx];
                attackMove = attackMove && mission.RouteIdx == mission.Route.Count - 1;
            }
            // A FORCED RE-PLAN (2026-11-18): through the repeat-order filter
            // only the loose units took this order — the marching members were
            // skipped as "already going there" — so the strays formed a second
            // formation of their own and walked beside the army instead of
            // being folded into it. The whole body is re-planned as one.
            CommandRouter.IssueFormationReplan(em, body, dest, attackMove, CommandSource.AI);
        }

        /// <summary>The body columns are sent to join: the wave's primary army,
        /// else its largest other attack army. Never a column, and never the
        /// defence mission (MissionPhase.Direct), which stands at home.</summary>
        private static Mission MainArmyOf(System.Collections.Generic.List<Mission> missions)
        {
            Mission best = null;
            for (int i = 0; i < missions.Count; i++)
            {
                var s = missions[i];
                if (s.Type != MissionType.Attack || s.Column || s.Phase == MissionPhase.Direct
                    || s.Members.Count == 0) continue;
                if (s.Primary) return s;
                if (best == null || s.Members.Count > best.Members.Count) best = s;
            }
            return best;
        }

        /// <summary>No army left, but a column is on the road: the largest one
        /// becomes the army, with its objective and its own tactics.</summary>
        private void PromoteColumnIfArmyGone(Faction faction)
        {
            var missions = MissionsFor(faction);
            if (MainArmyOf(missions) != null) return;
            Mission best = null;
            for (int i = 0; i < missions.Count; i++)
            {
                var s = missions[i];
                if (!s.Column || s.Type != MissionType.Attack || s.Members.Count == 0) continue;
                if (best == null || s.Members.Count > best.Members.Count) best = s;
            }
            if (best == null) return;
            best.Column = false;
            best.Primary = true;
            AILogger.Log(faction, "COLUMN",
                $"promoted: the army is gone, {best.Members.Count} carry on as the army");
        }

        /// <summary>Point a marching column at where the army is now. Waits out
        /// its muster and any fight of its own, and renews its deadline, because
        /// a march that keeps being redirected is not a failed one.</summary>
        private void TickColumnFollow(EntityManager em, Faction faction, Mission column, Mission main,
            float3 columnAt, float now)
        {
            if (column.Phase == MissionPhase.Mustering || column.Engaged || column.FallingBack) return;
            if (now < column.NextFollowTime) return;
            column.NextFollowTime = now + Cfg.columnFollowSeconds;

            float3 dest;
            if (main.FallingBack) dest = main.FallbackPos;
            else
            {
                dest = ArmyCentroid(em, main, out int counted);
                if (counted == 0) return;
            }
            dest = StandableToward(dest, columnAt);

            bool moved = math.distance(dest.xz, column.TargetPos.xz) > Cfg.columnFollowRadius;
            bool late = now > column.Deadline - Cfg.columnFollowSeconds;
            if (column.Phase == MissionPhase.Striking && !moved && !late) return;

            column.Phase = MissionPhase.Striking;
            column.Target = Entity.Null;
            column.TargetPos = dest;
            column.StagePos = dest;
            column.Breaching = false;
            column.StalledSince = now;
            column.LegStartTime = now;
            column.Deadline = DeadlineFor(now, columnAt, dest);
            March(em, faction, column, dest, true, columnAt);
        }

        /// <summary>
        /// Merge mission <paramref name="index"/> (a reinforcement column) into
        /// an attack army whose centroid is within reinforceMergeRadius of
        /// <paramref name="centroid"/>. Not another column, not the defence
        /// mission, and not an army falling back, whose orders would end the
        /// column's march. Returns true when it merged (the caller drops the column).
        /// </summary>
        private bool TryMergeIntoArmy(EntityManager em,
            System.Collections.Generic.List<Mission> missions, int index, float3 centroid,
            bool hasHall, float3 hallPos)
        {
            var column = missions[index];
            float r2 = Cfg.reinforceMergeRadius * Cfg.reinforceMergeRadius;
            for (int a = 0; a < missions.Count; a++)
            {
                if (a == index) continue;
                var army = missions[a];
                if (army.Type != MissionType.Attack || army.Column || army.Phase == MissionPhase.Direct
                    || army.FallingBack || army.Members.Count == 0) continue;
                float3 ac = ArmyCentroid(em, army, out int counted);
                if (counted == 0) continue;
                float dx = ac.x - centroid.x, dz = ac.z - centroid.z;
                if (dx * dx + dz * dz > r2) continue;

                var joining = new System.Collections.Generic.List<Entity>(column.Members);
                for (int i = 0; i < joining.Count; i++)
                    if (!army.Members.Contains(joining[i]))
                        army.Members.Add(joining[i]);
                // The newcomers are planned INTO the army's formation: its
                // current leg re-issued to the whole army as one forced re-plan
                // (2026-11-18). Ordering only the joiners made them a second
                // formation beside the army. In a fight the tactics layer
                // already commands the whole roster.
                army.NextRegroupTime = 0f;
                if (!army.Engaged)
                {
                    float3 leg = army.Phase == MissionPhase.Mustering ? army.MusterPos
                               : army.Phase == MissionPhase.Staging ? army.StagePos
                               : army.TargetPos;
                    bool legAttack = army.Phase != MissionPhase.Mustering && army.Phase != MissionPhase.Staging;
                    CommandRouter.IssueFormationReplan(em, army.Members, leg, legAttack, CommandSource.AI);
                }
                // Did it get there? (Game_AI.md § 6z: "COLUMN:" lines are the measure.)
                if (joining.Count > 0 && em.Exists(joining[0]) && em.HasComponent<FactionTag>(joining[0]))
                    AILogger.Log(em.GetComponentData<FactionTag>(joining[0]).Value, "COLUMN",
                        $"merged: {joining.Count} joined the army of {army.Members.Count} " +
                        $"after {TheWaningBorder.Core.SimClock.Now - column.StartTime:0}s, " +
                        $"{(hasHall ? math.distance(centroid.xz, hallPos.xz) : -1f):0} m from home");
                missions.RemoveAt(index);
                return true;
            }
            return false;
        }

        /// <summary>Disband every mission (Defend entry — all hands home).</summary>
        private void DisbandAllMissions(Faction faction)
        {
            MissionsFor(faction).Clear();
        }

        /// <summary>Why the current wave chose its victim — written by the
        /// doctrine block, printed by the launch motivation line.</summary>
        private string _lastDoctrine = "";

        // Host-only heartbeat throttle (see TickAttackWaves).
        private readonly System.Collections.Generic.Dictionary<int, float> _waveHeartbeat
            = new System.Collections.Generic.Dictionary<int, float>();

        // ── THE STANDING ARMY FLOOR (2026-10-05, Game_AI.md 6a) ──────────
        //
        // Headless33-35: Expert's 120 s wave cadence kept drafting every idle
        // unit, so Normal stood with a LARGER army than Expert at every
        // checkpoint (48 vs 28 at 20 minutes). A harder tier now keeps
        // standingArmyFloorFraction of its desired army at home — never
        // drafted by a wave or its reinforcements — and its waves draw only
        // the surplus above it.

        /// <summary>The last launch's floor and how many idle units it held
        /// back (for the "standing floor n kept" line).</summary>
        private int _lastFloor, _lastFloorKept;

        /// <summary>Per faction: next "standing floor kept" line from the
        /// reinforcement pass (sim time).</summary>
        private readonly System.Collections.Generic.Dictionary<int, float> _floorLogAt
            = new System.Collections.Generic.Dictionary<int, float>();

        /// <summary>Units a wave may never draft below: the tier's
        /// standingArmyFloorFraction of the army it HAS (never more than the
        /// one it wants), capped at a third of the population capacity (the
        /// same ceiling the wave bar uses), so an impossible desired army
        /// cannot freeze every wave. 0 = no floor.
        ///
        /// Of the live army, not the desired one (2026-10-28, Yiel Lymwérra
        /// 15-45 log): DesiredMilitary is raised +10 every 30 s while the bank
        /// is full (ArmyCapBonus) and stood at 280 on an 80-pop faction, so
        /// 10 % of it ran straight into the cap/3 ceiling — 26 of the 37
        /// soldiers were "the floor", every wave was the 6-11 left over, and
        /// the player never saw an army, only the leftovers walking in. A
        /// share of the standing army keeps the tier's intent (Normal keeps
        /// a tenth home, Expert a seventh) at every army size.</summary>
        private static int StandingArmyFloor(EntityManager em, Faction faction, in AIDifficultyProfile profile, int desired)
        {
            // THE WHOLE ARMY ATTACKS (decision 88): no home guard.
            if (Cfg.sendWholeArmy) return 0;
            // A RESERVE STAYS HOME, except for those who commit everything
            // (2026-11-04, developer: "unless it's a rush or aggressive AI").
            if (AIPersonalityLookup.TryGet(em, faction, out var who)
                && (who == AIPersonality.Rush || who == AIPersonality.Aggressive)) return 0;
            // THE ALL-IN (Game_AI.md § 6n): past allInAfterSeconds the floor
            // is the home guard — the share the personality does not commit.
            if (AllInArmed(faction)) return _allInGuard[(int)faction];
            if (profile.StandingArmyFloorFraction <= 0f || desired <= 0) return 0;
            PopulationHelper.TryGetFactionPopulation(faction, out int pop, out int cap);
            int ceiling = math.max(4, (cap > 0 ? cap : pop) / 3);
            int basis = math.min(desired, CountAliveMilitary(em, faction));   // memoised per tick
            float share = math.saturate(profile.StandingArmyFloorFraction) * StandingFloorScale(em, faction, pop, cap);
            return math.min(ceiling, (int)math.ceil(basis * share));
        }

        /// <summary>
        /// THE HOME GUARD SHRINKS WHEN IT IS NOT NEEDED (decision 81, 2026-11-19,
        /// developer: "players attack with small armies, but they had the
        /// resources to do more"). In the 0.0.90 batch Red on Fiendstone Pass
        /// kept 69 of 243 soldiers home behind its walls for the whole match,
        /// and Blue on Highfold sent 62 of 108. The floor is scaled by
        /// standingFloorDefendedScale while the home stands defended (its
        /// Watch Towers and Wall Towers at towersPerTerritory or more), and by
        /// standingFloorFullScale while the faction is at its population cap
        /// (within waveFullPopSlack) or banks standingFloorRichSupplies — an
        /// army that cannot grow, or a bank that can rebuild it, goes out. The
        /// two multiply. All on SimpleAISystem.asset.
        /// </summary>
        private static float StandingFloorScale(EntityManager em, Faction faction, int pop, int cap)
        {
            float scale = 1f;
            int home = AIWallPlanner.HomeRegionOf(em, faction);
            if (home >= 0 && Cfg.towersPerTerritory > 0
                && CountInRegion<WatchTowerTag>(em, faction, home) + CountInRegion<WallTowerTag>(em, faction, home)
                   >= Cfg.towersPerTerritory)
                scale *= math.saturate(Cfg.standingFloorDefendedScale);
            bool full = cap > 0 && pop >= cap - math.max(0, Cfg.waveFullPopSlack);
            bool rich = Cfg.standingFloorRichSupplies > 0
                        && FactionEconomy.TryGetResources(em, faction, out var bank)
                        && bank.Supplies >= Cfg.standingFloorRichSupplies;
            if (full || rich) scale *= math.saturate(Cfg.standingFloorFullScale);
            return scale;
        }

        /// <summary>Per faction: the curse node the first-RP hunt is on, and
        /// when it launched (units freed later reinforce it until then +
        /// religionHuntReinforceSeconds).</summary>
        private readonly System.Collections.Generic.Dictionary<int, (float3 Node, float LaunchedAt)> _religionHunt
            = new System.Collections.Generic.Dictionary<int, (float3, float)>();
        private readonly System.Collections.Generic.Dictionary<int, float> _nextReligionHuntLog
            = new System.Collections.Generic.Dictionary<int, float>();
        private readonly System.Collections.Generic.List<Entity> _religionHuntArmy
            = new System.Collections.Generic.List<Entity>();
        /// <summary>Per faction: every unit sent on the current first-RP
        /// hunt (launch + reinforcements). The hunt's power is THIS roster,
        /// wherever it stands — not who happens to be at the node yet.</summary>
        private readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<Entity>> _religionHuntRoster
            = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<Entity>>();

        private System.Collections.Generic.List<Entity> ReligionHuntRoster(int key)
        {
            if (!_religionHuntRoster.TryGetValue(key, out var list))
                _religionHuntRoster[key] = list = new System.Collections.Generic.List<Entity>();
            return list;
        }

        /// <summary>Call the hunt off: forget it and walk the roster home
        /// (left alone, the hunters kept their attack-move and died at the
        /// node one by one).</summary>
        private void CallOffReligionHunt(EntityManager em, int key, float3 hallPos)
        {
            _religionHunt.Remove(key);
            var roster = ReligionHuntRoster(key);
            PruneDeadUnits(em, roster);
            if (roster.Count > 0)
                CommandRouter.IssueFormationMove(em, roster, hallPos, FormationShape.Box, CommandSource.AI);
            roster.Clear();
        }

        private static void PruneDeadUnits(EntityManager em, System.Collections.Generic.List<Entity> list)
        {
            for (int i = list.Count - 1; i >= 0; i--)
                if (!em.Exists(list[i]) || !em.HasComponent<Health>(list[i])
                    || em.GetComponentData<Health>(list[i]).Value <= 0)
                    list.RemoveAt(i);
        }

        /// <summary>
        /// THE FIRST RELIGION POINT COMES FROM THE CURSE (2026-10-03,
        /// operator: "make sure AI actually chases the curse in order to get
        /// the first religion point"). The Temple costs 1 RP, and before a
        /// Temple exists the only RP source is the curse: kills pay points,
        /// a destroyed node pays a whole RP (docs/Design/Religion.md §1-2).
        /// Nothing used to plan for it — the reclaim squad only looked
        /// within 110 m of the Fortress, where curse nodes are never seeded.
        ///
        /// While the faction has no Temple and no RP: take the nearest curse
        /// node it has SEEN (any distance), judge its free army against what
        /// stands there (AIEngagement.AssessAssault — the curse now guards
        /// its nodes, Territory_Claims.md §6.7, so that is the fight), and
        /// attack with all of it when it wins. Too weak: raise the army
        /// target so the maintenance loop trains toward it.
        /// Returns true while the hunt owns the decision (the reclaim squad
        /// stands down).
        /// </summary>
        private bool TryHuntFirstReligionPoint(EntityManager em, Faction faction,
            ref SimpleAIState aiState, float now)
        {
            int key = (int)faction;
            int templeRp = TheWaningBorder.Economy.FactionReligionPointsHelper.Cfg.templeRp;
            if (CountFactionBuildings<TempleOfRidanTag>(em, faction) > 0
                || TheWaningBorder.Economy.FactionReligionPointsHelper.CanAfford(em, faction, templeRp))
            {
                _religionHunt.Remove(key);
                ReligionHuntRoster(key).Clear();
                return false;
            }
            if (now < Cfg.religionHuntEarliestSeconds) return false;
            // Economy first on tiers that say so (Game_AI.md § 5h): no hunt,
            // and no army grown for one, until the capital's level.
            if (HuntDeferredForEconomy(em, faction, now)) return false;

            Entity hall = FindFactionBuilding<HallTag>(em, faction);
            if (hall == Entity.Null || !em.HasComponent<LocalTransform>(hall)) return false;
            float3 hallPos = em.GetComponentData<LocalTransform>(hall).Position;

            // Nearest live curse node this faction has seen.
            var nq = QC_SmallNodeTagLocalTransformHealth.Get(em, QT_SmallNodeTagLocalTransformHealth);
            using var nXfs = nq.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var nHps = nq.ToComponentDataArray<Health>(Allocator.Temp);
            float bestD2 = float.MaxValue; float3 node = default; bool found = false;
            for (int i = 0; i < nXfs.Length; i++)
            {
                if (nHps[i].Value <= 0) continue;
                if (!IsKnownGround(faction, nXfs[i].Position)) continue;
                float d2 = math.distancesq(nXfs[i].Position, hallPos);
                if (d2 < bestD2) { bestD2 = d2; node = nXfs[i].Position; found = true; }
            }
            if (!found)
            {
                _religionHunt.Remove(key);
                LogReligionHunt(faction, now, "no curse node seen yet — the scouts have to find one");
                return false;
            }

            // Free combat units (the reclaim squad's eligibility rules).
            _religionHuntArmy.Clear();
            var own = OwnCombatRoster(em, faction);
            for (int i = 0; i < own.Count; i++)
            {
                Entity e = own.E[i];
                if (own.UnderConstruction(i)) continue;
                if (own.Verb(i)) continue;
                if (IsClaimSquadMember(e)) continue;
                if (TransientState.Active<AttackMoveTag>(em, e)) continue;
                if (TransientState.Active<MoveCommand>(em, e)) continue;
                if (TransientState.Active<AttackCommand>(em, e)) continue;
                if (TransientState.Active<UserMoveOrder>(em, e)) continue;
                if (_religionHuntRoster.TryGetValue(key, out var onHunt) && onHunt.Contains(e)) continue;
                _religionHuntArmy.Add(e);
            }

            // A hunt already under way on this node: reinforce it, no gate.
            // Only the units freed since the last think are in the list (the
            // hunters already marching carry AttackMoveTag), so this sends the
            // newcomers as their own formation and never re-plans the one
            // already on the road; units already standing at the node get a
            // plain per-unit re-poke (AICommon.IssueGroupOrder).
            if (_religionHunt.TryGetValue(key, out var hunt)
                && math.distancesq(hunt.Node, node) < 4f
                && now - hunt.LaunchedAt < Cfg.religionHuntReinforceSeconds)
            {
                // Reinforce only a fight still being won (newcomers plus the
                // hunters already there): a lost hunt is called off, and the
                // next think judges the node afresh instead of streaming
                // recruits into it one by one.
                var r = AssessCurseNode(em, faction, _religionHuntArmy, node,
                    Cfg.religionHuntAssessRadius, now);
                // THE HUNT'S POWER IS ITS ROSTER (2026-10-05): this used to
                // count newcomers plus our units INSIDE the node's radius, so
                // five seconds after launch — the hunters still on the road —
                // it read "losing (power 0+0 vs 72)" and dropped the hunt,
                // while the hunters marched on alone and died.
                var roster = ReligionHuntRoster(key);
                PruneDeadUnits(em, roster);
                int hunting = AIEngagement.PowerOf(em, roster);
                // Called off (and walked home) only when the roster plus the
                // newcomers no longer beat the node at all
                // (religionHuntCallOffMargin) — not at the launch margin,
                // which a garrison top-up would trip mid-march.
                if (r.EnemyPower > 0
                    && r.MyPower + hunting < r.EnemyPower * math.max(0.5f, Cfg.religionHuntCallOffMargin))
                {
                    CallOffReligionHunt(em, key, hallPos);
                    LogReligionHunt(faction, now,
                        $"hunt at ({node.x:0},{node.z:0}) is losing (power {r.MyPower}+{hunting} vs " +
                        $"{r.EnemyPower}) — called off, hunters recalled");
                    return true;
                }
                // No one-unit trickle: newcomers go as a group of at least
                // reclaimMinSquadSize (Game_AI.md § 5i).
                if (_religionHuntArmy.Count >= math.max(1, Cfg.reclaimMinSquadSize))
                {
                    AICommon.IssueGroupOrder(em, _religionHuntArmy, node, attackMove: true, Cfg.waveArrivedRadius);
                    roster.AddRange(_religionHuntArmy);
                }
                return true;
            }
            if (_religionHuntArmy.Count == 0)
            {
                LogReligionHunt(faction, now, "no free army to send");
                return true;
            }

            // A hunt past its reinforce window is over: its roster is free
            // again (the units already left the attack-move behind).
            if (!_religionHunt.ContainsKey(key)) ReligionHuntRoster(key).Clear();
            var a = AssessCurseNode(em, faction, _religionHuntArmy, node,
                Cfg.religionHuntAssessRadius, now);
            // Never at parity (Game_AI.md § 5h): the commit ratio alone let
            // 180-vs-180 hunts launch and lose.
            if (!a.ShouldFight || !HuntHasMargin(a))
            {
                // Too weak: grow the army toward what the node needs.
                int need = (int)math.ceil(_religionHuntArmy.Count * a.Ratio / math.max(0.1f, AIEngagement.DefaultCommitRatio));
                int want = CountAliveMilitary(em, faction) + math.max(1, need - _religionHuntArmy.Count);
                want = math.min(want, math.max(1, ProfileOf(faction).SustainArmyCap));   // the tier's cap holds
                if (aiState.DesiredMilitary < want) aiState.DesiredMilitary = want;
                LogReligionHunt(faction, now,
                    $"saving an army for the curse node at ({node.x:0},{node.z:0}): " +
                    $"power {a.MyPower} vs {a.EnemyPower}, want {want} military");
                return true;
            }

            // The whole hunt marches as one formation (AICommon.IssueGroupOrder).
            AICommon.IssueGroupOrder(em, _religionHuntArmy, node, attackMove: true, Cfg.waveArrivedRadius);
            _religionHunt[key] = (node, now);
            {
                var roster = ReligionHuntRoster(key);
                roster.Clear();
                roster.AddRange(_religionHuntArmy);
            }
            AILogger.Log(faction, "RELIGION",
                $"first Religion Point: {_religionHuntArmy.Count} units attack the curse node at " +
                $"({node.x:0},{node.z:0}) — power {a.MyPower} vs {a.EnemyPower}");
            return true;
        }

        private void LogReligionHunt(Faction faction, float now, string why)
        {
            int key = (int)faction;
            if (_nextReligionHuntLog.TryGetValue(key, out float next) && now < next) return;
            _nextReligionHuntLog[key] = now + 60f;
            AILogger.Log(faction, "RELIGION", $"first Religion Point: {why}");
        }

        private readonly System.Collections.Generic.Dictionary<int, float> _nextReclaimHeldLog
            = new System.Collections.Generic.Dictionary<int, float>();

        private void LogReclaimHeld(Faction faction, float now, string why)
        {
            int key = (int)faction;
            if (_nextReclaimHeldLog.TryGetValue(key, out float next) && now < next) return;
            _nextReclaimHeldLog[key] = now + Cfg.claimLogInterval;
            AILogger.Log(faction, "RECLAIM", why);
        }

        /// <summary>Host scratch for the reclaim draft (main thread only).</summary>
        private readonly System.Collections.Generic.List<Entity> _reclaimSquad
            = new System.Collections.Generic.List<Entity>();
        /// <summary>Free soldiers past reclaimSquadSize, for the margin.</summary>
        private readonly System.Collections.Generic.List<Entity> _reclaimExtra
            = new System.Collections.Generic.List<Entity>();

        /// <summary>When veilstone-poor, attack-move a small squad onto the
        /// nearest live SmallNode near the base — the military reclaim the
        /// corruption design demands. Drafted units carry AttackMoveTag, so
        /// consecutive ticks never double-draft; killing the SmallNode
        /// collapses the growth and pays the residue field.</summary>
        private void TryReclaimCorruptedPatches(EntityManager em, Faction faction,
            bool savingForAgeUp, float now)
        {
            if (now < Cfg.reclaimEarliestSeconds) return;

            Entity hall = FindFactionBuilding<HallTag>(em, faction);
            if (hall == Entity.Null || !em.HasComponent<LocalTransform>(hall)) return;
            float3 hallPos = em.GetComponentData<LocalTransform>(hall).Position;

            // Nearest live SmallNode threatening the home economy.
            var sporeQuery = QC_SmallNodeTagLocalTransformHealth.Get(em, QT_SmallNodeTagLocalTransformHealth);
            using var sXfs = sporeQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var sHps = sporeQuery.ToComponentDataArray<Health>(Allocator.Temp);
            float bestD2 = Cfg.reclaimRadius * Cfg.reclaimRadius;
            float3 target = default;
            bool found = false;
            bool targetIsNode = false;
            for (int i = 0; i < sXfs.Length; i++)
            {
                if (sHps[i].Value <= 0) continue;
                if (!IsKnownGround(faction, sXfs[i].Position)) continue;   // only curse it has SEEN
                float dx = sXfs[i].Position.x - hallPos.x;
                float dz = sXfs[i].Position.z - hallPos.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2) { bestD2 = d2; target = sXfs[i].Position; found = true; targetIsNode = true; }
            }

            // Announced blood contaminations count as threats too (2026-08-04
            // telegraph): send the squad NOW so it is standing on the site
            // when the creatures rise.
            var pendingSpawns = TheWaningBorder.Border.BloodCurseSpawnSystem.Pending;
            for (int i = 0; i < pendingSpawns.Count; i++)
            {
                float dx = pendingSpawns[i].Pos.x - hallPos.x;
                float dz = pendingSpawns[i].Pos.z - hallPos.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < bestD2) { bestD2 = d2; target = pendingSpawns[i].Pos; found = true; targetIsNode = false; }
            }
            if (!found) return;

            // Engage when the growth THREATENS the base (inside the hall
            // threat ring — 2026-08-04 match 2: Red sat veilstone-RICH while
            // the curse ate its base, because this trigger was poverty-only)
            // or when veilstone-poor anywhere in the reclaim radius.
            bool atDoorstep = bestD2 < Cfg.reclaimHallThreatRadius * Cfg.reclaimHallThreatRadius;
            bool veilstonePoor = FactionEconomy.TryGetBank(em, faction, out var bank)
                && em.GetComponentData<FactionResources>(bank).Veilstone < Cfg.reclaimVeilstonePoorBelow;
            // RELIGION COMES FROM THE CURSE (docs/Design/Religion.md §1): a
            // faction short of Religion Points hunts the nearest curse node's
            // defenders too — curse kills are its main source of RP, and the
            // node's fall opens the ground under it for a claim.
            bool wantsReligion = TheWaningBorder.Economy.FactionReligionPointsHelper
                .GetBalance(em, faction) < Cfg.reclaimReligionBelow;
            if (!atDoorstep && !veilstonePoor && !wantsReligion) return;
            // Saving for the age-up landmark: only curse at the doorstep is
            // worth soldiers (the age-up is what opens the map).
            if (savingForAgeUp && !atDoorstep) return;

            // Draft a small squad of uncommitted military (same eligibility
            // rules as the attack waves).
            var roster = OwnCombatRoster(em, faction);
            var squad = _reclaimSquad;
            squad.Clear();
            _reclaimExtra.Clear();
            for (int i = 0; i < roster.Count; i++)
            {
                Entity e = roster.E[i];
                if (roster.UnderConstruction(i)) continue;
                if (roster.Verb(i)) continue;   // ritualists are not army
                if (IsClaimSquadMember(e)) continue;   // holding ground for a claim
                if (TransientState.Active<AttackMoveTag>(em, e)) continue;
                if (TransientState.Active<MoveCommand>(em, e)) continue;
                if (TransientState.Active<AttackCommand>(em, e)) continue;
                if (TransientState.Active<UserMoveOrder>(em, e)) continue;
                if (roster.NoControl(i)) continue;
                // The first reclaimSquadSize free soldiers are the squad; the
                // rest are the reserve the margin may call on (below).
                if (squad.Count < Cfg.reclaimSquadSize) squad.Add(e);
                else _reclaimExtra.Add(e);
            }
            if (squad.Count == 0) return;

            // NEVER FEED A LOSING FIGHT (2026-10-04). The squad used to go
            // with whoever was idle — in practice each freshly trained
            // Spearman walked alone onto a guarded node and died: 1,700
            // RECLAIM orders in one 60-minute batch, 65-112 units per
            // straggler lost to the curse before minute 15, and the supplies
            // that should have bought the age-up spent on replacements. The
            // squad goes only when it, plus our units already fighting there,
            // wins against what stands at the node.
            //
            // ...AND NEVER AT PARITY, NEVER PIECEMEAL (2026-10-05, Game_AI.md
            // § 5i). The commit ratio counted our units ALREADY fighting at
            // the node, so a lone Spearman went whenever the sum looked even:
            // Blue logged "held back: 1 free unit power 36 (+107 engaged) vs
            // 171" and then "1 units vs curse node" eleven times in one
            // minute; Red sent 59 such sorties. Now:
            //   * the squad ALONE (fighters already there do not count) must
            //     beat the node by the hunt's margin (religionHuntPowerMargin);
            //     when its first reclaimSquadSize soldiers fall short it takes
            //     more free ones, nearest the node first, up to
            //     claimCurseSquadMax;
            //   * it is at least reclaimMinSquadSize soldiers — no one-unit
            //     sorties, even at an unguarded node;
            //   * after a squad marched on a node, no other marches on it for
            //     reclaimRetrySeconds: a live attempt is not fed piecemeal and
            //     a failed one is not repeated at once.
            var cell = ((int)faction, (int)math.floor(target.x / 20f), (int)math.floor(target.z / 20f));
            if (_reclaimCooldown.TryGetValue(cell, out float retryAt) && now < retryAt) return;

            // A curse NODE is judged by the curse estimate (visible, last
            // seen, garrison baseline — SimpleAISystem.CurseIntel.cs); a
            // pending blood spawn has nothing standing yet.
            var assess = targetIsNode
                ? AssessCurseNode(em, faction, squad, target, Cfg.reclaimAssessRadius, now)
                : AIEngagement.AssessAssault(em, faction, squad, target, Cfg.reclaimAssessRadius);
            float margin = math.max(1.05f, Cfg.religionHuntPowerMargin);
            int need = (int)math.ceil(assess.EnemyPower * margin);
            int mine = assess.MyPower;
            int minSquad = math.max(1, Cfg.reclaimMinSquadSize);
            if ((mine < need || squad.Count < minSquad) && _reclaimExtra.Count > 0)
            {
                _reclaimExtra.Sort((a, b) =>
                {
                    int c = math.distancesq(em.GetComponentData<LocalTransform>(a).Position.xz, target.xz)
                        .CompareTo(math.distancesq(em.GetComponentData<LocalTransform>(b).Position.xz, target.xz));
                    return c != 0 ? c : a.Index.CompareTo(b.Index);
                });
                for (int i = 0; i < _reclaimExtra.Count && (mine < need || squad.Count < minSquad)
                                && squad.Count < Cfg.claimCurseSquadMax; i++)
                {
                    squad.Add(_reclaimExtra[i]);
                    mine += TacticalQuery.UnitStrength(em, _reclaimExtra[i]);
                }
            }
            if (squad.Count < minSquad || (assess.EnemyPower > 0 && mine < need))
            {
                int engaged = TacticalQuery.FactionStrengthInRadius(em, faction, target, Cfg.reclaimAssessRadius);
                LogReclaimHeld(faction, now,
                    $"held back at ({target.x:0},{target.z:0}): {squad.Count} free unit(s) power " +
                    $"{mine} vs {assess.EnemyPower} (needs {need} and {minSquad}+ units; " +
                    $"{engaged} of ours already there do not count)");
                return;
            }

            // One formation, not a per-unit stream; anyone already standing
            // on the node is re-poked on its own (AICommon.IssueGroupOrder).
            AICommon.IssueGroupOrder(em, squad, target, attackMove: true, Cfg.waveArrivedRadius);
            _reclaimCooldown[cell] = now + math.max(0f, Cfg.reclaimRetrySeconds);
            int drafted = squad.Count;
            TWBLog.Log($"[AI {faction}] {drafted} units sent to clear the " +
                       $"curse node at ({target.x:0},{target.z:0}).");
            AILogger.Log(faction, "RECLAIM",
                $"{drafted} units vs curse node at ({target.x:0},{target.z:0}) (power {mine} vs {assess.EnemyPower})");
        }

        /// <summary>(faction, 20 m cell of a curse node) -> sim time before
        /// which no new reclaim squad may march on it (reclaimRetrySeconds).
        /// Reset per match with the economy-defence state.</summary>
        private readonly System.Collections.Generic.Dictionary<(int, int, int), float> _reclaimCooldown
            = new System.Collections.Generic.Dictionary<(int, int, int), float>();

        /// <summary>The Shardbound King leading the wave being launched
        /// (TryLaunchAttack reads it), Entity.Null otherwise.</summary>
        private Entity _kingLeads = Entity.Null;
        private readonly System.Collections.Generic.Dictionary<int, float> _kingWaveRetryAt =
            new System.Collections.Generic.Dictionary<int, float>();

        /// <summary>
        /// Our Shardbound King (the hero bearing the Shardroot), when he is
        /// free to lead a wave: alive, not pulled back to heal, serving no
        /// mission, and not inside the retry wait after a failed launch.
        /// </summary>
        private Entity AscendedHeroToLead(EntityManager em, Faction faction, float now)
        {
            if (!AIShardroot.Cfg.enabled) return Entity.Null;
            if (_kingWaveRetryAt.TryGetValue((int)faction, out float at) && now < at) return Entity.Null;
            if (AIShardroot.Locate(em, faction, out Entity holder, out _) != AIShardroot.Where.Mine) return Entity.Null;
            if (holder == Entity.Null || !em.Exists(holder) || !em.HasComponent<AscendedHero>(holder)) return Entity.Null;
            if (ShardrootFor(faction).KingRetreat) return Entity.Null;
            if (TransientState.Active<UserMoveOrder>(em, holder)) return Entity.Null;
            foreach (var m in MissionsFor(faction))
                if (m.Members.Contains(holder)) return Entity.Null;
            return holder;
        }

        /// <summary>
        /// A GATHERING POINT MEN CAN STAND ON (2026-10-25). Muster and stage
        /// points are a straight step from the base toward the objective, so
        /// on a cliff-and-mountain map they could land inside impassable
        /// ground (Fiendstone Pass: a few metres off two starts, into the
        /// painted mountain). The army walked to the nearest edge, could
        /// never arrive, and every straggler sweep re-sent it there — a
        /// standing jam at the same spot in every match. Walk the point back
        /// toward <paramref name="toward"/> (the army's own side, standable)
        /// in StandableStepMetres steps until a unit can stand on it.
        /// </summary>
        private const float StandableStepMetres = 2f;
        private Faction _victimLast = Faction.Border;

        /// <summary>Sim time a wave last met a wall with no engines, per faction (§ 6x).</summary>
        private readonly System.Collections.Generic.Dictionary<int, float> _wallBlockedAt
            = new System.Collections.Generic.Dictionary<int, float>();
        /// <summary>Engines the siege program must keep alive for a walled victim (§ 6x).</summary>
        private readonly System.Collections.Generic.Dictionary<int, int> _engineDemand
            = new System.Collections.Generic.Dictionary<int, int>();
        private int EngineDemand(Faction f)
            => _engineDemand.TryGetValue((int)f, out int n) ? n : 0;

        /// <summary>Take an engine out of every mission of this faction that is
        /// not engaged (§ 6x); false when it serves in a fight.</summary>
        /// <summary>THE WHOLE ARMY, NO EXCEPTIONS (decision 111): the soldiers
        /// just drafted into a wave leave every other duty - older missions and
        /// raids, claim squads (curse sorties too), Sanctum armies, the monument
        /// squad, economy responders, wall posts and the Shardroot strike - so
        /// none of those calls them back.</summary>
        private void StripOtherDuties(Faction faction, System.Collections.Generic.List<Entity> drafted,
            System.Collections.Generic.List<Mission> launched)
        {
            var set = new System.Collections.Generic.HashSet<Entity>(drafted);
            int fk = (int)faction;
            foreach (var m in MissionsFor(faction))
            {
                if (launched.Contains(m)) continue;
                m.Members.RemoveAll(set.Contains);
                m.Flankers.RemoveAll(set.Contains);
            }
            var squads = ClaimSquadsOf(fk);
            for (int i = squads.Count - 1; i >= 0; i--) ReleaseClaimSquad(squads[i]);
            squads.Clear();
            foreach (var a in SanctumArmiesOf(faction)) a.Members.RemoveAll(set.Contains);
            if (_monumentSquads.TryGetValue(fk, out var mon)) mon.Members.RemoveAll(set.Contains);
            foreach (var r in EconResponsesOf(fk)) r.Members.RemoveAll(set.Contains);
            for (int i = 0; i < drafted.Count; i++)
            {
                _sanctumGuards.Remove(drafted[i]);
                _econResponders.Remove(drafted[i]);
                _wallPosts.Remove(drafted[i]);
            }
            ShardrootFor(faction).Roster.RemoveAll(set.Contains);
        }

        private bool ReleaseEngineFromMissions(Faction faction, Entity e)
        {
            var missions = MissionsFor(faction);
            for (int m = 0; m < missions.Count; m++)
            {
                var mission = missions[m];
                int idx = mission.Members.IndexOf(e);
                if (idx < 0) continue;
                if (mission.Engaged) return false;
                mission.Members.RemoveAt(idx);
            }
            return true;
        }

        /// <summary>The doctrine's victim (§ 6x): every living hostile scored by
        /// its known strength (threat), how beaten it looks (opportunity, in
        /// the closeout), whether its ground touches ours (border) and how far
        /// its nearest ground is.</summary>
        /// <summary>A hostile capital is the objective: the target itself, or one
        /// standing within sight of a march on a location.</summary>
        private static bool TryCapitalAt(EntityManager em, Faction mine, float3 pos, Entity target, out Faction owner)
        {
            owner = mine;
            if (target != Entity.Null && em.Exists(target) && em.HasComponent<HallTag>(target)
                && em.HasComponent<FactionTag>(target))
            {
                owner = em.GetComponentData<FactionTag>(target).Value;
                return owner != mine;
            }
            for (int i = 0; i < GameSettings.TotalPlayers; i++)
            {
                var f = (Faction)i;
                if (f == mine || !Alliances.AreHostile(mine, f)) continue;
                Entity hall = FindFactionBuilding<HallTag>(em, f);
                if (hall == Entity.Null || !em.HasComponent<LocalTransform>(hall)) continue;
                if (math.distance(em.GetComponentData<LocalTransform>(hall).Position.xz, pos.xz) > Cfg.spareCapitalRadius) continue;
                owner = f;
                return true;
            }
            return false;
        }

        private Faction ScoredVictim(EntityManager em, Faction mine, bool closeout, out string why)
        {
            int style = ProfileOf(mine).TargetStyle;
            why = null;
            Faction best = mine;
            float bestScore = float.MinValue;
            float3 home = HomeAnchor(em, mine);
            int maxKnown = 1;
            for (int i = 0; i < GameSettings.TotalPlayers; i++)
            {
                var f = (Faction)i;
                if (f == mine || !Alliances.AreHostile(mine, f)) continue;
                maxKnown = math.max(maxKnown, KnownBoardScore(em, mine, f));
            }
            float scale = math.max(1f, Cfg.victimDistanceScaleMeters);
            for (int i = 0; i < GameSettings.TotalPlayers; i++)
            {
                var f = (Faction)i;
                if (f == mine || !Alliances.AreHostile(mine, f)) continue;
                int known = KnownBoardScore(em, mine, f);
                if (known < 0 || BoardScore(em, f) < 0) continue;
                float strength = known / (float)maxKnown;
                float opp = closeout ? 2f - strength : 1f;                       // the weakest reads 2
                float threat = 1f + math.max(0f, Cfg.victimThreatWeight) * strength;
                // THE TIER'S TASTE IN VICTIMS (Game_AI.md § 2).
                if (style <= 1) { opp = 1f; threat = 1f; }                       // the nearest
                else if (style == 2) { opp = 2f - strength; threat = 1f; }       // the weakest
                else threat = 1f + 2f * math.max(0f, Cfg.victimThreatWeight) * strength; // the biggest threat
                float d = TryVictimGround(em, f, home, new float3(float.MaxValue, 0f, float.MaxValue),
                              out float3 at, out _) ? math.distance(at.xz, home.xz) : scale * 4f;
                float near = 1f / (1f + d / scale);
                bool border = BordersFaction(mine, f);
                float score = opp * threat * (border ? 1f + math.max(0f, Cfg.victimBorderBonus) : 1f) * near;
                if (score > bestScore)
                {
                    bestScore = score; best = f;
                    why = $"victim {f}: known {known}/{maxKnown}, {d:0} m, {(border ? "borders us" : "not adjacent")}" +
                          (closeout ? ", closeout" : "") + $" — score {score:0.00}";
                }
            }
            return best;
        }

        /// <summary>Does any territory of <paramref name="other"/> touch one of ours?</summary>
        private static bool BordersFaction(Faction mine, Faction other)
        {
            if (!TheWaningBorder.World.Regions.RegionMap.Ready || !TheWaningBorder.World.Regions.TerritoryOwnership.Ready) return false;
            var a = TheWaningBorder.World.Regions.TerritoryOwnership.TerritoriesOf(mine);
            var b = TheWaningBorder.World.Regions.TerritoryOwnership.TerritoriesOf(other);
            for (int i = 0; i < a.Count; i++)
                for (int j = 0; j < b.Count; j++)
                    if (TheWaningBorder.World.Regions.RegionMap.AreAdjacent(a[i], b[j])) return true;
            return false;
        }

        /// <summary>A STAGING GROUND WITH ROOM (2026-11-03, § 6x): the first
        /// point from stagingDistance outward along the home bearing whose
        /// disc of stageOpenRadius is walkable; else the old single point.
        ///
        /// OUTSIDE THE GUNS AND THE VICTIM'S GROUND (2026-11-18): the point
        /// stagingDistance from an enemy Fortress stood inside the enemy base,
        /// under its towers, so the army formed up while being shot. The probe
        /// now prefers, in order: open ground outside every hostile territory
        /// and beyond every seen hostile shooting building's range plus
        /// stageTowerMargin; open ground beyond the guns; any ground beyond
        /// the guns; open ground (the old rule). It never steps back past the
        /// muster side of the road (approachDist - musterDistance).</summary>
        private float3 OpenStageToward(EntityManager em, Faction faction, float3 target,
            float3 dirHome, float3 origin, float approachDist)
        {
            CollectHostileGuns(em, faction);
            float step = math.max(5f, Cfg.stageProbeStepMeters);
            float max = math.max(Cfg.stagingDistance, Cfg.stageProbeMaxMeters);
            float roadEnd = approachDist - math.max(0f, Cfg.musterDistance);
            if (roadEnd > Cfg.stagingDistance) max = math.min(max, roadEnd);
            for (int pass = 0; pass < 4; pass++)
            {
                for (float d = Cfg.stagingDistance; d <= max + 0.01f; d += step)
                {
                    float3 p = StandableToward(AICurseRoute.OutOfCurse(em, target + dirHome * d), origin);
                    bool open = OpenDisc(p, Cfg.stageOpenRadius);
                    bool clear = !UnderHostileGuns(p);
                    bool outside = !OnHostileGround(faction, p);
                    bool ok = pass == 0 ? open && clear && outside
                            : pass == 1 ? open && clear
                            : pass == 2 ? clear
                            : open;
                    if (ok) return p;
                }
            }
            return StandableToward(AICurseRoute.OutOfCurse(em, target + dirHome * Cfg.stagingDistance), origin);
        }

        /// <summary>Seen (or visible) hostile shooting buildings: xz, range.
        /// Host-only scratch, filled by CollectHostileGuns per stage pick.</summary>
        private readonly System.Collections.Generic.List<float3> _stageGuns =
            new System.Collections.Generic.List<float3>(32);

        private void CollectHostileGuns(EntityManager em, Faction faction)
        {
            _stageGuns.Clear();
            FillSeen(em, FindBrainEntity(em, faction));
            var q = QC_BuildingGuns.Get(em, QT_BuildingGuns);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var guns = q.ToComponentDataArray<BuildingRangedAttack>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (!Alliances.AreHostile(faction, facs[i].Value)) continue;
                if (guns[i].Range <= 0f || guns[i].Damage <= 0) continue;
                if (!SeenOrVisible(faction, ents[i], xfs[i].Position)) continue;   // § 6v
                var p = xfs[i].Position;
                _stageGuns.Add(new float3(p.x, p.z, guns[i].Range));
            }
        }

        /// <summary>Is <paramref name="p"/> within a collected gun's range plus
        /// stageTowerMargin? Valid after CollectHostileGuns.</summary>
        private bool UnderHostileGuns(float3 p)
        {
            float margin = math.max(0f, Cfg.stageTowerMargin);
            for (int i = 0; i < _stageGuns.Count; i++)
            {
                var g = _stageGuns[i];
                float r = g.z + margin;
                float dx = p.x - g.x, dz = p.z - g.y;
                if (dx * dx + dz * dz <= r * r) return true;
            }
            return false;
        }

        /// <summary>Is <paramref name="p"/> in a territory a hostile player
        /// holds? (Ownership is public — every border is drawn.)</summary>
        private static bool OnHostileGround(Faction faction, float3 p)
        {
            if (!RegionMap.Ready || !TerritoryOwnership.Ready) return false;
            int owner = TerritoryOwnership.OwnerAt(p.x, p.z);
            if (owner < 0 || owner > 7) return false;
            return Alliances.AreHostile(faction, (Faction)owner);
        }

        /// <summary>Bearings (degrees) fanned round the road out of the base
        /// when probing for a muster point: straight first, then either side.</summary>
        private static readonly float[] MusterBearings = { 0f, 30f, -30f, 60f, -60f, 90f, -90f };

        /// <summary>
        /// A MUSTER ON OPEN GROUND (2026-11-18, Game_AI.md § 6z). The muster
        /// point was the Hall plus musterDistance toward the objective, which
        /// on Moatwatch fell inside the base's ring of Huts, Towers and Farms:
        /// the formation plan found no room there and the army collapsed to a
        /// point. The probe walks out from musterDistance along the road to the
        /// objective (fanned up to 90 degrees either side) to musterProbeMaxMeters
        /// and takes the first point on OWN ground whose disc of
        /// musterOpenRadius + musterOpenPerUnit x sqrt(army) is standable and
        /// clear of every building by musterBuildingClearance. A second pass
        /// drops the building clearance; failing both, the old point.
        /// </summary>
        private static float3 OpenMusterToward(EntityManager em, Faction faction, float3 origin,
            float3 dirOut, int count)
        {
            float3 fallback = StandableToward(origin + dirOut * Cfg.musterDistance, origin);
            float need = math.max(0f, Cfg.musterOpenRadius)
                         + math.max(0f, Cfg.musterOpenPerUnit) * math.sqrt(math.max(1, count));
            float clearR = need + math.max(0f, Cfg.musterBuildingClearance);
            float step = math.max(4f, Cfg.musterProbeStepMeters);
            float max = math.max(Cfg.musterDistance, Cfg.musterProbeMaxMeters);
            bool ownership = RegionMap.Ready && TerritoryOwnership.Ready;

            var q = QC_BuildingTagFactionTagLocalTransform.Get(em, QT_BuildingTagFactionTagLocalTransform);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            for (int pass = 0; pass < 2; pass++)
            {
                for (float d = Cfg.musterDistance; d <= max + 0.01f; d += step)
                {
                    for (int k = 0; k < MusterBearings.Length; k++)
                    {
                        float a = math.radians(MusterBearings[k]);
                        float c = math.cos(a), s = math.sin(a);
                        float3 dir = new float3(dirOut.x * c - dirOut.z * s, 0f, dirOut.x * s + dirOut.z * c);
                        float3 p = origin + dir * d;
                        if (ownership && TerritoryOwnership.OwnerAt(p.x, p.z) != (int)faction) continue;
                        if (!StandableDisc(p, need)) continue;
                        if (pass == 0 && BuildingWithin(xfs, p, clearR)) continue;
                        return p;
                    }
                }
            }
            return fallback;
        }

        /// <summary>The centre, and rings at the full and half radius, all
        /// standable (the nav cost field carries buildings, so a disc that
        /// passes holds no footprint).</summary>
        private static bool StandableDisc(float3 p, float radius)
        {
            if (!TheWaningBorder.Navigation.NavGridQuery.IsWorldStandable(p)) return false;
            if (AIWallPlanner.TerrainBlockedAt(p.x, p.z)) return false;
            for (int i = 0; i < 12; i++)
            {
                float a = i * (math.PI / 6f);
                float cx = math.cos(a), sz = math.sin(a);
                for (int ring = 1; ring <= 2; ring++)
                {
                    float r = radius * (ring == 1 ? 1f : 0.5f);
                    var q = new float3(p.x + cx * r, p.y, p.z + sz * r);
                    if (!TheWaningBorder.Navigation.NavGridQuery.IsWorldStandable(q)) return false;
                    if (AIWallPlanner.TerrainBlockedAt(q.x, q.z)) return false;
                }
            }
            return true;
        }

        private static bool BuildingWithin(NativeArray<LocalTransform> xfs, float3 p, float radius)
        {
            float r2 = radius * radius;
            for (int i = 0; i < xfs.Length; i++)
            {
                float dx = xfs[i].Position.x - p.x, dz = xfs[i].Position.z - p.z;
                if (dx * dx + dz * dz <= r2) return true;
            }
            return false;
        }

        /// <summary>
        /// A visible hostile army (pressOnArmyMinUnits or more units) within
        /// pressOnArmyRadius of this army's centroid or of
        /// <paramref name="nextPos"/>; its centroid in <paramref name="at"/>.
        /// Visibility only — a remembered army has moved on.
        /// </summary>
        private bool TryHostileArmyNear(EntityManager em, Faction faction, Mission mission,
            float3 nextPos, out float3 at, out int count)
        {
            at = default; count = 0;
            int need = math.max(1, Cfg.pressOnArmyMinUnits);
            float radius = math.max(0f, Cfg.pressOnArmyRadius);
            if (radius <= 0f) return false;
            float3 armyAt = ArmyCentroid(em, mission, out int counted);
            for (int probe = 0; probe < 2; probe++)
            {
                if (probe == 0 && counted == 0) continue;
                float3 c = probe == 0 ? armyAt : nextPos;
                AITactics.LivePowerAround(em, faction, c, radius, _tacticsScratch,
                    out _, out _, out float3 hc, out int hn);
                if (hn < need || !VisibleNow(faction, hc)) continue;
                at = StandableToward(hc, counted > 0 ? armyAt : c);
                count = hn;
                return true;
            }
            return false;
        }

        private static bool OpenDisc(float3 p, float radius)
        {
            if (radius <= 0f) return true;
            if (AIWallPlanner.TerrainBlockedAt(p.x, p.z)) return false;
            for (int i = 0; i < 8; i++)
            {
                float a = i * (math.PI / 4f);
                float cx = math.cos(a), sz = math.sin(a);
                if (AIWallPlanner.TerrainBlockedAt(p.x + cx * radius, p.z + sz * radius)) return false;
                if (AIWallPlanner.TerrainBlockedAt(p.x + cx * radius * 0.5f, p.z + sz * radius * 0.5f)) return false;
            }
            return true;
        }

        private static float3 StandableToward(float3 p, float3 toward)
        {
            if (TheWaningBorder.Navigation.NavGridQuery.IsWorldStandable(p)) return p;
            float3 d = toward - p; d.y = 0f;
            float len = math.length(d);
            if (len < 1e-3f) return p;
            d /= len;
            for (float s = StandableStepMetres; s < len; s += StandableStepMetres)
            {
                float3 q = p + d * s;
                if (TheWaningBorder.Navigation.NavGridQuery.IsWorldStandable(q)) return q;
            }
            return toward;
        }

        /// <summary>
        /// THE MUSTER WAITS FOR THE FARTHEST MAN (2026-10-25). The wait was a
        /// flat musterTimeoutSeconds, which on a 1 km map is less than the
        /// walk of a soldier drafted from a far territory (claim squads,
        /// Sanctum garrisons, tower posts) — a third of the musters left
        /// without him. The budget is the base wait plus the farthest
        /// member's straight-line walk at musterWalkSpeed, capped at
        /// musterTimeoutMaxSeconds so a man who cannot arrive never holds
        /// the wave for good.
        /// </summary>
        private static float MusterBudget(EntityManager em,
            System.Collections.Generic.List<Entity> members, float3 musterPos)
        {
            float far = 0f;
            for (int i = 0; i < members.Count; i++)
            {
                if (!em.HasComponent<LocalTransform>(members[i])) continue;
                float3 d = em.GetComponentData<LocalTransform>(members[i]).Position - musterPos;
                far = math.max(far, math.sqrt(d.x * d.x + d.z * d.z));
            }
            float walk = Cfg.musterWalkSpeed > 0f ? far / Cfg.musterWalkSpeed : 0f;
            return math.min(Cfg.musterTimeoutSeconds + walk,
                math.max(Cfg.musterTimeoutSeconds, Cfg.musterTimeoutMaxSeconds));
        }

        /// <summary>The first match second this faction may attack: the tier's
        /// firstAttackEarliestSeconds, shortened for Rush and Aggressive
        /// (decision 84: rushFirstAttackShare / aggressiveFirstAttackShare).</summary>
        private static float FirstAttackEarliest(EntityManager em, Faction faction, in AIDifficultyProfile profile)
        {
            float t = profile.FirstAttackEarliestSeconds;
            if (!AIPersonalityLookup.TryGet(em, faction, out var who)) return t;
            float share = who == AIPersonality.Rush ? Cfg.rushFirstAttackShare
                        : who == AIPersonality.Aggressive ? Cfg.aggressiveFirstAttackShare : 1f;
            return share > 0f ? t * math.min(1f, share) : t;
        }

        private void TickAttackWaves(EntityManager em, Entity brainEntity, Faction faction,
            ref SimpleAIState aiState, AISettingsSO settings, AISettingsSO.PersonalityBlock personality,
            AIDifficultyProfile profile, float now)
        {
            // A test stand-in for a new player: builds and defends, never attacks.
            if (GameSettings.IsPassiveAI(faction)) return;
            if (now < FirstAttackEarliest(em, faction, profile)) return;

            // THE FALL CLOCK RUNS (decision 69: Fortress, Temple and landmark
            // all down): no wave leaves — every soldier guards the rebuild
            // (EvaluatePosture).
            if (FallClockRunning(em, faction, out _))
            {
                aiState.NextWaveTime = math.max(aiState.NextWaveTime, now + Cfg.waveRetrySeconds);
                return;
            }

            // WAVE HEARTBEAT (2026-08-30): the second-wave freeze was
            // SILENT — one launch, then eleven minutes of nothing, with no
            // BLOCKED line and no exception. Every gate value, once a
            // minute, so "no wave and no reason" cannot happen again.
            if (!_waveHeartbeat.TryGetValue((int)faction, out float hb) || now >= hb)
            {
                _waveHeartbeat[(int)faction] = now + 60f;
                AILogger.Log(faction, "WAVE",
                    $"heartbeat now={(int)now}s next={(int)aiState.NextWaveTime}s " +
                    $"active={aiState.WaveActive} n={aiState.WaveNumber} " +
                    $"posture={aiState.Posture} start={(int)aiState.WaveStartTime}s");
            }

            // THE VICTORY PLAN (Game_AI.md § 6aa): a road that does not go through
            // the enemy's army sends no wave and no reinforcement.
            if (VictoryHoldsWaves(faction))
            {
                aiState.NextWaveTime = math.max(aiState.NextWaveTime, now + Cfg.waveRetrySeconds);
                return;
            }

            // The live army's reinforcement armies, and the news that it died.
            ReinforceActiveWave(em, faction, ref aiState, now);

            // A raiding personality harasses the enemy's extractors on its
            // own timer (Game_AI.md § 3b), between waves as well as with them.
            TickRaids(em, brainEntity, faction, ref aiState, settings, personality, now);

            // THE SHARDBOUND KING LEADS (2026-10-20, Game_AI.md § 6l):
            // developer: "AI is too shy when attacking with the shardroot
            // bearer." An idle Shardbound King launches a wave the moment the
            // normal minimum is met — no cooldown, no claim yield, no strength
            // or assessment hold — and marches at its head.
            Entity kingLead = AscendedHeroToLead(em, faction, now);
            // ONE ARMY AT A TIME (2026-11-04): while it lives, the next body of
            // soldiers leaves as its reinforcement, above.
            if (aiState.WaveActive != 0 && kingLead == Entity.Null) return;
            // EASY HOLDS BACK ONCE IT IS CLEARLY AHEAD (Game_AI.md § 2): a new player
            // should be able to come back.
            if (profile.HoldBackAheadRatio > 0f && kingLead == Entity.Null)
            {
                int myScore = BoardScore(em, faction), bestOther = 0;
                for (int i = 0; i < GameSettings.TotalPlayers; i++)
                {
                    var f = (Faction)i;
                    if (f != faction && Alliances.AreHostile(faction, f))
                        bestOther = math.max(bestOther, BoardScore(em, f));
                }
                if (bestOther > 0 && myScore >= bestOther * profile.HoldBackAheadRatio)
                {
                    aiState.NextWaveTime = now + Cfg.waveRetrySeconds;
                    return;
                }
            }
            // The wave timer yields, with no wave out, to a hostile countdown
            // and to an ally's wave that just left (decision 114).
            bool timerYields = aiState.WaveActive == 0
                && ((Cfg.allInCountdownIgnoresFloor && HostileCountdownRunning(em, faction))
                    || TryAlliedRally(faction, now, out _, out _));
            if (now < aiState.NextWaveTime && kingLead == Entity.Null && !timerYields) return;

            // CLAIMS OUTRANK WAVES while open ground waits for soldiers and
            // nothing threatens home (Game_AI.md § 5b) — bounded, so a wave
            // still goes after claimWaveYieldMaxSeconds.
            // (Not under the all-in, § 6n: the claim squads are released.)
            bool allIn = AllInArmed(faction);
            if (!allIn && kingLead == Entity.Null && ClaimsYieldWave(faction, aiState.Posture, now)) return;

            // A TARGET, NOT A DOORSTEP (2026-09-12, Game_AI.md 8). WaveBaseUnits
            // is 4 to 6, so the bar was met the moment a couple of bodies came
            // free: Red launched waves of TWO into a defended base, wasted
            // them, and reset its own timer doing it. The bar now scales with
            // the army the faction is actually trying to keep -- half of
            // DesiredMilitary -- with the base value as the floor so an early
            // rush still goes, and the existing `overdue` release still fires
            // it regardless once a wave is late. Big armies wait to be armies.
            int bar = (int)math.round(profile.WaveBaseUnits
                                      * PlanProfileOf(faction).WaveBarScale);
            // With a standing floor (Game_AI.md 6a) the wave is drawn from the
            // surplus above it, so half of THAT is the bar.
            int standFloor = StandingArmyFloor(em, faction, profile, aiState.DesiredMilitary);
            int minUnits = math.max(2, math.max(bar, (aiState.DesiredMilitary - standFloor) / 2));

            // A SHARE OF THE ARMY IT HAS, NOT OF THE ONE IT WANTS (2026-10-05,
            // Mirror Marches v3). DesiredMilitary jumps to 200 at age-up, so
            // half of it asked a 30-unit army for 85 idle, and the population
            // clamp below made it worse for the tier that houses fastest:
            // Expert's cap passed 200 by minute 15 and its bar read 66-73
            // while Easy's read 30 — Expert attacked at 22-25 minutes against
            // a 180 s earliest. A wave now also goes once waveLiveArmyShare
            // of the LIVE army stands idle above the floor (never below the
            // tier's base bar); the strength gate past strengthWaveAfterSeconds
            // still decides whether that army is enough.
            if (Cfg.waveLiveArmyShare > 0f)
            {
                int alive = CountAliveMilitary(em, faction);
                int liveBar = (int)math.ceil(math.max(0, alive - standFloor) * math.saturate(Cfg.waveLiveArmyShare));
                minUnits = math.max(bar, math.min(minUnits, liveBar));
            }

            // NEVER ASK FOR MORE THAN THE POPULATION CAP CAN HOLD
            // (2026-09-12). DesiredMilitary is SustainArmyCap x the plan's
            // ArmyScale and reaches 320, so half of it is 160 -- and the hard
            // population ceiling is 200, most of which is workers, support and
            // units already committed. Green stood at 200/200 population with
            // an army of 157 and logged "need 160 idle" forever: an army that
            // large is physically unable to field the bar its own target
            // implies, so the late game stopped attacking entirely.
            //
            // Halving an impossible number gives an impossible number. Clamp
            // the bar to a fraction of what the faction can ACTUALLY hold, and
            // the maxed-out army becomes the thing that launches waves instead
            // of the thing that blocks them.
            PopulationHelper.TryGetFactionPopulation(faction, out int barPop, out int barCap);
            int affordable = math.max(4, (barCap > 0 ? barCap : barPop) / 3);
            minUnits = math.min(minUnits, affordable);

            // PAST THE MARK, A WAVE LAUNCHES ON STRENGTH (2026-10-04,
            // Game_AI.md 6a). This replaced "past minute 25, nothing leaves
            // home below FULL population", which held late waves 221 times in
            // one 60-minute batch while banks piled up 34k supplies and 27k
            // iron: a faction that could not fill its cap simply stopped
            // attacking. The late game should still be decided by real pushes
            // rather than half-armies, so the bar is now the fight itself --
            // the army's power against the best known defence at the
            // objective (TryLaunchAttack) -- with a head-count FLOOR so a tiny
            // army never trickles out at an undefended target. Like the rule
            // it replaced, it outranks the overdue release.
            // A CAUTIOUS PERSONALITY TESTS EVERY WAVE (Game_AI.md § 3b): from
            // its strengthGateFromSeconds (Defensive: from the start) the wave
            // must beat the known defence too. Before the config's mark the
            // head-count bar above still applies as well — a big army that
            // can win, not a small one that happens to.
            float gateFrom = Cfg.strengthWaveAfterSeconds;
            if (personality != null) gateFrom = math.min(gateFrom, personality.strengthGateFromSeconds);
            bool strengthGate = now >= gateFrom;
            if (strengthGate && now >= Cfg.strengthWaveAfterSeconds)
                minUnits = math.min(affordable, math.max(2, (int)math.round(
                    Cfg.strengthWaveMinArmy * PlanProfileOf(faction).WaveBarScale)));

            // THE ALL-IN TAKES EVERYTHING IDLE ABOVE THE HOME GUARD (§ 6n):
            // the bar is a token head count, never a share of the army.
            if (allIn) minUnits = math.max(2, Cfg.allInMinWaveUnits);

            // Whatever stands above the reserve goes: the first army at its time, a
            // replacement as soon as the last is dead AND it reaches
            // waveReplacePopShare of the population cap (2026-11-04: groups of 10
            // every few minutes were the trickle again). Past
            // waveReplaceMaxWaitSeconds it goes as long as it is an army at all.
            minUnits = math.max(2, Cfg.reinforceMinGroup);
            if (aiState.WaveNumber > 0 && now - aiState.ArmyDiedAt < Cfg.waveReplaceMaxWaitSeconds)
                minUnits = math.max(minUnits,
                    (int)math.ceil((barCap > 0 ? barCap : barPop) * Cfg.waveReplacePopShare));
            // The one skip inside TryLaunchAttack is now the only strength test.
            strengthGate = false;

            _kingLeads = kingLead;
            bool launchedWave = TryLaunchAttack(em, brainEntity, faction, minUnits, strengthGate,
                    ref aiState, settings, personality, profile, now, out int waveSize);
            _kingLeads = Entity.Null;
            if (kingLead != Entity.Null)
            {
                if (launchedWave)
                    AILogger.Log(faction, "SHARDROOT",
                        $"the Shardbound King leads wave {aiState.WaveNumber + 1} ({waveSize} strong)");
                else
                    _kingWaveRetryAt[(int)faction] = now + Cfg.waveRetrySeconds;
            }
            if (launchedWave)
            {
                aiState.WaveSkipped = 0;
                // THE WHOLE ARMY ATTACKS (decision 88): the claim squads join
                // the army as the wave goes; they re-form between waves.
                if (Cfg.sendWholeArmy)
                    ReleaseClaimSquadsForWave(faction, 0, "the whole army attacks");
                aiState.WaveNumber++;
                // PRESS THE ADVANTAGE (2026-08-04 playtest: "the winning
                // player was very shy to attack, giving the other player
                // breathing space"): Pressure posture means the army is at
                // or above its desired size — a winner should convert that
                // NOW, not politely wait a full interval.
                // Never slower than the five-minute cadence, whatever the tier.
                float interval = profile.AttackWaveIntervalSeconds
                    * (aiState.Posture == AIPosture.Pressure ? 0.5f : 1f);
                if (allIn && Cfg.allInWaveIntervalSeconds > 0f)
                    interval = math.min(interval, Cfg.allInWaveIntervalSeconds);
                aiState.NextWaveTime = now + interval;
                aiState.NextReinforceArmyTime = now + profile.AttackWaveIntervalSeconds;
                AILogger.Log(faction, "WAVE",
                    $"wave {aiState.WaveNumber} LAUNCHED at {(int)now}s with {waveSize} unit(s) " +
                    $"(min {minUnits}, posture {aiState.Posture}); " +
                    $"next at {(int)aiState.NextWaveTime}s");
            }
            else
            {
                aiState.NextWaveTime = aiState.WaveSkipped != 0 && aiState.WaveSkipUntil > now
                    ? aiState.WaveSkipUntil
                    : now + Cfg.waveRetrySeconds;
                // A wave that cannot launch for minutes is the "20 min, zero
                // attacks" bug class — log the why once per ~2 minutes.
                if ((int)(now / 120f) != (int)((now - Cfg.waveRetrySeconds) / 120f))
                {
                    TWBLog.Log($"[AI {faction}] wave {aiState.WaveNumber + 1} blocked at " +
                               $"{(int)now}s (need {minUnits} idle military above a standing floor of {standFloor}, posture " +
                               $"{aiState.Posture}, desired {aiState.DesiredMilitary})");
                    AILogger.Log(faction, "WAVE",
                        $"wave {aiState.WaveNumber + 1} BLOCKED at {(int)now}s " +
                        $"(need {minUnits} population idle above standing floor {standFloor}, posture {aiState.Posture}, " +
                        $"desired {aiState.DesiredMilitary})");
                }
            }
        }
    }
}
