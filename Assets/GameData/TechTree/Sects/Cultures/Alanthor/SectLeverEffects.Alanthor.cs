// The four Alanthor sects' powers — docs/Design/Sects.md §4 (rewritten
// 2026-10-15). Slot is WHICH power: 1 = A (damage or heal), 2 = B (buff or
// debuff), 3 = ★ (the wildcard). Level is the chapel level (I / II / III,
// one higher under Concord). Every radius is one of the four in SectRadii;
// every damage and heal number comes off the SpellLadder (Spells.md §8).
//
// The non-Alanthor sects resolve through their own tables; ActiveOf falls
// through when CanonActive returns Kind = None.

namespace TheWaningBorder.Economy
{
    public static partial class SectLeverEffects
    {
        internal static SectActivePowerSpec CanonActiveAlanthor(string sectId, int slot, int level)
        {
            switch (sectId)
            {
                case SectConfig.Antiquity:  return Antiquity(slot, level);
                case SectConfig.Renewal:    return Renewal(slot, level);
                case SectConfig.Fortitude:  return Fortitude(slot, level);
                case SectConfig.Prosperity: return Prosperity(slot, level);
                default: return default;
            }
        }

        private static SectRadius Grow(int level)
            => level <= 1 ? SectRadius.Small : level == 2 ? SectRadius.Medium : SectRadius.Large;

        /// <summary>
        /// THE UNLOCK ORDER (decision 63, 2026-11-15; Sects.md § Unlock order).
        /// A sect's powers unlock in slot order - slot 1 first, the wildcard
        /// last - and a sect's first power is never a damage power. In the
        /// three sects whose damage power is written below as "case 1", the
        /// first two slots trade places: slot 1 is the buff / debuff, slot 2
        /// the damage. Renewal (a heal first) is not swapped. The case labels
        /// in those three functions are therefore the PAIR (1 = damage,
        /// 2 = buff or debuff), not the slot.
        /// </summary>
        private static int DamageSecond(int slot) => slot == 1 ? 2 : slot == 2 ? 1 : slot;

        // ═══════════════════════════════════════════════════════════════════
        // SECT OF ANTIQUITY — the Registry.
        // ═══════════════════════════════════════════════════════════════════
        private static SectActivePowerSpec Antiquity(int slot, int level)
        {
            // Unlock order: Embargo, Trespass, Friendly Fire.
            switch (DamageSecond(slot))
            {
                // Trespass — full damage to enemies inside the caster's
                // territory, half outside. Reach grows, so the band holds.
                case 1:
                {
                    var reach = Grow(level);
                    float dmg = SpellLadder.Damage(reach, level);
                    return Spec(SectActivePowerKind.TrespassStrike, reach, "Trespass",
                        $"Enemies in a {SectRadii.Label(reach)} area take {dmg:0} damage inside your territory, {dmg * 0.5f:0} outside it.",
                        magnitude: dmg, cooldown: SpellLadder.SectDamageCooldown);
                }

                // Embargo — ALWAYS one building; the level buys time.
                case 2:
                {
                    float seconds = level <= 1 ? 20f : level == 2 ? 30f : 40f;
                    return Spec(SectActivePowerKind.BuildingShutdown, SectRadius.Single, "Embargo",
                        $"One enemy building stops training, research and income for {seconds:0}s. Queue progress is kept.",
                        duration: seconds, cooldown: SpellLadder.SectTacticalCooldown);
                }

                // Friendly Fire — units in the area turn on everyone around them.
                default:
                    return level switch
                    {
                        // Secondary = the share of the enemy units in the
                        // circle that go mad (2026-10-24: 30 %, not all).
                        1 => Spec(SectActivePowerKind.HostileConversion, SectRadius.Small, "Friendly Fire",
                                  "30% of the enemy units in a small area go mad for 8s: their owner loses control and they attack everyone near them, their own side included. A Heal cures them.",
                                  duration: 8f, cooldown: SpellLadder.FriendlyFireCooldown, secondary: 0.30f),
                        2 => Spec(SectActivePowerKind.HostileConversion, SectRadius.Medium, "Friendly Fire",
                                  "30% of the enemy units in a medium area go mad for 20s: their owner loses control and they attack everyone near them, their own side included. A Heal cures them.",
                                  duration: 20f, cooldown: SpellLadder.FriendlyFireCooldown, secondary: 0.30f),
                        _ => Spec(SectActivePowerKind.HostileConversion, SectRadius.Large, "Friendly Fire",
                                  "30% of the enemy units in a large area go mad until killed or healed: their owner loses control and they attack everyone near them, their own side included.",
                                  duration: Permanent, cooldown: SpellLadder.FriendlyFireCooldown, secondary: 0.30f),
                    };
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // SECT OF RENEWAL — the Hospices.
        // ═══════════════════════════════════════════════════════════════════
        private static SectActivePowerSpec Renewal(int slot, int level)
        {
            switch (slot)
            {
                // Heal — a fraction of max HP, units and buildings.
                case 1:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.HealCirclePercent, SectRadius.Small, "Heal",
                                  "Restore 30% of max HP to your units and buildings in a small area, and cure Friendly Fire.",
                                  magnitude: 0.30f, cooldown: SpellLadder.SectTacticalCooldown),
                        2 => Spec(SectActivePowerKind.HealCirclePercent, SectRadius.Medium, "Heal",
                                  "Restore 40% of max HP in a medium area, and cure Friendly Fire.",
                                  magnitude: 0.40f, cooldown: SpellLadder.SectTacticalCooldown),
                        _ => Spec(SectActivePowerKind.HealCirclePercent, SectRadius.Medium, "Heal",
                                  "Restore 60% of max HP in a medium area, and cure Friendly Fire.",
                                  magnitude: 0.60f, cooldown: SpellLadder.SectTacticalCooldown),
                    };

                // Lifeline — cannot drop below 1 HP and takes 50 % less
                // damage (2026-10-24). Magnitude = heal on expiry, Secondary =
                // the damage-taken multiplier.
                case 2:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.DeathWard, SectRadius.Small, "Lifeline",
                                  "Your units in a small area take 50% less damage and cannot drop below 1 HP for 6s.",
                                  duration: 6f, cooldown: SpellLadder.SectTacticalCooldown, secondary: 0.5f),
                        2 => Spec(SectActivePowerKind.DeathWard, SectRadius.Small, "Lifeline",
                                  "Your units in a small area take 50% less damage and cannot drop below 1 HP for 12s.",
                                  duration: 12f, cooldown: SpellLadder.SectTacticalCooldown, secondary: 0.5f),
                        _ => Spec(SectActivePowerKind.DeathWard, SectRadius.Medium, "Lifeline",
                                  "Medium area, 12s: 50% less damage taken, cannot drop below 1 HP; survivors heal 25% when it ends.",
                                  magnitude: 0.25f, duration: 12f, cooldown: SpellLadder.SectTacticalCooldown, secondary: 0.5f),
                    };

