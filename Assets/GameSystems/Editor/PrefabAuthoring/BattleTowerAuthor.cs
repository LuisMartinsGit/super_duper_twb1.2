// The Battle Tower ladder in the Fortress's vocabulary (2026-12-04).
//
// Developer: "Use the same foot + plaster wall + japanese roof to create the 3
// levels of the battle tower. It must be reinforced with roman pillars in lvl 2
// and 3, and be added golden details."
//
// Composed from the same kit pieces the hand-built Fortress uses, placed by the
// conventions measured on it (a run starts at a corner and goes along local -X,
// the outside is local +Z). Wall, cloth and lantern materials are copied from
// the Fortress's own instances, so the striped plaster and the player-colour
// cloth are the same assets.
//
//   L1  slanted stone foot, one plaster storey, skirt roof, a narrower second
//       storey, pyramid roof. Plain tile, a gilded finial, two cloths.
//   L2  the first storey doubles in height and is braced by four Roman corner
//       pillars with gilded collars; black tile, gilded corner hooks.
//   L3  twelve pillars, a third storey and a third roof; gold-capped tile,
//       hooks on every roof, eave lanterns, cloth on three sides.
//
// The roof tile per level is the Garrison's (Roof_04 / Roof_01 / Roof_Gold_04).
// Every run rebuilds Tower 1-3 from nothing and re-points WatchTower_Lvl1..3.
//   Waning Border > Art > Battle Tower > Author Levels

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools.PrefabAuthoring
{
    public static class BattleTowerAuthor
    {
        const string T = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Tower/";
        const string Fortress3 = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Fortress/Fortress 3.prefab";
        const string RoofMats = "Assets/Synty/PolygonSamuraiEmpire/Materials/Building/";
        const string GoldMat = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/VaultOfAlmierra/Materials/Al_Gold.mat";

        const string Slope = "J_SM_Bld_Wall_Slope_02", SlopeCorner = "J_SM_Bld_Wall_Slope_Corner_02",
                     Doorway = "J_SM_Bld_Wall_Doorway_Slope_01", Wall = "R_SM_Bld_Wall_Window_04",
                     Edge = "J_SM_Bld_Roof_Edge_01", Corner = "J_SM_Bld_Roof_Edge_Corner_01",
                     Pillar = "R_SM_Bld_Pillar_Monument_Half_01", Collar = "R_SM_Bld_Pillar_Trim_03",
                     Hook = "J_SM_Bld_Roof_Trim_Cap_06", Lantern = "J_SM_Prop_Lantern_07",
                     Cloth = "J_SM_Prop_Banner_06", Finial = "J_SM_Bld_Ornament_08";

        const float Bay = 2.5f;          // one kit module
        const float FootHalf = 3.75f;    // three bays of stone foot, and of the first storey
        const float PlotHalf = 5.05f;    // the foot leans out 1.3 m past its top line
        const float RootScale = 0.396f;  // the plot on the 2 x 2 cell footprint (4 m)
        const float FootTop = 3f;
        const float PillarHalf = 3.35f;  // the corner pillars stand on the foot, a third proud of the wall
        const float Storey = 3f;

        static readonly StringBuilder Log = new StringBuilder();
        static Dictionary<string, string> _props;
        static Dictionary<string, List<Material[]>> _look;
        static Material _gold;

        [MenuItem("Waning Border/Art/Battle Tower/Author Levels")]
        public static void Run()
        {
            Log.Clear();
            string outDir = System.Environment.GetEnvironmentVariable("TWB_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = "Temp";
            try
            {
                _gold = AssetDatabase.LoadAssetAtPath<Material>(GoldMat);
                ReadFortress(out var logic);
                Measure();
                for (int level = 1; level <= 3; level++) Build(level, logic);
                Object.DestroyImmediate(logic);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                for (int level = 1; level <= 3; level++) Bind(level);
                AssetDatabase.SaveAssets();
            }
            catch (System.Exception e) { Log.AppendLine("EXCEPTION " + e); throw; }
            finally
            {
                File.WriteAllText(outDir + "/battle-tower.txt", Log.ToString());
                Debug.Log("[BattleTower]\n" + Log);
            }
        }

        /// <summary>For a closed-Editor batch run: the Fortress ladder (roof
        /// tiles), the tower, then the shots named by TWB_SHOTS.</summary>
        public static void BatchRun()
        {
            FortressLadderPass.Run();
            Run();
            PrefabShotProbe.RenderAll();
        }

        // ── The Fortress as the pattern book ──────────────────────────────

        /// <summary>The materials every kit piece wears on the Fortress, by
        /// piece name, and a copy of its Logic group.</summary>
        static void ReadFortress(out GameObject logic)
        {
            _look = new Dictionary<string, List<Material[]>>();
            logic = null;
            var root = PrefabUtility.LoadPrefabContents(Fortress3);
            try
            {
                foreach (Transform g in root.transform)
                {
                    if (g.name.StartsWith("0 ["))
                    {
                        logic = Object.Instantiate(g.gameObject);
                        logic.name = g.name;
                        continue;
                    }
                    foreach (Transform c in g)
                    {
                        string n = Bare(c.name);
                        if (_look.ContainsKey(n)) continue;
                        _look[n] = c.GetComponentsInChildren<Renderer>(true).Select(r => r.sharedMaterials).ToList();
                    }
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            if (logic == null) throw new System.Exception("Fortress 3 has no Logic group");
        }

        static string Bare(string name)
        {
            int i = name.LastIndexOf(" (");
            return i > 0 && name.EndsWith(")") ? name.Substring(0, i) : name;
        }

        /// <summary>The kit pieces' own sizes, for the report.</summary>
        static void Measure()
        {
            var tmp = new GameObject("measure").transform;
            foreach (var n in new[] { Slope, SlopeCorner, Doorway, Wall, Edge, Corner, Pillar, Collar, Hook, Lantern, Cloth, Finial })
            {
                var go = Put(tmp, n, Vector3.zero, 0f);
                if (go == null) continue;
                var b = Box(go.transform);
                Log.AppendLine($"   {n}: min {b.min:0.00} max {b.max:0.00}");
            }
            Object.DestroyImmediate(tmp.gameObject);
        }

        // ── One level ─────────────────────────────────────────────────────

        static void Build(int level, GameObject logicSource)
        {
            var root = new GameObject("Tower " + level).transform;
            try
            {
                Logic(root, logicSource);

                // The stone foot, its gate in the middle of the front.
                var foot = Group(root, "rise", "Foundation_walls");
                Ring(foot, Slope, SlopeCorner, FootHalf, 0f, 0f, (side, k) => side == 0 && k == 1 ? Doorway : null);

                // The first storey stands flush on the foot; from level 2 it is two courses high.
                int courses = level == 1 ? 1 : 2;
                var pillars = Group(root, "rise sequential", "Pillars");
                var first = Group(root, "disolve", "First_floor_walls");
                var trim = Group(root, "disolve", "Pillar_collars");
                for (int c = 0; c < courses; c++) Ring(first, Wall, null, FootHalf, FootTop + Storey * c, 0.25f);
                float top = FootTop + Storey * courses;

                var pillarSpots = new List<Vector3>();
                if (level >= 2)
                    for (int side = 0; side < 4; side++)
                    {
                        var q = Quaternion.Euler(0f, 90f * side, 0f);
                        pillarSpots.Add(q * new Vector3(PillarHalf, FootTop, PillarHalf));
                        if (level == 3)
                        {
                            pillarSpots.Add(q * new Vector3(Bay * 0.5f, FootTop, PillarHalf));
                            pillarSpots.Add(q * new Vector3(-Bay * 0.5f, FootTop, PillarHalf));
                        }
                    }
                foreach (var p in pillarSpots)
                {
                    Put(pillars, Pillar, p, 0f);
                    Gild(Put(trim, Collar, p + Vector3.up * 0.26f, 0f, 3f));
                    Gild(Put(trim, Collar, p + Vector3.up * (2f * Storey - 0.45f), 0f, 3f));
                }

                // Skirt roof, then the narrower second storey rising out of it.
                var roofs = new List<(float half, float y)>();
                float second = Bay;
                float skirtY = top + 1.01f;
                Ring(Group(root, "disolve", "Roof_lower"), Edge, Corner, second, skirtY, 0f);
                roofs.Add((second, skirtY));
                float baseY = skirtY + 0.16f;
                Ring(Group(root, "disolve", "Second_floor_walls"), Wall, null, second, baseY, 0.25f);
                top = baseY + Storey;
                float crown = second;

                if (level == 3)
                {
                    float third = Bay * 0.5f;
                    skirtY = top + 1.01f;
                    Ring(Group(root, "disolve", "Roof_middle"), Edge, Corner, third, skirtY, 0f);
                    roofs.Add((third, skirtY));
                    baseY = skirtY + 0.16f;
                    Ring(Group(root, "disolve", "Third_floor_walls"), Wall, null, third, baseY, 0.25f);
                    top = baseY + Storey;
                    crown = third;
                }

                // The pyramid roof: rings stepping in by half a bay and up a metre.
                var roofTop = Group(root, "disolve", "Roof_top");
                float y = top + 0.75f;
                bool firstRing = true;
                for (float h = crown - Bay * 0.5f; h > -0.01f; h -= Bay * 0.5f, y += 1f)
                {
                    Ring(roofTop, Edge, Corner, Mathf.Max(0f, h), y, 0f);
                    if (firstRing) { roofs.Add((Mathf.Max(0f, h), y)); firstRing = false; }
                }

                // Gold: the finial on every level, the corner hooks from level 2.
                var decor = Group(root, "fade-in", "Decor");
                var fin = Put(decor, Finial, Vector3.zero, 0f, level == 3 ? 1.6f : 1.2f);
                if (fin != null)
                {
                    Gild(fin);
                    var fb = Box(fin.transform);
                    float peak = Box(roofTop).max.y;
                    fin.transform.position += new Vector3(-fb.center.x, peak - 0.25f - fb.min.y, -fb.center.z);
                }
                if (level >= 2)
                    for (int i = 0; i < roofs.Count; i++)
                    {
                        if (level == 2 && i < roofs.Count - 1) continue;   // level 2: the top roof only
                        var (half, ry) = roofs[i];
                        for (int side = 0; side < 4; side++)
                        {
                            var p = Quaternion.Euler(0f, 90f * side, 0f) * new Vector3(half + 2.3f, 0f, half + 2.3f);
                            float yaw = Mathf.Atan2(-p.z, p.x) * Mathf.Rad2Deg;
                            Gild(Put(decor, Hook, p + Vector3.up * (ry - 0.2f), yaw, 1.15f));
                        }
                    }
                if (level == 3)
                {
                    var (half, ry) = roofs[0];
                    for (int side = 0; side < 4; side++)
                    {
                        var q = Quaternion.Euler(0f, 90f * side, 0f);
                        foreach (float x in new[] { -Bay, 0f, Bay })
                            Put(decor, Lantern, q * new Vector3(x, ry - 1.33f, half + 2.03f), 90f * side, 1.8f);
                    }
                }

                // Player-colour cloth.
                var banners = Group(root, "fade-in", "Banners");
                if (level == 1)
                {
                    Put(banners, Cloth, new Vector3(Bay * 0.5f, FootTop + Storey - 0.2f, FootHalf + 0.15f), 0f);
                    Put(banners, Cloth, new Vector3(-Bay * 0.5f, FootTop + Storey - 0.2f, FootHalf + 0.15f), 0f);
                }
                else
                {
                    float cy = FootTop + 2f * Storey - 0.75f;
                    var sides = level == 3 ? new[] { 0, 1, 3 } : new[] { 0 };
                    foreach (int side in sides)
                    {
                        var q = Quaternion.Euler(0f, 90f * side, 0f);
                        Put(banners, Cloth, q * new Vector3(PillarHalf, cy, PillarHalf + 0.82f), 90f * side);
                        Put(banners, Cloth, q * new Vector3(-PillarHalf, cy, PillarHalf + 0.82f), 90f * side);
                    }
                }

                Tile(root, level == 1 ? "Roof_04" : level == 2 ? "Roof_01" : "Roof_Gold_04");
                Number(root);

                var b = Box(root);
                Log.AppendLine($"== Tower {level}: bounds min {b.min:0.00} max {b.max:0.00} at scale 1, {root.GetComponentsInChildren<Renderer>(true).Length} renderers");
                foreach (Transform c in root) Log.AppendLine($"   {c.name} ({c.childCount})");
                root.localScale = Vector3.one * RootScale;
                PrefabUtility.SaveAsPrefabAsset(root.gameObject, T + "Tower " + level + ".prefab");
            }
            finally { Object.DestroyImmediate(root.gameObject); }
        }

        // ── Helpers ───────────────────────────────────────────────────────

        /// <summary>A square of kit pieces: on each side a run that starts at
        /// the side's corner and lays one piece per bay along local -X, the
        /// outside toward local +Z. <paramref name="inset"/> pulls the runs in
        /// from the square's line (a wall's thickness).</summary>
        static void Ring(Transform group, string piece, string corner, float half, float y, float inset,
            System.Func<int, int, string> pick = null)
        {
            int n = Mathf.RoundToInt(2f * half / Bay);
            for (int side = 0; side < 4; side++)
            {
                float yaw = 90f * side;
                var q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 start = q * new Vector3(half, 0f, half - inset) + Vector3.up * y;
                Vector3 run = q * Vector3.left;
                if (corner != null) Put(group, corner, start, yaw);
                for (int k = 0; k < n; k++)
                {
                    string other = pick?.Invoke(side, k);
                    Vector3 p = start + run * (Bay * k);
                    if (other == Doorway) p += q * new Vector3(0.06f, 0f, 0.25f);   // as the Fortress's gate sits in its run
                    Put(group, other ?? piece, p, yaw);
                }
            }
        }

        static GameObject Put(Transform group, string prop, Vector3 pos, float yaw, float s = 1f)
        {
            if (_props == null)
            {
                _props = new Dictionary<string, string>();
                foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Synty" }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    _props[Path.GetFileNameWithoutExtension(p)] = p;
                }
            }
            if (!_props.TryGetValue(prop, out var path)) { Log.AppendLine("   MISSING " + prop); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), group);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * s;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            if (_look != null && _look.TryGetValue(prop, out var look))
            {
                var rs = go.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < rs.Length && i < look.Count; i++)
                    if (rs[i].sharedMaterials.Length == look[i].Length) rs[i].sharedMaterials = look[i];
            }
            return go;
        }

        static void Gild(GameObject go)
        {
            if (go == null || _gold == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++) m[i] = _gold;
                r.sharedMaterials = m;
            }
        }

        /// <summary>One tile on every roof piece (the hooks keep their own).</summary>
        static void Tile(Transform root, string tile)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(RoofMats + tile + ".mat");
            if (mat == null) { Log.AppendLine("   MISSING tile " + tile); return; }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.Contains("Roof_Edge")) continue;
                var m = r.sharedMaterials; bool hit = false;
                for (int i = 0; i < m.Length; i++)
                    if (m[i] != null && m[i].name.StartsWith("Roof_")) { m[i] = mat; hit = true; }
                if (hit) r.sharedMaterials = m;
            }
        }

        static void Logic(Transform root, GameObject source)
        {
            var g = Object.Instantiate(source, root).transform;
            g.name = "0 [snap] - Logic";
            g.localPosition = Vector3.zero;
            void Mark(string name, float x, float z)
            {
                var m = g.Find(name);
                if (m == null) { m = new GameObject(name).transform; m.SetParent(g, false); }
                m.localPosition = new Vector3(x, 0f, z);
            }
            float h = PlotHalf;
            Mark("N_corner", -h, -h); Mark("W_corner", h, -h);
            Mark("S_corner", h, h); Mark("E_corner", -h, h);
            Mark("NW_corner", 0, -h); Mark("SW_corner", h, 0);
            Mark("SE_corner", 0, h); Mark("NE_corner", -h, 0);
        }

        static Transform Group(Transform root, string effect, string name)
        {
            var g = new GameObject("[" + effect + "] - " + name).transform;
            g.SetParent(root, false);
            return g;
        }

        /// <summary>Empty groups go; the rest are numbered in build order.</summary>
        static void Number(Transform root)
        {
            var kids = new List<Transform>();
            foreach (Transform c in root) kids.Add(c);
            int n = 1;
            foreach (var c in kids)
            {
                if (c.name.StartsWith("0 [")) continue;
                if (c.childCount == 0) { Object.DestroyImmediate(c.gameObject); continue; }
                c.name = n++ + " " + c.name;
            }
        }

        static Bounds Box(Transform t)
        {
            bool any = false; Bounds b = new Bounds(t.position, Vector3.zero);
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            return b;
        }

        static void Bind(int level)
        {
            string soPath = T + "WatchTower_Lvl" + level + ".asset";
            var so = AssetDatabase.LoadMainAssetAtPath(soPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(T + "Tower " + level + ".prefab");
            if (so == null || prefab == null) { Log.AppendLine("BIND FAILED " + soPath); return; }
            var ser = new SerializedObject(so);
            var p = ser.FindProperty("prefab");
            if (p == null) { Log.AppendLine("no 'prefab' field on " + soPath); return; }
            p.objectReferenceValue = prefab;
            ser.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(so);
            Log.AppendLine($"bound {Path.GetFileName(soPath)} -> {prefab.name}");
        }
    }
}
