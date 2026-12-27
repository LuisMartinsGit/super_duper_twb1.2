// The Sect of Wrath's building (docs/Design/Sects.md § 6). What it does while it
// stands, the anger it gathers from its owner's dead, is in FeraldisSects.cs.

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class ChainAltar
    {
        public const int PresentationID = 569;
        public const string BuildingId = "Sect_ChainAltar";

        public static Entity Create(EntityManager em, float3 position, Faction faction)
        {
            var e = SectBuilding.Create<ChainAltarTag>(em, BuildingId, PresentationID, position, faction);
            em.AddComponentData(e, default(AltarGrief));
            return e;
        }

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
        {
            var e = SectBuilding.Create<ChainAltarTag>(ecb, BuildingId, PresentationID, position, faction);
            ecb.AddComponent(e, default(AltarGrief));
            return e;
        }
    }
}
