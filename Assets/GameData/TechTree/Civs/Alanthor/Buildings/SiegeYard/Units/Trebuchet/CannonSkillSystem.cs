// CannonSkillSystem.cs
// The Cannon's two skills (docs/Design/Age_1_Alanthor.md § The Cannon's skills,
// 2026-12-28). It uses both by itself, unless its owner has switched one off
// (UnitSkillSwitches).
//
//   Shrapnel    a cone of splinters into a formation that has come close: every
//               enemy unit in it is hurt at once. Buildings are not.
//   Rapid Fire  a warning everybody sees, then several ordinary balls one right
//               after the other in place of its next shot. The light gathers while
//               it reloads, and holds back no shot that is ready; it goes on while
//               the Cannon moves or aims at somebody else (decision 159). It goes
//               out when nobody has been in reach for rapidKeeps, and is not spent
//               unless a round has left.
//
// Its rounds take the place of the ordinary shot (RangedCombatSystem.Fire asks
// Holds) and go by the same cone before its muzzle.
//
// Deterministic: fixed sim step, casters in StableOrder; of two cones that catch
// as many, the one aimed at the lower network number.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Abilities
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(RangedCombatSystem))]
    public partial class CannonSkillSystem : SystemBase
    {
        static CannonSkillSystemConfig _cfg;
        public static CannonSkillSystemConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<CannonSkillSystemConfig>());

        /// <summary>The researches that grant them.</summary>
        public const string ShrapnelTech = "CannonShrapnel", RapidFireTech = "CannonRapidFire";

        public static bool Has(Faction faction, string tech)
            => FactionResearchState.Instance != null && FactionResearchState.Instance.HasResearched(faction, tech);

        private EntityQuery _cannons, _victims;
        private SimCadence.Periodic _look;

        protected override void OnCreate()
        {
            _cannons = GetEntityQuery(ComponentType.ReadWrite<CannonSkills>(), ComponentType.ReadWrite<ArcherState>(),
                ComponentType.ReadOnly<FiringCone>(), ComponentType.ReadOnly<Target>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<Health>(), ComponentType.ReadWrite<LocalTransform>(),
                ComponentType.Exclude<DeathAnimationState>());
            _victims = GetEntityQuery(ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<Health>(),
                ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.Exclude<DeathAnimationState>());
            RequireForUpdate(_cannons);
            RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        /// <summary>Does <paramref name="shooter"/> keep back its ordinary shot? Only for the rounds that take its place.</summary>
        public static bool Holds(EntityManager em, Entity shooter)
            => em.HasComponent<CannonSkills>(shooter) && em.GetComponentData<CannonSkills>(shooter).Rounds > 0;

        /// <summary>The light begins so much earlier, seconds, than it takes: it has gathered when the reload is over.</summary>
        private const float Early = 0.1f;

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            var cfg = Cfg;
            if (cfg == null) return;
            CompleteDependency();
            var em = EntityManager;
            bool look = _look.Due(dt, cfg.lookEvery);
            var ecb = SystemAPI.GetSingleton<EndSimulationEntityCommandBufferSystem.Singleton>().CreateCommandBuffer(World.Unmanaged);
            float time = (float)SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime);

            using var cannons = _cannons.ToEntityListAsync(Allocator.TempJob, out var listed);
            listed.Complete();
            StableOrder.Sort(em, cannons);
            for (int i = 0; i < cannons.Length; i++)
            {
                var e = cannons[i];
                var s = em.GetComponentData<CannonSkills>(e);
                s.ShrapnelLeft = math.max(0f, s.ShrapnelLeft - dt);
                s.RapidLeft = math.max(0f, s.RapidLeft - dt);

                // Disarmed or thrown into the air it does nothing: what has gathered waits.
                if (em.GetComponentData<Health>(e).Value > 0 && !TransientState.Active<TempDisarm>(em, e) && !em.HasComponent<Entities.Launched>(e))
                {
                    var owner = em.GetComponentData<FactionTag>(e).Value;
                    if (look && s.ShrapnelLeft <= 0f && Has(owner, ShrapnelTech) && UnitSkills.IsOn(em, e, UnitSkillId.Shrapnel)) Shrapnel(em, cfg, e, ref s);
                    RapidFire(em, ref ecb, cfg, e, ref s, Has(owner, RapidFireTech) && UnitSkills.IsOn(em, e, UnitSkillId.RapidFire), dt, time);
                }
                em.SetComponentData(e, s);
            }
        }

        private static void RapidFire(EntityManager em, ref EntityCommandBuffer ecb, CannonSkillSystemConfig cfg, Entity e,
            ref CannonSkills s, bool on, float dt, float time)
        {
            bool unspent = s.RapidLeft <= 0f;
            if (!s.Busy && !(on && unspent)) return;
            var archer = em.GetComponentData<ArcherState>(e);
            bool reach = InReach(em, e, in archer, out var target, out float3 at);
            if (!s.Busy)
            {
                if (!reach || archer.CooldownTimer <= 0f || archer.CooldownTimer > cfg.rapidWarning + Early) return;
                s.Warning = cfg.rapidWarning;
                s.Alone = 0f;
                return;
            }

            s.Alone = reach ? 0f : s.Alone + dt;
            if (s.Alone > cfg.rapidKeeps || (unspent && !on))
            {
                s.Warning = 0f;
                s.Rounds = 0;
                return;
            }
            if (s.Warning > 0f)
            {
                s.Warning = math.max(0f, s.Warning - dt);
                if (s.Warning > 0f) return;
                s.Rounds = (byte)cfg.rapidRounds;
                s.NextIn = 0f;
            }
            // The first round is its next shot, and waits for the reload like any other.
            s.NextIn = math.max(0f, s.NextIn - dt);
            if ((unspent ? archer.CooldownTimer : s.NextIn) > 0f || !reach) return;
            var xf = em.GetComponentData<LocalTransform>(e);
            if (!em.GetComponentData<FiringCone>(e).Holds(xf.Rotation, xf.Position, at)) return;

            RangedCombatSystem.SpawnEngineRound(em, ref ecb, e, target, time, SkillShot.Rapid);
            if (unspent) s.RapidLeft = cfg.rapidCooldown;
            s.RapidShots++;
            s.Rounds--;
            s.NextIn = cfg.rapidInterval;
            // It reloads from its last round on.
            archer.CooldownTimer = em.HasComponent<AttackCooldown>(e) ? em.GetComponentData<AttackCooldown>(e).Cooldown : cfg.rapidInterval;
            archer.AimTimer = 0f;
            em.SetComponentData(e, archer);
        }

        /// <summary>Whom it aims at lives, is hostile and stands where a ball reaches: and the point it would fly at.</summary>
        private static bool InReach(EntityManager em, Entity e, in ArcherState archer, out Entity t, out float3 at)
        {
            at = default;
            t = em.GetComponentData<Target>(e).Value;
            if (t == Entity.Null || !em.Exists(t) || !em.HasComponent<LocalTransform>(t) || !em.HasComponent<Health>(t)
                || em.GetComponentData<Health>(t).Value <= 0 || !em.HasComponent<FactionTag>(t)
                || !Alliances.AreHostile(em.GetComponentData<FactionTag>(e).Value, em.GetComponentData<FactionTag>(t).Value)) return false;
            float3 from = em.GetComponentData<LocalTransform>(e).Position;
            var extent = TargetGeometry.Extent(em, t);
            at = extent.IsBox ? extent.ApproachPoint(from, 0f) : extent.Center;
            float d = extent.SurfaceDistXZ(from);
            return d >= archer.MinRange && d <= archer.MaxRange * HeightAdvantage.Multiplier(from.y, extent.Center.y);
        }

        private void Shrapnel(EntityManager em, CannonSkillSystemConfig cfg, Entity e, ref CannonSkills s)
        {
            var xf = em.GetComponentData<LocalTransform>(e);
            var faction = em.GetComponentData<FactionTag>(e).Value;
            float2 ahead = math.normalizesafe(math.mul(xf.Rotation, math.forward()).xz, new float2(0f, 1f));

            // Who is close enough at all.
            using var near = new NativeList<Entity>(32, Allocator.Temp);
            using (var all = _victims.ToEntityArray(Allocator.Temp))
            using (var facs = _victims.ToComponentDataArray<FactionTag>(Allocator.Temp))
            using (var xfs = _victims.ToComponentDataArray<LocalTransform>(Allocator.Temp))
            using (var hps = _victims.ToComponentDataArray<Health>(Allocator.Temp))
                for (int i = 0; i < all.Length; i++)
                    if (hps[i].Value > 0 && math.distancesq(xfs[i].Position.xz, xf.Position.xz) <= cfg.shrapnelRange * cfg.shrapnelRange
                        && Alliances.AreHostile(faction, facs[i].Value)) near.Add(all[i]);
            if (near.Length < cfg.shrapnelUnits) return;
            StableOrder.Sort(em, near);

            using var way = new NativeArray<float2>(near.Length, Allocator.Temp);
            using var far = new NativeArray<float>(near.Length, Allocator.Temp);
            var ways = way;
            var fars = far;
            for (int i = 0; i < near.Length; i++)
            {
                float2 to = em.GetComponentData<LocalTransform>(near[i]).Position.xz - xf.Position.xz;
                fars[i] = math.length(to);
                ways[i] = math.normalizesafe(to, ahead);
            }
            float side = math.cos(math.radians(cfg.shrapnelHalfAngle)), turn = math.cos(math.radians(cfg.shrapnelTurn));
            int best = -1, most = 0;
            for (int i = 0; i < near.Length; i++)
            {
                if (math.dot(ways[i], ahead) < turn) continue;
                int n = 0;
                for (int k = 0; k < near.Length; k++) if (math.dot(ways[k], ways[i]) >= side) n++;
                if (n > most) { most = n; best = i; }
            }
            if (most < cfg.shrapnelUnits) return;

            float2 aim = ways[best];
            for (int k = 0; k < near.Length; k++)
            {
                if (math.dot(ways[k], aim) < side) continue;
                float share = math.lerp(1f, cfg.shrapnelFarShare, math.saturate(fars[k] / cfg.shrapnelRange));
                SpellDamage.Apply(em, near[k], (int)math.round(cfg.shrapnelDamage * share), DamageType.Ranged, faction);
            }
            s.ShrapnelLeft = cfg.shrapnelCooldown;
            s.ShrapnelShots++;
            s.ShrapnelWay = new float3(aim.x, 0f, aim.y);
            xf.Rotation = quaternion.LookRotationSafe(s.ShrapnelWay, math.up());
            em.SetComponentData(e, xf);
        }
    }
}
