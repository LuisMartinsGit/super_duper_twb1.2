// CurseLattice.cs
// THE TRIANGLES cursed ground comes in (Territory_Claims.md §6.9.1, 2026-12-26).
//
// The whole map is covered with triangles, no two alike, so that the curse ends
// in broken crystal edges at every angle and never in the steps of a square
// grid. CurseGroundSystem keeps which of them are cursed, CurseField draws the
// curse's edge along their very sides. On average one is as much ground as one
// build cell (4 m²), so what is counted or paid by the cell means what it did
// when the cells were squares.
//
//        1___3___5
//        /\2/\4/\         They come in STRIPS. Along a strip the triangles point
//       /0_\/_2\/_4\      up and down by turns, so the three neighbours of one
//                         follow from its place: the one before, the one after,
// and the one below it if it points up, above it if it points down. Only the
// corners are out of line: each is pushed off its place by numbers of its own,
// and whole rows of them drift slowly to and fro, so that no direction runs
// through the map.
//
// A map always has the same triangles: nothing here depends on the match, so
// nothing is saved. Whole numbers, plain arithmetic and square roots only, for
// every lockstep peer to get the same corners to the last bit.

using Unity.Mathematics;

namespace TheWaningBorder.Border
{
    public sealed class CurseLattice
    {
        /// <summary>Side of a triangle whose corners stand in line, metres: as much ground as one build cell.</summary>
        public const float Side = 3.04f;
        /// <summary>How deep a strip of them is.</summary>
        public const float Depth = Side * 0.8660254f;

        private const float Push = 0.28f * Side;    // how far a corner is pushed off its place at most
        private const float Drift = 2.5f;           // how far a row drifts at most, along the map and across it
        private const float DriftOver = 35f;        // from one bend of a row to the next
        private const float Rim = 1.6f;             // how far outside a circle the corners of its cells may stand (Reach)
        private const float Astray = 1.5f * Drift + Push;   // no corner stands farther from its place than this
        private const float Square = 2f;            // side of the squares the search for a point starts from
        private const int Margin = 4;               // sides and strips beyond the map, all round it

        /// <summary>The map: its south-west corner, and how large it is.</summary>
        public readonly float2 Min, Size;
        /// <summary>Triangles in a strip, and strips. Cell = strip * Width + place in the strip.</summary>
        public readonly int Width, Height;
        /// <summary>The squares of 2 m that SquareAt answers in.</summary>
        public readonly int SquaresX, SquaresZ;
        private readonly float2[] _corners;         // row by row, from the south
        private readonly int[] _home;               // by square: the cell its middle lies in

        private static CurseLattice _last;

        /// <summary>The triangles over a map.</summary>
        public static CurseLattice Over(float2 min, float2 size)
        {
            if (_last == null || math.any(_last.Min != min) || math.any(_last.Size != size)) _last = new CurseLattice(min, size);
            return _last;
        }

        private CurseLattice(float2 min, float2 size)
        {
            Min = min;
            Size = size;
            Width = 2 * ((int)math.ceil(size.x / Side) + 2 * Margin);
            Height = (int)math.ceil(size.y / Depth) + 2 * Margin;
            int row = Width / 2 + 1;
            _corners = new float2[row * (Height + 1)];
            for (int i = 0; i < _corners.Length; i++) _corners[i] = min + Place(i % row, i / row);

            SquaresX = (int)math.ceil(size.x / Square);
            SquaresZ = (int)math.ceil(size.y / Square);
            _home = new int[SquaresX * SquaresZ];
            int cell = 0;
            for (int z = 0; z < SquaresZ; z++)
            {
                if (z > 0) cell = _home[(z - 1) * SquaresX];
                for (int x = 0; x < SquaresX; x++)
                    _home[z * SquaresX + x] = cell = Seek(cell, min + (new float2(x, z) + 0.5f) * Square);
            }
        }

        // ── Corners ──────────────────────────────────────────────────────

        /// <summary>Where corner x of row y stands, from the map's corner.</summary>
        private static float2 Place(int x, int y)
        {
            var p = new float2(x - Margin + (y & 1) * 0.5f, y - Margin) * new float2(Side, Depth);
            float2 n = Numbers(x, y, 0x51u);
            p += n * math.sqrt(1f - 0.5f * n.yx * n.yx) * Push;       // the square of all pairs, drawn in to a round
            // The drift: numbers at points far apart, and smoothly from one to the next.
            float2 at = p / DriftOver, c = math.floor(at), f = at - c;
            int2 i = (int2)c;
            f = f * f * (3f - 2f * f);
            return p + Drift * math.lerp(
                math.lerp(Numbers(i.x, i.y, 0xD7u), Numbers(i.x + 1, i.y, 0xD7u), f.x),
                math.lerp(Numbers(i.x, i.y + 1, 0xD7u), Numbers(i.x + 1, i.y + 1, 0xD7u), f.x), f.y);
        }

        /// <summary>Two numbers from -1 to 1 that belong to (x, y).</summary>
        private static float2 Numbers(int x, int y, uint salt)
        {
            uint h = CurseGroundSystem.Mix(CurseGroundSystem.Mix((uint)x, (uint)y), salt);
            return new float2(h & 0xFFFFu, h >> 16) / 32767.5f - 1f;
        }

