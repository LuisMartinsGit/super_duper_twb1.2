// PaintedBuildingFall.cs
// A painted building that breaks (docs/Design/Art_Direction.md § 6.8): from whole
// to damaged, from damaged to critical, from critical to rubble, as one story
// without a cut, and backwards when it is repaired. Every loose thing is on a
// track of its own (PaintedFallData); fires, lamps, smoke, dust and machines follow
// from how long ago each stretch of the story began.
//
// The old stones of the fortress are on tracks that never move: they stand
// through all of it, and in the rubble.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedBuildingFall : PaintedActor
    {
        /// <summary>The states: 0 whole, then these.</summary>
        public const int Damaged = 1, Critical = 2, Rubble = 3;

        /// <summary>How the loose things go when work begins on the rubble (PaintedFallData.Sweep).</summary>
        public enum Way { TakenAway, IntoTheFurnace, ByMagic, CarriedOff }

        private const float Long = 60f;                     // seconds after which nothing of a stretch still changes
        private const float Backwards = 2.4f;               // repairs undo it so much faster
        private const float Rest = 0.2f;                    // seconds between two stretches
        private const float DustSettles = 12f;

        /// <summary>Which way smoke drifts, metres in the world for each metre it does: all of it the same way.</summary>
        private static readonly Vector3 Drift = new Vector3(0.55f, 0f, 0.30f);

        private static readonly int PoseId = Shader.PropertyToID("_Pose");

        private readonly PaintedFallData _data;
        private readonly Texture2D _pose;
        private readonly Color[] _poses;
        private readonly float[] _since = { 0f, -1f, -1f, -1f };
        private readonly Vector3 _dustColour;
        private readonly float _own;                        // its smoke's own clock runs this much ahead
        private float _dust = 1f;                           // no dust falls back up
        private int _posedStretch;
        private float _posedPicture = -1f;
        private float _swept = -1f, _sweptFor, _sweptBefore = -1f;
        private Way _way;
        private Vector2 _wave = new Vector2(0f, 1f);

        public PaintedBuildingFall(Transform home, int layer, PaintedBuildingClip clip, PaintedBuildingArtConfig cfg, PaintedBuildingArt.Land land)
            : base(home, layer, clip, "Falling", 32, 4, clip.Fall.Rounds, Time.time)
        {
            _data = clip.Fall;
            _poses = new Color[_data.Tracks * PaintedFallData.PoseRows];
            _data.Middles(_poses);
            _pose = PaintedBuildingMesh.Texels("Falling tracks", _data.Tracks, PaintedFallData.PoseRows, _poses, false);
            Add("Loose And Still", clip.Body, cfg.falling).SetTexture(PoseId, _pose);
            if (clip.Cloth != null) Add("Cloth", clip.Cloth, cfg.cloth).SetTexture(PoseId, _pose);
            _dustColour = PaintedBuildingArt.Stirred(_data.Coat, land);
            var at = home.position;
            _own = Mathf.Repeat(at.x * 7.13f + at.z * 3.71f, 97f);
        }

        /// <summary>How far it has come: 0 whole, up to Rubble.</summary>
        public int Stage => _since[3] >= 0f ? 3 : _since[2] >= 0f ? 2 : _since[1] >= 0f ? 1 : 0;

        /// <summary>The last stretch it is in has played out.</summary>
        public bool Rests { get { int q = Stage; return q > 0 && _since[q] >= _data.Length(q); } }

        /// <summary>Whole again, and every machine in step with the standing building's.</summary>
        public bool Healed { get; private set; }

        /// <summary>How high it is once it lies, metres.</summary>
        public float HeightOfRubble => _data.HeightOf[Rubble];

        /// <summary>There at once, as something that happened long ago.</summary>
        public void Jump(int stage)
        {
            for (int q = 1; q < 4; q++) _since[q] = q <= stage ? Long : -1f;
            _dust = 0f;
        }

        /// <summary>Time goes on, towards a state: forwards one stretch after the other, faster when several are still to come;
        /// backwards when that state is a better one.</summary>
        public void Step(float dt, int goal, float catchUp)
        {
            int q = Stage;
            Healed = false;
            if (goal < q)
            {
                _since[q] = Mathf.Min(_since[q], _data.Length(q)) - dt * Backwards;
                if (_since[q] <= 0f) _since[q] = -1f;
                _dust = Mathf.Max(0f, _dust - dt * 4f);
            }
            else
            {
                if (goal > q && (q == 0 || _since[q] >= _data.Length(q) + Rest)) _since[++q] = 0f;
                float fast = goal > q ? catchUp : 1f;
                for (int i = 1; i <= q; i++) _since[i] = Mathf.Min(Long, _since[i] + dt * fast);
                _dust = Mathf.Min(1f, _dust + dt * 4f);
            }
            if (Stage == 0) { Healed = FallIn(dt); return; }

            // Its machines falter, and stop one after the other.
            float back = _since[3], all = (1f - 0.65f * Along(2)) * (back > 0f ? Mathf.Clamp01(1f - back / 0.6f) : 1f);
            for (int j = 0; j < Run.Length; j++)
            {
                float stopped = j < _data.MachineStops.Length ? Ago(_data.MachineStops[j]) : -1f;
                Run[j] += dt * all * (stopped > 0f ? Mathf.Exp(-stopped / 0.35f) : 1f);
            }
        }

        /// <summary>Work goes on where it lies: the loose things go, and the new walls close round the old stones from the ground up.
        /// progress: of the work, less than 0: none any more; since: the seconds it has been going on.</summary>
        public void Sweep(float progress, float since, Way way, Vector2 wave)
        {
            _swept = progress;
            _sweptFor = since;
            _way = way;
            _wave = wave;
        }

        // ─── When ─────────────────────────────────────────────────────────

        private float Ago(in PaintedFallData.Moment m)
        {
            int q = (int)m.Stretch;
            return m.Stretch >= 0f && _since[q] >= 0f ? _since[q] - m.Picture / _data.PerSecond : -1e9f;
        }

        /// <summary>How far a stretch has got, eased.</summary>
        private float Along(int q) => _since[q] >= 0f ? Soft(0f, _data.Length(q) * 0.92f, _since[q]) : 0f;

        /// <summary>How big a fire is now.</summary>
        private float Blaze(in PaintedFallData.Fire f)
        {
            float a = Ago(f.Born);
            if (a <= 0f) return 0f;
            int first = (int)f.Born.Stretch;
            float v = f.Size(first);
            for (int q = first + 1; q < 4; q++)
                if (f.Size(q) != 0f && _since[q] >= 0f) v += (f.Size(q) - v) * Soft(0f, _data.Length(q), _since[q]);
            float dead = Ago(f.Dies);
            return v * Soft(0f, 0.9f, a) * (1f + 0.35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(a / 1.3f))) * (dead > 0f ? Mathf.Clamp01(1f - dead / 0.5f) : 1f);
        }

        // ─── What is to be seen ───────────────────────────────────────────

        /// <param name="footing">The ground round it, or null.</param>
        /// <param name="there">How much of it a level-up has left, or brought: 1 when none passes.</param>
        /// <param name="alive">Its fires and smoke are to be seen.</param>
        /// <param name="ground">The ground under it (PaintedBuildingBody.Plane).</param>
        public void Draw(PaintedFooting footing, float there, bool alive, Vector4 ground)
        {
            int stage = Stage, q = Mathf.Max(1, stage);
            float picture = stage == 0 ? 0f : Mathf.Min(_since[q] * _data.PerSecond, _data.Pictures[q - 1] - 1), p = stage == 0 ? 0f : Along(q);
            if (q != _posedStretch || picture != _posedPicture || _swept != _sweptBefore)
            {
                _data.Pose(_poses, q, picture);
                if (_swept >= 0f) _data.Sweep(_poses, _swept, (int)_way);
                _pose.SetPixelData(_poses, 0);
                _pose.Apply(false, false);
                _posedStretch = q;
                _posedPicture = picture;
                _sweptBefore = _swept;
            }

            bool swept = _swept >= 0f;
            float lit = alive ? there : 0f;
            Matrix4x4 at = Root.transform.localToWorldMatrix;
            Lamps.Clear();
            Fires(at, swept ? Mathf.Clamp01(1f - _sweptFor / 1.1f) : 1f, there, alive);
            float dim = 1f - 0.45f * Along(2);
            foreach (var t in _data.Torches)
            {
                float dead = Ago(t.Dies), k = dead > 0f ? Mathf.Clamp01(1f - dead / 0.35f) : 1f;
                if (alive && k * there > 0.03f) Burn(at, t.Card, t.Card.Place, k * there);
            }
            foreach (var l in _data.Lamps)
            {
                float dead = Ago(l.Dies), e = l.Strength * (dead > 0f ? Mathf.Clamp01(1f - dead / 0.4f) : 1f) * (l.IsFire ? 1f : dim);
                if (e > 0.2f) Lamps.Add(new PaintedFooting.Lamp { Place = l.Place, Light = l.Light * e, Reach = 5f + e / 60f, Strength = e });
            }
            if (alive)
            {
                Smoke(at, there, ground);
                Dust(at, there, ground);
            }

            int lamps = WriteLamps(lit), row = 3 * Width;
            float Between(float[] of) => of[q - 1] * (1f - p) + of[q] * p;
            Now[row] = new Color(0f, 0f, 0f, swept && _way != Way.CarriedOff ? _swept - 0.004f : -1f);
            Now[row + 1] = new Color(Between(_data.GlowOf), 1f, _data.Top, lamps);
            Now[row + 2] = new Color(_dustColour.x, _dustColour.y, _dustColour.z, Between(_data.CoatOf) * (swept ? 1f - Soft(0f, 0.06f, _swept) : 1f));
            var shares = Color.clear;
            shares[q - 1] = 1f - p;
            shares[q] = p;
            Now[row + 3] = shares;
            Now[row + 4] = new Color(_wave.x, _wave.y, _data.StonesFrom, _data.StonesTo);
            Now[row + 5] = new Color(q, _data.Tracks - 1, 0f, 0f);
            Send();

            if (footing == null) return;
            footing.Ground(Clip.Ground[q - 1], Clip.Ground[q], p, Between(_data.BurntOf));
            footing.Shine(Lamps, lit);
        }

        private void Fires(in Matrix4x4 at, float left, float there, bool alive)
        {
            if (left <= 0f) return;
            foreach (var f in _data.Fires)
            {
                float v = Blaze(f) * left;
                if (v < 0.03f) continue;
                if (alive && v * there > 0.03f)
                    for (int c = f.FirstCard; c < f.FirstCard + f.Cards; c++)
                        Burn(at, _data.FireCards[c], f.Place + _data.FireCards[c].Place * v, v * there);
                float e = f.Lamp < 0f ? 20f * Mathf.Pow(v, 1.4f) : f.Lamp * v / f.Most;
                if (e > 0.2f) Lamps.Add(new PaintedFooting.Lamp { Place = f.Place + new Vector3(0f, 0f, 0.55f * v), Light = _data.FireLight * e, Reach = 5f + e / 60f, Strength = e });
            }
        }

        /// <summary>Climbs from a young fire, tears off from a dead one.</summary>
        private void Smoke(in Matrix4x4 at, float there, Vector4 ground)
        {
            float clock = Time.time + _own;
            foreach (var e in _data.Plumes)
            {
                float a = Ago(e.Born), dead = Ago(e.Dies);
                if (_swept >= 0f) dead = Mathf.Max(dead, _sweptFor);
                if (a <= 0f || dead > 2.7f) continue;
                int first = 0;
                while (first < 3 && !e.In[first].There) first++;
                var s = e.In[first];
                for (int q = first + 1; q < 4; q++)
                {
                    if (!e.In[q].There || _since[q] < 0f) continue;
                    float p = Soft(0f, _data.Length(q), _since[q]);
                    s.Height += (e.In[q].Height - s.Height) * p;
                    s.From += (e.In[q].From - s.From) * p;
                    s.To += (e.In[q].To - s.To) * p;
                    s.Thick += (e.In[q].Thick - s.Thick) * p;
                    s.Shade += (e.In[q].Shade - s.Shade) * p;
                }
                float up = Mathf.Clamp01(a / 3.4f) * 1.2f, off = dead > 0f ? Mathf.Clamp01(dead / 2.6f) * 1.2f : 0f, glow = dead > 0f ? 0f : e.Glow;
                for (int i = 0; i < e.Puffs; i++)
                {
                    int h = i * 6;
                    float k = Mathf.Repeat((i + e.Habits[h] * 0.35f) / e.Puffs + clock * 0.11f, 1f);
                    float thick = s.Thick * Mathf.Min(1f, k * 9f) * Mathf.Pow(1f - k, 0.72f) * Mathf.Clamp01((up - k) / 0.16f) * (off > 0f ? Mathf.Clamp01((k - off + 0.16f) / 0.16f) : 1f) * there;
                    if (thick < 0.004f) continue;
                    float w = s.From + (s.To - s.From) * Mathf.Pow(k, 0.75f), sway = w * 0.16f * (0.20f + 0.55f * k), turn = e.Habits[h + 1] * 6.283f, shade = s.Shade * (1f + 0.7f * k);
                    var p = new Vector3(e.Place.x + Mathf.Cos(turn) * sway, e.Place.y + Mathf.Sin(turn) * sway, e.Place.z + s.Height * Mathf.Pow(k, 0.92f) + w * 0.10f);
                    PaintedAir.Add(new PaintedAir.Puff
                    {
                        Place = World(at, p) + Drift * (s.Height * Mathf.Pow(k, 1.35f) * 0.55f),
                        Size = w, Turn = e.Habits[h + 2] * 6.283f + k * (e.Habits[h + 3] < 0.5f ? -0.9f : 0.9f), Mirror = e.Habits[h + 4] < 0.5f ? -1f : 1f, Picture = Mathf.Floor(e.Habits[h + 5] * 16f),
                        Glow = glow * Mathf.Max(0f, 1f - k * 4.5f), Height = p.z - (ground.x * p.x + ground.y * p.y + ground.z),
                        Colour = new Vector4(shade, shade, shade, Mathf.Min(0.999f, thick)),
                    });
                }
            }
        }

        private void Dust(in Matrix4x4 at, float there, Vector4 ground)
        {
            if (_dust <= 0f) return;
            var colour = _dustColour * _data.DustShade;
            for (int q = 1; q < 4; q++)
            {
                if (_since[q] < 0f || _since[q] >= DustSettles) continue;
                foreach (var d in _data.DustOf[q]) Throw(at, d, _since[q] - d.Begins, colour, there * _dust, ground);
            }
        }

        public override void Destroy()
        {
            base.Destroy();
            Object.Destroy(_pose);
        }
    }
}
