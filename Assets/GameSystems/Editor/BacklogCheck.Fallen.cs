// BacklogCheck.Fallen.cs
// Whom Revive and The Great Rewind bring back, and the map of them (docs/Design/Sects.md § 4,
// decision 158), and what a Feraldis sect building costs (decision 156), in a running match.
// Orders for BacklogCheck:
//   fallen lists          how many of each side may return right now
//   fallen who            one of every unit there is dies: who is remembered
//   fallen back           Revive long after they died: how many, who first, how whole, each once; on ground built
//                         over since, from a wall-walk, out of the air, and a man of Age 0
//   fallen map <level> [name] [bare] [real]   the spell aimed over three battlefields, by its button; pictures
//                         (bare: no interface; real: with those who have died in this match, not with made up ones)
//   fallen set <json>     other settings of the map for this session, e.g. {"reach":7}
//   fallen load <n>       <n> dead, more falling, while it is aimed: how long a frame takes
//   fallen rewind         The Great Rewind with 260 dead: who returns, how long it takes, a picture
//   fallen ai             the computer's own cast, and where
//   fallen pay            (Feraldis) the four sect buildings: asked, paid, given back

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Navigation;
using TheWaningBorder.Rendering;
using TheWaningBorder.Research;
using TheWaningBorder.Sects;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.World;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.EditorTools
{
    public static partial class BacklogCheck
    {
        static IEnumerator FallenCheck(EntityManager em, string[] a)
        {
            switch (a[1])
            {
                case "lists": Lists(em); return Wait(0f);
                case "who": return Who(em);
                case "back": return Back(em);
                case "map": return DeadMap(em, a.Length > 2 ? int.Parse(a[2]) : 3, a.Length > 3 ? a[3] : "fallen", a.Contains("bare"), a.Contains("real"));
                case "set": JsonUtility.FromJsonOverwrite(a[2], TheWaningBorder.Core.Settings.ComponentConfig.Require<FallenMapConfig>()); return Wait(0f);
                case "load": return Load(em, int.Parse(a[2]));
                case "rewind": return Rewind(em);
                case "ai": return AiRevive(em);
                case "pay": return Pay(em);
            }
            _log.AppendLine("fallen: no " + a[1]);
            return Wait(0f);
        }

        static int Count(EntityManager em, Faction f) => Fallen.TryGet(em, f, out var l, true) ? l.Length : -1;

        static void Lists(EntityManager em)
            => _log.AppendLine($"fallen: on the lists at {SimClock.Now:0} s: " + string.Join(", ", Enumerable.Range(0, 9).Select(i => ((Faction)i, n: Count(em, (Faction)i))).Where(x => x.n >= 0).Select(x => $"{x.Item1} {x.n}")));

        static void Forget(EntityManager em, Faction f) { if (Fallen.TryGet(em, f, out var l)) l.Clear(); }

        // ── who ───────────────────────────────────────────────────────────

        static IEnumerator Who(EntityManager em)
        {
            Forget(em, Me);
            float3 at = At(0f, 0f);
            var made = new Dictionary<int, string>();
            var ids = TechCatalog.GetAllUnits().Select(u => u.id).OrderBy(i => i).ToList();
            var bad = new List<string>();
            foreach (string id in ids)
            {
                Entity e;
                // The engines on walls are not in the factory's table: their platform makes them.
                try { e = id == EmplacedBallista.Id ? EmplacedBallista.Create(em, at, Me) : id == EmplacedTrebuchet.Id ? EmplacedTrebuchet.Create(em, at, Me) : UnitFactory.Create(em, id, at, Me); } catch (System.Exception x) { bad.Add($"{id} ({x.GetType().Name})"); continue; }
                if (e == Entity.Null) { bad.Add(id); continue; }
                made[em.GetComponentData<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(e).NetworkId] = id;
                em.SetComponentData(e, new Health { Value = 0, Max = 100 });
            }
            var lent = UnitFactory.Create(em, "Spearman", at, Me);
            em.AddComponentData(lent, new TemporarySummon { TimeToLive = 60f });
            made[em.GetComponentData<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(lent).NetworkId] = "a lent Spearman";
            em.SetComponentData(lent, new Health { Value = 0, Max = 100 });
            yield return new WaitForSeconds(1f);
            Fallen.TryGet(em, Me, out var list, true);
            var on = new HashSet<string>();
            bool ordered = true;
            for (int i = 0; i < list.Length; i++)
            {
                if (made.TryGetValue(list[i].NetworkId, out var id)) on.Add(id);
                if (i > 0 && list[i].Step == list[i - 1].Step && list[i].NetworkId < list[i - 1].NetworkId) ordered = false;
            }
            _log.AppendLine($"fallen who: {made.Count} died, {on.Count} are remembered, in order {ordered}, not made: {string.Join(", ", bad)}");
            _log.AppendLine("    NOT remembered: " + string.Join(", ", made.Values.Where(i => !on.Contains(i)).OrderBy(i => i)));
            _log.AppendLine("    remembered: " + string.Join(", ", on.OrderBy(i => i)));
            Forget(em, Me);
        }

        // ── back ──────────────────────────────────────────────────────────

        /// <summary>What Revive at this level gives there, cast by its own way (telegraph and all).</summary>
        static IEnumerator Cast(EntityManager em, int level, float3 at, List<Entity> back)
        {
            var before = new HashSet<Entity>(All(em, typeof(UnitTag), typeof(FactionTag)).Where(e => Of(em, e) == Me));
            SectActivePowerHelper.FireUnchecked(em, Me, SectConfig.Renewal, 3, level, at);
            yield return new WaitForSeconds(1.6f);
            back.Clear();
            back.AddRange(All(em, typeof(UnitTag), typeof(FactionTag)).Where(e => Of(em, e) == Me && !before.Contains(e)).OrderBy(e => Id(em, e)));
        }

        static string Those(EntityManager em, IEnumerable<Entity> of) => string.Join(", ", of.GroupBy(e => Id(em, e)).Select(g =>
            $"{g.Count()} {g.Key} at {g.Average(e => 100f * em.GetComponentData<Health>(e).Value / em.GetComponentData<Health>(e).Max):0}%"));

        static bool Stands(float3 p) => NavGridQuery.IsCellPassable(NavGridQuery.WorldToCellInt2(p));

        static IEnumerator Back(EntityManager em)
        {
            Forget(em, Me);
            var back = new List<Entity>();
            var spots = Spots(em, 5, 40f);
            if (spots.Count < 5) { _log.AppendLine("fallen back: no room"); yield break; }

            // Four Spearmen fall, then six Archers, one after another; one more outside the small circle.
            float3 a = spots[0];
            foreach (string id in new[] { "Spearman", "Spearman", "Spearman", "Spearman", "Alanthor_Archer", "Alanthor_Archer", "Alanthor_Archer", "Alanthor_Archer", "Alanthor_Archer", "Alanthor_Archer" })
            {
                var e = SpawnAt(em, id, 1, Me, a + new float3(UnityEngine.Random.Range(-4f, 4f), 0f, UnityEngine.Random.Range(-4f, 4f)));
                yield return new WaitForSeconds(0.15f);
                Fall(em, e);
            }
            Fall(em, SpawnAt(em, "Alanthor_Crossbowman", 1, Me, a + new float3(12f, 0f, 0f)));
            yield return new WaitForSeconds(0.3f);
            int n0 = Count(em, Me);
            float t0 = SimClock.Now;
            Time.timeScale = 20f;
            yield return Until(() => false, 90f);
            Time.timeScale = 1f;
            _log.AppendLine($"fallen back: 11 fell, {n0} on the list, {Count(em, Me)} still {SimClock.Now - t0:0} s later");
            yield return Cast(em, 1, a, back);
            _log.AppendLine($"    level 1 (5 at most, 30%): {Those(em, back)}; left {Count(em, Me)}; how far from where they fell at most {(back.Count == 0 ? 0f : back.Max(e => math.distance(Pos(em, e).xz, a.xz))):0.0} m");
            Fall(em, back.Take(1)); yield return new WaitForSeconds(0.2f);
            yield return Cast(em, 3, a, back);
            _log.AppendLine($"    level 3 (15 at most, 50%), one of them dead again: {Those(em, back)}; left {Count(em, Me)}");
            yield return Cast(em, 3, a, back);
            _log.AppendLine($"    once more: {back.Count} (0 is right); left {Count(em, Me)}");

            // Ground built over since; and where a wall stands now.
            float3 b = spots[1];
            Fall(em, SpawnAt(em, "Spearman", 6, Me, b));
            yield return new WaitForSeconds(0.3f);
            var house = Stand(em, "Barracks", Me, b);
            yield return new WaitForSeconds(1.5f);
            yield return Cast(em, 3, b, back);
            var from = back.ToDictionary(e => e, e => Pos(em, e));
            _log.AppendLine($"    built over by a Barracks: {back.Count} of 6 are back, {back.Count(e => Stands(from[e]))} on open ground, {string.Join(" ", from.Values.Select(p => $"{math.distance(p.xz, b.xz):0.0}"))} m from its middle, on one point {from.Values.Select(p => math.round(p * 100f)).Distinct().Count() < back.Count}");
            foreach (var e in back) CommandRouter.IssueMove(em, e, b + new float3(0f, 0f, -22f));
            yield return Until(() => false, 9f);
            _log.AppendLine($"    told to walk 22 m off: {string.Join(" ", back.Select(e => $"{math.distance(Pos(em, e).xz, from[e].xz):0}"))} m walked, {back.Count(e => math.distance(Pos(em, e).xz, (b + new float3(0f, 0f, -22f)).xz) < 7f)} are there");

            // On the walk of a level 3 wall.
            float3 c = spots[2]; c.x = math.round(c.x / 2f) * 2f; c.z = math.round(c.z / 2f) * 2f;
            var h1 = AlanthorWall.CreateHubOfKind(em, TerrainUtility.SnapToTerrain(c - new float3(10f, 0f, 0f)), Me, false);
            var h2 = AlanthorWall.CreateHubOfKind(em, TerrainUtility.SnapToTerrain(c + new float3(10f, 0f, 0f)), Me, false);
            var run = AlanthorWall.CreateSegment(em, h1, h2, Me);
            var pieces = new List<Entity> { h1, h2 };
            AlanthorWall.AppendCells(em, run, pieces);
            foreach (var p in pieces) if (em.HasComponent<UnderConstruction>(p)) em.RemoveComponent<UnderConstruction>(p);
            AlanthorWall.PromoteFactionWalls(em, Me, 3);
            yield return new WaitForSeconds(2f);
            if (!WallWalks.TryGetHeight(c.x, c.z, out float walk)) _log.AppendLine("    THE WALL HAS NO WALK");
            else
            {
                var man = SpawnAt(em, "Alanthor_Archer", 1, Me, c)[0];
                em.SetComponentData(man, LocalTransform.FromPosition(new float3(c.x, walk, c.z)));
                Fall(em, new[] { man });
                yield return new WaitForSeconds(0.3f);
                yield return Cast(em, 1, c, back);
                var p = back.Count == 1 ? Pos(em, back[0]) : float3.zero;
                _log.AppendLine($"    fell on a wall-walk {walk - TerrainUtility.GetHeight(c.x, c.z):0.0} m up: {back.Count} back, {p.y - TerrainUtility.GetHeight(p.x, p.z):0.00} m over the ground, {math.distance(p.xz, c.xz):0.0} m beside, on open ground {Stands(p)}");
            }

            // Out of the air.
            float3 d = spots[3];
            var barge = SpawnAt(em, "Runai_SkyBarge", 1, Me, d)[0];
            yield return new WaitForSeconds(1f);
            var up = Pos(em, barge);
            Fall(em, new[] { barge });
            yield return new WaitForSeconds(0.3f);
            yield return Cast(em, 1, d, back);
            _log.AppendLine($"    a Sky Barge fell at {up}, is back at {(back.Count == 1 ? Pos(em, back[0]).ToString() : "NOWHERE")}");

            // Men of Age 0 return as their people field them now.
            float3 g = spots[4];
            if (Fallen.TryGet(em, Me, out var rows)) foreach (string id in new[] { "Worker", "Scout", "Spearman", "Litharch" }) rows.Add(new FallenUnit { UnitId = id, Position = g, Step = 1 });
            yield return Cast(em, 1, g, back);
            _log.AppendLine($"    a Worker, a Scout, a Spearman and a Litharch of Age 0 return as {Those(em, back)}");
            Fall(em, new[] { house });

            // Whoever returns has all that a new one gets from research.
            bool runai = CultureConfig.GetCompletedCulture(em, Me) == Cultures.Runai;
            string[] kinds = runai ? new[] { "Runai_Worker", "Runai_Scout", "Runai_DuneGuard", "Runai_SunArcher" }
                                    : new[] { "Alanthor_Swordsman", "Alanthor_Spearman", "Alanthor_Archer", "Alanthor_Longbowman", "Alanthor_Cataphract", "Alanthor_BatteringRam", "Alanthor_Worker" };
            int learnt = 0;
            foreach (var tech in TechCatalog.GetAllTechnologies().Where(t => string.IsNullOrEmpty(t.culture) || t.culture == (runai ? "Runai" : "Alanthor")).ToList()) { FactionResearchState.Instance.CompleteResearch(Me, tech.id); learnt++; }
            yield return new WaitForSeconds(1f);
            if (Fallen.TryGet(em, Me, out rows)) foreach (string id in kinds) rows.Add(new FallenUnit { UnitId = id, Position = g, Step = 1 });
            yield return Cast(em, 3, g, back);
            foreach (var e in back)
            {
                var twin = UnitFactory.Create(em, Id(em, e), g, Me);
                TechEffectSystem.ApplyCompletedTechEffects(em, twin, Me);
                AlanthorActiveHelper.ApplySpawnPassives(em, twin, Me, Id(em, e));
                yield return new WaitForSeconds(0.3f);
                HashSet<string> Has(Entity u) { using var t = em.GetComponentTypes(u); return new HashSet<string>(t.ToArray().Select(x => x.GetManagedType().Name)); }
                HashSet<string> a1 = Has(e), a2 = Has(twin);
                _log.AppendLine($"    {Id(em, e)} beside a new one with {learnt} techs: life {em.GetComponentData<Health>(e).Max} / {em.GetComponentData<Health>(twin).Max}, damage {(em.HasComponent<Damage>(e) ? em.GetComponentData<Damage>(e).Value : 0)} / {(em.HasComponent<Damage>(twin) ? em.GetComponentData<Damage>(twin).Value : 0)}; only the new one has: {string.Join(" ", a2.Except(a1))}; only the returned one: {string.Join(" ", a1.Except(a2))}");
                Fall(em, new[] { twin });
            }
        }

        // ── the map ───────────────────────────────────────────────────────

        /// <summary>Puts dead on the list as if they had fallen round there.</summary>
        static void Slain(EntityManager em, Faction f, float3 round, int n, float wide, ref Unity.Mathematics.Random dice)
        {
            if (!Fallen.TryGet(em, f, out var list)) return;
            for (int i = 0; i < n; i++)
            {
                float2 off = dice.NextFloat2Direction() * wide * math.sqrt(-2f * math.log(math.max(1e-4f, dice.NextFloat()))) * 0.7f;
                list.Add(new FallenUnit { UnitId = "Alanthor_Swordsman", Position = TerrainUtility.SnapToTerrain(round + new float3(off.x, 0f, off.y)), Step = (int)SimClock.Steps, NetworkId = 900000 + list.Length });
            }
        }

        static void Battlefields(EntityManager em, Faction f)
        {
            Forget(em, f);
            var dice = new Unity.Mathematics.Random(7);
            Slain(em, f, At(0f, 6f), 34, 9f, ref dice);
            Slain(em, f, At(30f, 26f), 12, 5f, ref dice);
            Slain(em, f, At(-28f, 18f), 5, 7f, ref dice);
            foreach (var (r, a) in new[] { (-10f, 34f), (14f, -14f), (46f, 4f), (-44f, 40f), (4f, 60f), (60f, 60f) }) Slain(em, f, At(r, a), 1, 0f, ref dice);
            Slain(em, f, At(-20f, 110f), 70, 22f, ref dice);
        }

        /// <summary>The sect, a Temple, and what its powers need, for this side; the spell stands at <paramref name="level"/>.</summary>
        static void Renewal(EntityManager em, Faction f, int level)
        {
            if (!SectQuery.HasStandingTemple(em, f)) Stand(em, "TempleOfRidan", f, f == Me ? At(-14f, -10f) : Pos(em, All(em, typeof(HallTag), typeof(FactionTag)).First(e => Of(em, e) == f)) + new float3(20f, 0f, 14f));
            if (!SectQuery.IsAdopted(em, f, SectConfig.Renewal)) SectAdoption.ApplyAdoption(em, f, SectConfig.Renewal);
            for (int i = 0; i < 60 && (SectQuery.PowerLevelOf(em, f, SectConfig.Renewal) < level || !SectActivePowerHelper.IsSlotUnlocked(em, f, SectConfig.Renewal, 3)); i++) FactionReligionPointsHelper.Grant(em, f, 1);
        }

        static ReligionPanelBinder Panel => Object.FindFirstObjectByType<ReligionPanelBinder>(FindObjectsInactive.Include);

        /// <summary>Aims it as the button does; the ring lies there instead of under the pointer.</summary>
        static float Aim(EntityManager em, float3 at)
        {
            typeof(ReligionPanelBinder).GetMethod("BeginCast", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Panel, new object[] { SectConfig.Renewal, 3 });
            var aim = Object.FindFirstObjectByType<GroundTargeting>(FindObjectsInactive.Include);
            if (aim == null || !GroundTargeting.IsActive) return 0f;
            aim.enabled = false;
            var ring = (DecalProjector)typeof(GroundTargeting).GetField("_ring", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(aim);
            float radius = SectActivePowerHelper.CurrentSpec(em, Me, SectConfig.Renewal, 3, out _).Radius;
            GroundDecals.Place(ring, at, radius * 2f);
            return radius;
        }

        static void AimOff()
        {
            GroundTargeting.Cancel();
            var aim = Object.FindFirstObjectByType<GroundTargeting>(FindObjectsInactive.Include);
            if (aim != null) aim.enabled = true;
        }

        static IEnumerator DeadMap(EntityManager em, int level, string name, bool bare, bool real)
        {
            Renewal(em, Me, level);
            if (!real) Battlefields(em, Me);
            yield return new WaitForSeconds(1f);
            var spec = SectActivePowerHelper.CurrentSpec(em, Me, SectConfig.Renewal, 3, out _);
            float3 at = At(0f, 6f);
            HoldAt(at, 62f, 45f);
            yield return new WaitForSeconds(0.5f);
            if (bare) Ui(false);
            float radius = Aim(em, at);
            float t = Time.realtimeSinceStartup;
            while (FallenMap.Shown < 1f && Time.realtimeSinceStartup < t + 4f) yield return null;
            _log.AppendLine($"fallen map: level {level}: {spec.Radius:0} m, {spec.Secondary:0} at most; aimed {GroundTargeting.IsActive} with {radius:0} m, the map is there after {Time.realtimeSinceStartup - t:0.00} s (shown {FallenMap.Shown:0.0}), {Count(em, Me)} dead, the minimap's picture {FallenMap.Small?.width}x{FallenMap.Small?.height}");
            yield return Screenshot(name + "_near");
            HoldAt(At(0f, 30f), 105f, 45f);
            yield return Screenshot(name + "_far");
            AimOff();
            t = Time.realtimeSinceStartup;
            while (FallenMap.Shown > 0f && Time.realtimeSinceStartup < t + 5f) yield return null;
            _log.AppendLine($"    dropped: gone after {Time.realtimeSinceStartup - t:0.0} s, projector returned {!Object.FindObjectsByType<DecalProjector>(FindObjectsSortMode.None).Any(p => p.size.z > 390f && p.size.x > 100f)}");
            Ui(true);
        }

        static IEnumerator Load(EntityManager em, int dead)
        {
            Renewal(em, Me, 3);
            Forget(em, Me);
            var dice = new Unity.Mathematics.Random(3);
            for (int i = 0; i < 12; i++) Slain(em, Me, At(-60f + 11f * i, 10f + 13f * (i % 5)), dead / 12, 16f, ref dice);
            HoldAt(At(0f, 20f), 60f, 45f);
            yield return new WaitForSeconds(2f);
            IEnumerator Measure(string what, bool falling)
            {
                var ms = new List<float>();
                float next = 0f;
                for (float until = Time.realtimeSinceStartup + 5f; Time.realtimeSinceStartup < until;)
                {
                    if (falling && Time.realtimeSinceStartup > next) { next = Time.realtimeSinceStartup + 0.1f; Slain(em, Me, At(0f, 20f), 1, 20f, ref dice); }
                    yield return null;
                    ms.Add(Time.unscaledDeltaTime * 1000f);
                }
                ms.Sort();
                _log.AppendLine($"    {what}: a frame takes {ms.Average():0.0} ms, 1 in 20 over {ms[ms.Count * 95 / 100]:0.0}, 1 in 100 over {ms[ms.Count * 99 / 100]:0.0}, the longest {ms[ms.Count - 1]:0.0} ({ms.Count} frames)");
            }
            _log.AppendLine($"fallen load: {Count(em, Me)} dead");
            yield return Measure("without the map, ten falling a second", true);
            Aim(em, At(0f, 20f));
            yield return Measure("aimed, nobody falls", false);
            yield return Measure("aimed, ten falling a second", true);
            AimOff();
            Forget(em, Me);
        }

        // ── The Great Rewind ──────────────────────────────────────────────

        static IEnumerator Rewind(EntityManager em)
        {
            Battlefields(em, Me);
            var dice = new Unity.Mathematics.Random(11);
            Slain(em, Me, At(10f, 70f), 260 - Count(em, Me), 30f, ref dice);
            var hurt = Spawn(em, "Alanthor_Swordsman", 3, Me, -6f, -4f);
            foreach (var h in hurt) { var v = em.GetComponentData<Health>(h); v.Value = 10; em.SetComponentData(h, v); }
            var hero = Spawn(em, "Sect_Surgeon", 1, Me, 0f, -4f)[0];
            HoldAt(At(0f, 24f), 90f, 45f);
            yield return new WaitForSeconds(1.5f);
            int units = Named(em, "Alanthor_Swordsman", Me).Count(), dead = Count(em, Me);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            HeroUltimates.GreatRewind(em, hero, 200f);
            watch.Stop();
            _log.AppendLine($"fallen rewind: {dead} dead, {Named(em, "Alanthor_Swordsman", Me).Count() - units} are back in {watch.ElapsedMilliseconds} ms, {Count(em, Me)} still dead; the hurt have {string.Join(" ", hurt.Select(h => em.GetComponentData<Health>(h).Value + "/" + em.GetComponentData<Health>(h).Max))}");
            yield return new WaitForSecondsRealtime(0.8f);
            _log.AppendLine($"    the map is shown {FallenMap.Shown:0.0}");
            yield return Screenshot("rewind");
            float t = Time.realtimeSinceStartup;
            while (FallenMap.Shown > 0f && Time.realtimeSinceStartup < t + 15f) yield return null;
            _log.AppendLine($"    gone {Time.realtimeSinceStartup - t:0.0} s after the picture");
            int walked = 0;
            var men = Named(em, "Alanthor_Swordsman", Me).ToList();
            var was = men.ToDictionary(e => e, e => Pos(em, e));
            foreach (var m in men) CommandRouter.IssueMove(em, m, At(0f, 24f));
            yield return Until(() => false, 6f);
            foreach (var m in men) if (em.Exists(m) && (math.distance(Pos(em, m), was[m]) > 1.5f || math.distance(was[m].xz, At(0f, 24f).xz) < 12f)) walked++;
            _log.AppendLine($"    {walked} of {men.Count} obey an order to walk");
        }

        // ── the computer ──────────────────────────────────────────────────

        static IEnumerator AiRevive(EntityManager em)
        {
            var it = Faction.Red;
            Renewal(em, it, 2);
            Forget(em, it);
            var hall = All(em, typeof(HallTag), typeof(FactionTag)).First(e => Of(em, e) == it);
            var dice = new Unity.Mathematics.Random(5);
            float3 field = Pos(em, hall) + math.normalizesafe(-Pos(em, hall)) * 26f;
            Slain(em, it, field, 14, 5f, ref dice);
            Slain(em, it, field + new float3(200f, 0f, 0f), 30, 5f, ref dice);     // more of them, but in the dark
            int dead = Count(em, it);
            _log.AppendLine($"fallen ai: {it} has {dead} dead, 14 of them round {field}, in its sight {TheWaningBorder.World.FogOfWar.FactionSight.CanSee(em, it, field)}; Revive ready {SectActivePowerHelper.CanFire(em, it, SectConfig.Renewal, 3)}");
            float t0 = SimClock.Now;
            Time.timeScale = 6f;
            yield return Until(() => Count(em, it) <= dead - 5, 150f);
            Time.timeScale = 1f;
            Fallen.TryGet(em, it, out var left, true);
            int near = 0; for (int i = 0; i < left.Length; i++) if (math.distance(left[i].Position.xz, field.xz) < 30f) near++;
            _log.AppendLine($"    after {SimClock.Now - t0:0} s: {dead - left.Length} are back, {near} of the 14 still lie there");
        }

        // ── 156: the price ────────────────────────────────────────────────

        static IEnumerator Pay(EntityManager em)
        {
            Bank(em, Cost.Of(supplies: 9000, iron: 9000, veilstone: 9000));
            Renewal(em, Me, 1);     // for its Temple
            var pairs = new[] { ("Sect_Ruinworks", "Sect_Stonehold", SectConfig.Ruin), ("Sect_MusterYard", "Sect_Reliquary", SectConfig.War), ("Sect_ChainAltar", "Sect_Treasury", SectConfig.Wrath), ("Sect_AshPyre", "Sect_MendingHall", SectConfig.Ash) };
            for (int i = 0; i < pairs.Length; i++)
            {
                var (id, like, sect) = pairs[i];
                if (!SectQuery.IsAdopted(em, Me, sect)) SectAdoption.ApplyAdoption(em, Me, sect);
                yield return new WaitForSeconds(0.3f);
                float3 at = Legal(id, At(-24f + 16f * i, 0f));
                float3 o = Out(em);
                bool ok = !float.IsNaN(at.x) && CommandRouter.IssuePlaceBuilding(em, id, at, Me);
                yield return new WaitForSeconds(0.5f);
                float3 paid = Out(em) - o;
                var site = All(em, typeof(PaidBuildCost), typeof(FactionTag), typeof(LocalTransform)).FirstOrDefault(e => Of(em, e) == Me && math.distance(Pos(em, e).xz, at.xz) < 2f);
                FactionEconomy.TryGetResources(em, Me, out var r0);
                if (site != Entity.Null) CommandRouter.IssueDelete(em, site);
                yield return new WaitForSeconds(0.3f);
                FactionEconomy.TryGetResources(em, Me, out var r1);
                _log.AppendLine($"fallen pay: {id}: asks {S(BuildCosts.For(em, Me, id))} ({like}: {S(BuildCosts.Get(like))}), placed {ok}, the bank paid {paid}, taken back it has {r1.Supplies - r0.Supplies}/{r1.Iron - r0.Iron}/{r1.Veilstone - r0.Veilstone} more");
            }
        }
    }
}
