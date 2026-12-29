// UnitSkillVfx.Moments.cs
// What happens once and is over: a wave, a flash, the sweep of a blade, the blast
// of an engine's shot; the circles on the ground; and the arrows of a shower that
// only fall to be seen (those that hit are the simulation's). The others of the
// class: UnitSkillVfx.cs.

using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using TheWaningBorder.Abilities;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    public partial class UnitSkillVfx
    {
        // ─── Waves, flashes, the blade ────────────────────────────────────

        private struct Moment
        {
            public SkillShape Shape;
            public Entity On;               // it goes with this one
            public Vector3 At;              // from there: in the world, or from its feet
            public Quaternion Way;
            public Vector3 From, To;        // how large it is as it begins, and as it ends
            public Vector3 Thrown;          // metres a second, as it begins; it falls then. Zero: it stays
            public float Age, Seconds, Strength, Own;
        }

        private readonly List<Moment> _moments = new List<Moment>();
        private int _made;

        /// <summary>A ring that runs out over the ground.</summary>
        private void Wave(float3 at, float reach, float strength, float after = 0f, float higher = 1f)
        {
            var cfg = SkillLight.Cfg;
            float seconds = cfg.waveSeconds * Mathf.Lerp(0.7f, 1.5f, Mathf.InverseLerp(1f, 15f, reach));
            _moments.Add(new Moment
            {
                Shape = SkillShape.Wave, At = (Vector3)at, Way = Quaternion.Euler(0f, 137f * _made, 0f), Age = -after, Seconds = seconds, Strength = strength, Own = Part(_made++),
                From = new Vector3(reach * 0.12f, cfg.waveHeight * higher, reach * 0.12f), To = new Vector3(reach, cfg.waveHeight * higher * 0.35f, reach),
            });
        }

        /// <summary>Something that breaks out along <paramref name="way"/>.</summary>
        private void Burst(SkillShape shape, Vector3 at, Vector3 way, float size, float seconds, float strength)
        {
            var turned = way.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.95f ? Vector3.forward : Vector3.up) : Quaternion.identity;
            _moments.Add(new Moment
            {
                Shape = shape, At = at, Way = turned * Quaternion.Euler(0f, 0f, 77f * _made), Seconds = seconds, Strength = strength, Own = Part(_made++),
                From = Vector3.one * (size * 0.45f), To = Vector3.one * size,
            });
        }

        /// <summary>The needles of a Cannon's shrapnel. They stay level: they are not turned about their own way as a burst is.</summary>
        private void Fan(Vector3 at, Vector3 way, float reach, float seconds, float strength)
            => _moments.Add(new Moment
            {
                Shape = SkillShape.Fan, At = at, Way = Quaternion.LookRotation(way, Vector3.up), Seconds = seconds, Strength = strength, Own = Part(_made++),
                From = Vector3.one * (reach * 0.35f), To = Vector3.one * reach,
            });

        /// <summary>The blade of a reckless blow, as far as it reaches.</summary>
        private void Sweep(UnitSkillVfxConfig cfg, Entity on, float3 at, quaternion rotation, float reach)
        {
            _moments.Add(new Moment
            {
                Shape = SkillShape.Sweep, On = on, At = (on == Entity.Null ? (Vector3)at : Vector3.zero) + Vector3.up * cfg.sweepHeight, Way = (Quaternion)rotation * Quaternion.Euler(0f, -100f, 0f),
                Seconds = cfg.sweepSeconds, Strength = 1f, Own = Part(_made++), From = Vector3.one * reach, To = Vector3.one * reach,
            });
            Wave(at, reach * 1.1f, 0.55f, cfg.sweepSeconds * 0.35f, 0.6f);
        }

        /// <summary>An engine's shot has burst: light out to where it hurts, and splinters of it.</summary>
        private void Blast(in UnitSkillVfxConfig.Blast look, Vector3 at, float reach, float strong)
        {
            float wide = Mathf.Max(look.least, reach);
            Burst(SkillShape.Flash, at, Vector3.up, wide * look.flash, look.seconds, strong);
            Burst(SkillShape.Orb, at, Vector3.up, wide * look.orb, look.seconds, strong);
            // What it does to the ground, unless it was a wall or a roof that it hit.
            var floor = new Vector3(at.x, TerrainUtility.GetHeight(at.x, at.z), at.z);
            if (at.y - floor.y < 2f)
            {
                Wave(floor, wide, strong, 0f, look.wave);
                Wave(floor, wide * 0.8f, strong * 0.6f, look.second, look.wave * 0.5f);
                var mark = Circle(look.mark, floor, wide * 2f, Entity.Null);
                if (mark != null) mark.Fills = look.fills;
            }
            else Burst(SkillShape.Ring, at, Vector3.up, wide, look.seconds, strong);
            Splinters(look, look.splinters, at, Vector3.up, strong);
        }

        /// <summary>Splinters of light, thrown out <paramref name="way"/> and falling.</summary>
        private void Splinters(in UnitSkillVfxConfig.Blast look, int many, Vector3 at, Vector3 way, float strong)
        {
            var turned = Quaternion.LookRotation(way, Mathf.Abs(way.y) > 0.95f ? Vector3.forward : Vector3.up);
            for (int i = 0; i < many; i++)
            {
                float round = 137.5f * _made, open = Mathf.Lerp(18f, 72f, Part(_made * 3 + 1)), fast = look.thrown * Mathf.Lerp(0.55f, 1f, Part(_made * 5 + 2));
                Vector3 thrown = turned * (Quaternion.Euler(0f, 0f, round) * (Quaternion.Euler(0f, open, 0f) * Vector3.forward)) * fast;
                _moments.Add(new Moment
                {
                    Shape = SkillShape.Glow, At = at, Thrown = thrown, Way = Quaternion.identity, Strength = strong, Own = Part(_made++),
                    Seconds = Mathf.Max(0.25f, 2f * thrown.y / Pull + 0.1f), From = look.splinter, To = look.splinter * 0.4f,
                });
            }
        }

        private const float Pull = 14f;         // metres a second, every second: more than a stone's, they are to be gone soon

        private void Moments(float dt)
        {
            for (int i = _moments.Count - 1; i >= 0; i--)
            {
                var m = _moments[i];
                m.Age += dt;
                if (m.Age >= m.Seconds)
                {
                    _moments[i] = _moments[_moments.Count - 1];
                    _moments.RemoveAt(_moments.Count - 1);
                    continue;
                }
                _moments[i] = m;
                if (m.Age < 0f) continue;
                Vector3 at = m.At;
                if (m.On != Entity.Null)
                {
                    if (!Feet(m.On, out var feet)) continue;
                    at += feet;
                }
                float k = m.Age / m.Seconds, grown = 1f - (1f - k) * (1f - k) * (1f - k);
                if (m.Thrown != Vector3.zero)
                {
                    at += m.Thrown * m.Age + Vector3.down * (0.5f * Pull * m.Age * m.Age);
                    SkillLight.Add(m.Shape, Matrix4x4.TRS(at, Quaternion.LookRotation(m.Thrown + Vector3.down * (Pull * m.Age)), Vector3.Lerp(m.From, m.To, k)), 0f, m.Strength * (1f - k * k), m.Own);
                    continue;
                }
                SkillLight.Add(m.Shape, Matrix4x4.TRS(at, m.Way, Vector3.Lerp(m.From, m.To, grown)), k, m.Strength * (m.Shape == SkillShape.Orb || m.Shape == SkillShape.Ring ? (1f - k) * (1f - k) : 1f), m.Own);
            }
        }

        private static bool Feet(Entity unit, out Vector3 at)
        {
            at = default;
            var views = EntityViewManager.Instance;
            if (views == null || !views.TryGetView(unit, out var view) || view == null || !view.activeInHierarchy) return false;
            at = view.transform.position;
            return true;
        }

        // ─── Circles on the ground ────────────────────────────────────────

        private sealed class Round
        {
            public DecalProjector Decal;
            public Entity On;
            public Vector3 At;
            public UnitSkillVfxConfig.Circle Look;
            public float Size, Age, Fills, Left;        // seconds it takes to fill; seconds it is still there
            public bool Kept;                           // as long as somebody goes on asking for it
            public int Asked;
        }

        private const float ComesIn = 0.18f, GoesIn = 0.40f, DrawnIn = 0.45f, Deep = 24f;

        private readonly List<Round> _circles = new List<Round>();
        private readonly Dictionary<(Entity, int), Round> _under = new Dictionary<(Entity, int), Round>();
        private readonly Stack<Round> _spareCircles = new Stack<Round>();
        private Transform _ground;

        /// <summary>A circle that has its time.</summary>
        private Round Circle(in UnitSkillVfxConfig.Circle look, float3 at, float size, Entity on)
        {
            var cfg = SkillLight.Cfg;
            if (_circles.Count >= cfg.circles || cfg.ground == null) return null;
            var r = _spareCircles.Count > 0 ? _spareCircles.Pop() : new Round();
            if (r.Decal == null)
            {
                if (_ground == null)
                {
                    var root = new GameObject("Unit Skill Circles");
                    Object.DontDestroyOnLoad(root);
                    _ground = root.transform;
                }
                var go = new GameObject("Circle");
                go.transform.SetParent(_ground, false);
                r.Decal = go.AddComponent<DecalProjector>();
                r.Decal.material = cfg.ground;
                r.Decal.renderingLayerMask = GroundDecals.TerrainDecalLayerBit;
                r.Decal.pivot = Vector3.zero;
            }
            GroundDecals.EnsureTerrainReceives();
            r.On = on; r.At = at; r.Look = look; r.Size = size; r.Age = 0f; r.Fills = 0f; r.Left = look.seconds; r.Kept = false;
            r.Decal.size = new Vector3(size, size, Deep);
            r.Decal.transform.SetPositionAndRotation(r.At, Quaternion.Euler(90f, 0f, 0f));
            r.Decal.fadeFactor = 0f;
            r.Decal.gameObject.SetActive(true);
            _circles.Add(r);
            return r;
        }

        /// <summary>A circle under somebody, as long as this is asked for at every look.</summary>
        private void Under(in UnitSkillVfxConfig.Circle look, Entity unit, float size)
        {
            if (!_under.TryGetValue((unit, look.drawing), out var r))
            {
                if (!Feet(unit, out var feet)) return;
                r = Circle(look, feet, size, unit);
                if (r == null) return;
                r.Kept = true;
                _under[(unit, look.drawing)] = r;
            }
            r.Asked = _round;
        }

        private void Circles(float dt)
        {
            for (int i = _circles.Count - 1; i >= 0; i--)
            {
                var r = _circles[i];
                r.Age += dt;
                if (r.Kept && r.Asked >= _round) r.Left = GoesIn;
                else r.Left -= dt;
                if (r.Left <= 0f)
                {
                    if (r.Kept) _under.Remove((r.On, r.Look.drawing));
                    r.Decal.gameObject.SetActive(false);
                    _spareCircles.Push(r);
                    _circles.RemoveAt(i);
                    continue;
                }
                bool seen = true;
                if (r.On != Entity.Null)
                {
                    seen = Feet(r.On, out var feet);
                    if (seen && (feet - r.At).sqrMagnitude > 1e-4f) { r.At = feet; r.Decal.transform.position = feet; }
                }
                r.Decal.fadeFactor = seen ? r.Look.strength * Mathf.Clamp01(r.Age / ComesIn) * Mathf.Clamp01(r.Left / GoesIn) : 0f;
                // Which drawing, how it is turned; how much of it is filled, and drawn (TWBSkillGround.shader).
                r.Decal.uvScale = new Vector2(r.Look.drawing, r.Age * r.Look.turns * Mathf.Deg2Rad);
                r.Decal.uvBias = new Vector2(r.Fills > 0f ? Mathf.Clamp01(r.Age / r.Fills) * Mathf.Clamp01((r.Fills + 0.5f - r.Age) / 0.5f) : 0f, Mathf.Clamp01(r.Age / DrawnIn));
            }
        }

        private void DropCircles()
        {
            if (_ground != null) Object.Destroy(_ground.gameObject);
            _circles.Clear();
            _spareCircles.Clear();
            _under.Clear();
        }

        // ─── The shower ───────────────────────────────────────────────────

        private sealed class Falling
        {
            public float Age, Falls;            // seconds an arrow falls
            public Vector3 Way;                 // the way it falls, as long as it is in all
            public Vector3[] Lands;
            public float[] When;
            public int Many, Next;              // the first that still falls
        }

        private readonly List<Falling> _showers = new List<Falling>();

        /// <summary>An archer has announced one: the circle fills until the first arrows come down.</summary>
        private void Rain(UnitSkillVfxConfig cfg, in ArrowShowerState shower, float3 from)
        {
            Vector3 center = shower.Center;
            // Several archers often choose the same men: what falls there is shared, and there is one circle.
            int beside = 0;
            for (int i = 0; i < _showers.Count; i++) if ((_showers[i].Lands[0] - center).sqrMagnitude < shower.Radius * shower.Radius * 4f) beside++;
            float warned = shower.ArrowsLeft == shower.Arrows ? Mathf.Clamp(shower.TelegraphSeconds - shower.NextIn, 0f, shower.TelegraphSeconds) : shower.TelegraphSeconds;
            if (beside < 2)
            {
                var r = Circle(cfg.shower, shower.Center, shower.Radius * 2f, Entity.Null);
                if (r != null) { r.Age = warned; r.Fills = shower.TelegraphSeconds; r.Left = shower.TelegraphSeconds - warned + shower.Seconds + GoesIn; }
            }
            Vector3 lean = center - (Vector3)from;
            lean.y = 0f;
            var fall = new Falling { Age = warned, Many = Mathf.Max(6, cfg.showerArrows / (1 + beside)) };
            fall.Way = lean.normalized * cfg.showerLean + Vector3.down * cfg.showerHeight;
            fall.Falls = fall.Way.magnitude / Mathf.Max(1f, cfg.showerSpeed);
            fall.Lands = new Vector3[fall.Many];
            fall.When = new float[fall.Many];
            int step = fall.Many % 37 == 0 ? 1 : 37;        // no divisor of how many there are: each has a place of its own
            for (int i = 0; i < fall.Many; i++)
            {
                float far = shower.Radius * 0.95f * Mathf.Sqrt((i + 0.5f) / fall.Many * 0.98f + 0.01f), round = (i * 2.399963f + _made) % 6.2831853f;
                // They come in gusts, not one by one.
                int order = (i * step + 11) % fall.Many;
                Vector3 at = center + new Vector3(Mathf.Cos(round) * far, 0f, Mathf.Sin(round) * far);
                at.y = TerrainUtility.GetHeight(at.x, at.z);
                fall.Lands[order] = at;
            }
            for (int i = 0; i < fall.Many; i++)
            {
                float k = (i + 0.7f * Part(i + _made)) / fall.Many * 5f;
                fall.When[i] = shower.TelegraphSeconds + shower.Seconds * (Mathf.Floor(k) + Mathf.Pow(k - Mathf.Floor(k), 1.6f)) / 5f;
            }
            _made++;
            _showers.Add(fall);
        }

        private void Showers(UnitSkillVfxConfig cfg, float dt)
        {
            for (int s = _showers.Count - 1; s >= 0; s--)
            {
                var fall = _showers[s];
                float before = fall.Age;
                fall.Age += dt;
                var turn = Quaternion.LookRotation(fall.Way);
                var point = fall.Way.normalized;
                for (int i = fall.Next; i < fall.Many; i++)
                {
                    float left = fall.When[i] - fall.Age;
                    if (left > fall.Falls) break;                       // the later ones come later
                    if (left > 0f)
                    {
                        Vector3 at = fall.Lands[i] - fall.Way * (left / fall.Falls) - point * 0.6f;
                        SkillLight.Add(SkillShape.Arrow, Matrix4x4.TRS(at, turn, Vector3.one), 0f, 1f, 0f);
                        SkillLight.Add(SkillShape.Glow, Matrix4x4.TRS(at - point * 0.7f, turn, new Vector3(1.2f, 1.2f, 2.6f)), 0f, 1f, Part(i));
                        continue;
                    }
                    if (fall.When[i] > before)
                    {
                        Burst(SkillShape.Flash, fall.Lands[i], Vector3.up, cfg.bowFlash, cfg.flashSeconds, 0.9f);
                        if (i % 3 == 0) Wave(fall.Lands[i], 0.9f, 0.6f, 0f, 0.4f);
                    }
                    // It stands in the ground a while, and its light goes out.
                    float stood = -left / Mathf.Max(0.05f, cfg.showerStands);
                    if (stood >= 1f) { if (i == fall.Next) fall.Next++; continue; }
                    var stands = Matrix4x4.TRS(fall.Lands[i] - point * (0.32f - 0.7f * Mathf.Max(0f, stood - 0.8f) * 5f), turn, Vector3.one);
                    SkillLight.Add(SkillShape.Arrow, stands, 0f, 1f, 0f);
                    SkillLight.Add(SkillShape.Glow, stands, 0f, 0.8f * (1f - stood) * (1f - stood), Part(i));
                }
                if (fall.Next >= fall.Many) _showers.RemoveAt(s);
            }
        }
    }
}
