// ArcherySkills.cs
// Who gets which Archery Range skill, and what each does at the moment a shot
// leaves the bow (decision 123, 2026-11-29). Components in
// ArcherySkillComponents.cs; the clocks in ArcherySkillSystem.cs; the stakes
// in DeployStakes/.
//
//   Archer       Double Shot, Arrow Shower
//   Crossbowman  Pavise, Charged Shot
//   Longbowman   Deploy Stakes, Choreographed Volleys
//
// Grant is the ONE place that decides the attribution: the research sweep
// (TechEffectSystem) and the spawn hook (AlanthorActiveHelper.
// ApplySpawnPassives) both call it, so a unit trained after a research and a
// unit alive when it finished hold the same skills.
//
// RangedCombatSystem.Fire calls BeforeShot / SecondTarget / AfterShot. Extra
// arrows go through RangedCombatSystem.SpawnExtraArrow, so they are ordinary
// arrows: same flight, same impact pipeline. A SkillShot on them says what
// they were shot with, for the look alone. A shower's arrows fall out of the
// sky (RangedCombatSystem.SpawnFallingArrow).
//
// Deterministic: fixed step, query order, ties broken by entity index.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Abilities
{
    public static class ArcherySkills
    {
        public const string DoubleShotTech = "DoubleShot";
        public const string ArrowShowerTech = "ArrowShower";
        public const string PaviseTech = "Pavise";
        public const string ChargedShotTech = "ChargedShot";
        public const string StakesTech = "DeployStakes";
        public const string VolleysTech = "ChoreographedVolleys";

        public static bool IsArcher(string id) => id == "Alanthor_Archer" || id == "Archer";
        public static bool IsCrossbowman(string id) => id == "Alanthor_Crossbowman" || id == "Crossbowman";
        public static bool IsLongbowman(string id) => id == "Alanthor_Longbowman" || id == "Longbowman";

        /// <summary>True for the six techs this file grants.</summary>
        public static bool IsArcheryTech(string techId)
            => techId == DoubleShotTech || techId == ArrowShowerTech || techId == PaviseTech
            || techId == ChargedShotTech || techId == StakesTech || techId == VolleysTech;

        // ── Who holds what ───────────────────────────────────────────────

        /// <summary>Stamp the researched skills this unit type owns that it
        /// does not hold yet. A skill it already holds is left alone, so a
        /// second research does not restart the first one's clocks.</summary>
        public static void Grant(EntityManager em, Entity e, Faction faction, string unitId)
        {
            var rs = FactionResearchState.Instance;
            if (rs == null || !em.Exists(e)) return;

            if (IsArcher(unitId))
            {
                if (rs.HasResearched(faction, DoubleShotTech) && !em.HasComponent<DoubleShotState>(e))
                    em.AddComponentData(e, new DoubleShotState
                    {
                        Every = (byte)TechCatalog.TechEffect(DoubleShotTech, "DoubleShotEveryShots"),
                    });
                if (rs.HasResearched(faction, ArrowShowerTech) && !em.HasComponent<ArrowShowerState>(e))
                    em.AddComponentData(e, new ArrowShowerState
                    {
                        Arrows = (byte)TechCatalog.TechEffect(ArrowShowerTech, "ArrowShowerArrows"),
                        Seconds = TechCatalog.TechEffect(ArrowShowerTech, "ArrowShowerSeconds"),
                        Radius = TechCatalog.TechEffect(ArrowShowerTech, "ArrowShowerRadius"),
                        CooldownSeconds = TechCatalog.TechEffect(ArrowShowerTech, "ArrowShowerCooldownSeconds"),
                        TelegraphSeconds = TechCatalog.TechEffect(ArrowShowerTech, "ArrowShowerTelegraphSeconds"),
                    });
            }
            else if (IsCrossbowman(unitId))
            {
                if (rs.HasResearched(faction, PaviseTech) && !em.HasComponent<PaviseState>(e))
                    em.AddComponentData(e, new PaviseState
                    {
                        Armor = (int)TechCatalog.TechEffect(PaviseTech, "PaviseRangedArmor"),
                        StillSeconds = TechCatalog.TechEffect(PaviseTech, "PaviseStillSeconds"),
                    });
                if (rs.HasResearched(faction, ChargedShotTech) && !em.HasComponent<ChargedShotState>(e))
                    em.AddComponentData(e, new ChargedShotState
                    {
                        DamagePct = TechCatalog.TechEffect(ChargedShotTech, "ChargedShotDamagePct"),
                        Pierce = (byte)TechCatalog.TechEffect(ChargedShotTech, "ChargedShotPierce"),
                        CooldownSeconds = TechCatalog.TechEffect(ChargedShotTech, "ChargedShotCooldownSeconds"),
                        Corridor = TechCatalog.TechEffect(ChargedShotTech, "ChargedShotCorridor"),
                        Depth = TechCatalog.TechEffect(ChargedShotTech, "ChargedShotDepth"),
                    });
            }
            else if (IsLongbowman(unitId))
            {
                if (rs.HasResearched(faction, StakesTech) && !em.HasComponent<StakesState>(e))
                    em.AddComponentData(e, new StakesState
                    {
                        StillSeconds = TechCatalog.TechEffect(StakesTech, "StakesStillSeconds"),
                        DamagePerSpeed = TechCatalog.TechEffect(StakesTech, "StakesDamagePerSpeed"),
                        Radius = TechCatalog.TechEffect(StakesTech, "StakesRadius"),
                        Forward = TechCatalog.TechEffect(StakesTech, "StakesForward"),
                    });
                if (rs.HasResearched(faction, VolleysTech))
                    AbilityAssignment.AddAbility(em, e, AbilityCatalog.IndexOf(UnitSkills.VolleysCard));
            }
        }

        static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<UnitTag>(),
            ComponentType.ReadOnly<UnitTypeId>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_Units;

        /// <summary>An archery research finished: every unit of the faction
        /// alive now gets what it owns.</summary>
        public static void GrantToFaction(EntityManager em, Faction faction)
        {
            var q = QC_Units.Get(em, QT_Units);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                Grant(em, ents[i], faction, em.GetComponentData<UnitTypeId>(ents[i]).Value.ToString());
            }
        }

        // ── At the shot ──────────────────────────────────────────────────

        /// <summary>
        /// Called by RangedCombatSystem.Fire before the arrow is made.
        /// Returns false when the shot is HELD: the Charged Shot takes twice
        /// as long to loose, so the first time it is due the crossbowman
        /// waits one more shot-time (<paramref name="shotTime"/>) instead of
        /// shooting. <paramref name="charged"/> is true for the shot that is
        /// the charged one; its damage has been raised.
        /// </summary>
        public static bool BeforeShot(EntityManager em, Entity shooter, float shotTime,
            ref ArcherState archer, ref int damage, out bool charged)
        {
            charged = false;
            if (!em.HasComponent<ChargedShotState>(shooter)) return true;
            var cs = em.GetComponentData<ChargedShotState>(shooter);

            if (cs.Phase == 0)
            {
                if (cs.CooldownRemaining > 0f || !UnitSkills.IsOn(em, shooter, UnitSkillId.ChargedShot)) return true;
                cs.Phase = 1;
                em.SetComponentData(shooter, cs);
                archer.CooldownTimer = shotTime;
                archer.AimTimer = 0f;
                archer.IsFiring = 0;
                return false;
            }

            charged = true;
            cs.Phase = 0;
            cs.CooldownRemaining = cs.CooldownSeconds;
            em.SetComponentData(shooter, cs);
            damage = math.max(1, (int)math.round(damage * (1f + cs.DamagePct / 100f)));
            return true;
        }

        /// <summary>Whether <see cref="BeforeShot"/> will hold this shooter's next
        /// shot back. For the animation: he winds up instead of loosing.</summary>
        public static bool HoldsNext(EntityManager em, Entity shooter)
        {
            if (!em.HasComponent<ChargedShotState>(shooter)) return false;
            var cs = em.GetComponentData<ChargedShotState>(shooter);
            return cs.Phase == 0 && !(cs.CooldownRemaining > 0f) && UnitSkills.IsOn(em, shooter, UnitSkillId.ChargedShot);
        }

        /// <summary>Whom the second arrow of this shot goes at: Entity.Null
        /// when it is no Double Shot. Asked before the first arrow is made,
        /// because both of them shine.</summary>
        public static Entity SecondTarget(EntityManager em, Entity shooter, Entity target, float3 myPos)
        {
            if (!em.HasComponent<DoubleShotState>(shooter)) return Entity.Null;
            var ds = em.GetComponentData<DoubleShotState>(shooter);
            if (ds.Every == 0 || ds.Count + 1 < ds.Every) return Entity.Null;
            if (!UnitSkills.IsOn(em, shooter, UnitSkillId.DoubleShot)) return Entity.Null;
            return NearestOther(em, em.GetComponentData<FactionTag>(shooter).Value, myPos,
                em.GetComponentData<ArcherState>(shooter).MaxRange, target);
        }

        static readonly ComponentType[] QT_Victims =
        {
            ComponentType.ReadOnly<UnitTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<Health>(),
            ComponentType.Exclude<DeathAnimationState>(),
        };
        static CachedEntityQuery QC_Victims;

        /// <summary>
        /// Called by RangedCombatSystem.Fire after the shot's own arrow: the
        /// Charged Shot's bolt carries on through the enemies behind its
        /// target, Double Shot looses its second arrow (at <paramref name="second"/>,
        /// from <see cref="SecondTarget"/>), Arrow Shower is announced.
        /// </summary>
        public static void AfterShot(EntityManager em, ref EntityCommandBuffer ecb, Entity shooter,
            Entity target, float3 myPos, float3 targetPos, int damage, float time, bool charged, Entity second)
        {
            bool hasDouble = em.HasComponent<DoubleShotState>(shooter);
            bool hasShower = em.HasComponent<ArrowShowerState>(shooter);
            if (!charged && !hasDouble && !hasShower) return;
            var faction = em.GetComponentData<FactionTag>(shooter).Value;

            if (charged)
            {
                var cs = em.GetComponentData<ChargedShotState>(shooter);
                PierceBehind(em, ref ecb, shooter, target, faction, myPos, targetPos, damage, time, in cs);
            }

            if (hasDouble && UnitSkills.IsOn(em, shooter, UnitSkillId.DoubleShot))
            {
                var ds = em.GetComponentData<DoubleShotState>(shooter);
                if (ds.Every > 0)
                {
                    if (ds.Count < ds.Every) ds.Count++;
                    if (ds.Count >= ds.Every && second != Entity.Null)
                    {
                        RangedCombatSystem.SpawnExtraArrow(em, ref ecb, shooter, second, damage, time + 0.002f, false,
                            SkillShot.Double);
                        ds.Count = 0;
                    }
                    em.SetComponentData(shooter, ds);
                }
            }

            if (hasShower && UnitSkills.IsOn(em, shooter, UnitSkillId.ArrowShower))
            {
                var sh = em.GetComponentData<ArrowShowerState>(shooter);
                if (sh.CooldownRemaining <= 0f && sh.ArrowsLeft == 0 && sh.Arrows > 0)
                {
                    sh.ArrowsLeft = sh.Arrows;
                    sh.NextIn = sh.TelegraphSeconds;
                    sh.Center = targetPos;
                    sh.CooldownRemaining = sh.CooldownSeconds;
                    em.SetComponentData(shooter, sh);
                }
            }
        }

        /// <summary>The Charged Shot's bolt: up to Pierce - 1 more enemies,
        /// the nearest ones behind the target inside the corridor.</summary>
        private static void PierceBehind(EntityManager em, ref EntityCommandBuffer ecb, Entity shooter,
            Entity target, Faction faction, float3 myPos, float3 targetPos, int damage, float time,
            in ChargedShotState cs)
        {
            int more = cs.Pierce - 1;
            if (more <= 0) return;
            float2 dir = targetPos.xz - myPos.xz;
            float toTarget = math.length(dir);
            if (toTarget < 0.01f) return;
            dir /= toTarget;

            var q = QC_Victims.Get(em, QT_Victims);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);

            Entity lastPick = target;
            float lastAlong = toTarget;
            for (int n = 0; n < more; n++)
            {
                Entity best = Entity.Null;
                float bestAlong = float.MaxValue;
                for (int i = 0; i < ents.Length; i++)
                {
                    var e = ents[i];
                    if (e == target || e == shooter || hps[i].Value <= 0) continue;
                    if (!Alliances.AreHostile(faction, facs[i].Value)) continue;
                    float2 rel = xfs[i].Position.xz - myPos.xz;
                    float along = math.dot(rel, dir);
                    if (along > toTarget + cs.Depth) continue;
                    // Strictly behind the last one hit (ties by entity index).
                    if (along < lastAlong || (along == lastAlong && e.Index <= lastPick.Index)) continue;
                    float side = math.abs(rel.x * dir.y - rel.y * dir.x);
                    if (side > cs.Corridor) continue;
                    if (along < bestAlong || (along == bestAlong && e.Index < best.Index))
                    {
                        bestAlong = along;
                        best = e;
                    }
                }
                if (best == Entity.Null) return;
                RangedCombatSystem.SpawnExtraArrow(em, ref ecb, shooter, best, damage, time + 0.002f * (n + 1), false,
                    SkillShot.Charged);
                lastPick = best;
                lastAlong = bestAlong;
            }
        }

        /// <summary>The nearest living enemy unit within <paramref name="range"/>
        /// that is not <paramref name="not"/>.</summary>
        private static Entity NearestOther(EntityManager em, Faction faction, float3 from, float range, Entity not)
        {
            var q = QC_Victims.Get(em, QT_Victims);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            Entity best = Entity.Null;
            float bestSq = range * range;
            for (int i = 0; i < ents.Length; i++)
            {
                if (ents[i] == not || hps[i].Value <= 0) continue;
                if (!Alliances.AreHostile(faction, facs[i].Value)) continue;
                float d = math.distancesq(xfs[i].Position.xz, from.xz);
                if (d < bestSq || (d == bestSq && best != Entity.Null && ents[i].Index < best.Index))
                {
                    bestSq = d;
                    best = ents[i];
                }
            }
            return best;
        }

        /// <summary>
        /// One arrow of a falling Arrow Shower: it lands on the
        /// <paramref name="ordinal"/>-th enemy unit in the patch (in turn, so
        /// ten arrows spread over what stands there), past its armour.
        /// False = nobody is in the patch; the arrow is lost.
        /// </summary>
        public static bool ShowerArrow(EntityManager em, ref EntityCommandBuffer ecb, Entity shooter,
            in ArrowShowerState sh, int ordinal, float time)
        {
            if (!em.HasComponent<Damage>(shooter)) return false;
            var faction = em.GetComponentData<FactionTag>(shooter).Value;
            var q = QC_Victims.Get(em, QT_Victims);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);

            float r2 = sh.Radius * sh.Radius;
            int inside = 0;
            for (int i = 0; i < ents.Length; i++)
                if (hps[i].Value > 0 && Alliances.AreHostile(faction, facs[i].Value)
                    && math.distancesq(xfs[i].Position.xz, sh.Center.xz) <= r2) inside++;
            if (inside == 0) return false;

            int want = ordinal % inside, seen = 0;
            for (int i = 0; i < ents.Length; i++)
            {
                if (hps[i].Value <= 0 || !Alliances.AreHostile(faction, facs[i].Value)
                    || math.distancesq(xfs[i].Position.xz, sh.Center.xz) > r2) continue;
                if (seen++ != want) continue;
                RangedCombatSystem.SpawnFallingArrow(em, ref ecb, shooter, ents[i],
                    em.GetComponentData<Damage>(shooter).Value, time);
                return true;
            }
            return false;
        }
    }
}
