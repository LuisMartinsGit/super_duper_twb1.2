// PaintedBuildingFilm.Walls.cs
// EDITOR-ONLY: what the film tool can do with the stone wall, the men on it and the machines of its emplacements (docs/Design/
// Age_1_Alanthor.md § The stone wall). More events for the shot list of PaintedBuildingFilm:
//
//   "0 stone 3 -20 5 20 5 4 Blue"   a stone wall of level 3 from here to there, 4 m off the straight line half way; three actors: its first
//                                   hub, its last, its segment. A side's walls are raised together: lay the one of the highest level first
//   "0 link 0 4 Blue"               a stretch between two hubs that stand: its segment is an actor
//   "1 fit 2 5 1 6"                 the fifth cell of segment 2 is made a tower (1), a ballista mount (4) or a cannon mount (5) in 6 seconds:
//                                   the cell is an actor. A gate is "convert"
//   "5 walls 2 Blue"                all walls of that side are raised to this level
//   "9 engine 3"                    the machine that stands on actor 3 is an actor
//   "20 replace 3"                  the player has the lost machine of actor 3 replaced (and can pay for it)
//   "0 men Archer 8 0 -6 Blue"      eight men, four abreast: a squad. Squads are counted from 0 as well
//   "1 climb 0 4 5"                 squad 0 is sent up on the wall, to this place
//   "9 go 0 4 -12"                  squad 0 is sent to this place on the ground
//   "9 at 0 3"                      squad 0 attacks actor 3
//   "9 fight 0 1"                   squad 0 attacks the men of squad 1
//   "3 tell"                        done.txt says how all actors and squads are
//   "3 click 4 5 6"                 and what a click hits that aims at this place, 6 m over the ground
//   "1 press 3 WallToBallista"      the player presses that button of the actions panel for actor 3 (and can pay for it)
//   "0 ai Red Turtle 3000"          the computer player of that side has this character, and at least so much of everything now
//   "60 count Red"                  done.txt says what stands of that side's stone walls, and how many of its men are on them
//   "60 paint"                      done.txt says which materials there are most of: what grows from one to the next is not given back

