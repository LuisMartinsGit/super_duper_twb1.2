// AlanthorArtProbe.cs
// Test bed for the one-SO-one-model building art (docs/Design/Art_Direction.md
// § 13, 2026-10-20), from inside play mode:
//
//   Launch      — Broken Oath, edition A, four AI seats already Alanthor in
//                 Age 1 (fog off, the editor observing): every starting
//                 building spawns through the SO path. Seats 1-3 (the west,
//                 homes close together) are ONE TEAM and show the three
//                 building levels side by side — Blue L1, Red L2, Green L3,
//                 each with a Watch Tower beside its capital (Arrange, run by
//                 itself once the capitals exist); seat 4 (Yellow) is the
//                 enemy, alone on the Highmarch plateau ~590 m east
//                 (2026-11-02).
//   Arrange     — re-run the level / tower layout above by hand.
//   Raise Lv2/3 — Blue's buildings of every Alanthor ladder to that faction
//                 level (FactionBuildingLevels.ApplyToAll): the swap path.
//   Showcase    — every Alanthor model (and the edition A base forms) laid out
//                 in a grid south of Blue's capital, fitted to its footprint,
//                 as plain GameObjects — the art review in the game's light.
//   Draw Wall   — a curved stone wall through the real executor
//                 (PlaceWallPathDirect), off-grid hub points, left under
//                 construction: the hub grid snap and an upgrade mid-build
//                 (2026-12-08).
//   Lay Walls   — a stone run and a palisade run beside Blue's capital, each
//                 with a gatehouse, a wall tower and both engine mounts: every
//                 WallModuleArt slot of the level in play (Raise re-levels them).
//   Camera      — to Blue's / Red's / Green's capital, the showcase, the walls.

