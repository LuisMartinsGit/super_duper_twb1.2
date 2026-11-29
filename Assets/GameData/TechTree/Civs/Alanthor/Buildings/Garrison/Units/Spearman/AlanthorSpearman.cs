// AlanthorSpearman.cs
// Alanthor's Spearman (decision 121, 2026-11-26): its own SO (Alanthor_Spearman.asset beside
// this file), today with the Age 0 Spearman's numbers - only the look differs.
// Built by the Spearman factory from this SO; every rule that names "Spearman"
// applies to it (CultureGate.BaseUnit). Age 0 Spearmans on the field become this
// unit at age-up (AgeUpUnitSwap).

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class AlanthorSpearman
    {
        public const string Id = "Alanthor_Spearman";
        public const int PresentationID = 603;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => Spearman.CreateAs(em, Id, PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => Spearman.CreateAs(ecb, Id, PresentationID, position, faction);
    }
}
