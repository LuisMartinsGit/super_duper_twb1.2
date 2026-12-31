// AbilityCard.cs
// Data-driven ability system — authoring/runtime data model.
//
// Mirrors the "ability cards" authored in the tech-tree calculator
// (tools/calculator). An ability is pure data: an activation kind, a
// targeting shape, cast/duration timings, a radius/range, a list of
// structured effects, and an "aftermath" list of other abilities that are
// cast automatically when this one ends (the chain: Liquid Courage ->
// Veilshift Withdrawal + Life Cling; Automate Facility -> Under Automation).
//
// The runtime AbilitySystems interpret this data generically — adding a new
// ability that reuses existing effect kinds is a data-only change in
// AbilityCatalog. A genuinely new mechanic adds one AbilityEffectKind + a
// handler branch.

namespace TheWaningBorder.Abilities
{
    /// <summary>How an ability is triggered.</summary>
    public enum AbilityActivation : byte
    {
        Active = 0,   // fired by the player / AI / an aftermath chain
        Passive = 1,  // always on (auras, passive self-buffs)
        OnDeath = 2,  // fired when the owner dies
    }

    /// <summary>The shape of an ability's targeting.</summary>
    public enum AbilityTargeting : byte
    {
        SelfCast = 0,      // affects the caster only
        SingleTarget = 1,  // one target entity in range
        Area = 2,          // AoE around a target point
        Aura = 3,          // continuous radius around the caster
        Global = 4,        // whole faction (no range)
    }

    /// <summary>Who an ability's effects apply to (for Aura / Area / Global).</summary>
    public enum AbilityAffects : byte
    {
        Self = 0,
        AlliedCulture = 1,     // allied units of the caster's culture (King's Call → Alanthor)
        AlliedAll = 2,         // all allied units
        AlliedCavalry = 3,     // allied cavalry of the caster's culture
        Enemies = 4,
        EconomicBuildings = 5, // allied economy buildings (Automate Facility)
        AlliedRanged = 6,      // allied ranged units (Choreographed Volleys)
    }

    /// <summary>
    /// One structured effect on an ability. <see cref="Value"/> is interpreted
    /// per <see cref="Kind"/> (percent, flat, seconds, radius, ...).
    /// </summary>
    public struct AbilityEffect
    {
        public AbilityEffectKind Kind;
        public float Value;

        public AbilityEffect(AbilityEffectKind kind, float value) { Kind = kind; Value = value; }
    }

