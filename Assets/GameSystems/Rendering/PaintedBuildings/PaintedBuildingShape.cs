// PaintedBuildingShape.cs
// The shape of a painted building as the mouse sees it (Build_Grid.md, "What a
// click hits"): how high it stands over each square of a small grid. The box round
// a building holds a lot of air beside a tower or a roof, and a click through that
// air is meant for what is seen behind it. Presentation only.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public static class PaintedBuildingShape
    {
        /// <summary>Squares along each side: how finely it is measured, not a tunable.</summary>
        public const int Across = 48;
        /// <summary>Metres one count of the table stands for.</summary>
        public const float Step = 0.1f;
        /// <summary>Lower than this is the trodden ground round it, not the building.</summary>
        private const float Low = 0.15f;

        /// <summary>Measures <paramref name="raw"/>, whose first three numbers of a corner are its place.</summary>
        public static unsafe void Measure(PaintedBuildingMesh.Raw raw, PaintedBuildingModel into)
        {
            int stride = raw.Main.Length / Mathf.Max(1, raw.Corners);
            var places = new Vector3[raw.Corners];
            Vector2 from = new Vector2(float.MaxValue, float.MaxValue), to = -from;
            fixed (byte* start = raw.Main)
                for (int i = 0; i < places.Length; i++)
                {
                    float* p = (float*)(start + i * stride);
                    places[i] = new Vector3(p[0], p[1], p[2]);
                    if (p[1] < Low) continue;
                    from = Vector2.Min(from, new Vector2(p[0], p[2]));
                    to = Vector2.Max(to, new Vector2(p[0], p[2]));
                }
            if (to.x <= from.x || to.y <= from.y) return;

            var top = new byte[Across * Across];
            Vector2 cell = (to - from) / Across;
            float fine = Mathf.Min(cell.x, cell.y) * 0.5f;
            var t = raw.Triangles;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = places[t[i]], b = places[t[i + 1]] - a, c = places[t[i + 2]] - a;
                if (Mathf.Max(a.y, Mathf.Max(a.y + b.y, a.y + c.y)) < Low) continue;
                // Close enough together that no square under it is stepped over.
                int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(new Vector2(b.x, b.z).magnitude, new Vector2(c.x, c.z).magnitude) / fine), 1, 256);
                for (int u = 0; u <= n; u++)
                    for (int v = 0; v <= n - u; v++)
                    {
                        Vector3 p = a + b * (u / (float)n) + c * (v / (float)n);
                        if (p.y < Low) continue;
                        int x = Mathf.Clamp((int)((p.x - from.x) / cell.x), 0, Across - 1);
                        int z = Mathf.Clamp((int)((p.z - from.y) / cell.y), 0, Across - 1);
                        byte h = (byte)Mathf.Clamp(Mathf.CeilToInt(p.y / Step), 1, 255);
                        if (h > top[z * Across + x]) top[z * Across + x] = h;
                    }
            }
            into.shape = top;
            into.shapeOver = new Vector4(from.x, from.y, to.x - from.x, to.y - from.y);
        }

        /// <summary>False when nothing was measured.</summary>
        public static bool Has(PaintedBuildingModel m) => m != null && m.shape != null && m.shape.Length == Across * Across;

        /// <summary>
        /// Does <paramref name="ray"/> (the building's own space, any length of direction)
        /// meet it, and how far along? <paramref name="slack"/>: metres it counts as bigger.
        /// </summary>
        public static bool Hit(PaintedBuildingModel m, Ray ray, float slack, out float distance)
        {
            distance = 0f;
            var o = m.shapeOver;
            float high = 0f;
            for (int i = 0; i < m.shape.Length; i++) if (m.shape[i] * Step > high) high = m.shape[i] * Step;
            var box = new Bounds();
            box.SetMinMax(new Vector3(o.x - slack, 0f, o.y - slack), new Vector3(o.x + o.z + slack, high + slack, o.y + o.w + slack));
            if (!box.IntersectRay(ray, out float d)) return false;
            d = Mathf.Max(0f, d);
            float step = Mathf.Max(0.02f, Mathf.Min(o.z, o.w) / Across * 0.5f);
            float longest = box.size.magnitude;
            for (float gone = 0f; gone <= longest; gone += step)
            {
                Vector3 p = ray.GetPoint(d + gone);
                if (p.y < 0f) return false;
                if (Top(m, p.x, p.z, slack) + slack >= p.y && Top(m, p.x, p.z, slack) > 0f)
                {
                    distance = d + gone;
                    return true;
                }
            }
            return false;
        }

        /// <summary>The highest point within <paramref name="slack"/> of a place, metres; 0 where there is nothing.</summary>
        private static float Top(PaintedBuildingModel m, float x, float z, float slack)
        {
            var o = m.shapeOver;
            int x0 = Square(x - slack - o.x, o.z), x1 = Square(x + slack - o.x, o.z);
            int z0 = Square(z - slack - o.y, o.w), z1 = Square(z + slack - o.y, o.w);
            int best = 0;
            for (int j = Mathf.Max(0, z0); j <= Mathf.Min(Across - 1, z1); j++)
                for (int i = Mathf.Max(0, x0); i <= Mathf.Min(Across - 1, x1); i++)
                    best = Mathf.Max(best, m.shape[j * Across + i]);
            return best * Step;
        }

        private static int Square(float along, float size) => Mathf.FloorToInt(along / size * Across);
    }
}
