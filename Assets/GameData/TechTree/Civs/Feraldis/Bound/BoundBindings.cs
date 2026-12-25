// BoundBindings.cs
// The rules of the Bound (docs/Design/Feraldis_The_Bound.md): what may be
// fitted where, research, paying, the relic, and what a blow does. The numbers
// are BoundBindings.asset. BoundGlowSystem runs the Glow itself.
//
// PROTOTYPE: the orders here write the entity directly, so they are refused in
// a lockstep match. A match needs them as CommandRouter commands.

using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Economy;
using TheWaningBorder.Influence;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    public enum BoundSlot { Arms, Armour, Relic, Utility, Attack, Wildcard }

    public static class BoundBindings
    {
        private static BoundBindingsConfig _cfg;
        public static BoundBindingsConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<BoundBindingsConfig>());

        // Map control and Forge level, as the scenario sets them.
        public static int TrialVeilstoneTerritories;
        public static int TrialForgeLevel;

        static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Units;

        static readonly ComponentType[] QT_Forges =
        {
            ComponentType.ReadOnly<GreatForgeTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.Exclude<UnderConstruction>(),
        };
        static CachedEntityQuery QC_Forges;

        static readonly ComponentType[] QT_Research = { ComponentType.ReadOnly<BoundResearch>() };
        static CachedEntityQuery QC_Research;

        // ── lookup ────────────────────────────────────────────────────────

        /// <summary>The binding behind a loadout byte; null when the slot is empty.</summary>
        public static BoundBinding Get(byte slotValue)
        {
            var list = Cfg.bindings;
            return slotValue == 0 || list == null || slotValue > list.Length ? null : list[slotValue - 1];
        }

        public static byte IndexOf(string id)
        {
            var list = Cfg.bindings;
            for (int i = 0; i < list.Length; i++)
                if (list[i].id == id) return (byte)(i + 1);
            return 0;
        }

        /// <summary>Every slot of a loadout; the last three are a great unit's runes.</summary>
        public const int SlotCount = 6;

        public static byte In(in BoundLoadout l, BoundSlot slot) => slot switch
        {
            BoundSlot.Arms => l.Arms, BoundSlot.Armour => l.Armour, BoundSlot.Relic => l.Relic,
            BoundSlot.Utility => l.Utility, BoundSlot.Attack => l.Attack, _ => l.Wildcard,
        };

        /// <summary>The Relic slot is the wildcard: it takes any binding.</summary>
        public static bool Fits(BoundBinding b, BoundSlot slot)
            => b.kind < BindingKind.Path && (slot == BoundSlot.Relic
               || (slot == BoundSlot.Arms && b.kind == BindingKind.Arms)
               || (slot == BoundSlot.Armour && b.kind == BindingKind.Armour));

        /// <summary>A binding that drains Glow does nothing while its bearer is stiff.</summary>
        public static bool Works(BoundBinding b, in BoundGlow g) => b != null && (g.Stiff == 0 || b.drain <= 0f);

        // ── research ──────────────────────────────────────────────────────

        static string TechId(BoundBinding b) => "Feraldis_Binding_" + b.id;

        public static bool Known(Faction f, byte binding)
        {
            var b = Get(binding);
            if (b == null) return false;
            var r = FactionResearchState.Instance;
            return b.known || (r != null && r.HasResearched(f, TechId(b)));
        }

        /// <summary>Seconds left on a binding being researched; 0 when it is not.</summary>
        public static float ResearchLeft(EntityManager em, Faction f, byte binding)
        {
            using var list = QC_Research.Get(em, QT_Research).ToComponentDataArray<BoundResearch>(Allocator.Temp);
            foreach (var r in list)
                if (r.Faction == f && r.Binding == binding) return math.max(0.01f, r.Remaining);
            return 0f;
        }

        public static bool Research(EntityManager em, Faction f, byte binding, out string why)
        {
            why = null;
            if (GameSettings.UsesLockstep) { why = "Not available in a match yet"; return false; }
            var b = Get(binding);
            if (b == null || Known(f, binding)) { why = "Already known"; return false; }
            if (ResearchLeft(em, f, binding) > 0f) { why = "Already being researched"; return false; }
            if (!FactionEconomy.Spend(em, f, Cost.Of(iron: b.researchIron, veilstone: b.researchVeilstone)))
            { why = "Not enough resources"; return false; }
            var e = em.CreateEntity();
            em.AddComponentData(e, new BoundResearch { Faction = f, Binding = binding, Remaining = b.researchSeconds });
            return true;
        }

        internal static void CompleteResearch(Faction f, byte binding)
            => FactionResearchState.Instance?.CompleteResearch(f, TechId(Get(binding)));

        // ── fitting ───────────────────────────────────────────────────────

        /// <summary>Why this binding cannot go in this slot now; null when it can.</summary>
        public static string RefuseFit(EntityManager em, Entity e, BoundSlot slot, byte binding)
        {
            if (GameSettings.UsesLockstep) return "Not available in a match yet";
            var b = Get(binding);
            if (b == null || !em.Exists(e) || !em.HasComponent<BoundLoadout>(e)) return "Nothing to fit";
            if (!Fits(b, slot)) return "Wrong slot";
            var l = em.GetComponentData<BoundLoadout>(e);
            if (l.Arms == binding || l.Armour == binding || l.Relic == binding) return "Already worn";
            var f = em.GetComponentData<FactionTag>(e).Value;
            if (!Known(f, binding)) return "Not researched";
            if (!AtForge(em, e)) return "Not at the Forge";
            if (!FactionEconomy.CanAfford(em, f, Cost.Of(iron: b.fitIron, veilstone: b.fitVeilstone))) return "Not enough resources";
            return null;
        }

        public static bool Fit(EntityManager em, Entity e, BoundSlot slot, byte binding, out string why)
        {
            why = RefuseFit(em, e, slot, binding);
            if (why != null) return false;
            var b = Get(binding);
            FactionEconomy.Spend(em, em.GetComponentData<FactionTag>(e).Value, Cost.Of(iron: b.fitIron, veilstone: b.fitVeilstone));

            var l = em.GetComponentData<BoundLoadout>(e);
            if (slot == BoundSlot.Arms) l.Arms = binding;
            else if (slot == BoundSlot.Armour) l.Armour = binding;
            else l.Relic = binding;
            em.SetComponentData(e, l);

            // A new relic starts ready; changing arms must not reset the relic.
            var t = em.GetComponentData<BoundTimers>(e);
            if (slot == BoundSlot.Relic) { t.RelicActive = 0f; t.RelicCooldown = 0f; }
            em.SetComponentData(e, t);

            var g = em.GetComponentData<BoundGlow>(e);
            g.Max = Cfg.baseGlow + Sum(l, x => x.extraGlow);
            g.Value = math.min(g.Value, g.Max);
            em.SetComponentData(e, g);
            return true;
        }

        public static bool AtForge(EntityManager em, Entity e)
        {
            var f = em.GetComponentData<FactionTag>(e).Value;
            var p = em.GetComponentData<LocalTransform>(e).Position;
            var q = QC_Forges.Get(em, QT_Forges);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < xfs.Length; i++)
                if (facs[i].Value == f && math.distancesq(xfs[i].Position.xz, p.xz) <= Cfg.forgeRadius * Cfg.forgeRadius) return true;
            return false;
        }

        internal static float Sum(in BoundLoadout l, System.Func<BoundBinding, float> field)
        {
            float s = 0f;
            for (int i = 0; i < SlotCount; i++) { var b = Get(In(l, (BoundSlot)i)); if (b != null) s += field(b); }
            return s;
        }

        /// <summary>Product of a multiplier over the bindings that work; an unset (0) one counts as 1.</summary>
        internal static float Product(in BoundLoadout l, in BoundGlow g, System.Func<BoundBinding, float> field)
        {
            float m = 1f;
            for (int i = 0; i < SlotCount; i++)
            {
                var b = Get(In(l, (BoundSlot)i));
                if (Works(b, g) && field(b) > 0f) m *= field(b);
            }
            return m;
        }

        // ── orders ────────────────────────────────────────────────────────

        public static void SetUnravel(EntityManager em, Entity e, bool on)
        {
            if (!GameSettings.UsesLockstep) UnravelDirect(em, e, on);
        }

        /// <summary>The order itself, on every peer (FeraldisOrders).</summary>
        internal static void UnravelDirect(EntityManager em, Entity e, bool on)
        {
            if (!em.HasComponent<BoundGlow>(e)) return;
            var g = em.GetComponentData<BoundGlow>(e);
            g.Unravel = (byte)(on ? 1 : 0);
            em.SetComponentData(e, g);
        }

        public static bool CastRelic(EntityManager em, Entity e, out string why)
        {
            why = null;
            if (GameSettings.UsesLockstep) { why = "Not available in a match yet"; return false; }
            return CastDirect(em, e, out why);
        }

        /// <summary>The order itself, on every peer (FeraldisOrders).</summary>
        internal static bool CastDirect(EntityManager em, Entity e, out string why)
        {
            why = null;
            var b = Get(em.GetComponentData<BoundLoadout>(e).Relic);
            if (b == null || b.castCooldown <= 0f) { why = "No ability fitted"; return false; }
            var t = em.GetComponentData<BoundTimers>(e);
            var g = em.GetComponentData<BoundGlow>(e);
            if (g.Stiff != 0) { why = "Stiffened"; return false; }
            if (t.RelicCooldown > 0f) { why = "Recharging"; return false; }
            if (g.Value < b.castGlow) { why = "Not enough Glow"; return false; }
            g.Value -= b.castGlow;
            t.RelicCooldown = b.castCooldown;
            t.RelicActive = b.castSeconds;
            em.SetComponentData(e, g);
            em.SetComponentData(e, t);
            CastEffects(em, e, b);
            return true;
        }

        /// <summary>What a cast does the moment it is cast.</summary>
        internal static void CastEffects(EntityManager em, Entity e, BoundBinding b)
        {
            if (b.castDamage > 0) Blast(em, e, b.castRadius, b.castDamage);
            if (b.castPush > 0f) Push(em, e, b.castRadius, b.castPush);
            if (b.castHoldSeconds > 0f)
                Around(em, em.GetComponentData<FactionTag>(e).Value, em.GetComponentData<LocalTransform>(e).Position,
                    b.castRadius, Entity.Null, (v, f) => GreatRunes.Hold(em, v, b.castHoldSeconds));
        }

        /// <summary>The binding turning shots back round <paramref name="e"/> now; null when none is.</summary>
        public static BoundBinding Reflecting(EntityManager em, Entity e)
        {
            var l = em.GetComponentData<BoundLoadout>(e);
            var relic = Get(l.Relic);
            if (relic != null && relic.castReflects && em.GetComponentData<BoundTimers>(e).RelicActive > 0f) return relic;
            if (!em.HasComponent<RuneState>(e)) return null;
            var rs = em.GetComponentData<RuneState>(e);
            for (int i = 0; i < GreatRunes.Slots.Length; i++)
            {
                var b = Get(In(l, GreatRunes.Slots[i]));
                if (b != null && b.castReflects && rs.Active(i) > 0f) return b;
            }
            return null;
        }

        // ── damage ────────────────────────────────────────────────────────

        /// <summary>Damage from a binding rather than a swing, credited to the bearer's faction.</summary>
        internal static void Hurt(EntityManager em, Entity victim, int damage, Faction source)
        {
            if (damage <= 0 || !em.HasComponent<Health>(victim)) return;
            var hp = em.GetComponentData<Health>(victim);
            if (hp.Value <= 0) return;
            DamageOverTime.Commit(em, victim, ref hp, damage, true, source);
            em.SetComponentData(victim, hp);
        }

        /// <summary>Hurt every hostile unit round <paramref name="e"/>; returns how many.</summary>
        internal static int Blast(EntityManager em, Entity e, float radius, int damage)
            => Around(em, em.GetComponentData<FactionTag>(e).Value, em.GetComponentData<LocalTransform>(e).Position,
                radius, Entity.Null, (v, f) => Hurt(em, v, damage, f));

        /// <summary>Throws every hostile unit out of the circle.</summary>
        static void Push(EntityManager em, Entity self, float radius, float past)
        {
            var at = em.GetComponentData<LocalTransform>(self).Position;
            var f = em.GetComponentData<FactionTag>(self).Value;
            var q = QC_Units.Get(em, QT_Units);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (hps[i].Value <= 0 || !Alliances.AreHostile(f, facs[i].Value)) continue;
                float2 away = xfs[i].Position.xz - at.xz;
                float dist = math.length(away);
                if (dist > radius) continue;
                var k = new BoundKnocked { Direction = math.normalizesafe(away, new float2(1f, 0f)), Left = radius + past - dist };
                if (em.HasComponent<BoundKnocked>(ents[i])) em.SetComponentData(ents[i], k);
                else em.AddComponentData(ents[i], k);
                if (em.HasComponent<BoundHooked>(ents[i])) em.RemoveComponent<BoundHooked>(ents[i]);
            }
        }

        static int Around(EntityManager em, Faction f, float3 at, float radius, Entity except, System.Action<Entity, Faction> act)
        {
            var q = QC_Units.Get(em, QT_Units);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < ents.Length; i++)
            {
                if (ents[i] == except || hps[i].Value <= 0 || !Alliances.AreHostile(f, facs[i].Value)) continue;
                if (math.distancesq(xfs[i].Position.xz, at.xz) > radius * radius) continue;
                act(ents[i], f);
                n++;
            }
            return n;
        }

        /// <summary>Riders of one melee blow, from FeraldisCombat.OnMeleeHit:
        /// the Reaver's cleave and bleed, and a struck Reaver's thorns.</summary>
        public static void OnMeleeHit(EntityManager em, EntityCommandBuffer ecb, Entity attacker, Entity target)
        {
            if (em.HasComponent<BoundGlow>(target)) Thorns(em, attacker, target);
            if (!em.HasComponent<BoundGlow>(attacker)) return;

            var g = em.GetComponentData<BoundGlow>(attacker);
            g.Fighting = Cfg.fightingLinger;
            em.SetComponentData(attacker, g);

            var l = em.GetComponentData<BoundLoadout>(attacker);
            float dps = 0f, secs = 0f;
            for (int i = 0; i < SlotCount; i++)
            {
                var b = Get(In(l, (BoundSlot)i));
                if (!Works(b, g)) continue;
                dps = math.max(dps, b.bleedDamagePerSecond);
                secs = math.max(secs, b.bleedSeconds);
            }
            GreatRunes.OnBlow(em, ecb, attacker, target, (int)(em.GetComponentData<Damage>(attacker).Value * g.DamageMult));
            if (!em.HasComponent<UnitTag>(target)) return;
            var f = em.GetComponentData<FactionTag>(attacker).Value;
            if (dps > 0f) FeraldisBleed.Apply(em, ecb, target, dps, secs, f);

            int share = (int)(em.GetComponentData<Damage>(attacker).Value * g.DamageMult * Cfg.cleaveShare);
            Around(em, f, em.GetComponentData<LocalTransform>(target).Position, Cfg.cleaveRadius, target, (v, src) =>
            {
                Hurt(em, v, share, src);
                if (dps > 0f) FeraldisBleed.Apply(em, ecb, v, dps, secs, src);
            });
        }

        static void Thorns(EntityManager em, Entity attacker, Entity target)
        {
            var g = em.GetComponentData<BoundGlow>(target);
            var l = em.GetComponentData<BoundLoadout>(target);
            float share = 0f;
            for (int i = 0; i < SlotCount; i++) { var b = Get(In(l, (BoundSlot)i)); if (Works(b, g)) share += b.thorns; }
            if (share <= 0f || !em.HasComponent<Damage>(attacker)) return;
            Hurt(em, attacker, (int)math.ceil(em.GetComponentData<Damage>(attacker).Value * share),
                em.GetComponentData<FactionTag>(target).Value);
        }
    }
}
