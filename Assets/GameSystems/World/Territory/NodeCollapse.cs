// NodeCollapse.cs
// A SPENT NODE COLLAPSES (docs/Design/Territory_Claims.md § 11.3, 2026-10-18;
// restored by decision 56, 2026-11-11, with the reserves doubled).
//
// Every resource node holds a finite reserve; TerritoryIncomeSystem draws each
// unit a slot pays from it, at the slot's full rate. On the tick a node's
// reserve reaches zero it is removed from the map, and every building working
// it collapses with it:
//
//   * a supply node      -> the Gatherer's Hut on it (Guild / Work Camp /
//                           Trading Post) stays standing (2026-10-19), marked
//                           DepletedHutTag — it works no node any more, but
//                           keeps its level and hosts its research
//   * an iron node       -> the Mine on it stays standing (decision 59,
//                           2026-11-15), marked DepletedMine — it works no
//                           node and pays a quarter of its old rate
//   * a veilstone outcrop-> the Veilstone Mine or Runai Sanctuary on it
//
// "On it" is the income rule's own: within TerritoryIncomeSystem's
// MineToNodeRange, and this node is the building's NEAREST node of that kind.
// Collapse is destruction — Health -> 0, DeathSystem destroys, no refund. The
// node's obstacle cell is unblocked and its entity destroyed (the
// presentation layer drops views of entities that no longer exist).
//
// There is no grace window and no node held by trade (decision 56): the
// Trading Outpost stays retired (decision 55 b).
//
// Lockstep: called from the income tick (SimCadence clock), walking queries
// in chunk order, reading replicated reserves only — every peer collapses the
// same nodes on the same tick.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.World.Regions;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.World
{
    public static class NodeCollapse
    {
        /// <summary>The income rule's "built on it" range (TerritoryIncomeSystem
        /// MineToNodeRange): an extractor this close to a node works it.</summary>
        private const float WorkRange = 12f;

        private const int KindSupply = 0, KindIron = 1, KindVeilstone = 2;

        /// <summary>Buildings collapsed so far (any owner), for the log line.</summary>
        private static int _killed;
        /// <summary>Huts and Mines marked depleted so far (any owner), for the log line.</summary>
        private static int _depleted;

        /// <summary>Iron nodes whose holder has been told they are running
        /// low (presentation only; cleared each match).</summary>
        private static readonly System.Collections.Generic.HashSet<Entity> _warnedLow =
            new System.Collections.Generic.HashSet<Entity>();
        private static int _warnEpoch = -1;

        private static string KindName(int kind)
            => kind == KindSupply ? "supply" : kind == KindIron ? "iron" : "veilstone";

        static readonly ComponentType[][] QT_Nodes =
        {
            new[] { ComponentType.ReadOnly<SupplyNodeTag>(), ComponentType.ReadOnly<NodeReserve>(), ComponentType.ReadOnly<LocalTransform>() },
            new[] { ComponentType.ReadOnly<IronMineTag>(), ComponentType.ReadOnly<NodeReserve>(), ComponentType.ReadOnly<LocalTransform>() },
            new[] { ComponentType.ReadOnly<VeilstoneOutcroppingTag>(), ComponentType.ReadOnly<NodeReserve>(), ComponentType.ReadOnly<LocalTransform>() },
        };
        static readonly CachedEntityQuery[] QC_Nodes = new CachedEntityQuery[3];

        static readonly ComponentType[] QT_Huts = { ComponentType.ReadOnly<GathererHutTag>(), ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.Exclude<RaiderCampTag>() };
        static readonly ComponentType[] QT_Mines = { ComponentType.ReadOnly<MineTag>(), ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>() };
        static readonly ComponentType[] QT_VeilMines = { ComponentType.ReadOnly<VeilstoneMineTag>(), ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>() };
        static readonly ComponentType[] QT_Sanctuaries = { ComponentType.ReadOnly<RunaiSanctuaryTag>(), ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>() };
        static CachedEntityQuery QC_Huts, QC_Mines, QC_VeilMines, QC_Sanctuaries;

        /// <summary>Collapse every node whose reserve is spent, with what works it.</summary>
        public static void CollapseSpent(EntityManager em)
        {
            WarnLowIron(em);
            for (int kind = 0; kind < 3; kind++)
            {
                var q = QC_Nodes[kind].Get(em, QT_Nodes[kind]);
                if (q.IsEmptyIgnoreFilter) continue;
                using var ents = q.ToEntityArray(Allocator.Temp);
                using var res = q.ToComponentDataArray<NodeReserve>(Allocator.Temp);
                using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                // spent nodes of this kind, collected first: the structural
                // changes come after the scan
                var spent = new NativeList<int>(Allocator.Temp);
                for (int i = 0; i < ents.Length; i++)
                    if (res[i].Initial > 0f && res[i].Remaining <= 0f) spent.Add(i);
                for (int s = 0; s < spent.Length; s++)
                {
                    int i = spent[s];
                    float3 p = xfs[i].Position;
                    int before = _killed, beforeDepleted = _depleted;
                    int collapsed = kind == KindSupply
                        ? DepleteHuts(em, p, xfs, res)
                        : kind == KindIron
                            ? DepleteMines(em, ents[i], p, xfs, res)
                            : CollapseWorkers(em, kind, p, xfs);
                    UnityEngine.Debug.Log($"[NodeCollapse] {KindName(kind)} node at ({p.x:0},{p.z:0}) ran dry — " +
                                          $"{_killed - before} building(s) collapsed, " +
                                          $"{_depleted - beforeDepleted} building(s) depleted");
                    Notify(em, kind, p, collapsed, ents[i]);
                    PassabilityGrid.Instance?.UnblockObstacle(p, BuildGrid.ResourceNodeBlockRadius);
                    em.DestroyEntity(ents[i]);
                }
                spent.Dispose();
            }
        }

        /// <summary>Health -> 0 on every building working the node at p; the
        /// local player's count is returned for the notice.</summary>
        private static int CollapseWorkers(EntityManager em, int kind, float3 p, NativeArray<LocalTransform> nodeXfs)
        {
            int mine = 0;
            if (kind == KindVeilstone)
            {
                mine += CollapseNear(em, QC_VeilMines.Get(em, QT_VeilMines), p, nodeXfs);
                mine += CollapseNear(em, QC_Sanctuaries.Get(em, QT_Sanctuaries), p, nodeXfs);
            }
            return mine;
        }

        /// <summary>Kill every building of the query within WorkRange of p
        /// whose nearest node of this kind is the one at p.</summary>
        private static int CollapseNear(EntityManager em, EntityQuery q, float3 p, NativeArray<LocalTransform> nodeXfs)
        {
            if (q.IsEmptyIgnoreFilter) return 0;
            int mine = 0;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            float r2 = WorkRange * WorkRange;
            for (int i = 0; i < ents.Length; i++)
            {
                float3 b = xfs[i].Position;
                float d2 = math.distancesq(b.xz, p.xz);
                if (d2 > r2) continue;
                bool nearest = true;
                for (int n = 0; n < nodeXfs.Length && nearest; n++)
                {
                    float3 o = nodeXfs[n].Position;
                    if (o.x == p.x && o.z == p.z) continue;
                    if (math.distancesq(b.xz, o.xz) < d2) nearest = false;
                }
                if (nearest) mine += Kill(em, ents[i]);
            }
            return mine;
        }

        /// <summary>
        /// A spent SUPPLY node does not take its hut with it (2026-10-19,
        /// developer: "depleted guilds should not get destroyed — it renders
        /// late game armies practically impossible"; kept by decision 56):
        /// every Gatherer's Hut within WorkRange that has no other live supply
        /// node in reach is marked <see cref="DepletedHutTag"/> and keeps
        /// standing. A hut that still reaches another live node keeps working
        /// that one. The local player's count is returned for the notice.
        /// </summary>
        private static int DepleteHuts(EntityManager em, float3 p,
            NativeArray<LocalTransform> nodeXfs, NativeArray<NodeReserve> nodeRes)
        {
            var q = QC_Huts.Get(em, QT_Huts);
            if (q.IsEmptyIgnoreFilter) return 0;
            int mine = 0;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            float r2 = WorkRange * WorkRange;
            var mark = new NativeList<Entity>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                float3 b = xfs[i].Position;
                if (math.distancesq(b.xz, p.xz) > r2) continue;
                if (em.HasComponent<DepletedHutTag>(ents[i])) continue;
                bool otherLive = false;
                for (int n = 0; n < nodeXfs.Length && !otherLive; n++)
                {
                    float3 o = nodeXfs[n].Position;
                    if (o.x == p.x && o.z == p.z) continue;
                    if (nodeRes[n].Initial > 0f && nodeRes[n].Remaining <= 0f) continue;   // spent too
                    if (math.distancesq(b.xz, o.xz) <= r2) otherLive = true;
                }
                if (!otherLive) mark.Add(ents[i]);
            }
            for (int i = 0; i < mark.Length; i++)
            {
                var e = mark[i];
                em.AddComponent<DepletedHutTag>(e);
                _depleted++;
                if (!GameSettings.IsSpectating
                    && em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction)
                    mine++;
            }
            mark.Dispose();
            return mine;
        }

        /// <summary>
        /// A spent IRON node does not take its Mine with it (decision 59,
        /// 2026-11-15, developer): every Mine within WorkRange whose nearest
        /// iron node this was, and that reaches no other live iron node, is
        /// marked <see cref="DepletedMine"/> (with the node's purity) and
        /// stands on at a quarter of its rate. A Mine that still reaches a live
        /// node keeps working that one. The local player's count is returned.
        /// </summary>
        private static int DepleteMines(EntityManager em, Entity node, float3 p,
            NativeArray<LocalTransform> nodeXfs, NativeArray<NodeReserve> nodeRes)
        {
            var q = QC_Mines.Get(em, QT_Mines);
            if (q.IsEmptyIgnoreFilter) return 0;
            float purity = TerritoryResources.PurityMultiplier(em, node);
            int mine = 0;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            float r2 = WorkRange * WorkRange;
            var mark = new NativeList<Entity>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (em.HasComponent<DepletedMine>(ents[i])) continue;
                float3 b = xfs[i].Position;
                float d2 = math.distancesq(b.xz, p.xz);
                if (d2 > r2) continue;
                bool nearest = true, otherLive = false;
                for (int n = 0; n < nodeXfs.Length; n++)
                {
                    float3 o = nodeXfs[n].Position;
                    if (o.x == p.x && o.z == p.z) continue;
                    float od2 = math.distancesq(b.xz, o.xz);
                    if (od2 < d2) nearest = false;
                    bool spent = nodeRes[n].Initial > 0f && nodeRes[n].Remaining <= 0f;
                    if (!spent && od2 <= r2) otherLive = true;
                }
                if (nearest && !otherLive) mark.Add(ents[i]);
            }
            for (int i = 0; i < mark.Length; i++)
            {
                var e = mark[i];
                em.AddComponentData(e, new DepletedMine { Purity = purity });
                _depleted++;
                if (!GameSettings.IsSpectating
                    && em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction)
                    mine++;
            }
            mark.Dispose();
            return mine;
        }

        /// <summary>
        /// Tell the local player once when an iron node in their ground falls
        /// below TerritoryIncomeSystem's lowIronNodeWarnShare of its reserve
        /// (decision 59). Presentation only: it changes nothing in the world.
        /// </summary>
        private static void WarnLowIron(EntityManager em)
        {
            if (_warnEpoch != SimCadence.Epoch) { _warnEpoch = SimCadence.Epoch; _warnedLow.Clear(); }
            if (GameSettings.IsSpectating || !RegionMap.Ready || !TerritoryOwnership.Ready) return;
            float share = TerritoryIncomeSystemConfig.I.lowIronNodeWarnShare;
            if (share <= 0f) return;
            var q = QC_Nodes[KindIron].Get(em, QT_Nodes[KindIron]);
            if (q.IsEmptyIgnoreFilter) return;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var res = q.ToComponentDataArray<NodeReserve>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                var r = res[i];
                if (r.Initial <= 0f || r.Remaining <= 0f || r.Remaining > r.Initial * share) continue;
                if (_warnedLow.Contains(ents[i])) continue;
                float3 p = xfs[i].Position;
                int t = RegionMap.RegionAt(p.x, p.z);
                if (t < 0 || TerritoryOwnership.OwnerOf(t) != (int)GameSettings.LocalPlayerFaction) continue;
                _warnedLow.Add(ents[i]);
                var L = (System.Func<string, string>)TheWaningBorder.Core.Localization.Loc.T;
                SimSignals.Notify(string.Format(L("An iron node in {0} is running low: {1} iron left"),
                    RegionMap.NameOf(t), (int)r.Remaining));
            }
        }

        /// <summary>Live iron nodes in the local player's ground, the spent
        /// one excluded (for the "N left" line).</summary>
        private static int LocalIronNodesLeft(EntityManager em, Entity spent)
        {
            if (!RegionMap.Ready || !TerritoryOwnership.Ready) return 0;
            var q = QC_Nodes[KindIron].Get(em, QT_Nodes[KindIron]);
            if (q.IsEmptyIgnoreFilter) return 0;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var res = q.ToComponentDataArray<NodeReserve>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < ents.Length; i++)
            {
                if (ents[i] == spent || res[i].Remaining <= 0f) continue;
                int t = RegionMap.RegionAt(xfs[i].Position.x, xfs[i].Position.z);
                if (t >= 0 && TerritoryOwnership.OwnerOf(t) == (int)GameSettings.LocalPlayerFaction) n++;
            }
            return n;
        }

        private static int Kill(EntityManager em, Entity e)
        {
            var hp = em.GetComponentData<Health>(e);
            if (hp.Value <= 0) return 0;
            hp.Value = 0;
            em.SetComponentData(e, hp);
            _killed++;
            bool local = !GameSettings.IsSpectating
                         && em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction;
            return local ? 1 : 0;
        }

        /// <summary>Tell the local player when a node in their ground runs dry.
        /// Presentation only.</summary>
        private static void Notify(EntityManager em, int kind, float3 p, int localCollapsed, Entity node)
        {
            int t = RegionMap.Ready ? RegionMap.RegionAt(p.x, p.z) : -1;
            bool ours = !GameSettings.IsSpectating && t >= 0
                        && TerritoryOwnership.Ready
                        && TerritoryOwnership.OwnerOf(t) == (int)GameSettings.LocalPlayerFaction;
            if (!ours && localCollapsed == 0) return;
            var L = (System.Func<string, string>)TheWaningBorder.Core.Localization.Loc.T;
            string what = kind == KindSupply ? L("A supply node") : kind == KindIron ? L("An iron node") : L("A veilstone outcrop");
            string where = t >= 0 ? RegionMap.NameOf(t) : L("the wilds");
            string text = localCollapsed > 0
                ? kind == KindSupply
                    ? string.Format(L("{0} in {1} ran dry — the building working it is depleted"), what, where)
                    : kind == KindIron
                        ? string.Format(L("{0} in {1} ran dry — its Mine stands on at a quarter of its rate"), what, where)
                        : string.Format(L("{0} in {1} ran dry — the buildings working it collapsed"), what, where)
                : string.Format(L("{0} in {1} ran dry"), what, where);
            // Iron: how many are left in the player's ground (decision 59).
            if (kind == KindIron && !GameSettings.IsSpectating)
            {
                int left = LocalIronNodesLeft(em, node);
                text += left == 1 ? L(". 1 iron node left in your ground")
                                  : string.Format(L(". {0} iron nodes left in your ground"), left);
            }
            SimSignals.Notify(text);
            SimSignals.Sound(SimSound.ResourceDepleted);
        }
    }
}
