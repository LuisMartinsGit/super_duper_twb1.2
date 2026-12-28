// CrystallingLinkSystem.cs
// Says which Crystallings are linked, and collects what the linked ones have
// taken over from each other (docs/Design/Curse_And_Shardroot.md § "Links
// between the curse's creatures"; what a link does is in CrystallingLink.cs).
//
// Each one is linked to the nearest of its own side within the radius. The
// counting runs every RefreshSeconds, not every tick: who stands beside whom
// does not change meaningfully inside half a second, and a hit asks again
// whether the linked ones are still alive. Deterministic across peers: only
// replicated positions, on a fixed sim cadence, ties by the order of the query.
//
// The collecting runs every tick, after every blow and shot and before
// DeathSystem looks who has no health left.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;

namespace TheWaningBorder.Border
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(ProjectileSystem))]
    [UpdateBefore(typeof(DeathSystem))]
    public partial struct CrystallingLinkSystem : ISystem
    {
        static readonly ComponentType[] QT_Crystalling =
        {
            ComponentType.ReadWrite<CrystallingLinks>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadWrite<Health>(),
        };
        static CachedEntityQuery QC_Crystalling;

        private const float RefreshSeconds = 0.5f;
        // Match-phased (SimCadence.cs), not a bare accumulator.
        private SimCadence.Periodic _timer;

        public void OnCreate(ref SystemState state) => state.RequireForUpdate<CrystallingLinks>();

        public void OnUpdate(ref SystemState state)
        {
            var em = state.EntityManager;
            using var ents = QC_Crystalling.Get(em, QT_Crystalling).ToEntityArray(Allocator.Temp);
            Collect(em, ents);
            if (_timer.Due(SystemAPI.Time.DeltaTime, RefreshSeconds)) Link(em, ents);
        }

        static void Collect(EntityManager em, NativeArray<Entity> ents)
        {
            for (int i = 0; i < ents.Length; i++)
            {
                var links = em.GetComponentData<CrystallingLinks>(ents[i]);
                if (links.Owed <= 0) continue;
                int owed = links.Owed;
                var struck = links.OwedFor;
                links.Owed = 0;
                links.OwedFor = Entity.Null;
                em.SetComponentData(ents[i], links);

                var hp = em.GetComponentData<Health>(ents[i]);
                if (hp.Value <= 0) continue;
                hp.Value = math.max(0, hp.Value - ShieldDamage.AbsorbAlone(em, ents[i], owed));
                em.SetComponentData(ents[i], hp);

                // Whoever struck the other one has the credit for this one too.
                if (struck != Entity.Null && em.Exists(struck) && TransientState.Active<LastDamagedByFaction>(em, struck)
                    && em.HasComponent<LastDamagedByFaction>(ents[i]))
                {
                    em.SetComponentData(ents[i], em.GetComponentData<LastDamagedByFaction>(struck));
                    em.SetComponentEnabled<LastDamagedByFaction>(ents[i], true);
                }
            }
        }

        static void Link(EntityManager em, NativeArray<Entity> ents)
        {
            var settings = Data.Border.BorderSettings.Get();
            float radius = settings.crystallingLinkRadius;
            int most = math.clamp(settings.crystallingLinkMax, 0, CrystallingLinks.Most);
            if (radius <= 0f) most = 0;
            int n = ents.Length;

            // Buckets one radius wide, by side and cell, so that each one looks at its own
            // cell and the eight round it and not at the whole swarm. A hair wider than
            // the radius: rounding must not put a pair that is just near enough two cells apart.
            var pos = new NativeArray<float3>(n, Allocator.Temp);
            var side = new NativeArray<int>(n, Allocator.Temp);
            var alive = new NativeArray<bool>(n, Allocator.Temp);
            var buckets = new NativeParallelMultiHashMap<long, int>(math.max(1, n), Allocator.Temp);
            float inv = radius > 0f ? 1f / (radius * 1.01f) : 0f;
            for (int i = 0; i < n; i++)
            {
                pos[i] = em.GetComponentData<LocalTransform>(ents[i]).Position;
                side[i] = (int)em.GetComponentData<FactionTag>(ents[i]).Value;
                alive[i] = em.GetComponentData<Health>(ents[i]).Value > 0;
                if (alive[i]) buckets.Add(Key(side[i], (int)math.floor(pos[i].x * inv), (int)math.floor(pos[i].z * inv)), i);
            }

            var near = new NativeArray<int>(CrystallingLinks.Most, Allocator.Temp);
            var far = new NativeArray<float>(CrystallingLinks.Most, Allocator.Temp);
            float r2 = radius * radius;
            for (int i = 0; i < n; i++)
            {
                int count = 0;
                if (alive[i] && most > 0)
                {
                    int cx = (int)math.floor(pos[i].x * inv), cz = (int)math.floor(pos[i].z * inv);
                    for (int oz = -1; oz <= 1; oz++)
                    for (int ox = -1; ox <= 1; ox++)
                    {
                        if (!buckets.TryGetFirstValue(Key(side[i], cx + ox, cz + oz), out int j, out var it)) continue;
                        do
                        {
                            if (j == i) continue;
                            float dx = pos[j].x - pos[i].x, dz = pos[j].z - pos[i].z;
                            float d = dx * dx + dz * dz;
                            if (d > r2) continue;
                            // The nearest first, and the first of the query where two are as near.
                            int at = count;
                            while (at > 0 && (d < far[at - 1] || (d == far[at - 1] && j < near[at - 1]))) at--;
                            if (at >= most) continue;
                            for (int k = math.min(count, most - 1); k > at; k--) { near[k] = near[k - 1]; far[k] = far[k - 1]; }
                            near[at] = j;
                            far[at] = d;
                            if (count < most) count++;
                        } while (buckets.TryGetNextValue(out j, ref it));
                    }
                }

                var links = em.GetComponentData<CrystallingLinks>(ents[i]);
                bool same = links.Count == count;
                for (int k = 0; k < CrystallingLinks.Most; k++)
                {
                    var other = k < count ? ents[near[k]] : Entity.Null;
                    if (links[k] == other) continue;
                    links[k] = other;
                    same = false;
                }
                if (same) continue;
                links.Count = (byte)count;
                em.SetComponentData(ents[i], links);
            }
        }

        /// <summary>One key a side and cell, no two alike: 24 bits a coordinate.</summary>
        static long Key(int side, int x, int z)
            => ((long)(side & 0xFFFF) << 48) | ((long)(x & 0xFFFFFF) << 24) | (long)(z & 0xFFFFFF);
    }
}
