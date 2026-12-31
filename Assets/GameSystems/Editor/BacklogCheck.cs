// BacklogCheck.cs
// Plays through what the list of 2026-12-28 changed and measures it in a running match.
//
//   Waning Border > Debug > Backlog Check: Launch   (play mode first; Temp/backlog/launch.txt:
//       <culture> <map> [start age 0..4] [fog] [nocurse] [expert] [pt])
//   Waning Border > Debug > Backlog Check: Run      (Temp/backlog/orders.txt, one order a line;
//       what it found is in Temp/backlog/done.txt, pictures beside it)
//
// Places are metres to the right of and before a spot that lies <base> metres before home,
// toward the middle of the map.
//   base <metres>                rich            tech <id> ...        learnt at once
//   spawn <unit> <n> <me|red> <right> <ahead>    put <building> <me|red> <right> <ahead> [level]
//   clear                        every unit it spawned
//   level <building> <n>         every one of ours of that kind      finish    our sites
//   node <GatherersHut|ore> <name>   raises an extractor the way a player does: a Worker selected,
//                                the pointer on the nearest free node, the button over it pressed
//   select <id> [all]            go <right> <ahead> [zoom] [yaw]      screen <name>    ui on|off
//   wait <s>                     speed <x>       face <id> <right> <ahead>
//   lang <en|pt>                 not kept        skillcells   what the hints of the selected unit's skills say
//   heroxp <id> <experience>
//   hover <id|off>               the pointer rests on it              hour <0..24|off> [clear|cloudy|overcast|rain]
//   charge <unit> <tech> <from>  how near a charge begins, and whether the blow still lands in it
//   ram <building> <from> [off]  the same for a Battering Ram's run-up, and what its blows take off the walls; off: without the skill
//   ramwall <level> [look]       from which sides a Ram gets to strike a wall's hub, its stretches and its gate; 0: a palisade;
//                                look: only pictures of a stretch, a gate and a pack along the map's axis
//   cannon <seconds>             what the Cannon's two skills do to a crowd
//   cannons <seconds> ...        how often Cannons shoot while their targets change (BacklogCheck.Cannons.cs)
//   vault <seconds>              the rate shown against what the bank gets
//   income <seconds>             the same for everything that comes in
//   faith                        kills into points, points into the next sect
//   giants <seconds>             which skills each great unit uses by itself
//   picks <name>                 what is seen at each point of the screen against what a click there finds
//   coffers, tower, tip          the Vault by the fifth, Watch Towers into Battle Towers (BacklogCheck.VaultAndTower.cs)
//   cells, runai <what>          the panel's sixteen buttons; the Runai's Fortress (BacklogCheck.RunaiFortress.cs)
//   trade <what>                 the Runai's caravans (BacklogCheck.RunaiTrade.cs)
//   fallen <what>                Revive, The Great Rewind, their map; the price of Feraldis sect buildings (BacklogCheck.Fallen.cs)
//   noai, foetech, duel, fight   groups of units against each other (BacklogCheck.Duels.cs)
//   errors                       is told at the end anyway

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Abilities;
using TheWaningBorder.CameraRig;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Feraldis;
using TheWaningBorder.Input;
using TheWaningBorder.Sects;
using TheWaningBorder.UI.Menus;
using TheWaningBorder.World;

namespace TheWaningBorder.EditorTools
{
    public static partial class BacklogCheck
    {
        const string Dir = "Temp/backlog";
        static StringBuilder _log = new StringBuilder();
        static readonly List<string> _errors = new List<string>();
        static readonly List<Entity> _made = new List<Entity>();
        static float _base = 34f;
        static bool _running;

        static EntityManager Em => Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
        static Faction Me => GameSettings.LocalPlayerFaction;
        static Camera Cam => PresentationState.GameplayCamera;

        [MenuItem("Waning Border/Debug/Backlog Check: Launch")]
        public static void Launch()
        {
            Directory.CreateDirectory(Dir);
            if (!EditorApplication.isPlaying) { File.WriteAllText(Dir + "/launch-done.txt", "not playing"); return; }
            var a = File.ReadAllText(Dir + "/launch.txt").Split(new[] { ' ', '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);
            TheWaningBorder.Core.Replay.ReplayRecorder.Suppressed = true;
            TheWaningBorder.Core.Diagnostics.MatchLogSession.Under = "checks";
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 2;
            LobbyConfig.SetupSinglePlayer(2);
            LobbyConfig.Slots[0].Type = SlotType.Human;
            LobbyConfig.Slots[0].TeamIndex = global::Alliances.NoTeam;
            LobbyConfig.Slots[0].StartIndex = 0;
            LobbyConfig.Slots[1].Type = SlotType.AI;
            LobbyConfig.Slots[1].AIDifficulty = a.Contains("expert") ? LobbyAIDifficulty.Expert : LobbyAIDifficulty.Easy;
            LobbyConfig.Slots[1].TeamIndex = global::Alliances.NoTeam;
            LobbyConfig.Slots[1].StartIndex = 1;
            GameSettings.SelectedMapScene = a[1];
            GameSettings.SpawnSeed = 20261228;
            GameSettings.FogOfWarEnabled = a.Contains("fog");
            GameSettings.BorderEnabled = !a.Contains("nocurse");
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            GameSettings.StartAge = a.Length > 2 && byte.TryParse(a[2], out byte age) ? (SkirmishStartAge)age : SkirmishStartAge.Age2;
            GameSettings.PerFactionStartCulture = false;
            GameSettings.StartCulture = a[0] == "Feraldis" ? Cultures.Feraldis : a[0] == "Runai" ? Cultures.Runai : Cultures.Alanthor;
            LobbyConfig.ApplyColorSelections();
            if (a.Contains("pt")) Language("pt");
            File.WriteAllText(Dir + "/launch-done.txt", "launching");
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        [MenuItem("Waning Border/Debug/Backlog Check: Run")]
        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            File.Delete(Dir + "/done.txt");
            _log = new StringBuilder();
            _tries.Clear();
            _errors.Clear();
            var rig = Object.FindFirstObjectByType<CameraController>();
            if (!EditorApplication.isPlaying || rig == null) { _log.AppendLine("needs a running match"); Finish(); return; }
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            EditorApplication.update -= GoOn;
            EditorApplication.update += GoOn;
            _running = true;
            // On the object that spawns the views: it lives as long as the match does.
            rig.StartCoroutine(Play(File.ReadAllLines(Dir + "/orders.txt")));
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning || _errors.Count >= 40) return;
            _errors.Add(type + ": " + message + "\n    " + (stack ?? "").Split('\n').FirstOrDefault(l => l.Contains("Assets/")));
        }

        static void GoOn()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= GoOn; return; }
            if (EditorApplication.isPaused) { _log.AppendLine("the editor had paused the match: on it goes"); EditorApplication.isPaused = false; }
        }

