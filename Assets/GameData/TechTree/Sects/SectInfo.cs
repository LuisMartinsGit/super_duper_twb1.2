// SectInfo.cs
// Display-time descriptions for the 12 sects. Used by the Religion HUD and the
// Sect Choice popup to show:
//   • Lore  — a single sentence of flavour for the picker header.
//   • Passive  — what the sect's passive lever does (level-agnostic summary).
//   • ActivePower  — what the active ability does, with Lv-I numbers.
//   • Building  — what the sect's building does (there is no chapel aura).
//   • Unit  — what the unit lever bonus is, with Lv-I numbers.
//   • Technology  — what a chapel-upgrade chain (P/B/U/A Lv I→II→III) means
//                   thematically for the sect.
//
// Numbers are pulled from SectLeverEffects so renumbering the design only
// touches one file. We surface Lv-I values in the popup; the Religion HUD
// lever tooltips use SectLeverEffects.LevelScalar to project the current
// level's number.
//
// LOCALIZATION: this is the display boundary for the whole sect corpus.
// Every string returned here — including the canon Name/Description specs
// authored in SectLeverEffects.Alanthor.cs, which stay English at the data
// layer — passes through Loc.T exactly once, on the way out. The Portuguese
// table lives in Loc.Pt.Sects.cs.

using System.Text;
using TheWaningBorder.Core.Localization;

namespace TheWaningBorder.Economy
{
    public static class SectInfo
    {
        // ─────────────────────────────────────────────────────────────────
        // LORE — one-sentence flavour for the popup header.
        // ─────────────────────────────────────────────────────────────────
        public static string Lore(string sectId) => Loc.T(sectId switch
        {
            SectConfig.Antiquity   => "The Registry: surveyors, engineers and keepers of the Old Empire's seals, lenses and engines.",
            SectConfig.Renewal     => "The Hospices: healers of the poor, whose mending returns a body to the moment before the wound.",
            SectConfig.Fortitude   => "The Wardens: keepers of walls and watch-fires, whose stones store time and let it loose.",
            SectConfig.Prosperity  => "The Guild: workshops and counting rooms where veilstone engines make time run faster.",
            SectConfig.Silence     => "A doctrine of stillness — to stand is to be unkillable.",
            SectConfig.Justice     => "Every wound your soldiers take is debt; their gods collect at sword-point.",
            SectConfig.Veneration  => "Each kill is a hymn. Each hymn makes the next blow strike truer.",
            SectConfig.Witness     => "They see what others miss — the road ahead, the trap, the spy.",
            SectConfig.War         => "The forge-faith. Their barracks burn brighter and empty faster.",
            SectConfig.Ash         => "They embrace dying. Where their dead fall, the earth keeps burning.",
            SectConfig.Ruin        => "They love what is broken. Walls fall easier when they sing.",
            SectConfig.Wrath       => "The wounded fight harder under their banner — bleeding makes them dangerous.",
            _                      => "An unknown sect.",
        });

        // ─────────────────────────────────────────────────────────────────
        // PASSIVE — sect's faction-wide passive lever (level-agnostic).
        // ─────────────────────────────────────────────────────────────────
        public static string PassiveDescription(string sectId) => Loc.T(sectId switch
        {
            SectConfig.Antiquity   => "While a Reliquary stands, your sect powers recharge 15% faster.",
            SectConfig.Renewal     => "While a Mending Hall stands, your buildings slowly repair themselves out of combat.",
            SectConfig.Fortitude   => "While a Stonehold stands, your walls and towers shoot 20% further and hit 25% harder (Arrow Slits).",
            SectConfig.Prosperity  => "While a Treasury stands, your extractors earn 15% more.",
            SectConfig.Silence     => "Steadfast Vigil — your units gain armor while holding position.",
            SectConfig.Justice     => "Marked for Sentence — any unit that kills one of yours takes bonus damage from your army.",
            SectConfig.Veneration  => "Fervor — your unit kills grant a stacking damage and attack-rate buff.",
            SectConfig.Witness     => "All-Seeing — your Scout units gain extended vision.",
            SectConfig.War         => "While a Muster Yard stands, rituals and revivals cost a fifth fewer lives.",
            SectConfig.Ash         => "While an Ash Pyre stands, fire does half damage to your units and your great units drink burning blood.",
            SectConfig.Ruin        => "While a Ruinworks stands, your units do 20% more damage to buildings.",
            SectConfig.Wrath       => "While a Chain Altar stands, each of your units an enemy kills raises your army's damage by 1%, up to 12%.",
            _                      => "—",
        });

