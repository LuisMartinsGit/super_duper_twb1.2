// WardPulseVfx.cs
// The pulse of a Litharch's ward, seen and heard (docs/Design/Art_Direction.md
// § 6.8, docs/Design/Sound_Effects.md). All five of them: the Cleansing Ward
// (Territory_Claims.md § 6.9.7) and the wards of the sects (Sects.md § 1b).
//
// The simulation says when a ward was raised, when it pulses and when a Bounty
// Ward has paid (SimSignals.Ward). What is shown of that goes by one clock:
//   * the sculpture (PaintedBuilding): shortly before a pulse is due, light
//     climbs up its crystal and it draws together; with the pulse it opens,
//     flares and sinks back;
//   * the wave on the ground (TWBWardPulse.shader) and on the water
//     (TWBWardPulseWater.shader), from the ward to the edge of its circle; the
//     edge itself is there, faintly, as long as the ward stands;
//   * the small crystals the wave throws up (TWBWardShards.shader);
//   * where the Cleansing Ward's wave meets the curse, a wall of light
//     (TWBWardWall.shader) that pushes it back: the pulse drives it on
//     (CurseField.Push), the crystal stands until it comes and is shoved and heaped
//     before it (TWBC_PushAt), and between two pulses it stands low and holds;
//   * the sound (GameSounds): wards of one kind pulse together, and only the one
//     nearest to the camera is heard.
// A ward that is raised grows out of the ground first (PaintedBuilding.Raise);
// to the simulation it stands at once. A Cleanse Pulse leaves no ward behind:
// its wave alone is shown where it lands (CleansePulseSignals).
//
// Nothing is shown or heard of a ward the player does not see.
//
// Presentation only: it reads the simulation and writes nothing.

