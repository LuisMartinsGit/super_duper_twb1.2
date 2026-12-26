// TutorialsPanel.cs
// The Tutorials screen (TutorialsMenu.unity): the missions on the left, in order,
// and what the chosen one teaches on the right. The main menu's Tutorial entry
// loads this scene; a mission starts through TutorialMenuItem.Launch, which sets it
// up and loads its scene. docs/Design/Tutorial_Missions.md

using System.Collections.Generic;
using TheWaningBorder.Core.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheWaningBorder.UI.Menus.Panels
{
    public sealed class TutorialsPanel : MonoBehaviour
    {
        private sealed class Entry
        {
            public string Name;
            public string Description;
            public TutorialMissionId Mission;
        }

        // English text is the translation key (Loc.Pt.Tutorial).
        private static readonly Entry[] Missions =
        {
            new Entry
            {
                Name = "1: The Basics",
                Mission = TutorialMissionId.Basic,
                Description =
                    "Age 0, on a small map with two territories: yours and the curse's.\n\n"
                    + "1. Move the camera and give orders\n"
                    + "2. Rescue the lost workers\n"
                    + "3. Build the Shelter and settle the camp\n"
                    + "4. Huts, Gatherer's Huts, mines and the Barracks\n"
                    + "5. Train Scouts and Spearmen\n"
                    + "6. Survive the curse waves and destroy the node",
            },
            new Entry
            {
                Name = "2: Alanthor",
                Mission = TutorialMissionId.Advanced,
                Description =
                    "Your town is built. Age up to Alanthor and win the match.\n\n"
                    + "1. Build the Vault of Almiérra and age up\n"
                    + "2. The Alanthor economy: Guilds and Mines\n"
                    + "3. The Alanthor army\n"
                    + "4. Walls, towers and claiming territory\n"
                    + "5. Religion Points, the Temple and the sects\n"
                    + "6. The cursed Sanctum, the monument and the Shardroot\n"
                    + "7. Three ways to win: conquest, enshrinement, or every Sanctum",
            },
        };

        private BriefingList _list;
        private int _selected = -1;

        private void Awake()
        {
            var stage = MenuStage.Raise(gameObject, 0.60f);
            stage.Title(Loc.T("Tutorial"));
            stage.Escape = Leave;
            stage.Back(Loc.T("Main Menu"), Leave);
            stage.On(MenuStage.Sentence(Loc.T("START MISSION")), () => TutorialMenuItem.Launch(Missions[_selected].Mission));
            var rows = new List<(string, string)>();
            foreach (var m in Missions) rows.Add(("Row_" + m.Mission, Loc.T(m.Name)));
            _list = new BriefingList(stage, Loc.T("Missions"), rows) { Pressed = Select };
            Select(0);
        }

        private static void Leave() => SceneManager.LoadScene(TheWaningBorder.Core.SceneNames.Menu);

        /// <summary>Choose a mission and show its briefing. Public for the headless menu test.</summary>
        public void Select(int index)
        {
            if (index == _selected || index < 0 || index >= Missions.Length) return;
            _selected = index;
            var e = Missions[index];
            _list.Show(index, Loc.T(e.Name), Loc.T(e.Description));
        }

        public int MissionCount => Missions.Length;
        public TutorialMissionId SelectedMission => _selected >= 0 ? Missions[_selected].Mission : TutorialMissionId.None;
    }
}
