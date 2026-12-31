// SimSignals.cs
// The one-way channel from the simulation to the presentation layer.
//
// WHY THIS EXISTS
// Simulation code wants to tell the player things: a curse pool has
// quickened, the Shardroot has surfaced, a ritual backfired. Before this, it
// said so by calling straight into the UI --
// TheWaningBorder.UI.Ingame.PlayerNotificationSystem.Notify(...) and
// TheWaningBorder.UI.Ingame.MinimapPings.Post(...) -- from inside systems that
// run on the lockstep tick.
//
// That is the one dependency a deterministic simulation must not have. It
// points the wrong way (the sim reaching up into presentation), it makes an
// assembly boundary between the two impossible to draw, and it puts per-machine
// state -- what is on screen, what the local player can see -- within reach of
// code whose output has to be identical on every peer.
//
// So the simulation ENQUEUES here and never looks back. Presentation drains the
// queue each frame and decides what to show. The two sides no longer share a
// type, and the compiler can enforce that once the assemblies split.
//
// DETERMINISM. Enqueuing must never change the simulation, so nothing here
// feeds anything back: no return values a system could branch on, no queue
// depth it can read, and a full queue drops the oldest rather than blocking.
// Two peers that disagree about what is on screen still agree about the match.

using System.Collections.Generic;
using Unity.Mathematics;

namespace TheWaningBorder.Core
{
    /// <summary>What a ping means; the presentation layer picks the colour.</summary>
    public enum SimPingKind : byte
    {
        Generic = 0,
        Curse = 1,
        Combat = 2,
        Discovery = 3,
    }

    /// <summary>What a PLAYER's map ping says (CommandRouter.IssueMapPing).</summary>
    public enum MapPingKind : byte
    {
        /// <summary>"Look here" - yellow.</summary>
        Reference = 0,
        /// <summary>An offensive target - red, crossed swords.</summary>
        Attack = 1,
        /// <summary>A place to defend - blue, a shield.</summary>
        Defend = 2,
    }

    /// <summary>A player's map ping, for the presentation to show to the
    /// sender's team.</summary>
    public readonly struct SimMapPing
    {
        public readonly Faction Sender;
        public readonly MapPingKind Kind;
        public readonly float3 Position;
        public SimMapPing(Faction sender, MapPingKind kind, float3 position)
        { Sender = sender; Kind = kind; Position = position; }
    }

    /// <summary>Which map event a sound announces (docs/Design/Alert_Sounds.md).</summary>
    public enum SimAlertKind : byte
    {
        Shardroot = 0,
        Monument = 1,
        Countdown = 2,
    }

    /// <summary>Something that happened in the match and has a sound
    /// (docs/Design/Sound_Effects.md). The presentation picks the clip.</summary>
    public enum SimSound : byte
    {
        ConstructionComplete = 0,
        UnitReady = 1,
        ResearchComplete = 2,
        ResourceDepleted = 3,
        TerritoryLost = 4,
        /// <summary>Heard where it stood; carries a position and the owner.</summary>
        BuildingDestroyed = 5,
        Trade = 6,
        TerritoryGained = 7,
    }

    /// <summary>One sound event. Position and Faction mean something only for the
    /// kinds heard in the world.</summary>
    public readonly struct SimSoundEvent
    {
        public readonly SimSound Kind;
        public readonly float3 Position;
        public readonly Faction Faction;
        public SimSoundEvent(SimSound kind, float3 position, Faction faction)
        { Kind = kind; Position = position; Faction = faction; }
    }

    /// <summary>What a Litharch's ward just did (docs/Design/Art_Direction.md § 6.8).</summary>
    public enum SimWardEvent : byte
    {
        /// <summary>It was planted, and stands.</summary>
        Raised = 0,
        /// <summary>It cleansed, healed, looked, repaired; or the time for it came and there was nothing to do.</summary>
        Pulse = 1,
        /// <summary>A Bounty Ward paid for a fallen unit, or a Grudge Ward for one that was killed.</summary>
        Paid = 2,
    }

