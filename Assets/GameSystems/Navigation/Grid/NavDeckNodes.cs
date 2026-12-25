// NavDeckNodes.cs
// OVERPASSES (2026-12-25, docs/Design/Navigation_And_Formations.md §5): the
// second walking level of a bridge deck (BridgeSurface) that passes HIGH over
// ground units walk on.
//
// A deck over a river or a chasm needs nothing special: nobody walks on what
// it spans, so each cell under it has ONE walking surface, the deck, and the
// planner knows it as a "deck-only" cell of the ground layer. Over an island
// the same deck crosses walkable ground, and there one cell has TWO surfaces
// nine metres apart. With one node a cell the planner took such a crossing
// for a junction: it sent armies on the bridge down to the island and armies
// on the island up to the bridge, and the integrator, which does know heights
// (GetSurfaceHeight, the ledge guard), refused every one of those steps.
//
// So exactly those cells get a second node, the DECK NODE. Everything else
// about them, the whole ground layer, stays as it was:
//
//   * node numbers 0 .. Cells-1 are the nav cells (z * Width + x); the deck
//     nodes follow, one for each over-cell, in cell order
//   * levels never mix: a step joins two deck surfaces, or a deck and a
//     LANDING (a cell where the deck lies on the ground), only where their
//     heights meet within a stride (Join). From open ground nobody steps onto
//     a deck, and from a deck nobody steps down beside it
//   * a unit's level is its height: above the middle between ground and deck
//     it is on the deck (OnDeck)
//
// OPT-IN PER MAP: at least one of its bridges is marked BridgeSurface.overpass.
// On every other map, with bridges or without, the whole struct is inert
// (HasDecks 0) and every reader takes the code path it always had.
//
// Deterministic: built from the passability mask, the baked heightmap and the
// static deck pieces, in a fixed scan order, on every peer alike. Main thread
// only; jobs read the arrays through the blittable view.

