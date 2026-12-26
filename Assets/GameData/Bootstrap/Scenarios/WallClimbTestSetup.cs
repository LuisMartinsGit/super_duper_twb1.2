// WallClimbTestSetup.cs
// The wall's three levels side by side, and troops on the walk of the third
// (docs/Design/Age_1_Alanthor.md § The stone wall).
//
// Blue, an Alanthor faction with its Hall and Workers, owns three walls of the
// same length, one behind the other: level 1 with a tower and a gate, level 2
// with a ballista mount besides, level 3 with a cannon mount too, a corner and
// a branch. Their fittings are ordered the way a player orders them
// (WallUpgradeState, WallSegmentUpgradeState), so they go up piece by piece
// after the start.
//
// Two squads stand before the level 3 wall and are sent onto its walk at once,
// with the order a right-click on the wall gives (WallTopOrders ->
// CommandRouter.IssueLayeredMove): what follows is
//   * WallWalkSystem finds the walks and the lifts of the standing pieces and
//     NavDeckField puts them on the grid as deck nodes;
//   * the flow field leads each man to the nearest lift, WallLiftSystem carries
//     him up, and he walks the deck to his place like a man on a bridge.
// Right-click the ground to bring them down again.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Issuing;
using TheWaningBorder.Entities;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Bootstrap
{
    public static class WallClimbTestSetup
    {
        /// <summary>Side of the field, metres: three walls and room to walk round them.</summary>
        public const float FieldSize = 240f;

        private const float Half = 24f;         // half a wall's length: two stretches of eight modules
        private const float Apart = 34f;        // between two walls
        private const float FittingTime = 6f;   // seconds till a fitting stands

        private const int SquadSize = 8;
        private const float UnitSpacing = 1.6f;

        public static void SpawnScenarioEntities(EntityManager em)
        {
            // The levels are a faction's fact (WallTiers.LevelFor), so the
            // walls are laid one after the other, the highest first, and
            // whatever stands by then is raised.
            Entity top = Lay(em, Apart, WallTiers.Shielded);
            Lay(em, 0f, WallTiers.Battlemented);
            Lay(em, -Apart, WallTiers.Stone);

            var walk = new List<Entity>();
            Squad(em, "Swordsman", new float3(-8f, 0f, Apart - 16f), walk);
            Squad(em, "Archer", new float3(8f, 0f, Apart - 16f), walk);
            // (On its first tick the wall carries no walk yet.)
            var go = new UnityEngine.GameObject("WallClimbTest");
            go.AddComponent<WallClimbTestDriver>().Begin(top, walk);
        }

        /// <summary>One wall along x: three hubs, a gate in the one half, towers and mounts in the other. Returns its middle hub.</summary>
        private static Entity Lay(EntityManager em, float z, byte level)
        {
            Entity a = Hub(em, -Half, z), b = Hub(em, 0f, z), c = Hub(em, Half, z);
            var left = AlanthorWall.CreateSegment(em, a, b, Faction.Blue);
            var right = AlanthorWall.CreateSegment(em, b, c, Faction.Blue);
            Entity corner = Entity.Null, branch = Entity.Null;
            if (level >= WallTiers.Shielded)
            {
                corner = AlanthorWall.CreateSegment(em, c, Hub(em, Half, z + Half), Faction.Blue);
                branch = AlanthorWall.CreateSegment(em, b, Hub(em, -Half * 0.7f, z + Half * 0.7f), Faction.Blue);
            }
            if (level > WallTiers.Stone) AlanthorWall.PromoteFactionWalls(em, Faction.Blue, level);

            em.AddComponentData(left, new WallSegmentUpgradeState
            { UpgradeType = 2, FocusInstance = Cell(em, left, 4), Total = FittingTime, Remaining = FittingTime });
            Fit(em, Cell(em, right, 1), 1);
            if (WallTiers.AllowsBallista(level)) Fit(em, Cell(em, right, 4), 4);
            if (WallTiers.AllowsTrebuchet(level)) Fit(em, Cell(em, right, 6), 5);
            if (corner != Entity.Null) Fit(em, Cell(em, corner, 4), 1);
            return b;
        }

        private static Entity Hub(EntityManager em, float x, float z)
            => AlanthorWall.CreateHub(em, TerrainUtility.SnapToTerrain(new float3(x, 0f, z)), Faction.Blue);

        private static Entity Cell(EntityManager em, Entity segment, int i)
        {
            var cells = em.GetBuffer<WallInstanceRef>(segment);
            return cells[math.min(i, cells.Length - 1)].Instance;
        }

        private static void Fit(EntityManager em, Entity cell, byte type)
        {
            if (!em.HasComponent<WallUpgradeState>(cell))
                em.AddComponentData(cell, new WallUpgradeState { UpgradeType = type, Duration = FittingTime, Remaining = FittingTime });
        }

        private static void Squad(EntityManager em, string unit, float3 at, List<Entity> into)
        {
            for (int i = 0; i < SquadSize; i++)
            {
                var p = at + new float3((i % 4 - 1.5f) * UnitSpacing, 0f, (i / 4) * -UnitSpacing);
                var u = UnitFactory.Create(em, unit, TerrainUtility.SnapToTerrain(p), Faction.Blue);
                if (u != Entity.Null) into.Add(u);
            }
        }
    }

    /// <summary>Sends the squads up as soon as there is a wall-walk to send them to.</summary>
    public sealed class WallClimbTestDriver : UnityEngine.MonoBehaviour
    {
        private Entity _hub;
        private List<Entity> _men;

        public void Begin(Entity hub, List<Entity> men) { _hub = hub; _men = men; }

        private void Update()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || _men == null) return;
            var em = world.EntityManager;
            if (!em.Exists(_hub)) { Destroy(gameObject); return; }
            float3 at = em.GetComponentData<LocalTransform>(_hub).Position;
            if (!TheWaningBorder.Navigation.WallWalks.TryGetHeight(at.x, at.z, out at.y)) return;
            _men.RemoveAll(e => !em.Exists(e));
            WallTopOrders.IssueWallTopMove(em, _men, at, 1.6f, CommandSource.LocalPlayer);
            Destroy(gameObject);
        }
    }
}
