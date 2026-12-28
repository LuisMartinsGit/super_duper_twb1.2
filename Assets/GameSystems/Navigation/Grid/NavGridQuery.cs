// NavGridQuery.cs
// task-112 M3 -- static helper that lets non-DOTS callers (chiefly
// MoveCommandHelper / AttackMoveCommandHelper) interact with the cost
// field WITHOUT depending on NavMeshManager. Replaces the M3 caller-side
// migration of NavMeshManager.SnapToNavMesh for the move/attack-move
// commands per the architecture's M3 section 3.5.
//
// The helper is intentionally minimal in M3:
//   * SnapToWalkable(world, out snapped, out ok) -- floors the world
//     position to a cell, walks an expanding ring until a non-impassable
//     cell is found, returns the centre of that cell snapped back to
//     world space. Bounded by SnapMaxCellRadius so callers don't spin
//     when the map has no walkable cells at all.
//   * IsBuildable(world, sizeXZ) -- for the building-placement preview
//     path (M4 may take this as a replacement for NavMeshStaticObstacle
//     queries; M3 ships the helper but doesn't migrate anything to it
//     yet).
//   * WorldToCellInt2(world) -- shared cell math used by every caller-
//     side helper. Mirrors the math in WholeMapFlowSystem's goal
//     resolver and SampleFlowAndWriteDesiredDirJob's per-tick sampler
//     so the three agree on cell boundaries.
//
// Determinism notes:
//   * All math is integer cell coordinates derived from the singleton
//     Origin/CellSize. No machine-dependent floats.
//   * Expansion ring is row-major within each radius shell -- a stable
//     iteration order so two callers on different machines pick the
//     same cell when several are equidistant.
//   * The helper reads the cost field via the world's singleton entity
//     query. Callable from managed code (no ECS scheduling here).

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.Navigation
{
    /// <summary>
    /// Managed-side helper around the <see cref="NavCostField"/> singleton.
    /// All operations no-op gracefully (returning the input or
    /// <c>ok = false</c>) when the singleton hasn't been bootstrapped yet
    /// (race-with-first-frame case).
    /// </summary>
    public static class NavGridQuery
    {
        /// <summary>How far (in cells) <see cref="SnapToWalkable"/> walks
        /// outward looking for a passable cell before giving up. 30 cells
        /// at <c>CellSize = 1</c> matches the legacy
        /// <c>MoveTargetSnapRadius</c> the M1/M2 commands used.</summary>
        public const int SnapMaxCellRadius = 30;

        // ── Singleton cache ─────────────────────────────────────────────
        // The hot per-frame callers (UnitIntegratorSystem.IsCellPassable /
        // WorldToCellInt2, called several times per unit per frame) used to
        // do em.CreateEntityQuery(...) on EVERY call — a managed allocation
        // that produced hundreds of EntityQuery objects per frame and drove
        // periodic GC hitches. The NavGridSingleton values and the
        // NavCostField array handles are stable FOR THE LIFETIME OF A MATCH,
        // so we resolve them once and reuse — but they ARE reallocated when a
        // new match rebuilds the grid, and the cache must be dropped first via
        // InvalidateCache(). See the remarks on that method.
        private static EntityWorld _cachedWorld;
        private static NavGridSingleton _cachedGrid;
        private static NavCostField _cachedCost;
        private static bool _cacheValid;

        /// <summary>
        /// Drop the cached singletons. MUST be called before the nav grid's
        /// arrays are disposed and rebuilt (NavGridBootstrapSystem).
        ///
        /// The comment above used to promise the cost arrays were allocated
        /// once and never reallocated, and that was true while the bootstrap
        /// used a one-shot latch. It stopped being true when the grid learned
        /// to rebuild itself after the end-of-match entity wipe, and nothing
        /// here noticed: <c>_cachedCost</c> is a COPY of the component struct,
        /// so its buffer pointer stays non-null after the real allocation is
        /// freed. <c>Cost.IsCreated</c> therefore still reported true, the
        /// cache was considered valid, and every read threw
        /// "The NativeArray has been deallocated" — every frame, from the
        /// second match onward.
        /// </summary>
        public static void InvalidateCache()
        {
            _cacheValid = false;
            _cachedWorld = null;
            _cachedGrid = default;
            _cachedCost = default;
        }

        /// <summary>
        /// Resolve + cache the grid / cost-field singletons for the current
        /// default world. Re-resolves only when the world changes or the
        /// cached cost array is no longer valid. Returns false when the nav
        /// singletons aren't bootstrapped yet.
        /// </summary>
        private static bool EnsureCache()
        {
            var w = EntityWorld.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated) { _cacheValid = false; return false; }

            if (_cacheValid && ReferenceEquals(w, _cachedWorld) && _cachedCost.Cost.IsCreated)
                return true;

            var em = w.EntityManager;

            var gridQuery = em.CreateEntityQuery(typeof(NavGridSingleton));
            if (gridQuery.IsEmptyIgnoreFilter) { gridQuery.Dispose(); _cacheValid = false; return false; }
            _cachedGrid = gridQuery.GetSingleton<NavGridSingleton>();
            gridQuery.Dispose();

            var costQuery = em.CreateEntityQuery(typeof(NavCostField));
            if (costQuery.IsEmptyIgnoreFilter) { costQuery.Dispose(); _cacheValid = false; return false; }
            _cachedCost = costQuery.GetSingleton<NavCostField>();
            costQuery.Dispose();

            if (!_cachedCost.Cost.IsCreated) { _cacheValid = false; return false; }

            _cachedWorld = w;
            _cacheValid = true;
            return true;
        }

        /// <summary>
        /// Snap a world position onto the nearest walkable cell on the cost
        /// field. Sets <paramref name="ok"/> to false (and leaves
        /// <paramref name="snapped"/> equal to <paramref name="world"/>) when
        /// the cost field hasn't been bootstrapped, when the input is well
        /// outside the grid, or when no walkable cell exists within
        /// <see cref="SnapMaxCellRadius"/>.
        ///
        /// Snap target is always the cell centre (a (.5, .5) offset on the
        /// grid). Caller's <paramref name="world"/>.y is preserved on the
        /// output -- the cost field is ground-relative, height stays the
        /// caller's responsibility.
        /// </summary>
        public static void SnapToWalkable(float3 world, out float3 snapped, out bool ok)
        {
            snapped = world;
            ok = false;

            var w = EntityWorld.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated) return;
            var em = w.EntityManager;
            world = OntoItsLevel(world);

            // Grid + cost singletons -- both required for the snap.
            var gridQuery = em.CreateEntityQuery(typeof(NavGridSingleton));
            if (gridQuery.IsEmptyIgnoreFilter)
            {
                gridQuery.Dispose();
                return;
            }
            var grid = gridQuery.GetSingleton<NavGridSingleton>();
            gridQuery.Dispose();

            var costQuery = em.CreateEntityQuery(typeof(NavCostField));
            if (costQuery.IsEmptyIgnoreFilter)
            {
                costQuery.Dispose();
                return;
            }
            var cost = costQuery.GetSingleton<NavCostField>();
            costQuery.Dispose();

            if (!cost.Cost.IsCreated) return;

            // World -> cell. Centre of cell (cx, cz) is at Origin + (cx+0.5, _, cz+0.5) * CellSize.
            int cx = (int)math.floor((world.x - grid.Origin.x) / grid.CellSize);
            int cz = (int)math.floor((world.z - grid.Origin.z) / grid.CellSize);

            // If the start cell is already inside grid bounds and walkable,
            // snap to its centre and return. This is the common case (click
            // on flat terrain).
            if (TryCellCentre(grid, cost, cx, cz, world.y, out snapped))
            {
                ok = true;
                return;
            }

            // Walk an expanding ring around (cx, cz). Within each ring,
            // visit cells row-major (z ascending, x ascending) so two
            // callers on different machines pick the same winner when
            // several cells are equidistant. Ring r covers the cells
            // whose Chebyshev distance from the centre is exactly r.
            for (int r = 1; r <= SnapMaxCellRadius; r++)
            {
                int z0 = cz - r;
                int z1 = cz + r;
                int x0 = cx - r;
                int x1 = cx + r;

                for (int z = z0; z <= z1; z++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        // Skip cells inside the previous ring (only the
                        // ring boundary should be visited at radius r).
                        if (x > x0 && x < x1 && z > z0 && z < z1) continue;
                        if (TryCellCentre(grid, cost, x, z, world.y, out snapped))
                        {
                            ok = true;
                            return;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Tests whether a Width x Height building footprint centred on the
        /// world position would land entirely on non-impassable cells.
        /// Returns false when any covered cell is impassable / out of
        /// bounds / when the singletons are missing.
        /// </summary>
        public static bool IsBuildable(float3 world, int2 sizeXZ)
        {
            var w = EntityWorld.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated) return false;
            var em = w.EntityManager;

            var gridQuery = em.CreateEntityQuery(typeof(NavGridSingleton));
            if (gridQuery.IsEmptyIgnoreFilter) { gridQuery.Dispose(); return false; }
            var grid = gridQuery.GetSingleton<NavGridSingleton>();
            gridQuery.Dispose();

            var costQuery = em.CreateEntityQuery(typeof(NavCostField));
            if (costQuery.IsEmptyIgnoreFilter) { costQuery.Dispose(); return false; }
            var cost = costQuery.GetSingleton<NavCostField>();
            costQuery.Dispose();

            if (!cost.Cost.IsCreated) return false;

            int cx = (int)math.floor((world.x - grid.Origin.x) / grid.CellSize);
            int cz = (int)math.floor((world.z - grid.Origin.z) / grid.CellSize);
            int halfW = sizeXZ.x / 2;
            int halfH = sizeXZ.y / 2;
            int x0 = cx - halfW;
            int z0 = cz - halfH;
            int x1 = cx + halfW;
            int z1 = cz + halfH;

            if (x0 < 0 || z0 < 0 || x1 >= grid.Width || z1 >= grid.Height) return false;

            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if (cost.Cost[z * grid.Width + x] == NavCostField.CostImpassable)
                        return false;
            return true;
        }

        /// <summary>
        /// World-space to integer cell coordinates. Returns int.MinValue
        /// cells when the grid singleton is unavailable so callers can
        /// detect the race.
        /// </summary>
        public static int2 WorldToCellInt2(float3 world)
        {
            if (!EnsureCache())
                return new int2(int.MinValue, int.MinValue);

            int cx = (int)math.floor((world.x - _cachedGrid.Origin.x) / _cachedGrid.CellSize);
            int cz = (int)math.floor((world.z - _cachedGrid.Origin.z) / _cachedGrid.CellSize);
            return new int2(cx, cz);
        }

        // ── Occupancy: the ONE wall-vs-building truth (2026-10-02) ────────
        //
        // Walls are stamped onto this grid turned to their own heading — a
        // diagonal wall occupies the stair-stepped cells it crosses, the way
        // Age of Empires IV rasterises its walls onto a square grid — and
        // buildings and obstacles stamp their footprints too. Building
        // placement and wall placement both test these cells, so neither can
        // be laid through the other (docs/Design/Build_Grid.md § Walls on the
        // grid). Deterministic: the field is lockstep sim state.

        /// <summary>Any wall piece's ground flags: curtain, hub, gate.</summary>
        public const byte WallCellFlags =
            NavCostField.FlagStaticWall | NavCostField.FlagClimbAccess | NavCostField.FlagGate;

        /// <summary>True when any ground cell whose CENTRE lies inside the
        /// XZ rectangle [min, max] is a wall cell. False when the field is not
        /// built (menus, early boot) — the box checks still run.</summary>
        public static bool AnyWallCellIn(float2 min, float2 max)
        {
            if (!EnsureCache() || !_cachedCost.Flags.IsCreated) return false;
            float cs = _cachedGrid.CellSize;
            int x0 = math.max(0, (int)math.ceil((min.x - _cachedGrid.Origin.x) / cs - 0.5f));
            int z0 = math.max(0, (int)math.ceil((min.y - _cachedGrid.Origin.z) / cs - 0.5f));
            int x1 = math.min(_cachedGrid.Width - 1, (int)math.floor((max.x - _cachedGrid.Origin.x) / cs - 0.5f));
            int z1 = math.min(_cachedGrid.Height - 1, (int)math.floor((max.y - _cachedGrid.Origin.z) / cs - 0.5f));
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if ((_cachedCost.Flags[z * _cachedCost.Width + x] & WallCellFlags) != 0) return true;
            return false;
        }

        /// <summary>Is this point inside the masonry of a wall, on the ground a
        /// piece of it closes? (Not in the passage of a gate.)</summary>
        public static bool WallAt(float3 p)
        {
            if (!EnsureCache() || !_cachedCost.Flags.IsCreated) return false;
            int2 c = WorldToCellInt2(p);
            if (c.x < 0 || c.y < 0 || c.x >= _cachedGrid.Width || c.y >= _cachedGrid.Height) return false;
            int i = c.y * _cachedCost.Width + c.x;
            return _cachedCost.Cost[i] == NavCostField.CostImpassable && (_cachedCost.Flags[i] & NavCostField.FlagStaticWall) != 0;
        }

        /// <summary>
        /// Can a unit walk the ground cell under (<paramref name="x"/>,
        /// <paramref name="z"/>)? Impassable cost (terrain, obstacles, stamped
        /// buildings, curtain walls) says no — except a GATE cell, which its
        /// owner walks through, reported in <paramref name="gate"/>. Off the
        /// grid, or before the field is built, is not walkable / walkable
        /// respectively (<paramref name="known"/> false in the second case).
        /// For the AI's base-connectivity check (AIBaseLayout); reads lockstep
        /// sim state only.
        /// </summary>
        public static bool IsWalkableAt(float x, float z, out bool gate, out bool known)
        {
            gate = false;
            known = false;
            if (!EnsureCache() || !_cachedCost.Flags.IsCreated || !_cachedCost.Cost.IsCreated) return true;
            known = true;
            float cs = _cachedGrid.CellSize;
            int cx = (int)math.floor((x - _cachedGrid.Origin.x) / cs);
            int cz = (int)math.floor((z - _cachedGrid.Origin.z) / cs);
            if (cx < 0 || cz < 0 || cx >= _cachedGrid.Width || cz >= _cachedGrid.Height) return false;
            int i = cz * _cachedCost.Width + cx;
            gate = (_cachedCost.Flags[i] & NavCostField.FlagGate) != 0;
            return gate || _cachedCost.Cost[i] != NavCostField.CostImpassable;
        }

        /// <summary>Every cell reachable on foot from the walkable cell nearest
        /// this point (Monuments_And_Petriarchy.md §3). One-time use: it walks the
        /// whole grid. False until the field is built.</summary>
        public static bool TryFloodWalkable(float x, float z, out bool[] reach, out float2 origin,
            out float cellSize, out int width, out int height)
        {
            reach = null; origin = default; cellSize = 0f; width = 0; height = 0;
            if (!EnsureCache() || !_cachedCost.Flags.IsCreated || !_cachedCost.Cost.IsCreated) return false;
            width = _cachedGrid.Width; height = _cachedGrid.Height;
            cellSize = _cachedGrid.CellSize;
            origin = new float2(_cachedGrid.Origin.x, _cachedGrid.Origin.z);
            int w = width, h = height;
            var cost = _cachedCost.Cost;
            var flags = _cachedCost.Flags;
            bool Open(int i) => (flags[i] & NavCostField.FlagGate) != 0 || cost[i] != NavCostField.CostImpassable;

            // The start is usually a capital's own footprint: the nearest open cell.
            int sx = math.clamp((int)math.floor((x - origin.x) / cellSize), 0, w - 1);
            int sz = math.clamp((int)math.floor((z - origin.y) / cellSize), 0, h - 1);
            int start = -1;
            for (int r = 0; r < math.max(w, h) && start < 0; r++)
                for (int dz = -r; dz <= r && start < 0; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (math.max(math.abs(dx), math.abs(dz)) != r) continue;
                        int cx = sx + dx, cz = sz + dz;
                        if (cx < 0 || cz < 0 || cx >= w || cz >= h) continue;
                        if (!Open(cz * w + cx)) continue;
                        start = cz * w + cx;
                        break;
                    }
            if (start < 0) return false;

            reach = new bool[w * h];
            var open = new System.Collections.Generic.Queue<int>();
            reach[start] = true;
            open.Enqueue(start);
            while (open.Count > 0)
            {
                int i = open.Dequeue();
                int cx = i % w, cz = i / w;
                if (cx > 0 && !reach[i - 1] && Open(i - 1)) { reach[i - 1] = true; open.Enqueue(i - 1); }
                if (cx < w - 1 && !reach[i + 1] && Open(i + 1)) { reach[i + 1] = true; open.Enqueue(i + 1); }
                if (cz > 0 && !reach[i - w] && Open(i - w)) { reach[i - w] = true; open.Enqueue(i - w); }
                if (cz < h - 1 && !reach[i + w] && Open(i + w)) { reach[i + w] = true; open.Enqueue(i + w); }
            }
            return true;
        }

        /// <summary>How far (in cells) <see cref="OntoItsLevel"/> looks for
        /// ground: further than the blocked foot of a pier is wide.</summary>
        private const int LevelSnapRadius = 8;

        /// <summary>
        /// On a map with overpasses: a point on the blocked ground under a
        /// bridge (the foot of a pier) moved to the nearest cell one can stand
        /// on at ITS height. Its own cell is walkable, but by the deck above
        /// alone, and an order to the foot of the pier sent the army onto the
        /// bridge. Where no such ground lies near, over the chasm, the deck is
        /// what was meant, and every other point is returned as it came.
        /// Rings visited row-major, the nearest cell of the first ring that has
        /// one: deterministic.
        /// </summary>
        public static float3 OntoItsLevel(float3 p)
        {
            if (!NavDeckField.IsLive || !EnsureCache()) return p;
            var decks = NavDeckField.View(in _cachedGrid);
            int c0 = decks.CellAt(p);
            if (c0 < 0 || !decks.IsDeckOnly(c0) || p.y > decks.DeckY[c0] - NavDeckNodes.LevelGap) return p;
            int x0 = c0 % decks.Width, z0 = c0 / decks.Width;
            for (int r = 1; r <= LevelSnapRadius; r++)
            {
                float best = float.MaxValue;
                float3 found = p;
                for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (math.max(math.abs(dx), math.abs(dz)) != r) continue;
                    int x = x0 + dx, z = z0 + dz;
                    if (x < 0 || z < 0 || x >= decks.Width || z >= decks.Height) continue;
                    int c = z * decks.Width + x;
                    if (decks.IsDeckOnly(c) || _cachedCost.Cost[c] == NavCostField.CostImpassable
                        || math.abs(decks.GroundY[c] - p.y) > NavDeckNodes.LevelGap) continue;
                    float3 at = CellCenter(new int2(x, z));
                    float d = math.distancesq(at.xz, p.xz);
                    if (d < best) { best = d; found = new float3(at.x, decks.GroundY[c], at.z); }
                }
                if (best < float.MaxValue) return found;
            }
            return p;
        }

        /// <summary>
        /// Is somebody at this position on a bridge that passes over walkable
        /// ground? What is below (a territory's meter, cursed ground) is not
        /// under its feet then. False on every map without overpasses, and on
        /// the walk of a wall: that stands on its owner's ground.
        /// </summary>
        public static bool OnOverpass(float3 p)
        {
            if (!NavDeckField.IsLive || !EnsureCache()) return false;
            var decks = NavDeckField.View(in _cachedGrid);
            int c = decks.CellAt(p);
            return c >= 0 && !decks.IsWall(c) && decks.OnDeck(c, p.y);
        }

        /// <summary>
        /// On a map with overpasses (NavDeckNodes): the cells a unit standing at
        /// <paramref name="centre"/> reaches within <paramref name="radiusCells"/>
        /// ON THE LEVEL IT STANDS ON. The bridge over a pocket and the pocket
        /// under it share cells but not one step, so a formation sent to one
        /// never gets slots on the other. False on every other map: the caller
        /// floods the ground as ever. Fixed neighbour order, deterministic.
        /// </summary>
        public static bool TryFloodLevel(float3 centre, int radiusCells,
            out System.Collections.Generic.HashSet<int2> cells)
        {
            cells = null;
            if (!NavDeckField.IsLive || !EnsureCache()) return false;
            var decks = NavDeckField.View(in _cachedGrid);
            int c0 = decks.CellAt(centre);
            if (decks.HasDecks == 0 || c0 < 0) return false;
            int start = decks.NodeAt(c0, centre.y);
            if (start < decks.Cells && _cachedCost.Cost[start] == NavCostField.CostImpassable) return false;

            int w = decks.Width, x0 = c0 % w, z0 = c0 / w;
            cells = new System.Collections.Generic.HashSet<int2>();
            var seen = new System.Collections.Generic.HashSet<int> { start };
            var open = new System.Collections.Generic.Queue<int>();
            open.Enqueue(start);
            while (open.Count > 0)
            {
                int node = open.Dequeue();
                int cell = decks.CellOf(node), x = cell % w, z = cell / w;
                // Somebody sent there at the centre's height stands on this node.
                if (decks.NodeAt(cell, centre.y) == node) cells.Add(new int2(x, z));
                for (int d = 0; d < 4; d++)
                {
                    int dx = d == 0 ? 1 : d == 1 ? -1 : 0, dz = d == 2 ? 1 : d == 3 ? -1 : 0;
                    int ox = x + dx - x0, oz = z + dz - z0;
                    if (ox * ox + oz * oz > radiusCells * radiusCells) continue;
                    int to = decks.Walk(_cachedCost.Cost, _cachedCost.Flags, node, x, z, dx, dz,
                        NavDeckNodes.AnyGate, true);
                    if (to >= 0 && seen.Add(to)) open.Enqueue(to);
                }
            }
            return cells.Count > 0;
        }

        /// <summary>
        /// True when the ground cell under <paramref name="world"/> cannot
        /// take a wall: a building, obstacle or wall already stands there
        /// (its footprint flag), or the terrain itself is impassable. Off the
        /// grid counts as blocked.
        /// </summary>
        public static bool WallBlockedAt(float3 world)
        {
            if (!EnsureCache() || !_cachedCost.Flags.IsCreated) return false;
            int2 c = WorldToCellInt2(world);
            if (c.x < 0 || c.y < 0 || c.x >= _cachedGrid.Width || c.y >= _cachedGrid.Height) return true;
            int i = c.y * _cachedCost.Width + c.x;
            if (_cachedCost.Cost[i] == NavCostField.CostImpassable) return true;
            // Nor under or on a bridge where units walk on both levels.
            var pg = TheWaningBorder.World.Terrain.PassabilityGrid.Instance;
            if (pg != null && pg.IsUnderBridge(world.x, world.z)) return true;
            return (_cachedCost.Flags[i] & (NavCostField.FlagBuildingFootprint | WallCellFlags)) != 0;
        }

        /// <summary>
        /// <see cref="WallBlockedAt"/> without the terrain half: only a
        /// building, obstacle or wall standing on the cell. Off the grid
        /// nothing stands.
        /// </summary>
        public static bool WallOccupiedAt(float3 world)
        {
            if (!EnsureCache() || !_cachedCost.Flags.IsCreated) return false;
            int2 c = WorldToCellInt2(world);
            if (c.x < 0 || c.y < 0 || c.x >= _cachedGrid.Width || c.y >= _cachedGrid.Height) return false;
            int i = c.y * _cachedCost.Width + c.x;
            return (_cachedCost.Flags[i] & (NavCostField.FlagBuildingFootprint | WallCellFlags)) != 0;
        }

        /// <summary>World centre of a cell from the cached grid — the cheap
        /// form of <see cref="GetCellWorldCenter"/> for per-step callers.</summary>
        public static float3 CellCenter(int2 cell)
        {
            if (!EnsureCache()) return float3.zero;
            return new float3(
                _cachedGrid.Origin.x + (cell.x + 0.5f) * _cachedGrid.CellSize,
                0f,
                _cachedGrid.Origin.z + (cell.y + 0.5f) * _cachedGrid.CellSize);
        }

        // ── M4 API surface (architecture section 4.5 -- 13 PassabilityGrid sites) ────

        /// <summary>
        /// task-112 M4 -- snap a world position onto the nearest passable
        /// cell on the cost field. Alias for <see cref="SnapToWalkable"/>
        /// renamed to match the architecture's M4 section 4.5 API list.
        /// Returns true when <paramref name="snapped"/> holds a valid
        /// cell-centre world position; false when the singletons aren't
        /// up yet or no passable cell exists within
        /// <see cref="SnapMaxCellRadius"/>.
        /// </summary>
        public static bool SnapToPassable(float3 world, out float3 snapped, out bool ok)
        {
            SnapToWalkable(world, out snapped, out ok);
            return ok;
        }

        /// <summary>
        /// task-112 M4 -- tests whether the cell at <paramref name="cell"/>
        /// (integer cell coordinates) is currently passable on layer 0
        /// (i.e. cost byte != <see cref="NavCostField.CostImpassable"/>).
        /// Returns false for out-of-bounds cells or when the cost field
        /// singleton hasn't been bootstrapped yet.
        /// </summary>
        /// <summary>
        /// Can a unit actually stand at this WORLD position? Asks both
        /// authorities UnitIntegratorSystem enforces — the nav cost field (its
        /// primary gate) and the legacy PassabilityGrid (its terrain backstop)
        /// — so a destination chosen through this can never be somewhere
        /// movement will refuse to take the unit.
        ///
        /// Every "walk up to a thing and act on it" system needs this: aiming
        /// at a point inside an impassable cell is unreachable by construction,
        /// and it also defeats FlowFollowSystem's line-of-sight shortcut, so
        /// the approach stops being a straight line as well.
        /// </summary>
        public static bool IsWorldStandable(float3 world)
        {
            int2 navCell = WorldToCellInt2(world);
            if (navCell.x != int.MinValue && !IsCellPassable(navCell)) return false;

            // PassabilityGrid contributes ONLY its terrain mask here, exactly as
            // UnitIntegratorSystem's backstop does. Its building/obstacle bits
            // are legacy — the cost field is the authority for those, and it is
            // the one that carries a building's EDGE CLEARANCE. Rejecting
            // BuildingBlocked here would refuse the very lane between two
            // buildings that clearance exists to open.
            var pg = TheWaningBorder.World.Terrain.PassabilityGrid.Instance;
            if (pg != null)
            {
                var cell = pg.WorldToCell(world);
                if (cell.x >= 0 && cell.x < pg.Width && cell.y >= 0 && cell.y < pg.Height
                    && pg.GetCell(cell) == TheWaningBorder.World.Terrain.PassabilityGrid.TerrainBlocked)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Has the ground somebody was told to stand on been built over? Then
        /// <paramref name="beside"/> is the open ground nearest to it
        /// (docs/Design/Navigation_And_Formations.md §2.12). The walk on a wall
        /// or a bridge over closed ground is not built over.
        /// </summary>
        public static bool IsBuiltOver(float3 world, out float3 beside)
        {
            beside = world;
            int2 cell = WorldToCellInt2(world);
            if (cell.x == int.MinValue || IsCellPassable(cell)) return false;
            if (NavDeckField.IsLive && EnsureCache())
            {
                var decks = NavDeckField.View(in _cachedGrid);
                if (decks.IsDeckLevel(decks.NodeAt(cell.y * decks.Width + cell.x, world.y))) return false;
            }
            SnapToWalkable(world, out beside, out bool ok);
            return ok;
        }

        public static bool IsCellPassable(int2 cell)
        {
            if (!EnsureCache()) return false;
            if (cell.x < 0 || cell.x >= _cachedGrid.Width || cell.y < 0 || cell.y >= _cachedGrid.Height) return false;
            return _cachedCost.Cost[cell.y * _cachedGrid.Width + cell.x] != NavCostField.CostImpassable;
        }

        /// <summary>
        /// Layer-aware passability (cached). Layer 0 = Ground, layer 1 =
        /// Rampart. A cell is passable when its cost byte on that layer isn't
        /// <see cref="NavCostField.CostImpassable"/>. The Rampart is where the
        /// walk on a wall passes (NavDeckField): its cells are not stamped,
        /// they are deck nodes.
        /// </summary>
        public static bool IsCellPassable(int2 cell, byte layer)
        {
            if (!EnsureCache()) return false;
            if (layer == NavLayerIndex.LayerRampart && NavDeckField.IsWallWalk(cell)) return true;
            if (layer >= _cachedCost.LayerCount) return false;
            if (cell.x < 0 || cell.x >= _cachedGrid.Width || cell.y < 0 || cell.y >= _cachedGrid.Height) return false;
            int layerArea = _cachedCost.Width * _cachedCost.Height;
            int idx = layer * layerArea + cell.y * _cachedCost.Width + cell.x;
            return _cachedCost.Cost[idx] != NavCostField.CostImpassable;
        }

        /// <summary>
        /// Layer-aware passability for a unit of a KNOWN faction.
        ///
        /// Same as <see cref="IsCellPassable(int2, byte)"/> except it also
        /// honours gate ownership. A gate cell stamps
        /// <see cref="NavCostField.CostConditional"/> (254) on the ground
        /// layer, and 254 != 255, so the plain overload reports it passable
        /// to EVERYONE — which let enemy armies walk straight through a
        /// closed Alanthor gate as if the wall had a doorway in it. The owner
        /// faction is encoded in the low 3 bits of the cell's flag byte
        /// exactly for this check (see NavCostField.FlagOwnerMask), so a
        /// conditional cell is passable only to its owner and the owner's
        /// team (docs/Design/Teams.md).
        ///
        /// <paramref name="faction"/> is the Faction enum index. Only the
        /// eight player slots (Blue=0 .. White=7) fit the 3-bit owner field,
        /// so anything above that — Faction.Border (8), or the 0xFF "no
        /// FactionTag" sentinel — can never own a gate and is refused. That
        /// matters: 8 &amp; 0x07 == 0, so without the range check every curse
        /// creature would have walked through Blue's gates. Non-gate cells
        /// behave identically to the plain overload.
        /// </summary>
        public static bool IsCellPassableFor(int2 cell, byte layer, byte faction)
        {
            if (!EnsureCache()) return false;
            if (layer == NavLayerIndex.LayerRampart && NavDeckField.IsWallWalk(cell)) return true;
            if (layer >= _cachedCost.LayerCount) return false;
            if (cell.x < 0 || cell.x >= _cachedGrid.Width
                || cell.y < 0 || cell.y >= _cachedGrid.Height) return false;

            int layerArea = _cachedCost.Width * _cachedCost.Height;
            int idx = layer * layerArea + cell.y * _cachedCost.Width + cell.x;

            byte c = _cachedCost.Cost[idx];
            if (c == NavCostField.CostImpassable) return false;
            if (c != NavCostField.CostConditional) return true;

            // Conditional cell: only the owner's side may cross.
            if (faction > NavCostField.FlagOwnerMask) return false; // not a player slot
            if (!_cachedCost.Flags.IsCreated) return false;
            return Alliances.AreAlliedBurst((byte)(_cachedCost.Flags[idx] & NavCostField.FlagOwnerMask), faction);
        }

        /// <summary>
        /// task-112 M4 -- world position at the centre of the given cell.
        /// Y is set to 0 (caller is responsible for terrain height). Used
        /// by ex-PassabilityGrid callers that want to translate a snapped
        /// cell back into a world-space waypoint.
        /// Returns float3.zero when the grid singleton is unavailable.
        /// </summary>
        public static float3 GetCellWorldCenter(int2 cell)
        {
            var w = EntityWorld.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated) return float3.zero;
            var em = w.EntityManager;
            var gridQuery = em.CreateEntityQuery(typeof(NavGridSingleton));
            if (gridQuery.IsEmptyIgnoreFilter) { gridQuery.Dispose(); return float3.zero; }
            var grid = gridQuery.GetSingleton<NavGridSingleton>();
            gridQuery.Dispose();
            return new float3(
                grid.Origin.x + (cell.x + 0.5f) * grid.CellSize,
                0f,
                grid.Origin.z + (cell.y + 0.5f) * grid.CellSize);
        }

        /// <summary>
        /// task-112 M4 -- buildable variant for the architecture section
        /// 4.5 surface. Snaps a candidate footprint placement; returns
        /// <c>true</c> + the snapped centre on success. Wraps
        /// <see cref="IsBuildable"/> with cell-centre snapping so the
        /// returned position aligns to the grid.
        /// </summary>
        public static bool IsBuildable(float3 world, int2 size, out float3 snapped)
        {
            snapped = world;
            if (!IsBuildable(world, size)) return false;
            var w = EntityWorld.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated) return false;
            var em = w.EntityManager;
            var gridQuery = em.CreateEntityQuery(typeof(NavGridSingleton));
            if (gridQuery.IsEmptyIgnoreFilter) { gridQuery.Dispose(); return true; }
            var grid = gridQuery.GetSingleton<NavGridSingleton>();
            gridQuery.Dispose();

            int cx = (int)math.floor((world.x - grid.Origin.x) / grid.CellSize);
            int cz = (int)math.floor((world.z - grid.Origin.z) / grid.CellSize);
            snapped = new float3(
                grid.Origin.x + (cx + 0.5f) * grid.CellSize,
                world.y,
                grid.Origin.z + (cz + 0.5f) * grid.CellSize);
            return true;
        }

        // ── M5 API surface (Rampart layer + per-layer queries) ─────────

        /// <summary>
        /// task-112 M5 -- tests whether the cell at <paramref name="cell"/>
        /// (integer cell coordinates) is passable on the requested layer.
        /// Layer 0 = Ground, layer 1 = Rampart. Returns false for
        /// out-of-bounds cells, out-of-range layers, or when the cost
        /// field singleton hasn't been bootstrapped yet.
        /// </summary>
        public static bool IsCellPassableForLayer(int2 cell, byte layer)
        {
            var w = EntityWorld.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated) return false;
            var em = w.EntityManager;

            var gridQuery = em.CreateEntityQuery(typeof(NavGridSingleton));
            if (gridQuery.IsEmptyIgnoreFilter) { gridQuery.Dispose(); return false; }
            var grid = gridQuery.GetSingleton<NavGridSingleton>();
            gridQuery.Dispose();

            var costQuery = em.CreateEntityQuery(typeof(NavCostField));
            if (costQuery.IsEmptyIgnoreFilter) { costQuery.Dispose(); return false; }
            var cost = costQuery.GetSingleton<NavCostField>();
            costQuery.Dispose();

            if (!cost.Cost.IsCreated) return false;
            if (layer >= cost.LayerCount) return false;
            if (cell.x < 0 || cell.x >= grid.Width || cell.y < 0 || cell.y >= grid.Height) return false;

            int idx = layer * (cost.Width * cost.Height) + cell.y * cost.Width + cell.x;
            byte costByte = cost.Cost[idx];
            // Treat both impassable (255) and conditional/gate (254) as
            // not-passable at the query layer; gate eligibility is
            // resolved by LayerTransitionSystem.
            return costByte != NavCostField.CostImpassable
                && costByte != NavCostField.CostConditional;
        }

        /// <summary>
        /// task-112 M5 -- world position -> integer cell on the requested
        /// layer. Returns the same (x, z) cell regardless of layer (the
        /// grid is per-cell in the XZ plane, layer chosen by the caller);
        /// the layer argument is accepted for API symmetry with
        /// <see cref="IsCellPassableForLayer"/>. Returns int.MinValue
        /// cells when the grid singleton is unavailable.
        /// </summary>
        public static int2 WorldToCellAtLayer(float3 world, byte layer)
        {
            // Layer 0 / 1 share XZ grid; this helper exists so callers
            // that walk layers explicitly can write IsCellPassableForLayer(
            // WorldToCellAtLayer(p, layer), layer) without the implicit
            // assumption that the layer choice changes the XZ math.
            // (Future layered grids could re-project; for M5 we don't.)
            _ = layer;
            return WorldToCellInt2(world);
        }

        // ── internal ────────────────────────────────────────────────────

        // Tests (cx, cz) against grid bounds + cost-field passability;
        // writes the cell-centre world position into `out` on success.
        // Preserves the caller's y on the output so height stays a
        // terrain-utility concern.
        private static bool TryCellCentre(
            in NavGridSingleton grid,
            in NavCostField cost,
            int cx,
            int cz,
            float worldY,
            out float3 snapped)
        {
            if (cx < 0 || cx >= grid.Width || cz < 0 || cz >= grid.Height)
            {
                snapped = float3.zero;
                return false;
            }
            int idx = cz * grid.Width + cx;
            if (cost.Cost[idx] == NavCostField.CostImpassable)
            {
                snapped = float3.zero;
                return false;
            }
            snapped = new float3(
                grid.Origin.x + (cx + 0.5f) * grid.CellSize,
                worldY,
                grid.Origin.z + (cz + 0.5f) * grid.CellSize);
            return true;
        }
    }
}