        static void Finish()
        {
            Application.logMessageReceived -= OnLog;
            EditorApplication.update -= GoOn;
            _running = false;
            Time.timeScale = 1f;
            foreach (var held in Object.FindObjectsByType<CameraController>(FindObjectsSortMode.None)) held.enabled = true;
            Ui(true);
            _log.AppendLine($"{_errors.Count} error(s) in the console").AppendLine(string.Join("\n", _errors));
            File.WriteAllText(Dir + "/done.txt", _log.ToString());
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static string N(float v) => v.ToString("0.0#", CultureInfo.InvariantCulture);

        static IEnumerator Play(string[] orders)
        {
            foreach (string line in orders)
            {
                var a = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (a.Length == 0 || a[0].StartsWith("#")) continue;
                IEnumerator long_ = null;
                string told = null;
                try { told = Do(a, out long_); }
                catch (System.Exception x) { told = "THREW " + x; }
                if (long_ != null)
                {
                    while (true)
                    {
                        bool more;
                        try { more = long_.MoveNext(); }
                        catch (System.Exception x) { _log.AppendLine($"{line}: THREW {x}"); break; }
                        if (!more) break;
                        yield return long_.Current;
                    }
                }
                else if (told != null) _log.AppendLine($"{line}: {told}");
            }
            Finish();
        }

        static string Do(string[] a, out IEnumerator long_)
        {
            var em = Em;
            long_ = null;
            switch (a[0])
            {
                case "base": _base = F(a[1]); return "at " + At(0, 0);
                case "rich": FactionEconomy.Add(em, Me, Cost.Of(supplies: 20000, iron: 20000, veilstone: 20000)); return "ok";
                case "tech": foreach (var t in a.Skip(1)) FactionResearchState.Instance.CompleteResearch(Me, t); return "learnt";
                case "spawn": return Spawn(em, a[1], int.Parse(a[2]), a[3] == "red" ? Faction.Red : Me, F(a[4]), F(a[5])).Count + " stand there";
                case "put": return Put(em, a[1], a[2] == "red" ? Faction.Red : Me, F(a[3]), F(a[4]), a.Length > 5 ? int.Parse(a[5]) : 1);
                case "clear": foreach (var e in _made) if (em.Exists(e) && em.HasComponent<Health>(e)) { var h = em.GetComponentData<Health>(e); h.Value = 0; em.SetComponentData(e, h); } _made.Clear(); return "gone";
                case "select":
                {
                    SelectionSystem.ClearSelection();
                    int n = 0;
                    foreach (var e in Named(em, a[1], Me)) { SelectionSystem.AddToSelection(e); n++; if (a.Length < 3) break; }
                    return n + " selected";
                }
                case "face": { var e = Named(em, a[1], Me).First(); CommandRouter.IssueMove(em, e, At(F(a[2]), F(a[3]))); return "on its way"; }
                case "go": Hold(F(a[1]), F(a[2]), a.Length > 3 ? F(a[3]) : 37.5f, a.Length > 4 ? F(a[4]) : 45f); return null;
                case "look": { var e = Named(em, a[1], Me).First(); HoldAt(Pos(em, e), a.Length > 2 ? F(a[2]) : 37.5f, a.Length > 3 ? F(a[3]) : 45f); return "at " + Pos(em, e); }
                case "ui": Ui(a[1] != "off"); return null;
                case "lang": Language(a[1]); return null;
                case "heroxp": em.SetComponentData(Named(em, a[1], Me).First(), new HeroExperience { Xp = int.Parse(a[2]) }); return null;
                case "skillcells": return string.Concat(Enumerable.Range(0, 8).Select(i => Hint("Skill" + i)).Where(h => h != "").Select(h => "\n    " + h.Replace("\n", " | ")));
                case "speed": Time.timeScale = F(a[1]); return null;
                case "wait": long_ = Wait(F(a[1])); return null;
                case "screen": long_ = Screenshot(a[1]); return null;
                case "charge": long_ = Charge(em, a[1], a[2], F(a[3])); return null;
                case "ram": long_ = Ram(em, a[1], F(a[2]), a.Length < 4); return null;
                case "ramwall": long_ = RamWall(em, (byte)F(a[1]), a.Length > 2); return null;
                case "cannon": long_ = Cannon(em, F(a[1])); return null;
                case "cannons": long_ = Cannons(em, a); return null;
                case "vault": long_ = Vault(em, F(a[1])); return null;
                case "income": long_ = Income(em, F(a[1])); return null;
                case "coffers": long_ = Coffers(em, F(a[1])); return null;
                case "tower": long_ = Tower(em, a.Length < 2); return null;
                case "tip": return Tip(a[1]);
                case "cells": return Cells();
                case "runai": long_ = RunaiFortress(em, a); return null;
                case "trade": long_ = Trade(em, a); return null;
                case "fallen": long_ = FallenCheck(em, a); return null;
                case "noai": return NoAi(em);
                case "foetech": return FoeTech(a);
                case "try": return Try(a);
                case "trytech": return TryTech(a);
                case "duel": return DuelOf(a);
                case "fight": long_ = Fight(em, F(a[1])); return null;
                case "press": return Press(a[1]);
                case "faith": long_ = Faith(em); return null;
                case "giants": long_ = Giants(em, F(a[1])); return null;
                case "picks": long_ = Picks(em, a[1]); return null;
                case "hover": return Hover(a[1] == "off" ? Entity.Null : Named(em, a[1], Me).First());
                case "hour":
                    if (a[1] == "off") DayNightCycle.Release();
                    else DayNightCycle.Hold(F(a[1]), a.Length > 2 ? System.Enum.Parse<SkyKind>(a[2], true) : SkyKind.Clear);
                    return null;
                case "node": long_ = Node(em, a[1], a[2]); return null;
                case "finish": return Finish(em) + " sites";
                case "level": { var b = Named(em, a[1], Me).First(); Level(em, b, int.Parse(a[2])); return "level " + em.GetComponentData<BuildingUpgradeState>(b).Level; }
                case "ids": return string.Join(", ", All(em, typeof(FactionTag), typeof(LocalTransform)).Where(e => Of(em, e) == Me).Select(e => Id(em, e)).Where(i => i != null).GroupBy(i => i).Select(g => g.Key + " x" + g.Count()));
            }
            return "unknown order";
        }

        // ── places and things ─────────────────────────────────────────────

        /// <summary>The pointer rests on it (the real one is not asked until "off").</summary>
        static string Hover(Entity e)
        {
            var input = Object.FindFirstObjectByType<RTSInputManager>(FindObjectsInactive.Include);
            input.enabled = e == Entity.Null;
            typeof(RTSInputManager).GetProperty("HoveredEntity").GetSetMethod(true).Invoke(null, new object[] { e });
            return null;
        }

        static IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        static Entity Home(EntityManager em) => All(em, typeof(HallTag), typeof(FactionTag)).First(e => Of(em, e) == Me);

        static float3 At(float right, float ahead)
        {
            var home = Pos(Em, Home(Em));
            var dir = math.normalizesafe(new float3(-home.x, 0f, -home.z), new float3(1f, 0f, 0f));
            var side = new float3(dir.z, 0f, -dir.x);
            return TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(home + dir * (_base + ahead) + side * right);
        }

        static List<Entity> Spawn(EntityManager em, string id, int n, Faction f, float right, float ahead)
        {
            var list = new List<Entity>();
            int wide = math.max(1, (int)math.ceil(math.sqrt(n * 2f)));
            for (int i = 0; i < n; i++)
            {
                var e = UnitFactory.Create(em, id, At(right + (i % wide - (wide - 1) * 0.5f) * 1.7f, ahead + i / wide * 1.7f), f);
                if (e == Entity.Null) continue;
                AlanthorActiveHelper.ApplySpawnPassives(em, e, f, id);
                list.Add(e);
                _made.Add(e);
            }
            return list;
        }

        static string Put(EntityManager em, string id, Faction f, float right, float ahead, int level)
        {
            var p = At(right, ahead);
            p.x = math.round(p.x / 2f) * 2f; p.z = math.round(p.z / 2f) * 2f;
            p.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(p.x, p.z);
            var e = BuildingFactory.Create(em, id, p, f);
            if (e == Entity.Null) return "no such building";
            if (em.HasComponent<UnderConstruction>(e)) em.RemoveComponent<UnderConstruction>(e);
            if (level > 1) Level(em, e, level);
            return "at " + p;
        }

        static void Level(EntityManager em, Entity e, int level)
        {
            UpgradeBuildingCommandHelper.EnsureUpgradeStateBase(em, e);
            for (byte l = 2; l <= level; l++) TheWaningBorder.Buildings.BuildingUpgradeSystem.CompleteUpgrade(em, e, l);
        }

        static int Finish(EntityManager em)
        {
            int n = 0;
            foreach (var e in All(em, typeof(UnderConstruction), typeof(FactionTag)))
            {
                if (Of(em, e) != Me) continue;
                var u = em.GetComponentData<UnderConstruction>(e);
                u.Progress = math.max(u.Progress, u.Total - 0.1f);
                em.SetComponentData(e, u);
                if (!em.HasComponent<AutoConstructTag>(e)) em.AddComponent<AutoConstructTag>(e);
                n++;
            }
            return n;
        }

        // ── 15: an extractor, by the button over its node ─────────────────

        static IEnumerator Node(EntityManager em, string line, string name)
        {
            var home = Pos(em, Home(em));
            var worker = All(em, typeof(WorkerTag), typeof(FactionTag), typeof(LocalTransform)).Where(e => Of(em, e) == Me)
                .OrderBy(e => math.distance(Pos(em, e), home)).FirstOrDefault();
            if (worker == Entity.Null) { _log.AppendLine("node: no Worker"); yield break; }
            SelectionSystem.ClearSelection();
            SelectionSystem.AddToSelection(worker);
            yield return new WaitForSeconds(0.5f);
            string id = null;
            float3 at = default;
            float best = float.MaxValue;
            foreach (var n in All(em, typeof(LocalTransform)))
            {
                if (line == "GatherersHut" ? !em.HasComponent<SupplyNodeTag>(n) : !ResourceNodeQuery.IsGatherable(em, n)) continue;
                string its = line;
                float3 p;
                if (line == "GatherersHut" ? !TheWaningBorder.World.Regions.TerritoryOwnership.TrySnapToNode(em, line, Pos(em, n), out p)
                    : !TheWaningBorder.World.Regions.TerritoryOwnership.ResolveExtractorAt(em, Me, Pos(em, n), out its, out p)) continue;
                if (math.distance(p, home) >= best || TheWaningBorder.UI.Ingame.WorkerCommandPanel.EvaluateNow(its, p) != TheWaningBorder.World.Regions.PlacementRefusal.None) continue;
                best = math.distance(p, home); at = p; id = its;
            }
            if (id == null) { _log.AppendLine($"node {line}: no free node may be built on"); yield break; }
            HoldAt(at, 26f, 45f);
            TheWaningBorder.UI.Ingame.ActionsPanelPrefabBinder.HoverOverride = at;
            yield return new WaitForSeconds(1f);
            yield return Screenshot(name + "_button");
            var cell = GameObject.Find("NodeBuildButton");
            var button = cell != null ? cell.GetComponentInChildren<UnityEngine.UI.Button>() : null;
            bool pressed = button != null && button.interactable;
            if (pressed) button.onClick.Invoke();
            TheWaningBorder.UI.Ingame.ActionsPanelPrefabBinder.HoverOverride = null;
            float t0 = Time.time;
            Entity Site() => All(em, typeof(BuildingTag), typeof(FactionTag), typeof(LocalTransform)).FirstOrDefault(e => Of(em, e) == Me && math.distance(Pos(em, e).xz, at.xz) < 2.5f);
            while (Time.time < t0 + 60f && Site() == Entity.Null) yield return null;
            var site = Site();
            float ground = Time.time - t0;
            if (site != Entity.Null) { yield return new WaitForSeconds(1.5f); yield return Screenshot(name + "_site"); Finish(em); }
            while (Time.time < t0 + 90f && site != Entity.Null && em.Exists(site) && em.HasComponent<UnderConstruction>(site)) yield return null;
            yield return new WaitForSeconds(2f);
            yield return Screenshot(name + "_done");
            _log.AppendLine($"node {line}: {id}, {best:0} m from home; button {(cell == null ? "MISSING" : pressed ? "pressed" : "NOT TO BE PRESSED")}; "
                + (site == Entity.Null ? "NOTHING WAS BUILT" : $"ground broken after {N(ground)} s, stands: {em.Exists(site) && !em.HasComponent<UnderConstruction>(site)}, called '{TheWaningBorder.UI.Data.EntityInfoExtractor.GetDisplayInfo(site, em).Name}'"));
        }

        static Faction Of(EntityManager em, Entity e) => em.GetComponentData<FactionTag>(e).Value;
        static float3 Pos(EntityManager em, Entity e) => em.GetComponentData<LocalTransform>(e).Position;

        static string Id(EntityManager em, Entity e)
            => em.HasComponent<UnitTypeId>(e) ? em.GetComponentData<UnitTypeId>(e).Value.ToString()
             : em.HasComponent<BuildingTag>(e) ? BuildingIds.Of(e, em) ?? UpgradeBuildingCommandHelper.ResolveBuildingId(em, e) : null;

        static IEnumerable<Entity> Named(EntityManager em, string id, Faction f)
            => All(em, typeof(FactionTag), typeof(LocalTransform)).Where(e => Of(em, e) == f && (id == "home" ? em.HasComponent<HallTag>(e) : Id(em, e) == id));

        static Entity[] All(EntityManager em, params System.Type[] t)
        {
            using var q = em.CreateEntityQuery(t.Select(x => ComponentType.ReadOnly(x)).ToArray());
            using var a = q.ToEntityArray(Allocator.Temp);
            return a.ToArray();
        }

        static void Hold(float right, float ahead, float distance, float yaw) => HoldAt(At(right, ahead), distance, yaw);

        static void HoldAt(float3 at, float distance, float yaw)
        {
            float tilt = Mathf.Lerp(35f, 70f, Mathf.InverseLerp(15f, 80f, distance));
            Vector3 target = at, eye = target - Quaternion.Euler(tilt, yaw, 0f) * Vector3.forward * distance;
            Object.FindFirstObjectByType<CameraController>(FindObjectsInactive.Include).enabled = false;
            Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        }

        static void Ui(bool on)
        {
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace) c.enabled = on;
        }

