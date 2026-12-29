// UnitSkills.cs
// A MILITARY UNIT'S AUTOMATIC SKILLS, as one list (2026-11-29): the skills a
// normal unit uses by itself - the triggered combat passives (Charge, Shield
// Wall, Parry, Reckless Attack, Deploy Stakes, Siege Screens, Galloping, and
// the Archery Range's Double Shot, Arrow Shower, Pavise, Charged Shot), the
// Siege Yard's Ranging Shot, the Cannon's Shrapnel and Rapid Fire, and the ability cards a unit casts on its own
// (Choreographed Volleys, War Horn, Full Gallop).
//
// Two things live here:
//   * the SWITCH: every skill is used automatically unless its owner was told
//     not to (UnitSkillSwitches, a bit per skill, absent = everything on).
//     The switch is simulation state, changed only by the lockstep command
//     SetSkillAutoCast (CommandRouter.Skills.cs), and read wherever a skill
//     triggers (CombatDamageHelper, AlanthorCombatPassiveSystem,
//     AlanthorGallopSystem, UnitAutoCastSystem);
//   * the READ MODEL: Collect lists the skills a unit holds with their state
//     and cooldown, for the unit actions panel. Read-only.
//
// Heroes are not covered: their abilities cast themselves under
// HeroAutoCastSystem and are shown by the spells bar (docs/Design/Heroes.md).

