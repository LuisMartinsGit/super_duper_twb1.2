// The Sect of Ash's building (docs/Design/Sects.md § 6). What it does while it
// stands, heat that burns enemies at its foot, and the half damage fire does to its owner's units, is in FeraldisSects.cs.

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class AshPyre
    {
        public const int PresentationID = 567;
        public const string BuildingId = "Sect_AshPyre";

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => SectBuilding.Create<AshPyreTag>(em, BuildingId, PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => SectBuilding.Create<AshPyreTag>(ecb, BuildingId, PresentationID, position, faction);
    }
}
