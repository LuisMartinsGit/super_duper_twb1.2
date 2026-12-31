// HeadlessMp.cs
// A REAL multiplayer match with no humans and no windows: N processes on one
// machine, one lockstep player each, raw UDP between them, DeterministicLockstep
// on — the desync-hunting instrument (2026-09-03 directive: "make sure the
// headless games mimic a 4-way multiplayer game, simulate all layers").
//
// ─────────────────────────────────────────────────────────────────────────
// HOW IT SIDESTEPS THE LOBBY
//
// The lobby's entire job is to make N processes agree on the match settings
// (TWB_JOIN/TWB_LOBBY/TWB_START in MultiplayerPanel). A test runner already
// knows the settings, so every peer receives them IDENTICALLY on the command
// line and the lobby is skipped outright. The lockstep layer itself — the
// part that can desync — is the REAL one: LockstepBootstrap -> LockstepManager,
// UDP tick exchange, SYNC checksums, fixed-step simulation. Ports are fixed
// per player index, so no discovery is needed either.
//
// WHO PLAYS: every faction is driven by the HOST's AI brains (AI decisions are
// host-authoritative by design — ShouldRunAIBrains — and flow to every peer as
// ordinary lockstep commands). The host's own slots plus the peers' "human"
// slots all get a brain, so a 4-peer match is 4 fighting factions whose every
// order crosses the wire. Clients additionally issue a small periodic move
// order for their own faction ("chaos mover"), so the CLIENT->HOST->relay
// command path carries real traffic too — without it that whole layer would
// go untested.
//
// USAGE (per process; the runner is tools/twb-run.ps1 -Mode mp):
//   TheWaningBorder.exe -batchmode -nographics -twbMp
//     -twbMpPeer 0..N-1     this process's lockstep player index (0 = host)
//     -twbMpPeers N         total peer processes (default 4)
//     -twbMpPort P          host lockstep port (default 17980); peer i binds P+i
//     -twbPlayers TOTAL     total factions (default = peers; extra become AI slots)
//     -twbSeed / -twbMap / -twbLimit   as in HeadlessBatch
//     -twbAge N             start age 0..4 (default 0). Age 1+ is the only
//                           way the harness reaches culture buildings, walls,
//                           sects and hero levels at all.
//     -twbMpInject T        SELF-TEST: nudge one entity 1 mm on one peer at
//                           tick T. The run MUST then report a desync; a
//                           clean result means the detector is broken.
//     -twbMpInjectPeer N    which peer injects (default: the last)
//     -twbFactionCulture    as in HeadlessBatch: Blue=Alanthor,Red=Runai. The monkey
//                           of a Runai side also orders its caravans about.
//     -twbTrace             write MapTrace.txt: every unit's position AND
//                           state (moving / in formation / fighting) plus
//                           building footprints, regions and nodes. The feed
//                           the good replay visualisation needs.
//     -twbTracePeriod N     seconds between trace samples (default 1)
//     -twbRich              every faction starts at the resource cap, so the
//                           armies meet in the first minute instead of the
//                           sixth -- far more combat per wall-clock second,
//                           and combat is where the forks have been.
//     -twbMpWarm S          WARM-UP (see below): play a local skirmish in this
//                           process until S wall-seconds after launch, tear it
//                           down like a quit-to-menu, THEN boot the MP match
//     -twbMpWarmMap / -twbMpWarmPlayers / -twbMpWarmSeed / -twbMpWarmSpeed
//                           the warm-up skirmish's settings (defaults:
//                           SunderedCrown, 2 + peer%3 factions, seed+1000*(peer+1), 4x).
//                           -twbMpWarmMap none = IDLE until the deadline instead
//                           (a fresh peer that still boots in step with warm ones)
//
// WARM-UP: THE SECOND-MATCH-IN-A-PROCESS CLASS (2026-09-11)
// The 2026-09-10 tester desync (build 0.0.22, tick 150) needed a peer that
// had ALREADY PLAYED a match in the same process: TeardownAfterMatch wipes
// entities but keeps every system object, so a system's private state
// (fractional income carry, RNG stream position, clock anchors, cadence
// phase, the static influence grid) walks from one match into the next --
// and it is different on every machine. A batch of fresh processes can
// never see that class. -twbMpWarm gives each peer a DIFFERENT history first.
// The deadline is wall-clock from launch, not sim time, so peers that warmed
// on different maps still reach the MP world-ready within the 15 s
// StallDropSeconds window of each other -- and a peer meant to stay FRESH
// idles to the same deadline ("-twbMpWarmMap none"), because a fresh host
// that boots at once drops the still-warming clients as lost.
//
// The teardown between the two matches is NOT an explicit teardown call but
// the scene-load handler's own "entering gameplay from gameplay" branch: that
// is what Restart Match uses, and it wipes only once the NEW scene is live. An
// explicit teardown while the old map's Terrain still exists lets the
// existence-gated NavGridBootstrapSystem rebuild the grid against the OLD
// terrain in the same frame, and the new map then inherits it (found the
// hard way: a 258x258 SunderedCrown grid under a 1026x1026 Veilmarch match).
//
// EXIT CODES for the runner: 0 = ran to limit or match decided, no desync;
// 42 = DESYNC detected; 43 = peer lost; 44 = wall-clock hang guard.
//
// NO TIME ACCELERATION: GameSpeedControl pins timeScale to 1 in multiplayer,
// and lockstep peers must advance in step anyway — an MP run is wall-clock.
// Budget -twbLimit accordingly (default 900 s).
// ─────────────────────────────────────────────────────────────────────────

using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Diagnostics;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Multiplayer;

namespace TheWaningBorder.Bootstrap
{
    public class HeadlessMp : MonoBehaviour
    {
        public static bool Active { get; private set; }

        // -twbMpNoChaos: clients issue NO orders — pure host-AI replication.
        // Isolates "does the client->host->relay command path desync" from
        // "does host-AI-only replication desync".
        private static readonly bool s_noChaos = CommandLine.Has("-twbMpNoChaos");

