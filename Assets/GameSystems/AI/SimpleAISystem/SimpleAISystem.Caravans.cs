// SimpleAISystem.Caravans.cs
// Partial of SimpleAISystem.cs: the Runai caravans in the AI's hands, and
// everybody else's in its sights (docs/Design/Age_1_Runai.md § 9).
//
//  * CARGO. Every caravanThinkSeconds one caravan goes over from what the bank
//    is fullest of to what it is emptiest of, each measured against the level
//    below which the faction counts as short of it (market*Short). What the army
//    was just refused for counts as half as full.
//  * RESEARCH. The steps of Thessara's Crossing that raise the caravans' income
//    are opened by a curve (caravanIncomeCurve): the next one is bought only while
//    the fleet brings in less than the curve asks for at this minute. All of them
//    pay for themselves within minutes, so an AI that may buy them runs up the
//    list by minute fifteen - and the Alanthor AI beside it earns a quarter of
//    what its Farms and its Vault could pay. The two are meant to be even, and a
//    lower tier asks for less, by the share that leaves Alanthor's fewer Farms. An open
//    step is saved for like Alanthor's next Farm, outside the wallets: the economy's
//    was never full enough for the first of them (2026-12-30, twelve minutes). It
//    does not wait for its own savings, and it is asked about every second: the
//    research ladder took the money the moment the hold ended (six more minutes).
//  * THE HUNT. An army whose objective is a caravan goes where it is, for as long
//    as it sees it, and has a look at where it was last seen otherwise. There are
//    no hunting parties: a wave is the whole army (decision 111).
//
// Roads are not chosen here: a caravan that is left alone takes the best one
// itself (RunaiFleet.AutoPost).

using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Runai;
using TheWaningBorder.Research;

namespace TheWaningBorder.AI
{
    public partial class SimpleAISystem : SystemBase
    {
        private readonly Dictionary<Faction, float> _nextCaravanThink = new Dictionary<Faction, float>();
        private readonly Dictionary<Faction, float> _nextCaravanStep = new Dictionary<Faction, float>();
        private readonly Dictionary<Faction, float> _caravanWaitLogAt = new Dictionary<Faction, float>();
        private int _caravanEpoch = int.MinValue;

        // ── Cargo ────────────────────────────────────────────────────────

