// AgeUpUnitSwap.cs
// At age-up every Age 0 unit of the faction becomes its culture's own unit,
// at once and in place (decision 121, 2026-11-26; developer: "all units
// convert instantly").
//
// IN PLACE, not a respawn: the entity keeps its health, orders, stance,
// selection, battalion and research - only what names the unit changes (its
// UnitTypeId, PresentationId and DisplayName). That is sound because a look
// variant has the Age 0 unit's numbers today (CultureGate.LookVariant). If a
// variant's SO ever gets numbers of its own, this is where they must be
// applied to the units that convert. What a variant HAS and the Age 0 unit has
// not (the Runai Scout's balloons) is put on it here.
//
// The new look is the presentation's: it rebuilds those views, with the
// dissolve, on its next frame (PresentationSpawnSystem.RequestViewRebuild).

using Unity.Collections;
using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Data;

namespace TheWaningBorder.Work
{
    public static class AgeUpUnitSwap
    {
        static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<UnitTypeId>(), ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_Units;

        /// <summary>Convert every Age 0 unit of <paramref name="faction"/>
        /// that <paramref name="culture"/> replaces. Idempotent.</summary>
        public static int Convert(EntityManager em, Faction faction, byte culture)
        {
            var q = QC_Units.Get(em, QT_Units);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var ids = q.ToComponentDataArray<UnitTypeId>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                string look = CultureGate.LookVariant(ids[i].Value.ToString(), culture);
                if (look == null || !TechCatalog.TryGetUnit(look, out _)) continue;
                var e = ents[i];
                em.SetComponentData(e, new UnitTypeId { Value = look });
                if (em.HasComponent<PresentationId>(e))
                    em.SetComponentData(e, new PresentationId { Id = TheWaningBorder.Entities.UnitFactory.GetPresentationId(look) });
                if (em.HasComponent<DisplayName>(e))
                    em.SetComponentData(e, new DisplayName { Value = DisplayNames.ForUnitFixed(look) });
                if (look == TheWaningBorder.Entities.RunaiScout.Id) TheWaningBorder.Entities.RunaiScout.Outfit(em, e);
                PresentationSpawnSystem.RequestViewRebuild(e);
                n++;
            }
            if (n > 0) UnityEngine.Debug.Log($"[AgeUp] {faction}: {n} Age 0 units became their culture's.");
            return n;
        }
    }
}