        /// <summary>The interface in one language, without keeping it as the player's choice.</summary>
        static void Language(string code)
        {
            var hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
            typeof(TheWaningBorder.Core.Localization.Loc).GetField("_language", hidden).SetValue(null, code);
            (typeof(TheWaningBorder.Core.Localization.Loc).GetField("LanguageChanged", hidden).GetValue(null) as System.Action)?.Invoke();
        }

        static IEnumerator Screenshot(string name)
        {
            string file = Path.GetFullPath($"{Dir}/{name}.png");
            File.Delete(file);
            yield return new WaitForSecondsRealtime(0.5f);
            ScreenCapture.CaptureScreenshot(file);
            for (float until = Time.realtimeSinceStartup + 20f; !File.Exists(file) && Time.realtimeSinceStartup < until;) yield return null;
            yield return new WaitForSecondsRealtime(0.4f);
        }

        // ── 7, 8: the charge begins within its reach ──────────────────────

        static IEnumerator Charge(EntityManager em, string id, string tech, float from)
        {
            FactionResearchState.Instance.CompleteResearch(Me, tech);
            var mine = Spawn(em, id, 6, Me, 0f, 0f);
            var foes = Spawn(em, "Alanthor_Spearman", 6, Faction.Red, 0f, from);
            foreach (var f in foes) if (em.HasComponent<Health>(f)) { var h = em.GetComponentData<Health>(f); h.Max = 100000; h.Value = 100000; em.SetComponentData(f, h); }
            for (float until = Time.time + 25f; Time.time < until && mine.Any(m => !em.HasComponent<FirstStrike>(m) || em.GetComponentData<FirstStrike>(m).Ready == 0);) yield return null;
            int ready = mine.Count(m => em.HasComponent<FirstStrike>(m) && em.GetComponentData<FirstStrike>(m).Ready != 0);
            for (int i = 0; i < mine.Count; i++) CommandRouter.IssueAttack(em, mine[i], foes[i % foes.Count]);

            var began = new Dictionary<Entity, float>();
            var last = new Dictionary<Entity, float>();
            var ended = new Dictionary<Entity, bool>();
            float reach = 0f, t0 = Time.time;
            while (Time.time < t0 + 30f && ended.Count < mine.Count)
            {
                foreach (var m in mine)
                {
                    if (ended.ContainsKey(m) || !em.Exists(m) || !em.HasComponent<FirstStrike>(m)) continue;
                    var fs = em.GetComponentData<FirstStrike>(m);
                    var target = em.GetComponentData<Target>(m).Value;
                    if (fs.SpeedBonus > 0f)
                    {
                        if (!began.ContainsKey(m))
                        {
                            float speed = em.GetComponentData<MoveSpeed>(m).Value - fs.SpeedBonus;
                            began[m] = target != Entity.Null && em.Exists(target) ? TargetGeometry.SurfaceDistXZ(em, Pos(em, m), target) : -1f;
                            reach = speed * (1f + fs.SpeedPct / 100f) * fs.WindowSeconds;
                        }
                        // A blow ends the window at once and the speed at the next tick; time ends both together.
                        if (fs.WindowRemaining > 0f) last[m] = fs.WindowRemaining;
                        else ended[m] = true;
                    }
                    else if (began.ContainsKey(m)) ended[m] = false;
                }
                yield return null;
            }
            _log.AppendLine($"charge {id}: {ready} of {mine.Count} armed, ordered at {N(from)} m; the burst carries {N(reach)} m; begun at {string.Join(" ", began.Values.Select(N))} m; "
                + $"{ended.Values.Count(v => v)} of {ended.Count} blows landed inside the charge, with {string.Join(" ", last.Values.Select(N))} s of it left{(began.Count < mine.Count ? $"; {mine.Count - began.Count} NEVER CHARGED" : "")}");
        }

