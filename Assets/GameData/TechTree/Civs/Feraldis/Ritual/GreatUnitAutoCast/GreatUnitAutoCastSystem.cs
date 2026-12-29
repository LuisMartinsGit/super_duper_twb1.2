// GreatUnitAutoCastSystem.cs
// THE GIANTS CAST BY THEMSELVES (docs/Design/Age_1_Feraldis.md § Runes): whatever
// ability a great unit wears, on its path or in a rune slot, it uses when it is
// of use, for every Feraldis side, the AI's too. The buttons still cast at once.
//
// One cast a look for each giant, the most pressing first:
//   Borrowed Hour   its Glow has run low in a fight
//   Stillness       badly hurt in a fight
//   Returning Hour  a fight against several has begun and it is still hale:
//                   that is the health it comes back to
//   Stolen Hour, Rebuke, Wail   enough enemies in its circle, or it is badly
//                   hurt and one is there
//   Fury            something to strike is near
// The last two rows keep a share of the Glow in hand, since a giant without any
// pays for its blows in health.
//
// A consequence of the tick on every peer, no command travels; units are taken
// by network number.

using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BoundGlowSystem))]
    public partial class GreatUnitAutoCastSystem : SystemBase
    {
        private static GreatUnitAutoCastSystemConfig _cfg;
        private static GreatUnitAutoCastSystemConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<GreatUnitAutoCastSystemConfig>());

        static readonly ComponentType[] QT_Giants =
        {
            ComponentType.ReadOnly<GreatUnit>(), ComponentType.ReadWrite<BoundGlow>(), ComponentType.ReadOnly<BoundLoadout>(),
            ComponentType.ReadWrite<BoundTimers>(), ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_Giants;

        static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Units;

        private SimCadence.Periodic _cadence;

        /// <summary>The relic of its path, then the rune slots.</summary>
        private const int Places = 4;

        protected override void OnUpdate()
        {
            var c = Cfg;
            if (c == null || !_cadence.Due(SystemAPI.Time.DeltaTime, c.lookEvery)) return;
            var em = EntityManager;
            var q = QC_Giants.Get(em, QT_Giants);
            if (q.IsEmptyIgnoreFilter) return;
            CompleteDependency();
            using var found = q.ToEntityArray(Allocator.Temp);
            using var giants = new NativeList<Entity>(found.Length, Allocator.Temp);
            giants.AddRange(found);
            StableOrder.Sort(em, giants);
            foreach (var e in giants) Look(em, c, e);
        }

        private static void Look(EntityManager em, GreatUnitAutoCastSystemConfig c, Entity e)
        {
            var hp = em.GetComponentData<Health>(e);
            var g = em.GetComponentData<BoundGlow>(e);
            if (hp.Value <= 0 || hp.Max <= 0 || g.Fighting <= 0f || g.Stiff != 0) return;
            var l = em.GetComponentData<BoundLoadout>(e);

            int best = -1, bestRank = int.MaxValue;
            for (int i = 0; i < Places; i++)
            {
                if (!Ready(em, e, l, g, i, out var b)) continue;
                int rank = Rank(em, c, e, b, g, hp.Value / (float)hp.Max);
                if (rank >= bestRank) continue;
                best = i;
                bestRank = rank;
            }
            if (best < 0) return;
            if (best == 0) BoundBindings.CastDirect(em, e, out _);
            else GreatRunes.Cast(em, e, best - 1);
        }

        private static bool Ready(EntityManager em, Entity e, in BoundLoadout l, in BoundGlow g, int place, out BoundBinding b)
        {
            if (place > 0)
            {
                b = BoundBindings.Get(BoundBindings.In(l, GreatRunes.Slots[place - 1]));
                return GreatRunes.Castable(b) && GreatRunes.RefuseCast(em, e, place - 1) == null;
            }
            b = BoundBindings.Get(l.Relic);
            return GreatRunes.Castable(b) && em.GetComponentData<BoundTimers>(e).RelicCooldown <= 0f && g.Value >= b.castGlow;
        }

        /// <summary>How pressing the cast is now, 0 the most; int.MaxValue = not now.</summary>
        private static int Rank(EntityManager em, GreatUnitAutoCastSystemConfig c, Entity e, BoundBinding b, in BoundGlow g, float health)
        {
            const int No = int.MaxValue;
            if (b.castFillsGlow) return g.Value <= g.Max * c.lowGlowShare ? 0 : No;
            if (b.castHealPerSecond > 0f) return health <= c.hurtShare ? 1 : No;
            if (b.castReturns)
                return health >= c.returnFromShare && Enemies(em, e, c.nearRadius) >= c.crowd ? 2 : No;

            if (g.Value - b.castGlow < g.Max * c.keepGlowShare) return No;
            if (b.castRadius > 0f)
            {
                int n = Enemies(em, e, b.castRadius);
                if (n < (health <= c.hurtShare ? 1 : c.crowd)) return No;
                return b.castHoldSeconds > 0f ? 3 : b.castPush > 0f ? 4 : 5;
            }
            return Strikes(em, c, e) ? 6 : No;
        }

        /// <summary>Living hostile units in the circle.</summary>
        private static int Enemies(EntityManager em, Entity e, float radius)
        {
            var f = em.GetComponentData<FactionTag>(e).Value;
            var at = em.GetComponentData<LocalTransform>(e).Position;
            var q = QC_Units.Get(em, QT_Units);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < xfs.Length; i++)
                if (hps[i].Value > 0 && math.distancesq(xfs[i].Position.xz, at.xz) <= radius * radius
                    && Alliances.AreHostile(f, facs[i].Value)) n++;
            return n;
        }

        /// <summary>Has it something to strike, near enough for a burst to matter?</summary>
        private static bool Strikes(EntityManager em, GreatUnitAutoCastSystemConfig c, Entity e)
        {
            if (!em.HasComponent<Target>(e)) return false;
            var t = em.GetComponentData<Target>(e).Value;
            if (t == Entity.Null || !em.Exists(t) || !em.HasComponent<Health>(t) || em.GetComponentData<Health>(t).Value <= 0) return false;
            float reach = em.HasComponent<ArcherState>(e) ? em.GetComponentData<ArcherState>(e).MaxRange : c.nearRadius;
            return TargetGeometry.SurfaceDistXZ(em, em.GetComponentData<LocalTransform>(e).Position, t) <= reach;
        }
    }
}
