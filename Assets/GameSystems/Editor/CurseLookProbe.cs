// CurseLookProbe.cs
// Looks at the curse without anyone at the keyboard.
//   Waning Border > Debug > Curse Look Probe: Launch   (play mode) a skirmish:
//       human Blue Alanthor, one Easy AI, fog off, curse ON. The map is the scene
//       named in Temp/curse-look/map.txt, else Yiel Lymwerra ("<Scene> fog": with the
//       fog of war on)
//   Waning Border > Debug > Curse Look Probe: Run      does what
//       Temp/curse-look/probe.txt says, one order a line:
//         timescale <v>
//         wait <seconds>                     game time
//         spread <x> <z> <radius>            curse a disk, as a sacrifice does
//         army <unit id> <count> <x> <z> [faction]     stand units there, selected
//         build <building id> <x> <z> [faction]
//         at <name> <x> <z> [distance] [yaw]           -> <name>.jpg, as a player sees the spot
//         front <name> [nth] [distance] [yaw]          the same, at a stretch of the edge
//         go <x> <z> [distance] [yaw]        the player's own camera stands there until the run ends (then: screen)
//         where                              the curse, the trees and the water in numbers
//         near <x> <z> <radius>              which meshes stand there, and what they are made of
//         nodes                              the painted resource nodes: which, where, in the curse or not
//         node <name> <Supplies|Iron|Veilstone> [nth] [distance] [yaw]     -> <name>.jpg, one of them as a player sees it
//         spend <Supplies|Iron|Veilstone> [nth]      what is left in that one is gone: it collapses
//         take <Supplies|Iron|Veilstone> [nth]       the curse raises a node on that one
//         break <Supplies|Iron|Veilstone> [nth]      the curse node on that one is destroyed
//         pocket <x> <z>                     a curse node on bare ground
//         pick <Supplies|Iron|Veilstone> [nth] [health 0..1] [distance]     goes to the curse node on that one, selects
//                                            it and leaves it that hurt; the camera stays there until the run ends
//         screen <name> [times]              -> <name>.png, the game view with the interface, that many times as sharp (above 1
//                                            without what is drawn for one camera: the light of the creatures, their shots)
//         click                              what a click finds on and around the curse node picked last
//         hover <on|off>                     as if the mouse were on the curse node picked last
//         step <seconds>                     game time runs for that long and then stands still
//         cursed                             every curse node: what it wears, and whether it covers its node as it should
//         dress <land> <weather> <amount>    all of them as in another land and weather, until the run ends
//         drawn                              what the layer, the growth and the skin draw, in numbers
//         turn <layer|growth|skin|nodes|mist|air|ink> <on|off>    what each costs, with perf (nodes: the curse's own)
//         shot <name> <eye xyz> <target xyz> [fov]     -> <name>.jpg, 1920 x 1080
//         perf <name> <eye xyz> <target xyz> <seconds> frame times and draw counts there
//         check                              drawn edge against the cells that hurt
//         sky <hour> [Clear|Cloudy|Overcast|Rain]      this hour and this sky from now on ("sky free": as the match has it)
//         import <path>                      reads a shader, an asset or a picture again, in the running match
//         forecast <minutes>                 the weather of this match, minute by minute, and how much of each kind there is
//         ui <on|off>                        the interface away, for a picture of the map alone
//         errors                             compile messages of the shaders involved
//         clearing, settings, duel, stand, clear, prove, creatures, tune     the creatures of the curse at it: CurseLookProbe.Fights.cs
//         film, cut, roll, cam, raise, send ...      a film of all that: CurseLookProbe.Film.cs
//         paint, level, cast, ready, hush, book      heroes: CurseLookProbe.Heroes.cs
//         stop                               leave play mode
//       and writes Temp/curse-look/done.txt when it is through.

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Border;
using TheWaningBorder.CameraRig;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Rendering;
using TheWaningBorder.UI.Menus;

namespace TheWaningBorder.EditorTools
{
    public static partial class CurseLookProbe
    {
        const string Dir = "Temp/curse-look";
        static StringBuilder _log;
        static bool _running;
        static CameraController _runsOn;
        static readonly List<string> _errors = new List<string>();

        [MenuItem("Waning Border/Debug/Curse Look Probe: Launch")]
        public static void Launch()
        {
            Directory.CreateDirectory(Dir);
            if (!EditorApplication.isPlaying) { File.WriteAllText(Dir + "/launch.txt", "not playing"); return; }
            TheWaningBorder.Core.Replay.ReplayRecorder.Suppressed = true;   // a probe must not push out a real replay,
            TheWaningBorder.Core.Diagnostics.MatchLogSession.Under = "checks";   // or the logs of a real match
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 2;
            LobbyConfig.SetupSinglePlayer(2);
            LobbyConfig.Slots[0].Type = SlotType.Human;
            LobbyConfig.Slots[0].TeamIndex = global::Alliances.NoTeam;
            LobbyConfig.Slots[0].StartIndex = 0;
            LobbyConfig.Slots[1].Type = SlotType.AI;
            LobbyConfig.Slots[1].AIDifficulty = LobbyAIDifficulty.Easy;
            LobbyConfig.Slots[1].TeamIndex = global::Alliances.NoTeam;
            LobbyConfig.Slots[1].StartIndex = 1;
            string[] map = (File.Exists(Dir + "/map.txt") ? File.ReadAllText(Dir + "/map.txt").Trim() : "YielLymwerra").Split(' ');
            if (map[0].StartsWith("Tutorial"))                 // its mission, not a skirmish on its ground
            {
                File.WriteAllText(Dir + "/launch.txt", "launching");
                TutorialMenuItem.Launch(map[0] == "TutorialBasic" ? TutorialMissionId.Basic : TutorialMissionId.Advanced);
                return;
            }
            GameSettings.SelectedMapScene = map[0];
            GameSettings.SpawnSeed = 20261224;
            GameSettings.FogOfWarEnabled = map.Length > 1 && map[1] == "fog";
            GameSettings.BorderEnabled = true;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            GameSettings.StartAge = SkirmishStartAge.Age2;
            GameSettings.PerFactionStartCulture = false;
            GameSettings.StartCulture = Cultures.Alanthor;
            LobbyConfig.ApplyColorSelections();
            File.WriteAllText(Dir + "/launch.txt", "launching");
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        [MenuItem("Waning Border/Debug/Curse Look Probe: Run (Temp probe.txt)")]
        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            if (_running && _runsOn != null) return;       // the camera it ran on is gone: so is the run
            _log = new StringBuilder();
            _errors.Clear();
            File.Delete(Dir + "/done.txt");
            var rig = Object.FindFirstObjectByType<CameraController>();
            if (!EditorApplication.isPlaying || rig == null) { _log.AppendLine("needs a running match"); Finish(); return; }
            _running = true;
            _runsOn = rig;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            EditorApplication.update -= GoOn;
            EditorApplication.update += GoOn;
            rig.StartCoroutine(Play(File.ReadAllLines(Dir + "/probe.txt")));
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning || _errors.Count >= 40) return;
            _errors.Add(type + ": " + message);
        }

