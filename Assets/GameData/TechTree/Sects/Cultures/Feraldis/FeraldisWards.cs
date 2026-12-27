// FeraldisWards.cs
// What the four Feraldis sects' wards do (docs/Design/Sects.md § 6). They are
// made, placed and capped like every other ward (SectWards.cs), and their numbers
// are on SectWardSystem.asset, their circles on their cards:
//
//   War    War Drum     each pulse: allied units in the circle attack faster
//   Ash    Ember Ward   each pulse: enemy units in the circle lose health
//   Ruin   Rust Ward    asked by whatever mends a building: not in this circle
//   Wrath  Grudge Ward  asked at each death: whoever killed it here is hurt
//
// However many circles overlap, a unit feels one drum, one ember, one grudge.
// Reads and writes replicated state only.

using TheWaningBorder.Buildings;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Sects
{
    public static class FeraldisWards
    {
        /// <summary>A drum is still heard this long after its next beat was due.</summary>
        private const float BeatMargin = 0.5f;

        static readonly ComponentType[] QT_Wards =
        {
            ComponentType.ReadOnly<SectWard>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_Wards;

        /// <summary>The War Drum's beat and the Ember Ward's heat (SectWardSystem's pulse).</summary>
        internal static void Pulse(EntityManager em, SectWardSystemConfig cfg, float seconds, EntityQuery unitQuery,
            NativeArray<SectWard> wards, NativeArray<FactionTag> owners, NativeArray<Health> healths, NativeArray<LocalTransform> places)
        {
            bool any = false;
            for (int w = 0; w < wards.Length && !any; w++)
                any = healths[w].Value > 0 && (wards[w].Kind == (byte)SectWardKind.Drum || wards[w].Kind == (byte)SectWardKind.Ember);
            if (!any) return;
            float drumSq = SectWardSystem.RadiusSq(SectWardKind.Drum), emberSq = SectWardSystem.RadiusSq(SectWardKind.Ember);
            var beat = new DrumBeat { Multiplier = 1f + cfg.drumAttackSpeedPct * 0.01f, TimeRemaining = seconds + BeatMargin };

            using var units = unitQuery.ToEntityArray(Allocator.Temp);
            using var sides = unitQuery.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var at = unitQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < units.Length; i++)
            {
                if (em.GetComponentData<Health>(units[i]).Value <= 0) continue;
                bool drummed = false;
                int burnt = -1;
                for (int w = 0; w < wards.Length; w++)
                {
                    if (healths[w].Value <= 0) continue;
                    float off = math.distancesq(at[i].Position.xz, places[w].Position.xz);
                    if (wards[w].Kind == (byte)SectWardKind.Drum)
                        drummed |= off <= drumSq && Alliances.AreAllied(owners[w].Value, sides[i].Value);
                    else if (wards[w].Kind == (byte)SectWardKind.Ember && burnt < 0
                             && off <= emberSq && Alliances.AreHostile(owners[w].Value, sides[i].Value)) burnt = w;
                }
                if (drummed) TransientState.Set(em, units[i], beat);
                // Heat, not fire: armour does not stop it, and it lights nothing.
                if (burnt >= 0) SpellDamage.Apply(em, units[i], cfg.emberDamagePerPulse, DamageType.True, owners[burnt].Value);
            }
        }

        /// <summary>
        /// Does an enemy's Rust Ward keep this building from being mended? True only
        /// for a building whose walls reach into such a ward's circle. Whatever gives
        /// a building health back asks here first.
        /// </summary>
        public static bool RepairBarred(EntityManager em, Entity building)
        {
            var q = QC_Wards.Get(em, QT_Wards);
            if (q.IsEmptyIgnoreFilter || !em.HasComponent<BuildingTag>(building)
                || !em.HasComponent<FactionTag>(building) || !em.HasComponent<LocalTransform>(building)) return false;
            return WardAt(em, q, SectWardKind.Rust, em.GetComponentData<LocalTransform>(building).Position.xz,
                FeraldisSects.HalfSize(em, building), em.GetComponentData<FactionTag>(building).Value, hostile: true) != Entity.Null;
        }

        /// <summary>
        /// A unit has been killed: when one of its side's Grudge Wards stands by, the
        /// enemy unit whose hand it was is hurt. Nobody answers for a power, a fire or
        /// another ward (SlainByNoHand). Called by FeraldisSects.NoteDeath.
        /// </summary>
        internal static void Answer(EntityManager em, Entity dead, Faction owner, Faction killers)
        {
            if (TransientState.Active<SlainByNoHand>(em, dead))
            {
                em.SetComponentEnabled<SlainByNoHand>(dead, false);      // a giant may rise again
                return;
            }
            if (!TransientState.Active<LastAttackerEntity>(em, dead)) return;
            var hand = em.GetComponentData<LastAttackerEntity>(dead).Value;
            if (hand == Entity.Null || !em.Exists(hand) || !em.HasComponent<UnitTag>(hand)
                || !em.HasComponent<FactionTag>(hand) || em.GetComponentData<FactionTag>(hand).Value != killers) return;
            var q = QC_Wards.Get(em, QT_Wards);
            if (q.IsEmptyIgnoreFilter) return;
            var ward = WardAt(em, q, SectWardKind.Grudge, em.GetComponentData<LocalTransform>(dead).Position.xz, float2.zero, owner, hostile: false);
            var cfg = SectWardSystemConfig.I;
            if (ward == Entity.Null || cfg == null) return;
            var source = em.GetComponentData<FactionTag>(ward).Value;
            if (SpellDamage.Apply(em, hand, cfg.grudgeDamage, DamageType.True, source) <= 0) return;
            CombatVfxSignals.Post(hand, HitSource.Bolt, false, source);
            SimSignals.Ward(ward, SimWardEvent.Paid);
        }

        /// <summary>The first standing ward of a kind, of this side's enemies or of its
        /// own, whose circle reaches the walls (half) of what stands at a place.</summary>
        private static Entity WardAt(EntityManager em, EntityQuery q, SectWardKind kind, float2 at, float2 half, Faction side, bool hostile)
        {
            float radiusSq = SectWardSystem.RadiusSq(kind);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var wards = q.ToComponentDataArray<SectWard>(Allocator.Temp);
            for (int w = 0; w < wards.Length; w++)
            {
                if (wards[w].Kind != (byte)kind || em.GetComponentData<Health>(ents[w]).Value <= 0) continue;
                var owner = em.GetComponentData<FactionTag>(ents[w]).Value;
                if (hostile ? !Alliances.AreHostile(owner, side) : !Alliances.AreAllied(owner, side)) continue;
                float off = FeraldisSects.FromWalls(em.GetComponentData<LocalTransform>(ents[w]).Position.xz, at, half);
                if (off * off <= radiusSq) return ents[w];
            }
            return Entity.Null;
        }
    }
}
