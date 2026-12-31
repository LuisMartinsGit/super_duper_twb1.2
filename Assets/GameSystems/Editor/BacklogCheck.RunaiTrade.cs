// BacklogCheck.RunaiTrade.cs
// The Runai caravans (docs/Design/Age_1_Runai.md § 3.2-3.4, § 7.2, § 8.1; decision 154), in a running
// match. Orders for BacklogCheck:
//   trade set <metres> ...       Thessara's Crossing beside home, and a post with a road about that long for each figure
//                                (Trading Post, Mine, Sanctuary, and round again)
//   trade list                   every caravan: cargo, road, pay, where it drives, its soldiers
//   trade pick <what>            selects crossing | post | mine | sanctuary | cart [n] | carts | hero | called; the camera goes there
//   trade income <s>             what the caravans were to bring by the panel, and what the bank got
//   trade columns                the Crossing's plus and minus: who carries what before and after
//   trade road                   a right-click on another post, and on the Crossing: which road the caravan has then
//   trade call <cart|hero>       The Call by its button: who comes, when they are selected, that they obey, when they go back
//   trade quiet                  the other sides' computer players are switched off: nothing disturbs what is measured after it
//   trade raid <unit> <n>        enemies fall on a caravan: how far its soldiers go, whether they come back, what is lost and got

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Issuing;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Input;
using TheWaningBorder.Runai;
using TheWaningBorder.UI.Data;

namespace TheWaningBorder.EditorTools
{
    public static partial class BacklogCheck
    {
        static IEnumerator Trade(EntityManager em, string[] a)
        {
            switch (a[1])
            {
                case "set": return TradeSet(em, a.Skip(2).Select(F).ToArray());
                case "list": _log.AppendLine("caravans" + Carts(em)); return Wait(0f);
                case "pick": return Pick(em, a[2], a.Length > 3 ? int.Parse(a[3]) : 0);
                case "income": return TradeIncome(em, F(a[2]));
                case "columns": return Columns(em);
                case "road": return NewRoad(em);
                case "call": return TheCall(em, a[2] == "hero");
                case "raid": return Raid(em, a[2], int.Parse(a[3]));
                case "quiet": return Quiet(em);
            }
            _log.AppendLine("trade: no " + a[1]);
            return Wait(0f);
        }

        /// <summary>Nobody plays the others any more: what is measured now is not disturbed.</summary>
        static IEnumerator Quiet(EntityManager em)
        {
            var brains = All(em, typeof(TheWaningBorder.AI.AIBrain)).ToList();
            foreach (var b in brains) em.DestroyEntity(b);
            _log.AppendLine($"trade quiet: {brains.Count} computer player(s) switched off");
            yield break;
        }

        static List<RunaiFleetSlot> Slots(EntityManager em, Faction f)
        {
            var l = new List<RunaiFleetSlot>();
            if (RunaiFleet.TryGetSlots(em, f, out var b)) for (int i = 0; i < b.Length; i++) l.Add(b[i]);
            return l;
        }

        static string Called_(EntityManager em, Entity e) => e == Entity.Null || !em.Exists(e) ? "nothing" : EntityInfoExtractor.GetDisplayInfo(e, em).Name;

        static string Carts(EntityManager em)
        {
            var s = new StringBuilder();
            var slots = Slots(em, Me);
            RunaiFleet.ExpectedPerMinute(em, Me, out float su, out float ir, out float ve);
            s.Append($" {slots.Count} of {RunaiFleet.Size(Me)}, home is {Called_(em, RunaiFleet.HomeOf(em, Me))}, together a minute {su:0}/{ir:0}/{ve:0}");
            for (int i = 0; i < slots.Count; i++)
            {
                if (!RunaiFleet.TryDescribe(em, slots[i].Caravan, out var c)) { s.Append($"\n    {i}: not on the road, will carry {slots[i].Good}"); continue; }
                s.Append($"\n    {i}: {(c.Loading ? $"loading {c.Loaded:0.00}" : "carries")} {c.Good} (next {c.Next}), road {c.Road:0} m to {Called_(em, c.Post)}{(c.PostChosen ? " by order" : "")}, "
                    + $"drives to {Called_(em, c.To)}, pays {c.Pays}, {c.PerMinute:0} a minute, soldiers {c.Soldiers}/{c.Squad} ({c.Called} called), at {Pos(em, slots[i].Caravan):0}, "
                    + $"speed {em.GetComponentData<MoveSpeed>(slots[i].Caravan).Value:0.0}, {em.GetComponentData<Health>(slots[i].Caravan).Value} hp");
            }
            return s.ToString();
        }

