// WallWalkSystem.cs
// Which wall-walks there are (docs/Design/Age_1_Alanthor.md § The wall-walk):
// every finished piece of a level 3 wall carries one, its hubs, towers, engine
// towers and gates have lifts up to it, and where a stretch has fallen the
// rubble leads up to what still stands on either side.
//
// Looked over every tick, in Burst, by a sum over the walls that does not
// depend on their order; written down only when that sum has changed, and then
// put on the grid by GoalFlowFieldSystem (NavDeckField.MapWalls). It is put there
// again when the ground was stamped anew: a door opens onto free ground, and the
// gap of a breach is free only when what fell there has come to rest.
//
// It also makes room when a wall grows: a level-up lays its foot wider, and who
// stood right beside it steps back.

using TheWaningBorder.Entities;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Navigation
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BuildingCostStampSystem))]
    [UpdateBefore(typeof(GoalFlowFieldSystem))]
    public partial class WallWalkSystem : SystemBase
    {
        private EntityQuery _standing, _segments, _units;
        private NativeReference<ulong> _sum;
        private NativeList<WallWalkPiece> _pieces;
        private NativeList<WallWalkWay> _ways;
        private ulong _known;
        private int _stamps, _epoch = int.MinValue;

        private static bool s_grown;

        /// <summary>Walls take more ground from the next stamp on (a level-up): who stands there makes room.</summary>
        public static void MakeRoom()
        {
            s_grown = true;
            CostFieldStampSystem.RequestRestamp();
        }

        protected override void OnCreate()
        {
            RequireForUpdate<NavCostField>();
            RequireForUpdate<NavGridSingleton>();
            _standing = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<WallTag, WallTier, LocalTransform, FactionTag, PresentationId, Health>()
                .WithNone<PalisadeTag, WallSegmentTag, UnderConstruction, BuildingCollapseState>()
                .Build(this);
            _segments = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<WallSegmentTag, WallTier, WallConnection, WallInstanceRef>()
                .WithNone<PalisadeTag>()
                .Build(this);
            _units = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<UnitTag, LocalTransform>()
                .WithNone<LayerTraversalState, EmplacedEngineTag, FlyingTag>()
                .Build(this);
            _sum = new NativeReference<ulong>(Allocator.Persistent);
            _pieces = new NativeList<WallWalkPiece>(64, Allocator.Persistent);
            _ways = new NativeList<WallWalkWay>(64, Allocator.Persistent);
        }

        protected override void OnDestroy()
        {
            if (_sum.IsCreated) _sum.Dispose();
            if (_pieces.IsCreated) _pieces.Dispose();
            if (_ways.IsCreated) _ways.Dispose();
        }

        protected override void OnUpdate()
        {
            if (_epoch != SimCadence.Epoch)
            {
                _epoch = SimCadence.Epoch;
                _known = 0;
                s_grown = false;
                EntityManager.CompleteAllTrackedJobs();
                NavDeckField.Readers.Complete();
                WallWalks.Forget();
            }
            if (s_grown) { s_grown = false; StepBack(); }

            _sum.Value = 0;
            if (!_standing.IsEmptyIgnoreFilter)
            {
                CompleteDependency();
                new SumJob { Sum = _sum }.Run(_standing);
            }
            bool others = _sum.Value != _known, ground = _known != 0 && _stamps != CostFieldStampSystem.Stamps;
            if (!others && !ground) return;
            _known = _sum.Value;
            _stamps = CostFieldStampSystem.Stamps;
            if (others) Gather();
            WallWalks.Want(_pieces, _ways);
        }

        /// <summary>One number for all the walls that carry a walk, whatever order they come in.</summary>
        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        private partial struct SumJob : IJobEntity
        {
            public NativeReference<ulong> Sum;

            private void Execute(in WallTier tier, in LocalTransform xf, in FactionTag faction, in PresentationId shown, in Health health)
            {
                if (!WallTiers.IsWalkable(tier.Level) || health.Value <= 0) return;
                unchecked
                {
                    const ulong P = 1099511628211UL;
                    uint3 at = math.asuint(xf.Position);
                    ulong h = 1469598103934665603UL;
                    h = (h ^ at.x) * P;
                    h = (h ^ at.y) * P;
                    h = (h ^ at.z) * P;
                    h = (h ^ (uint)faction.Value) * P;
                    h = (h ^ (uint)shown.Id) * P;      // a cell that became a tower or a gate
                    Sum.Value += h;
                }
            }
        }

        // ── What they carry ────────────────────────────────────────────

        private NavSurface _ground;

        private float Up(float2 at) => _ground.GroundHeight(at.x, at.y, 0f) + AlanthorWall.DeckHeight;

        private static float2 WayOf(in LocalTransform xf)
            => math.normalizesafe(math.mul(xf.Rotation, new float3(0f, 0f, 1f)).xz, new float2(0f, 1f));

        private void Gather()
        {
            var em = EntityManager;
            _ground = NavSurfaceField.GetSurface();
            _pieces.Clear();
            _ways.Clear();
            using var all = _standing.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < all.Length; i++) if (Carries(em, all[i])) Piece(em, all[i]);
            using var segments = _segments.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < segments.Length; i++)
                if (WallTiers.IsWalkable(em.GetComponentData<WallTier>(segments[i]).Level)) Breaches(em, segments[i]);
            // Chunks lie in another order on every peer.
            _pieces.Sort(new PieceOrder());
            _ways.Sort(new WayOrder());
        }

        /// <summary>Does this piece of a wall carry a walk now?</summary>
        private static bool Carries(EntityManager em, Entity e)
            => em.Exists(e) && em.HasComponent<WallTier>(e) && WallTiers.IsWalkable(em.GetComponentData<WallTier>(e).Level)
               && em.GetComponentData<Health>(e).Value > 0 && !em.HasComponent<UnderConstruction>(e) && !em.HasComponent<BuildingCollapseState>(e)
               && (int)em.GetComponentData<FactionTag>(e).Value <= 7;

        private static float HalfLongOf(EntityManager em, Entity e)
            => em.HasComponent<WallHubTag>(e) ? AlanthorWall.HubDeckRadius
             : em.HasComponent<WallGateSpan>(e) ? em.GetComponentData<WallGateSpan>(e).Metres * 0.5f
             : AlanthorWall.InstanceSpacing * 0.5f;

        private void Piece(EntityManager em, Entity e)
        {
            var xf = em.GetComponentData<LocalTransform>(e);
            byte owner = (byte)em.GetComponentData<FactionTag>(e).Value, level = em.GetComponentData<WallTier>(e).Level;
            float2 at = xf.Position.xz, along = WayOf(in xf);
            bool hub = em.HasComponent<WallHubTag>(e), gate = em.HasComponent<WallGateTag>(e);
            bool tower = em.HasComponent<WallTowerTag>(e) || em.HasComponent<EmplacementTag>(e);
            float half = HalfLongOf(em, e);
            if (hub) along = new float2(0f, 1f);
            var p = new WallWalkPiece { At = at, Along = along, HalfLong = half, HalfWide = hub ? 0f : AlanthorWall.DeckHalfWidth, Owner = owner };
            // A tower stands level; a stretch of curtain goes up and down with the ground (PaintedWallRun).
            if (hub || gate || tower) p.Y0 = p.Y1 = Up(at);
            else { p.Y0 = Up(at - along * half); p.Y1 = Up(at + along * half); }
            _pieces.Add(p);

            var way = new WallWalkWay { Up = at, Along = along, Across = WallShape.HalfClosed(level), Owner = owner };
            if (hub) { way.Across = way.Ends = WallShape.HubHalfClosed(level); _ways.Add(way); }
            else if (tower) _ways.Add(way);
            else if (gate && half > 3f)
            {
                // One in either flank tower.
                float off = math.min(3.7f, half - 0.8f);
                way.Up = at - along * off;
                _ways.Add(way);
                way.Up = at + along * off;
                _ways.Add(way);
            }
        }

        /// <summary>A dead cell between living ones: up its rubble goes whoever likes, to either side.</summary>
        private void Breaches(EntityManager em, Entity segment)
        {
            var cells = em.GetBuffer<WallInstanceRef>(segment, true);
            var ends = em.GetComponentData<WallConnection>(segment);
            for (int i = 0; i < cells.Length; i++)
            {
                if (Stands(em, cells[i].Instance) || InGate(em, in cells, i)) continue;
                float2 gap = cells[i].Position.xz;
                Rubble(em, gap, i > 0 ? cells[i - 1].Instance : ends.HubA);
                Rubble(em, gap, i < cells.Length - 1 ? cells[i + 1].Instance : ends.HubB);
            }
        }

        private static bool Stands(EntityManager em, Entity cell)
            => cell != Entity.Null && em.Exists(cell) && !em.HasComponent<BuildingCollapseState>(cell)
               && em.HasComponent<Health>(cell) && em.GetComponentData<Health>(cell).Value > 0;

        /// <summary>The cells beside a gate went into it (AlanthorWall.MakeGate): no breach.</summary>
        private static bool InGate(EntityManager em, in DynamicBuffer<WallInstanceRef> cells, int i)
        {
            for (int j = 0; j < cells.Length; j++)
            {
                var g = cells[j].Instance;
                if (j == i || !Stands(em, g) || !em.HasComponent<WallGateSpan>(g)) continue;
                float half = em.GetComponentData<WallGateSpan>(g).Metres * 0.5f;
                if (math.distancesq(cells[j].Position.xz, cells[i].Position.xz) < half * half) return true;
            }
            return false;
        }

        private void Rubble(EntityManager em, float2 gap, Entity beside)
        {
            if (beside == Entity.Null || !Carries(em, beside)) return;
            float2 at = em.GetComponentData<LocalTransform>(beside).Position.xz, way = math.normalizesafe(gap - at);
            if (math.lengthsq(way) < 0.5f) return;
            _ways.Add(new WallWalkWay
            {
                Up = at + way * (HalfLongOf(em, beside) - 0.6f), Along = way, Down = gap,
                Gap = AlanthorWall.InstanceSpacing * 0.5f, Owner = NavLift.Anyone,
            });
        }

        private struct PieceOrder : System.Collections.Generic.IComparer<WallWalkPiece>
        {
            public int Compare(WallWalkPiece a, WallWalkPiece b)
            {
                int c = a.At.x.CompareTo(b.At.x);
                if (c == 0) c = a.At.y.CompareTo(b.At.y);
                if (c == 0) c = a.HalfWide.CompareTo(b.HalfWide);
                if (c == 0) c = a.HalfLong.CompareTo(b.HalfLong);
                return c != 0 ? c : a.Owner.CompareTo(b.Owner);
            }
        }

        private struct WayOrder : System.Collections.Generic.IComparer<WallWalkWay>
        {
            public int Compare(WallWalkWay a, WallWalkWay b)
            {
                int c = a.Up.x.CompareTo(b.Up.x);
                if (c == 0) c = a.Up.y.CompareTo(b.Up.y);
                if (c == 0) c = a.Gap.CompareTo(b.Gap);
                if (c == 0) c = a.Down.x.CompareTo(b.Down.x);
                if (c == 0) c = a.Down.y.CompareTo(b.Down.y);
                return c != 0 ? c : a.Owner.CompareTo(b.Owner);
            }
        }

        // ── Room for a wall that has grown ─────────────────────────────

        private void StepBack()
        {
            CompleteDependency();
            var em = EntityManager;
            using var units = _units.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < units.Length; i++)
            {
                var e = units[i];
                var xf = em.GetComponentData<LocalTransform>(e);
                if (em.HasComponent<NavLayerIndex>(e) && em.GetComponentData<NavLayerIndex>(e).Layer == NavLayerIndex.LayerRampart) continue;
                if (!NavGridQuery.WallAt(xf.Position)) continue;
                NavGridQuery.SnapToWalkable(xf.Position, out var free, out bool ok);
                if (!ok) continue;
                free.y = NavSurfaceField.GetSurface().SurfaceHeight(free.x, free.z, xf.Position.y);
                xf.Position = free;
                em.SetComponentData(e, xf);
            }
        }
    }
}
