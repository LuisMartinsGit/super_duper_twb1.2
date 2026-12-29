// FeraldisCrewSystem.cs
// Counts the slaves inside every staffable Feraldis building, once a second,
// and drops the assignment of whoever is no longer in it.
// Canon: docs/Design/Age_1_Feraldis.md §3.1, §3.3, §4.1.
//
// A slave works INSIDE its building (WallGarrison: disabled, no view, one place
// each), so its enemies cannot pick a crew off: they have to burn the building,
// and then the crew stands on the ground beside it (WallGarrisonSystem's sweep).

using System.Collections.Generic;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Entities;
using TheWaningBorder.Influence;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class FeraldisCrewSystem : SystemBase
    {
        private const float Interval = 1f;
        private SimCadence.Periodic _cadence;

        static readonly ComponentType[] QT_Staff =
        {
            ComponentType.ReadOnly<StaffAssignment>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_Staff;

        static readonly ComponentType[] QT_Overseers =
        {
            ComponentType.ReadOnly<OverseerTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_Overseers;

        static readonly ComponentType[] QT_Staffable =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_Staffable;

        private readonly Dictionary<Entity, int> _counts = new Dictionary<Entity, int>();
        /// <summary>Slaves ordered away from each building this tick.</summary>
        private readonly Dictionary<Entity, int> _left = new Dictionary<Entity, int>();

        /// <summary>The same answer on every peer: from the slave and the second alone.</summary>
        private static bool WorkedToDeath(EntityManager em, Entity slave, uint second, float chance)
        {
            uint id = em.HasComponent<NetworkedEntity>(slave)
                ? (uint)em.GetComponentData<NetworkedEntity>(slave).NetworkId : (uint)slave.Index;
            return (math.hash(new uint2(id, second)) & 0xFFFFFF) / (float)0x1000000 < chance;
        }

        protected override void OnUpdate()
        {
            if (!_cadence.Due(SystemAPI.Time.DeltaTime, Interval)) return;
            var em = EntityManager;
            var cfg = FeraldisEconomy.Cfg;
            _counts.Clear();
            _left.Clear();
            var dead = new NativeList<Entity>(Allocator.Temp);
            float death = cfg.crewDeathChancePerMinute * Interval / 60f;
            uint second = (uint)SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime);

            // 1. Every staffing slave: still where it should be?
            var drop = new NativeList<Entity>(Allocator.Temp);
            {
                var q = QC_Staff.GetWithDisabled(em, QT_Staff);
                using var ents = q.ToEntityArray(Allocator.Temp);
                using var asg = q.ToComponentDataArray<StaffAssignment>(Allocator.Temp);
                using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                for (int i = 0; i < ents.Length; i++)
                {
                    var b = asg[i].Building;
                    if (b == Entity.Null || !em.Exists(b) || !em.HasComponent<FactionTag>(b)
                        || em.GetComponentData<FactionTag>(b).Value != facs[i].Value
                        || FeraldisEconomy.CrewSlots(em, b) <= 0)
                    { drop.Add(ents[i]); continue; }

                    if (!Drove.Inside(em, ents[i], b))
                    {
                        // Walking there still (an errand) is fine; otherwise it
                        // was put out or ordered away and the assignment ends.
                        if (!em.HasComponent<FeraldisErrand>(ents[i]))
                        {
                            drop.Add(ents[i]);
                            _left.TryGetValue(b, out int gone);
                            _left[b] = gone + 1;
                        }
                        continue;
                    }
                    _counts.TryGetValue(b, out int n);
                    _counts[b] = n + 1;
                    if (FeraldisEconomy.IsFeraldis(em, facs[i].Value) && WorkedToDeath(em, ents[i], second, death)) dead.Add(ents[i]);
                }
            }
            StableOrder.Sort(em, dead);
            foreach (var slave in dead)
            {
                // Carried out first: a disabled body is never buried (DeathSystem).
                WallGarrison.TakeOut(em, slave);
                BloodMap.AddBlood(em.GetComponentData<LocalTransform>(slave).Position, cfg.crewDeathBlood);
                FeraldisSacrifice.KillOwn(em, slave);
            }
            dead.Dispose();
            for (int i = 0; i < drop.Length; i++) em.RemoveComponent<StaffAssignment>(drop[i]);
            drop.Dispose();

            // 2. Overseers (positions per faction).
            var ovPos = new NativeList<float3>(Allocator.Temp);
            var ovFac = new NativeList<byte>(Allocator.Temp);
            {
                var q = QC_Overseers.Get(em, QT_Overseers);
                using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                for (int i = 0; i < xfs.Length; i++) { ovPos.Add(xfs[i].Position); ovFac.Add((byte)facs[i].Value); }
            }

            // 3. Write the crew onto every staffable building of a Feraldis faction.
            {
                var q = QC_Staffable.Get(em, QT_Staffable);
                using var ents = q.ToEntityArray(Allocator.Temp);
                using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                float r2 = cfg.overseerRadius * cfg.overseerRadius;
                var writes = new List<(Entity, ExtractorCrew)>();
                var closed = new List<Entity>();
                for (int i = 0; i < ents.Length; i++)
                {
                    int slots = FeraldisEconomy.CrewSlots(em, ents[i]);
                    if (slots <= 0 || !FeraldisEconomy.IsFeraldis(em, facs[i].Value))
                    {
                        if (em.HasComponent<ExtractorCrew>(ents[i])) closed.Add(ents[i]);
                        continue;
                    }

                    _counts.TryGetValue(ents[i], out int count);
                    float work = FeraldisEconomy.ChainsMultiplier(facs[i].Value);
                    for (int o = 0; o < ovPos.Length; o++)
                        if (ovFac[o] == (byte)facs[i].Value && math.distancesq(ovPos[o].xz, xfs[i].Position.xz) <= r2)
                        { work *= math.max(1f, cfg.overseerWorkMultiplier); break; }

                    int wanted = em.HasComponent<ExtractorCrew>(ents[i]) ? em.GetComponentData<ExtractorCrew>(ents[i]).Wanted : 0;
                    _left.TryGetValue(ents[i], out int gone);
                    writes.Add((ents[i], new ExtractorCrew
                    {
                        Count = math.min(count, slots), Slots = slots, WorkMultiplier = work,
                        Wanted = math.clamp(math.max(wanted - gone, count), 0, slots),
                    }));
                }
                // No crew here any more: spent, or taken by someone who keeps no slaves.
                foreach (var e in closed)
                {
                    Drove.EnsurePlaces(em, e, 0);
                    em.RemoveComponent<ExtractorCrew>(e);
                }
                writes.Sort((a, b) => StableOrder.KeyOf(em, a.Item1).CompareTo(StableOrder.KeyOf(em, b.Item1)));
                foreach (var (e, crew) in writes)
                {
                    if (em.HasComponent<ExtractorCrew>(e)) em.SetComponentData(e, crew);
                    else em.AddComponentData(e, crew);
                    if (!em.HasComponent<UnderConstruction>(e)) Drove.EnsurePlaces(em, e, crew.Slots);
                    // The dead are replaced by whoever stands idle.
                    int missing = crew.Wanted - crew.Count - Rituals.Coming(em, e);
                    if (missing > 0) Rituals.CallSlaves(em, e, missing, FeraldisErrandKind.Staff);
                }
            }
            ovPos.Dispose();
            ovFac.Dispose();
        }
    }
}
