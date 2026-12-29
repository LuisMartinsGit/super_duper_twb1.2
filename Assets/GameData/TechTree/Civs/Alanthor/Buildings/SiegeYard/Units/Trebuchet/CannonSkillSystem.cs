// CannonSkillSystem.cs
// The Cannon's two skills (docs/Design/Age_1_Alanthor.md § The Cannon's skills,
// 2026-12-28). It uses both by itself, once it has set up, unless its owner has
// switched one off (UnitSkillSwitches).
//
//   Shrapnel    a cone of splinters into a formation that has come close: every
//               enemy unit in it is hurt at once. Buildings are not.
//   Rapid Fire  a warning everybody sees, then several ordinary balls one right
//               after the other. A Cannon that packs up or has nobody left to
//               shoot at during the warning gives it up, and has not spent it.
//
// The ordinary shot waits meanwhile (RangedCombatSystem.Fire asks Holds).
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
                ComponentType.ReadOnly<TrebuchetState>(), ComponentType.ReadOnly<Target>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<Health>(), ComponentType.ReadWrite<LocalTransform>(),
                ComponentType.Exclude<DeathAnimationState>());
            _victims = GetEntityQuery(ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<Health>(),
                ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.Exclude<DeathAnimationState>());
            RequireForUpdate(_cannons);
            RequireForUpdate<EndSimulationEntityCommandBufferSystem.Singleton>();
        }

        /// <summary>Does <paramref name="shooter"/> keep back its ordinary shot?</summary>
        public static bool Holds(EntityManager em, Entity shooter)
            => em.HasComponent<CannonSkills>(shooter) && em.GetComponentData<CannonSkills>(shooter).Busy;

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

                bool stands = em.GetComponentData<Health>(e).Value > 0 && em.GetComponentData<TrebuchetState>(e).Deployed != 0
                    && !TransientState.Active<TempDisarm>(em, e) && !em.HasComponent<Entities.Launched>(e);
                if (!stands)
                {
                    s.Warning = 0f;
                    s.Rounds = 0;
                }
                else if (s.Busy) RapidFire(em, ref ecb, cfg, e, ref s, dt, time);
                else
                {
                    var owner = em.GetComponentData<FactionTag>(e).Value;
                    if (look && s.ShrapnelLeft <= 0f && Has(owner, ShrapnelTech) && UnitSkills.IsOn(em, e, UnitSkillId.Shrapnel)) Shrapnel(em, cfg, e, ref s);
                    // Begun late enough that the warning costs no ordinary shot.
                    if (s.RapidLeft <= 0f && Has(owner, RapidFireTech) && em.GetComponentData<ArcherState>(e).CooldownTimer <= cfg.rapidWarning
                        && UnitSkills.IsOn(em, e, UnitSkillId.RapidFire) && InRange(em, e))
                        s.Warning = cfg.rapidWarning;
                }
                em.SetComponentData(e, s);
            }
        }

        private static void RapidFire(EntityManager em, ref EntityCommandBuffer ecb, CannonSkillSystemConfig cfg, Entity e,
            ref CannonSkills s, float dt, float time)
        {
            if (s.Warning > 0f)
            {
                s.Warning -= dt;
                if (s.Warning > 0f) return;
                s.Warning = 0f;
                if (!InRange(em, e)) return;                    // nobody left: given up, not spent
                s.Rounds = (byte)cfg.rapidRounds;
                s.NextIn = 0f;
                s.RapidLeft = cfg.rapidCooldown;
            }
            else s.NextIn -= dt;
            if (s.NextIn > 0f) return;
            if (!InRange(em, e)) { s.Rounds = 0; return; }

            RangedCombatSystem.SpawnEngineRound(em, ref ecb, e, em.GetComponentData<Target>(e).Value, time, SkillShot.Rapid);
            s.RapidShots++;
            s.Rounds--;
            s.NextIn += cfg.rapidInterval;
            // It reloads from its last round on.
            var archer = em.GetComponentData<ArcherState>(e);
            archer.CooldownTimer = em.HasComponent<AttackCooldown>(e) ? em.GetComponentData<AttackCooldown>(e).Cooldown : cfg.rapidInterval;
            archer.AimTimer = 0f;
            em.SetComponentData(e, archer);
        }

        /// <summary>Whom it aims at lives, is hostile and stands where a ball reaches.</summary>
        private static bool InRange(EntityManager em, Entity e)
        {
            var t = em.GetComponentData<Target>(e).Value;
            if (t == Entity.Null || !em.Exists(t) || !em.HasComponent<LocalTransform>(t) || !em.HasComponent<Health>(t)
                || em.GetComponentData<Health>(t).Value <= 0 || !em.HasComponent<FactionTag>(t)
                || !Alliances.AreHostile(em.GetComponentData<FactionTag>(e).Value, em.GetComponentData<FactionTag>(t).Value)) return false;
            var archer = em.GetComponentData<ArcherState>(e);
            float d = TargetGeometry.SurfaceDistXZ(em, em.GetComponentData<LocalTransform>(e).Position, t);
            return d >= archer.MinRange && d <= archer.MaxRange;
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
