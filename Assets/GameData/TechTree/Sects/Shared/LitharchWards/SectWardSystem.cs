// SectWardSystem.cs
// Runs the wards SectWards makes (docs/Design/Sects.md § The Litharch's
// ward, decision 125):
//
// THE BOUNTY WARD, as units die. An allied unit that dies inside a standing
// Bounty Ward's circle pays ITS OWNER bountySharePct of its price - the ward's
// team recovers what it loses there. Read in the slot the curse-kill payment
// uses: after the damage systems, before DeathSystem, on bodies whose death is
// not yet registered, so each body is seen once.
//
// THE REPAIR WARD and THE CELESTAR LOOKOUT, on the pulse. Every pulseSeconds:
//   * a Repair Ward gives repairPerPulse HP to every damaged, finished allied
//     building in its circle;
//   * a Celestar Lookout looks into every territory that BORDERS the one it
//     stands in: each hostile unit standing there has lookoutRevealChancePct
//     to be revealed to the lookout's owner (the shot-reveal lane of
//     FogReveal, so it lasts what a shot's reveal lasts).
//
// The four Feraldis wards beat on the same pulse (FeraldisWards.Pulse); the
// Rust Ward and the Grudge Ward act where a repair or a kill happens.
//
// Every ward's pulse and every payment is told to the presentation
// (SimSignals.Ward, WardPulseVfx); nothing comes back.
//
// Sim time and replicated state only; the lookout's dice are a hash of the
// unit, the ward's pulse count and the match seed, so every peer rolls alike.

