// ReplayCheck.Marches.cs
// Do marches get anywhere? Three orders of the Replay Check (ReplayCheck.cs), for the matches after them
// (and all but "march" for the replays):
//         marches <every s>      the curse's formations and who of it walks alone, and whether there is a
//                                path for them (Temp/replay-check/marches.txt)
//         march <c>,<v>,<g> <x> <z> <to x> <to z> <at s> [every s]
//                                makes so many Crystallings, Veilstingers and Godsplinters at one place and
//                                sends them to another at that time, as the curse sends a wave; and again
//                                every so many seconds, as it does a hunting party
//         closeups <after s> [m] whoever, on any side, has somewhere to go and nobody to fight and stands
//                                there for so long, or only shuffles about within so many metres: what it
//                                knows, the ground and the paths around it, and then two seconds of what
//                                moves it (Temp/replay-check/closeups.txt)

using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Multiplayer;
using TheWaningBorder.Navigation;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.EditorTools
{
    public static partial class ReplayCheck
    {
        sealed class March
        {
            public int[] Of;
            public float2 From, To;
            public float At, Every;
            public List<Entity> Units;
        }

        static readonly ComponentType[] QT_Fields = { typeof(GoalFlowFieldCache) }, QT_Grid = { typeof(NavGridSingleton) }, QT_Cost = { typeof(NavCostField) }, QT_Dirs = { typeof(DirectionTableSingleton) },
            QT_Walkers = { typeof(CurseRising), typeof(DesiredDestination), typeof(LocalTransform), typeof(NetworkedEntity) },
            QT_Movers = { typeof(UnitTag), typeof(DesiredDestination), typeof(LocalTransform), typeof(NetworkedEntity) };
        static CachedEntityQuery QC_Fields, QC_Grid, QC_Cost, QC_Dirs, QC_Walkers, QC_Movers;

        static float _marches, _nextMarch, _closeUps, _within = 0.7f, _nextLook;
        static readonly List<March> _sent = new List<March>();

        // Who stands since when, and when it was last written about.
        static readonly Dictionary<int, (float2 At, float Since, float Told)> _stands = new Dictionary<int, (float2, float, float)>();
        static Entity _watched;
        static int _watchedFrom, _watchedLast, _told;

        const int WatchTicks = 60, MostCloseUps = 60;

        static void March_(string[] p)
        {
            var of = p[1].Split(',');
            _sent.Add(new March
            {
                Of = new[] { (int)F(of[0]), of.Length > 1 ? (int)F(of[1]) : 0, of.Length > 2 ? (int)F(of[2]) : 0 },
                From = new float2(F(p[2]), F(p[3])), To = new float2(F(p[4]), F(p[5])), At = F(p[6]), Every = p.Length > 7 ? F(p[7]) : 0f,
            });
        }

        static void MarchesBegin()
        {
            _nextMarch = _nextLook = 0f;
            _stands.Clear();
            _watched = Entity.Null;
        }

        /// <summary>Slowly enough to see every tick, while somebody is watched.</summary>
        static float Speed(float speed) => _watched != Entity.Null ? 1f : speed;

        static void WatchMarches(bool send = true)
        {
            // The replay of a loaded game takes its world down and puts the saved one up, in the middle of it.
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) { MarchesBegin(); return; }
            var em = world.EntityManager;
            float now = SimClock.Now;
            if (send) foreach (var m in _sent) if (now >= m.At) Send(em, m, now);
            if (_marches > 0f && now >= _nextMarch)
            {
                _nextMarch = now + _marches;
                File.AppendAllText(Dir + "/marches.txt", Marches());
            }
            if (_closeUps > 0f) LookCloser(em, now);
        }

        static void Send(EntityManager em, March m, float now)
        {
            em.CompleteAllTrackedJobs();
            if (m.Units == null)
            {
                m.Units = new List<Entity>();
                for (int kind = 0, n = 0; kind < 3; kind++)
                    for (int i = 0; i < m.Of[kind]; i++, n++)
                    {
                        float x = m.From.x + math.cos(n * 2.4f) * 1.2f * math.sqrt(n), z = m.From.y + math.sin(n * 2.4f) * 1.2f * math.sqrt(n);
                        var at = new float3(x, TerrainUtility.GetHeight(x, z), z);
                        m.Units.Add(kind == 0 ? Entities.Crystalling.Create(em, at, Faction.Border) : kind == 1 ? Entities.Veilstinger.Create(em, at, Faction.Border) : Entities.Godsplinter.Create(em, at, Faction.Border));
                    }
                m.At = now + 3f;   // out of the ground first
                return;
            }
            m.Units.RemoveAll(e => !em.Exists(e));
            m.At = m.Every > 0f ? now + m.Every : float.MaxValue;
            FormationMoveCommandHelper.Execute(em, m.Units, new float3(m.To.x, TerrainUtility.GetHeight(m.To.x, m.To.y), m.To.y), FormationShape.Box, attackMove: true);
        }

        static string Kind(EntityManager em, Entity e) => em.HasComponent<CrystallingLinks>(e) ? "C" : em.HasComponent<VeilstingerLink>(e) ? "V" : em.HasComponent<GodsplinterState>(e) ? "G" : "?";

        static GoalFlowKey Key(in NavGridSingleton grid, float3 goal, int faction)
        {
            int quant = GoalFlowQuant.CellsPerBucket(grid.CellSize);
            return new GoalFlowKey { GoalCell = new int2((int)((goal.x - grid.Origin.x) / grid.CellSize) / quant, (int)((goal.z - grid.Origin.z) / grid.CellSize) / quant), FactionIdx = (byte)(faction > 7 ? 0xFF : faction) };
        }

        /// <summary>The path there, one's own or a neighbour's; -1 if there is none, and what there is in words.</summary>
        static int Route(in GoalFlowFieldCache paths, in GoalFlowKey key, out string words)
        {
            words = $"[{key.GoalCell.x},{key.GoalCell.y}] ";
            if (!paths.SlotIndex.TryGetValue(key, out int slot))
            {
                if (!paths.Alias.TryGetValue(key, out var near) || near.Variant == GoalFlowQuant.NoAliasVariant || !paths.SlotIndex.TryGetValue(near, out slot)) { words += "NO PATH"; return -1; }
                words += "a neighbour's ";
            }
            words += paths.Slots[slot].Valid == 1 ? paths.Slots[slot].Capped != 0 ? "path, cut short" : "path" : "path being made";
            return paths.Slots[slot].Valid == 1 ? slot : -1;
        }

        static string Marches()
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var to = new StringBuilder($"--- {SimClock.Now:F1} s\n");
            var fields = QC_Fields.Get(em, QT_Fields);
            var grids = QC_Grid.Get(em, QT_Grid);
            if (fields.IsEmpty || grids.IsEmpty) return to.Append("no paths yet\n").ToString();
            em.CompleteAllTrackedJobs();
            var paths = fields.GetSingleton<GoalFlowFieldCache>();
            var grid = grids.GetSingleton<NavGridSingleton>();
            int held = 0, now = 0;
            for (int i = 0; i < paths.SlotCount; i++)
                if (paths.Slots[i].Valid != 0 && paths.SlotKeys[i].FactionIdx > 7) { held++; if (paths.TickCounter - paths.Slots[i].LastUsedTick <= 1) now++; }
            to.Append($"paths of the curse {held}, in use {now}\n");

            foreach (var m in _sent)
            {
                if (m.Units == null) continue;
                var left = new List<float>();
                foreach (var e in m.Units) if (em.Exists(e)) left.Add(math.distance(em.GetComponentData<LocalTransform>(e).Position.xz, m.To));
                left.Sort();
                if (left.Count > 0) to.Append($"sent from ({m.From.x:F0},{m.From.y:F0}): {left.Count} of {m.Of[0] + m.Of[1] + m.Of[2]}, still to go: the first {left[0]:F0} m, the middle one {left[left.Count / 2]:F0} m, the last {left[left.Count - 1]:F0} m\n");
            }

            using (var all = QC_Groups.Get(em, QT_Groups).ToEntityArray(Allocator.Temp))
                foreach (var e in all)
                {
                    var g = em.GetComponentData<FormationGroup>(e);
                    if (g.FactionIdx <= 7) continue;
                    var of = new SortedDictionary<string, int>();
                    int fighting = 0;
                    foreach (var m in em.GetBuffer<FormationMember>(e, true))
                    {
                        string kind = Kind(em, m.Unit);
                        of.TryGetValue(kind, out int n);
                        of[kind] = n + 1;
                        if (m.Engaged != 0) fighting++;
                    }
                    var text = new StringBuilder();
                    foreach (var (kind, n) in of) text.Append(kind).Append(n).Append(' ');
                    Route(in paths, Key(in grid, g.Destination, g.FactionIdx), out string words);
                    to.Append($"march of {text}at ({g.LeaderPos.x:F0},{g.LeaderPos.z:F0}) for ({g.Destination.x:F0},{g.Destination.z:F0}) state {g.State} stall {g.StallTicks} speed {g.GroupSpeed:F1} fighting {fighting}: {words}\n");
                }
            using (var all = QC_Walkers.Get(em, QT_Walkers).ToEntityArray(Allocator.Temp))
                foreach (var e in all)
                {
                    var d = em.GetComponentData<DesiredDestination>(e);
                    if (d.Has == 0 || InRank(em, e)) continue;
                    var at = em.GetComponentData<LocalTransform>(e).Position;
                    Route(in paths, Key(in grid, d.Position, 0xFF), out string words);
                    to.Append($"alone {Kind(em, e)} #{em.GetComponentData<NetworkedEntity>(e).NetworkId} at ({at.x:F0},{at.z:F0}) for ({d.Position.x:F0},{d.Position.z:F0}) {(After(em, e) ? "after somebody " : "")}{words}\n");
                }
            return to.ToString();
        }

        static bool InRank(EntityManager em, Entity e) => em.HasComponent<FormationMemberState>(e) && em.IsComponentEnabled<FormationMemberState>(e);
        static bool After(EntityManager em, Entity e) => em.HasComponent<Target>(e) && em.GetComponentData<Target>(e).Value != Entity.Null;

        // ─── Whoever does not get on ──────────────────────────────────────

        static void LookCloser(EntityManager em, float now)
        {
            if (_watched != Entity.Null)
            {
                int tick = LockstepManager.Instance != null ? LockstepManager.Instance.CurrentTick : 0;
                if (tick == _watchedLast) return;
                _watchedLast = tick;
                em.CompleteAllTrackedJobs();
                bool there = em.Exists(_watched) && em.HasComponent<DesiredDestination>(_watched);
                File.AppendAllText(Dir + "/closeups.txt", there ? Moves(em, _watched, tick) : "  gone\n");
                if (!there || tick - _watchedFrom >= WatchTicks) _watched = Entity.Null;
                return;
            }
            if (now < _nextLook) return;
            _nextLook = now + 0.5f;
            em.CompleteAllTrackedJobs();
            using var all = QC_Movers.Get(em, QT_Movers).ToEntityArray(Allocator.Temp);
            foreach (var e in all)
            {
                int id = em.GetComponentData<NetworkedEntity>(e).NetworkId;
                var d = em.GetComponentData<DesiredDestination>(e);
                float2 at = em.GetComponentData<LocalTransform>(e).Position.xz;
                bool known = _stands.TryGetValue(id, out var s);
                if (d.Has == 0 || After(em, e) || math.distance(at, d.Position.xz) < 3f || !known || math.distance(at, s.At) > _within) { _stands[id] = (at, now, s.Told); continue; }
                if (now - s.Since < _closeUps || s.Told > 0f && now - s.Told < 30f || _told >= MostCloseUps) continue;
                _stands[id] = (s.At, s.Since, now);
                _told++;
                File.AppendAllText(Dir + "/closeups.txt", CloseUp(em, e, id, now, now - s.Since));
                _watched = e;
                _watchedFrom = _watchedLast = LockstepManager.Instance != null ? LockstepManager.Instance.CurrentTick : 0;
                return;
            }
        }

        static readonly HashSet<string> Telling = new HashSet<string>
        {
            nameof(LocalTransform), nameof(DesiredDestination), nameof(Target), nameof(UserMoveOrder), nameof(AttackMoveTag), nameof(FormationMemberState), nameof(FormationSlotMemory),
            nameof(FormationSpeedOverride), nameof(MoveSpeed), nameof(StuckState), nameof(StuckTracker), nameof(GuardPoint), nameof(GuardSuppressed), nameof(NavLayerIndex),
            nameof(LayerTraversalState), nameof(CurseRising), nameof(Radius), "UnitEngagement", "ChaseAnchor", "SpellDebuff", "Stunned", "BuildCommand", "BuildOrder", "RepairOrder",
        };

        static string CloseUp(EntityManager em, Entity e, int id, float now, float stood)
        {
            var at = em.GetComponentData<LocalTransform>(e).Position;
            var d = em.GetComponentData<DesiredDestination>(e);
            int faction = em.HasComponent<FactionTag>(e) ? (int)em.GetComponentData<FactionTag>(e).Value : 0xFF;
            var to = new StringBuilder($"--- {now:F1} s: {Kind(em, e)} #{id} of {(Faction)faction} stands at ({at.x:F3},{at.z:F3}) since {stood:F0} s, for ({d.Position.x:F1},{d.Position.z:F1}), {(InRank(em, e) ? "in rank" : "alone")}\n");
            to.Append(Snap.Of(em, e, Telling));
            float3 goal = d.Position;
            if (InRank(em, e))
            {
                var m = em.GetComponentData<FormationMemberState>(e);
                if (m.HasFieldGoal != 0) goal = m.FieldGoal;
                if (em.Exists(m.Group) && em.HasComponent<FormationGroup>(m.Group))
                {
                    var g = em.GetComponentData<FormationGroup>(m.Group);
                    float3 right = new float3(g.Facing.z, 0f, -g.Facing.x), spot = g.LeaderPos + right * m.Slot.x + g.Facing * m.Slot.y;
                    to.Append($"  its spot ({spot.x:F1},{spot.z:F1}), the formation: ");
                    Snap.Put(g, typeof(FormationGroup), em, to);
                    to.Append('\n');
                }
            }

            var fields = QC_Fields.Get(em, QT_Fields);
            var grids = QC_Grid.Get(em, QT_Grid);
            var costs = QC_Cost.Get(em, QT_Cost);
            var tables = QC_Dirs.Get(em, QT_Dirs);
            if (fields.IsEmpty || grids.IsEmpty || costs.IsEmpty || tables.IsEmpty) return to.Append("  no paths yet\n").ToString();
            var paths = fields.GetSingleton<GoalFlowFieldCache>();
            var grid = grids.GetSingleton<NavGridSingleton>();
            var cost = costs.GetSingleton<NavCostField>();
            var table = tables.GetSingleton<DirectionTableSingleton>();
            int slot = Route(in paths, Key(in grid, goal, faction), out string words);
            to.Append($"  path {words}. The ground, north up; # closed, G a gate, T closed only to its feet, X the way ends before something built, o no way on, ? not looked at, or where the path leads:\n");
            var mask = PassabilityGrid.Instance;
            int cx = (int)math.floor((at.x - grid.Origin.x) / grid.CellSize), cz = (int)math.floor((at.z - grid.Origin.z) / grid.CellSize);
            for (int z = cz + 8; z >= cz - 8; z--)
            {
                to.Append($"  {grid.Origin.z + z * grid.CellSize,6:F0}  ");
                for (int x = cx - 10; x <= cx + 10; x++)
                {
                    char c = ' ';
                    if (x >= 0 && z >= 0 && x < grid.Width && z < grid.Height)
                    {
                        int cell = z * grid.Width + x;
                        var middle = new float3(grid.Origin.x + (x + 0.5f) * grid.CellSize, 0f, grid.Origin.z + (z + 0.5f) * grid.CellSize);
                        byte way = slot < 0 ? NavFlowConstants.NotCovered : paths.DirPool[paths.Slots[slot].DirOffset + cell];
                        c = cost.Cost[cell] == NavCostField.CostImpassable ? '#' : cost.Cost[cell] == NavCostField.CostConditional ? 'G'
                            : mask != null && mask.GetCell(mask.WorldToCell(middle)) == PassabilityGrid.TerrainBlocked ? 'T'
                            : way == NavFlowConstants.NoDirection ? 'o' : way == NavFlowConstants.WayEnds ? 'X' : way == NavFlowConstants.NotCovered ? '?' : Arrow(table.Table.Value.Dirs[way]);
                    }
                    to.Append(x == cx && z == cz ? '[' : x == cx + 1 && z == cz ? ']' : ' ').Append(c);
                }
                to.Append('\n');
            }
            to.Append($"          from x {grid.Origin.x + (cx - 10) * grid.CellSize:F0} on, {grid.CellSize:F1} m a sign\n");
            return to.ToString();
        }

        static char Arrow(float2 v) => "→↗↑↖←↙↓↘"[((int)math.round(math.atan2(v.y, v.x) / (math.PI / 4f)) + 8) % 8];

        static bool WayEnds(EntityManager em, Entity e)
            => em.HasComponent<FlowDesiredDir>(e) && em.IsComponentEnabled<FlowDesiredDir>(e) && em.GetComponentData<FlowDesiredDir>(e).Ends != 0;

        static string Moves(EntityManager em, Entity e, int tick)
        {
            string Way<T>(System.Func<T, (float3 V, bool Has)> of) where T : unmanaged, IComponentData, IEnableableComponent
            {
                if (!em.HasComponent<T>(e) || !em.IsComponentEnabled<T>(e)) return "off";
                var (v, has) = of(em.GetComponentData<T>(e));
                return !has ? "none" : math.lengthsq(v) < 1e-8f ? "0" : $"{math.degrees(math.atan2(v.z, v.x)):F1}";
            }
            var p = em.GetComponentData<LocalTransform>(e).Position;
            var d = em.GetComponentData<DesiredDestination>(e);
            var stuck = em.HasComponent<StuckState>(e) ? em.GetComponentData<StuckState>(e) : default;
            string on = em.HasComponent<FormationSpeedOverride>(e) && em.IsComponentEnabled<FormationSpeedOverride>(e) ? $"{em.GetComponentData<FormationSpeedOverride>(e).Value:F2}" : "own";
            return $"  {tick}: {p.x:F3} {p.z:F3} {(InRank(em, e) ? "in rank" : "alone")}{(d.Has == 0 ? ", nowhere to go" : "")}{(After(em, e) ? ", after somebody" : "")}, for {d.Position.x:F1} {d.Position.z:F1}, path {(WayEnds(em, e) ? "ends here" : Way<FlowDesiredDir>(x => (x.Value, x.HasValue != 0)))}, steered {Way<SteeringDesiredDir>(x => (x.Value, x.HasValue != 0))}, smoothed {Way<SmoothedDirection>(x => (x.Value, true))}, blocked {stuck.Counter} last {stuck.LastAttempt}, speed {on}\n";
        }
    }
}
