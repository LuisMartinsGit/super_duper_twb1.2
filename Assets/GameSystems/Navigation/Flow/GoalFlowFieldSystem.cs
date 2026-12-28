// GoalFlowFieldSystem.cs
// Goal-centric WHOLE-MAP flow fields — the pathfinding redesign
// (directive 2026-07-05).
//
// Why: the M3-M7 hierarchical stack (portal graph + per-leg 16x16 flow
// slabs + per-unit path cursors) had no globally-correct base layer. Every
// unit-facing answer depended on a chain of fragile links (path result,
// cursor position, slab cache key), and any broken link silently degraded
// to reactive heuristics that gradient-descend on distance — which a
// concave obstacle (a "U") defeats by definition.
//
// SEEKER-BOUNDED SWEEPS (2026-09-03). The original design integrated the
// WHOLE grid per destination on the claim that one sweep is microsecond
// work "at this game's map sizes (50x50 .. 256x256 cells)". Shipped maps
// are 1026x1026 (1M+ cells): a full sweep is hundreds of milliseconds,
// and under veil-crust Generation churn (~1 bump/s) the re-integration
// treadmill was the profiled "GoalFlowFieldSystem=500ms" frame stall —
// 63 s of hitches in a 5-minute match. The sweep is now a settle-once
// dial-queue Dijkstra that STOPS once every SEEKER (unit actually wanting
// this field) is settled, plus a fixed cost margin: work is proportional
// to the region the units and their routes occupy, not to the map.
// Cells the sweep never reached are stamped NavFlowConstants.NotCovered;
// samplers fall back to the direct bearing there, and this system
// re-integrates a field as soon as a seeker stands on an uncovered cell,
// so coverage converges in one extra integration. The early-out is
// budgeted in COST UNITS, never wall-clock — bit-for-bit deterministic,
// so it is lockstep-safe in multiplayer. Only a sweep whose frontier
// exhausted naturally may stamp NoDirection ("provably unreachable").
//
// What it does: every tick, collect the distinct (goalCell, factionIdx)
// keys of all units holding an active DesiredDestination; for keys missing
// from the cache (or stale against NavCostField.Generation, or not
// covering one of their seekers), run one seeker-bounded integration
// (settle-once dial-queue Dijkstra from the goal, octile 10/14 costs,
// wall-clearance bias — the exact cost conventions of the retired
// per-tile slab integrator) and store a direction-byte field.
// FlowFollowSystem then answers every unit's "which way?" with one array
// read. Formation moves need nothing special: each unit's slot destination
// is its own goal key, and slots that share a cell share a field.
//
// Faction in the key: conditional gate cells (cost 254) are walkable only
// for the owner faction encoded in the cell flags, so fields are integrated
// per faction. Group moves are single-faction, so this costs nothing in
// practice. Factionless units use sentinel 0xFF (gates closed).
//
// Unreachable is EXPLICIT — but only a FULL sweep may claim it: when the
// frontier exhausts naturally, unreached cells get NoDirection and
// FlowFollow makes units hold position instead of grinding into the
// blocker. A sweep cut short by the seeker bound stamps NotCovered
// instead, which proves nothing. Goals clicked ON a blocker are snapped
// to the nearest walkable cell (bounded deterministic ring search)
// before integrating.
//
// SHUT IN BY WHAT SOMEBODY HAS BUILT (2026-12-28, docs/Design/
// Navigation_And_Formations.md §2.12). Where walls, buildings or somebody
// else's gates close every way to a goal, the sweep runs dry inside and the
// one who asks is never reached. Then it goes on through what was built, ring
// by ring, and the way ends (NavFlowConstants.WayEnds) at the last open cell
// before the wall. Rock and water are never gone through.
//
// Determinism: integer costs, fixed neighbour order, deterministic key
// collection (chunk-walk order), sequential Burst .Run() integration,
// LRU eviction with smallest-slot tie-break. No wall-clock, no floats in
// sim-affecting decisions (the dir byte is quantized once at bake).

using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Navigation;

// ═══════════════════════════════════════════════════════════════════════
// COMPONENTS (global namespace, matching the other Nav* components)
// ═══════════════════════════════════════════════════════════════════════

/// <summary>Cache key: one whole-map flow field per destination BUCKET per
/// faction (gates are per-faction passable). GoalCell is QUANTIZED — see
/// GoalFlowQuant — so the per-slot destinations of one formation collapse
/// into a handful of shared fields instead of one field per unit.</summary>
public struct GoalFlowKey : IEquatable<GoalFlowKey>
{
    /// <summary>Ground variant: bridge deck-only cells are IMPASSABLE — pure
    /// ground routing (units go around cliffs, never through bridges).</summary>
    public const byte VariantGround = 0;
    /// <summary>Bridge variant: deck-only cells crossable via mount cells —
    /// used when the ground variant can't reach the unit (sealed ring, or
    /// the unit stands on a deck).</summary>
    public const byte VariantBridge = 1;
    /// <summary>First of the deck variants (maps with overpasses): the goal
    /// lies ON a deck, one variant for each height band, so a point on a bridge
    /// and the point under it are two goals (NavDeckNodes.DeckVariant).</summary>
    public const byte VariantDeck = 2;

    public int2 GoalCell;     // quantized bucket coordinates, not raw cells
    public byte FactionIdx;   // 0..7, or 0xFF = no faction (gates closed)
    public byte Variant;      // VariantGround / VariantBridge / VariantDeck + band

    public bool Equals(GoalFlowKey other)
        => GoalCell.Equals(other.GoalCell) && FactionIdx == other.FactionIdx
           && Variant == other.Variant;

    /// <summary>Total order over keys — REQUIRED for lockstep: any list of
    /// keys that feeds a budget or a slot allocator must be sorted with this
    /// before use, or peers pick different work on the same tick (their
    /// chunk-walk collection orders differ by construction).</summary>
    public struct Order : System.Collections.Generic.IComparer<GoalFlowKey>
    {
        public int Compare(GoalFlowKey a, GoalFlowKey b)
        {
            if (a.GoalCell.x != b.GoalCell.x) return a.GoalCell.x - b.GoalCell.x;
            if (a.GoalCell.y != b.GoalCell.y) return a.GoalCell.y - b.GoalCell.y;
            if (a.FactionIdx != b.FactionIdx) return a.FactionIdx - b.FactionIdx;
            return a.Variant - b.Variant;
        }
    }

    public override int GetHashCode()
        => (GoalCell.x * 73856093) ^ (GoalCell.y * 19349663)
           ^ (FactionIdx * 83492791) ^ (Variant * 668265263);
}

/// <summary>
/// Goal-bucket quantization shared by the field producer and the sampler
/// (the two MUST agree bit-for-bit). Buckets are ~8 m squares: fields are
/// only used to get a unit NEAR its destination (the final approach runs
/// on the LOS bearing to the exact DesiredDestination), so nearby slot
/// goals can share one field. Deterministic — pure integer math off the
/// lockstep-identical grid config.
/// </summary>
public static class GoalFlowQuant
{
    public const float BucketWorldSize = 8f;

    /// <summary>Cells within which a unit that sees its goal needs no field.
    /// Sizes a per-tick line walk, not a tuning value.</summary>
    public const int SightSkipCells = 48;

    /// <summary>Buckets around a goal searched for a live field to reuse (~24 m).</summary>
    public const int AliasBuckets = 3;
    /// <summary>GoalFlowFieldCache.Alias: "no field nearby" (memoised for the tick).</summary>
    public const byte NoAliasVariant = 255;

    /// <summary>The goal a unit's FIELD aims at when it marches in formation:
    /// the group's destination. False for everyone else, and for a member out
    /// of rank fighting, who chases on its own. The producer and the sampler
    /// MUST both ask here or they would disagree on the key.</summary>
    public static bool TryFieldGoal(Entity u, ref ComponentLookup<FormationMemberState> member,
        ref ComponentLookup<Target> target, out float3 goal)
    {
        goal = default;
        if (!member.HasComponent(u) || !member.IsComponentEnabled(u)) return false;
        var m = member[u];
        if (m.HasFieldGoal == 0) return false;
        if (target.HasComponent(u) && target[u].Value != Entity.Null) return false;
        goal = m.FieldGoal;
        return true;
    }

    /// <summary>FlowFollowSystem's line-of-sight walk, on cells (same rules:
    /// walls block, gates admit owner and allies, deck-only strips break the
    /// line, no corner squeeze).</summary>
    public static bool CanSee(in NativeArray<byte> cost, in NativeArray<byte> flags, int w, int h,
        int x0, int z0, int x1, int z1, byte faction)
    {
        if (x0 < 0 || x0 >= w || z0 < 0 || z0 >= h || x1 < 0 || x1 >= w || z1 < 0 || z1 >= h) return false;
        int dx = math.abs(x1 - x0), dz = math.abs(z1 - z0);
        int sx = x0 < x1 ? 1 : -1, sz = z0 < z1 ? 1 : -1;
        int err = dx - dz, x = x0, z = z0;
        int maxSteps = w + h;
        for (int step = 0; step < maxSteps; step++)
        {
            int idx = z * w + x;
            byte c = cost[idx];
            if (c == NavCostField.CostImpassable) return false;
            if (c == NavCostField.CostConditional
                && !Alliances.AreAlliedBurst((byte)(flags[idx] & NavCostField.FlagOwnerMask), faction)) return false;
            if (c == NavCostField.CostBridgeDeckOnly) return false;
            if (x == x1 && z == z1) return true;
            int e2 = err * 2;
            bool stepX = e2 > -dz, stepZ = e2 < dx;
            if (stepX && stepZ
                && (cost[z * w + x + sx] == NavCostField.CostImpassable
                    || cost[(z + sz) * w + x] == NavCostField.CostImpassable))
                return false;
            if (stepX) { err -= dz; x += sx; }
            if (stepZ) { err += dx; z += sz; }
        }
        return false;
    }

    /// <summary>Cells per bucket edge for a given grid cell size.</summary>
    public static int CellsPerBucket(float cellSize)
    {
        int q = (int)(BucketWorldSize / cellSize + 0.5f);
        return q < 1 ? 1 : q;
    }
}

/// <summary>Per-slot metadata for one cached whole-map field.</summary>
public struct GoalFlowSlot
{
    public int DirOffset;       // into GoalFlowFieldCache.DirPool
    public int LastUsedTick;    // LRU
    public int Generation;      // NavCostField.Generation at integration time
    public int IntegratedTick;  // TickCounter at last integration (refresh throttle)
    public byte Valid;
    /// <summary>1 = the integration hit GoalFlowFieldSystem.MaxSettledCellsPerSweep
    /// and stopped short. A NotCovered seeker cell on a capped field waits
    /// out the stale cooldown instead of forcing an immediate re-integration
    /// (which would only hit the same cap again next tick).</summary>
    public byte Capped;
}

/// <summary>
/// Singleton owning the pool of cached whole-map goal fields. Allocated by
/// GoalFlowFieldSystem; read by FlowFollowSystem's sampler job.
/// </summary>
public struct GoalFlowFieldCache : IComponentData
{
    public NativeHashMap<GoalFlowKey, int> SlotIndex;
    public NativeArray<GoalFlowSlot> Slots;
    public NativeArray<GoalFlowKey> SlotKeys;
    /// <summary>This tick: a field-less goal key -> the nearby field its units
    /// walk (2026-11-04). Variant NoAliasVariant = none near.</summary>
    public NativeHashMap<GoalFlowKey, GoalFlowKey> Alias;
    public NativeArray<byte> DirPool;          // SlotCount * CellCount
    /// <summary>For every field, what each lift of a wall does in it (NavLiftRide): SlotCount * WallWalks.Lifts.</summary>
    public NativeArray<byte> LiftPool;
    public NativeArray<uint> IntegrationScratch; // CellCount (sequential reuse)
    public int SlotCount;
    /// <summary>Values in one field: the grid's cells, plus the deck nodes:
    /// those of the map's overpasses and the stock of the wall-walks
    /// (NavDeckField.Room).</summary>
    public int CellCount;
    public int TickCounter;
}

/// <summary>What a field says about a lift (GoalFlowFieldCache.LiftPool): the
/// way to its goal leads up it, down it to one of its doors, or neither. Only
/// somebody standing in it, on a cell the field gives no direction, asks.</summary>
public static class NavLiftRide
{
    public const byte None = 0, Up = 1, Down = 2;      // Down + the number of the door
    public const int MostDoors = 250;
}

namespace TheWaningBorder.Navigation
{
    /// <summary>
    /// Computes and caches whole-map goal flow fields. Runs after the cost
    /// stamps (so integrations see this tick's world) and before
    /// FlowFollowSystem (so a freshly integrated field is sampled the same
    /// tick).
    /// </summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BuildingCostStampSystem))]
    [UpdateBefore(typeof(FlowFollowSystem))]
    public partial struct GoalFlowFieldSystem : ISystem
    {
        /// <summary>Cached whole-map fields. 488 fills a 512 MB budget on the largest map
        /// (1 byte per cell of a 1026 x 1026 grid); a smaller map spends proportionally
        /// less. Beyond it LRU eviction and the fair shares decide (2026-11-04).</summary>
        public const int SlotCountDefault = 488;

        /// <summary>Of the pool, all the curse may hold (it marches few waves).
        /// The rest is split equally among the living players; a share is a
        /// guarantee, and what its owner leaves unused may be borrowed.</summary>
        public const int CurseSlots = 10;

        /// <summary>Max fields integrated per tick — keeps a mass re-order
        /// (or a stamp-generation bump invalidating everything) from
        /// spiking one frame. Units whose field is pending fall back to
        /// direct-bearing for the tick or two it takes.</summary>
        public const int MaxIntegrationsPerTick = 8;

        /// <summary>
        /// Under deterministic lockstep a detached batch goes live exactly
        /// this many ticks after it was scheduled — a TICK count, never "when
        /// the job happens to finish", so every peer and every replay flips
        /// the same fields on the same tick. Engine-side (job latency), not
        /// tuning. 2026-10-09: the old synchronous lockstep path stalled the
        /// main thread on every integration — 73% of a headless 8-player
        /// match's slow-frame time, and solo lockstep made every skirmish pay it.
        /// </summary>
        /// 2 -> 6 (2026-10-15): LockstepManager runs up to 8 ticks in one
        /// frame when it catches up, so a 2-tick latency flipped — and
        /// Complete()d — a batch scheduled in the SAME frame, stalling the
        /// main thread on the full integration exactly when the frame was
        /// already over budget. Six ticks is ~0.1 s of extra direct-bearing
        /// walking on a fresh order and almost always a whole frame of
        /// worker time.
        public const int LockstepFlipLatencyTicks = 6;

