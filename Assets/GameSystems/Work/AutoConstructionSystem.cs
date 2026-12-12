//
// Ticks UnderConstruction.Progress on buildings flagged with AutoConstructTag
// at 1 progress / real second, so they self-build without needing an idle
// worker on site. Consumers:
//   - the per-hub "Build Wall" action: the second (and onward) wall hubs and
//     the wall instances along the segment are spawned with AutoConstructTag
//     + UnderConstruction { Total = 30 } and finish ~30 s later.
//   - the landmarks (Vault / Keep): placed from the
//     top-bar special-building buttons with Total = 90. Workers sent to the
//     site ACCELERATE the build (+0.25 progress/s each on top of this
//     system's 1.0/s — see BuildingConstructionSystem), so 4 workers halve
//     the timer.
//
// Completion mirrors the minimal subset of BuildingConstructionSystem.CompleteConstruction
// that wall hubs / instances actually need:
//   - remove UnderConstruction (+ Buildable if present)
//   - restore Health to Max
//   - apply DeferredDefense if present
// Wall hubs / segments don't trigger any of the BuildingConstructionSystem
// special-case finalisers (GathererHut income setup,
// Feraldis raider spawn), so we don't need to duplicate that branch.

using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Work
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(BuildingConstructionSystem))]
    public partial struct AutoConstructionSystem : ISystem
    {
        [BurstCompile(FloatMode = FloatMode.Deterministic, FloatPrecision = FloatPrecision.High)]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<AutoConstructTag>();
        }

        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            var em = state.EntityManager;

            // Snapshot candidate entities — we make structural changes on
            // completion (RemoveComponent<UnderConstruction>, RemoveComponent<AutoConstructTag>)
            // which would invalidate live SystemAPI.Query iterators if we
            // mutated mid-walk.
            var query = SystemAPI.QueryBuilder()
                .WithAll<AutoConstructTag, UnderConstruction>()
                .Build();
            using var sites = query.ToEntityArray(Allocator.Temp);

            for (int i = 0; i < sites.Length; i++)
            {
                Entity site = sites[i];
                if (!em.Exists(site)) continue;
                if (!em.HasComponent<UnderConstruction>(site)) continue;
                // A site killed mid-build belongs to DeathSystem now. The HP
                // step below floors at 1, so ticking it would REVIVE it --
                // which is how a razed wall cell came back invisible and whole.
                if (IsDead(em, site)) continue;

                var uc = em.GetComponentData<UnderConstruction>(site);
                // A wall piece waiting its turn in the build line
                // (WallBuildDelay, AlanthorWall.ChainConstruction): count the
                // wait down; any time left over this tick goes to the build.
                float step = dt;
                if (em.HasComponent<WallBuildDelay>(site))
                {
                    var wait = em.GetComponentData<WallBuildDelay>(site);
                    wait.Remaining -= dt;
                    if (wait.Remaining > 0f) { em.SetComponentData(site, wait); continue; }
                    step = -wait.Remaining;
                    em.RemoveComponent<WallBuildDelay>(site);
                }
                uc.Progress += step;

                if (uc.Progress >= uc.Total)
                {
                    Complete(em, site);
                }
                else
                {
                    // HP-as-delta — same pattern as BuildingConstructionSystem so
                    // combat damage taken mid-construction survives. (task-062 Q-23)
                    if (em.HasComponent<Health>(site))
                    {
                        var hp = em.GetComponentData<Health>(site);
                        float ratio = math.clamp(uc.Progress / uc.Total, 0f, 1f);
                        int newProgressHp = math.max(1, (int)math.round(hp.Max * ratio));
                        int delta = newProgressHp - uc.LastProgressHp;
                        if (delta != 0)
                        {
                            hp.Value = math.clamp(hp.Value + delta, 1, hp.Max);
                            em.SetComponentData(site, hp);
                        }
                        uc.LastProgressHp = newProgressHp;
                    }
                    em.SetComponentData(site, uc);
                }
            }
        }

        /// <summary>At 0 HP, collapsing, or in its death animation.</summary>
        private static bool IsDead(EntityManager em, Entity site)
        {
            if (em.HasComponent<BuildingCollapseState>(site)) return true;
            if (TransientState.Active<DeathAnimationState>(em, site)) return true;
            return em.HasComponent<Health>(site) && em.GetComponentData<Health>(site).Value <= 0;
        }

        private static void Complete(EntityManager em, Entity site)
        {
            // Progress-HP watermark, read before the component goes — the
            // health step below needs it to tell build progress apart from
            // combat damage. Mirrors BuildingConstructionSystem.
            int lastProgressHp = em.HasComponent<UnderConstruction>(site)
                ? em.GetComponentData<UnderConstruction>(site).LastProgressHp
                : 0;

            // UnderConstruction, AutoConstructTag and any Buildable leftover go
            // in ONE structural change (2026-10-15) — they used to be three,
            // Buildable after the landmark hook below, which reads none of them.
            var drop = new FixedList128Bytes<ComponentType>();
            drop.Add(ComponentType.ReadWrite<UnderConstruction>());
            drop.Add(ComponentType.ReadWrite<AutoConstructTag>());
            if (em.HasComponent<Buildable>(site)) drop.Add(ComponentType.ReadWrite<Buildable>());
            em.RemoveComponent(site, new ComponentTypeSet(drop));

            // Post-game chart milestone: choice building completed via the
            // self-build path (mirrors BuildingConstructionSystem).
            if (em.HasComponent<ChoiceBuildingTag>(site) && em.HasComponent<FactionTag>(site))
                TheWaningBorder.Core.Diagnostics.GameStatsTracker.RecordEvent(
                    em.GetComponentData<FactionTag>(site).Value,
                    TheWaningBorder.Core.Diagnostics.GameEventKind.SpecialBuilding);
            // A finished landmark IS the age-up (Age_0.md § Age-up by landmark).
            LandmarkAgeUp.OnConstructionComplete(em, site);

            // Finish the HP ramp WITHOUT healing combat damage — add only the
            // progress still owed. Slamming to Max here undid the per-tick
            // delta the loop above keeps precisely so mid-build damage
            // survives, so a site nearly razed while building popped out
            // pristine. Mirrors BuildingConstructionSystem.CompleteConstruction.
            if (em.HasComponent<Health>(site))
            {
                var hp = em.GetComponentData<Health>(site);
                int remainingProgress = hp.Max - lastProgressHp;
                hp.Value = math.clamp(hp.Value + math.max(0, remainingProgress), 1, hp.Max);
                em.SetComponentData(site, hp);
            }

            // Safety net: a construction scale tween (if any) leaves Scale != 1.
            // Mirrors BuildingConstructionSystem.CompleteConstruction.
            if (em.HasComponent<LocalTransform>(site))
            {
                var lt = em.GetComponentData<LocalTransform>(site);
                lt.Scale = 1f;
                em.SetComponentData(site, lt);
            }

            if (em.HasComponent<DeferredDefense>(site))
            {
                var def = em.GetComponentData<DeferredDefense>(site);
                var d = new Defense
                {
                    Melee = def.Melee,
                    Ranged = def.Ranged,
                    Siege = def.Siege,
                    Magic = def.Magic
                };
                if (em.HasComponent<Defense>(site)) em.SetComponentData(site, d);
                else em.AddComponentData(site, d);
                em.RemoveComponent<DeferredDefense>(site);
            }
        }
    }
}
