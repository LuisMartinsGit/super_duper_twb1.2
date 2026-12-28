// CurseLookProbe.Fights.cs
// The orders of the curse look probe (CurseLookProbe.cs) that set creatures of the curse
// against somebody and say in numbers what came of it:
//
//         clearing <radius> [nth]            looks for open level ground with nobody and nothing on it. From then on an @ in an
//                                            order stands for that place (@+12,-3 for one 12 m east and 3 m south of it)
//         settings <field>=<value> ...       BorderSettings as if it said so, until "settings back" or the end
//         duel <name> <seconds> <x> <z> <apart> <unit> <count> [<unit> <count> ...] vs <unit> <count> [...]
//                                            the first are the curse's, the others the AI's; both go for the other. Says
//                                            who was left after how long, at most so many seconds; then all of them are gone
//         stand <seconds> <x> <z> <apart> <unit> <count> [...] vs <unit> <count> [...]
//                                            the same, but they are left there and the run goes on (for pictures)
//         clear                              whoever a stand left dies
//         prove blows <x> <z>                the rule of the Crystallings' links, struck for real: what one of n deals, what
//                                            a hit on one of n comes to
//         prove shots <x> <z> <from> <to>    the Veilstingers': what a group of from..to of them shoots how often, how many
//                                            a shot leaps to
//         prove flight <x> <z>               the Godsplinter's: into a House over three soldiers, whole, killed before it goes,
//                                            on Hold Position, with another building in between
//         creatures                          what the view draws of them: how many, how long it takes
//         tune <what> <field>=<value> ...    until the run ends: a number of a material (Crystalling, Veilstinger, Godsplinter,
//                                            dart, great, burst, chip, light, ground; a vector as 1,2,3) or of
//                                            CurseCreatures.asset (what: numbers)
//
// Everything here works on the running match itself; nothing of it is saved.

