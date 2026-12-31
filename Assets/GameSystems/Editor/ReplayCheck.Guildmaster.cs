// ReplayCheck.Guildmaster.cs
// Computer players seldom get as far as two Guildmasters (docs/Design/Sects.md § Sect of
// Prosperity, decision 155), so a check of replays and saves would never meet their skills.
// The order
//         guild <s>              (before "match") at that second blue's and red's Guildmaster stand opposite
//                                each other in front of blue's capital, both of level 6, each among soldiers
//                                of whom some are hurt and slowed, some last long and some are on their way
//                                somewhere. 20 s later both are level 10 and seize in the same tick.
//                                A save asked for is made at the first moment after its second at which
//                                coins lie on the ground
// It happens in the match and in every replay of it at the same tick, from the numbers of
// the tick alone.

using System.Text;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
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
        const string GuildId = "Sect_Guildmaster";
        static float _guildAt;

        static readonly ComponentType[] QT_Handfuls = { typeof(CoinThrow), typeof(CoinChaser) };
        static CachedEntityQuery QC_Handfuls;

        static void Guild(float at)
        {
            _guildAt = at;
            LockstepManager.Hashed += GuildTick;
            _back.Add(() => { LockstepManager.Hashed -= GuildTick; _guildAt = 0f; });
        }

        static void GuildTick(int tick)
        {
            // The world is hashed once a second, at ticks that are whole seconds.
            int past = tick / LockstepTiming.TicksPerSecond - (int)_guildAt;
            if (tick % LockstepTiming.TicksPerSecond != 0 || past < 0 || past > 40) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            em.CompleteAllTrackedJobs();
            if (past == 0) StandGuild(em);
            else if (past == 20)
                foreach (var side in new[] { Ours, Theirs })
                {
                    using var heroes = InOrder(em, QC_SectHeroes.Get(em, QT_SectHeroes), side);
                    foreach (var e in heroes)
                    {
                        if (!IsGuildmaster(em, e) || em.GetComponentData<Health>(e).Value <= 0) continue;
                        Level(em, e, 10);
                        CommandRouter.IssueAbilityDirect(em, e, Entity.Null, 3);
                    }
                }
            if (past % 2 == 0) Say(GuildNow(em));
        }

        static bool IsGuildmaster(EntityManager em, Entity e) => em.HasComponent<UnitTypeId>(e) && em.GetComponentData<UnitTypeId>(e).Value.ToString() == GuildId;

        /// <summary>Is a handful of coins drawing somebody just now?</summary>
        static bool CoinsLie()
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            using var all = QC_Handfuls.Get(em, QT_Handfuls).ToEntityArray(Allocator.Temp);
            foreach (var e in all) if (em.GetComponentData<CoinThrow>(e).Flies <= 0f && em.GetBuffer<CoinChaser>(e).Length > 0) return true;
            return false;
        }

        static void StandGuild(EntityManager em)
        {
            using var capitals = InOrder(em, QC_Capitals.Get(em, QT_Capitals), Ours);
            if (capitals.Length == 0) { Say("guild: blue has no capital"); return; }
            float3 from = em.GetComponentData<LocalTransform>(capitals[0]).Position;
            float3 at = from + math.normalizesafe(-new float3(from.x, 0f, from.z)) * 70f;
            float3 P(float x, float z) => TerrainUtility.SnapToTerrain(at + new float3(x, 0f, z));

            foreach (var side in new[] { Ours, Theirs })
            {
                float s = side == Ours ? -1f : 1f;
                Level(em, UnitFactory.Create(em, GuildId, P(0f, 7f * s), side), 6);
                for (int i = 0; i < 24; i++)
                {
                    var e = UnitFactory.Create(em, "Spearman", P(-9f + 1.6f * (i % 12), (4f + 1.5f * (i / 12)) * s), side);
                    var hp = em.GetComponentData<Health>(e);
                    // A third falls soon and pays; a third lasts; a third is hurt and slowed.
                    if (i % 3 == 1) Lasting(em, e, 1500);
                    if (i % 3 == 2)
                    {
                        em.SetComponentData(e, new Health { Value = hp.Max / 2, Max = hp.Max });
                        TransientState.Set(em, e, new SpellDebuff { SpeedReduction = 0.4f, TimeRemaining = 60f });
                    }
                    // Of the rear row some are on their way, past the others or to a fight.
                    if (i >= 12 && i % 4 == 0) MoveCommandHelper.Execute(em, e, P(-9f + 1.6f * (i % 12), 24f * s));
                    if (i >= 12 && i % 4 == 1) AttackMoveCommandHelper.Execute(em, e, P(0f, -20f * s));
                    if (i >= 12 && i % 4 == 2)
                        for (int k = 0; k < 3; k++) CommandRouter.IssueQueuedWaypoint(em, e, QueuedCommandType.Move, P(-12f + 8f * k, 12f * s), Entity.Null);
                }
            }
            Say($"guild: they stand at ({at.x:F0}, {at.z:F0}) at {SimClock.Now:F1} s");
        }

        /// <summary>What of theirs is going on: a check that met none of it says nothing about them.</summary>
        static string GuildNow(EntityManager em)
        {
            var line = new StringBuilder($"guild, {SimClock.Now:F1} s:");
            foreach (var side in new[] { Ours, Theirs })
            {
                using var heroes = InOrder(em, QC_SectHeroes.Get(em, QT_SectHeroes), side);
                FactionEconomy.TryGetResources(em, side, out var has);
                line.Append($" {side} {has.Supplies} / {has.Iron} / {has.Veilstone}");
                foreach (var e in heroes)
                {
                    if (!IsGuildmaster(em, e)) continue;
                    line.Append($", {em.GetComponentData<Health>(e).Value} hp, level {em.GetComponentData<HeroLevel>(e).Value}, waits");
                    for (int i = 0; i < 4; i++) line.Append($" {AbilityQuery.CooldownRemaining(em, e, i):F0}");
                }
                line.Append(";");
            }
            using var all = QC_Handfuls.Get(em, QT_Handfuls).ToEntityArray(Allocator.Temp);
            foreach (var e in all) { var c = em.GetComponentData<CoinThrow>(e); line.Append($" coins of {c.Owner}: fly {c.Flies:F2}, draw {em.GetBuffer<CoinChaser>(e).Length} for {c.Draws:F2};"); }
            return line.ToString();
        }
    }
}