using System.Collections.Generic;
using TheWaningBorder.Abilities;
using TheWaningBorder.Audio;
using TheWaningBorder.Border;
using TheWaningBorder.Buildings;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Replay;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Sects;
using TheWaningBorder.World.FogOfWar;
using TheWaningBorder.World.Terrain;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Rendering
{
    [DefaultExecutionOrder(200)]                            // the views of this frame are there, and drawn after this
    public sealed class WardPulseVfx : MonoBehaviour
    {
        /// <summary>The order of the asset's looks, and of _Kind in the shaders.</summary>
        private enum Kind { Cleansing, Healing, Lookout, Bounty, Repair }

        private const int Kinds = 5;
        private const float Never = -1000f;

        private const int MostStand = 16;                                               // of _TWBWardStands (TWBWardWall.shader)

        private static readonly int WallLightId = Shader.PropertyToID("_TWBCurseWallLight"), ShoveId = Shader.PropertyToID("_TWBCurseShove");
        private static readonly int StandsId = Shader.PropertyToID("_TWBWardStands"), StandsManyId = Shader.PropertyToID("_TWBWardStandsMany");
        private static readonly Vector4[] Stands = new Vector4[MostStand];

        private static readonly Sfx[] Pulses = { Sfx.WardCleanse, Sfx.WardHeal, Sfx.WardLook, Sfx.WardBounty, Sfx.WardRepair };
        private static readonly Sfx[] Raisings = { Sfx.WardCleanseRaised, Sfx.WardHealRaised, Sfx.WardLookRaised, Sfx.WardBountyRaised, Sfx.WardRepairRaised };

        private static readonly ComponentType[] QT_Cleansing =
            { ComponentType.ReadOnly<CleanseWardTag>(), ComponentType.ReadOnly<CleanseWardState>(), ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<LocalTransform>() };
        private static readonly ComponentType[] QT_Healing =
            { ComponentType.ReadOnly<HealingWardTag>(), ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<LocalTransform>() };
        private static readonly ComponentType[] QT_Sect =
            { ComponentType.ReadOnly<SectWard>(), ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<LocalTransform>() };
        private static CachedEntityQuery QC_Cleansing, QC_Healing, QC_Sect;

        private static WardPulseVfxConfig _cfg;
        private static WardPulseVfxConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<WardPulseVfxConfig>());

        private sealed class Ward
        {
            public Entity Entity;
            public Kind Kind;
            public bool Stands;
            public Vector3 Foot;
            public float Radius, Beyond;                                                // Beyond: the band outside it that is thinned as well
            public GameObject View;
            public PaintedBuilding Painted;
            public WardWave Wave;
            public float There;                                                         // how much of its circle is to be seen
            public float PulsedAt = Never, Strength, PaidAt = Never;
            public bool Great;                                                          // that pulse was no common one: it was raised, or has paid
            public float Held, Was;                                                     // how wide its circle is that it holds; and was, before that pulse
            public readonly Drive Drive = new Drive();                                  // the wall of light a Cleansing Ward holds
            public float RaisedAt = Never, GrownAt = Never;                             // told so; when it has grown, while it grows
            public bool Moved;                                                          // its sculpture is not at rest
        }

        /// <summary>All wards of a kind pulse on the same tick, so the last pulse of any tells when the next of all is due.</summary>
        private struct Clock { public float Last, Every; }

        /// <summary>The wall of light of a Cleansing Ward or of a Cleanse Pulse: how its last pulse drives it on, and whether there is
        /// any curse for it to stand against.</summary>
        private sealed class Drive
        {
            public readonly CurseField.Wall Wall = new CurseField.Wall();
            public bool Quiet = true;                                                   // that pulse has been heard to push, or is not going to be
            public bool Meets;                                                          // the curse is in its reach
            public Vector3 At;                                                          // where that is, nearest to the camera
            public int Field = -1;                                                      // the curse as it was drawn when that was found out
        }

        private sealed class Loose { public WardWave Wave; public float Since; public readonly Drive Drive = new Drive(); }     // a Cleanse Pulse
        private struct Heard { public bool Any; public float Off; public Vector3 At; }

        private readonly Dictionary<Entity, Ward> _wards = new Dictionary<Entity, Ward>();
        private readonly List<Entity> _gone = new List<Entity>();
        private readonly List<Loose> _loose = new List<Loose>();
        private readonly Stack<WardWave> _spare = new Stack<WardWave>();
        private readonly Clock[] _clocks = new Clock[Kinds];
        private readonly Heard[] _heard = new Heard[Kinds];
        private Heard _shove;                                                           // where the curse is heard to be pushed back in this frame
        private EntityWorld _world;
        private float _nextLook;

        private void Awake()
        {
            for (int k = 0; k < Kinds; k++) _clocks[k].Last = Never;
        }

        private void LateUpdate()
        {
            var cfg = Cfg;
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (cfg == null || cfg.looks == null || cfg.looks.Length < Kinds || world == null || !world.IsCreated)
            {
                while (SimSignals.TryDrainWard(out _)) { }
                return;
            }
            if (!ReferenceEquals(world, _world)) { Clear(); _world = world; }
            var em = world.EntityManager;
            float now = Time.time;
            Shader.SetGlobalVector(WallLightId, cfg.looks[(int)Kind.Cleansing].light);
            Shader.SetGlobalVector(ShoveId, new Vector4(cfg.shoved, cfg.heaped, Mathf.Max(0.1f, cfg.shoveReach), 0f));

            Hear(em, now, cfg);
            if (now >= _nextLook)
            {
                _nextLook = now + cfg.pollSeconds;
                Look(em);
            }
            _gone.Clear();
            foreach (var w in _wards.Values)
                if (!Show(w, now, cfg)) _gone.Add(w.Entity);
            foreach (var e in _gone) _wards.Remove(e);
            Share(now);
            Bursts(em, now, cfg);
            Sound(now);
        }

        // ─── What the simulation says ─────────────────────────────────────

        private void Hear(EntityManager em, float now, WardPulseVfxConfig cfg)
        {
            bool skipping = ReplaySession.FastForwarding;
            while (SimSignals.TryDrainWard(out var said))
            {
                if (skipping || !em.Exists(said.Ward)) continue;
                if (!_wards.TryGetValue(said.Ward, out var w) && !Know(em, said.Ward, out w)) continue;
                switch (said.What)
                {
                    case SimWardEvent.Raised:
                        w.RaisedAt = now;
                        if (w.Kind != Kind.Cleansing) break;
                        // Its first circle is clean at once: the curse has to know of the wall now, not when the ward is first seen.
                        Stand(w, 0f);
                        Push(w, now, true, cfg);
                        break;
                    case SimWardEvent.Paid:
                        if (now - w.PaidAt < cfg.paidGapSeconds) break;
                        w.PaidAt = now;
                        Pulse(w, now, true, cfg);
                        break;
                    default:
                        ref var clock = ref _clocks[(int)w.Kind];
                        if (clock.Last != now)
                        {
                            float every = now - clock.Last;
                            clock.Every = every < 10f ? every : Usual(w.Kind);
                            clock.Last = now;
                        }
                        Measure(em, w);                                 // the Cleansing Ward's circle grows with every pulse
                        Pulse(w, now, false, cfg);
                        break;
                }
            }
        }

        /// <summary>Seconds between two pulses, as long as two of them have not been seen: a match may be played faster or slower.</summary>
        private static float Usual(Kind kind)
        {
            switch (kind)
            {
                case Kind.Cleansing: return CleanseWardSystemConfig.I != null ? CleanseWardSystemConfig.I.pulseSeconds : 0f;
                case Kind.Healing: return HealingWardSystemConfig.I != null ? HealingWardSystemConfig.I.pulseSeconds : 0f;
                default: return SectWardSystemConfig.I != null ? SectWardSystemConfig.I.pulseSeconds : 0f;
            }
        }

        /// <summary>The wave starts. A common one does not cut a great one short; but the curse it takes is pushed away all the same.</summary>
        private void Pulse(Ward w, float now, bool great, WardPulseVfxConfig cfg)
        {
            bool shown = great || !w.Great || now - w.PulsedAt >= cfg.waveSeconds;
            if (shown)
            {
                w.PulsedAt = now;
                w.Great = great;
                w.Strength = great ? cfg.greatPulse : cfg.commonPulse;
            }
            if (w.Kind == Kind.Cleansing) Push(w, now, great, cfg);
        }

        /// <summary>The wall of light of a Cleansing Ward is driven on by its pulse.</summary>
        private void Push(Ward w, float now, bool great, WardPulseVfxConfig cfg)
        {
            Set(w.Drive, w.Foot, Mathf.Max(0f, w.Held - cfg.wallBehind), w.Radius + w.Beyond, great ? cfg.greatPush : cfg.commonPush, now, Runs(w.Kind, cfg), cfg);
            w.Was = w.Held;
            w.Held = w.Radius;
        }

        /// <summary>It holds a circle so wide, and has for long.</summary>
        private static void Stand(Ward w, float radius)
        {
            w.Held = w.Was = radius;
            w.Drive.Wall.Rest(new Vector2(w.Foot.x, w.Foot.z), radius > 0f ? radius + w.Beyond : 0f);
        }

        /// <summary>Seconds from the pulse until the wave is at its end. A match may be played fast.</summary>
        private float Runs(Kind kind, WardPulseVfxConfig cfg)
        {
            float every = _clocks[(int)kind].Every;
            return cfg.waveSeconds * (every > 0f ? Mathf.Clamp(every / cfg.waveSeconds * 0.8f, 0.25f, 1f) : 1f);
        }

        /// <summary>The wave runs, and from where it finds the wall it drives that on, to where it ends. seconds: how long it runs.</summary>
        private static void Set(Drive drive, Vector3 foot, float from, float to, float force, float now, float seconds, WardPulseVfxConfig cfg)
        {
            float fast = seconds / cfg.waveSeconds;                                     // a match may be played fast
            drive.Wall.At = new Vector2(foot.x, foot.z);
            drive.Wall.Drive(from, to, force, now, seconds, fast * cfg.pushSeconds, fast * cfg.pushSecondsPerMetre);
            drive.Quiet = false;
            var curse = CurseField.Instance;
            // With none in reach there is nothing to wait for, and nothing to draw anew.
            if (curse != null && curse.Live && (curse.Busy || CurseField.DrawnDistance(foot.x, foot.z) > -15f || WardWave.Near(curse, foot, to + 0.8f, foot, out _))) curse.Push(drive.Wall);
            else drive.Wall.SetOut(now);
        }

        /// <summary>Is there any curse for the wall to stand against? Asked anew whenever the curse is drawn anew. And when the wall
        /// is driven on, that is heard, once.</summary>
        private void Follow(Drive drive, WardWave wave, float now)
        {
            var curse = CurseField.Instance;
            if (curse == null || !curse.Live) { drive.Meets = false; return; }
            var camera = Camera.main;
            Vector3 eye = camera != null ? camera.transform.position : wave.Foot;
            if (!curse.Busy && curse.Version != drive.Field)
            {
                drive.Field = curse.Version;
                drive.Meets = WardWave.Near(curse, wave.Foot, wave.Reach, eye, out drive.At);
            }
            if (drive.Quiet || drive.Wall.Waits || now < drive.Wall.Begins) return;
            // (The first pulse of a ward in the middle of the curse: the edge it makes there is drawn a moment later.)
            if (!drive.Meets) { drive.Quiet = now > drive.Wall.Ends; return; }
            drive.Quiet = true;
            float off = (drive.At - eye).sqrMagnitude;
            if (!_shove.Any || off < _shove.Off) _shove = new Heard { Any = true, Off = off, At = drive.At };
        }

        /// <summary>Where the circles of Cleansing Wards overlap, only the nearest shows its wall. The shader has to know them all.</summary>
        private void Share(float now)
        {
            int many = 0;
            foreach (var w in _wards.Values)
                if (w.Kind == Kind.Cleansing && w.Stands && w.There > 0f && many < MostStand) Stands[many++] = new Vector4(w.Foot.x, w.Foot.z, w.Drive.Wall.Far(now), 0f);
            Shader.SetGlobalVectorArray(StandsId, Stands);
            Shader.SetGlobalFloat(StandsManyId, many);
        }

        private bool Know(EntityManager em, Entity e, out Ward w)
        {
            w = null;
            if (!em.HasComponent<LocalTransform>(e)) return false;
            Kind kind;
            if (em.HasComponent<CleanseWardState>(e)) kind = Kind.Cleansing;
            else if (em.HasComponent<HealingWardTag>(e)) kind = Kind.Healing;
            else if (em.HasComponent<SectWard>(e))
                switch ((SectWardKind)em.GetComponentData<SectWard>(e).Kind)
                {
                    case SectWardKind.Lookout: kind = Kind.Lookout; break;
                    case SectWardKind.Bounty: kind = Kind.Bounty; break;
                    case SectWardKind.Repair: kind = Kind.Repair; break;
                    default: kind = Kind.Healing; break;
                }
            else return false;
            w = new Ward { Entity = e, Kind = kind, Stands = true };
            Measure(em, w);
            if (kind == Kind.Cleansing) Stand(w, w.Radius);
            _wards.Add(e, w);
            return true;
        }

        /// <summary>Where it stands and how wide its circle is.</summary>
        private static void Measure(EntityManager em, Ward w)
        {
            var at = em.GetComponentData<LocalTransform>(w.Entity).Position;
            w.Foot = new Vector3(at.x, TerrainUtility.GetHeight(at.x, at.z), at.z);
            if (w.Kind == Kind.Cleansing)
            {
                var state = em.GetComponentData<CleanseWardState>(w.Entity);
                w.Radius = state.Radius;
                w.Beyond = state.Falloff;
                return;
            }
            var card = AbilityCatalog.Get(SectWards.CardName(
                w.Kind == Kind.Healing ? SectWardKind.Healing : w.Kind == Kind.Lookout ? SectWardKind.Lookout : w.Kind == Kind.Bounty ? SectWardKind.Bounty : SectWardKind.Repair));
            w.Radius = card != null ? card.Radius : 0f;
        }

        /// <summary>Which wards stand. The signals tell of what happens to one; this finds those that stood already (a loaded game)
        /// and those that are gone.</summary>
        private void Look(EntityManager em)
        {
            foreach (var w in _wards.Values) w.Stands = false;
            Look(em, QC_Cleansing.Get(em, QT_Cleansing));
            Look(em, QC_Healing.Get(em, QT_Healing));
            Look(em, QC_Sect.Get(em, QT_Sect));
        }

        private void Look(EntityManager em, EntityQuery query)
        {
            if (query.IsEmptyIgnoreFilter) return;
            using var wards = query.ToEntityArray(Allocator.Temp);
            using var health = query.ToComponentDataArray<Health>(Allocator.Temp);
            for (int i = 0; i < wards.Length; i++)
                if (health[i].Value > 0 && (_wards.TryGetValue(wards[i], out var w) || Know(em, wards[i], out w))) w.Stands = true;
        }

        // ─── What there is to see of one ──────────────────────────────────

        /// <summary>False when it is gone and nothing of it is left to be seen.</summary>
        private bool Show(Ward w, float now, WardPulseVfxConfig cfg)
        {
            GameObject view = null;
            var views = EntityViewManager.Instance;
            bool seen = w.Stands && views != null && views.TryGetView(w.Entity, out view) && view != null && view.activeInHierarchy && !LastSeenBuildings.IsFrozen(w.Entity);
            if (view != w.View)
            {
                w.View = view;
                w.Painted = view != null ? view.GetComponent<PaintedBuilding>() : null;
                w.Moved = false;
            }
            if (!seen)
            {
                Rest(w);
                w.GrownAt = Never;
                // Out of sight nothing more is to be seen of it at once; one that falls takes its circle with it.
                w.There = w.Stands ? 0f : Mathf.MoveTowards(w.There, 0f, Time.deltaTime / Mathf.Max(0.01f, cfg.fadeSeconds));
                if (w.There <= 0f && w.Wave != null) { Put(w.Wave); w.Wave = null; }
                if (w.Wave != null) Wave(w, now, 0f, cfg);
                return w.Stands || w.There > 0f;
            }

            ref readonly var look = ref cfg.looks[(int)w.Kind];
            if (w.RaisedAt > Never)
            {
                if (now - w.RaisedAt < cfg.raiseMissedSeconds)
                {
                    w.GrownAt = w.RaisedAt + cfg.raiseSeconds;
                    if (w.Painted != null) w.Painted.Raise(cfg.raiseSeconds);
                    GameSounds.PlayAt(Raisings[(int)w.Kind], w.Foot, seen: true);
                    if (w.Kind == Kind.Cleansing) { w.PulsedAt = now; w.Strength = cfg.commonPulse; }       // the wave of its first circle
                }
                w.RaisedAt = Never;
            }
            if (w.GrownAt > Never && now >= w.GrownAt)
            {
                w.GrownAt = Never;
                Pulse(w, now, true, cfg);
            }

            float gathers = w.GrownAt > Never ? 0f : Gathers(w.Kind, now, cfg), since = now - w.PulsedAt;
            if (w.Painted != null && w.GrownAt <= Never)
            {
                float opens = since < cfg.openSeconds ? Soft(since / cfg.openSeconds) : Mathf.Exp(-(since - cfg.openSeconds) / Mathf.Max(0.01f, cfg.closeSeconds));
                float flare = Mathf.Exp(-since / Mathf.Max(0.01f, cfg.flareSeconds));
                float wide = Mathf.Lerp(0.7f, 1f, w.Strength);
                if (gathers > 0f || opens > 0.004f)
                {
                    w.Moved = true;
                    w.Painted.Doors(opens * wide - gathers * cfg.squeeze);
                    // Until it goes off the light climbs; then all of it is alight.
                    w.Painted.Beat(gathers > 0f && flare < 0.2f
                        ? new Vector4(Mathf.Lerp(look.foot, look.head, gathers), cfg.band, cfg.climb * gathers, cfg.glow * 0.5f * gathers)
                        : new Vector4((look.foot + look.head) * 0.5f, look.head * 2f, cfg.flare * flare * wide, cfg.glow * flare * wide));
                }
                else Rest(w);
            }

            w.There = Mathf.MoveTowards(w.There, 1f, Time.deltaTime / Mathf.Max(0.01f, cfg.fadeSeconds));
            Wave(w, now, gathers, cfg);
            if (w.PulsedAt == now && !w.Great && w.GrownAt <= Never) Listen(w);         // the raising sounds have the first pulse in them
            if (w.PaidAt == now) GameSounds.PlayAt(Sfx.WardPaid, w.Foot, seen: true);
            return true;
        }

        private static void Rest(Ward w)
        {
            if (!w.Moved) return;
            w.Moved = false;
            if (w.Painted == null) return;
            w.Painted.Doors(0f);
            w.Painted.Beat(Vector4.zero);
        }

        /// <summary>How far it has drawn its light together for the next pulse, 0..1. One that is late is waited for, a little.</summary>
        private float Gathers(Kind kind, float now, WardPulseVfxConfig cfg)
        {
            var clock = _clocks[(int)kind];
            if (clock.Every <= 0f) return 0f;
            float left = clock.Last + clock.Every - now, takes = Mathf.Min(cfg.gatherSeconds, clock.Every * 0.5f);
            if (left >= takes) return 0f;
            return left >= 0f ? Soft(1f - left / takes) : 1f - Mathf.Clamp01((-left - cfg.waitSeconds) / 0.3f);
        }

        private void Wave(Ward w, float now, float gathers, WardPulseVfxConfig cfg)
        {
            if (w.Radius <= 0f) return;
            if (w.Wave == null) w.Wave = Take(cfg);
            float runs = Runs(w.Kind, cfg), since = (now - w.PulsedAt) / runs * WardWave.Whole;
            float strength = w.Stands ? w.Strength : w.Strength * w.There;
            w.Wave.Stand((int)w.Kind, cfg.looks[(int)w.Kind], w.Foot, w.Radius, w.Beyond, 1f);
            if (w.Kind == Kind.Cleansing)
            {
                Follow(w.Drive, w.Wave, now);
                w.Wave.Hold(w.Drive.Wall, now, since, w.Was, w.Drive.Meets, cfg.wallLow * w.There, cfg.wallHigh * w.There, cfg.wallLean, cfg.wallHolds * w.There);
            }
            w.Wave.Show(since, now - w.PaidAt, gathers, strength, cfg.ring, w.There);
        }

        private static float Soft(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        // ─── What there is to hear ────────────────────────────────────────

        private void Listen(Ward w)
        {
            var camera = Camera.main;
            if (camera == null) return;
            ref var heard = ref _heard[(int)w.Kind];
            float off = (camera.transform.position - w.Foot).sqrMagnitude;
            if (heard.Any && heard.Off <= off) return;
            heard = new Heard { Any = true, Off = off, At = w.Foot };
        }

        private void Sound(float now)
        {
            if (_shove.Any) GameSounds.PlayAt(Sfx.WardPushesCurse, _shove.At, seen: true);
            _shove.Any = false;
            for (int k = 0; k < Kinds; k++)
            {
                if (_heard[k].Any) GameSounds.PlayAt(Pulses[k], _heard[k].At, seen: true);
                _heard[k].Any = false;
            }
        }

        // ─── Cleanse Pulses ───────────────────────────────────────────────

        private void Bursts(EntityManager em, float now, WardPulseVfxConfig cfg)
        {
            while (CleansePulseSignals.TryTake(out var at, out float radius, out float falloff))
            {
                if (ReplaySession.FastForwarding || radius <= 0f) continue;
                if (!GameSettings.IsSpectating && !FactionSight.CanSee(em, GameSettings.LocalPlayerFaction, at)) continue;
                var loose = new Loose { Wave = Take(cfg), Since = now };
                loose.Wave.Stand((int)Kind.Cleansing, cfg.looks[(int)Kind.Cleansing], at, radius, falloff, 0f);
                Set(loose.Drive, at, 0f, radius + falloff, cfg.cleansePush, now, cfg.waveSeconds, cfg);
                _loose.Add(loose);
                GameSounds.PlayAt(Sfx.CleanseBurst, at, seen: true);
            }
            for (int i = _loose.Count - 1; i >= 0; i--)
            {
                var l = _loose[i];
                float t = (now - l.Since) / cfg.waveSeconds * WardWave.Whole;
                if (t < WardWave.Over)
                {
                    // It holds nothing afterwards: when it has come to rest it sinks into the ground.
                    Follow(l.Drive, l.Wave, now);
                    l.Wave.Hold(l.Drive.Wall, now, t, 0f, l.Drive.Meets, 0f, cfg.wallHigh, cfg.wallLean, 0f);
                    l.Wave.Show(t, -1f, 0f, cfg.cleansePulse, 0f, 1f);
                    continue;
                }
                Put(l.Wave);
                _loose.RemoveAt(i);
            }
        }

        // ─── Waves are used again ─────────────────────────────────────────

        private WardWave Take(WardPulseVfxConfig cfg) => _spare.Count > 0 ? _spare.Pop() : new WardWave(transform, cfg);

        private void Put(WardWave wave)
        {
            wave.Hide();
            _spare.Push(wave);
        }

        private void Clear()
        {
            foreach (var w in _wards.Values) w.Wave?.Destroy();
            foreach (var l in _loose) l.Wave.Destroy();
            while (_spare.Count > 0) _spare.Pop().Destroy();
            _wards.Clear();
            _loose.Clear();
            for (int k = 0; k < Kinds; k++) _clocks[k] = new Clock { Last = Never };
        }

        private void OnDestroy() => Clear();

        /// <summary>Its materials, for the loading screen (EffectWarmUp).</summary>
        internal static void WarmUp(List<Material> meshed, List<Material> projected)
        {
            var cfg = ComponentConfig.Find<WardPulseVfxConfig>();
            if (cfg == null) return;
            meshed.Add(cfg.shards);
            meshed.Add(cfg.water);
            meshed.Add(cfg.wall);
            projected.Add(cfg.wave);
        }
    }

    /// <summary>One wave: the decal on the ground, the same on the water, the crystals it throws up, and the wall of light where it meets
    /// the curse.</summary>
    internal sealed class WardWave
    {
        /// <summary>By the shaders' clock (TWBWardLook.hlsl): when the front is at the edge, and when the last of it is gone.</summary>
        public const float Whole = 1.25f, Over = 2.7f;

        private const int Shards = 48;                                                  // WARD_SHARDS
        private const int Columns = 384, Rows = 4;                                      // of the wall; Columns: WALL_COLUMNS
        private const float Cell = 2f, Deep = 24f, PaidFor = 1.8f;

        private static readonly int KindId = Shader.PropertyToID("_Kind"), LightId = Shader.PropertyToID("_Light"), BodyId = Shader.PropertyToID("_Body");
        private static readonly int PlaceId = Shader.PropertyToID("_Place"), ShapeId = Shader.PropertyToID("_Shape"), NowId = Shader.PropertyToID("_Now"), SpotsId = Shader.PropertyToID("_Spots");
        private static readonly int PushId = Shader.PropertyToID("_Push"), WallId = Shader.PropertyToID("_Wall"), FarId = Shader.PropertyToID("_Far");

        private static Mesh _pointed, _square, _flat, _round;

        private readonly GameObject _root;
        private readonly DecalProjector _ground;
        private readonly Material _paint, _wet, _light;
        private readonly MeshFilter _mesh;
        private readonly MeshRenderer _shards, _water, _wall;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly Vector4[] _spots = new Vector4[Shards];
        private Vector3 _foot;
        private float _radius = -1f, _beyond, _half, _snow;
        private int _kind = -1, _terrain;
        private bool _overWater;                                                        // there is some in its circle
        private bool _holds;                                                            // there is a wall
        private float _front = -1f, _since, _come, _far;                                // metres its front has come, when the wall says so; by when; metres the wall has, and has at most
        private float _lacks;                                                           // so many metres the edge of its circle is not there yet
        private float _pushes, _rears;                                                  // how hard the wall pushes, how high it rears up

        public Vector3 Foot => _foot;

        public WardWave(Transform under, WardPulseVfxConfig cfg)
        {
            GroundDecals.EnsureTerrainReceives();
            _root = new GameObject("Ward Wave");
            _root.transform.SetParent(under, false);

            var ground = new GameObject("Ground");
            ground.transform.SetParent(_root.transform, false);
            ground.transform.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            _ground = ground.AddComponent<DecalProjector>();
            _ground.pivot = Vector3.zero;
            _ground.renderingLayerMask = GroundDecals.TerrainDecalLayerBit;
            _paint = new Material(cfg.wave);
            _ground.material = _paint;

            _wet = new Material(cfg.water);
            _water = Small("On Water", _wet, out var flat);
            flat.sharedMesh = Flat;

            _shards = Small("Shards", cfg.shards, out _mesh);

            _light = new Material(cfg.wall);
            _wall = Small("Wall", _light, out var round);
            round.sharedMesh = Round;
        }

        private MeshRenderer Small(string name, Material material, out MeshFilter mesh)
        {
            var o = new GameObject(name);
            o.transform.SetParent(_root.transform, false);
            mesh = o.AddComponent<MeshFilter>();
            var shown = o.AddComponent<MeshRenderer>();
            shown.sharedMaterial = material;
            shown.shadowCastingMode = ShadowCastingMode.Off;
            shown.receiveShadows = false;
            shown.lightProbeUsage = LightProbeUsage.Off;
            shown.reflectionProbeUsage = ReflectionProbeUsage.Off;
            shown.enabled = false;
            return shown;
        }

        /// <summary>Where, whose and how wide. beyond: how far its front runs on past that. half: half as wide as what stands in the middle.</summary>
        public void Stand(int kind, in WardPulseVfxConfig.Look look, Vector3 foot, float radius, float beyond, float half)
        {
            if (kind == _kind && foot == _foot && radius == _radius && beyond == _beyond && half == _half && _terrain == TerrainUtility.TerrainVersion) return;
            if (foot != _foot || _kind < 0)
            {
                // On snow light is lost: there the ward's own colour has to show it.
                var land = PaintedBuildingArt.At(foot);
                _snow = land.Land == PaintedBuildingArt.Land.Winter ? 1f : land.Snow;
            }
            _kind = kind;
            _foot = foot;
            _radius = radius;
            _beyond = beyond;
            _half = half;
            _terrain = TerrainUtility.TerrainVersion;
            _root.transform.position = foot;
            float wide = 2f * (radius + beyond + (beyond > 0f ? 2.5f : 0.6f));
            _ground.size = new Vector3(wide, wide, Deep);
            _paint.SetFloat(KindId, kind);
            _wet.SetFloat(KindId, kind);
            All(LightId, look.light);
            All(BodyId, new Vector4(look.body.x, look.body.y, look.body.z, _snow));
            All(PlaceId, foot);
            All(PushId, new Vector4(beyond, 0f, 0f, 0f));
            All(WallId, Vector4.zero);
            _holds = false;
            if (kind != 0) _front = -1f;
            _come = _pushes = _rears = _lacks = 0f;
            _overWater = OverWater(foot, wide * 0.5f, out float level);
            if (_overWater)
            {
                _water.transform.position = new Vector3(foot.x, level + 0.03f, foot.z);
                _water.transform.localScale = new Vector3(wide, 1f, wide);
            }
            // Both have to come after the water, whatever that is drawn with on this map, and after the crystal on it.
            var drawn = WaterPlane.Instance != null ? WaterPlane.Instance.GetComponentInChildren<MeshRenderer>() : null;
            int after = drawn != null && drawn.sharedMaterial != null ? drawn.sharedMaterial.renderQueue + 2 : 0;
            _wet.renderQueue = Mathf.Max(_wet.shader.renderQueue, after);
            _light.renderQueue = Mathf.Max(_light.shader.renderQueue, after + 1);
            _wall.localBounds = new Bounds(new Vector3(0f, 3f, 0f), new Vector3(wide + 2f, 24f, wide + 2f));

            // The crystals are spread evenly over the circle; a Bounty Ward's stand in the middle of their cells.
            for (int i = 0; i < Shards; i++)
            {
                float way = i * 2.399963f, out_ = 0.97f * radius * Mathf.Sqrt((i + 0.8f) / Shards), x = Mathf.Cos(way) * out_, z = Mathf.Sin(way) * out_;
                if (kind == 3) { x = Mathf.Round(x / Cell) * Cell; z = Mathf.Round(z / Cell) * Cell; }
                _spots[i] = new Vector4(x, TerrainUtility.GetHeight(foot.x + x, foot.z + z) - foot.y, z, 0f);
            }
            _mesh.sharedMesh = kind < 2 ? Pointed : Square;
            _shards.localBounds = new Bounds(new Vector3(0f, 4f, 0f), new Vector3(wide + 4f, 20f, wide + 4f));
            _block.SetFloat(KindId, kind);
            _block.SetVector(LightId, look.light);
            _block.SetVector(BodyId, look.body);
            _block.SetVector(PlaceId, new Vector4(foot.x, foot.y, foot.z, look.source));
            _block.SetVector(ShapeId, new Vector4(radius, half, look.crystals, 1f));
            _block.SetVectorArray(SpotsId, _spots);
        }

        private void All(int id, Vector4 value)
        {
            _paint.SetVector(id, value);
            _wet.SetVector(id, value);
            _light.SetVector(id, value);
        }

        /// <summary>Is there water within so many metres? level: how high it stands.</summary>
        private static bool OverWater(Vector3 at, float reach, out float level)
        {
            const int Looks = 8;
            var water = WaterPlane.Instance;
            level = water != null ? water.waterLevel : 0f;
            if (water == null || MistSea.Here) return false;
            for (int j = -Looks; j <= Looks; j++)
                for (int i = -Looks; i <= Looks; i++)
                    if (i * i + j * j <= Looks * Looks && TerrainUtility.GetHeight(at.x + reach * i / Looks, at.z + reach * j / Looks) < level) return true;
            return false;
        }

        /// <summary>By the shaders' clock, when the front is so far: a share of the way it runs (WardArrives).</summary>
        public static float Arrives(float share) => Whole * (1f - Mathf.Pow(1f - Mathf.Min(share, 0.999f), 1f / 2.4f));

        /// <summary>So far from its foot the curse concerns it, metres.</summary>
        public float Reach => _radius + _beyond + 0.8f;

        /// <summary>Is the curse's edge within reach of a foot, that is any shard of it, wherever that is or is about to pass
        /// (CurseField.Teeth)? at: the one nearest to the eye.</summary>
        public static bool Near(CurseField curse, Vector3 foot, float reach, Vector3 eye, out Vector3 at)
        {
            var teeth = curse.Teeth;
            float off = float.MaxValue;
            var nearest = Vector2.zero;
            for (int i = 0; i < teeth.Length; i++)
            {
                Vector2 tooth = teeth[i].At;
                float dx = tooth.x - foot.x, dz = tooth.y - foot.z, ex = tooth.x - eye.x, ez = tooth.y - eye.z, near = ex * ex + ez * ez;
                if (dx * dx + dz * dz > reach * reach || near >= off) continue;
                off = near;
                nearest = tooth;
            }
            at = new Vector3(nearest.x, foot.y, nearest.y);
            return off < float.MaxValue;
        }

        /// <summary>The wall of light at this moment. since: by the shaders' clock. was: how wide the circle was before this pulse. stands:
        /// there is curse for it to stand against. low and high: metres, between two pulses and reared up. holds: how bright it stands
        /// between two pulses.</summary>
        public void Hold(CurseField.Wall wall, float now, float since, float was, bool stands, float low, float high, float lean, float holds)
        {
            // The wave runs until it has come up with the wall, and goes with it from there; back it never goes.
            _come = wall.Come(now);
            _front = Mathf.Max(since < _since ? 0f : _front, Mathf.Min((_radius + _beyond) * Front(since), _come));
            _since = since;
            _far = wall.Far(now);
            _lacks = _radius - Mathf.Clamp(_front, Mathf.Min(was, _radius), _radius);   // the wave takes the edge of a wider circle out with it
            _pushes = wall.Pushes(now);
            _rears = wall.Rears(now);
            _holds = stands && high > 0f && (holds > 0f || _rears > 0f);
            All(WallId, new Vector4(low, high, lean, _holds ? Mathf.Max(holds, 0.001f) : 0f));
        }

        /// <summary>How far the front is, as a share of its way (WardFront).</summary>
        public static float Front(float since) => 1f - Mathf.Pow(1f - Mathf.Clamp01(since / Whole), 2.4f);

        /// <summary>since: by the shaders' clock. ring: how bright its edge stands. there: how much of all of it is to be seen.</summary>
        public void Show(float since, float paid, float gathers, float strength, float ring, float there)
        {
            if (since > Over) since = -1f;
            if (paid > PaidFor) paid = -1f;
            bool wall = there > 0f && _holds, ground = there > 0f && (ring > 0f || gathers > 0f || since >= 0f || wall), shards = there > 0f && (since >= 0f || paid >= 0f);
            if (_ground.enabled != ground) _ground.enabled = ground;
            if (_water.enabled != (ground && _overWater)) _water.enabled = ground && _overWater;
            if (_wall.enabled != wall) _wall.enabled = wall;
            if (_shards.enabled != shards) _shards.enabled = shards;
            if (ground)
            {
                All(NowId, new Vector4(since, gathers, strength, _front));
                All(ShapeId, new Vector4(_radius, _half, ring, there));
                All(PushId, new Vector4(_beyond, _come, _pushes, _rears));
                All(PlaceId, new Vector4(_foot.x, _foot.y, _foot.z, _lacks));
            }
            if (wall) _light.SetFloat(FarId, _far);
            if (!shards) return;
            _block.SetVector(NowId, new Vector4(since, gathers, strength, paid));
            _shards.SetPropertyBlock(_block);
        }

        public void Hide()
        {
            _ground.enabled = false;
            _water.enabled = false;
            _shards.enabled = false;
            _wall.enabled = false;
        }

        public void Destroy()
        {
            if (_root != null) Object.Destroy(_root);
            if (_paint != null) Object.Destroy(_paint);
            if (_wet != null) Object.Destroy(_wet);
            if (_light != null) Object.Destroy(_light);
        }

        // ─── The plain crystals the shader moves ──────────────────────────

        private static Mesh Pointed => _pointed != null ? _pointed : (_pointed = Crystals("Ward Crystals", true, Shards));
        private static Mesh Square => _square != null ? _square : (_square = Crystals("Ward Cubes", false, Shards));

        private static Mesh Flat => _flat != null ? _flat : (_flat = Sheet(16));

        /// <summary>A square metre that lies flat, in so many cells to a side: its shader bends nothing, but weighs its depth by corners.</summary>
        private static Mesh Sheet(int cells)
        {
            var at = new Vector3[(cells + 1) * (cells + 1)];
            var corners = new int[cells * cells * 6];
            for (int z = 0, i = 0, c = 0; z <= cells; z++)
                for (int x = 0; x <= cells; x++, i++)
                {
                    at[i] = new Vector3((float)x / cells - 0.5f, 0f, (float)z / cells - 0.5f);
                    if (x == cells || z == cells) continue;
                    corners[c++] = i;
                    corners[c++] = i + cells + 1;
                    corners[c++] = i + cells + 2;
                    corners[c++] = i;
                    corners[c++] = i + cells + 2;
                    corners[c++] = i + 1;
                }
            return new Mesh { name = "Ward Sheet", hideFlags = HideFlags.DontSave, vertices = at, triangles = corners };
        }

        private static Mesh Round => _round != null ? _round : (_round = Ring());

        /// <summary>The wall, before its shader has put it anywhere: columns once round (x, 0 to 1) and rows from its foot to its head
        /// (y, 0 to 1).</summary>
        private static Mesh Ring()
        {
            var at = new Vector3[(Columns + 1) * (Rows + 1)];
            var corners = new int[Columns * Rows * 6];
            for (int x = 0, i = 0, c = 0; x <= Columns; x++)
                for (int y = 0; y <= Rows; y++, i++)
                {
                    at[i] = new Vector3((float)x / Columns, (float)y / Rows, 0f);
                    if (x == Columns || y == Rows) continue;
                    corners[c++] = i;
                    corners[c++] = i + 1;
                    corners[c++] = i + Rows + 2;
                    corners[c++] = i;
                    corners[c++] = i + Rows + 2;
                    corners[c++] = i + Rows + 1;
                }
            return new Mesh { name = "Ward Wall", hideFlags = HideFlags.DontSave, vertices = at, triangles = corners };
        }

        /// <summary>So many of one plain crystal, one metre to every side of its middle: with two points, or a cube. Each corner knows
        /// which one it belongs to and four numbers of its own.</summary>
        private static Mesh Crystals(string name, bool pointed, int many)
        {
            var one = new List<Vector3>(36);
            if (pointed)
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.PI * 0.5f, b = (k + 1) * Mathf.PI * 0.5f;
                    Vector3 p = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), q = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                    Face(one, p, q, Vector3.up);
                    Face(one, p, q, Vector3.down);
                }
            else
                for (int axis = 0; axis < 3; axis++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 n = Vector3.zero, u = Vector3.zero, w = Vector3.zero;
                        n[axis] = side;
                        u[(axis + 1) % 3] = 1f;
                        w[(axis + 2) % 3] = 1f;
                        Face(one, n - u - w, n + u - w, n + u + w);
                        Face(one, n - u - w, n + u + w, n - u + w);
                    }

            int count = one.Count * many;
            var places = new List<Vector3>(count);
            var normals = new List<Vector3>(count);
            var own = new List<Vector4>(count);
            var which = new List<Vector2>(count);
            var corners = new int[count];
            var dice = new System.Random(5);
            for (int i = 0; i < many; i++)
            {
                var o = new Vector4((float)dice.NextDouble(), (float)dice.NextDouble(), (float)dice.NextDouble(), (float)dice.NextDouble());
                for (int k = 0; k < one.Count; k += 3)
                {
                    Vector3 n = Vector3.Cross(one[k + 1] - one[k], one[k + 2] - one[k]).normalized;
                    for (int c = 0; c < 3; c++)
                    {
                        corners[places.Count] = places.Count;
                        places.Add(one[k + c]);
                        normals.Add(n);
                        own.Add(o);
                        which.Add(new Vector2(i, 0f));
                    }
                }
            }
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(places);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, own);
            mesh.SetUVs(1, which);
            mesh.SetTriangles(corners, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>A triangle that looks away from the middle.</summary>
        private static void Face(List<Vector3> into, Vector3 a, Vector3 b, Vector3 c)
        {
            into.Add(a);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) > 0f) { into.Add(b); into.Add(c); }
            else { into.Add(c); into.Add(b); }
        }
    }
}
