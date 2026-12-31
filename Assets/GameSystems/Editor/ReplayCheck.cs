// ReplayCheck.cs
// Is the simulation the same the second time, and does a saved game keep all of it? What
// HeadlessBatch checks in a built player (-twbReplay, -twbOracle, -twbResume;
// docs/Design/Replays_And_Saves.md), here in the editor, for which nothing has to be built.
//   Waning Border > Debug > Replay Check: Run      (play mode) does what
//       Temp/replay-check/orders.txt says, one order a line:
//         match <scene> <players> <seed> <speed> <until s> [save at s]
//                                computer players only, recorded and traced. The save is made at the
//                                first moment after that at which creatures of the curse are linked,
//                                and twice, as somebody does who saves again in the same pause
//         verify                 that match's replay, flat out: every hash it recorded against the world,
//                                and where they part, what it is that is not the same
//         verify <tick>          the same with one more save made at that tick. It NEED NOT be the same
//         verify shuffle         the same while the units and buildings are shuffled in memory every second.
//                                It NEED NOT be the same either (who strikes first in a fight goes by the
//                                order they lie in): what it tells, as after a match in the same run, is
//                                what goes by that order, and most of it should not (Core/StableOrder.cs)
//         resume <seconds>       the save as a player loads it: is everything back that was there when it
//                                was made, and is what follows, saved once more in the middle of it, the
//                                same in its own replay
//         resume <seconds> stay  the same, but it ends in the loaded match, to look at it
//         resume <seconds> quick its replay begins with the load, not with the match that was saved
//         oracle                 the save, and from there the rest of the first match's replay. It
//                                NEED NOT be the same: paths are found anew after a load (§ 3)
//         use <replay> [save]    those of an earlier run (of the same code) in place of a match, or
//                                a match somebody has played; they are left where they are
//         books                  who hit whom with what and who died by whose hand, written down
//                                while a replay is watched (ReplayCheck.Books.cs)
//         curse <field>=<value> ...     numbers of BorderSettings, until the run ends;
//                                army=<c>,<v>,<g>: every army of Crystallings, Veilstingers and
//                                Godsplinters in this proportion, whatever the minute
//         marches, march, closeups      do marches get anywhere (ReplayCheck.Marches.cs)
//         heroes <s>             those of the four Feraldis sects take part (ReplayCheck.Heroes.cs)
//         skills <s>             the Siege Yard's skills and the giants' runes do (ReplayCheck.Skills.cs)
//         towers <s>             Watch Towers into Battle Towers, a Vault by the fifth (ReplayCheck.Towers.cs)
//         runai <s>              the Runai's Fortress: balloons, Workers with a sling (ReplayCheck.Runai.cs)
//         fallen <s>             Revive, The Great Rewind and the list of the dead (ReplayCheck.Fallen.cs)
//         guild <s>              two Guildmasters, one against the other (ReplayCheck.Guildmaster.cs)
//         trade <s>              the Runai's caravans in a computer player's hands: every s seconds what
//                                each side earns, and with what (ReplayCheck.Trade.cs)
//         keep                   leaves the replay and the save where they are. Given before a match, a built
//                                game can play its save on (-twbResume), and a second one can check that
//                                (-twbOracle). The two never match the editor's own run to the last decimal
//         stop                   leaves play mode
//       and writes Temp/replay-check/done.txt when it is through (progress.txt until then), and every
//       thing that was not the same where two runs parted into parted.txt.
//       The matches' logs are in logs/checks.

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Diagnostics;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Core.Replay;
using TheWaningBorder.Core.Save;
using TheWaningBorder.Multiplayer;
using TheWaningBorder.Navigation;
using TheWaningBorder.UI.Menus;
using BorderSettings = TheWaningBorder.Data.Border.BorderSettings;

namespace TheWaningBorder.EditorTools
{
    public static partial class ReplayCheck
    {
        const string Dir = "Temp/replay-check";

        static StringBuilder _log;
        static IEnumerator _run;
        static string _replay, _save;
        static Snap _saved;
        static readonly List<string> _errors = new List<string>();
        static readonly List<System.Action> _back = new List<System.Action>();

        [MenuItem("Waning Border/Debug/Replay Check: Run (Temp orders.txt)")]
        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            if (_run != null) return;
            File.Delete(Dir + "/done.txt");
            _log = new StringBuilder();
            _errors.Clear();
            if (!EditorApplication.isPlaying) { _log.AppendLine("needs play mode"); Finish(); return; }
            _run = Play(File.ReadAllLines(Dir + "/orders.txt"));
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Step;
        }

