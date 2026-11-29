// AlanthorWorker.cs
// Alanthor's Worker (decision 121, 2026-11-26): its own SO (Alanthor_Worker.asset beside
// this file), today with the Age 0 Worker's numbers - only the look differs.
// Built by the Worker factory from this SO; every rule that names "Worker"
// applies to it (CultureGate.BaseUnit). Age 0 Workers on the field become this
// unit at age-up (AgeUpUnitSwap).

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class AlanthorWorker
    {
        public const string Id = "Alanthor_Worker";
        public const int PresentationID = 600;

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => Worker.CreateAs(em, Id, PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => Worker.CreateAs(ecb, Id, PresentationID, position, faction);
    }
}
