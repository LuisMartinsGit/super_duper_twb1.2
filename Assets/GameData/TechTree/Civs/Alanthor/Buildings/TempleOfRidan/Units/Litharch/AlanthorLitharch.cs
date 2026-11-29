// AlanthorLitharch.cs
// Alanthor's Litharch (decision 121, 2026-11-26): its own SO (Alanthor_Litharch.asset beside
// this file), today with the Age 0 Litharch's numbers - only the look differs.
// Built by the Litharch factory from this SO; every rule that names "Litharch"
// applies to it (CultureGate.BaseUnit). Age 0 Litharchs on the field become this
// unit at age-up (AgeUpUnitSwap).

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class AlanthorLitharch
    {
        public const string Id = "Alanthor_Litharch";
        public const int PresentationID = 602;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => Litharch.CreateAs(em, Id, PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => Litharch.CreateAs(ecb, Id, PresentationID, position, faction);
    }
}