using System.Collections.Generic;
using Unity.Entities;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Abilities
{
    /// <summary>A skill's stable id. The value is its BIT in
    /// <see cref="UnitSkillSwitches.Off"/> and crosses the lockstep wire:
    /// append only, never renumber.</summary>
    public enum UnitSkillId : byte
    {
        Charge = 0,
        ShieldWall = 1,
        Parry = 2,
        RecklessAttack = 3,
        DeployStakes = 4,
        SiegeScreens = 5,
        Galloping = 6,
        RangingShot = 7,
        ChoreographedVolleys = 8,
        WarHorn = 9,
        FullGallop = 10,
        DoubleShot = 11,
        ArrowShower = 12,
        Pavise = 13,
        ChargedShot = 14,
        Shrapnel = 15,
        RapidFire = 16,
        IronShodRam = 17,
        IncendiaryShot = 18,
    }

    /// <summary>Which automatic skills this unit was told NOT to use: bit
    /// (1 &lt;&lt; UnitSkillId) set = off. A unit without the component uses
    /// every skill it has (the default).</summary>
    public struct UnitSkillSwitches : IComponentData
    {
        public uint Off;
    }

    public enum UnitSkillPhase : byte
    {
        /// <summary>Armed: it will trigger the next time its condition is met.</summary>
        Ready = 0,
        /// <summary>Spent: waiting out its cooldown or re-arming.</summary>
        Recharging = 1,
        /// <summary>Its effect is running now.</summary>
        Active = 2,
    }

    /// <summary>One skill of one unit, for display.</summary>
    public struct UnitSkillInfo
    {
        public UnitSkillId Id;
        /// <summary>The tech that grants it: its name, description and icon.</summary>
        public string TechId;
        /// <summary>English display name (the panel localises it).</summary>
        public string Name;
        /// <summary>UnitAbilities slot of a cast skill, -1 for the others.</summary>
        public int CardSlot;
        public UnitSkillPhase Phase;
        /// <summary>Seconds until it is ready again, and the full wait, for
        /// the cooldown dial. Total 0 = no dial.</summary>
        public float Remaining, Total;
        /// <summary>True when Remaining / Total count SWINGS, not seconds
        /// (Reckless Attack).</summary>
        public bool CountsSwings;
        /// <summary>Automatic use is on.</summary>
        public bool On;
        /// <summary>The player may also trigger it by hand (left click).</summary>
        public bool Manual;
    }

    public static class UnitSkills
    {
        public const string VolleysCard = "Choreographed Volleys";
        public const string WarHornCard = "War Horn";
        public const string FullGallopCard = "Full Gallop";

        public const int Count = 19;

        public static uint Bit(UnitSkillId id) => 1u << (int)id;

        // ── The switch ───────────────────────────────────────────────────

        public static bool IsOn(EntityManager em, Entity e, UnitSkillId id)
            => !em.HasComponent<UnitSkillSwitches>(e)
               || (em.GetComponentData<UnitSkillSwitches>(e).Off & Bit(id)) == 0;

        /// <summary>Burst form for jobs and ISystems that hold a lookup.</summary>
        public static bool IsOn(in ComponentLookup<UnitSkillSwitches> lookup, Entity e, UnitSkillId id)
            => !lookup.TryGetComponent(e, out var s) || (s.Off & (1u << (int)id)) == 0;

        /// <summary>Turn a skill's automatic use on or off. The executor of
        /// the SetSkillAutoCast command: every peer runs it on the same tick.</summary>
        public static void Set(EntityManager em, Entity e, UnitSkillId id, bool on)
        {
            if (e == Entity.Null || !em.Exists(e) || (int)id >= Count) return;
            bool has = em.HasComponent<UnitSkillSwitches>(e);
            uint off = has ? em.GetComponentData<UnitSkillSwitches>(e).Off : 0u;
            uint next = on ? off & ~Bit(id) : off | Bit(id);
            if (next == off) return;
            var v = new UnitSkillSwitches { Off = next };
            if (has) em.SetComponentData(e, v);
            else em.AddComponentData(e, v);
        }

        // ── Cast skills: which card is which skill ───────────────────────

        private static int _volleys = -2, _warHorn = -2, _fullGallop = -2;

        private static void ResolveCards()
        {
            if (_volleys != -2) return;
            _volleys = AbilityCatalog.IndexOf(VolleysCard);
            _warHorn = AbilityCatalog.IndexOf(WarHornCard);
            _fullGallop = AbilityCatalog.IndexOf(FullGallopCard);
        }

        /// <summary>The skill a catalog card is, when it is one a normal unit
        /// casts by itself.</summary>
        public static bool TrySkillOfCard(int cardIndex, out UnitSkillId id)
        {
            ResolveCards();
            id = default;
            if (cardIndex < 0) return false;
            if (cardIndex == _volleys) { id = UnitSkillId.ChoreographedVolleys; return true; }
            if (cardIndex == _warHorn) { id = UnitSkillId.WarHorn; return true; }
            if (cardIndex == _fullGallop) { id = UnitSkillId.FullGallop; return true; }
            return false;
        }

        /// <summary>True for a normal (non-hero) unit whose every usable
        /// active ability is a skill the actions panel draws - the spells bar
        /// then has nothing of its own to show for it.</summary>
        public static bool DrawsAllActives(EntityManager em, Entity e)
        {
            if (!em.Exists(e) || em.HasComponent<HeroLevel>(e) || !em.HasComponent<UnitAbilities>(e)) return false;
            var ua = em.GetComponentData<UnitAbilities>(e);
            bool any = false;
            for (int s = 0; s < UnitAbilities.Count; s++)
            {
                var card = AbilityCatalog.Get(ua.Get(s));
                if (card == null || card.Activation != AbilityActivation.Active) continue;
                if (!AbilityQuery.IsUnlocked(em, e, card)) continue;
                if (!TrySkillOfCard(ua.Get(s), out _)) return false;
                any = true;
            }
            return any;
        }

        // ── The read model ───────────────────────────────────────────────

        /// <summary>
        /// The skills <paramref name="e"/> holds right now, in id order,
        /// appended to <paramref name="into"/>. Empty for a hero, a building
        /// or a unit with none. Read-only; presentation may call it.
        /// </summary>
        public static void Collect(EntityManager em, Entity e, List<UnitSkillInfo> into)
        {
            if (e == Entity.Null || !em.Exists(e) || !em.HasComponent<UnitTag>(e)) return;
            if (em.HasComponent<HeroLevel>(e) || em.HasComponent<BuildingTag>(e)) return;
            uint off = em.HasComponent<UnitSkillSwitches>(e) ? em.GetComponentData<UnitSkillSwitches>(e).Off : 0u;

            // Charge: armed -> charging (window) -> re-arming out of combat.
            if (TransientState.Active<FirstStrike>(em, e))
            {
                var fs = em.GetComponentData<FirstStrike>(e);
                bool cavalry = em.HasComponent<ArmorTypeData>(e)
                    && em.GetComponentData<ArmorTypeData>(e).Value == ArmorType.Cavalry;
                var info = fs.Skill == (byte)UnitSkillId.IronShodRam
                    ? New(UnitSkillId.IronShodRam, "IronShodRam", "Iron-Shod Ram", off)
                    : New(UnitSkillId.Charge, cavalry ? "CavalryCharge" : "Charge", "Charge", off);
                if (fs.WindowRemaining > 0f)
                {
                    info.Phase = UnitSkillPhase.Active;
                    info.Remaining = fs.WindowRemaining; info.Total = fs.WindowSeconds;
                }
                else if (fs.Ready == 0)
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Remaining = Left(fs.RearmSeconds - fs.OutOfCombatTimer); info.Total = fs.RearmSeconds;
                }
                into.Add(info);
            }
            if (em.HasComponent<ShieldWallState>(e))
            {
                var sw = em.GetComponentData<ShieldWallState>(e);
                var info = New(UnitSkillId.ShieldWall, "ShieldWall", "Shield Wall", off);
                if (sw.Ready == 0)
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Total = AlanthorPassiveTuning.ShieldWallStillSeconds;
                    info.Remaining = Left(info.Total - sw.StillTimer);
                }
                into.Add(info);
            }
            if (em.HasComponent<ParryState>(e))
            {
                var p = em.GetComponentData<ParryState>(e);
                var info = New(UnitSkillId.Parry, "Parry", "Parry", off);
                if (p.CooldownRemaining > 0f)
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Remaining = p.CooldownRemaining; info.Total = p.CooldownSeconds;
                }
                into.Add(info);
            }
            if (em.HasComponent<RecklessState>(e))
            {
                var r = em.GetComponentData<RecklessState>(e);
                var info = New(UnitSkillId.RecklessAttack, "RecklessAttack", "Reckless Attack", off);
                if (r.VulnerableRemaining > 0f)
                {
                    info.Phase = UnitSkillPhase.Active;
                    info.Remaining = r.VulnerableRemaining; info.Total = r.VulnerableSeconds;
                }
                else if (r.Every > 0 && r.Count > 0)
                {
                    // Counting swings toward the next sweep.
                    info.Phase = UnitSkillPhase.Recharging;
                    info.CountsSwings = true;
                    info.Remaining = r.Every - r.Count; info.Total = r.Every;
                }
                into.Add(info);
            }
            if (em.HasComponent<StakesState>(e))
            {
                // Planted = in effect; otherwise the stand-still clock.
                var st = em.GetComponentData<StakesState>(e);
                var info = New(UnitSkillId.DeployStakes, "DeployStakes", "Deploy Stakes", off);
                if (st.Stake != Entity.Null) info.Phase = UnitSkillPhase.Active;
                else
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Total = st.StillSeconds;
                    info.Remaining = Left(st.StillSeconds - st.StillTimer);
                }
                into.Add(info);
            }
            if (em.HasComponent<SiegeScreens>(e))
            {
                var ss = em.GetComponentData<SiegeScreens>(e);
                var info = New(UnitSkillId.SiegeScreens, "SiegeScreens", "Siege Screens", off);
                if (ss.Ready != 0) info.Phase = UnitSkillPhase.Active;
                else
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Total = AlanthorPassiveTuning.SiegeScreensStillSeconds;
                    info.Remaining = Left(info.Total - ss.StillTimer);
                }
                into.Add(info);
            }
            if (em.HasComponent<GallopState>(e))
            {
                var g = em.GetComponentData<GallopState>(e);
                var info = New(UnitSkillId.Galloping, AlanthorGallop.TechId, "Galloping", off);
                if (g.Active != 0) info.Phase = UnitSkillPhase.Active;
                else if (g.MovingSeconds > 0f && g.AfterSeconds > 0f)
                {
                    // Riding, not yet at the gallop.
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Remaining = Left(g.AfterSeconds - g.MovingSeconds); info.Total = g.AfterSeconds;
                }
                into.Add(info);
            }

            // The Archery Range's (ArcherySkills.cs).
            if (em.HasComponent<DoubleShotState>(e))
            {
                var ds = em.GetComponentData<DoubleShotState>(e);
                var info = New(UnitSkillId.DoubleShot, "DoubleShot", "Double Shot", off);
                if (ds.Every > 0 && ds.Count < ds.Every)
                {
                    // Counting shots toward the next double.
                    info.Phase = UnitSkillPhase.Recharging;
                    info.CountsSwings = true;
                    info.Remaining = ds.Every - ds.Count; info.Total = ds.Every;
                }
                into.Add(info);
            }
            if (em.HasComponent<ArrowShowerState>(e))
            {
                var sh = em.GetComponentData<ArrowShowerState>(e);
                var info = New(UnitSkillId.ArrowShower, "ArrowShower", "Arrow Shower", off);
                if (sh.ArrowsLeft > 0)
                {
                    info.Phase = UnitSkillPhase.Active;
                    info.Remaining = sh.CooldownRemaining; info.Total = sh.CooldownSeconds;
                }
                else if (sh.CooldownRemaining > 0f)
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Remaining = sh.CooldownRemaining; info.Total = sh.CooldownSeconds;
                }
                into.Add(info);
            }
            if (em.HasComponent<PaviseState>(e))
            {
                var pv = em.GetComponentData<PaviseState>(e);
                var info = New(UnitSkillId.Pavise, "Pavise", "Pavise", off);
                if (pv.Ready != 0) info.Phase = UnitSkillPhase.Active;
                else
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Total = pv.StillSeconds;
                    info.Remaining = Left(pv.StillSeconds - pv.StillTimer);
                }
                into.Add(info);
            }
            if (em.HasComponent<ChargedShotState>(e))
            {
                var cs = em.GetComponentData<ChargedShotState>(e);
                var info = New(UnitSkillId.ChargedShot, "ChargedShot", "Charged Shot", off);
                if (cs.Phase != 0) info.Phase = UnitSkillPhase.Active;   // winding up
                else if (cs.CooldownRemaining > 0f)
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Remaining = cs.CooldownRemaining; info.Total = cs.CooldownSeconds;
                }
                into.Add(info);
            }

            // The Catapult's burning stones: every one of them, so there is no clock.
            if (em.HasComponent<IncendiaryShot>(e)) into.Add(New(UnitSkillId.IncendiaryShot, IncendiaryShot.TechId, "Incendiary Shot", off));

            // The Cannon's own (CannonSkillSystem), each once it is researched.
            if (em.HasComponent<CannonSkills>(e) && em.HasComponent<FactionTag>(e) && CannonSkillSystem.Cfg != null)
            {
                var owner = em.GetComponentData<FactionTag>(e).Value;
                var cn = em.GetComponentData<CannonSkills>(e);
                var cfg = CannonSkillSystem.Cfg;
                var info = New(UnitSkillId.Shrapnel, CannonSkillSystem.ShrapnelTech, "Shrapnel", off);
                if (cn.ShrapnelLeft > 0f)
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Remaining = cn.ShrapnelLeft; info.Total = cfg.shrapnelCooldown;
                }
                if (CannonSkillSystem.Has(owner, CannonSkillSystem.ShrapnelTech)) into.Add(info);
                info = New(UnitSkillId.RapidFire, CannonSkillSystem.RapidFireTech, "Rapid Fire", off);
                if (cn.Busy)
                {
                    info.Phase = UnitSkillPhase.Active;
                    info.Remaining = cn.Warning; info.Total = cfg.rapidWarning;
                }
                else if (cn.RapidLeft > 0f)
                {
                    info.Phase = UnitSkillPhase.Recharging;
                    info.Remaining = cn.RapidLeft; info.Total = cfg.rapidCooldown;
                }
                if (CannonSkillSystem.Has(owner, CannonSkillSystem.RapidFireTech)) into.Add(info);
            }

            // Ranging Shot: fired for the whole faction, on the faction's clock.
            if (em.HasComponent<FactionTag>(e) && em.HasComponent<UnitTypeId>(e))
            {
                var faction = em.GetComponentData<FactionTag>(e).Value;
                var rs = FactionResearchState.Instance;
                if (rs != null && rs.HasResearched(faction, "RangingShot")
                    && AlanthorActiveHelper.IsCatapult(em.GetComponentData<UnitTypeId>(e).Value.ToString()))
                {
                    var info = New(UnitSkillId.RangingShot, "RangingShot", "Ranging Shot", off);
                    info.Manual = true;
                    float cd = AlanthorActiveHelper.RangingShotCooldownRemaining(faction);
                    if (TransientState.Active<NextShotBonus>(em, e))
                    {
                        info.Phase = UnitSkillPhase.Active;
                        info.Remaining = em.GetComponentData<NextShotBonus>(e).TimeRemaining;
                        info.Total = AlanthorActiveHelper.RangingShotWindow;
                    }
                    else if (cd > 0f)
                    {
                        info.Phase = UnitSkillPhase.Recharging;
                        info.Remaining = cd; info.Total = AlanthorActiveHelper.RangingShotCooldown;
                    }
                    into.Add(info);
                }
            }

            // The cards a unit casts by itself.
            if (em.HasComponent<UnitAbilities>(e))
            {
                var ua = em.GetComponentData<UnitAbilities>(e);
                for (int s = 0; s < UnitAbilities.Count; s++)
                {
                    int idx = ua.Get(s);
                    if (!TrySkillOfCard(idx, out var id)) continue;
                    var card = AbilityCatalog.Get(idx);
                    if (card == null || !AbilityQuery.IsUnlocked(em, e, card)) continue;
                    var info = New(id, TechOf(id), card.Name, off);
                    info.CardSlot = s;
                    info.Manual = true;
                    float cd = AbilityQuery.CooldownRemaining(em, e, s);
                    float total = card.EffectiveCooldown;
                    if (em.HasComponent<AbilityCooldownScale>(e))
                        total *= em.GetComponentData<AbilityCooldownScale>(e).Mult;
                    if (cd > 0f)
                    {
                        info.Phase = RunningOn(em, e, id) ? UnitSkillPhase.Active : UnitSkillPhase.Recharging;
                        info.Remaining = cd; info.Total = total;
                    }
                    into.Add(info);
                }
            }
        }

        /// <summary>The tech that grants a cast skill.</summary>
        public static string TechOf(UnitSkillId id) => id switch
        {
            UnitSkillId.ChoreographedVolleys => "ChoreographedVolleys",
            UnitSkillId.WarHorn => "WarHorn",
            UnitSkillId.FullGallop => AlanthorGallop.TechId,
            _ => null,
        };

        /// <summary>Is the cast skill's own effect on this unit now?</summary>
        private static bool RunningOn(EntityManager em, Entity e, UnitSkillId id) => id switch
        {
            UnitSkillId.ChoreographedVolleys => TransientState.Active<VolleyBuff>(em, e),
            UnitSkillId.WarHorn => TransientState.Active<NextChargePct>(em, e),
            UnitSkillId.FullGallop => TransientState.Active<TempDisarm>(em, e),
            _ => false,
        };

        private static UnitSkillInfo New(UnitSkillId id, string techId, string name, uint off) => new UnitSkillInfo
        {
            Id = id,
            TechId = techId,
            Name = name,
            CardSlot = -1,
            Phase = UnitSkillPhase.Ready,
            On = (off & Bit(id)) == 0,
        };

        private static float Left(float v) => v > 0f ? v : 0f;
    }
}