        // ─────────────────────────────────────────────────────────────────
        // ACTIVE POWER — sect's targetable cooldown ability.
        // Numbers shown at Lv I; in-game effect scales via SectLeverEffects.LevelScalar.
        // ─────────────────────────────────────────────────────────────────
        public static string ActivePowerDescription(string sectId)
        {
            // A canon sect describes its own first active. Without this the
            // tier-less overload kept answering from the legacy switch below,
            // which still advertises retired powers - War's entry there is the
            // old move-speed "War March", a power that no longer exists.
            var canonFirst = SectLeverEffects.ActiveOf(sectId, 1, 1);
            if (canonFirst.Description != null)
            {
                return Loc.T(canonFirst.Description) + "  " +
                       string.Format(Loc.T("Reach: {0}. Cooldown: {1}s."),
                           Loc.T(SectRadii.Label(canonFirst)),
                           BaseCooldown(canonFirst.Cooldown));
            }

            var spec = SectLeverEffects.ActiveOf(sectId);
            if (spec.Kind == SectActivePowerKind.None) return "—";

            string radius    = spec.Radius.ToString("0");
            string magnitude = spec.Magnitude.ToString("0");
            string magX      = spec.Magnitude.ToString("0.0");
            string duration  = spec.Duration.ToString("0");

            string body = sectId switch
            {
                SectConfig.Antiquity   => string.Format(Loc.T("Recall the Codex — enemy attack & ability cooldowns in a {0}m circle stop recovering for {1}s (Lv III also inflates their current cooldowns +50%)."), radius, magnitude),
                SectConfig.Renewal     => string.Format(Loc.T("Heal Circle — restores {0} HP to all allied units within {1}m."), magnitude, radius),
                SectConfig.Fortitude   => string.Format(Loc.T("Bulwark — allied units in {0}m gain +{1} armor for {2}s."), radius, magnitude, duration),
                SectConfig.Prosperity => string.Format(Loc.T("Bounty — every enemy unit in a {0}m circle takes 40% of its health; each one that dies within 10s pays you half its cost."), radius),
                SectConfig.Silence     => string.Format(Loc.T("Whisper-Wind — allied units in {0}m gain x{1} move-speed for {2}s."), radius, magX, duration),
                SectConfig.Justice     => string.Format(Loc.T("Eye of the Law — reveals fog of war in a {0}m circle for {1}s."), radius, duration),
                SectConfig.Veneration  => string.Format(Loc.T("Litany — allied units in {0}m gain x{1} damage for {2}s."), radius, magX, duration),
                SectConfig.Witness     => string.Format(Loc.T("All-Seeing Gaze — reveals fog of war in a {0}m radius for {1}s."), radius, duration),
                _                      => "—",
            };
            return body + "  " + string.Format(Loc.T("Cooldown: {0}s."), BaseCooldown(spec.Cooldown));
        }

        /// <summary>
        /// The cooldown a player without the Shardroot actually
        /// waits: the authored number, since there is no hidden global scale.
        /// These texts have no faction to ask; the Religion panel shows the
        /// fully effective number (SectActivePowerHelper.EffectiveCooldown).
        /// docs/Design/Spells.md section 5.
        /// </summary>
        public static string BaseCooldown(float specCooldown)
            => specCooldown.ToString("0");

        /// <summary>Player-facing name of a damage type ("magic", "true", ...).</summary>
        public static string DamageTypeName(DamageType t) => t switch
        {
            DamageType.Melee  => Loc.T("melee"),
            DamageType.Ranged => Loc.T("ranged"),
            DamageType.Siege  => Loc.T("siege"),
            DamageType.True   => Loc.T("true"),
            _                 => Loc.T("magic"),
        };

        /// <summary>I / II / III for a power level.</summary>
        public static string Roman(int level) => level >= 3 ? "III" : level == 2 ? "II" : "I";

