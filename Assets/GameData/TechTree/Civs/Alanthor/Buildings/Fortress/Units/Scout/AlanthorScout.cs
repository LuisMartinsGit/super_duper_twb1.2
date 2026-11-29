// AlanthorScout.cs
// Alanthor's Scout (decision 121, 2026-11-26): its own SO (Alanthor_Scout.asset beside
// this file), today with the Age 0 Scout's numbers - only the look differs.
// Built by the Scout factory from this SO; every rule that names "Scout"
// applies to it (CultureGate.BaseUnit). Age 0 Scouts on the field become this
// unit at age-up (AgeUpUnitSwap).

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class AlanthorScout
    {
        public const string Id = "Alanthor_Scout";
        public const int PresentationID = 601;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => Scout.CreateAs(em, Id, PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => Scout.CreateAs(ecb, Id, PresentationID, position, faction);
    }
}
