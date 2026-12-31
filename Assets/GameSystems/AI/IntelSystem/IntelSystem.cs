// IntelSystem.cs
// Perception backbone of the full-scale AI (docs/AI_Assessment_and_Plan.md M1).
//
// Every tick (1 s), for each AIBrain faction:
//   1. Prune sightings whose entity no longer exists.
//   2. For every enemy entity currently inside this faction's fog-of-war
//      VISIBLE grid, upsert an EnemySightingRecord (last-known position, time,
//      category, heuristic strength) on the brain entity.
//   3. Stamp the faction's ThreatMap from (a) known enemy military presence and
//      (b) own units that are damaged and carry a live LastAttackerEntity —
//      a combat signal that needs no combat-system edits.
//   4. Decay all threat grids once.
//
// Managed dictionaries are LOOKUP-ONLY (see BorderArmyAISystem determinism note).
// Runs only where AI brains exist (host in multiplayer), so its managed state
// never has to replicate; everything it influences flows out as commands.

using System.Collections.Generic;
using TheWaningBorder.Core;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using TheWaningBorder.World.FogOfWar;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.AI
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class IntelSystem : SystemBase
    {
        private double _simClockLast = -1d;

        #region Cached queries

        // CreateEntityQuery registers a new query with the world on EVERY
        // call; these run per think tick. See Core/CachedEntityQuery.cs.

        static readonly ComponentType[] QT_FactionTagLocalTransformHealth =
        {
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.Exclude<ScoutBalloon>(),   // no army and no base
        };
        static CachedEntityQuery QC_FactionTagLocalTransformHealth;

        #endregion

        #region Tuning

        /// <summary>Every number below used to be a const in this file;
        /// they live in IntelSystem.asset now.</summary>
        static IntelSystemConfig Cfg => IntelSystemConfig.I;

        #endregion

        private SimCadence.Periodic _acc;

        // Host-only scratch, cleared per brain.
        private readonly Dictionary<Entity, int> _index = new Dictionary<Entity, int>(256);


        protected override void OnCreate()
        {
            RequireForUpdate<AIBrain>();
            ThreatMaps.ResetAll();
        }

        protected override void OnUpdate()
        {
            // Host-only: this feeds the AI brains and nothing else, and those
            // run on the host alone in multiplayer. docs/Multiplayer_LAN_Readiness.md
            if (!GameSettings.ShouldRunAIBrains()) return;

            if (!_acc.Due(AIClock.Delta(ref _simClockLast), Cfg.tickInterval)) return;

            // Charged to the AI's per-frame TIME budget (AIFrameBudget,
            // 2026-10-16) so the brains that read this intel yield to it.
            AIFrameBudget.Enter();
            try { Tick(); }
            finally { AIFrameBudget.Exit(); }
        }

        private void Tick()
        {

            var em = EntityManager;
            float now = TheWaningBorder.Core.SimClock.Now;
            var fog = FogOfWarManager.Instance;

            ThreatMaps.DecayAll();

            // World snapshot: everything that could be seen or stamped.
            var worldQuery = QC_FactionTagLocalTransformHealth.Get(em, QT_FactionTagLocalTransformHealth);
            using var ents = worldQuery.ToEntityArray(Allocator.Temp);
            using var facs = worldQuery.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = worldQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = worldQuery.ToComponentDataArray<Health>(Allocator.Temp);

            var brainsQuery = SystemAPI.QueryBuilder().WithAll<AIBrain>().Build();
            using var brains = brainsQuery.ToEntityArray(Allocator.Temp);

            foreach (var brainEntity in brains)
            {
                var brain = em.GetComponentData<AIBrain>(brainEntity);
                if (brain.IsActive == 0) continue;
                Faction owner = brain.Owner;

                if (!em.HasBuffer<EnemySightingRecord>(brainEntity))
                    em.AddBuffer<EnemySightingRecord>(brainEntity);
                var buffer = em.GetBuffer<EnemySightingRecord>(brainEntity);

                // 1. Prune dead entities (preserve order for determinism),
                //    and AGE OUT mobile sightings nobody has re-seen
                //    (2026-09-25). The buffer used to shrink only when the
                //    enemy DIED, so every unit ever glimpsed stayed in it for
                //    the rest of the match and every consumer (target
                //    scoring, composition, recon) walked the whole history.
                //    Structures are kept: they do not move, and "where is
                //    their base" stays true until they die. The age cap sits
                //    above every consumer's own freshness window (composition
                //    <= 150 s, the aggregate 90 s, mobile targets need live
                //    vision anyway), so no decision loses data it used.
                float maxMobileAge = Cfg.mobileSightingMaxAge;
                for (int i = buffer.Length - 1; i >= 0; i--)
                {
                    var rec = buffer[i];
                    if (!em.Exists(rec.Enemy)
                        || (maxMobileAge > 0f
                            && (rec.Category == IntelCategory.MilitaryUnit
                                || rec.Category == IntelCategory.Worker)
                            && now - rec.LastSeenTime > maxMobileAge))
                        buffer.RemoveAt(i);
                }

                // Lookup-only index of existing records by enemy entity
                // (pooled — one per tick per brain used to be allocated).
                var index = _index;
                index.Clear();
                for (int i = 0; i < buffer.Length; i++)
                    index[buffer[i].Enemy] = i;

                // 2 + 3a. Upsert visible enemies; stamp military presence.
                for (int j = 0; j < ents.Length; j++)
                {
                    if (hps[j].Value <= 0) continue;
                    var pos = xfs[j].Position;

                    // Allies are not intel targets. Treated exactly like own
                    // units: an ally under attack still marks a threat at its
                    // position (the fight is on your side of the line), but it
                    // is never recorded as an enemy sighting and never stamped
                    // as enemy strength. docs/Design/Teams.md
                    if (!Alliances.AreHostile(owner, facs[j].Value))
                    {
                        // 3b. Own/allied damaged unit under attack -> threat at its position.
                        if (hps[j].Value < hps[j].Max
                            && TransientState.Active<LastAttackerEntity>(em, ents[j])
                            && em.GetComponentData<LastAttackerEntity>(ents[j]).Value != Entity.Null)
                        {
                            ThreatMaps.Stamp(owner, pos, Cfg.damageThreatStamp);
                        }
                        continue;
                    }

                    if (fog != null && !fog.IsVisible(owner, (UnityEngine.Vector3)pos)) continue;

                    Classify(em, ents[j], out IntelCategory cat, out bool isMilitary);
                    int strength = TacticalQuery.UnitStrength(em, ents[j]);
                    // A BUILDING'S TALLY IS ITS GARRISON (2026-08-31: scouts
                    // register value AND strength). The building's own HP is
                    // not the question a raid asks — "is it stray" is, so the
                    // record carries the sighted faction's combat strength
                    // standing around it at the moment it was seen.
                    if (cat == IntelCategory.Hall
                        || cat == IntelCategory.MilitaryBuilding
                        || cat == IntelCategory.EcoBuilding
                        || cat == IntelCategory.Wall)
                        strength = TacticalQuery.FactionStrengthInRadius(
                            em, facs[j].Value, pos, 24f);

                    var rec = new EnemySightingRecord
                    {
                        Enemy = ents[j],
                        OwnerFaction = facs[j].Value,
                        Position = pos,
                        LastSeenTime = now,
                        EstStrength = strength,
                        Category = cat,
                    };
                    if (index.TryGetValue(ents[j], out int at)) buffer[at] = rec;
                    else { index[ents[j]] = buffer.Length; buffer.Add(rec); }

                    if (isMilitary)
                        ThreatMaps.Stamp(owner, pos, strength);
                }

                // 4. Aggregate shared knowledge from the sighting buffer —
                // consumed by the Alanthor endgame Reveal targeting and any
                // future strategic reads. Fog-honest by construction (the
                // buffer only ever holds what this faction has seen). This
                // write was missing since the legacy manager systems were
                // deleted, leaving EnemyLastKnownPosition permanently stale.
                if (em.HasComponent<AISharedKnowledge>(brainEntity))
                {
                    var shared = em.GetComponentData<AISharedKnowledge>(brainEntity);
                    float latest = float.MinValue;
                    Unity.Mathematics.float3 latestPos = shared.EnemyLastKnownPosition;
                    int enemyStr = 0, bases = 0;
                    for (int i = 0; i < buffer.Length; i++)
                    {
                        var rec = buffer[i];
                        if (rec.LastSeenTime > latest)
                        {
                            latest = rec.LastSeenTime;
                            latestPos = rec.Position;
                        }
                        if (rec.Category == IntelCategory.Hall) bases++;
                        if (rec.Category == IntelCategory.MilitaryUnit
                            && now - rec.LastSeenTime < 90f
                            && !em.HasComponent<RunaiEscort>(rec.Enemy))   // a wagon's guards are no army
                            enemyStr += rec.EstStrength;
                    }
                    if (latest > float.MinValue)
                    {
                        shared.EnemyLastKnownPosition = latestPos;
                        shared.EnemyLastSeenTime = latest;
                    }
                    shared.EnemyEstimatedStrength = enemyStr;
                    shared.KnownEnemyBases = bases;
                    em.SetComponentData(brainEntity, shared);

                    // 5. AUDIT TRAIL. Every other AI layer writes a line the
                    // match log can be read back from — BUDGET, GOALS, CLAIM,
                    // POSTURE — and perception, the layer all of them read
                    // FROM, wrote nothing at all. A brain that attacks the
                    // wrong place is usually a brain that was told the wrong
                    // thing, and there was no way to see what it had been
                    // told. Throttled to one line per faction per interval so
                    // it stays readable next to the rest.
                    if (now - _lastIntelLog >= IntelLogInterval && AILogger.Enabled)
                    {
                        int milUnits = 0, structures = 0, workers = 0;
                        for (int i = 0; i < buffer.Length; i++)
                            switch (buffer[i].Category)
                            {
                                case IntelCategory.MilitaryUnit: milUnits++; break;
                                case IntelCategory.Worker: workers++; break;
                                default: structures++; break;
                            }
                        // Threat where the enemy was last seen, not where the
                        // brain is: the brain entity carries no transform, and
                        // "how hot is the place I last saw them" is the number
                        // a reader of this line actually wants.
                        int threat = latest > float.MinValue
                            ? ThreatMaps.MaxInRadius(owner, latestPos, 60f) : 0;
                        AILogger.Log(owner, "INTEL",
                            $"sightings {buffer.Length} (mil {milUnits}, eco {workers}, struct {structures}) " +
                            $"enemyStrength {enemyStr} knownBases {bases} " +
                            $"lastSeen {(latest > float.MinValue ? (int)(now - latest) : -1)}s " +
                            $"threatAtContact {threat}");
                    }
                }
            }

            if (now - _lastIntelLog >= IntelLogInterval) _lastIntelLog = now;
        }

        /// <summary>Seconds between INTEL audit lines, per faction.</summary>
        private const float IntelLogInterval = 20f;
        private float _lastIntelLog = -999f;

        private static void Classify(EntityManager em, Entity e, out IntelCategory cat, out bool isMilitary)
        {
            // Feraldis Plunderers are NOT an army. They are free, 45 HP,
            // 3-damage tax collectors that stream out of Raider Camps
            // forever. Counting them as military made a raiding Feraldis
            // look like a doom-stack to every opponent's threat assessment,
            // and made its OWN army-strength reads meaningless.
            if (em.HasComponent<PlundererTag>(e)) { cat = IntelCategory.Worker; isMilitary = false; return; }
            if (em.HasComponent<HallTag>(e)) { cat = IntelCategory.Hall; isMilitary = false; return; }
            if (em.HasComponent<BorderMainNodeTag>(e) || em.HasComponent<SmallNodeTag>(e))
            { cat = IntelCategory.BorderNode; isMilitary = false; return; }
            if (em.HasComponent<WorkerTag>(e)) { cat = IntelCategory.Worker; isMilitary = false; return; }
            if (em.HasComponent<CaravanTag>(e)) { cat = IntelCategory.Caravan; isMilitary = false; return; }
            if (em.HasComponent<BuildingTag>(e))
            {
                // Bare pieces of wall were "economy" too: a first wave of twenty marched
                // on a stray one and stood before it for minutes (2026-12-28).
                if (SimpleAISystem.IsPlainWallPiece(em, e)) { cat = IntelCategory.Wall; isMilitary = false; return; }
                bool mil = em.HasComponent<BarracksTag>(e) || em.HasComponent<ArcheryRangeTag>(e);
                cat = mil ? IntelCategory.MilitaryBuilding : IntelCategory.EcoBuilding;
                isMilitary = mil;
                return;
            }
            cat = IntelCategory.MilitaryUnit;
            // Veilstone border units count as military pressure too.
            isMilitary = true;
        }
    }
}