        // ─────────────────────────────────────────────────────────────────
        // TIERED ACTIVES (design 2026-07-05) — name + description per tier.
        // Tier 1 = utility (adoption); tier 2 unlocks at temple Lv 2; tier 3
        // (the ultimate) at temple Lv 3. Only playable sects have tiers 2-3.
        // ─────────────────────────────────────────────────────────────────
        public static string ActiveName(string sectId, int tier)
        {
            // A canon sect names its own three actives (docs/Design/Sects.md).
            // The legacy table below only answers for sects not yet cut over —
            // and it is where the literal "Locked" came from, which is what a
            // pre-canon sect showed on tiers 2 and 3.
            var canon = SectLeverEffects.ActiveOf(sectId, tier, 1);
            if (canon.Name != null) return Loc.T(canon.Name);
            return Loc.T(LegacyActiveName(sectId, tier));
        }

        private static string LegacyActiveName(string sectId, int tier) => (sectId, tier) switch
        {
            (SectConfig.Justice, 1) => "Eye of the Law",
            (SectConfig.Justice, 2) => "Sentence",
            (SectConfig.Justice, 3) => "Final Sentence",
            (SectConfig.Renewal, 1) => "Heal Circle",
            (SectConfig.Renewal, 2) => "Mason's Blessing",
            (SectConfig.Renewal, 3) => "Reckoning of the Rebuilt",
            (SectConfig.War, 1)     => "War March",
            (SectConfig.War, 2)     => "Bloodfury",
            (SectConfig.War, 3)     => "Annihilation",

            // The other nine sects (2026-08-12). Tier names follow each sect's
            // canonical Active in task-063; tiers 2-3 previously fell through to
            // "Locked" because they had no spec — see SectLeverEffects.ActiveOf.
            (SectConfig.Antiquity, 1)   => "Recall the Codex",
            (SectConfig.Antiquity, 2)   => "Deepen the Codex",
            (SectConfig.Antiquity, 3)   => "Seal the Codex",
            (SectConfig.Fortitude, 1)   => "Bulwark",
            (SectConfig.Fortitude, 2)   => "Stoneveil",
            (SectConfig.Fortitude, 3)   => "Unbroken Oath",
            (SectConfig.Prosperity, 1) => "Bounty",
            (SectConfig.Prosperity, 2) => "Wider Bounty",
            (SectConfig.Prosperity, 3) => "Great Bounty",
            (SectConfig.Silence, 1)     => "Whisper-Wind",
            (SectConfig.Silence, 2)     => "Hush",
            (SectConfig.Silence, 3)     => "Entomb",
            (SectConfig.Veneration, 1)  => "Litany",
            (SectConfig.Veneration, 2)  => "Crystal Communion",
            (SectConfig.Veneration, 3)  => "Greater Communion",
            // Canon since 2026-09-08 — the three actives are named by the
            // spec itself; these rows only matter to the legacy tier readout.
            (SectConfig.Witness, 1)     => "Spy Network",
            (SectConfig.Witness, 2)     => "Blinding Glare",
            (SectConfig.Witness, 3)     => "Nowhere to Hide",
            (SectConfig.Ash, 1)         => "Burning Ground",
            (SectConfig.Ash, 2)         => "Pyre",
            (SectConfig.Ash, 3)         => "Ashfall",
            (SectConfig.Ruin, 1)        => "Profane Strike",
            (SectConfig.Ruin, 2)        => "Unmake",
            (SectConfig.Ruin, 3)        => "Undoing",
            (SectConfig.Wrath, 1)       => "Spawn Pyre",
            (SectConfig.Wrath, 2)       => "Wrathfire",
            (SectConfig.Wrath, 3)       => "Final Hour",

            _                       => tier <= 1 ? "Active Power" : "Locked",
        };

        public static string ActivePowerDescription(string sectId, int tier)
            => ActivePowerDescription(sectId, tier, 1);

