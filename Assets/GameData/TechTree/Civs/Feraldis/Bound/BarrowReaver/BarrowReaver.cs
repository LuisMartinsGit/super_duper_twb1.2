using TheWaningBorder.Data;
using TheWaningBorder.Feraldis;
using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    /// <summary>The Barrow Reaver, the first of the Bound
    /// (docs/Design/Feraldis_The_Bound.md). Prototype: no building trains it.</summary>
    public static class BarrowReaver
    {
        public const string Id = "Feraldis_BarrowReaver";
        public const int PresentationID = 429;

        public static Entity Create(EntityManager em, float3 p, Faction f) => EntityBuild.Done(Make(new EmCreator(em), p, f));
        public static Entity Create(EntityCommandBuffer ecb, float3 p, Faction f) => EntityBuild.Done(Make(new EcbCreator(ecb), p, f));

        private static Entity Make<T>(T c, float3 p, Faction f) where T : struct, IEntityCreator
        {
            var def = TechCatalog.Unit(Id);
            var e = FeraldisUnitBody.Base(c, def, PresentationID, UnitClass.Melee, p, f, DamageType.Melee, ArmorType.InfantryHeavy);
            float glow = BoundBindings.Cfg.baseGlow;
            c.AddComponent(e, new BoundGlow { Value = glow, Max = glow, LastHealth = (int)def.hp, SpeedMult = 1f, DamageMult = 1f });
            c.AddComponent(e, default(BoundLoadout));
            c.AddComponent(e, default(BoundTimers));
            c.AddComponent(e, default(BoundBase));
            return e;
        }
    }
}
