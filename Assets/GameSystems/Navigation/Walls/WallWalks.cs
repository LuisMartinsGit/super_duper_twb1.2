// WallWalks.cs
// THE WALL-WALK of a level 3 wall (docs/Design/Age_1_Alanthor.md § The
// wall-walk): a deck six metres up, planned and walked exactly like the bridge
// decks of a map with overpasses (NavDeckNodes,
// docs/Design/Navigation_And_Formations.md § 5). What a wall adds to that is
// here:
//
//   * its decks come and go with the match: a stretch when it is finished, a
//     breach when it falls. WallWalkSystem says which there are; MapWallWalks
//     puts them on the grid, cell by cell, and touches only what changed.
//   * nobody walks up to one from the ground: the ways up are the LIFTS in its
//     hubs, towers, engine towers and gates, for its owner's side, and the
//     rubble of a breach, for anyone. A lift joins the ground cells before its
//     doors to the cells of the walk it comes out on: one more step for the
//     planner (NavDeckNodes.LiftAt), a ride for whoever takes it
//     (WallLiftSystem).
//
// Every cell of a walk is an OVER cell (NavDeckNodes.Over): the ground under it
// is masonry, or the passage of a gate, and the walk has a node of its own.
//
// Deterministic: built from the pieces in a fixed order, on every peer alike.
// Main thread only; jobs read the arrays through the blittable views.

