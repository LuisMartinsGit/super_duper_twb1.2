// MultiplayerPanel.View.cs
// What the Multiplayer screen looks like: the choice between hosting and joining,
// the games heard on the network, the wait for an answer, and the lobby. It reads
// the state the other half keeps and tells it what was pressed.
//
// In a lobby only the host sets the match; the others see the same screen with its
// controls shown and not theirs, except their own colour and culture.

using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Bootstrap;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Maps;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus.Panels
{
    public sealed partial class MultiplayerPanel
    {
        /// <summary>The difficulty list's extra last entry on the host's seats: an
        /// open seat waits for a player instead of running an AI.</summary>
        private const string OpenSeatOption = "OPEN SEAT";

        private MenuStage _stage;
        private SkinButton _back, _go;
        private RectTransform _choicePane, _browsePane, _waitPane, _lobbyPane;
        private TMP_Text _waiting;

        private LobbyMapPane _map;
        private LobbyRoster _roster;
        private TMP_Text _nameLabel;
        private TMP_InputField _nameField;
        private SkinPicker _resources;
        private SkinSwitch _fogSwitch, _curseSwitch, _cultureSwitch;
        private string[] _levels, _hostLevels;
        private string _renderedSignature;

        /// <summary>The card that hosts, for the editor's panel audit.</summary>
        public Button HostButton { get; private set; }

        // ── Construction ────────────────────────────────────────────────

        private void Build()
        {
            if (_stage != null) return;
            _stage = MenuStage.Raise(gameObject, 0.60f);
            _stage.Escape = BackAction;
            _back = _stage.Back("", BackAction);
            _go = _stage.On("", Go);
            _choicePane = Pane("Choice");
            _browsePane = Pane("Browse");
            _waitPane = Pane("Wait");
            _lobbyPane = Pane("Lobby");
            BuildChoice();
            BuildBrowse();
            BuildWait();
            BuildLobby();
        }

        private RectTransform Pane(string name)
        {
            var rt = Kit.Fill(_stage.Middle, name);
            rt.gameObject.SetActive(false);
            return rt;
        }

        private static RectTransform Window(RectTransform pane, string name, float x0, float y0, float x1, float y1, bool pattern = true)
        {
            var rt = Kit.Box(pane, name, x0, y0, x1 - x0, y1 - y0);
            Kit.Window(rt, pattern);
            return rt;
        }

        // Two doors, side by side.
        private void BuildChoice()
        {
            const float w = 460f, h = 470f, gap = 64f, y = 300f;
            float mid = Kit.ScreenW * 0.5f;
            HostButton = Door(mid - gap * 0.5f - w, "friend", "Host a game",
                "Open a lobby on your network. You choose the map and the rules; the others come in.", "HostGame", "Open the lobby", Host);
            Door(mid + gap * 0.5f, "search", "Join a game",
                "See the games that are open on your network, or go to one by its address.", "JoinGame", "Look for games", Browse);

            Button Door(float x, string icon, string title, string text, string name, string word, System.Action go)
            {
                var win = Window(_choicePane, name, x, y, x + w, y + h);
                Kit.Middle(win, "Ring", "crest", w * 0.5f, h - 122f, 1.9f).color = new Color(1f, 1f, 1f, 0f);
                Kit.Middle(win, "Coin", "round_dark_0", w * 0.5f, h - 124f, 2.9f);
                Kit.Icon(win, "Sign", icon, w * 0.5f, h - 124f, 74f);
                Kit.Text(win, "Title", w * 0.5f, h - 232f, Loc.T(title), 28f, Ink.Accent, Face.Title, Side.Centre, w - 60f).Shrink();
                var about = Kit.Paragraph(win, "About", 46f, h - 262f, w - 92f, 84f, Loc.T(text), 16f, Ink.Text);
                about.alignment = TextAlignmentOptions.Top;
                return Kit.Word(win, "Start" + name, Loc.T(word), w * 0.5f - 130f, 40f, 260f, 54f, go, "main", 20f).Button;
            }
        }

        // ── The games on the network ────────────────────────────────────

        private const float GameH = 56f, GamePitch = 62f;

        private sealed class GameRow
        {
            public RectTransform Root;
            public TMP_Text Name, Title, Map, Seats;
            public SkinTint Band, Edge;
            public DiscoveredGame Game;
            public bool In;
        }

        private readonly List<GameRow> _gameRows = new List<GameRow>();
        private RectTransform _gamesList;
        private TMP_Text _noGames;
        private float _gamesW, _gamesH;
        private string _renderedGames;

        private void BuildBrowse()
        {
            const float x0 = 360f, x1 = 1560f, pad = 34f;
            float w = x1 - x0, h = MenuStage.High - 286f;
            var win = Window(_browsePane, "Games", x0, 286f, x1, MenuStage.High);
            MenuStage.Heading(win, Loc.T("Open games"), pad, h - 38f, w - pad * 2f);
            _gamesW = w - pad * 2f;
            _gamesH = h - 118f;
            Kit.Text(win, "HeadHost", pad + 22f, h - 78f, Loc.T("Host"), 13.5f, Ink.Dim);
            Kit.Text(win, "HeadGame", pad + 320f, h - 78f, Loc.T("Game"), 13.5f, Ink.Dim);
            Kit.Text(win, "HeadMap", pad + 680f, h - 78f, Loc.T("Map"), 13.5f, Ink.Dim);
            Kit.Text(win, "HeadSeats", pad + _gamesW - 26f, h - 78f, Loc.T("Players"), 13.5f, Ink.Dim, Face.Text, Side.Right);
            Kit.Scroll(win, "List", pad, 26f, _gamesW, _gamesH, out _gamesList);
            _noGames = Kit.Text(win, "NoGames", w * 0.5f, 26f + _gamesH * 0.5f, "", 18f, Ink.Dim, Face.Text, Side.Centre, 760f);
            _noGames.textWrappingMode = TextWrappingModes.Normal;
            _noGames.overflowMode = TextOverflowModes.Overflow;
            _noGames.rectTransform.sizeDelta = new Vector2(760f, 120f) * Kit.U;

            var direct = Window(_browsePane, "Direct", x0, MenuStage.Low, x1, 262f, pattern: false);
            const float mid = 70f;
            MenuStage.Caption(direct, "By its address", "For a host this list does not show.", pad, mid, 330f);
            Kit.Text(direct, "Ip", 480f, mid, Loc.T("Address"), 15f, Ink.Dim, Face.Text, Side.Right);
            var ip = Kit.Input(direct, "IpField", 496f, mid - 19f, 270f, 38f, _directIp, 60);
            ip.onValueChanged.AddListener(v => _directIp = v);
            ip.onSubmit.AddListener(_ => JoinDirect());
            Kit.Text(direct, "Port", 840f, mid, Loc.T("Port"), 15f, Ink.Dim, Face.Text, Side.Right);
            var port = Kit.Input(direct, "PortField", 856f, mid - 19f, 104f, 38f, _directPort, 5);
            port.onValueChanged.AddListener(v => _directPort = v);
            port.onSubmit.AddListener(_ => JoinDirect());
            Kit.Word(direct, "StartDirect", Loc.T("Join"), w - pad - 170f, mid - 22f, 170f, 44f, JoinDirect, "btn", 17f);
        }

        /// <summary>Shows the games there are. The rows stay the same objects, so a row under the
        /// pointer does not vanish when the list is heard again.</summary>
        private void RefreshGames()
        {
            if (_selectedGame != null && !_discoveredGames.Contains(_selectedGame)) _selectedGame = null;
            // Shown only with a game to go to: with none chosen it would mean nothing.
            Kit.SetActive(_go, _state == LobbyState.BrowseGames && _selectedGame != null && _selectedGame.HasRoom);

            int n = _discoveredGames.Count;
            Kit.SetActive(_noGames, n == 0);
            if (n == 0)
            {
                // After some quiet seconds the search has failed, not lagged: name the
                // two causes behind nearly every LAN discovery failure, and the way round them.
                bool quiet = Time.realtimeSinceStartup - _browseEnteredAt > DISCOVERY_TIMEOUT * 2f;
                _noGames.text = quiet
                    ? Loc.T("No host heard yet — check both PCs share a network and the firewall allows the game, or join by IP below.")
                    : Loc.T("Searching for games…");
            }

            float tall = Mathf.Max(_gamesH, n * GamePitch);
            if (Mathf.Abs(_gamesList.sizeDelta.y - tall * Kit.U) > 0.5f) Kit.Tall(_gamesList, tall);
            for (int i = 0; i < n; i++)
            {
                if (i == _gameRows.Count) _gameRows.Add(MakeGameRow());
                var r = _gameRows[i];
                var g = _discoveredGames[i];
                r.Game = g;
                Kit.Place(r.Root, 0f, tall - GameH - i * GamePitch, _gamesW - 12f, GameH);
                Kit.SetActive(r.Root, true);
                r.Name.text = g.HostName;
                r.Title.text = g.GameName;
                r.Map.text = MapNameOf(g);
                r.Seats.text = g.SlotsTotal <= 0 ? "" : $"{g.SlotsUsed} / {g.SlotsTotal}";
                r.Name.GetComponent<SkinText>().Colour(g.HasRoom ? Ink.Text : Ink.Dim);
                r.Seats.GetComponent<SkinText>().Colour(g.HasRoom ? Ink.Good : Ink.Bad);
                DressGame(r);
            }
            for (int i = n; i < _gameRows.Count; i++) Kit.SetActive(_gameRows[i].Root, false);
        }

        private GameRow MakeGameRow()
        {
            var r = new GameRow { Root = Kit.Box(_gamesList, "Game", 0f, 0f, _gamesW - 12f, GameH) };
            Kit.Tray(r.Root);
            var hit = Kit.Flat(r.Root, "Hit", Color.white, ray: true);
            hit.rectTransform.anchorMin = Vector2.zero; hit.rectTransform.anchorMax = Vector2.one;
            hit.rectTransform.offsetMin = Vector2.one * 4f; hit.rectTransform.offsetMax = Vector2.one * -4f;
            r.Band = hit.gameObject.AddComponent<SkinTint>().Set(Ink.Focus, 0f);
            var edge = Kit.Flat(r.Root, "Edge", Color.white);
            Kit.Place(edge.rectTransform, 2f, 5f, 2.4f, GameH - 10f);
            r.Edge = edge.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0f);
            r.Name = Kit.Text(r.Root, "Host", 22f, GameH * 0.5f, "", 18f, Ink.Text, Face.Bold, Side.Left, 280f);
            r.Title = Kit.Text(r.Root, "Title", 320f, GameH * 0.5f, "", 17f, Ink.Text, Face.Text, Side.Left, 340f);
            // Both are other people's typing: letters only, no markup.
            r.Name.richText = r.Title.richText = false;
            r.Map = Kit.Text(r.Root, "MapLabel", 680f, GameH * 0.5f, "", 17f, Ink.Text, Face.Text, Side.Left, 290f);
            r.Seats = Kit.Text(r.Root, "Seats", _gamesW - 38f, GameH * 0.5f, "", 18f, Ink.Good, Face.Bold, Side.Right, 120f);
            var b = hit.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            b.targetGraphic = hit;
            b.onClick.AddListener(() =>
            {
                _selectedGame = ReferenceEquals(r.Game, _selectedGame) ? null : r.Game;
                RefreshGames();
            });
            var relay = UITooltip.Relay(hit.gameObject);
            relay.OnEnter = () => { r.In = true; DressGame(r); };
            relay.OnExit = () => { r.In = false; DressGame(r); };
            return r;
        }

        private void DressGame(GameRow r)
        {
            bool on = ReferenceEquals(r.Game, _selectedGame) && r.Game != null;
            r.Band.Set(on ? Ink.Accent : Ink.Focus, on ? 0.13f : r.In ? 0.07f : 0f);
            r.Edge.Set(Ink.Accent, on ? 1f : 0f);
        }

        /// <summary>The map as the player knows it. One this build does not have shows
        /// its raw name: a useful thing to see before trying to join it.</summary>
        private static string MapNameOf(DiscoveredGame g)
        {
            if (string.IsNullOrEmpty(g.MapScene)) return "";
            for (int i = 0; i < MapRegistry.Maps.Count; i++)
                if (MapRegistry.Maps[i].SceneName == g.MapScene) return MapPreviewWidget.DisplayName(i);
            return g.MapScene;
        }

        // ── Waiting for the host ────────────────────────────────────────

        private void BuildWait()
        {
            const float w = 640f, h = 260f;
            var win = Window(_waitPane, "Connecting", (Kit.ScreenW - w) * 0.5f, 420f, (Kit.ScreenW + w) * 0.5f, 420f + h);
            Kit.Icon(win, "Sign", "sandglass_1", w * 0.5f, h - 84f, 62f);
            Kit.Text(win, "Title", w * 0.5f, h - 150f, MenuStage.Sentence(Loc.T("CONNECTING...")), 26f, Ink.Accent, Face.Title, Side.Centre, w - 60f);
            _waiting = Kit.Text(win, "Say", w * 0.5f, h - 196f, "", 16.5f, Ink.Dim, Face.Text, Side.Centre, w - 60f);
        }

        // ── The lobby ───────────────────────────────────────────────────

        private void BuildLobby()
        {
            _map = new LobbyMapPane(_stage, _lobbyPane) { Picked = PickMap };

            const float x0 = 768f, pad = 30f;
            float w = MenuStage.Right - x0, h = MenuStage.High - MenuStage.Low;
            var win = Window(_lobbyPane, "Match", x0, MenuStage.Low, MenuStage.Right, MenuStage.High);
            MenuStage.Heading(win, MenuStage.Sentence(Loc.T("PLAYERS")), pad, h - 34f, w - pad * 2f);
            // The thing that is being named is on the screen while it is named.
            _nameLabel = Kit.Text(win, "GameNameLabel", w - pad - 296f, h - 31f, Loc.T("Name of the game"), 14f, Ink.Dim, Face.Text, Side.Right);
            _nameField = Kit.Input(win, "GameName", w - pad - 284f, h - 47f, 284f, 32f, _gameName, 32, 16f);
            _nameField.onValueChanged.AddListener(v =>
            {
                if (!_isHost) return;
                _gameName = v;
                RefreshTitle();
                SyncLobbyState();   // the others' titles follow, and so does TWB_GAME
            });

            _levels = LobbyOptions.Shown(LobbyOptions.DifficultyOptions);
            _hostLevels = new string[_levels.Length + 1];
            _levels.CopyTo(_hostLevels, 0);
            _hostLevels[_levels.Length] = MenuStage.Sentence(Loc.T(OpenSeatOption));
            _roster = new LobbyRoster(win, pad, w - pad, h - 84f)
            {
                Added = AddPlayer,
                Removed = _ => RemoveLastSlot(),
                ColourPressed = AskColour,
                TeamPicked = (i, v) => Set(() => LobbyConfig.Slots[i].TeamIndex = (byte)v),
                StrategyPicked = (i, v) => Set(() => LobbyConfig.Slots[i].AIStrategy = (LobbyAIStrategy)v),
                LevelPicked = (i, v) => Set(() =>
                {
                    // The last entry opens the seat for a player; any other runs an AI.
                    var slot = _networkSlots[i];
                    slot.Type = v >= _levels.Length ? SlotType.Empty : SlotType.AI;
                    if (slot.Type == SlotType.AI) slot.AIDifficulty = LobbyOptions.LevelOf(v);
                }),
                CulturePicked = (i, c) =>
                {
                    if (_isHost) Set(() => LobbyConfig.Slots[i].StartCulture = c);
                    else SendCultureSet(i, c);
                },
            };

            float col = (w - pad * 2f - 56f) / 3f, top = 160f;
            float X(int i) => pad + i * (col + 28f);
            MenuStage.Heading(win, Loc.T("Rules"), pad, top + 47f, w - pad * 2f);
            MenuStage.Caption(win, "Starting resources", "What every side begins with.", X(0), top, col - 124f);
            _resources = Kit.Picker(win, "Resources", X(0) + col - 116f, top - 17f, 116f, 34f).Options(LobbyOptions.Shown(LobbyOptions.ResourceNames));
            _resources.Picked = v => Set(() => _startResources = (StartingResourcesLevel)v);
            _fogSwitch = SkirmishPanel.Rule(win, "Fog of war", "Scouts must uncover the map.", X(1), top, col, on => Set(() => _fogOfWar = on));
            _curseSwitch = SkirmishPanel.Rule(win, "The curse", "It claims ground and sends its own.", X(2), top, col, on => Set(() => _borderEnabled = on));
            _cultureSwitch = SkirmishPanel.Rule(win, "Start with a culture", "Each player's is chosen above.", X(0), top - 64f, col, on => Set(() => _startWithCulture = on));
        }

        /// <summary>The host changes something of the match: show it, and tell the others. From
        /// anybody else it changes nothing - the control goes back to the host's value.</summary>
        private void Set(System.Action change)
        {
            if (_isHost) change();
            SyncRules();
            RefreshSlots(_isHost);
            if (_isHost) SyncLobbyState();
        }

        private void PickMap(int index)
        {
            if (!_isHost || index == _selectedMapIndex) return;
            _selectedMapIndex = index;
            // A smaller map seats fewer players, and the roster is the only place
            // the lobby's size lives.
            ClampRoster();
            RefreshMap();
            RefreshSlots(true);
            SyncLobbyState();
        }

        // ── Refresh ─────────────────────────────────────────────────────

        private void SetState(LobbyState state)
        {
            if (state == LobbyState.BrowseGames && _state != LobbyState.BrowseGames)
                _browseEnteredAt = Time.realtimeSinceStartup;
            if (state != LobbyState.BrowseGames) _selectedGame = null;
            _state = state;
            RefreshUi();
        }

        private void RefreshUi()
        {
            // _error stays English in state (some of it is put together from
            // translated templates already, which pass through unchanged).
            _stage.Say(_error == null ? null : Loc.T(_error), bad: true);

            if (_state != _renderedState) { Open(); return; }
            switch (_state)
            {
                case LobbyState.HostLobby:
                    if (LobbySignature(true) != _renderedSignature) RefreshSlots(true);
                    break;
                case LobbyState.ClientLobby:
                    if (LobbySignature(false) != _renderedSignature) RefreshSlots(false);
                    if (_selectedMapIndex != _renderedMapIndex) RefreshMap();
                    SyncRules();
                    break;
                case LobbyState.BrowseGames:
                    RefreshGames();
                    break;
            }
        }

        /// <summary>Shows the pane of the state it is in.</summary>
        private void Open()
        {
            _renderedState = _state;
            bool lobby = _state == LobbyState.HostLobby || _state == LobbyState.ClientLobby;
            Kit.SetActive(_choicePane, _state == LobbyState.MainChoice);
            Kit.SetActive(_browsePane, _state == LobbyState.BrowseGames);
            Kit.SetActive(_waitPane, _state == LobbyState.Connecting);
            Kit.SetActive(_lobbyPane, lobby);

            _back.Label.text = Loc.T(_state == LobbyState.MainChoice ? "Main Menu"
                : _state == LobbyState.HostLobby ? "Close the lobby"
                : _state == LobbyState.ClientLobby ? "Leave the lobby"
                : _state == LobbyState.Connecting ? "Cancel" : "Back");
            _go.Label.text = _state == LobbyState.BrowseGames ? Loc.T("Join") : MenuStage.Sentence(Loc.T("START MATCH"));
            Kit.SetActive(_go, _state == LobbyState.HostLobby);
            _waiting.text = Loc.T("Please wait...");
            RefreshTitle();
            if (lobby)
            {
                _map.Usable = _isHost;
                RefreshMap();
                SyncRules();
                RefreshSlots(_isHost);
            }
            else if (_state == LobbyState.BrowseGames) RefreshGames();
        }

        /// <summary>The screen's name, and in a lobby the game's: both sides read the same,
        /// for the name travels on TWB_LOBBY.</summary>
        private void RefreshTitle()
        {
            bool lobby = _state == LobbyState.HostLobby || _state == LobbyState.ClientLobby;
            string name = lobby && !string.IsNullOrWhiteSpace(_gameName) ? _gameName.Trim() : null;
            _stage.Title(name == null ? Loc.T("Multiplayer") : Loc.T("Multiplayer") + "   –   " + name);
        }

        private void RefreshMap()
        {
            _renderedMapIndex = _selectedMapIndex;

            // Start positions belong to the map — changing map invalidates
            // every assignment. docs/Design/Lobby_Setup.md
            // HOST ONLY (2026-11-30): a client's assignments are the host's,
            // read from TWB_LOBBY. A joining client's first lobby message set
            // the map AND the assignments, then this wiped them because its
            // own "map the starts belong to" was still unset - so a player who
            // joined after the host had placed everyone saw an empty map until
            // the host changed something.
            if (_isHost && _selectedMapIndex != _startsMapIndex)
            {
                for (int i = 0; i < LobbyConfig.Slots.Length; i++)
                    if (LobbyConfig.Slots[i] != null)
                        LobbyConfig.Slots[i].StartIndex = PlayerSlot.AutoStart;
                _startsMapIndex = _selectedMapIndex;
            }

            _map.Preview.StartState = GetStartState;
            // Only the host places players: start assignment is part of the
            // lobby state the host broadcasts, so a client editing it locally
            // would just be overwritten by the next TWB_LOBBY.
            _map.Preview.OnStartClicked = _isHost ? OnStartPositionClicked : (System.Action<int>)null;
            _map.Show(_selectedMapIndex);
        }

        /// <summary>The rules as the host set them. None of this tells anybody: it runs when the
        /// host's state arrives, and an echo would have the client write it back.</summary>
        private void SyncRules()
        {
            _fogSwitch.SetOn(_fogOfWar);
            _curseSwitch.SetOn(_borderEnabled);
            _cultureSwitch.SetOn(_startWithCulture);
            _resources.Show((int)_startResources);
            _fogSwitch.Usable = _curseSwitch.Usable = _cultureSwitch.Usable = _resources.Usable = _isHost;
            // The others read it in the screen's title.
            Kit.SetActive(_nameLabel, _isHost);
            Kit.SetActive(_nameField, _isHost);
            if (_nameField.text != _gameName) _nameField.SetTextWithoutNotify(_gameName);
            RefreshTitle();
        }

        /// <summary>Everything the seats show, as one comparable string.</summary>
        private string LobbySignature(bool isHost)
        {
            var sb = new StringBuilder(256);
            sb.Append(isHost).Append('|').Append(_mySlotIndex).Append('|').Append(LobbyConfig.ActiveSlotCount)
              .Append('|').Append(MaxPlayers()).Append('|').Append(_startWithCulture);
            for (int i = 0; i < LobbyRoster.Rungs; i++)
            {
                var n = _networkSlots[i];
                var l = LobbyConfig.Slots[i];
                sb.Append('|').Append((int)n.Type).Append(',').Append(n.PlayerName).Append(',').Append((int)n.AIDifficulty)
                  .Append(',').Append(l.ColorIndex).Append(',').Append(l.TeamIndex).Append(',').Append(l.StartIndex)
                  .Append(',').Append((int)l.AIStrategy).Append(',').Append(l.StartCulture);
            }
            return sb.ToString();
        }

        private void RefreshSlots(bool isHost)
        {
            _renderedSignature = LobbySignature(isHost);
            int active = LobbyConfig.ActiveSlotCount, cap = MaxPlayers();
            if (_selectedSlot >= active) _selectedSlot = -1;
            _roster.Cultured = _startWithCulture;
            // The host chooses a seat, then a start on the map, to place that player.
            _roster.Chosen = isHost ? ChooseSeat : (System.Action<int>)null;
            for (int i = 0; i < LobbyRoster.Rungs; i++)
            {
                if (i >= active)
                {
                    // Only the host can add anybody, so only the host sees the rungs to do it on.
                    _roster.Show(i, new RungState
                    {
                        Rung = !isHost ? Rung.Hidden : i == active && active < cap ? Rung.Add : i < cap ? Rung.Empty : Rung.None,
                    });
                    continue;
                }
                var seat = _networkSlots[i];
                var slot = LobbyConfig.Slots[i];
                bool ai = seat.Type == SlotType.AI, open = seat.Type == SlotType.Empty, mine = i == _mySlotIndex;
                _roster.Show(i, new RungState
                {
                    Rung = Rung.Taken,
                    Chosen = i == _selectedSlot,
                    Colour = slot.GetFactionColor(),
                    ColourUsable = isHost || mine,
                    Name = ai ? Loc.T("Computer")
                        : open ? isHost ? MenuStage.Sentence(Loc.T("waiting for player…")) : Loc.T("Free seat")
                        : string.IsNullOrEmpty(seat.PlayerName) ? Loc.T("Player") : seat.PlayerName,
                    Note = ai || open ? null : mine ? Loc.T("You") : i == 0 ? Loc.T("Host") : null,
                    Quiet = open,
                    Team = Mathf.Clamp(slot.TeamIndex, 0, Alliances.MaxTeams),
                    Computer = ai,
                    // It lives on LobbyConfig.Slots because that is the copy the AI bootstrap reads.
                    Strategy = (int)slot.AIStrategy,
                    Seat = ai || (isHost && open && i != 0),
                    Levels = isHost ? _hostLevels : _levels,
                    Level = ai ? LobbyOptions.OptionOf(seat.AIDifficulty) : _hostLevels.Length - 1,
                    Cultured = !open,
                    Culture = slot.StartCulture,
                    CultureUsable = isHost || mine,
                    Usable = isHost,
                    Removable = isHost && i == active - 1 && CanRemoveSlot(),
                });
            }
            _map.Preview.RefreshStartMarkers();
        }

        private void ChooseSeat(int index)
        {
            _selectedSlot = _selectedSlot == index ? -1 : index;
            RefreshSlots(_isHost);
        }

        private void AskColour(int index)
            => ColorPickerPopup.Open(_stage, _roster.ColourOf(index), LobbyConfig.Slots[index].ColorIndex,
                c => IsColorInUse(c, index), chosen =>
                {
                    if (_isHost) LobbyConfig.Slots[index].ColorIndex = chosen;
                    else SendColorSet(index, chosen);
                    RefreshSlots(_isHost);
                });
    }
}
