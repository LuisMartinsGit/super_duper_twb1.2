// DeathSystem.cs
// Destroys entities that have reached 0 HP and cleans up references

using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core.Commands.Types;

namespace TheWaningBorder.Combat
{
    /// <summary>
    /// Destroys entities whose Health has reached 0 or below.
    /// Also cleans up Target and AttackCommand references from other entities
    /// so they don't hold stale references to dead entities.
    ///
    /// Runs after all combat systems so damage is fully resolved first.
    /// Uses EndSimulationEntityCommandBufferSystem so entity destruction is
    /// deferred until after all other systems' ECB commands have played back.
    /// This prevents "entity does not exist" errors from TargetingSystem and
    /// combat systems whose deferred commands reference entities destroyed here.
    ///
    /// Visual cleanup is handled by PresentationSpawnSystem which detects
    /// destroyed entities and removes their GameObjects.
    /// </summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(ProjectileSystem))]
    public partial struct DeathSystem : ISystem
    {
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<Health>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        /// <summary>Death animation duration in seconds before entity destruction.</summary>
        private const float DeathAnimationDuration = 2.0f;
        /// <summary>Building collapse animation duration in seconds before entity destruction.</summary>
        private const float BuildingCollapseDuration = 2.0f;

        public void OnUpdate(ref SystemState state)
        {
            var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
            var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);
            float dt = SystemAPI.Time.DeltaTime;

            // The per-entity passes below are Burst IJobEntity jobs Run() on
            // the main thread (perf pass 2026-10-16): the same queries in the
            // same chunk order as the managed foreach loops they replace, so
            // every list comes out in the old order. Only the handful of
            // entities a pass selects reach the managed code after it.

            // Phase 0a: Tick death animation timers and collect expired entities
            var expiredEntities = new NativeList<Entity>(16, Allocator.TempJob);
            new TickDeathAnimJob { Dt = dt, Expired = expiredEntities }.Run();

            // Phase 0b: Tick building collapse timers and collect expired buildings
            new TickCollapseJob { Dt = dt, Expired = expiredEntities }.Run();

            for (int i = 0; i < expiredEntities.Length; i++)
                ecb.DestroyEntity(expiredEntities[i]);
            expiredEntities.Dispose();

            // Shield points are hit points (Combat_Pacing.md): refund any
            // Health drop a shield should have absorbed but that reached
            // Health through a stray direct write, BEFORE the death check. The
            // real damage paths spend the shield at the point of damage
            // (ShieldDamage.Absorb); this is the order-safe backstop, run here
            // for the same reason LifeCling is: nothing else is guaranteed to
            // follow every damage source in the frame.
            ShieldDamage.RefundUnobserved(state.EntityManager);

            // Phase 1: Collect all dead entities (health <= 0, no death/collapse animation yet)
            var deadEntities = new NativeList<Entity>(Allocator.Temp);

            // Ability: Life Cling clamps HP to its floor instead of dying — applied
            // here (source-agnostic, immediately before the death check) so it works
            // regardless of where the lethal damage came from.
            var lifeClinged = new NativeList<Entity>(Allocator.Temp);
            // Feraldis moment-of-death rules (Berserker last stand, Suicidal
            // detonation). Same reasoning as LifeCling: this pass is the only
            // point guaranteed to run after EVERY damage source in the frame.
            // See FeraldisDeathInterceptor for why a separate
            // [UpdateBefore(DeathSystem)] system was not order-safe.
            var feraldisIntercept = new NativeList<Entity>(Allocator.Temp);
            // Every entity at 0 HP, in query order (Burst); the classification
            // below walks them in that same order.
            var atZero = new NativeList<Entity>(16, Allocator.TempJob);
            new CollectZeroHealthJob { Out = atZero }.Run();
            for (int zi = 0; zi < atZero.Length; zi++)
            {
                var entity = atZero[zi];
                if (TransientState.Active<TheWaningBorder.Abilities.LifeCling>(state.EntityManager, entity))
                    lifeClinged.Add(entity);
                else if (FeraldisDeathInterceptor.WantsIntercept(state.EntityManager, entity))
                    feraldisIntercept.Add(entity);
                else
                    deadEntities.Add(entity);
            }
            atZero.Dispose();
            // Post-loop: Apply makes structural changes, so it must not run
            // inside the iteration above.
            for (int i = 0; i < feraldisIntercept.Length; i++)
            {
                var e = feraldisIntercept[i];
                if (!FeraldisDeathInterceptor.Apply(state.EntityManager, e))
                    deadEntities.Add(e);
            }
            feraldisIntercept.Dispose();
            for (int i = 0; i < lifeClinged.Length; i++)
            {
                var e = lifeClinged[i];
                var h = state.EntityManager.GetComponentData<Health>(e);
                int floor = state.EntityManager.GetComponentData<TheWaningBorder.Abilities.LifeCling>(e).Floor;
                if (h.Value < floor) { h.Value = floor; state.EntityManager.SetComponentData(e, h); }
            }
            lifeClinged.Dispose();