    /// <summary>
    /// The finite set of effect mechanics the ability engine knows how to
    /// execute. New abilities that reuse these are data-only.
    /// </summary>
    public enum AbilityEffectKind : byte
    {
        None = 0,
        AttackPct = 1,          // +Value% outgoing damage (SpellBuff.DamageMultiplier)
        ArmorPct = 2,           // +Value% of the target's own armor for the incoming damage type (SpellBuff.ArmorPct)
        ArmorFlat = 3,          // +Value flat armor
        DamageTakenPct = 4,     // Value% change to incoming damage. -90 = 90% reduction (Liquid Courage)
        MoveSpeedPct = 5,       // Value% move speed change. -50 = -50% (Veilshift Withdrawal)
        SelfDoTPctOverDuration = 6, // deal Value% of max HP to self, spread over the ability's duration
        HpFloor = 7,            // clamp HP so it never drops below Value (Life Cling: 1)
        ChargeBonusFlat = 8,    // +Value flat damage on charge attacks (King's Call: +20)
        RevealFog = 9,          // reveal fog of war in radius (Use Celestar). Value = reveal radius override (0 = card.Radius)
        ResourceYieldPct = 10,  // +Value% resource yield on a targeted eco building (Automate Facility)
        NoAutomation = 11,      // marks a building as un-automatable for the duration (Under Automation)
        LosRampWhileStill = 12, // passive: line-of-sight grows while stationary (Scout Sight)
        ChargeDamagePct = 13,   // +Value% damage on the NEXT charge hit, for allied cavalry in radius (War Horn)
        DisarmWhileBuffed = 14, // the affected units cannot attack for the duration (Full Gallop's sprint)
        DeploySectWard = 59,      // plant the sect ward whose SectWardKind is Value (1 Celestar Lookout, 2 Bounty Ward, 3 Repair Ward, 4 War Drum, 5 Ember Ward, 6 Rust Ward, 7 Grudge Ward) at the aimed point; the Litharch must serve its sect (decision 125)
        DeployHealingWard = 15,   // plant a Healing Ward at the aimed point (Litharch; was DeployFieldHospital)
        SummonPledgeArmy = 16,  // spawn a temporary army around the caster, scaled by hero level (Honour thy Pledge)
        FireRatePct = 17,       // +Value% fire rate for allied RANGED units in radius (Choreographed Volleys: 100 = double)
        ShardboundFury = 18,    // the Shardbound King hurls every enemy in radius skyward, damages buildings (ShardboundFury.Cast)
        // Harkon Fiend (docs/Design/Age_1_Feraldis.md §8) — HarkonAbilities.
        FeraldisWarcry = 19,    // allied Feraldis units in Radius frenzy for the duration
        FeraldisLeap = 20,      // jump to the aimed point, slow enemies where he lands
        FeraldisRaze = 21,      // destroy the hostile building at the aimed point (capitals lose a share)
        FeraldisBloodOath = 22, // allied units in Radius cannot drop below 1 HP for the duration
        FeraldisFieldSacrifice = 23, // the Slave dies where it stands and leaves a blood pool (FeraldisSacrifice)
        FeraldisRigUnload = 24, // the War Rig lets its passengers out (WarRig.Unload)
        FeraldisOvercharge = 25, // the War Rig's cannon burst, paid in HP (FeraldisCombatSystems.Overcharge)
        // The Runai Wayfinder and Caravan Master (docs/Design/Age_1_Runai.md §6.1, §8) — RunaiAbilities.
        RunaiWayfinding = 26,      // allies in Radius move Value% faster for the duration
        RunaiMirage = 27,          // Value decoy riders appear around the caster for the duration
        RunaiCaravanOfSwords = 28, // every caravan of the faction is armed and toughened for the duration
        RunaiExodus = 29,          // after the cast the whole army crosses to the aimed point
        RunaiScatter = 30,         // caravans in Radius make for the nearer end of their road
        RunaiTheCall = 31,         // the caravans' soldiers are the player's for the card's duration (§8.1)
        RunaiReturnToWagons = 32,  // they walk back to their caravans before that
        RunaiSendBalloon = 76,     // a balloon flies from the caster towards the aimed point and on to the edge of the map (the Scout, § 6.7)
        // The Alanthor sect heroes (docs/Design/Sects.md §4, 2026-10-15) —
        // SectHeroAbilities. Auras (Passive) run in SectHeroAuraSystem.
        SectCatalogued = 33,       // aura: slowed enemies in Radius take +Value% damage (Archivist L1)
        SectStampOfRecord = 34,    // the aimed enemy's abilities all go on cooldown (Archivist L3)
        SectRecall = 35,           // caster and allies in Radius jump back to where they stood 5 s ago (Archivist L6)
        SectCauterize = 36,        // aura: allies in Radius are immune to damage over time (Surgeon L1)
        SectBloodletting = 37,     // allies in Radius drop to 35% HP and attack Value% faster (Surgeon L3)
        SectLancet = 38,           // the aimed enemy bleeds and cannot be healed (Surgeon L6)
        SectDrillmaster = 39,      // aura: Sallyguards in Radius charge twice as fast (Warden L1)
        SectSallyForth = 40,       // allies in Radius gain speed; Sallyguards fully charged (Warden L3)
        SectChallenge = 41,        // enemies in Radius must attack the caster (Warden L6)
        // 42 was SectCalledIn (Guildmaster L1 slow aura), replaced by SectBounty (2026-11-10).
        SectStake = 43,            // the own extractor under the caster pays +Value% until it takes damage (Guildmaster L3)
        SectLiquidate = 44,        // demolish the aimed own building for Value% of its worth (Guildmaster L6)
        // The curse (Territory_Claims.md §6.9.5, 2026-10-16) — VeilOffering.
        CurseVeilOffering = 45,    // the creature dies; ground within Radius x its claim size turns cursed
        // The Litharch's Cleanse (Territory_Claims.md §6.9.7, 2026-10-18) —
        // LitharchCleanse. CleanseGround starts the channel; the other three
        // are its parameters, read off the card, and do nothing on their own.
        CleanseGround = 46,        // plants a Cleansing Ward: the aimed Radius circle is cleared, then grows by Value m² a second (per pulse x pulseSeconds)
        CleanseFalloff = 47,       // width (m) of the falloff band outside the cleared circle
        CleanseMaxRadius = 48,     // the cleared circle stops growing at this radius (m)
        CleanseHeal = 49,          // (unused since 2026-10-22: the ward does not heal)
        // The level-10 game enders (docs/Design/Heroes.md §3) — HeroUltimates, PledgeArmy.
        HeroCallToTheBanners = 51, // Value soldiers answer around the caster for the card's duration
        HeroForeclosure = 52,      // Value% of every hostile stockpile moves to the caster's bank
        HeroStopTheHours = 53,     // every hostile unit is frozen for Value seconds
        HeroGreatRewind = 54,      // army healed; up to Value of the match's fallen return
        HeroRealmHolds = 55,       // hostiles on your ground lose Value% max HP; your buildings safe for the duration
        // 56 was HeroBuyOut (Guildmaster L10), replaced by HeroWindfall (2026-11-10).
        CleansePulse = 50,         // one burst: the aimed Radius circle is cleared and a CleanseFalloff band thinned; no ward is left (2026-11-06)
        // 57 was SectBounty (Guildmaster L1: a strike that marks), replaced by GuildBounty (2026-12-30).
        // The Guildmaster's 2026-12-30 kit (docs/Design/Sects.md § Sect of Prosperity, decision 155), each
        // beside its card in Units/Guildmaster/Abilities/. GuildBountyIron and GuildBountyVeilstone are read
        // off the Bounty card and do nothing on their own.
        GuildLargesse = 77,        // coins fly to the aimed point for Value seconds; enemies in Radius go for them for the duration (L1)
        GuildBounty = 78,          // always: an enemy unit's death in Radius pays Value% of its supplies (L3)
        GuildBountyIron = 79,      // and of its iron, from hero level Value
        GuildBountyVeilstone = 80, // and of its veilstone, from hero level Value
        GuildRestock = 81,         // allied units in Radius get Value health back and lose what an enemy has put on them (L6)
        GuildSeize = 82,           // the Value enemy soldiers nearest to the caster within Radius change sides for good (L10)
        // The Feraldis sect heroes (docs/Design/Sects.md § 6, 2026-12-27) — FeraldisHeroes.
        WhipHand = 60,             // always: Thralls in Radius do Value% more damage (Drovemaster L1)
        TheCall = 61,              // Thralls in sight run to the caster, Value% faster: Come to Heel (Drovemaster L3)
        UpAgain = 62,              // the next giant to fall in Radius rises at once with Value% health; answers the death by itself (Drovemaster L6)
        TheLastLevy = 63,          // up to Value Slaves become Warbreakers for the duration, then die (Drovemaster L10)
        Coalbearer = 64,           // always: immune to fire, and fire in Radius does Value% more to enemies (Cinderwife L1)
        Furrow = 65,               // a burning line, Range long and Radius to each side, Damage a second; at Value enemies or more (Cinderwife L3)
        Kindle = 66,               // blood in Radius of the target catches, Damage a second (Cinderwife L6)
        TheWorldAlight = 67,       // every enemy unit burns for Value over the duration; all blood catches (Cinderwife L10)
        LooseStones = 68,          // always: enemy buildings in Radius lose Value% of their armour (Wrecker L1)
        StayDown = 69,             // one enemy building within Range neither shoots nor trains (Wrecker L3)
        Breach = 70,               // the nearest enemy wall section in Radius falls (Wrecker L6)
        LetItFall = 71,            // enemy buildings in the aimed Radius crumble; keystones lose Value% of what they have left (Wrecker L10)
        OpenWounds = 72,           // always: up to Value% more damage as the caster's health falls (Penitent L1)
        TakeItOn = 73,             // Value% of what one giant or hero in Radius suffers goes to the caster (Penitent L3)
        GiveBack = 74,             // one enemy takes what the caster suffered lately, Value at most (Penitent L6)
        TheFullAccount = 75,       // what enemies did to the caster's player lately is paid back to each, Value at most (Penitent L10)
        HeroWindfall = 58,         // for the duration, every death within Radius of the caster pays his player Value% of its cost (Guildmaster L10)
    }

