// ReplayCheck.Runai.cs
// The Runai's Fortress (docs/Design/Age_1_Runai.md § 6.7, § 7.1; decision 153). The order
//         runai <s>              (before "match") blue plays the Runai. At that second its Fortress's four
//                                techs are learnt, two Scouts walk up and down before its capital and
//                                six Workers stand there. Every 12 s one Scout sends a balloon off,
//                                without waiting for its cooldown; every 15 s red's archers and spearmen
//                                come, for the balloons and for the Workers; one Worker after the other is
//                                told to build, to repair, to attack and to march. A save asked for is made
//                                while one balloon flies, one hangs and a Worker's stone is in the air
// It happens in the match and in every replay of it at the same tick, as in
// ReplayCheck.Skills.cs.

using System.Text;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Multiplayer;
using TheWaningBorder.Runai;
using TheWaningBorder.World.Terrain;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.EditorTools
{
    public static partial class ReplayCheck
    {
        const int RunaiSeconds = 90;
        static float _runaiAt;
        static int _sentOff, _mostHung, _shotDown;

        static readonly ComponentType[] QT_Balloons = { typeof(ScoutBalloon), typeof(FactionTag), typeof(Health), typeof(LocalTransform) },
            QT_BalloonScouts = { typeof(ScoutBalloonDrop), typeof(FactionTag), typeof(Health), typeof(LocalTransform) },
            QT_Slingers = { typeof(WorkerTag), typeof(ArcherTag), typeof(FactionTag), typeof(Health), typeof(LocalTransform) },
            QT_InTheAir = { typeof(Projectile) },
            QT_Hurt = { typeof(BuildingTag), typeof(FactionTag), typeof(Health), typeof(LocalTransform), ComponentType.Exclude<UnderConstruction>() };
        static CachedEntityQuery QC_Balloons, QC_BalloonScouts, QC_Slingers, QC_InTheAir, QC_Hurt;

        static void Runai(float at)
        {
            _runaiAt = at;
            _sentOff = _mostHung = _shotDown = 0;
            LockstepManager.Hashed += RunaiTick;
            _back.Add(() => { LockstepManager.Hashed -= RunaiTick; _runaiAt = 0f; });
        }

        static void RunaiTick(int tick)
        {
            int past = tick / LockstepTiming.TicksPerSecond - (int)_runaiAt;
            if (past < 0) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            em.CompleteAllTrackedJobs();
            if (past % 15 == 14) Say(RunaiNow(em));
            if (past > RunaiSeconds) return;
            using var capitals = InOrder(em, QC_Capitals.Get(em, QT_Capitals), Ours);
            if (capitals.Length == 0) { if (past == 0) Say("runai: blue has no capital"); return; }
            float3 from = em.GetComponentData<LocalTransform>(capitals[0]).Position;
            float3 ahead = math.normalizesafe(-new float3(from.x, 0f, from.z)), at = from + ahead * 36f, side = new float3(ahead.z, 0f, -ahead.x);
            float3 P(float right, float on) => TerrainUtility.SnapToTerrain(at + side * right + ahead * on);

            if (past == 0)
            {
                foreach (string tech in new[] { ScoutBalloonSystem.Tech, Sandcutting.Tech, WayfindingTech.Tech, DesertTrials.Tech })
                    FactionResearchState.Instance.CompleteResearch(Ours, tech);
                for (int i = 0; i < 2; i++) Lasting(em, UnitFactory.Create(em, RunaiScout.Id, P(-14 + 28 * i, 0), Ours), 4000);
                for (int i = 0; i < 6; i++) Lasting(em, UnitFactory.Create(em, RunaiWorker.Id, P(-5 + 2 * i, 0), Ours), 2000);
                var house = BuildingFactory.Create(em, "Hut", P(0, -10), Ours);
                if (em.HasComponent<UnderConstruction>(house)) em.RemoveComponent<UnderConstruction>(house);
                FactionEconomy.Add(em, Ours, Cost.Of(supplies: 6000, iron: 6000, veilstone: 3000));
                Say($"runai: they stand at ({at.x:F0}, {at.z:F0}) at {SimClock.Now:F1} s");
            }
            using (var scouts = InOrder(em, QC_BalloonScouts.Get(em, QT_BalloonScouts), Ours))
                for (int i = 0; i < scouts.Length; i++)
                {
                    if (past % 14 == 1) MoveCommandHelper.Execute(em, scouts[i], P(-14 + 28 * (i % 2), past % 28 == 1 ? 34 : 0));
                    if (past % 12 != 2 || i != past / 12 % scouts.Length) continue;
                    float a = past * 0.7f;
                    CommandRouter.StampAbilityAim(em, scouts[i], em.GetComponentData<LocalTransform>(scouts[i]).Position + new float3(math.cos(a), 0f, math.sin(a)) * 10f);
                    RunaiScoutBalloon.Send(em, scouts[i]);
                    _sentOff++;
                }
            if (past % 15 == 3 && past < 75)
                for (int i = 0; i < 4; i++)
                {
                    Lasting(em, UnitFactory.Create(em, "Alanthor_Archer", P(-6 + 4 * i, 24), Theirs), 600);
                    Lasting(em, UnitFactory.Create(em, "Spearman", P(-6 + 4 * i, 18), Theirs), 600);
                }
            if (past % 10 == 5)
            {
                using var men = InOrder(em, QC_Slingers.Get(em, QT_Slingers), Ours);
                if (men.Length > 0)
                {
                    int turn = past / 10;
                    var man = men[turn % men.Length];
                    if (turn % 4 == 0) AttackMoveCommandHelper.Execute(em, man, P(0, 22));
                    else if (turn % 4 == 1)
                    {
                        float3 spot = P(-12 + 8 * (turn / 4), -16);
                        spot = TerrainUtility.SnapToTerrain(new float3(math.round(spot.x / 2f) * 2f, 0f, math.round(spot.z / 2f) * 2f));
                        var plan = CommandRouter.PlaceBuildingDirect(em, "Hut", spot, Ours, man);
                        if (plan != Entity.Null) BuildCommandHelper.Execute(em, man, plan, "Hut", spot);
                    }
                    else if (turn % 4 == 2)
                    {
                        using var hurt = InOrder(em, QC_Hurt.Get(em, QT_Hurt), Ours);
                        var h = em.GetComponentData<Health>(hurt[0]);
                        em.SetComponentData(hurt[0], new Health { Value = h.Max * 3 / 4, Max = h.Max });
                        RepairCommandHelper.Execute(em, man, hurt[0]);
                    }
                    else MoveCommandHelper.Execute(em, man, P(10, 8));
                }
            }
        }

        /// <summary>One flies, one hangs, and somebody's shot is under way.</summary>
        static bool InTheAir()
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            using var all = QC_Balloons.Get(em, QT_Balloons).ToComponentDataArray<ScoutBalloon>(Allocator.Temp);
            int hang = 0;
            foreach (var b in all) if (b.Hangs) hang++;
            return hang > 0 && hang < all.Length && !QC_InTheAir.Get(em, QT_InTheAir).IsEmpty;
        }

        static string RunaiNow(EntityManager em)
        {
            int fly = 0, hang = 0, falling = 0;
            using (var balloons = InOrder(em, QC_Balloons.Get(em, QT_Balloons), Ours))
                foreach (var b in balloons)
                {
                    var s = em.GetComponentData<ScoutBalloon>(b);
                    if (em.GetComponentData<Health>(b).Value <= 0) { falling++; if (s.Ended == 0) _shotDown++; }
                    else if (s.Hangs) hang++;
                    else fly++;
                }
            _mostHung = math.max(_mostHung, hang);
            using var men = InOrder(em, QC_Slingers.Get(em, QT_Slingers), Ours);
            using var scouts = InOrder(em, QC_BalloonScouts.Get(em, QT_BalloonScouts), Ours);
            int aim = 0, build = 0;
            foreach (var m in men)
            {
                if (em.GetComponentData<Target>(m).Value != Entity.Null) aim++;
                if (TransientState.Active<BuildOrder>(em, m) || TransientState.Active<BuildCommand>(em, m) || TransientState.Active<RepairOrder>(em, m)) build++;
            }
            return new StringBuilder($"runai at {SimClock.Now:F1} s: {fly} balloons fly, {hang} hang, {falling} come down (shot down when looked at: {_shotDown}); ")
                .Append($"{scouts.Length} Scouts, {men.Length} Workers with a sling, {aim} aim at somebody, {build} build or repair").ToString();
        }
    }
}