        /// <summary>Ring radius (cells) for snapping a blocked goal cell to
        /// the nearest walkable one.</summary>
        public const int GoalSnapRadius = 8;

        /// <summary>Minimum ticks between re-integrations of a STALE (but
        /// valid) field. ~1 s at 60 fps — fields track the moving crust at
        /// that cadence instead of re-integrating every tick under
        /// Generation churn.</summary>
        public const int ReintegrateCooldownTicks = 60;

        /// <summary>How far past the farthest seeker the bounded sweep keeps
        /// integrating, in integration cost units (StepCardinal = 10 per
        /// cell, so 400 ~= 40 cells of slack). Covers formation spread, the
        /// virtual formation leader, and units drifting off-path between
        /// refreshes without paying for the whole map.</summary>
        public const uint CoverageMarginCost = 400;

        /// <summary>Per-field cap on collected seeker cells. Beyond it the
        /// extras are dropped for the batch — the coverage re-trigger picks
        /// any genuinely uncovered straggler up next tick.</summary>
        public const int MaxSeekersPerField = 1024;

        /// <summary>Hard ceiling on cells one sweep may SETTLE (2026-10-15).
        /// The seeker bound keeps ordinary sweeps small, but a seeker the
        /// sweep cannot settle quickly (far off, or walled away) used to
        /// flood the whole 1M-cell map — the 500 ms peaks. Past the cap the
        /// sweep stops exactly like a seeker-bounded one (unreached cells
        /// NotCovered, units there use the direct bearing) and the slot is
        /// flagged Capped. Counted in cells, never time — deterministic.
        /// Sized well above a typical march (a ~450 m radius of open ground at
        /// 1 m cells) so only pathological sweeps meet it; lower it to trade
        /// long-range routing for worker time.</summary>
        public const int MaxSettledCellsPerSweep = 640_000;

        private Entity _cacheEntity;
        private byte _initialised;
        private EntityQuery _unitQuery;

        // System-side mirrors of the cache's pools — the only way to free them
        // once the end-of-match wipe has taken the component that held them.
        private NativeHashMap<GoalFlowKey, int> _slotIndex;
        private NativeHashMap<GoalFlowKey, GoalFlowKey> _alias;
        private EntityQuery _groupQuery;
        private EntityQuery _bankQuery;
        private EntityQuery _eliminatedQuery;
        private int _alivePlayers;
        private NativeArray<GoalFlowSlot> _slots;
        private NativeArray<GoalFlowKey> _slotKeys;
        private NativeArray<byte> _dirPool, _liftPool;
        private NativeArray<uint> _integrationScratch;
        // Written-region bookkeeping so a job clears only what the previous
        // job on the same slice dirtied, instead of memsetting whole-map
        // slices (4 MB of scratch + 1 MB of directions per field at 1026²).
        // int4 = (minX, minZ, maxX, maxZ); minX == int.MinValue = unknown
        // (full clear). Outside its box a scratch slice is all uint.MaxValue
        // and a dir slice is all _dirSentinels[slot].
        private NativeArray<int4> _scratchBoxes;
        private NativeArray<int4> _dirBoxes;
        private NativeArray<byte> _dirSentinels;

        /// <summary>Free the cache pools via the mirrors.</summary>
        private void ReleaseCache()
        {
            if (_cappedFlags.IsCreated) _cappedFlags.Dispose();
            _cappedFlags = default;
            if (_scratchBoxes.IsCreated) _scratchBoxes.Dispose();
            if (_dirBoxes.IsCreated) _dirBoxes.Dispose();
            if (_dirSentinels.IsCreated) _dirSentinels.Dispose();
            _scratchBoxes = default;
            _dirBoxes = default;
            _dirSentinels = default;
            if (_slotIndex.IsCreated) _slotIndex.Dispose();
            if (_alias.IsCreated) _alias.Dispose();
            _alias = default;
            if (_slots.IsCreated) _slots.Dispose();
            if (_slotKeys.IsCreated) _slotKeys.Dispose();
            if (_dirPool.IsCreated) _dirPool.Dispose();
            if (_liftPool.IsCreated) _liftPool.Dispose();
            _liftPool = default;
            if (_integrationScratch.IsCreated) _integrationScratch.Dispose();
            _slotIndex = default;
            _slots = default;
            _slotKeys = default;
            _dirPool = default;
            _integrationScratch = default;
        }

        // ── Detached (async) integration state ─────────────────────────
        // The old code scheduled the batch and Complete()d it in the same
        // update — a ~12 ms MAIN-THREAD stall on every mass move order
        // (profiler: JobHandle.Complete -> IntegrateGoalFieldJob). The
        // batch now runs DETACHED from the frame's dependency chain:
        //   * jobs read a private SNAPSHOT of the cost field, so later
        //     stamp writers never conflict with in-flight readers;
        //   * jobs write only DirPool slices of slots claimed Valid = 2,
        //     which the sampler ignores by contract (and the job's pool
        //     fields already disable container safety);
        //   * the slots flip to Valid = 1 at the top of the NEXT update —
        //     the jobs had the whole previous frame on worker threads, so
        //     the Complete() there is normally free.
        // Under deterministic lockstep the batch is detached too, but it
        // flips live LockstepFlipLatencyTicks ticks after it was scheduled
        // (Complete() then, blocking only if the workers are still busy), so
        // field availability depends on the tick count, never the frame rate.
        private NativeArray<byte> _costSnapshot;
        private NativeArray<byte> _flagsSnapshot;
        private NativeList<int> _pendingSlots;
        private Unity.Jobs.JobHandle _pendingHandle;
        private int _pendingGeneration;
        // The cache TickCounter the pending batch was scheduled on (lockstep flip).
        private int _pendingTick;
        // The cost Generation the snapshot above was copied at. The copy is
        // taken only when the field has actually changed since (every cost
        // writer bumps Generation), not once per detached batch.
        private int _snapshotGeneration;
        private int _snapshotEpoch;
        private byte _snapshotValid;

        /// <summary>Last SimCadence epoch this system re-phased its cache
        /// TickCounter to. -1 forces a reset on the first update. See the
        /// TickCounter reset in OnUpdate.</summary>
        private int _lastEpoch;

        /// <summary>NavDeckField.Revision the cache was sized and filled for.
        /// Moves only on maps with overpasses.</summary>
        private int _deckRevision;

        // Seeker cells for the in-flight batch, one disjoint slice per job
        // (same non-overlap guarantee as _integrationScratch: a new batch is
        // only written while no detached batch is pending).
        private NativeArray<int> _seekerPool;

        // Per-cell "an impassable cell is among my 8 neighbours" (0/1),
        // derived from the cost snapshot whenever it is re-copied. Relax
        // used to re-derive it with 8 reads per relaxation — ~8x per settled
        // cell. Bit-identical to the old NearWall() by construction.
        private NativeArray<byte> _nearWallSnapshot;
        private Unity.Jobs.JobHandle _nearWallHandle;

        // Per-slot capped flag written by the job (disjoint DirSlot entry),
        // copied into GoalFlowSlot.Capped when the batch flips live.
        private NativeArray<byte> _cappedFlags;

        // Units that never READ a goal field are not keys and not seekers
        // (2026-10-15): the integrator ignores flow for rampart walkers and
        // flyers, and does not move a unit mid layer-traversal at all. They
        // used to request (and pin) fields nobody sampled.
        private ComponentLookup<NavLayerIndex> _layerLookup;
        private ComponentLookup<FlyingTag> _flyingLookup;
        private ComponentLookup<LayerTraversalState> _traversalLookup;
        private ComponentLookup<FormationMemberState> _memberLookup;
        private ComponentLookup<Target> _targetLookup;
        private WallClimbers _climbers;

        // Per-tick key / seeker collection output, persistent and cleared
        // each tick (perf pass 2026-10-16) - see CollectGoalKeysJob.
        private NativeList<GoalFlowKey> _wanted;
        private NativeHashMap<GoalFlowKey, byte> _seen;
        private NativeList<GoalSeekerRec> _seekerRecs;

        public void OnCreate(ref SystemState state)
        {
            _wanted = new NativeList<GoalFlowKey>(64, Allocator.Persistent);
            _seen = new NativeHashMap<GoalFlowKey, byte>(64, Allocator.Persistent);
            _seekerRecs = new NativeList<GoalSeekerRec>(1024, Allocator.Persistent);

            _initialised = 0;
            _lastEpoch = -1;   // force a TickCounter re-phase on first update
            state.RequireForUpdate<NavCostField>();
            state.RequireForUpdate<NavGridSingleton>();

            _pendingSlots = new NativeList<int>(MaxIntegrationsPerTick, Allocator.Persistent);
            _seekerPool = new NativeArray<int>(MaxIntegrationsPerTick * MaxSeekersPerField,
                Allocator.Persistent, NativeArrayOptions.UninitializedMemory);

            _unitQuery = SystemAPI.QueryBuilder()
                .WithAll<UnitTag, LocalTransform, DesiredDestination, FactionTag>()
                .Build();
            _groupQuery = SystemAPI.QueryBuilder().WithAll<FormationGroup>().Build();
            _bankQuery = SystemAPI.QueryBuilder()
                .WithAll<FactionTag, TheWaningBorder.Economy.FactionResources>().Build();
            _eliminatedQuery = SystemAPI.QueryBuilder().WithAll<EliminatedFactionRecord>().Build();

            _layerLookup = state.GetComponentLookup<NavLayerIndex>(true);
            _flyingLookup = state.GetComponentLookup<FlyingTag>(true);
            _traversalLookup = state.GetComponentLookup<LayerTraversalState>(true);
            _memberLookup = state.GetComponentLookup<FormationMemberState>(true);
            _targetLookup = state.GetComponentLookup<Target>(true);
            _climbers = new WallClimbers(ref state);
        }