using System.Collections.Generic;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Issuing;
using TheWaningBorder.Entities;
using TheWaningBorder.Navigation;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static partial class PaintedBuildingFilm
    {
        private static readonly List<List<Entity>> _squads = new List<List<Entity>>();

        /// <summary>A wall goes with all its pieces and an engine with its tower: what is left of one would fall by itself in the next shot.</summary>
        private static void ForgetWalls(EntityManager em)
        {
            var pieces = new List<Entity>();
            foreach (var a in _actors)
                if (em.Exists(a.Entity) && em.HasBuffer<WallInstanceRef>(a.Entity)) AlanthorWall.AppendCells(em, a.Entity, pieces);
            for (int i = pieces.Count - 1; i >= 0; i--)
                if (em.HasComponent<EmplacementCrew>(pieces[i])) pieces.Add(em.GetComponentData<EmplacementCrew>(pieces[i]).Engine);
            foreach (var piece in pieces)
                if (piece != Entity.Null) Remove(em, new Actor { Entity = piece });
            foreach (var squad in _squads)
                foreach (var man in squad) Remove(em, new Actor { Entity = man });
            _squads.Clear();
        }

        private static List<Entity> Squad(EntityManager em, string number)
        {
            var men = _squads[int.Parse(number)];
            men.RemoveAll(e => !em.Exists(e) || em.HasComponent<Health>(e) && em.GetComponentData<Health>(e).Value <= 0);
            return men;
        }

        private static bool DoWall(EntityManager em, Camera cam, string[] a)
        {
            Actor Who(int i) => _actors[int.Parse(a[i])];
            switch (a[1])
            {
                case "stone":
                {
                    float3 from = Place(a[3], a[4]), to = Place(a[5], a[6]), across = math.normalize(new float3(from.z - to.z, 0f, to.x - from.x));
                    var line = new List<float3>();
                    for (int i = 0; i <= 24; i++)
                    {
                        float t = i / 24f;
                        float3 p = math.lerp(from, to, t) + across * (F(a[7]) * 4f * t * (1f - t));
                        line.Add(Ground(p.x, p.z));
                    }
                    Entity one = AlanthorWall.CreateHub(em, from, Side(a[8])), other = AlanthorWall.CreateHub(em, to, Side(a[8]));
                    foreach (var e in new[] { one, other, AlanthorWall.CreateSegmentAlong(em, one, other, line, Side(a[8])) }) _actors.Add(new Actor { Entity = e });
                    AlanthorWall.PromoteFactionWalls(em, Side(a[8]), byte.Parse(a[2]));
                    return true;
                }
                case "link":
                    _actors.Add(new Actor { Entity = AlanthorWall.CreateSegment(em, Who(2).Entity, Who(3).Entity, Side(a[4])) });
                    AlanthorWall.PromoteFactionWalls(em, Side(a[4]), WallTiers.Of(em, Who(2).Entity));
                    return true;
                case "fit":
                {
                    var cell = Cells(em, Who(2))[int.Parse(a[3])];
                    em.AddComponentData(cell, new WallUpgradeState { UpgradeType = byte.Parse(a[4]), Duration = F(a[5]), Remaining = F(a[5]) });
                    _actors.Add(new Actor { Entity = cell });
                    return true;
                }
                case "walls": AlanthorWall.PromoteFactionWalls(em, Side(a[3]), byte.Parse(a[2])); return true;
                case "engine": _actors.Add(new Actor { Entity = em.GetComponentData<EmplacementCrew>(Who(2).Entity).Engine }); return true;
                case "replace":
                {
                    var mount = Who(2).Entity;
                    var price = EmplacementEquipment.CostOf(EmplacementEquipment.EngineIdOf(em, mount));
                    TheWaningBorder.Economy.FactionEconomy.Add(em, em.GetComponentData<FactionTag>(mount).Value, price);
                    _log.AppendLine($"  replace {a[2]}: {(CommandRouter.ReplaceEquipmentDirect(em, mount) ? "ordered" : "refused")}");
                    return true;
                }
                case "men":
                {
                    var men = new List<Entity>();
                    for (int i = 0; i < int.Parse(a[3]); i++)
                    {
                        var man = UnitFactory.Create(em, a[2], Ground(_from.x + F(a[4]) + (i % 4 - 1.5f) * 1.6f, _from.z + F(a[5]) - i / 4 * 1.6f), Side(a[6]));
                        if (man != Entity.Null) men.Add(man);
                    }
                    _squads.Add(men);
                    return true;
                }
                case "climb":
                {
                    float3 at = Place(a[3], a[4]);
                    if (!WallWalks.TryGetHeight(at.x, at.z, out at.y)) _log.AppendLine($"  climb {a[2]}: there is no wall-walk at {at.x:F1} {at.z:F1}");
                    else _log.AppendLine($"  climb {a[2]}: {WallTopOrders.IssueWallTopMove(em, Squad(em, a[2]), at, 1.6f, CommandSource.LocalPlayer)} men sent to {at}");
                    return true;
                }
                case "go": CommandRouter.IssueFormationMove(em, Squad(em, a[2]), Place(a[3], a[4]), FormationShape.Box); return true;
                case "at":
                    foreach (var man in Squad(em, a[2])) CommandRouter.IssueAttack(em, man, Who(3).Entity);
                    return true;
                case "fight":
                {
                    List<Entity> men = Squad(em, a[2]), them = Squad(em, a[3]);
                    for (int i = 0; i < men.Count && them.Count > 0; i++) CommandRouter.IssueAttack(em, men[i], them[i % them.Count]);
                    return true;
                }
                case "tell": Tell(em, a[0]); return true;
                case "click":
                {
                    float3 at = Place(a[2], a[3]);
                    at.y += F(a[4]);
                    var ray = new Ray(cam.transform.position, (Vector3)at - cam.transform.position);
                    string hit = "nothing";
                    if (Physics.Raycast(ray, out var what, 500f))
                    {
                        var piece = what.collider.GetComponentInParent<TheWaningBorder.Core.EntityReference>();
                        hit = $"{(piece != null ? piece.name + " " + piece.Entity : what.collider.name)} at {what.point}";
                    }
                    _log.AppendLine($"  {a[0]} click {at}: {hit}");
                    return true;
                }
                case "press":
                {
                    var side = em.GetComponentData<FactionTag>(Who(2).Entity).Value;
                    TheWaningBorder.Economy.FactionEconomy.Add(em, side, TheWaningBorder.Core.Cost.Of(2000, 2000, 2000));
                    var panel = UnityEngine.Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.ActionsPanelPrefabBinder>(FindObjectsInactive.Include);
                    var press = typeof(TheWaningBorder.UI.Ingame.ActionsPanelPrefabBinder).GetMethod("ExecuteSpecial", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    bool known = panel != null && (bool)press.Invoke(panel, new object[] { em, Who(2).Entity, new TheWaningBorder.UI.ActionButton { Id = a[3] } });
                    _log.AppendLine($"  {a[0]} press {a[2]} {a[3]}: {(panel == null ? "no panel" : known ? "pressed" : "no such button")}");
                    return true;
                }
                case "ai":
                {
                    using var brains = em.CreateEntityQuery(typeof(TheWaningBorder.AI.AIBrain)).ToEntityArray(Unity.Collections.Allocator.Temp);
                    foreach (var e in brains)
                    {
                        var brain = em.GetComponentData<TheWaningBorder.AI.AIBrain>(e);
                        if (brain.Owner != Side(a[2])) continue;
                        brain.Personality = (TheWaningBorder.AI.AIPersonality)System.Enum.Parse(typeof(TheWaningBorder.AI.AIPersonality), a[3]);
                        em.SetComponentData(e, brain);
                    }
                    int least = int.Parse(a[4]);
                    if (TheWaningBorder.Economy.FactionEconomy.TryGetResources(em, Side(a[2]), out var has))
                        TheWaningBorder.Economy.FactionEconomy.Add(em, Side(a[2]), TheWaningBorder.Core.Cost.Of(
                            math.max(0, least - has.Supplies), math.max(0, least - has.Iron), math.max(0, least - has.Veilstone)));
                    return true;
                }
                case "count": Count(em, a[0], Side(a[2])); return true;
                case "paint": Paint(a[0]); return true;
                default: return false;
            }
        }

        private static void Paint(string when)
        {
            var n = new Dictionary<string, int>();
            int all = 0;
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
            {
                string what = $"{m.name} [{(m.shader != null ? m.shader.name : "?")}]";
                n.TryGetValue(what, out int k);
                n[what] = k + 1;
                all++;
            }
            var most = new List<KeyValuePair<string, int>>(n);
            most.Sort((x, y) => y.Value.CompareTo(x.Value));
            var text = new System.Text.StringBuilder($"  {when} {all} materials:");
            for (int i = 0; i < most.Count && i < 14; i++) text.Append($"\n      {most[i].Value} {most[i].Key}");
            _log.AppendLine(text.ToString());
        }

        private static void Count(EntityManager em, string when, Faction side)
        {
            var n = new SortedDictionary<string, int>();
            void One(string what) { n.TryGetValue(what, out int k); n[what] = k + 1; }
            using (var hubs = em.CreateEntityQuery(typeof(WallHubTag), typeof(FactionTag)).ToEntityArray(Unity.Collections.Allocator.Temp))
                foreach (var e in hubs)
                    if (em.GetComponentData<FactionTag>(e).Value == side) One($"hub{WallTiers.Of(em, e)}");
            using (var cells = em.CreateEntityQuery(typeof(WallInstanceTag), typeof(FactionTag)).ToEntityArray(Unity.Collections.Allocator.Temp))
                foreach (var e in cells)
                {
                    if (em.GetComponentData<FactionTag>(e).Value != side) continue;
                    string what = em.HasComponent<WallGateTag>(e) ? "gate" : em.HasComponent<WallTowerTag>(e) ? "tower" : em.HasComponent<EmplacementTag>(e) ? "mount" : "section";
                    One(what + WallTiers.Of(em, e));
                    if (em.HasComponent<UnderConstruction>(e)) One("at work");
                    if (em.HasComponent<WallUpgradeState>(e)) One($"turning into {em.GetComponentData<WallUpgradeState>(e).UpgradeType} in {em.GetComponentData<WallUpgradeState>(e).Duration:F0} s");
                }
            using (var men = em.CreateEntityQuery(typeof(UnitTag), typeof(FactionTag), typeof(LocalTransform)).ToEntityArray(Unity.Collections.Allocator.Temp))
                foreach (var e in men)
                {
                    if (em.GetComponentData<FactionTag>(e).Value != side) continue;
                    One("men");
                    float3 at = em.GetComponentData<LocalTransform>(e).Position;
                    if (at.y - Ground(at.x, at.z).y > 4f) One("men up there");
                }
            var text = new System.Text.StringBuilder($"  {when} {side}:");
            foreach (var x in n) text.Append($" {x.Key} {x.Value},");
            _log.AppendLine(text.ToString());
        }

        /// <summary>What is drawn of it.</summary>
        private static string View(Entity e)
        {
            if (TheWaningBorder.Rendering.EntityViewManager.Instance == null || !TheWaningBorder.Rendering.EntityViewManager.Instance.TryGetView(e, out var go) || go == null) return "NOT DRAWN";
            var painted = go.GetComponentInChildren<TheWaningBorder.Rendering.PaintedBuilding>(true);
            int on = 0, all = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { all++; if (r.enabled && r.gameObject.activeInHierarchy) on++; }
            return $"drawn by {go.name}{(go.activeInHierarchy ? "" : " (off)")}{(painted != null ? " as " + painted.model.id : "")}, {on} of {all} renderers";
        }

        private static void Tell(EntityManager em, string when)
        {
            for (int i = 0; i < _actors.Count; i++)
            {
                var e = _actors[i].Entity;
                if (!em.Exists(e)) { _log.AppendLine($"  {when} actor {i}: gone"); continue; }
                string hp = em.HasComponent<Health>(e) ? $" health {em.GetComponentData<Health>(e).Value} of {em.GetComponentData<Health>(e).Max}" : "";
                string crew = "";
                if (em.HasComponent<WallUpgradeState>(e)) crew = $" turning into {em.GetComponentData<WallUpgradeState>(e).UpgradeType}: {em.GetComponentData<WallUpgradeState>(e).Remaining:F1} of {em.GetComponentData<WallUpgradeState>(e).Duration:F0} s to go";
                if (em.HasComponent<EmplacementCrew>(e))
                {
                    var c = em.GetComponentData<EmplacementCrew>(e);
                    crew = $" engine {(c.Engine != Entity.Null && em.Exists(c.Engine) ? em.GetComponentData<LocalTransform>(c.Engine).Position.ToString() : "none")} restore {c.Restore:F1}";
                }
                _log.AppendLine($"  {when} actor {i}: {TheWaningBorder.Entities.BuildingIds.Of(e, em)} level {WallTiers.Of(em, e)} at {em.GetComponentData<LocalTransform>(e).Position}{hp}{crew} {View(e)}");
            }
            for (int s = 0; s < _squads.Count; s++)
            {
                var text = new System.Text.StringBuilder($"  {when} squad {s}:");
                foreach (var man in _squads[s])
                {
                    if (!em.Exists(man)) { text.Append(" gone"); continue; }
                    float3 at = em.GetComponentData<LocalTransform>(man).Position;
                    text.Append($" ({at.x - _from.x:F1} {at.z - _from.z:F1} {at.y - Ground(at.x, at.z).y:F1}{(em.HasComponent<LayerTraversalState>(man) ? " way" : "")})");
                }
                _log.AppendLine(text.ToString());
            }
        }
    }
}
