// SectLeverEffects.Feraldis.cs
// The powers of the four Feraldis sects, three each at three levels
// (docs/Design/Sects.md section 6). What a number means is said at its slot; what
// a power does is in SectActivePowerSystem.Feraldis.cs, FeraldisSectSystem.cs
// and SeizureSystem.cs.

namespace TheWaningBorder.Economy
{
    public static partial class SectLeverEffects
    {
        /// <summary>The slot Ruin's Seizure is in.</summary>
        public const int SeizureSlot = 3;

        internal static SectActivePowerSpec CanonActiveFeraldis(string sectId, int slot, int level)
        {
            switch (sectId)
            {
                case SectConfig.War:   return War(slot, level);
                case SectConfig.Ash:   return Ash(slot, level);
                case SectConfig.Ruin:  return Ruin(slot, level);
                case SectConfig.Wrath: return Wrath(slot, level);
                default: return default;
            }
        }

        // ═══ WAR, the muster ═══
        private static SectActivePowerSpec War(int slot, int level)
        {
            switch (slot)
            {
                // Bloodfury: magnitude = damage, secondary = armour. Giants under it burn no Glow.
                case 1:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.Bloodfury, SectRadius.Small, "Bloodfury",
                                  "Allies in a small area do 25% more damage for 8s, and giants among them burn no Glow.",
                                  magnitude: 1.25f, duration: 8f, cooldown: SpellLadder.SectTacticalCooldown),
                        2 => Spec(SectActivePowerKind.Bloodfury, SectRadius.Medium, "Bloodfury",
                                  "Allies in a medium area do 25% more damage for 12s, and giants among them burn no Glow.",
                                  magnitude: 1.25f, duration: 12f, cooldown: SpellLadder.SectTacticalCooldown),
                        _ => Spec(SectActivePowerKind.Bloodfury, SectRadius.Large, "Bloodfury",
                                  "Allies in a large area do 25% more damage and gain 5 armour for 12s, and giants among them burn no Glow.",
                                  magnitude: 1.25f, duration: 12f, cooldown: SpellLadder.SectTacticalCooldown, secondary: 5f),
                    };

