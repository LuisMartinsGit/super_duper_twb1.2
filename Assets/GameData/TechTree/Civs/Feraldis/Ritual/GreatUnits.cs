// GreatUnits.cs
// Creators of the five Feraldis great units (docs/Design/Age_1_Feraldis.md,
// amendment 2026-12-20). Stats are each unit's SO; what it does as a great
// unit is its ritual in Rituals.asset.

using TheWaningBorder.Data;
using TheWaningBorder.Feraldis;
using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class GreatUnits
    {
        public const string Berserker = "Feraldis_UndeadBerserker";
        public const string ArrowEngine = "Feraldis_ArrowEngine";
        public const string Chariot = "Feraldis_MechanicalChariot";
        public const string SiegeEngine = "Feraldis_SiegeEngine";
        public const string Giant = "Feraldis_SpecialGiant";

        public static readonly string[] Ids = { Berserker, ArrowEngine, Chariot, SiegeEngine, Giant };

        public static int PresentationId(string id) => id switch
        {
            Berserker => 460, ArrowEngine => 461, Chariot => 462, SiegeEngine => 463, _ => 464,
        };

        public static UnitClass ClassOf(string id) => id switch
        {
            ArrowEngine => UnitClass.Ranged, SiegeEngine => UnitClass.Siege, _ => UnitClass.Melee,
        };

        public static Entity Create(EntityManager em, string id, float3 p, Faction f)
            => EntityBuild.Done(Make(new EmCreator(em), id, p, f));
        public static Entity Create(EntityCommandBuffer ecb, string id, float3 p, Faction f)
            => EntityBuild.Done(Make(new EcbCreator(ecb), id, p, f));

        private static Entity Make<T>(T c, string id, float3 p, Faction f) where T : struct, IEntityCreator
        {
            var def = TechCatalog.Unit(id);
            var e = FeraldisUnitBody.Base(c, def, PresentationId(id), ClassOf(id), p, f, DamageType.Melee, ArmorType.InfantryHeavy);
            if (id == ArrowEngine) FeraldisUnitBody.Ranged(c, e, def, ShotTrajectory.Low);
            if (id == SiegeEngine)
            {
                FeraldisUnitBody.Ranged(c, e, def, ShotTrajectory.High);
                c.AddComponent<SiegeTag>(e);
                c.AddComponent<CatapultTag>(e);
                c.AddComponent(e, new AOEShooterData { Radius = def.aoeRadius });
            }

            var ritual = Rituals.DefOfUnit(id);
            float glow = BoundBindings.Cfg.baseGlow;
            c.AddComponent(e, new BoundGlow
            {
                Value = 0f, Max = glow, LastHealth = (int)def.hp, SpeedMult = 1f, DamageMult = 1f, Unravel = 1,
            });
            c.AddComponent(e, default(BoundLoadout));
            c.AddComponent(e, default(BoundTimers));
            c.AddComponent(e, default(RuneState));
            c.AddComponent(e, new BoundBase { Drain = ritual.drain });
            c.AddComponent(e, new GreatUnit { ClaimWeight = (byte)ritual.claimWeight, LastPosition = p });
            return e;
        }
    }
}
