// PaintedBuildingRise.cs
// A painted building that goes up (docs/Design/Art_Direction.md § 6.8), at any
// level: from bare ground, where its ruin comes out of the earth first, or on its
// own rubble, whose old stones it takes in. Every piece comes when the work has
// got that far (PaintedRiseData's plan), and flies at its own pace, so a slow site
// is no slow motion and a site nobody works on is a still one. Lamps, fires and
// machines start when the work is done.

using System.Collections.Generic;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedBuildingRise : PaintedActor
    {
        private const int Steps = 2048;                     // PB_STEPS and PB_STEP of TWBPaintedBuilding.hlsl
        private const float Step = 0.00055f;
        private const float LongAgo = -1000f, NotYet = 1e6f;
        private const float RuinTakes = 2.6f;               // seconds the ruin takes to come out of bare ground
        private const float Behind = 0.18f;                 // seconds the picture is behind the simulation, whose work goes on in jumps

        private static readonly int PlanId = Shader.PropertyToID("_Plan"), FramesId = Shader.PropertyToID("_Frames");

        // The five cards of a fire of the work, against its middle and size.
        private static readonly Vector4[] WorkFire = { new Vector4(0f, 0f, 1f, 1.5f), new Vector4(0.42f, 0.1f, 0.7f, 0.95f), new Vector4(-0.38f, 0.2f, 0.72f, 1f), new Vector4(0.05f, -0.42f, 0.66f, 0.9f), new Vector4(-0.1f, 0.45f, 0.6f, 0.85f) };

        private readonly PaintedRiseData _data;
        private readonly Texture2D _frames;
        private readonly Color[] _frameRows;
        private readonly float[] _passed = new float[Steps];
        private readonly Vector3 _dustColour;
        private readonly PaintedFallData.Dust[] _earth;     // thrown up by the ruin
        private readonly bool _ruin;                        // a ruin comes out of the ground first
        private int _next;                                  // the first step the work has not passed yet
        private float _clock, _progress, _goal;
        private float _work;                                // seconds since the work began, as far as anybody saw it
        private float _after = -1f;                         // seconds since the work was done
        private float _framesAt = -1f;

        /// <param name="onRubble">It goes up on its own rubble: the old stones are there already.</param>
        /// <param name="progress">How far the work is already, when it is first seen.</param>
        public PaintedBuildingRise(Transform home, int layer, PaintedBuildingClip clip, PaintedBuildingArtConfig cfg, PaintedBuildingArt.Land land, bool onRubble, float progress)
            : base(home, layer, clip, "Rising", Steps / 4, 5, clip.Rise.Rounds, 0f)
        {
            _data = clip.Rise;
            OnRubble = onRubble;
            _dustColour = PaintedBuildingArt.Stirred(_data.Coat, land);
            _frameRows = new Color[Mathf.Max(1, _data.Frames) * 2];
            _frameRows[0] = new Color(1f, 0f, 0f, 0f);
            _frameRows[_frameRows.Length / 2] = new Color(0f, 0f, 0f, 1f);
            _frames = PaintedBuildingMesh.Texels("Rising frames", _frameRows.Length / 2, 2, _frameRows, false);
            var own = Add("Pieces", clip.Body, cfg.rising);
            own.SetTexture(PlanId, clip.Plan);
            own.SetTexture(FramesId, _frames);
            for (int i = 0; i < Steps; i++) _passed[i] = NotYet;
            Seen(progress);
            bool begins = progress <= 0.02f;
            _work = begins ? 0f : 1000f;
            _ruin = !onRubble && PaintedBuildingModel.OnRuin(clip.Name);
            _earth = _ruin && begins ? Earth(home.position) : null;
        }

        public bool OnRubble { get; }

        /// <summary>The seconds of the site's own clock.</summary>
        public float Clock => _clock;
        public float Progress => _progress;
        public Vector2 Wave => _data.Wave;

        /// <summary>The work is done, everything has landed, and every machine is in step with the standing building's.</summary>
        public bool Stands { get; private set; }

        /// <summary>The work is done and everything has landed. A slow machine may still take half a minute to get in step.</summary>
        public bool Landed { get; private set; }

        /// <summary>It is this far, and has been for long: a site first seen, or seen again.</summary>
        public void Seen(float progress)
        {
            _progress = _goal = Mathf.Clamp01(progress);
            for (; _next < Steps && _next * Step <= _progress; _next++) _passed[_next] = LongAgo;
        }

        /// <summary>How far the work is in the simulation.</summary>
        public void Reach(float progress) => _goal = Mathf.Max(_goal, Mathf.Clamp01(progress));

        /// <summary>The work is done.</summary>
        public void Finish()
        {
            _goal = 1f;
            if (_after < 0f) _after = 0f;
        }

        public void Tick(float dt)
        {
            _clock += dt;
            _work += dt;
            float before = _progress;
            if (_progress < 1f)
            {
                // The simulation works in steps; what is seen follows smoothly, a moment behind.
                _progress += (_goal - _progress) * (1f - Mathf.Exp(-dt / Behind));
                if (_goal - _progress < 0.0004f) _progress = _goal;
            }
            if (_after >= 0f)
            {
                _after = Mathf.Min(1000f, _after + dt);
                if (_progress >= 1f) _progress = 1f;
            }
            // After the end the plan goes on at its designed pace: the last cooling, the last flags.
            float now = Along;
            for (; _next < Steps && _next * Step <= now; _next++)
            {
                float u = now > before && _next * Step > before ? (_next * Step - before) / Mathf.Max(1e-6f, now - before) : 1f;
                _passed[_next] = _clock - dt * (1f - Mathf.Clamp01(u));
            }

            if (_after > 1.6f)
            {
                Landed = _after > Mathf.Max(4f, Mathf.Max(0f, _data.LastStart - 1f) * _data.Seconds + _data.LongestFlight + 0.5f);
                Stands = FallIn(dt) && Landed;
            }
            else
            {
                float v = Soft(0.2f, 1.6f, _after);
                for (int j = 0; j < Run.Length; j++) Run[j] += dt * v;
            }
        }

        /// <summary>The progress, and beyond it once the work is done.</summary>
        private float Along => _progress >= 1f && _after >= 0f ? 1f + Mathf.Min(_after, Mathf.Max(4f, 0.12f * _data.Seconds)) / _data.Seconds : _progress;

        /// <summary>Seconds since the work passed this much of its progress, less than 0: not yet (PB_Since in the shader).</summary>
        private float Since(float progress)
        {
            float at = Mathf.Max(progress, 0f) / Step;
            int i = (int)at;
            return i + 1 < Steps ? _clock - Mathf.Lerp(_passed[i], _passed[i + 1], at - i) : -1f;
        }

        public void Draw(PaintedFooting footing, float there, bool alive, Vector4 ground)
        {
            float along = Along, after = Mathf.Max(_after, -1f), ruin = _ruin ? Mathf.Clamp01(_work / RuinTakes) : 1f;
            if (_data.Frames > 0 && _framesAt != _progress)
            {
                _framesAt = _progress;
                _data.FramesAt(_frameRows, Progress);
                _frames.SetPixelData(_frameRows, 0);
                _frames.Apply(false, false);
            }

            Matrix4x4 at = Root.transform.localToWorldMatrix;
            float shine = alive ? there : 0f;
            Lamps.Clear();
            float lit = Soft(0f, 0.9f, after);
            if (lit * there > 0.03f && alive)
                foreach (var c in _data.Flames) Burn(at, c, c.Place, lit * there);
            foreach (var l in _data.Lamps)
            {
                float g = Soft(0.2f, 1.2f, after - l.Delay);
                if (g > 0.02f) Lamps.Add(new PaintedFooting.Lamp { Place = l.Place, Light = l.Light * g, Reach = l.Reach, Strength = l.Strength * g });
            }
            foreach (var l in _data.Lights)
            {
                float g = Soft(l.From, l.From + 0.03f, along) * (1f - Soft(l.To - 0.03f, l.To, along));
                if (g > 0.03f) Lamps.Add(new PaintedFooting.Lamp { Place = l.Place, Light = l.Colour * g, Reach = l.Reach, Strength = l.Strength * g });
            }
            foreach (var f in _data.Fires)
            {
                float g = PaintedRiseData.Along(f.Size, along), z = PaintedRiseData.Along(f.Height, along);
                if (g < 0.05f) continue;
                if (alive)
                    for (int j = 0; j < WorkFire.Length; j++)
                    {
                        var c = WorkFire[j];
                        PaintedAir.Add(new PaintedAir.Flame { Place = World(at, new Vector3(f.X + c.x * g, f.Y + c.y * g, z)), Width = c.z * g * there, Height = c.w * g * there, Picture = j * 5, Mirror = j % 2 == 1 ? -1f : 1f, Glow = 1.6f });
                    }
                Lamps.Add(new PaintedFooting.Lamp { Place = new Vector3(f.X, f.Y, z + 0.9f), Light = f.Light * (f.Strength * g), Reach = 5f + f.Strength * g / 60f, Strength = f.Strength * g });
            }
            if (alive)
            {
                foreach (var s in _data.Sparks)
                {
                    float a = Since(s.At);
                    if (a < 0f || a >= 0.2f) continue;
                    float q = s.Size * (0.6f + 2.2f * a) * there;
                    PaintedAir.Add(new PaintedAir.Flame { Place = World(at, s.Place - new Vector3(0f, 0f, 0.1f)), Width = q * 1.5f, Height = q * 0.8f * (1f - a / 0.24f), Picture = s.Picture, Mirror = s.Mirror, Glow = 2.4f });
                }
                var colour = _dustColour * _data.DustShade;
                foreach (var d in _data.Dust) Throw(at, d, Since(d.Begins), colour, there, ground);
                if (_earth != null && _work < 5f)
                    foreach (var d in _earth) Throw(at, d, _work - d.Begins, colour, there, ground);
            }

            int lamps = WriteLamps(shine), row = 3 * Width;
            float grown = OnRubble ? 1f : Soft(0.10f, 0.90f, Progress);
            Now[row] = new Color(along, after, OnRubble ? 1f : 0f, ruin);
            Now[row + 1] = new Color(1f, grown, _data.TopBefore + (_data.TopAfter - _data.TopBefore) * grown, lamps);
            Now[row + 2] = Color.clear;
            Now[row + 5] = new Color(_clock, _data.Seconds, 0f, 0f);
            Now[row + 6] = new Color(_data.Magic.x, _data.Magic.y, _data.Magic.z, 0f);
            for (int i = 0, o = 4 * Width; i < Steps; i += 4, o++) Now[o] = new Color(_passed[i], _passed[i + 1], _passed[i + 2], _passed[i + 3]);
            Send();

            if (footing == null) return;
            footing.Ground(Clip.Ground[0], Clip.Ground[1], Soft(0.05f, 0.75f, Progress), OnRubble ? 0.85f * (1f - Soft(0f, 0.30f, Progress)) : 0f);
            footing.Fade(Mathf.Clamp01(_work / 1.2f) * there);
            footing.Shine(Lamps, shine);
        }

        /// <summary>The dust a ruin throws up on its way out of the ground: all along the foot of its walls.</summary>
        private static PaintedFallData.Dust[] Earth(Vector3 place)
        {
            var luck = new System.Random(Mathf.RoundToInt(place.x * 31f) ^ Mathf.RoundToInt(place.z * 17f));
            float Any(float a, float b) => a + (b - a) * (float)luck.NextDouble();
            var made = new List<PaintedFallData.Dust>(44);
            for (int i = 0; i < 44; i++)
            {
                float t = (i + Any(0f, 1f)) / 11f, side = Any(4.4f, 5.3f);
                int edge = (int)t % 4;
                float along = (t - Mathf.Floor(t)) * 10f - 5f;
                var p = edge == 0 ? new Vector3(along, -side, 0f) : edge == 1 ? new Vector3(side, along, 0f) : edge == 2 ? new Vector3(-along, side, 0f) : new Vector3(-side, -along, 0f);
                var way = p.normalized;
                made.Add(new PaintedFallData.Dust
                {
                    Place = p + new Vector3(0f, 0f, 0.15f), Way = new Vector3(way.x * 0.7f, way.y * 0.7f, Any(0.3f, 0.9f)), From = Any(0.5f, 0.8f), To = Any(1.6f, 2.5f),
                    Begins = Any(0f, 1.7f), Lives = Any(1.7f, 2.6f), Thick = Any(0.30f, 0.52f), Picture = luck.Next(16), Turn = Any(0f, 6.28f), Mirror = luck.Next(2) == 0 ? -1f : 1f,
                });
            }
            return made.ToArray();
        }

        public override void Destroy()
        {
            base.Destroy();
            Object.Destroy(_frames);
        }
    }
}