    /// <summary>
    /// A complete ability definition. Managed data held in
    /// <see cref="AbilityCatalog"/>; units reference abilities by catalog
    /// index (see <c>UnitAbilities</c>).
    /// </summary>
    public sealed class AbilityCard
    {
        public string Name;
        public AbilityActivation Activation;
        public AbilityTargeting Targeting;
        public AbilityAffects Affects;
        public float CastTime;       // seconds of channel before effects apply (0 = instant). Interruptible - docs/Design/Spells.md
        public float Duration;       // seconds the effect lasts (-1 = permanent / always-on passive)
        public float Cooldown;       // seconds before it can be recast, charged when the cast COMPLETES (0 = auto, see EffectiveCooldown)
        public float Radius;         // units (Aura/Area)
        public float Range;          // units (SingleTarget/Area cast range; 0 = unlimited for an aimed card)
        public AbilityEffect[] Effects;
        public string[] Aftermath;   // ability names auto-cast when this ends

        /// <summary>
        /// Damage this ability deals per victim, 0 for abilities that deal
        /// none. Every point of it lands through SpellDamage.Apply, so armor
        /// for <see cref="DamageType"/>, Invulnerable, Liquid Courage and the
        /// death-ward floors all apply. docs/Design/Spells.md.
        /// </summary>
        public float Damage;

