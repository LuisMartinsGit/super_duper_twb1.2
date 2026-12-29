// BacklogCheck.VaultAndTower.cs
// The two decisions of 2026-12-29 (Unification_Decisions_2026-10-03.md, 149 and 150), in a
// running match. Orders for BacklogCheck:
//   coffers <s>       what each bar of the Vault pays with 0 to 5 of its parts filled, at every level: by
//                     the rule, in the panel, and in the bank over <s> seconds. Paid in as a player does
//   tower             Watch Towers into Battle Towers by the button of the panel: price, time, sight,
//                     health, level, garrison and shots; too little money; taken back; on foreign ground
//   tower no          that this player is not offered it
//   press <object>    the button itself (Cell0..15), if it can be pressed
//   tip <object|off>  the hint of a button (Cell0..15) or a bar (Bar1..4), above the dock

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Buildings;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.World.Regions;

namespace TheWaningBorder.EditorTools
{
    public static partial class BacklogCheck
    {
        const string Wooden = "Lookout", Battle = "Alanthor_Tower", UpgradeButton = "Cell15";

        // ── 149: the Vault pays by the fifth ──────────────────────────────

        static IEnumerator Coffers(EntityManager em, float seconds)
        {
            var vault = Named(em, "VaultOfAlmierra", Me).FirstOrDefault();
            if (vault == Entity.Null) { _log.AppendLine("coffers: no Vault"); yield break; }

            // The rule alone: exactly n fifths, and one less paid in is one part less.
            int subs = VaultBars.SubBars, wrong = 0;
            for (int level = 1; level <= 3; level++)
            {
                var line = new StringBuilder($"coffers: level {level}, a minute with 0 to {subs} parts filled:");
                for (int bar = 0; bar < VaultStorage.Bars; bar++)
                {
                    int cap = VaultBars.CapacityOf(bar, level), all = VaultBars.IncomeOf(bar, level);
                    line.Append($"  bar {bar + 1} ({cap})");
                    for (int n = 0; n <= subs; n++)
                    {
                        var s = default(VaultStorage);
                        int at = (cap * n + subs - 1) / subs;
                        s.SetRes(bar, 2);
                        s.SetFill(bar, at);
                        int pays = VaultBars.IncomeNow(s, bar, level);
                        line.Append(" " + pays);
                        if (pays * subs != all * n) wrong++;
                        if (n == 0) continue;
                        s.SetFill(bar, at - 1);
                        if (VaultBars.IncomeNow(s, bar, level) * subs != all * (n - 1) || VaultBars.ToNextSubBar(s, bar, level) != 1) wrong++;
                    }
                }
                _log.AppendLine(line.ToString());
            }
            _log.AppendLine($"coffers: {wrong} of these are wrong");

            // The running match: a fifth at a time into the first bar.
            foreach (string t in new[] { VaultBars.SecondCoffer, VaultBars.ThirdCoffer, VaultBars.FourthCoffer })
                FactionResearchState.Instance.CompleteResearch(Me, t);
            CommandRouter.IssueVaultTransfer(em, vault, 0, 0, false);
            Bank(em, Cost.Of(supplies: 20000, iron: 20000, veilstone: 20000));
            SelectionSystem.ClearSelection();
            SelectionSystem.AddToSelection(vault);
            yield return new WaitForSeconds(1f);
            int step = VaultBars.CapacityOf(0, VaultBars.LevelOf(em, vault)) / subs;
            for (int n = 0; n <= subs; n++)
            {
                if (n > 0) CommandRouter.IssueVaultTransfer(em, vault, 2, step, true);
                yield return Paid(em, vault, $"bar 1, {n} parts", seconds);
                if (n == 2) yield return Screenshot("vault_two_fifths");
            }
            // One short of a part, then that one.
            CommandRouter.IssueVaultTransfer(em, vault, 3, VaultBars.CapacityOf(1, 1) * 2 / subs - 1, true);
            yield return Paid(em, vault, "and bar 2 one short of two parts", seconds);
            CommandRouter.IssueVaultTransfer(em, vault, 3, 1, true);
            yield return Paid(em, vault, "and that one", seconds);
            CommandRouter.IssueVaultTransfer(em, vault, 2, VaultBars.CapacityOf(2, 1) * 9 / 10, true);
            CommandRouter.IssueVaultTransfer(em, vault, 1, VaultBars.CapacityOf(3, 1) * 3 / subs, true);
            yield return Paid(em, vault, "and iron in bar 3 (nine tenths), supplies in bar 4 (three parts)", seconds);
            yield return Screenshot("vault_mixed");
            Level(em, vault, 2);
            yield return Paid(em, vault, "the same at level 2", seconds);
            Level(em, vault, 3);
            yield return Paid(em, vault, "the same at level 3", seconds);
            yield return Screenshot("vault_mixed_level3");
            var held = em.GetComponentData<VaultStorage>(vault);
            FactionEconomy.TryGetResources(em, Me, out var before);
            CommandRouter.IssueVaultTransfer(em, vault, 0, 0, false);
            yield return new WaitForSeconds(0.4f);
            FactionEconomy.TryGetResources(em, Me, out var after);
            _log.AppendLine($"coffers: taken out {held.PaidSupplies} supplies, {held.PaidIron} iron, {held.PaidVeilstone} veilstone; the bank has {after.Supplies - before.Supplies}, {after.Iron - before.Iron}, {after.Veilstone - before.Veilstone} more");
            yield return Paid(em, vault, "empty", seconds);
        }

