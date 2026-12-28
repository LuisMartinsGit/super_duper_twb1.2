// CurseAir.cs
// What the curse's creatures throw up and leave behind (docs/Design/Art_Direction.md § 6.13):
// splinters that fly and fall, crystals that shoot out of the ground and sink back, streaks,
// flashes, rings, dust. Nothing here is an object: the crystals are drawn instanced, the light
// is CurseLights'.
//
// Presentation only.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    internal sealed class CurseAir
    {
        /// <summary>Many copies of one mesh, each with its own light.</summary>
        private sealed class Flock
        {
            private const int PerCall = 200;
            private static readonly int OwnId = Shader.PropertyToID("_Own");

            private readonly Mesh _mesh;
            private readonly Matrix4x4[] _at = new Matrix4x4[PerCall];
            private readonly Vector4[] _own = new Vector4[PerCall];
            private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
            private RenderParams _params;
            private int _many;

            public Flock(Mesh mesh, Material material, bool shadows)
            {
                _mesh = mesh != null && material != null ? mesh : null;
                if (_mesh != null)
                    _params = new RenderParams(material)
                    {
                        worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f), receiveShadows = true, matProps = _block,
                        shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                    };
            }

            public void Add(in Matrix4x4 at, Vector4 own)
            {
                if (_mesh == null) return;
                if (_many == PerCall) Draw();
                _at[_many] = at;
                _own[_many++] = own;
            }

            public void Draw()
            {
                if (_many == 0) return;
                _block.SetVectorArray(OwnId, _own);
                _params.camera = TheWaningBorder.Core.PresentationState.GameplayCamera;
                Graphics.RenderMeshInstanced(_params, _mesh, 0, _at, _many);
                _many = 0;
            }
        }

        private struct Burst
        {
            public Vector3 At;
            public float Yaw, Size, T, Stay;
        }

        private struct Chip
        {
            public Vector3 At, Way, Axis;
            public Quaternion Turn;
            public float Spin, Size, T, Stay, Floor;
        }

        private struct Streak
        {
            public Vector3 A, B, Colour;
            public float Wide, K, T, Life;
        }

        private struct Flare
        {
            public Vector3 At, Colour;
            public float R, K, T, Turn;
            public bool Star;
        }

        private struct Puff
        {
            public Vector3 At, Way;
            public float R, K, T, Life;
        }

        private struct Circle
        {
            public Vector3 At, Colour;
            public float R, T, Life;
        }

        private const int MostBursts = 220, MostChips = 600, MostStreaks = 1200, MostFlares = 220, MostPuffs = 360, MostCircles = 60;

        public readonly CurseLights Lights;
        public readonly Vector3 Ice, Violet, Pale;

        private readonly CurseCreaturesConfig _cfg;
        private readonly Vector3 _dust;
        private readonly Flock _darts, _orbs, _rings, _bursts, _chips;
        private readonly List<Burst> _burst = new List<Burst>();
        private readonly List<Chip> _chip = new List<Chip>();
        private readonly List<Streak> _streak = new List<Streak>();
        private readonly List<Flare> _flare = new List<Flare>();
        private readonly List<Puff> _puff = new List<Puff>();
        private readonly List<Circle> _circle = new List<Circle>();

        public CurseAir(CurseCreaturesConfig cfg)
        {
            _cfg = cfg;
            Lights = new CurseLights(cfg.light, cfg.ground);
            Ice = Linear(cfg.ice);
            Violet = Linear(cfg.violet);
            Pale = Linear(cfg.pale);
            _dust = Linear(cfg.dust);
            _darts = new Flock(cfg.dart, cfg.dartPaint, false);
            _orbs = new Flock(cfg.orb, cfg.greatPaint, false);
            _rings = new Flock(cfg.ring, cfg.greatPaint, false);
            _bursts = new Flock(cfg.burst, cfg.burstPaint, true);
            _chips = new Flock(cfg.chip, cfg.chipPaint, false);
        }

        private static Vector3 Linear(Color c)
        {
            c = c.linear;
            return new Vector3(c.r, c.g, c.b);
        }

        public static float Ramp(float a, float b, float x)
        {
            x = Mathf.Clamp01((x - a) / (b - a));
            return x * x * (3f - 2f * x);
        }

        public static Vector3 Grounded(Vector3 p) => new Vector3(p.x, TerrainUtility.GetSurfaceHeight(p.x, p.z, p.y), p.z);

        // ─── What others ask for ──────────────────────────────────────────

        public void Dart(Vector3 at, Vector3 way, float size) => _darts.Add(Matrix4x4.TRS(at, Quaternion.LookRotation(way), Vector3.one * size), new Vector4(0f, 1f, 1f, 0f));

        /// <summary>The ball and the broken ring that turns about it, <paramref name="t"/> seconds on.</summary>
        public void Ball(Vector3 at, float size, float t, float spin, float charge)
        {
            var own = new Vector4(0f, charge, 1f, 0f);
            _orbs.Add(Matrix4x4.TRS(at, Quaternion.Euler(t * 97f, t * 132f, 0f), Vector3.one * size), own);
            _rings.Add(Matrix4x4.TRS(at, Quaternion.Euler(t * 120f + spin * 57f, t * 400f, 28f), Vector3.one * size), own);
        }

        public void Leave(Vector3 a, Vector3 b, float wide, Vector3 colour, float k, float life)
        {
            if (_streak.Count < MostStreaks) _streak.Add(new Streak { A = a, B = b, Wide = wide, Colour = colour, K = k, Life = life });
        }

        public void Flash(Vector3 at, float r, Vector3 colour, float k, bool star = false)
        {
            if (_flare.Count < MostFlares) _flare.Add(new Flare { At = at, R = r, Colour = colour, K = k, Star = star, Turn = Random.Range(0f, 3f) });
        }

        public void RunOut(Vector3 at, float r, Vector3 colour, float life = 0.5f)
        {
            if (_circle.Count < MostCircles) _circle.Add(new Circle { At = at, R = r, Colour = colour, Life = life });
        }

        public void Dust(Vector3 at, float r, float k, float life, Vector3? way = null)
        {
            if (_cfg.dusty > 0f && _puff.Count < MostPuffs)
                _puff.Add(new Puff { At = at, R = r, K = k * _cfg.dusty, Life = life, Way = way ?? new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.1f, 0.5f), Random.Range(-0.4f, 0.4f)) });
        }

        /// <summary>A foot comes down.</summary>
        public void Tread(Vector3 at, float k)
        {
            at = Grounded(at);
            for (int i = 0; i < 3; i++) Dust(at + new Vector3(Random.Range(-0.3f, 0.3f), 0.12f, Random.Range(-0.3f, 0.3f)), Random.Range(0.35f, 0.6f), 0.44f * k, Random.Range(0.6f, 0.9f));
        }

        /// <summary>Crystals shoot out of the ground there, stand for a moment and sink back.</summary>
        public void Grow(Vector3 at, float size, float wait = 0f)
        {
            if (_burst.Count < MostBursts) _burst.Add(new Burst { At = Grounded(at), Size = size, T = -wait, Yaw = Random.Range(0f, 360f), Stay = Random.Range(1.1f, 1.6f) });
        }

        public void Splinters(Vector3 at, int many, float size, float up, float wide)
        {
            float floor = TerrainUtility.GetSurfaceHeight(at.x, at.z, at.y);
            for (int i = 0; i < many && _chip.Count < MostChips; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), r = Random.value, out_ = wide * (0.35f + r);
                _chip.Add(new Chip
                {
                    At = at, Way = new Vector3(Mathf.Cos(a) * out_, up * Random.Range(0.45f, 1.2f), Mathf.Sin(a) * out_), Turn = Random.rotationUniform, Axis = Random.onUnitSphere,
                    Spin = (9f + 9f * r) * Mathf.Rad2Deg, Size = size * Random.Range(0.45f, 1.35f), Stay = Random.Range(1f, 1.9f), Floor = floor,
                });
            }
        }

        // ─── What happens to them ─────────────────────────────────────────

        /// <summary>One of them comes apart.</summary>
        public void Shatter(Vector3 at, float big)
        {
            var colour = big > 1.5f ? Violet : Ice;
            Flash(at, 1.6f * big + 0.5f, colour, 1.1f, true);
            Splinters(at, Mathf.RoundToInt(12f + 22f * big), 0.7f + 0.55f * big, 4f + 2f * big, 2.5f + 1.8f * big);
            RunOut(at, 1.6f + 2.4f * big, colour);
            var low = Grounded(at);
            for (int i = 0; i < 5f * big; i++) Dust(low + new Vector3(Random.Range(-1f, 1f) * big, 0.3f, Random.Range(-1f, 1f) * big), 0.5f + 0.5f * big, 0.5f, 1.2f);
        }

        /// <summary>One of them breaks out of the ground.</summary>
        public void Hatch(Vector3 at, float big)
        {
            int n = Mathf.RoundToInt(4f + 4f * big);
            Flash(at + Vector3.up * 0.2f, 1.2f + big, Ice, 0.8f);
            for (int i = 0; i < n; i++)
            {
                float a = (float)i / n * Mathf.PI * 2f + Random.Range(0f, 0.4f), r = (0.45f + 0.75f * big) * Random.Range(0.85f, 1.2f);
                var p = at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                Grow(p, (0.38f + 0.32f * big) * Random.Range(0.7f, 1.2f), i * 0.02f);
                Dust(p + Vector3.up * 0.1f, 0.3f + 0.45f * big, 0.5f, 1.1f);
            }
            Splinters(at + Vector3.up * 0.1f, Mathf.RoundToInt(8f + 10f * big), 0.5f + 0.5f * big, 4f + 1.5f * big, 1.5f + big);
        }

        /// <summary>A dart has arrived; <paramref name="strong"/>: the shot of a whole group.</summary>
        public void DartLands(Vector3 at, bool strong)
        {
            Flash(at + Vector3.up * 0.2f, strong ? 2.0f : 0.8f, strong ? Pale : Ice, strong ? 1.3f : 1.1f, true);
            float high = at.y - TerrainUtility.GetSurfaceHeight(at.x, at.z, at.y);
            if (high < 1.6f) Grow(at, strong ? 1.5f : Random.Range(0.55f, 0.75f));
            Splinters(at, strong ? 20 : 7, strong ? 1.1f : 0.75f, strong ? 7f : 5f, strong ? 5f : 3f);
            if (!strong) return;
            RunOut(at, 2.6f, Ice, 0.45f);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + Random.Range(0f, 0.5f);
                Grow(at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(0.8f, 1.3f), Random.Range(0.6f, 0.9f), 0.04f);
            }
        }

        /// <summary>The Godsplinter's ball bursts, as wide as it strikes.</summary>
        public void BallLands(Vector3 at, float blast)
        {
            Flash(at, 5f, Violet, 1.3f, true);
            RunOut(at, blast * 1.25f, Violet, 0.55f);
            RunOut(at, blast * 0.8f, Ice, 0.4f);
            Grow(at, 2.5f);
            for (int j = 0; j < 17; j++)
            {
                float a = j * 2.4f + Random.Range(0f, 0.5f), r = blast * (0.28f + 0.70f * Mathf.Sqrt((j + 0.5f) / 17f));
                Grow(at + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), 1.9f - 1.0f * r / blast + Random.Range(0f, 0.3f), 0.03f + r * 0.024f);
            }
            Splinters(at + Vector3.up * 0.6f, 44, 1.9f, 10f, 7.5f);
            var low = Grounded(at);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Dust(low + out_ * 1.5f + Vector3.up * 0.4f, Random.Range(1.1f, 1.8f), 0.55f, Random.Range(1.1f, 1.6f), out_ * 3.5f + Vector3.up * Random.Range(0.5f, 1.3f));
            }
        }

        /// <summary>The horn goes into the wall; then its whole weight comes down.</summary>
        public void Rams(Vector3 at, bool weight)
        {
            Flash(at, weight ? 3f : 2.4f, Ice, 1.1f, true);
            Splinters(at, weight ? 26 : 18, 1.4f, weight ? 7f : 9f, weight ? 6.5f : 4f);
            if (!weight) return;
            RunOut(at, 5.5f, Ice);
            Grow(at, 1.6f);
            for (int j = 0; j < 11; j++)
            {
                float a = j / 11f * Mathf.PI * 2f + Random.Range(0f, 0.3f), r = 1.6f + j % 2 * 1.4f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Grow(at + out_ * r, 1.3f - 0.35f * (j % 2) + Random.Range(0f, 0.3f), 0.02f + r * 0.03f);
                Dust(Grounded(at + out_ * r) + Vector3.up * 0.3f, Random.Range(0.8f, 1.3f), 0.5f, 1.2f, out_ * 3f + Vector3.up * 0.6f);
            }
        }

        /// <summary>Where the Godsplinter is about to pass, as wide as it strikes; <paramref name="t"/>: from 0 to 1, when it goes.</summary>
        public void Lane(Vector3 from, Vector3 to, float wide, float t)
        {
            var way = new Vector3(to.x - from.x, 0f, to.z - from.z);
            float far = way.magnitude;
            if (far < 1f) return;
            way /= far;
            var side = new Vector3(way.z, 0f, -way.x) * wide;
            const float piece = 1.2f;
            float k = Ramp(0f, 0.2f, t), head = far * Ramp(0.05f, 0.6f, t), runs = Time.time * (7f + 9f * t);
            for (float d = 1.4f; d < head; d += piece)
            {
                float on = k * (0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(d * 1.1f - runs), 2f)), end = Mathf.Min(d + piece * 0.7f, far);
                Vector3 a = from + way * d, b = from + way * end, up = Vector3.up * 0.14f;
                Lights.Line(Grounded(a + side) + up, Grounded(b + side) + up, 0.075f, Violet, 1.2f * on);
                Lights.Line(Grounded(a - side) + up, Grounded(b - side) + up, 0.075f, Violet, 1.2f * on);
                Lights.Floor(Grounded(a), wide * 1.1f, Violet, 0.30f * on);
            }
            Lights.Ring(Grounded(to), wide * (1.9f - 0.9f * t), 0.07f, Ice, k * (0.35f + 0.65f * t));
        }

        /// <summary>It lets go of the ground.</summary>
        public void TakesOff(Vector3 at, Vector3 way)
        {
            Flash(at + Vector3.up * 1.6f, 3.4f, Ice, 0.8f);
            RunOut(at, 5.5f, Ice, 0.45f);
            Splinters(at + Vector3.up * 0.4f, 14, 1.0f, 5f, 4f);
            var low = Grounded(at);
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) - way * 0.6f;
                Dust(low + out_ * 1.6f + Vector3.up * 0.3f, Random.Range(0.8f, 1.4f), 0.55f, Random.Range(0.7f, 1.1f), out_ * 5f + Vector3.up * Random.Range(0.4f, 1.2f));
            }
        }

        /// <summary>Close over the ground and fast: what lies there is blown aside. Every frame of its flight.</summary>
        public void Rush(Vector3 at, Vector3 way)
        {
            var low = Grounded(at) + Vector3.up * 0.25f;
            for (int i = -1; i <= 1; i += 2)
            {
                var side = new Vector3(way.z, 0f, -way.x) * i;
                Dust(low + side * Random.Range(0.4f, 1.4f) - way * Random.Range(0f, 1.2f), Random.Range(0.6f, 1.1f), 0.5f, Random.Range(0.6f, 1.0f), side * Random.Range(2f, 4f) + Vector3.up * Random.Range(0.4f, 1.2f));
            }
        }

        /// <summary>The Godsplinter goes into a wall with all it is.</summary>
        public void Smash(Vector3 at, Vector3 way)
        {
            Flash(at, 6.5f, Violet, 1.5f, true);
            Flash(at, 3.4f, Pale, 1.4f, true);
            RunOut(at, 9f, Violet, 0.65f);
            RunOut(at, 6f, Ice, 0.45f);
            Splinters(at, 70, 2.1f, 11f, 8f);
            Splinters(at + Vector3.up, 40, 1.1f, 8f, 11f);
            var low = Grounded(at - way * 2f);
            for (int j = 0; j < 13; j++)
            {
                float a = j * 2.4f + Random.Range(0f, 0.5f), r = 1.2f + 3.2f * Mathf.Sqrt((j + 0.5f) / 13f);
                Grow(low + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), 1.8f - 0.25f * r + Random.Range(0f, 0.3f), 0.02f + r * 0.02f);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Dust(low + out_ * 1.5f + Vector3.up * 0.5f, Random.Range(1.2f, 2.1f), 0.6f, Random.Range(1.2f, 1.9f), out_ * 4.5f + Vector3.up * Random.Range(0.6f, 1.8f));
            }
        }

        /// <summary>A thin broken circle of light about a point, one of several (<paramref name="i"/>) that lie each their own way.</summary>
        public void Arc(Vector3 at, float r, float turn, int i, Vector3 colour, float k, float wide)
        {
            const int n = 15;
            float tilt = i * 1.1f + 0.4f;
            Vector3 x = new Vector3(Mathf.Cos(tilt), Mathf.Sin(tilt) * 0.6f, Mathf.Sin(tilt * 1.7f)).normalized;
            Vector3 y = Vector3.Cross(new Vector3(-Mathf.Sin(tilt), Mathf.Cos(tilt * 0.8f), 0.5f), x).normalized, last = default;
            for (int j = 0; j <= n; j++)
            {
                float u = turn + (float)j / n * 3.6f, s = r * (1f + 0.05f * Mathf.Sin(u * 5f + turn * 3f));
                Vector3 p = at + x * (Mathf.Cos(u) * s) + y * (Mathf.Sin(u) * s);
                if (j > 0) Lights.Line(last, p, wide * (1f - 0.5f * j / n), colour, k * Mathf.Sin(Mathf.PI * (j - 0.5f) / n));
                last = p;
            }
        }

        // ─── Every frame ──────────────────────────────────────────────────

        public void Step(float dt)
        {
            for (int i = _burst.Count - 1; i >= 0; i--)
            {
                var b = _burst[i];
                b.T += dt;
                if (b.T > b.Stay + 1.1f) { Drop(_burst, i); continue; }
                _burst[i] = b;
                if (b.T >= 0f && ProceduralRigCulling.Visible(b.At, 4f))
                    _bursts.Add(Matrix4x4.TRS(b.At, Quaternion.Euler(0f, b.Yaw, 0f), Vector3.one * b.Size), new Vector4(b.Stay, 0.9f * Mathf.Max(0f, 1f - b.T * 2.2f), 1f, b.T));
            }
            for (int i = _chip.Count - 1; i >= 0; i--)
            {
                var c = _chip[i];
                c.T += dt;
                float left = 1f - Ramp(c.Stay, c.Stay + 0.6f, c.T);
                if (left <= 0f) { Drop(_chip, i); continue; }
                c.Way.y -= 15f * dt;
                c.At += c.Way * dt;
                float low = c.Floor + 0.05f * c.Size;
                if (c.At.y < low)
                {
                    if (c.Way.y < -1.5f) c.Floor = TerrainUtility.GetSurfaceHeight(c.At.x, c.At.z, c.At.y + 0.5f);     // it has flown on: is the ground as high here?
                    c.At.y = c.Floor + 0.05f * c.Size;
                    if (c.Way.y < 0f) { c.Way = new Vector3(c.Way.x * 0.6f, c.Way.y * -0.3f, c.Way.z * 0.6f); c.Spin *= 0.5f; }
                }
                c.Turn = (Quaternion.AngleAxis(c.Spin * dt, c.Axis) * c.Turn).normalized;
                _chip[i] = c;
                if (ProceduralRigCulling.Visible(c.At, 1f)) _chips.Add(Matrix4x4.TRS(c.At, c.Turn, Vector3.one * (c.Size * left)), new Vector4(0f, 0.4f, 1.5f, 0f));
            }
            for (int i = _streak.Count - 1; i >= 0; i--)
            {
                var s = _streak[i];
                s.T += dt / s.Life;
                if (s.T >= 1f) { Drop(_streak, i); continue; }
                _streak[i] = s;
                Lights.Line(s.A, s.B, s.Wide * (1f - 0.6f * s.T), s.Colour, s.K * (1f - s.T) * (1f - s.T));
            }
            for (int i = _flare.Count - 1; i >= 0; i--)
            {
                var f = _flare[i];
                f.T += dt / 0.30f;
                if (f.T >= 1f) { Drop(_flare, i); continue; }
                _flare[i] = f;
                float k = f.K * (1f - f.T) * (1f - f.T);
                Lights.Dot(f.At, f.R * (0.6f + 0.6f * f.T), f.Colour, k * 1.3f);
                if (f.Star) Lights.Star(f.At, f.R * 1.7f * (1f - 0.3f * f.T), Pale, k * 1.4f, f.Turn);
            }
            for (int i = _circle.Count - 1; i >= 0; i--)
            {
                var r = _circle[i];
                r.T += dt / r.Life;
                if (r.T >= 1f) { Drop(_circle, i); continue; }
                _circle[i] = r;
                float still = 1f - r.T;
                Lights.Ring(r.At, r.R * (1f - still * still * still) + 0.1f, 0.05f + 0.07f * still, r.Colour, 0.9f * Mathf.Pow(still, 1.5f));
            }
            for (int i = _puff.Count - 1; i >= 0; i--)
            {
                var d = _puff[i];
                d.T += dt / d.Life;
                if (d.T >= 1f) { Drop(_puff, i); continue; }
                d.At += d.Way * dt;
                d.Way *= Mathf.Max(0f, 1f - 1.6f * dt);
                _puff[i] = d;
                Lights.Puff(d.At, d.R * (0.7f + 0.9f * d.T), _dust, d.K * Mathf.Pow(1f - d.T, 1.3f) * Mathf.Min(1f, d.T * 8f));
            }
        }

        public void Draw()
        {
            _darts.Draw();
            _orbs.Draw();
            _rings.Draw();
            _bursts.Draw();
            _chips.Draw();
            Lights.Draw(TheWaningBorder.Core.PresentationState.GameplayCamera);
        }

        public void Clear()
        {
            _burst.Clear();
            _chip.Clear();
            _streak.Clear();
            _flare.Clear();
            _puff.Clear();
            _circle.Clear();
        }

        private static void Drop<T>(List<T> all, int i)
        {
            all[i] = all[all.Count - 1];
            all.RemoveAt(all.Count - 1);
        }
    }
}
