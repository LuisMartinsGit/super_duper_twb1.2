using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Economy;
using static TheWaningBorder.Core.Config.FeraldisConstants;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// Feraldis War Chariot — heavy cavalry that LEAVES A TRAIL OF BLOOD as
    /// it moves (design 2026-08-05 rev.2; replaces the retired Warboar
    /// Rider).
    ///
    /// Strategically it answers the culture's opening problem: every other
    /// route to blood needs something to die first, so a fresh Feraldis
    /// player has no frenzy ground and nowhere to plant a War Totem. A
    /// Chariot can ride out and MANUFACTURE totem ground on the way. That is
    /// why it costs extra population and sits behind the Pasture's second level.
    /// The body is <see cref="UnitSpine"/>; everything comes from the SO.
    /// </summary>
    public static class WarChariot
    {
        public const int PresentationID = 430;   // WarChariot.prefab on its SO

        public static Entity Create(EntityManager em, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));

        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
            => EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Feraldis_WarChariot");
            var e = UnitSpine.Body(creator, def, PresentationID, position, faction,
                UnitClass.Melee, DamageType.Melee, ArmorType.Cavalry);
            creator.AddComponent<CavalryTag>(e);
            creator.AddComponent<FeraldisUnitTag>(e);

            // The signature — BloodTrailSystem paints as it moves.
            creator.AddComponent(e, new BloodTrail
            {
                BloodPerSecond = ChariotTrailBloodPerSecond,
                MinStep = ChariotTrailMinStep,
                LastPos = position,
                HasLast = 0,
            });
            return e;
        }
    }
}
