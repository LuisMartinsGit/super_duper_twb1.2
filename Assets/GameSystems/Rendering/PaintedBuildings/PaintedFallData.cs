// PaintedFallData.cs
// How a painted building comes apart, as its file tells it (docs/Design/
// Art_Direction.md § 6.8): from whole to damaged, from damaged to critical, from
// critical to rubble, three stretches of one story without a cut. Every loose
// thing is on a track of its own; fires, smoke and dust say in which stretch, and
// at which of its pictures, they begin and end. Read by PaintedBuildingFall.
//
// Places are in the building's own space (PaintedBuildingMesh).

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedFallData
    {
        /// <summary>A moment of the story: a stretch (1..3) and one of its pictures. Stretch below 0: never.</summary>
        public struct Moment { public float Stretch, Picture; }

        public struct Fire
        {
            public Vector3 Place;
            /// <summary>How big it is while the building is whole (0) and at the end of each stretch.</summary>
            public float S0, S1, S2, S3;
            public Moment Born, Dies;
            /// <summary>Less than 0: it shines by its size.</summary>
            public float Lamp;
            public int FirstCard, Cards;

            public float Size(int stretch) => stretch == 0 ? S0 : stretch == 1 ? S1 : stretch == 2 ? S2 : S3;
            public float Most => Mathf.Max(Mathf.Max(S0, S1), Mathf.Max(S2, S3));
        }

        /// <summary>A flame, against its fire's middle and size, or a torch's own.</summary>
        public struct Card { public Vector3 Place; public float Width, Height, Picture, Mirror, Glow; }
        public struct Torch { public Card Card; public Moment Dies; }
        public struct Lamp { public Vector3 Place, Light; public float Strength; public bool IsFire; public Moment Dies; }
        public struct Smoke { public float Height, From, To, Thick, Shade; public bool There => Height > 0f; }
        public struct Plume
        {
            public Vector3 Place;
            public int Puffs;
            public float Seed, Glow;
            public Moment Born, Dies;
            public Smoke[] In;
            /// <summary>What every puff of it keeps to: six numbers of 0..1 each (PaintedBuildingFall.Smoke).</summary>
            public float[] Habits;
        }
        /// <summary>A puff of dust: where from, which way, how wide at first and at last, when, how long, how thick, picture, turn, mirrored.</summary>
        public struct Dust { public Vector3 Place, Way; public float From, To, Begins, Lives, Thick, Picture, Turn, Mirror; }

        public readonly int Tracks;                       // the last one holds what never moves
        public readonly int[] Pictures = new int[3];      // of each stretch
        public readonly float PerSecond;
        public readonly int StonesFrom, StonesTo;         // tracks of the old stones
        public readonly float DustShade, Top;
        public readonly Vector3 Coat, FireLight;
        public readonly float[] CoatOf = new float[4], GlowOf = new float[4], BurntOf = new float[4], HeightOf = new float[4];
        public readonly Fire[] Fires;
        public readonly Card[] FireCards;
        public readonly Torch[] Torches;
        public readonly Lamp[] Lamps;
        public readonly Plume[] Plumes;
        public readonly Dust[][] DustOf = new Dust[4][];
        public readonly Moment[] MachineStops;
        /// <summary>Seconds every machine takes for one round.</summary>
        public readonly float[] Rounds;
        public readonly bool[] GoesOut;                   // tracks of signs that glow: they go out, they do not fall

        private readonly int[] _place, _turn, _size, _mix, _middle;
        private readonly int _rows;
        private readonly int[] _first = new int[4];

        public PaintedFallData(PaintedBuildingFile f)
        {
            var n = f.Numbers("numbers");
            int k = 0;
            for (int i = 0; i < 3; i++) Pictures[i] = (int)n[k++];
            PerSecond = n[k++];
            StonesFrom = (int)n[k++];
            StonesTo = StonesFrom + (int)n[k++];
            DustShade = n[k++];
            Coat = new Vector3(n[k++], n[k++], n[k++]);
            for (int i = 0; i < 4; i++) CoatOf[i] = n[k++];
            for (int i = 0; i < 4; i++) GlowOf[i] = n[k++];
            for (int i = 0; i < 4; i++) BurntOf[i] = n[k++];
            FireLight = new Vector3(n[k++], n[k++], n[k++]);
            Top = n[k++];
            for (int i = 0; i < 4; i++) HeightOf[i] = n[k++];

            _rows = Pictures[0] + Pictures[1] + Pictures[2];
            _first[2] = Pictures[0];
            _first[3] = Pictures[0] + Pictures[1];
            _place = f.Whole("loc");
            _turn = f.Whole("quat");
            _size = f.Whole("size");
            _mix = f.Whole("mix");
            _middle = f.Whole("mid");
            Tracks = _middle.Length / 3;
            GoesOut = new bool[Tracks];
            foreach (int t in f.Whole("gone")) GoesOut[t] = true;

            var c = f.Numbers("cards");
            FireCards = new Card[c.Length / 8];
            for (int i = 0; i < FireCards.Length; i++) FireCards[i] = CardAt(c, i * 8);
            var a = f.Numbers("fires");
            Fires = new Fire[a.Length / 13];
            for (int i = 0, card = 0; i < Fires.Length; i++)
            {
                int r = i * 13;
                Fires[i] = new Fire
                {
                    Place = At(a, r), S0 = a[r + 3], S1 = a[r + 4], S2 = a[r + 5], S3 = a[r + 6],
                    Born = When(a, r + 7), Dies = When(a, r + 9), Lamp = a[r + 11], FirstCard = card, Cards = (int)a[r + 12],
                };
                card += Fires[i].Cards;
            }
            a = f.Numbers("torch");
            Torches = new Torch[a.Length / 10];
            for (int i = 0; i < Torches.Length; i++) Torches[i] = new Torch { Card = CardAt(a, i * 10), Dies = When(a, i * 10 + 8) };
            a = f.Numbers("lamps");
            Lamps = new Lamp[a.Length / 10];
            for (int i = 0; i < Lamps.Length; i++)
                Lamps[i] = new Lamp { Place = At(a, i * 10), Light = At(a, i * 10 + 3), Strength = a[i * 10 + 6], IsFire = a[i * 10 + 7] > 0.5f, Dies = When(a, i * 10 + 8) };
            a = f.Numbers("plumes");
            Plumes = new Plume[a.Length / 30];
            for (int i = 0; i < Plumes.Length; i++)
            {
                int r = i * 30;
                var p = new Plume { Place = At(a, r), Puffs = (int)a[r + 3], Seed = a[r + 4], Glow = a[r + 5], Born = When(a, r + 6), Dies = When(a, r + 8), In = new Smoke[4] };
                for (int q = 0; q < 4; q++)
                {
                    int s = r + 10 + q * 5;
                    p.In[q] = new Smoke { Height = a[s], From = a[s + 1], To = a[s + 2], Thick = a[s + 3], Shade = a[s + 4] };
                }
                p.Habits = new float[p.Puffs * 6];
                for (int h = 0; h < p.Habits.Length; h++)
                {
                    double x = System.Math.Sin((p.Seed + 1.0) * 12.9898 + h / 6 * 78.233 + (h % 6 + 1) * 37.719) * 43758.5453;
                    p.Habits[h] = (float)(x - System.Math.Floor(x));
                }
                Plumes[i] = p;
            }
            for (int q = 1; q < 4; q++) DustOf[q] = DustFrom(f.Numbers("dust" + q));
            DustOf[0] = new Dust[0];
            a = f.Numbers("stop");
            MachineStops = new Moment[a.Length / 2];
            for (int i = 0; i < MachineStops.Length; i++) MachineStops[i] = When(a, i * 2);
            Rounds = RoundsOf(f);
        }

        /// <summary>How long one round of every moving part takes: a turn, a stroke, or a rise and fall for one that only floats.</summary>
        internal static float[] RoundsOf(PaintedBuildingFile f)
        {
            var m = f.Numbers("movers");
            var made = new float[Mathf.Min(m.Length / 16, PaintedBuildingMesh.Movers)];
            for (int i = 0; i < made.Length; i++) made[i] = Mathf.Max(0.1f, Mathf.Abs(m[i * 16 + 3] > 2.5f ? m[i * 16 + 14] : m[i * 16 + 7]));
            return made;
        }

        internal static Vector3 At(float[] a, int i) => new Vector3(a[i], a[i + 1], a[i + 2]);
        private static Moment When(float[] a, int i) => new Moment { Stretch = a[i], Picture = a[i + 1] };
        private static Card CardAt(float[] a, int i) => new Card { Place = At(a, i), Width = a[i + 3], Height = a[i + 4], Picture = a[i + 5], Mirror = a[i + 6], Glow = a[i + 7] };

        internal static Dust[] DustFrom(float[] a)
        {
            var made = new Dust[a.Length / 14];
            for (int i = 0; i < made.Length; i++)
            {
                int r = i * 14;
                made[i] = new Dust
                {
                    Place = At(a, r), Way = At(a, r + 3), From = a[r + 6], To = a[r + 7], Begins = a[r + 8], Lives = a[r + 9],
                    Thick = a[r + 10], Picture = a[r + 11], Turn = a[r + 12], Mirror = a[r + 13],
                };
            }
            return made;
        }

        /// <summary>Seconds from the first to the last picture of a stretch.</summary>
        public float Length(int stretch) => stretch < 1 ? 0f : (Pictures[stretch - 1] - 1) / PerSecond;

        // ─── Where every track is ─────────────────────────────────────────

        public const int PoseRows = 4;

        /// <summary>The middles, which never change: the last row of the pose.</summary>
        public void Middles(Color[] pose)
        {
            for (int k = 0; k < Tracks; k++)
                pose[3 * Tracks + k] = new Color(_middle[k * 3] * PaintedBuildingMesh.Metre, _middle[k * 3 + 1] * PaintedBuildingMesh.Metre, _middle[k * 3 + 2] * PaintedBuildingMesh.Metre, 0f);
        }

        /// <summary>Every track at a picture of a stretch, between two of them as well.</summary>
        public void Pose(Color[] pose, int stretch, float picture)
        {
            int last = Pictures[stretch - 1] - 1;
            float x = Mathf.Clamp(picture, 0f, last);
            int a = Mathf.FloorToInt(x), b = Mathf.Min(a + 1, last);
            float u = x - a, v = 1f - u;
            for (int k = 0; k < Tracks; k++)
            {
                int i = k * _rows + _first[stretch] + a, j = k * _rows + _first[stretch] + b;
                float size = (_size[i] * v + _size[j] * u) / 255f, out_ = 0f;
                if (GoesOut[k])
                {
                    float sum = 0f;                       // over the fifteen pictures before: a glow dies slowly
                    for (int q = 0; q < 15; q++) sum += _size[k * _rows + _first[stretch] + Mathf.Max(0, a - q)];
                    size = sum / 3825f;
                    out_ = 1f;
                }
                pose[k] = new Color((_place[i * 3] * v + _place[j * 3] * u) * PaintedBuildingMesh.Metre, (_place[i * 3 + 1] * v + _place[j * 3 + 1] * u) * PaintedBuildingMesh.Metre,
                                    (_place[i * 3 + 2] * v + _place[j * 3 + 2] * u) * PaintedBuildingMesh.Metre, size);
                float w0 = _turn[i * 4] * v + _turn[j * 4] * u, w1 = _turn[i * 4 + 1] * v + _turn[j * 4 + 1] * u, w2 = _turn[i * 4 + 2] * v + _turn[j * 4 + 2] * u, w3 = _turn[i * 4 + 3] * v + _turn[j * 4 + 3] * u;
                float s = w0 * w0 + w1 * w1 + w2 * w2 + w3 * w3;
                s = s > 0f ? 1f / Mathf.Sqrt(s) : 1f;
                pose[Tracks + k] = new Color(w0 * s, w1 * s, w2 * s, w3 * s);
                pose[2 * Tracks + k] = new Color((_mix[i * 2] * v + _mix[j * 2] * u) / 255f, (_mix[i * 2 + 1] * v + _mix[j * 2 + 1] * u) / 255f, out_, 0f);
            }
        }

        /// <summary>Work has begun on the rubble: what lies loose is put to use, high things first. way: 0 taken away, 1 thrown
        /// into the furnace (Feraldis), 2 lifted by magic (Runai), 3 carried off to the sides (Age 0).</summary>
        public void Sweep(Color[] pose, float progress, int way)
        {
            for (int k = 0; k < Tracks - 1; k++)
            {
                if (k >= StonesFrom && k < StonesTo) continue;
                var p = pose[k];
                float begins = 0.003f + 0.082f * (1f - Mathf.Min(1f, p.b / 4.5f)) * 0.6f + 0.082f * 0.4f * (k * 7919 % 97 / 97f);
                float v = Mathf.Clamp01((progress - begins) / 0.030f), v2 = v * v, r = Mathf.Sqrt(p.r * p.r + p.g * p.g);
                if (r == 0f) r = 1f;
                p.a *= 1f - v;
                if (way == 1) { p.b += (0.9f - p.b) * v2 + 1.6f * v * (1f - v); p.r += (0.6f - p.r) * v2; p.g += (1f - p.g) * v2; }
                else if (way == 2) p.b += 1.7f * v2;
                else if (way == 3) { p.r += p.r / r * 1.3f * v2; p.g += p.g / r * 1.3f * v2; }
                else p.b -= 0.5f * v2;
                pose[k] = p;
            }
        }
    }
}
