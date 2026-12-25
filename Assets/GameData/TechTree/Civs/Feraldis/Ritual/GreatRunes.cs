// GreatRunes.cs
// The runes of a great unit (docs/Design/Age_1_Feraldis.md § Runes): three
// slots (Utility, Attack, Wildcard), six runes each, bought and fitted on the
// unit while its faction owns a Great Forge. Every rune works through a clock.
// The runes are bindings (BoundBindings.asset, kinds Utility / Attack /
// Wildcard), so what they share with the paths (Glow, bleed, multipliers) runs
// in BoundGlowSystem; this file holds what only runes do.
//
// Fitting and casting are FeraldisOrders (lockstep commands): everything here
// runs on every peer and must be deterministic.

using TheWaningBorder.Core;
using TheWaningBorder.Economy;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    public static class GreatRunes
    {
        public static readonly BoundSlot[] Slots = { BoundSlot.Utility, BoundSlot.Attack, BoundSlot.Wildcard };
        public static readonly string[] SlotNames = { "Utility", "Attack", "Wildcard" };

        /// <summary>An order's argument: rune slot (0..2) and binding byte.</summary>
        public static int Arg(int slot, byte binding) => slot * 256 + binding;

        static readonly ComponentType[] QT_Forges =
        {
            ComponentType.ReadOnly<GreatForgeTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.Exclude<UnderConstruction>(),
        };
        static CachedEntityQuery QC_Forges;

        static BindingKind KindOf(int slot)
            => slot == 0 ? BindingKind.Utility : slot == 1 ? BindingKind.Attack : BindingKind.Wildcard;

        /// <summary>True when the binding is a rune of this rune slot.</summary>
        public static bool IsRuneOf(BoundBinding b, int slot) => b != null && b.kind == KindOf(slot);

        public static bool Castable(BoundBinding b) => b != null && b.castCooldown > 0f;

        public static bool HasForge(EntityManager em, Faction f)
        {
            using var facs = QC_Forges.Get(em, QT_Forges).ToComponentDataArray<FactionTag>(Allocator.Temp);
            foreach (var x in facs) if (x.Value == f) return true;
            return false;
        }

        public static Cost Price(BoundBinding b) => Cost.Of(iron: b.fitIron, veilstone: b.fitVeilstone);

        static void Set(ref BoundLoadout l, int slot, byte binding)
        {
            if (slot == 0) l.Utility = binding; else if (slot == 1) l.Attack = binding; else l.Wildcard = binding;
        }

        // ── fitting ───────────────────────────────────────────────────────

        /// <summary>Why this rune cannot be bought for this unit now; null when it can.</summary>
        public static string RefuseFit(EntityManager em, Entity unit, int slot, byte binding)
        {
            if (slot < 0 || slot >= Slots.Length || !em.Exists(unit) || !em.HasComponent<GreatUnit>(unit)
                || !em.HasComponent<RuneState>(unit)) return "Not a great unit";
            if (em.GetComponentData<Health>(unit).Value <= 0) return "Not a great unit";
            var b = BoundBindings.Get(binding);
            if (!IsRuneOf(b, slot)) return "Wrong slot";
            if (BoundBindings.In(em.GetComponentData<BoundLoadout>(unit), Slots[slot]) == binding) return "Already worn";
            var f = em.GetComponentData<FactionTag>(unit).Value;
            if (!HasForge(em, f)) return "Build a Great Forge first";
            if (!FactionEconomy.CanAfford(em, f, Price(b))) return "Not enough resources";
            return null;
        }

        /// <summary>Buys the rune and puts it in its slot; whatever was there is lost.</summary>
        public static void Fit(EntityManager em, Entity unit, int slot, byte binding)
        {
            if (RefuseFit(em, unit, slot, binding) != null) return;
            FactionEconomy.Spend(em, em.GetComponentData<FactionTag>(unit).Value, Price(BoundBindings.Get(binding)));
            var l = em.GetComponentData<BoundLoadout>(unit);
            Set(ref l, slot, binding);
            em.SetComponentData(unit, l);
            // A new rune starts ready, and nothing of the old one keeps running.
            var rs = em.GetComponentData<RuneState>(unit);
            rs.SetActive(slot, 0f);
            rs.SetCool(slot, 0f);
            em.SetComponentData(unit, rs);
        }

        // ── casting ───────────────────────────────────────────────────────

        public static string RefuseCast(EntityManager em, Entity unit, int slot)
        {
            if (slot < 0 || slot >= Slots.Length || !em.Exists(unit) || !em.HasComponent<RuneState>(unit)
                || em.GetComponentData<Health>(unit).Value <= 0) return "Not a great unit";
            var b = BoundBindings.Get(BoundBindings.In(em.GetComponentData<BoundLoadout>(unit), Slots[slot]));
            if (!Castable(b)) return "No ability fitted";
            var g = em.GetComponentData<BoundGlow>(unit);
            if (g.Stiff != 0) return "Stiffened";
            if (em.GetComponentData<RuneState>(unit).Cool(slot) > 0f) return "Recharging";
            if (g.Value < b.castGlow) return "Not enough Glow";
            return null;
        }

        public static void Cast(EntityManager em, Entity unit, int slot)
        {
            if (RefuseCast(em, unit, slot) != null) return;
            var b = BoundBindings.Get(BoundBindings.In(em.GetComponentData<BoundLoadout>(unit), Slots[slot]));
            var g = em.GetComponentData<BoundGlow>(unit);
            var rs = em.GetComponentData<RuneState>(unit);
            g.Value -= b.castGlow;
            if (b.castFillsGlow) g.Value = g.Max;
            rs.SetCool(slot, b.castCooldown);
            rs.SetActive(slot, b.castSeconds);
            if (b.castStarveSeconds > 0f) rs.Starved = b.castStarveSeconds;
            if (b.castReturns)
            {
                rs.ReturnTo = em.GetComponentData<LocalTransform>(unit).Position;
                rs.ReturnHealth = em.GetComponentData<Health>(unit).Value;
            }
            if (b.castEchoDelay > 0f && b.castDamage > 0)
            {
                rs.WailLeft = b.castEchoDelay;
                rs.WailDamage = (int)(b.castDamage * b.castEchoShare);
                rs.WailRadius = b.castRadius;
            }
            em.SetComponentData(unit, g);
            em.SetComponentData(unit, rs);
            BoundBindings.CastEffects(em, unit, b);
        }

        // ── the clocks (BoundGlowSystem, once a frame for each great unit) ─

        static BoundBinding Rune(in BoundLoadout l, int slot) => BoundBindings.Get(BoundBindings.In(l, Slots[slot]));

        /// <summary>Advances every clock, and lands what was waiting on one.</summary>
        internal static void Clock(EntityManager em, Entity e, in BoundLoadout l, in BoundGlow g, ref RuneState rs,
            ref Health hp, float dt)
        {
            if (g.Fighting > 0f) { rs.FightTime += dt; rs.RestTime = 0f; }
            else { rs.FightTime = 0f; rs.RestTime += dt; }
            rs.Age += dt;
            rs.Thirst = math.max(0f, rs.Thirst - dt);
            rs.Beat = math.max(0f, rs.Beat - dt);
            rs.Starved = math.max(0f, rs.Starved - dt);

            // What it was fighting has died: the thirst of a kill.
            if (rs.Prey != Entity.Null && (!em.Exists(rs.Prey) || !em.HasComponent<Health>(rs.Prey)
                                           || em.GetComponentData<Health>(rs.Prey).Value <= 0))
                rs.Thirst = BoundBindings.Sum(l, b => b.thirstSecondsAfterKill);
            rs.Prey = g.Fighting > 0f && em.HasComponent<Target>(e) ? em.GetComponentData<Target>(e).Value : Entity.Null;

            var f = em.GetComponentData<FactionTag>(e).Value;
            for (int i = 0; i < Slots.Length; i++)
            {
                float was = rs.Active(i);
                rs.SetActive(i, math.max(0f, was - dt));
                rs.SetCool(i, math.max(0f, rs.Cool(i) - dt));
                var b = Rune(l, i);
                // The Returning Hour: back where it stood, with the health it had.
                if (was > 0f && rs.Active(i) <= 0f && b != null && b.castReturns)
                {
                    var xf = em.GetComponentData<LocalTransform>(e);
                    xf.Position = rs.ReturnTo;
                    em.SetComponentData(e, xf);
                    hp.Value = math.clamp(math.max(hp.Value, rs.ReturnHealth), 1, hp.Max);
                }
            }
            if (rs.EchoLeft > 0f && (rs.EchoLeft -= dt) <= 0f)
            {
                if (rs.EchoTarget != Entity.Null && em.Exists(rs.EchoTarget))
                    BoundBindings.Hurt(em, rs.EchoTarget, rs.EchoDamage, f);
                rs.EchoTarget = Entity.Null;
            }
            if (rs.WailLeft > 0f && (rs.WailLeft -= dt) <= 0f)
                BoundBindings.Blast(em, e, rs.WailRadius, rs.WailDamage);
        }

        /// <summary>Glow a second the runes add to a rested unit's own.</summary>
        internal static float RestRefill(in BoundLoadout l, in RuneState rs)
        {
            float add = 0f;
            for (int i = 0; i < Slots.Length; i++)
            {
                var b = Rune(l, i);
                if (b != null && b.restRefillPerSecond > 0f) add += math.min(b.restRefillCap, rs.RestTime * b.restRefillPerSecond);
            }
            return add;
        }

        /// <summary>True while the opening seconds of a fight are free of drain.</summary>
        internal static bool FreeFight(in BoundLoadout l, in RuneState rs)
            => rs.FightTime < BoundBindings.Sum(l, b => b.freeFightSeconds);

        /// <summary>How much more Glow a drink of blood gives now.</summary>
        internal static float Thirst(in BoundLoadout l, in BoundGlow g, in RuneState rs)
        {
            float m = 1f;
            for (int i = 0; i < BoundBindings.SlotCount; i++)
            {
                var b = BoundBindings.Get(BoundBindings.In(l, (BoundSlot)i));
                if (!BoundBindings.Works(b, g) || b.thirstMultiplier <= 0f) continue;
                if (b.thirstSecondsAfterKill <= 0f || rs.Thirst > 0f) m *= b.thirstMultiplier;
            }
            return m;
        }

        /// <summary>Speed and damage the runes give this moment, onto what the bindings gave.</summary>
        internal static void Multipliers(in BoundLoadout l, ref BoundGlow g, in RuneState rs)
        {
            for (int i = 0; i < Slots.Length; i++)
            {
                var b = Rune(l, i);
                if (!BoundBindings.Works(b, g)) continue;
                if (rs.Active(i) > 0f)
                {
                    if (b.castSpeedMultiplier > 0f) g.SpeedMult *= b.castSpeedMultiplier;
                    if (b.castDamageMultiplier > 0f) g.DamageMult *= b.castDamageMultiplier;
                }
                if (b.wrathPerSecond > 0f) g.DamageMult *= 1f + math.min(b.wrathCap, rs.FightTime * b.wrathPerSecond);
                if (b.agePerMinute > 0f) g.DamageMult *= 1f + math.min(b.ageCap, rs.Age / 60f * b.agePerMinute);
                if (b.restSpeedMultiplier > 0f && rs.RestTime >= b.restSpeedAfter) g.SpeedMult *= b.restSpeedMultiplier;
            }
        }

        /// <summary>Armour of every kind, and health a second, from the casts running now.</summary>
        internal static void Running(in BoundLoadout l, in RuneState rs, out int armour, out float heal)
        {
            armour = 0;
            heal = 0f;
            for (int i = 0; i < Slots.Length; i++)
            {
                var b = Rune(l, i);
                if (b == null || rs.Active(i) <= 0f) continue;
                armour += b.castArmour;
                heal += b.castHealPerSecond;
            }
        }

        // ── blows ─────────────────────────────────────────────────────────

        /// <summary>One blow or shot of a great unit: the echo and the held beat.</summary>
        internal static void OnBlow(EntityManager em, EntityCommandBuffer ecb, Entity attacker, Entity target, int damage)
        {
            if (!em.HasComponent<RuneState>(attacker) || target == Entity.Null || !em.Exists(target)) return;
            var l = em.GetComponentData<BoundLoadout>(attacker);
            var g = em.GetComponentData<BoundGlow>(attacker);
            var rs = em.GetComponentData<RuneState>(attacker);
            bool changed = false;
            for (int i = 0; i < Slots.Length; i++)
            {
                var b = Rune(l, i);
                if (!BoundBindings.Works(b, g)) continue;
                if (b.echoShare > 0f && rs.EchoLeft <= 0f)
                {
                    rs.EchoTarget = target;
                    rs.EchoDamage = (int)(damage * b.echoShare);
                    rs.EchoLeft = b.echoDelay;
                    changed = true;
                }
                if (b.holdInterval > 0f && rs.Beat <= 0f && em.HasComponent<UnitTag>(target))
                {
                    rs.Beat = b.holdInterval;
                    changed = true;
                    var held = new SpellDebuff { SpeedReduction = BoundBindings.Cfg.runeHoldSlow, TimeRemaining = b.holdSeconds };
                    if (em.HasComponent<SpellDebuff>(target))
                    {
                        var cur = em.GetComponentData<SpellDebuff>(target);
                        held.SpeedReduction = math.max(cur.SpeedReduction, held.SpeedReduction);
                        held.TimeRemaining = math.max(cur.TimeRemaining, held.TimeRemaining);
                        held.SuppliesDrainPerSecond = cur.SuppliesDrainPerSecond;
                        ecb.SetComponent(target, held);
                        ecb.SetComponentEnabled<SpellDebuff>(target, true);
                    }
                    else ecb.AddComponent(target, held);
                }
            }
            if (changed) em.SetComponentData(attacker, rs);
        }

        /// <summary>Holds a unit where it stands. Not for use inside a system's
        /// iteration: it may add the component.</summary>
        internal static void Hold(EntityManager em, Entity target, float seconds)
        {
            if (!em.HasComponent<UnitTag>(target)) return;
            var held = new SpellDebuff { SpeedReduction = BoundBindings.Cfg.runeHoldSlow, TimeRemaining = seconds };
            if (em.HasComponent<SpellDebuff>(target))
            {
                var cur = em.GetComponentData<SpellDebuff>(target);
                held.SpeedReduction = math.max(cur.SpeedReduction, held.SpeedReduction);
                held.TimeRemaining = math.max(cur.TimeRemaining, held.TimeRemaining);
                held.SuppliesDrainPerSecond = cur.SuppliesDrainPerSecond;
                em.SetComponentData(target, held);
                em.SetComponentEnabled<SpellDebuff>(target, true);
            }
            else em.AddComponentData(target, held);
        }

        // ── the Second Life ───────────────────────────────────────────────

        /// <summary>A great unit has just fallen: if it wore the Second Life and
        /// the rune is rested, its building owes it a free ritual and keeps its runes.</summary>
        internal static void OnFall(EntityManager em, Entity unit, in BoundLoadout l)
        {
            if (!em.HasComponent<GreatUnit>(unit)) return;
            var home = em.GetComponentData<GreatUnit>(unit).Home;
            if (home == Entity.Null || !em.Exists(home) || !em.HasComponent<RitualHall>(home)) return;
            var s = em.GetComponentData<RitualHall>(home);
            if (s.SecondLife > 0f) return;
            for (int i = 0; i < Slots.Length; i++)
            {
                var b = Rune(l, i);
                if (b == null || b.reviveSeconds <= 0f) continue;
                s.RebornIn = b.reviveSeconds;
                s.SecondLife = b.reviveCooldown;
                s.RuneUtility = l.Utility;
                s.RuneAttack = l.Attack;
                s.RuneWildcard = l.Wildcard;
                em.SetComponentData(home, s);
                return;
            }
        }
    }
}