        // -twbMpMonkey: the COMMAND-COVERAGE MONKEY. Each client rotates
        // through every player-facing command type (move / attack / attack-
        // move / stop / hold / train / cancel / place / repair / research /
        // upgrade / formation move + attack-move / patrol / waypoint /
        // layered move / age-up) on a 6 s beat, as the local player of its
        // own faction. Every command type is a distinct serialize -> relay ->
        // execute path, and each is a fresh chance for the CommandSource /
        // signed-zero / un-networked-target desync classes the plain chaos
        // mover (Move only) can never reach. Rejected casts are fine — the
        // routers validate; coverage of the PATH is the point.
        private static readonly bool s_monkey = CommandLine.Has("-twbMpMonkey");

        private int _monkeyBeat, _monkeyTowers;

        private int _peer;
        private int _peers;
        private float _limit = 900f;
        private float _wallStart;
        private bool _done;
        private bool _brainsCreated;
        private float _nextChaosAt;
        private float _decidedAtWall;

        // ── Fault injection: does the detector still WORK? ──────────────
        //
        // Every other check in this harness answers "did the peers agree".
        // None of them answers "would this notice if they had not", and on
        // 2026-09-12 three separate pieces of the tooling were caught
        // reporting success on evidence they never gathered -- a match with
        // no AI in it, a diff that compared nothing, a counter that forgot.
        // A green run is only worth what the detector is worth.
        //
        //   -twbMpInject <tick>     nudge one entity 1 mm on ONE peer
        //   -twbMpInjectPeer <n>    which peer does it (default: the last)
        //
        // The expected RESULT IS A DESYNC. The runner asserts that: an
        // injected run that comes back clean means the checksum has stopped
        // covering position, and every clean run since is worthless.
        private static readonly int s_injectTick = CommandLine.Int("-twbMpInject", -1);
        private static readonly int s_injectPeer = CommandLine.Int("-twbMpInjectPeer", -1);
        private bool _injected;

        private static readonly Unity.Entities.ComponentType[] QT_Injectable =
        {
            Unity.Entities.ComponentType.ReadOnly<NetworkedEntity>(),
            Unity.Entities.ComponentType.ReadWrite<Unity.Transforms.LocalTransform>(),
        };
        private static TheWaningBorder.Core.CachedEntityQuery QC_Injectable;

        /// <summary>Move the LOWEST-network-id entity a millimetre, once, on
        /// one peer. Lowest id so the choice is identical whatever order the
        /// chunks happen to be in.</summary>
        private void MaybeInjectFault(int tick)
        {
            if (_injected || s_injectTick < 0 || tick < s_injectTick) return;
            int who = s_injectPeer >= 0 ? s_injectPeer : _peers - 1;
            if (_peer != who) { _injected = true; return; }

            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated) return;
            var em = w.EntityManager;
            var q = QC_Injectable.Get(em, QT_Injectable);
            if (q.IsEmptyIgnoreFilter) return;

            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            using var ids = q.ToComponentDataArray<NetworkedEntity>(Unity.Collections.Allocator.Temp);
            int best = LowestNetworkId(ids, _ => true);
            if (best < 0) return;

            var lt = em.GetComponentData<Unity.Transforms.LocalTransform>(ents[best]);
            lt.Position.x += 0.001f;
            em.SetComponentData(ents[best], lt);
            _injected = true;
            Debug.LogWarning($"[HeadlessMp] FAULT INJECTED on peer {_peer} at tick {tick}: " +
                             $"network id {ids[best].NetworkId} moved 1 mm. This run MUST report a desync; " +
                             "if it does not, the checksum has stopped covering position.");
        }

        /// <summary>
        /// Index of the LOWEST NetworkId among the entries <paramref name="wanted"/>
        /// accepts, or -1. Lowest id so the choice is identical on every peer
        /// whatever order the chunks happen to be in — the one pick rule every
        /// harness order uses (the fault injection, the chaos mover and each of
        /// the monkey's targets).
        /// </summary>
        private static int LowestNetworkId(NativeArray<NetworkedEntity> ids, Func<int, bool> wanted)
        {
            int best = -1;
            long bestId = long.MaxValue;
            for (int i = 0; i < ids.Length; i++)
            {
                if (!wanted(i)) continue;
                if (ids[i].NetworkId < bestId) { bestId = ids[i].NetworkId; best = i; }
            }
            return best;
        }

        private static readonly Unity.Entities.ComponentType[] QT_Verdict =
            { Unity.Entities.ComponentType.ReadOnly<MatchVerdictState>() };
        private static TheWaningBorder.Core.CachedEntityQuery QC_Verdict;

        private static readonly Unity.Entities.ComponentType[] QT_Brains =
        {
            Unity.Entities.ComponentType.ReadOnly<TheWaningBorder.AI.AIBrain>(),
            Unity.Entities.ComponentType.ReadOnly<FactionTag>(),
        };
        private static TheWaningBorder.Core.CachedEntityQuery QC_Brains;

        /// <summary>MatchEpoch as it stood when this peer asked for the MP
        /// scene. The bootstrap bumps it, so "epoch moved" is the signal that
        /// the world the harness is about to touch is the MP one and not the
        /// warm-up match that is still standing in the same process.</summary>
        private int _epochAtLoad = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            if (!CommandLine.Has(args, "-twbMp")) return;