        /// <summary>With "Error Pause" on in the console an error stops the match, and this run with it.</summary>
        static void GoOn()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= GoOn; return; }
            if (!EditorApplication.isPaused) return;
            _log?.AppendLine("the editor had paused the match: on it goes");
            EditorApplication.isPaused = false;
        }

        static void Finish()
        {
            Application.logMessageReceived -= OnLog;
            EditorApplication.update -= GoOn;
            _running = false;
            SettingsBack();
            TheWaningBorder.World.DayNightCycle.Release();
            Untune();
            Unpaint();
            EndFilm();
            foreach (var held in Object.FindObjectsByType<CameraController>(FindObjectsSortMode.None)) held.enabled = true;
            foreach (var held in Object.FindObjectsByType<TheWaningBorder.Input.RTSInputManager>(FindObjectsSortMode.None)) held.enabled = true;
            if (_rows != null) { _table.maps = _rows; _table.otherMaps = _other; _rows = null; ResourceNodeVisual.DressAll(); }
            _log.AppendLine($"{_errors.Count} error(s) in the console").AppendLine(string.Join("\n", _errors));
            File.WriteAllText(Dir + "/done.txt", _log.ToString());
        }

        static float F(string[] p, int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
        static Vector3 V(string[] p, int i) => new Vector3(F(p, i), F(p, i + 1), F(p, i + 2));

        static IEnumerator Play(string[] orders)
        {
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            bool stop = false;
            foreach (string order in orders)
            {
                var p = Placed(order).Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0 || p[0].StartsWith("#")) continue;
                // While time stands still it may never be done.
                for (float until = Time.realtimeSinceStartup + 8f; CurseField.Instance != null && CurseField.Instance.Busy && Time.realtimeSinceStartup < until;) yield return null;
                if (p[0] == "timescale") Time.timeScale = F(p, 1);
                else if (p[0] == "wait") yield return new WaitForSeconds(F(p, 1));
                else if (p[0] == "spread") CurseGroundSystem.CurseDisk(new float3(F(p, 1), 0f, F(p, 2)), F(p, 3));
                else if (p[0] == "shot") yield return Shoot(p[1], V(p, 2), V(p, 5), p.Length > 8 ? F(p, 8) : 40f);
                else if (p[0] == "at") yield return Look(p[1], new Vector2(F(p, 2), F(p, 3)), p.Length > 4 ? F(p, 4) : 37.5f, p.Length > 5 ? F(p, 5) : 45f);
                else if (p[0] == "go") Hold(Object.FindFirstObjectByType<CameraController>(FindObjectsInactive.Include), new Vector2(F(p, 1), F(p, 2)), p.Length > 3 ? F(p, 3) : 37.5f, p.Length > 4 ? F(p, 4) : 45f, out _, out _);
                else if (p[0] == "front")
                {
                    if (Front(p.Length > 2 ? (int)F(p, 2) : 0, out var edge)) yield return Look(p[1], edge, p.Length > 3 ? F(p, 3) : 37.5f, p.Length > 4 ? F(p, 4) : 45f);
                    else _log.AppendLine("front: no edge anywhere");
                }
                else if (p[0] == "army") Army(p[1], (int)F(p, 2), F(p, 3), F(p, 4), p.Length > 5 ? (Faction)System.Enum.Parse(typeof(Faction), p[5]) : GameSettings.LocalPlayerFaction);
                else if (p[0] == "build") Build(p[1], F(p, 2), F(p, 3), p.Length > 4 ? (Faction)System.Enum.Parse(typeof(Faction), p[4]) : GameSettings.LocalPlayerFaction);
                else if (p[0] == "where") Where();
                else if (p[0] == "near") Near(new Vector2(F(p, 1), F(p, 2)), F(p, 3));
                else if (p[0] == "nodes") foreach (var n in Nodes("")) _log.AppendLine($"node: {n.name} at ({n.transform.position.x:F1}, {n.transform.position.z:F1}), cursed {CurseGroundSystem.IsCursed(n.transform.position.x, n.transform.position.z)}, {n.GetComponentInChildren<MeshFilter>().sharedMesh.name}, {n.GetComponentInChildren<MeshRenderer>().sharedMaterial.name}");
                else if (p[0] == "beds")
                    foreach (var b in Object.FindObjectsByType<UnityEngine.Rendering.Universal.DecalProjector>(FindObjectsSortMode.None))
                        _log.AppendLine($"bed: {b.transform.parent?.name}/{b.name} on {b.isActiveAndEnabled} valid {b.IsValid()} {b.material?.name} {b.material?.shader.name} supported {b.material?.shader.isSupported} passes {b.material?.passCount} first '{(b.material != null && b.material.passCount > 0 ? b.material.GetPassName(0) : "")}' found {b.material?.FindPass("DecalScreenSpaceProjector")} instancing {b.material?.enableInstancing} at {b.transform.position} down {b.transform.forward} size {b.size} pivot {b.pivot} uv {b.uvScale} {b.uvBias} fade {b.fadeFactor} mask {b.renderingLayerMask} far {b.drawDistance} angles {b.startAngleFade} {b.endAngleFade} mode {b.scaleMode} layer {b.gameObject.layer}");
                else if (p[0] == "node")
                {
                    var of = Nodes(p[2]);
                    if (of.Count == 0) { _log.AppendLine("node: no " + p[2]); continue; }
                    var at = of[(p.Length > 3 ? (int)F(p, 3) : 0) % of.Count].transform.position;
                    yield return Look(p[1], new Vector2(at.x, at.z), p.Length > 4 ? F(p, 4) : 37.5f, p.Length > 5 ? F(p, 5) : 45f);
                }
                else if (p[0] == "spend") Spend(p[1], p.Length > 2 ? (int)F(p, 2) : 0);
                else if (p[0] == "take") TakeOrBreak(p[1], p.Length > 2 ? (int)F(p, 2) : 0, true);
                else if (p[0] == "break") TakeOrBreak(p[1], p.Length > 2 ? (int)F(p, 2) : 0, false);
                else if (p[0] == "pocket") TheWaningBorder.Entities.SmallNode.Create(Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager, Ground(F(p, 1), F(p, 2)));
                else if (p[0] == "pick") Pick(p[1], p.Length > 2 ? (int)F(p, 2) : 0, p.Length > 3 ? F(p, 3) : 1f, p.Length > 4 ? F(p, 4) : 37.5f);
                else if (p[0] == "screen") yield return Screenshot(p[1], p.Length > 2 ? (int)F(p, 2) : 1);
                else if (p[0] == "click") Click();
                else if (p[0] == "hover") Hover(p[1] == "on");
                else if (p[0] == "step") { Time.timeScale = 1f; yield return new WaitForSeconds(F(p, 1)); Time.timeScale = 0f; }
                else if (p[0] == "cursed") yield return CursedNodes();
                else if (p[0] == "dress") Dress((NodeLand)System.Enum.Parse(typeof(NodeLand), p[1]), (NodeWeather)System.Enum.Parse(typeof(NodeWeather), p[2]), F(p, 3));
                else if (p[0] == "drawn") Drawn();
                else if (p[0] == "turn") Turn(p[1], p[2] == "on");
                else if (p[0] == "perf") yield return Measure(p[1], V(p, 2), V(p, 5), F(p, 8));
                else if (p[0] == "check") Check();
                else if (p[0] == "sky")
                {
                    if (p[1] == "free") TheWaningBorder.World.DayNightCycle.Release();
                    else TheWaningBorder.World.DayNightCycle.Hold(F(p, 1), p.Length > 2 ? (TheWaningBorder.World.SkyKind)System.Enum.Parse(typeof(TheWaningBorder.World.SkyKind), p[2], true) : TheWaningBorder.World.SkyKind.Clear);
                    yield return new WaitForSecondsRealtime(0.3f);
                }
                else if (p[0] == "forecast") Forecast(F(p, 1));
                else if (p[0] == "import") { AssetDatabase.ImportAsset(order.Trim().Substring(7).Trim(), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport); yield return new WaitForSecondsRealtime(0.4f); }
                else if (p[0] == "ui")
                {
                    foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace) c.enabled = p.Length < 2 || p[1] != "off";
                }
                else if (p[0] == "errors") ShaderErrors();
                else if (IsFight(p[0])) yield return Fight(p);
                else if (IsFilm(p[0])) yield return Film(p);
                else if (IsHero(p[0])) Hero(p);
                else if (p[0] == "stop") stop = true;
                else _log.AppendLine("? " + order);
            }
            ShaderUtil.allowAsyncCompilation = async;
            Time.timeScale = 1f;
            Finish();
            if (stop) EditorApplication.isPlaying = false;
        }

        static Camera GameCamera => TheWaningBorder.Core.PresentationState.GameplayCamera;

        static Vector3 Ground(float x, float z) => new Vector3(x, TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(x, z), z);

        /// <summary>A spot as the game's own camera shows it from that far (CameraController.asset).</summary>
        static IEnumerator Look(string name, Vector2 at, float distance, float yaw)
        {
            _log.AppendLine($"{name}: at ({at.x:F0}, {at.y:F0}), cursed {CurseGroundSystem.IsCursed(at.x, at.y)}");
            // The game itself has to look there for a moment: rings and trodden grass
            // are only kept up where its camera sees them.
            var rig = Object.FindFirstObjectByType<CameraController>();
            Hold(rig, at, distance, yaw, out Vector3 eye, out Vector3 target);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Shoot(name, eye, target, 40f);
            rig.enabled = true;
        }

        /// <summary>The game's camera stands there, and the mouse at the edge of the window does not move it.</summary>
        static void Hold(CameraController rig, Vector2 at, float distance, float yaw, out Vector3 eye, out Vector3 target)
        {
            float tilt = Mathf.Lerp(35f, 70f, Mathf.InverseLerp(15f, 80f, distance));
            target = Ground(at.x, at.y);
            eye = target - Quaternion.Euler(tilt, yaw, 0f) * Vector3.forward * distance;
            rig.enabled = false;
            GameCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
        }

        static void Near(Vector2 at, float radius)
        {
            var terrain = TheWaningBorder.World.Terrain.TerrainUtility.GetActiveTerrain();
            var data = terrain.terrainData;
            for (int i = 0; i < data.treePrototypes.Length; i++)
            {
                var prefab = data.treePrototypes[i].prefab;
                _log.AppendLine($"near: tree kind {i}: {prefab.name}, LOD group {prefab.GetComponentInChildren<LODGroup>(true) != null}, {prefab.GetComponentsInChildren<MeshRenderer>(true).Length} renderers, root at {prefab.transform.localPosition} turned {prefab.transform.localEulerAngles} size {prefab.transform.localScale}");
            }
            foreach (var t in data.treeInstances)
            {
                Vector3 p = terrain.transform.position + Vector3.Scale(t.position, data.size);
                if (Vector2.Distance(new Vector2(p.x, p.z), at) < radius) _log.AppendLine($"near: tree {data.treePrototypes[t.prototypeIndex].prefab.name} at {p}, turned {t.rotation * Mathf.Rad2Deg:F0}, size {t.widthScale:F2} x {t.heightScale:F2}");
            }
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var c = r.bounds.center;
                if (Vector2.Distance(new Vector2(c.x, c.z), at) > radius) continue;
                string path = r.name;
                for (var up = r.transform.parent; up != null; up = up.parent) path = up.name + "/" + path;
                _log.AppendLine($"near: {path} at {c}, {r.bounds.size}, {(r.sharedMaterial != null ? r.sharedMaterial.shader.name + " at " + r.sharedMaterial.renderQueue : "no material")}");
            }
        }

        /// <summary>The painted resource nodes of a kind, always in the same order.</summary>
        static List<ResourceNodeVisual> Nodes(string kind)
        {
            var all = new List<ResourceNodeVisual>(Object.FindObjectsByType<ResourceNodeVisual>(FindObjectsSortMode.None));
            all.RemoveAll(n => !n.name.StartsWith(kind));
            all.Sort((a, b) => a.transform.position.x != b.transform.position.x ? a.transform.position.x.CompareTo(b.transform.position.x) : a.transform.position.z.CompareTo(b.transform.position.z));
            return all;
        }

        /// <summary>Empties the reserve of a node; the next income tick takes it off the map (NodeCollapse).</summary>
        static void Spend(string kind, int nth)
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var of = Nodes(kind);
            if (of.Count == 0) { _log.AppendLine("spend: no " + kind); return; }
            Vector3 at = of[nth % of.Count].transform.position;
            using var query = em.CreateEntityQuery(typeof(NodeReserve), typeof(Unity.Transforms.LocalTransform));
            foreach (var e in query.ToEntityArray(Unity.Collections.Allocator.Temp))
            {
                float3 p = em.GetComponentData<Unity.Transforms.LocalTransform>(e).Position;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(at.x, at.z)) > 0.5f) continue;
                var left = em.GetComponentData<NodeReserve>(e);
                left.Remaining = 0f;
                em.SetComponentData(e, left);
                _log.AppendLine($"spend: {of[nth % of.Count].name} at {at}");
            }
        }

        /// <summary>A curse node on the nth node of a kind, as the curse builds them, or the end of the one that is there.</summary>
        static void TakeOrBreak(string kind, int nth, bool take)
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var of = Nodes(kind);
            if (of.Count == 0) { _log.AppendLine("take, break: no " + kind); return; }
            Vector3 at = of[nth % of.Count].transform.position;
            if (take)
            {
                TheWaningBorder.Entities.SmallNode.Create(em, at);
                _log.AppendLine($"take: {of[nth % of.Count].name} at ({at.x:F1}, {at.z:F1})");
                return;
            }
            if (Hurt(at, 0f) != Unity.Entities.Entity.Null) _log.AppendLine($"break: the curse node on {of[nth % of.Count].name} at ({at.x:F1}, {at.z:F1})");
        }

        /// <summary>The curse node by a place, left with that share of its health.</summary>
        static Unity.Entities.Entity Hurt(Vector3 at, float share)
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            using var query = em.CreateEntityQuery(typeof(SmallNodeTag), typeof(Health), typeof(Unity.Transforms.LocalTransform));
            foreach (var e in query.ToEntityArray(Unity.Collections.Allocator.Temp))
            {
                float3 p = em.GetComponentData<Unity.Transforms.LocalTransform>(e).Position;
                if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(at.x, at.z)) > 3f) continue;
                var health = em.GetComponentData<Health>(e);
                health.Value = Mathf.RoundToInt(health.Max * share);
                em.SetComponentData(e, health);
                return e;
            }
            return Unity.Entities.Entity.Null;
        }

        static Unity.Entities.Entity _picked;

        static void Pick(string kind, int nth, float share, float distance)
        {
            var of = Nodes(kind);
            if (of.Count == 0) { _log.AppendLine("pick: no " + kind); return; }
            Vector3 at = of[nth % of.Count].transform.position;
            var e = Hurt(at, share);
            if (e == Unity.Entities.Entity.Null) { _log.AppendLine("pick: no curse node there"); return; }
            TheWaningBorder.Input.SelectionSystem.ClearSelection();
            TheWaningBorder.Input.SelectionSystem.AddToSelection(e);
            _picked = e;
            Hold(Object.FindFirstObjectByType<CameraController>(), new Vector2(at.x, at.z), distance, 45f, out _, out _);
            _log.AppendLine($"pick: the curse node on {of[nth % of.Count].name} at ({at.x:F1}, {at.z:F1}), {share:P0} of its health");
        }

        static IEnumerator Screenshot(string name, int times)
        {
            string file = Path.GetFullPath($"{Dir}/{name}.png");
            File.Delete(file);
            yield return new WaitForSecondsRealtime(0.6f);
            ScreenCapture.CaptureScreenshot(file, times);
            for (float until = Time.realtimeSinceStartup + 20f; !File.Exists(file) && Time.realtimeSinceStartup < until;) yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            _log.AppendLine($"screen {name}: game view {Screen.width} x {Screen.height}, there: {File.Exists(file)}");
        }

        /// <summary>The walk of ScreenPick.EntityUnderMouse, for a point in the world instead of the mouse.</summary>
        static Unity.Entities.Entity Under(Vector3 at)
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            Vector3 eye = GameCamera.transform.position;
            Unity.Entities.Entity best = default, building = default;
            float near = float.MaxValue, nearBuilding = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(new Ray(eye, at - eye), 2000f))
            {
                var link = hit.collider.GetComponentInParent<TheWaningBorder.Core.EntityReference>();
                if (link == null || !em.Exists(link.Entity)) continue;
                if (hit.distance < near) { best = link.Entity; near = hit.distance; }
                if (hit.distance < nearBuilding && em.HasComponent<BuildingTag>(link.Entity)) { building = link.Entity; nearBuilding = hit.distance; }
            }
            float yields = TheWaningBorder.Core.Settings.ComponentConfig.Require<TheWaningBorder.Input.ScreenPickConfig>().resourceNodeYield;
            return best != building && building != default && global::ResourceNodeQuery.IsGatherable(em, best) && nearBuilding - near <= yields ? building : best;
        }

        static void Click()
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            if (!CursedNodeVisual.TryGet(_picked, out var node)) { _log.AppendLine("click: nothing is picked"); return; }
            string Found(Vector3 at)
            {
                var best = Under(at);
                return best == _picked ? "it" : best == default ? "the ground" : global::ResourceNodeQuery.IsGatherable(em, best) ? "THE RESOURCE NODE" : "another";
            }
            _log.AppendLine($"click: on its heart {Found(node.HeartAt)}, its middle {Found(node.FootAt)}, a metre above that {Found(node.FootAt + Vector3.up)}");
            Vector3 right = GameCamera.transform.right, back = Vector3.ProjectOnPlane(GameCamera.transform.forward, Vector3.up).normalized;
            for (float away = 3f; away >= -3f; away -= 1f)
            {
                var row = new List<string>();
                for (float side = -3f; side <= 3f; side += 1f) row.Add(Found(node.FootAt + right * side + back * away));
                _log.AppendLine($"click: {away,2} m behind it, from 3 m left to 3 m right: {string.Join(", ", row)}");
            }
        }

        static void Hover(bool on)
        {
            var input = Object.FindFirstObjectByType<TheWaningBorder.Input.RTSInputManager>();
            input.enabled = !on;                         // it asks the mouse every frame
            typeof(TheWaningBorder.Input.RTSInputManager).GetProperty("HoveredEntity").GetSetMethod(true).Invoke(null, new object[] { on ? _picked : Unity.Entities.Entity.Null });
        }

        /// <summary>Does each curse node stand exactly in the place of its node, and is that one hidden for just as long as this is shown?</summary>
        static IEnumerator CursedNodes()
        {
            var all = Object.FindObjectsByType<CursedNodeVisual>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in all)
            {
                var on = (ResourceNodeVisual)Private(c, "_on");
                var body = c.transform.Find("Body");
                string told = $"cursed: {c.name} at ({c.transform.position.x:F1}, {c.transform.position.z:F1}) scale {c.transform.lossyScale.x:F3}, wears {body.GetComponent<MeshFilter>().sharedMesh.name} at {body.lossyScale.x:F3}, "
                    + $"{(c.gameObject.activeInHierarchy ? "shown" : "in the fog")}, on {(on != null ? on.name : "bare ground")}";
                if (on != null)
                {
                    bool Drawn() => on.Model.GetComponent<MeshRenderer>().enabled;
                    told += $" which wears {on.Model.GetComponent<MeshFilter>().sharedMesh.name}, off by {Vector3.Distance(body.position, on.Model.position):F4} m and {Quaternion.Angle(body.rotation, on.Model.rotation):F3} degrees, heart {c.HeartAt.y - on.Model.position.y:F2} m up; it is drawn: {Drawn()}";
                    if (c.gameObject.activeInHierarchy)
                    {
                        c.gameObject.SetActive(false);
                        told += $", with the curse node in the fog: {Drawn()}";
                        c.gameObject.SetActive(true);
                        yield return null;
                        yield return null;
                        told += $", seen again: {Drawn()}";
                        c.enabled = false;
                        told += $", remembered: {Drawn()}";
                        c.enabled = true;
                    }
                }
                _log.AppendLine(told);
            }
            _log.AppendLine($"cursed: {all.Length} curse node(s)");
        }

        static ResourceNodeVisualConfig _table;
        static ResourceNodeVisualConfig.MapLook[] _rows;
        static ResourceNodeVisualConfig.MapLook _other;

        /// <summary>The table of maps as if it said this for every map. In memory only; Finish puts it back.</summary>
        static void Dress(NodeLand land, NodeWeather weather, float amount)
        {
            _table = TheWaningBorder.Core.Settings.ComponentConfig.Require<ResourceNodeVisualConfig>();
            if (_rows == null) { _rows = _table.maps; _other = _table.otherMaps; }
            _table.maps = new ResourceNodeVisualConfig.MapLook[0];
            _table.otherMaps = new ResourceNodeVisualConfig.MapLook { land = land, secondLand = land, weather = weather, amount = amount };
            ResourceNodeVisual.DressAll();
        }

        static object Private(object of, string field) =>
            of.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).GetValue(of);

        /// <summary>Batches, pieces and triangles of all that is up for drawing, wherever the camera looks.</summary>
        static void Drawn()
        {
            var field = CurseField.Instance;
            if (field == null) { _log.AppendLine("drawn: no curse field"); return; }
            var kinds = new SortedDictionary<string, long[]>();
            void Count(string what, IEnumerable batches, bool byKind)
            {
                foreach (var b in batches)
                {
                    string kind = byKind ? $"{what}, {Private(b, "Kind")}" : what;
                    if (!kinds.TryGetValue(kind, out var n)) kinds[kind] = n = new long[3];
                    var mesh = (Mesh)Private(b, "Mesh");
                    int pieces = ((Matrix4x4[])Private(b, "At")).Length;
                    n[0]++;
                    n[1] += pieces;
                    n[2] += (long)pieces * mesh.GetIndexCount(0) / 3;
                }
            }
            var layer = field.GetComponent<CurseLayer>();
            Count("layer, land", (IEnumerable)Private(layer, "_onLand"), false);
            Count("layer, water", (IEnumerable)Private(layer, "_onWater"), false);
            var growth = field.GetComponent<CurseGrowth>();
            Count("growth", (IEnumerable)Private(Private(growth, "_standing"), "All"), true);
            Count("growth", (IEnumerable)Private(Private(growth, "_teeth"), "All"), true);
            var skin = field.GetComponent<CurseSkin>();
            Count("shells of trees", (IEnumerable)Private(Private(skin, "_treeShells"), "All"), false);
            Count("shells of buildings", (IEnumerable)Private(Private(skin, "_standShells"), "All"), false);
            Count("clusters round trees", (IEnumerable)Private(Private(skin, "_treeClusters"), "All"), false);
            Count("clusters round buildings", (IEnumerable)Private(Private(skin, "_standClusters"), "All"), false);
            foreach (var pair in kinds) _log.AppendLine($"drawn: {pair.Key}: {pair.Value[0]} batches, {pair.Value[1]} pieces, {pair.Value[2]} triangles");
            var stands = (IDictionary)Private(skin, "_stands");
            foreach (DictionaryEntry stand in stands)
            {
                var view = (GameObject)Private(stand.Value, "View");
                var pieces = (IList)Private(stand.Value, "Skin");
                string first = "none";
                if (pieces.Count > 0) first = ((Mesh)Private(pieces[0], "Mesh")).name;
                _log.AppendLine($"drawn: shell of {(view != null ? view.name : "nothing")}: {pieces.Count} meshes, the first {first}");
                if (view == null) continue;
                var made = new SortedDictionary<string, int>();
                foreach (var r in view.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterial;
                    string of = $"{r.GetType().Name} {(m != null ? $"{m.shader.name} at {m.renderQueue}" : "without a material")}{(r.enabled && r.gameObject.activeInHierarchy ? "" : ", off")}";
                    made[of] = made.TryGetValue(of, out int n) ? n + 1 : 1;
                }
                foreach (var pair in made) _log.AppendLine($"drawn:     {pair.Value} {pair.Key}");
            }
            _log.AppendLine($"drawn: shells of {stands.Count} buildings and nodes");
        }

        static void Turn(string what, bool on)
        {
            if (what == "mist" || what == "air" || what == "ink")
            {
                if (what == "mist") GameSettings.Mist = on;
                else if (what == "ink") GameSettings.InkOutlines = on;
                else GameSettings.WeatherEffects = on;
                _log.AppendLine($"turn: {what} {(on ? "on" : "off")}");
                return;
            }
            if (what == "nodes")
            {
                foreach (var c in Object.FindObjectsByType<CursedNodeVisual>(FindObjectsSortMode.None))
                    foreach (var r in c.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = on;
                _log.AppendLine($"turn: nodes {(on ? "on" : "off")}");
                return;
            }
            var field = CurseField.Instance;
            if (field == null) { _log.AppendLine("turn: no curse field"); return; }
            Behaviour part = what == "layer" ? field.GetComponent<CurseLayer>() : what == "growth" ? field.GetComponent<CurseGrowth>() : field.GetComponent<CurseSkin>();
            part.enabled = on;
            _log.AppendLine($"turn: {what} {(on ? "on" : "off")}");
        }

        /// <summary>Sides where cursed ground meets clean, thinned to 30 m apart; the nth of them.</summary>
        static bool Front(int nth, out Vector2 at)
        {
            var found = new List<Vector2>();
            var lattice = CurseGroundSystem.Lattice;
            for (int i = 0; lattice != null && i < lattice.Count; i++)
            {
                if (!CurseGroundSystem.CursedCell(i)) continue;
                lattice.Corners(i, out float2 a, out float2 b, out float2 c);
                for (int side = 0; side < 3; side++)
                {
                    int next = CurseLattice.Beside(i, side, lattice.Width, lattice.Height);
                    if (next < 0 || CurseGroundSystem.CursedCell(next)) continue;
                    Vector2 p = (side == 0 ? a + b : side == 1 ? b + c : c + a) * 0.5f;
                    if (!CurseField.Instance.Walkable(p.x + 2f, p.y) || !CurseField.Instance.Walkable(p.x - 2f, p.y) || !CurseField.Instance.Walkable(p.x, p.y + 2f)
                        || !CurseField.Instance.Walkable(p.x, p.y - 2f) || found.Exists(f => Vector2.Distance(f, p) < 30f)) continue;
                    found.Add(p);
                }
            }
            _log.AppendLine($"front: {found.Count} stretches: " + string.Join("  ", found.ConvertAll(f => $"({f.x:F0}, {f.y:F0})")));
            at = found.Count > 0 ? found[nth % found.Count] : default;
            return found.Count > 0;
        }

        static void Army(string id, int count, float x, float z, Faction side)
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            int columns = Mathf.CeilToInt(Mathf.Sqrt(count * 1.6f)), made = 0;
            TheWaningBorder.Input.SelectionSystem.ClearSelection();
            for (int i = 0; i < count; i++)
            {
                var e = TheWaningBorder.Entities.UnitFactory.Create(em, id, Ground(x + (i % columns - columns * 0.5f) * 1.8f, z + (i / columns) * 1.8f), side);
                if (e == Unity.Entities.Entity.Null) continue;
                made++;
                if (side == GameSettings.LocalPlayerFaction) TheWaningBorder.Input.SelectionSystem.AddToSelection(e);
            }
            _log.AppendLine($"army: {made} {id} of {side} at ({x:F0}, {z:F0})");
        }

        static void Build(string id, float x, float z, Faction side)
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var e = TheWaningBorder.Entities.BuildingFactory.Create(em, id, Ground(x, z), side);
            _log.AppendLine($"build: {id} of {side} at ({x:F0}, {z:F0}): {e}");
        }

        static void Where()
        {
            int cells = 0, wet = 0;
            float ground = 0f;
            Vector2 sum = Vector2.zero, lo = Vector2.one * 1e9f, hi = -lo;
            var water = TheWaningBorder.World.Terrain.WaterPlane.Instance;
            var lattice = CurseGroundSystem.Lattice;
            for (int i = 0; lattice != null && i < lattice.Count; i++)
            {
                if (!CurseGroundSystem.CursedCell(i)) continue;
                lattice.Corners(i, out float2 a, out float2 b, out float2 c);
                Vector2 p = (a + b + c) / 3f;
                ground += ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)) * 0.5f;
                cells++;
                sum += p;
                lo = Vector2.Min(lo, p);
                hi = Vector2.Max(hi, p);
                if (water != null && Ground(p.x, p.y).y < water.waterLevel) wet++;
            }
            var terrain = TheWaningBorder.World.Terrain.TerrainUtility.GetActiveTerrain();
            int trees = 0;
            Vector2 tree = Vector2.zero;
            foreach (var t in terrain.terrainData.treeInstances)
            {
                Vector3 at = terrain.transform.position + Vector3.Scale(t.position, terrain.terrainData.size);
                if (CurseField.DrawnDistance(at.x, at.z) < 0f) continue;
                trees++;
                tree = new Vector2(at.x, at.z);
            }
            _log.AppendLine($"where: {cells} cursed cells ({wet} under water), {ground:F0} m2, from ({lo.x:F0}, {lo.y:F0}) to ({hi.x:F0}, {hi.y:F0}), middle ({sum.x / Mathf.Max(cells, 1):F0}, {sum.y / Mathf.Max(cells, 1):F0}); " +
                $"{trees} terrain trees in it, one at ({tree.x:F0}, {tree.y:F0}); map {terrain.terrainData.size} at {terrain.transform.position}");
        }

        static IEnumerator Shoot(string name, Vector3 eye, Vector3 target, float fov)
        {
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            float from = Time.realtimeSinceStartup;
            for (int i = 0; i < 3; i++)          // chunks are planted over a few frames, histories settle
            {
                // What has no shader yet is left out of the picture, however it was asked for.
                if (i == 1) while (ShaderUtil.anythingCompiling && Time.realtimeSinceStartup < from + 60f) yield return null;
                yield return new WaitForEndOfFrame();
                var cam = GameCamera;
                Vector3 at = cam.transform.position;
                Quaternion turn = cam.transform.rotation;
                float was = cam.fieldOfView;
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                cam.fieldOfView = fov;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                cam.fieldOfView = was;
                cam.transform.SetPositionAndRotation(at, turn);
            }
            var before = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = before;
            File.WriteAllBytes($"{Dir}/{name}.jpg", tex.EncodeToJPG(92));
            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
            _log.AppendLine($"shot {name}, game time {Time.time:F1}, curse version {CurseGroundSystem.Version}, {Time.realtimeSinceStartup - from:F1} s");
        }

        // The camera's own script moves it back in LateUpdate, so it is put in place after that, every frame.
        static IEnumerator Measure(string name, Vector3 eye, Vector3 target, float seconds)
        {
            var rig = Object.FindFirstObjectByType<CameraController>();
            rig.enabled = false;
            GameCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            yield return new WaitForSecondsRealtime(1f);
            var ms = new List<float>();
            var parts = new List<FrameTiming>();
            var timing = new FrameTiming[1];
            float end = Time.realtimeSinceStartup + seconds;
            long tris = 0, batches = 0;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0) parts.Add(timing[0]);
                ms.Add(Time.unscaledDeltaTime * 1000f);
                tris = UnityStats.triangles;
                batches = UnityStats.drawCalls;
            }
            rig.enabled = true;
            ms.Sort();
            double Middle(System.Func<FrameTiming, double> of)
            {
                if (parts.Count == 0) return -1.0;
                var all = parts.ConvertAll(t => of(t));
                all.Sort();
                return all[all.Count / 2];
            }
            _log.AppendLine($"perf {name}: median {ms[ms.Count / 2]:F1} ms, 95 % {ms[(int)(ms.Count * 0.95f)]:F1} ms (main thread {Middle(t => t.cpuMainThreadFrameTime):F1}, render thread {Middle(t => t.cpuRenderThreadFrameTime):F1}, " +
                $"GPU {Middle(t => t.gpuFrameTime):F1}), {tris} triangles, {batches} draw calls, game view {Screen.width} x {Screen.height}, {ms.Count} frames");
        }

        static void Forecast(float minutes)
        {
            var cfg = TheWaningBorder.Core.Settings.ComponentConfig.Require<TheWaningBorder.World.WeatherConfig>();
            var day = TheWaningBorder.Core.Settings.ComponentConfig.Require<TheWaningBorder.World.DayNightCycleConfig>();
            var climate = TheWaningBorder.World.DayNightCycle.Current.Climate;
            var held = TheWaningBorder.World.Weather.Held;
            TheWaningBorder.World.Weather.Held = null;
            _log.AppendLine($"forecast for {climate.scene}, seed {GameSettings.SpawnSeed}");
            for (float t = 0f; t <= minutes * 60f; t += 60f)
            {
                var w = TheWaningBorder.World.Weather.At(cfg, climate, GameSettings.SpawnSeed, t);
                _log.AppendLine($"  {t / 60f,4:F0} min, {day.HourAt(t),5:F1} h: {w.Kind,-8} cover {w.Look.cover:F2} closed {w.Look.closed:F2} rain {w.Rain:F2} snow {w.Snow:F2} wet {w.Wet:F2} wind {w.Force:F2} to ({w.Wind.x:F2}, {w.Wind.y:F2})");
            }
            var often = new int[4];
            for (int seed = 0; seed < 40; seed++)
                for (float t = 0f; t < 5400f; t += 30f) often[(int)TheWaningBorder.World.Weather.At(cfg, climate, seed * 7919, t).Kind]++;
            TheWaningBorder.World.Weather.Held = held;
            _log.AppendLine($"  of 40 matches of 90 minutes: clear {often[0] / 72f:F0} %, cloudy {often[1] / 72f:F0} %, overcast {often[2] / 72f:F0} %, rain or snow {often[3] / 72f:F0} %");
        }

        static void Check()
        {
            int held = 0;
            for (int r = 0; r < TheWaningBorder.World.Regions.RegionMap.Count; r++)
                if (TheWaningBorder.World.Regions.TerritoryOwnership.OwnerOf(r) == TheWaningBorder.World.Regions.TerritoryOwnership.Curse) held++;
            _log.AppendLine($"check: {held} territories held by the curse");
            _log.AppendLine("check: " + DrawnAgainstTrue());
        }

        /// <summary>Is the drawn curse the ground that hurts? Asked of points 40 cm apart, all over the
        /// ground one can walk on. Cursed ground drawn clean may only be the very corners of triangles;
        /// clean ground drawn cursed those too, and holes of one or two triangles (Art_Direction.md § 6.6).</summary>
        internal static string DrawnAgainstTrue()
        {
            var grid = TheWaningBorder.World.Terrain.PassabilityGrid.Instance;
            if (!CurseGroundSystem.Ready || grid == null || CurseField.Instance == null) return "no curse field";
            const float step = 0.4f, each = step * step;
            float2 o = CurseGroundSystem.Origin, size = CurseGroundSystem.Size;
            int cursed = 0, blocked = 0, hidden = 0, shown = 0;
            float far = 0f;
            for (float z = step * 0.5f; z < size.y; z += step)
                for (float x = step * 0.5f; x < size.x; x += step)
                {
                    var p = new float2(o.x + x, o.y + z);
                    bool hurts = CurseGroundSystem.IsCursed(p.x, p.y);
                    float d = CurseField.DrawnDistance(p.x, p.y);
                    if (hurts) cursed++;
                    if (hurts == d > 0f) continue;
                    if (grid.GetCell(grid.WorldToCell(new float3(p.x, 0f, p.y))) == TheWaningBorder.World.Terrain.PassabilityGrid.TerrainBlocked) { blocked++; continue; }
                    if (hurts) { hidden++; far = math.max(far, -d); }
                    else shown++;
                }
            return $"{cursed * each:F0} m2 of cursed ground; {hidden * each:F1} m2 of it drawn clean, never farther than {far:F2} m from the line; "
                + $"{shown * each:F1} m2 of clean ground drawn cursed; field version {CurseField.Instance.Version}";
        }

        static void ShaderErrors()
        {
            foreach (var name in new[] { "TWB/Terrain/Lit", "Hidden/TWB/Terrain/Lit (Add Pass)", "TWB/Terrain/Blood Look", "TWB/Terrain/Curse Look",
                "TWB/Curse/Crystal", "TWB/Curse/Layer", "TWB/Curse/Skin", "Hidden/TWB/Terrain/Billboard Grass", "Custom/AnimatedWater", "TWB/Savannah/Rock", "TWB/Savannah/Shrub", "TWB/Savannah/Tall Grass", "TWB/Savannah/Water", "TWB/ResourceNodes/Node", "TWB/ResourceNodes/Bed", "TWB/Curse/Node", "TWB/Curse/Creature", "TWB/Curse/Light" })
            {
                var shader = Shader.Find(name);
                if (shader == null) { _log.AppendLine($"shader {name}: NOT FOUND"); continue; }
                var messages = ShaderUtil.GetShaderMessages(shader);
                // 0: its materials go through the SRP Batcher.
                var batcher = typeof(ShaderUtil).GetMethod("GetSRPBatcherCompatibilityCode", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                _log.AppendLine($"shader {name}: {messages.Length} message(s), supported {shader.isSupported}, SRP Batcher {(batcher != null ? batcher.Invoke(null, new object[] { shader, 0 }) : "?")}");
                foreach (var m in messages) _log.AppendLine($"    {m.severity} {m.file}:{m.line} {m.message}");
            }
        }
    }
}
