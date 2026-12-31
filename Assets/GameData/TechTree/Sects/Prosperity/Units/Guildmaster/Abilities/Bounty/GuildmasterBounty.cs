// GuildmasterBounty.cs
// The Guildmaster's level-3 skill, BOUNTY (docs/Design/Sects.md § Sect of Prosperity,
// decision 155): always on. Every enemy unit that dies within the card's radius of him
// pays his player the card's share of what it cost, whoever struck it: its supplies as
// soon as he has the skill, its iron and its veilstone from the hero levels on the card
// (GuildBounty, GuildBountyIron, GuildBountyVeilstone on Bounty.asset). What cost nothing
// pays nothing: soldiers called up for a while, the curse's creatures.
// The sect's own Bounty (ProsperityBounty) is something else: it strikes and marks.
//
// A death is seen once, and this is where: after the blows, before DeathSystem, somebody
// with no health left and no death running yet is dying in this very tick. Life Cling and
// what the Feraldis do in the moment of death keep their man alive, so he pays nothing.
// Whole numbers throughout, so that every machine pays the same.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Sects
{
    public static class GuildmasterBounty
    {
        /// <summary>What one enemy's death pays a Guildmaster of this level.</summary>
        public static Cost PriceOf(EntityManager em, Entity dead, AbilityCard card, int level)
        {
            if (!em.HasComponent<UnitTypeId>(dead)) return default;
            if (!TechCatalog.TryGetUnit(em.GetComponentData<UnitTypeId>(dead).Value.ToString(), out var def)
                || def == null || def.cost == null) return default;
            int share = (int)math.round(card.EffectValue(AbilityEffectKind.GuildBounty));
            return Cost.Of(
                supplies: def.cost.Supplies * share / 100,
                iron: level >= card.EffectValue(AbilityEffectKind.GuildBountyIron, float.MaxValue) ? def.cost.Iron * share / 100 : 0,
                veilstone: level >= card.EffectValue(AbilityEffectKind.GuildBountyVeilstone, float.MaxValue) ? def.cost.Veilstone * share / 100 : 0);
        }

        /// <summary>The Bounty card of this hero, or null while he does not have it yet.</summary>
        public static AbilityCard CardOf(EntityManager em, Entity hero)
        {
            if (!em.HasComponent<UnitAbilities>(hero)) return null;
            var slots = em.GetComponentData<UnitAbilities>(hero);
            for (int s = 0; s < UnitAbilities.Count; s++)
            {
                var card = AbilityCatalog.Get(slots.Get(s));
                if (card != null && card.HasEffect(AbilityEffectKind.GuildBounty) && AbilityQuery.IsUnlocked(em, hero, card)) return card;
            }
            return null;
        }
    }

    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(ProjectileSystem))]
    [UpdateAfter(typeof(MeleeCombatSystem))]
    [UpdateAfter(typeof(RangedCombatSystem))]
    [UpdateBefore(typeof(DeathSystem))]
    public partial class GuildmasterBountySystem : SystemBase
    {
        private EntityQuery _heroes, _dying;

        protected override void OnCreate()
        {
            _heroes = GetEntityQuery(ComponentType.ReadOnly<SectHeroTag>(), ComponentType.ReadOnly<UnitAbilities>(),
                ComponentType.ReadOnly<HeroLevel>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.Exclude<DeathAnimationState>());
            _dying = GetEntityQuery(ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<Health>(),
                ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.Exclude<DeathAnimationState>(), ComponentType.Exclude<TemporarySummon>());
        }

        protected override void OnUpdate()
        {
            if (_heroes.IsEmpty) return;
            var em = EntityManager;

            // Who collects just now. He still does on the tick he falls himself.
            using var heroes = _heroes.ToEntityArray(Allocator.Temp);
            int collectors = 0;
            for (int h = 0; h < heroes.Length; h++) if (GuildmasterBounty.CardOf(em, heroes[h]) != null) collectors++;
            if (collectors == 0) return;

            using var ents = _dying.ToEntityArray(Allocator.Temp);
            using var hps = _dying.ToComponentDataArray<Health>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (hps[i].Value > 0) continue;
                var dead = ents[i];
                if (TransientState.Active<LifeCling>(em, dead) || FeraldisDeathInterceptor.WantsIntercept(em, dead)) continue;
                float3 at = em.GetComponentData<LocalTransform>(dead).Position;
                var side = em.GetComponentData<FactionTag>(dead).Value;
                for (int h = 0; h < heroes.Length; h++)
                {
                    var hero = heroes[h];
                    var me = em.GetComponentData<FactionTag>(hero).Value;
                    if (!Alliances.AreHostile(me, side)) continue;
                    var card = GuildmasterBounty.CardOf(em, hero);
                    if (card == null) continue;
                    float3 his = em.GetComponentData<LocalTransform>(hero).Position;
                    if (math.distancesq(at.xz, his.xz) > card.Radius * card.Radius) continue;
                    var pay = GuildmasterBounty.PriceOf(em, dead, card, em.GetComponentData<HeroLevel>(hero).Value);
                    if (pay.IsZero) continue;
                    FactionEconomy.Add(em, me, pay, IncomeSource.Loot);
                    SimSignals.Gain(at, me, pay);
                    GuildmasterSignals.Post(GuildmasterSignals.Kind.Paid, hero, dead, at, pay);
                }
            }
        }
    }
}
