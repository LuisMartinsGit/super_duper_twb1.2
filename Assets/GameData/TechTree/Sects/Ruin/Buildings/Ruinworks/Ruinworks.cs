// The Sect of Ruin's building (docs/Design/Sects.md § 6). What it does while it
// stands, the extra damage its owner's units do to buildings, is in FeraldisSects.cs.

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class Ruinworks
    {
        public const int PresentationID = 568;
        public const string BuildingId = "Sect_Ruinworks";

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => SectBuilding.Create<RuinworksTag>(em, BuildingId, PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => SectBuilding.Create<RuinworksTag>(ecb, BuildingId, PresentationID, position, faction);
    }
}
