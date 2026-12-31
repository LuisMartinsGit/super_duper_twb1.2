// BacklogCheck.RunaiFortress.cs
// The Runai's Fortress (docs/Design/Age_1_Runai.md § 6.7, § 7.1; decision 153), in a running
// match. Orders for BacklogCheck:
//   cells                 what the sixteen buttons of the panel say, and which of them can be pressed
//   runai sand            Sandcutting: what every building costs before and after; what the bank pays for
//                         one, gets back for a site paid before and for one paid after, and what a repair costs
//   runai sight           Wayfinding: how far every building sees before and after, one finished later, one levelled
//   runai drop <s>        Scouting Balloons: one Scout stands, one walks up and down; which balloons hang where, how long
//   runai send            Send Balloon by its button: the aiming, the flight to the edge, what the fog gives up, the cooldown
//   runai shots           who shoots a balloon down, who leaves it alone; what buildings shoot first (decision 157)
//   runai trials          the Workers and their sling: health, shots, work before fighting, no chase, attack-move, a new one
//   runai ageup           (start age 0) the Shelter's buttons, then the Crossing, and what Workers and Scouts are after it
//   runai ai <s>          (expert) what the computer's Runai do with it, given the means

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
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Input;
using TheWaningBorder.Research;
using TheWaningBorder.Runai;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.World;
using TheWaningBorder.World.FogOfWar;
using TheWaningBorder.World.Regions;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.EditorTools
{
    public static partial class BacklogCheck
    {
        static string Cells()
        {
            var s = new StringBuilder();
            for (int i = 0; i < 16; i++)
            {
                var g = GameObject.Find("Cell" + i);
                var b = g != null ? g.GetComponentInChildren<Button>() : null;
                string hint = Hint("Cell" + i).Replace("\n", " | ");
                s.Append($"\n    row {i / 4 + 1} place {i % 4 + 1}: {(b == null || hint == "" ? "empty" : (b.interactable ? "usable" : "shut") + ", " + hint)}");
            }
            return s.ToString();
        }

        static IEnumerator RunaiFortress(EntityManager em, string[] a)
        {
            switch (a[1])
            {
                case "sand": return Sand(em);
                case "sight": return Sight(em);
                case "drop": return Drop(em, F(a[2]));
                case "send": return Send(em);
                case "shots": return Shots(em);
                case "trials": return Trials(em);
                case "ageup": return AgeUp(em);
                case "ai": return Ai(em, F(a[2]));
            }
            _log.AppendLine("runai: no " + a[1]);
            return Wait(0f);
        }

        /// <summary>Until it is so, for so many seconds of the match at most.</summary>
        static IEnumerator Until(System.Func<bool> so, float most) { for (float end = SimClock.Now + most; SimClock.Now < end && !so();) yield return null; }

        static string S(Cost c) => $"{c.Supplies}/{c.Iron}/{c.Veilstone}";

        /// <summary>What has gone out of the bank since the match began, whatever came in meanwhile.</summary>
        static float3 Out(EntityManager em)
        {
            FactionEconomy.TryGetResources(em, Me, out var r);
            float3 got = 0f;
            for (int i = 0; i < 3; i++) for (int s = 0; s < (int)IncomeSource.Count; s++) got[i] += EconomyLedger.LifetimeIncomeOf((int)Me, (IncomeSource)s, i);
            return got - new float3(r.Supplies, r.Iron, r.Veilstone);
        }

        /// <summary>Several of these at once, until the last is through.</summary>
        static IEnumerator Together(params IEnumerator[] all)
        {
            int left = all.Length;
            IEnumerator One(IEnumerator it) { yield return it; left--; }
            var rig = Object.FindFirstObjectByType<TheWaningBorder.CameraRig.CameraController>(FindObjectsInactive.Include);
            foreach (var a in all) rig.StartCoroutine(One(a));
            for (float until = Time.realtimeSinceStartup + 150f; left > 0 && Time.realtimeSinceStartup < until;) yield return null;
            if (left > 0) _log.AppendLine($"{left} OF THEM NEVER CAME TO AN END");
        }

        /// <summary>Open, even places with nothing on them, this far from each other and from every building.</summary>
        static List<float3> Spots(EntityManager em, int n, float apart)
        {
            var grid = PassabilityGrid.Instance;
            TerrainUtility.GetPlayableBounds(out var min, out var max);
            var taken = All(em, typeof(BuildingTag), typeof(LocalTransform)).Select(e => Pos(em, e)).ToList();
            var found = new List<float3>();
            float3 home = Pos(em, Home(em));
            var all = new List<float3>();
            for (float x = min.x + 24f; x < max.x - 24f; x += 7f) for (float z = min.y + 24f; z < max.y - 24f; z += 7f) all.Add(TerrainUtility.SnapToTerrain(new float3(x, 0f, z)));
            foreach (var p in all.OrderBy(p => math.distance(p, home)))
            {
                if (found.Count >= n) break;
                if (taken.Any(t => math.distance(t.xz, p.xz) < 42f) || found.Any(t => math.distance(t.xz, p.xz) < apart)) continue;
                bool ok = true;
                for (float dx = -14f; ok && dx <= 14f; dx += 3.5f)
                    for (float dz = -14f; ok && dz <= 14f; dz += 3.5f)
                    {
                        var q = TerrainUtility.SnapToTerrain(p + new float3(dx, 0f, dz));
                        ok = grid.IsPassable(grid.WorldToCell(q)) && math.abs(q.y - p.y) < 3f;
                    }
                if (ok) found.Add(p);
            }
            return found;
        }

        /// <summary>Everyone SpawnAt put on the map, who are not to be taken for the ones a building trained.</summary>
        static readonly HashSet<Entity> _placed = new();

        /// <summary>Units as a building would let them out, with the techs their side has.</summary>
        static List<Entity> SpawnAt(EntityManager em, string id, int n, Faction f, float3 at)
        {
            var list = new List<Entity>();
            for (int i = 0; i < n; i++)
            {
                var e = UnitFactory.Create(em, id, TerrainUtility.SnapToTerrain(at + new float3((i - (n - 1) * 0.5f) * 2.2f, 0f, 0f)), f);
                if (e == Entity.Null) continue;
                AsTried(em, e, id);
                TechEffectSystem.ApplyCompletedTechEffects(em, e, f);
                AlanthorActiveHelper.ApplySpawnPassives(em, e, f, id);
                list.Add(e); _placed.Add(e);
            }
            return list;
        }

        static void Fall(EntityManager em, IEnumerable<Entity> all) { foreach (var e in all) if (em.Exists(e) && em.HasComponent<Health>(e)) em.SetComponentData(e, new Health { Value = 0, Max = 1 }); }

        // ── Sandcutting ───────────────────────────────────────────────────

        static float3 Legal(string id, float3 near)
        {
            for (float r = 0f; r < 60f; r += 4f)
                for (float t = 0f; t < 360f; t += r < 1f ? 360f : 240f / r)
                {
                    var p = near + new float3(r * math.cos(math.radians(t)), 0f, r * math.sin(math.radians(t)));
                    p = TerrainUtility.SnapToTerrain(new float3(math.round(p.x / 2f) * 2f, 0f, math.round(p.z / 2f) * 2f));
                    if (WorkerCommandPanel.EvaluateNow(id, p) == PlacementRefusal.None) return p;
                }
            return new float3(float.NaN);
        }

        static IEnumerator Sand(EntityManager em)
        {
            var ids = BuildCosts.AllBuildingIds.Where(id => !CommandRouter.CultureRefusesBuilding(em, id, Me)).Distinct().ToList();
            var was = ids.ToDictionary(id => id, id => BuildCosts.For(em, Me, id));
            Bank(em, Cost.Of(supplies: 9000, iron: 9000, veilstone: 9000));

            // One paid at the old price, one at the new, both taken back; and a repair at each.
            string what = "Barracks";
            float3 one = Legal(what, At(-10f, -8f));
            var said = new List<string>();
            IEnumerator Place(float3 at, string when)
            {
                float3 o = Out(em);
                bool ok = CommandRouter.IssuePlaceBuilding(em, what, at, Me);
                yield return new WaitForSeconds(0.5f);
                _log.AppendLine($"sand: {what} {when}: ordered {ok}, the bank paid {Out(em) - o}");
            }
            Entity At_(float3 p) => All(em, typeof(PaidBuildCost), typeof(FactionTag), typeof(LocalTransform)).Where(e => Of(em, e) == Me && math.distance(Pos(em, e).xz, p.xz) < 2f).FirstOrDefault();
            IEnumerator Back(float3 at, string when)
            {
                var e = At_(at);
                if (e == Entity.Null) { _log.AppendLine($"sand: {when}: NOTHING THERE"); yield break; }
                var paid = em.GetComponentData<PaidBuildCost>(e).Value;
                FactionEconomy.TryGetResources(em, Me, out var r0);
                CommandRouter.IssueDelete(em, e);
                yield return new WaitForSeconds(0.3f);
                FactionEconomy.TryGetResources(em, Me, out var r1);
                _log.AppendLine($"sand: {when} taken back: it was paid {S(paid)}, the bank has {r1.Supplies - r0.Supplies}/{r1.Iron - r0.Iron}/{r1.Veilstone - r0.Veilstone} more, gone {!em.Exists(e)}");
            }
            IEnumerator Mend(string when)
            {
                var hurt = Stand(em, "Barracks", Me, At(16f, 2f));
                yield return new WaitForSeconds(1f);
                var h = em.GetComponentData<Health>(hurt); int max = h.Max; h.Value = max / 2; em.SetComponentData(hurt, h);
                var men = Spawn(em, RunaiWorker.Id, 4, Me, 16f, -7f);
                float3 o = Out(em);
                foreach (var m in men) CommandRouter.IssueRepair(em, m, hurt);
                yield return Until(() => em.GetComponentData<Health>(hurt).Value >= em.GetComponentData<Health>(hurt).Max, 120f);
                h = em.GetComponentData<Health>(hurt);
                _log.AppendLine($"sand: a Barracks repaired {when} from {max / 2} to {h.Value} of {h.Max}: it cost {Out(em) - o}");
                em.SetComponentData(hurt, new Health { Value = 0, Max = 1 });
                foreach (var m in men) em.SetComponentData(m, new Health { Value = 0, Max = 1 });
                yield return new WaitForSeconds(3f);
            }

            Time.timeScale = 3f;
            yield return Mend("before");
            Time.timeScale = 1f;
            yield return Place(one, "before");
            FactionResearchState.Instance.CompleteResearch(Me, Sandcutting.Tech);
            yield return new WaitForSeconds(0.5f);
            int wrong = 0;
            var line = new StringBuilder();
            foreach (var id in ids)
            {
                Cost b = was[id], n = BuildCosts.For(em, Me, id);
                if (b.Supplies + b.Iron + b.Veilstone == 0) { line.Append($" {id} FREE;"); continue; }
                bool ok = math.abs(n.Supplies - b.Supplies * 0.75f) <= 1f && math.abs(n.Iron - b.Iron * 0.75f) <= 1f && math.abs(n.Veilstone - b.Veilstone * 0.75f) <= 1f;
                if (!ok) wrong++;
                line.Append($" {id} {S(b)} -> {S(n)}{(ok ? "" : " WRONG")};");
            }
            _log.AppendLine($"sand: {ids.Count} buildings, {wrong} not a quarter cheaper:{line}");
            float3 two = Legal(what, At(10f, -8f));
            yield return Place(two, "after");
            yield return Back(one, "the one from before");
            yield return Back(two, "the one from after");
            Time.timeScale = 3f;
            yield return Mend("after");
            Time.timeScale = 1f;
        }

        // ── Wayfinding ────────────────────────────────────────────────────

        static IEnumerator Sight(EntityManager em)
        {
            var mine = All(em, typeof(BuildingTag), typeof(FactionTag), typeof(LineOfSight)).Where(e => Of(em, e) == Me).ToList();
            foreach (var (id, i) in new[] { "Barracks", "Hut", "Runai_Arrowyard", "TempleOfRidan" }.Select((x, i) => (x, i))) mine.Add(Stand(em, id, Me, At(-18f + 12f * i, 0f)));
            var site = BuildingFactory.Create(em, "Barracks", TerrainUtility.SnapToTerrain(At(0f, 14f)), Me);
            if (!em.HasComponent<UnderConstruction>(site)) em.AddComponentData(site, new UnderConstruction { Progress = 0f, Total = 5f });
            yield return new WaitForSeconds(1.5f);
            var was = mine.ToDictionary(e => e, e => em.GetComponentData<LineOfSight>(e).Radius);
            float wasSite = em.GetComponentData<LineOfSight>(site).Radius;
            FactionResearchState.Instance.CompleteResearch(Me, WayfindingTech.Tech);
            yield return new WaitForSeconds(0.5f);
            _log.AppendLine("sight: " + string.Join("; ", mine.Select(e => { float n = em.GetComponentData<LineOfSight>(e).Radius; return $"{Id(em, e)} {was[e]:0.##} -> {n:0.##}{(math.abs(n - was[e] * 1.05f) > 0.02f ? " WRONG" : "")}"; })));
            float then = em.GetComponentData<LineOfSight>(site).Radius;
            Finish(em);
            yield return Until(() => !em.HasComponent<UnderConstruction>(site), 20f);
            yield return new WaitForSeconds(0.5f);
            _log.AppendLine($"sight: a Barracks being built saw {wasSite:0.##}, with the tech {then:0.##}, finished {em.GetComponentData<LineOfSight>(site).Radius:0.##} (the asset says {TechCatalog.Building("Barracks").lineOfSight:0.##})");
            var made = Stand(em, "Hut", Me, At(12f, 14f));
            yield return new WaitForSeconds(1f);
            _log.AppendLine($"sight: a Hut put there afterwards without having been a site sees {em.GetComponentData<LineOfSight>(made).Radius:0.##}");
            var home = Home(em);
            for (int l = 2; l <= 3; l++)
            {
                Level(em, home, l);
                yield return new WaitForSeconds(0.5f);
                _log.AppendLine($"sight: the Fortress at level {l} sees {em.GetComponentData<LineOfSight>(home).Radius:0.##}");
            }
        }

        // ── Scouting Balloons ─────────────────────────────────────────────

        static List<Entity> Balloons(EntityManager em, Faction f)
            => All(em, typeof(ScoutBalloon), typeof(FactionTag), typeof(Health)).Where(e => Of(em, e) == f && em.GetComponentData<Health>(e).Value > 0).ToList();

        static IEnumerator Drop(EntityManager em, float seconds)
        {
            var still = Spawn(em, RunaiScout.Id, 1, Me, -16f, 0f)[0];
            var walks = Spawn(em, RunaiScout.Id, 1, Me, 16f, 0f)[0];
            Time.timeScale = 4f;
            yield return new WaitForSeconds(20f);
            _log.AppendLine($"drop: before the tech {Balloons(em, Me).Count} balloons after 20 s");
            FactionResearchState.Instance.CompleteResearch(Me, ScoutBalloonSystem.Tech);
            float t0 = SimClock.Now;
            var born = new Dictionary<Entity, (float t, float3 p, bool still)>();
            var life = new Dictionary<Entity, float>();
            int most = 0; bool out_ = false; bool shot = false;
            while (SimClock.Now < t0 + seconds)
            {
                var now = Balloons(em, Me);
                most = math.max(most, now.Count);
                foreach (var b in now)
                    if (!born.ContainsKey(b)) born[b] = (SimClock.Now - t0, Pos(em, b), math.distance(Pos(em, b), Pos(em, still)) < math.distance(Pos(em, b), Pos(em, walks)));
                foreach (var b in born.Keys) if (!now.Contains(b) && !life.ContainsKey(b)) life[b] = SimClock.Now - t0 - born[b].t;
                if (!em.HasComponent<DesiredDestination>(walks) || em.GetComponentData<DesiredDestination>(walks).Has == 0)
                {
                    out_ = !out_;
                    CommandRouter.IssueMove(em, walks, At(16f, out_ ? 55f : 0f));
                    yield return new WaitForSeconds(1f);
                }
                if (!shot && now.Count >= 4)
                {
                    shot = true;
                    Time.timeScale = 1f;
                    HoldAt(At(4f, 22f), 60f, 45f);
                    yield return new WaitForSeconds(2.5f);
                    yield return Screenshot("drop_hanging");
                    HoldAt(Pos(em, now[0]), 24f, 45f);
                    yield return Screenshot("drop_close");
                    Time.timeScale = 4f;
                }
                yield return null;
            }
            Time.timeScale = 1f;
            string Of_(bool s) => string.Join(", ", born.Where(b => b.Value.still == s).OrderBy(b => b.Value.t).Select(b => $"{b.Value.t:0.0} s"));
            _log.AppendLine($"drop: {seconds} s with it: the one that walks left some at {Of_(false)}; the one that stands at {Of_(true)}; at most {most} at once; they lasted {string.Join(", ", life.OrderBy(l => born[l.Key].t).Select(l => $"{l.Value:0.0}"))} s; "
                + $"a balloon sees {(Balloons(em, Me).Select(b => em.GetComponentData<LineOfSight>(b).Radius).DefaultIfEmpty(0f).First()):0.#} m, population {FactionEconomyText(em)}");
        }

        static string FactionEconomyText(EntityManager em)
        {
            using var q = em.CreateEntityQuery(typeof(FactionPopulation), typeof(FactionTag));
            using var e = q.ToEntityArray(Unity.Collections.Allocator.Temp);
            foreach (var x in e) if (Of(em, x) == Me) { var p = em.GetComponentData<FactionPopulation>(x); return p.Current + "/" + p.Max; }
            return "?";
        }

        // ── Send Balloon ──────────────────────────────────────────────────

        static readonly BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        /// <summary>The skill's button on the units' panel, by what is written on it.</summary>
        static GameObject SkillButton(string name)
        {
            for (int i = 0; i < 12; i++)
            {
                var g = GameObject.Find("Skill" + i);
                if (g != null && g.GetComponentsInChildren<TMP_Text>().Any(t => t.text.Contains(name))) return g;
            }
            return null;
        }

        static IEnumerator Send(EntityManager em)
        {
            var scout = Spawn(em, RunaiScout.Id, 1, Me, 0f, 0f)[0];
            SelectionSystem.ClearSelection();
            SelectionSystem.AddToSelection(scout);
            HoldAt(At(0f, 6f), 45f, 45f);
            yield return new WaitForSeconds(1.5f);
            var button = SkillButton("Send Balloon");
            if (button == null) { _log.AppendLine("send: NO BUTTON"); yield return Screenshot("send_no_button"); yield break; }
            _log.AppendLine($"send: the button says {string.Join(" / ", button.GetComponentsInChildren<TMP_Text>().Select(t => t.text).Where(t => t != ""))}; hint: {Hint(button.name).Replace("\n", " | ")}");
            Tip(button.name);
            yield return Screenshot("send_button");
            Tip("off");
            button.GetComponentInChildren<Button>().onClick.Invoke();
            yield return new WaitForSeconds(0.3f);
            _log.AppendLine($"send: pressed; aiming {GroundTargeting.IsActive}");

            // The real pointer is left alone: the aiming is asked to be over a point toward the middle of the map.
            float3 from = Pos(em, scout), aim = At(6f, 22f);
            var tool = Object.FindFirstObjectByType<GroundTargeting>();
            tool.enabled = false;
            var ring = (Component)typeof(GroundTargeting).GetField("_ring", Hidden).GetValue(tool);
            TheWaningBorder.Rendering.GroundDecals.Place((UnityEngine.Rendering.Universal.DecalProjector)ring, aim, 48f);
            typeof(GroundTargeting).GetMethod("ShowWay", Hidden).Invoke(tool, new object[] { aim });
            yield return Screenshot("send_aiming");
            string refused = ((GroundTargeting.Refusal)typeof(GroundTargeting).GetField("_refusal", Hidden).GetValue(tool))?.Invoke(aim);
            var go = (System.Action<float3>)typeof(GroundTargeting).GetField("_onConfirm", Hidden).GetValue(tool);

            var fog = FogOfWarManager.Instance;
            float3 way = math.normalize(new float3(aim.x - from.x, 0f, aim.z - from.z)), side = new float3(way.z, 0f, -way.x);
            TerrainUtility.GetPlayableBounds(out var min, out var max);
            float edge = math.min(way.x > 0f ? (max.x - from.x) / way.x : (min.x - from.x) / way.x, way.z > 0f ? (max.y - from.z) / way.z : (min.y - from.z) / way.z);
            float Seen(float off)
            {
                int n = 0, all = 0;
                for (float d = 40f; d < edge; d += 4f)
                {
                    var p = from + way * d + side * off;
                    if (p.x < min.x || p.z < min.y || p.x > max.x || p.z > max.y) continue;
                    all++;
                    if (fog != null && fog.IsRevealed(Me, p)) n++;
                }
                return all == 0 ? 0f : 100f * n / all;
            }
            string Strip() => string.Join(", ", new[] { -30f, -20f, 0f, 20f, 30f }.Select(o => $"{o:0} m aside {Seen(o):0}%"));
            _log.AppendLine($"send: refusal of the point: {refused ?? "none"}; {edge:0} m to the edge of the map that way; explored before: {Strip()}");

            GroundTargeting.Cancel();
            tool.enabled = true;
            go(aim);
            float t0 = SimClock.Now;
            yield return Until(() => Balloons(em, Me).Count > 0, 5f);
            var b = Balloons(em, Me).FirstOrDefault();
            if (b == Entity.Null) { _log.AppendLine("send: NONE FLIES"); yield break; }
            float began = SimClock.Now;
            int slot = Enumerable.Range(0, UnitAbilities.Count).First(s => em.GetComponentData<UnitAbilities>(scout).Get(s) == AbilityCatalog.IndexOf(RunaiScout.SendBalloon));
            _log.AppendLine($"send: it left {began - t0:0.00} s after the click; the cooldown is {AbilityQuery.CooldownRemaining(em, scout, slot):0.0} s; the Scout walks on: ordered to");
            CommandRouter.IssueMove(em, scout, At(-20f, 0f));
            float off = 0f, last = 0f, faced = 0f; float3 end = from; byte byItself = 0; float next = 0f; int pic = 0; float highest = float.MinValue, lowest = float.MaxValue;
            while (em.Exists(b) && em.GetComponentData<Health>(b).Value > 0)
            {
                end = Pos(em, b);
                float3 d = end - from; last = math.dot(d, way); off = math.max(off, math.abs(math.dot(d, side)));
                faced = math.dot(math.mul(em.GetComponentData<LocalTransform>(b).Rotation, new float3(0f, 0f, 1f)), way);
                highest = math.max(highest, end.y); lowest = math.min(lowest, end.y);
                HoldAt(end + new float3(0f, 6f, 0f), 34f, 45f);
                if (SimClock.Now - began >= next && pic < 4) { next += 9f; pic++; yield return Screenshot("send_flight" + pic); }
                yield return null;
            }
            float took = SimClock.Now - began;
            if (em.Exists(b)) byItself = em.GetComponentData<ScoutBalloon>(b).Ended;
            _log.AppendLine($"send: it flew {last:0.#} m in {took:0.0} s ({last / took:0.0#} m a second, the asset says {TechCatalog.Unit(RunaiScoutBalloon.Id).speed}), at most {off:0.##} m off its line, facing its way {faced:0.00}, over ground between {lowest:0.0} and {highest:0.0} m; "
                + $"ended by itself {byItself} at ({end.x:0.0}, {end.z:0.0}); the map ends at ({min.x:0},{min.y:0})..({max.x:0},{max.y:0})");
            yield return new WaitForSeconds(3f);
            _log.AppendLine($"send: 3 s later it is gone: {!em.Exists(b)}; explored now: {Strip()}; the Scout is {math.distance(Pos(em, scout), from):0} m from where it stood");
            HoldAt(At(0f, 6f), 45f, 45f);
            yield return new WaitForSeconds(0.5f);
            button = SkillButton("Send Balloon");
            _log.AppendLine($"send: the button now: {(button == null ? "GONE" : string.Join(" / ", button.GetComponentsInChildren<TMP_Text>().Select(t => t.text).Where(t => t != "")))}; a second order now goes through: {CommandRouter.IssueUnitAbilitySlot(em, scout, slot, Entity.Null, aim)}");
            yield return Screenshot("send_cooldown");
            float left = AbilityQuery.CooldownRemaining(em, scout, slot);
            Time.timeScale = 4f;
            yield return Until(() => AbilityQuery.CooldownRemaining(em, scout, slot) <= 0f, left + 10f);
            Time.timeScale = 1f;
            int had = Balloons(em, Me).Count;
            CommandRouter.IssueUnitAbilitySlot(em, scout, slot, Entity.Null, Pos(em, scout));           // at its own feet
            yield return new WaitForSeconds(1f);
            var second = Balloons(em, Me).FirstOrDefault();
            _log.AppendLine($"send: ready again {SimClock.Now - t0:0} s after the first; aimed at its own feet: {Balloons(em, Me).Count - had} more, heading {(second == Entity.Null ? "-" : em.GetComponentData<ScoutBalloon>(second).Heading.ToString())}");
            foreach (var x in Balloons(em, Me)) em.SetComponentData(x, new Health { Value = 0, Max = 1 });
        }

        // ── From Age 0 ────────────────────────────────────────────────────

        static IEnumerator AgeUp(EntityManager em)
        {
            Bank(em, Cost.Of(supplies: 9000, iron: 9000, veilstone: 9000));
            string Men() => string.Join(", ", All(em, typeof(UnitTypeId), typeof(FactionTag), typeof(LocalTransform)).Where(e => Of(em, e) == Me).GroupBy(e => Id(em, e)).OrderBy(g => g.Key).Select(g => $"{g.Count()} {g.Key}"));
            string About(Entity e) => !em.Exists(e) ? "GONE" : $"{Id(em, e)} {em.GetComponentData<Health>(e).Value}/{em.GetComponentData<Health>(e).Max} hp, damage {em.GetComponentData<Damage>(e).Value}, look {em.GetComponentData<PresentationId>(e).Id}, leaves balloons {em.HasComponent<ScoutBalloonDrop>(e)}, abilities [{Skills(em, e)}]";
            IEnumerator Panel(string when)
            {
                SelectionSystem.ClearSelection();
                SelectionSystem.AddToSelection(Home(em));
                yield return new WaitForSecondsRealtime(0.8f);
                _log.AppendLine($"ageup: the panel {when}:{Cells()}");
            }
            yield return Panel("in Age 0");
            FactionResearchState.Instance.CompleteResearch(Me, "ArmedScouts");
            yield return new WaitForSeconds(0.3f);
            var w = Named(em, "Worker", Me).ToList();
            var s = Named(em, "Scout", Me).ToList();
            var hurt = em.GetComponentData<Health>(w[0]); hurt.Value = 30; em.SetComponentData(w[0], hurt);
            _log.AppendLine($"ageup: before: {Men()}; a Worker {About(w[0])}; a Scout {About(s[0])}");

            string id = "ThessarasCrossing";
            float3 spot = Legal(id, At(0f, 0f));
            bool placed = CommandRouter.IssuePlaceBuilding(em, id, spot, Me);
            yield return new WaitForSeconds(0.5f);
            Entity Site() => All(em, typeof(PaidBuildCost), typeof(FactionTag), typeof(LocalTransform)).FirstOrDefault(e => Of(em, e) == Me && math.distance(Pos(em, e).xz, spot.xz) < 2f);
            foreach (var x in w) CommandRouter.IssueBuild(em, x, Site(), id, spot);
            Time.timeScale = 4f;
            bool Begun(Entity e) => e != Entity.Null && em.HasComponent<UnderConstruction>(e) && em.GetComponentData<UnderConstruction>(e).Progress > 0f;
            yield return Until(() => Begun(Site()), 40f);
            // Two of each are being trained when it is done.
            foreach (string t in new[] { "Worker", "Scout", "Worker", "Scout" }) CommandRouter.IssueTrain(em, Home(em), t);
            yield return new WaitForSeconds(0.5f);
            if (Begun(Site())) { var u = em.GetComponentData<UnderConstruction>(Site()); u.Progress = math.max(u.Progress, u.Total - 0.5f); em.SetComponentData(Site(), u); }
            yield return Until(() => CultureConfig.GetCompletedCulture(em, Me) == Cultures.Runai, 30f);
            yield return new WaitForSeconds(0.5f);
            _log.AppendLine($"ageup: placed {placed}; culture {CultureConfig.GetCompletedCulture(em, Me)} (Runai is {Cultures.Runai}); now: {Men()}; the same Worker {About(w[0])}; the same Scout {About(s[0])}");
            var had = Named(em, RunaiWorker.Id, Me).Concat(Named(em, RunaiScout.Id, Me)).ToList();
            yield return Until(() => Named(em, RunaiWorker.Id, Me).Concat(Named(em, RunaiScout.Id, Me)).Count() >= had.Count + 4, 100f);
            var fresh = Named(em, RunaiWorker.Id, Me).Concat(Named(em, RunaiScout.Id, Me)).Where(e => !had.Contains(e)).ToList();
            _log.AppendLine($"ageup: what was in the queue: {Men()}; " + string.Join("; ", fresh.GroupBy(e => Id(em, e)).Select(g => About(g.First()))));
            Time.timeScale = 1f;
            yield return Panel("after it");
            HoldAt(Pos(em, s[0]), 16f, 45f);
            yield return new WaitForSecondsRealtime(1f);
            yield return Screenshot("ageup");
        }

        static string Skills(EntityManager em, Entity e)
        {
            if (!em.HasComponent<UnitAbilities>(e)) return "";
            var a = em.GetComponentData<UnitAbilities>(e);
            return string.Join(", ", Enumerable.Range(0, UnitAbilities.Count).Select(i => a.Get(i)).Where(i => i >= 0 && AbilityCatalog.Get(i) != null).Select(i => AbilityCatalog.Get(i).Name));
        }

        // ── The computer's ────────────────────────────────────────────────

        static readonly ComponentType[] QT_Balloons = { ComponentType.ReadOnly<ScoutBalloon>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<LocalTransform>() };
        static CachedEntityQuery QC_Balloons;

        static IEnumerator Ai(EntityManager em, float seconds)
        {
            var it = Faction.Red;
            FactionEconomy.Add(em, it, Cost.Of(supplies: 20000, iron: 20000, veilstone: 20000));
            var learnt = new Dictionary<string, float>();
            var seen = new HashSet<Entity>();
            var sent = new List<string>();
            int left = 0, shotDown = 0;
            float t0 = SimClock.Now;
            Time.timeScale = 8f;
            while (SimClock.Now < t0 + seconds)
            {
                foreach (string t in new[] { "Runai_ScoutingBalloons", Sandcutting.Tech, WayfindingTech.Tech, DesertTrials.Tech })
                    if (!learnt.ContainsKey(t) && FactionResearchState.Instance.HasResearched(it, t)) learnt[t] = SimClock.Now;
                using (var all = QC_Balloons.Get(em, QT_Balloons).ToEntityArray(Unity.Collections.Allocator.Temp))
                    foreach (var b in all)
                    {
                        if (Of(em, b) != it) continue;
                        var what = em.GetComponentData<ScoutBalloon>(b);
                        if (seen.Add(b)) { if (what.Hangs) left++; else sent.Add($"{SimClock.Now:0} s from ({Pos(em, b).x:0},{Pos(em, b).z:0}) heading ({what.Heading.x:0.0},{what.Heading.z:0.0})"); }
                    }
                yield return null;
            }
            Time.timeScale = 1f;
            var workers = Named(em, RunaiWorker.Id, it).ToList();
            _log.AppendLine($"ai: {seconds:0} s from {t0:0}: sent {sent.Count}: {string.Join("; ", sent)}");
            _log.AppendLine($"ai: left behind {left}; learnt: {string.Join(", ", learnt.Select(k => $"{k.Key} at {k.Value:0} s"))}");
            _log.AppendLine($"ai: {workers.Count} Workers, {workers.Count(w => em.HasComponent<ArcherTag>(w))} with a sling; {Named(em, RunaiScout.Id, it).Count()} Scouts; {Named(em, "Worker", it).Count() + Named(em, "Scout", it).Count()} still of Age 0");
        }

        // ── Who shoots at one ─────────────────────────────────────────────

        static IEnumerator Shots(EntityManager em)
        {
            // Units: three of a kind, 8 m from where it hangs. Buildings: one, 11 m from it. Each at a place of its own, all at once.
            var units = new[] { ("Runai_Skirmisher", true), ("Runai_Slinger", true), ("Runai_SunArcher", true), ("Runai_HorseArcher", true), ("Runai_WarWagon", true), ("Alanthor_Archer", true), ("Alanthor_Crossbowman", true),
                ("Runai_DuneGuard", false), ("Runai_CamelLancer", false), ("Runai_SiegeCaravan", false), ("Runai_SkyBarge", false), ("Alanthor_Trebuchet", false), ("Alanthor_BatteringRam", false), ("Litharch", false) };
            var buildings = new[] { "Hut", "Lookout", "Barracks", "FiendstoneKeep", "Alanthor_Tower", "Fortress", EmplacedBallista.Id };
            var spots = Spots(em, units.Length + buildings.Length, 62f);
            if (spots.Count < units.Length + buildings.Length) _log.AppendLine($"shots: only {spots.Count} places for {units.Length + buildings.Length}");
            var at = 0;
            var rows = new List<IEnumerator>();
            foreach (var (id, should) in units) if (at < spots.Count) rows.Add(ShotsOf(em, id, should, spots[at++]));
            foreach (string id in buildings) if (at < spots.Count) rows.Add(ShotsFrom(em, id, spots[at++]));
            yield return Together(rows.ToArray());
        }

        static IEnumerator ShotsOf(EntityManager em, string id, bool should, float3 at)
        {
            if (!TechCatalog.TryGetUnit(id, out _)) { _log.AppendLine($"shots: no {id}"); yield break; }
            var b = RunaiScoutBalloon.Leave(em, at, Faction.Red);
            int full = em.GetComponentData<Health>(b).Value, low = full;
            var men = SpawnAt(em, id, 3, Me, at + new float3(0f, 0f, -8f));
            float t0 = SimClock.Now, first = -1f;
            bool aimed = false;
            while (SimClock.Now < t0 + 12f && em.Exists(b) && em.GetComponentData<Health>(b).Value > 0)
            {
                int h = em.GetComponentData<Health>(b).Value;
                if (h < full && first < 0f) first = SimClock.Now - t0;
                low = math.min(low, h);
                aimed |= men.Any(m => em.Exists(m) && em.HasComponent<Target>(m) && em.GetComponentData<Target>(m).Value == b);
                yield return null;
            }
            bool Down() => !em.Exists(b) || em.GetComponentData<Health>(b).Value <= 0 && em.GetComponentData<ScoutBalloon>(b).Ended == 0;
            float after = SimClock.Now - t0;
            string told = "";
            if (!Down())
            {
                // Not by itself: and when it is told to?
                foreach (var m in men) CommandRouter.IssueAttack(em, m, b);
                yield return Until(Down, 9f);
                told = $"; told to attack it: {(Down() ? "SHOT DOWN" : "nothing, " + em.GetComponentData<Health>(b).Value + "/" + full)}";
            }
            bool asItShould = (told == "") == should && !told.Contains("SHOT");
            _log.AppendLine($"shots: {id}{(asItShould ? "" : " (NOT AS THE RULES SAY)")}: " + (told == "" ? $"shot down after {after:0.0} s, first hit after {first:0.0} s" : $"left alone for 12 s ({low}/{full}), aimed at it {aimed}") + told);
            Fall(em, men.Append(b));
        }

        /// <summary>A building shoots at whoever comes first, at a balloon only when nobody else is in reach
        /// (or the player says so), and at a Sky Barge like at any soldier.</summary>
        static IEnumerator ShotsFrom(EntityManager em, string id, float3 at)
        {
            var house = id == EmplacedBallista.Id ? EmplacedBallista.Create(em, TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(at), Me) : Stand(em, id, Me, at);
            if (house == Entity.Null) { _log.AppendLine($"shots: no {id}"); yield break; }
            yield return new WaitForSeconds(1f);
            bool arms = em.HasComponent<BuildingRangedAttack>(house) || em.HasComponent<EmplacedEngineTag>(house);
            Entity Foe(string what, float off)
            {
                var e = SpawnAt(em, what, 1, Faction.Red, at + new float3(0f, 0f, off))[0];
                em.SetComponentData(e, new Health { Value = 5000, Max = 5000 });
                CommandRouter.IssueHoldPosition(em, e, CommandSource.AI);
                return e;
            }
            int Lost(Entity e, int of) => em.Exists(e) ? of - em.GetComponentData<Health>(e).Value : of;

            // The balloon hangs nearer than the soldier: he is shot, it is not.
            var b = RunaiScoutBalloon.Leave(em, at + new float3(0f, 0f, 9f), Faction.Red);
            int full = em.GetComponentData<Health>(b).Value;
            var foe = Foe("Spearman", 12f);
            yield return Until(() => false, 7f);
            int soldier = Lost(foe, 5000), spared = Lost(b, full);
            // Told to shoot it, it does.
            if (em.HasComponent<BuildingTag>(house) && arms) CommandRouter.IssueBuildingAttack(em, house, b);
            else if (arms) CommandRouter.IssueAttack(em, house, b);
            yield return Until(() => !arms || Lost(b, full) > 0, 5f);
            int told = Lost(b, full);
            // By itself, with nobody else there.
            Fall(em, new[] { foe, b });
            yield return Until(() => false, 4f);
            var c = RunaiScoutBalloon.Leave(em, at + new float3(0f, 0f, 9f), Faction.Red);
            float t0 = SimClock.Now;
            int hit = 0;      // by shots: its hour takes it down as well
            yield return Until(() => { if (!em.Exists(c) || em.GetComponentData<ScoutBalloon>(c).Ended == 0) hit = Lost(c, full); return Lost(c, full) >= full; }, 14f);
            bool down = hit >= full;
            float after = SimClock.Now - t0;
            Fall(em, new[] { c });
            // And a Sky Barge.
            var barge = Foe("Runai_SkyBarge", 11f);
            yield return Until(() => false, 6f);
            int hull = Lost(barge, 5000);
            // An engine on a wall is a unit: it takes whoever is nearest, a balloon too.
            bool first = em.HasComponent<EmplacedEngineTag>(house) || soldier > 0 && spared == 0;
            bool right = arms ? first && told > 0 && hit > 0 && hull > 0 : soldier == 0 && told == 0 && hit == 0 && hull == 0;
            _log.AppendLine($"shots: {id} (shoots {arms}){(right ? "" : " NOT AS THE RULES SAY")}: with a soldier behind a balloon he lost {soldier} and it {spared} of {full}; told to shoot it: {told}; alone it is {(down ? $"down after {after:0.0} s" : $"lost {hit} in {after:0.0} s")}; a Sky Barge lost {hull}");
            Fall(em, new[] { house, barge });
        }

        // ── Desert Trials ─────────────────────────────────────────────────

        static IEnumerator Trials(EntityManager em)
        {
            var spots = Spots(em, 5, 50f);
            if (spots.Count < 5) { _log.AppendLine("trials: no room"); yield break; }
            // What they are before it, in one place; then everything at once.
            var w = SpawnAt(em, RunaiWorker.Id, 3, Me, spots[0]);
            var near = Post(em, spots[0] + new float3(0f, 0f, 7f));
            yield return Until(() => false, 5f);
            _log.AppendLine($"trials: before: {AboutWorker(em, w[0])}; a foe 7 m off lost {Lost(em, near)} in 5 s");
            var hurt = em.GetComponentData<Health>(w[1]); hurt.Value = 35; em.SetComponentData(w[1], hurt);
            FactionResearchState.Instance.CompleteResearch(Me, DesertTrials.Tech);
            float t0 = SimClock.Now;
            yield return new WaitForSeconds(0.3f);
            _log.AppendLine($"trials: with it: {AboutWorker(em, w[0])}; one that had 35 of 70: {AboutWorker(em, w[1])}");
            yield return Until(() => Lost(em, near) > 0, 8f);
            _log.AppendLine($"trials: the first stone lands {SimClock.Now - t0:0.0} s after");
            Bank(em, Cost.Of(supplies: 9000, iron: 9000, veilstone: 9000));
            yield return Together(Standing(em, w, near, spots[0]), Working(em), Marching(em, spots[1]), Trained(em), Duel(em, "Spearman", spots[2]), Duel(em, "Alanthor_Worker", spots[3]), Duel(em, "Runai_Skirmisher", spots[4]));
        }

        /// <summary>A Militia man who stands there, takes everything and does nothing.</summary>
        static Entity Post(EntityManager em, float3 at)
        {
            var f = SpawnAt(em, "Spearman", 1, Faction.Red, at)[0];
            em.SetComponentData(f, new Health { Value = 100000, Max = 100000 });
            em.SetComponentData(f, new Damage { Value = 0 });
            CommandRouter.IssueHoldPosition(em, f, CommandSource.AI);
            return f;
        }

        static int Lost(EntityManager em, Entity f) => em.Exists(f) ? 100000 - em.GetComponentData<Health>(f).Value : -1;

        static string AboutWorker(EntityManager em, Entity w)
        {
            var h = em.GetComponentData<Health>(w);
            return $"{h.Value}/{h.Max} hp, damage {em.GetComponentData<Damage>(w).Value}, {(em.HasComponent<ArcherTag>(w) ? $"shoots {em.GetComponentData<ArcherState>(w).MaxRange:0.#} m every {em.GetComponentData<AttackCooldown>(w).Cooldown:0.##} s" : "no sling")}";
        }

        /// <summary>Idle ones: how much they do, that they stay, and one that is told to.</summary>
        static IEnumerator Standing(EntityManager em, List<Entity> w, Entity near, float3 at)
        {
            HoldAt(at + new float3(0f, 0f, 3f), 20f, 45f);
            var stood = w.Select(x => Pos(em, x)).ToArray();
            string Moved() => string.Join(", ", w.Select((x, i) => math.distance(Pos(em, x), stood[i]).ToString("0.0")));
            int l0 = Lost(em, near); float t0 = SimClock.Now;
            for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(0.55f); yield return Screenshot("trials_sling" + i); }
            yield return Until(() => SimClock.Now - t0 >= 10f, 10f);
            _log.AppendLine($"trials: three idle Workers do {(Lost(em, near) - l0) / (SimClock.Now - t0):0.0} damage a second to a Militia man 7 m off; they moved {Moved()} m");
            // Out of reach, inside its sight: no chase.
            var far = Post(em, at + new float3(0f, 0f, -12f));
            Fall(em, new[] { near });
            yield return Until(() => false, 7f);
            _log.AppendLine($"trials: a foe 12 m off, in sight: lost {Lost(em, far)} in 7 s; they moved {Moved()} m");
            CommandRouter.IssueAttack(em, w[0], far);
            yield return Until(() => Lost(em, far) > 0, 12f);
            _log.AppendLine($"trials: told to: hits it after a walk of {math.distance(Pos(em, w[0]), stood[0]):0.0} m, from {math.distance(Pos(em, w[0]), Pos(em, far)):0.0} m");
            Fall(em, w.Append(far));
        }

        /// <summary>Before its own capital: one that shoots is told to build, one is sent off.</summary>
        static IEnumerator Working(EntityManager em)
        {
            var w = SpawnAt(em, RunaiWorker.Id, 2, Me, At(0f, 0f));
            var foe = Post(em, At(0f, 6f));
            yield return Until(() => w.All(x => em.GetComponentData<Target>(x).Value == foe), 8f);
            bool both = w.All(x => em.GetComponentData<Target>(x).Value == foe);
            float3 spot = Legal("Hut", At(14f, -8f));
            bool placed = CommandRouter.IssuePlaceBuilding(em, "Hut", spot, Me);
            yield return new WaitForSeconds(0.5f);
            var site = All(em, typeof(PaidBuildCost), typeof(FactionTag), typeof(LocalTransform)).FirstOrDefault(e => Of(em, e) == Me && math.distance(Pos(em, e).xz, spot.xz) < 2f);
            if (site == Entity.Null) { _log.AppendLine($"trials: NO SITE (placed {placed} at {spot})"); yield break; }
            float t0 = SimClock.Now;
            var from = Pos(em, w[1]);
            CommandRouter.IssueBuild(em, w[0], site, "Hut", spot);
            CommandRouter.IssueMove(em, w[1], At(-14f, -6f));
            yield return new WaitForSeconds(0.4f);
            bool lets = em.GetComponentData<Target>(w[0]).Value == Entity.Null, goes = em.GetComponentData<Target>(w[1]).Value == Entity.Null;
            yield return Until(() => SimClock.Now - t0 > 5f, 6f);
            _log.AppendLine($"trials: both shot at a foe {both}; one is sent off: lets go at once {goes}, {math.distance(from, Pos(em, w[1])):0.0} m away after 5 s");
            Entity Built() => All(em, typeof(BuildingTag), typeof(FactionTag), typeof(LocalTransform)).FirstOrDefault(e => Of(em, e) == Me && math.distance(Pos(em, e).xz, spot.xz) < 2f);
            yield return Until(() => { var x = Built(); return x != Entity.Null && !em.HasComponent<UnderConstruction>(x); }, 45f);
            var done = Built();
            _log.AppendLine($"trials: the other is told to build: lets go at once {lets}, the Hut stands {done != Entity.Null && !em.HasComponent<UnderConstruction>(done)} after {SimClock.Now - t0:0.0} s");
            Fall(em, w.Append(foe));
        }

        /// <summary>On an attack-move past somebody who stands beside the way.</summary>
        static IEnumerator Marching(EntityManager em, float3 at)
        {
            var w = SpawnAt(em, RunaiWorker.Id, 1, Me, at + new float3(0f, 0f, -14f))[0];
            var foe = Post(em, at);
            CommandRouter.IssueAttackMove(em, w, at + new float3(0f, 0f, 13f));
            yield return Until(() => Lost(em, foe) > 0, 14f);
            float from = math.distance(Pos(em, w), Pos(em, foe));
            em.SetComponentData(foe, new Health { Value = 0, Max = 1 });
            yield return Until(() => em.GetComponentData<LocalTransform>(w).Position.z > at.z + 11f, 14f);
            _log.AppendLine($"trials: on an attack-move past a foe: first hit from {from:0.0} m; when the foe is dead it walks on to {math.distance(Pos(em, w).xz, (at + new float3(0f, 0f, 13f)).xz):0.0} m from where it was sent");
            Fall(em, new[] { w });
        }

        static IEnumerator Trained(EntityManager em)
        {
            var had = Named(em, RunaiWorker.Id, Me).ToList();
            CommandRouter.IssueTrain(em, Home(em), RunaiWorker.Id);
            bool Fresh(Entity e) => !had.Contains(e) && !_placed.Contains(e);
            yield return Until(() => Named(em, RunaiWorker.Id, Me).Any(Fresh), 45f);
            yield return new WaitForSeconds(0.4f);
            var fresh = Named(em, RunaiWorker.Id, Me).FirstOrDefault(Fresh);
            _log.AppendLine("trials: one trained afterwards: " + (fresh == Entity.Null ? "NONE CAME" : AboutWorker(em, fresh)));
        }

        /// <summary>One against one that comes for him from 12 m away.</summary>
        static IEnumerator Duel(EntityManager em, string who, float3 at)
        {
            var a = SpawnAt(em, RunaiWorker.Id, 1, Me, at)[0];
            var b = SpawnAt(em, who, 1, Faction.Red, at + new float3(0f, 0f, 12f))[0];
            CommandRouter.IssueAttack(em, b, a, CommandSource.AI);
            yield return Until(() => Health(em, a) <= 0 || Health(em, b) <= 0, 45f);
            _log.AppendLine($"trials: one Worker against one {who} that comes for him: he has {Health(em, a)} left, the other {Health(em, b)}");
            Fall(em, new[] { a, b });
        }

        static int Health(EntityManager em, Entity e) => em.Exists(e) && em.HasComponent<Health>(e) ? math.max(0, em.GetComponentData<Health>(e).Value) : 0;
    }
}
