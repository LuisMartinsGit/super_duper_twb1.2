// FeraldisPlayProbe.cs
// Plays Feraldis as the human side of a normal skirmish, for checks and screenshots.
//
//   Waning Border > Debug > Feraldis Play: Launch Age 0 / Launch Age 1   (play mode first)
//   Waning Border > Debug > Feraldis Play: Run Orders
//       runs Temp/feraldis-orders.txt, one order a line. Buildings and units are
//       named <id>[#n], the n-th of the local player's, 1 by default:
//         rich                        speed <x>
//         place <building id> [worker]  the real order, on the nearest legal spot
//         order <building id>           the build menu's own orders: a plan, built by our workers
//         force <building id> [x]     there it stands, without asking the rules
//         minespot                    places a Veilstone Mine by the nearest legal outcrop
//         finish                      completes every site of ours
//         spawn <unit id> <n> [enemy] [x z]
//         draw|cancel <building>      path <building> <byte>
//         staff|offer <building> <n>  sends n idle slaves
//         kill <building or unit>     attackmove <unit> <x> <z>
//         relic <unit>                glow <unit> <value>
//         crew <building> <n>          shift <extractor> <1|0>      research <building> <tech>   level <building>
//         outcrops                    map is read from Temp/feraldis-map.txt at launch (BrokenOath)
//         wall <m> <half m> [arc]      a wall that far in front of home (its last hub is WallHub), gate   turns the middle of it into one
//         pool <share>                how full our Blood Pools are       bays <bought> <running>   of our Forges
//         select <id>                 buttons   cam <id> <zoom> [yaw]   state   where <id>

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.CameraRig;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Feraldis;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Menus;
using TheWaningBorder.World.Regions;

namespace TheWaningBorder.EditorTools
{
    public static class FeraldisPlayProbe
    {
        const string Orders = "Temp/feraldis-orders.txt";

        [MenuItem("Waning Border/Debug/Feraldis Play: Launch Age 0")]
        public static void LaunchAge0() => Launch(SkirmishStartAge.Age0);

        [MenuItem("Waning Border/Debug/Feraldis Play: Launch Age 1")]
        public static void LaunchAge1() => Launch(SkirmishStartAge.Age2);

        [MenuItem("Waning Border/Debug/Feraldis Play: Launch Age 1, Level 1")]
        public static void LaunchLevel1() => Launch(SkirmishStartAge.Age1);

        static void Launch(SkirmishStartAge age)
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[FeraldisPlay] enter play mode first"); return; }
            GameEdition.SetEditorPick("B");
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 2;
            LobbyConfig.SetupSinglePlayer(2);
            LobbyConfig.Slots[0].Type = SlotType.Human;
            LobbyConfig.Slots[0].TeamIndex = Alliances.NoTeam;
            LobbyConfig.Slots[0].StartIndex = 0;
            LobbyConfig.Slots[1].Type = SlotType.AI;
            LobbyConfig.Slots[1].AIDifficulty = LobbyAIDifficulty.Easy;
            LobbyConfig.Slots[1].TeamIndex = Alliances.NoTeam;
            LobbyConfig.Slots[1].StartIndex = 3;
            GameSettings.SelectedMapScene = File.Exists("Temp/feraldis-map.txt") ? File.ReadAllText("Temp/feraldis-map.txt").Trim() : "BrokenOath";
            GameSettings.SpawnSeed = 20261220;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.BorderEnabled = true;
            GameSettings.IsObserver = false;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            GameSettings.StartAge = age;
            GameSettings.PerFactionStartCulture = false;
            GameSettings.StartCulture = Cultures.Feraldis;
            LobbyConfig.ApplyColorSelections();
            Debug.Log("[FeraldisPlay] launching, start age " + age);
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        static EntityManager Em => Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
        static Faction Me => GameSettings.LocalPlayerFaction;

        [MenuItem("Waning Border/Debug/Feraldis Play: Run Orders")]
        public static void Run()
        {
            EditorApplication.isPaused = false;      // Error Pause may have stopped a match on somebody else's error
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[FeraldisPlay] not playing"); return; }
            foreach (string line in File.ReadAllLines(Orders))
            {
                var a = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (a.Length == 0) continue;
                string r;
                try { r = Do(Em, a); }
                catch (System.Exception x) { r = "THREW " + x; }
                Debug.Log($"[FeraldisPlay] {line}: {r}");
            }
        }