using TheWaningBorder.Abilities;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Economy;
using TheWaningBorder.Sects;
using TheWaningBorder.World.Regions;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Buildings
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(ProjectileSystem))]
    [UpdateAfter(typeof(MeleeCombatSystem))]
    [UpdateAfter(typeof(RangedCombatSystem))]
    [UpdateBefore(typeof(DeathSystem))]
    public partial class SectWardSystem : SystemBase
    {
        private SimCadence.Periodic _cadence;
        private EntityQuery _wards, _dying, _units, _buildings;

        protected override void OnCreate()
        {
            _wards = GetEntityQuery(
                ComponentType.ReadWrite<SectWard>(),
                ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<Health>(),
                ComponentType.ReadOnly<LocalTransform>());
            _dying = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<UnitTag, UnitTypeId, FactionTag, Health, LocalTransform>()
                .WithNone<BuildingTag, DeathAnimationState>()
                .Build(this);
            _units = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<UnitTag, FactionTag, Health, LocalTransform>()
                .WithNone<BuildingTag, DeathAnimationState>()
                .Build(this);
            _buildings = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<BuildingTag, FactionTag, LocalTransform>()
                .WithAllRW<Health>()
                .WithNone<UnderConstruction, BuildingCollapseState>()
                .Build(this);
            RequireForUpdate(_wards);
        }

        protected override void OnUpdate()
        {
            var cfg = SectWardSystemConfig.I;
            if (cfg == null || _wards.IsEmpty) return;
            var em = EntityManager;

            using var wards = _wards.ToEntityArray(Allocator.Temp);
            using var wardData = _wards.ToComponentDataArray<SectWard>(Allocator.Temp);
            using var wardFac = _wards.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var wardHp = _wards.ToComponentDataArray<Health>(Allocator.Temp);
            using var wardXf = _wards.ToComponentDataArray<LocalTransform>(Allocator.Temp);

            PayBounties(em, cfg, wards, wardData, wardFac, wardHp, wardXf);

            float pulse = math.max(0.25f, cfg.pulseSeconds);
            if (_cadence.DueStep(World.Time.DeltaTime, pulse) <= 0f) return;
            for (int w = 0; w < wards.Length; w++)
                if (wardHp[w].Value > 0) SimSignals.Ward(wards[w], SimWardEvent.Pulse);

            Repair(em, cfg, wardData, wardFac, wardHp, wardXf);
            Look(em, cfg, wards, wardData, wardFac, wardHp, wardXf);
            FeraldisWards.Pulse(em, cfg, pulse, _units, wardData, wardFac, wardHp, wardXf);
        }

        internal static float RadiusSq(SectWardKind kind)
        {
            var card = AbilityCatalog.Get(SectWards.CardName(kind));
            return card != null ? card.Radius * card.Radius : 0f;
        }

        // ── Bounty ──────────────────────────────────────────────────────

        private void PayBounties(EntityManager em, SectWardSystemConfig cfg, NativeArray<Entity> wards,
            NativeArray<SectWard> wardData, NativeArray<FactionTag> wardFac,
            NativeArray<Health> wardHp, NativeArray<LocalTransform> wardXf)
        {
            if (cfg.bountySharePct <= 0) return;
            bool any = false;
            for (int w = 0; w < wardData.Length; w++)
                if (wardData[w].Kind == (byte)SectWardKind.Bounty && wardHp[w].Value > 0) { any = true; break; }
            if (!any) return;
            float radSq = RadiusSq(SectWardKind.Bounty);
            if (radSq <= 0f) return;

            using var hps = _dying.ToComponentDataArray<Health>(Allocator.Temp);
            using var facs = _dying.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = _dying.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var ids = _dying.ToComponentDataArray<UnitTypeId>(Allocator.Temp);
            for (int i = 0; i < hps.Length; i++)
            {
                if (hps[i].Value > 0) continue;
                var owner = facs[i].Value;
                if ((int)owner < 0 || (int)owner > 7) continue;   // the curse has no purse
                int by = -1;
                for (int w = 0; w < wardData.Length && by < 0; w++)
                {
                    if (wardData[w].Kind != (byte)SectWardKind.Bounty || wardHp[w].Value <= 0) continue;
                    if (!Alliances.AreAllied(wardFac[w].Value, owner)) continue;
                    float2 d = xfs[i].Position.xz - wardXf[w].Position.xz;
                    if (math.dot(d, d) <= radSq) by = w;
                }
                if (by < 0) continue;
                if (!TechCatalog.TryGetUnit(ids[i].Value.ToString(), out var def) || def.cost == null) continue;
                var back = Cost.Of(
                    supplies: def.cost.Supplies * cfg.bountySharePct / 100,
                    iron: def.cost.Iron * cfg.bountySharePct / 100,
                    veilstone: def.cost.Veilstone * cfg.bountySharePct / 100);
                if (back.IsZero) continue;
                FactionEconomy.Add(em, owner, back, IncomeSource.Refund);
                SimSignals.Ward(wards[by], SimWardEvent.Paid);
            }
        }

        // ── Repair ──────────────────────────────────────────────────────

        private void Repair(EntityManager em, SectWardSystemConfig cfg,
            NativeArray<SectWard> wardData, NativeArray<FactionTag> wardFac,
            NativeArray<Health> wardHp, NativeArray<LocalTransform> wardXf)
        {
            int amount = math.max(0, cfg.repairPerPulse);
            if (amount == 0) return;
            float radSq = RadiusSq(SectWardKind.Repair);
            if (radSq <= 0f) return;
            bool any = false;
            for (int w = 0; w < wardData.Length; w++)
                if (wardData[w].Kind == (byte)SectWardKind.Repair && wardHp[w].Value > 0) { any = true; break; }
            if (!any) return;

            using var ents = _buildings.ToEntityArray(Allocator.Temp);
            using var facs = _buildings.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = _buildings.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                var hp = em.GetComponentData<Health>(ents[i]);
                if (hp.Value <= 0 || hp.Value >= hp.Max) continue;
                // One ward's worth a pulse, however many circles overlap.
                bool inside = false;
                for (int w = 0; w < wardData.Length && !inside; w++)
                {
                    if (wardData[w].Kind != (byte)SectWardKind.Repair || wardHp[w].Value <= 0) continue;
                    if (!Alliances.AreAllied(wardFac[w].Value, facs[i].Value)) continue;
                    float2 d = xfs[i].Position.xz - wardXf[w].Position.xz;
                    inside = math.dot(d, d) <= radSq;
                }
                if (!inside || FeraldisWards.RepairBarred(em, ents[i])) continue;
                hp.Value = (int)math.min(hp.Max, hp.Value + amount);
                em.SetComponentData(ents[i], hp);
            }
        }

        // ── Lookout ─────────────────────────────────────────────────────

        private void Look(EntityManager em, SectWardSystemConfig cfg, NativeArray<Entity> wards,
            NativeArray<SectWard> wardData, NativeArray<FactionTag> wardFac,
            NativeArray<Health> wardHp, NativeArray<LocalTransform> wardXf)
        {
            if (cfg.lookoutRevealChancePct <= 0 || !RegionMap.Ready) return;
            bool any = false;
            for (int w = 0; w < wardData.Length; w++)
                if (wardData[w].Kind == (byte)SectWardKind.Lookout && wardHp[w].Value > 0) { any = true; break; }
            if (!any) return;

            using var units = _units.ToEntityArray(Allocator.Temp);
            using var facs = _units.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = _units.ToComponentDataArray<Health>(Allocator.Temp);
            using var xfs = _units.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            // Each unit's territory once, not once per lookout.
            var regions = new NativeArray<int>(units.Length, Allocator.Temp);
            for (int i = 0; i < units.Length; i++)
                regions[i] = hps[i].Value > 0 ? RegionMap.RegionAt(xfs[i].Position.x, xfs[i].Position.z) : RegionMap.None;

            var ecb = new EntityCommandBuffer(Allocator.Temp);
            uint seed = (uint)GameSettings.SpawnSeed ^ 0x51ED270Bu;
            uint chance = (uint)math.clamp(cfg.lookoutRevealChancePct, 0, 100);
            for (int w = 0; w < wardData.Length; w++)
            {
                if (wardData[w].Kind != (byte)SectWardKind.Lookout || wardHp[w].Value <= 0) continue;
                var data = wardData[w];
                data.Pulses++;
                em.SetComponentData(wards[w], data);

                var owner = wardFac[w].Value;
                int home = RegionMap.RegionAt(wardXf[w].Position.x, wardXf[w].Position.z);
                if (home == RegionMap.None) continue;
                for (int i = 0; i < units.Length; i++)
                {
                    int r = regions[i];
                    if (r == RegionMap.None || r == home || !RegionMap.AreAdjacent(home, r)) continue;
                    if (!Alliances.AreHostile(owner, facs[i].Value)) continue;
                    uint key = em.HasComponent<NetworkedEntity>(units[i])
                        ? (uint)em.GetComponentData<NetworkedEntity>(units[i]).NetworkId
                        : (uint)units[i].Index;
                    uint roll = math.hash(new uint3(key, (uint)data.Pulses, seed)) % 100u;
                    if (roll >= chance) continue;
                    FogRevealGrant.Mark(em, ecb, units[i], owner, byLock: false);
                }
            }
            ecb.Playback(em);
            ecb.Dispose();
            regions.Dispose();
        }
    }
}
