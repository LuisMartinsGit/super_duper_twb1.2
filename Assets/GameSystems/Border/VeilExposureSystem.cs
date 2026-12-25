// VeilExposureSystem.cs
// §2.5b — the curse as HOSTILE GROUND (2026-08-03 rev.2). The crust is
// walkable; this system makes it cost you:
//
//   * DEBUFF   — units on crust carry the depth-scaled BorderDebuff
//                (speed/att/def), exactly like the old wall model's debuff.
//   * EXPOSURE — units on crust accrue ExposureState seconds; past the
//                grace window they take saturation-scaled damage over time.
//                Crossing a thin finger is free; marching deep crust is a
//                toll; camping in it is lethal. Exposure recovers (faster)
//                off-crust. The grace + thin-haze scaling means base-ring
//                haze essentially cannot kill a worker — early neglect
//                costs tempo, not corpses.
//   * CRUMBLE  — a completed building standing in DEEP crust (engulfed by
//                later growth) slowly loses HP: the loud, slow, savable
//                local backstop for total neglect.
//
// No target selection anywhere: every unit pays for exactly the ground its
// owner chose to put it on — the §2.5b fairness contract.
//
// Kills go through the NORMAL death pipeline (Health -> 0, DeathSystem
// destroys) — never DestroyEntity here (see the unit-death contract).
//
// Mutually exclusive with the retired CrustPhysical wall model (whose
// debuff/catch path lives in VeilFieldSystem.ApplyCrustDebuffs): this
// system only enables when ExposureEnabled && !CrustPhysical, so the two
// can never fight over the shared BorderDebuff/VeilDebuffTag.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Combat;
using static TheWaningBorder.Core.Config.VeilCrustConstants;