        static string Learn(string tech) { FactionResearchState.Instance.CompleteResearch(Me, tech); return "learned"; }

        static string Do(EntityManager em, string[] a)
        {
            switch (a[0])
            {
                case "rich":
                    FactionEconomy.Add(em, Me, Cost.Of(supplies: 20000, iron: 20000, veilstone: 20000));
                    return "ok";
                case "speed": Time.timeScale = F(a[1]); return "ok";
                case "place": return Place(em, a[1]);
                case "force":   // finished, 34 m in front of home, whatever its rules say
                {
                    var at = Pos(em, Capital(em)) + new float3(a.Length > 2 ? F(a[2]) : 0f, 0, -34f);
                    BuildingFactory.Create(em, a[1], TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(at), Me);
                    return "at " + at;
                }
                case "minespot": return MineSpot(em);
                case "order": _asPlayer = true; try { return a[1] == "VeilstoneMine" ? MineSpot(em) : Place(em, a[1]); } finally { _asPlayer = false; }
                case "rebuild":   // a keystone on its own rubble
                {
                    if (!KeystoneRubbles.TryFind(em, Me, a[1], out var at, out _)) return "no rubble of " + a[1];
                    var site = BuildingFactory.Create(em, a[1], at, Me);
                    if (!em.HasComponent<UnderConstruction>(site)) em.AddComponentData(site, new UnderConstruction { Progress = 0.1f, Total = 60f });
                    return "at " + at;
                }
                case "raise":   // every site of mine, as far up as this share
                {
                    int n = 0;
                    foreach (var e in All(em, typeof(UnderConstruction), typeof(FactionTag)))
                    {
                        if (em.GetComponentData<FactionTag>(e).Value != Me) continue;
                        var u = em.GetComponentData<UnderConstruction>(e); u.Progress = u.Total * F(a[1]); em.SetComponentData(e, u); n++;
                    }
                    return n + " sites";
                }
                case "finish":
                {
                    int n = 0;
                    foreach (var e in All(em, typeof(UnderConstruction), typeof(FactionTag)))
                    {
                        if (em.GetComponentData<FactionTag>(e).Value != Me) continue;
                        var u = em.GetComponentData<UnderConstruction>(e);
                        u.Progress = math.max(u.Progress, u.Total - 0.1f);
                        em.SetComponentData(e, u);
                        if (!em.HasComponent<AutoConstructTag>(e)) em.AddComponent<AutoConstructTag>(e);
                        n++;
                    }
                    return n + " sites";
                }
                case "spawn":
                {
                    bool enemy = a.Length > 3 && a[3] == "enemy";
                    float3 at = a.Length > 5 ? new float3(F(a[4]), 0, F(a[5])) : Pos(em, Capital(em)) + new float3(0, 0, -22);
                    for (int i = 0; i < int.Parse(a[2]); i++)
                    {
                        var p = at + new float3(i % 6 * 1.6f, 0, i / 6 * 1.6f);
                        p.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(p.x, p.z);
                        UnitFactory.Create(em, a[1], p, enemy ? Faction.Red : Me);
                    }
                    return "ok at " + at;
                }
                case "draw": return Order(em, a[1], FeraldisOp.RitualDraw, 0);
                case "cancel": return Order(em, a[1], FeraldisOp.RitualCancel, 0);
                case "path": return Order(em, a[1], FeraldisOp.RitualPath, int.Parse(a[2]));
                case "crew": return Order(em, a[1], FeraldisOp.CrewWanted, int.Parse(a[2]));
                case "shift": return Order(em, a[1], FeraldisOp.DroveShift, int.Parse(a[2]));
                case "level": return UpgradeBuildingCommandHelper.Execute(em, Find(em, a[1])).ToString();
                case "research": return FactionResearchState.Instance.HasResearched(Me, a[2]) ? "held" : Learn(a[2]);
                case "relic": return Order(em, a[1], FeraldisOp.CastRelic, 0);
                case "op": return Order(em, a[1], (FeraldisOp)int.Parse(a[2]), int.Parse(a[3]));
                case "staff":
                case "offer":
                case "thrall":
                {
                    var b = Find(em, a[1]);
                    int n = 0, want = int.Parse(a[2]);
                    foreach (var e in All(em, typeof(UnitTypeId), typeof(FactionTag)))
                    {
                        if (n == want) break;
                        if (em.GetComponentData<FactionTag>(e).Value != Me || em.GetComponentData<UnitTypeId>(e).Value.ToString() != (a[0] == "thrall" ? "Feraldis_Spearman" : "Feraldis_Slave")
                            || em.HasComponent<FeraldisErrand>(e) || em.HasComponent<StaffAssignment>(e)) continue;
                        CommandRouter.IssueFeraldisOrder(em, e, b, a[0] == "staff" ? FeraldisOp.Staff : FeraldisOp.Offer);
                        n++;
                    }
                    return n + " sent";
                }
                case "kill":
                {
                    var e = Find(em, a[1]);
                    var h = em.GetComponentData<Health>(e); h.Value = 0; em.SetComponentData(e, h);
                    return "ok";
                }
                case "attackmove":
                    CommandRouter.IssueAttackMove(em, Find(em, a[1]), TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(new float3(F(a[2]), 0, F(a[3]))));
                    return "ok";
                case "glow":
                {
                    var e = Find(em, a[1]);
                    var g = em.GetComponentData<BoundGlow>(e); g.Value = F(a[2]); em.SetComponentData(e, g);
                    return "ok";
                }
                case "wall":
                {
                    var c = Pos(em, Capital(em)); float at = F(a[1]), half = F(a[2]); bool arc = a.Length > 3;
                    var pts = new List<float3>(); var kinds = new List<CommandRouter.WallPathKind>();
                    for (int i = 0; i <= 20; i++)
                    {
                        float x = half * (i / 10f - 1f), z = -at + (arc ? 6f * math.abs(i / 10f - 1f) : 0f);
                        pts.Add(TheWaningBorder.World.Terrain.TerrainUtility.SnapToTerrain(new float3(c.x + x, 0, c.z + z)));
                        kinds.Add(i % 10 == 0 ? CommandRouter.WallPathKind.NewHub : CommandRouter.WallPathKind.Point);
                    }
                    var made = new List<Entity>();
                    CommandRouter.PlaceWallPathDirect(em, pts, kinds, Me, made, true);
                    return made.Count + " hubs";
                }
                case "gate":
                {
                    var all = All(em, typeof(WallSegmentTag), typeof(FactionTag)).Where(x => em.GetComponentData<FactionTag>(x).Value == Me).ToArray();
                    if (all.Length == 0) return "no wall";
                    CommandRouter.IssueConvertSegmentToGate(em, all[0], Entity.Null);
                    return "sent";
                }
                case "pool":
                    foreach (var e in All(em, typeof(BloodPoolState)))
                    { var b = em.GetComponentData<BloodPoolState>(e); b.Stored = F(a[1]) * Rituals.Cfg.poolCapacity; em.SetComponentData(e, b); }
                    return "ok";
                case "bays":
                    foreach (var e in All(em, typeof(ForgeBay)))
                    {
                        var b = em.GetBuffer<ForgeBay>(e); b.Clear();
                        for (int i = 0; i < int.Parse(a[1]); i++) b.Add(new ForgeBay { Recipe = i < int.Parse(a[2]) ? ForgeRecipe.ArmsExport : ForgeRecipe.Hold });
                    }
                    return "ok";
                case "select":
                    SelectionSystem.ClearSelection();
                    SelectionSystem.AddToSelection(Find(em, a[1]));
                    return "ok";
                case "where": return Pos(em, Find(em, a[1])).ToString();
                case "cam":
                    _follow = Find(em, a[1]);
                    Rig("_targetZoom", F(a[2]));
                    if (a.Length > 3) Rig("_targetRotation", F(a[3]));
                    EditorApplication.update -= Hold;
                    EditorApplication.update += Hold;
                    return "ok";
                case "free": EditorApplication.update -= Hold; return "ok";
                case "buttons":
                {
                    var e = SelectionSystem.CurrentSelection[0];
                    var l = FeraldisActions.RitualButtons(em, e) ?? FeraldisActions.PoolButtons(em, e);
                    return l == null ? "none" : string.Join(" | ", l.Select(b => $"{b.Id} '{b.Label.Replace("\n", "/")}' {(b.Enabled ? "" : "off")}{(b.CanAfford ? "" : " poor")}"));
                }
                case "outcrops":   // every veilstone outcrop, nearest first: metres from home, its state
                {
                    var c = Pos(em, Capital(em));
                    return string.Join("; ", All(em, typeof(VeilstoneOutcroppingTag), typeof(LocalTransform))
                        .OrderBy(x => math.distance(Pos(em, x), c))
                        .Select(x => $"{math.distance(Pos(em, x), c):0} m {VeilstoneNodeStateSystem.KindOf(em, x)}"));
                }
                case "adopt": return SectAdoption.ApplyAdoption(em, Me, a[1]).ToString();
                case "heroes": return FeraldisHeroesCheck.Run(em, a[1], Me);
                case "sects": return FeraldisSectsCheck.Run(em, a[1], Me);
                case "state": return State(em);
            }
            return "unknown order";
        }