using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Border;
using TheWaningBorder.Combat;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Data.Border;
using TheWaningBorder.Entities;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static partial class CurseLookProbe
    {
        const Faction Curse = Faction.Border, Other = Faction.Red;

        static BorderSettingsSO _mine;
        static readonly List<Entity> _standing = new List<Entity>();

        static EntityManager Em => Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;

        static int Health(Entity e) => Em.Exists(e) && Em.HasComponent<Health>(e) ? Mathf.Max(0, Em.GetComponentData<Health>(e).Value) : 0;

        /// <summary>True: it was one of these orders.</summary>
        static IEnumerator Fight(string[] p)
        {
            switch (p[0])
            {
                case "settings": Settings(p); break;
                case "clearing": Clearing(F(p, 1), p.Length > 2 ? (int)F(p, 2) : 0); break;
                case "duel": yield return Duel(p, p[1], 2, false); break;
                case "stand": yield return Duel(p, "stand", 1, true); break;
                case "clear": Clear(_standing); break;
                case "prove":
                    if (p[1] == "blows") yield return ProveBlows(new float2(F(p, 2), F(p, 3)));
                    else if (p[1] == "flight") yield return ProveFlight(new float2(F(p, 2), F(p, 3)));
                    else yield return ProveShots(new float2(F(p, 2), F(p, 3)), (int)F(p, 4), (int)F(p, 5));
                    break;
                case "tune": Tune(p); break;
                case "creatures":
                    _log.AppendLine($"creatures: {CurseCreatures.LastPosed} posed, {CurseCreatures.LastLights} sheets of light, {CurseCreatures.LastMs:F2} ms on the main thread");
                    break;
            }
        }

        static bool IsFight(string order) => order == "clearing" || order == "settings" || order == "duel" || order == "stand" || order == "clear" || order == "prove" || order == "creatures" || order == "tune";

        // ─── Where ────────────────────────────────────────────────────────

        static Vector2 _open;

        /// <summary>The order with every @ made into the place the last clearing found.</summary>
        static string Placed(string order)
        {
            for (int i = order.IndexOf('@'); i >= 0; i = order.IndexOf('@'))
            {
                int end = i + 1;
                while (end < order.Length && order[end] != ' ' && order[end] != '\t') end++;
                var by = order.Substring(i + 1, end - i - 1).Split(',');
                float x = _open.x, z = _open.y;
                if (by.Length == 2) { x += float.Parse(by[0], CultureInfo.InvariantCulture); z += float.Parse(by[1], CultureInfo.InvariantCulture); }
                order = order.Substring(0, i) + x.ToString("F1", CultureInfo.InvariantCulture) + " " + z.ToString("F1", CultureInfo.InvariantCulture) + order.Substring(end);
            }
            return order;
        }

        /// <summary>The most level of the open places, thinned to two radii apart; the nth of them.</summary>
        static void Clearing(float radius, int nth)
        {
            var grid = TheWaningBorder.World.Terrain.PassabilityGrid.Instance;
            var terrain = TheWaningBorder.World.Terrain.TerrainUtility.GetActiveTerrain();
            var water = TheWaningBorder.World.Terrain.WaterPlane.Instance;
            Vector3 o = terrain.transform.position, size = terrain.terrainData.size;
            using var stands = Em.CreateEntityQuery(typeof(Health), typeof(LocalTransform));
            using var at = stands.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            var found = new List<(float steep, Vector2 at)>();
            for (float z = radius + 4f; z < size.z - radius - 4f; z += 6f)
                for (float x = radius + 4f; x < size.x - radius - 4f; x += 6f)
                {
                    var p = new Vector2(o.x + x, o.z + z);
                    float low = float.MaxValue, high = float.MinValue;
                    bool ok = !CurseGroundSystem.IsCursed(p.x, p.y);
                    for (float dz = -radius; ok && dz <= radius; dz += 2f)
                        for (float dx = -radius; ok && dx <= radius; dx += 2f)
                        {
                            if (dx * dx + dz * dz > radius * radius) continue;
                            float y = Ground(p.x + dx, p.y + dz).y;
                            low = Mathf.Min(low, y);
                            high = Mathf.Max(high, y);
                            ok = high - low < radius * 0.35f && (water == null || y > water.waterLevel + 0.1f) && grid.IsPassable(grid.WorldToCell(new float3(p.x + dx, 0f, p.y + dz)));
                        }
                    for (int i = 0; ok && i < at.Length; i++) ok = math.distance(at[i].Position.xz, new float2(p.x, p.y)) > radius + 6f;
                    if (ok) found.Add((high - low, p));
                }
            found.Sort((a, b) => a.steep.CompareTo(b.steep));
            var apart = new List<(float steep, Vector2 at)>();
            foreach (var f in found) if (!apart.Exists(a => Vector2.Distance(a.at, f.at) < radius * 2f)) apart.Add(f);
            if (apart.Count == 0) { _log.AppendLine($"clearing: none of {radius} m"); return; }
            _open = apart[nth % apart.Count].at;
            _log.AppendLine($"clearing: {apart.Count} of {radius} m, taken ({_open.x:F0}, {_open.y:F0}), {apart[nth % apart.Count].steep:F1} m from its lowest to its highest");
        }

        // ─── The look ─────────────────────────────────────────────────────

        static readonly List<System.Action> _untune = new List<System.Action>();

        static void Tune(string[] p)
        {
            var cfg = TheWaningBorder.Core.Settings.ComponentConfig.Require<CurseCreaturesConfig>();
            var by = new Dictionary<string, Material>
            {
                ["dart"] = cfg.dartPaint, ["great"] = cfg.greatPaint, ["burst"] = cfg.burstPaint, ["chip"] = cfg.chipPaint, ["light"] = cfg.light, ["ground"] = cfg.ground,
            };
            for (int i = 0; i < cfg.kinds.Length; i++) by[((CurseCreatureKind)i).ToString()] = cfg.kinds[i].material;
            for (int i = 2; i < p.Length; i++)
            {
                var pair = p[i].Split('=');
                var of = System.Array.ConvertAll(pair[1].Split(','), n => float.Parse(n, CultureInfo.InvariantCulture));
                if (p[1] == "numbers")
                {
                    var field = typeof(CurseCreaturesConfig).GetField(pair[0]);
                    if (field == null) { _log.AppendLine("tune: no " + pair[0]); continue; }
                    object was = field.GetValue(cfg);
                    _untune.Add(() => field.SetValue(cfg, was));
                    field.SetValue(cfg, field.FieldType == typeof(Color) ? new Color(of[0], of[1], of[2]) : (object)of[0]);
                    continue;
                }
                if (!by.TryGetValue(p[1], out var m) || !m.HasProperty(pair[0])) { _log.AppendLine($"tune: no {p[1]} {pair[0]}"); continue; }
                if (of.Length == 1)
                {
                    float was = m.GetFloat(pair[0]);
                    _untune.Add(() => m.SetFloat(pair[0], was));
                    m.SetFloat(pair[0], of[0]);
                }
                else
                {
                    var was = m.GetVector(pair[0]);
                    _untune.Add(() => m.SetVector(pair[0], was));
                    m.SetVector(pair[0], new Vector4(of[0], of[1], of.Length > 2 ? of[2] : 0f, of.Length > 3 ? of[3] : 0f));
                }
            }
            _log.AppendLine("tune: " + string.Join(" ", p, 1, p.Length - 1));
        }

        /// <summary>The materials are assets: they must come out of a run as they went in.</summary>
        static void Untune()
        {
            for (int i = _untune.Count - 1; i >= 0; i--) _untune[i]();
            _untune.Clear();
        }

        // ─── The settings ─────────────────────────────────────────────────

        static void Settings(string[] p)
        {
            if (p.Length > 1 && p[1] == "back") { SettingsBack(); _log.AppendLine("settings: back"); return; }
            if (_mine == null)
            {
                _mine = Object.Instantiate(BorderSettings.Get());
                typeof(BorderSettings).GetField("_so", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, _mine);
            }
            for (int i = 1; i < p.Length; i++)
            {
                var pair = p[i].Split('=');
                var field = typeof(BorderSettingsSO).GetField(pair[0]);
                if (field == null) { _log.AppendLine("settings: no " + pair[0]); continue; }
                field.SetValue(_mine, System.Convert.ChangeType(pair[1], field.FieldType, CultureInfo.InvariantCulture));
            }
            _log.AppendLine("settings: " + string.Join(" ", p, 1, p.Length - 1));
        }

        static void SettingsBack()
        {
            if (_mine == null) return;
            BorderSettings.Reload();
            Object.Destroy(_mine);
            _mine = null;
        }

        // ─── One against the other ────────────────────────────────────────

        static List<Entity> Raise(string id, int count, float2 at, float2 ahead, Faction side, float apart = 1.7f)
        {
            var all = new List<Entity>();
            int wide = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(count * 2f)));
            float2 right = new float2(ahead.y, -ahead.x);
            for (int i = 0; i < count; i++)
            {
                int row = i / wide, inRow = Mathf.Min(wide, count - row * wide);
                float2 p = at + right * ((i % wide - (inRow - 1) * 0.5f) * apart) - ahead * (row * apart);
                var e = UnitFactory.Create(Em, id, Ground(p.x, p.y), side);
                if (e == Entity.Null) continue;
                var t = Em.GetComponentData<LocalTransform>(e);
                t.Rotation = quaternion.LookRotationSafe(new float3(ahead.x, 0f, ahead.y), math.up());
                Em.SetComponentData(e, t);
                all.Add(e);
            }
            return all;
        }

        /// <summary>They die as everybody does (never em.DestroyEntity: DeathSystem clears up after them).</summary>
        static void Clear(List<Entity> all)
        {
            foreach (var e in all) if (Health(e) > 0) Em.SetComponentData(e, new Health { Value = 0, Max = Em.GetComponentData<Health>(e).Max });
            all.Clear();
        }

        static IEnumerator Duel(string[] p, string name, int at, bool stays)
        {
            float most = F(p, at), x = F(p, at + 1), z = F(p, at + 2), apart = F(p, at + 3);
            var sides = new[] { new List<Entity>(), new List<Entity>() };
            var told = new[] { "", "" };
            int side = 0, row = 0;
            for (int i = at + 4; i < p.Length; i++)
            {
                if (p[i] == "vs") { side = 1; row = 0; continue; }
                int count = (int)F(p, i + 1);
                float2 ahead = new float2(side == 0 ? 1f : -1f, 0f);
                sides[side].AddRange(Raise(p[i], count, new float2(x, z) - ahead * (apart * 0.5f + row * 5f), ahead, side == 0 ? Curse : Other));
                told[side] += $"{(told[side] == "" ? "" : " + ")}{count} {p[i]}";
                row++;
                i++;
            }
            var hp = new int[2];
            for (int s = 0; s < 2; s++) foreach (var e in sides[s]) hp[s] += Health(e);
            // The curse's break out of the ground first; the others wait for them.
            yield return new WaitForSeconds(2.8f);
            for (int s = 0; s < 2; s++)
            {
                float3 there = Ground(x + (s == 0 ? 1f : -1f) * apart * 0.5f, z);
                foreach (var e in sides[s]) if (Health(e) > 0) AttackMoveCommandHelper.Execute(Em, e, there);
            }
            if (stays)
            {
                foreach (var s in sides) _standing.AddRange(s);
                yield return new WaitForSeconds(most);
                _log.AppendLine($"stand: {told[0]} vs {told[1]}, {most:F1} s on");
                yield break;
            }
            float began = Time.time, first = 0f;
            var left = new int[2];
            var alive = new int[2];
            while (true)
            {
                for (int s = 0; s < 2; s++)
                {
                    left[s] = alive[s] = 0;
                    foreach (var e in sides[s]) { int h = Health(e); left[s] += h; if (h > 0) alive[s]++; }
                }
                if (first == 0f && left[0] + left[1] < hp[0] + hp[1]) first = Time.time;
                if (alive[0] == 0 || alive[1] == 0 || Time.time - began > most) break;
                yield return null;
            }
            string won = alive[0] > 0 && alive[1] > 0 ? "nobody" : alive[0] > 0 ? "THE CURSE" : alive[1] > 0 ? "the others" : "nobody";
            _log.AppendLine($"duel {name}: {told[0]} ({hp[0]} hp) vs {told[1]} ({hp[1]} hp): {won} after {Time.time - (first > 0f ? first : began):F1} s of fighting; " +
                $"left {alive[0]} of {sides[0].Count} with {left[0]} hp, {alive[1]} of {sides[1].Count} with {left[1]} hp");
            Clear(sides[0]);
            Clear(sides[1]);
            yield return new WaitForSeconds(3.5f);
        }

        // ─── The rules, for real ──────────────────────────────────────────

        /// <summary>Crystallings: what they deal, and what a hit on one of them comes to.</summary>
        static IEnumerator ProveBlows(float2 at)
        {
            for (int n = 0; n <= 6; n++)
            {
                var all = Raise("Crystalling", n + 1, at, new float2(0f, 1f), Curse, 1.3f);
                foreach (var e in all) Hold(e);
                yield return new WaitForSeconds(1.5f);
                var links = Em.GetComponentData<CrystallingLinks>(all[0]);
                const int blows = 200, blow = 3, hit = 20;
                int dealt = 0, before = 0, after = 0;
                for (int i = 0; i < blows; i++) dealt += CrystallingLink.Strengthen(Em, all[0], blow);
                foreach (var e in all) before += Health(e);
                int kept = ShieldDamage.Absorb(Em, all[0], hit);
                var hp = Em.GetComponentData<Health>(all[0]);
                hp.Value -= kept;
                Em.SetComponentData(all[0], hp);
                yield return new WaitForSeconds(0.2f);
                foreach (var e in all) after += Health(e);
                _log.AppendLine($"prove: a Crystalling with {n} others: {links.Count} links, its blows {(float)dealt / (blows * blow) - 1f:+0.0%;-0.0%} ({dealt} for {blows * blow}); " +
                    $"of a hit of {hit} it takes {kept}, all of them together lose {before - after}");
                Clear(all);
                yield return new WaitForSeconds(0.6f);
            }

        }

        /// <summary>The Godsplinter: when it flies, what it does to whom, and when it does not.</summary>
        static IEnumerator ProveFlight(float2 at)
        {
            var s = BorderSettings.Get();
            var tests = new[] { "wounded", "whole", "wounded, killed before it goes", "wounded, on Hold Position", "wounded, a Watch Tower in between" };
            for (int test = 0; test < tests.Length; test++)
            {
                const float off = 13f;
                var house = BuildingFactory.Create(Em, "Hut", Ground(at.x, at.y + off + 2f), Other);
                var tower = test == 4 ? BuildingFactory.Create(Em, "Alanthor_Tower", Ground(at.x, at.y + off * 0.55f), Other) : Entity.Null;
                yield return new WaitForSeconds(0.5f);
                var it = Raise("Godsplinter", 1, at, new float2(0f, 1f), Curse)[0];
                var men = Raise("Spearman", 3, at + new float2(0f, 5f), new float2(0f, -1f), Other, 1.5f);
                foreach (var e in men) { Hold(e); if (Em.HasComponent<AttackCooldown>(e)) Em.SetComponentData(e, new AttackCooldown { Cooldown = 9999f, Timer = 9999f }); }
                if (test == 3) Hold(it);
                yield return new WaitForSeconds(CurseRisingSystem.Godsplinter + 0.1f);
                int wall = Health(house), first = Health(tower), whole = Health(it);
                var stood = new List<float3>();
                var hp = new List<int>();
                foreach (var e in men) { stood.Add(Em.GetComponentData<LocalTransform>(e).Position); hp.Add(Health(e)); }
                if (test != 1) Em.SetComponentData(it, new Health { Value = Mathf.FloorToInt(whole * s.godsplinterFlightBelow), Max = whole });
                float began = Time.time, opened = -1f, went = -1f, struck = -1f, ended = -1f, high = 0f, landed = -1f, thrown = -1f;
                while (Time.time - began < 6f)
                {
                    float t = Time.time - began;
                    if (Health(it) > 0 && Em.HasComponent<GodsplinterState>(it))
                    {
                        var g = Em.GetComponentData<GodsplinterState>(it);
                        if (g.Act == GodsplinterAct.Fly && opened < 0f) opened = t;
                        if (g.Act == GodsplinterAct.Fly && g.FlyGone > 0f && went < 0f) went = t;
                        if (test == 2 && opened >= 0f && t - opened > 0.6f) Em.SetComponentData(it, new Health { Value = 0, Max = whole });
                    }
                    else if (ended < 0f) ended = t;
                    if (struck < 0f && (Health(house) < wall || Health(tower) < first)) struck = t;
                    bool up = false;
                    for (int i = 0; i < men.Count; i++)
                        if (Em.Exists(men[i]) && Em.HasComponent<Launched>(men[i]))
                        {
                            up = true;
                            high = Mathf.Max(high, Em.GetComponentData<LocalTransform>(men[i]).Position.y - stood[i].y);
                        }
                    if (up && thrown < 0f) thrown = t;
                    if (!up && thrown >= 0f && landed < 0f) landed = t;
                    yield return null;
                }
                var said = new List<string>();
                for (int i = 0; i < men.Count; i++)
                    said.Add($"{hp[i]} -> {Health(men[i])} hp, {(Em.Exists(men[i]) ? math.distance(Em.GetComponentData<LocalTransform>(men[i]).Position.xz, stood[i].xz) : 0f):F1} m aside");
                _log.AppendLine($"prove: {tests[test]}: opens its wings {When(opened)}, goes {When(went)}, strikes {When(struck)}, is dead {When(ended)}; the House loses {wall - Health(house)} of {wall}" +
                    (tower != Entity.Null ? $", the Watch Tower {first - Health(tower)} of {first}" : "") +
                    $"; the three in its way: {string.Join("; ", said)}; {(thrown < 0f ? "nobody thrown" : $"in the air for {landed - thrown:F2} s, {high:F1} m up")}");
                if (Health(it) > 0) Clear(new List<Entity> { it });
                Clear(men);
                foreach (var e in new[] { house, tower }) if (Health(e) > 0) Em.SetComponentData(e, new Health { Value = 0, Max = Em.GetComponentData<Health>(e).Max });
                yield return new WaitForSeconds(3.5f);
            }
        }

        static string When(float t) => t < 0f ? "never" : $"at {t:F2} s";

        /// <summary>Veilstingers: how often the point shoots, what a shot takes from whom.</summary>
        static IEnumerator ProveShots(float2 at, int from, int to)
        {
            var s = BorderSettings.Get();
            for (int n = from; n <= to; n++)
            {
                // They must not hold their place: on Hold nobody looks for an enemy.
                var all = Raise("Veilstinger", n, at, new float2(0f, 1f), Curse, 1.3f);
                // Somebody to shoot at, more than it may leap to, who only stand there and do not die of it.
                var marks = Raise("Spearman", 14, at + new float2(0f, 12f), new float2(0f, -1f), Other, 1.5f);
                foreach (var e in marks)
                {
                    Hold(e);
                    Em.SetComponentData(e, new Health { Value = 100000, Max = 100000 });
                    if (Em.HasComponent<AttackCooldown>(e)) Em.SetComponentData(e, new AttackCooldown { Cooldown = 9999f, Timer = 9999f });
                }
                yield return new WaitForSeconds(3f);
                var was = new int[marks.Count];
                for (int i = 0; i < was.Length; i++) was[i] = Health(marks[i]);
                float began = Time.time, last = 0f, sum = 0f;
                var when = new List<float>();
                var struck = new SortedDictionary<int, int>();       // how much one lost at once: how often
                int mostAtOnce = 0;
                while (Time.time - began < 9f)
                {
                    yield return null;
                    int now = 0;
                    for (int i = 0; i < was.Length; i++)
                    {
                        int h = Health(marks[i]), lost = was[i] - h;
                        was[i] = h;
                        if (lost <= 0) continue;
                        now++;
                        sum += lost;
                        struck[lost] = struck.TryGetValue(lost, out int c) ? c + 1 : 1;
                    }
                    if (now == 0) continue;
                    mostAtOnce = Mathf.Max(mostAtOnce, now);
                    if (Time.time - last > 0.3f) when.Add(Time.time);
                    last = Time.time;
                }
                var link = Em.GetComponentData<VeilstingerLink>(all[0]);
                float every = when.Count > 1 ? (when[when.Count - 1] - when[0]) / (when.Count - 1) : 0f;
                var losses = new List<string>();
                foreach (var pair in struck) losses.Add($"{pair.Value} x {pair.Key}");
                // Another of the curse's own that happens to stand there shoots as well.
                int strangers = 0;
                using (var q = Em.CreateEntityQuery(typeof(BorderUnitTag), typeof(LocalTransform)))
                using (var who = q.ToEntityArray(Allocator.Temp))
                    foreach (var e in who)
                        if (!all.Contains(e) && math.distance(Em.GetComponentData<LocalTransform>(e).Position.xz, at) < 40f) strangers++;
                if (strangers > 0) losses.Add($"({strangers} other creatures near)");
                _log.AppendLine($"prove: {n} Veilstinger(s): a group of {link.Count}, struck every {every:F2} s, {mostAtOnce} at once, losses {string.Join(", ", losses)}; {sum / 9f:F0} damage a second in all " +
                    $"(rule: +{Mathf.Min(s.veilstingerLinkDamageMax, Mathf.Max(0, n - 1) * s.veilstingerLinkDamage):P0})");
                Clear(all);
                Clear(marks);
                yield return new WaitForSeconds(1f);
            }
        }

        static void Hold(Entity e)
        {
            TransientState.SetFlag<HoldPositionTag>(Em, e);
            if (Em.HasComponent<DesiredDestination>(e)) Em.SetComponentData(e, new DesiredDestination { Has = 0 });
        }
    }
}