        /// <summary>
        /// Hover text for one active at one power level. Level comes from
        /// adoption timing (docs/Design/Sects.md section 3), so the same button
        /// reads differently for an early adopter than for a late one.
        /// </summary>
        public static string ActivePowerDescription(string sectId, int tier, int level)
        {
            var canonSpec = SectLeverEffects.ActiveOf(sectId, tier, level);
            if (canonSpec.Description != null)
            {
                return Loc.T(canonSpec.Description) + "  " +
                       string.Format(Loc.T("Reach: {0}. Cooldown: {1}s."),
                           Loc.T(SectRadii.Label(canonSpec)),
                           BaseCooldown(canonSpec.Cooldown));
            }

            if (tier <= 1) return ActivePowerDescription(sectId);
            var spec = SectLeverEffects.ActiveOf(sectId, tier);
            if (spec.Kind == SectActivePowerKind.None) return "—";

            string radius    = spec.Radius.ToString("0");
            string magnitude = spec.Magnitude.ToString("0");
            string magX      = spec.Magnitude.ToString("0.0");
            string duration  = spec.Duration.ToString("0");

            string body = (sectId, tier) switch
            {
                (SectConfig.Justice, 2) => string.Format(Loc.T("Sentence — burst {0} divine damage in a {1}m circle."), magnitude, radius),
                (SectConfig.Justice, 3) => string.Format(Loc.T("Final Sentence — massive {0} divine damage in a {1}m circle. The ultimate verdict."), magnitude, radius),
                (SectConfig.Renewal, 2) => string.Format(Loc.T("Mason's Blessing — allied units in {0}m gain +{1} armor for {2}s."), radius, magnitude, duration),
                (SectConfig.Renewal, 3) => string.Format(Loc.T("Reckoning of the Rebuilt — {0} crushing damage to enemies in a {1}m circle."), magnitude, radius),
                (SectConfig.War, 2)     => string.Format(Loc.T("Bloodfury — allied units in {0}m gain x{1} damage for {2}s."), radius, magX, duration),
                (SectConfig.War, 3)     => string.Format(Loc.T("Annihilation — {0} devastating damage to everything hostile in a {1}m circle."), magnitude, radius),
                _                       => "—",
            };
            return body + "  " + string.Format(Loc.T("Cooldown: {0}s."), BaseCooldown(spec.Cooldown));
        }

        // ─────────────────────────────────────────────────────────────────
        // UNIQUE BUILDING — the sect building (no chapel aura).
        // ─────────────────────────────────────────────────────────────────
        /// <summary>
        /// The sect's building — one per sect, capped at 5 per faction, where
        /// that sect's unit is trained and its research is bought
        /// (docs/Design/Sects.md section 1). There is no chapel aura; every
        /// sect describes its building.
        /// </summary>
        public static string BuildingDescription(string sectId)
        {
            switch (sectId)
            {
                case SectConfig.Antiquity:
                    return Loc.T("Reliquary — a vault for recovered Old Empire artifacts. While it " +
                           "stands your sect powers recharge 15% faster. One per player. Trains the " +
                           "Artificer, recruits the Archivist of Hours, researches Cartography.");
                case SectConfig.Renewal:
                    return Loc.T("Mending Hall — an open-sided infirmary. Damaged units standing in it heal; " +
                           "while it stands your buildings repair themselves out of combat. One per " +
                           "player. Trains the Scar Guard and recruits the Surgeon.");
                case SectConfig.Fortitude:
                    return Loc.T("Stonehold — a windowless blockhouse. While it " +
                           "stands your walls and towers shoot 20% further and hit 25% harder. One per " +
                           "player. Trains the Sallyguard, recruits the Warden, researches Deep Foundations.");
                case SectConfig.Prosperity:
                    return Loc.T("Treasury — while it stands your extractors earn 15% more. One per " +
                           "player. Trains the Bounty Hunter, recruits the Guildmaster, researches " +
                           "Charter of Works.");
                case SectConfig.War:
                    return Loc.T("Muster Yard — an arena of dark stone and chains. While it stands, rituals and revivals cost a fifth fewer lives. One per player. Trains the Warbreaker, recruits the Drovemaster, researches Endless Muster.");
                case SectConfig.Ash:
                    return Loc.T("Ash Pyre — a pyre that never goes out. While it stands, fire does half damage to your units and your great units drink burning blood as if it did not burn. Enemies close to it burn in its heat. One per player. Trains the Ashblade, recruits the Cinderwife, researches Everburning.");
                case SectConfig.Ruin:
                    return Loc.T("Ruinworks — a broken arch and the tools that broke it. While it stands, your units do 20% more damage to buildings; walls still fall only to siege. One per player. Trains the Nullblade, recruits the Wrecker, researches Debris.");
                case SectConfig.Wrath:
                    return Loc.T("Chain Altar — an altar hung with chains. While it stands, each of your units an enemy kills raises your army's damage by 1%, up to 12%; all of it is lost 20 seconds after the last death. One per player. Trains the Chaincaster, recruits the Penitent, researches Blood Debt.");
            }

            // There is no chapel aura (docs/Design/Sects.md section 1), so a
            // sect with no bespoke case above describes its building from the
            // design text rather than composing an aura that no longer exists.
            switch (sectId)
            {
                case SectConfig.Silence:
                    return Loc.T("Hush Vault — a sunken stone cell. Enemy sect powers cast within " +
                           "its footprint cost their caster extra cooldown. Limit 5.");
                case SectConfig.Justice:
                    return Loc.T("Tribunal — a raised court platform. Marked enemies that die " +
                           "anywhere on the map refund a little of its research cost. Limit 5.");
                case SectConfig.Veneration:
                    return Loc.T("Choir Hall — a resonating hall. Friendly units passing through " +
                           "gain a short Fervor bonus. Limit 5.");
                case SectConfig.Witness:
                    return Loc.T("Glass Spire — a thin mirrored tower that sees further than any " +
                           "other building. Cannot be built inside another Spire's sight. Limit 5.");
                default:
                    return "—";
            }
        }

