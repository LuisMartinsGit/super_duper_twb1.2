// ScenariosPanel.cs
// The Scenarios screen (ScenariosMenu.unity), for the developer: the list on the
// left, the briefing on the right. The shipped menu has no way here
// (ShipGateMenuTrim).
//
// Entries: ScenarioLibrary definitions (thumbnail + description), then the
// ScenarioCatalog code-driven test scenarios. The tutorial missions are on the
// Tutorials screen (TutorialsPanel).

using System.Collections.Generic;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Localization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheWaningBorder.UI.Menus.Panels
{
    public sealed class ScenariosPanel : MonoBehaviour
    {
        private sealed class Entry
        {
            public string Name;
            public string Description;
            public Sprite Thumbnail;
            public System.Action Launch;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private BriefingList _list;
        private int _selected = -1;

        private void Awake()
        {
            CollectEntries();
            var stage = MenuStage.Raise(gameObject, 0.60f);
            stage.Title(Loc.T("Scenarios"));
            stage.Escape = Leave;
            stage.Back(Loc.T("Main Menu"), Leave);
            var rows = new List<(string, string)>();
            foreach (var e in _entries) rows.Add(("Row_" + e.Name, Loc.T(e.Name)));
            _list = new BriefingList(stage, MenuStage.Sentence(Loc.T("SCENARIO LIST")), rows) { Pressed = Select };
            if (_entries.Count == 0)
            {
                _list.Show(-1, MenuStage.Sentence(Loc.T("NO SCENARIOS")),
                    Loc.T("No scenario definitions found. Rebuild the scenario library via Tools ▸ TWB ▸ Scenarios."));
                return;
            }
            stage.On(MenuStage.Sentence(Loc.T("START SCENARIO")), () => _entries[_selected].Launch());
            Select(0);
        }

        private static void Leave() => SceneManager.LoadScene(TheWaningBorder.Core.SceneNames.Menu);

        private void Select(int index)
        {
            if (index == _selected) return;
            _selected = index;
            var e = _entries[index];
            _list.Show(index, Loc.T(e.Name), Loc.T(e.Description), e.Thumbnail);
        }

        private void CollectEntries()
        {
            _entries.Clear();

            // The tutorial missions have their own screen (TutorialsMenu,
            // opened by the main menu's Tutorial entry), so they are not listed here.

            // Rich, data-driven scenarios (thumbnail + description).
            var library = Resources.Load<ScenarioLibrary>(ScenarioLibrary.ResourcePath);
            if (library != null)
            {
                foreach (var def in library.Scenarios)
                {
                    if (def == null || string.IsNullOrEmpty(def.SceneName)) continue;
                    var d = def;
                    _entries.Add(new Entry
                    {
                        Name = string.IsNullOrEmpty(d.DisplayName) ? d.SceneName : d.DisplayName,
                        Description = d.Description,
                        Thumbnail = d.Thumbnail,
                        Launch = () => LaunchDefinition(d),
                    });
                }
            }

            // Code-driven test scenarios (shared catalog; no thumbnails).
            foreach (var (label, type) in ScenarioCatalog.All)
            {
                var t = type;
                _entries.Add(new Entry
                {
                    Name = label,
                    Description = "Code-driven test scenario. Spawns its setup on load; " +
                                  "no briefing available.",
                    Thumbnail = null,
                    Launch = () => LoadingScreen.Show(ScenarioCatalog.Prepare(t)),
                });
            }
        }

        // Mirrors ScenarioCatalog.Launch, but loads the definition's own scene
        // and only routes through ScenarioSetup when the definition asks for
        // legacy code-driven spawns.
        private static void LaunchDefinition(ScenarioDefinition def)
        {
            if (def.UseLegacySpawns)
            {
                GameSettings.Mode = GameMode.Scenario;
                GameSettings.ActiveScenario = def.LegacySpawnType;
            }
            else
            {
                GameSettings.Mode = GameMode.FreeForAll; // scene plays as authored
            }
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.TotalPlayers = 2;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.TutorialActive = false;   // sticky static; see TutorialMenuItem

            LoadingScreen.Show(def.SceneName);
        }
    }
}
