// StakeTrapSystem.cs
// Deploy Stakes, every tick (StakeTrap.cs):
//   1. Each Longbowman with the skill: standing still for StillSeconds plants
//      his stake Forward metres in front of him. Walking further from it than
//      he planted it (plus a step), dying, or switching the skill off pulls
//      it up.
//   2. Each stake: an enemy ground unit that comes within Radius takes
//      MoveSpeed x DamagePerSpeed, once; it can be hurt again after leaving.
//      Units already there when the stake goes in are not hurt by its going in.
//
// Deterministic: fixed sim step, query order.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Combat;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Abilities
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(RangedCombatSystem))]
    public partial class StakeTrapSystem : SystemBase
    {
        private EntityQuery _bowmen, _stakes, _victims;
        private EntityArchetype _stakeArch;

        protected override void OnCreate()
        {
            _bowmen = GetEntityQuery(ComponentType.ReadWrite<StakesState>(),
                ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>());
            _stakes = GetEntityQuery(ComponentType.ReadOnly<StakeTrap>(),
                ComponentType.ReadOnly<LocalTransform>());
            _victims = GetEntityQuery(ComponentType.ReadOnly<UnitTag>(),
                ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<Health>(), ComponentType.ReadOnly<MoveSpeed>(),
                ComponentType.Exclude<DeathAnimationState>(), ComponentType.Exclude<FlyingTag>());
            _stakeArch = EntityManager.CreateArchetype(typeof(LocalTransform), typeof(StakeTrap),
                typeof(StakeTrapInside));
        }

        protected override void OnUpdate()
        {
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            if (_bowmen.IsEmptyIgnoreFilter && _stakes.IsEmptyIgnoreFilter) return;
            var em = EntityManager;

            using var vEnts = _victims.ToEntityArray(Allocator.Temp);
            using var vFacs = _victims.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var vXfs = _victims.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var vHps = _victims.ToComponentDataArray<Health>(Allocator.Temp);
            using var vSpeeds = _victims.ToComponentDataArray<MoveSpeed>(Allocator.Temp);

            // ── 1. Plant and pull up ─────────────────────────────────────
            float tol = AlanthorPassiveTuning.StillSpeed * dt;
            using (var bowmen = _bowmen.ToEntityArray(Allocator.Temp))
            {
                for (int i = 0; i < bowmen.Length; i++)
                {
                    var b = bowmen[i];
                    var st = em.GetComponentData<StakesState>(b);
                    var xf = em.GetComponentData<LocalTransform>(b);
                    var p = xf.Position;
                    bool alive = !em.HasComponent<Health>(b) || em.GetComponentData<Health>(b).Value > 0;
                    bool on = alive && UnitSkills.IsOn(em, b, UnitSkillId.DeployStakes);

                    float dx = p.x - st.LastX, dz = p.z - st.LastZ;
                    bool moved = st.HasLast == 0 || dx * dx + dz * dz > tol * tol;
                    st.LastX = p.x; st.LastZ = p.z; st.HasLast = 1;
                    st.StillTimer = moved ? 0f : st.StillTimer + dt;

                    bool standing = st.Stake != Entity.Null && em.Exists(st.Stake);
                    if (!standing) st.Stake = Entity.Null;

                    if (standing)
                    {
                        var sp = em.GetComponentData<LocalTransform>(st.Stake).Position;
                        float leave = st.Forward + 1.5f;
                        if (!on || math.distancesq(sp.xz, p.xz) > leave * leave)
                        {
                            em.DestroyEntity(st.Stake);
                            st.Stake = Entity.Null;
                        }
                    }
                    else if (on && st.StillTimer >= st.StillSeconds)
                    {
                        float3 fwd = math.mul(xf.Rotation, new float3(0f, 0f, 1f));
                        fwd.y = 0f;
                        fwd = math.normalizesafe(fwd, new float3(0f, 0f, 1f));
                        float3 at = p + fwd * st.Forward;
                        at.y = TerrainUtility.GetHeight(at.x, at.z);

                        var stake = em.CreateEntity(_stakeArch);
                        em.SetComponentData(stake, new LocalTransform
                        {
                            Position = at,
                            Rotation = quaternion.LookRotationSafe(fwd, math.up()),
                            Scale = 1f,
                        });
                        var faction = em.GetComponentData<FactionTag>(b).Value;
                        em.SetComponentData(stake, new StakeTrap
                        {
                            Owner = b,
                            Faction = faction,
                            DamagePerSpeed = st.DamagePerSpeed,
                            Radius = st.Radius,
                        });
                        // Whoever stands there already is not hurt by the planting.
                        var inside = em.GetBuffer<StakeTrapInside>(stake);
                        float r2 = st.Radius * st.Radius;
                        for (int v = 0; v < vEnts.Length; v++)
                            if (Alliances.AreHostile(faction, vFacs[v].Value)
                                && math.distancesq(vXfs[v].Position.xz, at.xz) <= r2)
                                inside.Add(new StakeTrapInside { Value = vEnts[v] });
                        st.Stake = stake;
                    }
                    em.SetComponentData(b, st);
                }
            }

            // ── 2. Trigger ───────────────────────────────────────────────
            using var stakes = _stakes.ToEntityArray(Allocator.Temp);
            var hurt = new NativeList<Entity>(Allocator.Temp);
            for (int s = 0; s < stakes.Length; s++)
            {
                var stake = stakes[s];
                if (!em.Exists(stake)) continue;
                var trap = em.GetComponentData<StakeTrap>(stake);
                // The bowman is gone (dead, or his entity destroyed): so is the stake.
                if (!em.Exists(trap.Owner) || !em.HasComponent<StakesState>(trap.Owner)
                    || (em.HasComponent<Health>(trap.Owner) && em.GetComponentData<Health>(trap.Owner).Value <= 0))
                {
                    em.DestroyEntity(stake);
                    continue;
                }
                var at = em.GetComponentData<LocalTransform>(stake).Position;
                float r2 = trap.Radius * trap.Radius;
                var inside = em.GetBuffer<StakeTrapInside>(stake);

                // Those who left may be hurt again.
                for (int k = inside.Length - 1; k >= 0; k--)
                {
                    var e = inside[k].Value;
                    if (!em.Exists(e) || !em.HasComponent<LocalTransform>(e)
                        || math.distancesq(em.GetComponentData<LocalTransform>(e).Position.xz, at.xz) > r2)
                        inside.RemoveAt(k);
                }

                hurt.Clear();
                for (int v = 0; v < vEnts.Length; v++)
                {
                    if (vHps[v].Value <= 0) continue;
                    if (!Alliances.AreHostile(trap.Faction, vFacs[v].Value)) continue;
                    if (math.distancesq(vXfs[v].Position.xz, at.xz) > r2) continue;
                    bool known = false;
                    for (int k = 0; k < inside.Length && !known; k++) known = inside[k].Value == vEnts[v];
                    if (known) continue;
                    inside.Add(new StakeTrapInside { Value = vEnts[v] });
                    hurt.Add(vEnts[v]);
                }

                // Damage after the buffer walk: it may kill, never structurally
                // here, but the buffer handle is not held across it either way.
                for (int h = 0; h < hurt.Length; h++)
                {
                    if (!em.Exists(hurt[h])) continue;
                    float speed = em.GetComponentData<MoveSpeed>(hurt[h]).Value;
                    int dmg = (int)math.round(speed * trap.DamagePerSpeed);
                    if (dmg > 0) SpellDamage.Apply(em, hurt[h], dmg, DamageType.Melee, trap.Faction);
                }
            }
            hurt.Dispose();
        }
    }
}
