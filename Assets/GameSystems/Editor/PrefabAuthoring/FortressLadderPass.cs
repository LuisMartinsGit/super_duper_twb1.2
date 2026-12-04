// The Fortress ladder from the hand-built keep (2026-12-04).
//
// Developer: "the fortress lvl 1 becomes the fortress lvl 3. Create two dressed
// down versions with a lower profile / height / richness to be the new lvl 1
// and 2."
//
// The dressed hand-built model (FortressOnePass) is saved as Fortress 3, and
// the two lower levels are CUT from it, in the same frame, so the parts the
// levels share stand still on a level-up:
//
//   L3  the model as it is: three storeys, the skirt roof, three gabled roofs
//       stepping up to the middle, gold ridges, shachihoko, corner hooks,
//       lanterns on three sides, cloth on front and side pillars, the torii.
//   L2  two storeys under the first gabled roof alone: the two upper roofs and
//       the small third storey are gone. Plain tile (no gold), no shachihoko,
//       lanterns and cloth on the front only.
//   L1  level 2 without its second storey: the same gabled roof, lowered onto
//       the skirt roof (a double eave) over the one storey. No gate torii, no
//       lanterns, no hooks; two cloths at the door and the four corner banners.
//
// The first run moves the model from "Fortress 1.prefab" to "Fortress 3.prefab".
// Every run after that re-cuts levels 1 and 2 from Fortress 3 (hand edits to
// those two are lost; edit Fortress 3 and re-run). The level SOs are re-pointed
// at the three prefabs.
//   Waning Border > Art > Fortress 1 > Make Ladder (1 -> 3, cut 1 and 2)

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools.PrefabAuthoring
{
    public static class FortressLadderPass
    {
        const string F = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Fortress/";
        const string RoofMats = "Assets/Synty/PolygonSamuraiEmpire/Materials/Building/";
        static string PathOf(int level) => F + "Fortress " + level + ".prefab";
        static readonly StringBuilder Log = new StringBuilder();

        [MenuItem("Waning Border/Art/Fortress 1/Make Ladder (1 -> 3, cut 1 and 2)")]
        public static void Run()
        {
            Log.Clear();
            string outDir = System.Environment.GetEnvironmentVariable("TWB_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = "Temp";
            try
            {
                // First run: the model is still in "Fortress 1" and becomes Fortress 3.
                if (Whole(1)) Save(1, 3, t => { });
                if (!Whole(3)) { Log.AppendLine("SKIP: Fortress 3 is not the whole model"); return; }
                Save(3, 3, t => Tile(t, 3));   // the master wears the level 3 tile
                Save(3, 2, LevelTwo);
                Save(3, 1, LevelOne);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                for (int level = 1; level <= 3; level++) Bind(level);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                File.WriteAllText(outDir + "/fortress-ladder.txt", Log.ToString());
                Debug.Log("[FortressLadder]\n" + Log);
            }
        }

        /// <summary>For a closed-Editor batch run: the pass, then the shots
        /// named by TWB_SHOTS (PrefabShotProbe).</summary>
        public static void BatchRun()
        {
            Run();
            PrefabShotProbe.RenderAll();
        }

        static bool Whole(int level)
        {
            var root = PrefabUtility.LoadPrefabContents(PathOf(level));
            try
            {
                bool Has(string starts) => Kids(root.transform).Any(c => c.name.StartsWith(starts));
                return Has("8 [") && Has("9 [") && Has("11 [") && Has("13 [");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>The source model, cut by <paramref name="cut"/>, saved as a level.</summary>
        static void Save(int from, int level, System.Action<Transform> cut)
        {
            var root = PrefabUtility.LoadPrefabContents(PathOf(from));
            try
            {
                var t = root.transform;
                Vector3 scale = t.localScale;
                t.localScale = Vector3.one;
                t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                cut(t);
                foreach (var c in Kids(t))
                    if (c.name.Contains("[") && c.childCount == 0) Object.DestroyImmediate(c.gameObject);
                var b = Box(t);
                t.localScale = scale;
                root.name = "Fortress " + level;
                PrefabUtility.SaveAsPrefabAsset(root, PathOf(level));
                Log.AppendLine($"== Fortress {level}: height {b.max.y:0.00} m at scale 1, {t.GetComponentsInChildren<Renderer>(false).Length} renderers");
                foreach (Transform c in t) Log.AppendLine($"   {c.name} ({c.childCount})");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static void Bind(int level)
        {
            string soPath = F + "Fortress_Lvl" + level + ".asset";
            var so = AssetDatabase.LoadMainAssetAtPath(soPath);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PathOf(level));
            if (so == null || prefab == null) { Log.AppendLine("BIND FAILED " + soPath); return; }
            var ser = new SerializedObject(so);
            var p = ser.FindProperty("prefab");
            if (p == null) { Log.AppendLine("no 'prefab' field on " + soPath); return; }
            p.objectReferenceValue = prefab;
            ser.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(so);
            Log.AppendLine($"bound {Path.GetFileName(soPath)} -> {prefab.name}");
        }

        // ── Helpers ───────────────────────────────────────────────────────

        static List<Transform> Kids(Transform t)
        {
            var l = new List<Transform>();
            foreach (Transform c in t) l.Add(c);
            return l;
        }

        static Bounds Box(Transform t)
        {
            bool any = false; Bounds b = new Bounds(t.position, Vector3.zero);
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            return b;
        }

        static Transform G(Transform root, string starts) => Kids(root).FirstOrDefault(c => c.name.StartsWith(starts));

        static void Drop(Transform root, params string[] groups)
        {
            foreach (var s in groups)
            {
                var g = G(root, s);
                if (g != null) Object.DestroyImmediate(g.gameObject);
            }
        }

        static void DropWhere(Transform group, System.Func<Transform, bool> test)
        {
            if (group == null) return;
            foreach (var c in Kids(group)) if (test(c)) Object.DestroyImmediate(c.gameObject);
        }

        /// <summary>A second instance of a placed kit piece, moved by <paramref name="offset"/>.</summary>
        static void Copy(Transform group, Transform src, Vector3 offset)
        {
            GameObject go;
            if (PrefabUtility.IsAnyPrefabInstanceRoot(src.gameObject))
            {
                string p = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(src.gameObject);
                go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p), group);
                var a = src.GetComponentsInChildren<Renderer>(true);
                var b = go.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < a.Length && i < b.Length; i++) b[i].sharedMaterials = a[i].sharedMaterials;
            }
            else go = Object.Instantiate(src.gameObject, group);
            go.name = src.name;
            go.transform.SetPositionAndRotation(src.position + offset, src.rotation);
            go.transform.localScale = src.localScale;
        }

        /// <summary>The Garrison's and Archery Range's tile for a level:
        /// Roof_04 at level 1, the black Roof_01 at level 2, the gold-capped
        /// Roof_Gold_04 at level 3. Below level 3 the gilded ridge goes too.</summary>
        static void Tile(Transform root, int level)
        {
            string name = level == 1 ? "Roof_04" : level == 2 ? "Roof_01" : "Roof_Gold_04";
            var tile = AssetDatabase.LoadAssetAtPath<Material>(RoofMats + name + ".mat");
            var plain = AssetDatabase.LoadAssetAtPath<Material>(RoofMats + "Roof_04.mat");
            if (tile == null || plain == null) { Log.AppendLine("   MISSING tile " + name); return; }
            int slots = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.Contains("Roof_")) continue;
                var m = r.sharedMaterials; bool hit = false;
                for (int i = 0; i < m.Length; i++)
                {
                    if (m[i] == null) continue;
                    string n = m[i].name;
                    bool gold = n == "Roof_Gold_05" || n == "Roof_Gold_04";
                    bool plainTile = n == "Roof_05" || n == "Roof_04" || n == "Roof_01";
                    // The master's few plain-tile pieces stay plain at level 3.
                    var to = level == 3 && plainTile ? plain : tile;
                    if (!(gold || plainTile || (level < 3 && n == "Al_Gold")) || m[i] == to) continue;
                    m[i] = to; hit = true; slots++;
                }
                if (hit) r.sharedMaterials = m;
            }
            Log.AppendLine($"   {name} on {slots} slots");
        }

        static float EaveY(Transform group) =>
            Kids(group).Where(c => c.name.Contains("Roof_Edge_0")).Min(c => c.position.y);

        // ── Level 2: two storeys under the first gabled roof ──────────────

        /// <summary>The two upper gabled roofs and the small third storey that
        /// carries them: everything above the first gabled roof.</summary>
        static bool UpperTier(Transform c)
        {
            string s = c.name; Vector3 p = c.position;
            if (s.Contains("Wall_Window")) return p.y > 10.5f;
            if (s.Contains("Roof_End")) return p.y > 13f;
            // The first roof's rows stand at its two gable walls (centres 5 m out);
            // measured on the piece's bounds, its pivot is at either end.
            if (s.Contains("Roof_Edge_0")) return p.y > 11.5f && Mathf.Abs(Box(c).center.z) < 4.2f;
            if (s.Contains("Trim_Top_Half")) return p.y > 17f;
            if (s.Contains("Bld_Balcony")) return p.y > 14f;
            return false;
        }

        /// <summary>Pieces laid end to end along Z in rows (same height, same
        /// X): every gap in a row is filled with copies of the piece before it.</summary>
        static int FillRuns(Transform root, System.Func<Transform, bool> test)
        {
            var rows = new Dictionary<string, List<Transform>>();
            foreach (var g in Kids(root))
                foreach (var c in Kids(g))
                {
                    if (!test(c)) continue;
                    var b = Box(c);
                    string key = $"{Mathf.RoundToInt(c.position.y * 10f)}|{Mathf.RoundToInt(b.center.x * 4f)}";
                    if (!rows.TryGetValue(key, out var l)) rows[key] = l = new List<Transform>();
                    l.Add(c);
                }
            int added = 0;
            foreach (var row in rows.Values)
            {
                var sorted = row.OrderBy(c => Box(c).center.z).ToList();
                for (int i = 0; i + 1 < sorted.Count; i++)
                {
                    var a = Box(sorted[i]); var b = Box(sorted[i + 1]);
                    float len = a.size.z;
                    if (len < 0.5f) continue;
                    int n = Mathf.RoundToInt((b.center.z - a.center.z) / len) - 1;
                    for (int k = 1; k <= n && k < 12; k++)
                    {
                        Copy(sorted[i].parent, sorted[i], new Vector3(0f, 0f, len * k));
                        added++;
                    }
                }
            }
            return added;
        }

        static void LevelTwo(Transform root)
        {
            int cut = 0;
            foreach (var g in Kids(root))
                foreach (var c in Kids(g))
                    if (UpperTier(c) || c.name.Contains("Ornament_04")) { Object.DestroyImmediate(c.gameObject); cut++; }
            Log.AppendLine($"   L2: upper tiers and shachihoko removed, {cut} pieces");
            // The first roof was opened in the middle for the upper tiers: close it.
            int filled = FillRuns(root, c => c.name.Contains("Roof_Edge_0") && c.position.y > 11.5f)
                       + FillRuns(root, c => c.name.Contains("Trim_Top_Half"));
            Log.AppendLine($"   L2: first roof closed with {filled} pieces");
            DropWhere(G(root, "13 ["), c => c.name.Contains("Lantern") && c.position.z < 9f);   // lanterns: front only
            DropWhere(G(root, "14 ["), c => c.name.Contains("Banner_06") && c.position.z < 9f); // cloth: front only
            Tile(root, 2);
        }

        // ── Level 1: level 2's roof with no upper storey ──────────────────

        /// <summary>Level 2 without its second storey: the gabled roof comes
        /// down by the height of that storey's walls and sits straight above
        /// the skirt roof, a double eave.</summary>
        static void LevelOne(Transform root)
        {
            LevelTwo(root);
            const float drop = 3f;   // the wall pieces of the second storey are 3 m high
            Drop(root, "8 [", "12 [", "13 [");   // the upper storey; no torii, no hooks or lanterns
            foreach (var s in new[] { "9 [", "10 [", "11 [" })
            {
                var g = G(root, s);
                if (g == null) continue;
                foreach (var c in Kids(g)) c.position += Vector3.down * drop;
            }
            Log.AppendLine($"   L1: second storey removed, roof lowered {drop:0.00} m");
            DropWhere(G(root, "14 ["), c => c.name.Contains("Banner_06") && Mathf.Abs(c.position.x) > 5f);
            Tile(root, 1);
        }
    }
}
