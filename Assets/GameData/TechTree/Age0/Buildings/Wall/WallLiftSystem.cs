// WallLiftSystem.cs
// UP TO THE WALL-WALK AND DOWN AGAIN (docs/Design/Age_1_Alanthor.md § The
// wall-walk). The way up a level 3 wall is a lift in a hub, a tower, an engine
// tower or a gate: who stands before its doors and has his way over the wall
// (FlowDesiredDir.Lift, written by FlowFollowSystem from the same flow field as
// every other step) walks in, is carried up inside the masonry and comes out on
// the walk; down the same way, and out of the door that lies nearest to where he
// is going. Where a stretch has fallen, its rubble is climbed instead.
//
// A ride is a LayerTraversalState like a portal's or a grappling hook's: while
// it lasts the integrator stands aside and this system owns the position. Up on
// the walk a unit is on the RAMPART LAYER (NavLayerIndex), which is what combat,
// the AI and the unit panel go by; how it walks there is NavDeckNodes' business.
//
// When a stretch falls under somebody's feet he comes down with it: nothing
// else ever takes a unit off a walk.

using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core.Multiplayer;

namespace TheWaningBorder.Navigation
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(SteeringSystem))]
    [UpdateBefore(typeof(UnitIntegratorSystem))]
    public partial class WallLiftSystem : SystemBase
    {
        // LayerTraversalState.PortalId: no portal (LayerTransitionSystem leaves those alone), -1 is a hook's.
        public const int Lift = -2, Rubble = -3, Fall = -4;

        // Seconds. Engine-side motion, like LayerTransitionSystem's.
        private const float LiftTime = 1.8f, RubbleTime = 1.4f, FallTime = 0.55f;

        private EntityQuery _riders, _riding, _aloft;
        private NativeList<Entity> _found;
        private int _walks = -1;

        protected override void OnCreate()
        {
            _riders = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<UnitTag, LocalTransform, FlowDesiredDir, DesiredDestination>()
                .WithNone<LayerTraversalState, EmplacedEngineTag, DeathAnimationState>()
                .Build(this);
            _riding = new EntityQueryBuilder(Allocator.Temp)
                .WithAllRW<LayerTraversalState>()
                .WithAll<LocalTransform>()
                .Build(this);
            _aloft = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<UnitTag, NavLayerIndex, LocalTransform>()
                .WithNone<LayerTraversalState, EmplacedEngineTag>()
                .Build(this);
            _found = new NativeList<Entity>(16, Allocator.Persistent);
        }

        protected override void OnDestroy()
        {
            if (_found.IsCreated) _found.Dispose();
        }

        protected override void OnUpdate()
        {
            bool any = WallWalks.Any;
            if (!_riding.IsEmptyIgnoreFilter) { CompleteDependency(); Carry(SystemAPI.Time.DeltaTime); }
            if (_walks != WallWalks.Version)
            {
                _walks = WallWalks.Version;
                CompleteDependency();
                Drop();
            }
            if (!any || _riders.IsEmptyIgnoreFilter) return;

            CompleteDependency();
            _found.Clear();
            new FindJob { Found = _found }.Run(_riders);
            if (_found.Length == 0) return;
            _found.Sort(new InOrder { Em = EntityManager });
            var decks = NavDeckField.View(SystemAPI.GetSingleton<NavGridSingleton>());
            for (int i = 0; i < _found.Length; i++) GetIn(in decks, _found[i]);
        }

        [BurstCompile]
        private partial struct FindJob : IJobEntity
        {
            public NativeList<Entity> Found;

            private void Execute(Entity e, in FlowDesiredDir flow, in DesiredDestination goal)
            {
                if (flow.Lift != 0 && goal.Has != 0) Found.Add(e);
            }
        }

        /// <summary>The same order on every peer.</summary>
        private struct InOrder : System.Collections.Generic.IComparer<Entity>
        {
            public EntityManager Em;
            private int Key(Entity e) => Em.HasComponent<NetworkedEntity>(e) ? Em.GetComponentData<NetworkedEntity>(e).NetworkId : e.Index;
            public int Compare(Entity a, Entity b)
            {
                int c = Key(a).CompareTo(Key(b));
                return c != 0 ? c : a.Index.CompareTo(b.Index);
            }
        }

        // ── In ─────────────────────────────────────────────────────────

        private void GetIn(in NavDeckNodes decks, Entity e)
        {
            var em = EntityManager;
            var flow = em.GetComponentData<FlowDesiredDir>(e);
            int number = flow.Lift - 1;
            if (number >= decks.LiftCount) return;
            var lift = decks.Lifts[number];
            if (lift.DoorCount == 0 || lift.PlateCount == 0) return;

            float3 from = em.GetComponentData<LocalTransform>(e).Position;
            bool up = flow.Ride == NavLiftRide.Up;
            // Whoever comes up with others does not come out on top of them.
            int place = em.HasComponent<NetworkedEntity>(e) ? math.abs(em.GetComponentData<NetworkedEntity>(e).NetworkId) : e.Index;
            int cell = up
                ? decks.LiftCells[lift.Plates + place % lift.PlateCount]
                : decks.LiftCells[lift.Doors + math.min(flow.Ride - NavLiftRide.Down, lift.DoorCount - 1)];
            float2 to = decks.Origin + (new float2(cell % decks.Width, cell / decks.Width) + 0.5f) * decks.CellSize;
            var ground = NavSurfaceField.GetSurface();
            float y = ground.GroundHeight(to.x, to.y, from.y);
            if (up && !ground.TryGetDeckHeight(to.x, to.y, out y)) return;

            em.AddComponentData(e, new LayerTraversalState
            {
                InProgress = 1,
                PortalId = lift.Climbed != 0 ? Rubble : Lift,
                FromLayer = up ? NavLayerIndex.LayerGround : NavLayerIndex.LayerRampart,
                ToLayer = up ? NavLayerIndex.LayerRampart : NavLayerIndex.LayerGround,
                Progress = 0f,
                StartPos = from,
                EndPos = new float3(to.x, y, to.y),
            });
        }

        // ── On the way ─────────────────────────────────────────────────

        private void Carry(float dt)
        {
            var em = EntityManager;
            using var all = _riding.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < all.Length; i++)
            {
                var e = all[i];
                var ride = em.GetComponentData<LayerTraversalState>(e);
                if (ride.PortalId > Lift || ride.PortalId < Fall) continue;      // somebody else's
                float time = ride.PortalId == Lift ? LiftTime : ride.PortalId == Rubble ? RubbleTime : FallTime;
                ride.Progress = math.min(1f, ride.Progress + dt / time);
                if (ride.Progress >= 0.5f) OnLayer(em, e, ride.ToLayer);
                var xf = em.GetComponentData<LocalTransform>(e);
                xf.Position = At(in ride);
                if (ride.PortalId != Fall)
                {
                    float2 way = ride.EndPos.xz - ride.StartPos.xz;
                    if (math.lengthsq(way) > 0.01f) xf.Rotation = quaternion.RotateY(math.atan2(way.x, way.y));
                }
                em.SetComponentData(e, xf);
                if (ride.Progress < 1f) { em.SetComponentData(e, ride); continue; }
                em.RemoveComponent<LayerTraversalState>(e);
                // The wall fell while he was in it.
                if (ride.ToLayer == NavLayerIndex.LayerRampart && !WallWalks.TryGetHeight(xf.Position.x, xf.Position.z, out _)) Down(em, e);
            }
        }

        private static void OnLayer(EntityManager em, Entity e, byte layer)
        {
            if (!em.HasComponent<NavLayerIndex>(e)) em.AddComponentData(e, new NavLayerIndex { Layer = layer });
            else if (em.GetComponentData<NavLayerIndex>(e).Layer != layer) em.SetComponentData(e, new NavLayerIndex { Layer = layer });
        }

        /// <summary>Into the wall on the ground, straight up inside it, out on the walk; the other way round on the way down.</summary>
        private static float3 At(in LayerTraversalState ride)
        {
            float t = ride.Progress;
            float3 a = ride.StartPos, b = ride.EndPos;
            if (ride.PortalId == Fall) return new float3(math.lerp(a.xz, b.xz, t).x, math.lerp(a.y, b.y, t * t), math.lerp(a.xz, b.xz, t).y);
            if (ride.PortalId == Rubble) return math.lerp(a, b, t);
            const float In = 0.36f;                          // the share of the way that is walked
            bool up = b.y > a.y;
            float walked = up ? math.saturate(t / In) : math.saturate((t - 1f + In) / In), lifted = up ? math.saturate((t - In) / (1f - In)) : math.saturate(t / (1f - In));
            lifted = lifted * lifted * (3f - 2f * lifted);
            return new float3(math.lerp(a.x, b.x, walked), math.lerp(a.y, b.y, lifted), math.lerp(a.z, b.z, walked));
        }

        // ── Down with the wall ─────────────────────────────────────────

        /// <summary>The walks have changed: who has none under his feet any more falls with what he stood on.</summary>
        private void Drop()
        {
            var em = EntityManager;
            using var all = _aloft.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < all.Length; i++)
            {
                if (em.GetComponentData<NavLayerIndex>(all[i]).Layer != NavLayerIndex.LayerRampart) continue;
                var p = em.GetComponentData<LocalTransform>(all[i]).Position;
                if (!WallWalks.TryGetHeight(p.x, p.z, out _)) Down(em, all[i]);
            }
        }

        private static void Down(EntityManager em, Entity e)
        {
            var p = em.GetComponentData<LocalTransform>(e).Position;
            NavGridQuery.SnapToWalkable(p, out var to, out bool ok);
            if (!ok) to = p;
            to.y = NavSurfaceField.GetSurface().GroundHeight(to.x, to.z, p.y);
            em.AddComponentData(e, new LayerTraversalState
            {
                InProgress = 1, PortalId = Fall, FromLayer = NavLayerIndex.LayerRampart, ToLayer = NavLayerIndex.LayerGround,
                Progress = 0f, StartPos = p, EndPos = to,
            });
            // Where he was told to stand is gone.
            if (TransientState.Active<GuardPoint>(em, e)) em.SetComponentData(e, new GuardPoint { Position = to, Has = 1 });
        }
    }
}
