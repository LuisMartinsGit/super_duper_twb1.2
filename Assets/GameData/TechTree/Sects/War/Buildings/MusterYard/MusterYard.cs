// The Sect of War's building (docs/Design/Sects.md § 6). What it does while it
// stands, cheaper rituals and revivals, is in FeraldisSects.cs.

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    public static class MusterYard
    {
        public const int PresentationID = 565;

        /// <summary>Building id — the key BuildingFactory, BuildingCosts and
        /// BuildingSizeConfig all agree on.</summary>
        public const string BuildingId = "Sect_MusterYard";


        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => SectBuilding.Create<MusterYardTag>(em, BuildingId, PresentationID, position, faction);

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => SectBuilding.Create<MusterYardTag>(ecb, BuildingId, PresentationID, position, faction);
    }
}
