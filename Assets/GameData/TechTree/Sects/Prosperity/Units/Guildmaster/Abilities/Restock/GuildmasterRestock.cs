// GuildmasterRestock.cs
// The Guildmaster's level-6 skill, RESTOCK (docs/Design/Sects.md § Sect of Prosperity,
// decision 155): the staff comes down, the vault opens, and his side's units within the
// card's radius, he among them, get the effect's value of health back and are rid of
// everything an enemy has put on them.
//
// WHAT AN ENEMY CAN PUT ON A UNIT stands in one list, Harm: a new thing of that kind
// belongs in it. Not in it: what the ground does (cursed ground, fire one stands in:
// it would come back at once), and what somebody has done to himself (Full Gallop's
// price, a Reckless Attack's).

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;

namespace TheWaningBorder.Sects
{
    public static class GuildmasterRestock
    {
        /// <summary>By himself he does it when so many need it.</summary>
        private const int Enough = 3;

        /// <summary>Does it pay to open the vault now (HeroAutoCastSystem)?</summary>
        public static bool Needed(EntityManager em, Entity hero, AbilityCard card)
        {
            int gives = (int)math.round(card.EffectValue(AbilityEffectKind.GuildRestock));
            using var near = Near(em, hero, card);
            int need = 0;
            for (int i = 0; i < near.Length; i++)
            {
                var hp = em.GetComponentData<Health>(near[i]);
                if (hp.Max - hp.Value >= gives || Harm(em, near[i], take: false)) need++;
            }
            return need >= Enough;
        }

        public static void Apply(EntityManager em, Entity hero, AbilityCard card, float health)
        {
            int gives = math.max(0, (int)math.round(health));
            using var near = Near(em, hero, card);
            for (int i = 0; i < near.Length; i++)
            {
                var unit = near[i];
                bool rid = Harm(em, unit, take: true);      // first: a Lancet would take the health back
                var hp = em.GetComponentData<Health>(unit);
                bool mended = hp.Value < hp.Max;
                if (mended)
                {
                    TheWaningBorder.Rendering.UnitHealVfx.Shown(unit);      // his gold shows it (GuildmasterGold)
                    hp.Value = math.min(hp.Max, hp.Value + gives);
                    em.SetComponentData(unit, hp);
                }
                if (rid || mended)
                    GuildmasterSignals.Post(GuildmasterSignals.Kind.Restocked, hero, unit, em.GetComponentData<LocalTransform>(unit).Position);
            }
        }

        private static NativeList<Entity> Near(EntityManager em, Entity hero, AbilityCard card)
            => SectHeroAbilities.UnitsNear(em, em.GetComponentData<LocalTransform>(hero).Position, card.Radius,
                                           em.GetComponentData<FactionTag>(hero).Value, hostile: false);

        /// <summary>Is there anything on him that an enemy has put there? With <paramref name="take"/> it is gone afterwards.</summary>
        public static bool Harm(EntityManager em, Entity unit, bool take)
        {
            bool any = false;
            any |= Mark<SpellDebuff>(em, unit, take);            // slowed: a Stasis Bolt, a Leap, a drain
            any |= Mark<Condemned>(em, unit, take);              // takes more damage
            any |= Mark<MarkedForSentence>(em, unit, take);
            any |= Mark<CatalogedMark>(em, unit, take);
            any |= Mark<BountyMarked>(em, unit, take);           // a price on his head
            any |= Mark<Lanced>(em, unit, take);                 // bleeds and cannot be healed
            any |= Mark<Taunted>(em, unit, take);
            any |= Mark<Chained>(em, unit, take);                // suffers with others
            if (TransientState.Active<SectHaste>(em, unit) && em.GetComponentData<SectHaste>(unit).Multiplier < 1f)
                any |= Mark<SectHaste>(em, unit, take);          // his blows are slowed
            any |= Plain<Bleeding>(em, unit, take);
            any |= Plain<AshBurn>(em, unit, take);               // burns wherever he goes
            any |= Plain<CodexFrozen>(em, unit, take);           // his cooldowns stand still
            if (TransientState.Active<SectBlinded>(em, unit))
            {
                any = true;
                if (take)
                {
                    // Whoever took his sight gives it back when the time is up: it is up.
                    var blind = em.GetComponentData<SectBlinded>(unit);
                    blind.TimeRemaining = 0f;
                    em.SetComponentData(unit, blind);
                }
            }
            if (TransientState.Active<SectDisordered>(em, unit))
            {
                any = true;
                if (take)
                {
                    if (em.GetComponentData<SectDisordered>(unit).AddedNoControl != 0 && em.HasComponent<NotControllableTag>(unit))
                        em.RemoveComponent<NotControllableTag>(unit);
                    TransientState.Clear<SectDisordered>(em, unit);
                }
            }
            if (take ? GuildmasterLargesse.Free(em, unit, resume: true) : GuildmasterLargesse.IsDrawn(em, unit)) any = true;
            return any;
        }

        private static bool Mark<T>(EntityManager em, Entity unit, bool take) where T : unmanaged, IComponentData, IEnableableComponent
        {
            if (!TransientState.Active<T>(em, unit)) return false;
            if (take) TransientState.Clear<T>(em, unit);
            return true;
        }

        private static bool Plain<T>(EntityManager em, Entity unit, bool take) where T : unmanaged, IComponentData
        {
            if (!em.HasComponent<T>(unit)) return false;
            if (take) em.RemoveComponent<T>(unit);
            return true;
        }
    }
}
