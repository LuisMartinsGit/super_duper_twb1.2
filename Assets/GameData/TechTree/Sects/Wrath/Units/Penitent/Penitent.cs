// The Penitent, hero of the Sect of Wrath (docs/Design/Sects.md § 6). One at a time,
// recruited at the sect's building. Body and numbers from the SO, the hero kit from
// SectUnitSpine; what the abilities do is in Sects/Cultures/Feraldis/FeraldisHeroes.cs.

using TheWaningBorder.Economy;
using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Entities
{
    public static class Penitent
    {
        public const int PresentationID = 473;
        public const string UnitId = "Sect_Penitent";

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(Make(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(Make(new EcbCreator(ecb), position, faction));

        private static Entity Make<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var e = SectUnitSpine.Create(creator, UnitId, PresentationID, position, faction);
            SectUnitSpine.AddHeroKit(creator, e, UnitId, Abilities.UniqueUnitKind.Penitent, SectConfig.Wrath);
            creator.AddComponent(e, default(PenitentPain));                 // Open Wounds, Give Back
            creator.AddBuffer<AccountRow>(e);                               // The Full Account
            return e;
        }
    }
}
