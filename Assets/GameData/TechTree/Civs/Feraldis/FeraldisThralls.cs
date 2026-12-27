// FeraldisThralls.cs
// Creators of the Thralls of the Halls of Arrows, Wheels and Stones; the Hall of
// Blood's is FeraldisSpearman (docs/Design/Age_1_Feraldis.md § Thralls). Stats are
// each unit's SO.

using TheWaningBorder.Data;
using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class FeraldisThralls
    {
        public const string Hurler = "Feraldis_ThrallHurler";
        public const string Rider = "Feraldis_ThrallRider";
        public const string Hauler = "Feraldis_ThrallHauler";

        public static readonly string[] Ids = { Hurler, Rider, Hauler };

        public static int PresentationId(string id) => id switch { Hurler => 435, Rider => 436, _ => 437 };

        public static UnitClass ClassOf(string id) => id switch
        {
            Hurler => UnitClass.Ranged, Rider => UnitClass.Melee, _ => UnitClass.Siege,
        };

        public static Entity Create(EntityManager em, string id, float3 p, Faction f)
            => EntityBuild.Done(Make(new EmCreator(em), id, p, f));
        public static Entity Create(EntityCommandBuffer ecb, string id, float3 p, Faction f)
            => EntityBuild.Done(Make(new EcbCreator(ecb), id, p, f));

        private static Entity Make<T>(T c, string id, float3 p, Faction f) where T : struct, IEntityCreator
        {
            var def = TechCatalog.Unit(id);
            var e = FeraldisUnitBody.Base(c, def, PresentationId(id), ClassOf(id), p, f,
                id == Hurler ? DamageType.Ranged : id == Hauler ? DamageType.Siege : DamageType.Melee,
                id == Rider ? ArmorType.Cavalry : ArmorType.InfantryLight);
            c.AddComponent<ThrallTag>(e);
            if (id == Hurler) FeraldisUnitBody.Ranged(c, e, def, ShotTrajectory.Low);
            if (id == Rider)
            {
                c.AddComponent<CavalryTag>(e);
                c.AddComponent<FeraldisRaiderTag>(e);   // Ride-By
            }
            if (id == Hauler) c.AddComponent<SiegeTag>(e);
            return e;
        }
    }
}