        /// <summary>Which armor column the damage is measured against. Magic
        /// unless the design names another (True ignores armor).</summary>
        public DamageType DamageType = DamageType.Magic;

        /// <summary>
        /// True when the player picks the ground point the ability lands on
        /// (the targeting ring). False for an Area ability that forms around
        /// the caster wherever he stands (War Horn, Honour thy Pledge,
        /// Shardbound Fury). Range 0 on an aimed card means no range limit.
        /// </summary>
        public bool AimedAtPoint;

        /// <summary>
        /// What a SingleTarget card is cast ON (docs/Design/Spells.md §6).
        /// Anything but None makes the player click the unit or building
        /// itself, and the engine re-checks the pick (CastTargetRules) before
        /// the cooldown is charged. None on every card that is not cast on an
        /// entity.
        /// </summary>
        public CastTargetKind TargetKind;

        /// <summary>
        /// Hero level at which this ability becomes available. 1 = always, and
        /// that is every ability shipped before 2026-09-08, so nothing already
        /// authored changes behaviour.
        ///
        /// Below this level the ability is NOT CASTABLE AND NOT SHOWN, rather
        /// than shown greyed out: a button the player cannot explain is worse
        /// than no button. See docs/Design/Heroes.md §2.
        /// </summary>
        public int UnlocksAtLevel = 1;

        /// <summary>
        /// True when the ability is unavailable while the caster's faction is
        /// still in Age 0 (2026-11-18, docs/Design/Age_0.md § Litharch: "no
        /// abilities on age 0, only its default heal power"). Like the hero
        /// level, a locked card is not castable and not shown. Read through
        /// AbilityQuery.IsUnlocked only, so the bar, the cast path, the auto-
        /// cast and the AI obey the same rule.
        /// </summary>
        public bool RequiresAgeUp;

        /// <summary>
        /// The effect played when this ability lands (AbilityDefSO.vfxPrefab,
        /// the <c>&lt;Name&gt;_Effect</c> prefab in the ability's own folder).
        /// Presentation only — AbilityVfxPlayer spawns it on the affected
        /// entity for the ability's duration, or once for an instant one, and
        /// keeps it on the caster for a passive aura. Null on the code-seed
        /// fallback cards.
        /// </summary>
        public UnityEngine.GameObject Vfx;

        public bool IsPassive => Activation == AbilityActivation.Passive;
        public bool IsPermanent => Duration < 0f;

        /// <summary>
        /// Grace added to the duration when a card leaves Cooldown at 0
        /// ("auto"): the ability can be recast one second after its effect
        /// ends. The cooldown is charged when the cast completes, so the auto
        /// value counts from the moment the effect lands.
        /// </summary>
        public const float AutoCooldownGrace = 1f;

        /// <summary>
        /// The cooldown the engine actually charges, and the one every UI
        /// must show: the authored Cooldown, or for "auto" (0) the effect's
        /// duration plus <see cref="AutoCooldownGrace"/>.
        /// </summary>
        public float EffectiveCooldown
            => Cooldown > 0f ? Cooldown : (Duration > 0f ? Duration : 0f) + AutoCooldownGrace;

        /// <summary>True when the player must pick a ground point to cast it.</summary>
        public bool IsAimed => Targeting == AbilityTargeting.Area && AimedAtPoint && Radius > 0f;

        /// <summary>True when the player must click a unit or building to cast it.</summary>
        public bool IsEntityTargeted => TargetKind != CastTargetKind.None;

        /// <summary>A hero's level-10 game ender: cast by hand, not limited to
        /// the hero's line of sight (docs/Design/Heroes.md §3).</summary>
        public bool IsUltimate => UnlocksAtLevel >= 10;

        /// <summary>The Call or Return to Wagons: always pressed, by a caravan and by a
        /// hero alike (docs/Design/Age_1_Runai.md §8.1).</summary>
        public bool IsEscortCall => HasEffect(AbilityEffectKind.RunaiTheCall)
                                    || HasEffect(AbilityEffectKind.RunaiReturnToWagons);

        public bool HasEffect(AbilityEffectKind kind)
        {
            if (Effects == null) return false;
            for (int i = 0; i < Effects.Length; i++) if (Effects[i].Kind == kind) return true;
            return false;
        }

        public float EffectValue(AbilityEffectKind kind, float fallback = 0f)
        {
            if (Effects == null) return fallback;
            for (int i = 0; i < Effects.Length; i++) if (Effects[i].Kind == kind) return Effects[i].Value;
            return fallback;
        }
    }
}