using System.Collections.Generic;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Data;
using TheWaningBorder.UI.Menus;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static class AlanthorArtProbe
    {
        static readonly string[] Ladders = {
            "Fortress", "Barracks", "Hut", "GatherersHut", "Mine", "ArcheryRange", "Alanthor_RoyalStable",
            "Alanthor_SiegeYard", "Alanthor_Tower", "VaultOfAlmierra" };
        static readonly List<GameObject> _showcase = new List<GameObject>();
        static float3 _showcaseAt;

        /// <summary>The three allied seats and the building level each one shows.</summary>
        static readonly (Faction faction, byte level)[] Allies =
            { (Faction.Blue, 1), (Faction.Red, 2), (Faction.Green, 3) };
        const byte AllyTeam = 1;
        /// <summary>Broken Oath seats 0-2 are the west low ground (homes close
        /// together); seat 3 is the first Highmarch plateau seat, far east.</summary>
        const string MapScene = "BrokenOath";

        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Launch (Age 1, 3 allied Alanthor AI + 1 far enemy)")]
        public static void Launch()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[AlanthorArtProbe] enter play mode first"); return; }
            GameEdition.SetEditorPick("A");
            GameSettings.IsMultiplayer = false;
            GameSettings.NetworkRole = NetworkRole.None;
            GameSettings.Mode = GameMode.FreeForAll;
            GameSettings.TotalPlayers = 4;
            LobbyConfig.SetupSinglePlayer(4);
            for (int i = 0; i < 4; i++)
            {
                var slot = LobbyConfig.Slots[i];
                slot.Type = SlotType.AI;
                slot.AIDifficulty = LobbyAIDifficulty.Easy;
                slot.TeamIndex = i < Allies.Length ? AllyTeam : Alliances.NoTeam;
                slot.StartIndex = i;   // seats 0-2 west together, seat 3 the far plateau
            }
            GameSettings.SelectedMapScene = MapScene;
            GameSettings.SpawnSeed = 20261020;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.BorderEnabled = true;
            GameSettings.IsObserver = true;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            GameSettings.StartAge = SkirmishStartAge.Age2;
            GameSettings.PerFactionStartCulture = false;
            GameSettings.StartCulture = Cultures.Alanthor;
            LobbyConfig.ApplyColorSelections();
            Debug.Log("[AlanthorArtProbe] launching " + MapScene + ", edition A, Age 1 Alanthor: Blue/Red/Green one team (L1/L2/L3), Yellow the far enemy");
            LoadingScreen.Show(GameSettings.SelectedMapScene);
            _arrangeDeadline = Time.realtimeSinceStartup + 240f;
            _arrangeSettle = 0;
            EditorApplication.update -= ArrangePoll;
            EditorApplication.update += ArrangePoll;
        }

        static float _arrangeDeadline;
        static int _arrangeSettle;

        /// <summary>Waits for the three allied capitals to exist (the match has
        /// spawned its starting buildings), lets a few frames pass so the
        /// start-age promotion has run, then arranges once.</summary>
        static void ArrangePoll()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= ArrangePoll; return; }
            if (Time.realtimeSinceStartup > _arrangeDeadline)
            {
                EditorApplication.update -= ArrangePoll;
                Debug.LogWarning("[AlanthorArtProbe] gave up waiting for the allied capitals");
                return;
            }
            foreach (var (f, _) in Allies) if (!TryCapital(f, out _)) { _arrangeSettle = 0; return; }
            if (++_arrangeSettle < 30) return;
            EditorApplication.update -= ArrangePoll;
            Arrange();
        }

        /// <summary>Blue L1 / Red L2 / Green L3 across every Alanthor ladder, a
        /// finished Watch Tower south of each allied capital first so it takes
        /// the faction level too. Re-runnable: a second run adds no tower.</summary>
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Arrange (Blue L1 / Red L2 / Green L3 + towers)")]
        public static void Arrange()
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null) { Debug.LogWarning("[AlanthorArtProbe] no world"); return; }
            var em = w.EntityManager;
            foreach (var (f, level) in Allies)
            {
                if (!TryCapital(f, out var cap)) { Debug.LogWarning("[AlanthorArtProbe] no " + f + " capital"); continue; }
                if (!_towers.TryGetValue(f, out var tower) || !em.Exists(tower))
                {
                    var at = cap + new float3(0f, 0f, -24f);
                    at.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(at.x, at.z);
                    _towers[f] = TheWaningBorder.Entities.WatchTower.Create(em, at, f);
                }
                foreach (var id in Ladders)
                    TheWaningBorder.Buildings.FactionBuildingLevels.ApplyToAll(em, f, id, level);
                TheWaningBorder.Entities.AlanthorWall.PromoteFactionWalls(em, f, level);
                Debug.Log("[AlanthorArtProbe] " + f + ": level " + level + ", Watch Tower beside the capital");
            }
            MountWhereAllowed(em);
            RotateBuildings();
        }

        /// <summary>Every allied building (walls aside) turned to a random
        /// quarter, so the review sees more than the fronts. Each run re-rolls.</summary>
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Rotate Buildings Randomly")]
        public static void RotateBuildings()
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null) return;
            var em = w.EntityManager;
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadWrite<LocalTransform>(), ComponentType.Exclude<WallTag>(),
                ComponentType.Exclude<WallHubTag>(), ComponentType.Exclude<WallSegmentTag>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            q.Dispose();
            int n = 0;
            foreach (var e in ents)
            {
                var f = em.GetComponentData<FactionTag>(e).Value;
                bool ally = false;
                foreach (var (af, _) in Allies) ally |= af == f;
                if (!ally) continue;
                var xf = em.GetComponentData<LocalTransform>(e);
                xf.Rotation = quaternion.RotateY(math.radians(90f * UnityEngine.Random.Range(0, 4)));
                em.SetComponentData(e, xf);
                n++;
            }
            Debug.Log($"[AlanthorArtProbe] {n} buildings turned to random quarters");
        }

        static readonly Dictionary<Faction, Entity> _towers = new Dictionary<Faction, Entity>();

        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Raise Blue to Lv2")]
        public static void Raise2() => Raise(2);
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Raise Blue to Lv3")]
        public static void Raise3() => Raise(3);

        static void Raise(byte level)
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null) return;
            foreach (var id in Ladders)
                TheWaningBorder.Buildings.FactionBuildingLevels.ApplyToAll(w.EntityManager, Faction.Blue, id, level);
            TheWaningBorder.Entities.AlanthorWall.PromoteFactionWalls(w.EntityManager, Faction.Blue, level);
            MountWhereAllowed(w.EntityManager);
            Debug.Log($"[AlanthorArtProbe] Blue raised to L{level}");
        }

        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Lay Walls")]
        public static void LayWalls()
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null || !TryCapital(out var cap)) { Debug.LogWarning("[AlanthorArtProbe] no Blue capital"); return; }
            var em = w.EntityManager;
            _wallsAt = cap + new float3(0, 0, 34f);
            LayRun(em, cap + new float3(-21f, 0, 30f), palisade: false);
            LayRun(em, cap + new float3(-21f, 0, 44f), palisade: true);
            Debug.Log("[AlanthorArtProbe] walls laid");
        }

        /// <summary>
        /// A drawn wall through the real executor (PlaceWallPathDirect), left
        /// under construction: off-grid hub points, a gentle curve and a
        /// middle hub, so the grid snap and an upgrade mid-build can be seen.
        /// </summary>
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Draw Wall (under construction)")]
        public static void DrawWall()
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null || !TryCapital(out var cap)) { Debug.LogWarning("[AlanthorArtProbe] no Blue capital"); return; }
            var em = w.EntityManager;
            var pts = new List<float3>();
            var kinds = new List<TheWaningBorder.Core.Commands.CommandRouter.WallPathKind>();
            // Pay for it, then take the first chord around the capital (radius,
            // bearing, length) that stays on Blue's ground and clear.
            TheWaningBorder.Economy.FactionEconomy.Add(em, Faction.Blue, new TheWaningBorder.Core.Cost { Supplies = 20000, Iron = 20000, Veilstone = 20000 });
            float3 at = default;
            bool found = false;
            int owned = 0;
            for (int gx = -24; gx <= 24; gx++)
            for (int gz = -24; gz <= 24; gz++)
                if (TheWaningBorder.Core.Commands.CommandRouter.WallPointOnOwnGround(em, Faction.Blue, cap + new float3(gx * 5f, 0, gz * 5f))) owned++;
            Debug.Log($"[AlanthorArtProbe] Blue owns {owned}/2401 sample points within 120 m; capital owned=" +
                      TheWaningBorder.Core.Commands.CommandRouter.WallPointOnOwnGround(em, Faction.Blue, cap));
            // Terrain trees near the capital: a wall among them cannot be seen.
            var trees = new List<Vector2>();
            var ter = Terrain.activeTerrain;
            if (ter != null)
            {
                var td = ter.terrainData; var tp = ter.transform.position;
                foreach (var ti in td.treeInstances)
                {
                    var wp = new Vector2(tp.x + ti.position.x * td.size.x, tp.z + ti.position.z * td.size.z);
                    if ((wp - new Vector2(cap.x, cap.z)).sqrMagnitude < 200f * 200f) trees.Add(wp);
                }
            }
            bool NearTree(List<float3> line)
            {
                foreach (var q in line)
                    foreach (var t in trees)
                        if ((t - new Vector2(q.x, q.z)).sqrMagnitude < 7f * 7f) return true;
                return false;
            }
            int tried = 0, ownOk = 0;
            foreach (float len in new[] { 36f, 24f })
            for (int ring = 4; ring <= 24 && !found; ring++)
            for (int k = 0; k < ring * 8 && !found; k++)
            for (int ai = 0; ai < 4 && !found; ai++)
            {
                // Rings of 5 m sample points around the capital, outward.
                float ra = k * math.PI * 2f / (ring * 8);
                float ang = ai * math.PI / 4f;
                var radial = new float3(math.cos(ang), 0, math.sin(ang));
                var along = new float3(-radial.z, 0, radial.x);
                // Off-grid on purpose: +0.7 m so every hub has to snap.
                var mid = cap + new float3(math.cos(ra), 0, math.sin(ra)) * (ring * 5f) + new float3(0.7f, 0, 0.7f);
                if (!TheWaningBorder.Core.Commands.CommandRouter.WallPointOnOwnGround(em, Faction.Blue, mid)) continue;
                tried++;
                pts.Clear(); kinds.Clear();
                const int N = 20;
                for (int i = 0; i <= N; i++)
                {
                    float t = i / (float)N;
                    var p = mid + along * ((t - 0.5f) * len) + radial * (3f * math.sin(t * math.PI));
                    p.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(p.x, p.z);
                    pts.Add(p);
                    kinds.Add(i == 0 || i == N || i == N / 2
                        ? TheWaningBorder.Core.Commands.CommandRouter.WallPathKind.NewHub
                        : TheWaningBorder.Core.Commands.CommandRouter.WallPathKind.Point);
                }
                var sn = new List<float3>();
                TheWaningBorder.Core.Commands.CommandRouter.SnapWallPath(pts, kinds, "Alanthor_Wall", sn);
                bool own = TheWaningBorder.Core.Commands.CommandRouter.WallLineOnOwnGround(em, Faction.Blue, sn);
                if (own) ownOk++;
                if (own && !NearTree(sn) && TheWaningBorder.Core.Commands.CommandRouter.WallLineClear(em, Faction.Blue, sn, new List<float3>(), false))
                { at = mid; found = true; Debug.Log($"[AlanthorArtProbe] drawing at {mid} dir={ai * 45} len={len}"); }
            }
            Debug.Log($"[AlanthorArtProbe] chords tried={tried} onOwnGround={ownOk} found={found}");
            var created = new List<Entity>();
            TheWaningBorder.Core.Commands.CommandRouter.PlaceWallPathDirect(em, pts, kinds, Faction.Blue, created);
            var sb = new System.Text.StringBuilder();
            foreach (var h in created)
            {
                var p = em.GetComponentData<LocalTransform>(h).Position;
                sb.Append($" ({p.x:F2},{p.z:F2}) onGrid={BuildGrid.IsSnapped(p, new int2(4, 4))}");
            }
            _wallsAt = at;
            Debug.Log($"[AlanthorArtProbe] drew wall: {created.Count} hubs{sb}");
        }

        static float3 _wallsAt;
        static Entity _ballistaCell, _trebuchetCell;

        static void MountWhereAllowed(EntityManager em)
        {
            foreach (var (cell, treb) in new[] { (_ballistaCell, false), (_trebuchetCell, true) })
                if (cell != Entity.Null && em.Exists(cell) && !em.HasComponent<EmplacementTag>(cell)
                    && TheWaningBorder.Entities.AlanthorWall.CanConvertToEmplacement(em, cell, treb))
                    TheWaningBorder.Entities.AlanthorWall.MountEmplacement(em, cell, treb);
        }

        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Camera to Walls")]
        public static void CameraWalls()
        {
            HideOverlays();
            TheWaningBorder.CameraRig.CameraController.FocusOn(_wallsAt, instant: true);
        }

        /// <summary>The observer still gets the culture picker; it covers the shot.</summary>
        static void HideOverlays()
        {
            var g = GameObject.Find("GameUI_CultureSelectionMenu");
            if (g != null) g.SetActive(false);
        }

        static void LayRun(EntityManager em, float3 a, bool palisade)
        {
            float3 b = a + new float3(42f, 0, 0);
            a.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(a.x, a.z);
            b.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(b.x, b.z);
            var h0 = TheWaningBorder.Entities.AlanthorWall.CreateHubOfKind(em, a, Faction.Blue, palisade);
            var h1 = TheWaningBorder.Entities.AlanthorWall.CreateHubOfKind(em, b, Faction.Blue, palisade);
            var seg = TheWaningBorder.Entities.AlanthorWall.CreateSegment(em, h0, h1, Faction.Blue);
            var buf = em.GetBuffer<WallInstanceRef>(seg);
            var cells = new List<Entity>();
            for (int i = 0; i < buf.Length; i++) cells.Add(buf[i].Instance);
            int n = cells.Count;
            if (n < 12) { Debug.LogWarning($"[AlanthorArtProbe] run too short ({n} cells)"); return; }
            // Only what the rules allow (a palisade takes no tower or engine;
            // engines wait for their wall level — MountWhereAllowed re-tries
            // after every Raise). The gate swallows its neighbours, so first.
            if (!palisade)
            {
                em.AddComponentData(cells[2], new WallUpgradeState { UpgradeType = 1, Duration = 0.1f, Remaining = 0.1f });
                _ballistaCell = cells[n - 5];
                _trebuchetCell = cells[n - 3];
                MountWhereAllowed(em);
            }
            var focus = cells[n / 2 - 1];
            using var members = TheWaningBorder.Entities.AlanthorWall.PickGateRegionInstances(em, seg, focus, Allocator.Temp);
            var list = new List<Entity>();
            for (int i = 0; i < members.Length; i++) list.Add(members[i]);
            TheWaningBorder.Entities.AlanthorWall.MakeGate(em, focus, list);
        }

        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Camera to Blue Capital (L1)")]
        public static void CameraBlue() => CameraTo(Faction.Blue);
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Camera to Red Capital (L2)")]
        public static void CameraRed() => CameraTo(Faction.Red);
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Camera to Green Capital (L3)")]
        public static void CameraGreen() => CameraTo(Faction.Green);

        static void CameraTo(Faction f)
        {
            HideOverlays();
            if (TryCapital(f, out var p)) TheWaningBorder.CameraRig.CameraController.FocusOn(p, instant: true);
            else Debug.LogWarning("[AlanthorArtProbe] no " + f + " capital");
        }

        // ── Select + centre, for captures ─────────────────────────────────
        // The building is selected, the view centred on it by measurement (the
        // point under the middle of the screen is read back and the rig moved
        // by the miss) and the follow camera switched on to hold it there.

        [MenuItem("Waning Border/Debug/Alanthor Art Probe: View Blue Capital")]
        public static void ViewBlueCapital() => View<HallTag>(Faction.Blue);
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: View Red Capital")]
        public static void ViewRedCapital() => View<HallTag>(Faction.Red);
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: View Green Capital")]
        public static void ViewGreenCapital() => View<HallTag>(Faction.Green);
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: View Blue Tower")]
        public static void ViewBlueTower() => View<WatchTowerTag>(Faction.Blue);
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: View Red Tower")]
        public static void ViewRedTower() => View<WatchTowerTag>(Faction.Red);
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: View Green Tower")]
        public static void ViewGreenTower() => View<WatchTowerTag>(Faction.Green);

        static void View<T>(Faction faction) where T : unmanaged, IComponentData
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null) return;
            var em = w.EntityManager;
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<T>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            q.Dispose();
            var hit = Entity.Null;
            foreach (var e in ents) if (em.GetComponentData<FactionTag>(e).Value == faction) { hit = e; break; }
            if (hit == Entity.Null) { Debug.LogWarning($"[AlanthorArtProbe] view: no {typeof(T).Name} of {faction}"); return; }
            HideOverlays();
            // Follow on: it holds the camera (a building is not followed, so
            // the view stays where it is put) and switches the screen-edge
            // scroll off, which otherwise drags the view to the map corner
            // whenever the pointer rests at an edge of the Game view.
            TheWaningBorder.CameraRig.CameraController.SetFollow(true);
            TheWaningBorder.Input.SelectionSystem.ClearSelection();
            TheWaningBorder.Input.SelectionSystem.AddToSelection(hit);
            Vector3 target = em.GetComponentData<LocalTransform>(hit).Position;
            Vector3 aim = target, miss = Vector3.zero;
            var cam = UnityEngine.Camera.main;
            for (int i = 0; i < 3; i++)
            {
                TheWaningBorder.CameraRig.CameraController.FocusOn(aim, instant: true);
                if (cam == null) break;
                var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Mathf.Abs(ray.direction.y) < 1e-4f) break;
                Vector3 centre = ray.origin + ray.direction * ((target.y - ray.origin.y) / ray.direction.y);
                miss = target - centre; miss.y = 0f;
                if (miss.magnitude < 0.5f) break;
                aim += miss;
            }
            Debug.Log($"[AlanthorArtProbe] view {faction} {typeof(T).Name} at {target}: rig aimed at {aim}, " +
                      $"miss {miss.magnitude:0.0} m, cam {(cam != null ? cam.transform.position.ToString() : "none")}, " +
                      $"yaw {em.GetComponentData<LocalTransform>(hit).Rotation.value}");
        }

        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Camera to Showcase")]
        public static void CameraShowcase() =>
            TheWaningBorder.CameraRig.CameraController.FocusOn(_showcaseAt, instant: true);

        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Showcase")]
        public static void Showcase()
        {
            foreach (var g in _showcase) if (g != null) Object.Destroy(g);
            _showcase.Clear();
            if (!TryCapital(out var cap)) { Debug.LogWarning("[AlanthorArtProbe] no Blue capital"); return; }
            var items = new List<(GameObject prefab, int2 cells)>();
            foreach (var b in AssetDatabase.FindAssets("t:BuildingDefSO", new[] { "Assets/GameData/TechTree" }))
            {
                var so = AssetDatabase.LoadAssetAtPath<BuildingDefSO>(AssetDatabase.GUIDToAssetPath(b));
                if (so == null) continue;
                bool alanthor = so.id.StartsWith("Alanthor_") || so.id.StartsWith("Sect_") || so.id.StartsWith("Renewal_")
                                || AssetDatabase.GetAssetPath(so).Contains("/Age0/");
                if (!alanthor) continue;
                if (so.prefab != null) items.Add((so.prefab, new int2(so.footprintCells.x, so.footprintCells.y)));
                foreach (var g in AssetDatabase.FindAssets("t:BuildingLevelDefSO", new[] { "Assets/GameData/TechTree/Civs/Alanthor" }))
                {
                    var lv = AssetDatabase.LoadAssetAtPath<BuildingLevelDefSO>(AssetDatabase.GUIDToAssetPath(g));
                    if (lv != null && lv.buildingId == so.id && lv.prefab != null)
                        items.Add((lv.prefab, new int2(so.footprintCells.x, so.footprintCells.y)));
                }
            }
            const int Cols = 8; const float Pitch = 14f;
            _showcaseAt = cap + new float3(0, 0, -40f);
            for (int i = 0; i < items.Count; i++)
            {
                var (prefab, cells) = items[i];
                float x = cap.x + (i % Cols - Cols / 2f) * Pitch;
                float z = cap.z - 30f - (i / Cols) * Pitch;
                var go = (GameObject)Object.Instantiate(prefab);
                go.name = "Showcase_" + prefab.name;
                float fit = PresentationSpawnSystem.ComputeFootprintFitForSize(go, cells.x * 2f, cells.y * 2f, out Vector3 off);
                go.transform.localScale *= fit;
                float y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(x, z);
                go.transform.SetPositionAndRotation(new Vector3(x, y, z) - off * fit, Quaternion.Euler(0, 90f * UnityEngine.Random.Range(0, 4), 0));
                _showcase.Add(go);
            }
            Debug.Log($"[AlanthorArtProbe] showcase: {items.Count} models");
        }

        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Dump Building Views")]
        public static void Dump()
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null) return;
            var em = w.EntityManager;
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            q.Dispose();
            var sb = new System.Text.StringBuilder("[AlanthorArtProbe] building views:\n");
            foreach (var e in ents)
            {
                var f = em.GetComponentData<FactionTag>(e).Value;
                if (f == Faction.Border) continue;
                string id = TheWaningBorder.Entities.BuildingIds.Of(e, em) ?? "?";
                int lv = em.HasComponent<BuildingUpgradeState>(e) ? em.GetComponentData<BuildingUpgradeState>(e).Level : -1;
                TheWaningBorder.Rendering.EntityViewManager.Instance.TryGetView(e, out var go);
                var src = go != null ? go.GetComponent<PresentationSpawnSystem.BuildingVisualSource>() : null;
                PresentationSpawnSystem.TryResolveBuildingVisual(em, e, out var want);
                sb.AppendLine($"  {f} {id} L{lv} uc={em.HasComponent<UnderConstruction>(e)} view={(go != null ? go.name : "-")} " +
                              $"src={(src != null && src.Prefab != null ? src.Prefab.name : "-")} want={(want != null ? want.name : "-")}");
            }
            Debug.Log(sb.ToString());
            System.IO.File.WriteAllText(@"C:/Users/LUISMA~1/AppData/Local/Temp/claude/d--Users-overw-Documents-The-Waning-Border-1-2/b3673707-dade-41ab-958f-635ae48459e8/scratchpad/shots/views.txt", sb.ToString());
        }

        /// <summary>
        /// The placement ghost against the finished building: for each of
        /// Blue's finished buildings, the model its view was built from next
        /// to the model a ghost of the same id shows; then the ghost of every
        /// catalog building. Written to scratchpad/shots/previews.txt.
        /// </summary>
        [MenuItem("Waning Border/Debug/Alanthor Art Probe: Compare Placement Previews")]
        public static void ComparePreviews()
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null) return;
            var em = w.EntityManager;
            string Ghost(string id)
            {
                var g = PresentationSpawnSystem.CreateFinishedBuildingPreview(em, id, Faction.Blue, out _);
                if (g == null) return "-";
                string n = g.name.Replace("(Clone)", "");
                Object.DestroyImmediate(g);
                return n;
            }
            var sb = new System.Text.StringBuilder("[AlanthorArtProbe] previews vs finished:\n");
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            q.Dispose();
            var seen = new HashSet<string>();
            foreach (var e in ents)
            {
                if (em.GetComponentData<FactionTag>(e).Value != Faction.Blue) continue;
                if (em.HasComponent<UnderConstruction>(e)) continue;
                string id = TheWaningBorder.Entities.BuildingIds.Of(e, em) ?? "?";
                TheWaningBorder.Rendering.EntityViewManager.Instance.TryGetView(e, out var go);
                var src = go != null ? go.GetComponent<PresentationSpawnSystem.BuildingVisualSource>() : null;
                string have = src != null && src.Prefab != null ? src.Prefab.name : "-";
                string ghost = Ghost(id);
                string line = $"  {(ghost == have ? "OK  " : "DIFF")} {id}: finished={have} ghost={ghost}";
                if (seen.Add(line)) sb.AppendLine(line);
            }
            var pq = em.CreateEntityQuery(ComponentType.ReadOnly<PlannedBuilding>(), ComponentType.ReadOnly<FactionTag>());
            using var plans = pq.ToEntityArray(Allocator.Temp);
            pq.Dispose();
            foreach (var e in plans)
            {
                if (em.GetComponentData<FactionTag>(e).Value != Faction.Blue) continue;
                string id = em.GetComponentData<PlannedBuilding>(e).BuildingId.ToString();
                TheWaningBorder.Rendering.EntityViewManager.Instance.TryGetView(e, out var go);
                var src = go != null ? go.GetComponent<PresentationSpawnSystem.BuildingVisualSource>() : null;
                string have = src != null && src.Prefab != null ? src.Prefab.name : "-";
                string ghost = Ghost(id);
                string line = $"  {(ghost == have ? "OK  " : "DIFF")} PLAN {id}: plan={have} ghost={ghost}";
                if (seen.Add(line)) sb.AppendLine(line);
            }
            foreach (bool pal in new[] { false, true })
            {
                var hub = PresentationSpawnSystem.CreateWallHubPreview(em, Faction.Blue, pal);
                string n = hub != null && hub.transform.childCount > 0 ? hub.transform.GetChild(0).name + " <- " +
                    TheWaningBorder.Rendering.WallModuleArt.TierPrefab(TheWaningBorder.Rendering.WallModuleArt.WallPart.Hub,
                        TheWaningBorder.Entities.WallTiers.ArtLevelFor(em, Faction.Blue, pal),
                        CultureConfig.GetCompletedCulture(em, Faction.Blue))?.name : "-";
                if (hub != null) Object.DestroyImmediate(hub);
                sb.AppendLine($"  hub ghost ({(pal ? "palisade" : "stone")}): {n}");
            }
            sb.AppendLine("ghost of every catalog building:");
            foreach (var b in TechCatalog.GetAllBuildings())
                sb.AppendLine($"  {b.id}: {Ghost(b.id)}");
            Debug.Log(sb.ToString());
            System.IO.File.WriteAllText(@"C:/Users/LUISMA~1/AppData/Local/Temp/claude/d--Users-overw-Documents-The-Waning-Border-1-2/b3673707-dade-41ab-958f-635ae48459e8/scratchpad/shots/previews.txt", sb.ToString());
        }

        static bool TryCapital(out float3 pos) => TryCapital(Faction.Blue, out pos);

        static bool TryCapital(Faction faction, out float3 pos)
        {
            pos = default;
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null) return false;
            var em = w.EntityManager;
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<HallTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>());
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            q.Dispose();
            for (int i = 0; i < facs.Length; i++)
                if (facs[i].Value == faction) { pos = xfs[i].Position; return true; }
            return false;
        }
    }
}