        private void TickCaravans(EntityManager em, Faction faction, float now)
        {
            if (_caravanEpoch != SimCadence.Epoch)
            {
                _caravanEpoch = SimCadence.Epoch;
                _nextCaravanThink.Clear(); _nextCaravanStep.Clear(); _caravanWaitLogAt.Clear();
            }
            if (!_nextCaravanStep.TryGetValue(faction, out float step) || now >= step)
            {
                // A step that is saved for is asked about every second: the hold on
                // everybody else ends the moment the bank has its price, and whoever
                // looks first gets the money.
                bool waits = CultureConfig.GetCompletedCulture(em, faction) == Cultures.Runai && TickCaravanResearch(em, faction, now);
                _nextCaravanStep[faction] = now + (waits ? 1f : math.max(1f, Cfg.caravanThinkSeconds));
            }
            if (_nextCaravanThink.TryGetValue(faction, out float next) && now < next) return;
            _nextCaravanThink[faction] = now + math.max(1f, Cfg.caravanThinkSeconds);
            if (CultureConfig.GetCompletedCulture(em, faction) != Cultures.Runai) return;

            if (!RunaiFleet.TryGetSlots(em, faction, out var slots) || slots.Length < 2) return;
            if (!FactionEconomy.TryGetResources(em, faction, out var bank)) return;

            Span<float> full = stackalloc float[3];
            full[AIBudget.ResSupplies] = Fullness(faction, AIBudget.ResSupplies, bank.Supplies, Cfg.marketSuppliesShort);
            full[AIBudget.ResIron] = Fullness(faction, AIBudget.ResIron, bank.Iron, Cfg.marketIronShort);
            full[AIBudget.ResVeilstone] = Fullness(faction, AIBudget.ResVeilstone, bank.Veilstone, Cfg.marketVeilstoneShort);

            int least = 0;
            for (int r = 1; r < 3; r++) if (full[r] < full[least]) least = r;
            int from = -1, cart = -1;
            for (int r = 0; r < 3; r++)
            {
                if (r == least || full[r] < full[least] * Cfg.caravanCargoRatio) continue;
                if (from >= 0 && full[r] <= full[from]) continue;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i].Good != GoodOf(r) || !RunaiFleet.IsCaravan(em, slots[i].Caravan)) continue;
                    from = r; cart = i;
                    break;
                }
            }
            if (from < 0) return;
            if (!CommandRouter.IssueCaravanOrder(em, slots[cart].Caravan, Entity.Null, CaravanOp.Good,
                    (int)GoodOf(least), CommandSource.AI)) return;
            if (AILogger.Enabled)
                AILogger.Log(faction, "CARAVAN", $"one from {GoodOf(from)} to {GoodOf(least)} (bank {bank.Supplies}s {bank.Iron}i {bank.Veilstone}v)");
        }

        private static CaravanGood GoodOf(int resource) => (CaravanGood)(resource + 1);

        private static float Fullness(Faction faction, int resource, int held, int shortLevel)
            => held / (float)math.max(1, shortLevel) * (AIBudget.IsMilitaryShort(faction, resource) ? 0.5f : 1f);

        // ── Research ─────────────────────────────────────────────────────

        /// <summary>What raises the caravans' income, in the order it is worth buying.</summary>
        private static readonly string[] CaravanIncomeTechs =
        {
            "Runai_Loads1", "Runai_SwiftWheels", "Runai_Caravans1", "Runai_Caravans2",
            "Runai_Loads2", "Runai_SwiftWheels2", "Runai_Caravans3", "Runai_Loads3",
        };

        private const string CaravanReserveKey = "Caravans";

        /// <summary>The next step, while the fleet earns less than the curve asks for:
        /// bought, or saved for (true: it still waits).</summary>
        private bool TickCaravanResearch(EntityManager em, Faction faction, float now)
        {
            var research = FactionResearchState.Instance;
            string step = null;
            for (int i = 0; i < CaravanIncomeTechs.Length && step == null; i++)
                if (research == null || !research.HasResearched(faction, CaravanIncomeTechs[i])) step = CaravanIncomeTechs[i];
            float earned = 0f, wanted = 0f;
            if (step != null)
            {
                RunaiFleet.ExpectedPerMinute(em, faction, out float s, out float ir, out float v);
                earned = s + ir + v;
                wanted = CaravanIncomeWanted(SimClock.Now / 60f) * math.pow(math.saturate(ProfileOf(faction).ExtractorShare),
                    math.max(0.1f, Cfg.farmWantExponent));
            }
            if (step == null || earned >= wanted || IsResearchInFlight(em, faction, step)
                || !TechCatalog.TryGetTechnology(step, out var tech) || tech == null)
            {
                AIPivotalReserve.Clear(faction, CaravanReserveKey);
                return false;
            }
            var cost = AICommon.ToCost(tech.cost);
            if (!AIBudget.CanAffordLeavingSavings(em, faction, cost))
                AIPivotalReserve.Set(faction, CaravanReserveKey, cost, strict: true);
            if (!TryResearchTechWithReason(em, faction, step, out string why, isTheGoal: true))
            {
                if (AILogger.Enabled && (!_caravanWaitLogAt.TryGetValue(faction, out float at) || now >= at))
                {
                    _caravanWaitLogAt[faction] = now + Cfg.caravanThinkSeconds;
                    AILogger.Log(faction, "CARAVAN", $"{step} waits: {why} ({earned:0} of {wanted:0} a minute)");
                }
                return true;
            }
            AIPivotalReserve.Clear(faction, CaravanReserveKey);
            AILogger.Log(faction, "RESEARCH", $"{step} queued ({earned:0} of {wanted:0} a minute)");
            return false;
        }

        /// <summary>The curve at a minute of the match: straight lines between its points.</summary>
        private static float CaravanIncomeWanted(float minute)
        {
            var c = Cfg.caravanIncomeCurve;
            if (c == null || c.Length == 0) return float.MaxValue;
            if (minute <= c[0].x) return c[0].y;
            for (int i = 1; i < c.Length; i++)
                if (minute < c[i].x) return math.lerp(c[i - 1].y, c[i].y, math.unlerp(c[i - 1].x, c[i].x, minute));
            return c[c.Length - 1].y;
        }

        // ── The hunt ─────────────────────────────────────────────────────

        /// <summary>An objective that drives. In sight, the army goes where it is now;
        /// out of sight, where it was last seen becomes the objective, and arriving
        /// there ends it.</summary>
        private void FollowCaravan(EntityManager em, Faction faction, List<Mission> missions, Mission mission,
            ref SimpleAIState aiState)
        {
            if (mission.Target == Entity.Null || !em.Exists(mission.Target) || !em.HasComponent<CaravanTag>(mission.Target)) return;
            float3 at = em.GetComponentData<LocalTransform>(mission.Target).Position;
            if (!VisibleNow(faction, at)) { mission.Target = Entity.Null; return; }
            if (math.distancesq(at.xz, mission.TargetPos.xz) < Cfg.caravanFollowMeters * Cfg.caravanFollowMeters) return;
            mission.TargetPos = at;
            if (OwnsWaveTarget(missions, mission)) aiState.WaveTarget = at;
            if (mission.Phase == MissionPhase.Striking && !mission.Engaged)
                March(em, faction, mission, at, true, ArmyCentroid(em, mission, out _));
        }
    }
}