        // ── The Siege Yard's Ram ──────────────────────────────────────────

        static IEnumerator Ram(EntityManager em, string building, float from, bool skill)
        {
            if (skill) FactionResearchState.Instance.CompleteResearch(Me, "IronShodRam");
            if (!Named(em, building, Faction.Red).Any(e => math.distance(Pos(em, e), At(0f, from)) < 6f)) Put(em, building, Faction.Red, 0f, from, 1);
            var wall = Named(em, building, Faction.Red).OrderBy(e => math.distance(Pos(em, e), At(0f, from))).First();
            var hp = em.GetComponentData<Health>(wall); hp.Max = hp.Value = 1000000; em.SetComponentData(wall, hp);
            // A side's own bonuses reach a new building a moment later: the blows are counted from what it has then.
            yield return new WaitForSeconds(2f);
            hp = em.GetComponentData<Health>(wall);
            _log.AppendLine($"  a new {building} given 1000000 health has {hp.Value} two seconds later");
            hp.Max = hp.Value = 1000000; em.SetComponentData(wall, hp);
            var ram = Spawn(em, "Alanthor_BatteringRam", 1, Me, 0f, 0f)[0];
            for (float until = Time.time + 25f; skill && Time.time < until && (!em.HasComponent<FirstStrike>(ram) || em.GetComponentData<FirstStrike>(ram).Ready == 0);) yield return null;
            yield return new WaitForSeconds(1f);
            CommandRouter.IssueAttack(em, ram, wall);

            var blows = new List<string>();
            float walks = em.GetComponentData<MoveSpeed>(ram).Value, runs = 0f, begun = -1f, t0 = Time.time, ran = 0f;
            int was = 1000000;
            bool inside = false;
            float told = 0f;
            while (Time.time < t0 + 60f && blows.Count < 4 && em.Exists(ram) && em.Exists(wall))
            {
                if (blows.Count == 0 && Time.time - t0 > told)
                {
                    told += 5f;
                    var aim = em.HasComponent<Target>(ram) ? em.GetComponentData<Target>(ram).Value : Entity.Null;
                    var to = em.HasComponent<DesiredDestination>(ram) ? em.GetComponentData<DesiredDestination>(ram) : default;
                    _log.AppendLine($"  {N(Time.time - t0)} s: {N(TargetGeometry.SurfaceDistXZ(em, Pos(em, ram), wall))} m from the wall, at {Pos(em, ram)}, aims at {(aim == wall ? "it" : aim == Entity.Null ? "nothing" : Id(em, aim))}, "
                        + $"goes to {(to.Has != 0 ? to.Position.ToString() : "nowhere")}, ordered {(em.HasComponent<AttackCommand>(ram) && em.IsComponentEnabled<AttackCommand>(ram) ? "yes" : "no")}, wall {em.GetComponentData<Health>(wall).Value}");
                }
                var fs = em.HasComponent<FirstStrike>(ram) ? em.GetComponentData<FirstStrike>(ram) : default;
                int now = em.GetComponentData<Health>(wall).Value;
                if (now < was) { blows.Add($"{was - now} at {N(Time.time - t0)} s{(inside ? " (run-up)" : "")}"); was = now; }
                inside = fs.SpeedBonus > 0f || fs.WindowRemaining > 0f;
                if (fs.SpeedBonus > 0f)
                {
                    if (begun < 0f) { begun = TargetGeometry.SurfaceDistXZ(em, Pos(em, ram), wall); ran = Time.time; }
                    runs = math.max(runs, em.GetComponentData<MoveSpeed>(ram).Value);
                }
                yield return null;
            }
            _log.AppendLine($"ram on {building}: walks {N(walks)} m/s, runs {N(runs)} m/s from {N(begun)} m before the wall, {N(ran - t0)} s after the order; blows: {string.Join(", ", blows)}");
        }