                // Blood Levy: magnitude = share of full health.
                case 2:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.BloodLevy, SectRadius.Small, "Blood Levy",
                                  "Your units in a small area mend 20% of their health. Each giant mended costs the life of one Slave or Thrall in the area; without one it is not mended.",
                                  magnitude: 0.2f, cooldown: SpellLadder.SectTacticalCooldown),
                        2 => Spec(SectActivePowerKind.BloodLevy, SectRadius.Medium, "Blood Levy",
                                  "Your units in a medium area mend 30% of their health. Each giant mended costs the life of one Slave or Thrall in the area; without one it is not mended.",
                                  magnitude: 0.3f, cooldown: SpellLadder.SectTacticalCooldown),
                        _ => Spec(SectActivePowerKind.BloodLevy, SectRadius.Large, "Blood Levy",
                                  "Your units in a large area mend 40% of their health. Each giant mended costs the life of one Slave or Thrall in the area; without one it is not mended.",
                                  magnitude: 0.4f, cooldown: SpellLadder.SectTacticalCooldown),
                    };

                // Blood Rain: reach sizes the blood it leaves; haste (magnitude) and silence are map-wide.
                default:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.BloodRain, SectRadius.Small, "Blood Rain",
                                  "Blood falls on a small area. For 10s every unit on the map attacks 5% faster and nobody can use an ability or a sect power.",
                                  magnitude: 1.05f, duration: 10f, cooldown: SpellLadder.MapWideCooldown),
                        2 => Spec(SectActivePowerKind.BloodRain, SectRadius.Medium, "Blood Rain",
                                  "Blood falls on a medium area. For 20s every unit on the map attacks 10% faster and nobody can use an ability or a sect power.",
                                  magnitude: 1.10f, duration: 20f, cooldown: SpellLadder.MapWideCooldown),
                        _ => Spec(SectActivePowerKind.BloodRain, SectRadius.Large, "Blood Rain",
                                  "Blood falls on a large area. For 30s every unit on the map attacks 15% faster and nobody can use an ability or a sect power.",
                                  magnitude: 1.15f, duration: 30f, cooldown: SpellLadder.MapWideCooldown),
                    };
            }
        }

        // ═══ ASH, the burning ground ═══
        private static SectActivePowerSpec Ash(int slot, int level)
        {
            switch (slot)
            {
                // Ashen Veil: magnitude = share of shots that miss.
                case 1:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.AshenVeil, SectRadius.Small, "Ashen Veil",
                                  "Smoke covers a small area for 10s. Arrows and bolts at anyone in it miss 30% of the time, yours too.",
                                  magnitude: 0.3f, duration: 10f, cooldown: SpellLadder.SectTacticalCooldown),
                        2 => Spec(SectActivePowerKind.AshenVeil, SectRadius.Medium, "Ashen Veil",
                                  "Smoke covers a medium area for 15s. Arrows and bolts at anyone in it miss 30% of the time, yours too.",
                                  magnitude: 0.3f, duration: 15f, cooldown: SpellLadder.SectTacticalCooldown),
                        _ => Spec(SectActivePowerKind.AshenVeil, SectRadius.Large, "Ashen Veil",
                                  "Smoke covers a large area for 15s. Arrows and bolts at anyone in it miss 50% of the time, yours too.",
                                  magnitude: 0.5f, duration: 15f, cooldown: SpellLadder.SectTacticalCooldown),
                    };

                // Pyre: magnitude = damage a second (SpellLadder.ZoneDps). Fire is ownerless (docs/Design/Fire.md section 3).
                case 2:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.BurningCircle, SectRadius.Small, "Pyre",
                                  "The ground in a small area burns for 15s: 6 damage a second to everyone in it, your own units too.",
                                  magnitude: SpellLadder.ZoneDps(SectRadius.Small, 1), duration: 15f, cooldown: SpellLadder.SectDamageCooldown),
                        2 => Spec(SectActivePowerKind.BurningCircle, SectRadius.Medium, "Pyre",
                                  "The ground in a medium area burns for 30s: 6 damage a second to everyone in it, your own units too.",
                                  magnitude: SpellLadder.ZoneDps(SectRadius.Medium, 2), duration: 30f, cooldown: SpellLadder.SectDamageCooldown),
                        _ => Spec(SectActivePowerKind.BurningCircle, SectRadius.Large, "Pyre",
                                  "The ground in a large area burns for 30s: 6 damage a second to everyone in it, your own units too.",
                                  magnitude: SpellLadder.ZoneDps(SectRadius.Large, 3), duration: 30f, cooldown: SpellLadder.SectDamageCooldown),
                    };

                // Walk the Pyre: magnitude = health a second while in burning ground.
                default:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.WalkThePyre, SectRadius.Small, "Walk the Pyre",
                                  "For 10s fire cannot hurt your units in a small area, and they mend 6 health a second while they stand in fire.",
                                  magnitude: 6f, duration: 10f, cooldown: SpellLadder.SectWildcardCooldown),
                        2 => Spec(SectActivePowerKind.WalkThePyre, SectRadius.Medium, "Walk the Pyre",
                                  "For 15s fire cannot hurt your units in a medium area, and they mend 6 health a second while they stand in fire.",
                                  magnitude: 6f, duration: 15f, cooldown: SpellLadder.SectWildcardCooldown),
                        _ => Spec(SectActivePowerKind.WalkThePyre, SectRadius.Large, "Walk the Pyre",
                                  "For 20s fire cannot hurt your units in a large area, and they mend 6 health a second while they stand in fire.",
                                  magnitude: 6f, duration: 20f, cooldown: SpellLadder.SectWildcardCooldown),
                    };
            }
        }

        // ═══ RUIN, the unmakers ═══
        private static SectActivePowerSpec Ruin(int slot, int level)
        {
            switch (slot)
            {
                // Sunder: magnitude = what siege does to the building, times this.
                case 1:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.Sunder, SectRadius.Single, "Sunder",
                                  "One enemy building loses all armour for 20s.",
                                  magnitude: 1f, duration: 20f, cooldown: SpellLadder.SectTacticalCooldown),
                        2 => Spec(SectActivePowerKind.Sunder, SectRadius.Small, "Sunder",
                                  "Enemy buildings in a small area lose all armour for 20s.",
                                  magnitude: 1f, duration: 20f, cooldown: SpellLadder.SectTacticalCooldown),
                        _ => Spec(SectActivePowerKind.Sunder, SectRadius.Medium, "Sunder",
                                  "Enemy buildings in a medium area lose all armour for 20s, and siege does half as much again to them.",
                                  magnitude: 1.5f, duration: 20f, cooldown: SpellLadder.SectTacticalCooldown),
                    };

                // Unmake: ONE building. Magnitude = share of the health it has left; the small radius is level III's splash.
                case 2:
                    return level switch
                    {
                        1 => AsTrue(Spec(SectActivePowerKind.UnmakeBuilding, SectRadius.Small, "Unmake",
                                  "One enemy building loses 40% of the health it has left.",
                                  magnitude: UnmakeFraction * LevelScalar(1), cooldown: SpellLadder.SectDamageCooldown)),
                        2 => AsTrue(Spec(SectActivePowerKind.UnmakeBuilding, SectRadius.Small, "Unmake",
                                  "One enemy building loses 60% of the health it has left.",
                                  magnitude: UnmakeFraction * LevelScalar(2), cooldown: SpellLadder.SectDamageCooldown)),
                        _ => AsTrue(Spec(SectActivePowerKind.UnmakeBuilding, SectRadius.Small, "Unmake",
                                  "One enemy building loses 80% of the health it has left. Others in a small area around it lose 25%.",
                                  magnitude: UnmakeFraction * LevelScalar(3), cooldown: SpellLadder.SectDamageCooldown)),
                    };

                // Seizure: magnitude = share of its health at or below which a building can be taken, secondary = seconds to make its ground yours.
                default:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.Seizure, SectRadius.Single, "Seizure",
                                  "One enemy building with 25% of its health or less becomes yours. On ground that is not yours it stands for 60s: claim the territory by then, or it falls and pays you its bounty. Never a capital, a landmark, a Temple, a sect building or a wall.",
                                  magnitude: 0.25f, secondary: 60f, cooldown: SpellLadder.SectWildcardCooldown),
                        2 => Spec(SectActivePowerKind.Seizure, SectRadius.Single, "Seizure",
                                  "One enemy building with 35% of its health or less becomes yours. On ground that is not yours it stands for 60s: claim the territory by then, or it falls and pays you its bounty. Never a capital, a landmark, a Temple, a sect building or a wall.",
                                  magnitude: 0.35f, secondary: 60f, cooldown: SpellLadder.SectWildcardCooldown),
                        _ => Spec(SectActivePowerKind.Seizure, SectRadius.Single, "Seizure",
                                  "One enemy building with 50% of its health or less becomes yours. On ground that is not yours it stands for 60s: claim the territory by then, or it falls and pays you its bounty. Never a capital, a landmark, a Temple, a sect building or a wall.",
                                  magnitude: 0.50f, secondary: 60f, cooldown: SpellLadder.SectWildcardCooldown),
                    };
            }
        }

        // ═══ WRATH, the forsaken ═══
        private static SectActivePowerSpec Wrath(int slot, int level)
        {
            switch (slot)
            {
                // Final Hour: magnitude = what a burst does.
                case 1:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.FinalHour, SectRadius.Small, "Final Hour",
                                  "For 12s allies in a small area cannot fall. Whoever has less than 10% of its health when it ends dies and bursts for 60 damage to the enemies around it.",
                                  magnitude: 60f, duration: 12f, cooldown: SpellLadder.SectTacticalCooldown),
                        2 => Spec(SectActivePowerKind.FinalHour, SectRadius.Medium, "Final Hour",
                                  "For 15s allies in a medium area cannot fall. Whoever has less than 10% of its health when it ends dies and bursts for 60 damage to the enemies around it.",
                                  magnitude: 60f, duration: 15f, cooldown: SpellLadder.SectTacticalCooldown),
                        _ => Spec(SectActivePowerKind.FinalHour, SectRadius.Large, "Final Hour",
                                  "For 15s allies in a large area cannot fall. Whoever has less than 10% of its health when it ends dies and bursts for 60 damage to the enemies around it, and leaves blood.",
                                  magnitude: 60f, duration: 15f, cooldown: SpellLadder.SectTacticalCooldown),
                    };

                // Spite: the level scales the area only. Magnitude = most a head can take.
                case 2:
                    return level switch
                    {
                        1 => AsTrue(Spec(SectActivePowerKind.SpitePool, SectRadius.Small, "Spite",
                                  "All the damage the enemies in a small area have done this match is shared out among them, at most 120 each.",
                                  magnitude: SpellLadder.ConditionalCap(SectRadius.Small, 1), cooldown: SpellLadder.SectDamageCooldown)),
                        2 => AsTrue(Spec(SectActivePowerKind.SpitePool, SectRadius.Medium, "Spite",
                                  "All the damage the enemies in a medium area have done this match is shared out among them, at most 120 each.",
                                  magnitude: SpellLadder.ConditionalCap(SectRadius.Medium, 2), cooldown: SpellLadder.SectDamageCooldown)),
                        _ => AsTrue(Spec(SectActivePowerKind.SpitePool, SectRadius.Large, "Spite",
                                  "All the damage the enemies in a large area have done this match is shared out among them, at most 120 each.",
                                  magnitude: SpellLadder.ConditionalCap(SectRadius.Large, 3), cooldown: SpellLadder.SectDamageCooldown)),
                    };

                // One Chain: magnitude = share that runs on, secondary = most a head can take of it.
                default:
                    return level switch
                    {
                        1 => Spec(SectActivePowerKind.OneChain, SectRadius.Small, "One Chain",
                                  "Enemies in a small area are chained for 8s: 30% of what one suffers each of the others suffers too, at most 60 each in all.",
                                  magnitude: 0.3f, duration: 8f, secondary: 60f, cooldown: SpellLadder.SectWildcardCooldown),
                        2 => Spec(SectActivePowerKind.OneChain, SectRadius.Medium, "One Chain",
                                  "Enemies in a medium area are chained for 10s: 30% of what one suffers each of the others suffers too, at most 60 each in all.",
                                  magnitude: 0.3f, duration: 10f, secondary: 60f, cooldown: SpellLadder.SectWildcardCooldown),
                        _ => Spec(SectActivePowerKind.OneChain, SectRadius.Large, "One Chain",
                                  "Enemies in a large area are chained for 12s: 30% of what one suffers each of the others suffers too, at most 60 each in all.",
                                  magnitude: 0.3f, duration: 12f, secondary: 60f, cooldown: SpellLadder.SectWildcardCooldown),
                    };
            }
        }
    }
}