        // Not a coroutine: every order loads a scene, and nothing in one lives through that.
        static void Step()
        {
            bool more = false;
            // The console's Error Pause would hold the match while this goes on waiting for it.
            if (EditorApplication.isPaused) EditorApplication.isPaused = false;
            try { more = EditorApplication.isPlaying && _run.MoveNext(); }
            catch (System.Exception e) { _log.AppendLine("broke off: " + e); }
            if (!more) Finish();
        }

        static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning || _errors.Count >= 40) return;
            _errors.Add($"{type} at {SimClock.Now:F1} s: {message}");
        }

        static void Finish()
        {
            EditorApplication.update -= Step;
            Application.logMessageReceived -= OnLog;
            _run = null;
            for (int i = _back.Count - 1; i >= 0; i--) _back[i]();
            _back.Clear();
            Time.timeScale = 1f;
            _log.AppendLine($"{_errors.Count} error(s) in the console").AppendLine(string.Join("\n", _errors));
            File.WriteAllText(Dir + "/done.txt", _log.ToString());
        }

        static void Say(string what)
        {
            _log.AppendLine(what);
            File.WriteAllText(Dir + "/progress.txt", _log.ToString());
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        static IEnumerator Play(string[] orders)
        {
            bool keep = false, stop = false;
            // A check must not push out a real replay, or the logs of a real match.
            MatchLogSession.Under = "checks";
            _back.Add(() => MatchLogSession.Under = null);
            // The Profiler, when its window records, reads back every object that a frame makes. On the
            // frame in which a large save was loaded that took the whole editor down (2026-12-30).
            bool profiled = UnityEditorInternal.ProfilerDriver.enabled;
            UnityEditorInternal.ProfilerDriver.enabled = false;
            _back.Add(() => UnityEditorInternal.ProfilerDriver.enabled = profiled);
            var recorder = ReplayRecorderConfig.I;
            int kept = recorder.replaysKept;
            bool suppressed = ReplayRecorder.Suppressed;
            recorder.replaysKept = 100000;
            ReplayRecorder.Suppressed = false;
            _back.Add(() => { recorder.replaysKept = kept; ReplayRecorder.Suppressed = suppressed; });
            _replay = _save = null;
            _saved = null;
            _marches = _closeUps = 0f;
            _books = false;
            _sent.Clear();

            _seconds.Clear();
            _back.Add(() => { LockstepManager.Hashed -= Keep; LockstepManager.Hashed -= Hold; LockstepManager.Hashed -= Shuffle; _seconds.Clear(); });

            foreach (string order in orders)
            {
                var p = order.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0 || p[0].StartsWith("#")) continue;
                IEnumerator doing = null;
                if (p[0] == "match") doing = Match(p[1], (int)F(p[2]), (int)F(p[3]), F(p[4]), F(p[5]), p.Length > 6 ? F(p[6]) : 0f);
                else if (p[0] == "verify") doing = Watch(order, _replay, null, p.Length > 1 && p[1] != "shuffle" ? (int)F(p[1]) : 0, p.Length > 1 && p[1] == "shuffle");
                else if (p[0] == "oracle") doing = Watch("oracle", _replay, _save);
                else if (p[0] == "resume") doing = Resume(F(p[1]), p.Length > 2 && p[2] == "stay", p.Length > 2 && p[2] == "quick");
                else if (p[0] == "curse") Curse(p);
                else if (p[0] == "use") { _replay = Path.GetFullPath(p[1]); _save = p.Length > 2 ? Path.GetFullPath(p[2]) : null; keep = true; }
                else if (p[0] == "books") _books = true;
                else if (p[0] == "marches") { _marches = F(p[1]); File.Delete(Dir + "/marches.txt"); }
                else if (p[0] == "closeups") { _closeUps = F(p[1]); _within = p.Length > 2 ? F(p[2]) : 0.7f; _told = 0; File.Delete(Dir + "/closeups.txt"); }
                else if (p[0] == "march") March_(p);
                else if (p[0] == "heroes") Heroes(F(p[1]));
                else if (p[0] == "skills") Skills(F(p[1]));
                else if (p[0] == "towers") Towers(F(p[1]));
                else if (p[0] == "runai") Runai(F(p[1]));
                else if (p[0] == "trade") Trade(F(p[1]));
                else if (p[0] == "fallen") FallenMen(F(p[1]));
                else if (p[0] == "guild") Guild(F(p[1]));
                else if (p[0] == "keep") keep = true;
                else if (p[0] == "stop") stop = true;
                else Say("? " + order);
                while (doing != null && doing.MoveNext()) yield return null;
            }

            if (!keep)
                foreach (string made in new[] { _replay, _save })
                    if (made != null) File.Delete(made);
            if (stop) EditorApplication.isPlaying = false;
        }

        /// <summary>Its numbers are an asset's: they go back when the run ends.</summary>
        static void Curse(string[] p)
        {
            var cfg = BorderSettings.Get();
            for (int i = 1; i < p.Length; i++)
            {
                var pair = p[i].Split('=');
                if (pair[0] == "army")
                {
                    var n = pair[1].Split(',');
                    foreach (var tier in cfg.tiers)
                    {
                        var (one, c, v, g) = (tier, tier.crystallings, tier.veilstingers, tier.godsplinters);
                        _back.Add(() => (one.crystallings, one.veilstingers, one.godsplinters) = (c, v, g));
                        (tier.crystallings, tier.veilstingers, tier.godsplinters) = ((int)F(n[0]), (int)F(n[1]), (int)F(n[2]));
                    }
                    continue;
                }
                var field = cfg.GetType().GetField(pair[0]);
                if (field == null) { Say("curse: no " + pair[0]); continue; }
                object was = field.GetValue(cfg);
                _back.Add(() => field.SetValue(cfg, was));
                field.SetValue(cfg, field.FieldType == typeof(int) ? (object)(int)F(pair[1]) : F(pair[1]));
            }
            Say(string.Join(" ", p));
        }

        // ─── The three runs ───────────────────────────────────────────────

        static IEnumerator Match(string scene, int players, int seed, float speed, float until, float saveAt)
        {
            for (var back = Menu(); back.MoveNext();) yield return null;
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TutorialActive = false;
            GameSettings.TotalPlayers = players;
            LobbyConfig.SetupSinglePlayer(players);
            for (int i = 0; i < players; i++)
            {
                LobbyConfig.Slots[i].Type = SlotType.AI;
                LobbyConfig.Slots[i].AIDifficulty = LobbyAIDifficulty.Expert;
                LobbyConfig.Slots[i].TeamIndex = global::Alliances.NoTeam;
                LobbyConfig.Slots[i].StartIndex = i;
            }
            LobbyConfig.ApplyColorSelections();
            GameSettings.SelectedMapScene = scene;
            GameSettings.SpawnSeed = seed;
            GameSettings.FogOfWarEnabled = true;
            GameSettings.BorderEnabled = true;
            GameSettings.IsObserver = true;
            GameSettings.StartAge = SkirmishStartAge.Age2;
            GameSettings.StartCulture = Cultures.Alanthor;
            GameSettings.PerFactionStartCulture = _heroesAt > 0f || _skillsAt > 0f || _runaiAt > 0f || _tradeEvery > 0f;
            for (int i = 0; i < GameSettings.FactionStartCulture.Length; i++) GameSettings.FactionStartCulture[i] = i != (int)Ours ? Cultures.Alanthor : _runaiAt > 0f || _tradeEvery > 0f ? Cultures.Runai : Cultures.Feraldis;
            LoadingScreen.Show(scene);
            for (var wait = Begins(); wait.MoveNext();) yield return null;

            _seconds.Clear();
            LockstepManager.Hashed += Keep;
            var trace = new GameObject("MapTrace of a check", typeof(MapTrace));
            Object.DontDestroyOnLoad(trace);
            var seen = new Seen();
            MarchesBegin();
            float next = 0f, began = Time.realtimeSinceStartup;
            while (SimClock.Now < until && !MatchLifecycle.MatchDecided)
            {
                if (Time.timeScale != Speed(speed)) Time.timeScale = Speed(speed);
                if (SimClock.Now >= next)
                {
                    next = SimClock.Now + 0.5f;
                    seen.Look();
                    File.WriteAllText(Dir + "/progress.txt", _log + $"match: at {SimClock.Now:F0} s, {seen}\n");
                }
                WatchMarches();
                // In the middle of something: that is what a save has to keep.
                bool busy = _guildAt > 0f ? CoinsLie() : _skillsAt > 0f ? Announced() : _towersAt > 0f ? Converting() : _runaiAt > 0f ? InTheAir() : seen.Busy || _heroesAt > 0f || _fallenAt > 0f;
                if (saveAt > 0f && _save == null && SimClock.Now >= saveAt && (busy || SimClock.Now >= saveAt + 90f))
                {
                    ForABuiltGame();
                    if (SaveGameWriter.Save("replay check, first", out string first, out string error) && SaveGameWriter.Save("replay check", out string path, out error)) { File.Delete(first); _save = path; _saved = new Snap(); Say($"saved twice at {SimClock.Now:F1} s with {seen.Now}"); }
                    else { saveAt = 0f; Say("could not save: " + error); }
                }
                yield return null;
            }
            Say($"match: {SimClock.Now:F0} s of {scene} in {Time.realtimeSinceStartup - began:F0} s, decided {MatchLifecycle.MatchDecided}; {seen}");
            LockstepManager.Hashed -= Keep;
            Object.Destroy(trace);
            _replay = ReplayRecorder.LastPath;
            for (var back = Menu(); back.MoveNext();) yield return null;
            Say($"replay {_replay}, closed {!ReplayRecorder.IsRecording}");
        }

        /// <summary>Unity's physics keeps a thing in the editor's world that a built game does not know: with it in the
        /// save, a built game loads an empty world. So a save that was kept (keep) can be played on there: -twbResume.</summary>
        static void ForABuiltGame()
        {
            var type = System.Type.GetType("Unity.Physics.PhysicsAnalyticsSingleton, Unity.Physics") ?? System.Type.GetType("Unity.Physics.Systems.PhysicsAnalyticsSingleton, Unity.Physics");
            if (type == null) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            using var query = em.CreateEntityQuery(ComponentType.ReadOnly(type));
            em.DestroyEntity(query);
        }

        /// <summary>The replay from its beginning, or from a save made in the middle of it.</summary>
        static IEnumerator Watch(string what, string replay, string save, int saveAt = 0, bool shuffle = false, bool kept = false, int begin = 0)
        {
            for (var back = Menu(); back.MoveNext();) yield return null;
            bool ready = save == null ? ReplaySession.Prepare(replay, ReplayMode.Watch, out string error) : ReplaySession.PrepareWatchFromSave(save, replay, out error);
            if (!ready) { Say($"{what}: could not begin: {error}"); yield break; }
            if (begin > 0) ReplaySession.SeekAfterRestart = begin;   // as somebody does who jumps there
            ReplaySession.Unthrottled = true;
            int from = begin > 0 ? begin : ReplaySession.StartTick;
            LoadingScreen.Show(GameSettings.SelectedMapScene);
            _parted = (replay != _replay && !kept) || saveAt > 0;
            LockstepManager.Hashed += Hold;
            if (saveAt > 0) { _seconds.Clear(); LockstepManager.Hashed += Keep; }
            if (shuffle) LockstepManager.Hashed += Shuffle;
            for (var wait = Begins(); wait.MoveNext();) yield return null;
            float began = Time.realtimeSinceStartup;
            var seen = new Seen();
            MarchesBegin();
            BooksBegin();
            while (!ReplaySession.Ended && Time.realtimeSinceStartup - began < 1800f)
            {
                // Tick by tick up to the one asked for, and while somebody is watched; flat out it does many in a frame.
                int at = LockstepManager.Instance != null ? LockstepManager.Instance.CurrentTick : 0;
                ReplaySession.Unthrottled = (saveAt <= 0 || at < saveAt - 60) && _watched == Entity.Null;
                ReplaySession.Speed = ReplaySession.Unthrottled ? 1f : 0.5f;
                if (saveAt > 0 && at >= saveAt)
                {
                    saveAt = 0;
                    bool saved = SaveGameWriter.SaveSnapshotForHarness("replay check, in between", out string path, out string why);
                    Say(saved ? $"saved at tick {at} of the replay" : "could not save: " + why);
                    if (saved) File.Delete(path);
                }
                WatchMarches(send: false);
                seen.Look();
                File.WriteAllText(Dir + "/progress.txt", _log + $"{what}: tick {ReplaySession.CurrentTick} of {ReplaySession.StopTick}, {ReplaySession.HashesVerified} as they were, diverged {ReplaySession.Diverged}\n");
                yield return null;
            }
            BooksEnd();
            // Its end screen has to come up here: in the menu the same signal is a timer that
            // leads back to the menu, out of whatever has begun by then (SimSignalPump).
            for (int i = 0; i < 90; i++) yield return null;
            LockstepManager.Hashed -= Hold;
            LockstepManager.Hashed -= Keep;
            LockstepManager.Hashed -= Shuffle;
            int hashes = 0;
            foreach (int tick in ReplaySession.File.Hashes.Keys) if (tick >= from) hashes++;
            Say($"{what}: {(ReplaySession.Diverged ? $"NOT THE SAME from tick {ReplaySession.DivergedTick} on" : ReplaySession.Ended ? "the same" : "never came to its end")}, {ReplaySession.HashesVerified} of {hashes} hashes from tick {from} on, {Time.realtimeSinceStartup - began:F0} s; {seen}");
            for (var back = Menu(); back.MoveNext();) yield return null;
        }

        static IEnumerator Resume(float seconds, bool stay, bool quick)
        {
            for (var back = Menu(); back.MoveNext();) yield return null;
            if (!ReplaySession.Prepare(_save, ReplayMode.Resume, out string error)) { Say("resume: could not begin: " + error); yield break; }
            string before = ReplayRecorder.LastPath;
            // The moment everything is back, before the first tick.
            string same = "nothing to compare it with";
            bool restored = false;
            System.Action compare = () => { restored = true; if (_saved != null) same = new Snap().Against(_saved); };
            ReplaySession.HandedOver += compare;
            _back.Add(() => ReplaySession.HandedOver -= compare);
            LoadingScreen.Show(GameSettings.SelectedMapScene);
            for (var wait = Begins(); wait.MoveNext();) yield return null;
            while (!restored) yield return null;
            ReplaySession.HandedOver -= compare;
            var seen = new Seen();
            seen.Look();
            Say($"resume: loaded at {SimClock.Now:F1} s with {seen.Now}\n{same}");
            MarchesBegin();
            _seconds.Clear();
            LockstepManager.Hashed += Keep;
            int loadedAt = LockstepManager.Instance.CurrentTick;
            float until = SimClock.Now + seconds, saveAt = SimClock.Now + seconds * 0.5f;
            while (SimClock.Now < until && !MatchLifecycle.MatchDecided)
            {
                if (Time.timeScale != Speed(3f)) Time.timeScale = Speed(3f);
                WatchMarches();
                if (SimClock.Now >= saveAt)
                {
                    saveAt = float.MaxValue;
                    if (SaveGameWriter.Save("replay check, again", out string path, out string why)) File.Delete(path);
                    else Say("resume: could not save again: " + why);
                }
                seen.Look();
                yield return null;
            }
            LockstepManager.Hashed -= Keep;
            Say($"resume: on to {SimClock.Now:F0} s; {seen}{(WallWalks.Any ? "; walls with a walk on them" : "")}");
            // It goes on recording, in a replay of its own.
            string more = ReplayRecorder.LastPath;
            if (stay) yield break;
            for (var back = Menu(); back.MoveNext();) yield return null;
            if (more == before || more == _replay || !File.Exists(more)) { Say("resume: it left no replay"); yield break; }
            for (var again = Watch("resume: its replay", more, null, kept: true, begin: quick ? loadedAt : 0); again.MoveNext();) yield return null;
            File.Delete(more);
        }

        static IEnumerator Menu()
        {
            Time.timeScale = 1f;
            // Leaving is what takes a match down (GameBootstrap), its world and its replay with it.
            if (SceneManager.GetActiveScene().name != SceneNames.Menu)
            {
                SceneManager.LoadScene(SceneNames.Menu);
                while (SceneManager.GetActiveScene().name != SceneNames.Menu) yield return null;
            }
            ReplaySession.Clear();
            // Or the next one would pass for loaded in the frame before its scene wakes up.
            MatchLifecycle.MapPopulated = false;
            for (int i = 0; i < 30; i++) yield return null;
        }

        static IEnumerator Begins()
        {
            float began = Time.realtimeSinceStartup;
            while (SceneManager.GetActiveScene().name != GameSettings.SelectedMapScene && Time.realtimeSinceStartup - began < 300f) yield return null;
            while (!(MatchLifecycle.MapPopulated && LockstepManager.Instance != null && LockstepManager.Instance.IsSimulationRunning) && Time.realtimeSinceStartup - began < 300f) yield return null;
        }

        // ─── Where two runs part ──────────────────────────────────────────

        // Second by second of the match, zipped: a row a thing, as the lockstep's own trace writes them,
        // and the formations, which are in its hash but in no row of it.
        static readonly Dictionary<int, byte[]> _seconds = new Dictionary<int, byte[]>();
        static bool _parted;
        static int _same;

        static void Keep(int tick)
        {
            using var to = new MemoryStream();
            using (var zip = new GZipStream(to, System.IO.Compression.CompressionLevel.Fastest))
            using (var w = new StreamWriter(zip)) w.Write(Rows(tick));
            _seconds[tick] = to.ToArray();
        }

        static void Hold(int tick)
        {
            if (_parted || !_seconds.TryGetValue(tick, out var kept)) return;
            if (!ReplaySession.Diverged) { _same = tick; return; }
            _parted = true;
            string was;
            using (var r = new StreamReader(new GZipStream(new MemoryStream(kept), System.IO.Compression.CompressionMode.Decompress))) was = r.ReadToEnd();
            var before = new SortedDictionary<string, string>(System.StringComparer.Ordinal);
            foreach (string row in was.Split('\n')) if (row.Length > 1) before[Key(row)] = row.Trim();
            var others = new List<string>();
            foreach (string row in Rows(tick).Split('\n'))
            {
                if (row.Length < 2) continue;
                string key = Key(row);
                if (!before.TryGetValue(key, out string a)) { others.Add("only in the replay: " + row.Trim()); continue; }
                before.Remove(key);
                if (a == row.Trim()) continue;
                string[] x = a.Split(' '), y = row.Trim().Split(' ');
                var to = new StringBuilder(key);
                for (int i = 0; i < Mathf.Max(x.Length, y.Length); i++)
                {
                    string p = i < x.Length ? x[i] : "-", q = i < y.Length ? y[i] : "-";
                    if (p != q) to.Append("  ").Append(p).Append(" -> ").Append(q);
                }
                others.Add(to.ToString());
            }
            foreach (string row in before.Values) others.Add("only in the match: " + row);
            File.WriteAllLines(Dir + "/parted.txt", others);
            Say($"  they part between tick {_same} and {tick}. In the match -> in the replay ({others.Count} rows, all of them in parted.txt):\n    "
                + string.Join("\n    ", others.GetRange(0, Mathf.Min(15, others.Count))));
        }

        struct Shuffled : IComponentData { }

        static readonly ComponentType[] QT_Things = { typeof(NetworkedEntity), typeof(Health) }, QT_AllGroups = { typeof(FormationGroup) };
        static CachedEntityQuery QC_Things, QC_AllGroups;

        /// <summary>Out of its chunk and back into it: a third of all things, others every second, lie
        /// somewhere else afterwards, and nothing else about them has changed.</summary>
        static void Shuffle(int tick)
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            em.CompleteAllTrackedJobs();
            var random = new Unity.Mathematics.Random((uint)tick * 747796405u + 1u);
            foreach (var query in new[] { QC_Things.Get(em, QT_Things), QC_AllGroups.Get(em, QT_AllGroups) })
                using (var all = query.ToEntityArray(Allocator.Temp))
                    foreach (var e in all)
                    {
                        if (random.NextInt(3) != 0) continue;
                        em.AddComponent<Shuffled>(e);
                        em.RemoveComponent<Shuffled>(e);
                    }
        }

        static string Key(string row)
        {
            int at = row.IndexOf(" id=", System.StringComparison.Ordinal);
            int end = at < 0 ? -1 : row.IndexOf(' ', at + 4);
            return end < 0 ? row : row.Substring(0, 1) + row.Substring(at, end - at);
        }

        static string Rows(int tick)
        {
            var to = new StringBuilder(1 << 18);
            var rows = LockstepTrace.CaptureBuffer;
            if (rows != null) for (int i = 0; i < rows.Count; i++) { var one = rows[i]; LockstepTrace.AppendEntityLine(to, tick, ref one); }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            using (var all = QC_Groups.Get(em, QT_Groups).ToEntityArray(Allocator.Temp))
                foreach (var e in all)
                {
                    var ids = new List<string>();
                    foreach (var m in em.GetBuffer<FormationMember>(e, true)) if (em.Exists(m.Unit) && em.HasComponent<NetworkedEntity>(m.Unit)) ids.Add((m.Engaged != 0 ? "!" : "") + em.GetComponentData<NetworkedEntity>(m.Unit).NetworkId);
                    to.Append("g     tick=").Append(tick).Append(" id=").Append(ids.Count > 0 ? ids[0] : "none").Append(' ');
                    var text = new StringBuilder();
                    var g = em.GetComponentData<FormationGroup>(e);
                    g.Convoy = 0;   // counted on from match to match, and only ever held against each other
                    Snap.Put(g, typeof(FormationGroup), em, text);
                    to.Append(text.Replace("(", "").Replace(")", "")).Append(" of ").Append(string.Join(",", ids)).Append('\n');
                }
            return to.ToString();
        }

        static readonly ComponentType[] QT_Groups = { typeof(FormationGroup), typeof(FormationMember) };
        static CachedEntityQuery QC_Groups;

        // ─── What a save has to keep ──────────────────────────────────────

        /// <summary>Everything the simulation knows of every entity, written out, so that what a save brings back can be held against what was there.</summary>
        sealed class Snap
        {
            const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            static readonly MethodInfo OneOf = typeof(Snap).GetMethod(nameof(One), BindingFlags.Static | BindingFlags.NonPublic), RowOf = typeof(Snap).GetMethod(nameof(Row), BindingFlags.Static | BindingFlags.NonPublic);
            static readonly Dictionary<System.Type, FieldInfo[]> _fields = new Dictionary<System.Type, FieldInfo[]>();
            static readonly Dictionary<TypeIndex, MethodInfo> _readers = new Dictionary<TypeIndex, MethodInfo>();

            // By network id, component by component; and the things without one, each as a whole.
            readonly SortedDictionary<int, SortedDictionary<string, string>> _named = new SortedDictionary<int, SortedDictionary<string, string>>();
            readonly List<string> _others = new List<string>();

            public Snap()
            {
                var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
                em.CompleteAllTrackedJobs();
                using var all = em.GetAllEntities(Allocator.Temp, EntityManager.GetAllEntitiesOptions.Default);
                foreach (var e in all)
                {
                    var parts = new SortedDictionary<string, string>(System.StringComparer.Ordinal);
                    using (var types = em.GetComponentTypes(e, Allocator.Temp))
                        foreach (var type in types)
                        {
                            var reader = Reader(type.TypeIndex);
                            if (reader == null) continue;
                            string text = (string)reader.Invoke(null, new object[] { em, e });
                            if (type.IsEnableable && !em.IsComponentEnabled(e, type)) text = "off " + text;
                            parts[TypeManager.GetType(type.TypeIndex).Name] = text;
                        }
                    if (parts.Count == 0) continue;
                    if (em.HasComponent<NetworkedEntity>(e)) _named[em.GetComponentData<NetworkedEntity>(e).NetworkId] = parts;
                    else _others.Add(string.Join(" ", parts));
                }
            }

            /// <summary>What a save leaves out on purpose (WorldSnapshot) has none.</summary>
            static MethodInfo Reader(TypeIndex index)
            {
                if (_readers.TryGetValue(index, out var known)) return known;
                var type = TypeManager.GetType(index);
                MethodInfo reader = null;
                if (type != null && type.IsValueType && type.Name != "SystemInstance" && type != typeof(PresentationViewSpawned) && !type.FullName.StartsWith("Unity.Entities.") && !Points(type, 0))
                {
                    if (typeof(IBufferElementData).IsAssignableFrom(type)) reader = RowOf.MakeGenericMethod(type);
                    else if (typeof(IComponentData).IsAssignableFrom(type)) reader = OneOf.MakeGenericMethod(type);
                }
                return _readers[index] = reader;
            }

            static bool Points(System.Type t, int depth)
            {
                if (t.IsPointer || t == typeof(System.IntPtr) || t == typeof(System.UIntPtr)) return true;
                if (t.IsPrimitive || t.IsEnum || !t.IsValueType || depth > 8) return false;
                foreach (var f in Fields(t)) if (f.FieldType != t && Points(f.FieldType, depth + 1)) return true;
                return false;
            }

            static FieldInfo[] Fields(System.Type t) => _fields.TryGetValue(t, out var known) ? known : _fields[t] = t.GetFields(Any);

            static string One<T>(EntityManager em, Entity e) where T : unmanaged, IComponentData
            {
                var to = new StringBuilder();
                if (!TypeManager.IsZeroSized(TypeManager.GetTypeIndex<T>())) Put(em.GetComponentData<T>(e), typeof(T), em, to);
                return to.ToString();
            }

            static string Row<T>(EntityManager em, Entity e) where T : unmanaged, IBufferElementData
            {
                var to = new StringBuilder();
                foreach (var one in em.GetBuffer<T>(e, true).AsNativeArray()) Put(one, typeof(T), em, to);
                return to.ToString();
            }

            /// <summary>These components of one thing, a line each.</summary>
            public static string Of(EntityManager em, Entity e, HashSet<string> names)
            {
                var lines = new SortedSet<string>(System.StringComparer.Ordinal);
                using (var types = em.GetComponentTypes(e, Allocator.Temp))
                    foreach (var type in types)
                    {
                        string name = TypeManager.GetType(type.TypeIndex)?.Name;
                        var reader = name != null && names.Contains(name) ? Reader(type.TypeIndex) : null;
                        if (reader != null) lines.Add($"  {name}{(type.IsEnableable && !em.IsComponentEnabled(e, type) ? ", off" : "")}: {reader.Invoke(null, new object[] { em, e })}\n");
                    }
                return string.Concat(lines);
            }

            public static void Put(object value, System.Type t, EntityManager em, StringBuilder to)
            {
                if (value is Entity e) to.Append(!em.Exists(e) ? "nobody" : em.HasComponent<NetworkedEntity>(e) ? "#" + em.GetComponentData<NetworkedEntity>(e).NetworkId : "one without a number");
                else if (value is float f) to.Append(f.ToString("R", CultureInfo.InvariantCulture));
                else if (value is double d) to.Append(d.ToString("R", CultureInfo.InvariantCulture));
                else if (t.IsPrimitive || t.IsEnum || t.Name.StartsWith("FixedString")) to.Append(value);
                else
                {
                    to.Append('(');
                    foreach (var field in Fields(t)) { to.Append(field.Name).Append(' '); Put(field.GetValue(value), field.FieldType, em, to); to.Append(' '); }
                    to.Append(')');
                }
            }

            public string Against(Snap was)
            {
                int creatures = 0, changed = 0, gone = 0, added = 0;
                var kinds = new SortedDictionary<string, (int Count, string First)>(System.StringComparer.Ordinal);
                foreach (var (id, before) in was._named)
                {
                    bool creature = before.ContainsKey(nameof(CurseRising));
                    if (creature) creatures++;
                    if (!_named.TryGetValue(id, out var now)) { gone++; continue; }
                    bool other = false;
                    var names = new SortedSet<string>(before.Keys, System.StringComparer.Ordinal);
                    names.UnionWith(now.Keys);
                    foreach (string name in names)
                    {
                        string a = before.TryGetValue(name, out string x) ? x : "not there", b = now.TryGetValue(name, out string y) ? y : "not there";
                        if (a == b) continue;
                        other = true;
                        kinds.TryGetValue(name, out var kind);
                        kinds[name] = (kind.Count + 1, kind.First ?? $"#{id}: {Short(a)} -> {Short(b)}");
                    }
                    if (other && creature) changed++;
                }
                foreach (int id in _named.Keys) if (!was._named.ContainsKey(id)) added++;
                var to = new StringBuilder($"compared: {was._named.Count} things with a number ({creatures} creatures of the curse, {changed} of them not as they were), {gone} gone, {added} new");
                foreach (var (name, kind) in kinds) to.Append($"\n  {name}: {kind.Count}, first {kind.First}");
                var before2 = new List<string>(was._others);
                var now2 = new List<string>();
                foreach (string one in _others) if (!before2.Remove(one)) now2.Add(one);
                to.Append($"\n  without a number: {was._others.Count}, of these {before2.Count} not found again, {now2.Count} new");
                for (int i = 0; i < before2.Count && i < 12; i++) to.Append("\n    was: ").Append(Short(before2[i]));
                for (int i = 0; i < now2.Count && i < 12; i++) to.Append("\n    is: ").Append(Short(now2[i]));
                return to.ToString();
            }

            static string Short(string s) => s.Length > 260 ? s.Substring(0, 260) + "..." : s;
        }

        // ─── What the curse was at ────────────────────────────────────────

        /// <summary>How often each of the things was there that the creatures of the curse do (TechTree/Border/Units).</summary>
        sealed class Seen
        {
            int _creatures, _packs, _stars, _leaping, _rising, _flying;
            int _most, _mostPacks, _mostStars, _mostRising;
            readonly HashSet<int> _flown = new HashSet<int>();

            static readonly ComponentType[] QT_Links = { typeof(CrystallingLinks) }, QT_Link = { typeof(VeilstingerLink) }, QT_Rising = { typeof(CurseRising) },
                QT_Splinters = { typeof(GodsplinterState), typeof(NetworkedEntity) }, QT_Shots = { typeof(ChainShot) };
            static CachedEntityQuery QC_Links, QC_Link, QC_Rising, QC_Splinters, QC_Shots;

            public bool Busy => _packs > 0 && _stars > 0 && (_rising > 0 || _flying > 0 || _leaping > 0);
            public string Now => $"{_creatures} creatures, {_packs} Crystallings linked, {_stars} Veilstingers linked, {_leaping} of their shots in the air, {_rising} coming out of the ground, {_flying} Godsplinters flying";

            public void Look()
            {
                var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                if (world == null || !world.IsCreated) return;
                var em = world.EntityManager;
                _packs = _stars = _rising = _flying = 0;
                using (var all = QC_Links.Get(em, QT_Links).ToComponentDataArray<CrystallingLinks>(Allocator.Temp))
                    foreach (var one in all) if (one.Count > 0) _packs++;
                using (var all = QC_Link.Get(em, QT_Link).ToComponentDataArray<VeilstingerLink>(Allocator.Temp))
                    foreach (var one in all) if (one.Linked) _stars++;
                using (var all = QC_Rising.Get(em, QT_Rising).ToComponentDataArray<CurseRising>(Allocator.Temp))
                {
                    _creatures = all.Length;
                    foreach (var one in all) if (one.Left > 0f) _rising++;
                }
                var splinters = QC_Splinters.Get(em, QT_Splinters);
                using (var all = splinters.ToComponentDataArray<GodsplinterState>(Allocator.Temp))
                using (var ids = splinters.ToComponentDataArray<NetworkedEntity>(Allocator.Temp))
                    for (int i = 0; i < all.Length; i++) if (all[i].Act == GodsplinterAct.Fly) { _flying++; _flown.Add(ids[i].NetworkId); }
                _leaping = QC_Shots.Get(em, QT_Shots).CalculateEntityCount();
                _most = Mathf.Max(_most, _creatures);
                _mostPacks = Mathf.Max(_mostPacks, _packs);
                _mostStars = Mathf.Max(_mostStars, _stars);
                _mostRising = Mathf.Max(_mostRising, _rising);
            }

            public override string ToString() => $"at most {_most} creatures of the curse, {_mostPacks} Crystallings linked, {_mostStars} Veilstingers linked, {_mostRising} coming out of the ground at once; {_flown.Count} Godsplinters flew";
        }
    }
}
