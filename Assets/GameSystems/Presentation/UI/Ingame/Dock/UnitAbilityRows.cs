// UnitAbilityRows.cs
// The abilities a unit casts on order, or by itself: what tray A of the dock
// shows of them beside the unit's automatic skills
// (ActionsPanelPrefabBinder.Skills.cs), and what happens when one is clicked.
// (It was a bar of its own, SpellsPanelBinder, until 2026-12-26.)
//
// - King Lexor carries King's Call (passive), Liquid Courage and Honour thy
//   Pledge (docs/Design/Heroes.md § 2), so there is a row PER usable Active; the
//   passives are one line of words.
// - Each row casts ITS OWN SLOT through CommandRouter.IssueUnitAbilitySlot. It
//   used to call IssueUnitAbility, which fires "the first ready active" -
//   precise while a unit had only one, and a coin toss between two different
//   abilities the moment it had two.
// - An ability the unit has not unlocked yet is not drawn at all rather than
//   drawn greyed out: a button the player cannot explain is worse than no
//   button. Not-controllable automatons (Ledger) and heroes cast by themselves;
//   only a hero's level 10 ability is the player's to give.
// - A channelled ability (cast time > 0) shows how far the channel is. A new
//   order, a stun or death breaks it (docs/Design/Spells.md).

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    internal struct UnitAbilityRow
    {
        public string Name, Tooltip, Icon;
        public Entity Caster;
        public int Slot;                 // UnitAbilities slot; -1 on a "serve this sect" row
        public string Serve;             // the sect that row offers (decision 125)
        public bool ByItself;            // nobody has to click it, and nobody can
        public bool Ready;
        public float Left, Total;        // recharging: seconds to go, of how many
        public float Channel;            // 0..1 while it is being cast, else -1
        public System.Action Act;        // something else than casting (the Shardroot's bearer)
        public string State;             // the words under it, in place of "click to use"
        public string Badge;             // the same in a corner of a cell: a number, or seconds
    }

    internal static class UnitAbilityRows
    {
        private const int AbilitySlots = UnitAbilities.Count;   // design uses 1+1 for non-heroes
        /// <summary>Scratch for AbilityQuery.ActiveSlots, reused each poll.</summary>
        private static readonly int[] _slots = new int[AbilitySlots + 4];
        private static readonly List<string> _serve = new List<string>(4);

        /// <summary>Has this unit anything of its own to show here? A Worker's
        /// palette has the tray to itself, and a unit whose actives are drawn as
        /// skills (the horns, the volleys) shows them there.</summary>
        public static bool Has(EntityManager em, Entity e)
            => em.HasComponent<UnitAbilities>(e) && !em.HasComponent<CanBuild>(e)
               && !UnitSkills.DrawsAllActives(em, e)
               && AbilityQuery.ActiveSlots(em, e, _slots) > 0;

        /// <summary>The rows of one unit, in slot order, then the sects a Litharch
        /// may still take up.</summary>
        public static void Collect(EntityManager em, Entity unit, List<UnitAbilityRow> into)
        {
            if (!em.HasComponent<UnitAbilities>(unit) || UnitSkills.DrawsAllActives(em, unit)) return;
            var ua = em.GetComponentData<UnitAbilities>(unit);
            bool notControllable = em.HasComponent<NotControllableTag>(unit);
            bool hero = em.HasComponent<HeroLevel>(unit);
            int count = AbilityQuery.ActiveSlots(em, unit, _slots);
            bool casting = AbilityQuery.TryGetCast(em, unit, out int castSlot, out float castProgress, out float castLeft);
            for (int i = 0; i < count; i++)
            {
                int slot = _slots[i];
                var card = AbilityCatalog.Get(ua.Get(slot));
                if (card == null) continue;
                // The Call and Return to Wagons are the player's to press, on a
                // caravan and on a hero alike, and say who would come.
                bool call = card.IsEscortCall, anybody = true;
                string state = null, words = null, badge = null;
                if (call && !CaravanView.Offer(em, unit, card, out anybody, out state, out badge, out words)) continue;
                bool byItself = !call && (notControllable || (hero && !card.IsUltimate));
                float left = AbilityQuery.CooldownRemaining(em, unit, slot);
                bool channel = casting && castSlot == slot;
                bool theCall = card.HasEffect(AbilityEffectKind.RunaiTheCall);
                into.Add(new UnitAbilityRow
                {
                    Name = Loc.T(card.Name),
                    Icon = IconOf(card),
                    Caster = unit,
                    Slot = slot,
                    ByItself = byItself,
                    Ready = !byItself && left <= 0f && !channel && anybody,
                    Left = left,
                    Total = Mathf.Max(left, card.EffectiveCooldown),
                    Channel = channel ? castProgress : -1f,
                    State = state,
                    Badge = badge,
                    Act = call ? () => CaravanView.Press(unit, slot, theCall) : (System.Action)null,
                    Tooltip = $"<b>{Loc.T(card.Name)}</b>  {SkinText.Tag(Ink.Dim)}{Loc.T("ability")}</color>\n"
                        + (call ? words + "\n" + Loc.T("Cooldown") + " " + Mathf.RoundToInt(card.EffectiveCooldown) + "s" : Describe(card))
                        + (call && !anybody ? "\n<color=#C08040>" + state + "</color>"
                         : byItself ? "\n" + Loc.T("<i>This unit casts it by itself — you cannot trigger it.</i>")
                         : channel ? "\n" + string.Format(Loc.T("casting {0:0.0}s"), castLeft)
                         : left > 0f ? "\n" + string.Format(Loc.T("<color=#C08040>Recharging — {0}s.</color>"), Mathf.CeilToInt(left))
                         : "\n" + Loc.T("<color=#7FB069>Ready.</color>")),
                });
            }
            TheWaningBorder.Sects.LitharchServiceRules.Choices(em, unit, _serve);
            foreach (var sect in _serve)
            {
                string name = string.Format(Loc.T("Serve {0}"), TheWaningBorder.Economy.SectInfo.ShortName(sect));
                into.Add(new UnitAbilityRow
                {
                    Name = name,
                    Icon = SectSigns.Emblem(sect),
                    Caster = unit,
                    Slot = -1,
                    Serve = sect,
                    Ready = !notControllable,
                    Channel = -1f,
                    Tooltip = "<b>" + name + "</b>\n" + TheWaningBorder.Economy.SectInfo.WardText(sect) + "\n"
                        + Loc.T("<color=#C08040>This choice is for this Litharch's life: it will never plant another sect's ward.</color>"),
                });
            }
        }

        /// <summary>The passives of a unit in a few words, and their tooltip.</summary>
        public static string Passives(EntityManager em, Entity unit, out string tooltip)
        {
            tooltip = null;
            if (!em.HasComponent<UnitAbilities>(unit)) return null;
            var ua = em.GetComponentData<UnitAbilities>(unit);
            string names = null;
            for (int sl = 0; sl < AbilitySlots; sl++)
            {
                var c = AbilityCatalog.Get(ua.Get(sl));
                if (c == null || c.Activation != AbilityActivation.Passive) continue;
                string tip = $"<b>{Loc.T(c.Name)}</b>  {SkinText.Tag(Ink.Dim)}{Loc.T("passive")}</color>\n{Describe(c)}";
                names = names == null ? Loc.T(c.Name) : names + ", " + Loc.T(c.Name);
                tooltip = tooltip == null ? tip : tooltip + "\n\n" + tip;
            }
            if (names != null) names = string.Format(Loc.T("Passive: {0}"), names);

            // The sect a Litharch serves for life (decision 125), first of all.
            string served = TheWaningBorder.Sects.LitharchServiceRules.ServedSect(em, unit);
            if (served == null) return names;
            string line = string.Format(Loc.T("Serves {0}"), TheWaningBorder.Economy.SectInfo.ShortName(served));
            string stip = "<b>" + line + "</b>\n" + TheWaningBorder.Economy.SectInfo.WardText(served) + "\n"
                        + Loc.T("<i>For life: this Litharch cannot plant another sect's ward.</i>");
            tooltip = tooltip == null ? stip : stip + "\n\n" + tooltip;
            return names == null ? line : line + "  ·  " + names;
        }

        /// <summary>A pictogram for what an ability does, by its strongest effect.</summary>
        private static string IconOf(AbilityCard c)
        {
            if (c.Effects != null)
                foreach (var e in c.Effects)
                {
                    string s = e.Kind switch
                    {
                        AbilityEffectKind.CleanseGround or AbilityEffectKind.CleansePulse => "candle",
                        AbilityEffectKind.DeployHealingWard => "heart_1",
                        AbilityEffectKind.DeploySectWard => (SectWardKind)(int)e.Value switch
                        {
                            SectWardKind.Lookout => "view",
                            SectWardKind.Bounty => "chest",
                            SectWardKind.Repair => "fix",
                            SectWardKind.Drum => "battle",
                            SectWardKind.Ember => "fire",
                            SectWardKind.Rust => "hammer_2",
                            SectWardKind.Grudge => "fist",
                            _ => "heart_1",
                        },
                        AbilityEffectKind.SummonPledgeArmy or AbilityEffectKind.HeroCallToTheBanners => "flag",
                        AbilityEffectKind.ShardboundFury => "fist",
                        AbilityEffectKind.HeroForeclosure or AbilityEffectKind.HeroWindfall => "bag_1",
                        AbilityEffectKind.HeroStopTheHours => "compass_1",
                        AbilityEffectKind.HeroGreatRewind => "growth",
                        AbilityEffectKind.HeroRealmHolds => "fortress_2",
                        AbilityEffectKind.GuildLargesse => "Guildmaster_Largesse",
                        AbilityEffectKind.GuildBounty => "Guildmaster_Bounty",
                        AbilityEffectKind.GuildRestock => "Guildmaster_Restock",
                        AbilityEffectKind.GuildSeize => "Guildmaster_Seize",
                        AbilityEffectKind.SectStake or AbilityEffectKind.ResourceYieldPct => "anvil",
                        AbilityEffectKind.RevealFog => "view_on",
                        AbilityEffectKind.RunaiSendBalloon => "SendBalloon",
                        AbilityEffectKind.RunaiTheCall => "Runai_TheCall",
                        AbilityEffectKind.RunaiReturnToWagons => "Runai_ReturnToWagons",
                        AbilityEffectKind.WhipHand or AbilityEffectKind.OpenWounds => "attack",
                        AbilityEffectKind.TheCall => "move_spd",
                        AbilityEffectKind.UpAgain => "growth",
                        AbilityEffectKind.TheLastLevy => "battle",
                        AbilityEffectKind.Coalbearer or AbilityEffectKind.Furrow or AbilityEffectKind.Kindle
                            or AbilityEffectKind.TheWorldAlight => "fire",
                        AbilityEffectKind.LooseStones or AbilityEffectKind.Breach => "hammer_2",
                        AbilityEffectKind.StayDown => "block",
                        AbilityEffectKind.LetItFall => "fortress_2",
                        AbilityEffectKind.TakeItOn => "shield",
                        AbilityEffectKind.GiveBack => "fist",
                        AbilityEffectKind.TheFullAccount => "balance_scale",
                        AbilityEffectKind.HpFloor => "heart_1",
                        AbilityEffectKind.FireRatePct => "bow",
                        AbilityEffectKind.ChargeDamagePct or AbilityEffectKind.ChargeBonusFlat => "horseshoe",
                        AbilityEffectKind.AttackPct => "attack",
                        AbilityEffectKind.ArmorPct or AbilityEffectKind.ArmorFlat or AbilityEffectKind.DamageTakenPct => "shield",
                        AbilityEffectKind.MoveSpeedPct => "move_spd",
                        _ => null,
                    };
                    if (s != null) return s;
                }
            return c.Damage > 0f ? "target_1" : "candle";
        }

        /// <summary>
        /// Prose for an ability card. AbilityCard is pure data — there is no
        /// authored description field — so the tooltip is composed from the
        /// same structured effects the ability engine executes. That means it
        /// can never drift from what the ability actually does, and a new
        /// ability that reuses existing effect kinds documents itself.
        /// </summary>
        public static string Describe(AbilityCard card)
        {
            var sb = new System.Text.StringBuilder();

            sb.Append(card.Targeting switch
            {
                AbilityTargeting.SelfCast     => Loc.T("Affects the caster."),
                AbilityTargeting.SingleTarget => card.IsEntityTargeted
                    ? Loc.T(TargetLine(card.TargetKind)) : Loc.T("Targets one unit."),
                AbilityTargeting.Area         => card.HasEffect(AbilityEffectKind.RunaiSendBalloon)
                    ? Loc.T("Pick the way it should fly.") : Loc.T("Targets an area."),
                AbilityTargeting.Aura         => Loc.T("Continuous aura around the caster."),
                AbilityTargeting.Global       => Loc.T("Affects the whole faction."),
                _                             => "",
            });

            if (card.Targeting != AbilityTargeting.SelfCast
                && card.Targeting != AbilityTargeting.Global)
            {
                sb.Append(card.Affects switch
                {
                    AbilityAffects.AlliedCulture      => " " + Loc.T("Allies of your culture."),
                    AbilityAffects.AlliedAll          => " " + Loc.T("All allies."),
                    AbilityAffects.AlliedCavalry      => " " + Loc.T("Allied cavalry."),
                    AbilityAffects.Enemies            => " " + Loc.T("Enemies."),
                    AbilityAffects.EconomicBuildings  => " " + Loc.T("Allied economy buildings."),
                    AbilityAffects.AlliedRanged       => " " + Loc.T("Allied ranged units."),
                    _                                 => "",
                });
            }

            if (card.Damage > 0f)
                sb.Append("\n• ").Append(string.Format(Loc.T("deals {0:0} {1} damage"),
                    card.Damage, DamageTypeName(card.DamageType)));

            if (card.Effects != null)
                foreach (var effect in card.Effects)
                {
                    string line = DescribeEffect(effect);
                    if (line != null) sb.Append("\n• ").Append(line);
                }
            if (card.IsPassive && card.HasEffect(AbilityEffectKind.RevealFog))
                sb.Append("\n• ").Append(Loc.T("while idle: a random patch anywhere on the map"));

            // A single-target card has no area: its Radius is not shown.
            if (card.Radius > 0f && !card.IsEntityTargeted) sb.Append('\n').Append(Loc.T("Radius")).Append(' ')
                                    .Append(card.Radius.ToString("0.#"));
            if (card.Range > 0f) sb.Append("   ").Append(Loc.T("Range")).Append(' ')
                                   .Append(card.Range.ToString("0.#"));
            if (card.Duration > 0f)
                sb.Append('\n').Append(Loc.T("Lasts")).Append(' ')
                  .Append(card.Duration.ToString("0.#")).Append('s');
            else if (card.IsPermanent) sb.Append('\n').Append(Loc.T("Always on"));
            // Every ACTIVE shows the cooldown the engine really charges --
            // including "auto" cards (Cooldown 0), which used to show none.
            if (!card.IsPassive)
                sb.Append("   ").Append(Loc.T("Cooldown")).Append(' ')
                  .Append(Mathf.RoundToInt(card.EffectiveCooldown)).Append('s');
            // A TIMED passive (the Celestar, 2026-10-19) shows its own
            // authored cooldown; an always-on passive has none.
            else if (card.Cooldown > 0f)
                sb.Append("   ").Append(Loc.T("Cooldown")).Append(' ')
                  .Append(Mathf.RoundToInt(card.Cooldown)).Append('s');
            if (card.CastTime > 0f)
                sb.Append('\n').Append(string.Format(
                    Loc.T("Channel {0:0.#}s -- a new order, a stun or death interrupts it."),
                    card.CastTime));

            return sb.ToString();
        }

        /// <summary>The tooltip's first line for a card cast on an entity:
        /// what to click.</summary>
        private static string TargetLine(CastTargetKind kind) => kind switch
        {
            CastTargetKind.EnemyUnit           => "Cast on one enemy unit.",
            CastTargetKind.OwnUnit             => "Cast on one of your units.",
            CastTargetKind.FriendlyUnit        => "Cast on one friendly unit.",
            CastTargetKind.AnyUnit             => "Cast on one unit.",
            CastTargetKind.EnemyBuilding       => "Cast on one enemy building.",
            CastTargetKind.OwnBuilding         => "Cast on one of your buildings.",
            CastTargetKind.FriendlyBuilding    => "Cast on one friendly building.",
            CastTargetKind.AnyBuilding         => "Cast on one building.",
            CastTargetKind.EnemyUnitOrBuilding => "Cast on one enemy unit or building.",
            _                                  => "Targets one unit.",
        };

        private static string DescribeEffect(AbilityEffect e) => e.Kind switch
        {
            AbilityEffectKind.AttackPct        => Signed(e.Value) + Loc.T("% damage dealt"),
            AbilityEffectKind.ArmorPct         => Signed(e.Value) + Loc.T("% armour"),
            AbilityEffectKind.ArmorFlat        => Signed(e.Value) + Loc.T(" armour"),
            AbilityEffectKind.DamageTakenPct   => Signed(e.Value) + Loc.T("% damage taken"),
            AbilityEffectKind.MoveSpeedPct     => Signed(e.Value) + Loc.T("% move speed"),
            AbilityEffectKind.SelfDoTPctOverDuration
                => string.Format(Loc.T("costs {0:0.#}% of max HP over the duration"), e.Value),
            AbilityEffectKind.HpFloor
                => string.Format(Loc.T("cannot drop below {0:0.#} HP"), e.Value),
            AbilityEffectKind.ChargeBonusFlat  => Signed(e.Value) + Loc.T(" charge damage"),
            AbilityEffectKind.RevealFog        => Loc.T("reveals fog of war"),
            AbilityEffectKind.ResourceYieldPct => Signed(e.Value) + Loc.T("% resource yield"),
            AbilityEffectKind.NoAutomation     => Loc.T("blocks further automation"),
            AbilityEffectKind.LosRampWhileStill=> Loc.T("sight grows while standing still"),
            AbilityEffectKind.ChargeDamagePct  => Signed(e.Value) + Loc.T("% damage on the next charge"),
            AbilityEffectKind.DisarmWhileBuffed=> Loc.T("cannot attack while it lasts"),
            AbilityEffectKind.DeployHealingWard => Loc.T("plants a Healing Ward that slowly heals nearby allies until it is destroyed (one blow breaks it)"),
            AbilityEffectKind.DeploySectWard => (SectWardKind)(int)e.Value switch
            {
                SectWardKind.Lookout => Loc.T("plants a Celestar Lookout: now and then it reveals enemy units in the territories that border the one it stands in, until it is destroyed (one blow breaks it)"),
                SectWardKind.Bounty  => Loc.T("plants a Bounty Ward: an allied unit that dies inside its circle pays back part of its price, until the ward is destroyed (one blow breaks it)"),
                SectWardKind.Repair  => Loc.T("plants a Repair Ward that slowly repairs allied buildings around it until it is destroyed (one blow breaks it)"),
                SectWardKind.Drum    => Loc.T("plants a War Drum: allied units in its circle attack faster, until it is destroyed (one blow breaks it)"),
                SectWardKind.Ember   => Loc.T("plants an Ember Ward: enemy units in its circle lose health all the time, until it is destroyed (one blow breaks it)"),
                SectWardKind.Rust    => Loc.T("plants a Rust Ward: enemy buildings in its circle cannot be repaired, until it is destroyed (one blow breaks it)"),
                SectWardKind.Grudge  => Loc.T("plants a Grudge Ward: an enemy unit that kills one of yours in its circle is hurt, until the ward is destroyed (one blow breaks it)"),
                _ => Loc.T("plants a ward"),
            },
            AbilityEffectKind.FireRatePct      => Signed(e.Value) + Loc.T("% fire rate"),
            AbilityEffectKind.SummonPledgeArmy => Loc.T("calls in a temporary army that grows with the hero's level"),
            AbilityEffectKind.ShardboundFury   => Loc.T("hurls every enemy in the radius into the air; enemy buildings take heavy damage"),
            AbilityEffectKind.CleanseGround    => Loc.T("places a Cleansing Ward that clears cursed ground in a growing circle until it is destroyed"),
            AbilityEffectKind.HeroCallToTheBanners => string.Format(Loc.T("{0:0} veterans answer around the hero for the duration"), e.Value),
            AbilityEffectKind.HeroForeclosure  => string.Format(Loc.T("takes {0:0}% of every hostile faction's stockpile"), e.Value),
            AbilityEffectKind.HeroStopTheHours => string.Format(Loc.T("every hostile unit on the map is frozen for {0:0}s; enemy heroes' abilities go on cooldown"), e.Value),
            AbilityEffectKind.HeroGreatRewind  => string.Format(Loc.T("your whole army is healed; up to {0:0} of the units you have lost return, the last to fall first"), e.Value),
            AbilityEffectKind.HeroRealmHolds   => string.Format(Loc.T("hostile units on your ground lose {0:0}% of max HP; your buildings cannot be hurt"), e.Value),
            AbilityEffectKind.HeroWindfall     => string.Format(Loc.T("everything that dies near the hero, his own side included, pays you {0:0}% of its cost"), e.Value),
            AbilityEffectKind.GuildLargesse    => Loc.T("throws a handful of coins: enemies round the place where they fall go for them, and neither fight nor obey meanwhile"),
            AbilityEffectKind.GuildBounty      => string.Format(Loc.T("every enemy unit that dies near him pays you {0:0}% of what it cost: its supplies"), e.Value),
            AbilityEffectKind.GuildBountyIron  => string.Format(Loc.T("its iron too from hero level {0:0}"), e.Value),
            AbilityEffectKind.GuildBountyVeilstone => string.Format(Loc.T("its veilstone too from hero level {0:0}"), e.Value),
            AbilityEffectKind.GuildRestock     => string.Format(Loc.T("your side's units near him get {0:0} health back and lose whatever enemies have put on them"), e.Value),
            AbilityEffectKind.GuildSeize       => string.Format(Loc.T("the {0:0} enemy soldiers nearest to him are yours for good; no heroes, great units, Workers or Scouts"), e.Value),
            AbilityEffectKind.SectStake        => string.Format(Loc.T("the extractor under the hero pays +{0:0.#}% until it takes damage"), e.Value),
            AbilityEffectKind.WhipHand         => string.Format(Loc.T("your Thralls near him do {0:0}% more damage"), e.Value),
            AbilityEffectKind.TheCall          => string.Format(Loc.T("every Thrall of yours he can see runs to him, {0:0}% faster, and fights on the way"), e.Value),
            AbilityEffectKind.UpAgain          => string.Format(Loc.T("the next great unit of yours to fall near him rises at once with {0:0}% of its health"), e.Value),
            AbilityEffectKind.TheLastLevy      => string.Format(Loc.T("up to {0:0} of your Slaves become Warbreakers wherever they work; when it is over the survivors die"), e.Value),
            AbilityEffectKind.Coalbearer       => string.Format(Loc.T("no fire hurts her; fire near her does {0:0}% more to enemy units and buildings"), e.Value),
            AbilityEffectKind.Furrow           => string.Format(Loc.T("draws a burning line where it catches {0:0} enemies or more, never across her own side"), e.Value),
            AbilityEffectKind.Kindle           => Loc.T("the blood round an enemy who stands in it catches fire"),
            AbilityEffectKind.TheWorldAlight   => string.Format(Loc.T("every enemy unit on the map burns for {0:0} damage and all blood catches fire"), e.Value),
            AbilityEffectKind.LooseStones      => string.Format(Loc.T("enemy buildings near him lose {0:0}% of their armour"), e.Value),
            AbilityEffectKind.StayDown         => Loc.T("the nearest enemy building that shoots or trains does neither for a time"),
            AbilityEffectKind.Breach           => Loc.T("pulls down the nearest enemy wall section"),
            AbilityEffectKind.LetItFall        => string.Format(Loc.T("every enemy building in the circle crumbles; a capital, a landmark or a Temple loses {0:0}% of the health it has left"), e.Value),
            AbilityEffectKind.OpenWounds       => string.Format(Loc.T("the lower his health, the harder he hits: up to {0:0}% more"), e.Value),
            AbilityEffectKind.TakeItOn         => string.Format(Loc.T("takes {0:0}% of what a badly hurt great unit or hero near him suffers"), e.Value),
            AbilityEffectKind.GiveBack         => string.Format(Loc.T("one enemy takes all the damage he has suffered lately, {0:0} at most"), e.Value),
            AbilityEffectKind.TheFullAccount   => string.Format(Loc.T("all the damage enemies did to you in the last minute goes back to those who did it, {0:0} each at most"), e.Value),
            AbilityEffectKind.RunaiSendBalloon => Loc.T("sends a balloon that flies straight on, over everything, to the edge of the map and shows you what lies below it; ranged units, ballistas and buildings that shoot can bring it down"),
            AbilityEffectKind.RunaiWayfinding  => string.Format(Loc.T("your units near him move {0:0}% faster"), e.Value),
            AbilityEffectKind.RunaiMirage      => string.Format(Loc.T("{0:0} false riders appear round him: enemies go for them, and they hurt nobody"), e.Value),
            AbilityEffectKind.RunaiCaravanOfSwords => Loc.T("all your caravans shoot at enemies in reach and take much less damage"),
            AbilityEffectKind.RunaiExodus      => Loc.T("your whole army crosses the map to the place you choose; Workers and caravans stay at their work"),
            AbilityEffectKind.RunaiScatter     => Loc.T("your caravans in the circle make for the nearer end of their road; one that comes back to where it loaded is not paid"),
            AbilityEffectKind.CleansePulse     => Loc.T("one strong pulse clears the cursed ground in the circle; leaves no building behind"),
            _ => null,
        };

        private static string DamageTypeName(DamageType t) => t switch
        {
            DamageType.Melee  => Loc.T("melee"),
            DamageType.Ranged => Loc.T("ranged"),
            DamageType.Siege  => Loc.T("siege"),
            DamageType.True   => Loc.T("true"),
            _                 => Loc.T("magic"),
        };

        private static string Signed(float v) => (v >= 0f ? "+" : "") + v.ToString("0.#");

        /// <summary>Ring colour while aiming a unit's area ability. Distinct
        /// from the sect powers' ring, so a glance tells which is up.</summary>
        private static readonly Color AimRingColor = new Color(0.55f, 0.9f, 0.55f, 0.35f);

        /// <summary>A click on a row: cast it, aim it, or take up the sect.</summary>
        public static void Cast(in UnitAbilityRow row)
        {
            if (row.Act != null) { row.Act(); return; }
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated) return;
            var own = w.EntityManager;
            Entity unit = row.Caster;
            if (unit == Entity.Null || !own.Exists(unit)) return;
            // A "serve this sect" row: the Litharch takes up the service, for life.
            if (row.Serve != null)
            {
                TheWaningBorder.Core.Commands.CommandRouter.IssueLitharchServe(own, unit, row.Serve);
                return;
            }
            int slot = row.Slot;
            if (slot < 0 || row.ByItself) return;

            // AREA abilities are AIMED — put up the same ground-targeting ring
            // the sect powers and the Reliquary use, so the player can see and
            // choose the patch of map the ability will cover. Casting one
            // straight away centred it on the caster, which for Use Celestar
            // meant revealing fog the scout could already see.
            var ua = own.GetComponentData<UnitAbilities>(unit);
            var card = AbilityCatalog.Get(ua.Get(slot));
            // A hero's lesser abilities cast themselves (Heroes.md §3).
            if (card != null && !card.IsUltimate && !card.IsEscortCall && own.HasComponent<HeroLevel>(unit)) return;

            // An Area ability CENTRED ON SELF takes no aim: Honour thy Pledge
            // forms its ring around the king wherever he stands, so putting up
            // a targeting ring for it would ask the player a question with only
            // one answer. The card's AimedAtPoint flag is what marks the
            // difference -- it used to be "Range > 0", which also refused the
            // ring to Use Celestar, whose Range 0 means UNLIMITED.
            // A SINGLE-TARGET card is cast ON a unit or building: the player
            // clicks the entity itself, and a click on the ground or the
            // wrong kind is refused before anything is spent
            // (docs/Design/Spells.md §6). The same AbilityTargetRules runs
            // again in the simulation before the cooldown is charged.
            if (card != null && card.IsEntityTargeted)
            {
                Entity caster = unit;
                var c = card;
                TheWaningBorder.UI.World.EntityTargeting.Begin(card.TargetKind,
                    (em, target) =>
                    {
                        if (!em.Exists(caster)) return "The caster is gone";
                        // CheckInSight: an enemy the caster cannot see is
                        // refused, exactly as the simulation refuses it
                        // (Spells.md §6.1).
                        return AbilityTargetRules.CheckInSight(em, c, caster, target, out var why)
                            ? null : CastTargetRules.Describe(why, c.TargetKind);
                    },
                    target =>
                    {
                        var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                        if (world == null || !world.IsCreated) return;
                        var em = world.EntityManager;
                        if (!em.Exists(caster)) return;
                        TheWaningBorder.Core.Commands.CommandRouter.IssueUnitAbilitySlot(
                            em, caster, slot, target, null);
                    });
                return;
            }

            // CLEANSE places a building, from a distance: the ghost, the grid
            // and the same test the simulation will run on the snapped site
            // (Territory_Claims.md §6.9.7, 2026-11-06).
            if (card != null && card.HasEffect(AbilityEffectKind.CleanseGround))
            {
                Entity caster = unit;
                var c = card;
                TheWaningBorder.UI.World.GroundPlacement.Begin(
                    TheWaningBorder.Rendering.CleanseWardVisual.Build(),
                    TheWaningBorder.Entities.CleanseWard.FootprintMetres,
                    card.Radius, AimRingColor, card.Range,
                    () =>
                    {
                        var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                        if (world == null || !world.IsCreated) return null;
                        var em = world.EntityManager;
                        if (!em.Exists(caster) || !em.HasComponent<Unity.Transforms.LocalTransform>(caster)) return null;
                        return em.GetComponentData<Unity.Transforms.LocalTransform>(caster).Position;
                    },
                    (Unity.Mathematics.float3 cursor, out Unity.Mathematics.float3 site) =>
                    {
                        site = TheWaningBorder.Entities.CleanseWard.SiteFor(cursor);
                        var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                        if (world == null || !world.IsCreated) return null;
                        var em = world.EntityManager;
                        if (!em.Exists(caster)) return Loc.T("The caster is gone");
                        if (!AbilityTargetRules.AimInSight(em, c, caster, site))
                            return Loc.T(CastTargetRules.Describe(CastTargetRefusal.NotInSight, CastTargetKind.None));
                        return TheWaningBorder.Entities.CleanseWard.SiteRefusal(em, caster, c, site);
                    },
                    site =>
                    {
                        var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                        if (world == null || !world.IsCreated) return;
                        var em = world.EntityManager;
                        if (!em.Exists(caster)) return;
                        TheWaningBorder.Core.Commands.CommandRouter.IssueUnitAbilitySlot(
                            em, caster, slot, default, site);
                    });
                return;
            }

            // HEALING WARD places a building too (Build_Grid.md § Buildings
            // raised by abilities, 2026-11-11): Cleanse's placement, with the
            // ward's ghost, footprint and test.
            if (card != null && (card.HasEffect(AbilityEffectKind.DeployHealingWard)
                                 || card.HasEffect(AbilityEffectKind.DeploySectWard)))
            {
                Entity caster = unit;
                var c = card;
                // Which ward: the Healing Ward's own effect, or the kind the
                // sect-ward effect names (SectWards, decision 125).
                SectWardKind wardKind = card.HasEffect(AbilityEffectKind.DeploySectWard)
                    ? (SectWardKind)(int)card.EffectValue(AbilityEffectKind.DeploySectWard)
                    : SectWardKind.Healing;
                TheWaningBorder.UI.World.GroundPlacement.Begin(
                    TheWaningBorder.UI.World.AbilityBuildingGhost.ForBuilding(TheWaningBorder.Sects.SectWards.BuildingId(wardKind)),
                    TheWaningBorder.Sects.SectWards.SizeMeters(wardKind),
                    card.Radius, AimRingColor, card.Range,
                    () =>
                    {
                        var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                        if (world == null || !world.IsCreated) return null;
                        var em = world.EntityManager;
                        if (!em.Exists(caster) || !em.HasComponent<Unity.Transforms.LocalTransform>(caster)) return null;
                        return em.GetComponentData<Unity.Transforms.LocalTransform>(caster).Position;
                    },
                    (Unity.Mathematics.float3 cursor, out Unity.Mathematics.float3 site) =>
                    {
                        site = TheWaningBorder.Sects.SectWards.SiteFor(wardKind, cursor);
                        var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                        if (world == null || !world.IsCreated) return null;
                        var em = world.EntityManager;
                        if (!em.Exists(caster)) return Loc.T("The caster is gone");
                        if (!AbilityTargetRules.AimInSight(em, c, caster, site))
                            return Loc.T(CastTargetRules.Describe(CastTargetRefusal.NotInSight, CastTargetKind.None));
                        return TheWaningBorder.Sects.SectWards.SiteRefusal(em, wardKind, caster, c, site);
                    },
                    site =>
                    {
                        var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                        if (world == null || !world.IsCreated) return;
                        var em = world.EntityManager;
                        if (!em.Exists(caster)) return;
                        TheWaningBorder.Core.Commands.CommandRouter.IssueUnitAbilitySlot(
                            em, caster, slot, default, site);
                    });
                return;
            }

            bool aimed = card != null && card.IsAimed;
            if (aimed)
            {
                Entity caster = unit;
                float radius = card.Radius;
                var c = card;
                TheWaningBorder.UI.World.GroundTargeting.Begin(radius, AimRingColor, point =>
                {
                    var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                    if (world == null || !world.IsCreated) return;
                    var em = world.EntityManager;
                    if (!em.Exists(caster)) return;
                    TheWaningBorder.Core.Commands.CommandRouter.IssueUnitAbilitySlot(
                        em, caster, slot, default, point);
                },
                // The aim point must be in the caster's sight (Spells.md
                // §6.1): the ring reads the simulation's own test, so red
                // here is exactly what AbilityLifecycleSystem would refuse.
                point =>
                {
                    var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                    if (world == null || !world.IsCreated) return null;
                    var em = world.EntityManager;
                    if (!em.Exists(caster)) return "The caster is gone";
                    return AbilityTargetRules.AimInSight(em, c, caster, point)
                        ? null
                        : CastTargetRules.Describe(CastTargetRefusal.NotInSight, CastTargetKind.None);
                },
                // A balloon flies on past the point, to the edge of the map.
                !card.HasEffect(AbilityEffectKind.RunaiSendBalloon) ? null : () =>
                {
                    var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                    if (world == null || !world.IsCreated) return null;
                    var em = world.EntityManager;
                    if (!em.Exists(caster) || !em.HasComponent<Unity.Transforms.LocalTransform>(caster)) return null;
                    return em.GetComponentData<Unity.Transforms.LocalTransform>(caster).Position;
                });
                return;
            }

            TheWaningBorder.Core.Commands.CommandRouter.IssueUnitAbilitySlot(
                own, unit, slot);
        }
    }
}
