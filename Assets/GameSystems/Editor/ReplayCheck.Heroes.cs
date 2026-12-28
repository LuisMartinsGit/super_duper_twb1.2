// ReplayCheck.Heroes.cs
// No computer player builds the heroes of the four Feraldis sects (docs/Design/Sects.md § 6),
// so a check of replays and saves would never meet them. The order
//         heroes <s>             (before "match") blue plays Feraldis, and at that second there stand in
//                                front of its capital: the four heroes at level 6 with Thralls, three
//                                giants, Slaves and blood, against soldiers, a Barracks and a wall of
//                                red's. 20 s later the heroes are level 10 and cast what they have then,
//                                and at that moment two of the giants fall in the same tick.
//                                A save asked for is made at its second, whoever is linked
// It happens in the match and in every replay of it at the same tick, from the numbers of
// the tick alone.

using System.Collections.Generic;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Feraldis;
using TheWaningBorder.Influence;
using TheWaningBorder.Multiplayer;
using TheWaningBorder.Sects;
using TheWaningBorder.World.Terrain;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.EditorTools
{
    public static partial class ReplayCheck
    {
        const Faction Theirs = Faction.Red, Ours = Faction.Blue;
        static readonly string[] HeroIds = { "Sect_Drovemaster", "Sect_Cinderwife", "Sect_Wrecker", "Sect_Penitent" };
        static float _heroesAt;
        static int _heroesDone;

        static readonly ComponentType[] QT_Capitals = { typeof(HallTag), typeof(FactionTag), typeof(LocalTransform) },
            QT_SectHeroes = { typeof(SectHeroTag), typeof(FactionTag), typeof(Health) },
            QT_Great = { typeof(GreatUnit), typeof(FactionTag), typeof(Health) },
            QT_Walls = { typeof(WallInstanceTag), typeof(FactionTag), typeof(LocalTransform), typeof(Health) };
        static CachedEntityQuery QC_Capitals, QC_SectHeroes, QC_Great, QC_Walls;

        static void Heroes(float at)
        {
            _heroesAt = at;
            GameEdition.SetEditorPick("B");
            LockstepManager.Hashed += HeroesTick;
            _back.Add(() => { LockstepManager.Hashed -= HeroesTick; _heroesAt = 0f; });
        }

        static NativeList<Entity> InOrder(EntityManager em, EntityQuery q, Faction f)
        {
            var found = new NativeList<Entity>(Allocator.Temp);
            using var all = q.ToEntityArray(Allocator.Temp);
            foreach (var e in all) if (em.GetComponentData<FactionTag>(e).Value == f) found.Add(e);
            StableOrder.Sort(em, found);
            return found;
        }

        static void HeroesTick(int tick)
        {
            // The world is hashed once a second, at ticks that are whole seconds.
            int each = LockstepTiming.TicksPerSecond, first = (int)_heroesAt * each;
            if (tick != first && tick != first + 20 * each && tick != first + 22 * each) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            em.CompleteAllTrackedJobs();
            if (tick == first) Stand(em);
            else if (tick == first + 20 * each) LastWord(em);
            else Say(HeroesNow(em, "after it"));
        }

        static void Stand(EntityManager em)
        {
            using var capitals = InOrder(em, QC_Capitals.Get(em, QT_Capitals), Ours);
            if (capitals.Length == 0) { Say("heroes: blue has no capital"); return; }
            var home = capitals[0];
            float3 from = em.GetComponentData<LocalTransform>(home).Position;
            float3 at = from + math.normalizesafe(-new float3(from.x, 0f, from.z)) * 70f;
            float3 P(float x, float z) => TerrainUtility.SnapToTerrain(at + new float3(x, 0f, z));

            for (int i = 0; i < HeroIds.Length; i++)
                Level(em, UnitFactory.Create(em, HeroIds[i], P(-6 + 4 * i, 0), Ours), 6);
            for (int i = 0; i < 10; i++) UnitFactory.Create(em, "Feraldis_Spearman", P(-20 + 0.8f * i, -14), Ours);
            for (int i = 0; i < 10; i++) UnitFactory.Create(em, "Feraldis_Slave", P(-6 + 0.8f * i, -10), Ours);
            for (int i = 0; i < 3; i++)
            {
                var g = UnitFactory.Create(em, GreatUnits.Berserker, P(-6 + 5 * i, -4), Ours);
                var u = em.GetComponentData<GreatUnit>(g);
                u.Home = home;
                em.SetComponentData(g, u);
                // One bad enough for Take It On.
                if (i == 0) { var h = em.GetComponentData<Health>(g); h.Value = (int)(h.Max * 0.4f); em.SetComponentData(g, h); }
            }
            for (int i = 0; i < 24; i++) Lasting(em, UnitFactory.Create(em, "Spearman", P(-8 + 1.4f * (i % 12), 9 + 1.6f * (i / 12)), Theirs), 1500);
            for (int i = 0; i < 4; i++) for (int k = 0; k < 4; k++) BloodMap.AddBlood(P(-6 + 4 * i, 9), 1f);
            foreach (float x in new[] { 18f, -22f })
            {
                var barracks = BuildingFactory.Create(em, "Barracks", P(x, 8), Theirs);
                if (em.HasComponent<UnderConstruction>(barracks)) em.RemoveComponent<UnderConstruction>(barracks);
                Lasting(em, barracks, 40000);
            }
            // Drawn by blue, on its own ground and with its own money, and red's from then on.
            var way = new List<float3>();
            var kinds = new List<CommandRouter.WallPathKind>();
            for (int i = 0; i <= 10; i++) { way.Add(P(-10 + 2 * i, 18)); kinds.Add(i % 5 == 0 ? CommandRouter.WallPathKind.NewHub : CommandRouter.WallPathKind.Point); }
            CommandRouter.PlaceWallPathDirect(em, way, kinds, Ours, null, true);
            using var walls = InOrder(em, QC_Walls.Get(em, QT_Walls), Ours);
            int pieces = 0;
            foreach (var w in walls)
            {
                if (math.distance(em.GetComponentData<LocalTransform>(w).Position.xz, at.xz) > 40f) continue;
                if (em.HasComponent<UnderConstruction>(w)) em.RemoveComponent<UnderConstruction>(w);
                var h = em.GetComponentData<Health>(w); h.Value = h.Max; em.SetComponentData(w, h);
                em.SetComponentData(w, new FactionTag { Value = Theirs });
                pieces++;
            }
            Say($"heroes: they stand at ({at.x:F0}, {at.z:F0}) at {SimClock.Now:F1} s, {pieces} pieces of wall");
        }

        static void LastWord(EntityManager em)
        {
            Say(HeroesNow(em, "before their last word"));
            using var giants = InOrder(em, QC_Great.Get(em, QT_Great), Ours);
            for (int i = 0; i < 2 && i < giants.Length; i++) { var h = em.GetComponentData<Health>(giants[i]); h.Value = 0; em.SetComponentData(giants[i], h); }
            using var heroes = InOrder(em, QC_SectHeroes.Get(em, QT_SectHeroes), Ours);
            foreach (var e in heroes)
            {
                if (em.GetComponentData<Health>(e).Value <= 0) continue;
                Level(em, e, 10);
                float3 at = em.GetComponentData<LocalTransform>(e).Position;
                CommandRouter.StampAbilityAim(em, e, at);
                CommandRouter.IssueAbilityDirect(em, e, Entity.Null, 3);
            }
        }

        static void Lasting(EntityManager em, Entity e, int health) => em.SetComponentData(e, new Health { Value = health, Max = health });

        static void Level(EntityManager em, Entity e, int level)
        {
            int xp = 0;
            while (HeroProgressionConfig.LevelForXp(xp) < level) xp += 50;
            em.SetComponentData(e, new HeroExperience { Xp = xp });
            em.SetComponentData(e, new HeroLevel { Value = (byte)level });
        }

        /// <summary>What of theirs is going on: a check that met none of it says nothing about them.</summary>
        static string HeroesNow(EntityManager em, string when)
        {
            int On<T>() where T : unmanaged, IComponentData, IEnableableComponent
            { using var q = em.CreateEntityQuery(typeof(T)); return q.CalculateEntityCount(); }
            int Of<T>() where T : unmanaged, IComponentData
            { using var q = em.CreateEntityQuery(typeof(T)); return q.CalculateEntityCount(); }
            var cool = new System.Text.StringBuilder();
            using var heroes = InOrder(em, QC_SectHeroes.Get(em, QT_SectHeroes), Ours);
            foreach (var e in heroes)
            {
                var slots = em.GetComponentData<TheWaningBorder.Abilities.UnitAbilities>(e);
                cool.Append($" {em.GetComponentData<Health>(e).Value} hp");
                for (int i = 0; i < 4; i++)
                {
                    float left = TheWaningBorder.Abilities.AbilityQuery.CooldownRemaining(em, e, i);
                    if (left > 0f) cool.Append($" {TheWaningBorder.Abilities.AbilityCatalog.Get(slots.Get(i))?.Name} {left:F0},");
                }
            }
            return $"heroes, {when}, {SimClock.Now:F1} s:{cool}; taken on {On<TakenOn>()}, stood down {On<StoodDown>()}, loose stones {On<LooseStones>()}, crumbling {Of<Crumbling>()}, fires {Of<BurningGround>()}, levied {Of<TemporarySummon>()}";
        }
    }
}
