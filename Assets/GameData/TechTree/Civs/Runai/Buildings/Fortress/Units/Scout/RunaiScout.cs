// RunaiScout.cs
// The Runai Scout (decision 153, 2026-12-29): the Age 0 Scout with its own SO
// (Scout.asset beside this file), and balloons. It sends one across the map when told
// to (Abilities/SendBalloon) and, once Scouting Balloons is researched, leaves one
// behind now and then (Balloon/ScoutBalloonSystem). docs/Design/Age_1_Runai.md § 6.7
//
// Every rule that names "Scout" applies to it (CultureGate.BaseUnit). Age 0 Scouts on
// the field become this unit at age-up (AgeUpUnitSwap), which is why what sets it apart
// can also be put on a Scout that is already there: Outfit.

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Abilities;

namespace TheWaningBorder.Entities
{
    public static class RunaiScout
    {
        public const string Id = "Runai_Scout";
        /// <summary>Drawn as the Alanthor's Scout: the same rider for both.</summary>
        public const int PresentationID = AlanthorScout.PresentationID;
        public const string SendBalloon = "Send Balloon";

        public static Entity Create(EntityManager em, float3 position, Faction faction)
        {
            var e = Scout.CreateAs(em, Id, PresentationID, position, faction);
            EntityBuild.Add(em, e, default(ScoutBalloonDrop));
            return e;
        }

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
        {
            var e = Scout.CreateAs(ecb, Id, PresentationID, position, faction);
            EntityBuild.Add(ecb, e, default(ScoutBalloonDrop));
            return e;
        }

        /// <summary>An Age 0 Scout that has just become this unit: what a new one is
        /// created with and it does not have yet.</summary>
        public static void Outfit(EntityManager em, Entity scout)
        {
            AbilityAssignment.AddAbility(em, scout, AbilityCatalog.IndexOf(SendBalloon));
            if (!em.HasComponent<ScoutBalloonDrop>(scout)) em.AddComponentData(scout, default(ScoutBalloonDrop));
        }
    }
}