    /// <summary>One of those. The entity may be gone by the time it is read.</summary>
    public readonly struct SimWard
    {
        public readonly Unity.Entities.Entity Ward;
        public readonly SimWardEvent What;
        public SimWard(Unity.Entities.Entity ward, SimWardEvent what) { Ward = ward; What = what; }
    }

    /// <summary>Something heavy came down there.</summary>
    public readonly struct SimShake
    {
        public readonly float3 Position;
        public readonly float How, Within;
        public SimShake(float3 position, float how, float within) { Position = position; How = how; Within = within; }
    }

    /// <summary>The dead of a whole map are back at once (The Great Rewind):
    /// where each of them had fallen.</summary>
    public readonly struct SimRising
    {
        public readonly Faction Faction;
        public readonly float3[] Fell;
        public SimRising(Faction faction, float3[] fell) { Faction = faction; Fell = fell; }
    }

    /// <summary>A hostile hit on something of the local player's: where, and
    /// whether it was a building (the base) or a unit (the troops).</summary>
    public readonly struct SimAttack
    {
        public readonly float3 Position;
        public readonly bool Building;
        public SimAttack(float3 position, bool building) { Position = position; Building = building; }
    }

    /// <summary>A message for the player, already localised by the caller.</summary>
    public readonly struct SimNotice
    {
        public readonly string Text;

        /// <summary>Error-flavoured: the HUD renders these differently (it has
        /// always had a separate NotifyError path). Carried through the seam
        /// so routing a message no longer loses which kind it was.</summary>
        public readonly bool IsError;

        /// <summary>A match-level event every player should catch (the
        /// Shardroot, territory): shown longer and brighter.</summary>
        public readonly bool IsMajor;

        public SimNotice(string text, bool isError, bool isMajor = false)
        {
            Text = text;
            IsError = isError;
            IsMajor = isMajor;
        }
    }

    /// <summary>A point on the map worth the player's attention.</summary>
    public readonly struct SimPing
    {
        public readonly float3 Position;
        public readonly SimPingKind Kind;
        public readonly float Seconds;
        public readonly bool Big;

        public SimPing(float3 position, SimPingKind kind, float seconds, bool big)
        {
            Position = position;
            Kind = kind;
            Seconds = seconds;
            Big = big;
        }
    }

    /// <summary>Resources a faction just gained at a spot on the map — a
    /// Waystation's road tax, a market sale, loot from a kill. Shown as a
    /// floating "+N [icon]" there.</summary>
    public readonly struct SimGain
    {
        public readonly float3 Position;
        public readonly Faction Faction;
        public readonly Cost Amount;

        public SimGain(float3 position, Faction faction, Cost amount)
        {
            Position = position;
            Faction = faction;
            Amount = amount;
        }
    }

    /// <summary>How a match ended, for the end-of-match screen.</summary>
    public readonly struct SimMatchEnd
    {
        public readonly string Title;
        public readonly string Subtitle;
        public readonly bool LocalWon;

        public SimMatchEnd(string title, string subtitle, bool localWon)
        {
            Title = title;
            Subtitle = subtitle;
            LocalWon = localWon;
        }
    }

    /// <summary>
    /// Simulation-to-presentation signals. Write from the sim, drain from the
    /// presentation layer, never the other way round.
    /// </summary>
    public static class SimSignals
    {
        /// <summary>
        /// Hard cap. A match that somehow floods the queue drops the OLDEST
        /// entries: a stale notice is worth less than a fresh one, and an
        /// unbounded queue in a system that never drains (a headless host, a
        /// match that ends mid-frame) is a slow leak.
        /// </summary>
        private const int MaxQueued = 256;

