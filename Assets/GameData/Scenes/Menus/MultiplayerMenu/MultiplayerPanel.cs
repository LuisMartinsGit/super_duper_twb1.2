// MultiplayerPanel.cs
// The Multiplayer screen (MultiplayerMenu.unity), this half: who hosts and who
// joins, and everything that goes over the wire. What is on the screen is the other
// half, MultiplayerPanel.View.cs. Four panes: choice (host / join), browse (games
// heard on the network, or an address), connecting, and the lobby, which is the
// skirmish screen's (LobbyMapPane, LobbyRoster).
//
// Networking is byte-for-byte the protocol every previous lobby spoke:
//   TWB_GAME|GameName|HostName|GamePort|MapScene|SlotsUsed|SlotsTotal
//                                                  (Host -> Broadcast)
//   TWB_FIND|                                       (Client -> Broadcast; host answers TWB_GAME unicast)
//   TWB_JOIN|PlayerName|ClientPort|BuildFingerprint (Client -> Host)
//   TWB_ACCEPT|SlotIndex                            (Host -> Client)
//   TWB_REJECT|Reason                               (Host -> Client)
//   TWB_LOBBY|SlotCount|Layout|TwoSides|MapHalfSize|Fog|Border|MapScene|
//             MaxRes|StartAge|GameName|Slot0|Slot1|...   (Host -> Client)
//             ...where each SlotN is
//             Type,PlayerName,Difficulty,Colour,Team,Start,AIStrategy
//   TWB_COLOR|SlotIndex|ColorIndex                  (Client -> Host)
//   TWB_LEAVE|SlotIndex                             (Client -> Host)
//   TWB_START|Port|Seed|LockstepPort|Border|Scene|MatchSettingsBlob
//                                                   (Host -> Client)
//
// The trailing blob on TWB_START is MatchSettingsSync — every GameSettings
// value that shapes the simulated world. It is the ONLY thing that decides the
// client's start age, culture, starting resources and pathfinding cell size;
// before it existed those were read from whatever the client's own process had
// left in its statics, and the two peers built different worlds from tick 0.
// Legacy spawn fields (layout / sides / map size) are still sent and parsed
// for protocol compatibility but have no UI — every map is hand-authored.
// Sockets pump in Update(); OnDisable releases the ports.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using TheWaningBorder.Bootstrap;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Maps;
using TheWaningBorder.Core.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheWaningBorder.UI.Menus.Panels
{
    public sealed partial class MultiplayerPanel : MonoBehaviour
    {
        private const int BROADCAST_PORT = 47515;
        private const float BROADCAST_INTERVAL = 1.0f;
        private const float LOBBY_SYNC_INTERVAL = 0.5f;
        private const float DISCOVERY_TIMEOUT = 5.0f;
        private const float UI_REFRESH_INTERVAL = 0.5f;

        private const string MSG_GAME = "TWB_GAME|";
        /// <summary>Client -> Broadcast: "anyone hosting?" — the host answers
        /// with TWB_GAME unicast to the asker. Discovery must work in BOTH
        /// directions because either side's firewall can eat the other's
        /// broadcast; a unicast reply to a datagram the client just sent is the
        /// one inbound path consumer firewalls reliably allow.</summary>
        private const string MSG_FIND = "TWB_FIND|";
        private const string MSG_JOIN = "TWB_JOIN|";
        private const string MSG_LOBBY = "TWB_LOBBY|";
        private const string MSG_START = "TWB_START|";
        private const string MSG_ACCEPT = "TWB_ACCEPT|";
        private const string MSG_COLOR = "TWB_COLOR|";
        private const string MSG_LEAVE = "TWB_LEAVE|";
        /// <summary>Client -> Host: TWB_CULT|SlotIndex|Culture — the client's
        /// own START WITH CULTURE pick (StartCultureOption).</summary>
        private const string MSG_CULT = "TWB_CULT|";
        /// <summary>Host -> Client: this join cannot work, here is why.</summary>
        private const string MSG_REJECT = "TWB_REJECT|";

        // TWB_JOIN is a single UDP datagram; retry it while Connecting and
        // give up with an error instead of hanging on "Please wait..." forever.
        private const float JOIN_RETRY_INTERVAL = 1.0f;
        private const float JOIN_TIMEOUT = 6.0f;

        private enum LobbyState
        {
            MainChoice,
            HostLobby,
            BrowseGames,
            ClientLobby,
            Connecting
        }

        private class DiscoveredGame
        {
            public string GameName;
            public string HostName;
            public ushort Port;
            public IPEndPoint Endpoint;
            public float LastSeen;
            public string MapScene = "";
            public int SlotsUsed;
            public int SlotsTotal;

            /// <summary>A game with a seat free. A full lobby is listed —
            /// seeing it is useful — but it cannot be joined, which is what
            /// the browser gates CONNECT on.</summary>
            public bool HasRoom => SlotsTotal <= 0 || SlotsUsed < SlotsTotal;
            /// <summary>Endpoint came from a unicast TWB_FIND reply. That
            /// source address is the one the host's OWN routing table picked
            /// to reach us, so it wins over broadcast source addresses.</summary>
            public bool ViaProbeReply;
        }

        private class NetworkSlot
        {
            public SlotType Type = SlotType.Empty;
            public string PlayerName = "";
            public IPEndPoint Endpoint;
            public ushort ClientPort;
            public LobbyAIDifficulty AIDifficulty = LobbyAIDifficulty.Normal;
        }

        // ── Lobby state ─────────────────────────────────────────────────

        private LobbyState _state = LobbyState.MainChoice;
        private string _gameName = "My Game";
        // Who you are is a profile setting now, not something re-typed in
        // every lobby: OnEnable reads it from PlayerProfile, and Settings owns
        // it. NOT initialised from PlayerProfile here — a field initialiser
        // runs in the MonoBehaviour CONSTRUCTOR, on Unity's serialization
        // thread, where most of the engine API is off-limits. It throws there,
        // and because the throw aborts the constructor every field declared
        // below this line stays null, which surfaces as a pile of unrelated
        // NullReferenceExceptions in OnEnable / Update / Cleanup.
        private string _playerName = "";
        /// <summary>
        /// The standard game port. Not a setting: there is no UI for it, and
        /// <see cref="BindGamePort"/> moves off it by itself when it is busy.
        /// Direct connect still shows a port, because a joiner reaching a host
        /// that broadcast cannot find has no other way to name it.
        /// </summary>
        private const ushort DefaultGamePort = 7979;

        /// <summary>How many ports BindGamePort will try before giving up.</summary>
        private const int GamePortAttempts = 8;

        private ushort _port = DefaultGamePort;

        private int _selectedMapIndex;
        private SpawnLayout _layout;             // protocol compat, no UI
        private TwoSidesPreset _twoSides;        // protocol compat, no UI
        private int _spawnSeed;
        private bool _fogOfWar;
        private int _mapHalfSize;                // protocol compat, no UI
        private bool _borderEnabled;
        private StartingResourcesLevel _startResources;
        // START WITH CULTURE (StartCultureOption). Host-owned; rides TWB_LOBBY in
        // the old StartAge field.
        private bool _startWithCulture;

        // ── Network state ───────────────────────────────────────────────

        private UdpClient _hostSocket;

        // Host-only unicast socket, bound EXCLUSIVELY to the game port. All
        // lobby control traffic (JOIN/ACCEPT/COLOR/LEAVE/LOBBY/START) rides
        // this socket; _hostSocket stays discovery-broadcast only. Reason:
        // every instance binds 47515 with ReuseAddress, and Windows hands a
        // UNICAST datagram sent to a shared port to only ONE of the bound
        // sockets — with two instances on one PC the client's join usually
        // landed back on the client itself and the host never saw it.
        private UdpClient _joinSocket;

        private UdpClient _clientBroadcastSocket;
        private UdpClient _clientPrivateSocket;
        private ushort _clientPrivatePort;
        private bool _isHost;
        private int _mySlotIndex = -1;
        private IPEndPoint _hostEndpoint;
        private readonly List<DiscoveredGame> _discoveredGames = new List<DiscoveredGame>();

        /// <summary>
        /// Row the player has picked in the browse list, or null. Held as the
        /// DiscoveredGame itself, not the row GameObject: the list rebuilds on
        /// a timer while browsing, so any reference to a row is stale within
        /// the second. The advert handler updates an existing entry in place
        /// and only allocates for a genuinely new host, so this reference
        /// survives every refresh until the game actually goes away.
        /// </summary>
        private DiscoveredGame _selectedGame;
        private readonly NetworkSlot[] _networkSlots = new NetworkSlot[8];
        private float _lastBroadcast;
        private float _lastFindProbe;
        private float _browseEnteredAt;
        private bool _loggedAdvertTargets;
        private float _lastLobbySync;
        private float _lastUiRefresh;
        private string _error;
        private string _directIp = "127.0.0.1";
        private string _directPort = DefaultGamePort.ToString();
        private DiscoveredGame _pendingJoin;
        private float _joinFirstSent;
        private float _joinLastSent;

        private LobbyState _renderedState = (LobbyState)(-1);
        private int _renderedMapIndex = -1;

        // ── Lifecycle ───────────────────────────────────────────────────

        private void OnEnable()
        {
            GameSettings.IsMultiplayer = true;
            GameSettings.TutorialActive = false;   // sticky static; see TutorialMenuItem
            LobbyConfig.SetupMultiplayer(GameSettings.TotalPlayers);

            for (int i = 0; i < 8; i++)
                _networkSlots[i] = new NetworkSlot();
            _spawnSeed = UnityEngine.Random.Range(1, 99999);

            _selectedMapIndex = Mathf.Max(0, MapRegistry.IndexOf(GameSettings.SelectedMapScene));
            _layout = GameSettings.SpawnLayout;
            _twoSides = GameSettings.TwoSides;
            _fogOfWar = GameSettings.FogOfWarEnabled;
            _mapHalfSize = GameSettings.MapHalfSize;
            _borderEnabled = GameSettings.BorderEnabled;
            _startResources = GameSettings.StartingResources;
            _startWithCulture = GameSettings.PerFactionStartCulture;
            _playerName = PlayerProfile.PlayerName;
            _error = null;
            _renderedState = (LobbyState)(-1);
            _renderedMapIndex = -1;

            Build();

            // Two buttons, HOST and JOIN. Discovery does NOT start here: it
            // binds the broadcast port, and a player heading for HOST would
            // have to have it torn down again a moment later. JOIN starts it.
            SetState(LobbyState.MainChoice);
        }

        private void OnDisable()
        {
            Cleanup();
        }

        private void Update()
        {
            if (_isHost) HostUpdate();
            else ClientUpdate();

            float now = Time.realtimeSinceStartup;
            _discoveredGames.RemoveAll(g => now - g.LastSeen > DISCOVERY_TIMEOUT);

            if (_state == LobbyState.Connecting && _pendingJoin != null)
            {
                if (now - _joinFirstSent > JOIN_TIMEOUT)
                {
                    _pendingJoin = null;
                    _error = "No response from host.";
                    SetState(LobbyState.BrowseGames);
                }
                else if (now - _joinLastSent >= JOIN_RETRY_INTERVAL)
                {
                    _joinLastSent = now;
                    SendJoinRequest(_pendingJoin);
                }
            }

            // Network handlers can move the state machine (TWB_ACCEPT ->
            // ClientLobby); rebuild right away, otherwise throttle.
            if (_state != _renderedState || now - _lastUiRefresh >= UI_REFRESH_INTERVAL)
            {
                _lastUiRefresh = now;
                RefreshUi();
            }
        }

        // ── The two ways in ─────────────────────────────────────────────

        /// <summary>
        /// HOST opens the lobby at once: everything there is to set is set in the
        /// lobby itself.
        ///
        /// Cleanup() before StartHost() stays even though the choice opens with no
        /// sockets: BackAction can land there from a browse or a client lobby that
        /// did have them, and hosting wants the broadcast port plus an EXCLUSIVE bind
        /// on the game port. Two sockets on one port in one process is silent
        /// misrouting, with Windows free to deliver a join to whichever it likes.
        /// </summary>
        private void Host()
        {
            _error = null;
            Cleanup();
            StartHost();
            SetState(LobbyState.HostLobby);
        }

        /// <summary>JOIN opens the list and starts looking.</summary>
        private void Browse()
        {
            _error = null;
            if (_clientBroadcastSocket == null) StartClient();
            SetState(LobbyState.BrowseGames);
        }

        /// <summary>One button, two jobs: join while browsing, start in the lobby.</summary>
        private void Go()
        {
            _error = null;
            if (_state == LobbyState.BrowseGames)
            {
                if (_selectedGame != null && _selectedGame.HasRoom) JoinGame(_selectedGame);
            }
            else StartMultiplayerGame();
        }

        // ── Lobby size ──────────────────────────────────────────────────
        // The host grows and shrinks the lobby from the roster ladder, not
        // from a spinner. TWB_LOBBY already carries SlotCount as its first
        // field, so every change reaches connected clients on the next
        // SyncLobbyState with no protocol work.

        /// <summary>
        /// Slots this map can seat. A four-start map cannot host eight, and
        /// CycleMap can move to a smaller map at any time — hence
        /// <see cref="ClampRoster"/>.
        ///
        /// The empty-registry guard is not theoretical: MapPreviewWidget
        /// indexes Maps through Mathf.Clamp(i, 0, Count - 1), which is -1 when
        /// the list is empty, and StartHost reaches this before anything has
        /// checked that a map exists.
        /// </summary>
        private int MaxPlayers() =>
            MapRegistry.Maps.Count == 0 ? 8 : MapPreviewWidget.MaxPlayers(_selectedMapIndex);

        private void ClampRoster()
        {
            if (LobbyConfig.ActiveSlotCount > MaxPlayers())
            {
                SetSlotCount(MaxPlayers());
                if (_selectedSlot >= LobbyConfig.ActiveSlotCount) _selectedSlot = -1;
            }
        }

        /// <summary>
        /// Set the lobby size.
        ///
        /// Deliberately NOT LobbyConfig.SetupMultiplayer, which SkirmishPanel's
        /// namesake has to call and then undo: that helper rewrites every
        /// slot's Type and AIDifficulty, and here those live on _networkSlots,
        /// which is the authoritative copy the host broadcasts. Writing the
        /// count on its own leaves colours, teams and start positions exactly
        /// as the host set them, so there is nothing to save and restore.
        /// </summary>
        private void SetSlotCount(int count)
        {
            LobbyConfig.ActiveSlotCount = Mathf.Clamp(count, 2, MaxPlayers());
        }

        /// <summary>Open one more slot. It starts EMPTY rather than AI: a
        /// multiplayer lobby exists for humans to walk into, and the host can
        /// still turn the rung into an AI with its OPEN button.</summary>
        private void AddPlayer()
        {
            if (!_isHost) return;

            int idx = LobbyConfig.ActiveSlotCount;
            if (idx >= MaxPlayers()) return;

            SetSlotCount(idx + 1);
            if (idx < LobbyConfig.ActiveSlotCount)
            {
                _networkSlots[idx].Type = SlotType.Empty;
                _networkSlots[idx].PlayerName = "";
                _networkSlots[idx].Endpoint = null;
                _networkSlots[idx].AIDifficulty = LobbyAIDifficulty.Normal;
            }

            RefreshSlots(true);
            SyncLobbyState();
        }

        /// <summary>
        /// Close the BOTTOM slot.
        ///
        /// Only the bottom one, where the skirmish roster puts an X on every
        /// row. SkirmishPanel.RemoveSlot shifts the slots above it down, which
        /// is safe when nobody is connected and is not safe here: a lobby slot
        /// index IS the lockstep player index, so shifting would renumber
        /// every client mid-lobby. Shrinking from the bottom renumbers nobody.
        /// A slot with a human in it is not removable at all — see
        /// CanRemoveSlot.
        /// </summary>
        private void RemoveLastSlot()
        {
            if (!_isHost || !CanRemoveSlot()) return;

            int last = LobbyConfig.ActiveSlotCount - 1;
            _networkSlots[last].Type = SlotType.Empty;
            _networkSlots[last].PlayerName = "";
            _networkSlots[last].Endpoint = null;

            SetSlotCount(LobbyConfig.ActiveSlotCount - 1);
            if (_selectedSlot >= LobbyConfig.ActiveSlotCount) _selectedSlot = -1;

            RefreshSlots(true);
            SyncLobbyState();
        }

        private bool CanRemoveSlot()
        {
            int last = LobbyConfig.ActiveSlotCount - 1;
            if (last <= 0) return false;                    // never the host's own slot
            if (LobbyConfig.ActiveSlotCount <= 2) return false; // a match needs two
            return _networkSlots[last].Type != SlotType.Human;  // somebody is standing there
        }

        private void BackAction()
        {
            _error = null;
            switch (_state)
            {
                case LobbyState.MainChoice:
                    Cleanup();
                    LeaveScreen();
                    break;
                case LobbyState.BrowseGames:
                case LobbyState.HostLobby:
                    // Every one of these is one step in from the choice pane,
                    // so back means back to HOST / JOIN — and the sockets go
                    // with them, because the next choice may be the other one.
                    Cleanup();
                    SetState(LobbyState.MainChoice);
                    break;
                case LobbyState.ClientLobby:
                case LobbyState.Connecting:
                    SendLeave();
                    _pendingJoin = null;
                    Cleanup();
                    StartClient();
                    SetState(LobbyState.BrowseGames);
                    break;
            }
        }

        private static void LeaveScreen()
            => SceneManager.LoadScene(TheWaningBorder.Core.SceneNames.Menu);

        // ── Start positions (host-assigned) ─────────────────────────────

        private int _selectedSlot = -1;
        private int _startsMapIndex = -1;

        private static int SlotHolding(int startIndex)
        {
            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var s = LobbyConfig.Slots[i];
                if (s != null && s.StartIndex == startIndex) return i;
            }
            return -1;
        }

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
            if (!_isHost) return;

            int holder = SlotHolding(startIndex);

            if (_selectedSlot < 0 || _selectedSlot >= LobbyConfig.ActiveSlotCount)
            {
                if (holder >= 0)
                {
                    LobbyConfig.Slots[holder].StartIndex = PlayerSlot.AutoStart;
                    _map.Preview.RefreshStartMarkers();
                    SyncLobbyState();
                }
                return;
            }

            var sel = LobbyConfig.Slots[_selectedSlot];
            if (sel.StartIndex == startIndex)
                sel.StartIndex = PlayerSlot.AutoStart;
            else
            {
                if (holder >= 0) LobbyConfig.Slots[holder].StartIndex = PlayerSlot.AutoStart;
                sel.StartIndex = startIndex;
            }

            _map.Preview.RefreshStartMarkers();
            SyncLobbyState();
        }

        private void JoinDirect()
        {
            _error = null;
            // Be forgiving: empty and "localhost" mean this machine (the
            // common two-instances-on-one-PC test), and anything that is not
            // a dotted address gets a DNS lookup before we reject it.
            string raw = (_directIp ?? "").Trim();
            if (raw.Length == 0 || raw.Equals("localhost", StringComparison.OrdinalIgnoreCase))
                raw = "127.0.0.1";

            if (!IPAddress.TryParse(raw, out var addr))
            {
                try
                {
                    addr = Dns.GetHostAddresses(raw)
                        .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
                }
                catch { addr = null; }

                if (addr == null)
                {
                    _error = string.Format(Loc.T("Invalid IP address: {0}"), _directIp);
                    RefreshUi();
                    return;
                }
            }
            if (!ushort.TryParse(_directPort.Trim(), out ushort port) || port == 0)
            {
                _error = string.Format(Loc.T("Invalid port: {0}"), _directPort);
                RefreshUi();
                return;
            }
            var game = new DiscoveredGame
            {
                GameName = "Direct",
                HostName = _directIp,
                Port = port,
                Endpoint = new IPEndPoint(addr, port),
                LastSeen = Time.realtimeSinceStartup
            };
            JoinGame(game);
            RefreshUi();
        }

        // ── NETWORKING — identical protocol to every previous lobby ─────

        private void StartHost()
        {
            _isHost = true;
            _mySlotIndex = 0;

            _networkSlots[0].Type = SlotType.Human;
            _networkSlots[0].PlayerName = _playerName;

            // Every slot but the host's opens EMPTY, i.e. joinable. It used to
            // open as AI, which was defensible when the host had just typed a
            // player count into the setup window and clearly meant "fill it" —
            // but that spinner is gone, and a LAN lobby whose only free seat is
            // occupied by a bot nobody asked for is a lobby nobody can join
            // until the host clicks the seat empty again. The host turns a rung
            // into an AI with its OPEN button, same as any other slot.
            for (int i = 1; i < 8; i++) _networkSlots[i].Type = SlotType.Empty;

            // A map change can have shrunk what this lobby can seat since the
            // count was last set.
            ClampRoster();

            try
            {
                _hostSocket = CreateBroadcastSocket(BROADCAST_PORT);
                BindGamePort();
            }
            catch (SocketException se)
            {
                string hint = se.SocketErrorCode == SocketError.AddressAlreadyInUse
                    ? string.Format(Loc.T("Port {0} already in use. Close other game instances or restart Unity."), BROADCAST_PORT)
                    : string.Format(Loc.T("Socket error ({0}): {1}"), se.SocketErrorCode, se.Message);
                _error = string.Format(Loc.T("Network error: {0}"), hint);
            }
            catch (Exception e)
            {
                _error = string.Format(Loc.T("Failed to start host: {0}"), e.Message);
            }
        }

        /// <summary>
        /// Take the lobby's game port, walking upward if the standard one is
        /// busy. The player is never asked: a discovering client reads the
        /// port out of the TWB_GAME advert, so the only party that ever needed
        /// to know it was the host itself.
        ///
        /// The bind is EXCLUSIVE on purpose — two sockets sharing this port in
        /// one process is silent misrouting, with Windows free to deliver a
        /// join to whichever it likes. So the busy case is handled by moving,
        /// not by sharing.
        ///
        /// STEP OF TWO, not one. StartMultiplayerGame hands lockstep
        /// <c>_port + 1</c>, so a second host on the same machine stepping to
        /// 7980 would collide its GAME port against the first host's LOCKSTEP
        /// port — which fails late, mid-launch, instead of here.
        /// </summary>
        private void BindGamePort()
        {
            for (int i = 0; i < GamePortAttempts; i++)
            {
                ushort candidate = (ushort)(DefaultGamePort + i * 2);
                try
                {
                    _joinSocket = new UdpClient(candidate);
                    _port = candidate;
                    if (i > 0)
                        Debug.Log($"[MultiplayerPanel] Game port {DefaultGamePort} was busy — "
                                  + $"hosting on {candidate} instead. Clients discover this from "
                                  + "the advert, so nothing needs telling.");
                    return;
                }
                catch (SocketException se)
                    when (se.SocketErrorCode == SocketError.AddressAlreadyInUse)
                {
                    // Next candidate.
                }
            }

            _error = string.Format(
                Loc.T("No free game port in {0}-{1}. Close other game instances."),
                DefaultGamePort, DefaultGamePort + (GamePortAttempts - 1) * 2);
        }

        private void StartClient()
        {
            _isHost = false;
            _mySlotIndex = -1;

            try
            {
                _clientBroadcastSocket = CreateBroadcastSocket(BROADCAST_PORT);
                _clientPrivateSocket = new UdpClient(0);
                _clientPrivateSocket.EnableBroadcast = true; // TWB_FIND probes
                _clientPrivatePort = (ushort)((IPEndPoint)_clientPrivateSocket.Client.LocalEndPoint).Port;
                Debug.Log($"[MultiplayerPanel] Browsing for LAN games — listening on UDP "
                          + $"{BROADCAST_PORT}, probing from port {_clientPrivatePort}.");
            }
            catch (SocketException se)
            {
                string hint = se.SocketErrorCode == SocketError.AddressAlreadyInUse
                    ? string.Format(Loc.T("Port {0} already in use. Close other game instances or restart Unity."), BROADCAST_PORT)
                    : string.Format(Loc.T("Socket error ({0}): {1}"), se.SocketErrorCode, se.Message);
                _error = string.Format(Loc.T("Network error: {0}"), hint);
            }
            catch (Exception e)
            {
                _error = string.Format(Loc.T("Failed to start client: {0}"), e.Message);
            }
        }

        private void HostUpdate()
        {
            if (_hostSocket == null) return;

            float now = Time.realtimeSinceStartup;

            if (now - _lastBroadcast >= BROADCAST_INTERVAL)
            {
                _lastBroadcast = now;
                BroadcastGameInfo();
            }

            // Receive messages (guard the socket in the condition — a handler
            // can dispose+null it mid-loop). The broadcast socket is still
            // drained as a fallback for stray control messages, but the join
            // socket is the real lobby-control inbox.
            while (_hostSocket != null && _hostSocket.Available > 0)
            {
                try
                {
                    IPEndPoint remote = null;
                    byte[] data = _hostSocket.Receive(ref remote);
                    string msg = Encoding.UTF8.GetString(data);
                    HandleHostMessage(msg, remote);
                }
                catch { }
            }

            while (_joinSocket != null && _joinSocket.Available > 0)
            {
                try
                {
                    IPEndPoint remote = null;
                    byte[] data = _joinSocket.Receive(ref remote);
                    string msg = Encoding.UTF8.GetString(data);
                    HandleHostMessage(msg, remote);
                }
                catch { }
            }

            if (now - _lastLobbySync >= LOBBY_SYNC_INTERVAL)
            {
                _lastLobbySync = now;
                SyncLobbyState();
            }
        }

        private void ClientUpdate()
        {
            // Active probe while browsing: a firewall that silently eats the
            // host's broadcast usually still lets through a REPLY to a datagram
            // this machine sent first. The probe leaves from the private socket,
            // so the host's unicast answer lands on a port only this instance
            // owns — immune to the shared-port delivery quirk documented on
            // _joinSocket.
            if (_state == LobbyState.BrowseGames && _clientPrivateSocket != null)
            {
                float now = Time.realtimeSinceStartup;
                if (now - _lastFindProbe >= BROADCAST_INTERVAL)
                {
                    _lastFindProbe = now;
                    byte[] probe = Encoding.UTF8.GetBytes(MSG_FIND);
                    foreach (var target in BroadcastTargets())
                    {
                        try { _clientPrivateSocket.Send(probe, probe.Length, target); } catch { }
                    }
                }
            }

            // NOTE: a handler (e.g. TWB_START -> StartAsClient -> Cleanup) can
            // dispose+null these sockets mid-loop, so the null-check must be
            // IN the while condition.
            if (_clientBroadcastSocket != null)
            {
                while (_clientBroadcastSocket != null && _clientBroadcastSocket.Available > 0)
                {
                    try
                    {
                        IPEndPoint remote = null;
                        byte[] data = _clientBroadcastSocket.Receive(ref remote);
                        string msg = Encoding.UTF8.GetString(data);
                        HandleClientBroadcast(msg, remote);
                    }
                    catch { }
                }
            }

            if (_clientPrivateSocket != null)
            {
                while (_clientPrivateSocket != null && _clientPrivateSocket.Available > 0)
                {
                    try
                    {
                        IPEndPoint remote = null;
                        byte[] data = _clientPrivateSocket.Receive(ref remote);
                        string msg = Encoding.UTF8.GetString(data);
                        HandleClientMessage(msg, remote);
                    }
                    catch { }
                }
            }
        }

        private void BroadcastGameInfo()
        {
            string msg = MSG_GAME + AdvertBody();
            byte[] data = Encoding.UTF8.GetBytes(msg);
            var targets = BroadcastTargets();
            foreach (var target in targets)
            {
                // Per-target try: a send can fail on an interface with no
                // route (VPN mid-connect) and the rest must still go out.
                try { _hostSocket.Send(data, data.Length, target); } catch { }
            }

            if (!_loggedAdvertTargets)
            {
                _loggedAdvertTargets = true;
                Debug.Log($"[MultiplayerPanel] Hosting '{_gameName}' — advertising on "
                          + string.Join(", ", targets.Select(t => t.Address.ToString()))
                          + $" (UDP {BROADCAST_PORT}), lobby port {_port}.");
            }
        }

        // ── Broadcast targets ───────────────────────────────────────────
        //
        // Discovery datagrams go to EVERY viable broadcast address, not just
        // 255.255.255.255. Windows routes the limited-broadcast address out
        // exactly ONE interface (whichever the route table prefers), and on a
        // machine with a VPN / Hyper-V / WSL / VirtualBox adapter that is
        // routinely the wrong one — the advert leaves on a virtual network no
        // other player is on and the LAN never hears the lobby. The
        // subnet-directed broadcast of each up interface (e.g. 192.168.1.255)
        // reaches that interface's actual network, so the advert and the
        // TWB_FIND probe are sent to all of them.

        private static readonly List<IPEndPoint> _broadcastTargets = new List<IPEndPoint>();
        private static float _broadcastTargetsBuiltAt = -999f;

        private static List<IPEndPoint> BroadcastTargets()
        {
            // Interfaces change rarely (cable, Wi-Fi, VPN up/down) — rebuild
            // every few seconds, not per send.
            float now = Time.realtimeSinceStartup;
            if (_broadcastTargets.Count > 0 && now - _broadcastTargetsBuiltAt < 5f)
                return _broadcastTargets;

            _broadcastTargetsBuiltAt = now;
            _broadcastTargets.Clear();
            _broadcastTargets.Add(new IPEndPoint(IPAddress.Broadcast, BROADCAST_PORT));
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    foreach (var ua in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        var mask = ua.IPv4Mask;
                        if (mask == null || mask.Equals(IPAddress.Any)) continue;

                        byte[] a = ua.Address.GetAddressBytes();
                        byte[] m = mask.GetAddressBytes();
                        var b = new byte[4];
                        for (int i = 0; i < 4; i++) b[i] = (byte)(a[i] | ~m[i]);
                        var directed = new IPAddress(b);

                        bool known = false;
                        for (int i = 0; i < _broadcastTargets.Count; i++)
                            if (_broadcastTargets[i].Address.Equals(directed)) { known = true; break; }
                        if (!known)
                            _broadcastTargets.Add(new IPEndPoint(directed, BROADCAST_PORT));
                    }
                }
            }
            catch
            {
                // NIC enumeration can throw on exotic adapters; the limited
                // broadcast entry added above still stands.
            }
            return _broadcastTargets;
        }

        /// <summary>Host-to-client unicast. Prefers the exclusively-bound
        /// join socket so replies never originate from the shared broadcast
        /// port (clients answer to the source endpoint they saw).</summary>
        private void HostSend(byte[] data, IPEndPoint target)
        {
            var socket = _joinSocket ?? _hostSocket;
            if (socket == null) return;
            try { socket.Send(data, data.Length, target); } catch { }
        }

        private void HandleHostMessage(string msg, IPEndPoint remote)
        {
            if (msg.StartsWith(MSG_FIND))
            {
                // A browsing client asks "anyone hosting?" — answer unicast to
                // the asker's private socket. This is what makes discovery work
                // when our periodic broadcast never reaches the client (their
                // firewall, or the broadcast egressing a virtual adapter).
                string reply = MSG_GAME + AdvertBody();
                HostSend(Encoding.UTF8.GetBytes(reply), remote);
                return;
            }

            if (msg.StartsWith(MSG_JOIN))
            {
                var parts = msg.Substring(MSG_JOIN.Length).Split('|');
                if (parts.Length >= 2)
                {
                    string playerName = parts[0];
                    ushort clientPort = ushort.Parse(parts[1]);

                    // Build check BEFORE a seat is handed out. Two peers running
                    // different builds used to connect happily and then diverge
                    // on the first cost lookup, which reads as a mysterious
                    // mid-match desync rather than the version mismatch it is.
                    // docs/Multiplayer_LAN_Readiness.md
                    string clientFingerprint = parts.Length > 2 ? parts[2] : null;
                    if (clientFingerprint != MatchSettingsSync.Fingerprint)
                    {
                        string why = string.IsNullOrEmpty(clientFingerprint)
                            ? "they are running an older build that does not send a version"
                            : $"their build is {clientFingerprint}, this one is {MatchSettingsSync.Fingerprint}";
                        string reject = $"{MSG_REJECT}Build mismatch — {why}. " +
                                        $"Both players need {MatchSettingsSync.BuildLabel}.";
                        HostSend(Encoding.UTF8.GetBytes(reject),
                            new IPEndPoint(remote.Address, clientPort));
                        return;
                    }

                    // A join can arrive more than once (lost ACCEPT, client
                    // retry) — the same endpoint keeps its ONE slot instead of
                    // consuming a fresh one as a ghost human each time.
                    for (int i = 1; i < LobbyConfig.ActiveSlotCount; i++)
                    {
                        var existing = _networkSlots[i];
                        if (existing.Type == SlotType.Human && existing.Endpoint != null
                            && existing.Endpoint.Address.Equals(remote.Address)
                            && existing.ClientPort == clientPort)
                        {
                            string reAccept = $"{MSG_ACCEPT}{i}";
                            byte[] reData = Encoding.UTF8.GetBytes(reAccept);
                            HostSend(reData, new IPEndPoint(remote.Address, clientPort));
                            return;
                        }
                    }

                    int slot = FindEmptySlot();
                    if (slot >= 0)
                    {
                        _networkSlots[slot].Type = SlotType.Human;
                        _networkSlots[slot].PlayerName = playerName;
                        _networkSlots[slot].Endpoint = remote;
                        _networkSlots[slot].ClientPort = clientPort;

                        string accept = $"{MSG_ACCEPT}{slot}";
                        byte[] data = Encoding.UTF8.GetBytes(accept);
                        HostSend(data, new IPEndPoint(remote.Address, clientPort));
                    }
                }
            }
            else if (msg.StartsWith(MSG_LEAVE))
            {
                var parts = msg.Substring(MSG_LEAVE.Length).Split('|');
                if (parts.Length >= 1 && int.TryParse(parts[0], out int leaveSlot)
                    && leaveSlot > 0 && leaveSlot < LobbyConfig.ActiveSlotCount)
                {
                    var s = _networkSlots[leaveSlot];
                    // Only the endpoint that owns the slot may free it.
                    if (s.Type == SlotType.Human && s.Endpoint != null
                        && s.Endpoint.Address.Equals(remote.Address)
                        && s.ClientPort == remote.Port)
                    {
                        s.Type = SlotType.AI;
                        s.PlayerName = "";
                        s.Endpoint = null;
                        s.ClientPort = 0;
                    }
                }
            }
            else if (msg.StartsWith(MSG_CULT))
            {
                var parts = msg.Substring(MSG_CULT.Length).Split('|');
                if (parts.Length >= 2 && int.TryParse(parts[0], out int slotIndex)
                    && byte.TryParse(parts[1], out byte cult)
                    && slotIndex > 0 && slotIndex < LobbyConfig.ActiveSlotCount)
                {
                    LobbyConfig.Slots[slotIndex].StartCulture = StartCultureOption.Gated(cult);
                    SyncLobbyState();
                }
            }
            else if (msg.StartsWith(MSG_COLOR))
            {
                var parts = msg.Substring(MSG_COLOR.Length).Split('|');
                if (parts.Length >= 2)
                {
                    int slotIndex = int.Parse(parts[0]);
                    int colorIndex = int.Parse(parts[1]);
                    if (slotIndex > 0 && slotIndex < LobbyConfig.ActiveSlotCount && !IsColorInUse(colorIndex, slotIndex))
                    {
                        LobbyConfig.Slots[slotIndex].ColorIndex = colorIndex;
                    }
                }
            }
        }

        private void HandleClientBroadcast(string msg, IPEndPoint remote)
        {
            if (msg.StartsWith(MSG_GAME))
                RegisterDiscoveredGame(msg, remote, viaProbeReply: false);
        }

        /// <summary>Record a TWB_GAME advert, whether it arrived as the host's
        /// broadcast (on the shared discovery socket) or as the unicast answer
        /// to our TWB_FIND probe (on the private socket).
        ///
        /// Keyed by lobby IDENTITY (host name + game port + game name), never
        /// by source address: the advert goes out once per interface, so a
        /// host with a second adapter (VPN, Hyper-V, Wi-Fi + Ethernet) is
        /// heard from several source IPs — address-keying listed ONE hosted
        /// game as two or more. Same machine hosting twice is impossible on
        /// one port (exclusive _joinSocket bind), so the key is unique.</summary>
        private void RegisterDiscoveredGame(string msg, IPEndPoint remote, bool viaProbeReply)
        {
            var parts = msg.Substring(MSG_GAME.Length).Split('|');
            if (parts.Length < 3) return;
            string gameName = parts[0];
            string hostName = parts[1];
            if (!ushort.TryParse(parts[2], out ushort port)) return;

            // Appended fields — an advert without them still lists, it just
            // shows no map and no occupancy.
            string mapScene = parts.Length > 3 ? parts[3] : "";
            int used = parts.Length > 4 && int.TryParse(parts[4], out int u) ? u : 0;
            int total = parts.Length > 5 && int.TryParse(parts[5], out int t) ? t : 0;

            var game = _discoveredGames.FirstOrDefault(g =>
                g.Port == port && g.HostName == hostName && g.GameName == gameName);
            if (game == null)
            {
                game = new DiscoveredGame
                {
                    GameName = gameName,
                    HostName = hostName,
                    Port = port,
                    Endpoint = remote,
                    ViaProbeReply = viaProbeReply
                };
                _discoveredGames.Add(game);
                Debug.Log($"[MultiplayerPanel] Discovered '{gameName}' hosted by {hostName} "
                          + $"at {remote.Address}:{port}.");
            }
            else if (viaProbeReply && !game.ViaProbeReply)
            {
                // Upgrade to the routed address once — see ViaProbeReply.
                game.Endpoint = remote;
                game.ViaProbeReply = true;
            }
            // Refreshed every advert: a lobby fills and empties while the
            // browser is looking at it.
            game.MapScene = mapScene;
            game.SlotsUsed = used;
            game.SlotsTotal = total;
            game.LastSeen = Time.realtimeSinceStartup;
        }

        private void HandleClientMessage(string msg, IPEndPoint remote)
        {
            if (msg.StartsWith(MSG_GAME))
            {
                // Unicast answer to our TWB_FIND probe — same payload as the
                // periodic broadcast, same registration.
                RegisterDiscoveredGame(msg, remote, viaProbeReply: true);
            }
            else if (msg.StartsWith(MSG_ACCEPT))
            {
                _mySlotIndex = int.Parse(msg.Substring(MSG_ACCEPT.Length));
                _hostEndpoint = remote;
                _pendingJoin = null;
                _state = LobbyState.ClientLobby;
            }
            else if (msg.StartsWith(MSG_REJECT))
            {
                // The host has told us why this can never work — stop retrying
                // and show the reason instead of timing out with "could not
                // connect", which sends people hunting for a firewall problem.
                _error = msg.Substring(MSG_REJECT.Length);
                _pendingJoin = null;
                _state = LobbyState.BrowseGames;
            }
            else if (msg.StartsWith(MSG_LOBBY))
            {
                ParseLobbyState(msg);
            }
            else if (msg.StartsWith(MSG_START))
            {
                var startParts = msg.Substring(MSG_START.Length).Split('|');
                ushort gamePort = ushort.Parse(startParts[0]);
                int seed = startParts.Length > 1 ? int.Parse(startParts[1]) : 12345;
                int lockstepPort = startParts.Length > 2 ? int.Parse(startParts[2]) : gamePort + 1;
                bool borderEnabled = startParts.Length > 3 ? int.Parse(startParts[3]) != 0 : true;
                GameSettings.BorderEnabled = borderEnabled;
                GameSettings.SelectedMapScene = startParts.Length > 4 && !string.IsNullOrEmpty(startParts[4])
                    ? startParts[4]
                    : MapRegistry.Default.SceneName;

                // Adopt the host's world wholesale. Refusing here is far better
                // than loading into a match that is already two different games:
                // StartAge, StartCulture, MaxStartingResources and
                // PathfindingCellSize used to be read from this process's own
                // leftovers and never crossed the wire at all.
                string blob = startParts.Length > 5 ? startParts[5] : null;
                if (!MatchSettingsSync.Apply(blob, out string settingsError))
                {
                    _error = settingsError;
                    _state = LobbyState.BrowseGames;
                    return;
                }

                StartAsClient(remote.Address.ToString(), gamePort, seed, lockstepPort);
            }
        }

        private void JoinGame(DiscoveredGame game)
        {
            _state = LobbyState.Connecting;
            _pendingJoin = game;
            _joinFirstSent = _joinLastSent = Time.realtimeSinceStartup;
            SendJoinRequest(game);
        }

        private void SendJoinRequest(DiscoveredGame game)
        {
            if (_clientPrivateSocket == null) return;
            // Target the host's GAME port (advertised in TWB_GAME / typed in
            // direct join), where the host listens exclusively — never the
            // shared broadcast port, which Windows may deliver to another
            // instance on the same machine. Send from the private socket so
            // the reply path is unambiguous too.
            var target = new IPEndPoint(game.Endpoint.Address, game.Port);
            // The fingerprint rides the join so the host can refuse a mismatched
            // build at the door instead of mid-match. docs/Multiplayer_LAN_Readiness.md
            string msg = $"{MSG_JOIN}{_playerName}|{_clientPrivatePort}|{MatchSettingsSync.Fingerprint}";
            byte[] data = Encoding.UTF8.GetBytes(msg);
            try { _clientPrivateSocket.Send(data, data.Length, target); } catch { }
        }

        /// <summary>
        /// Index of the first slot tuple in a TWB_LOBBY message: one slot
        /// count, then the map/settings block. Named rather than written as a
        /// literal in two places, which is how the offset drifts.
        /// </summary>
        private const int LobbySlotOffset = 10;

        /// <summary>
        /// Make a free-text value safe to put in a delimited field. Game names
        /// and player names are typed by people, and a single '|' or ',' in one
        /// used to shift every field after it — the receiving lobby would read
        /// a colour index as a team, or drop the slot list entirely.
        /// </summary>
        private static string Field(string value) =>
            string.IsNullOrEmpty(value) ? "" : value.Replace('|', ' ').Replace(',', ' ');

        /// <summary>
        /// The advert body, identical on the broadcast and on the unicast
        /// TWB_FIND reply — built once so the two cannot drift.
        ///
        /// Map and slot counts were appended 2026-08-19 so the browser can
        /// show what a game IS before you commit to it. Occupancy counts every
        /// slot that is not Empty: an AI holds a seat exactly as a human does,
        /// and a joiner who reads "4/4" and finds three bots would rightly
        /// call that a lie.
        /// </summary>
        private string AdvertBody()
        {
            var maps = MapRegistry.Maps;
            string mapScene = maps.Count == 0 ? "" : maps[
                _selectedMapIndex >= 0 && _selectedMapIndex < maps.Count
                    ? _selectedMapIndex : 0].SceneName;

            int total = LobbyConfig.ActiveSlotCount;
            int used = 0;
            for (int i = 0; i < total; i++)
                if (_networkSlots[i].Type != SlotType.Empty) used++;

            return $"{Field(_gameName)}|{Field(_playerName)}|{_port}|" +
                   $"{Field(mapScene)}|{used}|{total}";
        }

        private void SyncLobbyState()
        {
            var sb = new StringBuilder();
            sb.Append(MSG_LOBBY);
            sb.Append(LobbyConfig.ActiveSlotCount);
            // Map settings: layout|twoSides|mapSize|fogOfWar|borderEnabled|mapScene
            var maps = MapRegistry.Maps;
            string mapScene = maps[_selectedMapIndex >= 0 && _selectedMapIndex < maps.Count
                ? _selectedMapIndex : 0].SceneName;
            sb.Append($"|{(int)_layout}|{(int)_twoSides}|{_mapHalfSize}|{(_fogOfWar ? 1 : 0)}|{(_borderEnabled ? 1 : 0)}|{mapScene}");
            // Appended 2026-08-19 with the match options and the editable game
            // name. Slot tuples therefore start at LobbySlotOffset, not 7 —
            // both ends move together, and a build with a different field list
            // is refused at the door by MatchSettingsSync.Fingerprint on JOIN.
            // The old StartAge field now carries START WITH CULTURE (0 / 1).
            sb.Append($"|{(int)_startResources}|{(_startWithCulture ? 1 : 0)}|{Field(_gameName)}");

            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var slot = _networkSlots[i];
                // TeamIndex is appended last so an older client that splits on
                // ',' and reads the first four fields still parses the rest.
                // Without it clients would disagree about who is allied, and
                // lockstep would desync on the first friendly-fire test.
                // docs/Design/Teams.md
                sb.Append($"|{(int)slot.Type},{Field(slot.PlayerName)},{(int)slot.AIDifficulty},{LobbyConfig.Slots[i].ColorIndex},{LobbyConfig.Slots[i].TeamIndex},{LobbyConfig.Slots[i].StartIndex},{(int)LobbyConfig.Slots[i].AIStrategy},{LobbyConfig.Slots[i].StartCulture}");
            }

            byte[] data = Encoding.UTF8.GetBytes(sb.ToString());
            for (int i = 1; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var slot = _networkSlots[i];
                if (slot.Type == SlotType.Human && slot.Endpoint != null)
                    HostSend(data, new IPEndPoint(slot.Endpoint.Address, slot.ClientPort));
            }
        }

        private void ParseLobbyState(string msg)
        {
            var parts = msg.Substring(MSG_LOBBY.Length).Split('|');
            if (parts.Length < 7) return; // slotCount + 6 map settings minimum

            int slotCount = int.Parse(parts[0]);
            LobbyConfig.ActiveSlotCount = slotCount;

            if (parts.Length > 1) _layout = (SpawnLayout)int.Parse(parts[1]);
            if (parts.Length > 2) _twoSides = (TwoSidesPreset)int.Parse(parts[2]);
            if (parts.Length > 3) _mapHalfSize = int.Parse(parts[3]);
            if (parts.Length > 4) _fogOfWar = int.Parse(parts[4]) != 0;
            if (parts.Length > 5) _borderEnabled = int.Parse(parts[5]) != 0;
            if (parts.Length > 6)
                _selectedMapIndex = MapRegistry.IndexOf(parts[6]);
            if (parts.Length > 7) _startResources = (StartingResourcesLevel)int.Parse(parts[7]);
            if (parts.Length > 8 && int.TryParse(parts[8], out int cultureOn))
                _startWithCulture = cultureOn != 0;
            if (parts.Length > 9) _gameName = parts[9];

            for (int i = 0; i < slotCount && i + LobbySlotOffset < parts.Length; i++)
            {
                var slotParts = parts[i + LobbySlotOffset].Split(',');
                if (slotParts.Length >= 3)
                {
                    _networkSlots[i].Type = (SlotType)int.Parse(slotParts[0]);
                    _networkSlots[i].PlayerName = slotParts[1];
                    _networkSlots[i].AIDifficulty = (LobbyAIDifficulty)int.Parse(slotParts[2]);
                    if (slotParts.Length >= 4)
                        LobbyConfig.Slots[i].ColorIndex = int.Parse(slotParts[3]);
                    if (slotParts.Length >= 5 && byte.TryParse(slotParts[4], out byte team))
                        LobbyConfig.Slots[i].TeamIndex = team;
                    if (slotParts.Length >= 6 && int.TryParse(slotParts[5], out int start))
                        LobbyConfig.Slots[i].StartIndex = start;
                    if (slotParts.Length >= 7 && int.TryParse(slotParts[6], out int strat))
                        LobbyConfig.Slots[i].AIStrategy = (LobbyAIStrategy)strat;
                    if (slotParts.Length >= 8 && byte.TryParse(slotParts[7], out byte cult))
                        LobbyConfig.Slots[i].StartCulture = cult;
                }
            }

            // The assignments just read belong to the host's map; show them
            // (the markers exist once the preview has shown that map, and
            // RefreshMap redraws them when the map itself changed).
            _startsMapIndex = _selectedMapIndex;
            _map.Preview.RefreshStartMarkers();
        }

        private int FindEmptySlot()
        {
            // Open seats first...
            for (int i = 1; i < LobbyConfig.ActiveSlotCount; i++)
            {
                if (_networkSlots[i].Type == SlotType.Empty)
                    return i;
            }
            // ...then AI seats. StartHost fills every active slot with AI, so
            // without this fallback a LAN joiner is never accepted until the
            // host manually opens a slot — they just hang on "Connecting".
            for (int i = 1; i < LobbyConfig.ActiveSlotCount; i++)
            {
                if (_networkSlots[i].Type == SlotType.AI)
                    return i;
            }
            return -1;
        }

        // CycleSlotColor removed: the swatch opens ColorPickerPopup and the
        // chosen index travels as TWB_COLOR. docs/Design/Lobby_Setup.md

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

        /// <summary>Tell the host we are leaving so our slot reverts to AI
        /// instead of lingering as a ghost human (which would block the seat
        /// and spawn an uncontrolled faction at start). Best-effort UDP —
        /// no-ops when the sockets are already down.</summary>
        private void SendLeave()
        {
            if (_clientPrivateSocket == null || _hostEndpoint == null || _mySlotIndex <= 0) return;
            string msg = $"{MSG_LEAVE}{_mySlotIndex}";
            byte[] data = Encoding.UTF8.GetBytes(msg);
            try { _clientPrivateSocket.Send(data, data.Length, _hostEndpoint); } catch { }
        }

        /// <summary>
        /// Ask the host to set a slot to a SPECIFIC colour.
        ///
        /// Replaces the old cycle-then-send: the client used to advance its own
        /// colour and report where it landed, which meant sender and receiver
        /// could disagree whenever another player's change arrived in between.
        /// The picker names the colour it wants. docs/Design/Lobby_Setup.md
        /// </summary>
        /// <summary>Ask the host to set our slot's START WITH CULTURE pick.</summary>
        private void SendCultureSet(int slotIndex, byte culture)
        {
            LobbyConfig.Slots[slotIndex].StartCulture = culture;   // optimistic echo
            byte[] data = Encoding.UTF8.GetBytes($"{MSG_CULT}{slotIndex}|{culture}");
            if (_clientPrivateSocket != null && _hostEndpoint != null)
                _clientPrivateSocket.Send(data, data.Length, _hostEndpoint);
        }

        private void SendColorSet(int slotIndex, int colorIndex)
        {
            // Optimistic local echo so the swatch responds immediately; the
            // host's next TWB_LOBBY broadcast is authoritative and will correct
            // this if the colour was taken in the meantime.
            LobbyConfig.Slots[slotIndex].ColorIndex = colorIndex;

            string msg = $"{MSG_COLOR}{slotIndex}|{colorIndex}";
            byte[] data = Encoding.UTF8.GetBytes(msg);
            if (_clientPrivateSocket != null && _hostEndpoint != null)
                _clientPrivateSocket.Send(data, data.Length, _hostEndpoint);
        }

        // ── START-MATCH FLOW — same GameSettings/LobbyConfig writes and
        // LockstepBootstrap wiring as every previous lobby. ───────────────

        private void StartMultiplayerGame()
        {
            GameSettings.SpawnLayout = _layout;
            GameSettings.TwoSides = _twoSides;
            GameSettings.MapHalfSize = _mapHalfSize;
            GameSettings.FogOfWarEnabled = _fogOfWar;
            GameSettings.BorderEnabled = _borderEnabled;
            // Both ride to the client inside MatchSettingsSync.Capture() on
            // TWB_START, so setting them here is the whole job — StartCulture
            // is DERIVED from the age, never stored, for the reason spelled
            // out on LobbyOptions.CultureForAge.
            GameSettings.StartingResources = _startResources;
            StartCultureOption.Apply(_startWithCulture);
            GameSettings.IsMultiplayer = true;
            GameSettings.NetworkRole = NetworkRole.Server;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TotalPlayers = LobbyConfig.ActiveSlotCount;

            // Multiplayer means the fixed-step simulation, always. Set it
            // EXPLICITLY on both peers rather than relying on the default, so a
            // stale value from an earlier session can never decide whether this
            // match is deterministic. docs/Multiplayer_LAN_Readiness.md
            GameSettings.DeterministicLockstep = true;
            LockstepTiming.Reset();

            GameSettings.FactionToPlayerMapping.Clear();
            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                LobbyConfig.Slots[i].Type = _networkSlots[i].Type;
                // The AI bootstrap reads this copy: without it every lobby's AI
                // ran at the default difficulty whatever the row said.
                LobbyConfig.Slots[i].AIDifficulty = _networkSlots[i].AIDifficulty;
                if (_networkSlots[i].Type == SlotType.Human)
                {
                    GameSettings.FactionToPlayerMapping[LobbyConfig.Slots[i].Faction] = (ulong)i;
                }
            }

            GameSettings.SpawnSeed = _spawnSeed;

            int lockstepPort = _port + 1;
            var bootstrap = CreateLockstepBootstrap();
            bootstrap.ConfigureAsHost(lockstepPort, new List<RemotePlayerInfo>());
            for (int i = 1; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var slot = _networkSlots[i];
                if (slot.Type == SlotType.Human && slot.Endpoint != null)
                {
                    bootstrap.AddRemotePlayer(
                        slot.Endpoint.Address.ToString(),
                        lockstepPort + i,
                        LobbyConfig.Slots[i].Faction,
                        i);
                }
            }

            LobbyConfig.ApplyColorSelections();

            var mapList = MapRegistry.Maps;
            var chosenMap = mapList[_selectedMapIndex >= 0 && _selectedMapIndex < mapList.Count
                ? _selectedMapIndex : 0];
            string sceneName = chosenMap.SceneName;

            // A map whose terrain is generated at RUNTIME cannot be trusted to
            // come out bit-identical on two machines, and if the heightmaps
            // differ by one bit then every height sample, slope test and
            // passability cell differs and nothing else about determinism
            // matters. Every shipping map bakes its TerrainData as an asset;
            // this refuses the case rather than letting it desync silently.
            // docs/Multiplayer_LAN_Readiness.md
            if (chosenMap.IsProcedural)
            {
                _error = string.Format(
                    Loc.T("{0} generates its terrain at runtime, which cannot be guaranteed identical on both machines. Pick a map with baked terrain."),
                    chosenMap.DisplayName);
                return;
            }

            GameSettings.SelectedMapScene = sceneName;

            // Everything that shapes the simulated world travels as ONE blob so
            // adding a setting later is a change in MatchSettingsSync and
            // nowhere else. The five legacy positional fields stay for the
            // ports the client needs before it can parse anything.
            // docs/Multiplayer_LAN_Readiness.md
            string msg = $"{MSG_START}{_port}|{_spawnSeed}|{lockstepPort}|" +
                         $"{(_borderEnabled ? 1 : 0)}|{sceneName}|{MatchSettingsSync.Capture()}";
            byte[] data = Encoding.UTF8.GetBytes(msg);

            for (int i = 1; i < LobbyConfig.ActiveSlotCount; i++)
            {
                var slot = _networkSlots[i];
                if (slot.Type == SlotType.Human && slot.Endpoint != null)
                {
                    HostSend(data, new IPEndPoint(slot.Endpoint.Address, slot.ClientPort));
                }
            }

            // Launch-path forensics — see the SkirmishPanel counterpart.
            Debug.Log($"[MultiplayerPanel] Starting match as HOST — map {sceneName}, " +
                      $"seed {_spawnSeed}, players {LobbyConfig.ActiveSlotCount}, " +
                      $"lockstep port {lockstepPort}.");

            Cleanup();
            // Through the loading screen, exactly as skirmish does. A bare
            // LoadScene left the player staring at the lobby until the map
            // popped in — no overlay, no progress, and the freeze that the
            // overlay applies never happened either.
            TheWaningBorder.UI.Menus.LoadingScreen.Show(sceneName);
        }

        private void StartAsClient(string hostIp, ushort port, int seed, int lockstepPort)
        {
            // Launch-path forensics — see the SkirmishPanel counterpart.
            Debug.Log($"[MultiplayerPanel] Starting match as CLIENT — host {hostIp}:{port}, " +
                      $"seed {seed}, my slot {_mySlotIndex}.");

            GameSettings.IsMultiplayer = true;
            GameSettings.NetworkRole = NetworkRole.Client;
            GameSettings.LocalPlayerFaction = LobbyConfig.Slots[_mySlotIndex].Faction;
            GameSettings.TotalPlayers = LobbyConfig.ActiveSlotCount;

            // Seed and world shape already came from MatchSettingsSync.Apply —
            // do NOT overwrite them from this peer's own lobby widgets, which is
            // exactly how the two worlds used to disagree. The seed is passed
            // through only as a belt-and-braces check on the legacy field.
            if (GameSettings.SpawnSeed != seed) GameSettings.SpawnSeed = seed;

            GameSettings.FactionToPlayerMapping.Clear();
            for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
            {
                LobbyConfig.Slots[i].Type = _networkSlots[i].Type;
                // The AI bootstrap reads this copy: without it every lobby's AI
                // ran at the default difficulty whatever the row said.
                LobbyConfig.Slots[i].AIDifficulty = _networkSlots[i].AIDifficulty;
                if (_networkSlots[i].Type == SlotType.Human)
                {
                    GameSettings.FactionToPlayerMapping[LobbyConfig.Slots[i].Faction] = (ulong)i;
                }
            }

            int clientPort = lockstepPort + _mySlotIndex;
            var bootstrap = CreateLockstepBootstrap();

            // Every other human's commands arrive relayed through the host —
            // the lockstep layer must wait for their ticks too.
            var otherHumans = new List<int>();
            for (int i = 1; i < LobbyConfig.ActiveSlotCount; i++)
            {
                if (i != _mySlotIndex && _networkSlots[i].Type == SlotType.Human)
                    otherHumans.Add(i);
            }

            bootstrap.ConfigureAsClient(hostIp, lockstepPort, clientPort, _mySlotIndex,
                GameSettings.LocalPlayerFaction, otherHumans);

            LobbyConfig.ApplyColorSelections();

            Cleanup();
            string clientScene = !string.IsNullOrEmpty(GameSettings.SelectedMapScene)
                ? GameSettings.SelectedMapScene
                : MapRegistry.Default.SceneName;
            TheWaningBorder.UI.Menus.LoadingScreen.Show(clientScene);
        }

        private void Cleanup()
        {
            DisposeSocket(ref _hostSocket);
            DisposeSocket(ref _joinSocket);
            DisposeSocket(ref _clientBroadcastSocket);
            DisposeSocket(ref _clientPrivateSocket);

            _discoveredGames.Clear();
            _isHost = false;
            _mySlotIndex = -1;
            _loggedAdvertTargets = false;
            _lastFindProbe = 0f;
        }

        /// <summary>Create a LockstepBootstrap that persists across scene loads.</summary>
        private static TheWaningBorder.Multiplayer.LockstepBootstrap CreateLockstepBootstrap()
        {
            if (TheWaningBorder.Multiplayer.LockstepBootstrap.Instance != null)
            {
                // DestroyImmediate, not Destroy: the deferred variant left
                // Instance pointing at the dying object until end of frame,
                // which made the replacement bootstrap self-destruct in its
                // Awake (see LockstepBootstrap.Awake) — the bug behind every
                // "second multiplayer match of the session runs solo" report.
                DestroyImmediate(TheWaningBorder.Multiplayer.LockstepBootstrap.Instance.gameObject);
            }

            var go = new GameObject("LockstepBootstrap");
            return go.AddComponent<TheWaningBorder.Multiplayer.LockstepBootstrap>();
        }

        /// <summary>Properly close and dispose a UdpClient, releasing the port immediately.</summary>
        private static void DisposeSocket(ref UdpClient socket)
        {
            if (socket == null) return;
            try { socket.Client?.Close(); } catch { }
            try { socket.Close(); } catch { }
            try { socket.Dispose(); } catch { }
            socket = null;
        }

        /// <summary>
        /// Create a UDP broadcast socket bound to a specific port. Builds a raw
        /// Socket with ReuseAddress BEFORE binding, then wraps it in
        /// UdpClient(AddressFamily) which does NOT auto-bind.
        /// </summary>
        private static UdpClient CreateBroadcastSocket(int port)
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.ExclusiveAddressUse = false;
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            socket.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, 1);
            socket.ReceiveTimeout = 1;
            socket.Bind(new IPEndPoint(IPAddress.Any, port));

            var udp = new UdpClient(AddressFamily.InterNetwork);
            udp.Client.Close();
            udp.Client = socket;
            return udp;
        }
    }
}