        static IEnumerator TradeSet(EntityManager em, float[] roads)
        {
            if (!All(em, typeof(ThessarasCrossingTag), typeof(FactionTag)).Any(e => Of(em, e) == Me))
            {
                var at = Legal("ThessarasCrossing", At(-14f, -14f));
                if (float.IsNaN(at.x)) at = At(-18f, -10f);
                Stand(em, "ThessarasCrossing", Me, at);
            }
            yield return new WaitForSeconds(1.5f);
            float3 home = Pos(em, RunaiFleet.HomeOf(em, Me));
            string[] kinds = { "GatherersHut", "Mine", "Runai_Sanctuary" };
            var spots = Spots(em, 60, 16f);
            for (int i = 0; i < roads.Length; i++)
            {
                float want = roads[i];
                if (spots.Count == 0) { _log.AppendLine("trade set: NO ROOM"); break; }
                var best = spots.OrderBy(p => math.abs(RunaiFleet.Road(p, home) - want)).First();
                spots.RemoveAll(p => math.distance(p, best) < 20f);
                var e = Stand(em, kinds[i % kinds.Length], Me, best);
                yield return null;
                _log.AppendLine($"trade set: {Called_(em, e)} at {best:0}, asked {want:0} m, the road is {RunaiFleet.Road(best, home):0} m, a trip pays {RunaiFleet.Pay(RunaiFleet.Road(best, home)) * RunaiFleet.LoadMultiplier(Me):0}, a post: {RunaiFleet.IsPost(em, e, Me)}");
            }
        }

        static IEnumerator Pick(EntityManager em, string what, int n)
        {
            var carts = Slots(em, Me).Select(s => s.Caravan).Where(c => RunaiFleet.IsCaravan(em, c)).ToList();
            var of = what switch
            {
                "crossing" => All(em, typeof(ThessarasCrossingTag), typeof(FactionTag)).Where(e => Of(em, e) == Me).Take(1),
                "post" => All(em, typeof(GathererHutTag), typeof(FactionTag)).Where(e => Of(em, e) == Me).Skip(n).Take(1),
                "mine" => All(em, typeof(MineTag), typeof(FactionTag)).Where(e => Of(em, e) == Me).Skip(n).Take(1),
                "sanctuary" => All(em, typeof(RunaiSanctuaryTag), typeof(FactionTag)).Where(e => Of(em, e) == Me).Skip(n).Take(1),
                "cart" => carts.Skip(n).Take(1),
                "carts" => carts,
                "hero" => All(em, typeof(HeroLevel), typeof(FactionTag)).Where(e => Of(em, e) == Me).Skip(n).Take(1),
                "called" => All(em, typeof(RunaiEscort), typeof(FactionTag)).Where(e => Of(em, e) == Me && em.GetComponentData<RunaiEscort>(e).Called > 0f),
                _ => Enumerable.Empty<Entity>(),
            };
            var list = of.ToList();
            SelectionSystem.ClearSelection();
            foreach (var e in list) SelectionSystem.AddToSelection(e);
            if (list.Count == 0) { _log.AppendLine($"trade pick {what}: NOBODY"); yield break; }
            HoldAt(Pos(em, list[0]), 30f, 45f);
            yield return new WaitForSeconds(0.6f);
            _log.AppendLine($"trade pick {what}: {list.Count} selected, the first is {Called_(em, list[0])}");
        }

        static float3 Traded(EntityManager em)
        {
            float3 got = 0f;
            for (int i = 0; i < 3; i++) got[i] = EconomyLedger.LifetimeIncomeOf((int)Me, IncomeSource.Trade, i);
            return got;
        }

        static IEnumerator TradeIncome(EntityManager em, float seconds)
        {
            RunaiFleet.ExpectedPerMinute(em, Me, out float s0, out float i0, out float v0);
            float3 a = Traded(em); float t0 = SimClock.Now;
            yield return new WaitForSeconds(seconds);
            RunaiFleet.ExpectedPerMinute(em, Me, out float s1, out float i1, out float v1);
            float minutes = (SimClock.Now - t0) / 60f;
            float3 got = (Traded(em) - a) / minutes;
            _log.AppendLine($"trade income over {minutes:0.0} minutes: shown {s0:0}/{i0:0}/{v0:0} then {s1:0}/{i1:0}/{v1:0}, got {got.x:0}/{got.y:0}/{got.z:0} a minute; together shown {s1 + i1 + v1:0}, got {math.csum(got):0}" + Carts(em));
        }