        static string Order(EntityManager em, string who, FeraldisOp op, int arg)
        {
            var e = Find(em, who);
            string why = op == FeraldisOp.RitualDraw ? Rituals.RefuseDraw(em, e) : op == FeraldisOp.RitualPath ? Rituals.RefusePath(em, e, (byte)arg) : null;
            CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, op, arg);
            return why ?? "sent";
        }

        static bool _asPlayer;
        static string Place(EntityManager em, string id)
        {
            var c = Pos(em, Capital(em));
            var last = new Dictionary<string, int>();
            for (float r = 10; r < 130; r += 4)
                for (int k = 0; k < 24; k++)
                {
                    float w = k * math.PI / 12f;
                    if (TryPlace(em, id, c + new float3(math.cos(w) * r, 0, math.sin(w) * r), last, out string ok)) return ok;
                }
            return "REFUSED everywhere: " + string.Join(", ", last.Select(x => x.Key + " x" + x.Value));
        }

        static string MineSpot(EntityManager em)
        {
            var c = Pos(em, Capital(em));
            var last = new Dictionary<string, int>();
            foreach (var o in All(em, typeof(VeilstoneOutcroppingTag), typeof(LocalTransform)).OrderBy(x => math.distance(Pos(em, x), c)))
                for (int k = 0; k < 16; k++)
                {
                    float w = k * math.PI / 8f;
                    if (TryPlace(em, "VeilstoneMine", Pos(em, o) + new float3(math.cos(w) * 9, 0, math.sin(w) * 9), last, out string ok))
                        return ok + ", " + math.distance(Pos(em, o), c).ToString("0") + " m from home";
                }
            return "REFUSED everywhere: " + string.Join(", ", last.Select(x => x.Key + " x" + x.Value));
        }