        // ─────────────────────────────────────────────────────────────────
        // UNIT — passive bonus to a unit class (or all units).
        // ─────────────────────────────────────────────────────────────────
        public static string UnitDescription(string sectId)
        {
            var unit = SectLeverEffects.UnitOf(sectId);

            // The whole subject phrase is one key per class: Portuguese needs
            // the article/possessive to agree in gender with the noun, which a
            // "Your {0} gain" template cannot do.
            string lead = unit.AppliesToClass switch
            {
                -1 => Loc.T("Your all units gain "),
                 0 => Loc.T("Your melee units gain "),
                 1 => Loc.T("Your ranged units gain "),
                 2 => Loc.T("Your siege units gain "),
                 6 => Loc.T("Your workers gain "),
                 7 => Loc.T("Your scouts gain "),
                 _ => Loc.T("Your select units gain "),
            };

            var sb = new StringBuilder();
            sb.Append(lead);
            bool any = false;
            if (unit.DamageMultiplier > 1.001f) { sb.Append(string.Format(Loc.T("+{0}% damage"), ((unit.DamageMultiplier - 1f) * 100f).ToString("0"))); any = true; }
            if (unit.ArmorBonus > 0)            { if (any) sb.Append(", "); sb.Append(string.Format(Loc.T("+{0} armor"), unit.ArmorBonus)); any = true; }
            if (unit.HpMultiplier > 1.001f)     { if (any) sb.Append(", "); sb.Append(string.Format(Loc.T("+{0}% HP"), ((unit.HpMultiplier - 1f) * 100f).ToString("0"))); any = true; }
            if (!any) sb.Append(Loc.T("a minor blessing"));
            sb.Append(".");
            return sb.ToString();
        }

        // ─────────────────────────────────────────────────────────────────
        // TECHNOLOGY — describes the lever-upgrade path (P / B / U / A,
        // each Lv I → II → III) thematically. Numbers from LevelScalar:
        // Lv I = 1.0×, Lv II = 1.5×, Lv III = 2.0×.
        // ─────────────────────────────────────────────────────────────────
        public static string TechnologyDescription(string sectId)
        {
            string flavour = Loc.T(sectId switch
            {
                SectConfig.Antiquity   => "More names in the tally — stronger relics, sharper memory.",
                SectConfig.Renewal     => "Deeper communion — walls knit faster, men return from death.",
                SectConfig.Fortitude   => "Heavier hymns — stone grows thicker, melee endure longer.",
                SectConfig.Prosperity => "Deeper ledgers — every fight is bought out, every crossing pays.",
                SectConfig.Silence     => "Longer vigil — archers strike harder while still.",
                SectConfig.Justice     => "Harsher verdict — sentence falls heavier, faster.",
                SectConfig.Veneration  => "Higher fervor — kills bless your army with deeper rage.",
                SectConfig.Witness     => "Farther sight — scouts see the whole map's edges.",
                _                      => "Deeper devotion improves every lever this sect grants.",
            });
            return string.Format(Loc.T("This sect sells no research of its own.  {0}"), flavour);
        }

