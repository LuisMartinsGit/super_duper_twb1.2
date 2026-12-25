// FeraldisSacrifice.cs
// Melt Down (the Great Forge) and field sacrifice (a slave, anywhere), which
// pays religion points: drawing blood is the Feraldis religion. Enemy kills pay
// too (FeraldisRaidIncomeSystem). docs/Design/Age_1_Feraldis.md §4.3, §5;
// docs/Design/Religion.md §7. The Temple itself takes no sacrifices since
// 2026-12-20.

using TheWaningBorder.Core;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Influence;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.Feraldis
{
    public static class FeraldisSacrifice
    {
        /// <summary>
        /// A unit killed by its own side's ritual: no kill credit (the last
        /// enemy to scratch it must not be paid pillage or XP for it), then the
        /// ordinary death — corpse, blood splat — through DeathSystem.
        /// </summary>
        public static void KillOwn(EntityManager em, Entity unit)
        {
            if (em.HasComponent<LastDamagedByFaction>(unit))
                em.SetComponentEnabled<LastDamagedByFaction>(unit, false);
            if (!em.HasComponent<Health>(unit)) { em.DestroyEntity(unit); return; }
            var hp = em.GetComponentData<Health>(unit);
            hp.Value = 0;
            em.SetComponentData(unit, hp);
        }

        /// <summary>The unit's training cost, from its stamped id.</summary>
        public static Cost UnitCost(EntityManager em, Entity unit)
        {
            if (!em.HasComponent<UnitTypeId>(unit)) return default;
            return UnitCosts.Get(em.GetComponentData<UnitTypeId>(unit).Value.ToString());
        }

        /// <summary>Melt a soldier at the Forge: a share of its cost back, scaled by its HP fraction (§4.3).</summary>
        public static void MeltDown(EntityManager em, Entity unit, Entity forge)
        {
            if (!FeraldisOrders.CanMelt(em, unit)) return;
            var faction = em.GetComponentData<FactionTag>(unit).Value;
            float hpFrac = 1f;
            if (em.HasComponent<Health>(unit))
            {
                var h = em.GetComponentData<Health>(unit);
                hpFrac = h.Max > 0 ? math.saturate(h.Value / (float)h.Max) : 0f;
            }
            float share = FeraldisEconomy.Cfg.meltRefundShare * hpFrac;
            var c = UnitCost(em, unit);
            var refund = Cost.Of(
                supplies: Mathf.FloorToInt(c.Supplies * share),
                iron: Mathf.FloorToInt(c.Iron * share),
                veilstone: Mathf.FloorToInt(c.Veilstone * share));
            if (!refund.IsZero) FactionEconomy.Add(em, faction, refund, IncomeSource.Refund);
            KillOwn(em, unit);
        }

        /// <summary>Religion pts a sacrifice of this unit pays (§5, Religion.md §7):
        /// its whole cost x sacrificePtsPerCost, at least 1.</summary>
        public static int SacrificePoints(EntityManager em, Entity unit)
        {
            var c = UnitCost(em, unit);
            return Mathf.Max(1, Mathf.RoundToInt((c.Supplies + c.Iron + c.Veilstone) * FeraldisEconomy.Cfg.sacrificePtsPerCost));
        }

        /// <summary>
        /// Bank drawn-blood pts for a Feraldis faction through the escalating
        /// RP ladder (FactionReligionPointsHelper.AddKillPoints) — no Altar
        /// or Temple involved — and tell its player about a new RP.
        /// </summary>
        public static int PayBloodPoints(EntityManager em, Faction faction, int pts)
        {
            int gained = FactionReligionPointsHelper.AddKillPoints(em, faction, pts);
            if (gained > 0 && faction == GameSettings.LocalPlayerFaction)
                SimSignals.Notify(string.Format(
                    TheWaningBorder.Core.Localization.Loc.T("+{0} Religion Point — blood drawn"), gained));
            return gained;
        }

        /// <summary>A slave sacrificed where it stands: a blood pool, and religion points (§5).</summary>
        public static void FieldSacrifice(EntityManager em, Entity slave)
        {
            if (!em.HasComponent<SlaveTag>(slave) || !em.HasComponent<LocalTransform>(slave)) return;
            var cfg = FeraldisEconomy.Cfg;
            Vector3 p = em.GetComponentData<LocalTransform>(slave).Position;
            if (em.HasComponent<FactionTag>(slave))
            {
                var faction = em.GetComponentData<FactionTag>(slave).Value;
                PayBloodPoints(em, faction, SacrificePoints(em, slave));
            }
            BloodMap.AddBlood(p, cfg.fieldSacrificeBlood);
            int ring = Mathf.Max(0, cfg.fieldSacrificeRing);
            for (int i = 0; i < ring; i++)
            {
                float a = i * (2f * Mathf.PI / ring);
                BloodMap.AddBlood(p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 3f, cfg.fieldSacrificeBlood);
            }
            KillOwn(em, slave);
        }
    }
}
