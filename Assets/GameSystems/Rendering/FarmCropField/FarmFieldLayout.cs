// FarmFieldLayout.cs
// WHERE EVERY PLANT OF A FARM'S FIELD STANDS (docs/Design/Age_1_Alanthor.md
// § The Farm, "The field's look"): plain geometry, no world, no Unity objects.
//
// THE FOUR PLOTS. The mill's four sluices look to its four sides, each a little
// off the middle, like the arms of a wheel; from each a channel runs out to the
// rim (FarmSoil.shader draws it). They part the ring in four plots, and each
// plot's rows run away from the channel that feeds it:
//
//          left | back right            in the Farm's own frame, x to its right,
//        -------+                       y to its back:
//               mill                      front left   x < A, y < A   rows along x
//                  +-------               right        x > A, y < B   rows along y
//      front left  |  right               back right   x > B, y > B   rows along x
//                                         left         x < B, y > A   rows along y
//   (A = sluiceNear, B = sluiceFar)
//
// The tall crop stands to the right and to the left, the low one before the mill
// and behind it: from a match's camera the mill's front is never hidden.
//
// The same numbers lay out the ridges in FarmSoil.shader, so every row stands on
// its ridge. Seeded by where the Farm stands: the same field comes back after a
// rebuild, and what a neighbour's building takes away leaves the rest as it was.

using System.Collections.Generic;
using Unity.Mathematics;

namespace TheWaningBorder.Rendering
{
    public static class FarmFieldLayout
    {
        public struct Settings
        {
            /// <summary>The channels' lines off the Farm's middle, metres: the near pair (front and left), the far pair (back and right).</summary>
            public float SluiceNear, SluiceFar;
            /// <summary>From a channel to the first row beside it, and to where the rows it feeds begin.</summary>
            public float FirstRow, RowGap;
            public float RowSpacing;
            /// <summary>Metres from plant to plant, and whether it creeps along its row: tall, low.</summary>
            public float2 Spacing;
            public bool2 AlongRow;
            /// <summary>How many versions of its mesh a crop has.</summary>
            public int2 Versions;
            public float2 Size;                 // smallest, largest
        }

        public struct Plant
        {
            public float2 At;                   // world XZ
            public float Turn;                  // radians, counter-clockwise from above (x toward z)
            public float Size;
            public float Seed;                  // 0..1
            public int Crop;                    // 0 tall, 1 low
            public int Version;
        }

        /// <summary>To the right and to the back of a Farm so turned, world XZ.</summary>
        public static void Axes(quaternion rotation, out float2 right, out float2 back)
        {
            right = math.normalizesafe(math.mul(rotation, new float3(1f, 0f, 0f)).xz, new float2(1f, 0f));
            back = new float2(-right.y, right.x);
        }

        /// <summary>
        /// Every plant within <paramref name="reach"/> of <paramref name="centre"/>, free ground or not (the caller asks for
        /// each whether it may stand). Appends to <paramref name="output"/>, plot by plot, row by row.
        /// </summary>
        public static void Compute(float2 centre, float2 right, float2 back, float reach, in Settings s, List<Plant> output)
        {
            uint seed = math.max(1u, math.hash(math.round(centre * 8f)));
            for (int plot = 0; plot < 4; plot++)
            {
                bool turned = (plot & 1) == 1;                              // rows run front to back
                int crop = turned ? 0 : 1;
                float side = plot == 0 || plot == 3 ? -1f : 1f;             // from its channel to its rows
                float way = plot < 2 ? -1f : 1f;                            // along a row, away from the channel that feeds it
                var corner = new float2(plot < 2 ? s.SluiceNear : s.SluiceFar, plot == 1 || plot == 2 ? s.SluiceFar : s.SluiceNear);
                float step = math.max(0.1f, s.Spacing[crop]);
                bool along = s.AlongRow[crop];
                float gap = s.RowGap + (along ? 0.25f : 0f);
                int rows = (int)math.ceil((reach + math.abs(s.SluiceFar)) / math.max(0.2f, s.RowSpacing)) + 1;
                int plants = (int)math.ceil((reach + math.abs(s.SluiceFar)) / step) + 1;
                for (int k = 0; k < rows; k++)
                {
                    // Every row has its own numbers, so that a plant left out moves none of the others.
                    var rng = new Unity.Mathematics.Random(math.max(1u, math.hash(new uint3(seed, (uint)plot, (uint)k))));
                    float across = side * (s.FirstRow + k * s.RowSpacing), start = gap + rng.NextFloat() * step;
                    for (int i = 0; i < plants; i++)
                    {
                        float a = way * (start + (i + (rng.NextFloat() - 0.5f) * 0.18f) * step), c = across + (rng.NextFloat() - 0.5f) * 0.10f;
                        float turn = rng.NextFloat(), size = rng.NextFloat(), own = rng.NextFloat();
                        int version = rng.NextInt(math.max(1, s.Versions[crop]));
                        float2 p = corner + (turned ? new float2(c, a) : new float2(a, c));
                        if (math.lengthsq(p) > reach * reach) continue;
                        // A creeping plant lies with its row, one way or the other; the rest are turned any way.
                        float t = along ? (turned ? math.PI * 0.5f : 0f) + (turn < 0.5f ? 0f : math.PI) + (math.frac(turn * 2f) - 0.5f) * 0.4f : turn * math.PI * 2f;
                        output.Add(new Plant
                        {
                            At = centre + right * p.x + back * p.y,
                            Turn = t + math.atan2(right.y, right.x),
                            Size = math.lerp(s.Size.x, s.Size.y, size),
                            Seed = own,
                            Crop = crop,
                            Version = version,
                        });
                    }
                }
            }
        }
    }
}
