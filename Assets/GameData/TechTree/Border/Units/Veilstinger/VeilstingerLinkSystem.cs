// VeilstingerLinkSystem.cs
// Veilstingers that stand together shoot together (docs/Design/Curse_And_Shardroot.md
// § "Links between the curse's creatures"). They form small groups. All of a group shoot
// without a break at one point in the air above them, and every few seconds the point sends
// all of it, and more, at one target. From there the shot leaps on (ProjectileSystem.Chain.cs).
// While it is in a group a Veilstinger does not shoot at anybody by itself
// (VeilstingerCombatSystem asks VeilstingerLink).
//
// A group holds together: it forms round its first member, takes in whoever is near
// enough, and lets go only of one that has clearly strayed. When its first member dies the
// next one takes its place, and the point keeps what it has gathered.
//
// Everything goes by network id, never by the order of a query: a match that was
// saved and loaded has other chunks and must still form the same groups.
//
// Numbers live on BorderSettings.asset (veilstinger*), not here.

using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Data.Border;
using static TheWaningBorder.Core.MathUtil;

namespace TheWaningBorder.Border
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(TargetingSystem))]
    [UpdateBefore(typeof(VeilstingerCombatSystem))]
    public partial struct VeilstingerLinkSystem : ISystem
    {
        static readonly ComponentType[] QT_Veilstinger =
        {
            ComponentType.ReadWrite<VeilstingerLink>(),
            ComponentType.ReadOnly<VeilstingerState>(),
            ComponentType.ReadOnly<NetworkedEntity>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<Damage>(),
            ComponentType.ReadOnly<Target>(),
            ComponentType.ReadOnly<CurseRising>(),
        };
        static CachedEntityQuery QC_Veilstinger;

        /// <summary>How often groups take somebody in or join each other. Letting go does not wait for it.</summary>
        private const float RefreshSeconds = 0.5f;
        private SimCadence.Periodic _timer;

        /// <summary>How much farther than the radius one may stray before the group lets go of
        /// it: without it a swaying column would link and part all the time.</summary>
        private const float Slack = 1.5f;

        private struct One : IComparable<One>
        {
            public Entity E;
            public int Id;
            public int Side;
            /// <summary>And out of the ground.</summary>
            public bool Alive;
            public float3 Pos;
            public VeilstingerLink Link;

            public int CompareTo(One o) => Id != o.Id ? Id.CompareTo(o.Id) : E.Index.CompareTo(o.E.Index);
        }

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<VeilstingerLink>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        public void OnUpdate(ref SystemState state)
        {
            var em = state.EntityManager;
            float dt = SystemAPI.Time.DeltaTime;
            bool refresh = _timer.Due(dt, RefreshSeconds);
            using var ents = QC_Veilstinger.Get(em, QT_Veilstinger).ToEntityArray(Allocator.Temp);
            int n = ents.Length;
            if (n == 0) return;

            var s = BorderSettings.Get();
            int most = math.max(0, s.veilstingerLinkMax) + 1;
            float near = s.veilstingerLinkRadius;
            bool linking = most > 1 && near > 0f;

            var v = new NativeArray<One>(n, Allocator.Temp);
            for (int i = 0; i < n; i++)
                v[i] = new One
                {
                    E = ents[i],
                    Id = em.GetComponentData<NetworkedEntity>(ents[i]).NetworkId,
                    Side = (int)em.GetComponentData<FactionTag>(ents[i]).Value,
                    Alive = em.GetComponentData<Health>(ents[i]).Value > 0 && em.GetComponentData<CurseRising>(ents[i]).Left <= 0f,
                    Pos = em.GetComponentData<LocalTransform>(ents[i]).Position,
                    Link = em.GetComponentData<VeilstingerLink>(ents[i]),
                };
            v.Sort();

            // first[i]: where the first member of i's group stands in v, -1 = it is alone.
            var first = new NativeArray<int>(n, Allocator.Temp);
            var size = new NativeArray<int>(n, Allocator.Temp);
            Keep(v, first, size, linking, near + Slack);
            if (refresh && linking)
            {
                Merge(v, first, size, most, near);
                TakeIn(v, first, size, most, near);
            }

            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            float time = (float)SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime);
            for (int i = 0; i < n; i++)
                if (first[i] == i && size[i] > 1) Shoot(em, ref ecb, v, first, i, size[i], most, s, dt, time);

            for (int i = 0; i < n; i++)
            {
                var one = v[i];
                if (first[i] < 0 || size[first[i]] < 2) one.Link = default;
                em.SetComponentData(one.E, one.Link);
            }
        }

        /// <summary>Who is still in the group it was in.</summary>
        private static void Keep(NativeArray<One> v, NativeArray<int> first, NativeArray<int> size, bool linking, float far)
        {
            var at = new NativeHashMap<Entity, int>(v.Length, Allocator.Temp);
            for (int i = 0; i < v.Length; i++) at[v[i].E] = i;

            // The place of a first member that is gone goes to the next of its group.
            var heir = new NativeHashMap<Entity, int>(8, Allocator.Temp);
            for (int i = 0; i < v.Length; i++)
            {
                first[i] = -1;
                var one = v[i];
                if (!linking || !one.Alive || one.Link.Lead == Entity.Null) continue;
                if (at.TryGetValue(one.Link.Lead, out int l) && v[l].Alive && v[l].Link.Lead == one.Link.Lead) first[i] = l;
                else if (heir.TryGetValue(one.Link.Lead, out l)) first[i] = l;
                else { heir[one.Link.Lead] = i; first[i] = i; }
            }
            for (int i = 0; i < v.Length; i++)
            {
                int l = first[i];
                if (l < 0) continue;
                if (l != i && (v[l].Side != v[i].Side || DistXZ(v[i].Pos, v[l].Pos) > far)) first[i] = -1;
                else size[l]++;
            }
        }

        /// <summary>Two groups that fit into one become one: the later joins the earlier.</summary>
        private static void Merge(NativeArray<One> v, NativeArray<int> first, NativeArray<int> size, int most, float near)
        {
            for (int a = 0; a < v.Length; a++)
            {
                if (first[a] != a) continue;
                for (int b = a + 1; b < v.Length && size[a] < most; b++)
                {
                    if (first[b] != b || v[b].Side != v[a].Side || size[a] + size[b] > most
                        || DistXZ(v[b].Pos, v[a].Pos) > near) continue;
                    bool all = true;
                    for (int i = 0; i < v.Length && all; i++)
                        if (first[i] == b && DistXZ(v[i].Pos, v[a].Pos) > near) all = false;
                    if (!all) continue;
                    var lead = v[a];
                    lead.Link.Charge = math.max(lead.Link.Charge, v[b].Link.Charge);
                    v[a] = lead;
                    for (int i = 0; i < v.Length; i++) if (first[i] == b) first[i] = a;
                    size[a] += size[b];
                    size[b] = 0;
                }
            }
        }

        /// <summary>Those that stand alone join the nearest group with room, or found one with
        /// the nearest others that stand alone.</summary>
        private static void TakeIn(NativeArray<One> v, NativeArray<int> first, NativeArray<int> size, int most, float near)
        {
            for (int i = 0; i < v.Length; i++)
            {
                if (first[i] >= 0 || !v[i].Alive) continue;
                int best = Nearest(v, first, size, most, near, i, groups: true);
                if (best >= 0)
                {
                    first[i] = best;
                    size[best]++;
                    continue;
                }
                while (first[i] < 0 || size[i] < most)
                {
                    int other = Nearest(v, first, size, most, near, i, groups: false);
                    if (other < 0) break;
                    if (first[i] < 0)
                    {
                        first[i] = i;
                        size[i] = 1;
                        var lead = v[i];
                        lead.Link = default;
                        v[i] = lead;
                    }
                    first[other] = i;
                    size[i]++;
                }
            }
        }

        private static int Nearest(NativeArray<One> v, NativeArray<int> first, NativeArray<int> size, int most, float near,
            int i, bool groups)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int j = 0; j < v.Length; j++)
            {
                if (j == i || !v[j].Alive || v[j].Side != v[i].Side) continue;
                if (groups ? first[j] != j || size[j] >= most : first[j] >= 0) continue;
                float d = DistXZ(v[i].Pos, v[j].Pos);
                if (d > near || d >= bestD) continue;
                best = j;
                bestD = d;
            }
            return best;
        }

        /// <summary>One tick of a group: where its point hangs, what it has gathered, whom it is
        /// about to shoot at, and the shot.</summary>
        private static void Shoot(EntityManager em, ref EntityCommandBuffer ecb, NativeArray<One> v, NativeArray<int> first,
            int lead, int count, int most, BorderSettingsSO s, float dt, float time)
        {
            float3 mid = float3.zero;
            for (int i = 0; i < v.Length; i++) if (first[i] == lead) mid += v[i].Pos;
            mid /= count;
            float3 point = mid + new float3(0f, s.veilstingerPointHeight, 0f);
            Entity aim = Aim(em, v, first, lead, point);

            // The point is full every veilstingerPointSeconds, whatever the size of the group. With
            // nobody to shoot at it stays short of full, so that the first shot has a warning too.
            var g = v[lead].Link;
            float more = dt / math.max(0.1f, s.veilstingerPointSeconds);
            if (aim != Entity.Null) g.Charge = math.min(1f, g.Charge + more);
            else if (g.Charge < s.veilstingerPointIdle) g.Charge = math.min(s.veilstingerPointIdle, g.Charge + more);

            if (g.Charge >= 1f && aim != Entity.Null)
            {
                Fire(em, ref ecb, v, first, lead, count, most, mid, point, aim, s, time);
                g.Charge = 0f;
            }

            g.Lead = v[lead].E;
            g.Aim = aim;
            g.Point = point;
            g.Count = (byte)math.min(count, byte.MaxValue);
            for (int i = 0; i < v.Length; i++)
            {
                if (first[i] != lead) continue;
                var one = v[i];
                one.Link = g;
                v[i] = one;
            }
        }

        /// <summary>What the first member goes for, if any of them can reach it; else the nearest to
        /// the point of what the others go for. What one of them reaches, the point reaches.</summary>
        private static Entity Aim(EntityManager em, NativeArray<One> v, NativeArray<int> first, int lead, float3 point)
        {
            Entity best = Entity.Null;
            float bestD = float.MaxValue;
            for (int i = 0; i < v.Length; i++)
            {
                if (first[i] != lead) continue;
                var t = em.GetComponentData<Target>(v[i].E).Value;
                if (t == Entity.Null || t == best || !em.Exists(t) || !em.HasComponent<Health>(t)
                    || em.GetComponentData<Health>(t).Value <= 0) continue;
                var body = TargetGeometry.Extent(em, t);
                float d = body.SurfaceDistXZ(point);
                if (i != lead && d >= bestD) continue;
                bool reached = false;
                for (int k = 0; k < v.Length && !reached; k++)
                    if (first[k] == lead)
                        reached = body.SurfaceDistXZ(v[k].Pos) <= em.GetComponentData<VeilstingerState>(v[k].E).MaxRange
                            * HeightAdvantage.Multiplier(v[k].Pos.y, body.Center.y);
                if (!reached) continue;
                if (i == lead) return t;
                best = t;
                bestD = d;
            }
            return best;
        }

        private static void Fire(EntityManager em, ref EntityCommandBuffer ecb, NativeArray<One> v, NativeArray<int> first,
            int lead, int count, int most, float3 mid, float3 point, Entity aim, BorderSettingsSO s, float time)
        {
            var def = TechCatalog.Unit("Veilstinger");
            // What each has shot at the point since it shot last: as many darts as it would have shot at others.
            float darts = math.max(1, def.multishotTargets) * math.max(0.1f, s.veilstingerPointSeconds)
                / math.max(0.1f, em.GetComponentData<VeilstingerState>(v[lead].E).FireCooldown);
            float all = 0f;
            for (int i = 0; i < v.Length; i++)
                if (first[i] == lead) all += em.GetComponentData<Damage>(v[i].E).Value * darts;

            float times = 1f + math.min(s.veilstingerLinkDamageMax, (count - 1) * s.veilstingerLinkDamage);
            float3 there = em.GetComponentData<LocalTransform>(aim).Position;
            all *= times * HeightAdvantage.Multiplier(mid.y, there.y);

            var first1 = v[lead].E;
            var kind = em.HasComponent<DamageTypeData>(first1) ? em.GetComponentData<DamageTypeData>(first1).Value : DamageType.Ranged;
            var shot = VeilstingerShot.Fire(em, ref ecb, point, aim, first1, (Faction)v[lead].Side,
                math.max(1, (int)math.round(all)), kind, s.veilstingerPointShotSpeed, 0f, time);
            if (em.HasComponent<BonusVsTags>(first1))
                ecb.AddComponent(shot, new ShotBonus { Of = em.GetComponentData<BonusVsTags>(first1), Times = count * darts * times });
            ecb.AddComponent(shot, new ChainShot
            {
                Targets = math.max(1, (int)math.round(s.veilstingerChainTargets * (float)count / most)),
                Reach = s.veilstingerChainReach,
                Keep = s.veilstingerChainKeep,
                Buildings = (byte)(s.veilstingerChainToBuildings ? 1 : 0),
            });
        }
    }
}