namespace TheWaningBorder.Border
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class VeilExposureSystem : SystemBase
    {
        private const float TickInterval = 1f;

        // Same debuff ladder the wall model used (kept in lockstep with
        // VeilFieldSystem's values by design — one knob when tuning).
        private static readonly BorderDebuff CrustDebuff =
            new BorderDebuff { DefPenalty = 0.15f, AttPenalty = 0.15f, SpeedPenalty = 0.2f };
        private static readonly BorderDebuff DeepDebuff =
            new BorderDebuff { DefPenalty = 0.3f, AttPenalty = 0.3f, SpeedPenalty = 0.35f };

        private SimCadence.Periodic _acc;
        private int _passCount; // temp MP instrumentation
        private EntityQuery _unitQuery;
        private EntityQuery _buildingQuery;
        private EntityQuery _hallQuery; // flee targets for exposed workers
        private EntityQuery _nodeQuery; // curse nodes — the only source of cursed ground

        /// <summary>
        /// Cursed ground as a radius around every curse node (Territory_Claims.md
        /// §6.3). Reads like the old veil field — a saturation byte per point —
        /// so the debuff ladder, exposure DPS and crumble thresholds below are
        /// unchanged: full saturation at the node, the crust threshold at the
        /// edge of BorderSettings.nodeAuraRadius, nothing beyond it. The inner
        /// ~43 % of the radius reads as DEEP.
        /// </summary>
        private struct CurseGround
        {
            public NativeArray<float3> Nodes;
            public float Radius;
            // PERF (2026-10-16): nodes bucketed in cells no smaller than the
            // radius, so a point tests only the nodes in its 3x3 cells. Every
            // node that can be within Radius sits there; if none of them is
            // within Radius the nearest of ALL is not either and the answer is
            // 0 - and when one is, it is the global minimum. Same min() over
            // the same squared distances: result-identical.
            public NativeParallelMultiHashMap<int, int> Grid;
            public float InvCell;

            public static int Key(int x, int z) => (x * 73856093) ^ (z * 19349663);

            public void BuildGrid(Allocator alloc)
            {
                InvCell = Radius > 0f ? 1f / (Radius * 1.01f) : 0f;
                Grid = new NativeParallelMultiHashMap<int, int>(math.max(1, Nodes.Length), alloc);
                if (Radius <= 0f) return;
                for (int i = 0; i < Nodes.Length; i++)
                    Grid.Add(Key((int)math.floor(Nodes[i].x * InvCell), (int)math.floor(Nodes[i].z * InvCell)), i);
            }

            public byte SaturationAt(float3 p)
            {
                // §6.9.6 (2026-10-16): the debuff follows the cursed-ground
                // FIELD — any cursed cell is at least crust, clean ground is
                // nothing — and the node distance only lifts it to deep near
                // a living node.
                bool field = CurseGroundSystem.Ready;
                if (field && !CurseGroundSystem.IsCursed(p.x, p.z)) return 0;
                // Cursed ground does not reach up to the bridge that passes over it.
                if (TheWaningBorder.Navigation.NavGridQuery.OnOverpass(p)) return 0;
                byte floor = field ? VeilField.CrustThreshold : (byte)0;
                if (!Nodes.IsCreated || Nodes.Length == 0 || Radius <= 0f) return floor;
                float best = float.MaxValue;
                int cx = (int)math.floor(p.x * InvCell);
                int cz = (int)math.floor(p.z * InvCell);
                for (int oz = -1; oz <= 1; oz++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    if (!Grid.TryGetFirstValue(Key(cx + ox, cz + oz), out int i, out var it)) continue;
                    do
                    {
                        float dx = Nodes[i].x - p.x, dz = Nodes[i].z - p.z;
                        best = math.min(best, dx * dx + dz * dz);
                    } while (Grid.TryGetNextValue(out i, ref it));
                }
                if (best == float.MaxValue) return floor;   // nothing within reach
                float d = math.sqrt(best);
                if (d > Radius) return floor;
                float t = 1f - d / Radius;
                return (byte)math.clamp(
                    VeilField.CrustThreshold + t * (255 - VeilField.CrustThreshold), 0f, 255f);
            }
        }

        protected override void OnCreate()
        {
            Enabled = ExposureEnabled && !CrustPhysical;
            if (!Enabled) return;
            // No VeilField requirement any more (Territory_Claims.md §6.3,
            // 2026-09-29): the veil sheet was fed by wells, and there are
            // none. Cursed ground is now a RADIUS around each curse node,
            // measured directly — see CurseGround.

            _nodeQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<SmallNodeTag, FactionTag, LocalTransform, Health>()
                .Build(this);

            _unitQuery = GetEntityQuery(
                ComponentType.ReadOnly<UnitTag>(),
                ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>(),
                ComponentType.ReadOnly<Health>());
            _buildingQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<BuildingTag, LocalTransform, Health>()
                .WithNone<UnderConstruction>()
                .Build(this);
            _hallQuery = new EntityQueryBuilder(Allocator.Temp)
                .WithAll<HallTag, FactionTag, LocalTransform>()
                .WithNone<UnderConstruction>()
                .Build(this);
        }

        protected override void OnUpdate()
        {
            // NO PRE-MATCH PASSES (2026-09-04, MP harness catch #10). Before
            // LockstepFixedStep takes over, this group runs frame-driven for
            // a machine-dependent number of frames — and a unit standing on
            // veil at spawn accrued a per-peer head start in its (unhashed)
            // ExposureState.Seconds. The flee/damage grace thresholds then
            // crossed at DIFFERENT TICKS on different peers, ticks apart:
            // one peer's worker fled and took DOT while the other's stood
            // unharmed (tick 15859/15870 fork). Gate every pass on the
            // lockstep sim actually running; single-player (no lockstep) is
            // unaffected.
            var lockstep = TheWaningBorder.Multiplayer.LockstepManager.Instance;
            if (lockstep != null && !lockstep.IsSimulationRunning) return;

            if (!_acc.Due(SystemAPI.Time.DeltaTime, TickInterval)) return;

            var em = EntityManager;
            using var nodeXfs = _nodeQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var nodeFacs = _nodeQuery.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var nodeHps = _nodeQuery.ToComponentDataArray<Health>(Allocator.Temp);
            var nodes = new NativeList<float3>(nodeXfs.Length, Allocator.Temp);
            for (int i = 0; i < nodeXfs.Length; i++)
                if (nodeFacs[i].Value == Faction.Border && nodeHps[i].Value > 0)
                    nodes.Add(nodeXfs[i].Position);

            var settings = TheWaningBorder.Data.Border.BorderSettings.Get();
            var field = new CurseGround
            {
                Nodes = nodes.AsArray(),
                Radius = settings != null ? settings.nodeAuraRadius : 20f,
            };
            field.BuildGrid(Allocator.Temp);
            TickUnits(em, in field);
            TickBuildings(em, in field);
            field.Grid.Dispose();
            nodes.Dispose();
        }

        /// <summary>Exposure damage/s for a saturation value: linear from
        /// ExposureDpsMin at CrustThreshold to ExposureDpsMax at 255.</summary>
        private static float DpsFor(byte sat)
        {
            float t = (sat - VeilField.CrustThreshold)
                / (float)(255 - VeilField.CrustThreshold);
            return math.lerp(ExposureDpsMin, ExposureDpsMax, math.saturate(t));
        }

        /// <summary>Opt-in (2026-10-16): the per-pass desync checksum line
        /// below was a "temporary" Debug.Log once a second in every lockstep
        /// match - a stack-traced log line plus a per-unit EntityManager walk.
        /// Set true to get it back while hunting an exposure desync.</summary>
        public static bool LogExposureChecksums;

        private void TickUnits(EntityManager em, in CurseGround field)
        {
            using var ents = _unitQuery.ToEntityArray(Allocator.Temp);
            using var facs = _unitQuery.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = _unitQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = _unitQuery.ToComponentDataArray<Health>(Allocator.Temp);

            // MP DESYNC INSTRUMENTATION (2026-09-04, temporary): one line per
            // pass — the tick, the pass ordinal, unit count, and the bit-sum
            // of every unit's ExposureState.Seconds. Two peers' logs diff to
            // the first pass where accrual diverges.
            var _lk = TheWaningBorder.Multiplayer.LockstepManager.Instance;
            if (_lk != null && _lk.IsSimulationRunning)
            {
                _passCount++;
                if (LogExposureChecksums)
                {
                    ulong secSum = 0;
                    int exposed = 0;
                    for (int i = 0; i < ents.Length; i++)
                    {
                        if (!em.HasComponent<ExposureState>(ents[i])) continue;
                        float s = em.GetComponentData<ExposureState>(ents[i]).Seconds;
                        if (s > 0f) exposed++;
                        secSum += math.asuint(s);
                    }
                    UnityEngine.Debug.Log($"[VeilExpo] tick={_lk.CurrentTick} pass={_passCount} " +
                        $"units={ents.Length} exposed={exposed} secSum={secSum:X}");
                }
            }

            // PERF (2026-10-16): a unit OFF the crust, with no veil tag and no
            // accrued seconds, is left exactly as it was by the body below
            // (seconds stay 0, nothing is cleared, the ExposureState write
            // stores the 0 it already holds). Those units - nearly all of
            // them - are now recognised with read-only lookups and skipped
            // before the seven EntityManager calls the body makes. Taken
            // before the loop (the body makes structural changes, which would
            // invalidate a lookup); the skip test only reads state no other
            // unit's iteration writes. Result-identical.
            var veilTagLookup = GetComponentLookup<VeilDebuffTag>(true);
            var exposureLookup = GetComponentLookup<ExposureState>(true);
            var sparedLookup = GetComponentLookup<CurseSpared>(true);
            var idle = new NativeArray<bool>(ents.Length, Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value == Faction.Border || hps[i].Value <= 0) continue;
                if (sparedLookup.HasComponent(ents[i])) { idle[i] = true; continue; }   // Feraldis slaves
                if (field.SaturationAt(xfs[i].Position) >= VeilField.CrustThreshold) continue;
                if (TransientState.Active(ref veilTagLookup, ents[i])) continue;
                if (exposureLookup.HasComponent(ents[i]) && exposureLookup[ents[i]].Seconds != 0f) continue;
                idle[i] = true;
            }

            for (int i = 0; i < ents.Length; i++)
            {
                if (idle[i]) continue;
                if (facs[i].Value == Faction.Border) continue; // the curse is home here
                if (hps[i].Value <= 0) continue; // dying — DeathSystem owns it now

                // Veil-Touched (Reclamation) and Border-Hardened: warded units
                // take no exposure at all, and their accrued seconds stop
                // climbing so the ward is a real reprieve rather than a pause
                // before the same death. docs/Design/Sects.md section 4.
                if (TransientState.Active<SectCurseWard>(em, ents[i])) continue;
                // Cauterize: cursed ground is damage over time, and it is immune.
                if (TransientState.Active<Cauterized>(em, ents[i])) continue;

                byte sat = field.SaturationAt(xfs[i].Position);
                bool onCrust = sat >= VeilField.CrustThreshold;
                bool hasVeilTag = TransientState.Active<VeilDebuffTag>(em, ents[i]);

                float seconds = em.HasComponent<ExposureState>(ents[i])
                    ? em.GetComponentData<ExposureState>(ents[i]).Seconds : 0f;

                if (onCrust)
                {
                    float prev = seconds;
                    seconds += TickInterval;

                    // Depth-scaled stat debuff, immediately.
                    var debuff = sat >= VeilField.DeepThreshold ? DeepDebuff : CrustDebuff;
                    if (em.HasComponent<BorderDebuff>(ents[i]))
                        em.SetComponentData(ents[i], debuff);
                    else
                        em.AddComponentData(ents[i], debuff);
                    if (!hasVeilTag) TransientState.SetFlag<VeilDebuffTag>(em, ents[i]);

                    // Workers auto-flee BEFORE the damage grace ends — an
                    // unattended worker never dies to haze; early neglect
                    // costs tempo, not corpses. Crossing-edge triggered so
                    // the move order is issued once per excursion; the
                    // UserMoveOrder it adds also makes the mining state
                    // machines release the worker (their interrupt path).
                    if (prev < ExposureFleeSeconds && seconds >= ExposureFleeSeconds
                        && em.HasComponent<WorkerTag>(ents[i])
                        && TryNearestHall(facs[i].Value, xfs[i].Position, out float3 hall))
                    {
                        TheWaningBorder.Core.Commands.Types.MoveCommandHelper
                            .Execute(em, ents[i], hall);
                    }

                    // Damage only past the grace window.
                    if (seconds > ExposureGraceSeconds)
                    {
                        // Shared DOT contract (docs/Design/Fire.md): Invulnerable
                        // takes nothing, Liquid Courage scales it (never to 0),
                        // Life Cling / Second Wind floors hold. No kill credit
                        // — the curse is nobody's attack.
                        var hp = hps[i];
                        int dmg = DamageOverTime.ScaleTick(em, ents[i], false,
                            math.ceil(DpsFor(sat) * TickInterval));
                        DamageOverTime.Commit(em, ents[i], ref hp, dmg, false, default);
                        em.SetComponentData(ents[i], hp);
                        // Exposure kills shed no blood (loop damping): the
                        // curse must not feed its own blood-spawner.
                        if (hp.Value == 0 && !em.HasComponent<CurseKilledTag>(ents[i]))
                            em.AddComponent<CurseKilledTag>(ents[i]);
                    }
                }
                else
                {
                    seconds = math.max(0f, seconds - TickInterval * ExposureRecoverMul);
                    if (hasVeilTag)
                    {
                        // No structural change (2026-09-27): the tag's enable
                        // bit drops and BorderDebuff is ZEROED rather than
                        // removed. Every reader folds it in as (1 + AttPenalty)
                        // or gates on SpeedPenalty > 0, so a zero debuff is
                        // exactly an absent one.
                        TransientState.Clear<VeilDebuffTag>(em, ents[i]);
                        if (em.HasComponent<BorderDebuff>(ents[i]))
                            em.SetComponentData(ents[i], default(BorderDebuff));
                    }
                }

                if (em.HasComponent<ExposureState>(ents[i]))
                    em.SetComponentData(ents[i], new ExposureState { Seconds = seconds });
                else if (seconds > 0f)
                    em.AddComponentData(ents[i], new ExposureState { Seconds = seconds });
            }
            idle.Dispose();
        }

        /// <summary>Nearest completed Hall of the unit's own faction — the
        /// auto-flee rally point for exposed workers.</summary>
        private bool TryNearestHall(Faction faction, float3 from, out float3 hall)
        {
            hall = default;
            using var facs = _hallQuery.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = _hallQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            float best = float.MaxValue;
            for (int i = 0; i < facs.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                float dx = xfs[i].Position.x - from.x;
                float dz = xfs[i].Position.z - from.z;
                float d = dx * dx + dz * dz;
                if (d < best) { best = d; hall = xfs[i].Position; }
            }
            return best < float.MaxValue;
        }

        /// <summary>Completed buildings standing in DEEP crust crumble slowly.
        /// Spread stops at structures (rule G), so this only fires when later
        /// growth/enclosure engulfed the ground — reclaim it to save them.</summary>
        private void TickBuildings(EntityManager em, in CurseGround field)
        {
            using var ents = _buildingQuery.ToEntityArray(Allocator.Temp);
            using var xfs = _buildingQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = _buildingQuery.ToComponentDataArray<Health>(Allocator.Temp);

            for (int i = 0; i < ents.Length; i++)
            {
                if (hps[i].Value <= 0) continue;
                // The ground test first (2026-10-16): it is pure and almost
                // always fails, the tag tests are EntityManager calls.
                if (field.SaturationAt(xfs[i].Position) < VeilField.DeepThreshold) continue;
                if (em.HasComponent<SmallNodeTag>(ents[i])) continue; // starves, never crumbles
                if (em.HasComponent<CurseSpared>(ents[i])) continue;  // a Feraldis Veilstone Mine
                // The curse's own structures are HOME in the crust — wells
                // (BorderMainNode carries BuildingTag + BorderTag) sit at the
                // centre of their deep seed discs and were crumbling to death
                // by mid-game (2026-08-03 playtest). Only PLAYER buildings
                // engulfed by later growth crumble.
                if (em.HasComponent<BorderTag>(ents[i])) continue;

                // Same DOT contract as unit exposure (Invulnerable, scaling).
                var hp = hps[i];
                int dmg = DamageOverTime.ScaleTick(em, ents[i], false,
                    math.ceil(CrumbleDps * TickInterval));
                DamageOverTime.Commit(em, ents[i], ref hp, dmg, false, default);
                em.SetComponentData(ents[i], hp);
            }
        }
    }
}