        static bool TryPlace(EntityManager em, string id, float3 p, Dictionary<string, int> last, out string ok)
        {
            ok = null;
            p.x = math.round(p.x / 2) * 2; p.z = math.round(p.z / 2) * 2;
            p.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(p.x, p.z);
            var why = CommandRouter.CheckPlaceBuilding(em, id, ref p, Me, Entity.Null);
            if (why == PlacementRefusal.None) why = BuildCommandHelper.CheckBuildPosition(em, p, BuildingSizeConfig.GetSize(id), id);
            if (why != PlacementRefusal.None)
            {
                last.TryGetValue(why.ToString(), out int n); last[why.ToString()] = n + 1;
                return false;
            }
            if (_asPlayer)
            {
                // What the build menu does: the plan, then every worker sent to it.
                var hands = All(em, typeof(CanBuild), typeof(FactionTag)).Where(w => em.GetComponentData<FactionTag>(w).Value == Me).Take(4).ToArray();
                bool sent = CommandRouter.IssuePlaceBuilding(em, id, p, Me, hands[0], out _);
                foreach (var w in hands) CommandRouter.IssueBuild(em, w, Entity.Null, id, p);
                ok = $"ordered {sent} at {p}, {hands.Length} workers";
                return true;
            }
            var site = BuildingFactory.Create(em, id, p, Me);
            if (!em.HasComponent<UnderConstruction>(site)) em.AddComponentData(site, new UnderConstruction { Progress = 0.1f, Total = 1f });
            ok = "at " + p;
            return true;
        }

