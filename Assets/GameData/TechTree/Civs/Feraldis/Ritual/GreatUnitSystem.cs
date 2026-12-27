// GreatUnitSystem.cs
// What the great units do in a fight (docs/Design/Age_1_Feraldis.md, amendment
// 2026-12-20): the Arrow Engine's other arrows, trampling, and auras.

using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    public static class GreatUnitCombat
    {
        static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Units;

        private static RitualDef DefOf(EntityManager em, Entity unit)
            => Rituals.DefOfUnit(em.GetComponentData<UnitTypeId>(unit).Value.ToString());

        /// <summary>From RangedCombatSystem, once per shot: one more arrow at each
        /// of the nearest other enemies in reach.</summary>
        public static void AfterShot(EntityManager em, ref EntityCommandBuffer ecb, Entity shooter, Entity target,
            int damage, float time)
        {
            if (!em.HasComponent<GreatUnit>(shooter)) return;
            var g = em.GetComponentData<BoundGlow>(shooter);
            g.Fighting = BoundBindings.Cfg.fightingLinger;
            em.SetComponentData(shooter, g);
            GreatRunes.OnBlow(em, ecb, shooter, target, damage);

            int extra = DefOf(em, shooter)?.extraTargets ?? 0;
            if (extra <= 0) return;
            var f = em.GetComponentData<FactionTag>(shooter).Value;
            var at = em.GetComponentData<LocalTransform>(shooter).Position;
            float range = em.GetComponentData<ArcherState>(shooter).MaxRange;

            var q = QC_Units.Get(em, QT_Units);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            using var taken = new NativeArray<byte>(ents.Length, Allocator.Temp);
            var marks = taken;
            for (int shot = 1; shot <= extra; shot++)
            {
                int best = -1;
                float bestD = range * range;
                for (int i = 0; i < ents.Length; i++)
                {
                    if (marks[i] != 0 || ents[i] == target || hps[i].Value <= 0) continue;
                    float d = math.distancesq(xfs[i].Position.xz, at.xz);
                    if (d >= bestD || !Alliances.AreHostile(f, facs[i].Value)) continue;
                    best = i;
                    bestD = d;
                }
                if (best < 0) return;
                marks[best] = 1;
                RangedCombatSystem.SpawnExtraArrow(em, ref ecb, shooter, ents[best], damage, time + shot * 0.013f, false);
            }
        }

        /// <summary>Hurts and shoves aside every enemy a moving great unit drives over.</summary>
        internal static void Trample(EntityManager em, Entity unit, in BoundLoadout l, in BoundGlow glow)
        {
            var c = Rituals.Cfg;
            var g = em.GetComponentData<GreatUnit>(unit);
            var at = em.GetComponentData<LocalTransform>(unit).Position;
            float2 moved = at.xz - g.LastPosition.xz;
            g.LastPosition = at;
            em.SetComponentData(unit, g);
            if (glow.Stiff != 0 || math.length(moved) < c.trampleMinSpeed * c.trampleInterval) return;

            int damage = DefOf(em, unit)?.trampleDamage ?? 0;
            for (int i = 0; i < BoundBindings.SlotCount; i++)
            {
                var b = BoundBindings.Get(BoundBindings.In(l, (BoundSlot)i));
                if (BoundBindings.Works(b, glow)) damage += b.trampleDamage;
            }
            if (damage <= 0) return;
            var f = em.GetComponentData<FactionTag>(unit).Value;
            if (FeraldisCombat.Researched(f, "Feraldis_SpikedWheels")) damage = (int)(damage * FeraldisCombat.Cfg.spikedWheelsMultiplier);
            damage = (int)(damage * glow.DamageMult);

            float reach = em.GetComponentData<Radius>(unit).Value + c.trampleReach;
            var side = math.normalize(new float2(-moved.y, moved.x));
            var q = QC_Units.Get(em, QT_Units);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                float2 off = xfs[i].Position.xz - at.xz;
                if (math.lengthsq(off) > reach * reach || !Alliances.AreHostile(f, facs[i].Value)) continue;
                if (SpellDamage.Apply(em, ents[i], damage, DamageType.Melee, f) <= 0) continue;
                // Great units and engines stand their ground.
                if (em.HasComponent<BoundGlow>(ents[i]) || em.HasComponent<SiegeTag>(ents[i])) continue;
                var k = new BoundKnocked { Direction = math.dot(off, side) >= 0f ? side : -side, Left = c.tramplePush };
                if (em.HasComponent<BoundKnocked>(ents[i])) em.SetComponentData(ents[i], k);
                else em.AddComponentData(ents[i], k);
            }
        }

        /// <summary>Stronger allies, slower enemies. Never weakens what is already on them.</summary>
        internal static void Aura(EntityManager em, Entity unit, BoundBinding b)
        {
            var f = em.GetComponentData<FactionTag>(unit).Value;
            var at = em.GetComponentData<LocalTransform>(unit).Position;
            float hold = Rituals.Cfg.auraInterval * 2f;
            var q = QC_Units.Get(em, QT_Units);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (ents[i] == unit || math.distancesq(xfs[i].Position.xz, at.xz) > b.auraRadius * b.auraRadius) continue;
                if (Alliances.AreHostile(f, facs[i].Value))
                {
                    if (b.auraEnemySlow <= 0f) continue;
                    var slow = TransientState.Active<SpellDebuff>(em, ents[i])
                        ? em.GetComponentData<SpellDebuff>(ents[i]) : default;
                    slow.SpeedReduction = math.max(slow.SpeedReduction, b.auraEnemySlow);
                    slow.TimeRemaining = math.max(slow.TimeRemaining, hold);
                    TransientState.Set(em, ents[i], slow);
                }
                else if (b.auraAllyDamage > 0f)
                {
                    var buff = TransientState.Active<SpellBuff>(em, ents[i])
                        ? em.GetComponentData<SpellBuff>(ents[i]) : default;
                    buff.ArmorBonus = math.max(buff.ArmorBonus, b.auraAllyArmour);
                    buff.DamageMultiplier = math.max(buff.DamageMultiplier, b.auraAllyDamage);
                    buff.SpeedMultiplier = math.max(buff.SpeedMultiplier, b.auraAllySpeed);
                    buff.TimeRemaining = math.max(buff.TimeRemaining, hold);
                    TransientState.Set(em, ents[i], buff);
                }
            }
        }
    }

    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(BoundGlowSystem))]
    public partial class GreatUnitSystem : SystemBase
    {
        private SimCadence.Periodic _trample, _aura;
        private EntityQuery _great;

        protected override void OnCreate()
            => _great = GetEntityQuery(ComponentType.ReadWrite<GreatUnit>(), ComponentType.ReadOnly<BoundGlow>(),
                ComponentType.ReadOnly<BoundLoadout>(), ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>());

        protected override void OnUpdate()
        {
            if (!GameEdition.Allows(Cultures.Feraldis)) return;
            float dt = SystemAPI.Time.DeltaTime;
            bool trample = _trample.Due(dt, Rituals.Cfg.trampleInterval), aura = _aura.Due(dt, Rituals.Cfg.auraInterval);
            if (_great.IsEmptyIgnoreFilter || (!trample && !aura)) return;
            CompleteDependency();
            var em = EntityManager;
            using var ents = _great.ToEntityArray(Allocator.Temp);
            foreach (var u in ents)
            {
                if (em.GetComponentData<Health>(u).Value <= 0) continue;
                var glow = em.GetComponentData<BoundGlow>(u);
                var l = em.GetComponentData<BoundLoadout>(u);
                if (trample) GreatUnitCombat.Trample(em, u, l, glow);
                if (!aura) continue;
                for (int i = 0; i < BoundBindings.SlotCount; i++)
                {
                    var b = BoundBindings.Get(BoundBindings.In(l, (BoundSlot)i));
                    if (BoundBindings.Works(b, glow) && b.auraRadius > 0f) GreatUnitCombat.Aura(em, u, b);
                }
            }
        }
    }
}
