// FlowFollowSystem.cs
// Writes FlowDesiredDir on every unit with a DesiredDestination.
//
// Pathfinding redesign (directive 2026-07-05): the per-leg slab sampling
// (portal path + cursor + per-tile cache) and the reactive angle sweep are
// GONE. A unit's direction now comes from exactly three sources, in order:
//
//   1. LOS-to-goal — straight bearing when the goal is directly visible
//      over the cost grid (smooth, unquantized motion on open ground).
//   2. The GOAL FLOW FIELD for (goalCell, faction), produced by
//      GoalFlowFieldSystem. Correct by construction inside its covered
//      region — it is an integration from the goal, so concave obstacles
//      ("U" shapes), long walls, and multi-gap routes are all handled
//      with one array read. A NoDirection cell means the goal is PROVABLY
//      unreachable from here (only a fully swept field writes it): the
//      unit holds position instead of grinding into the blocker. A
//      NotCovered cell means the seeker-bounded sweep stopped short —
//      treated exactly like a pending field (source 3), and the producer
//      re-integrates with this unit as a seeker.
//      A WayEnds cell means that walls close every way in, and this is where
//      the shortest one comes to them: no direction, and FlowDesiredDir.Ends.
//      Near its goal a unit does not depend on the field: it looks for the
//      way round what stands between by itself (LastMetres).
//   3. Direct-to-goal — while the field is still integrating or does not
//      cover the unit's cell (the producer budgets integrations per tick,
//      so this covers a tick or two after a fresh order).
//
// Formations need nothing special here: each unit's formation slot is its
// own DesiredDestination, hence its own field key; slots sharing a cell
// share a cached field. Player, AI, and Border commands all converge on
// DesiredDestination upstream, so all three drive the same machinery.
//
// Determinism notes:
//   * Per-unit job reads only shared immutable-in-frame data + the unit's
//     own components. Hash lookups are O(1) TryGetValue.
//   * No SystemAPI.Time reads, no randomness.