        // ─────────────────────────────────────────────────────────────────
        // THE SECT UNIT, HERO AND RESEARCH (Sects.md §4, 2026-10-15) — for the
        // religion menu's chips and tree. Sects without an entry answer null.
        // ─────────────────────────────────────────────────────────────────
        public static string SectUnitText(string sectId) => sectId switch
        {
            SectConfig.Antiquity  => Loc.T("Artificer — long-range marksman. Stasis Bolt: every hit slows its target's movement and attacks for 3s. Weak to cavalry and fast melee."),
            SectConfig.Renewal    => Loc.T("Scar Guard — heavy melee shock. Borrowed Breath: more damage the lower its HP. Weak to ranged focus fire."),
            SectConfig.Fortitude  => Loc.T("Sallyguard — halberdier. Stored Strike: charges out of combat; the first blow after deals double. Weak to archers."),
            SectConfig.Prosperity => Loc.T("Bounty Hunter — fast melee. Every 30 seconds it casts Bounty on one nearby enemy unit weaker than itself: the target takes 60% of its health, and if it dies within 10s you are paid half its cost. Weak to heavy infantry."),
            SectConfig.War        => Loc.T("Warbreaker — heavy infantry. Does 4% more damage for each ally close to it, up to 20%. Weak when it is alone."),
            SectConfig.Ash        => Loc.T("Ashblade — fast swordsman. Whoever it strikes burns for 3 damage a second over 4 seconds. Weak to heavy infantry."),
            SectConfig.Ruin       => Loc.T("Nullblade — takes buildings apart: their armour does not stop it and it does 15 more damage to them. Weak against an army."),
            SectConfig.Wrath      => Loc.T("Chaincaster — roots an enemy for 3 seconds, never a hero or a great unit; 30% of its damage passes to the two enemies nearest its target. Weak to fast melee."),
            _ => null,
        };

        public static string HeroText(string sectId) => sectId switch
        {
            SectConfig.Antiquity  => Loc.T("Archivist of Hours — L1 Catalogued: slowed enemies near it take +20% damage. L3 Stamp of Record: one enemy's abilities go on cooldown. L6 Recall: it and nearby allies jump back to where they stood 5s ago. L10 Stop the Hours: every enemy unit on the map is frozen and enemy heroes' abilities go on cooldown."),
            SectConfig.Renewal    => Loc.T("Surgeon — L1 Cauterize: allies nearby are immune to damage over time. L3 Bloodletting: your units nearby attack faster but take more damage for a time. L6 Lancet: one enemy bleeds and cannot be healed for 10s. L10 The Great Rewind: your whole army is healed and the recently fallen return."),
            SectConfig.Fortitude  => Loc.T("Warden — L1 Drillmaster: Sallyguards nearby charge twice as fast. L3 Sally Forth: allies gain speed and Sallyguards are fully charged. L6 Challenge: enemies nearby, siege included, must attack the Warden for 6s. L10 The Realm Holds: hostile units on your ground lose most of their health and your buildings cannot be hurt for a time."),
            SectConfig.Prosperity => Loc.T("Guildmaster — L1 Bounty: enemy units in a small aimed circle take 40% of their health, and each that dies within 10s pays you half its cost; the circle grows with his level. L3 Stake: the extractor under him pays 5% more until it takes damage. L6 Liquidate: demolish one of your buildings for half of everything put into it. L10 Windfall: for 40s everything that dies near him, his own side included, pays you 10% of its cost."),
            SectConfig.War        => Loc.T("Drovemaster — L1 Whip Hand: your Thralls near him do 25% more damage. L3 Come to Heel: Thralls in his sight run to him. L6 Up Again: the next great unit to fall near him rises at once with a quarter of its health. L10 The Last Levy: up to 60 Slaves become Warbreakers for a minute, then die."),
            SectConfig.Ash        => Loc.T("Cinderwife — L1 Coalbearer: no fire hurts her, and fire near her does 50% more to enemies. L3 Furrow: draws a burning line through three enemies or more. L6 Kindle: the blood round an enemy who stands in it catches fire. L10 The World Alight: every enemy unit on the map burns and all blood catches fire."),
            SectConfig.Ruin       => Loc.T("Wrecker — L1 Loose Stones: enemy buildings near him lose half their armour. L3 Stay Down: the nearest enemy building neither shoots nor trains for 20s. L6 Breach: pulls down a wall section. L10 Let It Fall: every enemy building in a wide circle crumbles; a capital, a landmark or a Temple loses half of what it has left."),
            SectConfig.Wrath      => Loc.T("Penitent — L1 Open Wounds: the lower his health, the harder he hits, up to 40% more. L3 Take It On: takes half of what a badly hurt great unit or hero near him suffers. L6 Give Back: one enemy takes all the damage he suffered in the last 10s. L10 The Full Account: all the damage enemies did to you in the last minute goes back to those who did it."),
            _ => null,
        };

