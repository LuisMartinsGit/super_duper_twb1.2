// CurseMines.cs
// Where a Feraldis Veilstone Mine may stand and what it earns: beside cursed
// veilstone, whoever holds the ground (docs/Design/Age_1_Feraldis.md,
// amendment 2026-12-20). RitualSystem pays it.

using TheWaningBorder.Border;
using TheWaningBorder.Core;
using TheWaningBorder.Economy;
using TheWaningBorder.World.Regions;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    public static class CurseMines
    {
        public const string MineId = "VeilstoneMine";
        /// <summary>Closer than this it stands ON the outcrop: an Age 0 mine,
        /// paid by the territory tick.</summary>
        private const float OnNode = 3f;

        static readonly ComponentType[] QT_Outcrops =
            { ComponentType.ReadOnly<VeilstoneOutcroppingTag>(), ComponentType.ReadOnly<LocalTransform>() };
        static CachedEntityQuery QC_Outcrops;
        static readonly ComponentType[] QT_Mines =
            { ComponentType.ReadOnly<VeilstoneMineTag>(), ComponentType.ReadOnly<LocalTransform>() };
        static CachedEntityQuery QC_Mines;

        /// <summary>True when this faction's Veilstone Mines follow the curse rule.</summary>
        public static bool Applies(EntityManager em, Faction f, string buildingId)
            => buildingId == MineId && GameEdition.Allows(Cultures.Feraldis) && FeraldisEconomy.IsFeraldis(em, f);

        private static bool Cursed(EntityManager em, Entity outcrop, float3 at)
            => VeilstoneNodeStateSystem.KindOf(em, outcrop) == VeilstoneNodeKind.Cursed
               || CurseGroundSystem.IsCursed(at.x, at.z);

        /// <summary>Why a mine may not stand here; None when it may. With no
        /// cursed veilstone left on the map, any outcrop will do.</summary>
        public static PlacementRefusal Refusal(EntityManager em, float3 pos)
        {
            float r2 = Rituals.Cfg.curseMineRange * Rituals.Cfg.curseMineRange;
            var q = QC_Outcrops.Get(em, QT_Outcrops);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var mines = QC_Mines.Get(em, QT_Mines).ToComponentDataArray<LocalTransform>(Allocator.Temp);
            bool anyCursed = false;
            for (int i = 0; i < ents.Length && !anyCursed; i++) anyCursed = Cursed(em, ents[i], xfs[i].Position);
            for (int i = 0; i < ents.Length; i++)
            {
                if (math.distancesq(xfs[i].Position.xz, pos.xz) > r2) continue;
                if (anyCursed && !Cursed(em, ents[i], xfs[i].Position)) continue;
                bool taken = false;   // one mine to an outcrop
                foreach (var m in mines) taken |= math.distancesq(m.Position.xz, xfs[i].Position.xz) <= r2;
                if (!taken) return PlacementRefusal.None;
            }
            return PlacementRefusal.NeedsCursedVeilstone;
        }

        /// <summary>Veilstone a minute this mine earns, its crew counted.</summary>
        public static float PerMinute(EntityManager em, Entity mine)
        {
            var o = em.GetComponentData<CurseMine>(mine).Outcrop;
            if (!em.Exists(o) || (!Endless(em, o) && em.GetComponentData<NodeReserve>(o).Remaining <= 0f)) return 0f;
            return TheWaningBorder.World.TerritoryIncomeSystem.CurseMineRate(em, mine, o)
                   * FeraldisEconomy.IncomeMultiplier(em, mine);
        }

        static readonly ComponentType[] QT_Paying =
            { ComponentType.ReadOnly<CurseMine>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.Exclude<UnderConstruction>() };
        static CachedEntityQuery QC_Paying;

        /// <summary>What all of a faction's mines beside the curse earn, for the resource bar.</summary>
        public static float FactionPerMinute(EntityManager em, Faction f)
        {
            var q = QC_Paying.Get(em, QT_Paying);
            if (q.IsEmptyIgnoreFilter) return 0f;
            using var ents = q.ToEntityArray(Allocator.Temp);
            float sum = 0f;
            foreach (var e in ents)
                if (em.GetComponentData<FactionTag>(e).Value == f) sum += PerMinute(em, e);
            return sum;
        }

        /// <summary>The curse keeps filling a cursed outcrop; a clean one runs out.</summary>
        private static bool Endless(EntityManager em, Entity outcrop)
            => !em.HasComponent<NodeReserve>(outcrop)
               || VeilstoneNodeStateSystem.KindOf(em, outcrop) == VeilstoneNodeKind.Cursed;

        internal static void Tick(EntityManager em, Entity mine, Faction f, float seconds)
        {
            if (!em.HasComponent<CurseMine>(mine))
            {
                var p = em.GetComponentData<LocalTransform>(mine).Position;
                if (!VeilstoneNodeStateSystem.TryGetOutcropAt(em, p.x, p.z, Rituals.Cfg.curseMineRange + 2f, out var near, out _)
                    || math.distance(em.GetComponentData<LocalTransform>(near).Position.xz, p.xz) < OnNode) return;
                em.AddComponentData(mine, new CurseMine { Outcrop = near });
            }
            var cm = em.GetComponentData<CurseMine>(mine);
            cm.Owed += PerMinute(em, mine) * seconds / 60f;
            int pay = (int)cm.Owed;
            cm.Owed -= pay;
            em.SetComponentData(mine, cm);
            if (pay <= 0) return;
            if (!Endless(em, cm.Outcrop))
            {
                var r = em.GetComponentData<NodeReserve>(cm.Outcrop);
                r.Remaining = math.max(0f, r.Remaining - pay);
                em.SetComponentData(cm.Outcrop, r);
            }
            FactionEconomy.Add(em, f, Cost.Of(veilstone: pay), IncomeSource.VeilstoneMine);
        }
    }
}