using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Navigation
{
    /// <summary>
    /// Per-tick sampler: LOS bearing, else whole-map goal-field direction,
    /// else direct bearing while the field integrates. Writes
    /// <see cref="FlowDesiredDir"/>; explicit unreachable = no direction
    /// (unit holds).
    /// </summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(GoalFlowFieldSystem))]
    [UpdateBefore(typeof(UnitIntegratorSystem))]
    public partial struct FlowFollowSystem : ISystem
    {
        private EntityQuery _needsComponentQuery;
        private EntityQuery _hasComponentQuery;
        private ComponentLookup<DesiredDestination> _destLookup;
        private ComponentLookup<FactionTag> _factionLookup;
        private ComponentLookup<FormationMemberState> _memberLookup;
        private ComponentLookup<Target> _targetLookup;
        private ComponentLookup<FlyingTag> _flyingLookup;
        private ComponentLookup<LayerTraversalState> _traversalLookup;
        private WallClimbers _climbers;

        // Line-of-sight memo (perf pass 2026-10-16) — see LosMemo. Last
        // tick's answers are read from _losPrev while this tick's are written
        // to _losNext; the two swap every update. Never saved: a load starts
        // a new match epoch, which invalidates every entry.
        private NativeParallelHashMap<Entity, LosMemo> _losPrev;
        private NativeParallelHashMap<Entity, LosMemo> _losNext;
        private Unity.Jobs.JobHandle _losHandle;

        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<GoalFlowFieldCache>();
            state.RequireForUpdate<NavGridSingleton>();
            state.RequireForUpdate<DirectionTableSingleton>();
            state.RequireForUpdate<NavCostField>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

            _needsComponentQuery = SystemAPI.QueryBuilder()
                .WithAll<UnitTag, LocalTransform, DesiredDestination>()
                .WithNone<FlowDesiredDir>()
                .Build();

            _hasComponentQuery = SystemAPI.QueryBuilder()
                .WithAll<UnitTag, LocalTransform, FlowDesiredDir>()
                .Build();

            _destLookup = state.GetComponentLookup<DesiredDestination>(isReadOnly: true);
            _factionLookup = state.GetComponentLookup<FactionTag>(isReadOnly: true);
            _memberLookup = state.GetComponentLookup<FormationMemberState>(isReadOnly: true);
            _targetLookup = state.GetComponentLookup<Target>(isReadOnly: true);
            _flyingLookup = state.GetComponentLookup<FlyingTag>(isReadOnly: true);
            _traversalLookup = state.GetComponentLookup<LayerTraversalState>(isReadOnly: true);
            _climbers = new WallClimbers(ref state);
        }

        public void OnDestroy(ref SystemState state)
        {
            _losHandle.Complete();
            if (_losPrev.IsCreated) _losPrev.Dispose();
            if (_losNext.IsCreated) _losNext.Dispose();
        }

        public void OnUpdate(ref SystemState state)
        {
            // Lazy-add FlowDesiredDir to any unit that has a destination
            // but no flow component yet. ECB defers the structural change
            // until end of sim group.
            var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
            if (!_needsComponentQuery.IsEmpty)
            {
                var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);
                using var newEntities = _needsComponentQuery.ToEntityArray(Allocator.Temp);
                for (int i = 0; i < newEntities.Length; i++)
                    TransientState.Set(ecb, newEntities[i], new FlowDesiredDir { HasValue = 0, Value = float3.zero });
            }

            if (_hasComponentQuery.IsEmpty) return;

            var grid = SystemAPI.GetSingleton<NavGridSingleton>();
            var goalCache = SystemAPI.GetSingleton<GoalFlowFieldCache>();
            var table = SystemAPI.GetSingleton<DirectionTableSingleton>();
            var costField = SystemAPI.GetSingleton<NavCostField>();

            _destLookup.Update(ref state);
            _factionLookup.Update(ref state);
            _memberLookup.Update(ref state);
            _targetLookup.Update(ref state);
            _flyingLookup.Update(ref state);
            _traversalLookup.Update(ref state);
            _climbers.Update(ref state);

            // Swap the memo maps: last tick's answers become the read side.
            // Last tick's job wrote them; it has normally long finished (the
            // integrator completes FlowDesiredDir every tick).
            _losHandle.Complete();
            if (!_losPrev.IsCreated)
            {
                _losPrev = new NativeParallelHashMap<Entity, LosMemo>(1024, Allocator.Persistent);
                _losNext = new NativeParallelHashMap<Entity, LosMemo>(1024, Allocator.Persistent);
            }
            (_losPrev, _losNext) = (_losNext, _losPrev);
            _losNext.Clear();
            int units = _hasComponentQuery.CalculateEntityCount();
            if (_losNext.Capacity < units) _losNext.Capacity = units + units / 2;

            var job = new SampleGoalFlowJob
            {
                GoalSlotIndex = goalCache.SlotIndex,
                GoalAlias = goalCache.Alias,
                GoalSlots = goalCache.Slots,
                GoalDirPool = goalCache.DirPool,
                GoalLiftPool = goalCache.LiftPool,
                GridWidth = grid.Width,
                GridHeight = grid.Height,
                GridOrigin = grid.Origin,
                CellSize = grid.CellSize,
                Quant = GoalFlowQuant.CellsPerBucket(grid.CellSize),
                Table = table.Table,
                DestLookup = _destLookup,
                FactionLookup = _factionLookup,
                MemberLookup = _memberLookup,
                TargetLookup = _targetLookup,
                FlyingLookup = _flyingLookup,
                TraversalLookup = _traversalLookup,
                Climbers = _climbers,
                Cost = costField.Cost,
                Flags = costField.Flags,
                MemoPrev = _losPrev,
                MemoNext = _losNext.AsParallelWriter(),
                MemoGeneration = costField.Generation,
                MemoEpoch = SimCadence.Epoch,
                Decks = NavDeckField.View(in grid),
            };
            state.Dependency = job.ScheduleParallel(_hasComponentQuery,
                Unity.Jobs.JobHandle.CombineDependencies(state.Dependency, _losHandle));
            _losHandle = state.Dependency;
        }
    }

    /// <summary>
    /// Per-unit Burst job: LOS bearing, else goal-field direction byte
    /// expanded via the direction-table blob, else direct bearing while
    /// the field is pending. NoDirection in a valid field = hold position.
    /// </summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    internal partial struct SampleGoalFlowJob : IJobEntity
    {
        [ReadOnly] public NativeHashMap<GoalFlowKey, int> GoalSlotIndex;
        [ReadOnly] public NativeHashMap<GoalFlowKey, GoalFlowKey> GoalAlias;
        [ReadOnly] public NativeArray<GoalFlowSlot> GoalSlots;
        [ReadOnly] public NativeArray<byte> GoalDirPool;
        [ReadOnly] public NativeArray<byte> GoalLiftPool;
        public int GridWidth;
        public int GridHeight;
        public float3 GridOrigin;
        public float CellSize;
        public int Quant;   // goal-bucket size in cells (GoalFlowQuant)
        [ReadOnly] public BlobAssetReference<DirectionTableBlob> Table;
        [ReadOnly] public ComponentLookup<DesiredDestination> DestLookup;
        [ReadOnly] public ComponentLookup<FactionTag> FactionLookup;
        [ReadOnly] public ComponentLookup<FormationMemberState> MemberLookup;
        [ReadOnly] public ComponentLookup<Target> TargetLookup;
        [ReadOnly] public ComponentLookup<FlyingTag> FlyingLookup;
        [ReadOnly] public ComponentLookup<LayerTraversalState> TraversalLookup;
        [ReadOnly] public WallClimbers Climbers;
        [ReadOnly] public NativeArray<byte> Cost;
        [ReadOnly] public NativeArray<byte> Flags;
        /// <summary>Last tick's answers (read) and this tick's (written).</summary>
        [ReadOnly] public NativeParallelHashMap<Entity, LosMemo> MemoPrev;
        public NativeParallelHashMap<Entity, LosMemo>.ParallelWriter MemoNext;
        public int MemoGeneration;
        public int MemoEpoch;
        /// <summary>The second walking level; inert on maps without overpasses.</summary>
        public NavDeckNodes Decks;

        public void Execute(Entity self, in LocalTransform xf, ref FlowDesiredDir dst)
        {
            var previous = dst;   // kept across a field's brief re-integration
            dst.HasValue = 0;
            dst.Value = float3.zero;
            dst.Lift = 0;
            dst.Ride = NavLiftRide.None;
            dst.Ends = 0;

            // No destination = no flow. Idle units don't get a direction.
            if (!DestLookup.HasComponent(self)) return;
            var desired = DestLookup[self];
            if (desired.Has == 0) return;

            float3 toGoal = new float3(
                desired.Position.x - xf.Position.x,
                0f,
                desired.Position.z - xf.Position.z);
            float distSq = toGoal.x * toGoal.x + toGoal.z * toGoal.z;
            // (Right under or over the goal is not at it.)
            if (distSq <= 1e-6f && Decks.OnLevelOf(xf.Position, desired.Position)) return;

            // Unit's own faction -- used by LOS to decide whether
            // conditional gate cells (Cost == 254) are passable for this
            // unit, and as half of the goal-field cache key. Sentinel 0xFF
            // when the unit carries no FactionTag (no gate encodes 0xFF).
            byte selfFactionIdx = 0xFF;
            if (FactionLookup.HasComponent(self))
            {
                int f = (int)FactionLookup[self].Value;
                if (f >= 0 && f <= 7) selfFactionIdx = (byte)f;
            }

            // ── Source 1: LOS-to-goal. If we can see the goal directly,
            // use a true bearing instead of the quantized field — smooth
            // motion on open ground, exact arrival lines.
            if (MemoLineOfSight(self, xf.Position, desired.Position, selfFactionIdx, out byte near))
            {
                float inv = math.rsqrt(distSq);
                dst.Value = toGoal * inv;
                dst.HasValue = 1;
                return;
            }

            // ── Source 1b: the last metres (§2.12). A field leads to the middle
            // of an 8 m square, and that may lie on the other side of a house or
            // a node from the goal itself: units came to the middle and stood.
            if (near != NavFlowConstants.NoDirection)
            {
                float2 v = Table.Value.Dirs[near];
                dst.Value = new float3(v.x, 0f, v.y);
                dst.HasValue = 1;
                return;
            }

            // ── Source 2: whole-map goal flow field. One array read gives
            // the globally-correct direction around any blocker shape.
            //
            // Variant cascade (bridges): the GROUND variant treats bridge
            // deck-only cells as impassable — pure ground routing, so units
            // beside a cliff go AROUND it instead of being funneled through
            // a bridge they can't physically enter at ground level. Only
            // when the ground variant cannot reach the unit's cell (sealed
            // ring — the bridge IS the route — or the unit stands on the
            // deck itself) does the BRIDGE variant take over. Goals placed
            // on a deck skip the ground variant entirely.
            // A marching formation member reads its group's one field
            // (GoalFlowQuant.TryFieldGoal, the producer's own test).
            if (!GoalFlowQuant.TryFieldGoal(self, ref MemberLookup, ref TargetLookup, out float3 fieldGoal))
                fieldGoal = desired.Position;
            int gx = (int)math.floor((fieldGoal.x - GridOrigin.x) / CellSize);
            int gz = (int)math.floor((fieldGoal.z - GridOrigin.z) / CellSize);
            gx = math.clamp(gx, 0, GridWidth - 1);
            gz = math.clamp(gz, 0, GridHeight - 1);
            // Who may not go up on a wall goes to its foot (the producer says so too).
            if (Decks.EndsOnWall(gz * GridWidth + gx, fieldGoal.y) && !Climbers.May(self)) fieldGoal.y = NavDeckNodes.NoDeck;

            int ucx = (int)math.floor((xf.Position.x - GridOrigin.x) / CellSize);
            int ucz = (int)math.floor((xf.Position.z - GridOrigin.z) / CellSize);
            bool unitCellValid = ucx >= 0 && ucx < GridWidth && ucz >= 0 && ucz < GridHeight;

            // The unit's own node: its cell, or the deck it walks over that cell.
            int own = unitCellValid ? Decks.NodeAt(ucz * GridWidth + ucx, xf.Position.y) : 0;
            Decks.Variants(Cost, gz * GridWidth + gx, fieldGoal.y, selfFactionIdx, unitCellValid && Decks.IsDeckLevel(own),
                out int firstVariant, out int lastVariant);
            bool anyFieldSeen = false;
            bool anyNotCovered = false;
            bool anyPending = false;
            bool farPastCap = false;   // beyond a capped sweep: no field will ever answer here

            for (int v0 = firstVariant; v0 <= lastVariant && unitCellValid; v0++)
            {
                byte variant = (byte)v0;
                // The ground variant ends beside every deck: it has no word,
                // not even "wait", for somebody walking on one.
                if (!Decks.Asks(own, variant)) continue;

                // Quantized bucket key — MUST match GoalFlowFieldSystem's
                // producer-side key math exactly.
                var key = new GoalFlowKey
                {
                    GoalCell = new int2(gx / Quant, gz / Quant),
                    FactionIdx = selfFactionIdx,
                    Variant = variant,
                };

                if (!GoalSlotIndex.TryGetValue(key, out int slot))
                {
                    // No field of its own: a nearby live field, if one serves.
                    if (variant != GoalFlowKey.VariantGround
                        || !GoalAlias.TryGetValue(key, out var aliasKey)
                        || aliasKey.Variant == GoalFlowQuant.NoAliasVariant
                        || !GoalSlotIndex.TryGetValue(aliasKey, out slot)) continue;
                }
                var meta = GoalSlots[slot];
                // Only a fully integrated slot (Valid == 1) may be sampled.
                // Valid == 2 is a mid-batch claim (content not written yet):
                // the field is on its way (see the end of this method).
                if (meta.Valid != 1) { anyPending = true; continue; }
                anyFieldSeen = true;

                byte d = GoalDirPool[meta.DirOffset + own];
                if (d == NavFlowConstants.NotCovered)
                {
                    // The seeker-bounded sweep stopped short of this cell —
                    // no verdict here. Fall back to the direct bearing this
                    // tick; the producer re-integrates the field with this
                    // unit as a seeker as soon as it sees the gap.
                    anyNotCovered = true;
                    anyPending = true;
                    if (meta.Capped != 0) farPastCap = true;
                    continue;
                }
                if (d == NavFlowConstants.WayEnds)
                {
                    dst.Ends = 1;
                    return;
                }
                if (d != NavFlowConstants.NoDirection)
                {
                    ref var dirs = ref Table.Value.Dirs;
                    float2 v = dirs[d];
                    dst.Value = new float3(v.x, 0f, v.y);
                    dst.HasValue = 1;
                    return;
                }
                // It stands in a lift (or at the foot of a breach), and that is
                // its way on: WallLiftSystem takes it from here.
                int lift = Decks.LiftAt(own);
                if (lift >= 0)
                {
                    byte ride = GoalLiftPool[slot * WallWalks.Lifts + lift];
                    if (ride != NavLiftRide.None && (ride == NavLiftRide.Up) != (own >= Decks.Cells)
                        && Decks.MayRide(lift, selfFactionIdx) && Climbers.May(self))
                    {
                        dst.Lift = (ushort)(lift + 1);
                        dst.Ride = ride;
                        return;
                    }
                }
                // NoDirection: unreachable in THIS variant (or standing at
                // the goal) — try the next variant.
            }

            // The hold verdict below is only sound when every variant gave
            // an explicit answer — an uncovered field is not an answer.
            if (anyFieldSeen && !anyNotCovered)
            {
                // Every available variant gave an explicit NoDirection. That
                // legitimately means "at the goal / provably unreachable" —
                // but ONLY when the unit stands on ground the field could
                // integrate. A unit whose own cell was stamped impassable
                // out from under it (a building footprint landing on the
                // spawn point, fresh crust) reads NoDirection in EVERY field
                // and would hold forever (the 2-minute frozen-worker in the
                // trace). Walk it out on the direct bearing instead — one or
                // two steps put it back on integrated ground.
                int hereIdx = ucz * GridWidth + ucx;
                byte cHere = Cost[hereIdx];
                // Allied gates count as open. docs/Design/Teams.md
                bool hereOpen = Decks.IsDeckLevel(own) || cHere != NavCostField.CostImpassable
                    && (cHere != NavCostField.CostConditional
                        || Alliances.AreAlliedBurst(
                               (byte)(Flags[hereIdx] & NavCostField.FlagOwnerMask), selfFactionIdx));
                if (hereOpen) return; // genuine hold (at goal / unreachable)
            }

            // ── Source 3: NEVER A STRAIGHT LINE INTO THE ROCK (2026-11-04). ──
            // This used to walk the direct bearing whenever no field answered,
            // on the claim that the wait is "a tick or two". With the cache full
            // it lasted minutes: 74 % of the soldiers with orders on Fiendstone
            // Pass had no field, and they stood pressed against the mountains.
            // A unit keeps its last heading while its field is being refreshed,
            // and otherwise waits. Direct walking remains only for those who
            // never read a field (loose flyers, a unit on a layer traversal,
            // off-grid) and for one standing on a cell closed under it.
            bool ownCellClosed = false;
            if (unitCellValid && !Decks.IsDeckLevel(own))
            {
                int ownIdx = ucz * GridWidth + ucx;
                byte ownCost = Cost[ownIdx];
                ownCellClosed = ownCost == NavCostField.CostImpassable
                    || (ownCost == NavCostField.CostConditional
                        && !Alliances.AreAlliedBurst(
                               (byte)(Flags[ownIdx] & NavCostField.FlagOwnerMask), selfFactionIdx));
            }
            bool memberNow = MemberLookup.HasComponent(self) && MemberLookup.IsComponentEnabled(self);
            bool neverSamples = !unitCellValid || TraversalLookup.HasComponent(self)
                || (FlyingLookup.HasComponent(self) && !memberNow);
            if ((neverSamples || ownCellClosed || farPastCap) && distSq > 1e-6f)
            {
                float invLen = math.rsqrt(distSq);
                dst.Value = toGoal * invLen;
                dst.HasValue = 1;
            }
            else if (anyPending && (previous.HasValue != 0 || previous.Ends != 0))
            {
                dst = previous;
            }
        }

        // Integer-stepped Bresenham over the cost grid from "from" to "to".
        // Returns true iff every traversed cell is walkable for the unit's
        // own faction:
        //   * Cost == 255 (CostImpassable, wall) -> always blocks
        //   * Cost == 254 (CostConditional, gate) -> blocks unless the
        //     unit's faction matches the gate owner encoded in the low
        //     3 bits of the cell's Flags byte
        //   * Cost <  254 -> walkable
        //
        // Integer math throughout -- deterministic across machines.
        /// <summary>
        /// <see cref="HasLineOfSight"/>, memoised per unit (perf pass
        /// 2026-10-16). The walk is a pure function of its two end CELLS, the
        /// faction and the cost grid — and every cost-grid writer bumps
        /// NavCostField.Generation (the goal-field snapshot relies on the same
        /// contract). A unit marching across open ground re-walked hundreds of
        /// cells every tick while it changed cell only every few ticks; the
        /// memo returns the stored answer while (entity, cells, faction,
        /// generation, match epoch) all match, and walks otherwise. The answer
        /// is the walk's own, so the result is identical on every peer.
        /// What <see cref="LastMetres"/> found where there is no sight is a
        /// function of the same things, and is remembered with it.
        /// </summary>
        private bool MemoLineOfSight(Entity self, float3 from, float3 to, byte selfFactionIdx, out byte near)
        {
            int x0 = (int)math.floor((from.x - GridOrigin.x) / CellSize);
            int z0 = (int)math.floor((from.z - GridOrigin.z) / CellSize);
            int x1 = (int)math.floor((to.x - GridOrigin.x) / CellSize);
            int z1 = (int)math.floor((to.z - GridOrigin.z) / CellSize);

            // Which level either end is on (0 = one level, the ordinary map).
            int fromNode = -1, toNode = -1;
            byte level = 0;
            if (Decks.HasDecks != 0)
            {
                int c0 = Decks.CellAt(from), c1 = Decks.CellAt(to);
                if (c0 >= 0) fromNode = Decks.NodeAt(c0, from.y);
                if (c1 >= 0) toNode = Decks.NodeAt(c1, to.y);
                level = (byte)((fromNode >= Decks.Cells ? 1 : 0) | (toNode >= Decks.Cells ? 2 : 0));
            }

            bool los;
            near = NavFlowConstants.NoDirection;
            if (MemoPrev.TryGetValue(self, out var m)
                && m.X0 == x0 && m.Z0 == z0 && m.X1 == x1 && m.Z1 == z1
                && m.Faction == selfFactionIdx && m.Level == level
                && m.Generation == MemoGeneration && m.Epoch == MemoEpoch)
            {
                los = m.Result != 0;
                near = m.Near;
            }
            else
            {
                los = Decks.HasDecks != 0
                    ? fromNode >= 0 && toNode >= 0 && Decks.CanSee(Cost, Flags, fromNode, toNode, selfFactionIdx)
                    : HasLineOfSight(x0, z0, x1, z1, selfFactionIdx);
                if (!los && level == 0) near = LastMetres(x0, z0, x1, z1, selfFactionIdx);
            }
            MemoNext.TryAdd(self, new LosMemo
            {
                X0 = x0, Z0 = z0, X1 = x1, Z1 = z1,
                Generation = MemoGeneration,
                Epoch = MemoEpoch,
                Faction = selfFactionIdx,
                Level = level,
                Result = (byte)(los ? 1 : 0),
                Near = near,
            });
            return los;
        }

        // ── The last metres (§2.12) ────────────────────────────────────

        /// <summary>How near its goal (in cells, either way) a unit looks for the
        /// way by itself.</summary>
        private const int NearReach = 16;
        private const int NearSide = NearReach * 2 + 1;
        /// <summary>One more than any step below costs: the buckets of its queue.</summary>
        private const int NearBuckets = 32;
        private const uint NearWallPenalty = 8;   // the field's own (IntegrateGoalFieldJob)

        /// <summary>
        /// The way on from cell (x0, z0) to the goal at (x1, z1), as a direction
        /// byte, or NoDirection: too far off, or no way that stays within
        /// NearReach of the goal. The field's own sweep in small (the same steps,
        /// the same distance from walls, no corner cut), but from the goal itself.
        /// Over the ground alone. Integer costs, fixed order: deterministic.
        /// </summary>
        private byte LastMetres(int x0, int z0, int x1, int z1, byte faction)
        {
            if (math.abs(x0 - x1) > NearReach || math.abs(z0 - z1) > NearReach) return NavFlowConstants.NoDirection;
            if (!GroundOpen(x1, z1, faction) || !GroundOpen(x0, z0, faction)) return NavFlowConstants.NoDirection;
            int ox = x1 - NearReach, oz = z1 - NearReach;   // the window's corner on the grid

            var cost = new NativeArray<uint>(NearSide * NearSide, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            for (int i = 0; i < cost.Length; i++) cost[i] = uint.MaxValue;
            // Buckets as linked lists: entry e is the cell entries[e].x, and entries[e].y comes after it.
            var entries = new NativeList<int2>(NearSide * NearSide, Allocator.Temp);
            var first = new NativeArray<int>(NearBuckets, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            for (int i = 0; i < NearBuckets; i++) first[i] = -1;

            int start = NearReach * NearSide + NearReach, unit = (z0 - oz) * NearSide + (x0 - ox);
            cost[start] = 0;
            entries.Add(new int2(start, -1));
            first[0] = 0;
            int waiting = 1;
            bool found = false;
            for (uint at = 0; waiting > 0 && !found; at++)
            {
                int b = (int)(at & (NearBuckets - 1));
                int e = first[b];
                first[b] = -1;
                for (; e >= 0; e = entries[e].y)
                {
                    waiting--;
                    int here = entries[e].x;
                    if (cost[here] != at) continue;            // a nearer way was found since
                    if (here == unit) { found = true; break; }
                    int lx = here % NearSide, lz = here / NearSide;
                    for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int nx = lx + dx, nz = lz + dz;
                        if (nx < 0 || nx >= NearSide || nz < 0 || nz >= NearSide) continue;
                        int to = nz * NearSide + nx;
                        uint c = at + (dx != 0 && dz != 0 ? NavFlowConstants.StepDiagonal : NavFlowConstants.StepCardinal);
                        if (c >= cost[to] || !GroundStep(ox + lx, oz + lz, dx, dz, faction)) continue;
                        if (BesideWall(ox + nx, oz + nz)) c += NearWallPenalty;
                        if (c >= cost[to]) continue;
                        cost[to] = c;
                        int nb = (int)(c & (NearBuckets - 1));
                        entries.Add(new int2(to, first[nb]));
                        first[nb] = entries.Length - 1;
                        waiting++;
                    }
                }
            }
            if (!found) return NavFlowConstants.NoDirection;

            // The field's weighted gradient, over the steps that lead nearer.
            uint own = cost[unit];
            float gx = 0f, gz = 0f;
            for (int dz = -1; dz <= 1; dz++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dz == 0) continue;
                int nx = x0 - ox + dx, nz = z0 - oz + dz;
                if (nx < 0 || nx >= NearSide || nz < 0 || nz >= NearSide) continue;
                uint c = cost[nz * NearSide + nx];
                if (c >= own || !GroundStep(x0, z0, dx, dz, faction)) continue;
                float w = (own - c) * (dx != 0 && dz != 0 ? 0.70710678f : 1f);
                gx += dx * w;
                gz += dz * w;
            }
            return gx == 0f && gz == 0f ? NavFlowConstants.NoDirection : NavFlowConstants.AngleByte(gx, gz);
        }

        /// <summary>May it stand on the ground of this cell? A strip that is bridge
        /// and nothing else has none.</summary>
        private bool GroundOpen(int x, int z, byte faction)
        {
            if (x < 0 || x >= GridWidth || z < 0 || z >= GridHeight) return false;
            int idx = z * GridWidth + x;
            byte c = Cost[idx];
            if (c == NavCostField.CostImpassable || c == NavCostField.CostBridgeDeckOnly || Decks.IsDeckOnly(idx)) return false;
            return c != NavCostField.CostConditional
                || Alliances.AreAlliedBurst((byte)(Flags[idx] & NavCostField.FlagOwnerMask), faction);
        }

        /// <summary>One of the eight steps, on the ground and round no corner.</summary>
        private bool GroundStep(int x, int z, int dx, int dz, byte faction)
        {
            int idx = z * GridWidth + x;
            if (Decks.HasDecks != 0 && Decks.NearDeck(idx))
            {
                int to = Decks.Walk(Cost, Flags, idx, x, z, dx, dz, faction, false);
                return to >= 0 && !Decks.IsDeckLevel(to);
            }
            return GroundOpen(x + dx, z + dz, faction)
                && (dx == 0 || dz == 0 || (GroundOpen(x + dx, z, faction) && GroundOpen(x, z + dz, faction)));
        }

        private bool BesideWall(int x, int z)
        {
            for (int nz = math.max(z - 1, 0); nz <= math.min(z + 1, GridHeight - 1); nz++)
            for (int nx = math.max(x - 1, 0); nx <= math.min(x + 1, GridWidth - 1); nx++)
                if (Cost[nz * GridWidth + nx] == NavCostField.CostImpassable) return true;
            return false;
        }

        private bool HasLineOfSight(int x0, int z0, int x1, int z1, byte selfFactionIdx)
        {
            if (x0 < 0 || x0 >= GridWidth || z0 < 0 || z0 >= GridHeight) return false;
            if (x1 < 0 || x1 >= GridWidth || z1 < 0 || z1 >= GridHeight) return false;

            int dx = math.abs(x1 - x0);
            int dz = math.abs(z1 - z0);
            int sx = x0 < x1 ? 1 : -1;
            int sz = z0 < z1 ? 1 : -1;
            int err = dx - dz;
            int x = x0;
            int z = z0;

            int maxSteps = GridWidth + GridHeight;
            for (int step = 0; step < maxSteps; step++)
            {
                int idx = z * GridWidth + x;
                byte c = Cost[idx];
                if (c == NavCostField.CostImpassable) return false;
                if (c == NavCostField.CostConditional)
                {
                    byte ownerIdx = (byte)(Flags[idx] & NavCostField.FlagOwnerMask);
                    // Owner or ally. docs/Design/Teams.md
                    if (!Alliances.AreAlliedBurst(ownerIdx, selfFactionIdx)) return false;
                    // Else: owner/ally match -- fall through, cell is walkable.
                }
                // Bridge deck-only cells break the straight-line shortcut:
                // whether they're actually crossable depends on the unit's
                // surface (deck vs ground), which LOS can't know — let the
                // flow field (which prices them) decide the route instead.
                if (c == NavCostField.CostBridgeDeckOnly) return false;
                if (x == x1 && z == z1) return true;
                int e2 = err * 2;
                // NO CORNER SQUEEZE (2026-10-25). A diagonal Bresenham step
                // passed between two blocked cells, so a line along or across
                // a staircased cliff edge "saw" through every stair corner
                // while the unit's real straight path walked into them -- and
                // stopped at each concave corner. Same rule as the flow
                // field's octile step (IntegrationDijkstraJob): a diagonal
                // needs both cardinals beside it open.
                bool stepX = e2 > -dz, stepZ = e2 < dx;
                if (stepX && stepZ
                    && (Cost[z * GridWidth + x + sx] == NavCostField.CostImpassable
                        || Cost[(z + sz) * GridWidth + x] == NavCostField.CostImpassable))
                    return false;
                if (stepX) { err -= dz; x += sx; }
                if (stepZ) { err += dx; z += sz; }
            }
            return false;
        }
    }

    /// <summary>One unit's remembered line-of-sight answer (FlowFollowSystem).</summary>
    internal struct LosMemo
    {
        public int X0, Z0, X1, Z1;
        public int Generation;
        public int Epoch;
        public byte Faction;
        /// <summary>Which ends stand on a deck over walkable ground (NavDeckNodes).</summary>
        public byte Level;
        public byte Result;
        /// <summary>No sight, but near: the direction LastMetres found, or NoDirection.</summary>
        public byte Near;
    }
}
