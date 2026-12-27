// PaintedBuildingFilm.cs
// EDITOR-ONLY: films the painted buildings in a real match (docs/Design/
// Art_Direction.md § 6.8), to check how they stand, go up, break and fall. Works
// the way LedgerFilm does, from play mode:
//
//   Launch  a match on the film's map: fog and curse off (unless the film wants them), one idle AI far away.
//   Run     plays the shot list in Temp/painted-film/film.json, saves the frames
//           as JPG, one folder a shot, writes done.txt, and leaves play mode.
//
// A match this tool has launched never stays on: one that does not get going, or
// takes longer than the film may (limit), is left as well, and done.txt says so.
// What the console says meanwhile is in log.txt.
//
// An actor is put on the map by an event:
//   "0 building Barracks 10 20 Blue"      a real building, made by BuildingFactory
//   "0 put al3 10 20 180 Red"             any painted state, with a bare entity behind it that has nothing but health
//   "0 site 1 12"                         actor 1 is a building site now, and its work takes 12 seconds
//   "3 pause 1", "6 work 1 8"             its workers leave; they are back, and need 8 seconds for the rest
//   "0 build 1 12"                        actor 1, a real building, is a site the game itself finishes in 12 seconds, with all that
//                                         comes of it: a landmark ages its side up
//   "3 hurt 1 0.4"                        actor 1 has that share of its health
//   "9 fall 1", "12 remove 1"
//   "4 path 1 2"                          actor 1, a ritual building of Feraldis, follows its second path (0: none)
//   "0 own Fortress Red"                  the first building of that id that side has: it is on the map already
//   "5 level Fortress 2 Red"              every building of that ladder that side has is of this level now
//   "0 units Swordsman 30 5 6 Red"        six of them, in a row
//   "0 wall -20 5 20 5 4 Blue"            a palisade from here to there, 4 m off the straight line half way; three actors: its
//                                         first hub, its last, its segment
//   "0 raise 0 1 2 9"                     hubs 0 and 1 and segment 2 of it are being built, each piece in 9 seconds
//   "3 cell 2 5"                          the fifth cell of segment 2 is an actor of its own now
//   "4 gate 2 5"                          a gate goes in there at once: an actor too
//   "4 convert 2 5 8"                     the player has a gate put in there, and that takes 8 seconds: an actor too
//   "0 plan Barracks 10 20 Blue"          a building that is only wished for yet
//   "0 on Supplies GatherersHut 9 20 Blue"  a real building on the node of that kind nearest to there (Supplies, Iron, Veilstone)
//   "4 spend 1 Iron"                      nothing is left in the node under actor 1: the next income tick takes it away
//   "0 turn 1 30"                         actor 1, put there this moment, stands turned by so many degrees
//   "0 grown 0.4"                         every Farm's field shows this growth (0 .. 1); "0 grown live": its own again
// Actors are counted from 0 in the order they were put. Stone walls, the men on them and their machines: PaintedBuildingFilm.Walls.cs.
// The wards of the Litharchs: PaintedBuildingFilm.Wards.cs.
// Several films by one click: PaintedBuildingFilm.List.cs.
//
// Camera keys: t, x, z of what it looks at, metres over the ground there, yaw, pitch, distance, field of view.

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TheWaningBorder.CameraRig;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Entities;
using TheWaningBorder.Rendering;
using TheWaningBorder.UI.Menus;
using TheWaningBorder.World.Terrain;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static partial class PaintedBuildingFilm
    {
        private const string Dir = "Temp/painted-film";

        /// <summary>What the Editor holds: when it grows from shot to shot, something is not given back.</summary>
        private static string InMemory()
        {
            var all = new Counters { Size = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Counters>() };
            string own = Application.platform == RuntimePlatform.WindowsEditor && GetProcessMemoryInfo(new System.IntPtr(-1), ref all, all.Size) ? $"{(long)all.Committed >> 20} MB in all, " : "";
            return $"{own}{UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20} MB the engine's, {UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() >> 20} MB the scripts', "
                   + $"{UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB of the graphics card, {Resources.FindObjectsOfTypeAll<Material>().Length} materials, "
                   + $"{Resources.FindObjectsOfTypeAll<Mesh>().Length} meshes, {Resources.FindObjectsOfTypeAll<Texture>().Length} textures";
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct Counters
        {
            public uint Size, Faults;
            public System.UIntPtr PeakSet, Set, PeakPaged, Paged, PeakUnpaged, Unpaged, Committed, PeakCommitted;
        }

        [System.Runtime.InteropServices.DllImport("psapi.dll", SetLastError = true)]
        private static extern bool GetProcessMemoryInfo(System.IntPtr process, ref Counters counters, uint size);

        private const string Menu = "Waning Border/Art/Painted Buildings/Film: ";

#pragma warning disable 0649   // filled by JsonUtility
        [System.Serializable]
        private class Film
        {
            public string map = "YielLymwerra";
            /// <summary>A ScenarioType by name, instead of a match on a map.</summary>
            public string scenario;
            /// <summary>SkirmishStartAge and Cultures, by number; the culture of each side when it is not the same for all.</summary>
            public int age, culture;
            public int[] cultures;
            public int width = 1280, height = 720, fps = 30, quality = 92;
            public bool fog;
            /// <summary>The curse is in the match: its nodes, its ground, its waves.</summary>
            public bool curse;
            /// <summary>Seconds, by the clock on the wall, the film may take. Then play mode is left, whatever it is doing.</summary>
            public float limit = 200f;
            /// <summary>LobbyAIDifficulty of the other side, by name.</summary>
            public string ai = "Easy";
            public Shot[] shots;
        }

        [System.Serializable]
        private class Shot
        {
            public string name;
            public float seconds = 4f;
            /// <summary>Played before the first frame is kept, at negative times. Events of that time happen then.</summary>
            public float warm = 1f;
            /// <summary>Keep every n-th frame.</summary>
            public int every = 1;
            public string[] events;
            public float[] camera;
            /// <summary>The actor the camera's x and z are counted from; -1: from the same place as those of the events.</summary>
            public int on = -1;
            /// <summary>The side whose Fortress everything is counted from. None: the middle of the map.</summary>
            public string at;
        }
#pragma warning restore 0649

        private sealed class Actor
        {
            public Entity Entity;
            public GameObject View;                     // of a "put" one; the game keeps the view of a real one
            public PaintedBuilding Painted;
            public bool Site;
            public float Done, Rate;                    // of the work, and how much of it is done each second
            public Vector3 Last;                        // where it stood
        }

        private const double LoadsWithin = 100.0;       // seconds from Launch to Run
        private static double _leaveAt;
        private static bool _running;
        private static StringBuilder _log;
        private static readonly List<string> _errors = new List<string>();
        private static readonly List<Actor> _actors = new List<Actor>();

        private static Film Read() => JsonUtility.FromJson<Film>(File.ReadAllText(Dir + "/film.json"));

        [MenuItem(Menu + "Launch")]
        public static void Launch()
        {
            Directory.CreateDirectory(Dir);
            if (!EditorApplication.isPlaying) { File.WriteAllText(Dir + "/launch.txt", "not playing"); return; }
            var film = Read();
            _log = new StringBuilder();
            _errors.Clear();
            File.WriteAllText(Dir + "/log.txt", "");
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            KeepGoing(LoadsWithin);
            TheWaningBorder.Core.Replay.ReplayRecorder.Suppressed = true;   // a film must not push out a real replay
            if (!string.IsNullOrEmpty(film.scenario))
            {
                string scene = ScenarioCatalog.Prepare((ScenarioType)System.Enum.Parse(typeof(ScenarioType), film.scenario));
                File.WriteAllText(Dir + "/launch.txt", "launching " + scene);
                LoadingScreen.Show(scene);
                return;
            }
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 2;
            LobbyConfig.SetupSinglePlayer(2);
            LobbyConfig.Slots[0].Type = SlotType.Human;
            LobbyConfig.Slots[0].TeamIndex = global::Alliances.NoTeam;
            LobbyConfig.Slots[0].StartIndex = 0;
            LobbyConfig.Slots[1].Type = SlotType.AI;
            LobbyConfig.Slots[1].AIDifficulty = System.Enum.TryParse<LobbyAIDifficulty>(film.ai, true, out var ai) ? ai : LobbyAIDifficulty.Easy;
            LobbyConfig.Slots[1].TeamIndex = global::Alliances.NoTeam;
            LobbyConfig.Slots[1].StartIndex = 1;
            GameSettings.SelectedMapScene = film.map;
            GameSettings.SpawnSeed = 20261225;
            GameSettings.FogOfWarEnabled = film.fog;
            GameSettings.BorderEnabled = film.curse;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            GameSettings.StartAge = (SkirmishStartAge)film.age;
            GameSettings.PerFactionStartCulture = film.cultures != null && film.cultures.Length > 0;
            GameSettings.StartCulture = (byte)film.culture;
            for (int i = 0; GameSettings.PerFactionStartCulture && i < film.cultures.Length; i++) GameSettings.FactionStartCulture[i] = (byte)film.cultures[i];
            LobbyConfig.ApplyColorSelections();
            File.WriteAllText(Dir + "/launch.txt", "launching " + film.map);
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        [MenuItem(Menu + "Run")]
        public static void Run()
        {
            if (_running && EditorApplication.isPlaying) return;            // asked twice
            Directory.CreateDirectory(Dir);
            _log = new StringBuilder();
            if (_errors.Count > 0) _log.AppendLine($"{_errors.Count} error(s) while the match was loading");
            var rig = UnityEngine.Object.FindFirstObjectByType<CameraController>();
            if (!EditorApplication.isPlaying || rig == null) { Finish("FAILED: needs a running match"); return; }
            var film = Read();
            _running = true;
            KeepGoing(film.limit);
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            rig.StartCoroutine(Guard(Play(rig, film)));
        }

        /// <summary>The console's Error Pause must not stop a film half way, play mode and all: errors are counted instead. And nothing
        /// may keep it from ending.</summary>
        private static void KeepGoing(double seconds)
        {
            _leaveAt = EditorApplication.timeSinceStartup + seconds;
            EditorApplication.update -= Watch;
            EditorApplication.update += Watch;
        }

        private static void Watch()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Watch; return; }
            if (EditorApplication.isPaused) EditorApplication.isPaused = false;
            if (EditorApplication.timeSinceStartup < _leaveAt) return;
            EditorApplication.update -= Watch;
            _running = false;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            Finish($"FAILED: took too long. Scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}, frame {Time.frameCount}, loading screen {(LoadingScreen.IsVisible ? "up" : "gone")}, " +
                   $"compiling {EditorApplication.isCompiling}, importing {EditorApplication.isUpdating}");
            EditorApplication.isPlaying = false;
        }

        /// <summary>What stands where, to place a shot by.</summary>
        private static void Survey()
        {
            var lines = new List<string>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<TheWaningBorder.Core.EntityReference>(FindObjectsSortMode.None))
                lines.Add($"{r.name} at {r.transform.position:F1} facing {r.transform.eulerAngles.y:F0}{(r.GetComponent<PaintedBuilding>() != null ? " painted" : "")}");
            lines.Sort();
            File.WriteAllLines(Dir + "/survey.txt", lines);
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            if (_errors.Count < 40) File.AppendAllText(Dir + "/log.txt", $"{System.DateTime.Now:HH:mm:ss} {type}: {message}\n");
            if (_errors.Count >= 40) return;
            _errors.Add(type + ": " + message + "\n    " + (stack ?? "").Replace("\n", "\n    "));
        }

        private static void Finish(string how)
        {
            Application.logMessageReceived -= OnLog;
            _log.AppendLine(how);
            if (_errors.Count > 0) _log.AppendLine($"{_errors.Count} error(s) in the console:").AppendLine(string.Join("\n", _errors));
            File.WriteAllText(Dir + "/done.txt", _log.ToString());
            Debug.Log("[PaintedBuildingFilm] " + how);
        }

        /// <summary>A coroutine that throws just stops: say so, put the clock back, and leave play mode either way.</summary>
        private static IEnumerator Guard(IEnumerator inner)
        {
            string how = "done";
            var stack = new Stack<IEnumerator>();
            stack.Push(inner);
            while (stack.Count > 0)
            {
                bool more;
                try { more = stack.Peek().MoveNext(); }
                catch (System.Exception e) { how = "FAILED " + e; break; }
                if (!more) { stack.Pop(); continue; }
                if (stack.Peek().Current is IEnumerator nested) { stack.Push(nested); continue; }
                yield return stack.Peek().Current;
            }
            foreach (var left in stack) (left as System.IDisposable)?.Dispose();   // runs their finally blocks
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            _running = false;
            Finish(how);
            EditorApplication.isPlaying = false;
        }

        private static IEnumerator Play(CameraController rig, Film film)
        {
            for (double until = Time.realtimeSinceStartupAsDouble + 60.0; LoadingScreen.IsVisible && Time.realtimeSinceStartupAsDouble < until;) yield return null;
            Survey();
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var cam = TheWaningBorder.Core.PresentationState.GameplayCamera;
            float homeFov = cam.fieldOfView;
            int vsync = QualitySettings.vSyncCount;
            bool async = ShaderUtil.allowAsyncCompilation;
            var rt = new RenderTexture(film.width, film.height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(film.width, film.height, TextureFormat.RGB24, false);
            QualitySettings.vSyncCount = 0;
            ShaderUtil.allowAsyncCompilation = false;   // no stand-in shader in a kept frame
            Time.captureFramerate = film.fps;
            rig.enabled = false;
            foreach (var hover in UnityEngine.Object.FindObjectsByType<TheWaningBorder.UI.World.HoverTint>(FindObjectsSortMode.None)) hover.enabled = false;
            ProportionVideoProbe.HideUi();
            foreach (var t in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None)) t.gameObject.SetActive(false);
            try
            {
                foreach (var shot in film.shots) yield return Take(em, cam, film, shot, rt, tex);
            }
            finally
            {
                rig.enabled = true;
                cam.fieldOfView = homeFov;
                QualitySettings.vSyncCount = vsync;
                ShaderUtil.allowAsyncCompilation = async;
                rt.Release();
                UnityEngine.Object.Destroy(rt);
                UnityEngine.Object.Destroy(tex);
            }
        }

        private static IEnumerator Take(EntityManager em, Camera cam, Film film, Shot shot, RenderTexture rt, Texture2D tex)
        {
            string dir = Path.Combine(Dir, shot.name);
            Directory.CreateDirectory(dir);
            foreach (string old in Directory.GetFiles(dir, "f_*.jpg")) File.Delete(old);
            ForgetWalls(em);
            foreach (var a in _actors) Remove(em, a);
            _actors.Clear();
            _from = string.IsNullOrEmpty(shot.at) ? Vector3.zero : (Vector3)em.GetComponentData<LocalTransform>(Own(em, "Fortress", Side(shot.at))).Position;
            foreach (var left in UnityEngine.Object.FindObjectsByType<PaintedRemains>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(left.gameObject);
            yield return null;

            float step = 1f / film.fps, slowest = 0f;
            int warm = Mathf.RoundToInt(shot.warm * film.fps), total = Mathf.RoundToInt(shot.seconds * film.fps), kept = 0, next = 0;
            double spent = 0;
            var eof = new WaitForEndOfFrame();
            for (int f = -warm; f < total; f++)
            {
                float t = f * step;
                for (; shot.events != null && next < shot.events.Length && t >= F(shot.events[next].Split(' ')[0]) - 1e-4f; next++)
                {
                    var order = shot.events[next].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (!DoWall(em, cam, order) && !DoWard(em, order)) Do(em, order);
                }
                foreach (var a in _actors) { a.Last = Where(em, a); Work(em, a, step); }
                double before = Time.realtimeSinceStartupAsDouble;
                yield return null;
                float took = (float)(Time.realtimeSinceStartupAsDouble - before);
                if (f > 0) { spent += took; slowest = Mathf.Max(slowest, took); }
                Aim(cam, shot.camera, t, shot.on >= 0 && shot.on < _actors.Count ? Where(em, _actors[shot.on]) : _from);
                yield return eof;
                if ((f < 0 || f % shot.every != 0) && f != -1) continue;    // one frame before the first, for the shaders
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                if (f < 0) continue;
                var active = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, film.width, film.height), 0, 0);
                tex.Apply();
                RenderTexture.active = active;
                File.WriteAllBytes($"{dir}/f_{f:D4}.jpg", tex.EncodeToJPG(film.quality));
                kept++;
            }
            _log.AppendLine($"{shot.name}: {kept} frames, {spent / Mathf.Max(1, total - 1) * 1000.0:F1} ms a frame, slowest {slowest * 1000f:F0} ms, {_errors.Count} error(s) so far; {InMemory()}");
            File.WriteAllText(Dir + "/progress.txt", _log.ToString());
        }

        // ── the actors ────────────────────────────────────────────────────

        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        private static Vector3 _from;                   // what the shot's places are counted from
        private static float3 Ground(float x, float z) => new float3(x, TerrainUtility.GetHeight(x, z), z);
        private static float3 Place(string x, string z) => Ground(_from.x + F(x), _from.z + F(z));
        private static Faction Side(string name) => System.Enum.TryParse<Faction>(name, true, out var f) ? f : Faction.Blue;

        private static void Do(EntityManager em, string[] a)
        {
            Actor Who() => _actors[int.Parse(a[2])];
            switch (a[1])
            {
                case "building":
                    _actors.Add(new Actor { Entity = TheWaningBorder.Entities.BuildingFactory.Create(em, a[2], Place(a[3], a[4]), Side(a.Length > 5 ? a[5] : "Blue")) });
                    break;
                case "put": _actors.Add(Put(em, a[2], _from.x + F(a[3]), _from.z + F(a[4]), F(a[5]), Side(a.Length > 6 ? a[6] : "Blue"))); break;
                case "site":
                {
                    var who = Who();
                    who.Site = true;
                    who.Done = 0f;
                    who.Rate = 1f / F(a[3]);
                    em.AddComponentData(who.Entity, new UnderConstruction { Progress = 0f, Total = 1f });
                    who.Painted?.Work(0f);
                    break;
                }
                case "build":
                    em.AddComponentData(Who().Entity, new UnderConstruction { Progress = 0f, Total = F(a[3]) });
                    em.AddComponent<AutoConstructTag>(Who().Entity);
                    em.SetComponentData(Who().Entity, new Health { Value = 1, Max = em.GetComponentData<Health>(Who().Entity).Max });
                    break;
                case "pause": Who().Rate = 0f; break;
                case "work": Who().Rate = (1f - Who().Done) / F(a[3]); break;
                case "hurt": Health(em, Who(), F(a[3])); break;
                case "fall":
                    Health(em, Who(), 0f);
                    if (Who().Painted != null) em.AddComponentData(Who().Entity, new BuildingCollapseState { Timer = 2f });
                    break;
                case "remove": Remove(em, Who()); break;
                case "path":
                    em.AddComponentData(Who().Entity, new RitualHall { Path = byte.Parse(a[3]), Rank = 1 });
                    break;
                case "own": _actors.Add(new Actor { Entity = Own(em, a[2], Side(a[3])) }); break;
                case "level": TheWaningBorder.Buildings.FactionBuildingLevels.ApplyToAll(em, Side(a[4]), a[2], byte.Parse(a[3])); break;
                case "units":
                    for (int i = 0; i < int.Parse(a[5]); i++) TheWaningBorder.Entities.UnitFactory.Create(em, a[2], Ground(_from.x + F(a[3]) + i * 1.6f, _from.z + F(a[4])), Side(a[6]));
                    break;
                case "wall":
                {
                    float3 from = Place(a[2], a[3]), to = Place(a[4], a[5]), across = math.normalize(new float3(from.z - to.z, 0f, to.x - from.x));
                    var line = new List<float3>();
                    for (int i = 0; i <= 24; i++)
                    {
                        float t = i / 24f;
                        float3 p = math.lerp(from, to, t) + across * (F(a[6]) * 4f * t * (1f - t));
                        line.Add(Ground(p.x, p.z));
                    }
                    Entity one = AlanthorWall.CreatePalisadeHub(em, from, Side(a[7])), other = AlanthorWall.CreatePalisadeHub(em, to, Side(a[7]));
                    foreach (var e in new[] { one, other, AlanthorWall.CreateSegmentAlong(em, one, other, line, Side(a[7])) }) _actors.Add(new Actor { Entity = e });
                    break;
                }
                case "raise":
                {
                    var order = new List<Entity> { _actors[int.Parse(a[2])].Entity };
                    AlanthorWall.AppendCells(em, _actors[int.Parse(a[4])].Entity, order);
                    order.Add(_actors[int.Parse(a[3])].Entity);
                    foreach (var e in order)
                    {
                        em.AddComponentData(e, new UnderConstruction { Progress = 0f, Total = F(a[5]) });
                        em.AddComponent<AutoConstructTag>(e);
                        em.SetComponentData(e, new Health { Value = 1, Max = em.GetComponentData<Health>(e).Max });
                    }
                    AlanthorWall.ChainConstruction(em, order);
                    break;
                }
                case "convert":
                    _actors.Add(new Actor { Entity = Cells(em, Who())[int.Parse(a[3])] });      // the gate, once it is one
                    em.AddComponentData(Who().Entity, new WallSegmentUpgradeState { UpgradeType = 2, FocusInstance = Cells(em, Who())[int.Parse(a[3])], Total = F(a[4]), Remaining = F(a[4]) });
                    break;
                case "plan": _actors.Add(new Actor { Entity = PlannedBuildings.Create(em, a[2], Place(a[3], a[4]), Side(a[5]), 0f, default, 0) }); break;
                case "on": _actors.Add(new Actor { Entity = TheWaningBorder.Entities.BuildingFactory.Create(em, a[3], em.GetComponentData<LocalTransform>(Node(em, a[2], Place(a[4], a[5]))).Position, Side(a[6])) }); break;
                case "spend":
                {
                    var node = Node(em, a[3], Where(em, Who()));
                    var left = em.GetComponentData<NodeReserve>(node);
                    left.Remaining = 0f;
                    em.SetComponentData(node, left);
                    break;
                }
                case "turn":
                {
                    var stands = em.GetComponentData<LocalTransform>(Who().Entity);
                    stands.Rotation = quaternion.RotateY(math.radians(F(a[3])));
                    em.SetComponentData(Who().Entity, stands);
                    break;
                }
                case "grown": FarmCropField.DebugGrowthOverride = a[2] == "live" ? (float?)null : F(a[2]); break;
                case "cell": _actors.Add(new Actor { Entity = Cells(em, Who())[int.Parse(a[3])] }); break;
                case "gate":
                {
                    var cells = Cells(em, Who());
                    int at = int.Parse(a[3]);
                    AlanthorWall.MakeGate(em, cells[at], new List<Entity> { cells[at - 1], cells[at], cells[at + 1] });
                    PresentationSpawnSystem.Instance.ForceRespawnWithTransition(cells[at], true);
                    _actors.Add(new Actor { Entity = cells[at] });
                    break;
                }
                default: throw new System.ArgumentException("no such event: " + a[1]);
            }
        }

        private static List<Entity> Cells(EntityManager em, Actor segment)
        {
            var all = new List<Entity>();
            AlanthorWall.AppendCells(em, segment.Entity, all);
            return all;
        }

        /// <summary>The node of that kind nearest to a place.</summary>
        private static Entity Node(EntityManager em, string kind, float3 near)
        {
            var tag = kind == "Iron" ? ComponentType.ReadOnly<IronMineTag>() : kind == "Veilstone" ? ComponentType.ReadOnly<VeilstoneOutcroppingTag>() : ComponentType.ReadOnly<SupplyNodeTag>();
            using var q = em.CreateEntityQuery(tag, ComponentType.ReadOnly<LocalTransform>());
            using var all = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            var best = Entity.Null;
            float within = float.MaxValue;
            foreach (var e in all)
            {
                float far = math.distancesq(em.GetComponentData<LocalTransform>(e).Position.xz, near.xz);
                if (far < within) { within = far; best = e; }
            }
            if (best == Entity.Null) throw new System.ArgumentException("no node of " + kind + " on this map");
            return best;
        }

        private static Entity Own(EntityManager em, string id, Faction side)
        {
            using var q = em.CreateEntityQuery(typeof(BuildingTag), typeof(FactionTag));
            using var all = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            foreach (var e in all)
                if (em.GetComponentData<FactionTag>(e).Value == side && TheWaningBorder.Entities.BuildingIds.Of(e, em) == id) return e;
            throw new System.ArgumentException($"{side} has no {id}");
        }

        private static void Health(EntityManager em, Actor who, float share)
        {
            var h = em.GetComponentData<Health>(who.Entity);
            h.Value = Mathf.RoundToInt(h.Max * share);
            em.SetComponentData(who.Entity, h);
        }

        private static void Work(EntityManager em, Actor a, float dt)
        {
            if (!a.Site || !em.Exists(a.Entity) || !em.HasComponent<UnderConstruction>(a.Entity) || em.HasComponent<BuildingCollapseState>(a.Entity)) return;
            a.Done = Mathf.Min(1f, a.Done + a.Rate * dt);
            em.SetComponentData(a.Entity, new UnderConstruction { Progress = a.Done, Total = 1f });
            a.Painted?.Work(a.Done);
            if (a.Done < 1f) return;
            em.RemoveComponent<UnderConstruction>(a.Entity);
            a.Painted?.Done();
            a.Site = false;
        }

        /// <summary>A state of a building with a bare entity behind it: the game's own systems do not know it.</summary>
        private static Actor Put(EntityManager em, string id, float x, float z, float yaw, Faction side)
        {
            GameObject prefab = null;
            foreach (string guid in AssetDatabase.FindAssets("_Painted t:Prefab"))
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                var painted = p != null ? p.GetComponent<PaintedBuilding>() : null;
                if (painted != null && painted.model != null && painted.model.id == id) prefab = p;
            }
            if (prefab == null) throw new System.ArgumentException("no painted prefab shows " + id);
            Vector3 at = Ground(x, z);
            var turned = Quaternion.Euler(0f, yaw, 0f);
            at.y = TheWaningBorder.Buildings.BuildingAnchors.For(prefab).GroundY(at, turned, 1f, at.y);
            var e = em.CreateEntity();
            em.AddComponentData(e, LocalTransform.FromPositionRotation(at, turned));
            em.AddComponentData(e, new Health { Value = 1000, Max = 1000 });
            var go = UnityEngine.Object.Instantiate(prefab, at, turned);
            go.AddComponent<TheWaningBorder.Core.EntityReference>().Entity = e;
            BuildingFactionColorMarker.Apply(go, FactionColors.Get(side));
            return new Actor { Entity = e, View = go, Painted = go.GetComponent<PaintedBuilding>() };
        }

        private static void Remove(EntityManager em, Actor a)
        {
            if (a.View != null) UnityEngine.Object.Destroy(a.View);
            else if (em.Exists(a.Entity) && EntityViewManager.Instance != null && EntityViewManager.Instance.TryGetView(a.Entity, out var go) && go != null)
            {
                EntityViewManager.Instance.UnregisterView(a.Entity);
                UnityEngine.Object.Destroy(go);
            }
            if (em.Exists(a.Entity)) em.DestroyEntity(a.Entity);
        }

        private static Vector3 Where(EntityManager em, Actor a) => em.Exists(a.Entity) ? (Vector3)em.GetComponentData<LocalTransform>(a.Entity).Position : a.Last;

        private static void Aim(Camera cam, float[] k, float t, Vector3 from)
        {
            const int N = 8;
            if (k == null || k.Length < N) return;
            int keys = k.Length / N, i = 0;
            while (i < keys - 2 && t >= k[(i + 1) * N]) i++;
            var v = new float[N];
            float u = keys == 1 ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(k[i * N], k[(i + 1) * N], t));
            for (int c = 0; c < N; c++) v[c] = keys == 1 ? k[c] : Mathf.Lerp(k[i * N + c], k[(i + 1) * N + c], u);
            Vector3 at = Ground(from.x + v[1], from.z + v[2]);
            at.y += v[3];
            var turned = Quaternion.Euler(v[5], v[4], 0f);
            cam.transform.SetPositionAndRotation(at - turned * Vector3.forward * v[6], turned);
            cam.fieldOfView = v[7];
        }
    }
}
