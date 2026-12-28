// ScreenshotProbe.cs
// Promotional screenshots from a live AI match, in the game's own light and
// grade but with no UI (the game camera renders into a texture, so overlay
// canvases are not in the frame).
//
//   Launch    - Moatwatch, edition A, four Hard Alanthor AI in Age 1, fog off,
//               the editor observing.
//   Speed x4  - Time.timeScale 4 so towns grow and armies meet sooner.
//   Shoot Set - towns (each faction's base), battles (the densest clashes of
//               hostile units) and scenery (overview + low vistas), written to
//               %USERPROFILE%\Pictures\The Waning Border\<stamp>\.

using System.Collections.Generic;
using System.IO;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Data;
using TheWaningBorder.UI.Menus;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static class ScreenshotProbe
    {
        const int W = 2560, H = 1440;

        [MenuItem("Waning Border/Debug/Screenshot Probe: Launch (Moatwatch, 4 Hard Alanthor AI)")]
        public static void Launch() => Launch("Moatwatch");

        [MenuItem("Waning Border/Debug/Screenshot Probe: Launch (Fiendstone Pass v2, autumn)")]
        public static void LaunchFiendstone() => Launch("FiendstonePass_v2");

        [MenuItem("Waning Border/Debug/Screenshot Probe: Launch (Highfold v2, alpine)")]
        public static void LaunchHighfold() => Launch("Highfold_v2");

        [MenuItem("Waning Border/Debug/Screenshot Probe: Launch (Highfold, autumn)")]
        public static void LaunchHighfoldAutumn() => Launch("Highfold");

        /// <summary>The views a file asks for (Temp/shots.txt: name x z distance pitch yaw, a view a line), into Temp/shots.</summary>
        [MenuItem("Waning Border/Debug/Screenshot Probe: Shoot List (Temp shots.txt)")]
        public static void ShootList()
        {
            var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (!EditorApplication.isPlaying || cam == null || !File.Exists("Temp/shots.txt")) { Debug.LogWarning("[ScreenshotProbe] needs a match and Temp/shots.txt"); return; }
            var shots = new List<(string name, Vector3 target, float dist, float pitch, float yaw)>();
            foreach (var line in File.ReadAllLines("Temp/shots.txt"))
            {
                var v = line.Split(' ');
                if (v.Length < 6) continue;
                float N(int i) => float.Parse(v[i], System.Globalization.CultureInfo.InvariantCulture);
                var at = new Vector3(N(1), 0f, N(2));
                at.y = Ground(at);
                shots.Add((v[0], at, N(3), N(4), N(5)));
            }
            Directory.CreateDirectory("Temp/shots");
            RenderShots(cam, shots, "Temp/shots", 1600, 900, 45f);
            Debug.Log($"[ScreenshotProbe] {shots.Count} shots -> Temp/shots");
        }

        static void Launch(string map)
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[ScreenshotProbe] enter play mode first"); return; }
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
                slot.AIDifficulty = LobbyAIDifficulty.Hard;
                slot.TeamIndex = Alliances.NoTeam;
                slot.StartIndex = i;
            }
            GameSettings.SelectedMapScene = map;
            GameSettings.SpawnSeed = 20261126;
            GameSettings.FogOfWarEnabled = false;
            GameSettings.BorderEnabled = true;
            GameSettings.IsObserver = true;
            GameSettings.LocalPlayerFaction = Faction.Blue;
            GameSettings.TutorialActive = false;
            GameSettings.StartAge = SkirmishStartAge.Age2;
            GameSettings.PerFactionStartCulture = false;
            GameSettings.StartCulture = Cultures.Alanthor;
            LobbyConfig.ApplyColorSelections();
            if (Object.FindFirstObjectByType<Core.Diagnostics.MapTrace>() == null) Core.Diagnostics.MapTrace.Install(1f);      // no match without its trace
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        [MenuItem("Waning Border/Debug/Screenshot Probe: Speed x4")]
        public static void Speed4() => Time.timeScale = 4f;

        [MenuItem("Waning Border/Debug/Screenshot Probe: Speed x1")]
        public static void Speed1() => Time.timeScale = 1f;

        [MenuItem("Waning Border/Debug/Screenshot Probe: Shoot Set")]
        public static void ShootSet()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[ScreenshotProbe] enter play mode first"); return; }
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            var terrain = UnityEngine.Terrain.activeTerrain;
            var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (w == null || terrain == null || cam == null) { Debug.LogWarning("[ScreenshotProbe] no world, terrain or camera"); return; }
            var em = w.EntityManager;

            string dir = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures),
                "The Waning Border", System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm"));
            Directory.CreateDirectory(dir);

            var shots = new List<(string name, Vector3 target, float dist, float pitch, float yaw)>();
            Towns(em, shots);
            Battles(em, shots);
            Scenery(terrain, shots);

            RenderShots(cam, shots, dir, W, H, 38f);
            Debug.Log($"[ScreenshotProbe] {shots.Count} shots -> {dir}");
        }

        static void RenderShots(Camera cam, List<(string name, Vector3 target, float dist, float pitch, float yaw)> shots,
            string dir, int w, int h, float fovDeg, System.Action<int, bool> around = null, bool isolate = false)
        {
            int mask = cam.cullingMask; var clear = cam.clearFlags; var bg = cam.backgroundColor;
            var pos = cam.transform.position; var rot = cam.transform.rotation;
            float fov = cam.fieldOfView, far = cam.farClipPlane, near = cam.nearClipPlane;
            var prevTarget = cam.targetTexture;
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                cam.fieldOfView = fovDeg;
                cam.farClipPlane = Mathf.Max(far, 4000f);
                cam.nearClipPlane = 0.1f;
                cam.targetTexture = rt;
                if (isolate)
                {
                    cam.cullingMask = 1 << IsolateLayer;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = Color.black;
                }
                for (int i = 0; i < shots.Count; i++)
                {
                    var s = shots[i];
                    around?.Invoke(i, true);
                    var r = Quaternion.Euler(s.pitch, s.yaw, 0f);
                    cam.transform.rotation = r;
                    cam.transform.position = s.target - r * Vector3.forward * s.dist;
                    cam.Render(); cam.Render();
                    var prev = RenderTexture.active;
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                    tex.Apply();
                    RenderTexture.active = prev;
                    File.WriteAllBytes(Path.Combine(dir, s.name + ".png"), tex.EncodeToPNG());
                    around?.Invoke(i, false);
                }
            }
            finally
            {
                cam.targetTexture = prevTarget;
                cam.cullingMask = mask; cam.clearFlags = clear; cam.backgroundColor = bg;
                cam.fieldOfView = fov; cam.farClipPlane = far; cam.nearClipPlane = near;
                cam.transform.SetPositionAndRotation(pos, rot);
                ShaderUtil.allowAsyncCompilation = async;
                rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            }
        }

        // ---- Unit portraits: every Alanthor unit spawned in a row near Blue's
        // base, each shot close from the front once its model is up. ----
        static readonly string[] PortraitUnits = {
            "Worker", "Scout", "Spearman", "Alanthor_Swordsman", "Alanthor_Archer", "Alanthor_Crossbowman",
            "Alanthor_Longbowman", "Alanthor_Outrider", "Alanthor_Cataphract", "Alanthor_BatteringRam",
            "Alanthor_Catapult", "Alanthor_Trebuchet", "Litharch", "King Lexor", "Ledger",
            "Sect_Artificer", "Sect_ArchivistOfHours", "Sect_ScarGuard", "Sect_Surgeon",
            "Sect_Sallyguard", "Sect_Warden", "Sect_Collector", "Sect_Guildmaster", "Sect_Drovemaster", "Sect_Cinderwife", "Sect_Wrecker", "Sect_Penitent" };
        static readonly List<(string id, Entity e)> _portraits = new List<(string, Entity)>();
        static double _portraitAt;

        [MenuItem("Waning Border/Debug/Screenshot Probe: Unit Portraits")]
        public static void UnitPortraits()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[ScreenshotProbe] enter play mode first"); return; }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            if (!TownCentre(em, Faction.Blue, out var town)) { Debug.LogWarning("[ScreenshotProbe] no Blue town"); return; }
            foreach (var (_, old) in _portraits) if (em.Exists(old)) em.DestroyEntity(old);
            _portraits.Clear();
            var spots = FlatSpots(em, town, PortraitUnits.Length);
            for (int i = 0; i < PortraitUnits.Length && i < spots.Count; i++)
            {
                var p = spots[i];
                var e = TheWaningBorder.Entities.UnitFactory.Create(em, PortraitUnits[i], p, Faction.Blue);
                if (e == Entity.Null) { Debug.LogWarning("[ScreenshotProbe] could not spawn " + PortraitUnits[i]); continue; }
                var lt = em.GetComponentData<LocalTransform>(e);
                // Face away from the town: the camera stands in front, so the
                // town is the backdrop.
                var away = new Vector3(p.x - town.x, 0, p.z - town.z).normalized;
                lt.Rotation = Quaternion.LookRotation(away);
                em.SetComponentData(e, lt);
                _portraits.Add((PortraitUnits[i], e));
            }
            _portraitAt = EditorApplication.timeSinceStartup + 3.0;
            EditorApplication.update -= PortraitPoll;
            EditorApplication.update += PortraitPoll;
            Debug.Log($"[ScreenshotProbe] spawned {_portraits.Count} portrait units");
        }

        static void PortraitPoll()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= PortraitPoll; return; }
            if (EditorApplication.timeSinceStartup < _portraitAt) return;
            EditorApplication.update -= PortraitPoll;
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            string dir = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures),
                "The Waning Border", "Units");
            Directory.CreateDirectory(dir);
            var shots = new List<(string name, Vector3 target, float dist, float pitch, float yaw)>();
            var bodies = new List<List<Renderer>>();
            const float Fov = 30f;
            foreach (var (id, e) in _portraits)
            {
                if (!em.Exists(e)) continue;
                var lt = em.GetComponentData<LocalTransform>(e);
                Vector3 fwd = (Quaternion)lt.Rotation * Vector3.forward;
                float yaw = Mathf.Atan2(-fwd.x, -fwd.z) * Mathf.Rad2Deg + 25f;
                // Frame the model itself: its renderers' bounds, VFX left out.
                var b = new Bounds((Vector3)lt.Position + Vector3.up, Vector3.one * 2f);
                var body = new List<Renderer>();
                if (TheWaningBorder.Rendering.EntityViewManager.Instance != null
                    && TheWaningBorder.Rendering.EntityViewManager.Instance.TryGetView(e, out var go) && go != null)
                {
                    foreach (var rend in go.GetComponentsInChildren<Renderer>())
                        if (IsBody(rend)) body.Add(rend);
                    for (int k = 0; k < body.Count; k++)
                        if (k == 0) b = body[k].bounds; else b.Encapsulate(body[k].bounds);
                }
                bodies.Add(body);
                // Portrait frame (4:5): fit the taller of height and width.
                float half = Mathf.Max(b.size.y, Mathf.Max(b.size.x, b.size.z) / 0.8f) * 0.5f * 1.22f;
                float dist = half / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
                shots.Add((id.Replace(' ', '_'), b.center, dist, 12f, yaw));
            }
            // Only the unit's own body meshes go on the isolate layer for its
            // shot: no ground, no neighbours, no aura or status effect.
            var saved = new Dictionary<Renderer, int>();
            void Around(int i, bool before)
            {
                foreach (var rend in bodies[i])
                {
                    if (rend == null) continue;
                    if (before) { saved[rend] = rend.gameObject.layer; rend.gameObject.layer = IsolateLayer; }
                    else if (saved.TryGetValue(rend, out int l)) rend.gameObject.layer = l;
                }
            }
            RenderShots(cam, shots, dir, 2400, 3000, Fov, Around, isolate: true);
            Debug.Log($"[ScreenshotProbe] {shots.Count} portraits -> {dir}");
        }

        /// <summary>Flat ground on the town's own level, clear of buildings and
        /// with flat ground in front (where the camera stands), 15 m apart.</summary>
        static List<Vector3> FlatSpots(EntityManager em, Vector3 town, int count)
        {
            // Anything that is not a unit can block the view: buildings, plans, nodes, rocks.
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<LocalTransform>(), ComponentType.Exclude<UnitTag>());
            using var bs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            var t = UnityEngine.Terrain.activeTerrain;
            var tMin = t.transform.position; var tMax = tMin + t.terrainData.size;
            bool Inside(Vector3 v, float m) => v.x > tMin.x + m && v.x < tMax.x - m && v.z > tMin.z + m && v.z < tMax.z - m;
            q.Dispose();
            var cands = new List<(float score, Vector3 p)>();
            for (float x = -120; x <= 120; x += 5)
                for (float z = -120; z <= 120; z += 5)
                {
                    float d = Mathf.Sqrt(x * x + z * z);
                    if (d < 22f || d > 120f) continue;
                    var p = town + new Vector3(x, 0, z);
                    p.y = Ground(p);
                    if (Mathf.Abs(p.y - town.y) > 2.5f) continue;
                    var away = new Vector3(x, 0, z) / d;
                    float lo = p.y, hi = p.y;
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f;
                        var s = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 6f;
                        float h = Ground(s); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                    }
                    for (int k = 1; k <= 3; k++)
                    {
                        float h = Ground(p + away * (5f * k)); lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                    }
                    if (hi - lo > 1.2f) continue;
                    // The unit and the camera (about 14 m out) both well inside the map.
                    if (!Inside(p, 30f) || !Inside(p + away * 16f, 30f)) continue;
                    bool clear = true;
                    foreach (var b in bs)
                    {
                        var bp = new Vector2(b.Position.x, b.Position.z);
                        if ((bp - new Vector2(p.x, p.z)).magnitude < 10f) { clear = false; break; }
                        for (int k = 1; k <= 4 && clear; k++)
                        {
                            var c = p + away * (4f * k);
                            if ((bp - new Vector2(c.x, c.z)).magnitude < 5f) clear = false;
                        }
                        if (!clear) break;
                    }
                    if (!clear) continue;
                    cands.Add(((hi - lo) * 10f + d * 0.3f, p));
                }
            cands.Sort((a, b) => a.score.CompareTo(b.score));
            var picked = new List<Vector3>();
            foreach (var c in cands)
            {
                if (picked.Count >= count) break;
                bool near = false;
                foreach (var p in picked) if ((p - c.p).magnitude < 15f) { near = true; break; }
                if (!near) picked.Add(c.p);
            }
            // The portraits are isolated on black, so any free ground will do for the rest.
            for (int k = 0; picked.Count < count && k < 400; k++)
            {
                var p = town + new Vector3((k % 20 - 10) * 8f, 0, (k / 20 + 4) * 8f);
                p.y = Ground(p);
                bool near = false;
                foreach (var q2 in picked) if ((q2 - p).magnitude < 8f) { near = true; break; }
                if (!near) picked.Add(p);
            }
            return picked;
        }

        const int IsolateLayer = 31;
        static readonly System.Text.RegularExpressions.Regex NotBody = new System.Text.RegularExpressions.Regex(
            "aura|(^|_| )ring|vfx|fx_|_fx|glow|chevron|indicator|select|decal|circle|shadow|beam|sparkle|halo|status|buff|debuff|marker|disc",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>A mesh of the unit itself, not an effect hung on it.</summary>
        static bool IsBody(Renderer r)
        {
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || !r.enabled || !r.gameObject.activeInHierarchy) return false;
            if (r.GetComponentInParent<ParticleSystem>() != null) return false;
            for (var t = r.transform; t != null; t = t.parent) if (NotBody.IsMatch(t.name)) return false;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                if (NotBody.IsMatch(m.name)) return false;
                var sh = m.shader != null ? m.shader.name : "";
                if (sh.Contains("Particle") || sh.Contains("Additive")) return false;
            }
            return true;
        }

        static bool TownCentre(EntityManager em, Faction f, out Vector3 centre)
        {
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            q.Dispose();
            var xs = new List<float>(); var zs = new List<float>();
            foreach (var e in ents)
            {
                if (em.GetComponentData<FactionTag>(e).Value != f) continue;
                var p = em.GetComponentData<LocalTransform>(e).Position;
                xs.Add(p.x); zs.Add(p.z);
            }
            centre = default;
            if (xs.Count == 0) return false;
            xs.Sort(); zs.Sort();
            centre = new Vector3(xs[xs.Count / 2], 0, zs[zs.Count / 2]);
            centre.y = Ground(centre);
            return true;
        }

        static float Ground(Vector3 p) => UnityEngine.Terrain.activeTerrain.SampleHeight(p)
                                           + UnityEngine.Terrain.activeTerrain.transform.position.y;

        static Vector3 MapCentre()
        {
            var t = UnityEngine.Terrain.activeTerrain;
            var c = t.transform.position + new Vector3(t.terrainData.size.x * 0.5f, 0, t.terrainData.size.z * 0.5f);
            c.y = Ground(c);
            return c;
        }

        /// <summary>Yaw that looks from <paramref name="from"/> toward the map
        /// centre (so the far side of the frame is map, not the void), turned.</summary>
        static float YawInward(Vector3 from, float turn)
        {
            var c = MapCentre();
            return Mathf.Atan2(c.x - from.x, c.z - from.z) * Mathf.Rad2Deg + turn;
        }

        /// <summary>Each faction's base: the centroid of its buildings within
        /// 60 m of their median; a wide and a close view, looking inward.</summary>
        static void Towns(EntityManager em, List<(string, Vector3, float, float, float)> shots)
        {
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            q.Dispose();
            var by = new Dictionary<Faction, List<Vector3>>();
            foreach (var e in ents)
            {
                var f = em.GetComponentData<FactionTag>(e).Value;
                if (f == Faction.Border) continue;
                if (!by.TryGetValue(f, out var l)) by[f] = l = new List<Vector3>();
                l.Add(em.GetComponentData<LocalTransform>(e).Position);
            }
            foreach (var kv in by)
            {
                if (kv.Value.Count < 4) continue;
                var xs = new List<float>(); var zs = new List<float>();
                foreach (var p in kv.Value) { xs.Add(p.x); zs.Add(p.z); }
                xs.Sort(); zs.Sort();
                var med = new Vector3(xs[xs.Count / 2], 0, zs[zs.Count / 2]);
                Vector3 c = Vector3.zero; int k = 0;
                foreach (var p in kv.Value)
                    if (new Vector2(p.x - med.x, p.z - med.z).magnitude < 60f) { c += p; k++; }
                c /= k; c.y = Ground(c);
                shots.Add(($"town_{kv.Key}_wide", c, 85f, 42f, YawInward(c, 25f)));
                shots.Add(($"town_{kv.Key}_street", c, 42f, 30f, YawInward(c, -35f)));
                shots.Add(($"town_{kv.Key}_low", c + (MapCentre() - c).normalized * -12f, 30f, 20f, YawInward(c, 60f)));
            }
        }

        struct Cell { public Dictionary<Faction, int> Count; public Vector3 Sum; public int N; }

        /// <summary>Clashes (30 m cells holding two hostile sides, two units
        /// each at least) and, failing those, the biggest armies on the move.</summary>
        static void Battles(EntityManager em, List<(string, Vector3, float, float, float)> shots)
        {
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>());
            using var ents = q.ToEntityArray(Allocator.Temp);
            q.Dispose();
            const float Size = 30f;
            var cells = new Dictionary<Vector2Int, Cell>();
            foreach (var e in ents)
            {
                if (em.HasComponent<Health>(e) && em.GetComponentData<Health>(e).Value <= 0) continue;
                if (em.HasComponent<WorkerTag>(e)) continue;
                var p = (Vector3)em.GetComponentData<LocalTransform>(e).Position;
                var f = em.GetComponentData<FactionTag>(e).Value;
                var key = new Vector2Int(Mathf.FloorToInt(p.x / Size), Mathf.FloorToInt(p.z / Size));
                if (!cells.TryGetValue(key, out var c)) c = new Cell { Count = new Dictionary<Faction, int>() };
                c.Count.TryGetValue(f, out int m); c.Count[f] = m + 1;
                c.Sum += p; c.N++;
                cells[key] = c;
            }
            var clash = new List<(int score, Vector3 at)>();
            var army = new List<(int score, Vector3 at)>();
            foreach (var kv in cells)
            {
                int best = 0;
                foreach (var a in kv.Value.Count)
                    foreach (var b in kv.Value.Count)
                        if (a.Key < b.Key && Alliances.AreHostile(a.Key, b.Key))
                            best = Mathf.Max(best, Mathf.Min(a.Value, b.Value));
                var at = kv.Value.Sum / kv.Value.N;
                if (best >= 2) clash.Add((best * 100 + kv.Value.N, at));
                else if (kv.Value.N >= 8) army.Add((kv.Value.N, at));
            }
            clash.Sort((x, y) => y.score.CompareTo(x.score));
            army.Sort((x, y) => y.score.CompareTo(x.score));
            var taken = new List<Vector3>();
            int nb = Pick(clash, taken, 5, "battle", shots);
            Pick(army, taken, 4, "army", shots);
            Debug.Log($"[ScreenshotProbe] {clash.Count} clash cells, {army.Count} army cells, {nb} battles shot, {ents.Length} units");
        }

        static int Pick(List<(int score, Vector3 at)> list, List<Vector3> taken, int max, string name,
            List<(string, Vector3, float, float, float)> shots)
        {
            int n = 0;
            foreach (var s in list)
            {
                if (n >= max) break;
                bool near = false;
                foreach (var t in taken) if ((t - s.at).magnitude < 50f) near = true;
                if (near) continue;
                taken.Add(s.at); n++;
                var c = s.at; c.y = Ground(c);
                shots.Add(($"{name}_{n}_a", c, 34f, 34f, YawInward(c, 20f)));
                shots.Add(($"{name}_{n}_close", c, 20f, 24f, YawInward(c, -50f)));
            }
            return n;
        }

        /// <summary>The map from above, and vistas from a ring halfway out,
        /// each looking across the middle.</summary>
        static void Scenery(UnityEngine.Terrain t, List<(string, Vector3, float, float, float)> shots)
        {
            var size = t.terrainData.size;
            var centre = MapCentre();
            float span = Mathf.Min(size.x, size.z);
            shots.Add(("scenery_overview", centre, span * 0.62f, 58f, 45f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI * 2f / 6f + 0.4f;
                var p = centre + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * span * 0.22f;
                p.y = Ground(p);
                shots.Add(($"scenery_vista_{i + 1}", p, 75f, 30f, YawInward(p, 0f)));
            }
        }
    }
}
