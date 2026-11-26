// The Tinker — Sect of Renewal's unit lever (task-063 spec, Lv I:
// "field repair worker (slow), cannot fight"). Implemented as a Worker
// variant: keeps CanBuild so the existing construction/repair systems
// drive it, drops WorkerTag so it never mines. Every value is its own SO's. Trained at the Temple
// of Ridan once Renewal is adopted.

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class Tinker
    {
        public const int PresentationID = 405; // 388-403 taken; see PresentationSpawnSystem table

        // A worker body from the Tinker's own SO, without WorkerTag.
        public static Entity Create(EntityManager em, float3 position, Faction faction)
        {
            var e = Worker.CreateAs(em, "Sect_Tinker", PresentationID, position, faction);
            if (em.HasComponent<WorkerTag>(e)) em.RemoveComponent<WorkerTag>(e);
            return e;
        }

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
        {
            var e = Worker.CreateAs(ecb, "Sect_Tinker", PresentationID, position, faction);
            ecb.RemoveComponent<WorkerTag>(e);
            return e;
        }
    }
}