using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace TheWaningBorder.Navigation
{
    /// <summary>One stretch of wall-walk: what one finished piece of a wall carries.</summary>
    public struct WallWalkPiece
    {
        public float2 At;           // its middle
        public float2 Along;        // the way the wall runs, unit length
        public float HalfLong;      // half its length along the wall; the radius of a round one
        public float HalfWide;      // half the width of the walk; 0: it is round (a hub's top)
        public float Y0, Y1;        // how high the walk is at its two ends
        public byte Owner;          // faction index

        public bool Covers(float x, float z, float along = 0f, float across = 0f)
        {
            float dx = x - At.x, dz = z - At.y;
            if (HalfWide <= 0f) { float r = HalfLong + across; return dx * dx + dz * dz <= r * r; }
            return math.abs(dx * Along.x + dz * Along.y) <= HalfLong + along
                && math.abs(dx * Along.y - dz * Along.x) <= HalfWide + across;
        }

        public float HeightAt(float x, float z)
        {
            float t = ((x - At.x) * Along.x + (z - At.y) * Along.y) / math.max(0.01f, HalfLong) * 0.5f + 0.5f;
            return math.lerp(Y0, Y1, math.clamp(t, -0.2f, 1.2f));
        }
    }

    /// <summary>A way up to a walk, as the wall has it (WallWalkSystem).</summary>
    public struct WallWalkWay
    {
        public float2 Up;           // where one comes out on the walk
        public float2 Along;        // the way the wall runs there, unit length
        public float Across, Ends;  // metres from Up to where the closed ground ends: to either side of the wall, and along it (0: no door there)
        public float2 Down;         // a breach: the middle of the gap
        public float Gap;           // a breach: half its length; 0: a lift
        public byte Owner;          // faction index, or NavLift.Anyone

        /// <summary>The same way as before? (Its lift keeps its number.)</summary>
        public ulong Key()
        {
            unchecked
            {
                uint4 v = math.asuint(new float4(math.round(Up * 8f), math.round(Down * 8f)));
                ulong h = 1469598103934665603UL;
                h = (h ^ v.x) * 1099511628211UL;
                h = (h ^ v.y) * 1099511628211UL;
                h = (h ^ (Gap > 0f ? v.z : 0u)) * 1099511628211UL;
                h = (h ^ (Gap > 0f ? v.w : 1u)) * 1099511628211UL;
                return (h ^ Owner) * 1099511628211UL;
            }
        }
    }

    /// <summary>The same way on the grid. A number without doors is not in use.</summary>
    public struct NavLift
    {
        /// <summary>Owner of a way everybody may take.</summary>
        public const byte Anyone = 0xFF;

        public int Plates, PlateCount;      // its cells of the walk, in NavDeckNodes.LiftCells
        public int Doors, DoorCount;        // the ground cells before its doors, or in the gap
        public float2 Up;                   // where it comes out
        public byte Owner;                  // faction index, or Anyone
        public byte Climbed;                // 1: rubble one climbs over
    }

    /// <summary>The walks' heights, for whoever walks on them: part of NavSurface.</summary>
    public struct WallWalkView
    {
        [ReadOnly] public NativeArray<ushort> PieceAt;      // per nav cell: 1 + its piece, 0: no walk
        [ReadOnly] public NativeArray<WallWalkPiece> Pieces;
        public int Width, Height;
        public float CellSize;
        public float2 Origin;
        public byte Any;

        /// <summary>World Y of the wall-walk at (x, z), and whose it is. False where there is none.</summary>
        public bool TryGetHeight(float x, float z, out float y, out byte owner)
        {
            y = 0f;
            owner = 0;
            if (Any == 0) return false;
            int cx = (int)math.floor((x - Origin.x) / CellSize), cz = (int)math.floor((z - Origin.y) / CellSize);
            if (cx < 0 || cz < 0 || cx >= Width || cz >= Height) return false;
            if (On(cz * Width + cx, x, z, out y, out owner)) return true;
            // The cell belongs to one stretch, the point may lie on the next.
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = cx + dx, nz = cz + dz;
                    if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= Width || nz >= Height) continue;
                    if (On(nz * Width + nx, x, z, out y, out owner)) return true;
                }
            return false;
        }

        // Two stretches meet with a lap, so that a bend leaves no slit.
        private const float Lap = 0.3f, Rim = 0.02f;

        private bool On(int cell, float x, float z, out float y, out byte owner)
        {
            y = 0f;
            owner = 0;
            int i = PieceAt[cell] - 1;
            if (i < 0) return false;
            var p = Pieces[i];
            if (!p.Covers(x, z, Lap, Rim)) return false;
            y = p.HeightAt(x, z);
            owner = p.Owner;
            return true;
        }
    }

    /// <summary>Which wall-walks there are, and their heights.</summary>
    public static class WallWalks
    {
        /// <summary>Deck nodes kept for walls: about 1200 modules and 200 hubs. Beyond
        /// it a stretch gets no walk; nothing else changes.</summary>
        public const int Nodes = 16384;
        /// <summary>Lifts and breaches at one time.</summary>
        public const int Lifts = 2048;

        private static NativeList<WallWalkPiece> s_pieces;
        private static NativeList<WallWalkWay> s_ways;
        private static NativeArray<ushort> s_pieceAt;
        private static NativeArray<WallWalkPiece> s_noPieces;
        private static NativeArray<ushort> s_nowhere;
        private static NavGridSingleton s_grid;
        private static bool s_mapped, s_quitHooked;
        private static int s_wanted, s_done;

        /// <summary>There is a wall-walk on the map.</summary>
        public static bool Any => s_mapped && s_pieces.IsCreated && s_pieces.Length > 0;

        /// <summary>WallWalkSystem has found others than are on the grid.</summary>
        public static bool Waiting => s_wanted != s_done;

        /// <summary>Bumped when the walks on the grid have changed.</summary>
        public static int Version => s_done;

        /// <summary>From now on the walls carry these. They are on the grid when GoalFlowFieldSystem has put them there.</summary>
        public static void Want(NativeList<WallWalkPiece> pieces, NativeList<WallWalkWay> ways)
        {
            Allocate();
            s_next.CopyFrom(pieces.AsArray());
            s_nextWays.CopyFrom(ways.AsArray());
            s_wanted++;
        }

        // What Want was told; it becomes s_pieces when it is put on the grid, so that heights and cells never disagree.
        private static NativeList<WallWalkPiece> s_next;
        private static NativeList<WallWalkWay> s_nextWays;

        private static void Allocate()
        {
            if (!s_quitHooked) { s_quitHooked = true; Application.quitting += Dispose; }
            if (!s_pieces.IsCreated) s_pieces = new NativeList<WallWalkPiece>(64, Allocator.Persistent);
            if (!s_ways.IsCreated) s_ways = new NativeList<WallWalkWay>(64, Allocator.Persistent);
            if (!s_next.IsCreated) s_next = new NativeList<WallWalkPiece>(64, Allocator.Persistent);
            if (!s_nextWays.IsCreated) s_nextWays = new NativeList<WallWalkWay>(64, Allocator.Persistent);
            if (!s_noPieces.IsCreated) s_noPieces = new NativeArray<WallWalkPiece>(1, Allocator.Persistent);
            if (!s_nowhere.IsCreated) s_nowhere = new NativeArray<ushort>(1, Allocator.Persistent);
        }

        /// <summary>Nothing is left of the match before (NavDeckField starts afresh).</summary>
        internal static void Clear()
        {
            if (s_pieceAt.IsCreated) s_pieceAt.Dispose();
            if (s_pieces.IsCreated) s_pieces.Clear();
            if (s_ways.IsCreated) s_ways.Clear();
            s_mapped = false;
        }

        /// <summary>A new match begins, as if there had been none before. The old walks are not taken down like those of a wall
        /// that falls: that is a change of the ground (GoalFlowFieldSystem.ForgetWalks), which whoever plays his first match does not
        /// have, so that he and a replay would part from the others at the first step. No job may be reading them.</summary>
        internal static void Forget()
        {
            Allocate();
            s_next.Clear();
            s_nextWays.Clear();
            Clear();
            s_wanted = s_done;                              // nothing waits, and nobody has to look again
        }

        /// <summary>What NavDeckField.MapWalls works from: the pieces and ways to be, and the map of which piece lies over a cell.</summary>
        internal static void Take(in NavGridSingleton grid, out NativeArray<WallWalkPiece> pieces, out NativeArray<WallWalkWay> ways, out NativeArray<ushort> pieceAt)
        {
            Allocate();
            int n = grid.Width * grid.Height;
            if (!s_pieceAt.IsCreated || s_pieceAt.Length != n)
            {
                if (s_pieceAt.IsCreated) s_pieceAt.Dispose();
                s_pieceAt = new NativeArray<ushort>(n, Allocator.Persistent);
            }
            s_pieces.CopyFrom(s_next.AsArray());
            s_ways.CopyFrom(s_nextWays.AsArray());
            s_grid = grid;
            s_mapped = true;
            s_done = s_wanted;
            pieces = s_pieces.AsArray();
            ways = s_ways.AsArray();
            pieceAt = s_pieceAt;
        }

        public static WallWalkView View()
        {
            Allocate();
            bool any = Any;
            return new WallWalkView
            {
                PieceAt = any ? s_pieceAt : s_nowhere,
                Pieces = any ? s_pieces.AsArray() : s_noPieces,
                Width = s_grid.Width,
                Height = s_grid.Height,
                CellSize = s_grid.CellSize,
                Origin = s_grid.Origin.xz,
                Any = (byte)(any ? 1 : 0),
            };
        }

        /// <summary>World Y of the wall-walk at (x, z). False where there is none.</summary>
        public static bool TryGetHeight(float x, float z, out float y)
        {
            y = 0f;
            return Any && View().TryGetHeight(x, z, out y, out _);
        }

        /// <summary>The wall-walk at (x, z) and the faction it belongs to.</summary>
        public static bool TryGet(float x, float z, out float y, out Faction owner)
        {
            y = 0f;
            owner = default;
            if (!Any || !View().TryGetHeight(x, z, out y, out byte o)) return false;
            owner = (Faction)o;
            return true;
        }

        /// <summary>Does this errand end on a wall-walk?</summary>
        public static bool LeadsUp(in DesiredDestination goal)
            => goal.Has != 0 && TryGetHeight(goal.Position.x, goal.Position.z, out float y) && goal.Position.y > y - NavDeckNodes.LedgeDrop;

        public static void Dispose()
        {
            if (s_pieceAt.IsCreated) s_pieceAt.Dispose();
            if (s_pieces.IsCreated) s_pieces.Dispose();
            if (s_ways.IsCreated) s_ways.Dispose();
            if (s_next.IsCreated) s_next.Dispose();
            if (s_nextWays.IsCreated) s_nextWays.Dispose();
            if (s_noPieces.IsCreated) s_noPieces.Dispose();
            if (s_nowhere.IsCreated) s_nowhere.Dispose();
            s_mapped = false;
            s_wanted = s_done = 0;
        }
    }

    /// <summary>
    /// Puts the wall-walks on the grid. A cell keeps its node, and a way its
    /// number, for as long as there is a walk and a way there, so what is known
    /// about the rest of the wall stays true when a piece of it changes.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    internal struct MapWallWalksJob : IJob
    {
        [ReadOnly] public NativeArray<WallWalkPiece> Pieces;
        [ReadOnly] public NativeArray<WallWalkWay> Ways;
        [ReadOnly] public NativeArray<byte> Cost;           // the ground: a door opens onto free ground
        public int Width, Height;
        public float CellSize;
        public float2 Origin;
        public int FirstNode, NodeRoom;                     // the walls' part of the deck nodes, counted from Cells

        public NativeArray<byte> Kind, Weight, Near, Wall, OverEdge;
        public NativeArray<float> DeckY;
        public NativeArray<int> OverIndex, OverCell;
        public NativeArray<ushort> PieceAt, LiftOf;
        public NativeArray<NavLift> Lifts;
        public NativeArray<ulong> LiftKeys;                 // of the lifts in use, 0: free
        public NativeList<int> LiftCells;
        public NativeList<int> Mapped;                      // the cells with a walk, in order
        public NativeList<int> Free;                        // nodes that had a cell once
        public NativeList<int> NewNodes;                    // out: nodes that got another cell
        public NativeList<int> NewLifts;                    // out: numbers that name another way
        public NativeReference<int> High, LiftHigh;

        private struct Claim { public ushort Piece; public float Off; }

        public void Execute()
        {
            NewNodes.Clear();
            NewLifts.Clear();
            var claims = new NativeHashMap<int, Claim>(math.max(64, Pieces.Length * 16), Allocator.Temp);
            for (int i = 0; i < Pieces.Length && i < ushort.MaxValue - 1; i++) Lay(i, claims);
            var now = claims.GetKeyArray(Allocator.Temp);
            now.Sort();

            var touched = new NativeList<int>(256, Allocator.Temp);
            int a = 0, b = 0;
            var kept = new NativeList<int>(now.Length, Allocator.Temp);
            while (a < Mapped.Length || b < now.Length)
            {
                int was = a < Mapped.Length ? Mapped[a] : int.MaxValue, cell = b < now.Length ? now[b] : int.MaxValue;
                if (was < cell) { Take(was); touched.Add(was); a++; continue; }
                if (cell < was)
                {
                    if (!Give(cell)) { b++; continue; }
                    touched.Add(cell);
                }
                else a++;
                b++;
                kept.Add(cell);
                var c = claims[cell];
                var p = Pieces[c.Piece];
                float2 at = Centre(cell);
                PieceAt[cell] = (ushort)(c.Piece + 1);
                Wall[cell] = (byte)(1 + p.Owner);
                DeckY[cell] = p.HeightAt(at.x, at.y);
                Weight[cell] = 1;
            }
            Mapped.Clear();
            Mapped.AddRange(kept.AsArray());

            for (int i = 0; i < LiftCells.Length; i++) { LiftOf[LiftCells[i]] = 0; touched.Add(LiftCells[i]); }
            LiftCells.Clear();
            Way();
            for (int i = 0; i < LiftCells.Length; i++) touched.Add(LiftCells[i]);
            for (int i = 0; i < touched.Length; i++) Round(touched[i]);
            for (int i = 0; i < Mapped.Length; i++) Edge(Mapped[i]);
            Breach();
        }

        private float2 Centre(int cell) => Origin + (new float2(cell % Width, cell / Width) + 0.5f) * CellSize;

        private void Box(float2 at, float reach, out int x0, out int z0, out int x1, out int z1)
        {
            x0 = math.max(0, (int)math.floor((at.x - reach - Origin.x) / CellSize));
            z0 = math.max(0, (int)math.floor((at.y - reach - Origin.y) / CellSize));
            x1 = math.min(Width - 1, (int)math.floor((at.x + reach - Origin.x) / CellSize));
            z1 = math.min(Height - 1, (int)math.floor((at.y + reach - Origin.y) / CellSize));
        }

        /// <summary>Every cell the walk covers any part of (the passability mask takes a bridge's cells the same way) goes to the
        /// stretch whose middle it lies nearest to.</summary>
        private void Lay(int i, NativeHashMap<int, Claim> claims)
        {
            var p = Pieces[i];
            Box(p.At, math.sqrt(p.HalfLong * p.HalfLong + p.HalfWide * p.HalfWide) + CellSize, out int x0, out int z0, out int x1, out int z1);
            float o = CellSize * 0.35f;
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int cell = z * Width + x;
                    // Under a bridge there is no room for a second deck.
                    if (Kind[cell] != NavDeckNodes.Plain && Wall[cell] == 0) continue;
                    float2 c = Centre(cell);
                    bool middle = p.Covers(c.x, c.y);
                    if (!middle && !p.Covers(c.x - o, c.y) && !p.Covers(c.x + o, c.y) && !p.Covers(c.x, c.y - o) && !p.Covers(c.x, c.y + o)) continue;
                    float2 d = c - p.At;
                    float off = (p.HalfWide <= 0f ? math.length(d) - 2f * p.HalfLong : math.abs(math.dot(d, p.Along))) + (middle ? 0f : 100f);
                    if (claims.TryGetValue(cell, out var had) && had.Off <= off) continue;
                    claims[cell] = new Claim { Piece = (ushort)i, Off = off };
                }
        }

        private bool Give(int cell)
        {
            int node;
            if (Free.Length > 0) { node = Free[Free.Length - 1]; Free.RemoveAt(Free.Length - 1); }
            else if (High.Value < NodeRoom) { node = FirstNode + High.Value; High.Value = High.Value + 1; }
            else return false;
            Kind[cell] = NavDeckNodes.Over;
            OverIndex[cell] = node;
            OverCell[node] = cell;
            NewNodes.Add(node);
            return true;
        }

        private void Take(int cell)
        {
            Free.Add(OverIndex[cell]);
            Kind[cell] = NavDeckNodes.Plain;
            OverIndex[cell] = -1;
            DeckY[cell] = NavDeckNodes.NoDeck;
            Wall[cell] = 0;
            Weight[cell] = 0;
            PieceAt[cell] = 0;
        }

        // ── The ways up ────────────────────────────────────────────────

        private void Way()
        {
            var known = new NativeHashMap<ulong, int>(LiftHigh.Value + 1, Allocator.Temp);
            for (int i = 0; i < LiftHigh.Value; i++)
                if (LiftKeys[i] != 0) known.TryAdd(LiftKeys[i], i);
            var used = new NativeHashSet<int>(Ways.Length + 1, Allocator.Temp);
            var number = new NativeArray<int>(Ways.Length, Allocator.Temp);
            for (int i = 0; i < Ways.Length; i++)
                number[i] = known.TryGetValue(Ways[i].Key(), out int n) && used.Add(n) ? n : -1;
            for (int i = 0; i < LiftHigh.Value; i++)
                if (!used.Contains(i)) { LiftKeys[i] = 0; Lifts[i] = default; }
            int free = 0;
            for (int i = 0; i < Ways.Length; i++)
            {
                if (number[i] >= 0) continue;
                while (free < Lifts.Length && (LiftKeys[free] != 0 || used.Contains(free))) free++;
                if (free >= Lifts.Length) break;
                number[i] = free;
                used.Add(free);
                NewLifts.Add(free);
                if (free >= LiftHigh.Value) LiftHigh.Value = free + 1;
            }
            for (int i = 0; i < Ways.Length; i++)
            {
                if (number[i] < 0) continue;
                var w = Ways[i];
                LiftKeys[number[i]] = w.Key();
                Lifts[number[i]] = Open(number[i], in w);
            }
        }

        private const float Plate = 1.2f;                   // metres round the place one comes out at

        private NavLift Open(int number, in WallWalkWay w)
        {
            var lift = new NavLift { Up = w.Up, Owner = w.Owner, Climbed = (byte)(w.Gap > 0f ? 1 : 0), Plates = LiftCells.Length };
            // Its cells of the walk; the nearest one where the walk only just reaches it.
            Box(w.Up, Plate + CellSize, out int x0, out int z0, out int x1, out int z1);
            int nearest = -1;
            float best = (Plate + CellSize) * (Plate + CellSize);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int cell = z * Width + x;
                    if (Wall[cell] == 0 || LiftOf[cell] != 0) continue;
                    float d = math.distancesq(Centre(cell), w.Up);
                    if (d < best) { best = d; nearest = cell; }
                    if (d > Plate * Plate) continue;
                    LiftCells.Add(cell);
                    LiftOf[cell] = (ushort)(number + 1);
                }
            if (LiftCells.Length == lift.Plates && nearest >= 0) { LiftCells.Add(nearest); LiftOf[nearest] = (ushort)(number + 1); }
            lift.PlateCount = LiftCells.Length - lift.Plates;
            lift.Doors = LiftCells.Length;
            if (lift.PlateCount == 0) return lift;

            float2 side = new float2(w.Along.y, -w.Along.x), at = w.Gap > 0f ? w.Down : w.Up;
            const float Deep = 1.5f, Broad = 1.25f;
            Box(at, w.Gap > 0f ? w.Gap + 4f : math.max(w.Across, w.Ends) + Deep + CellSize, out x0, out z0, out x1, out z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int cell = z * Width + x;
                    if (Cost[cell] >= NavCostField.CostConditional || Kind[cell] != NavDeckNodes.Plain || LiftOf[cell] != 0) continue;
                    float2 d = Centre(cell) - at;
                    float u = math.abs(math.dot(d, w.Along)), v = math.abs(math.dot(d, side));
                    bool there = w.Gap > 0f
                        ? u <= w.Gap && v <= 1.6f
                        : (v > w.Across && v <= w.Across + Deep && u <= Broad) || (w.Ends > 0f && u > w.Ends && u <= w.Ends + Deep && v <= Broad);
                    if (!there) continue;
                    LiftCells.Add(cell);
                    LiftOf[cell] = (ushort)(number + 1);
                }
            lift.DoorCount = LiftCells.Length - lift.Doors;
            return lift;
        }

        /// <summary>What is reached over the rubble of a breach: along the walk from where one comes up, as far as it goes.</summary>
        private void Breach()
        {
            var reached = new NativeList<int>(64, Allocator.Temp);
            for (int i = 0; i < LiftHigh.Value; i++)
            {
                var way = Lifts[i];
                if (way.Climbed == 0 || way.DoorCount == 0) continue;
                for (int k = 0; k < way.PlateCount; k++) Reach(LiftCells[way.Plates + k], ref reached);
            }
            for (int i = 0; i < reached.Length; i++)
            {
                int cell = reached[i], cx = cell % Width, cz = cell / Width;
                for (int z = math.max(0, cz - 1); z <= math.min(Height - 1, cz + 1); z++)
                    for (int x = math.max(0, cx - 1); x <= math.min(Width - 1, cx + 1); x++)
                    {
                        int next = z * Width + x;
                        if (Wall[next] != 0 && math.abs(DeckY[next] - DeckY[cell]) <= NavDeckNodes.Join) Reach(next, ref reached);
                    }
            }
        }

        private void Reach(int cell, ref NativeList<int> reached)
        {
            if ((Wall[cell] & NavDeckNodes.Breached) != 0) return;
            Wall[cell] = (byte)(Wall[cell] | NavDeckNodes.Breached);
            reached.Add(cell);
        }

        // ── What the neighbours know ───────────────────────────────────

        /// <summary>Near of a cell and of those round it: a deck or a way up is close, so the two levels' rule holds.</summary>
        private void Round(int cell)
        {
            int cx = cell % Width, cz = cell / Width;
            for (int z = math.max(0, cz - 1); z <= math.min(Height - 1, cz + 1); z++)
                for (int x = math.max(0, cx - 1); x <= math.min(Width - 1, cx + 1); x++)
                {
                    int at = z * Width + x;
                    bool near = LiftOf[at] != 0;
                    for (int oz = math.max(0, z - 1); oz <= math.min(Height - 1, z + 1) && !near; oz++)
                        for (int ox = math.max(0, x - 1); ox <= math.min(Width - 1, x + 1) && !near; ox++)
                            near = Kind[oz * Width + ox] != NavDeckNodes.Plain;
                    Near[at] = (byte)(near ? 1 : 0);
                }
        }

        private void Edge(int cell)
        {
            int x = cell % Width, z = cell / Width;
            bool edge = x == 0 || z == 0 || x == Width - 1 || z == Height - 1;
            for (int oz = -1; oz <= 1 && !edge; oz++)
                for (int ox = -1; ox <= 1 && !edge; ox++)
                {
                    int j = cell + oz * Width + ox;
                    edge = Kind[j] == NavDeckNodes.Plain || math.abs(DeckY[j] - DeckY[cell]) > NavDeckNodes.Join;
                }
            OverEdge[OverIndex[cell]] = (byte)(edge ? 1 : 0);
        }
    }
}