        /// <summary>Why it does not strike: what it aims at, where it is sent, what it stands on.</summary>
        static string Idle(EntityManager em, Entity e, Entity target)
        {
            var aim = em.HasComponent<Target>(e) ? em.GetComponentData<Target>(e).Value : Entity.Null;
            var to = em.HasComponent<DesiredDestination>(e) ? em.GetComponentData<DesiredDestination>(e) : default;
            var spot = em.HasComponent<ChaseAnchor>(e) && em.IsComponentEnabled<ChaseAnchor>(e) ? em.GetComponentData<ChaseAnchor>(e).Point : new float3(float.NaN);
            var p = Pos(em, e);
            return $" [aims at {(aim == target ? "it" : aim == Entity.Null ? "nothing" : Id(em, aim))}, ordered {(em.HasComponent<AttackCommand>(e) && em.IsComponentEnabled<AttackCommand>(e) ? "yes" : "no")}, "
                + $"at {N(p.x)} {N(p.z)}, sent to {(to.Has != 0 ? N(to.Position.x) + " " + N(to.Position.z) : "nowhere")}, spot {N(spot.x)} {N(spot.z)}, "
                + $"stands on {(TheWaningBorder.Navigation.NavGridQuery.IsWorldStandable(p) ? "free" : "CLOSED")} ground, target {(em.Exists(target) ? em.GetComponentData<Health>(target).Value + " health" : "GONE")}]";
        }

        static IEnumerator RamWall(EntityManager em, byte level, bool look)
        {
            var mid = At(0f, 12f);
            mid.x = math.round(mid.x / 2f) * 2f; mid.z = math.round(mid.z / 2f) * 2f;
            float3 Ground(float3 p) { p.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(p.x, p.z); return p; }
            float3 Way(float degrees) => new float3(math.sin(math.radians(degrees)), 0f, math.cos(math.radians(degrees)));

            // One hub by itself, from eight sides, four at a time; then stretches along the map's axes and aslant; then a gate.
            var rounds = new List<(string name, float[] from, float wall)>();
            foreach (float turn in new[] { 0f, 45f }) rounds.Add(($"hub, sides {N(turn)} + 90s", new[] { turn, turn + 90f, turn + 180f, turn + 270f }, float.NaN));
            foreach (float wall in new[] { 0f, 90f, 45f, 20f }) rounds.Add(($"stretch lying at {N(wall)}", new[] { 0f, 1f, 2f, 3f }, wall));
            foreach (float wall in new[] { 90f, 45f }) rounds.Add(($"gate in one lying at {N(wall)}", new[] { 0f, 1f, 2f, 3f }, wall));
            foreach (float wall in new[] { 90f, 45f }) rounds.Add(($"six at one piece lying at {N(wall)}", new[] { 0f, 1f, 2f, 3f, 4f, 5f }, wall));
            if (look) rounds.RemoveAll(r => r.wall != 90f);
            foreach (var (name, from, lies) in rounds)
            {
                if (look) HoldAt(mid, 17f, from.Length == 6 ? 35f : 20f);
                var pictures = look ? new List<float> { 4.3f, 5.6f, 6f, 6.4f } : new List<float>();
                float begun = 0f;
                var pieces = new List<Entity>();
                var targets = new List<Entity>();
                Entity Hub(float3 at) => AlanthorWall.CreateHubOfKind(em, Ground(at), Faction.Red, level == 0);
                if (float.IsNaN(lies)) pieces.Add(Hub(mid));
                else
                {
                    var a = Hub(mid - Way(lies) * 10f);
                    var b = Hub(mid + Way(lies) * 10f);
                    var run = AlanthorWall.CreateSegment(em, a, b, Faction.Red);
                    AlanthorWall.AppendCells(em, run, pieces);
                    foreach (var p in pieces) if (em.HasComponent<UnderConstruction>(p)) em.RemoveComponent<UnderConstruction>(p);
                    targets.AddRange(pieces);
                    if (name.StartsWith("gate"))
                    {
                        var focus = pieces[pieces.Count / 2];
                        using (var span = AlanthorWall.PickGateRegionInstances(em, run, focus, Allocator.Temp)) AlanthorWall.MakeGate(em, focus, span.AsArray().ToArray());
                        pieces.RemoveAll(p => !em.Exists(p));
                        targets.Clear(); targets.Add(focus);
                    }
                    pieces.Add(a); pieces.Add(b);
                }
                foreach (var p in pieces) if (em.HasComponent<UnderConstruction>(p)) em.RemoveComponent<UnderConstruction>(p);
                if (level > 0) AlanthorWall.PromoteFactionWalls(em, Faction.Red, level);
                yield return new WaitForSeconds(1.5f);
                foreach (var p in pieces) { var h = em.GetComponentData<Health>(p); h.Max = h.Value = 1000000; em.SetComponentData(p, h); }

                var rams = new List<(Entity ram, Entity target, string side)>();
                for (int i = 0; i < from.Length; i++)
                {
                    float3 at; Entity target; string side;
                    if (targets.Count == 0) { target = pieces[0]; at = mid + Way(from[i]) * 9f; side = N(from[i]); }
                    else if (from.Length == 6)
                    {
                        target = targets[targets.Count / 2]; side = $"{i + 1}";
                        at = Pos(em, target) + Way(lies - 90f) * (8f + i / 3 * 2.4f) + Way(lies) * ((i % 3 - 1) * 2.4f);
                    }
                    else
                    {
                        // Two a side, one of them straight before its piece and one well off to the end.
                        target = targets[math.min(targets.Count - 1, 1 + i)];
                        at = Pos(em, target) + Way(lies + (i % 2 == 0 ? 90f : -90f)) * 8f + Way(lies) * ((i < 2 ? 0f : 7f) + (targets.Count == 1 ? (i < 2 ? -2f : 0f) : 0f));
                        side = $"{(i % 2 == 0 ? "right" : "left")}{(i < 2 ? "" : ", aslant")}";
                    }
                    var ram = UnitFactory.Create(em, "Alanthor_BatteringRam", Ground(at), Me);
                    _made.Add(ram);
                    var h = em.GetComponentData<Health>(ram); h.Max = h.Value = 1000000; em.SetComponentData(ram, h);
                    rams.Add((ram, target, side));
                }
                yield return new WaitForSeconds(0.5f);
                foreach (var r in rams) CommandRouter.IssueAttack(em, r.ram, r.target);
                begun = Time.time;
                var struck = new Dictionary<Entity, int>();
                var timer = new Dictionary<Entity, float>();
                for (float until = Time.time + (from.Length == 6 ? 16f : 8.5f); Time.time < until;)
                {
                    foreach (var r in rams)
                    {
                        float t = em.GetComponentData<AttackCooldown>(r.ram).Timer;
                        if (timer.TryGetValue(r.ram, out float before) && t > before + 0.5f) struck[r.ram] = struck.TryGetValue(r.ram, out int n) ? n + 1 : 1;
                        timer[r.ram] = t;
                    }
                    if (pictures.Count > 0 && Time.time - begun > pictures[0])
                    {
                        ScreenCapture.CaptureScreenshot(Path.GetFullPath($"{Dir}/ram{level}_{name.Split(' ')[0]}_{pictures[0] * 10f:F0}.png"));
                        pictures.RemoveAt(0);
                    }
                    yield return null;
                }
                _log.AppendLine($"  level {level}, {name}: " + string.Join("; ", rams.Select(r =>
                    $"{r.side}: {(struck.TryGetValue(r.ram, out int n) ? n + " blows" : "NOTHING")} from {N(TargetGeometry.SurfaceDistXZ(em, Pos(em, r.ram), r.target))} m{(struck.ContainsKey(r.ram) ? "" : Idle(em, r.ram, r.target))}")));
                foreach (var r in rams) { var h = em.GetComponentData<Health>(r.ram); h.Value = 0; em.SetComponentData(r.ram, h); }
                foreach (var p in pieces) if (em.Exists(p)) { var h = em.GetComponentData<Health>(p); h.Value = 0; em.SetComponentData(p, h); }
                yield return new WaitForSeconds(2f);
            }
            _log.AppendLine($"ramwall {level}: done");
        }

