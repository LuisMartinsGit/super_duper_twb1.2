// ReplayCheck.Skills.cs
// What casts by itself since 2026-12-28 (Unification_Decisions_2026-10-03.md, 146 and 147)
// and no computer player has in the first minutes. The order
//         skills <s>             (before "match") blue plays Feraldis, and at that second there stand in
//                                front of its capital: its five giants, a rune in every slot, and some of
//                                its soldiers, against three Cannons, three Catapults and three Rams of
//                                red's with every skill of the Siege Yard, and soldiers. Fresh soldiers
//                                come every 10 s for a minute; after 15 s the giants are badly hurt,
//                                after 30 s they have next to no Glow. Nearer its capital three more
//                                Rams are at a thin wall, which closes more ground than they reach over.
//                                A save asked for is made at the first moment after its second at which
//                                a Cannon announces Rapid Fire
// It happens in the match and in every replay of it at the same tick, from the numbers of
// the tick alone.

using System.Collections.Generic;
using System.Linq;
using System.Text;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Feraldis;
using TheWaningBorder.Multiplayer;
using TheWaningBorder.World.Terrain;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.EditorTools
{
    public static partial class ReplayCheck
    {
        const int SkillSeconds = 60;
        static readonly string[] YardSkills =
            { CannonSkillSystem.ShrapnelTech, CannonSkillSystem.RapidFireTech, IncendiaryShot.TechId, "RangingShot", "SiegeScreens", "IronShodRam" };
        static float _skillsAt;

        static readonly ComponentType[] QT_Guns = { typeof(CannonSkills), typeof(FactionTag), typeof(Health) },
            QT_Runes = { typeof(RuneState), typeof(BoundGlow), typeof(FactionTag), typeof(Health) },
            QT_Fires = { typeof(BurningGround) },
            QT_Rams = { typeof(BuildingsOnlyAttacker), typeof(Target), typeof(FactionTag), typeof(LocalTransform), typeof(Health) };
        static CachedEntityQuery QC_Guns, QC_Runes, QC_Fires, QC_Rams;

        static void Skills(float at)
        {
            _skillsAt = at;
            LockstepManager.Hashed += SkillsTick;
            _back.Add(() => { LockstepManager.Hashed -= SkillsTick; _skillsAt = 0f; });
        }

        static void SkillsTick(int tick)
        {
            // The world is hashed once a second, at ticks that are whole seconds.
            int past = tick / LockstepTiming.TicksPerSecond - (int)_skillsAt;
            if (past < 0 || past > SkillSeconds) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            em.CompleteAllTrackedJobs();
            using var capitals = InOrder(em, QC_Capitals.Get(em, QT_Capitals), Ours);
            if (capitals.Length == 0) { if (past == 0) Say("skills: blue has no capital"); return; }
            float3 from = em.GetComponentData<LocalTransform>(capitals[0]).Position;
            float3 at = from + math.normalizesafe(-new float3(from.x, 0f, from.z)) * 70f;
            float3 P(float x, float z) => TerrainUtility.SnapToTerrain(at + new float3(x, 0f, z));
            float3 mid = from + math.normalizesafe(-new float3(from.x, 0f, from.z)) * 46f;

            if (past == 0)
            {
                foreach (string tech in YardSkills) FactionResearchState.Instance.CompleteResearch(Theirs, tech);
                var runes = BoundBindings.Cfg.bindings;
                for (int i = 0; i < GreatUnits.Ids.Length; i++)
                {
                    var g = UnitFactory.Create(em, GreatUnits.Ids[i], P(-12 + 6 * i, 0), Ours);
                    var u = em.GetComponentData<GreatUnit>(g);
                    u.Home = capitals[0];                    // it falls when it has no building
                    em.SetComponentData(g, u);
                    var l = em.GetComponentData<BoundLoadout>(g);
                    string relic = Rituals.DefOfUnit(GreatUnits.Ids[i]).relic;
                    if (!string.IsNullOrEmpty(relic)) l.Relic = BoundBindings.IndexOf(relic);
                    byte Rune(int slot)
                    {
                        var fit = runes.Where(b => GreatRunes.IsRuneOf(b, slot) && GreatRunes.Castable(b)).ToList();
                        return BoundBindings.IndexOf(fit[i % fit.Count].id);
                    }
                    l.Utility = Rune(0);
                    l.Attack = Rune(1);
                    l.Wildcard = Rune(2);
                    em.SetComponentData(g, l);
                }
                foreach (var (id, z) in new[] { ("Alanthor_Trebuchet", 32f), ("Alanthor_Catapult", 22f), ("Alanthor_BatteringRam", 16f) })
                    for (int i = 0; i < 3; i++)
                    {
                        var e = UnitFactory.Create(em, id, P(-10 + 10 * i, z), Theirs);
                        AlanthorActiveHelper.ApplySpawnPassives(em, e, Theirs, id);
                        Lasting(em, e, 20000);
                    }
                // What a Ram runs up to.
                foreach (float x in new[] { -14f, 14f })
                {
                    var house = BuildingFactory.Create(em, "Hut", P(x, -6), Ours);
                    if (em.HasComponent<UnderConstruction>(house)) em.RemoveComponent<UnderConstruction>(house);
                    Lasting(em, house, 40000);
                }
                float3 W(float x, float z) => TerrainUtility.SnapToTerrain(new float3(math.round(mid.x / 2f) * 2f + x, 0f, math.round(mid.z / 2f) * 2f + z));
                var wall = new List<Entity> { AlanthorWall.CreateHub(em, W(-10, 0), Ours), AlanthorWall.CreateHub(em, W(10, 0), Ours) };
                AlanthorWall.AppendCells(em, AlanthorWall.CreateSegment(em, wall[0], wall[1], Ours), wall);
                foreach (var w in wall) if (em.HasComponent<UnderConstruction>(w)) em.RemoveComponent<UnderConstruction>(w);
                AlanthorWall.PromoteFactionWalls(em, Ours, WallTiers.Stone);
                foreach (var w in wall) Lasting(em, w, 40000);
                for (int i = 0; i < 3; i++)
                {
                    var e = UnitFactory.Create(em, "Alanthor_BatteringRam", W(-6 + 6 * i, i == 1 ? 8 : -8), Theirs);
                    AlanthorActiveHelper.ApplySpawnPassives(em, e, Theirs, "Alanthor_BatteringRam");
                    Lasting(em, e, 20000);
                }
                Say($"skills: they stand at ({at.x:F0}, {at.z:F0}) at {SimClock.Now:F1} s");
            }
            if (past % 10 == 0 && past < SkillSeconds)
                for (int i = 0; i < 8; i++)
                {
                    Lasting(em, UnitFactory.Create(em, "Spearman", P(-6 + 1.6f * i, 9), Theirs), 900);
                    // Near enough to the Cannons for Shrapnel.
                    Lasting(em, UnitFactory.Create(em, "Feraldis_Spearman", P(-6 + 1.6f * i, 24), Ours), 900);
                }
            // Nobody takes on a wall unasked.
            using (var rams = InOrder(em, QC_Rams.Get(em, QT_Rams), Theirs))
            using (var walls = InOrder(em, QC_Walls.Get(em, QT_Walls), Ours))
                foreach (var ram in rams)
                {
                    float3 p = em.GetComponentData<LocalTransform>(ram).Position;
                    if (math.distance(p.xz, mid.xz) > 22f || em.HasComponent<WallTag>(em.GetComponentData<Target>(ram).Value)) continue;
                    var piece = Entity.Null;
                    float near = float.MaxValue;
                    foreach (var w in walls) { float d = math.distance(em.GetComponentData<LocalTransform>(w).Position.xz, p.xz); if (d < near) { near = d; piece = w; } }
                    TheWaningBorder.Core.Commands.Types.AttackCommandHelper.Execute(em, ram, piece);
                }
            if (past == 15 || past == 30)
            {
                using var giants = InOrder(em, QC_Runes.Get(em, QT_Runes), Ours);
                foreach (var g in giants)
                    if (past == 15) { var h = em.GetComponentData<Health>(g); h.Value = math.min(h.Value, h.Max * 35 / 100); em.SetComponentData(g, h); }
                    else { var b = em.GetComponentData<BoundGlow>(g); b.Value = b.Max * 0.15f; em.SetComponentData(g, b); }
            }
            if (past % 10 == 5) Say(SkillsNow(em));
        }

        /// <summary>Has a Cannon announced Rapid Fire?</summary>
        static bool Announced()
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            using var guns = QC_Guns.Get(em, QT_Guns).ToComponentDataArray<CannonSkills>(Allocator.Temp);
            foreach (var g in guns) if (g.Warning > 0f) return true;
            return false;
        }

        /// <summary>What of theirs is going on: a check that met none of it says nothing about them.</summary>
        static string SkillsNow(EntityManager em)
        {
            var to = new StringBuilder($"skills at {SimClock.Now:F1} s: Cannons");
            using var guns = InOrder(em, QC_Guns.Get(em, QT_Guns), Theirs);
            foreach (var e in guns)
            {
                var s = em.GetComponentData<CannonSkills>(e);
                to.Append($" [{s.ShrapnelShots} shrapnel, {s.RapidShots} rapid{(s.Warning > 0f ? $", warns for {s.Warning:F1} s more" : "")}]");
            }
            to.Append($"; {QC_Fires.Get(em, QT_Fires).CalculateEntityCount()} fires; the thin wall has lost");
            using (var walls = InOrder(em, QC_Walls.Get(em, QT_Walls), Ours))
                foreach (var w in walls) { var h = em.GetComponentData<Health>(w); if (h.Value < h.Max) to.Append($" {h.Max - h.Value}"); }
            to.Append("; giants");
            using var giants = InOrder(em, QC_Runes.Get(em, QT_Runes), Ours);
            foreach (var g in giants)
            {
                var l = em.GetComponentData<BoundLoadout>(g);
                var rs = em.GetComponentData<RuneState>(g);
                var used = new List<string>();
                if (em.GetComponentData<BoundTimers>(g).RelicCooldown > 0f) used.Add(BoundBindings.Get(l.Relic)?.displayName);
                for (int i = 0; i < 3; i++) if (rs.Cool(i) > 0f) used.Add(BoundBindings.Get(BoundBindings.In(l, GreatRunes.Slots[i]))?.displayName);
                to.Append($" [{em.GetComponentData<Health>(g).Value} hp, {(used.Count == 0 ? "nothing cast" : string.Join(", ", used))}]");
            }
            return to.ToString();
        }
    }
}