        static string State(EntityManager em)
        {
            var sb = new System.Text.StringBuilder();
            FactionEconomy.TryGetResources(em, Me, out var r);
            sb.Append($"t={Time.timeSinceLevelLoad:0} S{r.Supplies} I{r.Iron} V{r.Veilstone} pop ");
            foreach (var e in All(em, typeof(FactionPopulation), typeof(FactionTag)))
                if (em.GetComponentData<FactionTag>(e).Value == Me) { var p = em.GetComponentData<FactionPopulation>(e); sb.Append($"{p.Current}/{p.Max}"); }
            var units = new SortedDictionary<string, int>();
            foreach (var e in All(em, typeof(UnitTypeId), typeof(FactionTag)))
                if (em.GetComponentData<FactionTag>(e).Value == Me)
                { var k = em.GetComponentData<UnitTypeId>(e).Value.ToString(); units.TryGetValue(k, out int n); units[k] = n + 1; }
            sb.Append("\n  units: " + string.Join(", ", units.Select(x => x.Key + " x" + x.Value)) + "\n  buildings: ");
            foreach (var e in All(em, typeof(BuildingTag), typeof(FactionTag)))
            {
                if (em.GetComponentData<FactionTag>(e).Value != Me) continue;
                sb.Append(Id(em, e));
                if (em.HasComponent<UnderConstruction>(e)) sb.Append("(site)");
                if (em.HasComponent<VeilstoneMineTag>(e) && em.HasComponent<Health>(e)) sb.Append($"[hp {em.GetComponentData<Health>(e).Value}/{em.GetComponentData<Health>(e).Max}]");
                if (em.HasComponent<VeilstoneMineTag>(e))
                {
                    sb.Append(em.HasComponent<CurseSpared>(e) ? "[spared]" : "[NOT spared]");
                    foreach (var u in All(em, typeof(Target), typeof(FactionTag)))
                        if (em.GetComponentData<Target>(u).Value == e)
                            sb.Append($"[hit by {em.GetComponentData<FactionTag>(u).Value} {(em.HasComponent<UnitTypeId>(u) ? em.GetComponentData<UnitTypeId>(u).Value.ToString() : "?")} attack={em.HasComponent<AttackCommand>(u)} building={em.HasComponent<BuildingTag>(u)}]");
                    foreach (var u in All(em, typeof(VeilstingerState)))
                    { var v = em.GetComponentData<VeilstingerState>(u); if (v.Target1 == e || v.Target2 == e) sb.Append($"[stinger {(v.Target1 == e ? 1 : 2)}]"); }
                    foreach (var u in All(em, typeof(Projectile)))
                    { var v = em.GetComponentData<Projectile>(u); if (v.Target == e || math.distance(v.End.xz, Pos(em, e).xz) < 5f) sb.Append($"[shot {v.Faction} dmg {v.Damage} from {v.Start.xz} at it {v.Target == e}]"); }
                    if (em.HasComponent<LastAttackerEntity>(e) && em.Exists(em.GetComponentData<LastAttackerEntity>(e).Value))
                    { var u = em.GetComponentData<LastAttackerEntity>(e).Value; using var types = em.GetComponentTypes(u, Allocator.Temp); sb.Append("[attacker " + string.Join(" ", types.ToArray().Select(x => x.GetManagedType()?.Name).Where(x => x != null && (x.Contains("Tag") || x.Contains("State")))) + "]"); }
                    if (em.HasComponent<LastDamagedByFaction>(e)) sb.Append($"[last by {em.GetComponentData<LastDamagedByFaction>(e).Value}]");
                }
                if (em.HasComponent<ExtractorCrew>(e)) { var c = em.GetComponentData<ExtractorCrew>(e); sb.Append($"[crew {c.Count}/{c.Slots} want {c.Wanted} pay x{FeraldisEconomy.IncomeMultiplier(em, e):0.00}]"); }
                if (em.HasComponent<CurseMine>(e)) sb.Append($"[curse mine {CurseMines.PerMinute(em, e):0.0}/min]");
                if (em.HasComponent<BloodPoolState>(e)) sb.Append($"[blood {em.GetComponentData<BloodPoolState>(e).Stored:0}]");
                if (em.HasComponent<HutSlaveClock>(e)) sb.Append($"[clock {em.GetComponentData<HutSlaveClock>(e).Seconds:0}]");
                if (em.HasComponent<RitualHall>(e)) { var h = em.GetComponentData<RitualHall>(e); sb.Append($"[{h.Stage}{(h.Fallen != 0 ? " FALLEN" : "")} {h.Given} left {h.Left:0} path {h.Path} rank {h.Rank} ({h.RankLeft:0}) unit {Rituals.UnitAlive(em, h)}]"); }
                sb.Append(", ");
            }
            foreach (var e in All(em, typeof(BoundGlow), typeof(Health)))
            {
                var g = em.GetComponentData<BoundGlow>(e); var h = em.GetComponentData<Health>(e);
                sb.Append($"\n  {em.GetComponentData<UnitTypeId>(e).Value}: hp {h.Value}/{h.Max} glow {g.Value:0}/{g.Max:0} +{g.Refill:0.0} -{g.Drain:0.0} stiff {g.Stiff} drink {g.Drinking} burn {g.Burning} at {Pos(em, e).xz}");
            }
            return sb.ToString();
        }

