// GodsplinterCombatSystem.cs
// How a Godsplinter fights (docs/Design/Curse_And_Shardroot.md § "The Godsplinter").
//
// It is there for buildings. From afar it gathers a ball of light on its back and lobs it
// (Bombard); from near it drives its horn into the wall and then lets its whole weight
// down on it (Ram). One at a time, and it stands still for both. It goes up to the building
// it is after unless it has been told to hold its place.
//
// Beside that, on a clock of their own and while it walks too, the five prisms on its
// back shoot the Veilstinger's darts at five different targets, soldiers before buildings.
//
// And once, at the end: wounded, with a building near enough, it throws its wings open and
// flies into it (Fly). Whoever is in its way is struck and thrown aside. It does not survive it.
//
// Every number is on the SOs. What stands here is when in each motion something leaves
// or lands: the motions are made that way (tools/blender/curse/motion.py), and the view
// plays them by the same clock.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Data.Border;
using TheWaningBorder.Entities;
using TheWaningBorder.Navigation;
using TheWaningBorder.World.Terrain;
using static TheWaningBorder.Core.MathUtil;

namespace TheWaningBorder.Border
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(TargetingSystem))]
    public partial struct GodsplinterCombatSystem : ISystem
    {
        // Seconds into each motion, and where on the body the light leaves (right, up, ahead).
        public const float BombardLeaves = 1.55f, BombardSeconds = 3.0f;
        public const float RamHorn = 0.86f, RamWeight = 1.40f, RamSeconds = 2.4f;
        public const float DartFirst = 0.70f, DartNext = 0.12f, VolleySeconds = 2.1f;
        /// <summary>So long it hangs in the air before it goes.</summary>
        public const float FlightLeaves = 1.10f;
        private static readonly float3 Cannon = new(0f, 5.3f, -0.1f);
        private const float BallArc = 0.52f, DartArc = 0.26f;

        /// <summary>Radians a second: it is slow to turn, and it does not strike at what it does not face.</summary>
        private const float TurnSpeed = 1.1f;
        /// <summary>How far short of its reach it stops, so that it is sure to be in reach.</summary>
        private const float ComeNearer = 0.85f;

        /// <summary>In the air it swings round quicker, radians a second.</summary>
        private const float FlightTurn = 3.2f;
        /// <summary>So far ahead of its middle (m) it meets what it flies at.</summary>
        private const float Nose = 2f;
        /// <summary>More than that up or down on one metre is a cliff: it goes close over the ground, not over that.</summary>
        private const float Cliff = 1.5f;

        private EntityQuery _enemies;

        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<GodsplinterState>();
            state.RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
            _enemies = state.GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<Health>() },
                Any = new[] { ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<BuildingTag>() },
                None = new[]
                {
                    ComponentType.ReadOnly<NodeUntargetable>(), ComponentType.ReadOnly<NodeNoAutoAcquire>(),
                    ComponentType.ReadOnly<SectVeiled>(), ComponentType.ReadOnly<CurseSpared>(),
                },
            });
        }

        /// <summary>Everybody who could be shot at, copied on first need and once a tick.</summary>
        private struct Others
        {
            public bool Taken;
            public NativeArray<Entity> E;
            public NativeArray<LocalTransform> At;
            public NativeArray<FactionTag> Side;

            public void Take(EntityQuery q)
            {
                if (Taken) return;
                E = q.ToEntityArray(Allocator.Temp);
                At = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
                Side = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
                Taken = true;
            }
        }

        public void OnUpdate(ref SystemState state)
        {
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>()
                .CreateCommandBuffer(state.WorldUnmanaged);
            float dt = SystemAPI.Time.DeltaTime;
            double now = SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime);
            var em = state.EntityManager;
            var s = BorderSettings.Get();
            var others = new Others();

            foreach (var (transform, target, godState, faction, health, entity) in SystemAPI
                .Query<RefRO<LocalTransform>, RefRW<Target>, RefRW<GodsplinterState>, RefRO<FactionTag>, RefRO<Health>>()
                .WithAll<BorderUnitTag>()
                // A corpse does not fire. The marker lands via an EndSimulation ECB,
                // so the health read covers the frame it dies as well.
                .WithNone<DeathAnimationState>()
                .WithEntityAccess())
            {
                if (health.ValueRO.Value <= 0) continue;
                ref var tgt = ref target.ValueRW;
                ref var gs = ref godState.ValueRW;
                float3 pos = transform.ValueRO.Position;
                Faction side = faction.ValueRO.Value;

                if (gs.BombardTimer > 0f) gs.BombardTimer -= dt;
                if (gs.RamTimer > 0f) gs.RamTimer -= dt;
                if (gs.VolleyTimer > 0f) gs.VolleyTimer -= dt;
                if (tgt.Value != Entity.Null && !Standing(em, tgt.Value)) tgt.Value = Entity.Null;
                bool holds = TransientState.Active<HoldPositionTag>(em, entity);

                if (gs.Act != GodsplinterAct.Fly && !holds && health.ValueRO.Value <= health.ValueRO.Max * s.godsplinterFlightBelow
                    && TakeWing(em, ref gs, ref others, entity, pos, side, tgt.Value, s.godsplinterFlightRange))
                    Hold(em, entity, FlightLeaves + (s.godsplinterFlightRange + Nose) / math.max(1f, s.godsplinterFlightSpeed) + 1f);
                if (gs.Act == GodsplinterAct.Fly)
                {
                    Fly(em, ref ecb, ref gs, ref others, s, entity, pos, side, dt, now);
                    continue;
                }

                Volley(em, ref ecb, ref gs, ref others, entity, pos, side, transform.ValueRO.Rotation, dt, (float)now);

                if (gs.Act != GodsplinterAct.None)
                {
                    Go(em, ref ecb, ref gs, entity, pos, side, dt, now);
                    continue;
                }
                if (tgt.Value == Entity.Null) continue;

                bool building = em.HasComponent<BuildingTag>(tgt.Value);
                // Busy with a soldier, it still has the big attacks for a building in reach.
                Entity wall = building ? tgt.Value
                    : gs.BombardTimer <= 0f || gs.RamTimer <= 0f ? NearestBuilding(em, ref others, pos, side, gs.BombardRange) : Entity.Null;
                if (wall != Entity.Null && Begin(em, ref gs, entity, pos, wall, dt))
                {
                    Hold(em, entity, gs.Act == GodsplinterAct.Ram ? RamSeconds : BombardSeconds);
                    continue;
                }

                // Up to the wall; of a soldier only as near as the prisms need (Choose), nearer if they stand higher.
                var body = TargetGeometry.Extent(em, tgt.Value);
                float d = body.SurfaceDistXZ(pos);
                float reach = building ? gs.RamRange : gs.VolleyRange * HeightAdvantage.Multiplier(pos.y, body.Center.y);
                if (d <= reach || holds)
                {
                    if (em.HasComponent<DesiredDestination>(entity) && !holds)
                        ecb.SetComponent(entity, new DesiredDestination { Has = 0 });
                    TargetGeometry.Face(em, entity, body.Center, dt, TurnSpeed);
                }
                else
                {
                    var there = new DesiredDestination { Position = body.ApproachPoint(pos, reach * ComeNearer), Has = 1 };
                    if (em.HasComponent<DesiredDestination>(entity)) ecb.SetComponent(entity, there);
                    else ecb.AddComponent(entity, there);
                }
            }
        }

        private static bool Standing(EntityManager em, Entity e)
            => e != Entity.Null && em.Exists(e) && em.HasComponent<Health>(e) && em.GetComponentData<Health>(e).Value > 0;

        /// <summary>It does not take a step for so long; where it was going is not forgotten.</summary>
        private static void Hold(EntityManager em, Entity e, float seconds)
            => TransientState.Set(em, e, new Fortified { ArmorBonus = 0f, TimeRemaining = seconds });

        // ── The two big attacks ──

        /// <summary>Starts whichever of the two reaches the building and is ready, once it faces it.</summary>
        private static bool Begin(EntityManager em, ref GodsplinterState gs, Entity self, float3 pos, Entity wall, float dt)
        {
            var body = TargetGeometry.Extent(em, wall);
            float d = body.SurfaceDistXZ(pos);
            var act = d <= gs.RamRange ? GodsplinterAct.Ram : GodsplinterAct.Bombard;
            if (act == GodsplinterAct.Ram ? gs.RamTimer > 0f
                : gs.BombardTimer > 0f || d > gs.BombardRange * HeightAdvantage.Multiplier(pos.y, body.Center.y)) return false;
            float3 at = body.ApproachPoint(pos, 0f);
            float3 way = math.normalizesafe(new float3(at.x - pos.x, 0f, at.z - pos.z)), ahead = math.forward(em.GetComponentData<LocalTransform>(self).Rotation);
            if (math.dot(way, ahead) < 0.9f && math.lengthsq(way) > 0.5f)
            {
                // Standing still already, it turns first; on its way there it turns by walking.
                if (!em.HasComponent<DesiredDestination>(self) || em.GetComponentData<DesiredDestination>(self).Has == 0)
                    TargetGeometry.Face(em, self, at, dt, TurnSpeed);
                return false;
            }
            gs.Act = act;
            gs.ActTime = 0f;
            gs.ActDone = 0;
            gs.ActTarget = wall;
            gs.ActAt = at;
            if (act == GodsplinterAct.Ram) gs.RamTimer = gs.RamCooldown;
            else gs.BombardTimer = gs.BombardCooldown;
            return true;
        }

        private static void Go(EntityManager em, ref EntityCommandBuffer ecb, ref GodsplinterState gs, Entity self, float3 pos,
            Faction side, float dt, double now)
        {
            gs.ActTime += dt;
            TargetGeometry.Face(em, self, gs.ActAt, dt, TurnSpeed);
            if (gs.Act == GodsplinterAct.Bombard)
            {
                if (gs.ActDone == 0 && gs.ActTime >= BombardLeaves)
                {
                    gs.ActDone = 1;
                    Lob(em, ref ecb, in gs, self, pos, side, (float)now);
                }
                if (gs.ActTime >= BombardSeconds) gs.Act = GodsplinterAct.None;
                return;
            }
            if (gs.ActDone == 0 && gs.ActTime >= RamHorn) { gs.ActDone = 1; Blow(em, ref ecb, in gs, self, pos, now); }
            if (gs.ActDone == 1 && gs.ActTime >= RamWeight) { gs.ActDone = 2; Blow(em, ref ecb, in gs, self, pos, now); }
            if (gs.ActTime >= RamSeconds) gs.Act = GodsplinterAct.None;
        }

        /// <summary>The ball of light: a lobbed stone (ProjectileSystem, decision 118). It comes down
        /// where the building's near side was when it left, whoever stands there by then.</summary>
        private static void Lob(EntityManager em, ref EntityCommandBuffer ecb, in GodsplinterState gs, Entity self, float3 pos,
            Faction side, float time)
        {
            float3 from = VeilstingerShot.Muzzle(pos, gs.ActAt, Cannon), to = gs.ActAt;
            float3 way = math.normalizesafe(to - from, new float3(0f, 0f, 1f));
            var kind = em.HasComponent<DamageTypeData>(self) ? em.GetComponentData<DamageTypeData>(self).Value : DamageType.Siege;
            var ball = ecb.CreateEntity();
            ecb.AddComponent(ball, new LocalTransform { Position = from, Rotation = quaternion.LookRotationSafe(way, math.up()), Scale = 1f });
            ecb.AddComponent(ball, new ArrowProjectile { Velocity = way, Gravity = 0f, Shooter = self, IsParabolic = true });
            ecb.AddComponent(ball, new Projectile
            {
                Start = from,
                End = to,
                StartTime = time,
                FlightTime = math.max(0.5f, DistXZ(from, to) / math.max(1f, gs.ShellSpeed)),
                Damage = em.GetComponentData<Damage>(self).Value,
                Target = gs.ActTarget,
                Faction = side,
                DmgType = kind,
                KeepStartHeight = 1,
            });
            ecb.AddComponent(ball, new AOEProjectile { Radius = gs.BlastRadius });
            ecb.AddComponent(ball, new HighArcProjectile { ArcFraction = BallArc });
            ecb.AddComponent<GodsplinterProjectileTag>(ball);
        }

        /// <summary>One blow of the ram.</summary>
        private static void Blow(EntityManager em, ref EntityCommandBuffer ecb, in GodsplinterState gs, Entity self, float3 pos, double now)
        {
            if (!Standing(em, gs.ActTarget) || TargetGeometry.SurfaceDistXZ(em, pos, gs.ActTarget) > gs.RamRange + 1f) return;
            Strike(em, ref ecb, self, gs.ActTarget, em.GetComponentData<Damage>(self).Value, now);
        }

        /// <summary>It hits a building with its own body, through the same doors as any siege hit.</summary>
        private static void Strike(EntityManager em, ref EntityCommandBuffer ecb, Entity self, Entity wall, int strength, double now)
        {
            if (TransientState.Active<Invulnerable>(em, wall)) return;
            var kind = em.HasComponent<DamageTypeData>(self) ? em.GetComponentData<DamageTypeData>(self).Value : DamageType.Siege;
            var armour = em.HasComponent<ArmorTypeData>(wall) ? em.GetComponentData<ArmorTypeData>(wall).Value : ArmorType.Structure;
            float more = em.HasComponent<BorderDebuff>(wall) ? 1f + em.GetComponentData<BorderDebuff>(wall).AttPenalty : 1f;
            int damage = CombatModifiers.CalculateFinalDamage(strength, kind, armour,
                CombatDamageHelper.BaseDefense(em, wall, kind), 1f, more, TagBonus.Compute(em, self, wall));
            damage = CombatDamageHelper.ScaleVsBuilding(em, self, wall, damage, kind);
            damage = TheWaningBorder.Abilities.AbilityDamageHooks.ScaleIncoming(em, wall, damage, self);

            var hp = em.GetComponentData<Health>(wall);
            hp.Value = math.max(0, hp.Value - ShieldDamage.Absorb(em, wall, damage));
            em.SetComponentData(wall, hp);
            CombatDamageHelper.TrackLastDamager(em, ecb, self, wall, now);
            CombatDamageHelper.RecordDamageDealt(em, ecb, self, damage);
            if (TheWaningBorder.Core.Diagnostics.MatchMetrics.Enabled)
                TheWaningBorder.Core.Diagnostics.MatchMetrics.RecordDamage(em, self, wall, damage, kind.ToString());
        }

        private Entity NearestBuilding(EntityManager em, ref Others others, float3 pos, Faction side, float range)
        {
            others.Take(_enemies);
            Entity best = Entity.Null;
            float bestD = range;
            for (int i = 0; i < others.E.Length; i++)
            {
                if (!Alliances.AreHostile(side, others.Side[i].Value) || !em.HasComponent<BuildingTag>(others.E[i])) continue;
                float d = TargetGeometry.SurfaceDistXZ(em, pos, others.At[i].Position, others.E[i]);
                if (!StableOrder.Nearer(em, d, others.E[i], bestD, best) || !Standing(em, others.E[i])) continue;
                best = others.E[i];
                bestD = d;
            }
            return best;
        }

        // ── Its one flight ──

        /// <summary>It throws its wings open at a building, if there is one near enough: whatever else it was at is over.</summary>
        private bool TakeWing(EntityManager em, ref GodsplinterState gs, ref Others others, Entity self, float3 pos, Faction side,
            Entity after, float range)
        {
            if (range <= 0f || em.HasComponent<CurseRising>(self) && em.GetComponentData<CurseRising>(self).Left > 0f) return false;
            if (!AimFlight(em, ref gs, ref others, pos, side, after, range)) return false;
            gs.Act = GodsplinterAct.Fly;
            gs.ActTime = 0f;
            gs.ActDone = 0;
            gs.FlyGone = 0f;
            gs.Volleying = 0;
            return true;
        }

        /// <summary>At the building it is after, or at the nearest if that one is too far.</summary>
        private bool AimFlight(EntityManager em, ref GodsplinterState gs, ref Others others, float3 pos, Faction side, Entity after, float range)
        {
            var wall = Standing(em, after) && em.HasComponent<BuildingTag>(after) && TargetGeometry.SurfaceDistXZ(em, pos, after) <= range
                ? after : NearestBuilding(em, ref others, pos, side, range);
            if (wall == Entity.Null || TransientState.Active<Invulnerable>(em, wall)) return false;
            float3 at = TargetGeometry.Extent(em, wall).ApproachPoint(pos, 0f);
            if (!Level(pos, at)) return false;
            gs.ActTarget = wall;
            gs.ActAt = at;
            return true;
        }

        /// <summary>No cliff on the way there.</summary>
        private static bool Level(float3 from, float3 to)
        {
            float far = DistXZ(from, to), last = TerrainUtility.GetHeight(from.x, from.z);
            for (float d = 1f; d < far; d += 1f)
            {
                float3 p = math.lerp(from, to, d / far);
                float high = TerrainUtility.GetHeight(p.x, p.z);
                if (math.abs(high - last) > Cliff) return false;
                last = high;
            }
            return true;
        }

        /// <summary>It hangs in the air, its horn on the building. Then it goes, straight on, and breaks on the first
        /// building of its enemies' that it meets; whoever its front passes is struck and thrown aside. Where nothing
        /// stands in its way any more it goes into the ground.</summary>
        private void Fly(EntityManager em, ref EntityCommandBuffer ecb, ref GodsplinterState gs, ref Others others, BorderSettingsSO s,
            Entity self, float3 pos, Faction side, float dt, double now)
        {
            gs.ActTime += dt;
            if (gs.ActDone == 0)
            {
                if (!Standing(em, gs.ActTarget) && !AimFlight(em, ref gs, ref others, pos, side, Entity.Null, s.godsplinterFlightRange))
                {
                    // Nothing left to fly at: down again.
                    gs.Act = GodsplinterAct.None;
                    TransientState.Clear<Fortified>(em, self);
                    return;
                }
                TargetGeometry.Face(em, self, gs.ActAt, dt, FlightTurn);
                if (gs.ActTime < FlightLeaves) return;
                gs.ActDone = 1;
                gs.FlyWay = math.normalizesafe(gs.ActAt.xz - pos.xz, math.forward(em.GetComponentData<LocalTransform>(self).Rotation).xz);
            }

            others.Take(_enemies);
            float2 way = gs.FlyWay;
            float step = math.max(1f, s.godsplinterFlightSpeed) * dt, front = gs.FlyGone > 0f ? Nose : 0f;
            float3 next = pos + new float3(way.x, 0f, way.y) * step;
            next.y = TerrainUtility.GetHeight(next.x, next.z);

            Entity wall = Entity.Null;
            float nearest = Nose;
            for (int i = 0; i < others.E.Length; i++)
            {
                var e = others.E[i];
                if (!Alliances.AreHostile(side, others.Side[i].Value) || !Standing(em, e)) continue;
                float3 at = others.At[i].Position;
                if (em.HasComponent<BuildingTag>(e))
                {
                    float d = TargetGeometry.SurfaceDistXZ(em, next, at, e);
                    if (!StableOrder.Nearer(em, d, e, nearest, wall)) continue;
                    nearest = d;
                    wall = e;
                    continue;
                }
                float2 off = at.xz - pos.xz;
                float along = math.dot(off, way), across = math.dot(off, new float2(-way.y, way.x));
                if (along > front && along <= Nose + step && math.abs(across) <= s.godsplinterFlightWidth)
                    Throw(em, ref ecb, s, self, e, at, side, way, across >= 0f ? 1f : -1f);
            }

            var xf = em.GetComponentData<LocalTransform>(self);
            xf.Position = next;
            xf.Rotation = quaternion.LookRotationSafe(new float3(way.x, 0f, way.y), math.up());
            em.SetComponentData(self, xf);
            gs.FlyGone += step;
            if (wall != Entity.Null) Strike(em, ref ecb, self, wall, s.godsplinterFlightDamage, now);
            else if (gs.FlyGone < s.godsplinterFlightRange + Nose) return;
            var hp = em.GetComponentData<Health>(self);
            hp.Value = 0;
            em.SetComponentData(self, hp);
        }

        /// <summary>One who stood in its way.</summary>
        private static void Throw(EntityManager em, ref EntityCommandBuffer ecb, BorderSettingsSO s, Entity self, Entity who, float3 at,
            Faction side, float2 way, float to)
        {
            // What flies is not on the ground, and who stands on a wall not in its way.
            if (em.HasComponent<FlyingTag>(who) || CombatDamageHelper.OnWallTop(em, who)) return;
            int dealt = SpellDamage.Apply(em, who, s.godsplinterFlightUnitDamage, DamageType.Melee, side);
            CombatDamageHelper.RecordDamageDealt(em, ecb, self, dealt);
            if (dealt > 0 && TheWaningBorder.Core.Diagnostics.MatchMetrics.Enabled)
                TheWaningBorder.Core.Diagnostics.MatchMetrics.RecordDamage(em, self, who, dealt, nameof(DamageType.Melee));
            if (!Standing(em, who) || TransientState.Active<DeathAnimationState>(em, who)) return;
            // These take it where they stand, and nobody is thrown twice.
            if (em.HasComponent<Launched>(who) || em.HasComponent<EmplacedEngineTag>(who) || em.HasComponent<AscendedHero>(who)) return;

            float stun = math.max(0.1f, s.godsplinterFlightStun);
            ecb.AddComponent(who, new Launched
            {
                // As high as one gets who is in the air for that long.
                Duration = stun, Height = math.min(3f, 1.226f * stun * stun),
                From = at, To = Lands(at, math.normalize(new float2(-way.y, way.x) * to + way * 0.5f), s.godsplinterFlightThrow),
                Source = side, DamageKind = DamageType.Melee,
            });
            // Drop whatever it was doing: it is in the air.
            if (em.HasComponent<DesiredDestination>(who))
            {
                var going = em.GetComponentData<DesiredDestination>(who);
                going.Has = 0;
                em.SetComponentData(who, going);
            }
            if (em.HasComponent<Target>(who)) em.SetComponentData(who, new Target { Value = Entity.Null });
        }

        /// <summary>As far that way as the ground is open: nobody is thrown over a wall or down a cliff.</summary>
        private static float3 Lands(float3 from, float2 way, float far)
        {
            const int tries = 4;
            float3 at = from;
            for (int i = 1; i <= tries; i++)
            {
                float2 p = from.xz + way * (far * i / tries);
                if (!NavGridQuery.IsWalkableAt(p.x, p.y, out _, out _)) break;
                at = new float3(p.x, from.y, p.y);
            }
            return at;
        }

        // ── The five prisms ──

        /// <summary>Where each prism is when its dart leaves (right, up, ahead).</summary>
        private static float3 Prism(int i) => i switch
        {
            0 => new float3(-1.44f, 4.90f, 1.57f),
            1 => new float3(2.30f, 4.35f, 2.10f),
            2 => new float3(-1.35f, 5.05f, -0.88f),
            3 => new float3(0.95f, 5.20f, 0.50f),
            _ => new float3(-0.14f, 4.83f, -2.20f),
        };

        private void Volley(EntityManager em, ref EntityCommandBuffer ecb, ref GodsplinterState gs, ref Others others,
            Entity self, float3 pos, Faction side, quaternion facing, float dt, float time)
        {
            int darts = math.min((int)gs.VolleyTargets, GodsplinterState.Prisms);
            if (darts <= 0) return;
            if (gs.Volleying == 0)
            {
                if (gs.VolleyTimer > 0f || !Choose(em, ref gs, ref others, pos, side, darts)) return;
                gs.Volleying = 1;
                gs.VolleyTime = 0f;
                gs.VolleyDone = 0;
                gs.VolleyTimer = gs.VolleyCooldown;
            }
            gs.VolleyTime += dt;
            while (gs.VolleyDone < darts && gs.VolleyTime >= DartFirst + DartNext * gs.VolleyDone)
            {
                int i = gs.VolleyDone++;
                var at = gs[i];
                if (!Standing(em, at)) at = Another(em, in gs, darts);
                if (at == Entity.Null) continue;
                float3 there = em.GetComponentData<LocalTransform>(at).Position;
                int damage = math.max(1, (int)math.round(gs.DartDamage * HeightAdvantage.Multiplier(pos.y, there.y)));
                var dart = VeilstingerShot.Fire(em, ref ecb, pos + math.rotate(facing, Prism(i)), at, self, side, damage,
                    gs.DartType, gs.DartSpeed, DartArc, time);
                ecb.AddComponent(dart, new ShotBonus { Of = gs.DartBonus, Times = 1f });
            }
            if (gs.VolleyTime >= VolleySeconds) gs.Volleying = 0;
        }

        /// <summary>A target for each prism: as many different ones as there are, soldiers first and
        /// the nearest first; where there are fewer, they go round again.</summary>
        private bool Choose(EntityManager em, ref GodsplinterState gs, ref Others others, float3 pos, Faction side, int darts)
        {
            others.Take(_enemies);
            int found = 0;
            for (int pass = 0; pass < 2 && found < darts; pass++)
            {
                bool buildings = pass == 1;
                while (found < darts)
                {
                    int best = -1;
                    float bestD = float.MaxValue;
                    for (int i = 0; i < others.E.Length; i++)
                    {
                        if (!Alliances.AreHostile(side, others.Side[i].Value)) continue;
                        float3 p = others.At[i].Position;
                        // Nobody's edge is nearer than its middle less half a Fortress.
                        if (math.abs(p.x - pos.x) > gs.VolleyRange * 1.2f + 16f || math.abs(p.z - pos.z) > gs.VolleyRange * 1.2f + 16f) continue;
                        var e = others.E[i];
                        if (em.HasComponent<BuildingTag>(e) != buildings) continue;
                        float d = TargetGeometry.SurfaceDistXZ(em, pos, p, e);
                        if (!StableOrder.Nearer(em, d, e, bestD, best < 0 ? Entity.Null : others.E[best])
                            || d > gs.VolleyRange * HeightAdvantage.Multiplier(pos.y, p.y)) continue;
                        if (!Standing(em, e) || CombatDamageHelper.WallRuleBlocks(em, e, gs.DartType)) continue;
                        bool taken = false;
                        for (int k = 0; k < found && !taken; k++) taken = gs[k] == e;
                        if (taken) continue;
                        best = i;
                        bestD = d;
                    }
                    if (best < 0) break;
                    gs[found++] = others.E[best];
                }
            }
            if (found == 0) return false;
            for (int i = found; i < darts; i++) gs[i] = gs[i - found];
            return true;
        }

        private static Entity Another(EntityManager em, in GodsplinterState gs, int darts)
        {
            for (int i = 0; i < darts; i++) if (Standing(em, gs[i])) return gs[i];
            return Entity.Null;
        }
    }
}
