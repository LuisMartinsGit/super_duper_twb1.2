using System.Runtime.CompilerServices;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Combat
{
    /// <summary>
    /// Projectile system handling both arched arrows and straight-line lasers.
    ///
    /// Arrows: Quadratic Bezier curve trajectories with guaranteed hits.
    /// Lasers: Straight-line flight that collides with terrain (blocked by hills/cliffs).
    ///
    /// Runs after RangedCombatSystem to process spawned projectiles.
    /// </summary>
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(RangedCombatSystem))]
    public partial struct ProjectileSystem : ISystem
    {
        // Flight parameters
        private const float FlightDuration = 0.8f;     // How long arrows take to reach target
        private const float BoltSpeed = 38.5f;             // Siege bolt speed (matches RangedCombatSystem)
        // Control point height as a fraction of horizontal distance. A quadratic
        // Bezier peaks at HALF its control height: 0.5 peaks at a quarter of the
        // distance and leaves the bow at 45 degrees.
        private const float DefaultArcFraction = 0.5f;
        private const float HitRadius = 0.8f;          // Distance to register a hit

        // Maximum pitch angle in radians (60 degrees)
        private const float MaxPitchAngle = 1.047f;

        // A lobbed siege stone (decision 118) leaves from this height above the
        // ground under its engine and lands this far above the ground it was
        // aimed at. Flight shape only, like the arc constants above.
        private const float StoneMuzzleHeight = 2.6f;
        // A cannon's leaves straight out of its barrel.
        private const float CannonMuzzleHeight = 1.65f;
        private const float StoneLandHeight = 0.3f;

        // Terrain collision margin above ground for lasers
        private const float TerrainCollisionMargin = 0.5f;

        // Cached query for AOE splash targets
        private EntityQuery _aoeTargetQuery;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();

            // Splash obeys the same target exclusions as aiming does
            // (2026-09-08). Without them a catapult stone landing anywhere
            // near a sealed verb WELL chipped it down as collateral — the
            // objective deleted by a shot that was never aimed at it — and
            // splash also ignored the Stoneveil the player had paid for.
            // A well CRACKED by an Iconoclast drops NodeNoAutoAcquire and is
            // splashable from then on, which is the point of cracking it.
            _aoeTargetQuery = state.GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<LocalTransform>(),
                    ComponentType.ReadOnly<FactionTag>(),
                    ComponentType.ReadWrite<Health>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<NodeUntargetable>(),
                    ComponentType.ReadOnly<NodeNoAutoAcquire>(),
                    ComponentType.ReadOnly<SectVeiled>(),
                },
            });
        }

        // Not Burst-compiled: laser path uses managed TerrainUtility.GetHeight
        public void OnUpdate(ref SystemState state)
        {
            var ecbSingleton = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>();
            var ecb = ecbSingleton.CreateCommandBuffer(state.WorldUnmanaged);
            var time = SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime);
            var em = state.EntityManager;

            // Fix #213: snapshot the piercing-target arrays ONCE per frame
            // instead of once per projectile. The previous code called
            // _aoeTargetQuery.ToEntityArray / ToComponentDataArray inside the
            // per-projectile loop, copying the entire enemy list for every
            // piercing bolt in flight. With 20 siege units each firing 3 bolts
            // that was 60 full entity-list copies per frame. Now we copy once
            // at the top of OnUpdate and every piercing bolt shares the
            // snapshots.
            //
            // And ONLY when a piercing bolt is in flight at all (2026-09-25):
            // the four-array copy of every damageable entity ran every frame
            // with no bolt anywhere. Taken at the same point as before when
            // one exists, so the Health values it carries are unchanged.
            var piercingQuery = SystemAPI.QueryBuilder()
                .WithAll<PiercingProjectile, ArrowProjectile, Projectile, LocalTransform>()
                .Build();
            bool anyPiercing = !piercingQuery.IsEmpty;
            using var pierceEntities   = anyPiercing ? _aoeTargetQuery.ToEntityArray(Allocator.Temp) : new NativeArray<Entity>(0, Allocator.Temp);
            using var pierceTransforms = anyPiercing ? _aoeTargetQuery.ToComponentDataArray<LocalTransform>(Allocator.Temp) : new NativeArray<LocalTransform>(0, Allocator.Temp);
            using var pierceFactions   = anyPiercing ? _aoeTargetQuery.ToComponentDataArray<FactionTag>(Allocator.Temp) : new NativeArray<FactionTag>(0, Allocator.Temp);
            using var pierceHealth     = anyPiercing ? _aoeTargetQuery.ToComponentDataArray<Health>(Allocator.Temp) : new NativeArray<Health>(0, Allocator.Temp);

            // Splash snapshot, taken lazily at the FIRST impact and shared by
            // every impact of the frame (2026-09-25). Entities, positions and
            // factions of the splash set cannot change inside this loop — no
            // structural change happens here (ECB only), projectiles are not
            // in the set, and Health, the one thing that does change, is read
            // live per victim. So one copy answers exactly what a copy per
            // impact did.
            var aoeSnap = new AoeSnapshot();

            // Per-projectile reads, in a parallel Burst job (2026-10-15 perf
            // pass): the tag tests and the target's liveness / position at the
            // top of the loop. The loop below re-reads the target's Health
            // LIVE for a target the plan saw alive (an impact earlier in this
            // same loop may have killed it), so every branch decides exactly
            // what the old per-projectile EntityManager reads decided. Health
            // only ever drops in this loop: a target dead at the top stays dead.
            var projQuery = SystemAPI.QueryBuilder()
                .WithAllRW<LocalTransform, ArrowProjectile>().WithAllRW<Projectile>()
                .Build();
            using var planEntities = projQuery.ToEntityArray(Allocator.TempJob);
            using var plans = new NativeArray<ProjectilePlan>(planEntities.Length, Allocator.TempJob,
                NativeArrayOptions.UninitializedMemory);
            var planJob = new ProjectilePlanJob
            {
                Entities = planEntities,
                Projectiles = SystemAPI.GetComponentLookup<Projectile>(true),
                Laser = SystemAPI.GetComponentLookup<LaserProjectileTag>(true),
                Piercing = SystemAPI.GetComponentLookup<PiercingProjectile>(true),
                HighArc = SystemAPI.GetComponentLookup<HighArcProjectile>(true),
                Aoe = SystemAPI.GetComponentLookup<AOEProjectile>(true),
                CatapultShot = SystemAPI.GetComponentLookup<CatapultShotTag>(true),
                TrebuchetStone = SystemAPI.GetComponentLookup<TrebuchetStoneTag>(true),
                GodsplinterBall = SystemAPI.GetComponentLookup<GodsplinterProjectileTag>(true),
                Health = SystemAPI.GetComponentLookup<Health>(true),
                Transforms = SystemAPI.GetComponentLookup<LocalTransform>(true),
                Balloons = SystemAPI.GetComponentLookup<ScoutBalloon>(true),
                Storage = SystemAPI.GetEntityStorageInfoLookup(),
                Plans = plans,
            };
            var planHandle = planJob.Schedule(planEntities.Length, 64, state.Dependency);
            planHandle.Complete();
            var liveHealth = SystemAPI.GetComponentLookup<Health>(true);
            int planIdx = 0;

            foreach (var (transform, arrow, projectile, entity)
                     in SystemAPI.Query<RefRW<LocalTransform>, RefRW<ArrowProjectile>, RefRW<Projectile>>()
                     .WithEntityAccess())
            {
                ref var trans = ref transform.ValueRW;
                ref var arr = ref arrow.ValueRW;
                ref readonly var proj = ref projectile.ValueRO;

                // The plan for this projectile (same query, same order). A
                // mismatch cannot happen, but if it ever did the reads fall
                // back to the EntityManager, never to a wrong plan.
                int myPlan = planIdx < planEntities.Length && planEntities[planIdx] == entity ? planIdx : -1;
                planIdx++;
                var plan = myPlan >= 0 ? plans[myPlan] : PlanFromEntityManager(em, entity, in proj);

                var arrowPos = trans.Position;
                var shouldDestroy = false;
                bool groundBlast = false;

                // Calculate elapsed time since spawn
                var elapsed = (float)(time - proj.StartTime);

                // Determine if this is a laser projectile (straight-line + terrain collision)
                bool isLaser = plan.IsLaser != 0;

                if (isLaser)
                {
                    // =================================================================
                    // LASER PATH: straight-line flight, collides with terrain
                    // =================================================================
                    float t = elapsed / proj.FlightTime;

                    if (t > 1.5f)
                    {
                        shouldDestroy = true;
                    }
                    else
                    {
                        // Advance position along constant velocity (straight line)
                        float dt = SystemAPI.Time.DeltaTime;
                        float3 newPos = arrowPos + arr.Velocity * dt;

                        // --- Terrain collision: laser is blocked by terrain ---
                        if (TerrainUtility.IsReady())
                        {
                            float terrainHeight = TerrainUtility.GetHeight(newPos.x, newPos.z);
                            if (newPos.y < terrainHeight + TerrainCollisionMargin)
                            {
                                shouldDestroy = true;
                            }
                        }

                        if (!shouldDestroy)
                        {
                            // Check hit on target
                            Entity targetEntity = proj.Target;
                            LiveTarget(in plan, in liveHealth, targetEntity, in proj,
                                out bool targetIsAlive, out float3 targetPos);

                            float distToTarget = math.length(targetPos - newPos);

                            if (t >= 0.95f || distToTarget < HitRadius)
                            {
                                ApplyDamage(em, ecb, proj, targetEntity, targetIsAlive, arr.Shooter, time, entity);
                                shouldDestroy = true;
                            }
                            else
                            {
                                trans.Position = newPos;
                                // Rotation stays fixed (set at creation, pointing along velocity)
                            }
                        }
                    }
                }
                else
                {
                    // =================================================================
                    // ARROW PATH: arched Bezier trajectory with guaranteed hits
                    // =================================================================
                    // Use per-projectile FlightTime for constant speed; fallback to FlightDuration
                    float flightTime = proj.FlightTime > 0.01f ? proj.FlightTime : FlightDuration;
                    float t = elapsed / flightTime;

                    if (t > 1.5f)
                    {
                        shouldDestroy = true;
                    }
                    else
                    {
                        Entity targetEntity = proj.Target;
                        LiveTarget(in plan, in liveHealth, targetEntity, in proj,
                            out bool targetIsAlive, out float3 targetPos);

                        // A LOBBED STONE DOES NOT FOLLOW ITS TARGET (decision
                        // 118): it flies to the point it was aimed at when it
                        // left the engine and bursts there. Whoever stands in
                        // the blast is hit; a target that walked away is not.
                        bool isGround = plan.IsGround != 0;
                        if (isGround) targetPos = proj.End;

                        float distToTarget = math.length(targetPos - arrowPos);

                        bool isPiercing = plan.IsPiercing != 0;

                        // Piercing bolts: scan the shared per-frame enemy snapshot
                        // (see Fix #213 at the top of OnUpdate). No per-bolt query.
                        if (isPiercing && !shouldDestroy)
                        {
                            var pierce = em.GetComponentData<PiercingProjectile>(entity);
                            for (int pi = 0; pi < pierceEntities.Length; pi++)
                            {
                                // Pierce splash passes through allies unharmed.
                                // docs/Design/Teams.md
                                if (!Alliances.AreHostile(proj.Faction, pierceFactions[pi].Value)) continue;
                                if (pierceHealth[pi].Value <= 0) continue; // skip dead
                                // Use XZ distance — bolts fly with upward pitch and no gravity,
                                // so 3D distance would cause them to fly over targets
                                float3 diff = pierceTransforms[pi].Position - arrowPos;
                                float d = math.length(new float2(diff.x, diff.z));
                                if (d < 2.5f)
                                {
                                    ApplyDamage(em, ecb, proj, pierceEntities[pi], true, arr.Shooter, time, entity);
                                    pierce.RemainingPierces--;
                                    if (pierce.RemainingPierces <= 0) { shouldDestroy = true; break; }
                                }
                            }
                            if (!shouldDestroy) em.SetComponentData(entity, pierce);

                            // Move bolt straight through (ignore Bezier homing)
                            if (!shouldDestroy)
                            {
                                float boltDt = SystemAPI.Time.DeltaTime;
                                float3 newPos = arrowPos + math.normalizesafe(arr.Velocity) * BoltSpeed * boltDt;
                                newPos.y = math.max(newPos.y, TerrainUtility.GetHeight(newPos.x, newPos.z) + 0.5f);
                                trans.Position = newPos;
                                // Destroy if past max flight time
                                if (t > 1.5f) shouldDestroy = true;
                            }
                        }
                        else if (!shouldDestroy && isGround)
                        {
                            if (t >= 1f)
                            {
                                // Landed: the blast below is measured from here.
                                trans.Position = new float3(targetPos.x,
                                    TerrainUtility.GetSurfaceHeight(targetPos.x, targetPos.z, targetPos.y) + StoneLandHeight,
                                    targetPos.z);
                                groundBlast = true;
                                shouldDestroy = true;
                            }
                            else MoveOnArc(ref trans, ref arr, in proj, in plan, targetPos, t, flightTime, true);
                        }
                        else if (!shouldDestroy && (t >= 0.95f || distToTarget < HitRadius))
                        {
                            ApplyDamage(em, ecb, proj, targetEntity, targetIsAlive, arr.Shooter, time, entity);
                            shouldDestroy = true;
                        }
                        else if (!shouldDestroy)
                        {
                            MoveOnArc(ref trans, ref arr, in proj, in plan, targetPos, t, flightTime, false);
                        }
                    }
                }

                if (shouldDestroy)
                {
                    // Feraldis Corpse Engine / Harpoon Rig impacts
                    // (docs/Design/Age_1_Feraldis.md §7.5).
                    TheWaningBorder.Feraldis.FeraldisSiegeImpacts.OnImpact(em, ecb, entity, trans.Position, proj.Faction);

                    // A Catapult's Incendiary Shot leaves the ground burning.
                    if (groundBlast) TheWaningBorder.Abilities.IncendiaryShot.Land(em, ecb, entity, trans.Position, proj.Faction);

                    // The shot of linked Veilstingers leaps on from whom it hit
                    // (ProjectileSystem.Chain.cs).
                    if (em.HasComponent<ChainShot>(entity))
                    {
                        aoeSnap.Take(_aoeTargetQuery);
                        LeapOn(em, ecb, in proj, em.GetComponentData<ChainShot>(entity), trans.Position,
                            arrow.ValueRO.Shooter, time, entity, in aoeSnap);
                    }

                    // AOE splash damage on impact. A lobbed stone has no primary
                    // target: it only blasts, and only if it actually landed.
                    if (plan.IsAoe != 0 && (plan.IsGround == 0 || groundBlast))
                    {
                        aoeSnap.Take(_aoeTargetQuery);
                        if (groundBlast)
                            ApplyGroundBlast(em, ecb, proj, em.GetComponentData<AOEProjectile>(entity).Radius,
                                trans.Position, arrow.ValueRO.Shooter, time, entity,
                                aoeSnap.Entities, aoeSnap.Transforms, aoeSnap.Factions);
                        else
                            ApplyAOEDamage(em, ecb, proj, em.GetComponentData<AOEProjectile>(entity),
                                trans.Position, arrow.ValueRO.Shooter,
                                aoeSnap.Entities, aoeSnap.Transforms, aoeSnap.Factions);
                    }

                    ecb.DestroyEntity(entity);
                }
            }

            aoeSnap.Dispose();
        }

        /// <summary>
        /// One step along the arched (quadratic Bezier) flight towards
        /// <paramref name="targetPos"/>. <paramref name="stone"/> = a lobbed
        /// siege stone: it leaves from its engine's throwing height and comes
        /// down onto the ground it was aimed at.
        /// </summary>
        private static void MoveOnArc(ref LocalTransform trans, ref ArrowProjectile arr, in Projectile proj,
            in ProjectilePlan plan, float3 targetPos, float t, float flightTime, bool stone)
        {
            // Use terrain-sampled heights for slope-accurate start/end
            float3 startPos = proj.Start; // Already offset +1.5f at creation
            float terrainAtStart = TerrainUtility.GetHeight(startPos.x, startPos.z);
            // Chest height above terrain, except a building's shot,
            // which leaves from its own muzzle (a tower top).
            if (proj.KeepStartHeight == 0)
                startPos.y = terrainAtStart + (!stone ? 1.5f
                    : plan.HasHighArc != 0 && plan.ArcFraction <= 0f ? CannonMuzzleHeight : StoneMuzzleHeight);

            // What the target stands on: the ground, a bridge, a wall-walk.
            float surfaceAtEnd = TerrainUtility.GetSurfaceHeight(targetPos.x, targetPos.z, targetPos.y);
            targetPos.y = surfaceAtEnd + (stone ? StoneLandHeight : 1.0f + plan.Lift); // Target center above it

            float3 midpoint = (startPos + targetPos) * 0.5f;
            float horizontalDist = math.length(new float2(targetPos.x - startPos.x, targetPos.z - startPos.z));
            // The arc scales with the shot, so every range keeps the
            // same parabola. HighArcProjectile sets a shot's own shape:
            // longbows and siege lob higher, flat bolts use 0.
            float arcFraction = plan.HasHighArc != 0 ? plan.ArcFraction : DefaultArcFraction;
            float dynamicArcHeight = horizontalDist * arcFraction;
            float3 controlPoint = midpoint + new float3(0, dynamicArcHeight, 0);

            float oneMinusT = 1f - t;
            float3 newPosition =
                oneMinusT * oneMinusT * startPos +
                2f * oneMinusT * t * controlPoint +
                t * t * targetPos;

            float3 velocity =
                2f * oneMinusT * (controlPoint - startPos) +
                2f * t * (targetPos - controlPoint);

            velocity = math.normalize(velocity) * (horizontalDist / flightTime);

            trans.Position = newPosition;

            if (math.lengthsq(velocity) > 0.001f)
            {
                CalculateArrowRotation(in velocity, out var rot);
                trans.Rotation = rot;
            }

            arr.Velocity = velocity;
        }

        /// <summary>One projectile's top-of-loop reads (see OnUpdate).</summary>
        private struct ProjectilePlan
        {
            public byte IsLaser;
            public byte IsPiercing;
            public byte IsAoe;
            /// <summary>A lobbed siege stone (catapult / trebuchet / Godsplinter, AOE):
            /// flies to the point aimed at launch and only blasts (decision 118).</summary>
            public byte IsGround;
            public byte HasHighArc;
            public float ArcFraction;
            /// <summary>The target was alive when the loop began.</summary>
            public byte Alive;
            /// <summary>Its position then (proj.End when not alive / no transform).</summary>
            public float3 TargetPos;
            /// <summary>How high over that a scouting balloon floats, also while it
            /// comes down: a shot already on its way keeps its line.</summary>
            public float Lift;
        }

        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        private struct ProjectilePlanJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Entity> Entities;
            [ReadOnly] public ComponentLookup<Projectile> Projectiles;
            [ReadOnly] public ComponentLookup<LaserProjectileTag> Laser;
            [ReadOnly] public ComponentLookup<PiercingProjectile> Piercing;
            [ReadOnly] public ComponentLookup<HighArcProjectile> HighArc;
            [ReadOnly] public ComponentLookup<AOEProjectile> Aoe;
            [ReadOnly] public ComponentLookup<CatapultShotTag> CatapultShot;
            [ReadOnly] public ComponentLookup<TrebuchetStoneTag> TrebuchetStone;
            [ReadOnly] public ComponentLookup<GodsplinterProjectileTag> GodsplinterBall;
            [ReadOnly] public ComponentLookup<Health> Health;
            [ReadOnly] public ComponentLookup<LocalTransform> Transforms;
            [ReadOnly] public ComponentLookup<ScoutBalloon> Balloons;
            [ReadOnly] public EntityStorageInfoLookup Storage;
            [WriteOnly] public NativeArray<ProjectilePlan> Plans;

            public void Execute(int i)
            {
                var e = Entities[i];
                var proj = Projectiles[e];
                var p = new ProjectilePlan
                {
                    IsLaser = (byte)(Laser.HasComponent(e) ? 1 : 0),
                    IsPiercing = (byte)(Piercing.HasComponent(e) ? 1 : 0),
                    IsAoe = (byte)(Aoe.HasComponent(e) ? 1 : 0),
                    TargetPos = proj.End,
                };
                p.IsGround = (byte)(p.IsAoe != 0 && p.IsLaser == 0
                    && (CatapultShot.HasComponent(e) || TrebuchetStone.HasComponent(e) || GodsplinterBall.HasComponent(e)) ? 1 : 0);
                if (HighArc.TryGetComponent(e, out var ha))
                {
                    p.HasHighArc = 1;
                    p.ArcFraction = ha.ArcFraction;
                }
                var t = proj.Target;
                if (t != Entity.Null && Storage.Exists(t)
                    && Health.TryGetComponent(t, out var h) && h.Value > 0)
                {
                    p.Alive = 1;
                    if (Transforms.TryGetComponent(t, out var txf)) p.TargetPos = txf.Position;
                }
                if (t != Entity.Null && Storage.Exists(t)
                    && Balloons.TryGetComponent(t, out var balloon)) p.Lift = balloon.Height;
                Plans[i] = p;
            }
        }

        /// <summary>The plan, read through the EntityManager: only the safety
        /// net for a plan / loop order mismatch.</summary>
        private static ProjectilePlan PlanFromEntityManager(EntityManager em, Entity e, in Projectile proj)
        {
            var p = new ProjectilePlan
            {
                IsLaser = (byte)(em.HasComponent<LaserProjectileTag>(e) ? 1 : 0),
                IsPiercing = (byte)(em.HasComponent<PiercingProjectile>(e) ? 1 : 0),
                IsAoe = (byte)(em.HasComponent<AOEProjectile>(e) ? 1 : 0),
                TargetPos = proj.End,
            };
            p.IsGround = (byte)(p.IsAoe != 0 && p.IsLaser == 0
                && (em.HasComponent<CatapultShotTag>(e) || em.HasComponent<TrebuchetStoneTag>(e) || em.HasComponent<GodsplinterProjectileTag>(e)) ? 1 : 0);
            if (em.HasComponent<HighArcProjectile>(e))
            {
                p.HasHighArc = 1;
                p.ArcFraction = em.GetComponentData<HighArcProjectile>(e).ArcFraction;
            }
            var t = proj.Target;
            if (t != Entity.Null && em.Exists(t) && em.HasComponent<Health>(t)
                && em.GetComponentData<Health>(t).Value > 0)
            {
                p.Alive = 1;
                if (em.HasComponent<LocalTransform>(t)) p.TargetPos = em.GetComponentData<LocalTransform>(t).Position;
            }
            if (t != Entity.Null && em.Exists(t) && em.HasComponent<ScoutBalloon>(t))
                p.Lift = em.GetComponentData<ScoutBalloon>(t).Height;
            return p;
        }

        /// <summary>
        /// The target's liveness and aim point NOW: the plan's answer, unless
        /// the plan saw it alive and an impact earlier this loop has since
        /// dropped it to 0. Then it is dead and aimed at proj.End, exactly as
        /// the old per-projectile read would have found it.
        /// </summary>
        private static void LiveTarget(in ProjectilePlan plan, in ComponentLookup<Health> liveHealth,
            Entity target, in Projectile proj, out bool alive, out float3 targetPos)
        {
            alive = plan.Alive != 0;
            targetPos = plan.TargetPos;
            if (alive && liveHealth[target].Value <= 0)
            {
                alive = false;
                targetPos = proj.End;
            }
        }

        /// <summary>
        /// Apply projectile damage to a target entity.
        /// Uses CombatModifiers for damage-type vs armor-type modifiers and defense reduction.
        /// Shared between arrow and laser impact paths.
        /// </summary>
        private static void ApplyDamage(EntityManager em, EntityCommandBuffer ecb, in Projectile proj,
            Entity targetEntity, bool targetIsAlive, Entity shooter = default, double elapsed = 0,
            Entity projectileEntity = default)
        {
            if (targetEntity == Entity.Null || !em.Exists(targetEntity)) return;

            // The GROUND riders fire even when the shot lands on something
            // already dying. Bailing on !targetIsAlive before this block meant
            // the Firethrower could never ignite with a killing blow — the one
            // shot most likely to be standing over fresh blood (docs/Design/
            // Fire.md, docs/Design/Age_1_Feraldis.md). Damage below is still
            // skipped for a dead target.
            if (projectileEntity != Entity.Null && em.Exists(projectileEntity)
                && em.HasComponent<IgnitesBlood>(projectileEntity)
                && em.HasComponent<LocalTransform>(targetEntity))
            {
                FeraldisIgnition.TryIgnite(em, ecb,
                    em.GetComponentData<IgnitesBlood>(projectileEntity),
                    em.GetComponentData<LocalTransform>(targetEntity).Position,
                    proj.Faction); // kill credit only — the fire is ownerless
            }

            if (!targetIsAlive) return;
            if (!em.HasComponent<Health>(targetEntity)) return;
            // Ashen Veil: an arrow or bolt into the smoke may find nobody (Sects.md § 6).
            if (TheWaningBorder.Sects.FeraldisSects.LostInSmoke(em, targetEntity, shooter, proj.DmgType, elapsed)) return;

            // The Wall Rule, enforced where the damage LANDS: only siege hurts
            // a wall piece — no chip, no on-hit riders. Hall / tower / Keep
            // arrows were reaching walls because BuildingCombatSystem never
            // filtered them (2026-09-26). docs/Design/Combat_Pacing.md
            if (CombatDamageHelper.WallRuleBlocks(em, targetEntity, proj.DmgType)) return;

            // Fix #211: skip damage application if the target is Invulnerable.
            // BEFORE the on-hit riders: an Invulnerable target used to take
            // the Axe Thrower's bleed here and walk out of LockdownVault
            // already bleeding (docs/Design/Fire.md, DOT contract).
            if (TransientState.Active<Invulnerable>(em, targetEntity)) return;

            // Feraldis on-hit riders carried by the shot (Axe Thrower bleed,
            // Firethrower blood ignition). No-op for every other projectile.
            if (projectileEntity != Entity.Null && em.Exists(projectileEntity))
            {
                if (em.HasComponent<InflictsBleed>(projectileEntity))
                {
                    var spec = em.GetComponentData<InflictsBleed>(projectileEntity);
                    FeraldisBleed.Apply(em, ecb, targetEntity,
                        spec.DamagePerSecond, spec.Duration, proj.Faction);
                }
                // Ignition already fired above — it must run even when this
                // shot is the killing blow, so it lives before the liveness
                // gate rather than here.
            }

            int baseDamage = proj.Damage;
            // Fire Arrows (decision 112): a researched Archer's / Longbowman's
            // arrow lands on a building as siege.
            DamageType dmgType = FireArrows.TypeOnImpact(em, shooter, targetEntity, proj.DmgType);

            // Get target's armor type (default InfantryLight if missing)
            ArmorType armorType = ArmorType.InfantryLight;
            if (em.HasComponent<ArmorTypeData>(targetEntity))
                armorType = em.GetComponentData<ArmorTypeData>(targetEntity).Value;
            // Buildings without explicit armor read as Structure — the
            // InfantryLight fallback made archers (1.1x) beat catapults
            // (0.6x) against them, inverting the siege matchup (2026-08-03).
            else if (em.HasComponent<BuildingTag>(targetEntity))
                armorType = ArmorType.Structure;

            // Get target's defense for this damage type
            int defenseValue = CombatDamageHelper.BaseDefense(em, targetEntity, dmgType);
            // A troop on a wall-walk carries more armour — judged where the
            // shot LANDS (docs/Design/Combat_Pacing.md § Fighting from a wall-walk).
            defenseValue += CombatDamageHelper.WallTopArmorBonus(em, targetEntity, defenseValue);
            // An Arrow Shower's arrows: "units hit lose their armour against them".
            if (projectileEntity != Entity.Null && em.Exists(projectileEntity)
                && em.HasComponent<TheWaningBorder.Abilities.IgnoresArmorShot>(projectileEntity))
                defenseValue = 0;

            // Veilstone debuff on defender (takes more damage from projectiles)
            float borderMod = 1.0f;
            if (em.HasComponent<BorderDebuff>(targetEntity))
            {
                var debuff = em.GetComponentData<BorderDebuff>(targetEntity);
                borderMod = 1f + debuff.AttPenalty;
            }

            // Tag bonus (AoE4-style): shooter's BonusVsTags vs the victim's
            // tags — flat, armor-ignoring, from the unit SO. No bonus when the
            // shooter died mid-flight, unless the shot carries its own.
            int tagBonus = TagBonus.OfShot(em, projectileEntity, shooter, targetEntity);

            // Height modifier is already baked into proj.Damage for arrows,
            // so pass 1.0 here to avoid double-applying.
            int impactDamage = CombatModifiers.CalculateFinalDamage(
                baseDamage, dmgType, armorType, defenseValue, 1.0f, borderMod, tagBonus);

            // Ranged/projectile hits must run the shared on-hit pipeline too
            // (Condemned / Ignite / VoidStrike + Wrath/Ruin/Antiquity sect
            // passives, and Ignite/VoidStrike charge consumption). This was
            // melee-only — ProjectileSystem never called it, so ranged silently
            // ignored all of them.
            // Plain arrows get their arrow-tip tier's hit effect; ballista
            // bolts and the special projectiles get the generic one.
            bool special = projectileEntity != Entity.Null && em.Exists(projectileEntity)
                && (em.HasComponent<LaserProjectileTag>(projectileEntity)
                    || em.HasComponent<VeilstingerProjectileTag>(projectileEntity)
                    || em.HasComponent<GodsplinterProjectileTag>(projectileEntity));
            var hitSource = special || proj.DmgType == DamageType.Siege
                ? TheWaningBorder.Core.HitSource.Bolt : TheWaningBorder.Core.HitSource.Arrow;
            impactDamage = CombatDamageHelper.ApplyBonusDamageOnHit(em, ecb, shooter, targetEntity, impactDamage, hitSource);

            // Arrows only scratch a building: its ranged armour (on its SO)
            // takes all but a point of each. Decision 79 retired the shares;
            // the helper is still where the one Fortress scales its hits.
            // docs/Design/Combat_Pacing.md § Buildings
            impactDamage = CombatDamageHelper.ScaleVsBuilding(em, shooter, targetEntity, impactDamage, dmgType);

            // Ability: scale total incoming damage (Liquid Courage 90% DR) before HP.
            int appliedDamage = TheWaningBorder.Abilities.AbilityDamageHooks.ScaleIncoming(em, targetEntity, impactDamage, shooter);
            // Shield points are hit points: the shield pays first.
            var targetHealth = em.GetComponentData<Health>(targetEntity);
            targetHealth.Value -= ShieldDamage.Absorb(em, targetEntity, appliedDamage);
            if (targetHealth.Value <= 0) targetHealth.Value = 0;
            em.SetComponentData(targetEntity, targetHealth);

            // Match-long damage ledger — Wrath's Spite pools this and pays it
            // back (docs/Design/Sects.md).
            CombatDamageHelper.RecordDamageDealt(em, ecb, shooter, appliedDamage);
            if (TheWaningBorder.Core.Diagnostics.MatchMetrics.Enabled)
                TheWaningBorder.Core.Diagnostics.MatchMetrics.RecordDamage(em, shooter, targetEntity,
                    appliedDamage, dmgType.ToString());

            // A shot gives the shooter away (docs/Design/Combat_Pacing.md).
            RevealShooter(em, ecb, shooter, targetEntity, appliedDamage);

            // DamageReflect: target's SpellBuff bounces a fraction of the dealt
            // damage back at the attacker. Moved here from RangedCombatSystem
            // (was at fire time) so missed/dodged shots no longer punish the
            // attacker and re-targeted shots reflect from the actual victim
            // rather than the original target. (task-062 C-2)
            if (shooter != Entity.Null && em.Exists(shooter))
                CombatDamageHelper.ApplyDamageReflect(em, shooter, targetEntity, impactDamage);

            // Track last damager faction for kill credit (used by PillageSystem, CaravanDeathSystem)
            // Use ECB for AddComponent to avoid structural changes during iteration
            if (em.HasComponent<LastDamagedByFaction>(targetEntity))
            {
                em.SetComponentData(targetEntity, new LastDamagedByFaction { Value = proj.Faction });
                em.SetComponentEnabled<LastDamagedByFaction>(targetEntity, true);
            }
            else
                TransientState.Set(ecb, targetEntity, new LastDamagedByFaction { Value = proj.Faction });

            // Track attacker entity for defensive stance return-fire
            if (shooter != Entity.Null && em.Exists(shooter))
            {
                if (em.HasComponent<LastAttackerEntity>(targetEntity))
                {
                    em.SetComponentData(targetEntity, new LastAttackerEntity { Value = shooter });
                    em.SetComponentEnabled<LastAttackerEntity>(targetEntity, true);
                }
                else
                    TransientState.Set(ecb, targetEntity, new LastAttackerEntity { Value = shooter });
            }

            // Stamp BuildingDamageState for the out-of-combat repair window
            // (Renewal Lv I auto-repair). (task-063 phase 2c)
            if (elapsed > 0 && em.HasComponent<BuildingTag>(targetEntity))
            {
                if (em.HasComponent<BuildingDamageState>(targetEntity))
                {
                    var stamp = em.GetComponentData<BuildingDamageState>(targetEntity);
                    stamp.LastDamagedAt = elapsed;
                    em.SetComponentData(targetEntity, stamp);
                }
                else
                    ecb.AddComponent(targetEntity, new BuildingDamageState { LastDamagedAt = elapsed });
            }
        }

        /// <summary>
        /// Apply AOE splash damage to all enemies within radius of impact point.
        /// Skips the primary target (already damaged by ApplyDamage).
        /// </summary>
        private struct AoeSnapshot
        {
            public bool Taken;
            public NativeArray<Entity> Entities;
            public NativeArray<LocalTransform> Transforms;
            public NativeArray<FactionTag> Factions;

            public void Take(EntityQuery q)
            {
                if (Taken) return;
                Entities = q.ToEntityArray(Allocator.Temp);
                Transforms = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                Factions = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                Taken = true;
            }

            public void Dispose()
            {
                if (!Taken) return;
                Entities.Dispose();
                Transforms.Dispose();
                Factions.Dispose();
            }
        }

        private static void ApplyAOEDamage(EntityManager em, EntityCommandBuffer ecb, in Projectile proj,
            in AOEProjectile aoe, float3 impactPos, Entity shooter,
            NativeArray<Entity> entities, NativeArray<LocalTransform> transforms,
            NativeArray<FactionTag> factions)
        {

            float radiusSq = aoe.Radius * aoe.Radius;

            for (int i = 0; i < entities.Length; i++)
            {
                // Skip own faction AND allies — impact AoE never hurts a
                // teammate. docs/Design/Teams.md
                if (!Alliances.AreHostile(proj.Faction, factions[i].Value)) continue;
                // Skip primary target (already hit)
                if (entities[i] == proj.Target) continue;

                float distSq = math.distancesq(impactPos, transforms[i].Position);
                if (distSq > radiusSq) continue;

                // Skip Invulnerable secondary targets — primary-target check at
                // line 293 is honored, AOE splash had no equivalent guard so a
                // LockdownVault target inside the splash radius still took damage.
                // (task-062 C-4)
                if (TransientState.Active<Invulnerable>(em, entities[i])) continue;

                // The Wall Rule: non-siege splash passes over wall pieces.
                if (CombatDamageHelper.WallRuleBlocks(em, entities[i], proj.DmgType)) continue;

                // Splash from a shooter that cannot hit the air passes under a
                // FLYING unit (docs/Design/Age_1_Runai.md §6.4).
                if (em.HasComponent<FlyingTag>(entities[i])
                    && (shooter == Entity.Null || !em.Exists(shooter)
                        || !TheWaningBorder.Combat.TargetingSystem.CanHitFlying(em, shooter))) continue;

                // Check health > 0
                var hp = em.GetComponentData<Health>(entities[i]);
                if (hp.Value <= 0) continue;

                // Get target's armor and defense
                ArmorType armorType = ArmorType.InfantryLight;
                if (em.HasComponent<ArmorTypeData>(entities[i]))
                    armorType = em.GetComponentData<ArmorTypeData>(entities[i]).Value;
                // Parity with the direct-hit path (:319): buildings without
                // explicit armor read as Structure, not InfantryLight.
                // (fix 2026-08-03)
                else if (em.HasComponent<BuildingTag>(entities[i]))
                    armorType = ArmorType.Structure;

                int defenseValue = CombatDamageHelper.BaseDefense(em, entities[i], proj.DmgType);
                defenseValue += CombatDamageHelper.WallTopArmorBonus(em, entities[i], defenseValue);

                float borderMod = 1.0f;
                if (em.HasComponent<BorderDebuff>(entities[i]))
                    borderMod = 1f + em.GetComponentData<BorderDebuff>(entities[i]).AttPenalty;

                // Same tag bonus as the direct hit — per splash victim.
                int splashTagBonus = TagBonus.Compute(em, shooter, entities[i]);

                int splashDmg = CombatModifiers.CalculateFinalDamage(
                    proj.Damage, proj.DmgType, armorType, defenseValue, 1.0f, borderMod, splashTagBonus);

                splashDmg = TheWaningBorder.Sects.FeraldisSects.SunderedSiege(em, entities[i], splashDmg, proj.DmgType);
                // Parity with the direct hit (:337): ranged splash only chips
                // buildings, and incoming-damage scaling (Liquid Courage DR) must
                // apply — splash was demolishing buildings and bypassing DR.
                int fortressSplash = FortressFallSystem.ScaleHit(em, entities[i], splashDmg, proj.DmgType, out bool splashOnFortress);
                if (splashOnFortress) splashDmg = fortressSplash;   // decision 69
                else if (proj.DmgType == DamageType.Ranged && em.HasComponent<BuildingTag>(entities[i]))
                {
                    int chip = (int)(splashDmg * 0.3f);
                    splashDmg = chip < 1 ? 1 : chip;
                }
                splashDmg = TheWaningBorder.Abilities.AbilityDamageHooks.ScaleIncoming(em, entities[i], splashDmg, shooter);

                hp.Value = math.max(0, hp.Value - ShieldDamage.Absorb(em, entities[i], splashDmg));
                em.SetComponentData(entities[i], hp);

                // Match-long damage ledger — Wrath's Spite pools this and pays
                // it back (docs/Design/Sects.md).
                CombatDamageHelper.RecordDamageDealt(em, ecb, shooter, splashDmg);
                if (TheWaningBorder.Core.Diagnostics.MatchMetrics.Enabled)
                    TheWaningBorder.Core.Diagnostics.MatchMetrics.RecordDamage(em, shooter, entities[i],
                        splashDmg, "splash");
                RevealShooter(em, ecb, shooter, entities[i], splashDmg);

                // Track last damager for kill credit
                if (em.HasComponent<LastDamagedByFaction>(entities[i]))
                {
                    em.SetComponentData(entities[i], new LastDamagedByFaction { Value = proj.Faction });
                    em.SetComponentEnabled<LastDamagedByFaction>(entities[i], true);
                }
                else
                    TransientState.Set(ecb, entities[i], new LastDamagedByFaction { Value = proj.Faction });

                if (shooter != Entity.Null && em.Exists(shooter))
                {
                    if (em.HasComponent<LastAttackerEntity>(entities[i]))
                    {
                        em.SetComponentData(entities[i], new LastAttackerEntity { Value = shooter });
                        em.SetComponentEnabled<LastAttackerEntity>(entities[i], true);
                    }
                    else
                        TransientState.Set(ecb, entities[i], new LastAttackerEntity { Value = shooter });
                }
            }
        }

        /// <summary>
        /// A lobbed stone's blast (decision 118): every hostile within
        /// <paramref name="radius"/> of where it LANDED takes the stone's full
        /// hit through the direct-hit pipeline. A building is measured to the
        /// edge of its footprint, a unit to its centre, on the ground plane.
        /// There is no primary target: whoever the engine aimed at is hit only
        /// if it is still inside the blast.
        /// </summary>
        private static void ApplyGroundBlast(EntityManager em, EntityCommandBuffer ecb, in Projectile proj,
            float radius, float3 impactPos, Entity shooter, double time, Entity projectileEntity,
            NativeArray<Entity> entities, NativeArray<LocalTransform> transforms,
            NativeArray<FactionTag> factions)
        {
            bool hitsFlying = shooter != Entity.Null && em.Exists(shooter)
                && TheWaningBorder.Combat.TargetingSystem.CanHitFlying(em, shooter);
            for (int i = 0; i < entities.Length; i++)
            {
                if (!Alliances.AreHostile(proj.Faction, factions[i].Value)) continue;

                var victim = entities[i];
                float dx = math.abs(transforms[i].Position.x - impactPos.x);
                float dz = math.abs(transforms[i].Position.z - impactPos.z);
                if (em.HasComponent<BuildingSize>(victim))
                {
                    var size = em.GetComponentData<BuildingSize>(victim);
                    dx = math.max(0f, dx - size.Width * 0.5f);
                    dz = math.max(0f, dz - size.Height * 0.5f);
                }
                else if (em.HasComponent<BuildingTag>(victim) && em.HasComponent<Radius>(victim))
                {
                    float r = em.GetComponentData<Radius>(victim).Value;
                    dx = math.max(0f, math.sqrt(dx * dx + dz * dz) - r);
                    dz = 0f;
                }
                if (dx * dx + dz * dz > radius * radius) continue;

                // A blast on the ground passes under a FLYING unit unless the
                // engine can hit the air (docs/Design/Age_1_Runai.md §6.4), and
                // under a scouting balloon always: it floats well above it (§6.7).
                if (!hitsFlying && em.HasComponent<FlyingTag>(victim)) continue;
                if (em.HasComponent<ScoutBalloon>(victim)) continue;
                if (em.GetComponentData<Health>(victim).Value <= 0) continue;

                ApplyDamage(em, ecb, proj, victim, true, shooter, time, projectileEntity);
            }
        }

        /// <summary>
        /// A SHOT GIVES THE SHOOTER AWAY (docs/Design/Combat_Pacing.md, 2026-10-25):
        /// a projectile that damages a UNIT reveals whoever loosed it — a unit
        /// or a shooting building — to the victim's owner for a few seconds
        /// (FogRevealSystem.asset). Own-side hits (a frenzied shooter) and the
        /// curse as victim (it has no fog) reveal nothing.
        /// </summary>
        private static void RevealShooter(EntityManager em, EntityCommandBuffer ecb,
            Entity shooter, Entity victim, int damage)
        {
            if (damage <= 0 || shooter == Entity.Null || !em.Exists(shooter)) return;
            if (!em.HasComponent<UnitTag>(victim) || !em.HasComponent<FactionTag>(victim)) return;
            if (!em.HasComponent<FactionTag>(shooter)) return;
            var viewer = em.GetComponentData<FactionTag>(victim).Value;
            if (viewer == em.GetComponentData<FactionTag>(shooter).Value) return;
            FogRevealGrant.Mark(em, ecb, shooter, viewer, byLock: false);
        }

        /// <summary>
        /// Calculate arrow rotation pointing along velocity vector.
        /// Allows full range of pitch angles for realistic arcing.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void CalculateArrowRotation(in float3 velocity, out quaternion result)
        {
            float3 horizontalDir = math.normalize(new float3(velocity.x, 0, velocity.z));
            float horizontalSpeed = math.length(new float2(velocity.x, velocity.z));

            if (horizontalSpeed < 0.001f)
            {
                result = quaternion.LookRotation(new float3(0, 0, 1), math.up());
                return;
            }

            float pitchAngle = math.atan2(velocity.y, horizontalSpeed);
            pitchAngle = math.clamp(pitchAngle, -MaxPitchAngle, MaxPitchAngle);
            float yaw = math.atan2(horizontalDir.x, horizontalDir.z);

            quaternion yawRotation = quaternion.RotateY(yaw);
            quaternion pitchRotation = quaternion.RotateX(-pitchAngle);
            result = math.mul(yawRotation, pitchRotation);
        }
    }
}