        static string Shares(EntityManager em) => string.Join(" / ", new[] { CaravanGood.Supplies, CaravanGood.Iron, CaravanGood.Veilstone }.Select(g => RunaiFleet.CountOf(em, Me, g)));

        static IEnumerator Columns(EntityManager em)
        {
            yield return Pick(em, "crossing", 0);
            foreach (var name in new[] { "MoreIron", "MoreIron", "MoreIron", "MoreIron", "MoreIron", "FewerIron", "MoreSupplies", "FewerVeilstone", "FewerVeilstone", "FewerVeilstone" })
            {
                var g = GameObject.Find(name);
                var b = g != null ? g.GetComponentInChildren<Button>() : null;
                string before = Shares(em);
                bool can = b != null && b.interactable;
                if (can) b.onClick.Invoke();
                yield return new WaitForSeconds(0.5f);
                _log.AppendLine($"trade columns: {name} {(b == null ? "MISSING" : can ? "pressed" : "shut")}: supplies / iron / veilstone {before} -> {Shares(em)}");
            }
            foreach (var name in new[] { "MoreSupplies", "CarrySupplies", "FewerSupplies" }) _log.AppendLine($"    {name}: " + Hint(name).Replace("\n", " | "));
        }

        static IEnumerator NewRoad(EntityManager em)
        {
            yield return Pick(em, "cart", 0);
            var cart = Slots(em, Me)[0].Caravan;
            var orders = new SelectionOrders(em, () => SelectionSystem.CurrentSelection);
            var posts = new List<Entity>(); RunaiFleet.PostsOf(em, Me, posts);
            var home = RunaiFleet.HomeOf(em, Me);
            foreach (var to in posts.Concat(new[] { home }))
            {
                string hint = orders.CaravanHoverHint(to);
                bool took = orders.TryCaravanOrder(to);
                yield return new WaitForSeconds(0.5f);
                var s = Slots(em, Me)[0];
                _log.AppendLine($"trade road: {Called_(em, to)}: '{hint}', taken {took}; its road is to {Called_(em, s.Post)}, by order {s.PostChosen}");
            }
        }

        static IEnumerator TheCall(EntityManager em, bool hero)
        {
            yield return Pick(em, hero ? "hero" : "cart", 0);
            if (SelectionSystem.CurrentSelection.Count == 0) yield break;
            var caster = SelectionSystem.CurrentSelection[0];
            yield return new WaitForSeconds(0.4f);
            _log.AppendLine($"trade call: {Called_(em, caster)} could call {RunaiTradeSystem.CallableBy(em, caster)}" + (hero ? "" : Cells()));
            // A caravan's button is a cell of the grid, a hero's a skill.
            Button button = null;
            if (!hero) button = GameObject.Find("Cell4")?.GetComponentInChildren<Button>();
            else
                foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (t.name.Length == 6 && t.name.StartsWith("Skill") && t.GetComponentsInChildren<TMPro.TMP_Text>().Any(x => x.text == "The Call")) button = t.GetComponentInChildren<Button>();
            if (button == null || !button.interactable) { _log.AppendLine("trade call: NO BUTTON TO PRESS"); yield break; }
            button.onClick.Invoke();
            float t0 = SimClock.Now;
            var men = new List<Entity>();
            IEnumerable<Entity> Called() => All(em, typeof(RunaiEscort), typeof(FactionTag)).Where(e => Of(em, e) == Me && em.GetComponentData<RunaiEscort>(e).Called > 0f);
            yield return Until(() => Called().Any(), 3f);
            men.AddRange(Called());
            yield return new WaitForSeconds(0.4f);
            _log.AppendLine($"trade call: {men.Count} came after {SimClock.Now - t0:0.00} s, selected now {SelectionSystem.CurrentSelection.Count}: "
                + string.Join(", ", SelectionSystem.CurrentSelection.GroupBy(e => Called_(em, e)).Select(g => g.Key + " x" + g.Count())));
            if (men.Count == 0) yield break;
            yield return Screenshot(hero ? "called_by_hero" : "called_by_cart");
            // They walk where they are told.
            float3 from = Pos(em, men[0]), to = from + new float3(18f, 0f, 6f);
            foreach (var m in men) CommandRouter.IssueMove(em, m, to);
            yield return new WaitForSeconds(7f);
            var alive = men.Where(em.Exists).ToList();
            _log.AppendLine($"trade call: told to go {math.distance(from, to):0} m, {alive.Count} are now {alive.Select(m => math.distance(Pos(em, m).xz, to.xz)).DefaultIfEmpty(-1f).Average():0.0} m from there on average; seconds left {alive.Select(m => em.GetComponentData<RunaiEscort>(m).Called).DefaultIfEmpty(-1f).Max():0}");
            float pace = Time.timeScale;
            Time.timeScale = Mathf.Max(pace, 6f);              // the rest of the minute is only waited for
            yield return Until(() => !Called().Any(), 70f);
            _log.AppendLine($"trade call: over after {SimClock.Now - t0:0} s");
            yield return new WaitForSeconds(14f);
            Time.timeScale = pace;
            var slots = Slots(em, Me);
            _log.AppendLine("trade call: 14 s later they are from their caravans: " + string.Join(", ", men.Where(em.Exists).Select(m =>
            {
                int k = em.GetComponentData<RunaiEscort>(m).Slot;
                return k >= 0 && k < slots.Count && em.Exists(slots[k].Caravan) ? math.distance(Pos(em, m).xz, Pos(em, slots[k].Caravan).xz).ToString("0") + " m" : "no caravan";
            })) + $"; to be commanded: {men.Where(em.Exists).Count(m => !em.HasComponent<NotControllableTag>(m))}");
        }