        internal static Entity Capital(EntityManager em)
        {
            foreach (var e in All(em, typeof(HallTag), typeof(FactionTag)))
                if (em.GetComponentData<FactionTag>(e).Value == Me) return e;
            return Entity.Null;
        }

        static Entity Find(EntityManager em, string name)
        {
            int n = 1, hash = name.IndexOf('#');
            if (hash > 0) { n = int.Parse(name.Substring(hash + 1)); name = name.Substring(0, hash); }
            if (name == "home") return Capital(em);
            foreach (var e in All(em, typeof(FactionTag), typeof(LocalTransform)))
            {
                if (em.GetComponentData<FactionTag>(e).Value != Me) continue;
                string id = em.HasComponent<UnitTypeId>(e) ? em.GetComponentData<UnitTypeId>(e).Value.ToString()
                    : em.HasComponent<SectWard>(e) ? TheWaningBorder.Sects.SectWards.BuildingId((SectWardKind)em.GetComponentData<SectWard>(e).Kind)
                    : em.HasComponent<BuildingTag>(e) ? Id(em, e) : null;
                if (id == name && --n == 0) return e;
            }
            throw new System.Exception("no " + name);
        }

        static string Id(EntityManager em, Entity b)
            => em.HasComponent<BloodPoolTag>(b) ? "Feraldis_BloodPool" : em.HasComponent<VeilstoneMineTag>(b) ? "VeilstoneMine"
             : em.HasComponent<FiendstoneKeepTag>(b) ? "FiendstoneKeep" : em.HasComponent<TempleTag>(b) ? "TempleOfRidan" : (BuildingIds.Of(b, em) ?? "").StartsWith("Sect_") ? BuildingIds.Of(b, em)
             : UpgradeBuildingCommandHelper.ResolveBuildingId(em, b);

        internal static Entity[] All(EntityManager em, params System.Type[] t)
        {
            using var q = em.CreateEntityQuery(t.Select(x => ComponentType.ReadOnly(x)).ToArray());
            using var a = q.ToEntityArray(Allocator.Temp);
            return a.ToArray();
        }

        static float3 Pos(EntityManager em, Entity e) => em.GetComponentData<LocalTransform>(e).Position;

        static Entity _follow;
        static void Hold()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Hold; return; }
            if (world != null && world.EntityManager.Exists(_follow) && Object.FindFirstObjectByType<CameraController>() != null)
                Rig("_targetPosition", (Vector3)Pos(world.EntityManager, _follow));
        }

        static void Rig(string field, object value)
            => typeof(CameraController).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(Object.FindFirstObjectByType<CameraController>(), value);

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }
}