        private static readonly Queue<SimNotice> _notices = new Queue<SimNotice>();
        private static readonly Queue<SimPing> _pings = new Queue<SimPing>();
        private static readonly Queue<SimMatchEnd> _matchEnd = new Queue<SimMatchEnd>();
        private static readonly Queue<SimGain> _gains = new Queue<SimGain>();
        private static readonly Queue<SimAlertKind> _alerts = new Queue<SimAlertKind>();
        private static readonly Queue<SimAttack> _attacks = new Queue<SimAttack>();

        /// <summary>An important map event: the presentation plays its sound.</summary>
        public static void Alert(SimAlertKind kind)
        {
            if (_alerts.Count >= MaxQueued) _alerts.Dequeue();
            _alerts.Enqueue(kind);
        }

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainAlert(out SimAlertKind kind)
        {
            if (_alerts.Count == 0) { kind = default; return false; }
            kind = _alerts.Dequeue();
            return true;
        }

        /// <summary>A hostile hit landed on something of the local player's.</summary>
        public static void UnderAttack(float3 position, bool building)
        {
            if (_attacks.Count >= MaxQueued) _attacks.Dequeue();
            _attacks.Enqueue(new SimAttack(position, building));
        }

        private static readonly Queue<SimSoundEvent> _sounds = new Queue<SimSoundEvent>();

        /// <summary>Something with a sound happened (see <see cref="SimSound"/>).</summary>
        public static void Sound(SimSound kind, float3 position = default, Faction faction = default)
        {
            if (_sounds.Count >= MaxQueued) _sounds.Dequeue();
            _sounds.Enqueue(new SimSoundEvent(kind, position, faction));
        }

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainSound(out SimSoundEvent sound)
        {
            if (_sounds.Count == 0) { sound = default; return false; }
            sound = _sounds.Dequeue();
            return true;
        }

        private static readonly Queue<SimWard> _wards = new Queue<SimWard>();

        /// <summary>A Litharch's ward was raised, pulses, or has paid: WardPulseVfx shows it and lets it be heard.</summary>
        public static void Ward(Unity.Entities.Entity ward, SimWardEvent what)
        {
            if (_wards.Count >= MaxQueued) _wards.Dequeue();
            _wards.Enqueue(new SimWard(ward, what));
        }

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainWard(out SimWard ward)
        {
            if (_wards.Count == 0) { ward = default; return false; }
            ward = _wards.Dequeue();
            return true;
        }

        private static readonly Queue<SimShake> _shakes = new Queue<SimShake>();

        /// <summary>Something heavy came down: whoever looks near there feels it (0 to 1; <paramref name="within"/> metres).
        /// For the views of the runtime as well (CurseCreatures): the camera is the interface's.</summary>
        public static void Shake(float3 position, float how, float within)
        {
            if (_shakes.Count >= MaxQueued) _shakes.Dequeue();
            _shakes.Enqueue(new SimShake(position, how, within));
        }

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainShake(out SimShake shake)
        {
            if (_shakes.Count == 0) { shake = default; return false; }
            shake = _shakes.Dequeue();
            return true;
        }

        private static SimRising _rising;

        /// <summary>The Great Rewind was cast: FallenMap shows where they rise. Only
        /// the last one is kept.</summary>
        public static void Rise(Faction faction, float3[] fell) => _rising = new SimRising(faction, fell);

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainRising(out SimRising rising)
        {
            rising = _rising;
            _rising = default;
            return rising.Fell != null;
        }

        private static int _fights;

        /// <summary>A hostile weapon hit was given or taken by the local player:
        /// the music's measure of "in combat" (docs/Design/Music.md). A count, so
        /// it cannot grow when nothing drains it.</summary>
        public static void Fight() { if (_fights < int.MaxValue) _fights++; }

        /// <summary>Presentation only: the hits counted since the last call.</summary>
        public static int TakeFights()
        {
            int n = _fights;
            _fights = 0;
            return n;
        }

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainUnderAttack(out SimAttack attack)
        {
            if (_attacks.Count == 0) { attack = default; return false; }
            attack = _attacks.Dequeue();
            return true;
        }