        /// <summary>What the Vault should pay, what its panel says and what the bank gets of it.</summary>
        static IEnumerator Paid(EntityManager em, Entity vault, string what, float seconds)
        {
            yield return new WaitForSeconds(1.2f);
            float Got(int r) => EconomyLedger.LifetimeIncomeOf((int)Me, IncomeSource.VaultBar, r);
            VaultBars.TrickleFor(em, Me, out int sup, out int iron, out int veil);
            string panel = string.Join(" ", Enumerable.Range(0, VaultStorage.Bars).Select(i => $"[{Says("Value" + i)} {Says("Bonus" + i)}]"))
                + $", buttons iron {Says("Cell4")} veilstone {Says("Cell5")} supplies {Says("Cell6")}";
            float a = Got(0), b = Got(1), c = Got(2), t0 = SimClock.Now;
            yield return new WaitForSeconds(seconds);
            float minutes = (SimClock.Now - t0) / 60f;
            _log.AppendLine($"coffers: {what}: supplies / iron / veilstone a minute should be {sup} / {iron} / {veil}, the bank got "
                + $"{(Got(0) - a) / minutes:0} / {(Got(1) - b) / minutes:0} / {(Got(2) - c) / minutes:0}; panel {panel}");
        }

        /// <summary>The words of a piece of the panel, in the order they lie in it.</summary>
        static string Says(string name)
        {
            var g = GameObject.Find(name);
            if (g == null) return "-";
            string all = string.Join(" ", g.GetComponentsInChildren<TMP_Text>().Select(t => t.text).Where(t => !string.IsNullOrWhiteSpace(t)));
            return all == "" ? "''" : all;
        }

        static void Bank(EntityManager em, Cost to)
        {
            FactionEconomy.TryGetResources(em, Me, out var r);
            FactionEconomy.Spend(em, Me, Cost.Of(supplies: r.Supplies, iron: r.Iron, veilstone: r.Veilstone));
            FactionEconomy.Add(em, Me, to);
        }

        // ── hints ─────────────────────────────────────────────────────────

        // The panels' own affair, so not public.
        static readonly System.Type Tips = typeof(PlayerNotificationSystem).Assembly.GetType("TheWaningBorder.UI.Ingame.UITooltip"),
            TipSource = typeof(PlayerNotificationSystem).Assembly.GetType("TheWaningBorder.UI.Ingame.UITooltipSource");

