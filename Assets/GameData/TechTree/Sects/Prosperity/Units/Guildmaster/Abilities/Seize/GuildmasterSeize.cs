// GuildmasterSeize.cs
// The Guildmaster's level-10 game ender, SEIZE (docs/Design/Sects.md § Sect of Prosperity,
// docs/Design/Heroes.md § 3, decision 155): he opens the vault, and the enemy soldiers
// nearest to him, as many as the effect's value and no further off than the card's radius,
// are his player's for good, with the health they have. What their arms are worth goes by
// their new master's research from then on (EquipmentTierSystem), as for all his soldiers.
//
// WHO IS NOT FOR SALE (ForSale): what belongs to more than its owner. A hero; a great unit,
// which lives and dies with the hall that drew it; the curse's own, and whom the curse has
// taken; Workers and Scouts; a caravan and its guards; soldiers called up for a while; who
// stands on a wall or serves an engine there; whom nobody commands just now.
//
// Whoever is bought drops what his old master had told him, leaves his formation, and is
// rid of what was done to him: his new master may be the one who did it. The nearest first,
// of two equally near the one with the lower network number, so that every machine buys the
// same men.

using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Navigation;

namespace TheWaningBorder.Sects
{
    public static class GuildmasterSeize
    {
        /// <summary>Is there anybody he could buy? A cast with nobody there is not begun, and costs nothing.</summary>
        public static bool AnybodyNear(EntityManager em, Entity hero, AbilityCard card) => HowMany(em, hero, card) > 0;

        /// <summary>How many there are whom he could buy, be it more than he pays for (the computer player's question).</summary>
        public static int HowMany(EntityManager em, Entity hero, AbilityCard card)
        {
            using var near = Offers(em, hero, card);
            return near.Length;
        }

        public static int Take(EntityManager em, Entity hero, AbilityCard card, int most)
        {
            using var offers = Offers(em, hero, card);
            var me = em.GetComponentData<FactionTag>(hero).Value;
            int n = math.min(math.max(0, most), offers.Length);
            for (int i = 0; i < n; i++)
            {
                var unit = offers[i].Unit;
                TurnOver(em, unit, me);
                GuildmasterSignals.Post(GuildmasterSignals.Kind.Seized, hero, unit, em.GetComponentData<LocalTransform>(unit).Position);
            }
            if (n == 0)
            {
                // They have all gone while he opened the vault.
                AbilityCooldownUtil.Refund(em, hero, card);
                return 0;
            }
            SimSignals.Announce(string.Format(Loc.T("{0} OPENS THE VAULT — {1} enemy soldiers change sides!"), me, n));
            SimSignals.Ping(em.GetComponentData<LocalTransform>(hero).Position, SimPingKind.Combat, 20f, big: true);
            return n;
        }

        private struct Offer : IComparable<Offer>
        {
            public float Far;
            public long Number;
            public Entity Unit;
            public int CompareTo(Offer o) => Far != o.Far ? Far.CompareTo(o.Far) : Number.CompareTo(o.Number);
        }

        private static NativeList<Offer> Offers(EntityManager em, Entity hero, AbilityCard card)
        {
            float3 at = em.GetComponentData<LocalTransform>(hero).Position;
            using var near = SectHeroAbilities.UnitsNear(em, at, card.Radius, em.GetComponentData<FactionTag>(hero).Value, hostile: true);
            var list = new NativeList<Offer>(near.Length, Allocator.Temp);
            for (int i = 0; i < near.Length; i++)
                if (ForSale(em, near[i]))
                    list.Add(new Offer
                    {
                        Unit = near[i],
                        Far = math.distancesq(em.GetComponentData<LocalTransform>(near[i]).Position.xz, at.xz),
                        Number = StableOrder.KeyOf(em, near[i]),
                    });
            list.Sort();
            return list;
        }

        public static bool ForSale(EntityManager em, Entity unit)
        {
            var kind = em.GetComponentData<UnitTag>(unit).Class;
            if (kind == UnitClass.Worker || kind == UnitClass.Economy || kind == UnitClass.Scout) return false;
            if (em.GetComponentData<FactionTag>(unit).Value == Faction.Border || em.HasComponent<BorderUnitTag>(unit)) return false;
            if (em.HasComponent<HeroLevel>(unit) || em.HasComponent<GreatUnit>(unit) || em.HasComponent<TemporarySummon>(unit)) return false;
            if (em.HasComponent<CaravanTag>(unit) || em.HasComponent<RunaiEscort>(unit) || em.HasComponent<RunaiTraderWarrior>(unit)) return false;
            if (em.HasComponent<EmplacedEngineTag>(unit) || em.HasComponent<StationaryAutoFire>(unit) || CombatDamageHelper.OnWallTop(em, unit)) return false;
            if (em.HasComponent<NotControllableTag>(unit) || em.HasComponent<ExitingBuilding>(unit)) return false;
            if (em.HasComponent<LayerTraversalState>(unit) || em.HasComponent<TheWaningBorder.Entities.Launched>(unit)) return false;
            return !TransientState.Active<DeathAnimationState>(em, unit);
        }

        private static void TurnOver(EntityManager em, Entity unit, Faction me)
        {
            // His old master's orders, while they are still his old master's.
            CommandCleanup.ClearWorkOrders(em, unit);
            CommandCleanup.ClearCombat(em, unit);
            CommandCleanup.ClearMovement(em, unit);
            CommandCleanup.ClearPatrol(em, unit);
            if (em.HasBuffer<QueuedCommand>(unit)) em.GetBuffer<QueuedCommand>(unit).Clear();
            if (em.HasComponent<QueuedAttackTarget>(unit)) em.RemoveComponent<QueuedAttackTarget>(unit);
            TransientState.Clear<CommandQueueActive>(em, unit);
            TransientState.Clear<QueuedMoveStep>(em, unit);
            TransientState.Clear<FormationMemberState>(em, unit);
            TransientState.Clear<FormationSpeedOverride>(em, unit);
            TransientState.Clear<FormationSlotMemory>(em, unit);
            TransientState.Clear<AbilityCastState>(em, unit);
            TransientState.Clear<AbilityActivated>(em, unit);
            TransientState.Clear<LastAttackerEntity>(em, unit);
            TransientState.Clear<GarrisonApproach>(em, unit);
            // Nor does he keep his stance or his quarrels: UnitStanceSystem gives him what everybody begins with.
            TransientState.Clear<HoldPositionTag>(em, unit);
            TransientState.Clear<UnitStance>(em, unit);
            TransientState.Clear<UnitEngagement>(em, unit);
            GuildmasterLargesse.Free(em, unit, resume: false);
            if (em.HasComponent<DesiredDestination>(unit)) em.SetComponentData(unit, new DesiredDestination { Has = 0 });
            if (TransientState.Active<GuardPoint>(em, unit))
                em.SetComponentData(unit, new GuardPoint { Position = em.GetComponentData<LocalTransform>(unit).Position, Has = 1 });

            em.SetComponentData(unit, new FactionTag { Value = me });
            GuildmasterRestock.Harm(em, unit, take: true);
            PresentationSpawnSystem.RequestViewRebuild(unit);       // his body, in his new master's colour
        }
    }
}
