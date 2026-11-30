// SiegeProbe.cs
// Editor-only diagnostics, driven by the agent bridge via `menu` and readable
// from the Console. Three tools:
//
//   Launch WallSiege Scenario / Launch Quick Skirmish — start a match from
//   inside play mode the way the menus do. Opening a scenario or map scene
//   directly in the editor spawns nothing: the match settings are statics the
//   menu sets before the scene loads, and the domain reload on Play resets
//   them, so they have to be set from within the running player.
//
//   Siege Probe — every siege unit's firing state every two seconds: what it
//   is aiming at, how far, whether it is standing, how its aim and reload
//   timers read, and how many shots are in the air. "The catapults are not
//   attacking" has a dozen possible causes; this is cheaper than guessing.
//
//   Match Probe — the match as a whole every ten seconds: units per faction,
//   what every busy production queue is working on, the curse waves (how many
//   members, how many still in formation, how many fighting) and the
//   Crystalling packs.

using System.Collections.Generic;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using System.Globalization;
using System.IO;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Diagnostics;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.UI.Menus;
using TheWaningBorder.World.Regions;

namespace TheWaningBorder.EditorTools
{
    public static class SiegeProbe
    {
        // ── Launchers ──────────────────────────────────────────────────────

        [MenuItem("Waning Border/Debug/Launch WallSiege Scenario")]
        public static void LaunchWallSiege()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SiegeProbe] enter play mode (any scene) first");
                return;
            }
            string scene = ScenarioCatalog.Prepare(ScenarioType.WallSiege);
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
            Debug.Log("[SiegeProbe] loading " + scene);
        }

        /// <summary>
        /// The arrow-tip ladder, four lanes side by side. Same launch shape as
        /// the WallSiege one above: the scenario's match settings are statics
        /// the menu sets before the scene loads, so opening
        /// Scenario_ArrowTrails.unity directly spawns nothing at all.
        /// </summary>
        [MenuItem("Waning Border/Debug/Launch Wall Drawing Scenario")]
        public static void LaunchWallDrawing()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SiegeProbe] enter play mode (any scene) first");
                return;
            }
            string scene = ScenarioCatalog.Prepare(ScenarioType.WallDrawing);
            Debug.Log("[SiegeProbe] launching Wall Drawing scenario");
            LoadingScreen.Show(scene);
        }

        /// <summary>
        /// Lay a drawn wall without a mouse: a 110° arc of 22 m radius around
        /// the origin (the Wall Drawing scenario's Hall), through the SAME
        /// executor a release uses — so what this shows is what a stroke
        /// shows. Play mode, in a match.
        /// </summary>
        [MenuItem("Waning Border/Debug/Wall Drawing: Place Test Arc")]
        public static void PlaceTestArc()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (!EditorApplication.isPlaying || world == null || !world.IsCreated)
            {
                Debug.LogWarning("[SiegeProbe] enter play mode in a match first");
                return;
            }
            var pts = new List<float3>();
            var kinds = new List<TheWaningBorder.Core.Commands.CommandRouter.WallPathKind>();
            const float R = 22f;
            int n = 40;
            for (int i = 0; i <= n; i++)
            {
                float a = math.radians(-55f + 110f * i / n);
                float x = math.sin(a) * R, z = math.cos(a) * R + 4f;
                pts.Add(new float3(x, TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(x, z), z));
                kinds.Add(i == 0 || i == n
                    ? TheWaningBorder.Core.Commands.CommandRouter.WallPathKind.NewHub
                    : TheWaningBorder.Core.Commands.CommandRouter.WallPathKind.Point);
            }
            var made = new List<Entity>();
            // Whichever wall Blue may raise: the stone wall once it is
            // Alanthor, the palisade before (docs/Design/Age_0.md § Palisade).
            bool palisade = !TheWaningBorder.Entities.WallTiers.CanBuild(
                world.EntityManager, Faction.Blue, palisade: false);
            TheWaningBorder.Core.Commands.CommandRouter.PlaceWallPathDirect(
                world.EntityManager, pts, kinds, Faction.Blue, made, palisade);
            var em = world.EntityManager;
            int hubs = em.CreateEntityQuery(typeof(WallHubTag)).CalculateEntityCount();
            int segs = em.CreateEntityQuery(typeof(WallSegmentTag)).CalculateEntityCount();
            int cells = em.CreateEntityQuery(typeof(WallCurveCellTag)).CalculateEntityCount();
            int curves = em.CreateEntityQuery(typeof(WallCurvePoint)).CalculateEntityCount();
            string where = made.Count > 0 && em.HasComponent<LocalTransform>(made[0])
                ? em.GetComponentData<LocalTransform>(made[0]).Position.ToString() : "-";
            // Look at it: the camera starts wherever the scenario left it.
            // CameraController lives in the Presentation assembly, which the
            // editor assembly does not reference — reached by name.
            foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
            {
                var cam = asm.GetType("TheWaningBorder.CameraRig.CameraController");
                if (cam == null) continue;
                cam.GetMethod("FocusOn")?.Invoke(null, new object[] { new Vector3(0f, 0f, R + 4f), true });
                break;
            }
            Debug.Log($"[SiegeProbe] test arc placed ({(palisade ? "palisade" : "stone")}): {pts.Count} samples; hubs made={made.Count} (first at {where}); " +
                      $"world now hubs={hubs} segments={segs} curveCells={cells} curves={curves}");
        }

        [MenuItem("Waning Border/Debug/Launch Arrow Trails Scenario")]
        public static void LaunchArrowTrails()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SiegeProbe] enter play mode (any scene) first");
                return;
            }
            string scene = ScenarioCatalog.Prepare(ScenarioType.ArrowTrails);
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene);
            Debug.Log("[SiegeProbe] loading " + scene +
                      " — Stone / Iron / Veilstone / Shard, left to right");
        }

        /// <summary>
        /// Human (Blue) vs one Normal AI on Hollow Table, curse on, fog off —
        /// SkirmishPanel.StartGame with the roster it would build by default.
        /// </summary>
        [MenuItem("Waning Border/Debug/Launch Quick Skirmish (YielLymwerra vs 1 AI)")]
        public static void LaunchQuickSkirmish()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SiegeProbe] enter play mode (any scene) first");
                return;
            }

            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 2;
            LobbyConfig.SetupSinglePlayer(2);
            GameSettings.SelectedMapScene = "YielLymwerra";
            GameSettings.SpawnSeed = 20260907;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.BorderEnabled = true;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            LobbyConfig.ApplyColorSelections();

            Debug.Log("[SiegeProbe] launching quick skirmish on YielLymwerra, seed " + GameSettings.SpawnSeed);
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        /// <summary>
        /// The AI-army test bed: a HARD AI (first attack at 240 s) with the
        /// curse off, so its army is not eaten before it can march. Same map
        /// and seed as the quick skirmish.
        /// </summary>
        [MenuItem("Waning Border/Debug/Launch Quick Skirmish (Hard AI, no curse)")]
        public static void LaunchHardSkirmish()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SiegeProbe] enter play mode (any scene) first");
                return;
            }

            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 2;
            LobbyConfig.SetupSinglePlayer(2);
            LobbyConfig.Slots[1].AIDifficulty = LobbyAIDifficulty.Hard;
            GameSettings.SelectedMapScene = "YielLymwerra";
            GameSettings.SpawnSeed = 20260907;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.BorderEnabled = false;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            LobbyConfig.ApplyColorSelections();

            Debug.Log("[SiegeProbe] launching HARD skirmish (no curse) on YielLymwerra, seed " + GameSettings.SpawnSeed);
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        /// <summary>
        /// Four Hard AIs, free-for-all, on the 4-player map. Nobody holds a
        /// seat — every slot is an AI and the local player observes, which is
        /// what SkirmishPanel does for its observer mode.
        ///
        /// FFA needs no team setup: a slot's TeamIndex defaults to
        /// Alliances.NoTeam, which the hostility table reads as "fights alone,
        /// hostile to everyone" (docs/Design/Teams.md).
        /// </summary>
        [MenuItem("Waning Border/Debug/Launch 4-AI FFA (Moatwatch)")]
        public static void LaunchFfaFourAI()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[FFA] enter play mode (any scene) first");
                return;
            }

            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 4;
            LobbyConfig.SetupSinglePlayer(4);
            for (int i = 0; i < 4; i++)
            {
                var slot = LobbyConfig.Slots[i];
                slot.Type = SlotType.AI;                 // slot 0 too — nobody plays
                slot.AIDifficulty = LobbyAIDifficulty.Hard;
                slot.TeamIndex = Alliances.NoTeam;       // every faction alone
                slot.StartIndex = PlayerSlot.AutoStart;
            }
            GameSettings.SelectedMapScene = "Moatwatch";
            GameSettings.SpawnSeed = 20260908;
            GameSettings.FogOfWarEnabled = true;         // the AI's recon path is part of the test
            GameSettings.BorderEnabled = true;           // curse on: the shipped setting
            GameSettings.IsObserver = true;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            LobbyConfig.ApplyColorSelections();

            Debug.Log("[FFA] launching 4-AI free-for-all on Moatwatch, seed "
                      + GameSettings.SpawnSeed + " (Hard x4, curse on, fog on)");
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        /// <summary>
        /// The performance stress case (2026-10-10): eight Hard AIs on
        /// Highfold with full banks, curse on — the match whose Perf.log
        /// showed the road network and the sim tick sinking late-game.
        /// </summary>
        [MenuItem("Waning Border/Debug/Launch 8-AI FFA (Highfold, max resources)")]
        public static void LaunchFfaEightAI()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[FFA] enter play mode (any scene) first");
                return;
            }

            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 8;
            LobbyConfig.SetupSinglePlayer(8);
            for (int i = 0; i < 8; i++)
            {
                var slot = LobbyConfig.Slots[i];
                slot.Type = SlotType.AI;
                slot.AIDifficulty = LobbyAIDifficulty.Hard;
                slot.TeamIndex = Alliances.NoTeam;
                slot.StartIndex = PlayerSlot.AutoStart;
            }
            GameSettings.SelectedMapScene = "Highfold";
            GameSettings.SpawnSeed = 20261010;
            GameSettings.FogOfWarEnabled = true;
            GameSettings.BorderEnabled = true;
            GameSettings.MaxStartingResources = true;
            GameSettings.IsObserver = true;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            LobbyConfig.ApplyColorSelections();

            Debug.Log("[FFA] launching 8-AI free-for-all on Highfold, max resources, seed "
                      + GameSettings.SpawnSeed);
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        /// <summary>
        /// The fog-of-war test case (2026-10-16): Highfold, the largest map,
        /// fog ON and seen FROM BLUE (not an observer, so the overlay is
        /// drawn) — while Blue is AI-driven too, so its units actually walk
        /// and the fog edge can be watched following them.
        /// </summary>
        [MenuItem("Waning Border/Debug/Launch Fog Test (Highfold, view Blue, 8 AI)")]
        public static void LaunchFogTest()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[FogTest] enter play mode (any scene) first");
                return;
            }

            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 8;
            LobbyConfig.SetupSinglePlayer(8);
            for (int i = 0; i < 8; i++)
            {
                var slot = LobbyConfig.Slots[i];
                slot.Type = SlotType.AI;
                slot.AIDifficulty = LobbyAIDifficulty.Hard;
                slot.TeamIndex = Alliances.NoTeam;
                slot.StartIndex = PlayerSlot.AutoStart;
            }
            GameSettings.SelectedMapScene = "Highfold";
            GameSettings.SpawnSeed = 20261016;
            GameSettings.FogOfWarEnabled = true;
            GameSettings.BorderEnabled = true;
            GameSettings.StartingResources = StartingResourcesLevel.High;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            LobbyConfig.ApplyColorSelections();

            Debug.Log("[FogTest] launching Highfold, fog on, viewing Blue, seed " + GameSettings.SpawnSeed);
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        /// <summary>The curse-look test (2026-10-16): the fog test without
        /// fog, so the curse territory Highfold starts with is visible — pair
        /// with Debug > Focus Camera On Curse.</summary>
        [MenuItem("Waning Border/Debug/Launch Curse Look Test (Highfold, no fog)")]
        public static void LaunchCurseLookTest()
        {
            LaunchFogTest();
            GameSettings.FogOfWarEnabled = false;
        }

        /// <summary>Fiendstone Pass test (2026-10-17): six Hard AIs, fog off,
        /// so the climb out of the starts and the fight over the ramps can be
        /// watched from anywhere.</summary>
        [MenuItem("Waning Border/Debug/Launch Fiendstone Pass Test (6 AI, no fog)")]
        public static void LaunchFiendstoneTest()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[FiendstoneTest] enter play mode (any scene) first");
                return;
            }
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 6;
            LobbyConfig.SetupSinglePlayer(6);
            for (int i = 0; i < 6; i++)
            {
                var slot = LobbyConfig.Slots[i];
                slot.Type = SlotType.AI;
                slot.AIDifficulty = LobbyAIDifficulty.Hard;
                slot.TeamIndex = Alliances.NoTeam;
                slot.StartIndex = PlayerSlot.AutoStart;
            }
            GameSettings.SelectedMapScene = "FiendstonePass";
            GameSettings.SpawnSeed = 20261017;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.BorderEnabled = true;
            GameSettings.StartingResources = StartingResourcesLevel.High;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            LobbyConfig.ApplyColorSelections();
            Debug.Log("[FiendstoneTest] launching Fiendstone Pass, 6 AI, seed " + GameSettings.SpawnSeed);
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        /// <summary>Yiel Lymwérra test (2026-10-17): two Hard AIs, fog off,
        /// so the curse coming off the island and the fight in the bay can be
        /// watched.</summary>
        [MenuItem("Waning Border/Debug/Launch Yiel Lymwerra Test (2 AI, no fog)")]
        public static void LaunchYielLymwerraTest()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[YielTest] enter play mode (any scene) first");
                return;
            }
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 2;
            LobbyConfig.SetupSinglePlayer(2);
            for (int i = 0; i < 2; i++)
            {
                var slot = LobbyConfig.Slots[i];
                slot.Type = SlotType.AI;
                slot.AIDifficulty = LobbyAIDifficulty.Hard;
                slot.TeamIndex = Alliances.NoTeam;
                slot.StartIndex = PlayerSlot.AutoStart;
            }
            GameSettings.SelectedMapScene = "YielLymwerra";
            GameSettings.SpawnSeed = 20261017;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.BorderEnabled = true;
            GameSettings.StartingResources = StartingResourcesLevel.High;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            LobbyConfig.ApplyColorSelections();
            Debug.Log("[YielTest] launching Yiel Lymwerra, 2 AI, seed " + GameSettings.SpawnSeed);
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        /// <summary>Play mode: one line per territory — its owner, whether
        /// any cursed ground sits in it (which locks it for players) and
        /// whether the curse holds it. For reading how far the curse locks
        /// a map (Yiel Lymwérra's bay, 2026-10-17).</summary>
        [MenuItem("Waning Border/Debug/Log Territory Curse State")]
        public static void LogTerritoryCurseState()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[CurseState] enter play mode first"); return; }
            var sb = new StringBuilder("[CurseState] t=" + Time.timeSinceLevelLoad.ToString("0") + "s\n");
            for (int r = 0; r < RegionMap.Count; r++)
                sb.Append($"  {r,2} {RegionMap.NameOf(r),-18} owner {TerritoryOwnership.OwnerOf(r),2}  " +
                          $"cursedGround {TheWaningBorder.Border.CurseGroundSystem.TerritoryHasCurse(r)}  " +
                          $"curseHeld {TerritoryOwnership.IsCurseHeld(r)}\n");
            Debug.Log(sb.ToString());
        }

        // ── FFA watch ──────────────────────────────────────────────────────
        // Runs until the simulation decides a winner. One table per interval
        // into FFA.log beside the match logs: what each faction holds, what it
        // banks, and — the thing the extractor fixes were about — how many
        // income buildings it actually raised. Eliminations and the verdict
        // are stamped as they happen.

        private const float FfaLogInterval = 15f;
        private static bool _ffaArmed;
        private static float _ffaNext;
        private static StreamWriter _ffa;
        private static readonly HashSet<string> _ffaSeenElim = new HashSet<string>();

        [MenuItem("Waning Border/Debug/FFA Watch (to a sole survivor)")]
        public static void StartFfaWatch()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[FFA] enter play mode in a match first");
                return;
            }
            CloseFfa();
            _ffa = new StreamWriter(MatchLogSession.File("FFA.log"), false);
            _ffa.WriteLine("=== 4-AI free-for-all watch — one row per faction every "
                           + (int)FfaLogInterval + "s ===");
            _ffa.WriteLine("time  faction  units  bldgs halls terr  huts hutLv hallLv mines vmines smelt  "
                           + "supplies iron veilstone  army(form/fight)");
            _ffa.Flush();
            _ffaSeenElim.Clear();
            _ffaNext = 0f;
            if (!_ffaArmed)
            {
                EditorApplication.update += FfaTick;
                _ffaArmed = true;
            }
            Debug.Log("[FFA] watching until a sole survivor — " + MatchLogSession.File("FFA.log"));
        }

        private static void FfaTick()
        {
            if (!EditorApplication.isPlaying)
            {
                WFfa("-- play mode ended before a verdict --");
                StopFfaWatch();
                return;
            }
            if (!TryWorld(out var em)) return;
            float t = Time.timeSinceLevelLoad;
            if (t < _ffaNext) return;
            _ffaNext = t + FfaLogInterval;

            // The sim-side verdict (EliminationSystem) — deterministic, and the
            // same one the victory banner reads.
            var vq = em.CreateEntityQuery(ComponentType.ReadOnly<MatchVerdictState>());
            bool decided = false;
            Faction winner = default;
            using (var ents = vq.ToEntityArray(Allocator.Temp))
            {
                if (ents.Length > 0)
                {
                    var v = em.GetComponentData<MatchVerdictState>(ents[0]);
                    decided = v.Decided != 0;
                    winner = v.Winner;
                    if (em.HasBuffer<EliminatedFactionRecord>(ents[0]))
                    {
                        var buf = em.GetBuffer<EliminatedFactionRecord>(ents[0]);
                        for (int i = 0; i < buf.Length; i++)
                        {
                            string key = buf[i].Value + "@" + buf[i].AtSimSeconds.ToString("0");
                            if (!_ffaSeenElim.Add(key)) continue;
                            WFfa(Clock(buf[i].AtSimSeconds) + "  *** " + buf[i].Value
                                 + " ELIMINATED (" + _ffaSeenElim.Count + " of 4 down) ***");
                            Debug.Log("[FFA] " + buf[i].Value + " eliminated at "
                                      + Clock(buf[i].AtSimSeconds));
                        }
                    }
                }
            }
            vq.Dispose();

            for (int f = 0; f < GameSettings.TotalPlayers; f++)
                WFfa(FactionRow(em, (Faction)f, t));
            WFfa("");
            _ffa.Flush();

            if (decided)
            {
                WFfa("=== VERDICT: " + winner + " is the sole survivor, at " + Clock(t) + " ===");
                Debug.Log("[FFA] VERDICT — " + winner + " wins at " + Clock(t));
                StopFfaWatch();
            }
        }

        private static string FactionRow(EntityManager em, Faction faction, float t)
        {
            int units = 0, form = 0, fight = 0;
            {
                var q = em.CreateEntityQuery(ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>());
                using var ents = q.ToEntityArray(Allocator.Temp);
                q.Dispose();
                for (int i = 0; i < ents.Length; i++)
                {
                    if (em.GetComponentData<FactionTag>(ents[i]).Value != faction) continue;
                    units++;
                    if (TransientState.Active<FormationMemberState>(em, ents[i])) form++;
                    if (em.HasComponent<Target>(ents[i])
                        && em.GetComponentData<Target>(ents[i]).Value != Entity.Null) fight++;
                }
            }

            // hutLevels / hallLevel are what the 2026-09-08 income model pays on:
            // a slot doubles per hut level and the Hall doubles the territory.
            int bldgs = 0, halls = 0, huts = 0, mines = 0, vmines = 0, smelt = 0;
            int hutLevels = 0, hallLevel = 0;
            {
                var q = em.CreateEntityQuery(ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>());
                using var ents = q.ToEntityArray(Allocator.Temp);
                q.Dispose();
                for (int i = 0; i < ents.Length; i++)
                {
                    var e = ents[i];
                    if (em.GetComponentData<FactionTag>(e).Value != faction) continue;
                    bldgs++;
                    if (em.HasComponent<HallTag>(e)) halls++;
                    if (em.HasComponent<GathererHutTag>(e) && !em.HasComponent<RaiderCampTag>(e))
                    {
                        huts++;
                        hutLevels += LevelOf(em, e);
                    }
                    if (em.HasComponent<HallTag>(e)) hallLevel = math.max(hallLevel, LevelOf(em, e));
                    if (em.HasComponent<MineTag>(e)) mines++;
                    if (em.HasComponent<VeilstoneMineTag>(e)) vmines++;
                }
            }

            int terr = TheWaningBorder.World.Regions.TerritoryOwnership.Ready
                ? TheWaningBorder.World.Regions.TerritoryOwnership.TerritoriesOf(faction).Count : 0;

            int sup = 0, iron = 0, veil = 0;
            if (TheWaningBorder.Economy.FactionEconomy.TryGetResources(em, faction, out var res))
            {
                sup = res.Supplies; iron = res.Iron; veil = res.Veilstone;
            }

            return string.Format(CultureInfo.InvariantCulture,
                "{0}  {1,-7} {2,5} {3,5} {4,5} {5,4}  {6,4} {7,5} {8,6} {9,5} {10,6} {11,5}  "
                + "{12,8} {13,6} {14,9}  {15,3}/{16,-3}",
                Clock(t), faction, units, bldgs, halls, terr,
                huts, hutLevels, hallLevel, mines, vmines, smelt, sup, iron, veil, form, fight);
        }

        private static void StopFfaWatch()
        {
            EditorApplication.update -= FfaTick;
            _ffaArmed = false;
            CloseFfa();
        }

        private static void CloseFfa()
        {
            if (_ffa == null) return;
            _ffa.Flush();
            _ffa.Dispose();
            _ffa = null;
        }

        private static void WFfa(string line) { _ffa?.WriteLine(line); }

        /// <summary>A built building with no upgrade state is level 1, not 0.</summary>
        private static int LevelOf(EntityManager em, Entity e)
            => em.HasComponent<BuildingUpgradeState>(e)
                ? math.max(1, em.GetComponentData<BuildingUpgradeState>(e).Level) : 1;

        private static string Clock(float s)
        {
            int m = (int)(s / 60f);
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", m, (int)(s - m * 60));
        }

        /// <summary>
        /// Raise Blue's wrath by one, as if Blue had woken a well (design
        /// §2.10). The curse only answers provocation now, so without this
        /// there is no way to exercise the wave path in a probe match short of
        /// teching a whole culture to its ritualist.
        ///
        /// Run it repeatedly to climb the tier ladder and watch the waves grow
        /// and re-aim; then stop, and watch wrath cool back down.
        /// </summary>
        [MenuItem("Waning Border/Debug/Provoke Curse (Blue +1 wrath)")]
        public static void ProvokeCurseBlue()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Wrath] enter play mode in a match first");
                return;
            }
            var settings = TheWaningBorder.Data.Border.BorderSettings.Get();
            int cap = settings != null ? settings.TierCount : 0;
            TheWaningBorder.Border.CurseWrath.Provoke(
                Faction.Blue, Time.timeSinceLevelLoad, cap, "debug probe");
            Debug.Log("[Wrath] Blue wrath is now "
                      + TheWaningBorder.Border.CurseWrath.LevelOf(Faction.Blue));
        }

        /// <summary>
        /// The unit sandbox: an empty flat scenario driven entirely by
        /// SandboxPanel — place units and buildings, paint terrain, and cast
        /// every ability in the game from its Abilities tab.
        /// </summary>
        [MenuItem("Waning Border/Debug/Launch Sandbox")]
        public static void LaunchSandbox()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Sandbox] enter play mode (any scene) first");
                return;
            }

            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.Scenario;
            GameSettings.ActiveScenario = ScenarioType.Sandbox;
            GameSettings.TotalPlayers = 1;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.IsObserver = false;
            GameSettings.TutorialActive = false;
            GameSettings.FogOfWarEnabled = false;   // a sandbox should hide nothing
            GameSettings.BorderEnabled = false;

            Debug.Log("[Sandbox] launching the unit sandbox");
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        [MenuItem("Waning Border/Debug/Sandbox: Open Abilities Tab")]
        public static void OpenSandboxAbilities()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Sandbox] play mode first"); return; }
            var panel = Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.SandboxPanel>();
            if (panel == null) { Debug.LogWarning("[Sandbox] no SandboxPanel — launch the sandbox first."); return; }
            panel.OpenAbilitiesTab();
            Debug.Log("[Sandbox] Abilities tab opened.");
        }

        [MenuItem("Waning Border/Debug/Sandbox: Open Research Tab")]
        public static void OpenSandboxResearch()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Sandbox] play mode first"); return; }
            var panel = Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.SandboxPanel>();
            if (panel == null) { Debug.LogWarning("[Sandbox] no SandboxPanel — launch the sandbox first."); return; }
            panel.OpenResearchTab();
            Debug.Log("[Sandbox] Research tab opened.");
        }

        /// <summary>The Research tab end to end: three Spearmen placed, Charge
        /// switched on (they must gain the skill), three more placed (they
        /// must have it from the start), Charge switched off (none may keep it).</summary>
        [MenuItem("Waning Border/Debug/Sandbox: Research Tab Self-Test")]
        public static void SandboxResearchSelfTest()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Sandbox] play mode first"); return; }
            var panel = Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.SandboxPanel>();
            if (panel == null) { Debug.LogWarning("[Sandbox] no SandboxPanel — launch the sandbox first."); return; }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var cam = Camera.main;
            Vector3 at = cam.transform.position + cam.transform.forward * 25f; at.y = 0f;

            panel.OpenResearchTab();
            panel.PlaceFromCode("Alanthor_Spearman", false, Faction.Blue, at, 3);
            string a = SkillCount(em);
            panel.SetResearchFromCode(Faction.Blue, "Charge", true);
            string b = SkillCount(em);
            panel.PlaceFromCode("Alanthor_Spearman", false, Faction.Blue, at + new Vector3(8f, 0f, 0f), 3);
            string c = SkillCount(em);
            panel.SetResearchFromCode(Faction.Blue, "Charge", false);
            string d = SkillCount(em);
            panel.SetResearchFromCode(Faction.Blue, "Charge", true);
            panel.SetResearchFromCode(Faction.Blue, "ShieldWall", true);
            string e = SkillCount(em);
            Debug.Log($"[Sandbox] research self-test: placed {a} | Charge ON {b} | 3 more {c} | Charge OFF {d} | Charge+ShieldWall ON {e}");
        }

        // "units / units holding Charge / total skills", Blue spearmen.
        static string SkillCount(Unity.Entities.EntityManager em)
        {
            var q = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<UnitTypeId>());
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            int units = 0, charge = 0, skills = 0;
            var list = new System.Collections.Generic.List<TheWaningBorder.Abilities.UnitSkillInfo>();
            foreach (var u in ents)
            {
                units++;
                list.Clear();
                TheWaningBorder.Abilities.UnitSkills.Collect(em, u, list);
                skills += list.Count;
                foreach (var s in list) if (s.Id == TheWaningBorder.Abilities.UnitSkillId.Charge) charge++;
            }
            q.Dispose();
            return $"{units}u/{charge}charge/{skills}skills";
        }

        // ── Stable / Siege Yard panels and the religion sources (0.0.101) ─

        /// <summary>Three map pings (look / attack / defend) around the spot
        /// the camera looks at, sent as the local player through the same
        /// command a click sends.</summary>
        [MenuItem("Waning Border/Debug/Map Ping: Demo")]
        public static void MapPingDemo()
        {
            if (!EditorApplication.isPlaying) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var c = TheWaningBorder.CameraRig.CameraController.FocusPoint;
            for (int k = 0; k < 3; k++)
            {
                float x = c.x + (k - 1) * 14f, z = c.z;
                TheWaningBorder.Core.Commands.CommandRouter.IssueMapPing(em, GameSettings.LocalPlayerFaction,
                    (TheWaningBorder.Core.MapPingKind)k,
                    new Unity.Mathematics.float3(x, TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(x, z), z));
            }
            Debug.Log("[MapPing] demo: three pings around " + c);
        }

        /// <summary>Logs both buildings' research lists, places one of each
        /// for Blue and selects the Royal Stable (its panel is then on screen).</summary>
        [MenuItem("Waning Border/Debug/Sandbox: Stable And Siege Panels")]
        public static void StableAndSiegePanels()
        {
            if (!EditorApplication.isPlaying) return;
            var panel = Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.SandboxPanel>();
            if (panel == null) { Debug.LogWarning("[Sandbox] launch the sandbox first."); return; }
            // The sandbox faction has no capital, so no culture: give it one,
            // or every Alanthor tech is hidden from the panels.
            CultureConfig.RecordCulture(Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager,
                Faction.Blue, Cultures.Alanthor);
            foreach (var id in new[] { "ArcheryRange", "Alanthor_RoyalStable", "Alanthor_SiegeYard" })
                Debug.Log($"[Sandbox] {id} research: " + string.Join(", ", TechCatalog.Building(id).research));
            var at = TestGround();
            panel.PlaceFromCode("Alanthor_RoyalStable", true, Faction.Blue, at + new Vector3(-14f, 0f, 0f), 1);
            panel.PlaceFromCode("Alanthor_SiegeYard", true, Faction.Blue, at + new Vector3(14f, 0f, 0f), 1);
            panel.PlaceFromCode("ArcheryRange", true, Faction.Blue, at + new Vector3(0f, 0f, 16f), 1);
            SelectBuilding<RoyalStableTag>();
        }

        [MenuItem("Waning Border/Debug/Sandbox: Select Siege Yard")]
        public static void SelectSiegeYard() => SelectBuilding<SiegeYardTag>();

        /// <summary>Observer matches: selects a capital, which makes its
        /// owner the viewed faction (the AI budget window then shows it).</summary>
        [MenuItem("Waning Border/Debug/Observer: Select A Capital")]
        public static void SelectACapital() => SelectBuilding<HallTag>();

        [MenuItem("Waning Border/Debug/Sandbox: Select Archery Range")]
        public static void SelectArcheryRange() => SelectBuilding<ArcheryRangeTag>();

        static void SelectBuilding<T>() where T : unmanaged, Unity.Entities.IComponentData
        {
            if (!EditorApplication.isPlaying) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var q = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<T>());
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            q.Dispose();
            TheWaningBorder.Input.SelectionSystem.ClearSelection();
            if (ents.Length > 0) TheWaningBorder.Input.SelectionSystem.AddToSelection(ents[0]);
            if (ents.Length == 0) { Debug.Log($"[Sandbox] selected {typeof(T).Name}: none found"); return; }
            var info = TheWaningBorder.UI.Data.EntityActionExtractor.GetActionInfo(ents[0], em);
            var research = TheWaningBorder.UI.Data.EntityActionExtractor.GetResearchActions(ents[0], em);
            var names = new System.Text.StringBuilder();
            foreach (var r in research) names.Append(r.Id).Append(r.Enabled ? "" : "(locked)").Append(' ');
            Debug.Log($"[Sandbox] selected {typeof(T).Name}: type {info.Type}, {(info.Actions != null ? info.Actions.Count : 0)} train cells, " +
                      $"{research.Count} research offered: {names}| culture {CultureConfig.GetCompletedCulture(em, Faction.Blue)} " +
                      $"underConstruction {em.HasComponent<UnderConstruction>(ents[0])}");
        }

        /// <summary>Religion sources: 30 cleansed cells credited to Blue, then
        /// three Red Spearmen struck dead by Blue. Run "Religion Log" after.</summary>
        [MenuItem("Waning Border/Debug/Sandbox: Religion Sources Self-Test")]
        public static void ReligionSourcesSelfTest()
        {
            if (!EditorApplication.isPlaying) return;
            var panel = Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.SandboxPanel>();
            if (panel == null) { Debug.LogWarning("[Sandbox] launch the sandbox first."); return; }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            ReligionLog();
            TheWaningBorder.Economy.FactionReligionPointsHelper.NoteCleansed(em, Faction.Blue, 30);
            ReligionLog();
            panel.PlaceFromCode("Alanthor_Spearman", false, Faction.Red, TestGround() + new Vector3(0f, 0f, 20f), 3);
            var q = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<UnitTypeId>(),
                Unity.Entities.ComponentType.ReadOnly<FactionTag>(), Unity.Entities.ComponentType.ReadWrite<Health>());
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            q.Dispose();
            int struck = 0;
            foreach (var e in ents)
            {
                if (em.GetComponentData<FactionTag>(e).Value != Faction.Red) continue;
                if (!em.HasComponent<LastDamagedByFaction>(e)) continue;
                em.SetComponentData(e, new LastDamagedByFaction { Value = Faction.Blue });
                em.SetComponentEnabled<LastDamagedByFaction>(e, true);
                var hp = em.GetComponentData<Health>(e); hp.Value = 0; em.SetComponentData(e, hp);
                struck++;
            }
            Debug.Log($"[Sandbox] religion self-test: {struck} Red units struck dead by Blue");
        }

        [MenuItem("Waning Border/Debug/Sandbox: Religion Log")]
        public static void ReligionLog()
        {
            if (!EditorApplication.isPlaying) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var (have, need) = TheWaningBorder.Economy.FactionReligionPointsHelper.PtsProgress(em, Faction.Blue);
            Debug.Log($"[Sandbox] Blue religion: {have}/{need} pts, balance " +
                      TheWaningBorder.Economy.FactionReligionPointsHelper.GetBalance(em, Faction.Blue));
        }

        // ── Mounted units stay over their own spot (0.0.101) ─────────────

        static double _driftUntil;
        static readonly System.Collections.Generic.List<(Transform unit, Transform bone, float min, float max)> _drift = new();

        /// <summary>Two Cataphracts and two Outriders ride 120 m; for four
        /// seconds the horse's body is measured against the unit it belongs to,
        /// along the unit's forward axis. A body that creeps ahead and snaps
        /// back shows as a wide range; a held one only bobs.</summary>
        [MenuItem("Waning Border/Debug/Sandbox: Mounted Drift Test")]
        public static void MountedDriftTest()
        {
            if (!EditorApplication.isPlaying) return;
            var panel = Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.SandboxPanel>();
            if (panel == null) { Debug.LogWarning("[Sandbox] launch the sandbox first."); return; }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var at = TestGround();
            panel.PlaceFromCode("Alanthor_Cataphract", false, Faction.Blue, at + new Vector3(-6f, 0f, -40f), 2);
            panel.PlaceFromCode("Alanthor_Outrider", false, Faction.Blue, at + new Vector3(6f, 0f, -40f), 2);
            var q = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<UnitTypeId>(),
                Unity.Entities.ComponentType.ReadOnly<Unity.Transforms.LocalTransform>());
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            q.Dispose();
            foreach (var e in ents)
            {
                var p = em.GetComponentData<Unity.Transforms.LocalTransform>(e).Position;
                TheWaningBorder.Core.Commands.CommandRouter.IssueMove(em, e,
                    new Unity.Mathematics.float3(p.x, p.y, p.z + 120f),
                    TheWaningBorder.Core.Commands.CommandSource.LocalPlayer);
            }
            _drift.Clear();
            _driftUntil = 0;
            EditorApplication.update -= DriftTick;
            EditorApplication.update += DriftTick;
            _driftStart = EditorApplication.timeSinceStartup + 2.0;   // let them reach their gait
        }

        static double _driftStart;

        static void DriftTick()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= DriftTick; return; }
            double now = EditorApplication.timeSinceStartup;
            if (now < _driftStart) return;
            if (_driftUntil == 0)
            {
                _driftUntil = now + 4.0;
                foreach (var mr in Object.FindObjectsByType<TheWaningBorder.Rendering.MountedRider>(FindObjectsSortMode.None))
                {
                    if (mr.horse == null) continue;
                    // The horse's body: the bone its saddle hangs from.
                    Transform bone = null;
                    foreach (var t in mr.horse.GetComponentsInChildren<Transform>())
                        if (t.name == "Saddle_Root") { bone = t; break; }
                    if (bone != null) _drift.Add((mr.transform, bone, float.MaxValue, float.MinValue));
                }
                Debug.Log($"[Sandbox] mounted drift: measuring {_drift.Count} mounted units");
            }
            for (int i = 0; i < _drift.Count; i++)
            {
                var d = _drift[i];
                if (d.unit == null || d.bone == null) continue;
                float along = d.unit.InverseTransformPoint(d.bone.position).z;
                d.min = Mathf.Min(d.min, along); d.max = Mathf.Max(d.max, along);
                _drift[i] = d;
            }
            if (now < _driftUntil) return;
            EditorApplication.update -= DriftTick;
            var sb = new System.Text.StringBuilder("[Sandbox] mounted drift (forward range of the horse's body, unit-local metres): ");
            foreach (var d in _drift)
                if (d.unit != null) sb.Append(d.unit.name).Append(' ').Append((d.max - d.min).ToString("0.000")).Append("; ");
            Debug.Log(sb.ToString());
        }

        // ── Archery skills + gallop probe (decision 123) ─────────────────

        static Vector3 _archAt;

        /// <summary>Blue: every archery skill researched, 3 Archers, 3
        /// Crossbowmen, 6 Longbowmen facing 10 Red Swordsmen that walk in.</summary>
        [MenuItem("Waning Border/Debug/Sandbox: Archery Test Setup")]
        public static void ArcheryTestSetup()
        {
            if (!EditorApplication.isPlaying) return;
            var panel = Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.SandboxPanel>();
            if (panel == null) { Debug.LogWarning("[Sandbox] launch the sandbox first."); return; }
            _archAt = TestGround();
            foreach (var t in new[] { "DoubleShot", "ArrowShower", "ChargedShot", "Pavise", "DeployStakes", "ChoreographedVolleys" })
                panel.SetResearchFromCode(Faction.Blue, t, true);
            panel.SetResearchFromCode(Faction.Red, "CavalryCharge", true);
            panel.SetResearchFromCode(Faction.Red, "FullGallop", true);
            panel.PlaceFromCode("Alanthor_Archer", false, Faction.Blue, _archAt + new Vector3(-8f, 0f, 0f), 3);
            panel.PlaceFromCode("Alanthor_Crossbowman", false, Faction.Blue, _archAt, 3);
            panel.PlaceFromCode("Alanthor_Longbowman", false, Faction.Blue, _archAt + new Vector3(8f, 0f, 0f), 6);
            panel.PlaceFromCode("Alanthor_Swordsman", false, Faction.Red, _archAt + new Vector3(0f, 0f, 34f), 10);
            ArcheryTestLog();
        }

        /// <summary>The middle of the map, with the camera on it.</summary>
        static Vector3 TestGround()
        {
            var t = UnityEngine.Terrain.activeTerrain;
            Vector3 at = t != null ? t.transform.position + t.terrainData.size * 0.5f : Vector3.zero;
            at.y = 0f;
            TheWaningBorder.CameraRig.CameraController.FocusOn(at, instant: true);
            return at;
        }

        /// <summary>Camera onto the Blue longbowmen (or any Blue unit).</summary>
        [MenuItem("Waning Border/Debug/Sandbox: Focus Blue")]
        public static void FocusBlue()
        {
            if (!EditorApplication.isPlaying) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var q = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<UnitTypeId>(),
                Unity.Entities.ComponentType.ReadOnly<FactionTag>(),
                Unity.Entities.ComponentType.ReadOnly<Unity.Transforms.LocalTransform>());
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            Unity.Mathematics.float3 sum = default; int n = 0;
            foreach (var e in ents)
            {
                if (em.GetComponentData<FactionTag>(e).Value != Faction.Blue) continue;
                string id = em.GetComponentData<UnitTypeId>(e).Value.ToString();
                if (!id.Contains("Longbowman") && !id.Contains("Spearman")) continue;
                sum += em.GetComponentData<Unity.Transforms.LocalTransform>(e).Position; n++;
            }
            q.Dispose();
            if (n > 0) TheWaningBorder.CameraRig.CameraController.FocusOn(sum / n, instant: true);
            var cam = Camera.main;
            Vector3 c = n > 0 ? (Vector3)(sum / n) : Vector3.zero;
            int renderers = 0;
            var names = new System.Text.StringBuilder();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if ((r.transform.position - c).sqrMagnitude > 100f) continue;
                renderers++;
                if (renderers <= 14)
                    names.Append(r.transform.root.name).Append('/').Append(r.name)
                         .Append(r.enabled && r.gameObject.activeInHierarchy ? "" : "(off)")
                         .Append(" layer ").Append(r.gameObject.layer).Append(" scale ").Append(r.transform.lossyScale.x.ToString("F2")).Append("; ");
            }
            Debug.Log("[Sandbox] near renderers: " + names + " cullingMask " + cam.cullingMask);
            var cams = new System.Text.StringBuilder("[Sandbox] cameras: ");
            foreach (var k in Camera.allCameras)
                cams.Append(k.name).Append(" depth ").Append(k.depth).Append(" pos ").Append(k.transform.position)
                    .Append(" target ").Append(k.targetTexture != null ? k.targetTexture.name : "screen").Append("; ");
            Debug.Log(cams.ToString());
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r.transform.root.name != "Stakes" && !r.transform.root.name.StartsWith("Entity_")) continue;
                if ((r.transform.position - c).sqrMagnitude > 100f) continue;
                Debug.Log($"[Sandbox] sample {r.transform.root.name}/{r.name}: pos {r.transform.position} bounds {r.bounds.size} " +
                          $"visible {r.isVisible} mat {(r.sharedMaterial != null ? r.sharedMaterial.shader.name : "none")} parentActive {r.gameObject.activeInHierarchy}");
                if (r.transform.root.name == "Stakes") break;
            }
            Debug.Log($"[Sandbox] focus on {n} blue units at {c}; cam {cam.transform.position} fwd {cam.transform.forward} " +
                      $"viewport {cam.WorldToViewportPoint(c)}; renderers within 20 m: {renderers}; timeScale {Time.timeScale}");
        }

        /// <summary>Every Red unit walks onto the Blue line.</summary>
        [MenuItem("Waning Border/Debug/Sandbox: Red Advance")]
        public static void RedAdvance()
        {
            if (!EditorApplication.isPlaying) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var q = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<UnitTypeId>(),
                Unity.Entities.ComponentType.ReadOnly<FactionTag>());
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            foreach (var e in ents)
                if (em.GetComponentData<FactionTag>(e).Value == Faction.Red)
                    TheWaningBorder.Core.Commands.CommandRouter.IssueMove(em, e,
                        new Unity.Mathematics.float3(_archAt.x, _archAt.y, _archAt.z - 6f),
                        TheWaningBorder.Core.Commands.CommandSource.LocalPlayer);
            q.Dispose();
        }

        /// <summary>Red Outriders ride from far off through the Blue line;
        /// three Blue Spearmen stand in the way of half of them.</summary>
        [MenuItem("Waning Border/Debug/Sandbox: Gallop Test Setup")]
        public static void GallopTestSetup()
        {
            if (!EditorApplication.isPlaying) return;
            var panel = Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.SandboxPanel>();
            if (panel == null) { Debug.LogWarning("[Sandbox] launch the sandbox first."); return; }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            _archAt = TestGround();
            panel.SetResearchFromCode(Faction.Red, "CavalryCharge", true);
            panel.SetResearchFromCode(Faction.Red, "FullGallop", true);
            panel.PlaceFromCode("Alanthor_Spearman", false, Faction.Blue, _archAt + new Vector3(-6f, 0f, 0f), 3);
            panel.PlaceFromCode("Alanthor_Swordsman", false, Faction.Blue, _archAt + new Vector3(6f, 0f, 0f), 6);
            panel.PlaceFromCode("Alanthor_Outrider", false, Faction.Red, _archAt + new Vector3(-6f, 0f, -45f), 2);
            panel.PlaceFromCode("Alanthor_Outrider", false, Faction.Red, _archAt + new Vector3(6f, 0f, -45f), 2);
            // Ride straight through and out the other side.
            var q = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<UnitTypeId>(),
                Unity.Entities.ComponentType.ReadOnly<FactionTag>(),
                Unity.Entities.ComponentType.ReadOnly<Unity.Transforms.LocalTransform>());
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            foreach (var e in ents)
            {
                if (em.GetComponentData<FactionTag>(e).Value != Faction.Red) continue;
                var p = em.GetComponentData<Unity.Transforms.LocalTransform>(e).Position;
                TheWaningBorder.Core.Commands.CommandRouter.IssueMove(em, e,
                    new Unity.Mathematics.float3(p.x, p.y, _archAt.z + 40f),
                    TheWaningBorder.Core.Commands.CommandSource.LocalPlayer);
            }
            q.Dispose();
            ArcheryTestLog();
        }

        [MenuItem("Waning Border/Debug/Sandbox: Archery Test Log")]
        public static void ArcheryTestLog()
        {
            if (!EditorApplication.isPlaying) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var sb = new System.Text.StringBuilder("[ArcheryTest]\n");
            var q = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<UnitTypeId>(),
                Unity.Entities.ComponentType.ReadOnly<FactionTag>());
            using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            var list = new System.Collections.Generic.List<TheWaningBorder.Abilities.UnitSkillInfo>();
            foreach (var e in ents)
            {
                string id = em.GetComponentData<UnitTypeId>(e).Value.ToString();
                if (id.Contains("Litharch")) continue;
                var hp = em.HasComponent<Health>(e) ? em.GetComponentData<Health>(e) : default;
                sb.Append(em.GetComponentData<FactionTag>(e).Value).Append(' ').Append(id).Append(' ').Append(e.Index)
                  .Append(" hp ").Append(hp.Value).Append('/').Append(hp.Max).Append(':');
                list.Clear();
                TheWaningBorder.Abilities.UnitSkills.Collect(em, e, list);
                foreach (var s in list)
                    sb.Append("  ").Append(s.Id).Append('[').Append(s.Phase)
                      .Append(s.Total > 0f ? $" {s.Remaining:F1}/{s.Total:F0}" : "").Append(']');
                if (em.HasComponent<TheWaningBorder.Abilities.GallopState>(e))
                {
                    var g = em.GetComponentData<TheWaningBorder.Abilities.GallopState>(e);
                    sb.Append($"  gallop active={g.Active} for {g.ActiveSeconds:F1}s moving {g.MovingSeconds:F1}s trampled {em.GetBuffer<TheWaningBorder.Abilities.GallopTrampled>(e).Length}");
                }
                sb.Append('\n');
            }
            q.Dispose();
            var sq = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<TheWaningBorder.Abilities.StakeTrap>());
            sb.Append("stakes on the ground: ").Append(sq.CalculateEntityCount()).Append('\n');
            sq.Dispose();
            var aq = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<TheWaningBorder.Abilities.IgnoresArmorShot>());
            sb.Append("armour-ignoring arrows in flight: ").Append(aq.CalculateEntityCount());
            aq.Dispose();
            Debug.Log(sb.ToString());
        }

        /// <summary>Every id the sandbox palette lists, to a text file, so the
        /// lists can be reviewed against the game without clicking through
        /// the panel.</summary>
        [MenuItem("Waning Border/Debug/Sandbox: Dump Palette")]
        public static void DumpSandboxPalette()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var kv in global::TechCatalog.AllUnits)
                sb.Append("U|").Append(kv.Key).Append('|').Append(kv.Value?.name).Append('\n');
            foreach (var kv in global::TechCatalog.AllBuildings)
                sb.Append("B|").Append(kv.Key).Append('|').Append(kv.Value?.name).Append('|')
                  .Append(kv.Value?.trains != null ? string.Join(",", kv.Value.trains) : "").Append('\n');
            foreach (var kv in global::TechCatalog.AllTechnologies)
                sb.Append("T|").Append(kv.Key).Append('|').Append(kv.Value?.name).Append('|')
                  .Append(kv.Value?.researchAt).Append('|').Append(kv.Value?.culture).Append('\n');
            System.IO.Directory.CreateDirectory("Temp/agent-bridge");
            System.IO.File.WriteAllText("Temp/agent-bridge/sandbox_palette.txt", sb.ToString());
            Debug.Log("[Sandbox] palette dumped to Temp/agent-bridge/sandbox_palette.txt");
        }

        // ── Siege probe ────────────────────────────────────────────────────

        private const double SiegeSeconds = 30.0;
        private const double SiegePeriod = 2.0;
        private static double _siegeUntil, _siegeNext;
        private static bool _siegeArmed;

        [MenuItem("Waning Border/Debug/Siege Probe (30 s)")]
        public static void Start()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SiegeProbe] enter play mode first");
                return;
            }
            _siegeUntil = EditorApplication.timeSinceStartup + SiegeSeconds;
            _siegeNext = 0.0;
            if (!_siegeArmed)
            {
                EditorApplication.update += SiegeTick;
                _siegeArmed = true;
            }
            Debug.Log("[SiegeProbe] armed for 30 s");
        }

        private static void SiegeTick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > _siegeUntil)
            {
                EditorApplication.update -= SiegeTick;
                _siegeArmed = false;
                Debug.Log("[SiegeProbe] done");
                return;
            }
            if (EditorApplication.timeSinceStartup < _siegeNext) return;
            _siegeNext = EditorApplication.timeSinceStartup + SiegePeriod;

            if (!TryWorld(out var em)) return;

            // One-shot editor queries, disposed: not a repeating sim path.
            var q = em.CreateEntityQuery(
                ComponentType.ReadOnly<SiegeTag>(),
                ComponentType.ReadOnly<ArcherState>(),
                ComponentType.ReadOnly<LocalTransform>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            q.Dispose();

            var sb = new StringBuilder();
            sb.Append("[SiegeProbe] units=").Append(Count<UnitTag>(em))
              .Append(" buildings=").Append(Count<BuildingTag>(em))
              .Append(" siege=").Append(ents.Length)
              .Append(" projectiles=").Append(Count<Projectile>(em))
              .Append(" stones=").Append(Count<CatapultShotTag>(em));

            for (int i = 0; i < ents.Length; i++)
            {
                var e = ents[i];
                var a = em.GetComponentData<ArcherState>(e);
                var p = em.GetComponentData<LocalTransform>(e).Position;

                sb.Append('\n').Append("  ").Append(Name(em, e)).Append('/').Append(FactionOf(em, e))
                  .Append(" at (").Append(p.x.ToString("0")).Append(',').Append(p.z.ToString("0")).Append(')');

                var tgt = em.HasComponent<Target>(e) ? em.GetComponentData<Target>(e).Value : Entity.Null;
                if (tgt != Entity.Null && em.Exists(tgt))
                {
                    float dist = em.HasComponent<LocalTransform>(tgt)
                        ? math.distance(p, em.GetComponentData<LocalTransform>(tgt).Position) : -1f;
                    int hp = em.HasComponent<Health>(tgt) ? em.GetComponentData<Health>(tgt).Value : -1;
                    sb.Append(" target=").Append(Name(em, tgt)).Append(" d=").Append(dist.ToString("0.0"))
                      .Append(" hp=").Append(hp);
                }
                else sb.Append(" target=none");

                bool moving = em.HasComponent<DesiredDestination>(e)
                    && em.GetComponentData<DesiredDestination>(e).Has != 0;
                sb.Append(" moving=").Append(moving ? 1 : 0)
                  .Append(" aim=").Append(a.AimTimer.ToString("0.00")).Append('/').Append(a.AimTimeRequired.ToString("0.00"))
                  .Append(" cd=").Append(a.CooldownTimer.ToString("0.00"))
                  .Append(" firing=").Append(a.IsFiring)
                  .Append(" retreat=").Append(a.IsRetreating)
                  .Append(" range=").Append(a.MinRange.ToString("0")).Append('-').Append(a.MaxRange.ToString("0"))
                  .Append(" traj=").Append(a.Trajectory);
            }

            Debug.Log(sb.ToString());
        }

        // ── Match probe ────────────────────────────────────────────────────

        private const double MatchSeconds = 240.0;
        private const double MatchPeriod = 10.0;
        private static double _matchUntil, _matchNext;
        private static bool _matchArmed;

        [MenuItem("Waning Border/Debug/Match Probe (240 s)")]
        public static void StartMatchProbe()
        {
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[MatchProbe] enter play mode first");
                return;
            }
            _matchUntil = EditorApplication.timeSinceStartup + MatchSeconds;
            _matchNext = 0.0;
            if (!_matchArmed)
            {
                EditorApplication.update += MatchTick;
                _matchArmed = true;
            }
            Debug.Log("[MatchProbe] armed for 240 s");
        }

        private static void MatchTick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > _matchUntil)
            {
                EditorApplication.update -= MatchTick;
                _matchArmed = false;
                Debug.Log("[MatchProbe] done");
                return;
            }
            if (EditorApplication.timeSinceStartup < _matchNext) return;
            _matchNext = EditorApplication.timeSinceStartup + MatchPeriod;

            if (!TryWorld(out var em)) return;

            var sb = new StringBuilder();
            sb.Append("[MatchProbe] t=").Append(Time.timeSinceLevelLoad.ToString("0")).Append("s units:");

            // Units per faction, with cohesion: how many are travelling, how
            // many of those inside a formation, how many fighting.
            {
                var q = em.CreateEntityQuery(ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>());
                using var ents = q.ToEntityArray(Allocator.Temp);
                using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                q.Dispose();
                var per = new Dictionary<Faction, int[]>();   // total, moving, formed, fighting
                for (int i = 0; i < ents.Length; i++)
                {
                    if (!per.TryGetValue(facs[i].Value, out var c)) per[facs[i].Value] = c = new int[4];
                    var e = ents[i];
                    c[0]++;
                    if (em.HasComponent<DesiredDestination>(e) && em.GetComponentData<DesiredDestination>(e).Has != 0) c[1]++;
                    if (TransientState.Active<FormationMemberState>(em, e)) c[2]++;
                    if (em.HasComponent<Target>(e) && em.GetComponentData<Target>(e).Value != Entity.Null) c[3]++;
                }
                foreach (var kv in per)
                    sb.Append(' ').Append(kv.Key).Append('=').Append(kv.Value[0])
                      .Append("(mv").Append(kv.Value[1]).Append(" fm").Append(kv.Value[2])
                      .Append(" ft").Append(kv.Value[3]).Append(')');
            }

            // Production: every busy queue, what it is on.
            {
                var q = em.CreateEntityQuery(
                    ComponentType.ReadOnly<ProductionState>(),
                    ComponentType.ReadOnly<ProductionQueueItem>(),
                    ComponentType.ReadOnly<FactionTag>());
                using var ents = q.ToEntityArray(Allocator.Temp);
                q.Dispose();
                int busy = 0, train = 0, research = 0, upgrade = 0, queued = 0;
                var lines = new List<string>();
                for (int i = 0; i < ents.Length; i++)
                {
                    var e = ents[i];
                    var ps = em.GetComponentData<ProductionState>(e);
                    var buf = em.GetBuffer<ProductionQueueItem>(e);
                    queued += buf.Length;
                    if (ps.Busy == 0 || buf.Length == 0) continue;
                    busy++;
                    var head = buf[0];
                    switch (head.Kind)
                    {
                        case ProductionKind.Train: train++; break;
                        case ProductionKind.Research: research++; break;
                        default: upgrade++; break;
                    }
                    if (lines.Count < 8)
                        lines.Add("  " + FactionOf(em, e) + " " + Name(em, e) + ": " + head.Kind + " "
                                  + (head.Kind == ProductionKind.BuildingUpgrade ? "L" + head.Level : head.Id.ToString())
                                  + " " + (ps.Total - ps.Remaining).ToString("0.0") + "/" + ps.Total.ToString("0.0")
                                  + "s, " + buf.Length + " queued");
                }
                sb.Append(" | production busy=").Append(busy)
                  .Append(" (train ").Append(train).Append(", research ").Append(research)
                  .Append(", upgrade ").Append(upgrade).Append(") queued=").Append(queued);
                foreach (var l in lines) sb.Append('\n').Append(l);
            }

            // Curse waves.
            {
                var q = em.CreateEntityQuery(ComponentType.ReadOnly<CurseWaveMember>());
                using var ents = q.ToEntityArray(Allocator.Temp);
                q.Dispose();
                int inFormation = 0, fighting = 0, marching = 0;
                var waves = new HashSet<int>();
                for (int i = 0; i < ents.Length; i++)
                {
                    var e = ents[i];
                    waves.Add(em.GetComponentData<CurseWaveMember>(e).WaveId);
                    if (TransientState.Active<FormationMemberState>(em, e)) inFormation++;
                    if (em.HasComponent<Target>(e) && em.GetComponentData<Target>(e).Value != Entity.Null) fighting++;
                    if (em.HasComponent<DesiredDestination>(e) && em.GetComponentData<DesiredDestination>(e).Has != 0) marching++;
                }
                sb.Append("\n  curse: waves=").Append(waves.Count).Append(" members=").Append(ents.Length)
                  .Append(" inFormation=").Append(inFormation).Append(" marching=").Append(marching)
                  .Append(" fighting=").Append(fighting)
                  .Append(" groups=").Append(Count<FormationGroup>(em));
            }

            // Crystalling packs.
            {
                var q = em.CreateEntityQuery(ComponentType.ReadOnly<CrystallingPack>());
                using var ents = q.ToEntityArray(Allocator.Temp);
                q.Dispose();
                int maxPack = 0, buffed = 0;
                float maxBonus = 0f;
                for (int i = 0; i < ents.Length; i++)
                {
                    var e = ents[i];
                    maxPack = math.max(maxPack, em.GetComponentData<CrystallingPack>(e).Size);
                    if (em.HasComponent<BorderBuff>(e))
                    {
                        float b = em.GetComponentData<BorderBuff>(e).AttBonus;
                        if (b > 0f) buffed++;
                        maxBonus = math.max(maxBonus, b);
                    }
                }
                sb.Append("\n  packs: crystallings=").Append(ents.Length).Append(" maxPack=").Append(maxPack)
                  .Append(" buffed=").Append(buffed).Append(" maxBonus=+").Append((maxBonus * 100f).ToString("0")).Append('%');
            }

            Debug.Log(sb.ToString());
        }

        // ── Map trace ──────────────────────────────────────────────────────
        // Every half second of match time: each unit's position and state
        // (moving / in formation / fighting), each building on first sight,
        // deaths as they happen, and the map's fixed features once. Written
        // beside the match logs as MapTrace.txt; feeds the replay-on-a-map
        // visualisation. Lines: R region, N node, B building, U unit,
        // P position sample, D death.

        private const double TraceSeconds = 900.0;   // wall seconds; the match runs at ~0.8x wall under editor frame spikes
        private const float TracePeriod = 0.5f;
        private static double _traceUntil;
        private static float _traceNextGame;
        private static bool _traceArmed;
        private static StreamWriter _trace;
        private static readonly HashSet<string> _traceSeen = new HashSet<string>();
        private static HashSet<string> _traceAlive = new HashSet<string>();

        [MenuItem("Waning Border/Debug/Map Trace (900 s)")]
        public static void StartMapTrace()
        {
            if (!EditorApplication.isPlaying || !TryWorld(out var em))
            {
                Debug.LogWarning("[MapTrace] enter play mode in a match first");
                return;
            }
            CloseTrace();
            string path = MatchLogSession.File("MapTrace.txt");
            _trace = new StreamWriter(path, false);
            _traceSeen.Clear();
            _traceAlive.Clear();
            _traceUntil = EditorApplication.timeSinceStartup + TraceSeconds;
            _traceNextGame = 0f;

            if (RegionMap.Ready)
                for (int i = 0; i < RegionMap.Count; i++)
                {
                    var seed = RegionMap.SeedOf(i);
                    W("R", i, Q(RegionMap.NameOf(i)), F(seed.x), F(seed.y));
                }
            WriteNodes<IronDepositState>(em, "iron");
            WriteNodes<VeilstoneOutcroppingTag>(em, "veilstone");
            WriteNodes<SupplyNodeTag>(em, "supply");
            WriteNodes<BorderMainNodeTag>(em, "well");
            _trace.Flush();

            if (!_traceArmed)
            {
                EditorApplication.update += TraceTick;
                _traceArmed = true;
            }
            Debug.Log("[MapTrace] writing " + path);
        }

        private static void WriteNodes<T>(EntityManager em, string kind) where T : unmanaged, IComponentData
        {
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<T>(), ComponentType.ReadOnly<LocalTransform>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            q.Dispose();
            for (int i = 0; i < ents.Length; i++)
            {
                var p = em.GetComponentData<LocalTransform>(ents[i]).Position;
                W("N", Key(em, ents[i]), kind, F(p.x), F(p.z));
            }
        }

        private static void TraceTick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > _traceUntil)
            {
                EditorApplication.update -= TraceTick;
                _traceArmed = false;
                CloseTrace();
                Debug.Log("[MapTrace] done");
                return;
            }
            if (!TryWorld(out var em)) return;
            float t = Time.timeSinceLevelLoad;
            if (t < _traceNextGame) return;
            _traceNextGame = t + TracePeriod;

            var alive = new HashSet<string>();
            string ts = F(t);

            {
                var q = em.CreateEntityQuery(
                    ComponentType.ReadOnly<BuildingTag>(),
                    ComponentType.ReadOnly<LocalTransform>(),
                    ComponentType.ReadOnly<FactionTag>());
                using var ents = q.ToEntityArray(Allocator.Temp);
                q.Dispose();
                for (int i = 0; i < ents.Length; i++)
                {
                    var e = ents[i];
                    string id = Key(em, e);
                    alive.Add(id);
                    if (!_traceSeen.Add(id)) continue;
                    var p = em.GetComponentData<LocalTransform>(e).Position;
                    float w = 4f, h = 4f;
                    if (em.HasComponent<BuildingSize>(e))
                    {
                        var bs = em.GetComponentData<BuildingSize>(e);
                        w = bs.Width; h = bs.Height;
                    }
                    W("B", ts, id, FactionOf(em, e), Q(Name(em, e)), F(p.x), F(p.z), F(w), F(h));
                }
            }
            {
                var q = em.CreateEntityQuery(
                    ComponentType.ReadOnly<UnitTag>(),
                    ComponentType.ReadOnly<LocalTransform>(),
                    ComponentType.ReadOnly<FactionTag>());
                using var ents = q.ToEntityArray(Allocator.Temp);
                q.Dispose();
                for (int i = 0; i < ents.Length; i++)
                {
                    var e = ents[i];
                    string id = Key(em, e);
                    alive.Add(id);
                    if (_traceSeen.Add(id)) W("U", ts, id, FactionOf(em, e), Q(Name(em, e)));
                    var p = em.GetComponentData<LocalTransform>(e).Position;
                    int flags = 0;
                    if (em.HasComponent<DesiredDestination>(e) && em.GetComponentData<DesiredDestination>(e).Has != 0) flags |= 1;
                    if (TransientState.Active<FormationMemberState>(em, e)) flags |= 2;
                    if (em.HasComponent<Target>(e) && em.GetComponentData<Target>(e).Value != Entity.Null) flags |= 4;
                    W("P", ts, id, F(p.x), F(p.z), flags);
                }
            }
            foreach (var id in _traceAlive)
                if (!alive.Contains(id)) W("D", ts, id);
            _traceAlive = alive;
            _trace.Flush();
        }

        private static void CloseTrace()
        {
            if (_trace == null) return;
            _trace.Flush();
            _trace.Dispose();
            _trace = null;
        }

        private static string Key(EntityManager em, Entity e)
            => em.HasComponent<NetworkedEntity>(e)
                ? "n" + em.GetComponentData<NetworkedEntity>(e).NetworkId.ToString(CultureInfo.InvariantCulture)
                : e.Index.ToString(CultureInfo.InvariantCulture) + "v" + e.Version.ToString(CultureInfo.InvariantCulture);

        private static string F(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        private static string Q(string s) => (s ?? "?").Replace(' ', '_');
        private static void W(params object[] parts) => _trace?.WriteLine(string.Join(" ", parts));

        // ── Helpers ────────────────────────────────────────────────────────

        private static bool TryWorld(out EntityManager em)
        {
            em = default;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return false;
            em = world.EntityManager;
            return true;
        }

        private static int Count<T>(EntityManager em) where T : unmanaged, IComponentData
        {
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<T>());
            int n = q.CalculateEntityCount();
            q.Dispose();
            return n;
        }

        private static string Name(EntityManager em, Entity e)
        {
            if (em.HasComponent<UnitTypeId>(e)) return em.GetComponentData<UnitTypeId>(e).Value.ToString();
            if (em.HasComponent<DisplayName>(e)) return em.GetComponentData<DisplayName>(e).Value.ToString();
            return em.HasComponent<BuildingTag>(e) ? "building" : "?";
        }

        private static string FactionOf(EntityManager em, Entity e)
            => em.HasComponent<FactionTag>(e) ? em.GetComponentData<FactionTag>(e).Value.ToString() : "?";
    }
}
