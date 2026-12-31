// BacklogCheck.Duels.cs
// What a unit is worth in a fight: groups set against each other on open ground in a running
// match, several fights at a time, with whatever research their sides have. Orders for BacklogCheck:
//   noai                              the computer player keeps its hands off
//   foetech <id> ...                  Red learns at once (tech: the same for us)
//   try <unit> <what> <n> ...         other numbers for a unit, for these orders only and not on its asset:
//                                     hp, damage, cooldown, aoe, speed, melee, ranged, siege (its armour),
//                                     bonus (against the tag its bonus is for)
//   trytech <tech> <stat> <stat>      what a tech raises: the first becomes the second. Before it is learnt
//   duel <name> <who> vs <who>        one fight more; <who> is <unit> <n> [<unit> <n> ...], we on the
//                                     left, Red on the right. "kites" before the units: they drive away
//                                     from whoever comes near, and shoot as they can. b:<building> 1:
//                                     a building instead, which the others are sent to take down
//   fight <s>                         fights them all, for so many seconds of the match at most
// Told of each: who was left and with how much of their health, and when the first and the last fell.

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using TheWaningBorder.AI;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.EditorTools
{
    public static partial class BacklogCheck
    {
        sealed class Camp
        {
            public Faction F;
            public string Told = "";
            public bool Kites;
            public readonly List<(string id, int n)> Who = new();
            public readonly List<Entity> All = new();
            public int Hp, Left, Alive;
            public float Worth, FirstLoss, LastLoss;
        }

        static readonly List<(string name, Camp[] camps)> _duels = new();

        static string NoAi(EntityManager em)
        {
            var brains = All(em, typeof(AIBrain));
            foreach (var e in brains) { var b = em.GetComponentData<AIBrain>(e); b.IsActive = 0; em.SetComponentData(e, b); }
            return brains.Length + " asleep";
        }

        static string FoeTech(string[] a) { foreach (var t in a.Skip(1)) FactionResearchState.Instance.CompleteResearch(Faction.Red, t); return "Red has learnt"; }

        static readonly Dictionary<string, List<(string what, float n)>> _tries = new();

        /// <summary>Whoever of this kind is set up from now on has these numbers; its asset is not touched.</summary>
        static string Try(string[] a)
        {
            var all = _tries[a[1]] = new List<(string, float)>();
            for (int i = 2; i + 1 < a.Length; i += 2) all.Add((a[i], F(a[i + 1])));
            return null;
        }

        static void AsTried(EntityManager em, Entity e, string id)
        {
            if (!_tries.TryGetValue(id, out var all)) return;
            var armour = em.GetComponentData<Defense>(e);
            foreach (var (what, v) in all)
                switch (what)
                {
                    case "hp": em.SetComponentData(e, new Health { Value = (int)v, Max = (int)v }); break;
                    case "damage": em.SetComponentData(e, new Damage { Value = (int)v }); break;
                    case "cooldown": { var c = em.GetComponentData<AttackCooldown>(e); c.Cooldown = v; em.SetComponentData(e, c); break; }
                    case "aoe": em.SetComponentData(e, new AOEShooterData { Radius = v }); break;
                    case "speed": em.SetComponentData(e, new MoveSpeed { Value = v }); break;
                    case "melee": armour.Melee = (int)v; break;
                    case "ranged": armour.Ranged = (int)v; break;
                    case "siege": armour.Siege = (int)v; break;
                    case "bonus":
                        em.SetComponentData(e, UnitTagParse.Bonus(TechCatalog.Unit(id).bonusVsTags
                            .Select(b => new DamageBonus { vsTag = b.vsTag, amount = v }).ToList()));
                        break;
                    default: throw new System.ArgumentException("no such number: " + what);
                }
            em.SetComponentData(e, armour);
        }

        static string TryTech(string[] a)
        {
            if (!TechCatalog.TryGetTechnology(a[1], out var d)) return "no such tech: " + a[1];
            d.effectsList = d.effectsList.Select(e => new TechEffectEntry { Target = e.Target, Stat = e.Stat == a[2] ? a[3] : e.Stat, Op = e.Op, Value = e.Value }).ToList();
            return null;
        }

        static string DuelOf(string[] a)
        {
            var camps = new[] { new Camp { F = Me }, new Camp { F = Faction.Red } };
            int side = 0;
            for (int i = 2; i < a.Length; i++)
            {
                if (a[i] == "vs") { side = 1; continue; }
                if (a[i] == "kites") { camps[side].Kites = true; camps[side].Told += "kiting "; continue; }
                int n = int.Parse(a[i + 1]);
                camps[side].Who.Add((a[i], n));
                camps[side].Told += (camps[side].Who.Count > 1 ? " + " : "") + n + " " + a[i].Replace("Alanthor_", "").Replace("Runai_", "").Replace("Sect_", "");
                i++;
            }
            _duels.Add((a[1], camps));
            return null;
        }

        static IEnumerator Fight(EntityManager em, float most)
        {
            var spots = Spots(em, 5, 74f);
            if (spots.Count == 0) { _log.AppendLine("fight: no open ground on this map"); yield break; }
            _log.AppendLine($"fight: {_duels.Count} duels, {spots.Count} at a time");
            for (int i = 0; i < _duels.Count; i += spots.Count)
            {
                var some = _duels.Skip(i).Take(spots.Count).Select((d, k) => One(em, d.name, d.camps, spots[k], most)).ToArray();
                var run = Together(some);
                while (run.MoveNext()) yield return run.Current;
                yield return Until(() => false, 4f);
            }
            _duels.Clear();
        }

        static float WorthOf(string id)
        {
            var c = TechCatalog.Unit(id).cost;
            return c.Supplies + 3f * c.Iron + 5f * c.Veilstone;
        }

        static IEnumerator One(EntityManager em, string name, Camp[] camps, float3 at, float most)
        {
            for (int s = 0; s < 2; s++)
            {
                var c = camps[s];
                float row = 0f, back = s == 0 ? -1f : 1f;
                foreach (var (id, n) in c.Who)
                {
                    if (id.StartsWith("b:"))
                    {
                        var p = at + new float3(0f, 0f, back * 13f);
                        p.x = math.round(p.x / 2f) * 2f; p.z = math.round(p.z / 2f) * 2f;
                        p.y = TerrainUtility.GetHeight(p.x, p.z);
                        var b = BuildingFactory.Create(em, id.Substring(2), p, c.F);
                        if (em.HasComponent<UnderConstruction>(b)) em.RemoveComponent<UnderConstruction>(b);
                        c.All.Add(b);
                        continue;
                    }
                    int wide = math.max(1, (int)math.ceil(math.sqrt(n * 2.5f)));
                    float gap = TechCatalog.Unit(id).radius > 1f ? 3f : 1.7f;
                    for (int i = 0; i < n; i += wide)
                    {
                        for (int k = 0; k < math.min(wide, n - i); k++)
                            c.All.Add(SpawnAt(em, id, 1, c.F, at + new float3((k - (wide - 1) * 0.5f) * gap, 0f, back * (13f + row)))[0]);
                        row += gap;
                    }
                    c.Worth += n * WorthOf(id);
                }
            }
            yield return Until(() => false, 1f);
            foreach (var c in camps) c.Hp = c.All.Sum(e => Health(em, e));
            string first = string.Join(" vs ", camps.Select(c => Of(em, c.All[0], c)));
            for (int s = 0; s < 2; s++)
                foreach (var e in camps[s].All)
                {
                    if (em.HasComponent<BuildingTag>(e)) continue;
                    var house = camps[1 - s].All.FirstOrDefault(x => em.HasComponent<BuildingTag>(x));
                    if (house != Entity.Null) CommandRouter.IssueAttack(em, e, house, CommandSource.AI);
                    else CommandRouter.IssueAttackMove(em, e, TerrainUtility.SnapToTerrain(at + new float3(0f, 0f, s == 0 ? 8f : -8f)));
                }
            float began = SimClock.Now, think = 0f;
            var count = new int[2];
            for (int s = 0; s < 2; s++) count[s] = camps[s].All.Count;
            while (SimClock.Now - began < most)
            {
                yield return null;
                for (int s = 0; s < 2; s++)
                {
                    var c = camps[s];
                    c.Left = c.Alive = 0;
                    foreach (var e in c.All) { int h = Health(em, e); c.Left += h; if (h > 0) c.Alive++; }
                    if (c.Alive < count[s]) { if (c.FirstLoss == 0f) c.FirstLoss = SimClock.Now - began; c.LastLoss = SimClock.Now - began; count[s] = c.Alive; }
                }
                if (camps[0].Alive == 0 || camps[1].Alive == 0) break;
                if (SimClock.Now < think) continue;
                think = SimClock.Now + 0.5f;
                for (int s = 0; s < 2; s++) if (camps[s].Kites) Away(em, camps[s], camps[1 - s], at);
            }
            string won = camps[0].Alive > 0 && camps[1].Alive > 0 ? "nobody yet" : camps[0].Alive > 0 ? "WE" : "RED";
            _log.AppendLine($"duel {name}: {camps[0].Told} ({camps[0].Worth:0}) vs {camps[1].Told} ({camps[1].Worth:0}): {won} after {SimClock.Now - began:0} s; left "
                + string.Join(", ", camps.Select(c => $"{c.Alive} of {c.All.Count} ({100f * c.Left / math.max(1, c.Hp):0} % of {c.Hp} hp{(c.FirstLoss > 0f ? $", losses from {c.FirstLoss:0} to {c.LastLoss:0} s" : "")})")) + "; " + first);
            Fall(em, camps.SelectMany(c => c.All));
        }

        static string Of(EntityManager em, Entity e, Camp c)
        {
            string armour = em.HasComponent<Defense>(e) ? em.GetComponentData<Defense>(e) is var d ? $"{d.Melee}/{d.Ranged}/{d.Siege}/{d.Magic}" : "" : "none";
            return $"{Health(em, e)} hp, {(em.HasComponent<Damage>(e) ? em.GetComponentData<Damage>(e).Value : 0)} dmg, armour {armour}";
        }

        /// <summary>As a player drives them: off in a circle round the place once somebody comes near.</summary>
        static void Away(EntityManager em, Camp c, Camp foes, float3 at)
        {
            foreach (var e in c.All)
            {
                if (Health(em, e) <= 0) continue;
                var p = Pos(em, e);
                float near = float.MaxValue;
                float3 from = default;
                foreach (var f in foes.All) if (Health(em, f) > 0 && math.distance(Pos(em, f).xz, p.xz) is var d && d < near) { near = d; from = Pos(em, f); }
                if (near > 9f) continue;
                float3 away = math.normalizesafe(new float3(p.x - from.x, 0f, p.z - from.z), new float3(0f, 0f, 1f)), outward = p - at;
                // At the rim of the open ground it turns along it.
                if (math.length(outward.xz) > 22f && math.dot(math.normalizesafe(outward.xz), away.xz) > 0.2f)
                {
                    var o = math.normalizesafe(new float3(outward.x, 0f, outward.z));
                    var along = new float3(o.z, 0f, -o.x);
                    away = math.normalizesafe(along * (math.dot(along, away) >= 0f ? 1f : -1f) - o * 0.35f);
                }
                CommandRouter.IssueMove(em, e, TerrainUtility.SnapToTerrain(p + away * 10f));
            }
        }
    }
}