        /// <summary>Does the triangle at place x of strip y point up?</summary>
        public static bool PointsUp(int x, int y) => ((x + y) & 1) == 0;

        /// <summary>Which corners a cell has, turning left. Side 0 runs from a to b and lies level,
        /// side 1 from b to c, side 2 from c to a.</summary>
        public static void CornersOf(int cell, int width, out int a, out int b, out int c)
        {
            int x = cell % width, y = cell / width, row = width / 2 + 1, low = y * row, high = low + row;
            if (PointsUp(x, y)) { a = low + (x >> 1); b = a + 1; c = high + ((x + 1) >> 1); }
            else { b = high + (x >> 1); a = b + 1; c = low + ((x + 1) >> 1); }
        }

        /// <summary>The cell across a side, -1 where the lattice ends.</summary>
        public static int Beside(int cell, int side, int width, int height)
        {
            int x = cell % width, y = cell / width, step = PointsUp(x, y) ? 1 : -1;
            if (side == 0) y -= step;
            else x += side == 1 ? step : -step;
            return (uint)x < (uint)width && (uint)y < (uint)height ? y * width + x : -1;
        }

        public int Count => Width * Height;
        public int CornerCount => _corners.Length;
        public float2 Corner(int corner) => _corners[corner];

        public void Corners(int cell, out float2 a, out float2 b, out float2 c)
        {
            CornersOf(cell, Width, out int i, out int j, out int k);
            a = _corners[i];
            b = _corners[j];
            c = _corners[k];
        }

        public float2 Centre(int cell)
        {
            Corners(cell, out var a, out var b, out var c);
            return (a + b + c) / 3f;
        }

        // ── Points ───────────────────────────────────────────────────────

        /// <summary>The square of 2 m a point lies in, -1 off the map.</summary>
        public int SquareAt(float x, float z)
        {
            int sx = (int)math.floor((x - Min.x) / Square), sz = (int)math.floor((z - Min.y) / Square);
            return (uint)sx < (uint)SquaresX && (uint)sz < (uint)SquaresZ ? sz * SquaresX + sx : -1;
        }

        /// <summary>The squares of 2 m on the map that a rectangle touches, both ends included.</summary>
        public void Squares(float2 low, float2 high, out int2 from, out int2 to)
        {
            from = math.max((int2)math.floor((low - Min) / Square), 0);
            to = math.min((int2)math.floor((high - Min) / Square), new int2(SquaresX - 1, SquaresZ - 1));
        }

        /// <summary>The cell a point lies in, -1 off the map.</summary>
        public int At(float x, float z)
        {
            int square = SquareAt(x, z);
            return square < 0 ? -1 : Seek(_home[square], new float2(x, z));
        }

        /// <summary>From a cell to the one the point lies in, each time over the side it is farthest beyond.</summary>
        private int Seek(int cell, float2 p)
        {
            for (int n = 0; n < Count; n++)
            {
                Corners(cell, out var a, out var b, out var c);
                float ab = Beyond(p, a, b), bc = Beyond(p, b, c), ca = Beyond(p, c, a);
                if (ab <= 0f && bc <= 0f && ca <= 0f) break;
                int next = Beside(cell, ab >= bc && ab >= ca ? 0 : bc >= ca ? 1 : 2, Width, Height);
                if (next < 0) break;
                cell = next;
            }
            return cell;
        }

        /// <summary>Is a point inside a triangle whose corners turn left, or on its sides?</summary>
        public static bool Inside(float2 p, float2 a, float2 b, float2 c) => Beyond(p, a, b) <= 0f && Beyond(p, b, c) <= 0f && Beyond(p, c, a) <= 0f;

        /// <summary>More than nothing on the right of the line from a to b, the more the farther.</summary>
        private static float Beyond(float2 p, float2 a, float2 b) => (p.x - a.x) * (b.y - a.y) - (p.y - a.y) * (b.x - a.x);

        // ── Circles ──────────────────────────────────────────────────────

        /// <summary>
        /// How wide a circle round a point must be for a cell to belong to it, metres.
        /// A circle takes the cells whose corners ALL lie in it or a little outside: so its
        /// rim is a line from corner to corner and has no teeth, as it would if each cell
        /// went by its middle; and its cells are as much ground as the circle itself.
        /// </summary>
        public float Reach(int cell, float2 p)
        {
            Corners(cell, out var a, out var b, out var c);
            return math.sqrt(math.max(math.distancesq(a, p), math.max(math.distancesq(b, p), math.distancesq(c, p)))) - Rim;
        }

        /// <summary>The same for one corner: a cell belongs to a circle when its corners do.</summary>
        public float CornerReach(int corner, float2 p) => math.distance(_corners[corner], p) - Rim;

        /// <summary>The strips (y) and the places in them (x) where cells of a circle can lie, both ends included.</summary>
        public void Window(float2 p, float radius, out int2 from, out int2 to)
        {
            float r = radius + Rim + Astray + Side;
            float2 at = p - Min + Margin * new float2(Side, Depth), step = new float2(0.5f * Side, Depth);
            from = math.max((int2)math.floor((at - r) / step), 0);
            to = math.min((int2)math.floor((at + r) / step), new int2(Width - 1, Height - 1));
        }
    }
}
