// ReplayCheck.Trade.cs
// The Runai's caravans in the hands of a computer player (docs/Design/Age_1_Runai.md § 3, § 9). The order
//         trade <s>              (before "match") blue plays the Runai, the others Alanthor. Every s seconds
//                                of the match: what each side earned a minute since the last line, and with
//                                what, its army, and blue's caravans with their research and their losses
// It only looks, so it changes nothing about the match or a replay of it.

using System.Collections.Generic;
using System.Linq;
using System.Text;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Multiplayer;
using TheWaningBorder.Runai;
using Unity.Collections;
using Unity.Entities;

namespace TheWaningBorder.EditorTools
{
    public static partial class ReplayCheck
    {
        static float _tradeEvery;
        static int _tradeNext;
        static readonly Dictionary<(int, IncomeSource, int), float> _tradeBefore = new();
        static readonly HashSet<Entity> _tradeCarts = new();

        static readonly ComponentType[] QT_TradeUnits = { typeof(UnitTag), typeof(FactionTag), typeof(Health) };
        static CachedEntityQuery QC_TradeUnits;

        static readonly string[] TradeSteps =
        {
            "Runai_Loads1", "Runai_Loads2", "Runai_Loads3", "Runai_Caravans1", "Runai_Caravans2", "Runai_Caravans3", "Runai_SwiftWheels", "Runai_SwiftWheels2",
            "Runai_Escort1", "Runai_Escort2", "Runai_Escort3", "Runai_StrongAxles", "Runai_StrongAxles2", "Runai_WagonArchers", "Runai_HunkerDown", "Runai_HardenedEscorts", "Runai_HardenedEscorts2",
        };

        static void Trade(float every)
        {
            _tradeEvery = every; _tradeNext = (int)every;
            _tradeBefore.Clear(); _tradeCarts.Clear();
            LockstepManager.Hashed += TradeTick;
            _back.Add(() => { LockstepManager.Hashed -= TradeTick; _tradeEvery = 0f; });
        }

        static void TradeTick(int tick)
        {
            int second = tick / LockstepTiming.TicksPerSecond;
            if (second < 2) { _tradeNext = (int)_tradeEvery; _tradeBefore.Clear(); _tradeCarts.Clear(); }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            if (RunaiFleet.TryGetSlots(em, Ours, out var slots))
                foreach (var s in slots) if (s.Caravan != Entity.Null && em.Exists(s.Caravan)) _tradeCarts.Add(s.Caravan);
            if (second < _tradeNext) return;
            _tradeNext = second + (int)_tradeEvery;
            em.CompleteAllTrackedJobs();
            for (int f = 0; f < GameSettings.TotalPlayers; f++) Say($"{second / 60}:{second % 60:00} {(Faction)f}: {Earned(f, _tradeEvery / 60f)}; {ArmyOf(em, (Faction)f)}; {Bank(em, (Faction)f)}");
            Say("      " + FleetNow(em));
        }

        static string Earned(int f, float minutes)
        {
            var parts = new List<string>();
            float all = 0f;
            for (IncomeSource source = 0; source < IncomeSource.Count; source++)
            {
                var three = new float[3];
                for (int r = 0; r < 3; r++)
                {
                    float now = EconomyLedger.LifetimeIncomeOf(f, source, r);
                    _tradeBefore.TryGetValue((f, source, r), out float was);
                    _tradeBefore[(f, source, r)] = now;
                    three[r] = (now - was) / minutes;
                }
                if (source == IncomeSource.Refund || source == IncomeSource.Vault || source == IncomeSource.Grant) continue;   // money coming back
                float sum = three.Sum();
                if (sum < 1f) continue;
                all += sum;
                parts.Add($"{source} {three[0]:0}/{three[1]:0}/{three[2]:0}");
            }
            return $"{all:0} a minute ({string.Join(", ", parts)})";
        }

        static string ArmyOf(EntityManager em, Faction f)
        {
            var q = QC_TradeUnits.Get(em, QT_TradeUnits);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var tags = q.ToComponentDataArray<UnitTag>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            int army = 0, workers = 0, escorts = 0;
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != f) continue;
                if (em.HasComponent<RunaiEscort>(ents[i])) { escorts++; continue; }
                if (em.HasComponent<WorkerTag>(ents[i])) { workers++; continue; }
                if (tags[i].Class == UnitClass.Melee || tags[i].Class == UnitClass.Ranged || tags[i].Class == UnitClass.Siege)
                    army += em.HasComponent<PopulationCost>(ents[i]) ? em.GetComponentData<PopulationCost>(ents[i]).Amount : 1;
            }
            return $"army {army}, Workers {workers}" + (escorts > 0 ? $", escorts {escorts}" : "");
        }

        static string Bank(EntityManager em, Faction f)
            => FactionEconomy.TryGetResources(em, f, out var b) ? $"bank {b.Supplies}/{b.Iron}/{b.Veilstone}" : "no bank";

        static string FleetNow(EntityManager em)
        {
            if (!RunaiFleet.TryGetSlots(em, Ours, out var slots)) return "no fleet";
            var home = RunaiFleet.HomeOf(em, Ours);
            var text = new StringBuilder();
            RunaiFleet.ExpectedPerMinute(em, Ours, out float s, out float i, out float v);
            var research = FactionResearchState.Instance;
            var known = TradeSteps.Where(t => research != null && research.HasResearched(Ours, t)).Select(t => t.Substring(6));
            var roads = new List<string>();
            foreach (var slot in slots)
                roads.Add(slot.Caravan == Entity.Null || !em.Exists(slot.Caravan) ? "lost" : slot.Post == Entity.Null || !em.Exists(slot.Post) ? "no post"
                    : $"{RunaiFleet.Road(em.GetComponentData<Unity.Transforms.LocalTransform>(slot.Post).Position, em.GetComponentData<Unity.Transforms.LocalTransform>(home).Position):0} {slot.Good.ToString()[0]}");
            return text.Append($"fleet {slots.Length}, worth {s + i + v:0} a minute ({s:0}/{i:0}/{v:0}); roads {string.Join(", ", roads)}; lost so far {System.Math.Max(0, _tradeCarts.Count - slots.Length)}; knows {string.Join(" ", known)}").ToString();
        }
    }
}