        /// <summary>The hint is asked of the real pointer: here it is held still beside the button.</summary>
        static string Tip(string of)
        {
            var tip = (Behaviour)Object.FindFirstObjectByType(Tips, FindObjectsInactive.Include);
            if (tip == null) return "no hints here";
            tip.enabled = of == "off";
            if (of == "off") return null;
            string text = Hint(of);
            Tips.GetMethod("SetShown", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(tip, new object[] { text });
            var box = (RectTransform)Tips.GetField("_root", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(tip);
            var canvas = (RectTransform)tip.transform;
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, GameObject.Find(of).transform.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, new Vector2(at.x, Screen.height * 0.36f), null, out var local);
            box.pivot = new Vector2(0.5f, 0f);
            box.anchoredPosition = local + canvas.rect.size * 0.5f;
            return text.Replace("\n", " | ");
        }

        static string Press(string what)
        {
            var g = GameObject.Find(what);
            var button = g != null ? g.GetComponentInChildren<Button>() : null;
            if (button == null || !button.interactable) return "cannot be pressed";
            button.onClick.Invoke();
            return "pressed";
        }

        static string Hint(string of)
        {
            var g = GameObject.Find(of);
            var source = g != null ? g.GetComponentInChildren(TipSource) : null;
            return source != null && TipSource.GetField("Text").GetValue(source) is System.Func<string> text ? text() ?? "" : "";
        }

        // ── 150: a Watch Tower becomes a Battle Tower ─────────────────────

        static Entity Stand(EntityManager em, string id, Faction f, float3 at)
        {
            at.x = math.round(at.x / 2f) * 2f; at.z = math.round(at.z / 2f) * 2f;
            at.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(at.x, at.z);
            var e = BuildingFactory.Create(em, id, at, f);
            if (e != Entity.Null && em.HasComponent<UnderConstruction>(e)) em.RemoveComponent<UnderConstruction>(e);
            return e;
        }

        /// <summary>The upgrade button, or null when there is none.</summary>
        static Button Upgrade()
        {
            var g = GameObject.Find(UpgradeButton);
            return g != null ? g.GetComponentInChildren<Button>() : null;
        }

        static bool Runs(EntityManager em, Entity e) => em.Exists(e) && UpgradeBuildingCommandHelper.IsUpgradeQueued(em, e);

        static string About(EntityManager em, Entity e)
        {
            if (!em.Exists(e)) return "GONE";
            var h = em.GetComponentData<Health>(e);
            string s = $"{BuildingIds.Of(e, em)}, called '{TheWaningBorder.UI.Data.EntityInfoExtractor.GetDisplayInfo(e, em).Name}', {h.Value}/{h.Max} hp, sees {em.GetComponentData<LineOfSight>(e).Radius:0.#} m";
            if (em.HasComponent<BuildingUpgradeState>(e)) s += $", level {em.GetComponentData<BuildingUpgradeState>(e).Level}";
            if (em.HasComponent<BuildingRangedAttack>(e)) { var a = em.GetComponentData<BuildingRangedAttack>(e); s += $", shoots {a.MaxTargets} at {a.Range:0.#} m for {a.Damage} every {a.Cooldown:0.##} s"; }
            if (em.HasBuffer<WallGarrisonSlot>(e)) s += $", {em.GetBuffer<WallGarrisonSlot>(e).Length} places inside";
            if (em.HasComponent<PaidBuildCost>(e)) { var p = em.GetComponentData<PaidBuildCost>(e).Value; s += $", cost {p.Supplies} supplies {p.Iron} iron so far"; }
            return s + (em.HasComponent<LookoutTag>(e) ? ", watches" : "") + (em.HasComponent<WatchTowerTag>(e) ? ", is a tower" : "");
        }

        static IEnumerator Tower(EntityManager em, bool offered)
        {
            Cost a = BuildCosts.Get(Wooden), b = BuildCosts.Get(Battle);
            Cost price = Cost.Of(supplies: b.Supplies - a.Supplies, iron: b.Iron - a.Iron, veilstone: b.Veilstone - a.Veilstone);
            var towers = new List<Entity>();
            for (int i = 0; i < 3; i++) towers.Add(Stand(em, Wooden, Me, At(-9f + 9f * i, 0f)));
            for (int i = 0; i < 3; i++) em.AddComponentData(towers[i], new PaidBuildCost { Value = a });
            FactionEconomy.Add(em, Me, Cost.Of(supplies: 5000, iron: 5000, veilstone: 5000));
            HoldAt(At(0f, 0f), 34f, 45f);
            SelectionSystem.ClearSelection();
            SelectionSystem.AddToSelection(towers[0]);
            yield return new WaitForSeconds(3f);
            _log.AppendLine($"tower: stands: {About(em, towers[0])}");
            if (!offered)
            {
                _log.AppendLine($"tower: becomes '{BuildingConversion.TargetOf(em, towers[0])}' (nothing is right), a button is there: {Upgrade() != null}, "
                    + $"an order gives {UpgradeBuildingCommandHelper.Execute(em, towers[0])}");
                yield return Screenshot("tower_not_offered");
                yield break;
            }
            _log.AppendLine($"tower: the button: usable {Upgrade()?.interactable}, hint: {Hint(UpgradeButton).Replace("\n", " | ")}");
            yield return Screenshot("tower_button");
            Tip(UpgradeButton);
            yield return Screenshot("tower_hint");
            Tip("off");

            // Three selected, money for two, the first one half down.
            var said = new List<string>();
            void Heard(string m, bool error) => said.Add(m);
            PlayerNotificationSystem.Emitted += Heard;
            var hp = em.GetComponentData<Health>(towers[0]);
            hp.Value = hp.Max / 2;
            em.SetComponentData(towers[0], hp);
            foreach (var t in towers) SelectionSystem.AddToSelection(t);
            Bank(em, Cost.Of(supplies: price.Supplies * 2 + 60, iron: price.Iron * 2 + 60, veilstone: 0));
            yield return new WaitForSeconds(0.6f);
            FactionEconomy.TryGetResources(em, Me, out var r0);
            float t0 = SimClock.Now;
            Upgrade().onClick.Invoke();
            Upgrade().onClick.Invoke();                       // twice is not paid twice
            yield return new WaitForSeconds(0.4f);
            FactionEconomy.TryGetResources(em, Me, out var r1);
            _log.AppendLine($"tower: {price.Supplies} supplies and {price.Iron} iron each; three selected, money for two, pressed twice: {towers.Count(t => Runs(em, t))} began, "
                + $"the bank paid {r0.Supplies - r1.Supplies} and {r0.Iron - r1.Iron}; said: {string.Join(" / ", said)}");
            said.Clear();
            yield return new WaitForSeconds(5f);
            _log.AppendLine($"tower: after {SimClock.Now - t0:0.0} s: {About(em, towers[0])}");
            yield return Screenshot("tower_running");
            for (float until = Time.time + 60f; Time.time < until && towers.Any(t => Runs(em, t));) yield return null;
            _log.AppendLine($"tower: done after {SimClock.Now - t0:0.0} s (the asset says {TechCatalog.Building(Battle).buildTime:0.#})");
            foreach (var t in towers) _log.AppendLine($"tower:    {About(em, t)}");
            yield return new WaitForSeconds(1f);
            SelectionSystem.ClearSelection();
            SelectionSystem.AddToSelection(towers[0]);
            yield return new WaitForSeconds(0.6f);
            _log.AppendLine($"tower: its button now: {Hint(UpgradeButton).Split('\n')[0]}");
            yield return Screenshot("tower_done");

            // The third: ordered, taken back, ordered again with the others at level 2.
            int third = towers.FindIndex(t => em.HasComponent<LookoutTag>(t));
            Bank(em, Cost.Of(supplies: 3000, iron: 3000, veilstone: 3000));
            FactionEconomy.TryGetResources(em, Me, out r0);
            _log.AppendLine($"tower: ordered: {UpgradeBuildingCommandHelper.Execute(em, towers[third])}, once more: {UpgradeBuildingCommandHelper.Execute(em, towers[third])}");
            yield return new WaitForSeconds(2f);
            bool ran = Runs(em, towers[third]);
            CommandRouter.IssueCancelProduction(em, towers[third], 0);
            yield return new WaitForSeconds(0.4f);
            FactionEconomy.TryGetResources(em, Me, out r1);
            _log.AppendLine($"tower: it ran: {ran}, taken back: runs {Runs(em, towers[third])}, the bank is {r1.Supplies - r0.Supplies} supplies and {r1.Iron - r0.Iron} iron away from before; {About(em, towers[third])}");
            Level(em, towers[(third + 1) % 3], 2);
            SelectionSystem.ClearSelection();
            SelectionSystem.AddToSelection(towers[third]);
            yield return new WaitForSeconds(0.6f);
            _log.AppendLine($"tower: with level 2 in the land: {Hint(UpgradeButton).Replace("\n", " | ")}");
            Upgrade().onClick.Invoke();
            yield return new WaitForSeconds(1f);
            for (float until = Time.time + 60f; Time.time < until && Runs(em, towers[third]);) yield return null;
            foreach (var t in towers) _log.AppendLine($"tower:    {About(em, t)}");

            // Men go in, and it shoots.
            var men = Spawn(em, "Alanthor_Archer", 2, Me, -9f + 9f * third, -6f);
            foreach (var m in men) CommandRouter.IssueGarrisonWall(em, m, towers[third]);
            for (float until = Time.time + 20f; Time.time < until && em.GetBuffer<WallGarrisonSlot>(towers[third]).ToNativeArray(Unity.Collections.Allocator.Temp).ToArray().Count(s => s.Occupant != Entity.Null) < men.Count;) yield return null;
            int inside = em.GetBuffer<WallGarrisonSlot>(towers[third]).ToNativeArray(Unity.Collections.Allocator.Temp).ToArray().Count(s => s.Occupant != Entity.Null);
            var foes = Spawn(em, "Spearman", 4, Faction.Red, 0f, 14f);
            foreach (var f in foes) em.SetComponentData(f, new Health { Value = 100000, Max = 100000 });
            yield return new WaitForSeconds(3f);
            yield return Screenshot("tower_shoots");
            yield return new WaitForSeconds(7f);
            _log.AppendLine($"tower: {inside} of {men.Count} archers inside; {foes.Count} foes 14 m away lost {foes.Sum(f => 100000 - em.GetComponentData<Health>(f).Value)} health in 10 s");
            foreach (var f in foes) em.SetComponentData(f, new Health { Value = 0, Max = 1 });

            // It falls while it is being made over.
            var lost = Stand(em, Wooden, Me, At(18f, 0f));
            yield return new WaitForSeconds(0.5f);
            var told = UpgradeBuildingCommandHelper.Execute(em, lost);
            yield return new WaitForSeconds(3f);
            bool did = Runs(em, lost);
            em.SetComponentData(lost, new Health { Value = 0, Max = 1 });
            yield return new WaitForSeconds(4f);             // it takes 2 s to come down
            _log.AppendLine($"tower: one that falls in the middle of it: {told}, ran {did}, gone {!em.Exists(lost)}");

            // On ground that is not ours.
            float3 far = default;
            bool abroad = false;
            for (float out_ = 20f; out_ < 220f && !abroad; out_ += 4f)
            {
                far = At(0f, out_);
                abroad = TerritoryOwnership.TerritoryRefusal(em, Me, Battle, far.x, far.z) != PlacementRefusal.None;
            }
            if (!abroad) { _log.AppendLine("tower: no foreign ground on the way to the middle"); yield break; }
            var away = Stand(em, Wooden, Me, far);
            SelectionSystem.ClearSelection();
            SelectionSystem.AddToSelection(away);
            HoldAt(far, 34f, 45f);
            yield return new WaitForSeconds(1f);
            said.Clear();
            _log.AppendLine($"tower: on foreign ground: usable {Upgrade()?.interactable}, an order gives {UpgradeBuildingCommandHelper.Execute(em, away)}, hint: {Hint(UpgradeButton).Replace("\n", " | ")}");
            yield return Screenshot("tower_abroad");
            PlayerNotificationSystem.Emitted -= Heard;
        }
    }
}