using Unity.Burst;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Navigation
{
    /// <summary>Job-side view of the decks' second walking level.</summary>
    public struct NavDeckNodes
    {
        /// <summary>What a nav cell offers to walk on.</summary>
        public const byte Plain = 0;      // the ground, or nothing
        public const byte Landing = 1;    // a deck lying on walkable ground: both levels at once
        public const byte DeckOnly = 2;   // a deck over ground nobody can walk on
        public const byte Over = 3;       // walkable ground with a deck high above: two surfaces

        /// <summary>DeckY of a cell no deck covers.</summary>
        public const float NoDeck = float.MinValue;

        /// <summary>Two surfaces of neighbouring cells join when they lie
        /// within a stride: the integrator's own step-up rule.</summary>
        public const float Join = BridgeSurface.MountStepLimit;

        /// <summary>The deepest step down the integrator lets a unit take
        /// (UnitIntegratorSystem.MaxLedgeDrop): what is lower is an edge.</summary>
        public const float LedgeDrop = 2f;

        /// <summary>Farther apart than this, two units (or a unit and a
        /// surface) are on different levels. Well above any slope between
        /// neighbours, well below the free height under a deck.</summary>
        public const float LevelGap = 4f;

        [ReadOnly] public NativeArray<byte> Kind;        // per nav cell
        [ReadOnly] public NativeArray<float> DeckY;      // per nav cell, NoDeck where none
        [ReadOnly] public NativeArray<float> GroundY;    // per nav cell
        [ReadOnly] public NativeArray<byte> Weight;      // per nav cell: what walking its deck costs beyond the distance
        [ReadOnly] public NativeArray<byte> Near;        // per nav cell: 1 when it or a neighbour is not Plain
        [ReadOnly] public NativeArray<int> OverIndex;    // per nav cell: its deck node minus Cells, or -1
        [ReadOnly] public NativeArray<int> OverCell;     // per deck node: its nav cell
        [ReadOnly] public NativeArray<byte> OverEdge;    // per deck node: 1 at the deck's edge
        public int Width, Height, Cells, Count;
        public float CellSize;
        public float2 Origin;
        public byte HasDecks;

        /// <summary>Length of anything that holds one value a node.</summary>
        public int NodeCount => Cells + Count;

        /// <summary>Is somebody at height <paramref name="y"/> over this cell on
        /// the deck that passes over it? False everywhere but over-cells: where
        /// a cell has one surface there is nothing to ask.</summary>
        public bool OnDeck(int cell, float y)
            => Count > 0 && Kind[cell] == Over && y > (DeckY[cell] + GroundY[cell]) * 0.5f;

        /// <summary>The node somebody at height <paramref name="y"/> stands on.</summary>
        public int NodeAt(int cell, float y) => OnDeck(cell, y) ? Cells + OverIndex[cell] : cell;

        public int CellOf(int node) => node < Cells ? node : OverCell[node - Cells];

        /// <summary>Do steps from this node need the two levels' rule? Everywhere
        /// else the plain one holds (only asked when HasDecks).</summary>
        public bool NearDeck(int node) => node >= Cells || Near[node] != 0;

        /// <summary>Can there be a deck over this point? False = surely none
        /// (only asked when HasDecks).</summary>
        public bool NearDeck(float x, float z)
        {
            int c = CellAt(new float3(x, 0f, z));
            return c >= 0 && Near[c] != 0;
        }

        /// <summary>A node whose surface is a deck and nothing else.</summary>
        public bool IsDeckLevel(int node)
            => node >= Cells || (HasDecks != 0 && Kind[node] == DeckOnly);

        /// <summary>Does this goal lie on a deck (and not on the ground)?</summary>
        public bool GoalOnDeck(in NativeArray<byte> cost, int cell, float y)
            => HasDecks != 0
                ? Kind[cell] == DeckOnly || OnDeck(cell, y)
                : cost[cell] == NavCostField.CostBridgeDeckOnly;

        /// <summary>A cell the ground level does not have. The cost marker alone
        /// cannot say so: the curse writes its travel cost over it.</summary>
        public bool IsDeckOnly(int cell) => HasDecks != 0 && Kind[cell] == DeckOnly;

        /// <summary>
        /// Could somebody walking at height <paramref name="y"/> a few steps
        /// away stand in this cell? On its deck when that is no more than a
        /// stride higher, on its ground when that is no drop.
        /// <paramref name="groundOpen"/> is the caller's own verdict on what
        /// stands on the GROUND (walls, gates, buildings). For probes and
        /// tangents; whether a step may be taken is <see cref="Walk"/>'s to
        /// say. Only asked when HasDecks.
        /// </summary>
        public bool CanStand(int cell, float y, bool groundOpen)
        {
            byte k = Kind[cell];
            if (k != Plain && DeckY[cell] - y <= Join && y - DeckY[cell] <= LevelGap) return true;
            return groundOpen && k != DeckOnly && y - GroundY[cell] <= LedgeDrop;
        }

        /// <summary>The walking surface over a cell for somebody at
        /// <paramref name="y"/>: TerrainUtility.GetSurfaceHeight at the cell's
        /// centre.</summary>
        public float SurfaceAt(int cell, float y)
        {
            float g = GroundY[cell], d = DeckY[cell];
            return Kind[cell] != Plain && d > g && d - y <= Join ? d : g;
        }

        /// <summary>The nav cell under a point, or -1 off the grid.</summary>
        public int CellAt(float3 p)
        {
            int x = (int)math.floor((p.x - Origin.x) / CellSize);
            int z = (int)math.floor((p.z - Origin.y) / CellSize);
            return x < 0 || x >= Width || z < 0 || z >= Height ? -1 : z * Width + x;
        }

        /// <summary>
        /// Is somebody at <paramref name="pos"/> on the level the goal lies on?
        /// The XZ distance alone calls a unit under a bridge "arrived" at a
        /// point on it. Always true where the goal's cell has one surface.
        /// </summary>
        public bool OnLevelOf(float3 pos, float3 goal)
        {
            if (Count == 0) return true;
            int c = CellAt(goal);
            return c < 0 || Kind[c] != Over || OnDeck(c, pos.y) == OnDeck(c, goal.y);
        }

        // ── The two levels' one adjacency rule ─────────────────────────

        /// <summary>
        /// The node a step from <paramref name="node"/> into the neighbouring
        /// cell <paramref name="to"/> arrives at, or -1 when no surface joins
        /// the two. Symmetric. <paramref name="decks"/> false = the ground
        /// alone (no deck is entered). What stands on the ground there is not
        /// its business (<see cref="Open"/>).
        /// </summary>
        private int Step(int node, int to, bool decks)
        {
            byte kt = Kind[to];
            if (node >= Cells || Kind[node] == DeckOnly)
            {
                // On a deck: along it, or onto a landing.
                if (!decks || kt == Plain) return -1;
                if (math.abs(DeckY[to] - DeckY[CellOf(node)]) > Join) return -1;
                return kt == Over ? Cells + OverIndex[to] : to;
            }
            byte kf = Kind[node];
            if (kt == DeckOnly)
                return decks && kf == Landing && math.abs(DeckY[to] - DeckY[node]) <= Join ? to : -1;
            // Between a landing and the ground under the ramp that rises from
            // it: whoever takes that step is on the ramp, not under it.
            if (kt == Over && kf == Landing && math.abs(DeckY[to] - DeckY[node]) <= Join)
                return decks ? Cells + OverIndex[to] : -1;
            if (kt == Landing && kf == Over && math.abs(DeckY[to] - DeckY[node]) <= Join)
                return -1;
            return to;
        }

        /// <summary>For "faction": every gate counts as open.</summary>
        public const byte AnyGate = 0xFE;

        /// <summary>May this faction stand on the node? Nothing on the ground
        /// closes a deck; the ground is closed by walls, buildings and rock,
        /// and a gate admits its owner's team.</summary>
        public bool Open(in NativeArray<byte> cost, in NativeArray<byte> flags, int node, byte faction)
        {
            if (node >= Cells) return true;
            byte c = cost[node];
            if (c == NavCostField.CostImpassable) return false;
            if (c == NavCostField.CostConditional)
                return faction == AnyGate || Alliances.AreAlliedBurst((byte)(flags[node] & NavCostField.FlagOwnerMask), faction);
            return true;
        }

        private int OpenStep(in NativeArray<byte> cost, in NativeArray<byte> flags, int node, int to,
            byte faction, bool decks)
        {
            int n = Step(node, to, decks);
            return n >= 0 && Open(cost, flags, n, faction) ? n : -1;
        }

        /// <summary>
        /// The open node one of the eight steps from <paramref name="node"/>
        /// (whose cell is x, z) leads to, or -1. A diagonal needs both ways
        /// round its corner open AND arriving on the same surface, so nobody
        /// cuts from a landing's corner to a deck past the ground beside it.
        /// </summary>
        public int Walk(in NativeArray<byte> cost, in NativeArray<byte> flags, int node,
            int x, int z, int dx, int dz, byte faction, bool decks)
        {
            int nx = x + dx, nz = z + dz;
            if (nx < 0 || nx >= Width || nz < 0 || nz >= Height) return -1;
            int cell = nz * Width + nx;
            int to = OpenStep(cost, flags, node, cell, faction, decks);
            if (to < 0 || dx == 0 || dz == 0) return to;
            int a = OpenStep(cost, flags, node, z * Width + nx, faction, decks);
            if (a < 0 || OpenStep(cost, flags, a, cell, faction, decks) != to) return -1;
            int b = OpenStep(cost, flags, node, nz * Width + x, faction, decks);
            return b >= 0 && OpenStep(cost, flags, b, cell, faction, decks) == to ? to : -1;
        }

        /// <summary>
        /// May a walker step from one point to another less than a cell away?
        /// </summary>
        public bool MayStep(in NativeArray<byte> cost, in NativeArray<byte> flags,
            float3 from, float3 to, byte faction)
        {
            int c0 = CellAt(from), c1 = CellAt(to);
            if (c1 < 0) return false;
            if (c0 == c1 || c0 < 0) return true;
            int x = c0 % Width, z = c0 / Width;
            int dx = c1 % Width - x, dz = c1 / Width - z;
            if (math.max(math.abs(dx), math.abs(dz)) > 1) return false;
            return Walk(cost, flags, NodeAt(c0, from.y), x, z, dx, dz, faction, true) >= 0;
        }

        /// <summary>
        /// GoalFlowQuant.CanSee / FlowFollowSystem's line of sight on two
        /// levels: is the straight line from one node to the other a walk
        /// along surfaces that join, ending on the goal's own? A line along a
        /// deck is one (its sides are not left by it), a line from the ground
        /// up through a deck's side is not.
        /// </summary>
        public bool CanSee(in NativeArray<byte> cost, in NativeArray<byte> flags, int from, int to, byte faction)
        {
            int c0 = CellOf(from), c1 = CellOf(to);
            int x = c0 % Width, z = c0 / Width, x1 = c1 % Width, z1 = c1 / Width;
            if (!Open(cost, flags, from, faction)) return false;
            int dx = math.abs(x1 - x), dz = math.abs(z1 - z);
            int sx = x < x1 ? 1 : -1, sz = z < z1 ? 1 : -1;
            int err = dx - dz, node = from;
            int maxSteps = Width + Height;
            for (int step = 0; step < maxSteps; step++)
            {
                if (x == x1 && z == z1) return node == to;
                int e2 = err * 2;
                bool stepX = e2 > -dz, stepZ = e2 < dx;
                int mx = stepX ? sx : 0, mz = stepZ ? sz : 0;
                node = Walk(cost, flags, node, x, z, mx, mz, faction, true);
                if (node < 0) return false;
                if (stepX) { err -= dz; x += sx; }
                if (stepZ) { err += dx; z += sz; }
            }
            return false;
        }

        // ── Goals on a deck ────────────────────────────────────────────

        /// <summary>Heights this far below zero still get a band of their own.</summary>
        private const int BandsBelowZero = 32;

        /// <summary>
        /// The field variant (GoalFlowKey.Variant) of a goal ON this cell's
        /// deck: one for each height band of <see cref="LevelGap"/>, so the
        /// goals of two decks that cross over one 8 m bucket never share a
        /// field.
        /// </summary>
        public byte DeckVariant(int cell)
            => (byte)(GoalFlowKey.VariantDeck
                + math.clamp((int)math.floor(DeckY[cell] / LevelGap) + BandsBelowZero, 0, 250));

        /// <summary>Is this cell's deck one a field of that variant may start
        /// from?</summary>
        public bool InDeckVariant(int cell, byte variant)
        {
            byte k = Kind[cell];
            if (k != DeckOnly && k != Over) return false;
            float middle = (variant - GoalFlowKey.VariantDeck - BandsBelowZero + 0.5f) * LevelGap;
            return math.abs(DeckY[cell] - middle) <= LevelGap;
        }

        /// <summary>
        /// The field variants a goal asks for, first to last. On the ground:
        /// the ground variant, then the one that crosses bridges. On a deck:
        /// the one that leads to that deck. The producer and every sampler ask
        /// here, or they would disagree on the key.
        /// </summary>
        public void Variants(in NativeArray<byte> cost, int goalCell, float goalY, out int first, out int last)
        {
            last = GoalFlowKey.VariantBridge;
            if (!GoalOnDeck(cost, goalCell, goalY)) { first = GoalFlowKey.VariantGround; return; }
            if (HasDecks != 0) last = DeckVariant(goalCell);
            first = last;
        }
    }

    /// <summary>
    /// Owner of the snapshot. <see cref="Rebuild"/> replaces the arrays, so it
    /// is called from one place, GoalFlowFieldSystem, which drains the only
    /// jobs that outlive a tick first; everybody else reads
    /// <see cref="View"/>.
    /// </summary>
    public static class NavDeckField
    {
        private static NativeArray<byte> s_kind, s_weight, s_near, s_overEdge;
        private static NativeArray<float> s_deckY, s_groundY;
        private static NativeArray<int> s_overIndex, s_overCell;
        private static int s_count;
        private static bool s_live;

        /// <summary>Bumped by every <see cref="Rebuild"/>: whoever keeps
        /// something per node starts afresh when it moves. Stays 0 on maps
        /// without overpasses.</summary>
        public static int Revision { get; private set; }

        /// <summary>Is the two-level planner on (this map has overpasses)?</summary>
        public static bool IsLive => s_live;

        private sealed class TwoLevelsKey { }
        private static readonly SharedStatic<byte> s_twoLevels =
            SharedStatic<byte>.GetOrCreate<TwoLevelsKey>();

        /// <summary><see cref="IsLive"/> for Burst code that is not handed a
        /// view.</summary>
        public static bool TwoLevels => s_twoLevels.Data != 0;

        // What the snapshot was taken from.
        private static PassabilityGrid s_grid;
        private static int s_maskGeneration = int.MinValue;
        private static int s_bridgeVersion = int.MinValue;
        private static int s_width, s_height;

        // A job field must always hold allocated containers.
        private static NativeArray<byte> s_noBytes;
        private static NativeArray<float> s_noFloats;
        private static NativeArray<int> s_noInts;
        private static bool s_quitHooked;

        /// <summary>A sloping deck costs a little more than a level one, so
        /// that of two ways of about the same length units take the level one.</summary>
        private const float SlopeWeight = 12f;
        private const int MaxWeight = 40;

        /// <summary>True when bridges, the walkable mask or the grid have
        /// changed since the snapshot was taken.</summary>
        public static bool IsStale(in NavGridSingleton grid)
        {
            var pg = PassabilityGrid.Instance;
            bool want = BridgeSurface.HasOverpass && pg != null && pg.IsMaskReady;
            if (!want) return s_live;
            return !s_live || !ReferenceEquals(pg, s_grid) || pg.MaskGeneration != s_maskGeneration
                || BridgeSurface.Version != s_bridgeVersion
                || grid.Width != s_width || grid.Height != s_height;
        }

        /// <summary>The current snapshot; inert on a map without overpasses.</summary>
        public static NavDeckNodes View(in NavGridSingleton grid)
        {
            EnsureStandIns();
            bool live = s_live && grid.Width == s_width && grid.Height == s_height;
            return new NavDeckNodes
            {
                Kind = live ? s_kind : s_noBytes,
                DeckY = live ? s_deckY : s_noFloats,
                GroundY = live ? s_groundY : s_noFloats,
                Weight = live ? s_weight : s_noBytes,
                Near = live ? s_near : s_noBytes,
                OverIndex = live ? s_overIndex : s_noInts,
                OverCell = live ? s_overCell : s_noInts,
                OverEdge = live ? s_overEdge : s_noBytes,
                Width = grid.Width,
                Height = grid.Height,
                CellSize = grid.CellSize,
                Origin = grid.Origin.xz,
                Cells = grid.Width * grid.Height,
                Count = live ? s_count : 0,
                HasDecks = (byte)(live ? 1 : 0),
            };
        }

        /// <summary>Take the snapshot again. No job may be reading the old one.</summary>
        public static void Rebuild(in NavGridSingleton grid)
        {
            Release();
            Revision++;
            var pg = PassabilityGrid.Instance;
            if (!BridgeSurface.HasOverpass || pg == null || !pg.IsMaskReady) return;

            int w = grid.Width, h = grid.Height, n = w * h;
            float cs = grid.CellSize;
            s_kind = new NativeArray<byte>(n, Allocator.Persistent);
            s_weight = new NativeArray<byte>(n, Allocator.Persistent);
            s_near = new NativeArray<byte>(n, Allocator.Persistent);
            s_deckY = new NativeArray<float>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            s_groundY = new NativeArray<float>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            s_overIndex = new NativeArray<int>(n, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

            // The baked heightmap, not SampleHeight: the same floats the
            // integrator walks on.
            var surface = NavSurfaceField.GetSurface();
            var over = new NativeList<int>(1024, Allocator.Temp);
            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    float wx = grid.Origin.x + (x + 0.5f) * cs, wz = grid.Origin.z + (z + 0.5f) * cs;
                    int2 pc = pg.WorldToCell(new float3(wx, 0f, wz));
                    s_groundY[i] = surface.GroundHeight(wx, wz, 0f);
                    s_deckY[i] = NavDeckNodes.NoDeck;
                    s_overIndex[i] = -1;

                    byte kind = pg.IsBridgeDeckOnly(pc) ? NavDeckNodes.DeckOnly
                        : pg.IsBridgeOver(pc) ? NavDeckNodes.Over
                        : pg.IsBridgeMount(pc) ? NavDeckNodes.Landing
                        : NavDeckNodes.Plain;
                    if (kind == NavDeckNodes.Plain) continue;
                    if (!DeckOverCell(in surface, wx, wz, cs, out float deckY)) continue;
                    s_kind[i] = kind;
                    s_deckY[i] = deckY;
                    if (kind == NavDeckNodes.Over)
                    {
                        s_overIndex[i] = over.Length;
                        over.Add(i);
                    }
                }

            s_count = over.Length;
            s_overCell = new NativeArray<int>(math.max(1, s_count), Allocator.Persistent);
            s_overEdge = new NativeArray<byte>(math.max(1, s_count), Allocator.Persistent);
            for (int i = 0; i < s_count; i++) s_overCell[i] = over[i];
            over.Dispose();

            for (int z = 0; z < h; z++)
                for (int x = 0; x < w; x++)
                {
                    int i = z * w + x;
                    if (s_kind[i] == NavDeckNodes.Plain) continue;
                    for (int oz = math.max(0, z - 1); oz <= math.min(h - 1, z + 1); oz++)
                        for (int ox = math.max(0, x - 1); ox <= math.min(w - 1, x + 1); ox++)
                            s_near[oz * w + ox] = 1;
                    float dx = DeckFall(i, x > 0 ? i - 1 : -1, x < w - 1 ? i + 1 : -1);
                    float dz = DeckFall(i, z > 0 ? i - w : -1, z < h - 1 ? i + w : -1);
                    float slope = math.sqrt(dx * dx + dz * dz) / cs;
                    s_weight[i] = (byte)(1 + math.min(MaxWeight, (int)math.round(slope * SlopeWeight)));
                    if (s_kind[i] != NavDeckNodes.Over) continue;
                    bool edge = x == 0 || z == 0 || x == w - 1 || z == h - 1;
                    for (int oz = -1; oz <= 1 && !edge; oz++)
                        for (int ox = -1; ox <= 1 && !edge; ox++)
                        {
                            int j = i + oz * w + ox;
                            edge = s_kind[j] == NavDeckNodes.Plain
                                || math.abs(s_deckY[j] - s_deckY[i]) > NavDeckNodes.Join;
                        }
                    s_overEdge[s_overIndex[i]] = (byte)(edge ? 1 : 0);
                }

            s_grid = pg;
            s_maskGeneration = pg.MaskGeneration;
            s_bridgeVersion = BridgeSurface.Version;
            s_width = w;
            s_height = h;
            s_live = true;
            s_twoLevels.Data = 1;
            TWBLog.Log($"[NavDeck] decks mapped: {s_count} cells where a deck passes over walkable ground.");
        }

        // The deck over a cell: at its centre, or (a deck-only cell is taken
        // when any part of it is covered) at the nearest of the four points
        // the passability mask samples.
        private static bool DeckOverCell(in NavSurface surface, float x, float z, float cell, out float y)
        {
            if (surface.TryGetDeckHeight(x, z, out y)) return true;
            float o = cell * 0.35f;
            if (surface.TryGetDeckHeight(x - o, z, out y)) return true;
            if (surface.TryGetDeckHeight(x + o, z, out y)) return true;
            if (surface.TryGetDeckHeight(x, z - o, out y)) return true;
            return surface.TryGetDeckHeight(x, z + o, out y);
        }

        private static float DeckFall(int i, int before, int after)
        {
            bool b = before >= 0 && s_kind[before] != NavDeckNodes.Plain
                && math.abs(s_deckY[before] - s_deckY[i]) <= NavDeckNodes.Join;
            bool a = after >= 0 && s_kind[after] != NavDeckNodes.Plain
                && math.abs(s_deckY[after] - s_deckY[i]) <= NavDeckNodes.Join;
            if (a && b) return (s_deckY[after] - s_deckY[before]) * 0.5f;
            if (a) return s_deckY[after] - s_deckY[i];
            return b ? s_deckY[i] - s_deckY[before] : 0f;
        }

        private static void EnsureStandIns()
        {
            if (!s_quitHooked)
            {
                s_quitHooked = true;
                Application.quitting += Dispose;
            }
            if (!s_noBytes.IsCreated) s_noBytes = new NativeArray<byte>(1, Allocator.Persistent);
            if (!s_noFloats.IsCreated) s_noFloats = new NativeArray<float>(1, Allocator.Persistent);
            if (!s_noInts.IsCreated) s_noInts = new NativeArray<int>(1, Allocator.Persistent);
        }

        private static void Release()
        {
            if (s_kind.IsCreated) s_kind.Dispose();
            if (s_weight.IsCreated) s_weight.Dispose();
            if (s_near.IsCreated) s_near.Dispose();
            if (s_deckY.IsCreated) s_deckY.Dispose();
            if (s_groundY.IsCreated) s_groundY.Dispose();
            if (s_overIndex.IsCreated) s_overIndex.Dispose();
            if (s_overCell.IsCreated) s_overCell.Dispose();
            if (s_overEdge.IsCreated) s_overEdge.Dispose();
            s_live = false;
            s_twoLevels.Data = 0;
            s_count = 0;
            s_grid = null;
            s_maskGeneration = int.MinValue;
            s_bridgeVersion = int.MinValue;
        }

        /// <summary>Free everything. Idempotent; the next Rebuild starts afresh.</summary>
        public static void Dispose()
        {
            Release();
            if (s_noBytes.IsCreated) s_noBytes.Dispose();
            if (s_noFloats.IsCreated) s_noFloats.Dispose();
            if (s_noInts.IsCreated) s_noInts.Dispose();
        }
    }
}