            if (deadEntities.Length > 0)
            {
                // Build O(1) lookup set from dead entities list
                var deadSet = new NativeHashSet<Entity>(deadEntities.Length, Allocator.TempJob);
                for (int i = 0; i < deadEntities.Length; i++)
                    deadSet.Add(deadEntities[i]);

                // Phase 2: Clean up Target references pointing to dead entities.
                // Written directly, NOT via ECB: a deferred SetComponent can land
                // on an entity this same buffer destroys earlier in playback (an
                // expiring corpse that still holds a Target) and throws "entity
                // does not exist", which aborts playback and corrupts the world.
                new ClearDeadTargetsJob { Dead = deadSet }.Run();

                // Phase 3: Clean up AttackCommand references pointing to dead
                // entities. Corpses are excluded — phase 0 may have recorded
                // their DestroyEntity into this same buffer, and a
                // RemoveComponent after that destroy throws at playback.
                var staleCmds = new NativeList<Entity>(16, Allocator.TempJob);
                new CollectDeadAttackCommandsJob { Dead = deadSet, Out = staleCmds }.Run();
                for (int si = 0; si < staleCmds.Length; si++)
                    TransientState.Clear<AttackCommand>(state.EntityManager, ecb, staleCmds[si]);
                staleCmds.Dispose();

                deadSet.Dispose();

                // Phase 4: Add death animation delay for units, destroy buildings immediately
                for (int i = 0; i < deadEntities.Length; i++)
                {
                    var dead = deadEntities[i];

                    // A piece of a Farm's low stone wall (Age_1_Alanthor.md
                    // § The level-3 wall) is neither a unit nor a building:
                    // no kill, death, razing or loss is recorded, no blood is
                    // spilled. It only collapses; FarmStoneWallSystem sees it
                    // fall and rebuilds it in time.
                    if (state.EntityManager.HasComponent<FarmWallPiece>(dead))
                    {
                        ecb.AddComponent(dead, new BuildingCollapseState { Timer = BuildingCollapseDuration });
                        continue;
                    }

                    // A scouting balloon (Age_1_Runai.md § 6.7) is no unit
                    // either: nobody's kill, nobody's loss, no blood. It stops
                    // seeing and is given the time to come down.
                    if (state.EntityManager.HasComponent<ScoutBalloon>(dead))
                    {
                        TransientState.Set(ecb, dead, new DeathAnimationState { Timer = DeathAnimationDuration });
                        ecb.SetComponent(dead, new LineOfSight { Radius = 0f });
                        continue;
                    }

                    // Units get a death animation delay; buildings are destroyed immediately
                    bool isBuilding = state.EntityManager.HasComponent<BuildingTag>(dead);

                    // KILLS AND DEATHS ARE RECORDED EVENTS (batch metrics).
                    // The victim is this entity; the killer is whoever
                    // CombatDamageHelper last credited on it. Curse exposure
                    // and other unattributed deaths still count as deaths —
                    // they just credit nobody.
                    if (!isBuilding && state.EntityManager.HasComponent<FactionTag>(dead))
                    {
                        var victim = state.EntityManager.GetComponentData<FactionTag>(dead).Value;
                        // Enabled-aware: the component is pre-added disabled on
                        // units, and a disabled ledger would read as "killed by
                        // Blue" (Faction has no None value).
                        bool attributed = TransientState
                            .Active<LastDamagedByFaction>(state.EntityManager, dead);
                        var killer = attributed
                            ? state.EntityManager.GetComponentData<LastDamagedByFaction>(dead).Value
                            : victim;
                        // Where it fell — the death ledger's position is what
                        // makes battles visible on the replay map.
                        var dpos = state.EntityManager.HasComponent<Unity.Transforms.LocalTransform>(dead)
                            ? state.EntityManager.GetComponentData<Unity.Transforms.LocalTransform>(dead).Position
                            : default;
                        // Unit ids for the death log (diagnostics only).
                        string victimId = "", killerId = "";
                        if (TheWaningBorder.Core.Diagnostics.MatchMetrics.Enabled)
                        {
                            victimId = TheWaningBorder.Core.Diagnostics.MatchMetrics.IdOf(state.EntityManager, dead);
                            if (attributed && TransientState.Active<LastAttackerEntity>(state.EntityManager, dead))
                                killerId = TheWaningBorder.Core.Diagnostics.MatchMetrics.IdOf(state.EntityManager,
                                    state.EntityManager.GetComponentData<LastAttackerEntity>(dead).Value);
                        }
                        TheWaningBorder.Core.Diagnostics.MatchMetrics.RecordUnitDeath(
                            victim, killer, attributed, dpos.x, dpos.z, victimId, killerId);
                        TheWaningBorder.Core.Diagnostics.MatchScore.NoteUnitDeath(victim, killer, attributed);
                        // The post-game Muster Rolls map (every match, in memory).
                        TheWaningBorder.Core.Diagnostics.MatchRecording.MatchRecorder.NoteUnitDeath(
                            victim, dpos.x, dpos.z);
                    }
                    // A RAZED BUILDING COUNTS FOR THE SCORE (docs/Design/Score.md):
                    // the razer is whoever last damaged it, when that is known.
                    if (isBuilding && state.EntityManager.HasComponent<FactionTag>(dead))
                    {
                        var bVictim = state.EntityManager.GetComponentData<FactionTag>(dead).Value;
                        bool bAttributed = state.EntityManager.HasComponent<LastDamagedByFaction>(dead)
                            && TransientState.Active<LastDamagedByFaction>(state.EntityManager, dead);
                        var razer = bAttributed
                            ? state.EntityManager.GetComponentData<LastDamagedByFaction>(dead).Value
                            : bVictim;
                        TheWaningBorder.Core.Diagnostics.MatchScore.NoteBuildingRazed(bVictim, razer, bAttributed);
                        // Presentation: the collapse is heard where it stood
                        // (docs/Design/Sound_Effects.md).
                        if (state.EntityManager.HasComponent<Unity.Transforms.LocalTransform>(dead))
                            TheWaningBorder.Core.SimSignals.Sound(TheWaningBorder.Core.SimSound.BuildingDestroyed,
                                state.EntityManager.GetComponentData<Unity.Transforms.LocalTransform>(dead).Position, bVictim);
                    }

                    // A LOST BUILDING IS A RECORDED EVENT.
                    //
                    // Nothing anywhere logged it, and in an economy where
                    // structures ARE the income that makes the most important
                    // thing that can happen to a faction invisible. It blocked
                    // four separate diagnoses in one session: whether a rebuilt
                    // extractor meant the first was destroyed or the occupancy
                    // check was broken; whether two factions claiming one
                    // region was contention or a bug; whether a faction
                    // claiming a rival's HOME region was a conquest; and why
                    // five territory claims in a match never converted to a
                    // second territory. Every one of those is answerable the
                    // moment losses are on the record.
                    if (isBuilding && state.EntityManager.HasComponent<FactionTag>(dead))
                    {
                        var lostFaction = state.EntityManager.GetComponentData<FactionTag>(dead).Value;
                        float3 lostAt = state.EntityManager.HasComponent<LocalTransform>(dead)
                            ? state.EntityManager.GetComponentData<LocalTransform>(dead).Position
                            : float3.zero;
                        string lostId = TheWaningBorder.Entities.BuildingIds.Of(
                            dead, state.EntityManager);
                        TheWaningBorder.AI.AILogger.Log(lostFaction, "LOST",
                            $"{(string.IsNullOrEmpty(lostId) ? "building" : lostId)} destroyed at " +
                            $"({lostAt.x:F0},{lostAt.z:F0})");
                    }

                    // A FALLEN KEYSTONE LEAVES RUBBLE (decision 69): the
                    // Fortress, the Temple and the landmark may be built again
                    // only there. Spawn ignores every other building.
                    if (isBuilding && !state.EntityManager.HasComponent<UnderConstruction>(dead))
                        TheWaningBorder.Entities.KeystoneRubbles.Spawn(state.EntityManager, ecb, dead);

                    // The Chain Altar's anger, Blood Debt and Debris (Sects.md § 6).
                    TheWaningBorder.Sects.FeraldisSects.NoteDeath(state.EntityManager, dead, isBuilding);

                    if (!isBuilding)
                    {
                        TransientState.Set(ecb, dead, new DeathAnimationState { Timer = DeathAnimationDuration });

                        // Who may be brought back (docs/Design/Sects.md, Revive):
                        // written here, where every unit dies exactly once
                        // whatever killed it. See Fallen.Note.
                        TheWaningBorder.Sects.Fallen.Note(state.EntityManager, dead);

                        // Cancel movement immediately on death so the corpse
                        // doesn't slide while the death animation plays. The
                        // integrator already excludes DeathAnimationState, but
                        // clearing the destination + smoothed direction here
                        // makes the stop instant and leaves no residual intent.
                        if (state.EntityManager.HasComponent<DesiredDestination>(dead))
                        {
                            var dd = state.EntityManager.GetComponentData<DesiredDestination>(dead);
                            dd.Has = 0;
                            ecb.SetComponent(dead, dd);
                        }
                        if (TransientState.Active<SmoothedDirection>(state.EntityManager, dead))
                            ecb.SetComponent(dead, new SmoothedDirection { Value = float3.zero });

                        // --- Terrain Influence: Feraldis blood accumulation ---
                        // Veilstone units (BorderTag + BorderUnitTag) do not bleed — they
                        // shatter. Nor does a machine tagged BloodlessTag (the Ledger).
                        // Every other unit spills blood onto the blood map
                        // (TheWaningBorder.Influence.BloodMap).
                        bool bloodless = state.EntityManager.HasComponent<BorderTag>(dead)
                            || state.EntityManager.HasComponent<BloodlessTag>(dead);
                        // Exposure kills shed no blood (§2.5b loop damping):
                        // the curse must never farm its own blood-spawner —
                        // only real combat deaths feed blood-curse births.
                        bool curseKilled = state.EntityManager.HasComponent<CurseKilledTag>(dead);
                        if (!bloodless && !curseKilled
                            && state.EntityManager.HasComponent<LocalTransform>(dead))
                        {
                            float3 pos = state.EntityManager.GetComponentData<LocalTransform>(dead).Position;

                            // Derive splat "amount" from the unit's max HP.
                            // A weak unit (~50 HP) → ~0.25 (small splat).
                            // A strong unit (200+ HP) → 1.0 (large, irregular splat).
                            int maxHp = state.EntityManager.HasComponent<Health>(dead)
                                ? state.EntityManager.GetComponentData<Health>(dead).Max
                                : 50;
                            float amount = state.EntityManager.HasComponent<ThrallTag>(dead)
                                ? TheWaningBorder.Feraldis.FeraldisEconomy.Cfg.thrallDeathBlood
                                : math.saturate(maxHp / 200f);

                            TheWaningBorder.Influence.BloodMap.AddBlood(
                                new UnityEngine.Vector3(pos.x, pos.y, pos.z),
                                amount);
                        }
                    }
                    else
                    {
                        // Buildings get a collapse animation delay (visual handled by BuildingEffectSystem)
                        ecb.AddComponent(dead, new BuildingCollapseState { Timer = BuildingCollapseDuration });
                    }
                }
            }

