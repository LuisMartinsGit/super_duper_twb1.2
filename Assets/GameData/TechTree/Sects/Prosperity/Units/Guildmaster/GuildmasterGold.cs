// GuildmasterGold.cs
// The gold that comes and goes between the Guildmaster and the soldiers (docs/Design/
// Art_Direction.md § 6.16):
//   Largesse   a handful of coins flies from his hand to the place, jumps twice and lies
//              there for as long as it draws anybody. A ring runs out as far as it draws,
//              and a coin turns over the head of whoever goes for it
//   Bounty     small cubes spring from the dead and fly into the gold on his vault
//   Restock    a ring runs out from his staff, and a cube flies out of the vault to
//              everybody who gets something
//   Seize      cubes out of the open vault to everybody he buys, and the coin over his
//              head for a moment
// The gestures are his body's own (GuildmasterHero).
//
// HOW IT STAYS CHEAP: nothing here is an object. Coin and cube are two small meshes cut
// out of his own model, drawn instanced; the light is one list of sheets (CurseLights,
// which draws anybody's). While no Guildmaster does anything it asks one queue and one
// query, both empty.
//
// WHO SEES IT: what happens on ground in the player's sight.
//
// Presentation only: it reads the simulation (CoinThrow, GuildmasterSignals) and writes
// nothing.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Audio;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Sects;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    [UpdateInGroup(typeof(PresentationSystemGroup))]
    public partial class GuildmasterGold : SystemBase
    {
        /// <summary>Many copies of one mesh in as few calls as can be.</summary>
        private sealed class Heap
        {
            private const int PerCall = 200;
            private readonly Mesh _mesh;
            private readonly Matrix4x4[] _at = new Matrix4x4[PerCall];
            private RenderParams _params;
            private int _many;

            public Heap(Mesh mesh, Material paint)
            {
                _mesh = paint != null ? mesh : null;
                if (_mesh != null)
                    _params = new RenderParams(paint) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
            }

            public void Add(Vector3 at, Quaternion turn, float size)
            {
                if (_mesh == null || size < 0.004f || !Seen(at)) return;
                if (_many == PerCall) Draw();
                _at[_many++] = Matrix4x4.TRS(at, turn, Vector3.one * size);
            }

            public void Draw()
            {
                if (_many == 0) return;
                _params.camera = PresentationState.GameplayCamera;
                Graphics.RenderMeshInstanced(_params, _mesh, 0, _at, _many);
                _many = 0;
            }
        }

        private struct Coin
        {
            public Vector3 From, First, Second, Rest, Axis;     // his hand, where it jumps, where it lies
            public float Lands, High, Spin, Yaw, Own;
        }

        private sealed class Handful
        {
            public Coin[] Coins;
            public Vector3 To;
            public float Age, Flight, Lasts, Reach, Over;       // Over: seconds since they have drawn their last
            public bool Down;
            public int Frame;
        }

        /// <summary>A cube on its way: from the dead into the gold on the vault, or out of the vault to a soldier.</summary>
        private struct Cube
        {
            public GuildmasterHero Hero;
            public Entity Soldier;                              // nobody: into the gold on the vault
            public Vector3 From, Bend, Axis, Last;              // Last: where he was when he was seen last
            public float Age, Seconds, Size, Spin;
        }

        private struct Head
        {
            public Vector3 At;
            public float Height, Size, Age, Until;
        }

        private struct Flare
        {
            public Vector3 At, Colour;
            public float R, K, T, Life, Turn;
        }

        private struct Ring
        {
            public Vector3 At, Colour;
            public float From, To, K, T, Life;
        }

        private const int MostCubes = 400, MostFlares = 160;
        /// <summary>The two jumps of a coin that has come down: how long they take, and how high they are.</summary>
        private const float Hop = 0.26f, LastHop = 0.16f, HopHigh = 0.5f, LastHopHigh = 0.14f;
        /// <summary>Seconds a handful takes to go once it draws nobody any more.</summary>
        private const float Goes = 0.35f;
        /// <summary>A ring on the ground is a line so wide, in metres from its middle, laid in pieces of so many metres.</summary>
        private const float Rim = 0.1f, Piece = 1.2f;
        /// <summary>How thick a coin of a metre is.</summary>
        private const float Thick = 0.145f;

        private readonly Dictionary<Entity, Handful> _handfuls = new Dictionary<Entity, Handful>();
        private readonly Dictionary<Entity, Head> _heads = new Dictionary<Entity, Head>();
        private readonly HashSet<(Entity, GuildmasterSignals.Kind)> _told = new HashSet<(Entity, GuildmasterSignals.Kind)>();
        private readonly List<Entity> _over = new List<Entity>();
        private readonly List<Cube> _cubes = new List<Cube>();
        private readonly List<Flare> _flares = new List<Flare>();
        private readonly List<Ring> _rings = new List<Ring>();

        private EntityQuery _throws;
        private GuildmasterGoldConfig _cfg;
        private CurseLights _light;
        private Heap _coin, _cube;
        private Vector3 _shine, _aether;

        protected override void OnCreate()
        {
            _throws = GetEntityQuery(ComponentType.ReadOnly<CoinThrow>(), ComponentType.ReadOnly<CoinChaser>());
            GuildmasterSignals.Clear();
        }

        protected override void OnDestroy() => _light?.Dispose();

        protected override void OnUpdate()
        {
            bool quiet = _handfuls.Count == 0 && _heads.Count == 0 && _cubes.Count == 0 && _flares.Count == 0 && _rings.Count == 0;
            if (quiet && GuildmasterSignals.Count == 0 && _throws.IsEmptyIgnoreFilter) return;
            if (!Ready()) { GuildmasterSignals.Clear(); return; }

            float dt = UnityEngine.Time.deltaTime;
            Listen();
            Coins(dt);
            Heads(dt);
            Cubes(dt);
            Lights(dt);
            _coin.Draw();
            _cube.Draw();
            _light.Draw(PresentationState.GameplayCamera);
        }

        private bool Ready()
        {
            if (_light != null) return true;
            _cfg = ComponentConfig.Require<GuildmasterGoldConfig>();
            if (_cfg == null) return false;
            _coin = new Heap(_cfg.coin, _cfg.coinPaint);
            _cube = new Heap(_cfg.cube, _cfg.cubePaint);
            _light = new CurseLights(_cfg.light, _cfg.ground);
            _shine = Linear(_cfg.shine);
            _aether = Linear(_cfg.aether);
            return true;
        }

        private static Vector3 Linear(Color c)
        {
            c = c.linear;
            return new Vector3(c.r, c.g, c.b);
        }

        /// <summary>In the player's sight, and on the screen or nearly.</summary>
        private static bool Seen(Vector3 at) => ProceduralRigCulling.Visible(at, 2f) && UnitSkillVfx.InSight(at);

        private static Vector3 Grounded(Vector3 p) => new Vector3(p.x, TerrainUtility.GetSurfaceHeight(p.x, p.z, p.y), p.z);

        private static float Smooth(float a, float b, float x)
        {
            x = Mathf.Clamp01((x - a) / (b - a));
            return x * x * (3f - 2f * x);
        }

        private static bool HeroOf(Entity e, out GuildmasterHero hero)
        {
            hero = null;
            return VfxSpawn.TryVisibleView(e, out var view) && view.TryGetComponent(out hero);
        }

        // ── what he has done ──────────────────────────────────────────────

        private void Listen()
        {
            _told.Clear();
            while (GuildmasterSignals.TryTake(out var deed))
            {
                if (!HeroOf(deed.Hero, out var hero)) continue;
                Vector3 foot = hero.transform.position, at = deed.At;
                bool first = _told.Add((deed.Hero, deed.What));
                switch (deed.What)
                {
                    case GuildmasterSignals.Kind.Paid:
                        hero.Thank();
                        if (first) GameSounds.PlayAt(Sfx.WardPaid, foot, seen: true);
                        int all = deed.Amount.Supplies + deed.Amount.Iron + deed.Amount.Veilstone;
                        int many = Mathf.Clamp(Mathf.RoundToInt(all / Mathf.Max(1f, _cfg.payForCube)), _cfg.cubesLeast, _cfg.cubesMost);
                        for (int i = 0; i < many; i++) Send(hero, Entity.Null, at, at + Vector3.up * 0.7f, 0.07f * i);
                        Flash(at + Vector3.up * 0.8f, 0.9f, _shine, 0.8f, 0.3f);
                        break;

                    case GuildmasterSignals.Kind.Restocked:
                        if (first)
                        {
                            GameSounds.PlayAt(Sfx.GuildRestocks, foot, seen: true);
                            float reach = ReachOf(deed.Hero, TheWaningBorder.Abilities.AbilityEffectKind.GuildRestock);
                            RunOut(foot, 0.6f, reach, _aether, 1f, 0.6f);
                            RunOut(foot, 0.3f, reach * 0.7f, _shine, 0.6f, 0.55f);
                        }
                        if (deed.Unit != deed.Hero && VfxSpawn.TryVisibleView(deed.Unit, out var soldier))
                            Send(hero, deed.Unit, soldier.transform.position, hero.Vault, 0.012f * (soldier.transform.position - foot).magnitude);
                        break;

                    case GuildmasterSignals.Kind.Seized:
                        if (first)
                        {
                            GameSounds.PlayAt(Sfx.GuildBuys, foot, seen: true);
                            float reach = ReachOf(deed.Hero, TheWaningBorder.Abilities.AbilityEffectKind.GuildSeize);
                            RunOut(foot, 1f, reach, _shine, 1.2f, 0.9f);
                            RunOut(foot, 0.5f, reach * 0.6f, _aether, 0.8f, 0.8f);
                            Flash(hero.Vault, 2.6f, _shine, 1.3f, 0.6f);
                        }
                        if (!VfxSpawn.TryVisibleView(deed.Unit, out var bought)) break;
                        float after = 0.02f * (bought.transform.position - foot).magnitude;
                        for (int i = 0; i < _cfg.cubesToBuy; i++) Send(hero, deed.Unit, bought.transform.position, hero.Vault, after + 0.09f * i);
                        Wear(deed.Unit, bought, UnityEngine.Time.time + after + _cfg.cubeSeconds + 1.2f, after + 0.8f * _cfg.cubeSeconds);
                        break;
                }
            }
        }

        /// <summary>How far that skill of his reaches, off its card.</summary>
        private float ReachOf(Entity hero, TheWaningBorder.Abilities.AbilityEffectKind kind)
        {
            var em = EntityManager;
            if (!em.Exists(hero) || !em.HasComponent<TheWaningBorder.Abilities.UnitAbilities>(hero)) return 0f;
            var slots = em.GetComponentData<TheWaningBorder.Abilities.UnitAbilities>(hero);
            for (int s = 0; s < TheWaningBorder.Abilities.UnitAbilities.Count; s++)
            {
                var card = TheWaningBorder.Abilities.AbilityCatalog.Get(slots.Get(s));
                if (card != null && card.HasEffect(kind)) return card.Radius;
            }
            return 0f;
        }

        // ── the coins he throws ───────────────────────────────────────────

        private void Coins(float dt)
        {
            int frame = UnityEngine.Time.frameCount;
            float now = UnityEngine.Time.time, tick = LockstepTiming.FixedStepActive ? LockstepTiming.TickDuration : 0.1f;
            var em = EntityManager;
            if (!_throws.IsEmptyIgnoreFilter)
            {
                using var ents = _throws.ToEntityArray(Allocator.Temp);
                for (int i = 0; i < ents.Length; i++)
                {
                    var t = em.GetComponentData<CoinThrow>(ents[i]);
                    if (!_handfuls.TryGetValue(ents[i], out var h)) _handfuls[ents[i]] = h = Scatter(t);
                    h.Frame = frame;
                    // The view's own clock, held to within a tick of the simulation's: it runs evenly, and stands still when that does.
                    float sim = t.Flies > 0f ? h.Flight - t.Flies : h.Flight + h.Lasts - t.Draws;
                    h.Age = Mathf.Clamp(h.Age + dt, sim - tick, sim + tick);
                    if (t.Flies > 0f) continue;
                    var men = em.GetBuffer<CoinChaser>(ents[i], true);
                    for (int k = 0; k < men.Length; k++)
                        if (VfxSpawn.TryVisibleView(men[k].Unit, out var view)) Wear(men[k].Unit, view, now + 0.12f, 0f);
                }
            }

            _over.Clear();
            foreach (var pair in _handfuls)
            {
                var h = pair.Value;
                if (h.Frame != frame)
                {
                    h.Age += dt;
                    h.Over += dt;
                    if (h.Over >= Goes) { _over.Add(pair.Key); continue; }
                }
                if (!h.Down && h.Age >= h.Flight)
                {
                    h.Down = true;
                    if (Seen(h.To))
                    {
                        GameSounds.PlayAt(Sfx.GuildCoins, h.To, seen: true);
                        RunOut(h.To, 0.8f, h.Reach, _shine, 1f, 0.6f);
                        Flash(h.To + Vector3.up * 0.4f, 1.8f, _shine, 0.9f, 0.35f);
                    }
                }
                Show(h);
            }
            foreach (var e in _over) _handfuls.Remove(e);
        }

        private Handful Scatter(in CoinThrow t)
        {
            Vector3 to = t.To, from = HeroOf(t.Thrower, out var hero) ? hero.Hand : (Vector3)t.From + Vector3.up * 1.7f;
            Vector3 way = to - from;
            way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : Vector3.forward;
            var h = new Handful { To = to, Flight = t.Flight, Lasts = t.Draws, Reach = t.Radius, Coins = new Coin[Mathf.Max(1, _cfg.coins)] };
            for (int i = 0; i < h.Coins.Length; i++)
            {
                // Evenly about the place, as seeds lie (the golden angle), and never quite.
                float a = i * 2.39996f + Random.Range(-0.4f, 0.4f), r = _cfg.coinSpread * Mathf.Sqrt((i + 0.5f) / h.Coins.Length);
                Vector3 rest = to + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r, out_ = (way * 0.8f + (rest - to) * 0.35f / Mathf.Max(0.5f, _cfg.coinSpread)) * Random.Range(0.7f, 1.2f);
                var c = new Coin
                {
                    From = from + Random.insideUnitSphere * 0.06f, Rest = Grounded(rest) + Vector3.up * (0.55f * Thick * _cfg.coinSize), Lands = t.Flight * Random.Range(0.88f, 1.06f),
                    High = _cfg.coinArc * Random.Range(0.75f, 1.2f), Axis = Random.onUnitSphere, Spin = Random.Range(700f, 1300f), Yaw = Random.Range(0f, 360f), Own = Random.value,
                };
                c.Second = Grounded(rest - out_ * 0.3f);
                c.First = Grounded(rest - out_);
                h.Coins[i] = c;
            }
            return h;
        }

        private void Show(Handful h)
        {
            float left = 1f - h.Over / Goes, size = _cfg.coinSize * left, now = UnityEngine.Time.time;
            if (h.Down && Seen(h.To)) _light.Floor(h.To, _cfg.coinSpread * 2f, _shine, 0.3f * left * _cfg.glints);
            Vector3 eye = ProceduralRigCulling.TryGetCameraPosition(out var cam) ? (cam - h.To).normalized : Vector3.up;
            for (int i = 0; i < h.Coins.Length; i++)
            {
                var c = h.Coins[i];
                Place(c, h.Age, out var p, out var q);
                p += Vector3.down * (0.1f * (1f - left));
                _coin.Add(p, q, size);
                if (!Seen(p)) continue;
                // It flashes as it turns its face to the eye; lying there, now and then.
                float on = h.Age < c.Lands + Hop + LastHop
                    ? Mathf.Pow(Mathf.Abs(Vector3.Dot(q * Vector3.up, eye)), 10f)
                    : Mathf.Pow(Mathf.Max(0f, Mathf.Sin((now * 0.9f + c.Own * 7f) * Mathf.PI)), 24f);
                _light.Star(p + eye * 0.1f, 3.4f * _cfg.coinSize, _shine, 1.3f * on * left * _cfg.glints, c.Own * 3f);
            }
        }

        private static void Place(in Coin c, float t, out Vector3 p, out Quaternion q)
        {
            Quaternion flat = Quaternion.Euler(0f, c.Yaw, 0f);
            if (t < c.Lands)
            {
                float k = Mathf.Max(0f, t / c.Lands);
                p = Vector3.Lerp(c.From, c.First, k) + Vector3.up * (c.High * 4f * k * (1f - k));
                q = Quaternion.AngleAxis(c.Spin * t, c.Axis) * flat;
            }
            else if ((t -= c.Lands) < Hop)
            {
                float k = t / Hop;
                p = Vector3.Lerp(c.First, c.Second, k) + Vector3.up * (HopHigh * 4f * k * (1f - k));
                q = Quaternion.AngleAxis(c.Spin * (c.Lands + 0.6f * t), c.Axis) * flat;
            }
            else if ((t -= Hop) < LastHop)
            {
                float k = t / LastHop;
                p = Vector3.Lerp(c.Second, c.Rest, k) + Vector3.up * (LastHopHigh * 4f * k * (1f - k));
                q = Quaternion.Slerp(Quaternion.AngleAxis(c.Spin * (c.Lands + 0.6f * Hop), c.Axis) * flat, flat, k);
            }
            else { p = c.Rest; q = flat; }
        }

        // ── the coin over a head ──────────────────────────────────────────

        /// <summary>He wears it until then. <paramref name="after"/>: it does not come before so many seconds have gone.</summary>
        private void Wear(Entity unit, GameObject view, float until, float after)
        {
            if (!_heads.TryGetValue(unit, out var h))
            {
                float high = 2f;
                if (view.TryGetComponent<BoxCollider>(out var box)) high = Mathf.Clamp((box.center.y + 0.5f * box.size.y) * view.transform.lossyScale.y, 1.6f, 6f);
                h = new Head { At = view.transform.position, Height = high, Age = -after };
            }
            h.Until = Mathf.Max(h.Until, until);
            _heads[unit] = h;
        }

        private void Heads(float dt)
        {
            if (_heads.Count == 0) return;
            float now = UnityEngine.Time.time;
            _over.Clear();
            foreach (var e in _heads.Keys) _over.Add(e);
            foreach (var e in _over)
            {
                var h = _heads[e];
                h.Age += dt;
                // Asked anew every frame: who is bought gets a new body, in his new owner's colour.
                bool there = VfxSpawn.TryVisibleView(e, out var view);
                if (there) h.At = view.transform.position;
                h.Size = Mathf.MoveTowards(h.Size, there && h.Age > 0f && now < h.Until ? 1f : 0f, dt * 7f);
                if (h.Size <= 0f && (!there || now >= h.Until)) { _heads.Remove(e); continue; }
                _heads[e] = h;
                if (h.Size <= 0f) continue;
                float turn = 220f * h.Age + 40f * (e.Index & 7), pop = h.Size * (1f + 0.35f * Mathf.Sin(h.Size * Mathf.PI));
                Vector3 p = h.At + Vector3.up * (h.Height + _cfg.overHead + 0.06f * Mathf.Sin(3f * h.Age));
                _coin.Add(p, Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(90f, 0f, 0f), _cfg.headCoin * pop);
                if (!Seen(p)) continue;
                float face = Mathf.Abs(Mathf.Cos(turn * Mathf.Deg2Rad));
                _light.Dot(p, _cfg.headCoin * 1.4f, _shine, 0.16f * h.Size * _cfg.glints);
                _light.Star(p, _cfg.headCoin * 1.7f, _shine, 0.6f * Mathf.Pow(face, 24f) * h.Size * _cfg.glints);
            }
        }

        // ── the cubes ─────────────────────────────────────────────────────

        /// <summary>One cube: into the gold on his vault, or with a <paramref name="soldier"/>, who stands at
        /// <paramref name="there"/>, out of it to him.</summary>
        private void Send(GuildmasterHero hero, Entity soldier, Vector3 there, Vector3 from, float after)
        {
            if (_cubes.Count >= MostCubes) return;
            bool out_ = soldier != Entity.Null;
            Vector3 to = out_ ? there : hero.Gold, aside = Random.insideUnitSphere;
            aside.y = 0f;
            // Out of the vault it leaves by the door behind him, and up; out of the dead it springs straight up.
            Vector3 bend = out_ ? Vector3.Lerp(from, to, 0.25f) - hero.transform.forward * 1.2f + Vector3.up * _cfg.cubeArc * 1.4f : Vector3.Lerp(from, to, 0.2f) + Vector3.up * (_cfg.cubeArc * 1.5f);
            _cubes.Add(new Cube
            {
                Hero = hero, Soldier = soldier, Last = there, From = from + aside * 0.25f, Bend = bend + aside * 0.9f, Axis = Random.onUnitSphere, Spin = Random.Range(300f, 700f),
                Age = -after, Seconds = _cfg.cubeSeconds * Random.Range(0.9f, 1.15f), Size = _cfg.cubeSize * Random.Range(0.8f, 1.25f),
            });
        }

        private void Cubes(float dt)
        {
            for (int i = _cubes.Count - 1; i >= 0; i--)
            {
                var c = _cubes[i];
                c.Age += dt;
                bool lost = c.Hero == null;
                if (c.Soldier != Entity.Null && VfxSpawn.TryVisibleView(c.Soldier, out var view)) c.Last = view.transform.position;
                Vector3 to = lost ? c.From : c.Soldier != Entity.Null ? c.Last + Vector3.up * 1.2f : c.Hero.Gold;
                if (lost || c.Age >= c.Seconds)
                {
                    if (!lost) Flash(to, 0.85f, _shine, 0.85f, 0.28f);
                    _cubes[i] = _cubes[_cubes.Count - 1];
                    _cubes.RemoveAt(_cubes.Count - 1);
                    continue;
                }
                _cubes[i] = c;
                if (c.Age < 0f) continue;
                float k = c.Age / c.Seconds, e = 0.45f * k + 0.55f * k * k;                                            // it starts slowly and is drawn in
                Vector3 p = Vector3.Lerp(Vector3.Lerp(c.From, c.Bend, e), Vector3.Lerp(c.Bend, to, e), e);
                float size = c.Size * Smooth(0f, 0.14f, k) * (1f - 0.55f * Smooth(0.85f, 1f, k));
                _cube.Add(p, Quaternion.AngleAxis(c.Spin * c.Age, c.Axis), size);
                if (!Seen(p)) continue;
                _light.Dot(p, 2.6f * size, _shine, 0.45f * _cfg.glints);
                Vector3 back = Vector3.Lerp(Vector3.Lerp(c.From, c.Bend, e - 0.07f), Vector3.Lerp(c.Bend, to, e - 0.07f), e - 0.07f);
                if (k > 0.1f) _light.Line(p, back, 0.45f * size, _shine, 0.5f * _cfg.glints);
            }
        }

        // ── light ─────────────────────────────────────────────────────────

        private void Flash(Vector3 at, float r, Vector3 colour, float k, float life)
        {
            if (_flares.Count < MostFlares) _flares.Add(new Flare { At = at, R = r, Colour = colour, K = k, Life = life, Turn = Random.Range(0f, 3f) });
        }

        private void RunOut(Vector3 at, float from, float to, Vector3 colour, float k, float life)
        {
            if (to > from) _rings.Add(new Ring { At = at, From = from, To = to, Colour = colour, K = k, Life = life });
        }

        private static Vector3 Round(Vector3 at, float r, float turn) => Grounded(at + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * r) + Vector3.up * 0.14f;

        private void Lights(float dt)
        {
            for (int i = _flares.Count - 1; i >= 0; i--)
            {
                var f = _flares[i];
                f.T += dt;
                if (f.T >= f.Life) { _flares.RemoveAt(i); continue; }
                _flares[i] = f;
                if (!Seen(f.At)) continue;
                float k = f.T / f.Life, on = f.K * (1f - k) * (1f - k) * _cfg.glints;
                _light.Dot(f.At, f.R * (0.5f + 0.5f * k), f.Colour, 0.8f * on);
                _light.Star(f.At, f.R * (0.7f + 0.6f * k), f.Colour, on, f.Turn);
            }
            for (int i = _rings.Count - 1; i >= 0; i--)
            {
                var r = _rings[i];
                r.T += dt;
                if (r.T >= r.Life) { _rings.RemoveAt(i); continue; }
                _rings[i] = r;
                float k = r.T / r.Life, wide = Mathf.Lerp(r.From, r.To, 1f - (1f - k) * (1f - k)), on = r.K * (1f - k * k) * _cfg.rings;
                // A line that lies on hill and stair alike, and a breath of light on the ground under it. The sheet draws its ring at .84 of its own size.
                _light.Ring(r.At, wide / 0.84f, 0.02f, r.Colour, 0.16f * on);
                int pieces = Mathf.Clamp(Mathf.CeilToInt(2f * Mathf.PI * wide / Piece), 12, 130);
                Vector3 last = Round(r.At, wide, 0f);
                for (int j = 1; j <= pieces; j++)
                {
                    Vector3 next = Round(r.At, wide, 2f * Mathf.PI * j / pieces);
                    if (Seen(next)) _light.Line(last, next, Rim, r.Colour, on);
                    last = next;
                }
            }
        }
    }
}
