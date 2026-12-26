// SkirmishPanel.cs
// The Skirmish screen (SkirmishMenu.unity): the map on the left (LobbyMapPane),
// the players and the rules of the match on the right (LobbyRoster), the way back
// and the way on below. docs/Design/Lobby_Setup.md
//
// All seats live in LobbyConfig (static, so they survive the change of scene); the
// start writes GameSettings and calls LoadingScreen.Show.

using TheWaningBorder.Bootstrap;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Maps;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus.Panels
{
    public sealed class SkirmishPanel : MonoBehaviour
    {
        private int _mapIndex;
        private int _spawnSeed;
        private bool _fogOfWar, _curseNodes;
        private StartingResourcesLevel _startResources;

        private MenuStage _stage;
        private LobbyMapPane _map;
        private LobbyRoster _roster;
        private SkinPicker _resources;
        private SkinSwitch _fogSwitch, _curseSwitch, _cultureSwitch, _observerSwitch;
        private string[] _levels;

        // START WITH CULTURE (StartCultureOption). The static remembers the choice for the session.
        private static bool _startWithCultureDefault;
        private bool _startWithCulture;

        // Observer mode (AI vs AI): the local player spectates and every
        // slot — including slot 0 — is AI-controlled. OFF by default; the
        // static remembers the player's choice for the session.
        private static bool _observerDefault = false;
        private bool _observer;

        private void OnEnable()
        {
            // Same lobby reset the previous skirmish screens performed.
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            LobbyConfig.SetupSinglePlayer(GameSettings.TotalPlayers);
            FactionColors.ResetToDefaults();

            _mapIndex = Mathf.Max(0, MapRegistry.IndexOf(GameSettings.SelectedMapScene));
            if (_mapIndex >= MapRegistry.Maps.Count) _mapIndex = 0;
            _spawnSeed = Random.Range(1, 99999); // fresh spawns every visit
            _fogOfWar = GameSettings.FogOfWarEnabled;
            _curseNodes = GameSettings.BorderEnabled;
            _startResources = GameSettings.StartingResources;
            _startWithCulture = _startWithCultureDefault;
            _observer = _observerDefault;

            WearColour();
            Build();
            SyncOptions();
            RefreshMap();
            ClampRoster();
            RefreshRoster();
            SetError(null);
        }

        // ── The screen ──────────────────────────────────────────────────

        private void Build()
        {
            if (_stage != null) return;
            _stage = MenuStage.Raise(gameObject, 0.60f);
            _stage.Title(Loc.T("Skirmish"));
            _stage.Escape = Leave;
            _stage.Back(Loc.T("Main Menu"), Leave);
            _stage.On(MenuStage.Sentence(Loc.T("START MATCH")), StartGame);

            _map = new LobbyMapPane(_stage) { Picked = PickMap };

            const float x0 = 768f, pad = 30f;
            float w = MenuStage.Right - x0, h = MenuStage.High - MenuStage.Low;
            var win = _stage.Window("Match", MenuStage.Sentence(Loc.T("PLAYERS")), x0, MenuStage.Low, MenuStage.Right, MenuStage.High);
            Kit.Text(win, "HowTo", w - pad, h - 33f, Loc.T("Choose a player, then a start on the map."), 14f, Ink.Dim,
                Face.Text, Side.Right, 460f).Shrink();
            _roster = new LobbyRoster(win, pad, w - pad, h - 84f)
            {
                Chosen = i => { _selectedSlot = _selectedSlot == i ? -1 : i; RefreshRoster(); },
                Added = AddOpponent,
                Removed = i => { RemoveSlot(i); RefreshRoster(); },
                ColourPressed = AskColour,
                TeamPicked = (i, v) =>
                {
                    LobbyConfig.Slots[i].TeamIndex = (byte)v;
                    // The player has spoken: stop laying the map's preset
                    // over their choice for this map.
                    _teamsOverridden = true;
                },
                StrategyPicked = (i, v) => LobbyConfig.Slots[i].AIStrategy = (LobbyAIStrategy)v,
                LevelPicked = (i, v) => { LobbyConfig.Slots[i].AIDifficulty = LobbyOptions.LevelOf(v); RefreshRoster(); },
                CulturePicked = (i, c) => LobbyConfig.Slots[i].StartCulture = c,
            };
            _levels = LobbyOptions.Shown(LobbyOptions.DifficultyOptions);

            // The rules, in three columns under the players.
            float col = (w - pad * 2f - 56f) / 3f, top = 160f;
            float X(int i) => pad + i * (col + 28f);
            MenuStage.Heading(win, Loc.T("Rules"), pad, top + 47f, w - pad * 2f);
            MenuStage.Caption(win, "Starting resources", "What every side begins with.", X(0), top, col - 124f);
            _resources = Kit.Picker(win, "Resources", X(0) + col - 116f, top - 17f, 116f, 34f).Options(LobbyOptions.Shown(LobbyOptions.ResourceNames));
            _resources.Picked = v => _startResources = (StartingResourcesLevel)v;
            _fogSwitch = Rule(win, "Fog of war", "Scouts must uncover the map.", X(1), top, col, on => _fogOfWar = on);
            _curseSwitch = Rule(win, "The curse", "It claims ground and sends its own.", X(2), top, col, on => _curseNodes = on);
            _cultureSwitch = Rule(win, "Start with a culture", "Each player's is chosen above.", X(0), top - 64f, col, on =>
            {
                _startWithCulture = on;
                _startWithCultureDefault = on;
                RefreshRoster();
            });
            _observerSwitch = Rule(win, "Only watch", "The computer plays every side.", X(1), top - 64f, col, on =>
            {
                _observer = on;
                _observerDefault = on;
                RefreshRoster();
                SetError(null);
            });
        }

        internal static SkinSwitch Rule(RectTransform win, string name, string hint, float x, float y, float w,
            System.Action<bool> changed)
        {
            var s = Kit.Switch(win, name + " Switch", null, x, y - 24f, w, 48f);
            MenuStage.Caption(s.transform, name, hint, 0f, 24f, w - 116f);
            s.Changed += changed;
            return s;
        }

        private static void Leave() => SceneManager.LoadScene(TheWaningBorder.Core.SceneNames.Menu);

        private void SyncOptions()
        {
            _resources.Show((int)_startResources);
            _cultureSwitch.SetOn(_startWithCulture);
            _fogSwitch.SetOn(_fogOfWar);
            _curseSwitch.SetOn(_curseNodes);
            _observerSwitch.SetOn(_observer);
        }

        // ── Map ─────────────────────────────────────────────────────────

        private void PickMap(int index)
        {
            if (index == _mapIndex) return;
            _mapIndex = index;
            RefreshMap();
            ClampRoster();
            RefreshRoster();
        }

        private void RefreshMap()
        {
            // Start positions belong to the map, so a map change invalidates
            // every assignment — a start index on Sundered Crown means nothing
            // on Twin Spans. docs/Design/Lobby_Setup.md
            if (_mapIndex != _startsMapIndex)
            {
                ClearAllStartAssignments();
                _startsMapIndex = _mapIndex;
                // A different map is a different question about sides, so the
                // player's team edits on the previous one stop applying.
                _teamsOverridden = false;
            }

            // Fill in anyone without a start — on first show, after a map
            // change wiped them, or after a slot was added.
            AssignMissingStarts();

            // …then hand out the map's authored teams for those starts. Order
            // matters: the preset is keyed by start, so it has to run after
            // every occupied slot has one.
            ApplyMapTeamPreset();

            _map.Preview.StartState = GetStartState;
            _map.Preview.OnStartClicked = OnStartPositionClicked;
            _map.Show(_mapIndex);
        }

        // ── Start positions ─────────────────────────────────────────────
        //
        // Click a roster row to select a player, then click a start dot on the
        // map preview to place them there. docs/Design/Lobby_Setup.md

        private int _selectedSlot = -1;
        private int _startsMapIndex = -1;

        /// <summary>Which slot currently holds a given start, or -1.</summary>
        private static int SlotHolding(int startIndex)
        {
            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var s = LobbyConfig.Slots[i];
                if (s != null && s.StartIndex == startIndex) return i;
            }
            return -1;
        }

        private static void ClearAllStartAssignments()
        {
            for (int i = 0; i < LobbyConfig.Slots.Length; i++)
                if (LobbyConfig.Slots[i] != null)
                    LobbyConfig.Slots[i].StartIndex = PlayerSlot.AutoStart;
        }

        /// <summary>MapInfo for the map currently shown, or null.</summary>
        private MapInfo CurrentMapInfo()
        {
            var maps = MapRegistry.Maps;
            if (maps.Count == 0) return null;
            int idx = Mathf.Clamp(_mapIndex, 0, maps.Count - 1);
            return MapInfoIndex.For(maps[idx].SceneName);
        }

        /// <summary>How many authored start positions the shown map has.</summary>
        private int StartCountForCurrentMap()
        {
            var info = CurrentMapInfo();
            return info?.PlayerStarts?.Length ?? 0;
        }

        // ── Team preset ─────────────────────────────────────────────────
        //
        // A map drawn as 3v3 has to arrive as 3v3. Twin Spans shipped with
        // every slot on Alliances.NoTeam, which the hostility table reads as
        // "allied with nobody" — so the three warbands sharing a shore were
        // enemies, and the map played as a six-way free-for-all on a layout
        // built around two shared crossings. docs/Design/Teams.md

        /// <summary>
        /// True once the player has touched a team chip. From then on the map's
        /// preset stops writing over their choice — picking FFA on a team map
        /// is a legitimate thing to want.
        /// </summary>
        private bool _teamsOverridden;

        /// <summary>
        /// Copy the current map's authored team layout onto the roster, keyed
        /// by each slot's START (not its slot index — starts are handed out
        /// randomly, so slot order says nothing about which shore you are on).
        /// Returns true when anything changed, so the caller can refresh the
        /// chips.
        /// </summary>
        private bool ApplyMapTeamPreset()
        {
            if (_teamsOverridden) return false;

            var info = CurrentMapInfo();
            bool hasPreset = info != null && info.HasTeamPreset;

            // Resolve the whole roster FIRST, then commit. Two rules need the
            // full picture before anything is written:
            //
            //  1. A map with no preset must CLEAR teams, not leave them alone.
            //     The presets are per-map, but LobbyConfig.Slots is static and
            //     outlives the lobby: selecting Twin Spans (3v3) and then
            //     switching to any other map used to leave both players sitting
            //     on Team 1. Allied players are not hostile, so
            //     VictoryConditionSystem saw one side remaining and ended the
            //     match with a VICTORY banner ~10 s in, before anyone had met.
            //
            //  2. A preset that puts EVERY occupied slot on one team is not a
            //     team layout, it is the same bug wearing the map's clothes —
            //     starts are handed out randomly, so a 2-player lobby on a 3v3
            //     map can easily draw two starts from the same shore. Fall back
            //     to a free-for-all rather than shipping a match with no enemy.
            var wanted = new byte[LobbyConfig.Slots.Length];
            int occupied = 0;
            byte firstTeam = Alliances.NoTeam;
            bool allSameTeam = true;

            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var slot = LobbyConfig.Slots[i];
                if (slot == null || slot.Type == SlotType.Empty) continue;

                // No start yet means no shore, so no side either.
                wanted[i] = hasPreset && slot.StartIndex != PlayerSlot.AutoStart
                    ? info.TeamForStart(slot.StartIndex)
                    : Alliances.NoTeam;

                if (occupied == 0) firstTeam = wanted[i];
                else if (wanted[i] != firstTeam) allSameTeam = false;
                occupied++;
            }

            if (occupied > 1 && allSameTeam && firstTeam != Alliances.NoTeam)
                for (int i = 0; i < wanted.Length; i++) wanted[i] = Alliances.NoTeam;

            bool changed = false;
            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var slot = LobbyConfig.Slots[i];
                if (slot == null || slot.Type == SlotType.Empty) continue;
                if (slot.TeamIndex == wanted[i]) continue;
                slot.TeamIndex = wanted[i];
                changed = true;
            }
            return changed;
        }

        /// <summary>
        /// Give every occupied slot a start position, picking RANDOMLY from
        /// the ones still free.
        ///
        /// The lobby used to open with every slot on AutoStart, so the map
        /// preview showed no assignments at all and the player either clicked
        /// eight dots by hand or let the spawn layout decide silently. Slots
        /// now come pre-assigned, and anything still unassigned — a slot just
        /// added, or one whose start was released by re-clicking it — picks up
        /// a free start rather than staying blank.
        ///
        /// Random rather than in slot order so repeated skirmishes on the same
        /// map are not always the same seating. Existing assignments are never
        /// disturbed: a start the player deliberately chose is theirs.
        /// </summary>
        private void AssignMissingStarts()
        {
            int startCount = StartCountForCurrentMap();
            if (startCount <= 0) return;

            // Free = not already held by an occupied slot.
            var free = new System.Collections.Generic.List<int>(startCount);
            for (int s = 0; s < startCount; s++)
                if (SlotHolding(s) < 0) free.Add(s);

            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                if (free.Count == 0) break;

                var slot = LobbyConfig.Slots[i];
                if (slot == null || slot.Type == SlotType.Empty) continue;
                if (slot.StartIndex != PlayerSlot.AutoStart) continue;

                int pick = UnityEngine.Random.Range(0, free.Count);
                slot.StartIndex = free[pick];
                free.RemoveAt(pick);
            }
        }

        /// <summary>Colour + label for one start dot, read by MapPreviewWidget.</summary>
        private void GetStartState(int startIndex, out Color tint, out string holderLabel)
        {
            int holder = SlotHolding(startIndex);
            if (holder < 0)
            {
                tint = MapPreviewWidget.StartsColor;
                holderLabel = string.Empty;
                return;
            }
            tint = LobbyConfig.Slots[holder].GetFactionColor();
            holderLabel = (holder + 1).ToString();
        }

        private void OnStartPositionClicked(int startIndex)
        {
            int holder = SlotHolding(startIndex);

            // No player selected: clicking a claimed start releases it, so the
            // map is usable without touching the roster first.
            if (_selectedSlot < 0 || _selectedSlot >= LobbyConfig.ActiveSlotCount)
            {
                if (holder >= 0)
                {
                    LobbyConfig.Slots[holder].StartIndex = PlayerSlot.AutoStart;
                    RefreshStartMarkers();
                }
                else _stage.Say(Loc.T("Choose a player first, then a start on the map."), seconds: 6f);
                return;
            }

            var sel = LobbyConfig.Slots[_selectedSlot];

            // Clicking the start you already hold releases it.
            if (sel.StartIndex == startIndex)
            {
                sel.StartIndex = PlayerSlot.AutoStart;
                RefreshStartMarkers();
                return;
            }

            // A start holds exactly one player: whoever was there is evicted
            // back to automatic placement.
            if (holder >= 0) LobbyConfig.Slots[holder].StartIndex = PlayerSlot.AutoStart;

            sel.StartIndex = startIndex;
            SetError(null);
            RefreshStartMarkers();

            // Moving to the far shore changes which side you are on, so the
            // preset follows.
            if (ApplyMapTeamPreset()) RefreshRoster();
        }

        private void RefreshStartMarkers() => _map.Preview.RefreshStartMarkers();

        private int MaxPlayers() => MapPreviewWidget.MaxPlayers(_mapIndex);

        private void ClampRoster()
        {
            if (LobbyConfig.ActiveSlotCount > MaxPlayers())
                SetSlotCount(MaxPlayers());
        }

        // ── Roster ──────────────────────────────────────────────────────

        /// <summary>Tells every rung of the roster what to show.</summary>
        private void RefreshRoster()
        {
            // Adding or removing an opponent changes who needs a start, so top
            // the assignments up before the seats and the map are drawn.
            AssignMissingStarts();

            int active = LobbyConfig.ActiveSlotCount, cap = MaxPlayers();
            if (_selectedSlot >= active) _selectedSlot = -1;
            _roster.Cultured = _startWithCulture;
            for (int i = 0; i < LobbyRoster.Rungs; i++)
            {
                if (i >= active)
                {
                    _roster.Show(i, new RungState { Rung = i == active && active < cap ? Rung.Add : i < cap ? Rung.Empty : Rung.None });
                    continue;
                }
                var slot = LobbyConfig.Slots[i];
                // Watching, slot 0 is a computer player like the others.
                bool ai = i != 0 || _observer;
                _roster.Show(i, new RungState
                {
                    Rung = Rung.Taken,
                    Chosen = i == _selectedSlot,
                    Colour = slot.GetFactionColor(),
                    ColourUsable = true,
                    Name = ai ? Loc.T("Computer") : PlayerProfile.PlayerName,
                    Note = ai ? null : Loc.T("You"),
                    Team = Mathf.Clamp(slot.TeamIndex, 0, Alliances.MaxTeams),
                    Computer = ai,
                    Strategy = (int)slot.AIStrategy,
                    Seat = ai,
                    Levels = _levels,
                    Level = LobbyOptions.OptionOf(slot.AIDifficulty),
                    Cultured = true,
                    Culture = slot.StartCulture,
                    CultureUsable = true,
                    Usable = true,
                    Removable = i != 0 && active > 2,
                });
            }
            RefreshStartMarkers();
        }

        /// <summary>The line in every window's edge is the player's colour, here as in the match.</summary>
        private static void WearColour()
            => FactionColors.SetFactionColor((int)Faction.Blue, LobbyConfig.Slots[0].ColorIndex);

        private void AskColour(int index)
            => ColorPickerPopup.Open(_stage, _roster.ColourOf(index), LobbyConfig.Slots[index].ColorIndex,
                c => IsColorInUse(c, index), chosen =>
                {
                    LobbyConfig.Slots[index].ColorIndex = chosen;
                    WearColour();
                    RefreshRoster();
                });

        /// <summary>
        /// True when two or more occupied slots exist and every one of them
        /// sits on the same real team — a roster with no hostility in it.
        /// Unteamed slots (Alliances.NoTeam) are hostile to everyone including
        /// each other, so an all-unteamed roster is a normal free-for-all and
        /// never trips this.
        /// </summary>
        private static bool AllSlotsOnOneTeam()
        {
            int occupied = 0;
            byte team = Alliances.NoTeam;
            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var s = LobbyConfig.Slots[i];
                if (s == null || s.Type == SlotType.Empty) continue;
                if (occupied == 0) team = s.TeamIndex;
                else if (s.TeamIndex != team) return false;
                occupied++;
            }
            return occupied > 1 && team != Alliances.NoTeam;
        }

        private void AddOpponent()
        {
            int idx = LobbyConfig.ActiveSlotCount; // the slot being added
            SetSlotCount(LobbyConfig.ActiveSlotCount + 1);
            if (idx < LobbyConfig.ActiveSlotCount)
            {
                var slot = LobbyConfig.Slots[idx];
                slot.AIDifficulty = LobbyAIDifficulty.Normal;
                slot.AIStrategy = LobbyAIStrategy.Random;
            }
            RefreshRoster();
        }

        // SetupSinglePlayer resets every slot's type/difficulty, so save +
        // restore the per-slot personality across count changes.
        private void SetSlotCount(int count)
        {
            count = Mathf.Clamp(count, 2, MaxPlayers());

            var savedColor = new int[8];
            var savedDiff = new LobbyAIDifficulty[8];
            var savedStrat = new LobbyAIStrategy[8];
            var savedTeam = new byte[8];
            var savedStart = new int[8];
            for (int i = 0; i < 8; i++)
            {
                var s = LobbyConfig.Slots[i];
                savedColor[i] = s.ColorIndex;
                savedDiff[i] = s.AIDifficulty;
                savedStrat[i] = s.AIStrategy;
                savedTeam[i] = s.TeamIndex;
                savedStart[i] = s.StartIndex;
            }

            LobbyConfig.SetupSinglePlayer(count);

            for (int i = 0; i < 8; i++)
            {
                var s = LobbyConfig.Slots[i];
                s.ColorIndex = savedColor[i];
                s.AIDifficulty = savedDiff[i];
                s.AIStrategy = savedStrat[i];
                s.TeamIndex = savedTeam[i];
                s.StartIndex = savedStart[i];
            }

            ResolveColorConflicts();
        }

        private void RemoveSlot(int index)
        {
            for (int i = index; i < LobbyConfig.ActiveSlotCount - 1; i++)
            {
                var a = LobbyConfig.Slots[i];
                var b = LobbyConfig.Slots[i + 1];
                a.ColorIndex = b.ColorIndex;
                a.AIDifficulty = b.AIDifficulty;
                a.AIStrategy = b.AIStrategy;
                a.TeamIndex = b.TeamIndex;
                a.StartIndex = b.StartIndex;
            }
            // The removed slot's start assignment must not linger on the tail
            // slot the shift left behind, or a start stays claimed by nobody.
            int tail = LobbyConfig.ActiveSlotCount - 1;
            if (tail >= 0 && tail < LobbyConfig.Slots.Length && LobbyConfig.Slots[tail] != null)
                LobbyConfig.Slots[tail].StartIndex = PlayerSlot.AutoStart;
            SetSlotCount(LobbyConfig.ActiveSlotCount - 1);
        }

        // CycleSlotColor removed: the colour swatch opens ColorPickerPopup now,
        // so nothing cycles. ResolveColorConflicts still handles automatic
        // de-duplication when slot counts change. docs/Design/Lobby_Setup.md

        private bool IsColorInUse(int colorIndex, int excludeSlot)
        {
            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                if (i == excludeSlot) continue;
                if (LobbyConfig.Slots[i].ColorIndex == colorIndex)
                    return true;
            }
            return false;
        }

        private void ResolveColorConflicts()
        {
            for (int i = 1; i < LobbyConfig.ActiveSlotCount; i++)
            {
                while (IsColorInUse(LobbyConfig.Slots[i].ColorIndex, i))
                {
                    LobbyConfig.Slots[i].ColorIndex =
                        (LobbyConfig.Slots[i].ColorIndex + 1) % FactionColors.ColorCount;
                }
            }
        }

        // ── Start (same flow as the previous lobbies) ───────────────────

        private void StartGame()
        {
            var maps = MapRegistry.Maps;
            GameSettings.SelectedMapScene = maps[Mathf.Clamp(_mapIndex, 0, maps.Count - 1)].SceneName;
            GameSettings.SpawnSeed = _spawnSeed;
            GameSettings.FogOfWarEnabled = _fogOfWar;
            GameSettings.StartingResources = _startResources;
            GameSettings.BorderEnabled = _curseNodes;
            GameSettings.IsObserver = _observer;
            StartCultureOption.Apply(_startWithCulture);
            GameSettings.Mode = GameMode.FreeForAll;

            // Last call before the table is published: make sure the map's team
            // layout reached the roster even if the panel never refreshed after
            // the last roster edit. ApplyColorSelections is what pushes teams
            // into Alliances, so this has to land first. docs/Design/Teams.md
            ApplyMapTeamPreset();

            LobbyConfig.ApplyColorSelections();

            // Observer mode: every active slot becomes an AI (slot 0
            // included) — the local player spectates. SlotType.AI (not
            // Observer) so the AI bootstrap reads the slot's configured
            // difficulty/strategy and PlayerSpawnSystem spawns its base.
            if (_observer)
            {
                for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
                    if (LobbyConfig.Slots[i].Type == SlotType.Human)
                        LobbyConfig.Slots[i].Type = SlotType.AI;
            }

            int humanCount = 0;
            int aiCount = 0;
            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var slot = LobbyConfig.Slots[i];
                if (slot.Type == SlotType.Human) humanCount++;
                else if (slot.Type == SlotType.AI) aiCount++;
            }

            if (_observer)
            {
                if (aiCount < 2)
                {
                    SetError("Need at least 2 AI warbands to observe!");
                    return;
                }
            }
            else if (humanCount == 0)
            {
                SetError("Need at least 1 human player!");
                return;
            }

            // A match needs two SIDES. Teams are hostility, so a roster where
            // every slot shares one team has no enemies in it at all — the
            // victory check sees one side remaining and ends the match with a
            // VICTORY banner about ten seconds in. That reads as "I instantly
            // win", not as "my lobby was wrong", so refuse it here where the
            // player can still fix it. docs/Design/Teams.md
            if (AllSlotsOnOneTeam())
            {
                SetError("Everyone is on the same team — someone has to be the enemy!");
                return;
            }

            // Last word on start positions: nobody launches unassigned. The
            // lobby pre-assigns and tops up as the roster changes, but a slot
            // can still be blank here — its start was taken by someone else on
            // the map preview (the evicted player is released), or the player
            // clicked their own dot to let it go. Give them a random free one
            // rather than falling through to silent automatic placement.
            AssignMissingStarts();

            GameSettings.TotalPlayers = humanCount + aiCount;
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            // Static and sticky across scene loads: without this, "tutorial →
            // main menu → skirmish" keeps the coach overlay running.
            GameSettings.TutorialActive = false;

            SetError(null);

            // Launch-path forensics: which flow started a match is the FIRST
            // question of every "multiplayer didn't work" report (2026-08-17:
            // a match believed to be MP turned out to be this path — the log
            // folder had no role suffix and no lockstep lines, but nothing
            // recorded what was clicked). Tagged, so console capture keeps it.
            Debug.Log($"[SkirmishPanel] Launching SINGLE-PLAYER skirmish — map " +
                      $"{GameSettings.SelectedMapScene}, seed {GameSettings.SpawnSeed}, " +
                      $"players {GameSettings.TotalPlayers}, multiplayer=OFF.");

            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        private void SetError(string message)
        {
            // Callers pass the English source string.
            _stage.Say(message == null ? null : Loc.T(message), bad: true, seconds: 8f);
        }
    }
}
