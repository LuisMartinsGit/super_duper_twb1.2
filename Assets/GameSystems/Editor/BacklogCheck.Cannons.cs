// BacklogCheck.Cannons.cs
// The Cannon's cone (docs/Design/Age_1_Alanthor.md § Siege Yard, decision 159): how often Cannons
// shoot while their targets keep changing, in a running match. Orders for BacklogCheck:
//   cannons <s> [rapid] [what ...]   each for so many seconds, one after the other; rapid: with the
//                                    Cannon's two skills researched
//     march    three in a formation on the attack, past enemies who live for a short while
//     field    two that stand, enemies before and behind them who live for a short while
//     orders   two told to shoot at somebody else every three seconds, before and behind them in turn
//     drive    one sent back and forth while it reloads, then told to shoot
//     wall     two on a wall, enemies as in field
// "Silent" are the seconds in which one was loaded, had somebody within its reach, and did not shoot.

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using TheWaningBorder.Abilities;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Rendering;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.EditorTools
{
    public static partial class BacklogCheck
    {
        sealed class Gun
        {
            public Entity E;
            public float Was, Near, Silent, Since, Longest;
            public int Shots;
        }

        static float3 _laneAt, _laneTo;

        static IEnumerator Cannons(EntityManager em, string[] a)
        {
            float seconds = F(a[1]);
            var what = a.Skip(2).Where(x => x != "rapid").ToList();
            if (a.Contains("rapid"))
                foreach (var t in new[] { CannonSkillSystem.ShrapnelTech, CannonSkillSystem.RapidFireTech }) FactionResearchState.Instance.CompleteResearch(Me, t);
            if (!Lane(em, 92f, 18f)) { _log.AppendLine("cannons: no open lane on this map"); yield break; }
            foreach (string w in what.Count > 0 ? what : new List<string> { "march", "field", "orders", "drive", "wall" })
            {
                var guns = new List<Gun>();
                var others = new List<Entity>();
                var foes = new List<Entity>();
                IEnumerator run = w == "march" ? March(em, seconds, guns, others, foes) : w == "drive" ? Drive(em, seconds, guns, foes)
                    : w == "orders" ? Orders(em, seconds, guns, foes) : FieldOf(em, seconds, guns, foes, w == "wall");
                while (run.MoveNext()) yield return run.Current;
                _log.AppendLine($"cannons: {w}{(a.Contains("rapid") ? " (skills)" : "")}: " + string.Join("; ", guns.Select(g =>
                    $"{g.Shots} shots in {g.Near:0} s with somebody in reach, silent {g.Silent:0.0} s, {math.max(g.Longest, g.Since):0.0} s at the longest")));
                Fall(em, guns.Select(g => g.E).Concat(others).Concat(foes));
                yield return Until(() => false, 4f);
            }
        }

        /// <summary>An open, even strip of the map with nothing on it, as near home as there is one.</summary>
        static bool Lane(EntityManager em, float length, float half)
        {
            var grid = PassabilityGrid.Instance;
            TerrainUtility.GetPlayableBounds(out var min, out var max);
            float3 home = Pos(em, Home(em));
            var taken = All(em, typeof(BuildingTag), typeof(Unity.Transforms.LocalTransform)).Select(e => Pos(em, e)).ToList();
            float best = float.MaxValue;
            for (float x = min.x + 12f; x < max.x - 12f; x += 8f)
                for (float z = min.y + 12f; z < max.y - 12f; z += 8f)
                    for (int t = 0; t < 8; t++)
                    {
                        var way = new float3(math.sin(t * math.PI / 4f), 0f, math.cos(t * math.PI / 4f));
                        var side = new float3(way.z, 0f, -way.x);
                        var from = TerrainUtility.SnapToTerrain(new float3(x, 0f, z));
                        float d = math.distance(from.xz, home.xz);
                        if (d >= best || d < 45f) continue;
                        var to = from + way * length;
                        if (to.x < min.x + 12f || to.z < min.y + 12f || to.x > max.x - 12f || to.z > max.y - 12f) continue;
                        bool ok = true;
                        for (float l = -6f; ok && l <= length; l += 4f)
                            for (float s = -half; ok && s <= half; s += 4f)
                            {
                                var p = TerrainUtility.SnapToTerrain(from + way * l + side * s);
                                ok = grid.IsPassable(grid.WorldToCell(p)) && math.abs(p.y - from.y) < 4f;
                            }
                        if (!ok || taken.Any(b => math.distance(b.xz, (from + way * length * 0.5f).xz) < length * 0.5f + 20f)) continue;
                        best = d; _laneAt = from; _laneTo = TerrainUtility.SnapToTerrain(to);
                    }
            return best < float.MaxValue;
        }

        static float3 InLane(float ahead, float right)
        {
            float3 way = math.normalizesafe(new float3(_laneTo.x - _laneAt.x, 0f, _laneTo.z - _laneAt.z));
            return TerrainUtility.SnapToTerrain(_laneAt + way * ahead + new float3(way.z, 0f, -way.x) * right);
        }

        static bool Lives(EntityManager em, Entity e) => em.Exists(e) && em.HasComponent<Health>(e) && em.GetComponentData<Health>(e).Value > 0;

        static Gun GunOf(Entity e) => new Gun { E = e };

        /// <summary>Counts for one frame of the match; true for whoever has just shot.</summary>
        static void Count(EntityManager em, List<Gun> guns, List<Entity> foes, ref float clock, System.Action<Gun> shot = null)
        {
            float dt = SimClock.Now - clock;
            clock = SimClock.Now;
            foreach (var g in guns)
            {
                if (!Lives(em, g.E)) continue;
                var s = em.GetComponentData<ArcherState>(g.E);
                float now = math.max(0f, s.CooldownTimer), sees = math.min(s.MaxRange, em.GetComponentData<LineOfSight>(g.E).Radius);
                bool fired = now > g.Was + 0.3f;
                g.Was = now;
                if (fired) { g.Shots++; g.Longest = math.max(g.Longest, g.Since); g.Since = 0f; shot?.Invoke(g); }
                float3 at = Pos(em, g.E);
                bool reach = foes.Any(f => Lives(em, f) && TargetGeometry.SurfaceDistXZ(em, at, f) is var d && d >= s.MinRange && d <= sees);
                if (!reach) continue;
                g.Near += dt;
                if (now <= 0f) { g.Silent += dt; g.Since += dt; }
            }
        }

        /// <summary>Whoever has been aimed at for so long is dead, as if somebody else had struck him down.</summary>
        static void Brief(EntityManager em, List<Gun> guns, List<Entity> foes, Dictionary<Entity, float> since, float life)
        {
            foreach (var g in guns)
                if (Lives(em, g.E) && em.GetComponentData<Target>(g.E).Value is var t && t != Entity.Null && !since.ContainsKey(t)) since[t] = SimClock.Now;
            foreach (var f in foes)
                if (Lives(em, f) && since.TryGetValue(f, out float from) && SimClock.Now - from > life) em.SetComponentData(f, new Health { Value = 0, Max = 1 });
        }

        static IEnumerator March(EntityManager em, float seconds, List<Gun> guns, List<Entity> others, List<Entity> foes)
        {
            for (int i = 0; i < 3; i++) guns.Add(GunOf(SpawnAt(em, "Alanthor_Trebuchet", 1, Me, InLane(0f, (i - 1) * 4f))[0]));
            for (int i = 0; i < 6; i++) others.Add(SpawnAt(em, "Alanthor_Spearman", 1, Me, InLane(5f, (i - 2.5f) * 2f))[0]);
            for (int i = 0; i < 14; i++) foes.Add(Post(em, InLane(18f + i * 5f, (i % 2 == 0 ? 1f : -1f) * (14f + i % 3))));
            yield return Until(() => false, 1f);
            CommandRouter.IssueFormationAttackMove(em, guns.Select(g => g.E).Concat(others).ToList(), InLane(90f, 0f), FormationShape.Box);
            var since = new Dictionary<Entity, float>();
            float clock = SimClock.Now;
            for (float end = clock + seconds; SimClock.Now < end && foes.Any(f => Lives(em, f));)
            {
                yield return null;
                Count(em, guns, foes, ref clock);
                Brief(em, guns, foes, since, 3f);
            }
            _log.AppendLine($"cannons: march: {foes.Count(f => !Lives(em, f))} of {foes.Count} enemies fell, the Cannons came {string.Join(", ", guns.Select(g => math.distance(Pos(em, g.E).xz, _laneAt.xz).ToString("0")))} m far");
        }

        static IEnumerator FieldOf(EntityManager em, float seconds, List<Gun> guns, List<Entity> foes, bool wall)
        {
            for (int i = 0; i < 2; i++)
            {
                float3 at = InLane(46f, (i - 0.5f) * 8f);
                guns.Add(GunOf(wall ? EmplacedTrebuchet.Create(em, at, Me) : SpawnAt(em, "Alanthor_Trebuchet", 1, Me, at)[0]));
            }
            var since = new Dictionary<Entity, float>();
            var off = new List<float>();
            float clock = SimClock.Now;
            int made = 0;
            for (float end = clock + seconds; SimClock.Now < end;)
            {
                while (foes.Count(f => Lives(em, f)) < 3)
                {
                    float turn = math.radians((made * 37) % 50 - 25), far = 20f + made % 3 * 3f;
                    foes.Add(Post(em, InLane(46f + (made % 2 == 0 ? 1f : -1f) * math.cos(turn) * far, math.sin(turn) * far)));
                    made++;
                }
                yield return null;
                Count(em, guns, foes, ref clock, g => { if (wall) off.Add(DrawnOff(em, g.E)); });
                Brief(em, guns, foes, since, 2.5f);
            }
            if (wall) _log.AppendLine($"cannons: wall: at each shot its muzzle was drawn {string.Join(", ", off.Select(o => o.ToString("0")))} degrees beside its target");
        }

        /// <summary>How far beside its target a wall's Cannon is drawn; -1: it is not drawn, or has no target any more.</summary>
        static float DrawnOff(EntityManager em, Entity gun)
        {
            var at = em.GetComponentData<Target>(gun).Value;
            if (at == Entity.Null || !em.Exists(at) || !EntityViewManager.Instance.TryGetView(gun, out var view)
                || view.GetComponentInChildren<PaintedEngine>() is not { } engine) return -1f;
            Vector3 way = (Vector3)Pos(em, at) - engine.place.position;
            return Vector2.Angle(new Vector2(way.x, way.z), new Vector2(engine.place.forward.x, engine.place.forward.z));
        }

        static IEnumerator Orders(EntityManager em, float seconds, List<Gun> guns, List<Entity> foes)
        {
            for (int i = 0; i < 2; i++) guns.Add(GunOf(SpawnAt(em, "Alanthor_Trebuchet", 1, Me, InLane(46f, (i - 0.5f) * 8f))[0]));
            foreach (var (ahead, right) in new[] { (22f, -5f), (-22f, 5f), (20f, 9f), (-24f, -8f) }) foes.Add(Post(em, InLane(46f + ahead, right)));
            yield return Until(() => false, 0.5f);
            float clock = SimClock.Now, next = clock;
            int k = 0;
            for (float end = clock + seconds; SimClock.Now < end;)
            {
                if (SimClock.Now >= next) { foreach (var g in guns) CommandRouter.IssueAttack(em, g.E, foes[k % foes.Count]); k++; next += 3f; }
                yield return null;
                Count(em, guns, foes, ref clock);
            }
        }

        static IEnumerator Drive(EntityManager em, float seconds, List<Gun> guns, List<Entity> foes)
        {
            guns.Add(GunOf(SpawnAt(em, "Alanthor_Trebuchet", 1, Me, InLane(46f, 0f))[0]));
            foes.Add(Post(em, InLane(70f, 0f)));
            var gun = guns[0];
            float reload = em.GetComponentData<AttackCooldown>(gun.E).Cooldown, clock = SimClock.Now, shotAt = -1f, told = clock;
            CommandRouter.IssueAttack(em, gun.E, foes[0]);
            var took = new List<float>();
            var due = new List<float>();
            bool aside = false;
            float turn = 0f;
            for (float end = clock + seconds; SimClock.Now < end;)
            {
                yield return null;
                Count(em, guns, foes, ref clock, _ => { took.Add(clock - told); if (shotAt >= 0f) due.Add(clock - shotAt - reload); shotAt = clock; told = -1f; turn = 0f; });
                if (shotAt < 0f || told >= 0f) continue;
                // It drives from side to side until it should be loaded again, and is told to shoot in the middle of a drive.
                if (clock - shotAt >= reload) { told = clock; CommandRouter.IssueAttack(em, gun.E, foes[0]); }
                else if (clock >= turn) { aside = !aside; turn = clock + 3f; CommandRouter.IssueMove(em, gun.E, InLane(46f, aside ? 9f : -9f)); }
            }
            _log.AppendLine($"cannons: drive: from the order to the shot {string.Join(", ", took.Select(t => t.ToString("0.00")))} s; after the {reload:0.#} s of its reload {string.Join(", ", due.Select(t => t.ToString("0.00")))} s");
        }
    }
}
