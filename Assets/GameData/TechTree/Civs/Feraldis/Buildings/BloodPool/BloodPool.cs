// BloodPool.cs
// The Feraldis Blood Pool: draws in the blood around it, takes slaves, and
// refuels the great units beside it (docs/Design/Age_1_Feraldis.md, amendment
// 2026-12-20). RitualSystem runs it; the numbers are Rituals.asset.

using TheWaningBorder.Data;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Entities
{
    public static class BloodPool
    {
        public const string BuildingId = TheWaningBorder.Feraldis.Rituals.BloodPoolId;
        public const int PresentationID = 582;

        public static Entity Create(EntityManager em, float3 p, Faction f) => EntityBuild.Done(Make(new EmCreator(em), p, f));
        public static Entity Create(EntityCommandBuffer ecb, float3 p, Faction f) => EntityBuild.Done(Make(new EcbCreator(ecb), p, f));

        private static Entity Make<T>(T c, float3 p, Faction f) where T : struct, IEntityCreator
        {
            var def = TechCatalog.Building(BuildingId);
            var grid = BuildingSizeConfig.GetSize(BuildingId);
            var e = c.CreateEntity();
            c.AddComponent(e, new PresentationId { Id = PresentationID });
            c.AddComponent(e, LocalTransform.FromPositionRotationScale(p, quaternion.identity, 1f));
            c.AddComponent(e, new FactionTag { Value = f });
            c.AddComponent(e, new BuildingTag { IsBase = 0 });
            c.AddComponent(e, new Health { Value = (int)def.hp, Max = (int)def.hp });
            c.AddComponent(e, new LineOfSight { Radius = def.lineOfSight });
            c.AddComponent(e, new Radius { Value = BuildingSizeConfig.GetLegacyRadius(grid) });
            c.AddComponent(e, new BuildingSize { Width = grid.x, Height = grid.y });
            c.AddComponent(e, new ArmorTypeData { Value = ArmorType.StructureHuman });
            c.AddComponent(e, new Defense
            {
                Melee = def.defense.melee, Ranged = def.defense.ranged, Siege = def.defense.siege, Magic = def.defense.magic,
            });
            c.AddComponent<BloodPoolTag>(e);
            c.AddComponent(e, default(BloodPoolState));
            return e;
        }
    }
}
