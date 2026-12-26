// LedgerFilm.cs
// Films the Ledger in a real match on Yiel Lymwerra (2026-12-23). From play mode:
//
//   Launch  a human Blue Alanthor seat, one Easy AI across the bay, fog and
//           curse off. map.txt names another map.
//   Run     plays the shot list in Temp/ledger-film/film.json and saves the
//           frames as JPG, one folder a shot, then leaves play mode. Encode
//           outside. survey.txt lists what stands where.
//   Delete Frames  when the video is made.
//
// The hero is always the unit the game itself spawns (UnitFactory, its SO's
// prefab, PresentationSpawnSystem's view). In a DIRECTED shot the film moves the
// entity along a path and works LedgerRig by keys; in a GAME shot it only gives
// orders and watches. A game shot can be about any other unit too (the Scout,
// 2026-12-24): name it in `unit` and give it `events`. Two armies are a `setup` of
// units on both sides that `charge` each other (the Alanthor's soldiers, 2026-12-25).
//
// The shot list is data so that a camera can be moved without a recompile.
// Pairs and longer keys are flat arrays that start with the time in seconds.

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TheWaningBorder.Abilities;
using TheWaningBorder.CameraRig;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Multiplayer;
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
    public static class LedgerFilm
    {
        const string Dir = "Temp/ledger-film";
        const string Map = "YielLymwerra";

#pragma warning disable 0649   // filled by JsonUtility
        [System.Serializable]
        class Film
        {
            public int width = 1920, height = 1080, fps = 30, quality = 93;
            /// <summary>Keep every n-th frame: 30 gives one still a second to check a shot by.</summary>
            public int every = 1;
            public bool keepPlaying;
            public Shot[] shots;
        }

        [System.Serializable]
        class Shot
        {
            public string name;
            public float seconds = 4f;
            /// <summary>Played before the first frame is kept, at negative times: it is already walking when the shot opens.</summary>
            public float warm = 1.5f;
            public float timeScale = 1f;
            /// <summary>True: the unit obeys orders. False: the film moves it.</summary>
            public bool game;
            /// <summary>Who the shot is about and whose it is. Anyone but the Ledger needs a game shot.</summary>
            public string unit = "Ledger", side = "Blue";
            /// <summary>In a game shot, second and what: "1.5 move x z", "2 attack n" (the setup's n-th unit), "3 stop",
            /// "1 tech Id [side]", "1 level Barracks 3 [side]", "2 charge x z side" (everyone the setup gave that side), "1 age" (its faction's Age 0 units become the Alanthor's), "1 capital" (selects its
            /// faction's Fortress), "1 pick" (the setup's last building), "1 train Id" (there), "20 meet" (the shot follows the Scout that came out), "4 die", "4 die all" (the setup's units with it).</summary>
            public string[] events;
            /// <summary>Before the warm-up: "unit Id count x z faction gap columns [facing]", "building Id x z faction",
            /// "level Ladder n faction", "tech Id faction", "hold faction" (those named so far stand their ground).</summary>
            public string[] setup;
            /// <summary>x, z of the points it walks through. The first is where it stands.</summary>
            public float[] path;
            /// <summary>Heading in degrees it is spawned with, or -1. North is 0.</summary>
            public float face = -1f;
            /// <summary>t, metres a second.</summary>
            public float[] speed;
            /// <summary>Holds its ground in a game shot, or it would run off after the first enemy scout.</summary>
            public bool hold;
            /// <summary>t, x, z: move orders in a game shot.</summary>
            public float[] orders;
            /// <summary>t, x, z: move orders for the units of the setup, as one group.</summary>
            public float[] crowd;
            /// <summary>t, degrees.</summary>
            public float[] look;
            public float[] operate, fold, power;
            /// <summary>t, eye x y z, target x y z, field of view.</summary>
            public float[] camera;
            /// <summary>Eye and target are measured from the hero's place, not the map's middle.</summary>
            public bool follow;
            /// <summary>Seconds the following camera trails behind.</summary>
            public float lag = 0.25f;
            /// <summary>Second at which it may cast Automate Facility, or -1.</summary>
            public float cast = -1f;
            /// <summary>Second at which it is killed, or -1.</summary>
            public float die = -1f;
            public int lod = -1;
            /// <summary>The Game view with its interface, as the player sees it. Only before the first shot without: that one hides it for good.</summary>
            public bool ui;
            /// <summary>It and everyone the setup gave its side are selected.</summary>
            public bool select;
            /// <summary>Writes what the unit does in every frame to trace.txt in the shot's folder.</summary>
            public bool trace;
            /// <summary>Keeps no picture: lets the game run as fast as it can for these seconds and notes what a frame takes.</summary>
            public bool bench;
            /// <summary>Keeps no picture: plays its events in real time and writes the trace, to hold one clock against another.</summary>
            public bool live;
        }
#pragma warning restore 0649

        static bool _running, _keepPlaying;
        static StringBuilder _log;
        static readonly List<string> _errors = new List<string>();
        static readonly List<Entity> _crowd = new List<Entity>();
        static readonly List<Entity> _mine = new List<Entity>();

        [MenuItem("Waning Border/Debug/Ledger Film: Launch (Yiel Lymwerra)")]
        public static void Launch()
        {
            Directory.CreateDirectory(Dir);
            if (!EditorApplication.isPlaying) { File.WriteAllText(Dir + "/launch.txt", "not playing"); return; }
            TheWaningBorder.Core.Replay.ReplayRecorder.Suppressed = true;   // a film must not push out a real replay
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
            string map = File.Exists(Dir + "/map.txt") ? File.ReadAllText(Dir + "/map.txt").Trim() : "";
            GameSettings.SelectedMapScene = map.Length > 0 ? map : Map;
            GameSettings.SpawnSeed = 20261223;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.BorderEnabled = false;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            string age = Dir + "/age.txt";                       // "0" to start in the Shelter; the films' matches start as the Alanthor
            GameSettings.StartAge = File.Exists(age) ? (SkirmishStartAge)int.Parse(File.ReadAllText(age)) : SkirmishStartAge.Age2;
            GameSettings.PerFactionStartCulture = false;
            GameSettings.StartCulture = Cultures.Alanthor;
            LobbyConfig.ApplyColorSelections();
            File.WriteAllText(Dir + "/launch.txt", "launching");
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        [MenuItem("Waning Border/Debug/Ledger Film: Run (Temp film.json)")]
        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            _log = new StringBuilder();
            _errors.Clear();
            var rig = UnityEngine.Object.FindFirstObjectByType<CameraController>();
            if (!EditorApplication.isPlaying || rig == null || _running) { Finish("FAILED: " + (_running ? "already running" : "needs a running match")); return; }
            var film = JsonUtility.FromJson<Film>(File.ReadAllText(Dir + "/film.json"));
            _running = true;
            _keepPlaying = film.keepPlaying;
            Survey();
            Application.logMessageReceived += OnLog;
            rig.StartCoroutine(Guard(Play(rig, film)));
        }

        /// <summary>The frames of a full take are a couple of gigabytes.</summary>
        [MenuItem("Waning Border/Debug/Ledger Film: Delete Frames")]
        public static void DeleteFrames()
        {
            int n = 0;
            if (Directory.Exists(Dir))
                foreach (string dir in Directory.GetDirectories(Dir))
                    foreach (string f in Directory.GetFiles(dir, "f_*.jpg")) { File.Delete(f); n++; }
            Debug.Log($"[LedgerFilm] deleted {n} frames");
        }

        /// <summary>What stands where, to place a shot by.</summary>
        static void Survey()
        {
            var lines = new List<string>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<TheWaningBorder.Core.EntityReference>(FindObjectsSortMode.None))
            {
                var box = new Bounds(r.transform.position, Vector3.zero);
                foreach (var part in r.GetComponentsInChildren<Renderer>()) box.Encapsulate(part.bounds);
                lines.Add($"{r.name} at {r.transform.position:F1} size {box.size:F1}");
            }
            lines.Sort();
            File.WriteAllLines(Dir + "/survey.txt", lines);
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning || _errors.Count >= 60) return;
            _errors.Add(type + ": " + message + "\n    " + (stack ?? "").Replace("\n", "\n    "));
        }

        static void Finish(string how)
        {
            _log.AppendLine(how);
            if (_errors.Count > 0) _log.AppendLine($"{_errors.Count} error(s) in the console:").AppendLine(string.Join("\n", _errors));
            File.WriteAllText(Dir + "/done.txt", _log.ToString());
            Debug.Log("[LedgerFilm] " + how);
        }

        /// <summary>A coroutine that throws just stops: say so, and put the clock back.</summary>
        static IEnumerator Guard(IEnumerator inner)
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
            Application.logMessageReceived -= OnLog;
            _running = false;
            Finish(how);
            if (!_keepPlaying) EditorApplication.isPlaying = false;
        }

        // ── one film ──────────────────────────────────────────────────────

        static IEnumerator Play(CameraController rig, Film film)
        {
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
            // The cursor lies somewhere over the picture: nobody is drawn lighter for it.
            foreach (var hover in UnityEngine.Object.FindObjectsByType<TheWaningBorder.UI.World.HoverTint>(FindObjectsSortMode.None)) hover.enabled = false;
            try
            {
                foreach (var shot in film.shots) yield return Take(em, cam, film, shot, rt, tex);
            }
            finally
            {
                rig.enabled = true;
                foreach (var hover in UnityEngine.Object.FindObjectsByType<TheWaningBorder.UI.World.HoverTint>(FindObjectsInactive.Include, FindObjectsSortMode.None)) hover.enabled = true;
                cam.fieldOfView = homeFov;
                QualitySettings.vSyncCount = vsync;
                ShaderUtil.allowAsyncCompilation = async;
                rt.Release();
                UnityEngine.Object.Destroy(rt);
                UnityEngine.Object.Destroy(tex);
            }
        }

        static IEnumerator Take(EntityManager em, Camera cam, Film film, Shot shot, RenderTexture rt, Texture2D tex)
        {
            string dir = Path.Combine(Dir, shot.name);
            Directory.CreateDirectory(dir);
            foreach (string old in Directory.GetFiles(dir, "f_*.jpg")) File.Delete(old);

            Clear(em);
            foreach (string line in shot.setup ?? new string[0]) Setup(em, line);
            var walk = new Walk(shot.path);
            bool ledger = shot.unit == "Ledger";
            var side = Side(shot.side);
            var unit = TheWaningBorder.Entities.UnitFactory.Create(em, shot.unit, Ground(walk.At(0f)), side);
            _mine.Add(unit);
            Trained(em, unit, side, shot.unit);
            if (ledger) Hush(em, unit, true);
            if (shot.face >= 0f)
            {
                var spawn = em.GetComponentData<LocalTransform>(unit);
                spawn.Rotation = quaternion.RotateY(math.radians(shot.face));
                em.SetComponentData(unit, spawn);
            }

            LedgerRig body = null;
            LedgerHero hero = null;
            GameObject view = null;
            for (int i = 0; i < 120 && view == null; i++)
            {
                yield return null;
                EntityViewManager.Instance?.TryGetView(unit, out view);
            }
            if (view == null) throw new System.InvalidOperationException(shot.name + ": the unit got no view");
            if (ledger)
            {
                body = view.GetComponent<LedgerRig>();
                hero = view.GetComponent<LedgerHero>();
                if (body == null) throw new System.InvalidOperationException(shot.name + ": the Ledger's prefab has no LedgerRig");
                hero.enabled = shot.game;
            }
            else if (!shot.game) throw new System.InvalidOperationException(shot.name + ": " + shot.unit + " needs a game shot");
            if (!shot.game)
            {
                body.autoUpdate = true;
                body.useLookAngle = false;
                body.SetPlayerColour(FactionColors.Get(Faction.Blue));
            }
            var lods = view.GetComponentInChildren<LODGroup>();
            if (lods != null && shot.lod >= 0) lods.ForceLOD(shot.lod);
            if (shot.hold) CommandRouter.IssueHoldPosition(em, unit, CommandSource.AI);
            if (shot.select)
            {
                TheWaningBorder.Input.SelectionSystem.AddToSelection(unit);
                foreach (var e in _crowd) if (em.GetComponentData<FactionTag>(e).Value == side) TheWaningBorder.Input.SelectionSystem.AddToSelection(e);
            }
            if (!shot.ui) HideUi();

            Time.timeScale = shot.timeScale;
            if (shot.bench) { yield return Bench(cam, film, shot, shot.follow ? view.transform.position : Vector3.zero); yield break; }
            if (shot.live) { yield return Watch(em, cam, film, shot, unit, side, view, dir); yield break; }
            float step = 1f / film.fps, dist = 0f;
            int warm = Mathf.RoundToInt(shot.warm * film.fps), total = Mathf.RoundToInt(shot.seconds * film.fps), kept = 0, order = 0, march = 0, next = 0;
            bool cast = false, dead = false;
            Vector3 place = view.transform.position;
            Vector3 feet = place;
            var eof = new WaitForEndOfFrame();
            Vector3 last = place; float fastest = 0f;
            var trace = shot.trace ? new StringBuilder() : null;

            for (int f = -warm; f < total; f++)
            {
                float t = f * step;

                // What the game does.
                if (!dead && em.Exists(unit))
                {
                    if (shot.cast >= 0f && t >= shot.cast && !cast) { cast = true; Hush(em, unit, false); }
                    if (shot.game)
                    {
                        for (; shot.orders != null && order + 2 < shot.orders.Length && t >= shot.orders[order]; order += 3)
                            CommandRouter.IssueMove(em, unit, Ground(new float2(shot.orders[order + 1], shot.orders[order + 2])), CommandSource.AI);
                        for (; shot.events != null && next < shot.events.Length && t >= F(shot.events[next].Split(' ')[0]); next++)
                        {
                            dead |= Do(em, unit, side, shot.events[next].Split(' '));
                            if (_met != Entity.Null) { unit = _met; _met = Entity.Null; }
                        }
                    }
                    else
                    {
                        dist += Key(shot.speed, t, 0f) * step * shot.timeScale;
                        var lt = em.GetComponentData<LocalTransform>(unit);
                        float2 at = walk.At(dist), ahead = walk.At(dist + 0.2f) - at;
                        lt.Position = Ground(at);
                        if (math.lengthsq(ahead) > 1e-5f) lt.Rotation = quaternion.LookRotationSafe(new float3(ahead.x, 0f, ahead.y), math.up());
                        em.SetComponentData(unit, lt);
                    }
                    if (shot.die >= 0f && t >= shot.die) { dead = true; Kill(em, unit); }
                }
                for (; shot.crowd != null && march + 2 < shot.crowd.Length && t >= shot.crowd[march]; march += 3) March(em, new float2(shot.crowd[march + 1], shot.crowd[march + 2]));

                yield return null;   // the view has followed the entity
                if (!dead && EntityViewManager.Instance.TryGetView(unit, out var now) && now != null) view = now;   // "age" gives it a new one

                if (!shot.game && !dead)
                {
                    body.operate = Step(shot.operate, t, 0f);
                    body.fold = Step(shot.fold, t, 0f);
                    body.power = Step(shot.power, t, 1f);
                    body.useLookAngle = shot.look != null && shot.look.Length > 1;
                    if (body.useLookAngle) body.lookAngle = Key(shot.look, t, 0f);
                }

                if (view != null) feet = view.transform.position;
                float ease = f <= -warm + 1 || shot.lag <= 0f ? 1f : 1f - Mathf.Exp(-step * shot.timeScale / shot.lag);
                place = Vector3.Lerp(place, feet, ease);
                fastest = Mathf.Max(fastest, (feet - last).magnitude / (step * shot.timeScale));
                trace?.AppendLine($"{t:0.000} {(feet - last).magnitude / (step * shot.timeScale):0.00} m/s {Doing(em, unit, view)}");
                last = feet;
                Aim(cam, shot, t, shot.follow ? place : Vector3.zero);

                yield return eof;
                bool keep = f >= 0 && f % film.every == 0;
                if (!keep && f != -1) continue;   // one frame before the first, for the shaders
                if (shot.ui && keep)
                {
                    var screen = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes($"{dir}/f_{f:D4}.jpg", screen.EncodeToJPG(film.quality));
                    UnityEngine.Object.Destroy(screen);
                    kept++;
                    continue;
                }
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                if (!keep) continue;
                var before = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, film.width, film.height), 0, 0);
                tex.Apply();
                RenderTexture.active = before;
                File.WriteAllBytes($"{dir}/f_{f:D4}.jpg", tex.EncodeToJPG(film.quality));
                kept++;
            }

            if (trace != null) File.WriteAllText(dir + "/trace.txt", trace.ToString());
            var smr = view != null ? view.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            _log.AppendLine($"{shot.name}: {kept} frames, view scale {(view != null ? view.transform.localScale.x : 0f):F3}, fastest {fastest:F2} m/s, " +
                            $"click box {(view != null && view.TryGetComponent<BoxCollider>(out var box) ? box.bounds.size.ToString("F1") : "none")}, at {feet:F1}");
            if (smr != null && lods != null && shot.lod >= 0) lods.ForceLOD(-1);
            Time.timeScale = 1f;
            File.WriteAllText(Dir + "/progress.txt", _log.ToString());
        }

        static IEnumerator Watch(EntityManager em, Camera cam, Film film, Shot shot, Entity unit, Faction side, GameObject view, string dir)
        {
            Time.captureFramerate = 0;
            var trace = new StringBuilder();
            int next = 0;
            for (float start = Time.time + shot.warm; Time.time - start < shot.seconds;)
            {
                for (; shot.events != null && next < shot.events.Length && Time.time - start >= F(shot.events[next].Split(' ')[0]); next++) Do(em, unit, side, shot.events[next].Split(' '));
                Aim(cam, shot, 0f, view != null ? view.transform.position : Vector3.zero);
                yield return null;
                trace.AppendLine($"{Time.time - start:0.000} {Doing(em, unit, view)}");
            }
            File.WriteAllText(dir + "/trace.txt", trace.ToString());
            _log.AppendLine($"{shot.name}: watched for {shot.seconds} s");
            Time.timeScale = 1f;
            Time.captureFramerate = film.fps;
            File.WriteAllText(Dir + "/progress.txt", _log.ToString());
        }

        /// <summary>What a frame takes on the processor and on the card, the camera standing still.</summary>
        static IEnumerator Bench(Camera cam, Film film, Shot shot, Vector3 from)
        {
            Aim(cam, shot, 0f, from);
            Time.captureFramerate = 0;
            for (float t = 0f; t < shot.warm; t += Time.unscaledDeltaTime) yield return null;
            int frames = 0; double all = 0, cpu = 0, gpu = 0; int timed = 0;
            var timing = new FrameTiming[1];
            for (float t = 0f; t < shot.seconds; t += Time.unscaledDeltaTime)
            {
                Aim(cam, shot, 0f, from);
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                frames++; all += Time.unscaledDeltaTime * 1000.0;
                if (FrameTimingManager.GetLatestTimings(1, timing) == 1) { timed++; cpu += timing[0].cpuMainThreadFrameTime; gpu += timing[0].gpuFrameTime; }
            }
            Time.captureFramerate = film.fps;
            int seen = 0;
            foreach (var r in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None)) if (r.isVisible) seen++;
            _log.AppendLine($"{shot.name}: {all / Mathf.Max(1, frames):0.00} ms a frame over {frames} frames; main thread {cpu / Mathf.Max(1, timed):0.00} ms, card {gpu / Mathf.Max(1, timed):0.00} ms; {seen} skinned meshes in view");
            Time.timeScale = 1f;
            File.WriteAllText(Dir + "/progress.txt", _log.ToString());
        }

        // ── the set ───────────────────────────────────────────────────────

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static float3 Ground(float2 p) => new float3(p.x, TerrainUtility.GetHeight(p.x, p.y), p.y);

        static void HideUi()
        {
            ProportionVideoProbe.HideUi();
            // An income figure that was up at that moment would hang there for good.
            foreach (var t in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None)) t.gameObject.SetActive(false);
        }

        static string Doing(EntityManager em, Entity unit, GameObject view)
        {
            var line = new StringBuilder();
            if (em.Exists(unit))
            {
                if (em.HasComponent<Health>(unit)) line.Append($"hp {em.GetComponentData<Health>(unit).Value} ");
                if (em.HasComponent<Damage>(unit)) line.Append($"damage {em.GetComponentData<Damage>(unit).Value} ");
                if (em.HasComponent<ArcherState>(unit)) { var bow = em.GetComponentData<ArcherState>(unit); line.Append($"reload {bow.CooldownTimer:0.000} aim {bow.AimTimer:0.000} "); }
                if (em.HasComponent<ChargedShotState>(unit)) { var held = em.GetComponentData<ChargedShotState>(unit); line.Append($"charged {held.Phase} in {held.CooldownRemaining:0.0} "); }
                if (em.HasComponent<AttackCooldown>(unit)) line.Append($"cooldown {em.GetComponentData<AttackCooldown>(unit).Timer:0.00} ");
                if (em.HasComponent<Target>(unit))
                {
                    var foe = em.GetComponentData<Target>(unit).Value;
                    line.Append(foe == Entity.Null || !em.Exists(foe) ? "no target " : $"target {foe.Index} at {math.distance(em.GetComponentData<LocalTransform>(foe).Position, em.GetComponentData<LocalTransform>(unit).Position):0.00} m hp {(em.HasComponent<Health>(foe) ? em.GetComponentData<Health>(foe).Value : -1)} ");
                }
            }
            var animator = view != null ? view.GetComponentInChildren<Animator>() : null;
            if (animator != null && animator.isActiveAndEnabled)
                for (int l = 0; l < animator.layerCount; l++)
                {
                    var now = animator.GetCurrentAnimatorStateInfo(l);
                    string name = "?";
                    foreach (var n in new[] { "Idle", "Move", "Attack", "Hold", "Death" }) if (now.IsName(n)) name = n;
                    line.Append($"| {name} {now.normalizedTime * now.length:0.000} s{(animator.IsInTransition(l) ? " >" + animator.GetNextAnimatorStateInfo(l).normalizedTime * animator.GetNextAnimatorStateInfo(l).length : "")} ");
                }
            return line.ToString();
        }

        static Faction Side(string name) => System.Enum.TryParse<Faction>(name, true, out var f) ? f : Faction.Blue;

        static void Kill(EntityManager em, Entity unit)
        {
            var hp = em.GetComponentData<Health>(unit);
            hp.Value = 0;
            em.SetComponentData(unit, hp);
        }

        /// <summary>Who the shot is about from now on, after "meet".</summary>
        static Entity _met;
        static Entity _built;

        /// <summary>One event of a game shot. True: it has killed the unit.</summary>
        static bool Do(EntityManager em, Entity unit, Faction side, string[] a)
        {
            switch (a[1])
            {
                case "move": CommandRouter.IssueMove(em, unit, Ground(new float2(F(a[2]), F(a[3]))), CommandSource.AI); break;
                case "attack": CommandRouter.IssueAttack(em, unit, _crowd[int.Parse(a[2])], CommandSource.AI); break;
                case "stop": CommandRouter.IssueStop(em, unit, CommandSource.AI); break;
                case "tech": TheWaningBorder.Economy.FactionResearchState.Instance.CompleteResearch(a.Length > 3 ? Side(a[3]) : side, a[2]); break;
                case "level": TheWaningBorder.Buildings.FactionBuildingLevels.Raise(em, a.Length > 4 ? Side(a[4]) : side, a[2], byte.Parse(a[3])); break;
                case "charge":
                    foreach (var e in _crowd)
                        if (em.Exists(e) && em.GetComponentData<FactionTag>(e).Value == Side(a[4])) CommandRouter.IssueAttackMove(em, e, Ground(new float2(F(a[2]), F(a[3]))), CommandSource.AI);
                    break;
                case "age": TheWaningBorder.Work.AgeUpUnitSwap.Convert(em, side, Cultures.Alanthor); break;
                case "capital":
                    TheWaningBorder.Input.SelectionSystem.ClearSelection();
                    foreach (var r in UnityEngine.Object.FindObjectsByType<TheWaningBorder.Core.EntityReference>(FindObjectsSortMode.None))
                        if (em.Exists(r.Entity) && em.HasComponent<HallTag>(r.Entity) && em.GetComponentData<FactionTag>(r.Entity).Value == side)
                            TheWaningBorder.Input.SelectionSystem.AddToSelection(r.Entity);
                    break;
                case "pick":                                     // the setup's last building, for its buttons
                    TheWaningBorder.Input.SelectionSystem.ClearSelection();
                    TheWaningBorder.Input.SelectionSystem.AddToSelection(_built);
                    break;
                case "train":                                    // the order the button gives
                    foreach (var r in UnityEngine.Object.FindObjectsByType<TheWaningBorder.Core.EntityReference>(FindObjectsSortMode.None))
                        if (em.Exists(r.Entity) && em.HasComponent<HallTag>(r.Entity) && em.GetComponentData<FactionTag>(r.Entity).Value == side)
                        {
                            CommandRouter.IssueTrain(em, r.Entity, a[2]);
                            _log.AppendLine($"  ordered a {a[2]} at {r.name}, {r.transform.position:F1}");
                        }
                    break;
                case "meet":                                     // a Scout that came out of a building, not one of the film's own
                    foreach (var v in UnityEngine.Object.FindObjectsByType<ScoutVisual>(FindObjectsSortMode.None))
                    {
                        var r = v.GetComponentInParent<TheWaningBorder.Core.EntityReference>();
                        if (r == null || !em.Exists(r.Entity) || _mine.Contains(r.Entity)) continue;
                        var whose = em.GetComponentData<FactionTag>(r.Entity).Value;
                        var skin = v.GetComponentInChildren<SkinnedMeshRenderer>();
                        _log.AppendLine($"  {whose} has {r.name} at {r.transform.position:F1}: {AssetDatabase.GetAssetPath(skin.sharedMesh)}, wears {skin.sharedMaterial.name}, texture {skin.sharedMaterial.GetTexture("_BaseMap").name}");
                        if (whose == side) _met = r.Entity;
                    }
                    break;
                case "die":
                    if (a.Length > 2) foreach (var e in _crowd) if (em.Exists(e)) Kill(em, e);
                    Kill(em, unit);
                    return true;
                default: throw new System.ArgumentException("no such event: " + a[1]);
            }
            return false;
        }

        /// <summary>Keeps it from casting Automate Facility on whatever building is near.</summary>
        static void Hush(EntityManager em, Entity unit, bool on)
        {
            var cd = em.GetComponentData<AbilityCooldowns>(unit);
            cd.Set(0, on ? 9999f : 0f);
            em.SetComponentData(unit, cd);
        }

        static void Clear(EntityManager em)
        {
            TheWaningBorder.Input.SelectionSystem.ClearSelection();
            foreach (var e in _mine)
            {
                if (!em.Exists(e)) continue;
                if (EntityViewManager.Instance != null && EntityViewManager.Instance.TryGetView(e, out var go) && go != null)
                {
                    EntityViewManager.Instance.UnregisterView(e);   // or it would die on camera in the next shot
                    UnityEngine.Object.Destroy(go);
                }
                em.DestroyEntity(e);
            }
            _mine.Clear();
            _crowd.Clear();
        }

        /// <summary>It has what its side has researched, as if it had come out of a building.</summary>
        static void Trained(EntityManager em, Entity unit, Faction side, string id) => AlanthorActiveHelper.ApplySpawnPassives(em, unit, side, id);

        static void Setup(EntityManager em, string line)
        {
            var a = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (a.Length == 0) return;
            var side = Side(a[0] == "unit" && a.Length > 5 ? a[5] : a[0] == "building" && a.Length > 4 ? a[4] : "Blue");
            if (a[0] == "unit")
            {
                int n = int.Parse(a[2]), columns = a.Length > 7 ? int.Parse(a[7]) : 5;
                float gap = a.Length > 6 ? F(a[6]) : 1.6f;
                for (int i = 0; i < n; i++)
                {
                    var e = TheWaningBorder.Entities.UnitFactory.Create(em, a[1], Ground(new float2(F(a[3]) + i % columns * gap, F(a[4]) + i / columns * gap)), side);
                    if (e == Entity.Null) continue;
                    _mine.Add(e); _crowd.Add(e);
                    Trained(em, e, side, a[1]);
                    if (a.Length <= 8) continue;
                    var at = em.GetComponentData<LocalTransform>(e);
                    at.Rotation = quaternion.RotateY(math.radians(F(a[8])));
                    em.SetComponentData(e, at);
                }
            }
            else if (a[0] == "building")
            {
                var e = TheWaningBorder.Entities.BuildingFactory.Create(em, a[1], Ground(new float2(F(a[2]), F(a[3]))), side);
                if (e != Entity.Null) { _mine.Add(e); _built = e; }
            }
            else if (a[0] == "hold")
            {
                foreach (var e in _crowd) if (em.GetComponentData<FactionTag>(e).Value == Side(a[1])) CommandRouter.IssueHoldPosition(em, e, CommandSource.AI);
            }
            else if (a[0] == "level") TheWaningBorder.Buildings.FactionBuildingLevels.Raise(em, Side(a[3]), a[1], byte.Parse(a[2]));
            else if (a[0] == "tech") TheWaningBorder.Economy.FactionResearchState.Instance.CompleteResearch(Side(a[2]), a[1]);
        }

        /// <summary>The whole crowd by the same step, so it keeps its shape.</summary>
        static void March(EntityManager em, float2 by)
        {
            foreach (var e in _crowd)
            {
                if (!em.Exists(e)) continue;
                float3 p = em.GetComponentData<LocalTransform>(e).Position;
                CommandRouter.IssueMove(em, e, Ground(p.xz + by), CommandSource.AI);
            }
        }

        // ── keys ──────────────────────────────────────────────────────────

        /// <summary>Straight between keys.</summary>
        static float Key(float[] k, float t, float none)
        {
            if (k == null || k.Length < 2) return none;
            int i = 0;
            while (i + 3 < k.Length && t >= k[i + 2]) i += 2;
            if (i + 3 >= k.Length || t <= k[i]) return k[i + 1];
            return Mathf.Lerp(k[i + 1], k[i + 3], Mathf.InverseLerp(k[i], k[i + 2], t));
        }

        /// <summary>The last key passed. LedgerRig eases between states itself.</summary>
        static float Step(float[] k, float t, float none)
        {
            float v = none;
            for (int i = 0; k != null && i + 1 < k.Length; i += 2) if (t >= k[i]) v = k[i + 1];
            return v;
        }

        static void Aim(Camera cam, Shot shot, float t, Vector3 from)
        {
            const int N = 8;
            var k = shot.camera;
            if (k == null || k.Length < N) return;
            int keys = k.Length / N, i = 0;
            while (i < keys - 2 && t >= k[(i + 1) * N]) i++;
            var v = new float[N];
            if (keys == 1) { for (int c = 0; c < N; c++) v[c] = k[c]; }
            else
            {
                // Smooth through the middle keys, at rest at both ends.
                float a = k[i * N], b = k[(i + 1) * N], u = Mathf.Clamp01((t - a) / Mathf.Max(0.001f, b - a)), u2 = u * u, u3 = u2 * u;
                for (int c = 1; c < N; c++)
                {
                    float p1 = k[i * N + c], p2 = k[(i + 1) * N + c];
                    float m1 = i > 0 ? (p2 - k[(i - 1) * N + c]) / (b - k[(i - 1) * N]) * (b - a) : 0f;
                    float m2 = i < keys - 2 ? (k[(i + 2) * N + c] - p1) / (k[(i + 2) * N] - a) * (b - a) : 0f;
                    v[c] = (2f * u3 - 3f * u2 + 1f) * p1 + (u3 - 2f * u2 + u) * m1 + (3f * u2 - 2f * u3) * p2 + (u3 - u2) * m2;
                }
            }
            Vector3 eye = from + new Vector3(v[1], v[2], v[3]), to = from + new Vector3(v[4], v[5], v[6]);
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to - eye, Vector3.up));
            cam.fieldOfView = v[7];
        }

        /// <summary>A smooth line through points, walked by distance.</summary>
        sealed class Walk
        {
            readonly List<float2> _p = new List<float2>();
            readonly List<float> _d = new List<float>();

            public Walk(float[] xz)
            {
                var k = new List<float2>();
                for (int i = 0; xz != null && i + 1 < xz.Length; i += 2) k.Add(new float2(xz[i], xz[i + 1]));
                if (k.Count == 0) k.Add(float2.zero);
                if (k.Count == 1) { _p.Add(k[0]); _d.Add(0f); return; }
                for (int s = 0; s < k.Count - 1; s++)
                {
                    float2 a = k[math.max(0, s - 1)], b = k[s], c = k[s + 1], d = k[math.min(k.Count - 1, s + 2)];
                    for (int j = 0; j < 40; j++)
                    {
                        float u = j / 40f, u2 = u * u, u3 = u2 * u;
                        Add(0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * u2 + (3f * b - a - 3f * c + d) * u3));
                    }
                }
                Add(k[k.Count - 1]);
            }

            void Add(float2 p)
            {
                _d.Add(_p.Count == 0 ? 0f : _d[_d.Count - 1] + math.distance(p, _p[_p.Count - 1]));
                _p.Add(p);
            }

            public float2 At(float dist)
            {
                if (_p.Count == 1 || dist <= 0f) return _p[0];
                int lo = 0, hi = _d.Count - 1;
                if (dist >= _d[hi]) return _p[hi];
                while (hi - lo > 1) { int mid = (lo + hi) / 2; if (_d[mid] <= dist) lo = mid; else hi = mid; }
                return math.lerp(_p[lo], _p[hi], (dist - _d[lo]) / math.max(1e-5f, _d[hi] - _d[lo]));
            }
        }
    }
}
