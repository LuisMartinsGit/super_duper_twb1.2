// SectActivePowerSystem.Feraldis.cs
// What the powers of the four Feraldis sects do as they land (docs/Design/Sects.md
// § 6). Blood Rain is in War/Abilities, Pyre, Unmake and Spite are in
// SectActivePowerSystem.cs; what lasts is ticked by FeraldisSectSystem, and a
// seized building changes hands in SeizureSystem.

using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Feraldis;
using Unity.Collections;
using Unity.Entities;
using TheWaningBorder.Core.Multiplayer;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Sects
{
    public static partial class SectActivePowerHelper
    {
        private enum Whose : byte { Own, Allied, Hostile }

        /// <summary>The living units (or finished buildings and sites) of one side in the circle.</summary>
        private static NativeList<Entity> InCircle(EntityManager em, Faction caster, float3 centre, float radius,
            Whose whose, bool buildings = false)
        {
            var found = new NativeList<Entity>(Allocator.Temp);
            var q = buildings
                ? QC_BuildingTagLocalTransformFactionTagHealth.Get(em, QT_BuildingTagLocalTransformFactionTagHealth)
                : QC_UnitTagLocalTransformFactionTagHealth.Get(em, QT_UnitTagLocalTransformFactionTagHealth);
            using var ents = q.ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
            {
                var f = em.GetComponentData<FactionTag>(e).Value;
                if (whose == Whose.Own ? f != caster
                    : whose == Whose.Allied ? !Alliances.AreAllied(caster, f) : !Alliances.AreHostile(caster, f)) continue;
                if (em.GetComponentData<Health>(e).Value <= 0) continue;
                if (math.distancesq(em.GetComponentData<LocalTransform>(e).Position.xz, centre.xz) <= radius * radius) found.Add(e);
            }
            return found;
        }

        // ── War ───────────────────────────────────────────────────────────

        /// <summary>Bloodfury: more damage (and armour), and giants under it burn no Glow.</summary>
        private static void ApplyBloodfury(EntityManager em, Faction faction, float3 centre, float radius,
            float damage, float duration, float armour)
        {
            ApplyCircleBuff(em, faction, centre, radius,
                new SpellBuff { DamageMultiplier = damage, ArmorBonus = armour, TimeRemaining = duration });
            using var units = InCircle(em, faction, centre, radius, Whose.Allied);
            foreach (var e in units)
                if (em.HasComponent<GreatUnit>(e)) TransientState.Set(em, e, new GlowSpared { TimeRemaining = duration });
        }

        /// <summary>Blood Levy: the caster's units mend a share of their full health.
        /// Each giant is mended with the life of the nearest Slave or Thrall in the
        /// circle, and not at all when none is left.</summary>
        private static void ApplyBloodLevy(EntityManager em, Faction faction, float3 centre, float radius, float share)
        {
            using var units = InCircle(em, faction, centre, radius, Whose.Own);
            var giants = new NativeList<Entity>(Allocator.Temp);
            var lives = new NativeList<Entity>(Allocator.Temp);
            foreach (var e in units)
            {
                // Health it burned for Glow is no wound: only its home gives that back.
                if (em.HasComponent<GreatUnit>(e)) { if (Wound(em, e) > 0) giants.Add(e); }
                else if (Rituals.CanBeOffered(em, e)) lives.Add(e);
            }
            foreach (var g in giants)
            {
                int best = -1;
                float near = float.MaxValue;
                float2 at = em.GetComponentData<LocalTransform>(g).Position.xz;
                for (int i = 0; i < lives.Length; i++)
                {
                    float d = math.distancesq(em.GetComponentData<LocalTransform>(lives[i]).Position.xz, at);
                    if (d < near) { near = d; best = i; }
                }
                if (best < 0) break;
                FeraldisSacrifice.KillOwn(em, lives[best]);
                lives.RemoveAt(best);
                Mend(em, g, share);
            }
            foreach (var e in units)
                if (!em.HasComponent<GreatUnit>(e) && em.GetComponentData<Health>(e).Value > 0) Mend(em, e, share);
            giants.Dispose();
            lives.Dispose();
        }

        private static int Wound(EntityManager em, Entity e)
        {
            var hp = em.GetComponentData<Health>(e);
            int burned = em.HasComponent<BoundGlow>(e) ? (int)em.GetComponentData<BoundGlow>(e).Burned : 0;
            return hp.Max - burned - hp.Value;
        }

        private static void Mend(EntityManager em, Entity e, float share)
        {
            var hp = em.GetComponentData<Health>(e);
            int mend = math.min(Wound(em, e), (int)math.round(hp.Max * share));
            if (mend <= 0) return;
            hp.Value += mend;
            em.SetComponentData(e, hp);
        }

        // ── Ash ───────────────────────────────────────────────────────────

        private static void ApplyAshenVeil(EntityManager em, float3 centre, float radius, float miss, float duration)
        {
            var smoke = em.CreateEntity(typeof(SmokeCloud), typeof(LocalTransform));
            em.SetComponentData(smoke, new SmokeCloud { Radius = radius, MissShare = miss, TimeRemaining = duration });
            em.SetComponentData(smoke, LocalTransform.FromPosition(centre));
        }

        private static void ApplyWalkThePyre(EntityManager em, Faction faction, float3 centre, float radius,
            float mend, float duration)
        {
            using var units = InCircle(em, faction, centre, radius, Whose.Own);
            foreach (var e in units)
                TransientState.Set(em, e, new PyreWalker { TimeRemaining = duration, MendPerSecond = mend });
        }

        // ── Ruin ──────────────────────────────────────────────────────────

        private static void ApplySunder(EntityManager em, Faction faction, float3 centre, float radius,
            float siege, float duration)
        {
            using var struck = InCircle(em, faction, centre, radius, Whose.Hostile, buildings: true);
            foreach (var e in struck)
                if (em.GetComponentData<FactionTag>(e).Value != Faction.Border) SunderOne(em, e, siege, duration);
        }

        private static void SunderOne(EntityManager em, Entity building, float siege, float duration)
            => TransientState.Set(em, building, new Sundered { TimeRemaining = duration, SiegeMultiplier = siege });

        /// <summary>Share of its health at or below which this faction's Seizure takes a building.</summary>
        public static float SeizureThreshold(EntityManager em, Faction faction)
            => CurrentSpec(em, faction, SectConfig.Ruin, SectLeverEffects.SeizureSlot, out _).Magnitude;

        /// <summary>May Seizure take this building at all, whatever its health?</summary>
        public static bool CanBeSeized(EntityManager em, Entity b)
            => em.HasComponent<BuildingTag>(b) && !em.HasComponent<UnderConstruction>(b)
               && !em.HasComponent<BuildingCollapseState>(b) && !em.HasComponent<EmplacementTag>(b)
               && !CastTargetRules.IsWall(em, b) && !CastTargetRules.IsCapital(em, b)
               && em.GetComponentData<FactionTag>(b).Value != Faction.Border
               // What a player has once, ever (landmark, Temple, sect building) is never taken.
               && KeystoneRubbles.KeystoneIdOf(em, b) == null && !em.HasComponent<ChoiceBuildingTag>(b)
               && BuildingIds.Of(b, em) != null;

        private static void OrderSeizure(EntityManager em, Faction faction, Entity building, float holdSeconds)
        {
            var order = em.CreateEntity(typeof(SeizureOrder));
            em.SetComponentData(order, new SeizureOrder { Building = building, Caster = faction, HoldSeconds = holdSeconds });
        }

        // ── Wrath ─────────────────────────────────────────────────────────

        private static void ApplyFinalHour(EntityManager em, Faction faction, float3 centre, float radius,
            int burst, float duration, byte level)
        {
            using var units = InCircle(em, faction, centre, radius, Whose.Allied);
            foreach (var e in units)
            {
                // The ward outlasts the hour, so it is always the hour that ends it.
                var ward = TransientState.Active<SectDeathWard>(em, e) ? em.GetComponentData<SectDeathWard>(e) : default;
                ward.TimeRemaining = math.max(ward.TimeRemaining, duration + FeraldisSects.WardMargin);
                TransientState.Set(em, e, ward);
                TransientState.Set(em, e, new FinalHour
                {
                    TimeRemaining = duration, BurstDamage = burst, Bleeds = (byte)(level >= 3 ? 1 : 0), Source = faction,
                });
            }
        }

        private static void ApplyOneChain(EntityManager em, Faction faction, float3 centre, float radius,
            float share, float duration, int cap)
        {
            using var units = InCircle(em, faction, centre, radius, Whose.Hostile);
            if (units.Length < 2) return;
            int group = NetworkIdGenerator.GetNextId();   // the same on every peer
            foreach (var e in units)
                TransientState.Set(em, e, new Chained
                {
                    Group = group, TimeRemaining = duration, Share = share, Cap = cap,
                    LastHealth = em.GetComponentData<Health>(e).Value, Source = faction,
                });
        }
    }
}