        // ── 9, 10: the Cannon ─────────────────────────────────────────────

        static IEnumerator Cannon(EntityManager em, float seconds)
        {
            var cfg = CannonSkillSystem.Cfg;
            foreach (var t in new[] { CannonSkillSystem.ShrapnelTech, CannonSkillSystem.RapidFireTech }) FactionResearchState.Instance.CompleteResearch(Me, t);
            var guns = Spawn(em, "Alanthor_Trebuchet", 1, Me, 0f, 0f);
            var far = Spawn(em, "Alanthor_Spearman", 12, Faction.Red, 0f, 30f);
            foreach (var g in guns) CommandRouter.IssueAttack(em, g, far[0]);
            var was = guns.ToDictionary(g => g, g => em.GetComponentData<CannonSkills>(g));
            var hp = new Dictionary<Entity, int>();
            float t0 = Time.time;
            bool brought = false;
            HoldAt(At(0f, 9f), 34f, 45f);
            var due = new List<(float at, string name)>();
            var taken = new HashSet<string>();
            void Snap(string name, float after) { if (taken.Add(name)) due.Add((Time.time + after, name)); }
            while (Time.time < t0 + seconds)
            {
                var foes = _made.Where(e => em.Exists(e) && em.HasComponent<Health>(e) && Of(em, e) == Faction.Red).ToList();
                foreach (var g in guns)
                {
                    if (!em.Exists(g)) continue;
                    var s = em.GetComponentData<CannonSkills>(g);
                    var o = was[g];
                    if (s.Warning > 0f && o.Warning <= 0f) { _log.AppendLine($"cannon: {N(Time.time - t0)} s, Rapid Fire is announced ({N(s.Warning)} s)"); Snap("warning", 2.5f); }
                    if (s.RapidShots != o.RapidShots) { _log.AppendLine($"cannon: {N(Time.time - t0)} s, rapid round {s.RapidShots}, {s.Rounds} left, back in {N(s.RapidLeft)} s"); Snap("burst", 0.62f); }
                    if (s.ShrapnelShots != o.ShrapnelShots)
                    {
                        int hurt = 0, lost = 0, dead = 0;
                        foreach (var f in foes)
                        {
                            int now = em.GetComponentData<Health>(f).Value;
                            if (!hp.TryGetValue(f, out int before) || now >= before) continue;
                            hurt++; lost += before - now; if (now <= 0) dead++;
                        }
                        Snap("shrapnel", 0.06f); Snap("shrapnel_after", 0.3f);
                        _log.AppendLine($"cannon: {N(Time.time - t0)} s, Shrapnel number {s.ShrapnelShots}: {hurt} units hurt, {lost} health, {dead} dead; back in {N(s.ShrapnelLeft)} s");
                    }
                    was[g] = s;
                }
                for (int i = 0; i < due.Count; i++)
                    if (Time.time >= due[i].at) { ScreenCapture.CaptureScreenshot(Path.GetFullPath($"{Dir}/cannon_{due[i].name}.png")); due.RemoveAt(i); break; }
                hp.Clear();
                foreach (var f in foes) hp[f] = em.GetComponentData<Health>(f).Value;
                if (!brought && Time.time > t0 + 12f)
                {
                    brought = true;                          // a crowd comes close: Shrapnel is for it
                    var near = Spawn(em, "Alanthor_Spearman", 14, Faction.Red, 0f, 13f);
                    foreach (var f in near) hp[f] = em.GetComponentData<Health>(f).Value;
                    foreach (var f in near) CommandRouter.IssueAttack(em, f, guns[0], CommandSource.AI);
                }
                if (brought && foes.Count(f => em.GetComponentData<Health>(f).Value > 0) < 4)
                    foreach (var f in Spawn(em, "Alanthor_Spearman", 12, Faction.Red, 0f, 24f)) CommandRouter.IssueAttack(em, f, guns[0], CommandSource.AI);
                foreach (var g in guns) if (em.Exists(g)) { var h = em.GetComponentData<Health>(g); h.Value = h.Max; em.SetComponentData(g, h); }
                yield return null;
            }
            _log.AppendLine($"cannon: asked for {cfg.shrapnelCooldown} s and {cfg.rapidCooldown} s between them, {cfg.rapidRounds} rounds {cfg.rapidInterval} s apart after {cfg.rapidWarning} s");
        }

        // ── 4: the Vault in the rate shown ────────────────────────────────

        static IEnumerator Vault(EntityManager em, float seconds)
        {
            var vault = Named(em, "VaultOfAlmierra", Me).FirstOrDefault();
            if (vault == Entity.Null) { _log.AppendLine("vault: none"); yield break; }
            FactionEconomy.Add(em, Me, Cost.Of(iron: 20000, veilstone: 20000));
            var before = TerritoryIncomeSystem.FactionIncomeForDisplay(em, Me);
            int level = VaultBars.LevelOf(em, vault), cap = VaultBars.CapacityOf(0, level);
            CommandRouter.IssueVaultTransfer(em, vault, 2, cap, true);
            yield return new WaitForSeconds(3f);
            var s = em.GetComponentData<VaultStorage>(vault);
            var shown = TerritoryIncomeSystem.FactionIncomeForDisplay(em, Me);
            FactionEconomy.TryGetResources(em, Me, out var r0);
            float t0 = Time.time;
            yield return new WaitForSeconds(seconds);
            FactionEconomy.TryGetResources(em, Me, out var r1);
            float minutes = (Time.time - t0) / 60f;
            _log.AppendLine($"vault: level {level}, bar 1 holds {s.Fill0} of {cap}, pays {VaultBars.IncomeOf(0, level)} iron a minute; iron from buildings shown {N(before.Buildings.Iron)} before, {N(shown.Buildings.Iron)} after; "
                + $"whole iron rate shown {N(shown.Net.Iron)} a minute, the bank got {N((r1.Iron - r0.Iron) / minutes)} a minute over {N(minutes)} minutes");
        }

        /// <summary>What the top bar says comes in a minute against what the bank gets.</summary>
        static IEnumerator Income(EntityManager em, float seconds)
        {
            var shown = TerritoryIncomeSystem.FactionIncomeForDisplay(em, Me);
            FactionEconomy.TryGetResources(em, Me, out var r0);
            float t0 = Time.time;
            yield return new WaitForSeconds(seconds);
            FactionEconomy.TryGetResources(em, Me, out var r1);
            float minutes = (Time.time - t0) / 60f;
            _log.AppendLine($"income over {N(minutes)} minutes, shown / got a minute: supplies {N(shown.Net.Supplies)} / {N((r1.Supplies - r0.Supplies) / minutes)}, "
                + $"iron {N(shown.Net.Iron)} / {N((r1.Iron - r0.Iron) / minutes)}, veilstone {N(shown.Net.Veilstone)} / {N((r1.Veilstone - r0.Veilstone) / minutes)}");
        }

        // ── 5, 6: religion points ─────────────────────────────────────────

