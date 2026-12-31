// ReplayCheck.Fallen.cs
// Who has fallen, and who brings them back (docs/Design/Sects.md § 4, decision 158). The order
//         fallen <s>             (before "match") at that second both sides have a Temple and serve the Sect
//                                of Renewal at level III. Every 4 s eight of each side die before their
//                                capital, along a line, one of them in the air. Every 20 s Revive falls
//                                on a place where they died a minute before; 70 s after the first of
//                                them blue's Surgeon casts The Great Rewind. The computer players cast
//                                their own Revives as well. A save asked for is made at its second,
//                                whoever is linked
// It happens in the match and in every replay of it at the same tick, as in
// ReplayCheck.Skills.cs.

using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Multiplayer;
using TheWaningBorder.Sects;
using TheWaningBorder.World.Terrain;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.EditorTools
{
    public static partial class ReplayCheck
    {
        const int FallenSeconds = 120;
        static readonly string[] FallenKinds = { "Alanthor_Swordsman", "Alanthor_Archer", "Spearman", "Alanthor_Outrider", "Worker", "Alanthor_Longbowman", "Alanthor_Spearman", "Runai_SkyBarge" };
        static float _fallenAt;

        static void FallenMen(float at)
        {
            _fallenAt = at;
            LockstepManager.Hashed += FallenTick;
            _back.Add(() => { LockstepManager.Hashed -= FallenTick; _fallenAt = 0f; });
        }

        static void FallenTick(int tick)
        {
            int past = tick / LockstepTiming.TicksPerSecond - (int)_fallenAt;
            if (past < 0) return;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            em.CompleteAllTrackedJobs();
            if (past % 10 == 9) Say(FallenNow(em));
            if (past > FallenSeconds) return;
            foreach (var side in new[] { Ours, Theirs })
            {
                using var capitals = InOrder(em, QC_Capitals.Get(em, QT_Capitals), side);
                if (capitals.Length == 0) continue;
                float3 from = em.GetComponentData<LocalTransform>(capitals[0]).Position;
                float3 ahead = math.normalizesafe(-new float3(from.x, 0f, from.z)), right = new float3(ahead.z, 0f, -ahead.x);
                float3 P(float r, float on) => TerrainUtility.SnapToTerrain(from + right * r + ahead * on);
                // Where they die at that second: a line before the capital, up and down.
                float3 Field(int second) => P(-24f + 12f * (second / 4 % 5), 30f);

                if (past == 0)
                {
                    var temple = BuildingFactory.Create(em, "TempleOfRidan", P(-20f, 4f), side);
                    if (em.HasComponent<UnderConstruction>(temple)) em.RemoveComponent<UnderConstruction>(temple);
                    SectAdoption.ApplyAdoption(em, side, SectConfig.Renewal);
                    for (int i = 0; i < 80 && SectQuery.PowerLevelOf(em, side, SectConfig.Renewal) < 3; i++) FactionReligionPointsHelper.Grant(em, side, 1);
                }
                if (past % 4 == 0 && past <= 100)
                    for (int i = 0; i < FallenKinds.Length; i++)
                    {
                        float3 at = Field(past) + right * (i % 4 * 1.5f - 2f) + ahead * (i / 4 * 1.5f);
                        var e = UnitFactory.Create(em, FallenKinds[i], TerrainUtility.SnapToTerrain(at), side);
                        em.SetComponentData(e, new Health { Value = 0, Max = 100 });
                    }
                if (past % 20 == 15) SectActivePowerHelper.FireUnchecked(em, side, SectConfig.Renewal, 3, 1 + past / 20 % 3, Field(math.max(0, past - 60)));
                if (past == 70 && side == Ours)
                {
                    var hero = UnitFactory.Create(em, "Sect_Surgeon", P(0f, 16f), side);
                    Level(em, hero, 10);
                    CommandRouter.StampAbilityAim(em, hero, P(0f, 16f));
                    CommandRouter.IssueAbilityDirect(em, hero, Entity.Null, 3);
                }
            }
        }

        /// <summary>Who lies dead, and how many stand: a check that met none of it says nothing about them.</summary>
        static string FallenNow(EntityManager em)
        {
            string Side(Faction f)
            {
                if (!Fallen.TryGet(em, f, out var list, isReadOnly: true)) return "no list";
                int units = 0;
                using var q = em.CreateEntityQuery(typeof(UnitTag), typeof(FactionTag));
                using var of = q.ToComponentDataArray<FactionTag>(Unity.Collections.Allocator.Temp);
                foreach (var t in of) if (t.Value == f) units++;
                return $"{f} {list.Length} dead{(list.Length > 0 ? $", the last {(SimClock.Steps - list[list.Length - 1].Step) / (float)LockstepTiming.TicksPerSecond:0.0} s ago" : "")}, {units} standing";
            }
            return $"fallen at {SimClock.Now:0} s: {Side(Ours)}; {Side(Theirs)}";
        }
    }
}
