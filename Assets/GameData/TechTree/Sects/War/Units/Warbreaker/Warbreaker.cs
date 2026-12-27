// The Warbreaker — Sect of War's unit lever (task-063 spec, Lv I:
// "heavy elite"). A frontline bruiser with well-above-line HP and
// damage but slow feet. The spec's Challenge taunt (forces enemies in
// radius onto the Warbreaker) needs TargetingSystem support and lands
// with the War sect's Lv II/III pass. Trained at the Temple of Ridan
// once War is adopted. The body is SectUnitSpine, all from the SO.

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    public static class Warbreaker
    {
        public const int PresentationID = 407; // 388-403 taken; see PresentationSpawnSystem table

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var e = SectUnitSpine.Create(creator, "Sect_Warbreaker", PresentationID, position, faction);
            creator.AddComponent<WarbreakerTrait>(e);
            return e;
        }
    }
}
