// TutorialMenuItem.cs
// The launch flow of the tutorial, for the main menu's Tutorial entry, the
// Tutorials screen and the headless tests.
//
// The tutorial is a set of scripted missions on their own small scenes, never a
// skirmish (docs/Design/Tutorial_Missions.md). The entry loads the Tutorials
// screen (TutorialsMenu.unity, TutorialsPanel), which lists the missions; picking
// one and pressing its button calls Launch here.

using UnityEngine;
using UnityEngine.SceneManagement;
using TheWaningBorder.Bootstrap;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Maps;

namespace TheWaningBorder.UI.Menus
{
    public static class TutorialMenuItem
    {
        /// <summary>Load the Tutorials screen, the list of missions.</summary>
        public static void OpenTutorialsScreen()
            => SceneManager.LoadScene(TheWaningBorder.Core.SceneNames.Tutorials);

        /// <summary>Start a mission.</summary>
        public static void Launch(TutorialMissionId mission)
        {
            LoadingScreen.Show(Prepare(mission));
        }

        /// <summary>
        /// Configure a mission and return its scene: Age 0, fog on, the curse on
        /// because each mission is fought against it (the mission scripts it). Basic
        /// is one faction; Alanthor adds a Beginner AI, which never attacks.
        /// </summary>
        public static string Prepare(TutorialMissionId mission = TutorialMissionId.Basic)
        {
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.FogOfWarEnabled = true;
            GameSettings.BorderEnabled = true;
            GameSettings.MaxStartingResources = false;
            GameSettings.StartAge = SkirmishStartAge.Age0;
            GameSettings.PerFactionStartCulture = false;
            GameSettings.StartCulture = Cultures.None;
            GameSettings.TutorialActive = true;
            GameSettings.TutorialMission = mission;

            FactionColors.ResetToDefaults();
            LobbyConfig.SetupSinglePlayer(2);   // the lobby's floor; Basic only ever spawns Blue
            if (mission == TutorialMissionId.Advanced)
            {
                LobbyConfig.Slots[1].AIDifficulty = LobbyAIDifficulty.Beginner;
                LobbyConfig.Slots[1].AIStrategy = LobbyAIStrategy.EcoBoom;
            }
            LobbyConfig.ApplyColorSelections();
            GameSettings.TotalPlayers = mission == TutorialMissionId.Advanced ? 2 : 1;

            GameSettings.SelectedMapScene = mission == TutorialMissionId.Advanced
                ? TheWaningBorder.Tutorial.TutorialAdvancedSystemConfig.I.sceneName
                : TheWaningBorder.Tutorial.TutorialMissionSystemConfig.I.sceneName;
            GameSettings.SpawnSeed = 20261107;   // fixed: the mission's node layout never changes
            return GameSettings.SelectedMapScene;
        }
    }
}
