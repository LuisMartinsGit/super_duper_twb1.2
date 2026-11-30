// LitharchService.cs
// A LITHARCH SERVES ONE SECT (docs/Design/Sects.md § The Litharch's ward,
// decision 125, 2026-11-29). Each Litharch chooses, once, one of the sects its
// player has adopted. The choice is for that Litharch's life: it gains that
// sect's ward (SectWards) and can never plant another sect's. A player who
// wants two kinds of ward trains two Litharchs.
//
// The choice is simulation state, so it travels as a lockstep command
// (CommandRouter.IssueLitharchServe) and is applied here on every peer.

using System.Collections.Generic;
using Unity.Entities;
using TheWaningBorder.Economy;
using TheWaningBorder.Abilities;

/// <summary>The sect a Litharch serves: SectConfig index + 1 (0 = none yet).
/// Added when the choice is made.</summary>
public struct LitharchService : IComponentData
{
    public byte Sect;
}

namespace TheWaningBorder.Sects
{
    public static class LitharchServiceRules
    {
        /// <summary>The sect this unit serves, or null.</summary>
        public static string ServedSect(EntityManager em, Entity unit)
        {
            if (!em.Exists(unit) || !em.HasComponent<LitharchService>(unit)) return null;
            int s = em.GetComponentData<LitharchService>(unit).Sect;
            return s > 0 ? SectConfig.IdAt(s - 1) : null;
        }

        /// <summary>Null when <paramref name="unit"/> may take up
        /// <paramref name="sectId"/>'s service; otherwise why not.</summary>
        public static string Refusal(EntityManager em, Entity unit, string sectId)
        {
            if (!em.Exists(unit) || !em.HasComponent<LitharchTag>(unit) || !em.HasComponent<FactionTag>(unit))
                return "Only a Litharch can serve a sect";
            if (ServedSect(em, unit) != null) return "This Litharch already serves a sect";
            if (!SectWards.TryKindOf(sectId, out _) || !SectConfig.IsInEdition(sectId))
                return "That sect has no ward";
            if (!SectQuery.IsAdopted(em, em.GetComponentData<FactionTag>(unit).Value, sectId))
                return "Adopt that sect at the Temple first";
            return null;
        }

        /// <summary>The sects this Litharch could take up now (none once it
        /// serves), in SectConfig order.</summary>
        public static void Choices(EntityManager em, Entity unit, List<string> into)
        {
            into.Clear();
            if (!em.Exists(unit) || !em.HasComponent<LitharchTag>(unit) || ServedSect(em, unit) != null) return;
            for (int i = 0; i < SectConfig.AllSectIds.Length; i++)
                if (Refusal(em, unit, SectConfig.AllSectIds[i]) == null) into.Add(SectConfig.AllSectIds[i]);
        }

        /// <summary>Take up the service: the executor every peer runs. False
        /// (nothing changed) when refused.</summary>
        public static bool Serve(EntityManager em, Entity unit, string sectId)
        {
            if (Refusal(em, unit, sectId) != null) return false;
            SectWards.TryKindOf(sectId, out var kind);
            var service = new LitharchService { Sect = (byte)(SectConfig.IndexOf(sectId) + 1) };
            if (em.HasComponent<LitharchService>(unit)) em.SetComponentData(unit, service);
            else em.AddComponentData(unit, service);
            AbilityAssignment.AddAbility(em, unit, AbilityCatalog.IndexOf(SectWards.CardName(kind)));
            return true;
        }
    }
}
