// PaintedBuildingFilm.List.cs
// Films one after another, by one click: every *.json in Temp/painted-film/list,
// in the order of their names, each in a match of its own. What a film leaves (its
// pictures, done.txt, log.txt) goes to Temp/painted-film/list/<its name>.
//
// It waits for its turn while the editor plays or compiles, or somebody else films
// (Temp/painted-film/mine is not empty), and stands on the main menu at the start of
// every film whatever scene is open. Play mode is left after each, as always.

using System.IO;
using System.Linq;
using TheWaningBorder.UI.Menus;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheWaningBorder.EditorTools
{
    public static partial class PaintedBuildingFilm
    {
        private const string Queue = Dir + "/list", Turn = Dir + "/mine";
        // Kept through the domain reloads of entering and leaving play mode.
        private const string LeftKey = "PaintedBuildingFilm.Left", StepKey = "PaintedBuildingFilm.Step", SinceKey = "PaintedBuildingFilm.Since", StartKey = "PaintedBuildingFilm.Start";

        [MenuItem(Menu + "Whole List")]
        public static void WholeList()
        {
            var films = Directory.Exists(Queue) ? Directory.GetFiles(Queue, "*.json").OrderBy(f => f, System.StringComparer.Ordinal).ToArray() : new string[0];
            if (films.Length == 0) { Debug.LogWarning($"[PaintedBuildingFilm] there are no films in {Queue}"); return; }
            SessionState.SetString(StartKey, EditorSceneManager.playModeStartScene != null ? AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) : "");
            SessionState.SetString(LeftKey, string.Join("|", films));
            Enter("wait");
            Follow();
            Debug.Log($"[PaintedBuildingFilm] {films.Length} film(s), one after another");
        }

        [InitializeOnLoadMethod]
        private static void Follow()
        {
            EditorApplication.update -= Next;
            if (SessionState.GetString(LeftKey, "") != "") EditorApplication.update += Next;
        }

        private static void Enter(string step)
        {
            SessionState.SetString(StepKey, step);
            SessionState.SetFloat(SinceKey, (float)EditorApplication.timeSinceStartup);
        }

        private static void Next()
        {
            string film = SessionState.GetString(LeftKey, "").Split('|')[0];
            float since = (float)EditorApplication.timeSinceStartup - SessionState.GetFloat(SinceKey, 0f);
            bool playing = EditorApplication.isPlaying, busy = EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
            switch (SessionState.GetString(StepKey, "wait"))
            {
                case "wait":
                    if (busy || (File.Exists(Turn) && new FileInfo(Turn).Length > 0)) { Enter("wait"); return; }
                    if (since < 3f) return;                                     // free, and not just between two steps of somebody's
                    File.WriteAllText(Turn, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
                    File.Copy(film, Dir + "/film.json", true);
                    File.WriteAllText(Dir + "/done.txt", "");
                    EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(EditorBuildSettings.scenes.First(s => s.path.EndsWith("/MainMenu.unity")).path);
                    Enter("play");
                    EditorApplication.EnterPlaymode();
                    return;
                case "play":
                    if (playing && Time.timeSinceLevelLoad > 5f) { Enter("load"); Launch(); }
                    else if (!busy && since > 60f) End(film);
                    return;
                case "load":
                    if (!playing) End(film);                                    // it did not get going: Launch's own watch has left
                    else if (SceneManager.GetActiveScene().name != "MainMenu" && !LoadingScreen.IsVisible && TheWaningBorder.Core.PresentationState.GameplayCamera != null && Time.timeSinceLevelLoad > 8f) { Enter("run"); Run(); }
                    return;
                default:
                    if (!busy) End(film);
                    return;
            }
        }

        private static void End(string film)
        {
            string to = Queue + "/" + Path.GetFileNameWithoutExtension(film);
            if (Directory.Exists(to)) Directory.Delete(to, true);
            Directory.CreateDirectory(to);
            foreach (var shot in JsonUtility.FromJson<Film>(File.ReadAllText(film)).shots)
                if (Directory.Exists(Dir + "/" + shot.name)) Directory.Move(Dir + "/" + shot.name, to + "/" + shot.name);
            foreach (var note in new[] { "done.txt", "log.txt" })
                if (File.Exists(Dir + "/" + note)) File.Copy(Dir + "/" + note, to + "/" + note, true);
            File.WriteAllText(Turn, "");
            string start = SessionState.GetString(StartKey, "");
            EditorSceneManager.playModeStartScene = start != "" ? AssetDatabase.LoadAssetAtPath<SceneAsset>(start) : null;

            var left = SessionState.GetString(LeftKey, "").Split('|').Skip(1).ToArray();
            SessionState.SetString(LeftKey, string.Join("|", left));
            Enter("wait");
            if (left.Length > 0) return;
            EditorApplication.update -= Next;
            Debug.Log("[PaintedBuildingFilm] all films are done");
        }
    }
}