        /// <summary>The ward a Litharch that serves this sect can plant
        /// (docs/Design/Sects.md § The Litharch's ward).</summary>
        public static string WardText(string sectId) => sectId switch
        {
            SectConfig.Antiquity  => Loc.T("Celestar Lookout — now and then reveals enemy units in the territories that border the one it stands in."),
            SectConfig.Renewal    => Loc.T("Healing Ward — slowly heals allied units around it."),
            SectConfig.Fortitude  => Loc.T("Repair Ward — slowly repairs allied buildings around it."),
            SectConfig.Prosperity => Loc.T("Bounty Ward — an allied unit that dies inside its circle pays its owner back 30% of its price."),
            SectConfig.War        => Loc.T("War Drum — allied units in its circle attack 10% faster."),
            SectConfig.Ash        => Loc.T("Ember Ward — enemy units in its circle lose 3 health every 2 seconds. It is no fire and lights nothing."),
            SectConfig.Ruin       => Loc.T("Rust Ward — enemy buildings in its circle cannot be repaired."),
            SectConfig.Wrath      => Loc.T("Grudge Ward — an enemy unit that kills one of yours in its circle takes 40 damage."),
            _ => null,
        };

        public static string ResearchText(string sectId) => sectId switch
        {
            SectConfig.Antiquity  => Loc.T("Cartography — every territory you hold is fully visible."),
            // Renewal's old research (the Healing Ward) is retired: the ward
            // comes with a Litharch's service (WardText, decision 125).
            SectConfig.Renewal    => null,
            SectConfig.Fortitude  => Loc.T("Deep Foundations — walls, gates, towers and the Stonehold cost 20% less and build 30% faster."),
            SectConfig.Prosperity => Loc.T("Charter of Works — Gatherer's Huts, Mines and Veilstone Mines cost 20% less to build and to level up."),
            SectConfig.War        => Loc.T("Endless Muster — each hall trains the first two Thralls in its queue at once."),
            SectConfig.Ash        => Loc.T("Everburning — your fires burn 50% longer and hurt 25% more, your own units included."),
            SectConfig.Ruin       => Loc.T("Debris — an enemy building that falls to you bursts: 60 damage to enemy units close to it and 15% of its full health to the enemy buildings beside it."),
            SectConfig.Wrath      => Loc.T("Blood Debt — when an enemy kills one of your units, its full health is shared out among your wounded near it."),
            _ => null,
        };

        // ─────────────────────────────────────────────────────────────────
        // SHORT NAME — strip the "Sect_" prefix for display.
        // ─────────────────────────────────────────────────────────────────
        public static string ShortName(string sectId)
        {
            if (string.IsNullOrEmpty(sectId)) return "?";
            const string p = "Sect_";
            return sectId.StartsWith(p) ? Loc.T(sectId.Substring(p.Length)) : sectId;
        }
    }
}