                // Revive — the fallen of the match return weakened (decision 158).
                default:
                {
                    var reach = Grow(level);
                    float frac = level <= 1 ? 0.30f : level == 2 ? 0.40f : 0.50f;
                    float most = level <= 1 ? 5f : level == 2 ? 10f : 15f;
                    return Spec(SectActivePowerKind.Revive, reach, "Revive",
                        $"Your units that fell in a {SectRadii.Label(reach)} area since the match began return at {frac * 100f:0}% HP, at most {most:0}, the last to fall first. Heroes excluded. While you aim, green shows where your dead lie: the lighter, the more.",
                        magnitude: frac, secondary: most,
                        cooldown: SpellLadder.SectWildcardCooldown);
                }
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // SECT OF FORTITUDE — the Wardens.
        // ═══════════════════════════════════════════════════════════════════

        /// <summary>Ward Discharge: the shortest time between two detonations
        /// of one ward, so a ward's charges never all go off in one tick on
        /// one unit. The ward's duration and charge count are per level, in
        /// the spec below.</summary>
        public const float WardDetonationGap = 1.5f;

        /// <summary>Ward Discharge: how far from the cast point the armed
        /// structure may stand (the pick, not the trigger).</summary>
        public const float WardPickRadius = 8f;

        private static SectActivePowerSpec Fortitude(int slot, int level)
        {
            // Unlock order: Emergency Repairs, Ward Discharge, Fortify.
            switch (DamageSecond(slot))
            {
                // Ward Discharge (2026-11-15) — the building is warded for
                // Duration seconds and holds Secondary charges, each one
                // detonation. Radius is both the TRIGGER range and the blast
                // radius, measured from the building; each detonation is the
                // Small band.
                case 1:
                {
                    var reach = Grow(level);
                    float minutes = level <= 1 ? 5f : level == 2 ? 8f : 12f;
                    float charges = level <= 1 ? 1f : level == 2 ? 3f : 8f;
                    float dmg = SpellLadder.Damage(SectRadius.Small, 1);
                    return Spec(SectActivePowerKind.WardCharge, reach, "Ward Discharge",
                        $"Ward one of your buildings for {minutes:0} min with {charges:0} charge(s), seen as wisps circling it. Each time an enemy unit comes within {SectRadii.Metres(reach):0} m, one charge detonates for {dmg:0} damage to every enemy unit in range. Unused charges vanish when the time runs out.",
                        magnitude: dmg, duration: minutes * 60f, secondary: charges,
                        cooldown: SpellLadder.DeployableCooldown);
                }

                // Emergency Repairs — Magnitude is the bonus HP fraction; III reflects.
                case 2:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.BuildingHpBuff, SectRadius.Single, "Emergency Repairs",
                                  "One building gains +100% HP for 15s.",
                                  magnitude: 1.0f, duration: 15f, cooldown: SpellLadder.SectTacticalCooldown),
                        2 => Spec(SectActivePowerKind.BuildingHpBuff, SectRadius.Small, "Emergency Repairs",
                                  "Your buildings in a small area gain +100% HP for 15s.",
                                  magnitude: 1.0f, duration: 15f, cooldown: SpellLadder.SectTacticalCooldown),
                        _ => Spec(SectActivePowerKind.BuildingHpBuff, SectRadius.Medium, "Emergency Repairs",
                                  "Your buildings in a medium area gain +100% HP for 15s and reflect 20% of melee damage.",
                                  magnitude: 1.0f, duration: 15f, cooldown: SpellLadder.SectTacticalCooldown),
                    };