            var go = new GameObject("HeadlessMp");
            DontDestroyOnLoad(go);
            go.AddComponent<HeadlessMp>().Begin(args);
        }

        // ── Warm-up phase (see the header) ──
        private enum Phase { Warm, Mp }
        private Phase _phase = Phase.Mp;
        private float _warmUntilWall;       // wall seconds since launch
        private float _warmSpeed = 4f;
        private string _warmMap;
        private bool _warmIdle;
        private int _warmPlayers, _warmSeed;

        // The MP settings, parsed once and applied when the MP phase boots
        // (immediately, or after the warm-up).
        private int _basePort, _totalFactions, _seed;
        private bool _loose;
        private string _mpMap;
        private SkirmishStartAge _startAge = SkirmishStartAge.Age0;
        private static bool _traceInstalled;
        private bool _rich;

        private void Begin(string[] args)
        {
            Active = true;
            _wallStart = Time.realtimeSinceStartup;

            _peer = CommandLine.Int(args, "-twbMpPeer", 0);
            // peers=1 is the DIAGNOSIS mode: a solo host running the full
            // deterministic fixed-step stack with no network waits — it
            // isolates "lockstep sim path crashes" from "peers disagree".
            _peers = Mathf.Clamp(CommandLine.Int(args, "-twbMpPeers", 4), 1, 8);
            _totalFactions = Mathf.Clamp(CommandLine.Int(args, "-twbPlayers", Mathf.Max(_peers, 2)),
                Mathf.Max(_peers, 2), 8);
            _basePort = CommandLine.Int(args, "-twbMpPort", 17980);
            _limit = CommandLine.Int(args, "-twbLimit", 900);
            _seed = CommandLine.Int(args, "-twbSeed", 12345);
            // -twbMpLoose: DeterministicLockstep OFF (frame-driven sim, only
            // commands synchronised). The second half of the bisection.
            _loose = CommandLine.Has(args, "-twbMpLoose");

            // -twbAge 0..4 (default 0). Clamped to what the enum defines so a
            // typo starts an Age 0 match instead of an undefined one.
            int age = Mathf.Clamp(CommandLine.Int(args, "-twbAge", 0), 0, 4);
            _startAge = (SkirmishStartAge)age;
            _rich = CommandLine.Has(args, "-twbRich");

            string mapArg = CommandLine.Str(args, "-twbMap");
            _mpMap = !string.IsNullOrEmpty(mapArg) ? mapArg : GameSettings.SelectedMapScene;

            int warm = CommandLine.Int(args, "-twbMpWarm", 0);
            if (warm > 0)
            {
                _phase = Phase.Warm;
                _warmUntilWall = warm;
                _warmSpeed = Mathf.Clamp(CommandLine.Int(args, "-twbMpWarmSpeed", 4), 1, 8);
                string wm = CommandLine.Str(args, "-twbMpWarmMap");
                _warmMap = !string.IsNullOrEmpty(wm) ? wm : "YielLymwerra";
                _warmIdle = string.Equals(_warmMap, "none", StringComparison.OrdinalIgnoreCase);
                // Different residue per peer is the whole point: vary the
                // faction count and the seed with the peer index by default.
                _warmPlayers = Mathf.Clamp(CommandLine.Int(args, "-twbMpWarmPlayers", 2 + _peer % 3), 2, 8);
                _warmSeed = CommandLine.Int(args, "-twbMpWarmSeed", _seed + 1000 * (_peer + 1));
                BeginWarm();
                return;
            }

            ConfigureMp();
            LoadMp();
        }

        /// <summary>A local all-AI skirmish, set up the way HeadlessBatch
        /// does it. Nothing here is multiplayer — that is the point.</summary>
        private void BeginWarm()
        {
            if (_warmIdle)
            {
                Debug.Log($"[HeadlessMp] peer {_peer}: FRESH peer idling until " +
                          $"{_warmUntilWall:0}s after launch so the warm peers boot in step");
                return;
            }
            GameSettings.SelectedMapScene = _warmMap;
            HeadlessSkirmish.SetupAllAi(_warmPlayers, _warmSeed);
            GameSettings.DeterministicLockstep = false;
            Time.timeScale = _warmSpeed;

            Debug.Log($"[HeadlessMp] peer {_peer}: WARM-UP skirmish on {_warmMap}, " +
                      $"{_warmPlayers} AI, seed {_warmSeed}, {_warmSpeed}x, until " +
                      $"{_warmUntilWall:0}s after launch — then the MP match on {_mpMap}");
            SceneManager.LoadScene(_warmMap);
        }

        /// <summary>Boot the real match in the SAME process, systems and
        /// statics intact. The warm-up is torn down by GameBootstrap's
        /// scene-load handler when the MP map comes up — the Restart Match
        /// path — never by an explicit Reset() here (see the header).</summary>
        private void EndWarmAndStartMp()
        {
            Debug.Log($"[HeadlessMp] peer {_peer}: warm-up over at " +
                      $"{Time.realtimeSinceStartup - _wallStart:0}s wall — " +
                      "booting the MP match in this process");
            _phase = Phase.Mp;
            Time.timeScale = 1f;

            // Per-match harness state.
            _brainsCreated = false;
            _nextChaosAt = 0f;
            _monkeyBeat = _monkeyTowers = 0;
            _decidedAtWall = 0f;
            _chaosQueryReady = false;
            _wallStart = Time.realtimeSinceStartup;

            ConfigureMp();
            LoadMp();
        }

        private void ConfigureMp()
        {
            int total = _totalFactions;
            GameSettings.SelectedMapScene = _mpMap;

            // ── Identical on every peer (this replaces the lobby). ──
            GameSettings.IsMultiplayer = true;
            GameSettings.IsObserver = false;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TutorialActive = false;
            GameSettings.SpawnSeed = _seed;
            GameSettings.TotalPlayers = total;
            // START AGE (2026-09-12). Every headless match ever run started
            // in Age 0, so the harness had never once touched the Age 1
            // surface: culture buildings, the Alanthor wall set, sects, hero
            // levels, the per-culture endgame systems. That is most of the
            // code written this year, and all of it is simulation. Starting
            // in Age 1 puts a Hall, a Temple and a choice building on the
            // ground for every faction (StartAgePromoter) and drops the AI
            // straight into its maintenance loop.
            GameSettings.StartAge = _startAge;
            GameSettings.PerFactionStartCulture = false;
            // RICH START (2026-09-12). Combat is the biggest amplifier of
            // nondeterminism there is -- targeting order, death order, ID
            // allocation -- and both forks this harness has on record were
            // combat-heavy. A normal match spends its first several minutes
            // on economy, so a ten-minute run buys very little fighting.
            // Pinning every faction at the resource cap puts armies on the
            // field almost at once and turns the same wall-clock budget into
            // several times the combat.
            GameSettings.MaxStartingResources = _rich;
            GameSettings.DeterministicLockstep = !_loose;
            LockstepTiming.Reset();

            LobbyConfig.ActiveSlotCount = total;
            LobbyConfig.InitializeSlots();
            for (int i = 0; i < total; i++)
                LobbyConfig.Slots[i].Type = i < _peers ? SlotType.Human : SlotType.AI;
            LobbyConfig.ApplyColorSelections();
            // The AI of a side that ages up in the match goes by the forced culture, a
            // side that starts aged up by its start culture.
            HeadlessBatch.ApplyCulture(Environment.GetCommandLineArgs());
            foreach (var forced in TheWaningBorder.AI.AICultureChoice.Forced)
            {
                GameSettings.PerFactionStartCulture = true;
                GameSettings.FactionStartCulture[(int)forced.Key] = forced.Value;
            }

            GameSettings.FactionToPlayerMapping.Clear();
            for (int i = 0; i < _peers; i++)
                GameSettings.FactionToPlayerMapping[LobbyConfig.Slots[i].Faction] = (ulong)i;

            // ── Per-peer role. ──
            GameSettings.NetworkRole = _peer == 0 ? NetworkRole.Server : NetworkRole.Client;
            GameSettings.LocalPlayerFaction = LobbyConfig.Slots[_peer].Faction;

            var b = new GameObject("LockstepBootstrap").AddComponent<LockstepBootstrap>();
            if (_peer == 0)
            {
                b.ConfigureAsHost(_basePort, new List<RemotePlayerInfo>());
                for (int i = 1; i < _peers; i++)
                    b.AddRemotePlayer("127.0.0.1", _basePort + i,
                        LobbyConfig.Slots[i].Faction, i);
            }
            else
            {
                var others = new List<int>();
                for (int i = 1; i < _peers; i++) if (i != _peer) others.Add(i);
                b.ConfigureAsClient("127.0.0.1", _basePort, _basePort + _peer,
                    _peer, GameSettings.LocalPlayerFaction, others);
            }

            MatchMetrics.Enabled = true;
            if (GetComponent<MatchMetrics>() == null)
                gameObject.AddComponent<MatchMetrics>();

            // THE FINE REPLAY FEED (2026-09-12). Metrics_UnitPositions is one
            // sample every 15 s with no identity and no state; MapTrace is the
            // format the 2026-09-07 replay was built on, and it was editor-only
            // so no automated match had ever produced one. -twbTrace turns it
            // on, -twbTracePeriod sets the seconds between samples (default 1).
            if (CommandLine.Has("-twbTrace") && !_traceInstalled)
            {
                _traceInstalled = true;
                MapTrace.Install(CommandLine.Int("-twbTracePeriod", 0));
            }

            Debug.Log($"[HeadlessMp] peer {_peer}/{_peers} ({GameSettings.NetworkRole}), " +
                      $"{total} factions, seed {_seed}, limit {_limit}s, " +
                      $"lockstep port {_basePort + (_peer == 0 ? 0 : _peer)}, " +
                      $"map {GameSettings.SelectedMapScene}");
        }

        private void LoadMp()
        {
            // Before the load, so any epoch bump after this point belongs to
            // the match we are booting.
            _epochAtLoad = MatchLifecycle.MatchEpoch;

            // Straight scene load — LoadingScreen pins timeScale to 0 while
            // visible and IsWorldReady refuses tick 0 behind its overlay flag,
            // so the UI path would deadlock a -nographics process.
            SceneManager.LoadScene(GameSettings.SelectedMapScene);
        }

        private void Update()
        {
            if (_done) return;

            if (_phase == Phase.Warm)
            {
                // GameSpeedControl.Apply() resets timeScale at match start;
                // hold the warm-up speed the way HeadlessBatch does.
                if (!_warmIdle && Time.timeScale != _warmSpeed) Time.timeScale = _warmSpeed;
                if (Time.realtimeSinceStartup - _wallStart >= _warmUntilWall)
                    EndWarmAndStartMp();
                return;
            }

            var lockstep = LockstepManager.Instance;

            // ── Verdicts, most-decisive first. ──
            if (lockstep != null && lockstep.DesyncDetected)
            {
                Finish(42, $"DESYNC at tick {lockstep.DesyncTick} — dumps are in the match log folder");
                return;
            }
            if (lockstep != null && lockstep.PeerLost)
            {
                Finish(43, "peer lost (disconnect timeout)");
                return;
            }
            // A lockstep stall, a boot hang, a peer that never came up: the
            // wall-clock guard keeps the batch from wedging forever.
            if (Time.realtimeSinceStartup - _wallStart > _limit * 2f + 300f)
            {
                Finish(44, "wall-clock guard tripped — lockstep never finished");
                return;
            }

            if (!MatchLifecycle.MapPopulated) return;

            // ── Every faction gets a brain, created IDENTICALLY on every peer
            // so the worlds stay symmetric. Only the host RUNS the AI systems
            // (ShouldRunAIBrains) — decisions leave it as lockstep commands.
            //
            // ASK THE WORLD, do not latch (2026-09-11). Since 0.0.23 the ECS
            // world is DISPOSED at teardown and built fresh at every
            // bootstrap, so a brain created a frame too early dies with the
            // old world — and a one-shot _brainsCreated latch then refused to
            // make it again. That is exactly what the warm-up path did: all
            // four brains were created into the dying warm world, the MP
            // match ran with NO AI at all (36 units, nothing built, nothing
            // trained, the checksum frozen for 9000 ticks) and still reported
            // "no desync". A vacuous green run is worse than a red one.
            if (!_brainsCreated)
            {
                // THIS match's bootstrap must have run first. MapPopulated
                // above is a static that stays TRUE from the previous match
                // until the next bootstrap coroutine clears it, and MatchEpoch
                // is bumped in the same breath — so "the epoch has moved past
                // the one current when we asked for the scene" is what
                // distinguishes the MP world from the warm-up world that is
                // still standing. Scoped to this block: the chaos mover and
                // the end conditions below have no such requirement.
                if (MatchLifecycle.MatchEpoch == _epochAtLoad) return;

                var aiWorld = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                if (aiWorld == null || !aiWorld.IsCreated) return;
                var aiEm = aiWorld.EntityManager;

                // Factions past _peers are lobby AI slots; GameBootstrap's
                // own InitializeAIPlayers already gave those a brain, so the
                // world is not empty of brains and a bare IsEmpty test would
                // skip the peer factions forever. Ask per faction.
                int have = 0;
                var brainQ = QC_Brains.Get(aiEm, QT_Brains);
                using (var owners = brainQ.ToComponentDataArray<FactionTag>(Allocator.Temp))
                    for (int k = 0; k < owners.Length; k++)
                        have |= 1 << (int)owners[k].Value;

                int made = 0;
                for (int i = 0; i < _peers; i++)
                {
                    var f = LobbyConfig.Slots[i].Faction;
                    if ((have & (1 << (int)f)) != 0) continue;
                    try { AIBootstrap.CreateAIForFaction(f); made++; }
                    catch (Exception e)
                    { Debug.LogWarning($"[HeadlessMp] brain for faction {f}: {e.Message}"); }
                }
                _brainsCreated = true;

                // ONE machine-readable line naming every axis of this run, so
                // the dashboard can build a coverage matrix: knowing which
                // combinations the hunt has NOT tried is worth as much as
                // knowing the ones it did try passed.
                //
                // HERE, not in ConfigureMp. That runs before the scene loads,
                // which is before MatchLogSession opens the match folder --
                // the line was written to a console nobody was capturing and
                // reached no file at all. Anything a log-reading tool needs
                // must be logged after the world is up.
                Debug.Log($"[HeadlessMp] CONFIG map={GameSettings.SelectedMapScene} " +
                          $"peers={_peers} factions={_totalFactions} age={(int)_startAge} " +
                          $"warm={(_warmUntilWall > 0 ? 1 : 0)} " +
                          $"monkey={(s_monkey ? 1 : 0)} chaos={(s_noChaos ? 0 : 1)} " +
                          $"deterministic={(_loose ? 0 : 1)} rich={(_rich ? 1 : 0)} " +
                          $"seed={_seed} limit={(int)_limit} cultures=" + string.Join(",",
                              TheWaningBorder.AI.AICultureChoice.Forced));
                Debug.Log($"[HeadlessMp] AI brains ready for the {_peers} peer factions " +
                          $"({made} created this pass, epoch {MatchLifecycle.MatchEpoch}) " +
                          "— driven host-side, commands ride the lockstep stream");
            }

            // ── Chaos mover (clients only): a small real order through the
            // CLIENT -> HOST -> relay path every few seconds, so that whole
            // layer carries traffic. The AI may immediately re-order the same
            // unit — that is concurrent input, exactly what MP must survive.
            if (lockstep != null) MaybeInjectFault(lockstep.CurrentTick);

            float simNow = lockstep != null
                ? lockstep.CurrentTick * LockstepManager.TICK_DURATION : 0f;
            if (!s_noChaos && _peer != 0 && simNow >= _nextChaosAt && simNow > 30f)
            {
                _nextChaosAt = simNow + (s_monkey ? 6f : 12f);
                try
                {
                    if (s_monkey) IssueMonkeyBeat();
                    else IssueChaosMove();
                }
                catch (Exception e)
                { Debug.LogWarning($"[HeadlessMp] chaos/monkey: {e.Message}"); }
            }

            // ── Normal end conditions. ──
            // The GLOBAL sim verdict, not MatchLifecycle: the lifecycle flag
            // also fires on a LOCAL defeat (that peer's match is over, the
            // battle is not) and its MatchWinner then names the LOSER. Probe
            // 4's "Blue wins at 2744s" was the host's own elimination; the
            // harness must only end on the match-wide decision every peer's
            // EliminationSystem stamps at the same tick.
            bool globallyDecided = false;
            string verdictWinner = "";
            {
                var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                if (w != null && w.IsCreated)
                {
                    // Cached — a CreateEntityQuery per frame is the
                    // documented registry leak.
                    var q = QC_Verdict.Get(w.EntityManager, QT_Verdict);
                    if (!q.IsEmptyIgnoreFilter)
                    {
                        var v = q.GetSingleton<MatchVerdictState>();
                        globallyDecided = v.Decided != 0;
                        verdictWinner = v.Winner.ToString();
                    }
                }
            }
            if (globallyDecided)
            {
                // LINGER BEFORE EXIT (2026-09-06). The verdict lands on every
                // peer at the same SIM tick, but under late-game stalling the
                // peers reach that tick at different WALL moments — and the
                // first quitter (usually the host) kills the relay the others
                // still need to get there. Probe 4: host decided at sim 2744s
                // and quit; three clients a few ticks short of the verdict
                // tick starved and timed out "peer lost". Keep ticking and
                // relaying for a grace window so everyone crosses the line.
                if (_decidedAtWall <= 0f)
                {
                    _decidedAtWall = Time.realtimeSinceStartup;
                    Debug.Log($"[HeadlessMp] peer {_peer}: verdict reached " +
                        $"({verdictWinner} wins at {simNow:F0}s) — " +
                        "lingering 12s so every peer crosses the verdict tick");
                }
                else if (Time.realtimeSinceStartup - _decidedAtWall > 12f)
                {
                    Finish(0, $"match decided at {simNow:F0}s — {verdictWinner} wins, no desync");
                }
                return;
            }
            if (simNow >= _limit)
                Finish(0, $"limit reached at {simNow:F0}s (tick {lockstep?.CurrentTick ?? 0}), no desync");
        }

        private Unity.Entities.EntityQuery _chaosQuery;
        private bool _chaosQueryReady;

        /// <summary>One plain move order for a unit of OUR faction, issued as
        /// the local player would — it must round-trip the lockstep queue.
        ///
        /// BULLETPROOF-DETERMINISTIC (2026-09-04): the earlier version captured
        /// a unit's LIVE position (frame-arbitrary — Update runs on wall-clock
        /// between ticks) and picked "first in query order", and created a
        /// fresh EntityQuery every call. None of that can desync a REPLICATED
        /// command (the absolute target is what crosses the wire), but to rule
        /// the harness out entirely: the query is cached once, the unit is the
        /// LOWEST-NetworkId unit of our faction (identical on every peer), and
        /// the target is a FIXED absolute point oscillating on CurrentTick —
        /// no live-position read at all. If a desync survives this, it is the
        /// game, not the test.</summary>
        private void IssueChaosMove()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;

            if (!_chaosQueryReady)
            {
                _chaosQuery = em.CreateEntityQuery(
                    Unity.Entities.ComponentType.ReadOnly<UnitTag>(),
                    Unity.Entities.ComponentType.ReadOnly<FactionTag>(),
                    Unity.Entities.ComponentType.ReadOnly<TheWaningBorder.Core.Multiplayer.NetworkedEntity>());
                _chaosQueryReady = true;
            }

            using var ents = _chaosQuery.ToEntityArray(Unity.Collections.Allocator.Temp);
            using var facs = _chaosQuery.ToComponentDataArray<FactionTag>(Unity.Collections.Allocator.Temp);
            using var nets = _chaosQuery.ToComponentDataArray<
                TheWaningBorder.Core.Multiplayer.NetworkedEntity>(Unity.Collections.Allocator.Temp);

            // Lowest NetworkId of our faction — peer-identical.
            int pickIdx = LowestNetworkId(nets, i => facs[i].Value == GameSettings.LocalPlayerFaction);
            if (pickIdx < 0) return;
            var pick = ents[pickIdx];

            // Fixed absolute target, oscillating on the SIM tick (not wall
            // clock). Two points near this faction's home corner.
            int tick = LockstepManager.Instance != null ? LockstepManager.Instance.CurrentTick : 0;
            bool a = (tick / 360) % 2 == 0;
            float fx = ((int)GameSettings.LocalPlayerFaction % 2 == 0) ? 60f : -60f;
            float fz = ((int)GameSettings.LocalPlayerFaction / 2 == 0) ? 60f : -60f;
            var target = new Unity.Mathematics.float3(fx + (a ? 8f : -8f), 0f, fz);

            TheWaningBorder.Core.Commands.CommandRouter.IssueMove(
                em, pick, target,
                TheWaningBorder.Core.Commands.CommandSource.LocalPlayer);
        }

        // ── The command-coverage monkey ─────────────────────────────────────
        // All picks are lowest-NetworkId (peer-identical); targets are either
        // fixed points or entities addressed by their networked identity, so
        // whatever this peer decides replicates absolutely. Commands the game
        // rejects (can't afford, wrong building, no queue) cost nothing —
        // the router validates on every peer identically.

        private Unity.Entities.EntityQuery _mkUnits, _mkBuildings;
        private bool _mkReady;

        private const int MonkeyBeats = 22;

        /// <summary>The Runai's own orders (docs/Design/Age_1_Runai.md § 3.2): a good for a
        /// caravan, a post for it, one more of a good at the Crossing, and The Call, sent
        /// back before its minute is over.</summary>
        private static void IssueCaravanBeat(Unity.Entities.EntityManager em, Faction my, int beat,
            TheWaningBorder.Core.Commands.CommandSource src)
        {
            if (!TheWaningBorder.Runai.RunaiFleet.TryGetSlots(em, my, out var slots) || slots.Length == 0) return;
            int round = beat / MonkeyBeats;
            var cart = slots[round % slots.Length].Caravan;
            var home = TheWaningBorder.Runai.RunaiFleet.HomeOf(em, my);
            var good = 1 + round % 3;
            bool ok = false;
            string what = "";
            if (beat % MonkeyBeats == 19 && cart != Unity.Entities.Entity.Null)
            {
                what = $"good {good} for a caravan";
                ok = TheWaningBorder.Core.Commands.CommandRouter.IssueCaravanOrder(em, cart, Unity.Entities.Entity.Null,
                    TheWaningBorder.Runai.CaravanOp.Good, good, src);
                var posts = new List<Unity.Entities.Entity>();
                TheWaningBorder.Runai.RunaiFleet.PostsOf(em, my, posts);
                if (posts.Count > 0)
                {
                    what += $", post {round % posts.Count} of {posts.Count}";
                    ok &= TheWaningBorder.Core.Commands.CommandRouter.IssueCaravanOrder(em, cart, posts[round % posts.Count],
                        TheWaningBorder.Runai.CaravanOp.Post, 0, src);
                }
            }
            else if (beat % MonkeyBeats == 20 && home != Unity.Entities.Entity.Null)
            {
                what = $"one more of good {good}";
                ok = TheWaningBorder.Core.Commands.CommandRouter.IssueCaravanOrder(em, home, Unity.Entities.Entity.Null,
                    TheWaningBorder.Runai.CaravanOp.OneMore, good, src);
            }
            else if (beat % MonkeyBeats == 21 && cart != Unity.Entities.Entity.Null)
            {
                what = "The Call or the way back";
                ok = TheWaningBorder.Core.Commands.CommandRouter.IssueUnitAbilitySlot(em, cart, 0, source: src);
            }
            if (what != "") Debug.Log($"[HeadlessMp] monkey: {what}: {(ok ? "given" : "refused")}, {SimClock.Now:F0} s");
        }

        private void IssueMonkeyBeat()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return;
            var em = world.EntityManager;
            var my = GameSettings.LocalPlayerFaction;
            var src = TheWaningBorder.Core.Commands.CommandSource.LocalPlayer;
            var C = typeof(TheWaningBorder.Core.Commands.CommandRouter);

            if (!_mkReady)
            {
                _mkUnits = em.CreateEntityQuery(
                    Unity.Entities.ComponentType.ReadOnly<UnitTag>(),
                    Unity.Entities.ComponentType.ReadOnly<FactionTag>(),
                    Unity.Entities.ComponentType.ReadOnly<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(),
                    Unity.Entities.ComponentType.ReadOnly<Unity.Transforms.LocalTransform>());
                _mkBuildings = em.CreateEntityQuery(
                    Unity.Entities.ComponentType.ReadOnly<BuildingTag>(),
                    Unity.Entities.ComponentType.ReadOnly<FactionTag>(),
                    Unity.Entities.ComponentType.ReadOnly<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(),
                    Unity.Entities.ComponentType.ReadOnly<Unity.Transforms.LocalTransform>());
                _mkReady = true;
            }

            // Snapshot own units (by ascending NetworkId), own buildings, one
            // enemy unit, and hall positions.
            var ownUnits = new System.Collections.Generic.List<(long id, Unity.Entities.Entity e, Unity.Mathematics.float3 p)>();
            Unity.Entities.Entity enemyUnit = Unity.Entities.Entity.Null;
            {
                using var ents = _mkUnits.ToEntityArray(Unity.Collections.Allocator.Temp);
                using var facs = _mkUnits.ToComponentDataArray<FactionTag>(Unity.Collections.Allocator.Temp);
                using var nets = _mkUnits.ToComponentDataArray<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(Unity.Collections.Allocator.Temp);
                using var xfs = _mkUnits.ToComponentDataArray<Unity.Transforms.LocalTransform>(Unity.Collections.Allocator.Temp);
                for (int i = 0; i < ents.Length; i++)
                    if (facs[i].Value == my) ownUnits.Add((nets[i].NetworkId, ents[i], xfs[i].Position));
                int enemyIdx = LowestNetworkId(nets, i => facs[i].Value != my);
                if (enemyIdx >= 0) enemyUnit = ents[enemyIdx];
            }
            ownUnits.Sort((a, b) => a.id.CompareTo(b.id));
            if (ownUnits.Count == 0) return;

            Unity.Entities.Entity ownHall = Unity.Entities.Entity.Null, ownLowHp = Unity.Entities.Entity.Null, ownWatch = Unity.Entities.Entity.Null;
            Unity.Mathematics.float3 ownHallPos = default, enemyHallPos = default;
            bool haveEnemyHall = false;
            {
                float lowFrac = 2f;
                using var ents = _mkBuildings.ToEntityArray(Unity.Collections.Allocator.Temp);
                using var facs = _mkBuildings.ToComponentDataArray<FactionTag>(Unity.Collections.Allocator.Temp);
                using var nets = _mkBuildings.ToComponentDataArray<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(Unity.Collections.Allocator.Temp);
                using var xfs = _mkBuildings.ToComponentDataArray<Unity.Transforms.LocalTransform>(Unity.Collections.Allocator.Temp);

                int ownHallIdx = LowestNetworkId(nets,
                    i => facs[i].Value == my && em.HasComponent<HallTag>(ents[i]));
                if (ownHallIdx >= 0) { ownHall = ents[ownHallIdx]; ownHallPos = xfs[ownHallIdx].Position; }

                int enemyHallIdx = LowestNetworkId(nets,
                    i => facs[i].Value != my && facs[i].Value != Faction.Border && em.HasComponent<HallTag>(ents[i]));
                if (enemyHallIdx >= 0) { enemyHallPos = xfs[enemyHallIdx].Position; haveEnemyHall = true; }

                int ownWatchIdx = LowestNetworkId(nets, i => facs[i].Value == my && em.HasComponent<LookoutTag>(ents[i])
                    && !em.HasComponent<UnderConstruction>(ents[i]));
                if (ownWatchIdx >= 0) ownWatch = ents[ownWatchIdx];
                int battle = 0;
                for (int i = 0; i < ents.Length; i++)
                    if (facs[i].Value == my && em.HasComponent<WatchTowerTag>(ents[i])) battle++;
                if (battle != _monkeyTowers)
                {
                    _monkeyTowers = battle;
                    Debug.Log($"[HeadlessMp] monkey: {battle} Battle Tower(s) at {SimClock.Now:F0} s");
                }

                for (int i = 0; i < ents.Length; i++)
                {
                    if (facs[i].Value != my || !em.HasComponent<Health>(ents[i])) continue;
                    var hp = em.GetComponentData<Health>(ents[i]);
                    float frac = hp.Max > 0 ? hp.Value / (float)hp.Max : 1f;
                    if (frac < lowFrac && frac < 1f) { lowFrac = frac; ownLowHp = ents[i]; }
                }
            }

            var u0 = ownUnits[0].e;
            var u0p = ownUnits[0].p;
            int beat = _monkeyBeat++;
            var mid = new Unity.Mathematics.float3(
                (u0p.x + (haveEnemyHall ? enemyHallPos.x : 0f)) * 0.5f, 0f,
                (u0p.z + (haveEnemyHall ? enemyHallPos.z : 0f)) * 0.5f);

            switch (beat % MonkeyBeats)
            {
                case 0:
                    TheWaningBorder.Core.Commands.CommandRouter.IssueMove(em, u0, mid, src);
                    break;
                case 1:
                    if (haveEnemyHall)
                        TheWaningBorder.Core.Commands.CommandRouter.IssueAttackMove(em, u0, enemyHallPos, src);
                    break;
                case 2:
                    if (enemyUnit != Unity.Entities.Entity.Null)
                        TheWaningBorder.Core.Commands.CommandRouter.IssueAttack(em, u0, enemyUnit, src);
                    break;
                case 3:
                    TheWaningBorder.Core.Commands.CommandRouter.IssueStop(em, u0, src);
                    break;
                case 4:
                    TheWaningBorder.Core.Commands.CommandRouter.IssueHoldPosition(em, u0, src);
                    break;
                case 5:
                    if (ownHall != Unity.Entities.Entity.Null)
                        TheWaningBorder.Core.Commands.CommandRouter.IssueTrain(em, ownHall, "Worker", src);
                    break;
                case 6:
                    if (ownHall != Unity.Entities.Entity.Null)
                        TheWaningBorder.Core.Commands.CommandRouter.IssueCancelTrain(em, ownHall, 0, src);
                    break;
                case 7:
                    // A Watch Tower every other time round; case 10 makes a
                    // Battle Tower of it (decision 150).
                    if (ownHall != Unity.Entities.Entity.Null && beat % (2 * MonkeyBeats) < MonkeyBeats)
                    {
                        for (int i = 0; i < 24; i++)
                        {
                            float a = i * 0.7f, away = 18f + i;
                            var at = ownHallPos + new Unity.Mathematics.float3(Mathf.Cos(a) * away, 0f, Mathf.Sin(a) * away);
                            if (TheWaningBorder.Core.Commands.CommandRouter.CheckPlaceBuilding(em, "Lookout", ref at, my,
                                    Unity.Entities.Entity.Null) != TheWaningBorder.World.Regions.PlacementRefusal.None) continue;
                            TheWaningBorder.Core.Commands.CommandRouter.IssuePlaceBuilding(em, "Lookout", at, my, src);
                            Debug.Log($"[HeadlessMp] monkey: a Watch Tower at ({at.x:F0}, {at.z:F0}), {SimClock.Now:F0} s");
                            break;
                        }
                    }
                    else if (ownHall != Unity.Entities.Entity.Null)
                    {
                        var at = ownHallPos + new Unity.Mathematics.float3(
                            10f + (beat % 3) * 6f, 0f, -12f - (beat % 5) * 6f);
                        TheWaningBorder.Core.Commands.CommandRouter.IssuePlaceBuilding(em, "Hut", at, my, src);
                    }
                    break;
                case 8:
                    if (ownLowHp != Unity.Entities.Entity.Null)
                        TheWaningBorder.Core.Commands.CommandRouter.IssueRepair(em, u0, ownLowHp, src);
                    break;
                case 9:
                    if (ownHall != Unity.Entities.Entity.Null)
                    {
                        var id = TheWaningBorder.Entities.BuildingIds.Of(ownHall, em);
                        var def = TechCatalog.Building(id);
                        if (def.research != null && def.research.Length > 0)
                            TheWaningBorder.Core.Commands.CommandRouter.IssueResearch(
                                em, ownHall, def.research[beat % def.research.Length], src);
                    }
                    break;
                case 10:
                    if (ownWatch != Unity.Entities.Entity.Null)
                    {
                        TheWaningBorder.Core.Commands.CommandRouter.IssueBuildingUpgrade(em, ownWatch, src);
                        Debug.Log($"[HeadlessMp] monkey: a Watch Tower is to become a Battle Tower, {SimClock.Now:F0} s");
                    }
                    else if (ownHall != Unity.Entities.Entity.Null)
                        TheWaningBorder.Core.Commands.CommandRouter.IssueBuildingUpgrade(em, ownHall, src);
                    break;
                case 11:
                case 12:
                {
                    var squad = new System.Collections.Generic.List<Unity.Entities.Entity>();
                    for (int i = 0; i < ownUnits.Count && squad.Count < 8; i++) squad.Add(ownUnits[i].e);
                    if (squad.Count >= 2)
                    {
                        if (beat % MonkeyBeats == 11)
                            TheWaningBorder.Core.Commands.CommandRouter.IssueFormationMove(
                                em, squad, mid, FormationShape.Line, src);
                        else if (haveEnemyHall)
                            TheWaningBorder.Core.Commands.CommandRouter.IssueFormationAttackMove(
                                em, squad, enemyHallPos, FormationShape.Box, src);
                    }
                    break;
                }
                case 13:
                    TheWaningBorder.Core.Commands.CommandRouter.IssuePatrol(em, u0, mid, src);
                    break;
                case 14:
                    TheWaningBorder.Core.Commands.CommandRouter.IssueQueuedWaypoint(
                        em, u0, QueuedCommandType.Move, mid, Unity.Entities.Entity.Null, src);
                    break;
                case 15:
                    TheWaningBorder.Core.Commands.CommandRouter.IssueLayeredMove(em, u0, mid, 0, src);
                    break;
                case 16:
                    // Once the beat count says mid-game, try the age-up — the
                    // biggest single coverage win (culture transform + the
                    // whole Age-1 command surface behind it). Rejected while
                    // unaffordable, which is fine.
                    if (ownHall != Unity.Entities.Entity.Null && beat >= 34)
                        TheWaningBorder.Core.Commands.CommandRouter.IssueAgeUp(
                            em, ownHall, Cultures.Alanthor, src);
                    break;
                case 17:
                    // WALLS (2026-09-05): the replicated wall path had never
                    // run in a lockstep harness match (wall stamp counts were
                    // zero in every run) — the AI wall doctrine's gate never
                    // opens here. Place hubs as the player would; rejected
                    // pre-age-up or when unaffordable, which is fine.
                    if (ownHall != Unity.Entities.Entity.Null)
                    {
                        var wp = ownHallPos + new Unity.Mathematics.float3(
                            -14f - (beat % 3) * 8f, 0f, 10f);
                        TheWaningBorder.Core.Commands.CommandRouter.IssuePlaceWallHub(
                            em, wp, my, autoBuild: true, src);
                    }
                    break;
                case 18:
                {
                    // Extend a curtain from our lowest-id standing hub — the
                    // segment-creation half of the wall pipeline.
                    var hubQ = em.CreateEntityQuery(
                        Unity.Entities.ComponentType.ReadOnly<WallHubTag>(),
                        Unity.Entities.ComponentType.ReadOnly<FactionTag>(),
                        Unity.Entities.ComponentType.ReadOnly<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(),
                        Unity.Entities.ComponentType.ReadOnly<Unity.Transforms.LocalTransform>());
                    using (var hents = hubQ.ToEntityArray(Unity.Collections.Allocator.Temp))
                    using (var hfacs = hubQ.ToComponentDataArray<FactionTag>(Unity.Collections.Allocator.Temp))
                    using (var hnets = hubQ.ToComponentDataArray<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(Unity.Collections.Allocator.Temp))
                    using (var hxfs = hubQ.ToComponentDataArray<Unity.Transforms.LocalTransform>(Unity.Collections.Allocator.Temp))
                    {
                        int hubIdx = LowestNetworkId(hnets, i => hfacs[i].Value == my);
                        if (hubIdx >= 0)
                            TheWaningBorder.Core.Commands.CommandRouter.IssueWallExtend(
                                em, hents[hubIdx], Unity.Entities.Entity.Null,
                                hxfs[hubIdx].Position + new Unity.Mathematics.float3(12f, 0f, 0f), my, src);
                    }
                    hubQ.Dispose();
                    break;
                }
                case 19:
                case 20:
                case 21:
                    IssueCaravanBeat(em, my, beat, src);
                    break;
            }
        }

        private void Finish(int exitCode, string why)
        {
            _done = true;
            Debug.Log($"[HeadlessMp] peer {_peer}: {why} (exit {exitCode})");
            // Stop the tick loop and its per-frame world probes BEFORE the
            // quit tears the ECS world down under them — the raw teardown
            // produced query-registry NREs (and one access violation) that
            // polluted the exit codes the runner keys on.
            try { LockstepManager.Instance?.StopSimulation(); } catch { }
            try { MatchMetrics.DumpFinal(); } catch { }
            try
            {
                // Machine-readable verdict beside the logs, one per peer.
                string dir = System.IO.Path.Combine(Application.dataPath, "..", "logs");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllText(
                    System.IO.Path.Combine(dir, $"MpVerdict_p{_peer}.txt"),
                    $"exit={exitCode}\npeer={_peer}\n{why}\n");
            }
            catch { }
            Application.Quit(exitCode);
        }
    }
}
