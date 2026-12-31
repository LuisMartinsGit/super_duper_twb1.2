// GameUIManager.Stores.cs
// The numbers of the dock's left end (StoresPanel): what is in store, what a
// minute brings, and - on hover - from where.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class GameUIManager
    {
        private StoresPanel _stores;
        private string _religionTip;
        private TheWaningBorder.Economy.FactionPopulation _population;

        // Cached queries — CreateEntityQuery per frame leaks into the world's
        // query registry.
        private static readonly ComponentType[] BankQueryTypes =
        {
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<TheWaningBorder.Economy.FactionResources>(),
        };
        private TheWaningBorder.Core.CachedEntityQuery _bankQuery;

        private void RefreshResources(EntityManager em)
        {
            if (_stores == null) return;

            // Observer perspective: the bar shows the VIEWED player's bank;
            // with nothing selected there is no perspective to show, so the
            // readouts blank rather than lying with some fixed faction's
            // numbers.
            var view = GameSettings.ViewFaction;
            if (view == null)
            {
                foreach (var row in new[] { _stores.Supplies, _stores.Iron, _stores.Veilstone, _stores.Religion })
                {
                    StoresPanel.SetAmount(row, "-", false);
                    StoresPanel.SetRate(row, 0f, onlyWhenPositive: true);
                }
                _stores.Housing.text = "-";
                _incomeKnown = false;
                return;
            }
            var faction = view.Value;
            var query = _bankQuery.Get(em, BankQueryTypes);

            using var entities = query.ToEntityArray(Allocator.Temp);
            using var tags = query.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var banks = query.ToComponentDataArray<TheWaningBorder.Economy.FactionResources>(Allocator.Temp);

            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i].Value != faction) continue;

                // THE WHOLE PICTURE: each amount carries the faction's net
                // income per minute; hovering the row splits it by source.
                _income = TheWaningBorder.World.TerritoryIncomeSystem.FactionIncomeForDisplay(em, faction);
                var net = FullNetRate(em, faction);
                _incomeKnown = true;
                // RED WHEN DRAINING (docs/Design/Veilstone_Economy.md §5): a
                // resource consumed faster than it is produced turns red.
                Put(_stores.Supplies, banks[i].Supplies, net.Supplies);
                Put(_stores.Iron, banks[i].Iron, net.Iron);
                Put(_stores.Veilstone, banks[i].Veilstone, net.Veilstone);
                RefreshReligion(em, faction);

                if (em.HasComponent<TheWaningBorder.Economy.FactionPopulation>(entities[i]))
                {
                    var pop = em.GetComponentData<TheWaningBorder.Economy.FactionPopulation>(entities[i]);
                    _population = pop;
                    string text = pop.Current + "/" + pop.Max;
                    if (_stores.Housing.text != text) _stores.Housing.text = text;
                    // No bed left: nobody more can be trained.
                    _stores.HousingInk.Colour(pop.Current >= pop.Max ? Ink.Bad : Ink.Text);
                }
                return;
            }
        }

        private static void Put(StoresPanel.Row row, int amount, float netPerMinute)
        {
            StoresPanel.SetAmount(row, amount.ToString(), netPerMinute < -0.5f);
            StoresPanel.SetRate(row, netPerMinute);
        }

        private string HousingTooltip()
        {
            if (GameSettings.ViewFaction == null) return null;
            return "<b>" + Loc.T("Population") + ": " + _population.Current + "/" + _population.Max + "</b>\n"
                + Loc.T("Houses and the capital give your people a home; without a free one nobody can be trained.");
        }

        // ── Income per minute on the resource bar ──
        private TheWaningBorder.World.TerritoryIncomeSystem.FactionIncome _income;
        private bool _incomeKnown;
        private readonly System.Text.StringBuilder _incomeSb = new System.Text.StringBuilder(256);

        // ── The rate on the bar: STEADY income, computed (2026-10-11) ──
        // 0.0.40 put the MEASURED rate on the bar (every credit of the last
        // minute). Steady sources pay in chunks (the Shelter's 200/min arrives
        // as whole payments), so a sliding window caught five or six of them
        // depending on when it was sampled and the number bounced; the
        // tooltip's "other" line (measured minus computed) went negative.
        // The bar now shows the exact computed rate again. Only income that
        // genuinely arrives in LUMPS is measured, and only for the tooltip:
        // Vault withdrawals, loot and curse-kill rewards over the last minute
        // of game time. Those sources only ever add, so it never reads
        // negative. Presentation only — the ledger is observation-only.
        private const float IncomeWindowSeconds = 60f;
        private const float IncomeMinWindowSeconds = 10f;
        /// <summary>Lifetime totals per lumpy source x resource
        /// ([source * 4 + resource]) at one moment.</summary>
        private struct IncomeSample { public double T; public float[] Totals; }
        private readonly System.Collections.Generic.List<IncomeSample> _incomeSamples =
            new System.Collections.Generic.List<IncomeSample>();
        private int _incomeSampleFaction = -1;
        /// <summary>Received over the window, [source * 4 + resource].</summary>
        private readonly float[] _lumpy = new float[3 * 4];
        private bool _lumpyKnown;

        /// <summary>Income that arrives in lumps, and the name the tooltip
        /// gives it. Each is named only when it actually paid in the window:
        /// loot and curse-kill payouts are Feraldis income, so an Age 0 or
        /// Alanthor faction only ever sees the Vault.</summary>
        private static readonly TheWaningBorder.Economy.IncomeSource[] LumpySources =
        {
            TheWaningBorder.Economy.IncomeSource.Vault,
            TheWaningBorder.Economy.IncomeSource.Loot,
            TheWaningBorder.Economy.IncomeSource.CurseKill,
        };
        private static readonly string[] LumpyNames = { "Vault withdrawals", "Loot", "Curse kills" };

        private static float[] LumpyTotals(int f)
        {
            var t = new float[LumpySources.Length * 4];
            for (int s = 0; s < LumpySources.Length; s++)
                for (int r = 0; r < TheWaningBorder.Economy.EconomyLedger.Resources; r++)
                    t[s * 4 + r] = TheWaningBorder.Economy.EconomyLedger.LifetimeIncomeOf(f, LumpySources[s], r);
            return t;
        }

        /// <summary>The bar's rate (steady, computed), after sampling the
        /// lumpy income for the tooltip.</summary>
        private TheWaningBorder.World.TerritoryYield FullNetRate(EntityManager em, Faction faction)
        {
            SampleLumpy(em, faction);
            return _income.Net;
        }

        private void SampleLumpy(EntityManager em, Faction faction)
        {
            int f = (int)faction;
            _lumpyKnown = false;
            if (f < 0 || f >= TheWaningBorder.Economy.EconomyLedger.Factions) return;

            double now = em.World.Time.ElapsedTime;
            var cur = new IncomeSample { T = now, Totals = LumpyTotals(f) };
            // A new viewed faction or a new match (time or a lifetime total
            // went backwards): start the window over.
            int n = _incomeSamples.Count;
            bool reset = _incomeSampleFaction != f || (n > 0 && now < _incomeSamples[n - 1].T);
            if (!reset && n > 0)
                for (int i = 0; i < cur.Totals.Length; i++)
                    if (cur.Totals[i] < _incomeSamples[n - 1].Totals[i]) { reset = true; break; }
            if (reset)
            {
                _incomeSamples.Clear();
                _incomeSampleFaction = f;
            }
            if (_incomeSamples.Count == 0 || now > _incomeSamples[_incomeSamples.Count - 1].T)
                _incomeSamples.Add(cur);
            while (_incomeSamples.Count > 2 && now - _incomeSamples[1].T >= IncomeWindowSeconds)
                _incomeSamples.RemoveAt(0);

            var first = _incomeSamples[0];
            if (now - first.T < IncomeMinWindowSeconds) return;
            // What arrived in the window, NOT scaled to a per-minute rate: a
            // single Vault withdrawal is an amount, not a pace.
            for (int i = 0; i < _lumpy.Length; i++)
                _lumpy[i] = UnityEngine.Mathf.Max(0f, cur.Totals[i] - first.Totals[i]);
            _lumpyKnown = true;
        }

        private static float Pick(TheWaningBorder.World.TerritoryYield y, int r)
            => r == 0 ? y.Supplies : r == 1 ? y.Iron : y.Veilstone;

        private string IncomeTooltip(string resource, int r)
        {
            if (!_incomeKnown || GameSettings.ViewFaction == null) return null;
            float net = Pick(_income.Net, r);

            // EVERY source on its own line (2026-10-11): "Guilds - 100",
            // named the way the viewed faction's culture names them.
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            byte culture = world != null && world.IsCreated
                ? CultureConfig.GetCompletedCulture(
                    world.EntityManager, GameSettings.ViewFaction.Value)
                : Cultures.None;
            var split = _income.TerritorySplit;
            float Part(int part) => split != null ? split[part * TheWaningBorder.World.TerritoryIncomeSystem.ResCount + r] : 0f;
            const int PE = TheWaningBorder.World.TerritoryIncomeSystem.PartEmpty;
            const int PX = TheWaningBorder.World.TerritoryIncomeSystem.PartExtractor;
            const int PS = TheWaningBorder.World.TerritoryIncomeSystem.PartSurvey;
            const int PC = TheWaningBorder.World.TerritoryIncomeSystem.PartClaim;
            const int PF = TheWaningBorder.World.TerritoryIncomeSystem.PartFortress;

            // The extractor that works this resource's nodes.
            string extractorId = r == 0 ? "GatherersHut" : r == 1 ? "Mine" : r == 2 ? "VeilstoneMine" : null;
            // The capital: its own income plus its level's share, one line.
            float capital = (r == 0 ? _income.CapitalSupplies : 0f) + Part(PF);
            float otherBuildings = Pick(_income.Buildings, r) - (r == 0 ? _income.CapitalSupplies : 0f);

            var sb = _incomeSb;
            sb.Clear();
            sb.Append("<b>").Append(Loc.T(resource)).Append(": ")
              .Append(net > 0.5f ? "+" : "").Append(Mathf.RoundToInt(net)).Append(Loc.T("/min")).Append("</b>");
            Line(sb, Plural(CulturedName(culture, "Fortress")), capital);
            if (extractorId != null) Line(sb, Plural(CulturedName(culture, extractorId)), Part(PX));
            Line(sb, Loc.T("Guild surveys"), Part(PS));
            Line(sb, Loc.T("Territory"), Part(PC));
            Line(sb, Loc.T("Unworked nodes"), Part(PE));
            Line(sb, Loc.T("Other buildings"), otherBuildings);
            Line(sb, Loc.T("Caravans"), Pick(_income.Caravans, r));
            // One-off income of the last minute, by source — only the sources
            // that actually paid, so a faction never sees one it cannot have.
            if (_lumpyKnown)
                for (int s = 0; s < LumpySources.Length; s++)
                {
                    int got = Mathf.RoundToInt(_lumpy[s * 4 + r]);
                    if (got <= 0) continue;
                    sb.Append('\n').Append(Loc.T(LumpyNames[s])).Append(' ')
                      .Append(Loc.T("(last minute)")).Append(" - ").Append(got);
                }
            // The rate line under the amount carries no "/min" (2026-11-18):
            // the tooltip is where it says what the number is.
            return sb.ToString();
        }

        /// <summary>"Guilds - 100" / "Trade inputs - -60"; nothing for a
        /// source that rounds to zero.</summary>
        private static void Line(System.Text.StringBuilder sb, string name, float perMinute)
        {
            int v = Mathf.RoundToInt(perMinute);
            if (v == 0) return;
            sb.Append('\n').Append(name).Append(" - ").Append(v);
        }

        /// <summary>A building as this culture calls it: its level-1 level
        /// asset's name (the Alanthor Gatherer's Hut is the Guild, the
        /// capital the Fortress), else the catalog name (the Age 0 Shelter).
        /// The QUIET catalog lookup, not BuildingUpgradeConfig.LevelDef: that
        /// one logs an ERROR for an Alanthor ladder with no level asset, and
        /// the Veilstone Mine had none at the time — so merely hovering the veilstone figure put
        /// a false "[BuildingLevels] … VeilstoneMine" error in every Alanthor
        /// match log (2026-10-16).</summary>
        private static string CulturedName(byte culture, string buildingId)
        {
            if (TechCatalog.TryGetBuildingLevel(culture, buildingId, 1, out var lvl)
                && !string.IsNullOrEmpty(lvl.displayName)) return Loc.T(lvl.displayName);
            return Loc.T(TheWaningBorder.Core.DisplayNames.ForBuilding(buildingId));
        }

        /// <summary>"Guild" -> "Guilds"; a single capital stays singular.</summary>
        private static string Plural(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            if (name == Loc.T("Fortress") || name == Loc.T("Shelter")) return name;
            return name.EndsWith("s") ? name : name + "s";
        }

        private void RefreshReligion(EntityManager em, Faction faction)
        {
            int rp = TheWaningBorder.Economy.FactionReligionPointsHelper.GetBalance(em, faction);
            var (have, need) = TheWaningBorder.Economy.FactionReligionPointsHelper.PtsProgress(em, faction);
            StoresPanel.SetAmount(_stores.Religion, rp.ToString(), false);

            // THE STEADY RELIGION INCOME, per minute (2026-11-18): computed
            // from what the faction holds and the cadences on the configs the
            // paying systems read — nothing here is a number of its own.
            //  - a standing Temple: one POINT every templeSecondsPerPoint
            //    (TempleReligionSystem, FactionReligionPoints.asset);
            //  - each held monument: one POINT every secondsPerPoint
            //    (MonumentSystem, MonumentSystem.asset);
            //  - each held Sanctum: one whole RP every secondsPerPoint
            //    (SanctumSystem, SanctumSystem.asset).
            // Points become RP on the ladder, so they are divided by what the
            // NEXT Religion Point costs. Curse kills and sect-unit damage are
            // lumps, not a rate, and are left out.
            var rpCfg = TheWaningBorder.Economy.FactionReligionPointsHelper.Cfg;
            bool temple = TheWaningBorder.Economy.SectQuery.HasStandingTemple(em, faction);
            float templePts = temple && rpCfg != null
                ? 60f / Mathf.Max(1, rpCfg.templeSecondsPerPoint) : 0f;
            int monuments = MonumentsHeldBy(em, faction);
            var monCfg = TheWaningBorder.Entities.MonumentSystemConfig.I;
            float monumentPts = monuments > 0 && monCfg != null && monCfg.secondsPerPoint > 0f
                ? monuments * 60f / monCfg.secondsPerPoint : 0f;
            int sanctums = TheWaningBorder.Economy.SanctumSystem.HeldBy(faction);
            var sanCfg = TheWaningBorder.Economy.SanctumSystemConfig.I;
            float sanctumRp = sanctums > 0 && sanCfg != null && sanCfg.secondsPerPoint > 0f
                ? sanctums * 60f / sanCfg.secondsPerPoint : 0f;
            float rpPerMinute = sanctumRp + (need > 0 ? (templePts + monumentPts) / need : 0f);
            StoresPanel.SetRate(_stores.Religion, rpPerMinute, fractional: true, onlyWhenPositive: true);

            // Feraldis earn points by drawing blood: every kill and every
            // sacrifice, Altar or not (Religion.md §7).
            bool blood = CultureConfig.GetCompletedCulture(em, faction) == Cultures.Feraldis;
            var sb = _incomeSb;
            sb.Clear();
            sb.Append("<b>").Append(Loc.T("Religion Points")).Append(": ").Append(rp);
            if (rpPerMinute >= 0.05f)
                sb.Append("   +").Append(FormatRate(rpPerMinute)).Append(Loc.T("/min"));
            sb.Append("</b>");
            if (templePts > 0f)
                sb.Append('\n').Append(Loc.T("Temple of Ridan")).Append(" - ")
                  .Append(string.Format(Loc.T("{0} points/min"), FormatRate(templePts)));
            if (monumentPts > 0f)
                sb.Append('\n').Append(string.Format(Loc.T("Monuments held ({0})"), monuments)).Append(" - ")
                  .Append(string.Format(Loc.T("{0} points/min"), FormatRate(monumentPts)));
            if (sanctumRp > 0f)
                sb.Append('\n').Append(string.Format(Loc.T("Sanctums held ({0})"), sanctums)).Append(" - ")
                  .Append(string.Format(Loc.T("{0} RP/min"), FormatRate(sanctumRp)));
            sb.Append('\n').Append(string.Format(blood
                    ? Loc.T("Drawing blood pays points: every kill and every slave sacrificed. {0}/{1} toward the next Religion Point.")
                    : Loc.T("Killing curse units and other players' units, and clearing cursed ground, pay points — {0}/{1} toward the next Religion Point."),
                    have, need));
            sb.Append("\n<i>").Append(Loc.T("Spent on sect units, sect heroes and the Temple's trades.")).Append("</i>");
            _religionTip = sb.ToString();
        }

        /// <summary>"0.8" below ten, whole above — the rate line's format.</summary>
        private static string FormatRate(float v)
            => v < 10f
                ? (Mathf.Round(v * 10f) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                : Mathf.RoundToInt(v).ToString();


        /// <summary>How many monuments this faction holds right now.</summary>
        private static int MonumentsHeldBy(EntityManager em, Faction faction)
        {
            using var all = TheWaningBorder.Entities.Monument.All(em, Allocator.Temp);
            int n = 0;
            for (int i = 0; i < all.Length; i++)
                if (em.GetComponentData<MonumentState>(all[i]).Holder == faction) n++;
            return n;
        }
    }
}