                // Fortify — a permanent, complete structure. Magnitude picks
                // Tower / Fortification / Fortress; the cooldown climbs
                // steeply with the level so a Fortress cannot be spammed.
                default:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.RaiseTower, SectRadius.Single, "Fortify",
                                  "Raise a permanent, complete Fortified Tower.",
                                  magnitude: 1f, duration: Permanent, cooldown: 120f),
                        2 => Spec(SectActivePowerKind.RaiseTower, SectRadius.Single, "Fortify",
                                  "Raise a permanent, complete Fortification.",
                                  magnitude: 2f, duration: Permanent, cooldown: 300f),
                        _ => Spec(SectActivePowerKind.RaiseTower, SectRadius.Single, "Fortify",
                                  "Raise a permanent, complete Fortified Keep.",
                                  magnitude: 3f, duration: Permanent, cooldown: 600f),
                    };
            }
        }

        // ═══════════════════════════════════════════════════════════════════
        // SECT OF PROSPERITY — the Guild.
        // ═══════════════════════════════════════════════════════════════════

        private static SectActivePowerSpec Prosperity(int slot, int level)
        {
            // Reworked 2026-11-10 (Sects.md Sect of Prosperity, decision 47).
            // Unlock order: Overtime, Bounty, Plenty.
            switch (DamageSecond(slot))
            {
                // Bounty — a price on a fight (decision 59, 2026-11-15): every
                // hostile unit in the area takes 40% of its maximum health and
                // is marked; a marked unit that dies within 10 s pays the
                // CASTER half its cost (ProsperityBounty). Its own circles,
                // 8 / 12 / 15 m, smaller than the sect ladder's.
                case 1:
                {
                    var reach = Grow(level);
                    float r = TheWaningBorder.Sects.ProsperityBounty.PowerRadius(level);
                    var spec = Spec(SectActivePowerKind.Bounty, reach, "Bounty",
                        $"Every enemy unit in a {r:0}m circle takes {TheWaningBorder.Sects.ProsperityBounty.StrikeShare * 100f:0}% of its health and is marked for {TheWaningBorder.Sects.ProsperityBounty.MarkSeconds:0}s; each marked unit that dies pays you {TheWaningBorder.Sects.ProsperityBounty.PayShare * 100f:0}% of its cost. Heroes are immune.",
                        cooldown: 90f);
                    spec.Radius = r;
                    return spec;
                }

                // Overtime — every one of your buildings in the area works faster.
                case 2:
                {
                    var reach = Grow(level);
                    float mult = level <= 1 ? 1.5f : level == 2 ? 1.75f : 2f;
                    return Spec(SectActivePowerKind.Overtime, reach, "Overtime",
                        $"Your buildings in a {SectRadii.Label(reach)} area train, research and produce {(mult - 1f) * 100f:0}% faster for 20s.",
                        magnitude: mult, duration: 20f, cooldown: SpellLadder.SectTacticalCooldown);
                }

                // Plenty — raise a capturable Counting House (CountingHouse);
                // magnitude is its level. The cooldown climbs like Fortify's.
                default:
                {
                    string pays = level <= 1 ? "supplies and iron" : level == 2 ? "supplies, iron and veilstone" : "supplies, iron, veilstone and religion points";
                    return Spec(SectActivePowerKind.Plenty, SectRadius.Single, "Plenty",
                        $"Raise a Counting House that slowly pays its holder {pays}. Anyone can capture it, like a monument.",
                        magnitude: level, duration: Permanent,
                        cooldown: level <= 1 ? 120f : level == 2 ? 300f : 600f);
                }
            }
        }

        // ── Retired with the Sect of Reclamation (2026-10-15) ─────────────
        // Harvest the Veil is no longer cast. Its ticker in
        // AlanthorSectEffectSystem still reads these for any NodeOverYield
        // left in an old world; delete both together.
        public static void HarvestYield(int level, out int supplies, out int iron,
                                        out int veilstone)
        {
            supplies = 0; iron = 0; veilstone = 0;
        }

        public const float HarvestTickSeconds = 5f;
    }
}
