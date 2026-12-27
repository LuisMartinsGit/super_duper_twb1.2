// PaintedRiseData.cs
// How a painted building is built, as its file tells it (docs/Design/
// Art_Direction.md § 6.8): when every piece comes, by the progress of the work,
// and from where; the frames that carry whole sections (a crane, a floating house); the
// fires, lights, sparks and dust of the work. Read by PaintedBuildingRise.
//
// Places are in the building's own space (PaintedBuildingMesh).

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class PaintedRiseData
    {
        public const int PlanWidth = 1024, PlanRows = 6;

        /// <summary>What takes longer than this many seconds as designed keeps pace with the work instead (PB_SLOW in TWBPaintedBuilding.hlsl).</summary>
        public const float Slow = 2.5f;

        public struct Lamp { public Vector3 Place, Light; public float Reach, Delay, Strength; }
        /// <summary>A light of the work: from here to there of its progress.</summary>
        public struct Light { public Vector3 Place, Colour; public float Reach, From, To, Strength; }
        public struct Spark { public Vector3 Place; public float At, Size, Picture, Mirror; }
        /// <summary>A fire of the work, which may grow and climb: 111 heights and sizes, for each hundredth of the progress up to 1.1.</summary>
        public struct Fire { public float X, Y, Strength; public Vector3 Light; public float[] Height, Size; }

        /// <summary>Seconds the work was designed to take: the pace of everything that flies.</summary>
        public readonly float Seconds;
        public readonly Vector3 Magic, Coat;
        public readonly Vector2 Wave;
        public readonly float DustShade, TopBefore, TopAfter;
        public readonly int Frames;
        public readonly PaintedFallData.Dust[] Dust;
        public readonly Spark[] Sparks;
        /// <summary>Rows of eight: place, width, height, first picture, mirrored, glow. They burn when the building is done.</summary>
        public readonly PaintedFallData.Card[] Flames;
        public readonly Lamp[] Lamps;
        public readonly Light[] Lights;
        public readonly Fire[] Fires;
        /// <summary>Seconds every machine takes for one round.</summary>
        public readonly float[] Rounds;
        /// <summary>The progress at which the last piece sets out or the last scaffolding goes (over 1: that long after the work is
        /// done), and the seconds a piece takes at most.</summary>
        public readonly float LastStart, LongestFlight;

        private readonly int _rows;
        private readonly int[] _frameTurn;
        private readonly float[] _framePlace;

        public PaintedRiseData(PaintedBuildingFile f)
        {
            var n = f.Numbers("numbers");
            Seconds = n[0];
            Magic = PaintedFallData.At(n, 1);
            Wave = new Vector2(n[4], n[5]);
            DustShade = n[6];
            Coat = PaintedFallData.At(n, 7);
            TopBefore = n[10];
            TopAfter = n[11];
            Frames = (int)n[12];
            _rows = (int)n[13];
            _frameTurn = f.Whole("boneq");
            _framePlace = f.Numbers("boneo");

            Dust = PaintedFallData.DustFrom(f.Numbers("dust"));
            var a = f.Numbers("sparks");
            Sparks = new Spark[a.Length / 7];
            for (int i = 0; i < Sparks.Length; i++) Sparks[i] = new Spark { Place = PaintedFallData.At(a, i * 7), At = a[i * 7 + 3], Size = a[i * 7 + 4], Picture = a[i * 7 + 5], Mirror = a[i * 7 + 6] };
            a = f.Numbers("flames");
            Flames = new PaintedFallData.Card[a.Length / 8];
            for (int i = 0; i < Flames.Length; i++)
                Flames[i] = new PaintedFallData.Card { Place = PaintedFallData.At(a, i * 8), Width = a[i * 8 + 3], Height = a[i * 8 + 4], Picture = a[i * 8 + 5], Mirror = a[i * 8 + 6], Glow = a[i * 8 + 7] };
            a = f.Numbers("lamps");
            Lamps = new Lamp[a.Length / 9];
            for (int i = 0; i < Lamps.Length; i++) Lamps[i] = new Lamp { Place = PaintedFallData.At(a, i * 9), Light = PaintedFallData.At(a, i * 9 + 3), Reach = a[i * 9 + 6], Delay = a[i * 9 + 7], Strength = a[i * 9 + 8] };
            a = f.Numbers("lights");
            Lights = new Light[a.Length / 10];
            for (int i = 0; i < Lights.Length; i++) Lights[i] = new Light { Place = PaintedFallData.At(a, i * 10), Colour = PaintedFallData.At(a, i * 10 + 3), Reach = a[i * 10 + 6], From = a[i * 10 + 7], To = a[i * 10 + 8], Strength = a[i * 10 + 9] };
            a = f.Numbers("fires");
            Fires = new Fire[a.Length / 228];
            for (int i = 0; i < Fires.Length; i++)
            {
                int r = i * 228;
                var e = new Fire { X = a[r], Y = a[r + 1], Strength = a[r + 2], Light = PaintedFallData.At(a, r + 3), Height = new float[111], Size = new float[111] };
                System.Array.Copy(a, r + 6, e.Height, 0, 111);
                System.Array.Copy(a, r + 117, e.Size, 0, 111);
                Fires[i] = e;
            }
            Rounds = PaintedFallData.RoundsOf(f);

            var plan = f.Numbers("plan");
            for (int r = 0; r < plan.Length; r += PlanRows * 4)
            {
                float starts = Starts(plan[r + 3]), takes = plan[r + 7] * Seconds, goes = plan[r + 18];
                LastStart = Mathf.Max(LastStart, starts);
                if (goes < 8f) LastStart = Mathf.Max(LastStart, goes);
                if (takes <= Slow) LongestFlight = Mathf.Max(LongestFlight, takes);
            }
        }

        /// <summary>A few inner parts of the Alanthor towers have no time in the plan. They come with the last ones.</summary>
        private static float Starts(float planned) => planned > 1.3f ? 0.93f : planned;

        /// <summary>One of a fire's rows at a progress.</summary>
        public static float Along(float[] row, float progress)
        {
            float x = Mathf.Clamp(progress, 0f, 1.1f) * 100f;
            int i = Mathf.Min(109, (int)x);
            return row[i] + (row[i + 1] - row[i]) * (x - i);
        }

        /// <summary>The plan as the shader reads it: six numbers of four a piece, 1024 pieces wide.</summary>
        public static Color[] PlanTable(float[] plan, out int height)
        {
            int pieces = plan.Length / (PlanRows * 4);
            height = Mathf.Max(1, (pieces + PlanWidth - 1) / PlanWidth) * PlanRows;
            var made = new Color[PlanWidth * height];
            for (int i = 0; i < pieces; i++)
                for (int r = 0; r < PlanRows; r++)
                {
                    var four = PaintedBuildingMesh.Four(plan, (i * PlanRows + r) * 4);
                    if (r == 0) four.a = Starts(four.a);
                    made[(i / PlanWidth * PlanRows + r) * PlanWidth + i % PlanWidth] = four;
                }
            return made;
        }

        /// <summary>Where the frames are at a progress: turns, then places (alpha: how long the piece is drawn out).</summary>
        public void FramesAt(Color[] into, float progress)
        {
            if (Frames == 0) return;
            float x = Mathf.Clamp01(progress) * (_rows - 1);
            int a = Mathf.FloorToInt(x), b = Mathf.Min(a + 1, _rows - 1);
            float u = x - a, v = 1f - u;
            for (int k = 0; k < Frames; k++)
            {
                int i = (k * _rows + a) * 4, j = (k * _rows + b) * 4;
                float q0 = _frameTurn[i] * v + _frameTurn[j] * u, q1 = _frameTurn[i + 1] * v + _frameTurn[j + 1] * u, q2 = _frameTurn[i + 2] * v + _frameTurn[j + 2] * u, q3 = _frameTurn[i + 3] * v + _frameTurn[j + 3] * u;
                float s = Mathf.Sqrt(q0 * q0 + q1 * q1 + q2 * q2 + q3 * q3);
                s = s > 0f ? 1f / s : 1f;
                into[k] = new Color(q0 * s, q1 * s, q2 * s, q3 * s);
                into[Frames + k] = new Color(_framePlace[i] * v + _framePlace[j] * u, _framePlace[i + 1] * v + _framePlace[j + 1] * u, _framePlace[i + 2] * v + _framePlace[j + 2] * u, _framePlace[i + 3] * v + _framePlace[j + 3] * u);
            }
        }
    }
}