        static IEnumerator Faith(EntityManager em)
        {
            var c = FactionReligionPointsHelper.Cfg;
            FactionEconomy.TryGetBank(em, Me, out var bank);
            int Banked() { var rp = em.GetComponentData<FactionReligionPoints>(bank); int all = rp.Pts; for (int i = 0; i < rp.KillRp; i++) all += FactionReligionPointsHelper.PtsForNext(i); return all; }
            SectAdoptionState State() => em.GetComponentData<SectAdoptionState>(bank);
            string Sects() => string.Join(" ", Enumerable.Range(0, SectConfig.SectCount).Select(i => (i, s: State().Get(i))).Where(x => x.s.IsAdopted).Select(x => $"{SectConfig.IdAt(x.i)} at {x.s.Progress}"));

            int p0 = Banked();
            var mine = Spawn(em, "Alanthor_Swordsman", 8, Me, 0f, 0f);
            var foes = Spawn(em, "Alanthor_Spearman", 4, Faction.Red, 0f, 5f);
            foreach (var f in foes) { var h = em.GetComponentData<Health>(f); h.Value = 5; em.SetComponentData(f, h); }
            for (int i = 0; i < mine.Count; i++) CommandRouter.IssueAttack(em, mine[i], foes[i % foes.Count]);
            for (float until = Time.time + 20f; Time.time < until && foes.Any(f => em.Exists(f) && em.HasComponent<Health>(f) && em.GetComponentData<Health>(f).Value > 0);) yield return null;
            yield return new WaitForSeconds(1.5f);
            _log.AppendLine($"faith: four enemy soldiers killed gave {Banked() - p0} kill points (the asset says {c.ptsEnemyUnit} each; it was 1)");

            _log.AppendLine($"faith: sects before: '{Sects()}', held back {State().PendingUnits}");
            FactionReligionPointsHelper.Grant(em, Me, 5);
            yield return null;
            _log.AppendLine($"faith: 5 points earned with no sect to take them: held back {State().PendingUnits} (= {State().PendingUnits / (float)SectProgression.UnitsPerPoint:0.##} points)");
            string pick = SectConfig.IdAt(0);
            _log.AppendLine($"faith: {pick} adopted: {SectAdoption.ApplyAdoption(em, Me, pick)}");
            yield return new WaitForSeconds(0.5f);
            _log.AppendLine($"faith: now {Sects()} (UnitsPerPoint {SectProgression.UnitsPerPoint}), held back {State().PendingUnits}");
        }

        // ── 13: the giants use their skills by themselves ─────────────────

        static IEnumerator Giants(EntityManager em, float seconds)
        {
            FactionEconomy.Add(em, Me, Cost.Of(supplies: 20000, iron: 20000, veilstone: 20000));
            if (!GreatRunes.HasForge(em, Me)) _log.AppendLine("giants: Great Forge " + Put(em, "Feraldis_GreatForge", Me, -26f, -8f, 1));
            yield return null;
            var bindings = BoundBindings.Cfg.bindings;
            for (int k = 0; k < GreatUnits.Ids.Length; k++)
            {
                string id = GreatUnits.Ids[k];
                var g = Spawn(em, id, 1, Me, 0f, 0f)[0];
                yield return null;
                var ritual = Rituals.DefOfUnit(id);
                var l = em.GetComponentData<BoundLoadout>(g);
                string relic = ritual.relic;
                var home = em.GetComponentData<GreatUnit>(g);
                home.Home = Home(em);                         // a great unit falls when it has no building
                em.SetComponentData(g, home);
                if (!string.IsNullOrEmpty(relic)) { l.Relic = BoundBindings.IndexOf(relic); em.SetComponentData(g, l); }
                // In each slot a rune that is cast, another one for each giant.
                var worn = new List<string>();
                for (int slot = 0; slot < 3; slot++)
                {
                    var fit = bindings.Where(b => GreatRunes.IsRuneOf(b, slot) && GreatRunes.Castable(b)).ToList();
                    if (fit.Count == 0) continue;
                    var b1 = fit[k % fit.Count];
                    string no = GreatRunes.RefuseFit(em, g, slot, BoundBindings.IndexOf(b1.id));
                    if (no == null) GreatRunes.Fit(em, g, slot, BoundBindings.IndexOf(b1.id));
                    worn.Add(b1.displayName + (no == null ? "" : " (REFUSED: " + no + ")"));
                }
                var glow = em.GetComponentData<BoundGlow>(g); glow.Value = glow.Max; em.SetComponentData(g, glow);
                var foes = Spawn(em, "Alanthor_Spearman", 12, Faction.Red, 0f, 11f);
                foreach (var f in foes) { var h = em.GetComponentData<Health>(f); h.Max *= 6; h.Value = h.Max; em.SetComponentData(f, h); CommandRouter.IssueAttack(em, f, g, CommandSource.AI); }
                CommandRouter.IssueAttack(em, g, foes[0]);

                var cast = new List<string>();
                float relicWas = 0f; var wasCool = new float[3]; int trouble = 0;
                float t0 = Time.time, picture = -1f;
                HoldAt(At(0f, 6f), 34f, 45f);
                while (Time.time < t0 + seconds && em.Exists(g) && em.GetComponentData<Health>(g).Value > 0)
                {
                    var tm = em.GetComponentData<BoundTimers>(g);
                    var rs = em.GetComponentData<RuneState>(g);
                    l = em.GetComponentData<BoundLoadout>(g);
                    if (tm.RelicCooldown > relicWas + 0.5f) cast.Add($"{BoundBindings.Get(l.Relic)?.displayName} at {N(Time.time - t0)}");
                    relicWas = tm.RelicCooldown;
                    for (int i = 0; i < 3; i++)
                    {
                        if (rs.Cool(i) > wasCool[i] + 0.5f) cast.Add($"{BoundBindings.Get(BoundBindings.In(l, GreatRunes.Slots[i]))?.displayName} at {N(Time.time - t0)}");
                        wasCool[i] = rs.Cool(i);
                    }
                    if (picture < 0f && cast.Count > 0) picture = Time.time + 0.35f;
                    if (picture > 0f && Time.time > picture) { picture = float.MaxValue; ScreenCapture.CaptureScreenshot(Path.GetFullPath($"{Dir}/giant_{k + 1}.png")); }
                    // Two runes wait for trouble: a wound, then a store of Glow run low.
                    if (trouble == 0 && Time.time > t0 + seconds * 0.4f) { trouble = 1; var h = em.GetComponentData<Health>(g); h.Value = h.Max * 35 / 100; em.SetComponentData(g, h); }
                    if (trouble == 1 && Time.time > t0 + seconds * 0.7f) { trouble = 2; glow = em.GetComponentData<BoundGlow>(g); glow.Value = glow.Max * 0.15f; em.SetComponentData(g, glow); }
                    yield return null;
                }
                bool lives = em.Exists(g) && em.GetComponentData<Health>(g).Value > 0;
                _log.AppendLine($"giants: {id}, wears '{relic}' and {string.Join(", ", worn)}: cast by itself {(cast.Count == 0 ? "NOTHING" : string.Join("; ", cast))}; "
                    + (lives ? $"health {em.GetComponentData<Health>(g).Value} of {em.GetComponentData<Health>(g).Max}, glow {em.GetComponentData<BoundGlow>(g).Value:0}" : "it fell"));
                foreach (var e in _made) if (em.Exists(e) && em.HasComponent<Health>(e)) { var h = em.GetComponentData<Health>(e); h.Value = 0; em.SetComponentData(e, h); }
                _made.Clear();
                yield return new WaitForSeconds(2f);
            }
        }

        // ── 2, 3: what is seen against what is clicked ────────────────────