        /// <summary>A faction gained <paramref name="amount"/> at <paramref name="position"/>.</summary>
        public static void Gain(float3 position, Faction faction, Cost amount)
        {
            if (amount.Supplies <= 0 && amount.Iron <= 0 && amount.Veilstone <= 0) return;
            if (_gains.Count >= MaxQueued) _gains.Dequeue();
            _gains.Enqueue(new SimGain(position, faction, amount));
        }

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainGain(out SimGain gain)
        {
            if (_gains.Count == 0) { gain = default; return false; }
            gain = _gains.Dequeue();
            return true;
        }

        /// <summary>Tell the player something. Text is already localised.</summary>
        public static void Notify(string text) => Post(text, isError: false);

        /// <summary>Something the player asked for could not happen.</summary>
        public static void NotifyError(string text) => Post(text, isError: true);

        /// <summary>A match-level event (the Shardroot descending or changing
        /// hands, a territory taken or lost): the HUD holds it on screen
        /// longer than an ordinary notice.</summary>
        public static void Announce(string text) => Post(text, isError: false, isMajor: true);

        private static void Post(string text, bool isError, bool isMajor = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_notices.Count >= MaxQueued) _notices.Dequeue();
            _notices.Enqueue(new SimNotice(text, isError, isMajor));
        }

        /// <summary>Mark a spot on the minimap.</summary>
        public static void Ping(float3 position, SimPingKind kind,
                                float seconds = 4f, bool big = false)
        {
            if (_pings.Count >= MaxQueued) _pings.Dequeue();
            _pings.Enqueue(new SimPing(position, kind, seconds, big));
        }

        /// <summary>
        /// The match is over. Queued rather than shown directly, because
        /// deciding WHETHER a screen appears -- and falling back to a toast
        /// when the HUD is not up -- is a presentation question. The
        /// simulation used to branch on VictoryPanel.TryShow's return value,
        /// which meant a system's control flow depended on what was on screen.
        /// </summary>
        public static void MatchEnded(string title, string subtitle, bool localWon)
        {
            if (_matchEnd.Count > 0) return;   // first result wins; a match ends once
            _matchEnd.Enqueue(new SimMatchEnd(title, subtitle, localWon));
        }

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainMatchEnd(out SimMatchEnd end)
        {
            if (_matchEnd.Count == 0) { end = default; return false; }
            end = _matchEnd.Dequeue();
            return true;
        }

        /// <summary>Presentation only: take everything queued since last frame.
        /// Returns false when there is nothing, so the caller can skip.</summary>
        public static bool TryDrainNotice(out SimNotice notice)
        {
            if (_notices.Count == 0) { notice = default; return false; }
            notice = _notices.Dequeue();
            return true;
        }

        private static readonly Queue<SimMapPing> _mapPings = new Queue<SimMapPing>();

        /// <summary>A player pinged the map (CommandRouter.MapPingDirect).</summary>
        public static void MapPing(Faction sender, MapPingKind kind, float3 position)
        {
            if (_mapPings.Count >= MaxQueued) _mapPings.Dequeue();
            _mapPings.Enqueue(new SimMapPing(sender, kind, position));
        }

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainMapPing(out SimMapPing ping)
        {
            if (_mapPings.Count == 0) { ping = default; return false; }
            ping = _mapPings.Dequeue();
            return true;
        }

        /// <summary>Presentation only: see TryDrainNotice.</summary>
        public static bool TryDrainPing(out SimPing ping)
        {
            if (_pings.Count == 0) { ping = default; return false; }
            ping = _pings.Dequeue();
            return true;
        }

        /// <summary>Drop anything queued. Called when a match ends so the next
        /// one does not open with the previous match's notices.</summary>
        public static void Clear()
        {
            _notices.Clear();
            _pings.Clear();
            _matchEnd.Clear();
            _gains.Clear();
            _alerts.Clear();
            _attacks.Clear();
            _fights = 0;
            _sounds.Clear();
            _wards.Clear();
            _shakes.Clear();
            _rising = default;
        }
    }
}
