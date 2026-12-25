// SimpleAISystem.Expansion.cs
// Territory claiming: the AI marches soldiers onto ground to take it.
// Partial of SimpleAISystem.cs.
//
// ─────────────────────────────────────────────────────────────────────────
// docs/Design/Territory_Claims.md (2026-09-29): ground belongs to whoever
// STANDS on it. There is no claim building any more — the Hall is removed —
// so the AI's expansion loop is:
//
//   1. rank every territory next to its Fortress-linked ground that has
//      resource nodes (only node ground can be LOCKED, so only node ground is
//      worth taking);
//   2. send claim squads of idle soldiers to stand on them, IN PARALLEL, each
//      sized to the known threat there, until the army is stretched (there
//      is no territory cap — Territory_Claims.md §10, 2026-10-04: a faction
//      holds what it can defend); squads pre-stage before the age-up lands;
//   3. the ordinary extractor pass then builds on the new ground's nodes
//      (TerritoriesOf now includes it), and the first finished extractor
//      LOCKS the territory;
//   4. locked ground no longer needs its garrison, so the squad is released
//      back to the army.
//
// The squad is a SEPARATE draft from the attack waves: its members are
// excluded from every wave/merge draft while they hold (IsClaimSquadMember),
// or the next wave would pull them off the ground mid-claim and the meter
// would drain back.
// ─────────────────────────────────────────────────────────────────────────

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Economy;
using TheWaningBorder.World.Regions;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.AI
{
    public partial class SimpleAISystem : SystemBase
    {
        #region Cached queries

        static readonly ComponentType[] QT_HallTagFactionTagLocalTransform =
        {
            ComponentType.ReadOnly<HallTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_HallTagFactionTagLocalTransform;

        #endregion

        /// <summary>AIPivotalReserve key of the retired Hall claim pot. Kept
        /// so the economy's reserve bookkeeping still compiles against it; no
        /// one sets it any more.</summary>
        private const string ClaimReserveKey = "ClaimHall";

        /// <summary>A squad standing on a territory to claim it.</summary>
        private sealed class ClaimSquad
        {
            public int Territory;
            public float3 Point;
            public readonly List<Entity> Members = new List<Entity>();
            public float StartedAt;
            public float NextReorderAt;
            /// <summary>The point the squad was last ORDERED to as a group.
            /// A member still attack-moving while this equals
            /// <see cref="Point"/> is marching under that order and is left in
            /// its formation — re-issuing re-plans (and halts) the group.</summary>
            public float3 OrderedPoint;
            /// <summary>Sent to LOOK at ground it has never seen, not to take
            /// known nodes; released the moment that ground is seen.</summary>
            public bool Exploring;
            /// <summary>Sent to CLEAR the curse nodes off curse-held ground
            /// with veilstone in it; becomes an ordinary claim the moment the
            /// last node there falls (Game_AI.md § Veilstone-driven conquest).</summary>
            public bool CurseAssault;
            /// <summary>RECONQUEST (Game_AI.md 5b, 2026-10-05): sent to raze a
            /// rival's locking buildings off its unwalled territory; becomes
            /// an ordinary claim when the last one falls.</summary>
            public bool HostileAssault;
            /// <summary>Sent before the age-up landed (claims open at age-up,
            /// Territory_Claims.md §10): waits on the ground, and its clock
            /// starts when the era turns.</summary>
            public bool Staged;
            /// <summary>Sim time the ground became claimed by us (0 = not yet);
            /// the squad then waits claimHoldForLockSeconds for a lock.</summary>
            public float ClaimedAt;
        }

        /// <summary>A territory the claim round may send a squad to.</summary>
        private struct ClaimCandidate
        {
            public int Region;
            public float3 Point;
            public bool CurseHeld;
            public bool HostileHeld;
            public bool Exploring;
            public float Score;
            public int Outcrops;
        }

        // Host-only managed state, same as _missions. Per faction: every
        // claim squad it has out (Game_AI.md § 5b — claims go out in PARALLEL).
        private readonly Dictionary<int, List<ClaimSquad>> _claimSquads = new Dictionary<int, List<ClaimSquad>>();
        private readonly Dictionary<int, float> _nextClaimTime = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _nextClaimLog = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _nextExpandLog = new Dictionary<int, float>();

        /// <summary>
        /// (faction, region) -> sim time a failed claim there expires. A squad
        /// wiped out or timed out on a territory marks it, so the scorer tries
        /// the runner-up instead of feeding the same ground forever.
        /// </summary>
        private readonly Dictionary<(int faction, int region), float> _siteBlocked = new();

        /// <summary>Members of any live claim squad, for the draft exclusion.</summary>
        private readonly HashSet<Entity> _claimSquadMembers = new HashSet<Entity>();

        /// <summary>Per faction: the CLAIMED territories it held last think —
        /// a territory gone from it since is a loss (consolidate).</summary>
        private readonly Dictionary<int, HashSet<int>> _claimedLastThink = new Dictionary<int, HashSet<int>>();
        private readonly Dictionary<int, (float At, int Region)> _lastTerritoryLoss = new Dictionary<int, (float, int)>();

        /// <summary>Per faction: true while expansion is consolidating
        /// (stretched or just lost ground) — the Fortress picker saves then.</summary>
        private readonly Dictionary<int, bool> _consolidating = new Dictionary<int, bool>();

        /// <summary>Per faction: last sim time a claim round could not staff a
        /// candidate for want of idle soldiers — the waves yield to it.</summary>
        private readonly Dictionary<int, float> _claimWantsSoldiersAt = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _claimWaveYieldSince = new Dictionary<int, float>();
        /// <summary>Until when the yield is SPENT for this faction: a wave
        /// attempt is owed (Game_AI.md § 5b, 2026-10-05).</summary>
        private readonly Dictionary<int, float> _claimWaveYieldSpentUntil = new Dictionary<int, float>();

        private int _claimEpoch = -1;

        // Host scratch (main thread only).
        private readonly List<ClaimCandidate> _claimCandidates = new List<ClaimCandidate>();
        private readonly List<Entity> _claimPool = new List<Entity>();
        private readonly List<Entity> _claimDraft = new List<Entity>();
        private readonly List<float3> _claimSupplyNodes = new List<float3>();
        private readonly System.Text.StringBuilder _claimRoundLog = new System.Text.StringBuilder();

        /// <summary>True while this unit is holding ground for a claim —
        /// wave and merge drafts must leave it where it stands.</summary>
        /// <remarks>Also true for a soldier answering an attack on the economy
        /// (SimpleAISystem.EconomyDefence.cs): every draft that leaves claim
        /// squads alone must leave a response alone too, or the next wave or
        /// reclaim pulls it off the fight it was sent to (Game_AI.md § 5i).
        /// Curse-clearing sorties are claim squads, so they are covered.</remarks>
        /// <summary>
        /// Decision 84: a Rush or Aggressive AI whose wave is short releases
        /// its claim squads into the army, as the all-in does (§ 6n). Returns
        /// the units freed (0 when there were none).
        /// </summary>
        private int ReleaseClaimSquadsForWave(Faction faction, int shortBy, string why)
        {
            var squads = ClaimSquadsOf((int)faction);
            if (squads.Count == 0) return 0;
            // Only when they make up the shortfall: a wave still short after
            // them would just strip the expansion for nothing.
            int held = 0;
            for (int i = 0; i < squads.Count; i++) held += squads[i].Members.Count;
            if (held < shortBy) return 0;
            int freed = 0, count = 0;
            for (int i = squads.Count - 1; i >= 0; i--)
            {
                // A curse sortie finishes its node (decision 105): the ground
                // it frees is the only ground a landlocked faction can take.
                if (squads[i].CurseAssault) continue;
                freed += squads[i].Members.Count;
                count++;
                ReleaseClaimSquad(squads[i]);
                squads.RemoveAt(i);
            }
            if (count > 0)
                AILogger.Log(faction, "WAVE", $"{count} claim squad(s) released into the army ({freed} unit(s)) — {why}");
            return freed;
        }

        private bool IsClaimSquadMember(Entity e) => _claimSquadMembers.Contains(e) || IsSanctumGuard(e) || IsEconResponder(e)
            || IsWallPosted(e);   // a tower or wall post (SimpleAISystem.WallDefence.cs)

        /// <summary>
        /// Is <paramref name="e"/> a member of one of the faction's missions?
        /// Called once per soldier inside whole-army walks, and it used to be
        /// a List.Contains over every mission's roster — O(army x enrolled)
        /// per walk (2026-10-16 perf). Now a set, rebuilt only when the
        /// faction, the think memo or the rosters' shape (mission count +
        /// member total, O(missions) to read) changed since the last ask.
        /// </summary>
        private bool IsEnrolledInMission(Faction faction, Entity e)
        {
            var missions = MissionsFor(faction);
            int members = 0;
            for (int i = 0; i < missions.Count; i++) members += missions[i].Members.Count;
            if (_enrolledFaction != faction || _enrolledStamp != _memoStamp
                || _enrolledMissions != missions.Count || _enrolledMembers != members)
            {
                _enrolledFaction = faction;
                _enrolledStamp = _memoStamp;
                _enrolledMissions = missions.Count;
                _enrolledMembers = members;
                _enrolledLookup.Clear();
                for (int i = 0; i < missions.Count; i++)
                {
                    var roster = missions[i].Members;
                    for (int k = 0; k < roster.Count; k++) _enrolledLookup.Add(roster[k]);
                }
            }
            return _enrolledLookup.Contains(e);
        }

        private readonly HashSet<Entity> _enrolledLookup = new HashSet<Entity>();
        private Faction _enrolledFaction = (Faction)255;
        private int _enrolledStamp = -1, _enrolledMissions = -1, _enrolledMembers = -1;

        private List<ClaimSquad> ClaimSquadsOf(int key)
        {
            if (!_claimSquads.TryGetValue(key, out var list))
                _claimSquads[key] = list = new List<ClaimSquad>();
            return list;
        }

        /// <summary>
        /// DEFEND-BASED EXPANSION (Game_AI.md § 5b; Territory_Claims.md §10,
        /// 2026-10-04: there is no territory cap — a faction holds what it can
        /// defend). Every think: tick the squads out; before the age-up lands,
        /// pre-stage squads on the best targets once the landmark stands; after
        /// it, send a squad to every free claimable territory the army can
        /// spare one for, in parallel, sized to the known threat there — until
        /// the army is STRETCHED (power per held territory below the floor) or
        /// just lost ground, when it consolidates instead.
        /// </summary>
        private void EnsureTerritoryClaim(EntityManager em, Faction faction, AIPosture posture,
            in AIDifficultyProfile profile, float now)
        {
            if (!RegionMap.Ready || !TerritoryOwnership.Ready) return;

            if (_claimEpoch != SimCadence.Epoch)
            {
                _claimEpoch = SimCadence.Epoch;
                _claimSquads.Clear();
                _claimSquadMembers.Clear();
                _nextClaimTime.Clear();
                _nextClaimLog.Clear();
                _nextExpandLog.Clear();
                _siteBlocked.Clear();
                _claimedLastThink.Clear();
                _lastTerritoryLoss.Clear();
                _consolidating.Clear();
                _claimWantsSoldiersAt.Clear();
                _claimWaveYieldSince.Clear();
                _claimWaveYieldSpentUntil.Clear();
            }

            int key = (int)faction;
            bool aged = HasAgedUp(em, faction);
            var squads = ClaimSquadsOf(key);
            for (int i = squads.Count - 1; i >= 0; i--)
                if (TickClaimSquad(em, faction, squads[i], aged, now))
                    squads.RemoveAt(i);

            TrackTerritoryLosses(faction, now);
            _consolidating[key] = false;

            // THE ALL-IN (Game_AI.md § 6n): every claim squad — curse-clearing
            // sorties included — is released into the army, and no new round
            // goes out. The army takes ground by standing on what it razes.
            if (AllInArmed(faction))
            {
                if (squads.Count > 0)
                {
                    int freed = 0;
                    for (int i = 0; i < squads.Count; i++)
                    {
                        freed += squads[i].Members.Count;
                        ReleaseClaimSquad(squads[i]);
                    }
                    AILogger.Log(faction, "ALL-IN",
                        $"{squads.Count} claim squad(s) released into the army ({freed} unit(s))");
                    squads.Clear();
                }
                return;
            }

            // APPETITE IS THE PLAN'S, with a floor: territory is the income
            // that pays for every plan's army, so nobody opts out of eating.
            float appetite = math.max(PlanProfileOf(faction).ClaimAppetite, 1f);
            int maxParallel = math.max(1, (int)math.round(
                Cfg.claimMaxParallelSquads * math.max(0.1f, profile.ExpansionDrive) * appetite));

            if (!aged)
            {
                // CLAIMS OPEN AT AGE-UP. Once the landmark stands the age-up
                // is a build timer away: pre-stage the squads on their targets
                // now, so the meters start filling the moment the era turns.
                if (!FactionHasLandmark(em, faction))
                {
                    LogClaimBlocked(faction, now, "Age 0 — claims open at age-up");
                    return;
                }
                if (squads.Count > 0) return;   // staged already
                if (_nextClaimTime.TryGetValue(key, out float nextStage) && now < nextStage) return;
                _nextClaimTime[key] = now + Cfg.claimAttemptInterval * math.max(0.1f, profile.TerritoryCadenceScale);
                LaunchClaimRound(em, faction, maxParallel, prestage: true, now);
                return;
            }

            if (_nextClaimTime.TryGetValue(key, out float next) && now < next) return;
            bool surplus = IsVeilstoneSurplus(em, faction);
            // PACE IS THE LADDER (2026-10-05, Game_AI.md § 2): the tier's
            // territoryCadenceScale stretches or shortens every claim round.
            float interval = Cfg.claimAttemptInterval * math.max(0.1f, profile.TerritoryCadenceScale);
            if (surplus && Cfg.surplusClaimIntervalScale > 0f) interval *= Cfg.surplusClaimIntervalScale;
            _nextClaimTime[key] = now + interval;

            // A THREAT AT HOME OUTRANKS NEW GROUND: squads already out stay,
            // nothing new leaves while the base is being defended.
            if (posture == AIPosture.Defend)
            {
                LogClaimBlocked(faction, now, "home under threat — new claims wait");
                return;
            }

            // CONSOLIDATE AFTER A LOSS: ground just lost says the army is not
            // holding what it has.
            if (_lastTerritoryLoss.TryGetValue(key, out var loss)
                && now - loss.At < Cfg.expandLossConsolidateSeconds)
            {
                _consolidating[key] = true;
                LogExpand(faction, now,
                    $"lost {RegionMap.NameOf(loss.Region)} {(int)(now - loss.At)}s ago — consolidating " +
                    $"for {(int)(Cfg.expandLossConsolidateSeconds - (now - loss.At))}s");
                return;
            }

            // STRETCHED: army power per held territory (claims under way
            // included) below the floor. Each new claim adds one territory,
            // so the round may only add as many as the floor still covers.
            int held = TheWaningBorder.World.TerritoryClaimSystem.TerritoriesHeldBy(faction);
            int armyPower = ArmyPowerOf(em, faction);
            float floor = Cfg.expandPowerPerTerritoryFloor / appetite;
            int room = floor > 0f ? (int)math.floor(armyPower / floor) - held : int.MaxValue;
            if (held >= Cfg.expandStretchMinTerritories && room <= 0)
            {
                _consolidating[key] = true;
                LogExpand(faction, now,
                    $"stretched (power/territory {armyPower / math.max(1, held)} < {floor:0}, " +
                    $"{held} territories, army power {armyPower}) — consolidating");
                return;
            }
            if (held < Cfg.expandStretchMinTerritories)
                room = math.max(room, Cfg.expandStretchMinTerritories - held);

            int slots = math.min(maxParallel - squads.Count, room);
            if (slots <= 0) return;
            LaunchClaimRound(em, faction, slots, prestage: false, now);
        }

        /// <summary>
        /// One claim round: rank every candidate, then staff as many as
        /// <paramref name="slots"/> allows from the idle army, nearest
        /// soldiers first, each squad sized to the known threat at its target.
        /// </summary>
        private void LaunchClaimRound(EntityManager em, Faction faction, int slots, bool prestage, float now)
        {
            int key = (int)faction;
            var squads = ClaimSquadsOf(key);
            CollectClaimCandidates(em, faction, now);
            if (_claimCandidates.Count == 0)
            {
                LogClaimBlocked(faction, now, "no claimable territory next to Fortress-linked ground");
                if (_claimLandlockedEpoch != SimCadence.Epoch) { _claimLandlockedEpoch = SimCadence.Epoch; _claimLandlockedAt.Clear(); }
                _claimLandlockedAt[key] = now;   // the curse sortie's cue (CurseClear.cs)
                return;
            }

            int armyCount = BuildClaimPool(em, faction);
            int inSquads = 0;
            bool exploringOut = false, curseOut = false;
            for (int i = 0; i < squads.Count; i++)
            {
                inSquads += squads[i].Members.Count;
                exploringOut |= squads[i].Exploring;
                curseOut |= squads[i].CurseAssault || squads[i].HostileAssault;
            }
            int budget = (int)math.floor((armyCount + inSquads) * Cfg.claimArmyShare) - inSquads;
            bool surplus = !prestage && IsVeilstoneSurplus(em, faction);

            _claimRoundLog.Clear();
            int launched = 0;
            bool shortOfSoldiers = false;
            for (int c = 0; c < _claimCandidates.Count && launched < slots; c++)
            {
                var cand = _claimCandidates[c];
                if (cand.Exploring && exploringOut) continue;

                var squad = new ClaimSquad
                {
                    Territory = cand.Region, Point = cand.Point, StartedAt = now,
                    Exploring = cand.Exploring, CurseAssault = cand.CurseHeld,
                    HostileAssault = cand.HostileHeld, Staged = prestage,
                };

                if (cand.CurseHeld || cand.HostileHeld)
                {
                    // A curse node is guarded by its garrison (§6.7), a
                    // rival's ground by its army: the free army goes only
                    // when it wins there, and one assault at a time.
                    if (curseOut || prestage) continue;
                    bool drafted = cand.CurseHeld
                        ? DraftCurseAssault(em, faction, squad, now)
                        : DraftHostileAssault(em, faction, squad, now);
                    if (!drafted) continue;
                    curseOut = true;
                    for (int m = 0; m < squad.Members.Count; m++) _claimPool.Remove(squad.Members[m]);
                    budget -= squad.Members.Count;
                }
                else
                {
                    // SIZED TO THE KNOWN THREAT: what the faction has seen
                    // there (unseen ground counts as empty — the squad looks).
                    int threat = 0;
                    if (AICommon.IsKnownGround(faction, cand.Point))
                        threat = TacticalQuery.EnemyStrengthInRadius(em, faction, cand.Point, Cfg.claimThreatRadius)
                               + AIEngagement.StaticDefencePower(em, faction, cand.Point, Cfg.claimThreatRadius);
                    int need = (int)math.ceil(threat * Cfg.claimThreatMargin);
                    int cap = math.min(Cfg.claimSquadMaxSize, budget);
                    _claimDraft.Clear();
                    int power = 0;
                    while (_claimDraft.Count < cap && _claimPool.Count > 0
                           && (_claimDraft.Count < Cfg.claimSquadMinSize || power < need))
                    {
                        int pick = NearestInPool(em, cand.Point);
                        var e = _claimPool[pick];
                        _claimPool.RemoveAt(pick);
                        _claimDraft.Add(e);
                        power += TacticalQuery.UnitStrength(em, e);
                    }
                    bool enough = _claimDraft.Count >= Cfg.claimSquadMinSize && power >= need;
                    if (!enough)
                    {
                        // Give the soldiers back for the next candidate.
                        for (int m = 0; m < _claimDraft.Count; m++) _claimPool.Add(_claimDraft[m]);
                        if (_claimPool.Count < Cfg.claimSquadMinSize || budget < Cfg.claimSquadMinSize)
                        {
                            shortOfSoldiers = true;
                            break;
                        }
                        _siteBlocked[(key, cand.Region)] = now + Cfg.claimHeldBackSeconds;
                        AILogger.Log(faction, "CLAIM",
                            $"{RegionMap.NameOf(cand.Region)} held back: the {_claimDraft.Count} soldiers " +
                            $"the army can spare have power {power} vs known threat {threat}");
                        continue;
                    }
                    for (int m = 0; m < _claimDraft.Count; m++) squad.Members.Add(_claimDraft[m]);
                    budget -= _claimDraft.Count;
                    // The squad marches as one formation (AICommon.IssueGroupOrder).
                    AICommon.IssueGroupOrder(em, squad.Members, squad.Point, attackMove: true, Cfg.waveArrivedRadius);
                    squad.OrderedPoint = squad.Point;
                }

                if (squad.Members.Count == 0) continue;
                squad.NextReorderAt = now + ClaimReorderSeconds;
                squads.Add(squad);
                foreach (var m in squad.Members) _claimSquadMembers.Add(m);
                if (cand.Exploring) exploringOut = true;
                launched++;
                if (_claimRoundLog.Length > 0) _claimRoundLog.Append(", ");
                _claimRoundLog.Append(RegionMap.NameOf(cand.Region)).Append(" (")
                    .Append(squad.Members.Count)
                    .Append(cand.CurseHeld ? ", curse assault" : cand.Exploring ? ", exploring" : "")
                    .Append(cand.Outcrops > 0 ? $", {cand.Outcrops} outcrop(s)" : "").Append(')');
                if (surplus && cand.Outcrops > 0)
                    LogSurplus(faction,
                        $"veilstone claim -> {RegionMap.NameOf(cand.Region)} ({cand.Outcrops} outcrop(s))");
            }

            if (launched == 0 && (shortOfSoldiers || budget < Cfg.claimSquadMinSize))
                shortOfSoldiers = true;
            if (shortOfSoldiers) _claimWantsSoldiersAt[key] = now;

            if (launched > 0)
                AILogger.Log(faction, "CLAIM",
                    (prestage ? $"pre-staged {launched} squad(s) for the age-up -> " : $"parallel {launched} squad(s) -> ")
                    + _claimRoundLog + $" | {squads.Count} out, {_claimCandidates.Count} candidate(s)");
            else if (shortOfSoldiers)
                LogClaimBlocked(faction, now,
                    $"no idle soldiers for a claim squad ({_claimCandidates.Count} candidate(s), " +
                    $"{_claimPool.Count} idle, claim budget {math.max(0, budget)})");
        }

        /// <summary>Soldiers free for a claim: the claim squad's eligibility
        /// (every other AI draft's). Returns the faction's combat-unit count.</summary>
        private int BuildClaimPool(EntityManager em, Faction faction)
        {
            _claimPool.Clear();
            int army = 0;
            var roster = OwnCombatRoster(em, faction);
            for (int i = 0; i < roster.Count; i++)
            {
                Entity e = roster.E[i];
                if (roster.UnderConstruction(i)) continue;
                if (roster.Verb(i)) continue;
                if (IsClaimSquadMember(e)) continue;
                army++;
                if (IsEnrolledInMission(faction, e)) continue;
                if (TransientState.Active<AttackMoveTag>(em, e)) continue;
                if (TransientState.Active<MoveCommand>(em, e)) continue;
                if (TransientState.Active<AttackCommand>(em, e)) continue;
                if (TransientState.Active<UserMoveOrder>(em, e)) continue;
                _claimPool.Add(e);
            }
            return army;
        }

        /// <summary>Index of the pooled soldier nearest <paramref name="at"/>
        /// (strict &lt; over pool order: deterministic).</summary>
        private int NearestInPool(EntityManager em, float3 at)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < _claimPool.Count; i++)
            {
                float d = math.distancesq(em.GetComponentData<LocalTransform>(_claimPool[i]).Position.xz, at.xz);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>The faction's whole army power (AIEngagement scale),
        /// claim squads and missions included — what defends the ground held.</summary>
        private static int ArmyPowerOf(EntityManager em, Faction faction)
        {
            int sum = 0;
            var roster = OwnCombatRoster(em, faction);
            for (int i = 0; i < roster.Count; i++)
            {
                if (roster.UnderConstruction(i)) continue;
                if (roster.Verb(i)) continue;
                sum += TacticalQuery.UnitStrength(em, roster.E[i]);
            }
            return sum;
        }

        /// <summary>Record a CLAIMED territory of ours that is no longer ours
        /// (decayed, drained or collapsed) — expansion consolidates after it.</summary>
        private void TrackTerritoryLosses(Faction faction, float now)
        {
            int key = (int)faction;
            if (!_claimedLastThink.TryGetValue(key, out var prev))
                _claimedLastThink[key] = prev = new HashSet<int>();
            for (int t = 0; t < RegionMap.Count; t++)
            {
                bool mineNow = TerritoryOwnership.OwnerOf(t) == key && TerritoryOwnership.IsClaimed(t);
                if (mineNow) { prev.Add(t); continue; }
                if (prev.Remove(t))
                {
                    _lastTerritoryLoss[key] = (now, t);
                    AILogger.Log(faction, "EXPAND", $"territory lost: {RegionMap.NameOf(t)}");
                }
            }
        }

        /// <summary>Is expansion consolidating (stretched, or ground just
        /// lost)? The Fortress picker saves for a lock then.</summary>
        private bool IsConsolidating(Faction faction)
            => _consolidating.TryGetValue((int)faction, out bool c) && c;

        /// <summary>
        /// CLAIMS OUTRANK WAVES (Game_AI.md § 5b): while a claim round recently
        /// found no idle soldiers for open ground, the attack waves leave the
        /// idle army to the claims — for at most claimWaveYieldMaxSeconds in a
        /// row, then one wave may go anyway. Never while defending.
        /// </summary>
        private bool ClaimsYieldWave(Faction faction, AIPosture posture, float now)
        {
            int key = (int)faction;
            // THE YIELD IS SPENT ONCE PER CADENCE (2026-10-05, Game_AI.md
            // 5b). After claimWaveYieldMaxSeconds the wave attempt that
            // followed usually failed on the idle count — the claim squads
            // hold the soldiers — and twenty seconds later the claims
            // re-armed another full yield: Expert, the tier with the most
            // claims, held its first wave until minute 15 while Hard attacked
            // at 11. Once the bound is reached, claims do not yield again
            // for a wave interval, so the wave gets its real chance.
            if (_claimWaveYieldSpentUntil.TryGetValue(key, out float spentUntil))
            {
                if (now < spentUntil) return false;
                _claimWaveYieldSpentUntil.Remove(key);
            }
            if (posture == AIPosture.Defend
                || !_claimWantsSoldiersAt.TryGetValue(key, out float at)
                || now - at > Cfg.claimWaveYieldWindowSeconds)
            {
                _claimWaveYieldSince.Remove(key);
                return false;
            }
            if (!_claimWaveYieldSince.TryGetValue(key, out float since))
                _claimWaveYieldSince[key] = since = now;
            if (now - since > Cfg.claimWaveYieldMaxSeconds)
            {
                _claimWaveYieldSince.Remove(key);
                _claimWantsSoldiersAt.Remove(key);
                _claimWaveYieldSpentUntil[key] = now + math.max(60f, ProfileOf(faction).AttackWaveIntervalSeconds);
                return false;
            }
            LogClaimBlocked(faction, now, "attack wave held — open ground needs the idle army");
            return true;
        }

        /// <summary>Seconds between re-issuing the move to squad members
        /// that finished a fight elsewhere and went idle off the ground.</summary>
        private const float ClaimReorderSeconds = 15f;

        /// <summary>A failed or timed-out target is skipped this long.</summary>
        private const float SiteBlockSeconds = 150f;

        /// <summary>One think of one squad. True when it was released.</summary>
        private bool TickClaimSquad(EntityManager em, Faction faction, ClaimSquad squad, bool aged, float now)
        {
            int key = (int)faction;

            for (int i = squad.Members.Count - 1; i >= 0; i--)
            {
                var m = squad.Members[i];
                if (!em.Exists(m) || !em.HasComponent<Health>(m)
                    || em.GetComponentData<Health>(m).Value <= 0)
                {
                    squad.Members.RemoveAt(i);
                    _claimSquadMembers.Remove(m);
                }
            }

            int t = squad.Territory;

            // A PRE-STAGED squad waits on its target for the age-up; its clock
            // starts when the era turns. A landmark that never finishes
            // releases it.
            if (squad.Staged)
            {
                if (aged)
                {
                    squad.Staged = false;
                    squad.StartedAt = now;
                    squad.NextReorderAt = now;
                    AILogger.Log(faction, "CLAIM",
                        $"{RegionMap.NameOf(t)}: age-up landed, staged squad of {squad.Members.Count} claims");
                }
                else if (squad.Members.Count == 0 || !FactionHasLandmark(em, faction)
                         || now - squad.StartedAt > Cfg.claimPrestageMaxSeconds)
                {
                    ReleaseClaimSquad(squad);
                    AILogger.Log(faction, "CLAIM", $"{RegionMap.NameOf(t)}: staged squad released (age-up not landing)");
                    return true;
                }
            }

            // An exploring squad's job ends when the ground is SEEN: release it
            // and re-pick at once, now knowing what stands there.
            if (squad.Exploring && squad.Members.Count > 0)
            {
                var seedAt = RegionMap.SeedOf(t);
                if (AICommon.IsKnownGround(faction, new float3(seedAt.x, 0f, seedAt.y)))
                {
                    ReleaseClaimSquad(squad);
                    _nextClaimTime[key] = now;
                    AILogger.Log(faction, "CLAIM", $"{RegionMap.NameOf(t)}: scouted, re-picking");
                    return true;
                }
            }

            // A CURSE ASSAULT clears the nodes first. While one stands in the
            // territory the squad's point is the nearest of them; when the
            // last one falls the outcrops are pacified and the squad turns
            // into an ordinary claim on the same ground, its clock restarted.
            if (squad.CurseAssault && squad.Members.Count > 0)
            {
                if (TryNearestCurseNodeIn(em, t, false, faction, squad.Point, out float3 node))
                {
                    if (math.distancesq(node.xz, squad.Point.xz) > 1f) squad.NextReorderAt = now;
                    squad.Point = node;
                }
                else
                {
                    squad.CurseAssault = false;
                    squad.StartedAt = now;
                    squad.NextReorderAt = now;
                    if (TryFirstKnownNodeIn(em, faction, t, out float3 stand)) squad.Point = stand;
                    AILogger.Log(faction, "CLAIM",
                        $"{RegionMap.NameOf(t)}: curse nodes cleared, squad of {squad.Members.Count} now claims it");
                    // The lock is re-evaluated on the claim system's next
                    // tick; judging "locked against us" now would read the
                    // dead node's lock and abandon the ground it just freed.
                    return false;
                }
            }

            // A RECONQUEST razes the rival's buildings first, the same way.
            if (squad.HostileAssault && squad.Members.Count > 0)
            {
                if (TryNearestHostileBuildingIn(em, t, false, faction, squad.Point, out float3 bld))
                {
                    if (math.distancesq(bld.xz, squad.Point.xz) > 1f) squad.NextReorderAt = now;
                    squad.Point = bld;
                }
                else
                {
                    squad.HostileAssault = false;
                    squad.StartedAt = now;
                    squad.NextReorderAt = now;
                    if (TryFirstKnownNodeIn(em, faction, t, out float3 stand)) squad.Point = stand;
                    AILogger.Log(faction, "CLAIM",
                        $"{RegionMap.NameOf(t)}: rival's holdings razed, squad of {squad.Members.Count} now claims it");
                    return false;
                }
            }

            bool owned = TerritoryOwnership.OwnerOf(t) == (int)faction;
            bool claimed = owned && TerritoryOwnership.IsClaimed(t);
            if (claimed && squad.ClaimedAt <= 0f) squad.ClaimedAt = now;
            bool done = owned && TerritoryOwnership.IsLocked(t);
            bool wiped = squad.Members.Count == 0;
            // Claimed ground waits for its lock (an extractor or a Fortress
            // going up there); unclaimed ground has the claim timeout.
            bool timedOut = !squad.Staged && (squad.ClaimedAt > 0f
                ? now - squad.ClaimedAt > Cfg.claimHoldForLockSeconds
                : now - squad.StartedAt >
                  (squad.CurseAssault || squad.HostileAssault
                      ? Cfg.claimCurseTimeoutSeconds : Cfg.claimSquadTimeoutSeconds));

            // A rival or the curse locked it under us: nothing a squad can do
            // — except a curse assault, whose whole job is breaking that lock.
            // A curse lock with no live curse node left in the territory is
            // the claim system's last-tick reading of a node that just died.
            bool lockedAgainst = !owned && TerritoryOwnership.IsLocked(t) && !squad.CurseAssault && !squad.HostileAssault
                && !(TerritoryOwnership.IsCurseHeld(t)
                     && !TryNearestCurseNodeIn(em, t, false, faction, squad.Point, out _));

            if (done || wiped || timedOut || lockedAgainst)
            {
                ReleaseClaimSquad(squad);
                if (!done && !claimed) _siteBlocked[(key, t)] = now + SiteBlockSeconds;
                if (done) _nextClaimTime[key] = math.min(
                    _nextClaimTime.TryGetValue(key, out float nt) ? nt : now, now + Cfg.claimSuccessCooldown);
                AILogger.Log(faction, "CLAIM",
                    $"{RegionMap.NameOf(t)}: " +
                    (done ? "locked, squad released" : wiped ? "squad lost" :
                     lockedAgainst ? "locked by another side" :
                     claimed ? "claimed but no lock came — squad released" : "timed out"));
                return true;
            }

            // Keep the squad ON the ground: members that fought their way off
            // it and went idle walk back. Attack-move, so they fight on the way.
            // Sent as ONE formation (AICommon.IssueGroupOrder); a member still
            // marching on the point it was last sent to is left in its
            // formation, so the 15 s reorder never re-plans a moving group.
            if (now >= squad.NextReorderAt)
            {
                squad.NextReorderAt = now + ClaimReorderSeconds;
                bool pointMoved = math.distancesq(squad.OrderedPoint.xz, squad.Point.xz) > 1f;
                _claimReorder.Clear();
                for (int i = 0; i < squad.Members.Count; i++)
                {
                    var m = squad.Members[i];
                    var p = em.GetComponentData<LocalTransform>(m).Position;
                    // An assault keeps walking from node to node; a claim
                    // only pulls back members who wandered off the ground.
                    if (!squad.CurseAssault && !squad.HostileAssault && RegionMap.RegionAt(p.x, p.z) == t) continue;
                    if (TransientState.Active<AttackCommand>(em, m)) continue;
                    if (!pointMoved && TransientState.Active<AttackMoveTag>(em, m)) continue;
                    _claimReorder.Add(m);
                }
                AICommon.IssueGroupOrder(em, _claimReorder, squad.Point, attackMove: true, Cfg.waveArrivedRadius);
                squad.OrderedPoint = squad.Point;
            }
            return false;
        }

        private void ReleaseClaimSquad(ClaimSquad squad)
        {
            foreach (var m in squad.Members) _claimSquadMembers.Remove(m);
        }

        /// <summary>Host scratch for the claim squad's reorder (main thread only).</summary>
        private readonly List<Entity> _claimReorder = new List<Entity>();

        /// <summary>
        /// Say WHY no claim happened, at most once per claimLogInterval per
        /// faction — a blocked expansion must be diagnosable from the log.
        /// </summary>
        private void LogClaimBlocked(Faction faction, float now, string why)
        {
            int key = (int)faction;
            if (_nextClaimLog.TryGetValue(key, out float next) && now < next) return;
            _nextClaimLog[key] = now + Cfg.claimLogInterval;
            AILogger.Log(faction, "CLAIM", $"no claim: {why}");
        }

        /// <summary>Why expansion is consolidating, at most once per
        /// claimLogInterval per faction.</summary>
        private void LogExpand(Faction faction, float now, string why)
        {
            int key = (int)faction;
            if (_nextExpandLog.TryGetValue(key, out float next) && now < next) return;
            _nextExpandLog[key] = now + Cfg.claimLogInterval;
            AILogger.Log(faction, "EXPAND", why);
        }

        /// <summary>
        /// Every territory the faction could send a claim squad to, best
        /// first: next to ground it holds that is LINKED to one of its
        /// Fortresses (Territory_Claims.md §10 — only such ground can be
        /// taken), not ours, not already a squad's target, not locked by
        /// anyone else (locked ground is taken by razing, which is the attack
        /// waves' job), and carrying at least one KNOWN resource node — node
        /// ground is the only ground an extractor can lock. Closest first,
        /// richest breaks the tie: every node scores claimNodeBonus, a supply
        /// node claimSupplyNodeBonus more (supply slots are the income), an
        /// uncursed outcrop claimOutcropBonus more. Unseen neighbours follow
        /// as exploring candidates (nearest first).
        ///
        /// VEILSTONE DECIDES WHEN IT IS THE WALL (2026-10-03, Game_AI.md §
        /// Veilstone-driven conquest). While an Alanthor army is short of
        /// veilstone every outcrop is worth claimVeilstoneNodeBonus more,
        /// which outweighs the distance spread between neighbours — and
        /// CURSE-HELD ground with outcrops becomes a candidate too, even
        /// though the curse nodes lock it (an assault, not a squad).
        /// </summary>
        private void CollectClaimCandidates(EntityManager em, Faction faction, float now)
        {
            _claimCandidates.Clear();

            var mine = TerritoryOwnership.TerritoriesOf(faction);
            if (mine.Count == 0) return;
            var squads = ClaimSquadsOf((int)faction);

            var nodeXfs = new List<float3>();
            // Only nodes it has SEEN (AICommon.IsKnownGround): a territory it
            // never scouted has no known node — the scouts, the claim squads
            // and the armies are how it learns.
            CollectNodePositions<IronMineTag>(em, faction, nodeXfs);
            CollectNodePositions<VeilstoneOutcroppingTag>(em, faction, nodeXfs);
            CollectNodePositions<SupplyNodeTag>(em, faction, nodeXfs);
            _claimSupplyNodes.Clear();
            CollectNodePositions<SupplyNodeTag>(em, faction, _claimSupplyNodes);

            _claimOutcrops.Clear();
            _claimAllOutcrops.Clear();
            CollectUncursedOutcrops(em, faction, _claimOutcrops);
            bool wantOutcrops = CultureConfig.GetCompletedCulture(em, faction) == Cultures.Alanthor
                && AIBudget.IsMilitaryShort(faction, AIBudget.ResVeilstone);
            if (wantOutcrops)
                CollectNodePositions<VeilstoneOutcroppingTag>(em, faction, _claimAllOutcrops);
            float3 home = HomeAnchor(em, faction);
            // VEILSTONE SURPLUS (Game_AI.md 5e): outcrops weigh more still.
            float shortBonus = Cfg.claimVeilstoneNodeBonus;
            if (wantOutcrops && IsVeilstoneSurplus(em, faction) && Cfg.surplusClaimOutcropScale > 0f)
                shortBonus *= Cfg.surplusClaimOutcropScale;

            int firstExplore = -1;
            for (int r = 0; r < RegionMap.Count; r++)
            {
                int owner = TerritoryOwnership.OwnerOf(r);
                if (owner == (int)faction) continue;
                if (RegionMap.KindBlocks(RegionMap.KindOf(r))) continue;
                // A Sanctum may be claimed anywhere (Territory_Claims.md § 11.4).
                if (!TerritoryResources.IsSanctum(r) && !BordersFortressGround(faction, r, mine)) continue;
                if (_siteBlocked.TryGetValue(((int)faction, r), out float until) && now < until) continue;
                bool targeted = false;
                for (int s = 0; s < squads.Count && !targeted; s++) targeted = squads[s].Territory == r;
                if (targeted) continue;

                // Locked ground is off the table — unless it is the curse's,
                // the army wants veilstone, and outcrops are known there.
                bool curseTarget = false, hostileTarget = false;
                if (TheWaningBorder.Border.CurseGroundSystem.TerritoryHasCurse(r))
                {
                    // Territory_Claims.md §6.9.4: ground with cursed cells in
                    // it gains for nobody. A territory with a curse node is
                    // still worth an assault on the node (its ground recedes
                    // once the node dies); ground the curse merely crept onto
                    // waits until it is clean.
                    if (!wantOutcrops || !TerritoryOwnership.IsCurseHeld(r)) continue;
                    if (CountIn(_claimAllOutcrops, r) == 0) continue;
                    curseTarget = true;
                }
                else if (TerritoryOwnership.IsLocked(r))
                {
                    if (owner >= 0 && owner != (int)faction && Alliances.AreHostile(faction, (Faction)owner))
                    {
                        // RECONQUEST (2026-10-05, Game_AI.md 5b). Ground a
                        // rival locked — ours once, or never — used to be off
                        // the table for good: six matches ended with every
                        // side logging "no claimable territory" from minute
                        // 20 on. A rival's UNWALLED territory is a candidate
                        // (penalised: free land first); the squad razes its
                        // locking buildings and then claims the ground. Its
                        // walled home is a wave's business, not a squad's.
                        if (IsWalledGround(em, (Faction)owner, r)) continue;
                        if (ProfileOf(faction).ReconquestMargin <= 0f) continue;   // this tier never retakes
                        hostileTarget = true;
                    }
                    else
                    {
                        continue;   // an ally's lock
                    }
                }

                int nodes = 0;
                float3 firstNode = default;
                for (int i = 0; i < nodeXfs.Count; i++)
                {
                    if (RegionMap.RegionAt(nodeXfs[i].x, nodeXfs[i].z) != r) continue;
                    if (nodes == 0) firstNode = nodeXfs[i];
                    nodes++;
                }
                var seed = RegionMap.SeedOf(r);
                float nearest = float.MaxValue;
                for (int i = 0; i < mine.Count; i++)
                {
                    var m2 = RegionMap.SeedOf(mine[i]);
                    float dx = seed.x - m2.x, dz = seed.y - m2.y;
                    nearest = math.min(nearest, math.sqrt(dx * dx + dz * dz));
                }

                if (nodes == 0)
                {
                    // No node it knows of. Unseen ground is worth a look;
                    // seen ground with nothing on it is not.
                    var seedPos = new float3(seed.x, 0f, seed.y);
                    if (!curseTarget && !hostileTarget && !AICommon.IsKnownGround(faction, seedPos))
                    {
                        _claimCandidates.Add(new ClaimCandidate
                        {
                            Region = r, Exploring = true, Score = -nearest,
                            Point = new float3(seed.x, TerrainUtility.GetHeight(seed.x, seed.y), seed.y),
                        });
                        if (firstExplore < 0) firstExplore = r;
                    }
                    continue;
                }

                float3 standAt = firstNode;
                // The assault walks to the KNOWN curse node nearest home first.
                if (curseTarget && !TryNearestCurseNodeIn(em, r, true, faction, home, out standAt))
                    continue;
                // The reconquest walks to the KNOWN rival building nearest home first.
                if (hostileTarget && !TryNearestHostileBuildingIn(em, r, true, faction, home, out standAt))
                    continue;

                int outcrops = CountIn(curseTarget ? _claimAllOutcrops : _claimOutcrops, r);
                int supply = CountIn(_claimSupplyNodes, r);

                // A rival's unlocked ground is still a fight; prefer free land.
                // The curse's garrison is a fight too.
                float score = -nearest + nodes * Cfg.claimNodeBonus
                    + supply * Cfg.claimSupplyNodeBonus
                    + outcrops * (Cfg.claimOutcropBonus + (wantOutcrops ? shortBonus : 0f))
                    - (curseTarget ? Cfg.claimCurseTargetPenalty
                       : hostileTarget ? Cfg.claimHostileTargetPenalty
                       : owner != TerritoryOwnership.Natural ? Cfg.claimNodeBonus * 2f : 0f);
                // Stand by a node: the seed can sit in a lake or a forest, a
                // node never does.
                _claimCandidates.Add(new ClaimCandidate
                {
                    Region = r, CurseHeld = curseTarget, HostileHeld = hostileTarget, Score = score, Outcrops = outcrops,
                    Point = new float3(standAt.x, TerrainUtility.GetHeight(standAt.x, standAt.z), standAt.z),
                });
            }

            // STEPPING STONES (docs/Design/Maps/Stillspan.md). On a map of
            // islands joined by bridges the way on leads over ground with
            // nothing on it: the head of a bridge, the round it lands on. With
            // nothing else left to take, such ground is worth having. Only on
            // maps with overpasses: everywhere else seen, empty ground stays
            // off the list.
            if (_claimCandidates.Count == 0 && BridgeSurface.HasOverpass)
                CollectSteppingStones(faction, mine, squads, now);

            // Known-node ground first (best score), then unseen ground
            // (nearest first); region index breaks ties — deterministic.
            _claimCandidates.Sort((a, b) =>
            {
                if (a.Exploring != b.Exploring) return a.Exploring ? 1 : -1;
                int c = b.Score.CompareTo(a.Score);
                return c != 0 ? c : a.Region.CompareTo(b.Region);
            });
        }

        /// <summary>Empty, open ground next to the faction's own that borders something it
        /// neither holds nor borders yet, nearest first.</summary>
        private void CollectSteppingStones(Faction faction, List<int> mine, List<ClaimSquad> squads, float now)
        {
            for (int r = 0; r < RegionMap.Count; r++)
            {
                if (TerritoryResources.TypeOf(r) != TheWaningBorder.World.MapMarkers.RegionSeedMarker.ResourceType.Empty) continue;
                if (TerritoryOwnership.OwnerOf(r) == (int)faction || TerritoryOwnership.IsLocked(r)) continue;
                if (RegionMap.KindBlocks(RegionMap.KindOf(r))) continue;
                if (TheWaningBorder.Border.CurseGroundSystem.TerritoryHasCurse(r)) continue;
                if (!BordersFortressGround(faction, r, mine)) continue;
                if (_siteBlocked.TryGetValue(((int)faction, r), out float until) && now < until) continue;
                bool targeted = false;
                for (int s = 0; s < squads.Count && !targeted; s++) targeted = squads[s].Territory == r;
                if (targeted) continue;

                bool leadsOn = false;
                for (int o = 0; o < RegionMap.Count && !leadsOn; o++)
                    leadsOn = o != r && RegionMap.AreAdjacent(r, o)
                        && !RegionMap.KindBlocks(RegionMap.KindOf(o))
                        && TerritoryOwnership.OwnerOf(o) != (int)faction
                        && !BordersFortressGround(faction, o, mine);
                if (!leadsOn) continue;

                var seed = RegionMap.SeedOf(r);
                float nearest = float.MaxValue;
                for (int i = 0; i < mine.Count; i++)
                    nearest = math.min(nearest, math.distance((float2)seed, (float2)RegionMap.SeedOf(mine[i])));
                _claimCandidates.Add(new ClaimCandidate
                {
                    Region = r, Score = -nearest,
                    Point = new float3(seed.x, TerrainUtility.GetHeight(seed.x, seed.y), seed.y),
                });
            }
        }

        /// <summary>
        /// May the faction take <paramref name="r"/> by standing on it? It has
        /// to border ground the faction holds that is LINKED to one of its
        /// Fortresses (Territory_Claims.md §10) — exactly
        /// TerritoryClaimSystem.MayTake's Borders test, read from the same
        /// per-tick link table, so the picker never sends a squad to ground
        /// the meter would refuse. Held ground cut off from every Fortress
        /// does not count (it is wearing down, not a base to grow from); a new
        /// Fortress there re-links it and its neighbours become candidates on
        /// the claim system's next tick. No linked ground at all (the capital
        /// lost) means nothing is claimable — there is no plain-adjacency
        /// fallback any more (2026-10-04: it sent squads to ground the meter
        /// refused, which then timed out and blacklisted it).
        /// </summary>
        private static bool BordersFortressGround(Faction faction, int r, List<int> mine)
        {
            for (int i = 0; i < mine.Count; i++)
                if (TheWaningBorder.World.TerritoryClaimSystem.IsConnected(mine[i], faction)
                    && RegionMap.AreAdjacent(mine[i], r))
                    return true;
            return false;
        }

        private static int CountIn(List<float3> points, int r)
        {
            int n = 0;
            for (int i = 0; i < points.Count; i++)
                if (RegionMap.RegionAt(points[i].x, points[i].z) == r) n++;
            return n;
        }

        /// <summary>The home capital's position (the base anchor), or the
        /// origin when it is gone.</summary>
        private static float3 HomeAnchor(EntityManager em, Faction faction)
        {
            Entity hall = FindFactionBuilding<HallTag>(em, faction);
            return hall != Entity.Null && em.HasComponent<LocalTransform>(hall)
                ? em.GetComponentData<LocalTransform>(hall).Position : float3.zero;
        }

        /// <summary>The live curse node in territory <paramref name="r"/>
        /// nearest <paramref name="from"/>. With <paramref name="knownOnly"/>
        /// only nodes the faction has SEEN count (the picker); the squad
        /// standing on the ground takes every live one.</summary>
        private static bool TryNearestCurseNodeIn(EntityManager em, int r, bool knownOnly,
            Faction faction, float3 from, out float3 node)
        {
            node = default;
            var nq = QC_SmallNodeTagLocalTransformHealth.Get(em, QT_SmallNodeTagLocalTransformHealth);
            using var xfs = nq.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = nq.ToComponentDataArray<Health>(Allocator.Temp);
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < xfs.Length; i++)
            {
                if (hps[i].Value <= 0) continue;
                var p = xfs[i].Position;
                if (RegionMap.RegionAt(p.x, p.z) != r) continue;
                if (knownOnly && !AICommon.IsKnownGround(faction, p)) continue;
                float d = math.distancesq(p.xz, from.xz);
                // Strict < over a fixed query order: deterministic tie-break.
                if (d < best) { best = d; node = p; found = true; }
            }
            return found;
        }

        /// <summary>The live hostile building in territory <paramref name="r"/>
        /// nearest <paramref name="from"/> — the reconquest's next target.
        /// With <paramref name="knownOnly"/> only buildings on ground the
        /// faction has SEEN count (the picker); the squad on the ground takes
        /// every one.</summary>
        private static bool TryNearestHostileBuildingIn(EntityManager em, int r, bool knownOnly,
            Faction faction, float3 from, out float3 at)
        {
            at = default;
            var q = QC_BuildingTagFactionTagLocalTransform.Get(em, QT_BuildingTagFactionTagLocalTransform);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            float best = float.MaxValue;
            bool found = false;
            // SEEN, NOT EXPLORED (2026-10-25, Game_AI.md § 6v): both the
            // candidate test (knownOnly) and the squad's retarget used to take
            // any live building in the territory — explored ground, or no
            // fog test at all. Only what the faction has seen or sees now.
            // (knownOnly is kept for the callers; both paths are fog-honest.)
            FillSeen(em, FindBrainEntity(em, faction));
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value == Faction.Border || !Alliances.AreHostile(faction, facs[i].Value)) continue;
                if (em.HasComponent<Health>(ents[i]) && em.GetComponentData<Health>(ents[i]).Value <= 0f) continue;
                var p = xfs[i].Position;
                if (RegionMap.RegionAt(p.x, p.z) != r) continue;
                if (!SeenOrVisible(faction, ents[i], p)) continue;
                float d = math.distancesq(p.xz, from.xz);
                if (d < best) { best = d; at = p; found = true; }
            }
            return found;
        }

        /// <summary>
        /// Launch a reconquest of a rival's unwalled territory: the same free
        /// army a curse assault takes, only when AIEngagement says it beats
        /// what stands at the first building by claimHostileAssaultMargin.
        /// </summary>
        private bool DraftHostileAssault(EntityManager em, Faction faction, ClaimSquad squad, float now)
        {
            _curseAssaultArmy.Clear();
            var roster = OwnCombatRoster(em, faction);
            for (int i = 0; i < roster.Count && _curseAssaultArmy.Count < Cfg.claimCurseSquadMax; i++)
            {
                Entity e = roster.E[i];
                if (roster.UnderConstruction(i)) continue;
                if (roster.Verb(i)) continue;
                if (IsClaimSquadMember(e)) continue;
                if (IsEnrolledInMission(faction, e)) continue;
                if (TransientState.Active<AttackMoveTag>(em, e)) continue;
                if (TransientState.Active<MoveCommand>(em, e)) continue;
                if (TransientState.Active<AttackCommand>(em, e)) continue;
                if (TransientState.Active<UserMoveOrder>(em, e)) continue;
                _curseAssaultArmy.Add(e);
            }

            int key = (int)faction;
            if (_curseAssaultArmy.Count == 0)
            {
                LogClaimBlocked(faction, now, "no idle soldiers for a reconquest");
                return false;
            }
            float margin = math.max(1.05f, ProfileOf(faction).ReconquestMargin);
            var a = AIEngagement.AssessAssault(em, faction, _curseAssaultArmy, squad.Point,
                Cfg.claimCurseAssessRadius, 1f / margin);
            if (!a.ShouldFight)
            {
                _siteBlocked[(key, squad.Territory)] = now + SiteBlockSeconds;
                AILogger.Log(faction, "CLAIM",
                    $"reconquest of {RegionMap.NameOf(squad.Territory)} held back: " +
                    $"{_curseAssaultArmy.Count} free units, power {a.MyPower} vs {a.EnemyPower} (needs x{margin:0.00})");
                return false;
            }
            for (int i = 0; i < _curseAssaultArmy.Count; i++)
                squad.Members.Add(_curseAssaultArmy[i]);
            AICommon.IssueGroupOrder(em, _curseAssaultArmy, squad.Point, attackMove: true, Cfg.waveArrivedRadius);
            squad.OrderedPoint = squad.Point;
            AILogger.Log(faction, "CLAIM",
                $"reconquest: {_curseAssaultArmy.Count} units -> {RegionMap.NameOf(squad.Territory)} " +
                $"(power {a.MyPower} vs {a.EnemyPower})");
            return true;
        }

        /// <summary>A known resource node in <paramref name="r"/> to stand by
        /// once its curse nodes are gone (outcrops first).</summary>
        private static bool TryFirstKnownNodeIn(EntityManager em, Faction faction, int r, out float3 at)
        {
            var pts = new List<float3>();
            CollectNodePositions<VeilstoneOutcroppingTag>(em, faction, pts);
            CollectNodePositions<IronMineTag>(em, faction, pts);
            CollectNodePositions<SupplyNodeTag>(em, faction, pts);
            for (int i = 0; i < pts.Count; i++)
                if (RegionMap.RegionAt(pts[i].x, pts[i].z) == r)
                {
                    at = new float3(pts[i].x, TerrainUtility.GetHeight(pts[i].x, pts[i].z), pts[i].z);
                    return true;
                }
            at = default;
            return false;
        }

        /// <summary>Host scratch: every known outcrop, cursed or not.</summary>
        private readonly List<float3> _claimAllOutcrops = new List<float3>();
        private readonly List<Entity> _curseAssaultArmy = new List<Entity>();

        /// <summary>
        /// Launch an assault on a curse-held territory's nodes: every free
        /// soldier (the claim squad's eligibility) up to claimCurseSquadMax,
        /// but only when AIEngagement says that army wins against the
        /// garrison at the first node. Too weak: log, skip the ground for a
        /// while (the picker tries the runner-up) and let the army grow.
        /// </summary>
        private bool DraftCurseAssault(EntityManager em, Faction faction, ClaimSquad squad, float now)
        {
            _curseAssaultArmy.Clear();
            var roster = OwnCombatRoster(em, faction);
            for (int i = 0; i < roster.Count && _curseAssaultArmy.Count < Cfg.claimCurseSquadMax; i++)
            {
                Entity e = roster.E[i];
                if (roster.UnderConstruction(i)) continue;
                if (roster.Verb(i)) continue;
                if (IsClaimSquadMember(e)) continue;
                if (IsEnrolledInMission(faction, e)) continue;
                if (TransientState.Active<AttackMoveTag>(em, e)) continue;
                if (TransientState.Active<MoveCommand>(em, e)) continue;
                if (TransientState.Active<AttackCommand>(em, e)) continue;
                if (TransientState.Active<UserMoveOrder>(em, e)) continue;
                _curseAssaultArmy.Add(e);
            }

            int key = (int)faction;
            if (_curseAssaultArmy.Count == 0)
            {
                LogClaimBlocked(faction, now, "no idle soldiers for a curse assault");
                return false;
            }
            var a = AssessCurseNode(em, faction, _curseAssaultArmy, squad.Point,
                Cfg.claimCurseAssessRadius, now);
            if (!a.ShouldFight)
            {
                _siteBlocked[(key, squad.Territory)] = now + SiteBlockSeconds;
                AILogger.Log(faction, "CLAIM",
                    $"curse assault on {RegionMap.NameOf(squad.Territory)} held back: " +
                    $"{_curseAssaultArmy.Count} free units, power {a.MyPower} vs {a.EnemyPower}");
                return false;
            }
            for (int i = 0; i < _curseAssaultArmy.Count; i++)
                squad.Members.Add(_curseAssaultArmy[i]);
            // The assault marches as one formation (AICommon.IssueGroupOrder).
            AICommon.IssueGroupOrder(em, _curseAssaultArmy, squad.Point, attackMove: true, Cfg.waveArrivedRadius);
            squad.OrderedPoint = squad.Point;
            return true;
        }

        /// <summary>Host scratch for the claim picker's outcrop pass.</summary>
        private readonly List<float3> _claimOutcrops = new List<float3>();

        static readonly ComponentType[] QT_Outcrops =
        {
            ComponentType.ReadOnly<VeilstoneOutcroppingTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_Outcrops;

        /// <summary>Known veilstone outcrops a Veilstone Mine could work: not
        /// Cursed (Veilstone_Economy.md §2).</summary>
        private static void CollectUncursedOutcrops(EntityManager em, Faction faction, List<float3> into)
        {
            var q = QC_Outcrops.Get(em, QT_Outcrops);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (!AICommon.IsKnownGround(faction, xfs[i].Position)) continue;
                if (TheWaningBorder.Economy.VeilstoneNodeStateSystem.KindOf(em, ents[i])
                    == VeilstoneNodeKind.Cursed) continue;
                into.Add(xfs[i].Position);
            }
        }

        private static void CollectNodePositions<T>(EntityManager em, Faction faction, List<float3> into)
            where T : unmanaged, IComponentData
        {
            var q = AIQueryCache.TagXf<T>(em);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < xfs.Length; i++)
                if (AICommon.IsKnownGround(faction, xfs[i].Position))
                    into.Add(xfs[i].Position);
        }

        // ─────────────────────────────────────────────────────────────────
        // FORTRESS EXPANSION (2026-10-03, Game_AI.md § Fortress expansion)
        //
        // There is no territory cap (Territory_Claims.md §10, 2026-10-04): a
        // faction holds what it can defend. A Fortress is how it keeps what
        // its army cannot garrison — it LOCKS its territory and re-links
        // cut-off ground, and new claims may start from its neighbours. It
        // never gates claiming. So after age-up the AI raises one in a held,
        // non-home territory that has none: outcrops first, then ground
        // bordering rivals or the curse; one in flight at a time; only when
        // the bank still covers the reserve after paying. While expansion is
        // CONSOLIDATING (stretched or just lost ground) it saves for one.
        // ─────────────────────────────────────────────────────────────────

        /// <summary>AIPivotalReserve key of a Fortress the faction is saving
        /// for while its expansion consolidates.</summary>
        private const string FortressReserveKey = "FortressExpansion";
        /// <summary>AIBudget.Reserve priority of the Fortress pot: above a
        /// region claim (0), level with the age-up (which precedes it).</summary>
        private const int FortressReservePriority = 1;

        private readonly Dictionary<int, float> _nextFortressCheck = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _nextFortressLog = new Dictionary<int, float>();
        /// <summary>(faction, region) -> sim time a failed Fortress site there expires.</summary>
        private readonly Dictionary<(int faction, int region), float> _fortressSiteBlocked = new();
        /// <summary>(faction, region) -> sim time the territory first qualified
        /// for a Fortress (resource buildings done); the tier's
        /// fortressDelaySeconds runs from here.</summary>
        private readonly Dictionary<(int faction, int region), float> _fortressQualifiedSince = new();
        private int _fortressEpoch = -1;

        // Host scratch.
        private readonly List<int> _fortressRegions = new List<int>();
        private readonly List<float3> _fortressOutcrops = new List<float3>();

        /// <summary>When set, TryFindBuildPosition accepts only candidates in
        /// this territory (the Fortress must stand in the territory it was
        /// chosen for, not spill back into the home ring).</summary>
        private int _siteRegionLock = RegionMap.None;

        static readonly ComponentType[] QT_FortressFactionXf =
        {
            ComponentType.ReadOnly<FortressTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_FortressFactionXf;

        private void EnsureFortressExpansion(EntityManager em, Faction faction, float now)
        {
            if (!RegionMap.Ready || !TerritoryOwnership.Ready) return;
            // ONE FORTRESS, EVER (decision 69): there is no expansion Fortress
            // to raise. A fallen one is rebuilt by TryRebuildKeystones.
            if (TheWaningBorder.Entities.BuildingFactory.AtFactionCap(em, faction, "Fortress")
                || TheWaningBorder.Entities.KeystoneRubbles.TryFind(em, faction,
                       TheWaningBorder.Entities.KeystoneRubbles.FortressId, out _, out _)) return;

            if (_fortressEpoch != SimCadence.Epoch)
            {
                _fortressEpoch = SimCadence.Epoch;
                _nextFortressCheck.Clear();
                _nextFortressLog.Clear();
                _fortressSiteBlocked.Clear();
                _fortressQualifiedSince.Clear();
            }

            int key = (int)faction;
            if (_nextFortressCheck.TryGetValue(key, out float next) && now < next) return;
            // FORTRESS APPETITE (Game_AI.md § 3b): a Defensive AI spreads
            // Fortresses — a higher ceiling, a faster pace (the check interval
            // and the tier's delay divided by it) and more weight on ground
            // that borders a rival. 1 = Balanced.
            float appetite = math.max(0.1f, PersonalityOf(faction).fortressAppetite);
            _nextFortressCheck[key] = now + Cfg.fortressCheckInterval / appetite;
            int fortressCeiling = (int)math.round(Cfg.fortressMaxPerFaction * appetite);

            // After age-up only: in Age 0 the limit is the start territory.
            if (!FactionEconomy.TryGetBank(em, faction, out var bank)
                || !em.HasComponent<FactionEra>(bank)
                || em.GetComponentData<FactionEra>(bank).Value < 2)
                return;

            // Which territories already carry a Fortress (anyone's — one per
            // territory, §4), how many this faction owns, and whether one of
            // its own is still going up. Plans count: a placed Fortress is a
            // plan until a worker breaks ground (Planned_Buildings.md).
            _fortressRegions.Clear();
            int own = TheWaningBorder.Entities.PlannedBuildings.CountOf(em, faction, "Fortress");
            bool inFlight = own > 0;
            {
                var q = QC_FortressFactionXf.Get(em, QT_FortressFactionXf);
                using var ents = q.ToEntityArray(Allocator.Temp);
                using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                for (int i = 0; i < ents.Length; i++)
                {
                    // NearestRegion, matching TerritoryOwnership.FortressCapReached.
                    int r = RegionMap.NearestRegion(xfs[i].Position.x, xfs[i].Position.z);
                    if (r != RegionMap.None && !_fortressRegions.Contains(r)) _fortressRegions.Add(r);
                    if (facs[i].Value != faction) continue;
                    own++;
                    if (em.HasComponent<UnderConstruction>(ents[i])) inFlight = true;
                }
            }
            if (inFlight)
            {
                AIPivotalReserve.Clear(faction, FortressReserveKey);
                LogFortress(faction, now, "a Fortress is already going up");
                return;
            }
            if (own >= fortressCeiling)
            {
                AIPivotalReserve.Clear(faction, FortressReserveKey);
                LogFortress(faction, now, $"at the Fortress ceiling ({own}/{fortressCeiling})");
                return;
            }

            float3 home = HomeAnchor(em, faction);
            int homeRegion = RegionMap.RegionAt(home.x, home.z);
            var mine = TerritoryOwnership.TerritoriesOf(faction);
            _fortressOutcrops.Clear();
            CollectNodePositions<VeilstoneOutcroppingTag>(em, faction, _fortressOutcrops);

            // VEILSTONE SURPLUS (Game_AI.md 5e): outcrop ground weighs more.
            bool surplus = IsVeilstoneSurplus(em, faction);
            float outcropScale = surplus && Cfg.surplusFortressOutcropScale > 0f
                ? Cfg.surplusFortressOutcropScale : 1f;

            int best = RegionMap.None;
            float bestScore = float.MinValue;
            int bestOutcrops = 0, bestFrontier = 0;
            int developing = 0;
            for (int i = 0; i < mine.Count; i++)
            {
                int r = mine[i];
                if (r == homeRegion) continue;
                if (!TerritoryOwnership.IsClaimed(r)) continue;
                if (RegionMap.KindBlocks(RegionMap.KindOf(r))) continue;
                if (_fortressRegions.Contains(r)) continue;
                if (_fortressSiteBlocked.TryGetValue((key, r), out float until) && now < until) continue;

                int outcrops = CountIn(_fortressOutcrops, r);
                int frontier = 0;
                bool hostileBorder = TerritoryOwnership.IsContested(r);
                for (int o = 0; o < RegionMap.Count; o++)
                {
                    if (o == r || !RegionMap.AreAdjacent(r, o)) continue;
                    int owner = TerritoryOwnership.OwnerOf(o);
                    if (owner == (int)faction) continue;
                    if (RegionMap.KindBlocks(RegionMap.KindOf(o))) continue;
                    frontier += CountIn(_fortressOutcrops, o);
                    if (TerritoryOwnership.IsCurseHeld(o)
                        || (owner >= 0 && Alliances.AreHostile(faction, (Faction)owner)))
                        hostileBorder = true;
                }
                // A Sanctum needs no link (§ 11.4): never "cut off".
                bool cutOff = !TheWaningBorder.World.TerritoryClaimSystem.IsConnected(r, faction)
                              && !TerritoryResources.IsSanctum(r);
                // STEP 2 (Game_AI.md 5g): the Fortress goes as soon as the
                // territory's resource buildings are up — towers and
                // production wait for IT, not the other way round — unless
                // the ground is cut off from every Fortress, when the
                // Fortress is what re-links it.
                if (Cfg.fortressAfterResources && !cutOff && !TerritoryResourcesDone(faction, r))
                {
                    developing++;
                    _fortressQualifiedSince.Remove((key, r));
                    continue;
                }
                // PACE IS THE LADDER (2026-10-05, Game_AI.md § 2): a slow tier
                // fortifies late. Easy built eight Fortresses to Expert's one
                // on identical ground because this check ran at the same pace
                // for every tier; the territory now has to have qualified for
                // the tier's fortressDelaySeconds (cut-off ground excepted —
                // the Fortress is what re-links it).
                if (!cutOff)
                {
                    if (!_fortressQualifiedSince.TryGetValue((key, r), out float qSince))
                        _fortressQualifiedSince[(key, r)] = qSince = now;
                    if (now - qSince < ProfileOf(faction).FortressDelaySeconds / appetite)
                    {
                        developing++;
                        continue;
                    }
                }
                var seed = RegionMap.SeedOf(r);
                float dist = math.distance(new float2(seed.x, seed.y), home.xz);

                float score = (outcrops * Cfg.fortressOutcropWeight
                               + frontier * Cfg.fortressFrontierOutcropWeight) * outcropScale
                    + (hostileBorder ? Cfg.fortressBorderBonus * appetite : 0f)
                    + (cutOff ? Cfg.fortressDisconnectedBonus : 0f)
                    - dist * Cfg.fortressDistanceWeight;
                // Strict > over held territories in index order: deterministic.
                if (score > bestScore)
                {
                    bestScore = score;
                    best = r;
                    bestOutcrops = outcrops;
                    bestFrontier = frontier;
                }
            }
            if (best == RegionMap.None)
            {
                AIPivotalReserve.Clear(faction, FortressReserveKey);
                LogFortress(faction, now, developing > 0
                    ? $"{developing} territory(ies) without one still on step 1 (resource buildings)"
                    : "no held territory without a Fortress");
                return;
            }

            int held = TheWaningBorder.World.TerritoryClaimSystem.TerritoriesHeldBy(faction);
            bool consolidating = IsConsolidating(faction);

            var cost = TheWaningBorder.Data.BuildCosts.For(em, faction, "Fortress");
            // THE FORTRESS IS ALWAYS SAVED FOR (2026-10-05, Game_AI.md 5e).
            // This used to save only while consolidating and otherwise "wait
            // for the bank" — and a fast-thinking tier never has a bank: a
            // 0.25 s think spends every surplus on something cheaper first,
            // so Expert and Hard built exactly one Fortress in six matches
            // while Easy built eight, and Fortress levels were the winners'
            // largest income line. Now a candidate territory IS the savings
            // goal (non-strict, so essentials still carve through), and the
            // reserve is a buffer the goal keeps, not a second price on top.
            var need = cost + Cost.Of(Cfg.fortressReserveSupplies, Cfg.fortressReserveIron,
                                      Cfg.fortressReserveVeilstone);
            if (!AIBudget.CanAffordLeavingSavings(em, faction, cost))
            {
                AIPivotalReserve.Set(faction, FortressReserveKey, need);
                // THE POT IS A BUDGET RESERVATION TOO (2026-10-05, v4 M2):
                // the pivotal hold breathes (240 s on, 60 s off) and pauses
                // under distress, and in every release Expert's 0.25 s think
                // spent the pot on levels and towers — 29 minutes of "saving
                // for a Fortress" with the bank never past 1,055. The budget's
                // lump-sum hold comes off the top of every wallet spend and
                // of the levels (CanAffordOutsideReservation), above the
                // working float, and is re-armed every check while the goal
                // stands.
                AIBudget.Reserve(faction, cost, now, Cfg.fortressCheckInterval * 3f, FortressReservePriority);
                LogFortress(faction, now,
                    $"saving for a Fortress in {RegionMap.NameOf(best)} " +
                    $"({held} territories{(consolidating ? ", consolidating" : "")}; needs " +
                    $"{cost.Supplies}s {cost.Iron}i {cost.Veilstone}v)");
                return;
            }
            AIPivotalReserve.Clear(faction, FortressReserveKey);
            AIBudget.ClearReservation(faction, FortressReservePriority);

            var at = RegionMap.SeedOf(best);
            var anchor = new float3(at.x, TerrainUtility.GetHeight(at.x, at.y), at.y);
            // THE RESERVED SPOT (Game_AI.md 5g) is tried first, as it is.
            bool onSpot = AIBaseLayout.TryGetFortressSpot(faction, best, out float3 spotAt);
            if (onSpot) anchor = spotAt;
            bool ok;
            string reason;
            // A surplus Fortress on (or bordering) outcrop ground may use the
            // army's veilstone earmark: the ground is more veilstone, the
            // income the earmark is waiting on.
            bool carve = surplus && bestOutcrops + bestFrontier > 0;
            _siteRegionLock = best;
            _surplusEarmarkCarve = carve;
            _fortressSpotExact = onSpot;
            try { ok = TryBuildBuildingWithReason(em, faction, "Fortress", out reason, anchor); }
            finally { _siteRegionLock = RegionMap.None; _surplusEarmarkCarve = false; _fortressSpotExact = false; }

            if (ok)
            {
                string line = $"Fortress ordered in {RegionMap.NameOf(best)} — {bestOutcrops} outcrop(s), " +
                              $"score {bestScore:0}, territories {held}, Fortresses {own + 1}" +
                              (onSpot ? $", on its reserved spot ({spotAt.x:F0},{spotAt.z:F0})" : "");
                AILogger.Log(faction, "TERRITORY", $"{RegionMap.NameOf(best)}: step 2 Fortress ordered");
                AILogger.Log(faction, "EXPANSION", line);
                AILogger.Log(faction, "BUILDING", line);
                if (surplus && bestOutcrops + bestFrontier > 0)
                    LogSurplus(faction, $"veilstone Fortress -> {RegionMap.NameOf(best)} " +
                        $"({bestOutcrops} outcrop(s) inside, {bestFrontier} on the frontier" +
                        (carve ? ", army earmark usable)" : ")"));
                return;
            }
            _fortressSiteBlocked[(key, best)] = now + Cfg.fortressSiteRetrySeconds;
            AILogger.Log(faction, "EXPANSION",
                $"Fortress in {RegionMap.NameOf(best)} refused: {reason} — skipped for " +
                $"{Cfg.fortressSiteRetrySeconds:0}s");
        }

        /// <summary>Why no Fortress was ordered, at most once per
        /// claimLogInterval per faction.</summary>
        private void LogFortress(Faction faction, float now, string why)
        {
            int key = (int)faction;
            if (_nextFortressLog.TryGetValue(key, out float next) && now < next) return;
            _nextFortressLog[key] = now + Cfg.claimLogInterval;
            AILogger.Log(faction, "EXPANSION", $"no Fortress: {why}");
        }
    }
}
