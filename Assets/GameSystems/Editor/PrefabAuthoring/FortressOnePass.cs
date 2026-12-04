// Arranges and dresses the hand-built Fortress 1 (2026-12-04), the way
// GarrisonRangePass did the Garrison and the Archery Range: the loose pieces
// sorted into numbered construction groups, the model centred on its plot, the
// roofs on the tile the other level 1 buildings wear, the stucco stripes and
// new banners in the player colour, ornaments on the roof.
// Nothing the author placed is scaled or re-posed inside the composition (the
// whole model is shifted so its plot is centred on the root).
// ONE-SHOT: a prefab that already has its Decor group is skipped, so later
// hand edits are safe. Frame: prefab root at scale 1. Front is +Z.
//   Waning Border > Art > Fortress 1 > Arrange And Dress
//   Waning Border > Art > Fortress 1 > Report Materials   (changes nothing)

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools.PrefabAuthoring
{
    public static class FortressOnePass
    {
        const string B = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/";
        const string Path1 = B + "Fortress/Fortress 1.prefab";
        const string RoofReference = B + "Garrison/Garrison_1.prefab";   // the report compares against it
        const string DoneGroup = "- Decor";
        static readonly StringBuilder Log = new StringBuilder();
        static Dictionary<string, string> _props;

        static string OutDir
        {
            get
            {
                string o = System.Environment.GetEnvironmentVariable("TWB_OUT");
                return string.IsNullOrEmpty(o) ? "Temp" : o;
            }
        }

        // ── Report ────────────────────────────────────────────────────────

        [MenuItem("Waning Border/Art/Fortress 1/Report Materials")]
        public static void Report()
        {
            Log.Clear();
            foreach (var path in new[] { RoofReference, Path1 })
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    Log.AppendLine("== " + path);
                    var count = new Dictionary<string, int>();
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var src = PrefabUtility.GetCorrespondingObjectFromSource(r);
                        var now = r.sharedMaterials;
                        var was = src != null ? src.sharedMaterials : null;
                        for (int i = 0; i < now.Length; i++)
                        {
                            string piece = System.Text.RegularExpressions.Regex.Replace(r.name, @" \(\d+\)$", "");
                            string key = $"{piece} [{i}] {(was != null && i < was.Length && was[i] != null ? was[i].name : "?")} -> {(now[i] != null ? now[i].name : "null")}";
                            count[key] = count.TryGetValue(key, out int c) ? c + 1 : 1;
                        }
                    }
                    foreach (var kv in count.OrderBy(k => k.Key)) Log.AppendLine($"   {kv.Value,4} x {kv.Key}");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            File.WriteAllText(OutDir + "/fortress-one-report.txt", Log.ToString());
            Debug.Log("[FortressOne] report written");
        }

        // ── The pass ──────────────────────────────────────────────────────

        [MenuItem("Waning Border/Art/Fortress 1/Arrange And Dress")]
        public static void Run()
        {
            Log.Clear(); _props = null;
            var roofMap = RoofMaterialMap();
            var root = PrefabUtility.LoadPrefabContents(Path1);
            try
            {
                var t = root.transform;
                foreach (Transform c in t)
                    if (c.name.EndsWith(DoneGroup)) { Log.AppendLine("SKIP (already dressed) " + Path1); Flush(); return; }
                Vector3 scale = t.localScale;
                t.localScale = Vector3.one;
                t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                int before = t.GetComponentsInChildren<Renderer>(false).Length;

                Arrange(t);
                Centre(t);
                Roofs(t, roofMap);
                Stripes(t);
                Dress(t);
                Number(t);

                t.localScale = scale;
                Log.AppendLine($"renderers {before} -> {t.GetComponentsInChildren<Renderer>(false).Length}");
                foreach (Transform c in t) Log.AppendLine($"   {c.name} ({c.childCount})");
                PrefabUtility.SaveAsPrefabAsset(root, Path1);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Flush();
        }

        static void Flush()
        {
            File.WriteAllText(OutDir + "/fortress-one.txt", Log.ToString());
            Debug.Log("[FortressOne]\n" + Log);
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

        static Bounds Box(IEnumerable<Transform> ts)
        {
            bool any = false; Bounds b = default;
            foreach (var t in ts)
            { if (!any) { b = Box(t); any = true; } else b.Encapsulate(Box(t)); }
            return b;
        }

        static Transform Group(Transform root, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            return g;
        }

        static bool IsGroup(Transform c) => c.name.Contains("[");

        static GameObject Place(Transform group, string prop, Vector3 pos, float yaw, float s = 1f, Material player = null)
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
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * s;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            if (player != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterials;
                    for (int i = 0; i < m.Length; i++) m[i] = player;
                    r.sharedMaterials = m;
                }
            return go;
        }

        // ── 5: the construction groups ────────────────────────────────────

        static void Arrange(Transform root)
        {
            // The floor slabs left in an old group come out with the rest.
            foreach (var g in Kids(root))
                if (IsGroup(g) && !g.name.StartsWith("0 [") && !g.name.Contains("Lights"))
                    foreach (var c in Kids(g)) c.SetParent(root, true);
            foreach (var g in Kids(root))
                if (IsGroup(g) && g.childCount == 0) Object.DestroyImmediate(g.gameObject);
            var lights = Kids(root).FirstOrDefault(c => c.name.Contains("Lights"));

            var walls   = Group(root, "1 [rise] - Foundation_walls");
            var floors  = Group(root, "2 [rise] - Foundation_floors");
            var pillars = Group(root, "3 [rise sequential] - Pillars_keep");
            var parapet = Group(root, "4 [disolve] - Courtyard_parapet");
            var first   = Group(root, "5 [disolve] - Keep_first_floor_walls");
            var trim    = Group(root, "6 [disolve] - Keep_trim");
            var roofLow = Group(root, "7 [disolve] - Keep_roof_lower");
            var second  = Group(root, "8 [disolve] - Keep_second_floor_walls");
            var roofMid = Group(root, "9 [disolve] - Keep_roof_middle");
            var gables  = Group(root, "10 [disolve] - Keep_gables");
            var roofTop = Group(root, "11 [disolve] - Keep_roof_upper");
            var gate    = Group(root, "12 [rise clean] - Gate");
            Group(root, "13 [fade-in] - Decor");
            Group(root, "14 [fade-in] - Banners");
            if (lights != null) lights.name = "15 [snap] - Lights";

            foreach (var c in Kids(root))
            {
                if (IsGroup(c)) continue;
                if (c.GetComponentInChildren<Renderer>(true) == null) { Log.AppendLine("   left loose (no renderer): " + c.name); continue; }
                string s = c.name; float y = c.position.y;
                Transform to =
                    s.Contains("Torii") ? gate :
                    s.Contains("Wall_Slope") || s.Contains("Doorway_Slope") ? walls :
                    s.Contains("Base_Floor") ? floors :
                    s.Contains("Pillar_Monument") ? pillars :
                    s.Contains("Pillar_Trim") ? trim :
                    s.Contains("Wall_Balcony") || s.Contains("Pillar_Base") ? parapet :
                    s.Contains("Roof_End") || s.Contains("Door") || s.Contains("Bld_Balcony") ? gables :
                    s.Contains("Roof_") ? (y < 9f ? roofLow : y < 11.5f ? roofMid : roofTop) :
                    s.Contains("Wall_Window") ? (y < 5f ? first : second) :
                    null;
                if (to == null) { Log.AppendLine("   left loose: " + s); continue; }
                c.SetParent(to, true);
            }
        }

        /// <summary>The plot centred on the root, as Fortress 2 and 3 are: the
        /// game stands every level on the top level's pivot offset.</summary>
        static void Centre(Transform root)
        {
            // The slanted wall ring is the plot; the gate's doorway piece pokes past it.
            var found = Kids(root).First(c => c.name.StartsWith("1 ["));
            var b = Box(Kids(found).Where(c => c.name.Contains("Wall_Slope")));
            var shift = new Vector3(-Mathf.Round(b.center.x * 4f) / 4f, 0f, -Mathf.Round(b.center.z * 4f) / 4f);
            foreach (Transform c in root)
                if (!c.name.StartsWith("0 [")) c.position += shift;
            float half = Mathf.Round(Mathf.Max(b.extents.x, b.extents.z) * 4f) / 4f;
            Log.AppendLine($"centred: shift {shift}, plot half {half}");

            var g = Kids(root).First(c => c.name.StartsWith("0 ["));
            g.localPosition = Vector3.zero;
            void Mark(string name, float x, float z)
            {
                var m = g.Find(name);
                if (m == null) { m = new GameObject(name).transform; m.SetParent(g, false); }
                m.localPosition = new Vector3(x, 0f, z);
                m.localRotation = Quaternion.identity;
            }
            Mark("N_corner", -half, -half); Mark("W_corner", half, -half);
            Mark("S_corner", half, half); Mark("E_corner", -half, half);
            Mark("NW_corner", 0, -half); Mark("SW_corner", half, 0);
            Mark("SE_corner", 0, half); Mark("NE_corner", -half, 0);
        }

        // ── 2: the roofs' material ────────────────────────────────────────

        /// <summary>The tile the other level 1 buildings wear (House 1, Archery
        /// Range 1, the Garrison's hall): Roof_05. The Fortress keeps its gilded
        /// ridge caps, so its gold-capped tile becomes the gold-capped Roof_05.</summary>
        static Dictionary<string, Material> RoofMaterialMap()
        {
            const string M = "Assets/Synty/PolygonSamuraiEmpire/Materials/Building/";
            var map = new Dictionary<string, Material>
            {
                ["Roof_Gold_01"] = AssetDatabase.LoadAssetAtPath<Material>(M + "Roof_Gold_05.mat"),
                ["Roof_01"] = AssetDatabase.LoadAssetAtPath<Material>(M + "Roof_05.mat"),
            };
            foreach (var kv in map) Log.AppendLine($"roof map: {kv.Key} -> {(kv.Value != null ? kv.Value.name : "MISSING")}");
            return map;
        }

        static void Roofs(Transform root, Dictionary<string, Material> map)
        {
            int slots = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!r.name.Contains("Roof_")) continue;
                var m = r.sharedMaterials; bool hit = false;
                for (int i = 0; i < m.Length; i++)
                    if (m[i] != null && map.TryGetValue(m[i].name, out var to) && to != null) { m[i] = to; hit = true; slots++; }
                if (hit) r.sharedMaterials = m;
            }
            Log.AppendLine("roof slots re-pointed: " + slots);
        }

        // ── 3: the painted stripes ────────────────────────────────────────

        static void Stripes(Transform root)
        {
            int slots = 0;
            for (int n = 1; n <= 2; n++)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(GarrisonRangeMaterials.StuccoMat(n));
                if (mat == null) { Log.AppendLine("   MISSING striped stucco " + n); continue; }
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterials; bool hit = false;
                    for (int i = 0; i < m.Length; i++)
                        if (m[i] != null && m[i].name == "Stucco_White_Pattern_0" + n) { m[i] = mat; hit = true; slots++; }
                    if (hit) r.sharedMaterials = m;
                }
            }
            Log.AppendLine("striped slots: " + slots);
        }

        // ── 1 + 4: roof ornaments and banners ─────────────────────────────

        static void Dress(Transform root)
        {
            Transform G(string starts) => Kids(root).First(c => c.name.StartsWith(starts));
            var decor = G("13 ["); var banners = G("14 [");
            var bm = AssetDatabase.LoadAssetAtPath<Material>(GarrisonRangeMaterials.BannerMat);

            // The ridge: a shachihoko at each end, facing each other.
            var ridge = Kids(G("11 [")).Where(c => c.name.Contains("Trim_Top")).ToList();
            if (ridge.Count > 0)
            {
                var rb = Box(ridge);
                bool alongZ = rb.size.z > rb.size.x;
                float y = rb.max.y - 0.08f;
                if (alongZ)
                {
                    Place(decor, "J_SM_Bld_Ornament_04", new Vector3(rb.center.x, y, rb.max.z - 0.75f), 0);
                    Place(decor, "J_SM_Bld_Ornament_04", new Vector3(rb.center.x, y, rb.min.z + 0.75f), 180);
                }
                else
                {
                    Place(decor, "J_SM_Bld_Ornament_04", new Vector3(rb.max.x - 0.75f, y, rb.center.z), 90);
                    Place(decor, "J_SM_Bld_Ornament_04", new Vector3(rb.min.x + 0.75f, y, rb.center.z), 270);
                }
                Log.AppendLine($"ridge {rb.min} .. {rb.max}");
            }

            // A gilded hook on every upturned corner of the two lower roofs.
            foreach (var g in new[] { G("7 ["), G("9 [") })
                foreach (var c in Kids(g).Where(c => c.name.Contains("Roof_Edge_Corner")))
                {
                    var b = Box(c);
                    float dx = Mathf.Sign(b.center.x), dz = Mathf.Sign(b.center.z);
                    var tip = new Vector3(dx > 0 ? b.max.x : b.min.x, b.max.y, dz > 0 ? b.max.z : b.min.z);
                    var at = tip + new Vector3(-dx * 0.42f, -0.42f, -dz * 0.42f);
                    float yaw = Mathf.Atan2(-dz, dx) * Mathf.Rad2Deg;
                    Place(decor, "J_SM_Bld_Roof_Trim_Cap_06", at, yaw, 1.15f);
                }

            // Paper lanterns under the lower eave: front and both sides.
            var low = Box(Kids(G("7 [")).Where(c => c.name.Contains("Roof_Edge_0")));
            float eaveY = low.min.y + 0.04f, inset = 0.45f;
            for (int i = 0; i < 6; i++)
            {
                float a = -6.25f + i * 2.5f;
                Place(decor, "J_SM_Prop_Lantern_07", new Vector3(a, eaveY, low.max.z - inset), 0, 1.8f);
                Place(decor, "J_SM_Prop_Lantern_07", new Vector3(low.max.x - inset, eaveY, a), 90, 1.8f);
                Place(decor, "J_SM_Prop_Lantern_07", new Vector3(low.min.x + inset, eaveY, a), 270, 1.8f);
            }
            Log.AppendLine($"lower eave {low.min} .. {low.max}");

            // Cloth on the keep's pillars: front and sides.
            foreach (var p in Kids(G("3 [")))
            {
                var b = Box(p);
                float top = Mathf.Min(b.max.y, low.min.y) - 0.3f;
                bool front = b.center.z > 6f, back = b.center.z < -6f, side = Mathf.Abs(b.center.x) > 6f;
                if (front) Place(banners, "J_SM_Prop_Banner_06", new Vector3(b.center.x, top, b.max.z + 0.07f), 0, 1f, bm);
                else if (side && !back)
                    Place(banners, "J_SM_Prop_Banner_06",
                        new Vector3(b.center.x > 0 ? b.max.x + 0.07f : b.min.x - 0.07f, top, b.center.z), 90, 1f, bm);
            }

            // A standing banner on each corner post of the parapet.
            foreach (var p in Kids(G("4 [")).Where(c => c.name.Contains("Pillar_Base")))
            {
                var b = Box(p);
                Place(banners, "J_SM_Prop_Banner_04", new Vector3(b.center.x, b.max.y - 0.05f, b.center.z), b.center.x > 0 ? 90 : 270, 1f, bm);
            }
        }

        /// <summary>Groups in build order in the hierarchy; empty ones dropped.</summary>
        static void Number(Transform root)
        {
            foreach (var c in Kids(root))
                if (IsGroup(c) && c.childCount == 0) { Log.AppendLine("   empty group dropped: " + c.name); Object.DestroyImmediate(c.gameObject); }
            var list = Kids(root).OrderBy(c => { int i = c.name.IndexOf(' '); return i > 0 && int.TryParse(c.name.Substring(0, i), out int v) ? v : 999; }).ToList();
            for (int i = 0; i < list.Count; i++) list[i].SetSiblingIndex(i);
        }
    }
}