        public void OnUpdate(ref SystemState state)
        {
            var em = state.EntityManager;
            var grid = SystemAPI.GetSingleton<NavGridSingleton>();
            var cost = SystemAPI.GetSingleton<NavCostField>();
            if (!cost.Cost.IsCreated) return;

            // The second walking level of overpasses (NavDeckNodes): taken again
            // when the bridges, the walkable mask or the grid changed. This
            // system owns the rebuild because its detached jobs are the only
            // readers that outlive a tick.
            bool stale = NavDeckField.IsStale(in grid), walls = WallWalks.Any || WallWalks.Waiting;
            if (stale || WallWalks.Waiting)
            {
                _pendingHandle.Complete();
                _nearWallHandle.Complete();
                em.CompleteAllTrackedJobs();
                if (stale) NavDeckField.Rebuild(in grid);
                // The walks on the walls: a stretch was finished, or has fallen.
                if (walls && NavDeckField.IsLive)
                {
                    NavDeckField.MapWalls(in grid, in cost);
                    ForgetWalks(ref cost);
                    SystemAPI.SetSingleton(cost);
                }
            }
            var decks = NavDeckField.View(in grid);
            bool decksMoved = _deckRevision != NavDeckField.Revision;

            // Existence-gated: the end-of-match wipe destroys this cache while
            // the system survives, and the unguarded GetSingleton below would
            // then throw every frame. Rebuilding also re-sizes the pools to the
            // NEW grid, which a latch would have skipped on a different map.
            if (_initialised == 0
                || !em.Exists(_cacheEntity)
                || !em.HasComponent<GoalFlowFieldCache>(_cacheEntity)
                || decksMoved)
            {
                // Detached integration jobs may still be reading the old pools.
                _pendingHandle.Complete();
                ReleaseCache();
                if (decksMoved) _pendingSlots.Clear();   // they name slots of the old pool
                _deckRevision = NavDeckField.Revision;

                _initialised = 1;
                int cellCount = NavDeckField.Room(in grid);
                var cache = new GoalFlowFieldCache
                {
                    SlotIndex = new NativeHashMap<GoalFlowKey, int>(SlotCountDefault * 2, Allocator.Persistent),
                    Alias = new NativeHashMap<GoalFlowKey, GoalFlowKey>(256, Allocator.Persistent),
                    Slots = new NativeArray<GoalFlowSlot>(SlotCountDefault, Allocator.Persistent,
                        NativeArrayOptions.ClearMemory),
                    SlotKeys = new NativeArray<GoalFlowKey>(SlotCountDefault, Allocator.Persistent,
                        NativeArrayOptions.ClearMemory),
                    DirPool = new NativeArray<byte>(SlotCountDefault * cellCount, Allocator.Persistent,
                        NativeArrayOptions.UninitializedMemory),
                    LiftPool = new NativeArray<byte>(SlotCountDefault * WallWalks.Lifts, Allocator.Persistent),
                    // One scratch slice per concurrent integration so the
                    // per-tick batch can run in PARALLEL on worker threads.
                    IntegrationScratch = new NativeArray<uint>(MaxIntegrationsPerTick * cellCount,
                        Allocator.Persistent, NativeArrayOptions.UninitializedMemory),
                    SlotCount = SlotCountDefault,
                    CellCount = cellCount,
                    TickCounter = 0,
                };
                if (!decksMoved || !em.Exists(_cacheEntity) || !em.HasComponent<GoalFlowFieldCache>(_cacheEntity))
                    _cacheEntity = em.CreateEntity(typeof(GoalFlowFieldCache));
                em.SetComponentData(_cacheEntity, cache);
                // Mirror the pools so a rebuild after a wipe can free them.
                _slotIndex = cache.SlotIndex;
                _alias = cache.Alias;
                _slots = cache.Slots;
                _slotKeys = cache.SlotKeys;
                _dirPool = cache.DirPool;
                _liftPool = cache.LiftPool;
                _integrationScratch = cache.IntegrationScratch;
                _scratchBoxes = new NativeArray<int4>(MaxIntegrationsPerTick, Allocator.Persistent);
                _dirBoxes = new NativeArray<int4>(SlotCountDefault, Allocator.Persistent);
                _dirSentinels = new NativeArray<byte>(SlotCountDefault, Allocator.Persistent);
                _cappedFlags = new NativeArray<byte>(SlotCountDefault, Allocator.Persistent,
                    NativeArrayOptions.ClearMemory);
                for (int i = 0; i < _scratchBoxes.Length; i++) _scratchBoxes[i] = new int4(int.MinValue);
                for (int i = 0; i < _dirBoxes.Length; i++) _dirBoxes[i] = new int4(int.MinValue);
                _snapshotValid = 0;
                // Snapshot arrays are allocated lazily at the copy site —
                // Cost/Flags are LAYERED (Width*Height*LayerCount), NOT the
                // ground cellCount this cache works in; sizing them here at
                // cellCount threw "source and destination length must be the
                // same" every tick.
            }

            var cacheSingleton = SystemAPI.GetSingleton<GoalFlowFieldCache>();

            // PHASE-ALIGN THE COUNTER AT MATCH START (2026-09-04, MP harness
            // catch #5 — the tick-1956 fork). TickCounter drives the LRU and
            // the round-robin `rrStart = TickCounter % wanted.Length` that
            // picks WHICH goal fields integrate this tick when more are wanted
            // than the per-tick budget (4). But it was self-incremented every
            // OnUpdate — INCLUDING the pre-match bootstrap frames, of which
            // each peer runs a machine-dependent number before LockstepFixedStep
            // takes over. So two peers entered tick 0 with different TickCounter
            // phases; identical for as long as every tick wanted <= 4 fields,
            // then the moment a mid-game tick wanted 5+, the round-robin picked
            // DIFFERENT fields to refresh on each peer — one got a fresh flow
            // field, the other a stale one — and units sampled divergent
            // directions. The exact SimCadence bug class, so the exact
            // SimCadence fix: re-phase to 0 when the match epoch flips at
            // tick 0, after which every peer increments once per lockstep tick
            // from the same base.
            int epoch = SimCadence.Epoch;
            if (epoch != _lastEpoch)
            {
                _lastEpoch = epoch;
                cacheSingleton.TickCounter = 0;
                // A batch scheduled in the machine-dependent pre-match frames
                // must not flip on a peer-dependent tick: drain and drop it.
                if (_pendingSlots.Length > 0)
                {
                    _pendingHandle.Complete();
                    for (int i = 0; i < _pendingSlots.Length; i++)
                    {
                        var dropped = cacheSingleton.Slots[_pendingSlots[i]];
                        if (dropped.Valid == 2) { dropped.Valid = 0; cacheSingleton.Slots[_pendingSlots[i]] = dropped; }
                    }
                    _pendingSlots.Clear();
                }
            }
            cacheSingleton.TickCounter++;

            if (_unitQuery.IsEmpty && _pendingSlots.Length == 0)
            {
                SystemAPI.SetSingleton(cacheSingleton);
                return;
            }

            // Drain in-flight stamp jobs before reading the cost field and
            // (below) writing the dir pool the sampler reads.
            state.Dependency.Complete();

            // Flip last tick's detached batch live once its jobs are done.
            // They ran on worker threads through the previous frame, so
            // IsCompleted is the overwhelmingly common case and the
            // Complete() is free (contrast: the old same-tick Complete
            // stalled the main thread for the full integration).
            bool lockstep = GameSettings.UsesLockstep && GameSettings.DeterministicLockstep;
            bool flipDue = lockstep
                ? cacheSingleton.TickCounter - _pendingTick >= LockstepFlipLatencyTicks
                : _pendingHandle.IsCompleted;
            if (_pendingSlots.Length > 0 && flipDue)
            {
                _pendingHandle.Complete();
                for (int i = 0; i < _pendingSlots.Length; i++)
                {
                    int pendingSlot = _pendingSlots[i];
                    var pendingMeta = cacheSingleton.Slots[pendingSlot];
                    if (pendingMeta.Valid != 2) continue; // reset meanwhile
                    pendingMeta.DirOffset = pendingSlot * cacheSingleton.CellCount;
                    pendingMeta.Generation = _pendingGeneration;
                    pendingMeta.LastUsedTick = cacheSingleton.TickCounter;
                    pendingMeta.IntegratedTick = cacheSingleton.TickCounter;
                    pendingMeta.Capped = _cappedFlags[pendingSlot];
                    pendingMeta.Valid = 1;
                    cacheSingleton.Slots[pendingSlot] = pendingMeta;
                }
                _pendingSlots.Clear();
            }

            if (_unitQuery.IsEmpty)
            {
                SystemAPI.SetSingleton(cacheSingleton);
                return;
            }

            int quant = GoalFlowQuant.CellsPerBucket(grid.CellSize);

            // ── Collect distinct needed keys in deterministic order ───────
            // Burst (perf pass 2026-10-16): the two per-unit passes below
            // used to run as MANAGED loops on the main thread — a component
            // lookup, a hash lookup and a cost read per unit per variant,
            // twice, every tick, over every unit holding a destination. They
            // are now CollectGoalKeysJob / CollectSeekersJob, Run() on the
            // main thread (single-threaded, so the walk order, the LRU bumps
            // and the seeker order are exactly the old loops'), into
            // persistent containers instead of per-tick Temp allocations.
            using var dests = _unitQuery.ToComponentDataArray<DesiredDestination>(Allocator.TempJob);
            using var factions = _unitQuery.ToComponentDataArray<FactionTag>(Allocator.TempJob);
            using var xforms = _unitQuery.ToComponentDataArray<LocalTransform>(Allocator.TempJob);
            using var unitEntities = _unitQuery.ToEntityArray(Allocator.TempJob);

            // Units that never sample a goal field (see the lookups' note).
            // A flying FORMATION MEMBER still counts: the group's virtual
            // leader samples the field for its own bearing, and a member's
            // key is what keeps that field alive.
            _layerLookup.Update(ref state);
            _flyingLookup.Update(ref state);
            _traversalLookup.Update(ref state);
            _memberLookup.Update(ref state);
            _targetLookup.Update(ref state);
            _climbers.Update(ref state);

            _wanted.Clear();
            _seen.Clear();
            _seekerRecs.Clear();
            cacheSingleton.Alias.Clear();
            using var groups = _groupQuery.ToComponentDataArray<FormationGroup>(Allocator.TempJob);
            new CollectGoalKeysJob
            {
                Dests = dests,
                Factions = factions,
                Xforms = xforms,
                Entities = unitEntities,
                Layer = _layerLookup,
                Flying = _flyingLookup,
                Traversal = _traversalLookup,
                Member = _memberLookup,
                TargetL = _targetLookup,
                Climbers = _climbers,
                Cost = cost.Cost,
                Flags = cost.Flags,
                CostGeneration = cost.Generation,
                GridOrigin = grid.Origin,
                CellSize = grid.CellSize,
                Width = grid.Width,
                Height = grid.Height,
                Quant = quant,
                Bridges = (byte)(TheWaningBorder.World.Terrain.BridgeSurface.HasAny || decks.HasDecks != 0 ? 1 : 0),
                SlotIndex = cacheSingleton.SlotIndex,
                Slots = cacheSingleton.Slots,
                DirPool = cacheSingleton.DirPool,
                CellCount = cacheSingleton.CellCount,
                TickCounter = cacheSingleton.TickCounter,
                Wanted = _wanted,
                Seen = _seen,
                SeekerRecs = _seekerRecs,
                Groups = groups,
                Alias = cacheSingleton.Alias,
                Decks = decks,
            }.Run();
            var wanted = _wanted;

            // ── Integrate up to the per-tick budget, in parallel ───────────
            // Each job writes a disjoint DirPool slice and owns a disjoint
            // scratch slice, so the batch fans out across worker threads;
            // the main thread only pays the sync at the end.
            int budget = math.min(wanted.Length, MaxIntegrationsPerTick);

            // Detached batches share one scratch buffer — never overlap two.
            // (A busy previous batch defers this tick's integrations; the
            // wanted keys re-collect next tick.)
            // DeterministicLockstep only means anything in multiplayer (its
            // own doc says so, and nothing ever sets it false) — the raw
            // read here kept every single-player match on the synchronous
            // main-thread stall path the detached design exists to avoid.
            // 2026-10-09: no synchronous path any more — lockstep detaches
            // too and flips on a fixed tick (LockstepFlipLatencyTicks).
            bool synchronous = false;
            if (_pendingSlots.Length > 0) budget = 0;

            if (budget > 0)
            {
                var handles = new NativeList<Unity.Jobs.JobHandle>(budget, Allocator.Temp);
                var slots = new NativeList<int>(budget, Allocator.Temp);

                // Batch keys are fixed before the seeker pass below needs
                // to match units against them.
                var batchKeys = new NativeArray<GoalFlowKey>(budget, Allocator.TempJob);
                var seekerCounts = new NativeArray<int>(budget, Allocator.TempJob,
                    NativeArrayOptions.ClearMemory);

                if (!synchronous)
                {
                    // Coherent private snapshot for the detached jobs (the
                    // stamp jobs were drained above); later stamp writes to
                    // the LIVE arrays no longer touch what the jobs read.
                    // Sized from the SOURCE arrays: Cost/Flags are layered
                    // (Width*Height*LayerCount) — and rebuilt here if the
                    // grid is ever reallocated. Safe to dispose: the
                    // _pendingSlots gate above guarantees no detached job is
                    // in flight when this branch runs.
                    if (!_costSnapshot.IsCreated || _costSnapshot.Length != cost.Cost.Length)
                    {
                        if (_costSnapshot.IsCreated) _costSnapshot.Dispose();
                        _costSnapshot = new NativeArray<byte>(cost.Cost.Length,
                            Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                        _snapshotValid = 0;
                    }
                    if (!_flagsSnapshot.IsCreated || _flagsSnapshot.Length != cost.Flags.Length)
                    {
                        if (_flagsSnapshot.IsCreated) _flagsSnapshot.Dispose();
                        _flagsSnapshot = new NativeArray<byte>(cost.Flags.Length,
                            Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                        _snapshotValid = 0;
                    }
                    // A mask job from a batch that scheduled no integrations
                    // (every key deferred) is not covered by the pending gate.
                    _nearWallHandle.Complete();
                    int groundCells = grid.Width * grid.Height;
                    if (!_nearWallSnapshot.IsCreated || _nearWallSnapshot.Length != groundCells)
                    {
                        if (_nearWallSnapshot.IsCreated) _nearWallSnapshot.Dispose();
                        _nearWallSnapshot = new NativeArray<byte>(groundCells,
                            Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
                        _snapshotValid = 0;
                    }
                    if (_snapshotValid == 0 || _snapshotGeneration != cost.Generation
                        || _snapshotEpoch != SimCadence.Epoch)
                    {
                        _costSnapshot.CopyFrom(cost.Cost);
                        _flagsSnapshot.CopyFrom(cost.Flags);
                        _snapshotGeneration = cost.Generation;
                        _snapshotEpoch = SimCadence.Epoch;
                        _snapshotValid = 1;
                        // Re-derive the near-wall mask from the new snapshot,
                        // on workers; this batch's integrations depend on it.
                        _nearWallHandle = new NearWallMaskJob
                        {
                            Cost = _costSnapshot,
                            NearWall = _nearWallSnapshot,
                            Width = grid.Width,
                            Height = grid.Height,
                        }.Schedule(grid.Height, 16);
                    }
                    _pendingGeneration = cost.Generation;
                }

                // Round-robin the batch start across ticks (deterministic —
                // TickCounter is sim state, wanted is chunk-walk ordered).
                // Under Generation churn every live key is stale every tick;
                // a fixed wanted[0..budget) meant the SAME first four keys
                // re-integrated forever and everyone else starved.
                // TOTAL ORDER BEFORE THE BUDGET (2026-09-04, MP harness
                // catch #3). `wanted` collects in CHUNK-WALK order, which
                // legitimately differs between lockstep peers — so with a
                // budget smaller than the wish list, peers integrated
                // DIFFERENT fields on the same tick. Units then started
                // following a field 1-2 ticks apart across peers (identical
                // orders, ~0.4 u position skew at speed 6), forking the
                // match at tick 9257 on two different seeds. Sorting by the
                // key's own values makes batch selection peer-identical;
                // everything downstream (slots, seekers, round-robin) then
                // follows the same order everywhere.
                wanted.Sort(new GoalFlowKey.Order());

                // PLAYERS TAKE TURNS (2026-11-04): one busy army must not fill
                // every batch. Within a faction formations come first, and each
                // queue rotates by tick so nothing starves.
                DealBatch(wanted, _seen, batchKeys, cacheSingleton.TickCounter);

                // ── Seeker pass: every unit whose key is in the batch
                // contributes its cell — the sweep must settle all of them
                // before it may stop. Duplicate cells collapse in the job's
                // seeker set; the per-field cap just drops extras (the
                // coverage re-trigger catches any genuinely uncovered
                // straggler next tick). Same clamp math as pass 1.
                // Per batch key: seeker cells dropped as CLOSED to the key
                // (see below). A key whose every seeker was closed still
                // bounds its sweep (StopWithoutSeekers) instead of flooding.
                var droppedClosed = new NativeArray<int>(budget, Allocator.TempJob,
                    NativeArrayOptions.ClearMemory);

                new CollectSeekersJob
                {
                    Recs = _seekerRecs.AsArray(),
                    BatchKeys = batchKeys,
                    Cost = _costSnapshot,
                    Flags = _flagsSnapshot,
                    SeekerPool = _seekerPool,
                    SeekerCounts = seekerCounts,
                    DroppedClosed = droppedClosed,
                    Decks = decks,
                }.Run();

                // Is there another variant to ask for somebody on the ground whom
                // the ground's does not reach (CollectGoalKeysJob, NavDeckNodes.Asks)?
                bool overBridges = decks.HasDecks != 0
                    ? decks.HasBridges != 0 : TheWaningBorder.World.Terrain.BridgeSurface.HasAny;
                for (int i = 0; i < budget; i++)
                {
                    var key = batchKeys[i];

                    // Reuse the stale slot for this key when present; else
                    // allocate/evict.
                    int slot;
                    if (!cacheSingleton.SlotIndex.TryGetValue(key, out slot))
                    {
                        slot = AllocateSlot(ref cacheSingleton, key.FactionIdx, SharePerPlayer(ref state));
                        // Every slot is in use THIS tick: leave the key
                        // unintegrated (its units walk the direct bearing)
                        // rather than evict a field units are sampling now.
                        // It re-collects next tick.
                        if (slot < 0) continue;
                        cacheSingleton.SlotIndex.TryAdd(key, slot);
                        cacheSingleton.SlotKeys[slot] = key;

                        // CLAIM the slot NOW (Valid = 2, "integrating").
                        // Valid was only set after the batch completed, so a
                        // SECOND fresh key in this same batch saw the slot
                        // still free (Valid == 0) and was handed the SAME
                        // slot: two jobs wrote one DirPool slice concurrently
                        // and one key permanently served the OTHER key's
                        // goal field. That was the "workers walk away from
                        // their destination toward the enemy base" bug — and
                        // a lockstep hazard, since thread timing picked the
                        // surviving field.
                        var claim = cacheSingleton.Slots[slot];
                        claim.Valid = 2;
                        claim.LastUsedTick = cacheSingleton.TickCounter;
                        cacheSingleton.Slots[slot] = claim;
                    }
                    else if (!synchronous)
                    {
                        // Stale-refresh of an existing slot: demote to
                        // "integrating" so the sampler stops reading the
                        // slice while the detached job rewrites it. Units
                        // on this field hold for the frame or two of the
                        // refresh (FlowFollow trusts Valid == 1 only).
                        var claim = cacheSingleton.Slots[slot];
                        claim.Valid = 2;
                        claim.LastUsedTick = cacheSingleton.TickCounter;
                        cacheSingleton.Slots[slot] = claim;
                    }
                    slots.Add(slot);

                    // Seed = centre cell of the goal bucket (the job ring-
                    // snaps to walkable if that centre is blocked).
                    int2 seedCell = new int2(
                        math.min(key.GoalCell.x * quant + quant / 2, grid.Width - 1),
                        math.min(key.GoalCell.y * quant + quant / 2, grid.Height - 1));

                    var job = new IntegrateGoalFieldJob
                    {
                        Cost = synchronous ? cost.Cost : _costSnapshot,
                        Flags = synchronous ? cost.Flags : _flagsSnapshot,
                        Integration = cacheSingleton.IntegrationScratch,
                        ScratchOffset = i * cacheSingleton.CellCount,
                        DirPool = cacheSingleton.DirPool,
                        DirOffset = slot * cacheSingleton.CellCount,
                        Width = grid.Width,
                        Height = grid.Height,
                        GoalCell = seedCell,
                        FactionIdx = key.FactionIdx,
                        SnapRadius = GoalSnapRadius,
                        GroundVariant = key.Variant == GoalFlowKey.VariantGround ? (byte)1 : (byte)0,
                        Variant = key.Variant,
                        ThroughBuilt = (byte)(key.Variant == GoalFlowKey.VariantBridge
                            || (key.Variant == GoalFlowKey.VariantGround && !overBridges) ? 1 : 0),
                        Decks = decks,
                        LiftPool = cacheSingleton.LiftPool,
                        LiftOffset = slot * WallWalks.Lifts,
                        SeekerPool = _seekerPool,
                        SeekerOffset = i * MaxSeekersPerField,
                        SeekerCount = seekerCounts[i],
                        StopWithoutSeekers = (byte)(seekerCounts[i] == 0 && droppedClosed[i] > 0 ? 1 : 0),
                        CoverageMargin = CoverageMarginCost,
                        MaxSettledCells = MaxSettledCellsPerSweep,
                        NearWall = _nearWallSnapshot,
                        CappedFlags = _cappedFlags,
                        ScratchBoxes = _scratchBoxes,
                        ScratchSlot = i,
                        DirBoxes = _dirBoxes,
                        DirSentinels = _dirSentinels,
                        DirSlot = slot,
                    };
                    handles.Add(job.Schedule(_nearWallHandle));
                }

                handles.Add(_nearWallHandle);   // so completing the batch releases the mask too
                var combined = Unity.Jobs.JobHandle.CombineDependencies(handles.AsArray());
                // Kick the workers now — scheduled jobs otherwise sit in the
                // batch queue until something else flushes it, which can be
                // late in the frame.
                Unity.Jobs.JobHandle.ScheduleBatchedJobs();
                int scheduled = slots.Length;

                if (synchronous)
                {
                    // DeterministicLockstep: field availability may not
                    // depend on frame rate — pay the stall, flip in-tick.
                    combined.Complete();

                    for (int i = 0; i < scheduled; i++)
                    {
                        var meta = cacheSingleton.Slots[slots[i]];
                        meta.DirOffset = slots[i] * cacheSingleton.CellCount;
                        meta.Generation = cost.Generation;
                        meta.LastUsedTick = cacheSingleton.TickCounter;
                        meta.IntegratedTick = cacheSingleton.TickCounter;
                        meta.Valid = 1;
                        cacheSingleton.Slots[slots[i]] = meta;
                    }
                }
                else
                {
                    // Detached: run through the frame on worker threads;
                    // flip at the top of the next update.
                    _pendingHandle = NavDeckField.Readers = combined;
                    _pendingTick = cacheSingleton.TickCounter;
                    for (int i = 0; i < scheduled; i++)
                        _pendingSlots.Add(slots[i]);
                }

                handles.Dispose();
                slots.Dispose();
                batchKeys.Dispose();
                seekerCounts.Dispose();
                droppedClosed.Dispose();
            }

            SystemAPI.SetSingleton(cacheSingleton);
        }

        /// <summary>
        /// Some of the walls' deck nodes lie over other cells now, and some lifts
        /// are other lifts (NavDeckField.MapWalls): every field forgets what it
        /// knew of them. All else it says is still as good as after any change of
        /// the ground, and is worked out anew in its turn like after one.
        /// </summary>
        private void ForgetWalks(ref NavCostField cost)
        {
            cost.Generation++;
            if (!_dirPool.IsCreated || !_liftPool.IsCreated) return;
            int room = _dirPool.Length / SlotCountDefault;
            new ForgetWalksJob
            {
                Slots = _slots, Nodes = NavDeckField.NewNodes, Lifts = NavDeckField.NewLifts,
                DirPool = _dirPool, LiftPool = _liftPool, Room = room, FirstNode = cost.Width * cost.Height,
            }.Run();
        }

        public void OnDestroy(ref SystemState state)
        {
            // Detached jobs may still be running against our arrays — drain
            // them before anything is disposed.
            _pendingHandle.Complete();
            _nearWallHandle.Complete();
            if (_pendingSlots.IsCreated) _pendingSlots.Dispose();
            if (_seekerPool.IsCreated) _seekerPool.Dispose();
            if (_costSnapshot.IsCreated) _costSnapshot.Dispose();
            if (_flagsSnapshot.IsCreated) _flagsSnapshot.Dispose();
            if (_nearWallSnapshot.IsCreated) _nearWallSnapshot.Dispose();
            if (_wanted.IsCreated) _wanted.Dispose();
            if (_seen.IsCreated) _seen.Dispose();
            if (_seekerRecs.IsCreated) _seekerRecs.Dispose();

            // Mirrors, not the component — the entity may already be wiped.
            ReleaseCache();
        }

        // Free slot if any, else evict LRU (smallest LastUsedTick, ties by
        // smallest slot index — deterministic). Slots claimed THIS tick
        // (Valid == 2, mid-batch) are never free and never eviction
        // candidates — handing one out twice is exactly the double-
        // assignment this fix removed. Nor is a slot USED this tick
        // (LastUsedTick == TickCounter — the key collection bumps every
        // wanted key): with more live destinations than slots, evicting one
        // yanked a field out from under units sampling it, they re-requested
        // it next tick, and it evicted another — LRU thrash, every tick.
        // Returns -1 when nothing is evictable; the caller skips the key.
        private static readonly System.Collections.Generic.List<int>[] _dealMarch = NewLists();
        private static readonly System.Collections.Generic.List<int>[] _dealLone = NewLists();
        private static System.Collections.Generic.List<int>[] NewLists()
        {
            var l = new System.Collections.Generic.List<int>[9];
            for (int i = 0; i < 9; i++) l[i] = new System.Collections.Generic.List<int>();
            return l;
        }

        private static int FactionSlotIndex(byte f) => f <= 7 ? f : 8;

        /// <summary>Fill the batch one key per faction per turn, in sorted-key
        /// order: formations, then the rest. Deterministic.</summary>
        private static void DealBatch(NativeList<GoalFlowKey> wanted, NativeHashMap<GoalFlowKey, byte> seen,
            NativeArray<GoalFlowKey> batch, int tick)
        {
            for (int f = 0; f < 9; f++) { _dealMarch[f].Clear(); _dealLone[f].Clear(); }
            for (int i = 0; i < wanted.Length; i++)
            {
                int f = FactionSlotIndex(wanted[i].FactionIdx);
                bool march = seen.TryGetValue(wanted[i], out byte v) && v == 2;
                (march ? _dealMarch[f] : _dealLone[f]).Add(i);
            }
            int filled = 0;
            int[] taken = new int[9];
            for (int round = 0; filled < batch.Length && round <= wanted.Length; round++)
            for (int o = 0; o < 9 && filled < batch.Length; o++)
            {
                int f = (tick + o) % 9;
                int m = _dealMarch[f].Count, l = _dealLone[f].Count;
                if (taken[f] >= m + l) continue;
                int n = taken[f]++;
                int idx = n < m
                    ? _dealMarch[f][(tick + n) % m]
                    : _dealLone[f][(tick + n - m) % l];
                batch[filled++] = wanted[idx];
            }
        }

        /// <summary>The pool past the curse's slots, split equally among the
        /// living players; an eliminated player's share goes to the others.</summary>
        private int SharePerPlayer(ref SystemState state)
        {
            int players = 0;
            uint alive = 0;
            using (var facs = _bankQuery.ToComponentDataArray<FactionTag>(Allocator.Temp))
                for (int i = 0; i < facs.Length; i++)
                {
                    int f = (int)facs[i].Value;
                    if (f >= 0 && f <= 7) alive |= 1u << f;
                }
            if (!_eliminatedQuery.IsEmptyIgnoreFilter)
            {
                using var holders = _eliminatedQuery.ToEntityArray(Allocator.Temp);
                for (int h = 0; h < holders.Length; h++)
                {
                    var dead = state.EntityManager.GetBuffer<EliminatedFactionRecord>(holders[h], true);
                    for (int i = 0; i < dead.Length; i++)
                    {
                        int f = (int)dead[i].Value;
                        if (f >= 0 && f <= 7) alive &= ~(1u << f);
                    }
                }
            }
            for (int f = 0; f < 8; f++) if ((alive & (1u << f)) != 0) players++;
            _alivePlayers = math.max(1, players);
            return (SlotCountDefault - CurseSlots) / _alivePlayers;
        }

        /// <summary>
        /// A slot for this faction (2026-11-04). Free first, then the least
        /// recently used nobody needs this tick, as ever. With every slot in use,
        /// a faction under its share takes one from whoever is furthest over
        /// theirs (that side's units wait a moment, it was only borrowing); at or
        /// over its share it waits. The curse holds CurseSlots at most, whatever
        /// is free, and past that recycles its own.
        /// </summary>
        private static int AllocateSlot(ref GoalFlowFieldCache cache, byte faction, int share)
        {
            int me = FactionSlotIndex(faction);
            int[] held = new int[9];
            for (int i = 0; i < cache.SlotCount; i++)
                if (cache.Slots[i].Valid != 0) held[FactionSlotIndex(cache.SlotKeys[i].FactionIdx)]++;

            if (me == 8 && held[8] >= CurseSlots)
            {
                int own = -1, ownTick = int.MaxValue;
                for (int i = 0; i < cache.SlotCount; i++)
                {
                    var m = cache.Slots[i];
                    if (m.Valid == 0 || m.Valid == 2 || m.LastUsedTick == cache.TickCounter) continue;
                    if (FactionSlotIndex(cache.SlotKeys[i].FactionIdx) != 8) continue;
                    if (m.LastUsedTick < ownTick) { own = i; ownTick = m.LastUsedTick; }
                }
                if (own < 0) return -1;
                cache.SlotIndex.Remove(cache.SlotKeys[own]);
                var s0 = cache.Slots[own];
                s0.Valid = 0;
                cache.Slots[own] = s0;
                return own;
            }

            for (int i = 0; i < cache.SlotCount; i++)
            {
                if (cache.Slots[i].Valid == 0) return i;
            }
            int lru = -1;
            int lruTick = int.MaxValue;
            for (int i = 0; i < cache.SlotCount; i++)
            {
                if (cache.Slots[i].Valid == 2) continue; // claimed mid-batch
                if (cache.Slots[i].LastUsedTick == cache.TickCounter) continue; // in use now
                if (cache.Slots[i].LastUsedTick < lruTick)
                {
                    lru = i;
                    lruTick = cache.Slots[i].LastUsedTick;
                }
            }
            if (lru < 0)
            {
                // Everything is in use. Under its share, this faction takes back.
                if (held[me] >= (me == 8 ? CurseSlots : share)) return -1;
                int worst = -1, worstOver = 0;
                for (int f = 0; f < 8; f++)
                {
                    if (f == me) continue;
                    int over = held[f] - share;
                    if (over > worstOver) { worstOver = over; worst = f; }
                }
                if (worst < 0) return -1;
                lruTick = int.MaxValue;
                for (int i = 0; i < cache.SlotCount; i++)
                {
                    var m = cache.Slots[i];
                    if (m.Valid != 1 || FactionSlotIndex(cache.SlotKeys[i].FactionIdx) != worst) continue;
                    if (m.LastUsedTick < lruTick) { lru = i; lruTick = m.LastUsedTick; }
                }
                if (lru < 0) return -1;
            }
            cache.SlotIndex.Remove(cache.SlotKeys[lru]);
            var s = cache.Slots[lru];
            s.Valid = 0;
            cache.Slots[lru] = s;
            return lru;
        }

    }

    /// <summary>One unit that wants a goal field this tick, as the seeker
    /// pass needs it (CollectGoalKeysJob records them in walk order).</summary>
    internal struct GoalSeekerRec
    {
        public int2 Bucket;
        public byte FactionIdx;
        /// <summary>Its cell, or the deck node over it (NavDeckNodes).</summary>
        public int SeekerCell;
        /// <summary>The deck variant its goal asks for; 0 for a goal on the ground.</summary>
        public byte Deck;
    }

    /// <summary>
    /// GoalFlowFieldSystem's key collection — the old main-thread loop, in
    /// Burst, unchanged in its tests and its order: every unit in query
    /// order, both variants, the LRU bump, the coverage test, the fresh-hit
    /// skip and the stale cooldown. Also records each unit that wants a field
    /// (same order, same clamp math) for the seeker pass. Run() on the main
    /// thread: single-threaded, so the result is the old loop's exactly.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    internal struct CollectGoalKeysJob : IJob
    {
        [ReadOnly] public NativeArray<DesiredDestination> Dests;
        [ReadOnly] public NativeArray<FactionTag> Factions;
        [ReadOnly] public NativeArray<LocalTransform> Xforms;
        [ReadOnly] public NativeArray<Entity> Entities;
        [ReadOnly] public ComponentLookup<NavLayerIndex> Layer;
        [ReadOnly] public ComponentLookup<FlyingTag> Flying;
        [ReadOnly] public ComponentLookup<LayerTraversalState> Traversal;
        [ReadOnly] public ComponentLookup<FormationMemberState> Member;
        [ReadOnly] public ComponentLookup<Target> TargetL;
        [ReadOnly] public WallClimbers Climbers;
        [ReadOnly] public NativeArray<byte> Cost;
        [ReadOnly] public NativeArray<byte> Flags;
        public int CostGeneration;
        public float3 GridOrigin;
        public float CellSize;
        public int Width;
        public int Height;
        public int Quant;
        public byte Bridges;
        [ReadOnly] public NativeHashMap<GoalFlowKey, int> SlotIndex;
        public NativeArray<GoalFlowSlot> Slots;
        // Detached integration jobs write other slots' slices of the pool
        // (with container safety off); this reads only Valid == 1 slices.
        [ReadOnly, Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        public NativeArray<byte> DirPool;
        public int CellCount;
        public int TickCounter;
        public NativeList<GoalFlowKey> Wanted;
        public NativeHashMap<GoalFlowKey, byte> Seen;
        public NativeList<GoalSeekerRec> SeekerRecs;
        [ReadOnly] public NativeArray<FormationGroup> Groups;
        public NativeHashMap<GoalFlowKey, GoalFlowKey> Alias;
        public NavDeckNodes Decks;

        /// <summary>The line-of-sight walk, on two levels where the map has them.</summary>
        private bool Sees(int ucx, int ucz, int seeker, int gx, int gz, float goalY, byte factionIdx)
            => Decks.HasDecks != 0
                ? Decks.CanSee(Cost, Flags, seeker, Decks.NodeAt(gz * Width + gx, goalY), factionIdx)
                : GoalFlowQuant.CanSee(Cost, Flags, Width, Height, ucx, ucz, gx, gz, factionIdx);

        /// <summary>One wish for a field, noted before any is granted.</summary>
        private struct Wish
        {
            public int Goal, Seeker, FirstVariant, LastVariant;   // Goal: cell index
            public byte FactionIdx, Marching;
        }

        // A bucket's goals lie on several cells, but it borrows ONE neighbouring
        // field for all of them (Alias), chosen by what is in sight of a goal.
        // That was the goal of whoever came first in memory, which is an accident
        // (StableOrder): a saved game that is written changes it. Since 2026-12-28
        // it is the bucket's lowest goal cell, which is the same everywhere.
        public void Execute()
        {
            var wishes = new NativeList<Wish>(Dests.Length + Groups.Length, Allocator.Temp);
            var lowestGoal = new NativeHashMap<GoalFlowKey, int>(64, Allocator.Temp);
            Collect(ref wishes, ref lowestGoal);
            for (int i = 0; i < wishes.Length; i++) Visit(wishes[i], in lowestGoal);
        }

        private GoalFlowKey GroundKeyOf(int goal, byte factionIdx) => new GoalFlowKey
        {
            GoalCell = new int2(goal % Width / Quant, goal / Width / Quant),
            FactionIdx = factionIdx,
            Variant = GoalFlowKey.VariantGround,
        };

        private void Note(int gx, int gz, float goalY, int seeker, byte factionIdx, bool marching,
            ref NativeList<Wish> wishes, ref NativeHashMap<GoalFlowKey, int> lowestGoal)
        {
            // Which variants does this goal need?
            //   * Goal ON a bridge deck: the variant that leads there only
            //     — the ground variant would snap the goal off the bridge
            //     and divert the order.
            //   * Otherwise: the ground variant always; plus the bridge
            //     variant when the map has bridges (consulted by units
            //     the ground variant cannot reach).
            int goal = gz * Width + gx;
            Decks.Variants(Cost, goal, goalY, factionIdx, Decks.IsDeckLevel(seeker), out int firstVariant, out int lastVariant);
            wishes.Add(new Wish
            {
                Goal = goal, Seeker = seeker, FirstVariant = firstVariant, LastVariant = lastVariant,
                FactionIdx = factionIdx, Marching = (byte)(marching ? 1 : 0),
            });
            if (firstVariant != GoalFlowKey.VariantGround) return;   // a goal on a deck borrows nothing
            var key = GroundKeyOf(goal, factionIdx);
            if (SlotIndex.ContainsKey(key)) return;
            if (!lowestGoal.TryGetValue(key, out int lowest)) lowestGoal.Add(key, goal);
            else if (goal < lowest) lowestGoal[key] = goal;
        }

        private void Collect(ref NativeList<Wish> wishes, ref NativeHashMap<GoalFlowKey, int> lowestGoal)
        {
            for (int i = 0; i < Dests.Length; i++)
            {
                if (Dests[i].Has == 0) continue;

                var ue = Entities[i];
                // (On a wall-walk one stands on a deck node like on any bridge.)
                bool onRampart = Decks.HasDecks == 0 && Layer.HasComponent(ue)
                    && Layer[ue].Layer == NavLayerIndex.LayerRampart;
                bool traversing = Traversal.HasComponent(ue);
                bool flyingLoose = Flying.HasComponent(ue)
                    && !(Member.HasComponent(ue) && Member.IsComponentEnabled(ue));
                if (onRampart || traversing || flyingLoose) continue;

                // ONE FIELD PER FORMATION (2026-11-04): a marching member wants
                // its group's field. FlowFollowSystem reads the same key.
                bool marching = GoalFlowQuant.TryFieldGoal(ue, ref Member, ref TargetL, out float3 fieldGoal);
                if (!marching) fieldGoal = Dests[i].Position;

                int gx = (int)math.floor((fieldGoal.x - GridOrigin.x) / CellSize);
                int gz = (int)math.floor((fieldGoal.z - GridOrigin.z) / CellSize);
                gx = math.clamp(gx, 0, Width - 1);
                gz = math.clamp(gz, 0, Height - 1);
                // Who may not go up on a wall goes to its foot (FlowFollowSystem says so too).
                if (Decks.EndsOnWall(gz * Width + gx, fieldGoal.y) && !Climbers.May(ue)) fieldGoal.y = NavDeckNodes.NoDeck;

                // The unit's own cell — half of the coverage test below, and
                // the seeker cell the bounded sweep must settle.
                int ucx = (int)math.floor((Xforms[i].Position.x - GridOrigin.x) / CellSize);
                int ucz = (int)math.floor((Xforms[i].Position.z - GridOrigin.z) / CellSize);
                ucx = math.clamp(ucx, 0, Width - 1);
                ucz = math.clamp(ucz, 0, Height - 1);
                int seeker = Decks.NodeAt(ucz * Width + ucx, Xforms[i].Position.y);

                int f = (int)Factions[i].Value;
                byte factionIdx = (f >= 0 && f <= 7) ? (byte)f : (byte)0xFF;

                // A unit that can already SEE its near goal never samples a
                // field (FlowFollowSystem's first source), so it must not hold
                // one: a melee line chasing a dozen targets took a dozen slots,
                // and a formation waiting on its muster kept its path.
                if (math.abs(gx - ucx) <= GoalFlowQuant.SightSkipCells
                    && math.abs(gz - ucz) <= GoalFlowQuant.SightSkipCells
                    && Sees(ucx, ucz, seeker, gx, gz, fieldGoal.y, factionIdx))
                    continue;

                Note(gx, gz, fieldGoal.y, seeker, factionIdx, marching, ref wishes, ref lowestGoal);
            }

            // EVERY MARCHING LEADER IS A SEEKER TOO (2026-11-04). The leader
            // reads the field but was never counted, so a sweep could stop short
            // of it. Its cell read NotCovered and nothing asked for more: now
            // that no answer means "wait", that froze whole armies on open
            // ground (Red's 80 on Broken Oath).
            for (int i = 0; i < Groups.Length; i++)
            {
                var g = Groups[i];
                if (g.State != FormationGroup.StateMoving) continue;
                int gx = math.clamp((int)math.floor((g.Destination.x - GridOrigin.x) / CellSize), 0, Width - 1);
                int gz = math.clamp((int)math.floor((g.Destination.z - GridOrigin.z) / CellSize), 0, Height - 1);
                int ucx = math.clamp((int)math.floor((g.LeaderPos.x - GridOrigin.x) / CellSize), 0, Width - 1);
                int ucz = math.clamp((int)math.floor((g.LeaderPos.z - GridOrigin.z) / CellSize), 0, Height - 1);
                int seeker = Decks.NodeAt(ucz * Width + ucx, g.LeaderPos.y);
                if (math.abs(gx - ucx) <= GoalFlowQuant.SightSkipCells
                    && math.abs(gz - ucz) <= GoalFlowQuant.SightSkipCells
                    && Sees(ucx, ucz, seeker, gx, gz, g.Destination.y, g.FactionIdx))
                    continue;
                Note(gx, gz, g.Destination.y, seeker, g.FactionIdx, true, ref wishes, ref lowestGoal);
            }
        }

        /// <summary>A live field of this faction whose goal stands near this goal
        /// and in sight of it (2026-11-04): whoever walks it can see the real goal
        /// when it ends. Fixed scan order, deterministic.</summary>
        private bool TryAlias(int gx, int gz, byte factionIdx, out GoalFlowKey alias)
        {
            alias = default;
            int bx = gx / Quant, bz = gz / Quant;
            int bestD = int.MaxValue;
            bool found = false;
            for (int dz = -GoalFlowQuant.AliasBuckets; dz <= GoalFlowQuant.AliasBuckets; dz++)
            for (int dx = -GoalFlowQuant.AliasBuckets; dx <= GoalFlowQuant.AliasBuckets; dx++)
            {
                int d = dx * dx + dz * dz;
                if (d == 0 || d >= bestD) continue;
                var k = new GoalFlowKey
                {
                    GoalCell = new int2(bx + dx, bz + dz),
                    FactionIdx = factionIdx,
                    Variant = GoalFlowKey.VariantGround,
                };
                if (!SlotIndex.TryGetValue(k, out int slot) || Slots[slot].Valid == 0) continue;
                int sx = math.min(k.GoalCell.x * Quant + Quant / 2, Width - 1);
                int sz = math.min(k.GoalCell.y * Quant + Quant / 2, Height - 1);
                if (sx < 0 || sz < 0 || Decks.IsDeckOnly(sz * Width + sx)) continue;
                // Ground to ground: only a goal on the ground borrows a field.
                if (!(Decks.HasDecks != 0
                        ? Decks.CanSee(Cost, Flags, sz * Width + sx, gz * Width + gx, factionIdx)
                        : GoalFlowQuant.CanSee(Cost, Flags, Width, Height, sx, sz, gx, gz, factionIdx))) continue;
                alias = k; bestD = d; found = true;
            }
            return found;
        }

        private void Visit(in Wish wish, in NativeHashMap<GoalFlowKey, int> lowestGoal)
        {
            {
                int gx = wish.Goal % Width, gz = wish.Goal / Width;
                int seeker = wish.Seeker, firstVariant = wish.FirstVariant, lastVariant = wish.LastVariant;
                byte factionIdx = wish.FactionIdx;
                bool marching = wish.Marching != 0;
                bool goalOnDeck = firstVariant != GoalFlowKey.VariantGround;
                var ownGround = GroundKeyOf(wish.Goal, factionIdx);
                // REUSE A NEARBY FIELD (2026-11-04): with no field of its own, a
                // goal in sight of a neighbouring field's goal walks that one, as
                // long as it covers this unit's cell.
                if (!goalOnDeck && !SlotIndex.ContainsKey(ownGround))
                {
                    if (!Alias.TryGetValue(ownGround, out var aliasKey))
                    {
                        int lowest = lowestGoal[ownGround];
                        if (!TryAlias(lowest % Width, lowest / Width, factionIdx, out aliasKey))
                            aliasKey = new GoalFlowKey { Variant = GoalFlowQuant.NoAliasVariant };
                        Alias.TryAdd(ownGround, aliasKey);
                    }
                    if (aliasKey.Variant != GoalFlowQuant.NoAliasVariant
                        && SlotIndex.TryGetValue(aliasKey, out int aliasSlot))
                    {
                        var aliasMeta = Slots[aliasSlot];
                        // Being worked out right now: FlowFollowSystem keeps to the last heading till it is there.
                        if (aliasMeta.Valid == 2) return;
                        byte here = DirPool[aliasSlot * CellCount + seeker];
                        if (here < NavFlowConstants.NotCovered)
                        {
                            aliasMeta.LastUsedTick = TickCounter;
                            Slots[aliasSlot] = aliasMeta;
                            // WHO BORROWS A FIELD RENEWS IT (2026-12-28). Whose it was may be long
                            // there, and those who borrow it keep it alive: it led two workers into
                            // what had been built since, and they stood there for four minutes.
                            if (IsDueAgain(aliasMeta))
                            {
                                SeekerRecs.Add(new GoalSeekerRec { Bucket = aliasKey.GoalCell, FactionIdx = factionIdx, SeekerCell = seeker });
                                Want(aliasKey, marching);
                            }
                            return;
                        }
                    }
                }

                SeekerRecs.Add(new GoalSeekerRec
                {
                    Bucket = new int2(gx / Quant, gz / Quant),
                    FactionIdx = factionIdx,
                    SeekerCell = seeker,
                    Deck = (byte)(firstVariant >= GoalFlowKey.VariantDeck ? firstVariant : 0),
                });

                bool bridges = Bridges != 0;

                for (int v = firstVariant; v <= lastVariant; v++)
                {
                    byte variant = (byte)v;
                    if (variant == GoalFlowKey.VariantBridge && !bridges) continue;
                    if (!Decks.Asks(seeker, variant)) continue;

                    var key = new GoalFlowKey
                    {
                        GoalCell = new int2(gx / Quant, gz / Quant),
                        FactionIdx = factionIdx,
                        Variant = variant,
                    };

                    if (SlotIndex.TryGetValue(key, out int slot))
                    {
                        var meta = Slots[slot];
                        if (meta.Valid != 0)
                        {
                            // Bump LRU for ANY actively wanted key — stale
                            // ones included (eviction must never yank a field
                            // out from under units sampling it).
                            meta.LastUsedTick = TickCounter;
                            Slots[slot] = meta;

                            // Integration already in flight for this key —
                            // never double-book the slot.
                            if (meta.Valid == 2) continue;

                            // Coverage test: a NotCovered byte at the unit's
                            // own cell means the bounded sweep stopped short of
                            // it — re-integrate now. A unit on a cell CLOSED to
                            // this key counts as covered (no sweep ever settles
                            // a closed cell).
                            bool covered = true;
                            if (meta.Valid == 1)
                                covered = DirPool[slot * CellCount + seeker]
                                        != NavFlowConstants.NotCovered
                                    || !GoalFlowCells.OpenFor(in Decks, Cost, Flags,
                                        seeker, factionIdx, variant);

                            // An uncovered unit on a CAPPED field is not
                            // urgent: re-integrating now hits the same cap.
                            bool cappedMiss = !covered && meta.Capped != 0;

                            if (covered && meta.Valid == 1
                                && meta.Generation == CostGeneration)
                                continue; // fresh hit — nothing to integrate

                            // STALE-REFRESH THROTTLE: serve a stale field and
                            // refresh it at most once per cooldown window.
                            if ((covered || cappedMiss) && meta.Valid == 1
                                && TickCounter - meta.IntegratedTick
                                    < GoalFlowFieldSystem.ReintegrateCooldownTicks)
                                continue;
                        }
                    }

                    Want(key, marching);
                }
            }
        }

        private void Want(in GoalFlowKey key, bool marching)
        {
            // Value 2 = a formation asks: dealt before lone soldiers.
            if (!Seen.TryGetValue(key, out byte seenAs))
            {
                Seen.Add(key, (byte)(marching ? 2 : 1));
                Wanted.Add(key);
            }
            else if (marching && seenAs != 2) Seen[key] = 2;
        }

        /// <summary>From before the ground changed, and not worked out only just now?</summary>
        private bool IsDueAgain(in GoalFlowSlot meta)
            => meta.Generation != CostGeneration
               && TickCounter - meta.IntegratedTick >= GoalFlowFieldSystem.ReintegrateCooldownTicks;
    }

    /// <summary>
    /// GoalFlowFieldSystem's seeker pass — the old main-thread loop, in
    /// Burst: every recorded unit (walk order) against every batch key, the
    /// closed-cell drop tested on the snapshot the integration will read, and
    /// the per-field cap. Run() on the main thread, so the seeker order is
    /// the old loop's exactly.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    internal struct CollectSeekersJob : IJob
    {
        [ReadOnly] public NativeArray<GoalSeekerRec> Recs;
        [ReadOnly] public NativeArray<GoalFlowKey> BatchKeys;
        [ReadOnly] public NativeArray<byte> Cost;
        [ReadOnly] public NativeArray<byte> Flags;
        // Earlier integration jobs read their (completed) slices with safety
        // off; no job reads this while the main thread refills it.
        [Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        public NativeArray<int> SeekerPool;
        public NativeArray<int> SeekerCounts;
        public NativeArray<int> DroppedClosed;
        public NavDeckNodes Decks;

        public void Execute()
        {
            int budget = BatchKeys.Length;
            for (int i = 0; i < Recs.Length; i++)
            {
                var r = Recs[i];
                for (int j = 0; j < budget; j++)
                {
                    // Variant is deliberately ignored in the match: a unit
                    // needing this goal bucket is a seeker of BOTH its
                    // variants' sweeps. (A goal ON a deck has one of its own.)
                    if (!BatchKeys[j].GoalCell.Equals(r.Bucket)
                        || BatchKeys[j].FactionIdx != r.FactionIdx) continue;
                    if (r.Deck != (BatchKeys[j].Variant >= GoalFlowKey.VariantDeck
                            ? BatchKeys[j].Variant : (byte)0)) continue;
                    // It asks another variant (and must not hold this one up).
                    if (!Decks.Asks(r.SeekerCell, BatchKeys[j].Variant))
                    {
                        DroppedClosed[j] = DroppedClosed[j] + 1;
                        continue;
                    }
                    // A seeker on a cell closed to THIS sweep can never be
                    // settled; it would disable the early-out (a full-map
                    // flood). Tested against the snapshot the job will read.
                    if (!GoalFlowCells.OpenFor(in Decks, Cost, Flags, r.SeekerCell,
                            BatchKeys[j].FactionIdx, BatchKeys[j].Variant))
                    {
                        DroppedClosed[j] = DroppedClosed[j] + 1;
                        continue;
                    }
                    if (SeekerCounts[j] >= GoalFlowFieldSystem.MaxSeekersPerField) continue;
                    SeekerPool[j * GoalFlowFieldSystem.MaxSeekersPerField + SeekerCounts[j]] = r.SeekerCell;
                    SeekerCounts[j] = SeekerCounts[j] + 1;
                }
            }
        }
    }

    /// <summary>The integration's IsOpen for one cell, outside the job:
    /// walls never, gates for the owner's team, deck-only strips not in the
    /// ground variant. MUST match IntegrateGoalFieldJob.IsOpen.</summary>
    internal static class GoalFlowCells
    {
        public static bool OpenFor(NativeArray<byte> costArr, NativeArray<byte> flagsArr,
            int idx, byte factionIdx, byte variant)
        {
            byte c = costArr[idx];
            if (c == NavCostField.CostImpassable) return false;
            if (c == NavCostField.CostConditional)
                return Alliances.AreAlliedBurst(
                    (byte)(flagsArr[idx] & NavCostField.FlagOwnerMask), factionIdx);
            if (variant == GoalFlowKey.VariantGround && c == NavCostField.CostBridgeDeckOnly)
                return false;
            return true;
        }

        /// <summary>The same for a node (NavDeckNodes): a deck is open to every
        /// sweep but the ground variant's.</summary>
        public static bool OpenFor(in NavDeckNodes decks, NativeArray<byte> costArr, NativeArray<byte> flagsArr,
            int node, byte factionIdx, byte variant)
            => decks.IsDeckLevel(node)
                ? variant != GoalFlowKey.VariantGround && decks.Open(costArr, flagsArr, node, factionIdx)
                : OpenFor(costArr, flagsArr, node, factionIdx, variant);
    }

    /// <summary>GoalFlowFieldSystem.ForgetWalks.</summary>
    [BurstCompile]
    internal struct ForgetWalksJob : IJob
    {
        [ReadOnly] public NativeArray<GoalFlowSlot> Slots;
        [ReadOnly] public NativeArray<int> Nodes, Lifts;
        public NativeArray<byte> DirPool, LiftPool;
        public int Room, FirstNode;

        public void Execute()
        {
            for (int s = 0; s < Slots.Length; s++)
            {
                if (Slots[s].Valid == 0) continue;
                for (int i = 0; i < Nodes.Length; i++) DirPool[s * Room + FirstNode + Nodes[i]] = NavFlowConstants.NotCovered;
                for (int i = 0; i < Lifts.Length; i++) LiftPool[s * WallWalks.Lifts + Lifts[i]] = NavLiftRide.None;
            }
        }
    }

    /// <summary>
    /// Near-wall mask for the integration's clearance bias: 1 where any of
    /// the 8 in-bounds neighbours is impassable. Exactly the old per-relax
    /// NearWall() — same neighbourhood, same bounds test, same layer-0 slice
    /// of the (layered) cost array — computed once per cost snapshot.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    internal struct NearWallMaskJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<byte> Cost;
        [NativeDisableParallelForRestriction]
        public NativeArray<byte> NearWall;
        public int Width;
        public int Height;

        public void Execute(int z)
        {
            for (int x = 0; x < Width; x++)
            {
                byte near = 0;
                for (int dz = -1; dz <= 1 && near == 0; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = x + dx, nz = z + dz;
                        if (nx < 0 || nx >= Width || nz < 0 || nz >= Height) continue;
                        if (Cost[nz * Width + nx] == NavCostField.CostImpassable) { near = 1; break; }
                    }
                }
                NearWall[z * Width + x] = near;
            }
        }
    }

    /// <summary>
    /// Seeker-bounded integration sweep + direction-byte assignment for one
    /// (goalCell, faction) field. Settle-once dial-queue Dijkstra from the
    /// goal that stops once every seeker cell is settled plus a fixed cost
    /// margin; unreached cells are stamped NotCovered (partial sweep) or
    /// NoDirection (frontier exhausted — provably unreachable). Same cost
    /// conventions as the retired per-tile slab integrator: octile 10/14
    /// step costs, finite wall-clearance penalty, no corner cutting,
    /// weighted-gradient direction quantized to the 256-bin angle byte the
    /// DirectionTableBlob expands.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    internal struct IntegrateGoalFieldJob : IJob
    {
        [ReadOnly] public NativeArray<byte> Cost;
        [ReadOnly] public NativeArray<byte> Flags;
        // Disjoint slices per concurrently scheduled job (ScratchOffset /
        // DirOffset / SeekerOffset) — the container-level safety check
        // can't see that, so it is disabled explicitly.
        [Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        public NativeArray<uint> Integration;
        public int ScratchOffset;
        [Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        public NativeArray<byte> DirPool;
        public int DirOffset;
        public int Width;
        public int Height;
        public int2 GoalCell;
        public byte FactionIdx;
        public int SnapRadius;
        /// <summary>1 = ground variant: bridge deck-only cells are treated
        /// as impassable (pure ground routing, no bridge crossings).</summary>
        public byte GroundVariant;
        /// <summary>The key's variant: which deck a goal ON a deck means.</summary>
        public byte Variant;
        /// <summary>1: nobody asks another variant after this one. If every way to
        /// the goal is closed by what somebody has built, show the way to that.</summary>
        public byte ThroughBuilt;
        /// <summary>The second walking level. Inert (HasDecks 0) on maps without
        /// overpasses, where nothing below asks for it.</summary>
        public NavDeckNodes Decks;
        /// <summary>Out: what the way to this goal does with each lift (NavLiftRide).</summary>
        [Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        public NativeArray<byte> LiftPool;
        public int LiftOffset;
        [Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        [ReadOnly] public NativeArray<int> SeekerPool;
        public int SeekerOffset;
        public int SeekerCount;
        /// <summary>1 = every seeker of this key stood on a closed cell and
        /// was dropped: stop at the goal plus CoverageMargin instead of
        /// treating the empty set as "no early-out" (a full-map flood).</summary>
        public byte StopWithoutSeekers;
        public uint CoverageMargin;
        /// <summary>Settled-cell ceiling (GoalFlowFieldSystem.MaxSettledCellsPerSweep).</summary>
        public int MaxSettledCells;
        /// <summary>Precomputed near-wall mask (NearWallMaskJob), ground cells.</summary>
        [ReadOnly] public NativeArray<byte> NearWall;
        /// <summary>Out: 1 at DirSlot when the sweep hit MaxSettledCells.</summary>
        [Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        public NativeArray<byte> CappedFlags;
        // Written-region bookkeeping (see the system's _scratchBoxes). Each
        // concurrently scheduled job touches only its own ScratchSlot /
        // DirSlot entry.
        [Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        public NativeArray<int4> ScratchBoxes;
        public int ScratchSlot;
        [Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        public NativeArray<int4> DirBoxes;
        [Unity.Collections.LowLevel.Unsafe.NativeDisableContainerSafetyRestriction]
        public NativeArray<byte> DirSentinels;
        public int DirSlot;

        // Mirrors IntegrateTileJob.WallClearancePenalty — a finite bias off
        // obstacle edges, never a hard block.
        private const uint WallClearancePenalty = 8;

        // Dial-queue bucket count. Must exceed the largest single relax
        // increment — StepDiagonal(14) + WallClearancePenalty(8) + max
        // per-cell premium (253) = 275 — so an entry's bucket index is
        // unambiguous among in-flight costs. Power of two for the mask.
        private const int BucketCount = 512;

        // Covered bounding box (tracked at relax time, so it includes the
        // one-cell frontier ring around the settled region).
        private int _minX, _maxX, _minZ, _maxZ;
        private long _pendingEntries;

        /// <summary>What a cell of a wall or a building costs besides the step: a
        /// gate, which costs nothing, is worth a walk of some twenty metres.</summary>
        private const uint BuiltCellCost = 80;
        /// <summary>Walls within walls: so many rings, one inside the other.</summary>
        private const int MostRings = 4;
        /// <summary>The least any cell costs that was reached through something
        /// built; uint.MaxValue when none was.</summary>
        private uint _throughFrom;

        /// <summary>One sweep, kept from ring to ring.</summary>
        private struct SweepState
        {
            /// <summary>Dial queue: one FIFO bucket per cost value modulo
            /// BucketCount. Entries are (cellIdx); an entry is live iff its
            /// cell's stored integration equals the bucket's cost when it is
            /// popped - improved entries simply go stale. Deterministic: buckets
            /// are processed in cost order and filled in relax order.</summary>
            public NativeArray<Unity.Collections.LowLevel.Unsafe.UnsafeList<int>> Buckets;
            /// <summary>The distinct cells the sweep must settle before it may stop.</summary>
            public Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<int> Seekers;
            /// <summary>Where a ring starts: (cost, cell), the cheapest first.</summary>
            public NativeList<int2> Starts;
            public int NextStart;
            public int SeekersRemaining;
            public int Settled;
            public uint At;
            public uint StopCost;
            public bool MayStop, Stopped, Capped, Decks;
        }

        private struct Cheapest : System.Collections.Generic.IComparer<int2>
        {
            public int Compare(int2 a, int2 b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y);
        }

        public void Execute()
        {
            int cellCount = Width * Height;
            // Reset only what the previous job on this scratch slice wrote.
            FillBox(Integration, ScratchOffset, ScratchBoxes[ScratchSlot], uint.MaxValue, cellCount);
            FillDeckNodes(Integration, ScratchOffset, uint.MaxValue);
            ScratchBoxes[ScratchSlot] = new int4(0, 0, -1, -1);   // empty until relaxed
            _throughFrom = uint.MaxValue;

            // Snap a blocked goal cell to the nearest walkable cell inside
            // an expanding ring (deterministic scan order: ring radius asc,
            // then z asc, then x asc).
            int2 goal = GoalCell;
            bool decks = Decks.HasDecks != 0;
            if (decks ? SeedAt(goal.x, goal.y) < 0 : !IsOpen(goal.x, goal.y))
            {
                bool found = false;
                for (int r = 1; r <= SnapRadius && !found; r++)
                {
                    for (int dz = -r; dz <= r && !found; dz++)
                    {
                        for (int dx = -r; dx <= r && !found; dx++)
                        {
                            // Ring shell only.
                            if (math.abs(dx) != r && math.abs(dz) != r) continue;
                            int nx = GoalCell.x + dx;
                            int nz = GoalCell.y + dz;
                            if (decks ? SeedAt(nx, nz) >= 0 : IsOpen(nx, nz))
                            {
                                goal = new int2(nx, nz);
                                found = true;
                            }
                        }
                    }
                }
                if (!found)
                {
                    // No walkable cell near the goal — whole field is
                    // unreachable (all NoDirection). Units will hold.
                    for (int i = 0; i < cellCount; i++)
                        DirPool[DirOffset + i] = NavFlowConstants.NoDirection;
                    FillDeckNodes(DirPool, DirOffset, NavFlowConstants.NoDirection);
                    for (int i = 0; i < Decks.LiftCount; i++) LiftPool[LiftOffset + i] = NavLiftRide.None;
                    DirBoxes[DirSlot] = new int4(0, 0, -1, -1);
                    DirSentinels[DirSlot] = NavFlowConstants.NoDirection;
                    CappedFlags[DirSlot] = 0;
                    return;
                }
            }

            int goalIdx = decks ? SeedAt(goal.x, goal.y) : goal.y * Width + goal.x;

            // Seeker set: the distinct cells the sweep must settle before it
            // may stop. Duplicate cells (stacked units) collapse here, so
            // the remaining-count is exact. An empty set (no seekers
            // collected for this key) disables the early-out — full sweep.
            var seekers = new Unity.Collections.LowLevel.Unsafe.UnsafeHashSet<int>(
                math.max(SeekerCount, 1), Allocator.Temp);
            for (int i = 0; i < SeekerCount; i++)
                seekers.Add(SeekerPool[SeekerOffset + i]);

            var buckets = new NativeArray<Unity.Collections.LowLevel.Unsafe.UnsafeList<int>>(
                BucketCount, Allocator.Temp);
            for (int i = 0; i < BucketCount; i++)
                buckets[i] = new Unity.Collections.LowLevel.Unsafe.UnsafeList<int>(4, Allocator.Temp);

            Integration[ScratchOffset + goalIdx] = 0;
            {
                var b0 = buckets[0];
                b0.Add(goalIdx);
                buckets[0] = b0;
            }
            _pendingEntries = 1;
            _minX = goal.x; _maxX = goal.x; _minZ = goal.y; _maxZ = goal.y;

            var sweep = new SweepState
            {
                Buckets = buckets,
                Seekers = seekers,
                Starts = new NativeList<int2>(Allocator.Temp),
                SeekersRemaining = seekers.Count,
                MayStop = seekers.Count > 0,
                StopCost = seekers.Count == 0 && StopWithoutSeekers != 0 ? CoverageMargin : uint.MaxValue,
                Decks = decks,
            };
            SweepOn(ref sweep);
            if (ThroughBuilt != 0) GoThroughBuilt(ref sweep);
            bool stopped = sweep.Stopped;
            CappedFlags[DirSlot] = (byte)(sweep.Capped ? 1 : 0);

            // A partial sweep leaves NotCovered (no verdict — samplers use
            // the direct bearing and the producer re-integrates on demand);
            // a naturally exhausted frontier proves unreachability, which is
            // NoDirection (units hold instead of grinding into blockers).
            byte unreachedSentinel = stopped
                ? NavFlowConstants.NotCovered
                : NavFlowConstants.NoDirection;
            ScratchBoxes[ScratchSlot] = new int4(_minX, _minZ, _maxX, _maxZ);
            // Outside its recorded box the slice already holds the previous
            // field's sentinel; when that is ours, restoring the old box is
            // the whole fill. Otherwise (or unknown) fill everything.
            int4 prevDir = DirBoxes[DirSlot];
            if (prevDir.x != int.MinValue && DirSentinels[DirSlot] == unreachedSentinel)
                FillBox(DirPool, DirOffset, prevDir, unreachedSentinel, cellCount);
            else
                for (int i = 0; i < cellCount; i++)
                    DirPool[DirOffset + i] = unreachedSentinel;
            DirBoxes[DirSlot] = new int4(_minX, _minZ, _maxX, _maxZ);
            DirSentinels[DirSlot] = unreachedSentinel;

            for (int i = 0; i < Decks.LiftCount; i++) LiftPool[LiftOffset + i] = RideOf(i);

            // Deck nodes lie outside the box: every one of them, every time.
            for (int n = 0; n < Decks.Count; n++)
            {
                int node = Decks.Cells + n;
                DirPool[DirOffset + node] = Integration[ScratchOffset + node] == uint.MaxValue
                    ? unreachedSentinel : NodeDirection(node, goalIdx);
            }

            // Direction bytes: weighted gradient over walkable neighbours,
            // quantized to the 256-bin angle byte — over the covered
            // bounding box only. Frontier cells abandoned by the early-out
            // hold near-final tentative values; their gradients are valid.
            for (int z = _minZ; z <= _maxZ; z++)
            {
                for (int x = _minX; x <= _maxX; x++)
                {
                    int idx = z * Width + x;
                    uint here = Integration[ScratchOffset + idx];

                    if (here == uint.MaxValue) continue; // keeps the sentinel

                    if (here >= _throughFrom)
                    {
                        if (IsBuilt(idx)) { DirPool[DirOffset + idx] = NavFlowConstants.NoDirection; continue; }
                        if (LeadsIntoBuilt(x, z, here)) { DirPool[DirOffset + idx] = NavFlowConstants.WayEnds; continue; }
                    }

                    if (decks && Decks.NearDeck(idx))
                    {
                        DirPool[DirOffset + idx] = NodeDirection(idx, goalIdx);
                        continue;
                    }

                    if (!IsOpen(x, z) || (x == goal.x && z == goal.y))
                    {
                        DirPool[DirOffset + idx] = NavFlowConstants.NoDirection;
                        continue;
                    }

                    float gxv = 0f, gzv = 0f;
                    for (int dzz = -1; dzz <= 1; dzz++)
                    for (int dxx = -1; dxx <= 1; dxx++)
                    {
                        if (dxx == 0 && dzz == 0) continue;
                        int nx = x + dxx, nz = z + dzz;
                        if (!IsOpen(nx, nz)) continue;
                        if (dxx != 0 && dzz != 0)
                        {
                            if (!IsOpen(x + dxx, z)) continue;
                            if (!IsOpen(x, z + dzz)) continue;
                        }
                        uint nCost = Integration[ScratchOffset + nz * Width + nx];
                        if (nCost == uint.MaxValue || nCost >= here) continue;
                        float weight = (float)(here - nCost);
                        float inv = (dxx != 0 && dzz != 0) ? 0.70710678f : 1f;
                        gxv += dxx * weight * inv;
                        gzv += dzz * weight * inv;
                    }

                    if (gxv == 0f && gzv == 0f)
                    {
                        DirPool[DirOffset + idx] = NavFlowConstants.NoDirection;
                        continue;
                    }
                    DirPool[DirOffset + idx] = NavFlowConstants.AngleByte(gxv, gzv);
                }
            }
        }

        /// <summary>Sweep until everybody who asks is reached (and a margin past
        /// that), the work cap is, or there is nothing left to go to.</summary>
        private void SweepOn(ref SweepState s)
        {
            var buckets = s.Buckets;
            for (; _pendingEntries > 0 || s.NextStart < s.Starts.Length; s.At++)
            {
                if (s.NextStart < s.Starts.Length)
                {
                    if (_pendingEntries == 0) s.At = math.max(s.At, (uint)s.Starts[s.NextStart].x);
                    // Only what lies less than one turn of the buckets ahead: its bucket says what an entry costs.
                    while (s.NextStart < s.Starts.Length && s.Starts[s.NextStart].x < s.At + BucketCount)
                    {
                        var start = s.Starts[s.NextStart++];
                        Offer(start.y, (uint)start.x, buckets);
                    }
                }
                if (s.At > s.StopCost) { s.Stopped = true; return; }

                uint sweep = s.At;
                int bi = (int)(sweep & (BucketCount - 1));
                var bucket = buckets[bi];
                int n = bucket.Length;
                if (n == 0) continue;

                for (int i = 0; i < n; i++)
                {
                    int idx = bucket[i];
                    if (Integration[ScratchOffset + idx] != sweep) continue; // stale entry

                    // Work cap: stop BEFORE settling the next cell, exactly
                    // like the cost bound — what is left of the frontier
                    // keeps its tentative values, the rest stays NotCovered.
                    if (s.Settled >= MaxSettledCells) { s.Capped = true; s.Stopped = true; return; }
                    s.Settled++;

                    if (s.MayStop && s.Seekers.Remove(idx) && --s.SeekersRemaining == 0)
                        s.StopCost = sweep + CoverageMargin;

                    if (sweep >= _throughFrom && idx < Width * Height && IsBuilt(idx))
                    {
                        LeaveBuilt(idx, sweep, buckets);
                        continue;
                    }

                    if (s.Decks && Decks.NearDeck(idx))
                    {
                        ExpandNode(idx, sweep, buckets);
                        continue;
                    }

                    int x = idx % Width;
                    int z = idx / Width;
                    byte hereCost = Cost[idx];

                    Relax(x + 1, z, sweep + NavFlowConstants.StepCardinal, hereCost, buckets);
                    Relax(x - 1, z, sweep + NavFlowConstants.StepCardinal, hereCost, buckets);
                    Relax(x, z + 1, sweep + NavFlowConstants.StepCardinal, hereCost, buckets);
                    Relax(x, z - 1, sweep + NavFlowConstants.StepCardinal, hereCost, buckets);

                    if (IsOpen(x + 1, z) && IsOpen(x, z + 1))
                        Relax(x + 1, z + 1, sweep + NavFlowConstants.StepDiagonal, hereCost, buckets);
                    if (IsOpen(x + 1, z) && IsOpen(x, z - 1))
                        Relax(x + 1, z - 1, sweep + NavFlowConstants.StepDiagonal, hereCost, buckets);
                    if (IsOpen(x - 1, z) && IsOpen(x, z + 1))
                        Relax(x - 1, z + 1, sweep + NavFlowConstants.StepDiagonal, hereCost, buckets);
                    if (IsOpen(x - 1, z) && IsOpen(x, z - 1))
                        Relax(x - 1, z - 1, sweep + NavFlowConstants.StepDiagonal, hereCost, buckets);
                }

                _pendingEntries -= n;
                bucket.Clear();
                buckets[bi] = bucket;
            }
        }

        // ── Goals shut in by what somebody has built (§2.12) ───────────

        /// <summary>
        /// The sweep ran dry and somebody who asks was not reached: go on through
        /// the walls, buildings and other people's gates that stand beside the
        /// ground it covered, and over the open ground behind them, ring by ring.
        /// Within one ring no open ground leads into something built: who can walk
        /// round a wall is not told to stand before it. Everything a ring reaches
        /// costs more than anything reached before, so no true way changes.
        /// </summary>
        private void GoThroughBuilt(ref SweepState s)
        {
            for (int ring = 0; ring < MostRings && !s.Stopped && s.SeekersRemaining > 0; ring++)
            {
                uint from = s.At;   // one more than the most any cell has cost so far
                if (ring == 0) _throughFrom = from;
                s.Starts.Clear();
                s.NextStart = 0;
                int x0 = math.max(_minX - 1, 0), x1 = math.min(_maxX + 1, Width - 1);
                int z0 = math.max(_minZ - 1, 0), z1 = math.min(_maxZ + 1, Height - 1);
                for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int idx = z * Width + x;
                    if (Integration[ScratchOffset + idx] != uint.MaxValue || !IsBuilt(idx)) continue;
                    uint beside = math.min(math.min(Covered(x + 1, z), Covered(x - 1, z)),
                        math.min(Covered(x, z + 1), Covered(x, z - 1)));
                    if (beside == uint.MaxValue) continue;
                    s.Starts.Add(new int2((int)(from + beside + NavFlowConstants.StepCardinal + BuiltCost(idx)), idx));
                }
                if (s.Starts.Length == 0) return;   // shut in by rock or water
                s.Starts.Sort(new Cheapest());
                SweepOn(ref s);
            }
        }

        /// <summary>Closed to this field's faction by something somebody has built?
        /// (A cell of rock under a wall's end counts: it stands among others that are none.)</summary>
        private bool IsBuilt(int idx)
        {
            byte c = Cost[idx];
            if (c == NavCostField.CostConditional)
                return !Alliances.AreAlliedBurst((byte)(Flags[idx] & NavCostField.FlagOwnerMask), FactionIdx);
            return c == NavCostField.CostImpassable && (Flags[idx]
                & (NavCostField.FlagBuildingFootprint | NavCostField.FlagStaticWall | NavCostField.FlagGate)) != 0;
        }

        private uint BuiltCost(int idx)
            => (Flags[idx] & NavCostField.FlagGate) != 0 || Cost[idx] == NavCostField.CostConditional ? 0u : BuiltCellCost;

        /// <summary>What it cost to get to this cell, if somebody can stand on its ground.</summary>
        private uint Covered(int x, int z) => IsGroundOpen(x, z) ? Integration[ScratchOffset + z * Width + x] : uint.MaxValue;

        private bool IsGroundOpen(int x, int z)
            => IsOpen(x, z) && Cost[z * Width + x] != NavCostField.CostBridgeDeckOnly && !Decks.IsDeckOnly(z * Width + x);

        /// <summary>What entering an open cell on the ground costs besides the step (Relax and RelaxNode say the same).</summary>
        private uint EntryCost(int idx)
        {
            byte c = Cost[idx];
            return WallClearancePenalty * (uint)NearWall[idx] + (c > 0 && c < NavCostField.CostConditional ? c : 0u);
        }

        /// <summary>From a cell of a wall or a building on into the next, or out into the open.</summary>
        private void LeaveBuilt(int idx, uint sweep,
            NativeArray<Unity.Collections.LowLevel.Unsafe.UnsafeList<int>> buckets)
        {
            int x = idx % Width, z = idx / Width;
            for (int i = 0; i < 4; i++)
            {
                int nx = x + (i == 0 ? 1 : i == 1 ? -1 : 0), nz = z + (i == 2 ? 1 : i == 3 ? -1 : 0);
                if (nx < 0 || nx >= Width || nz < 0 || nz >= Height) continue;
                int to = nz * Width + nx;
                if (IsBuilt(to)) Offer(to, sweep + NavFlowConstants.StepCardinal + BuiltCost(to), buckets);
                else if (IsGroundOpen(nx, nz)) Offer(to, sweep + NavFlowConstants.StepCardinal + EntryCost(to), buckets);
            }
        }

        private void Offer(int idx, uint cost,
            NativeArray<Unity.Collections.LowLevel.Unsafe.UnsafeList<int>> buckets)
        {
            if (cost >= Integration[ScratchOffset + idx]) return;
            Integration[ScratchOffset + idx] = cost;
            int bi = (int)(cost & (BucketCount - 1));
            var bucket = buckets[bi];
            bucket.Add(idx);
            buckets[bi] = bucket;
            _pendingEntries++;
            int x = idx % Width, z = idx / Width;
            if (x < _minX) _minX = x; else if (x > _maxX) _maxX = x;
            if (z < _minZ) _minZ = z; else if (z > _maxZ) _maxZ = z;
        }

        /// <summary>Is the next step on the way from this open cell one into something built?</summary>
        private bool LeadsIntoBuilt(int x, int z, uint here)
        {
            if (!IsGroundOpen(x, z)) return false;
            uint next = here - NavFlowConstants.StepCardinal - EntryCost(z * Width + x);
            return BuiltAt(x + 1, z, next) || BuiltAt(x - 1, z, next) || BuiltAt(x, z + 1, next) || BuiltAt(x, z - 1, next);
        }

        private bool BuiltAt(int x, int z, uint cost)
            => x >= 0 && x < Width && z >= 0 && z < Height
               && Integration[ScratchOffset + z * Width + x] == cost && IsBuilt(z * Width + x);

        // ── Two levels (NavDeckNodes): cells under, on and beside decks ─

        /// <summary>The node a field of this variant may start from in a cell,
        /// or -1: open ground for a goal on the ground, that deck for a goal on
        /// a deck.</summary>
        private int SeedAt(int x, int z)
        {
            if (x < 0 || x >= Width || z < 0 || z >= Height) return -1;
            int cell = z * Width + x;
            if (Variant >= GoalFlowKey.VariantDeck)
                return Decks.InDeckVariant(cell, Variant) ? Decks.NodeAt(cell, Decks.DeckY[cell]) : -1;
            return IsOpen(x, z) && !Decks.IsDeckOnly(cell) ? cell : -1;
        }

        /// <summary>The eight steps out of a settled node, in the order of the
        /// plain expansion.</summary>
        private void ExpandNode(int node, uint sweep,
            NativeArray<Unity.Collections.LowLevel.Unsafe.UnsafeList<int>> buckets)
        {
            int cell = Decks.CellOf(node);
            int x = cell % Width, z = cell / Width;
            RelaxNode(node, x, z, 1, 0, sweep, buckets);
            RelaxNode(node, x, z, -1, 0, sweep, buckets);
            RelaxNode(node, x, z, 0, 1, sweep, buckets);
            RelaxNode(node, x, z, 0, -1, sweep, buckets);
            RelaxNode(node, x, z, 1, 1, sweep, buckets);
            RelaxNode(node, x, z, 1, -1, sweep, buckets);
            RelaxNode(node, x, z, -1, 1, sweep, buckets);
            RelaxNode(node, x, z, -1, -1, sweep, buckets);
            if (Decks.LiftCount > 0 && GroundVariant == 0) RelaxRide(node, sweep, buckets);
        }

        /// <summary>The ninth step, where there is a lift: from its cells on the walk to the ground before its doors, and back.
        /// (The sweep runs from the goal: who takes the step goes the other way.)</summary>
        private void RelaxRide(int node, uint sweep,
            NativeArray<Unity.Collections.LowLevel.Unsafe.UnsafeList<int>> buckets)
        {
            int lift = Decks.LiftAt(node);
            if (lift < 0 || !Decks.MayRide(lift, FactionIdx)) return;
            var l = Decks.Lifts[lift];
            bool onWalk = node >= Decks.Cells;
            int from = onWalk ? l.Doors : l.Plates, n = onWalk ? l.DoorCount : l.PlateCount;
            uint tentative = sweep + NavDeckNodes.RideCost;
            for (int i = 0; i < n; i++)
            {
                int cell = Decks.LiftCells[from + i];
                int to = onWalk ? cell : Decks.Cells + Decks.OverIndex[cell];
                if (!Decks.Open(Cost, Flags, to, FactionIdx) || tentative >= Integration[ScratchOffset + to]) continue;
                Integration[ScratchOffset + to] = tentative;
                int bi = (int)(tentative & (BucketCount - 1));
                var bucket = buckets[bi];
                bucket.Add(to);
                buckets[bi] = bucket;
                _pendingEntries++;
                int nx = cell % Width, nz = cell / Width;
                if (nx < _minX) _minX = nx; else if (nx > _maxX) _maxX = nx;
                if (nz < _minZ) _minZ = nz; else if (nz > _maxZ) _maxZ = nz;
            }
        }

        /// <summary>The least any of these cells of a lift has still to go, and which of them it is.</summary>
        private uint Nearest(int from, int n, bool onWalk, out int which)
        {
            uint best = uint.MaxValue;
            which = 0;
            for (int i = 0; i < n; i++)
            {
                int cell = Decks.LiftCells[from + i];
                uint c = Integration[ScratchOffset + (onWalk ? Decks.Cells + Decks.OverIndex[cell] : cell)];
                if (c < best) { best = c; which = i; }
            }
            return best;
        }

        /// <summary>Does the way to the goal lead up this lift, or down it, and out of which door?</summary>
        private byte RideOf(int lift)
        {
            var l = Decks.Lifts[lift];
            if (GroundVariant != 0 || l.DoorCount == 0 || !Decks.MayRide(lift, FactionIdx)) return NavLiftRide.None;
            uint walk = Nearest(l.Plates, l.PlateCount, true, out _), ground = Nearest(l.Doors, l.DoorCount, false, out int door);
            if (walk == ground) return NavLiftRide.None;
            return walk < ground ? NavLiftRide.Up : (byte)(NavLiftRide.Down + math.min(door, NavLiftRide.MostDoors));
        }

        /// <summary>Is the lift this node belongs to its best way on?</summary>
        private bool Rides(int node, uint here)
        {
            int lift = GroundVariant == 0 ? Decks.LiftAt(node) : -1;
            if (lift < 0 || !Decks.MayRide(lift, FactionIdx)) return false;
            var l = Decks.Lifts[lift];
            bool onWalk = node >= Decks.Cells;
            uint there = onWalk ? Nearest(l.Doors, l.DoorCount, false, out _) : Nearest(l.Plates, l.PlateCount, true, out _);
            return there != uint.MaxValue && there + NavDeckNodes.RideCost <= here;
        }

        private void RelaxNode(int node, int x, int z, int dx, int dz, uint sweep,
            NativeArray<Unity.Collections.LowLevel.Unsafe.UnsafeList<int>> buckets)
        {
            int to = Decks.Walk(Cost, Flags, node, x, z, dx, dz, FactionIdx, GroundVariant == 0);
            if (to < 0) return;
            int nx = x + dx, nz = z + dz, cell = nz * Width + nx;

            uint tentative = sweep + (dx != 0 && dz != 0
                ? NavFlowConstants.StepDiagonal : NavFlowConstants.StepCardinal);
            if (Decks.IsDeckLevel(to))
            {
                // Walking a deck costs its distance and a little for its slope,
                // not the deck-only premium: here bridges ARE the roads.
                tentative += Decks.Weight[cell]
                    + WallClearancePenalty * (uint)(to < Decks.Cells ? NearWall[cell] : Decks.OverEdge[to - Decks.Cells]);
            }
            else
            {
                byte c = Cost[cell];
                tentative += WallClearancePenalty * (uint)NearWall[cell];
                if (c > 0 && c < NavCostField.CostConditional) tentative += c;
            }
            if (tentative >= Integration[ScratchOffset + to]) return;
            Integration[ScratchOffset + to] = tentative;
            int bi = (int)(tentative & (BucketCount - 1));
            var bucket = buckets[bi];
            bucket.Add(to);
            buckets[bi] = bucket;
            _pendingEntries++;
            if (nx < _minX) _minX = nx; else if (nx > _maxX) _maxX = nx;
            if (nz < _minZ) _minZ = nz; else if (nz > _maxZ) _maxZ = nz;
        }

        /// <summary>The direction byte of one reached node: the plain gradient,
        /// over the nodes a step really leads to.</summary>
        private byte NodeDirection(int node, int goalNode)
        {
            if (node == goalNode) return NavFlowConstants.NoDirection;
            uint here = Integration[ScratchOffset + node];
            // It gets in: no direction, and the lift knows which way (NavLiftRide).
            if (Decks.LiftCount > 0 && Rides(node, here)) return NavFlowConstants.NoDirection;
            int cell = Decks.CellOf(node);
            int x = cell % Width, z = cell / Width;
            float gxv = 0f, gzv = 0f;
            for (int dzz = -1; dzz <= 1; dzz++)
            for (int dxx = -1; dxx <= 1; dxx++)
            {
                if (dxx == 0 && dzz == 0) continue;
                int to = Decks.Walk(Cost, Flags, node, x, z, dxx, dzz, FactionIdx, GroundVariant == 0);
                if (to < 0) continue;
                uint nCost = Integration[ScratchOffset + to];
                if (nCost == uint.MaxValue || nCost >= here) continue;
                float weight = (float)(here - nCost);
                float inv = (dxx != 0 && dzz != 0) ? 0.70710678f : 1f;
                gxv += dxx * weight * inv;
                gzv += dzz * weight * inv;
            }
            return gxv == 0f && gzv == 0f ? NavFlowConstants.NoDirection : NavFlowConstants.AngleByte(gxv, gzv);
        }

        /// <summary>Set every deck node of one slice; they follow the cells.</summary>
        private void FillDeckNodes<T>(NativeArray<T> arr, int offset, T value) where T : unmanaged
        {
            for (int i = 0; i < Decks.Count; i++) arr[offset + Decks.Cells + i] = value;
        }

        /// <summary>Set the cells of <paramref name="box"/> (unknown =
        /// the whole slice) to <paramref name="value"/>.</summary>
        private void FillBox<T>(NativeArray<T> arr, int offset, int4 box, T value, int cellCount)
            where T : unmanaged
        {
            if (box.x == int.MinValue)
            {
                for (int i = 0; i < cellCount; i++) arr[offset + i] = value;
                return;
            }
            int x0 = math.max(box.x, 0), z0 = math.max(box.y, 0);
            int x1 = math.min(box.z, Width - 1), z1 = math.min(box.w, Height - 1);
            for (int z = z0; z <= z1; z++)
            {
                int row = offset + z * Width;
                for (int x = x0; x <= x1; x++) arr[row + x] = value;
            }
        }

        // Walkable for THIS field's faction: 255 never, 254 only when the
        // gate owner matches, everything else yes.
        private bool IsOpen(int x, int z)
        {
            if (x < 0 || x >= Width || z < 0 || z >= Height) return false;
            int idx = z * Width + x;
            byte c = Cost[idx];
            if (c == NavCostField.CostImpassable) return false;
            if (c == NavCostField.CostConditional)
            {
                byte ownerIdx = (byte)(Flags[idx] & NavCostField.FlagOwnerMask);
                // A gate is passable to its owner AND to the owner's team —
                // GateStateSystem opens for allies, so the flow field has to
                // route them through it too. docs/Design/Teams.md
                return Alliances.AreAlliedBurst(ownerIdx, FactionIdx);
            }
            // Ground variant: the deck-only strip does not exist for pure
            // ground routing.
            if (GroundVariant != 0 && c == NavCostField.CostBridgeDeckOnly) return false;
            return true;
        }

        private void Relax(int x, int z, uint tentative, byte fromCost,
            NativeArray<Unity.Collections.LowLevel.Unsafe.UnsafeList<int>> buckets)
        {
            if (!IsOpen(x, z)) return;
            int idx = z * Width + x;
            byte c = Cost[idx];

            // Bridge deck-only strips (walkable ONLY at deck height) connect
            // to the rest of the map exclusively through MOUNT cells (deck
            // touchdowns / ramp toes). An edge between a deck-only cell and
            // an ordinary cell would let the 2D plan route ground units into
            // the strip's side, where the integrator rightly refuses them —
            // the "walk at the cliff and grind" bug.
            bool fromDeck = fromCost == NavCostField.CostBridgeDeckOnly;
            bool toDeck = c == NavCostField.CostBridgeDeckOnly;
            if (fromDeck != toDeck)
            {
                byte outsideCost = fromDeck ? c : fromCost;
                if (outsideCost != NavCostField.CostBridgeMount) return;
            }

            tentative += WallClearancePenalty * (uint)NearWall[idx];
            // Per-cell entry weight (deck-only premium / tiny mount marker) —
            // steers ground routes away from deck cells without forbidding
            // genuine bridge crossings.
            if (c > 0 && c < NavCostField.CostConditional)
                tentative += c;
            if (tentative < Integration[ScratchOffset + idx])
            {
                Integration[ScratchOffset + idx] = tentative;
                int bi = (int)(tentative & (BucketCount - 1));
                var bucket = buckets[bi];
                bucket.Add(idx);
                buckets[bi] = bucket;
                _pendingEntries++;
                if (x < _minX) _minX = x; else if (x > _maxX) _maxX = x;
                if (z < _minZ) _minZ = z; else if (z > _maxZ) _maxZ = z;
            }
        }

    }
}