            deadEntities.Dispose();
        }
    }

    // ── DeathSystem's per-entity passes (Burst, Run() on the main thread) ──

    /// <summary>Phase 0a: tick every death animation; collect the expired.</summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    internal partial struct TickDeathAnimJob : IJobEntity
    {
        public float Dt;
        public NativeList<Entity> Expired;

        private void Execute(Entity entity, ref DeathAnimationState deathAnim)
        {
            deathAnim.Timer -= Dt;
            if (deathAnim.Timer <= 0f) Expired.Add(entity);
        }
    }

    /// <summary>Phase 0b: tick every building collapse; collect the expired.</summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    internal partial struct TickCollapseJob : IJobEntity
    {
        public float Dt;
        public NativeList<Entity> Expired;

        private void Execute(Entity entity, ref BuildingCollapseState collapse)
        {
            collapse.Timer -= Dt;
            if (collapse.Timer <= 0f) Expired.Add(entity);
        }
    }

    /// <summary>Phase 1: every living-state entity at 0 HP, in query order.</summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    [WithNone(typeof(DeathAnimationState), typeof(BuildingCollapseState), typeof(NodeDormant))]
    internal partial struct CollectZeroHealthJob : IJobEntity
    {
        public NativeList<Entity> Out;

        private void Execute(Entity entity, in Health health)
        {
            if (health.Value <= 0) Out.Add(entity);
        }
    }

    /// <summary>Phase 2: drop every Target that points at a dead entity.
    /// Written directly, never through the ECB (see the call site).</summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    internal partial struct ClearDeadTargetsJob : IJobEntity
    {
        [ReadOnly] public NativeHashSet<Entity> Dead;

        private void Execute(ref Target target)
        {
            if (Dead.Contains(target.Value)) target.Value = Entity.Null;
        }
    }

    /// <summary>Phase 3: the live (non-corpse) AttackCommands aimed at a dead
    /// entity, in query order.</summary>
    [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
    [WithNone(typeof(DeathAnimationState), typeof(BuildingCollapseState))]
    internal partial struct CollectDeadAttackCommandsJob : IJobEntity
    {
        [ReadOnly] public NativeHashSet<Entity> Dead;
        public NativeList<Entity> Out;

        private void Execute(Entity entity, in AttackCommand attackCmd)
        {
            if (Dead.Contains(attackCmd.Target)) Out.Add(entity);
        }
    }
}