        static IEnumerator Picks(EntityManager em, string name)
        {
            float pace = Time.timeScale;
            Time.timeScale = 0f;                              // nothing may move between the picture and the clicks
            yield return null;
            yield return new WaitForEndOfFrame();
            Physics.SyncTransforms();
            var cam = Cam;
            int w = Screen.width, h = Screen.height;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear, 1);
            var shader = Shader.Find("Hidden/TWB/Editor/Flat Id");
            var things = new List<Entity>();
            var made = new List<Material>();
            var cmd = new CommandBuffer();
            cmd.SetRenderTarget(rt);
            cmd.ClearRenderTarget(true, true, Color.clear);
            cmd.SetViewProjectionMatrices(cam.worldToCameraMatrix, cam.projectionMatrix);
            foreach (var link in Object.FindObjectsByType<EntityReference>(FindObjectsSortMode.None))
            {
                if (!em.Exists(link.Entity) || things.Contains(link.Entity)) continue;
                var v = cam.WorldToViewportPoint(link.transform.position);
                if (v.z < 0f || v.x < -0.3f || v.x > 1.3f || v.y < -0.3f || v.y > 1.3f) continue;
                things.Add(link.Entity);
                var m = new Material(shader);
                m.SetVector("_Id", new Vector4(things.Count % 256 / 255f, things.Count / 256 / 255f, 0f, 1f));
                made.Add(m);
                foreach (var r in link.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || !(r is MeshRenderer || r is SkinnedMeshRenderer) || r.sharedMaterials.Length == 0) continue;
                    if (r.sharedMaterial != null && r.sharedMaterial.renderQueue > 2600) continue;       // light, rings and smoke are nothing to click on
                    int parts = r is SkinnedMeshRenderer sk ? (sk.sharedMesh != null ? sk.sharedMesh.subMeshCount : 0)
                        : r.GetComponent<MeshFilter>() is { sharedMesh: { } mesh } ? mesh.subMeshCount : 0;
                    for (int i = 0; i < parts; i++) cmd.DrawRenderer(r, m, i, 0);
                }
            }
            Graphics.ExecuteCommandBuffer(cmd);
            cmd.Release();
            var was = RenderTexture.active;
            RenderTexture.active = rt;
            var seen = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            seen.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            seen.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes($"{Dir}/{name}_seen.png", seen.EncodeToPNG());
            var px = seen.GetPixels32();
            int IdAt(int x, int y) { if (x < 0 || y < 0 || x >= w || y >= h) return 0; var c = px[y * w + x]; return c.a < 128 ? 0 : c.r + c.g * 256; }

            string Kind(Entity e)
            {
                if (e == Entity.Null) return "ground";
                bool own = em.HasComponent<FactionTag>(e) && Of(em, e) == Me;
                return em.HasComponent<BuildingTag>(e) ? (own ? "own building" : "enemy building") : em.HasComponent<UnitTag>(e) ? (own ? "own unit" : "enemy unit") : "node or other";
            }
            bool SkipOwn(Entity e) => em.HasComponent<UnitTag>(e) && !em.HasComponent<BuildingTag>(e) && em.HasComponent<FactionTag>(e) && !global::Alliances.AreHostile(Me, Of(em, e));

            var table = new SortedDictionary<string, SortedDictionary<string, int>>();
            var order = new SortedDictionary<string, SortedDictionary<string, int>>();
            var stray = new SortedDictionary<string, List<float>>();
            var stray2 = new Dictionary<string, (float far, string what)>();
            var marks = new Texture2D(w, h, TextureFormat.RGB24, false);
            var paint = px.Select(c => c.a < 128 ? new Color32(40, 60, 40, 255) : new Color32(120, 120, 130, 255)).ToArray();
            const int step = 5;
            float t = Time.realtimeSinceStartup;
            for (int y = step; y < h; y += step)
            {
                for (int x = step; x < w; x += step)
                {
                    int id = IdAt(x, y);
                    var what = id == 0 ? Entity.Null : things[id - 1];
                    var at = new Vector3(x + 0.5f, y + 0.5f, 0f);
                    var pick = ScreenPick.EntityAt(at, ~0, em, null);
                    string a = Kind(what), b = pick == what ? "itself" : Kind(pick);
                    if (what == Entity.Null) b = Kind(pick);
                    if (!table.TryGetValue(a, out var row)) table[a] = row = new SortedDictionary<string, int>();
                    row.TryGetValue(b, out int n); row[b] = n + 1;

                    var target = ScreenPick.EntityAt(at, ~0, em, SkipOwn);
                    string c = target == what && what != Entity.Null ? "itself" : Kind(target);
                    if (!order.TryGetValue(a, out row)) order[a] = row = new SortedDictionary<string, int>();
                    row.TryGetValue(c, out n); row[c] = n + 1;

                    if (what == Entity.Null && pick != Entity.Null)
                    {
                        // How far from the thing itself does it still take the click?
                        int index = things.IndexOf(pick) + 1;
                        float near = 999f;
                        for (int dy = -60; dy <= 60; dy += 3)
                            for (int dx = -60; dx <= 60; dx += 3)
                                if (IdAt(x + dx, y + dy) == index) near = Mathf.Min(near, Mathf.Sqrt(dx * dx + dy * dy));
                        string k = Kind(pick);
                        if (!stray.TryGetValue(k, out var list)) stray[k] = list = new List<float>();
                        list.Add(near);
                        if (!stray2.TryGetValue(k, out var worst) || near > worst.far) stray2[k] = (near, $"{Id(em, pick) ?? "node"} at {x},{y}");
                        paint[y * w + x] = near > 14f ? new Color32(255, 40, 40, 255) : new Color32(255, 200, 40, 255);
                    }
                    else if (what != Entity.Null) paint[y * w + x] = pick == what ? new Color32(60, 220, 90, 255) : pick == Entity.Null ? new Color32(80, 120, 255, 255) : new Color32(255, 0, 255, 255);
                }
                if (Time.realtimeSinceStartup - t > 0.1f) { yield return null; t = Time.realtimeSinceStartup; }
            }
            marks.SetPixels32(paint); marks.Apply();
            File.WriteAllBytes($"{Dir}/{name}_picks.png", marks.EncodeToPNG());
            Object.DestroyImmediate(marks); Object.DestroyImmediate(seen);
            Time.timeScale = pace;
            foreach (var m in made) Object.DestroyImmediate(m);

            _log.AppendLine($"picks {name}: {things.Count} things on {w} x {h}, a point every {step}");
            foreach (var row in table)
            {
                int all = row.Value.Values.Sum();
                _log.AppendLine($"  seen {row.Key,-15} {all,6} points: a click finds " + string.Join(", ", row.Value.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100f * x.Value / all:0.0} %")));
            }
            foreach (var row in order)
            {
                if (row.Key != "own unit" && row.Key != "enemy unit") continue;
                int all = row.Value.Values.Sum();
                _log.AppendLine($"  an army's order on {row.Key,-12}: finds " + string.Join(", ", row.Value.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {100f * x.Value / all:0.0} %")));
            }
            foreach (var s in stray)
                _log.AppendLine($"  beside {s.Key,-15}: {s.Value.Count} points of bare ground take it, {s.Value.Count(v => v <= 6f)} within 6 pixels, {s.Value.Count(v => v <= 14f)} within 14, {s.Value.Count(v => v > 14f)} farther, the farthest {stray2[s.Key].far:0} ({stray2[s.Key].what})");
        }
    }
}