        static IEnumerator Raid(EntityManager em, string id, int n)
        {
            yield return Pick(em, "cart", 0);
            var cart = Slots(em, Me)[0].Caravan;
            if (!RunaiFleet.TryDescribe(em, cart, out var c)) { _log.AppendLine("trade raid: NO CARAVAN"); yield break; }
            var head = em.GetComponentData<RunaiCaravan>(cart).Heading;
            var foes = SpawnAt(em, id, n, Faction.Red, Pos(em, cart) + new float3(head.x, 0f, head.y) * 26f);
            foreach (var f in foes) CommandRouter.IssueAttack(em, f, cart);
            var men = All(em, typeof(RunaiEscort), typeof(FactionTag)).Where(e => Of(em, e) == Me && em.GetComponentData<RunaiEscort>(e).Slot == 0).ToList();
            FactionEconomy.TryGetResources(em, Faction.Red, out var r0);
            float t0 = SimClock.Now, far = 0f, fought = -1f, stood = 0f;
            float3 last = Pos(em, cart);
            bool shot = false;
            while (SimClock.Now < t0 + 90f && em.Exists(cart) && foes.Any(f => em.Exists(f) && em.GetComponentData<Health>(f).Value > 0))
            {
                float3 at = Pos(em, cart);
                if (math.distance(at, last) < 0.02f) stood += Time.deltaTime;
                last = at;
                foreach (var m in men) if (em.Exists(m)) far = math.max(far, math.distance(Pos(em, m).xz, at.xz));
                if (fought < 0f && men.Any(m => em.Exists(m) && em.GetComponentData<Target>(m).Value != Entity.Null)) fought = SimClock.Now - t0;
                if (fought >= 0f && !shot) { shot = true; HoldAt(at, 30f, 45f); yield return new WaitForSeconds(1.5f); yield return Screenshot("raid"); }
                yield return null;
            }
            FactionEconomy.TryGetResources(em, Faction.Red, out var r1);
            _log.AppendLine($"trade raid: {n} {id} on a caravan with {men.Count} soldiers ({c.Pays} {c.Good}): first at grips after {fought:0.0} s, the farthest went {far:0} m, it stood {stood:0} s, over after {SimClock.Now - t0:0} s; "
                + $"soldiers left {men.Count(em.Exists)}, enemies left {foes.Count(em.Exists)}, the caravan {(em.Exists(cart) ? "stands with " + em.GetComponentData<Health>(cart).Value + " hp" : "IS LOST")}; red's bank {r1.Supplies - r0.Supplies}/{r1.Iron - r0.Iron}/{r1.Veilstone - r0.Veilstone} more");
            Fall(em, foes);
            yield return new WaitForSeconds(12f);
            _log.AppendLine("trade raid: 12 s later" + Carts(em));
        }
    }
}
