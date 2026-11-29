// FortressLevelsAuthor.cs
// The Alanthor Fortress, levels 1-3 (2026-11-26, developer: "redo the fortress
// prefabs. I need it to be a blend of roman and japanese architecture. (use the
// japanese slanted walls and the fantasy kingdom set)"; "take inspiration from
// the pre-assembled buildings in the kits"; "follow the same workflows present
// on the other buildings").
//   Waning Border > Art > Author Fortress Levels          (+ Shots: Build/fortress/)
//
// Composed like the House (HouseLevelsAuthor): nested Synty prefab instances at
// the kits' own size, in the construction groups BuildingConstructionSequence
// reads, corner markers in the Logic group, one frame for the whole ladder (a
// level ADDS to the one below), the root scaled as a whole to fit the 10 m tile.
// Front (the gate) is +Z; ground is y 0.
//
//   Japanese   a raised platform of battered stone (ishigaki: the Samurai kit's
//              slanted walls), its gate the slanted doorway; the keep is the
//              Samurai kit's own castle tower preset, replayed piece by piece as
//              nested kit prefabs (Tower_01 at L1, Tower_02 with its balcony
//              from L2), rising out of the platform on its own slanted base
//   Western    Fantasy Kingdom battlements round the platform's edge; from L2
//              round stone turrets on the corners with conical caps in the
//              player's colour (Castle_Roof_Player)
//   Roman      marble columns and a lintel framing the gate; from L2 a marble
//              colonnade across the court in front of the keep; at L3 gold
//   Player     banners (Banner_Samurai_Player) and the turret caps
//
// Only the "Footprint" marker of the old prefab is kept; everything else is
// rebuilt on each run, so the prefab can be tweaked by hand afterwards and this
// is not re-run.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static class FortressLevelsAuthor
    {
        const string Dir = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Fortress/";
        static string PathOf(int level) => Dir + "Fortress " + level + ".prefab";
        const string Art = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Art/";
        const string BannerPlayer = Art + "Banner_Samurai_Player.mat";
        const string RoofPlayer = Art + "Castle_Roof_Player.mat";
        const string Roof05 = "Assets/Synty/PolygonSamuraiEmpire/Materials/Building/Roof_05.mat";
        const string Presets = "Assets/Synty/PolygonSamuraiEmpire/Prefabs/Buildings/Presets/";
        const float TileFit = 9.8f;      // the 10 m tile, tools/art/footprint-scale.txt group "fortress"

        // The platform: battered stone 3 m high, its top edge a square of
        // half-side H (seven 2.5 m bays a side, so the gate bay is centred).
        const float H = 8.75f;
        const float Top = 3f;            // platform top = court floor
        const float Batter = 1.46f;      // how far a 3 m slanted wall's foot stands out
        // The keep's centre: the tower preset is centred at (0.75, 0.25) in its own frame.
        static readonly Vector3 KeepAt = new Vector3(-0.75f, 0f, -4.0f);
        const float ColonnadeZ = 2.8f;

        static readonly Dictionary<string, GameObject> _cache = new();

        [MenuItem("Waning Border/Art/Author Fortress Levels")]
        public static void Run()
        {
            var roots = new GameObject[4];
            try
            {
                float span = 0f;
                for (int level = 1; level <= 3; level++)
                {
                    var root = roots[level] = PrefabUtility.LoadPrefabContents(PathOf(level));
                    root.transform.localScale = Vector3.one;
                    var footprint = root.GetComponentsInChildren<TheWaningBorder.Rendering.FootprintBounds>(true).Select(f => f.transform).FirstOrDefault();
                    if (footprint == null)
                    {
                        footprint = new GameObject("Footprint").transform;
                        footprint.SetParent(root.transform, false);
                        footprint.gameObject.AddComponent<TheWaningBorder.Rendering.FootprintBounds>();
                    }
                    footprint.SetParent(root.transform, false);
                    for (int i = root.transform.childCount - 1; i >= 0; i--)
                    {
                        var c = root.transform.GetChild(i);
                        if (c != footprint) Object.DestroyImmediate(c.gameObject);
                    }
                    Build(root.transform, footprint, level);
                    span = Mathf.Max(span, Span(root));
                }
                float scale = TileFit / span;
                for (int level = 1; level <= 3; level++)
                {
                    // The plot, at the frame's own size: the corner markers sit
                    // on the tile's edge.
                    var logic = roots[level].transform.Find("0 [snap] - Logic");
                    float half = span * 0.5f;
                    Marker(logic, "N_corner", -half, -half); Marker(logic, "E_corner", -half, half);
                    Marker(logic, "S_corner", half, half); Marker(logic, "W_corner", half, -half);
                    Marker(logic, "NE_corner", -half, 0); Marker(logic, "SE_corner", 0, half);
                    Marker(logic, "SW_corner", half, 0); Marker(logic, "NW_corner", 0, -half);
                    roots[level].transform.localScale = Vector3.one * scale;
                    PrefabUtility.SaveAsPrefabAsset(roots[level], PathOf(level));
                }
                Debug.Log($"[Fortress] levels 1-3 saved, span {span:0.00} m, root scale {scale:0.0000}");
            }
            finally { for (int level = 1; level <= 3; level++) if (roots[level] != null) PrefabUtility.UnloadPrefabContents(roots[level]); }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Run, then render each level from three sides into Build/fortress/.</summary>
        [MenuItem("Waning Border/Art/Author Fortress Levels + Shots")]
        public static void RunAndShoot()
        {
            Run();
            Directory.CreateDirectory("Build/fortress");
            string jobs = Path.GetFullPath("Build/fortress/jobs.txt");
            string Out(string n) => Path.GetFullPath("Build/fortress/" + n + ".png").Replace('\\', '/');
            var lines = new List<string>();
            for (int level = 1; level <= 3; level++)
            {
                lines.Add($"{PathOf(level)}|{Out("L" + level + "_front_left")}|215|38|1400|1100|0.15,0.35,0.85");
                lines.Add($"{PathOf(level)}|{Out("L" + level + "_back_right")}|35|35|1400|1100|0.15,0.35,0.85");
                lines.Add($"{PathOf(level)}|{Out("L" + level + "_low")}|160|14|1400|1100|0.8,0.15,0.12");
            }
            File.WriteAllLines(jobs, lines);
            System.Environment.SetEnvironmentVariable("TWB_SHOTS", jobs);
            TheWaningBorder.EditorTools.PrefabAuthoring.PrefabShotProbe.RenderAll();
        }

        static void Build(Transform root, Transform footprint, int level)
        {
            var logic = Group(root, "0 [snap] - Logic");
            var skirt = Group(root, "1 [rise] - Ishigaki_footing");
            var ishigaki = Group(root, "2 [rise] - Ishigaki_platform");
            var court = Group(root, "3 [rise] - Court_floor");
            var keepBase = Group(root, "4 [rise] - Keep_base");
            var gateFrame = Group(root, "5 [rise sequential] - Gate_columns");
            var colonnade = level >= 2 ? Group(root, "6 [rise sequential] - Colonnade") : null;
            var turrets = level >= 2 ? Group(root, "7 [disolve sequential] - Turrets") : null;
            var keepWalls = Group(root, "8 [disolve] - Keep_walls");
            var battlements = Group(root, "9 [disolve sequential] - Battlements");
            var keepRoofs = Group(root, "10 [disolve] - Keep_roofs");
            var caps = level >= 2 ? Group(root, "11 [disolve] - Turret_caps") : null;
            var gold = level >= 3 ? Group(root, "12 [disolve] - Gold") : null;
            var props = Group(root, "13 [fade-in] - Props");
            var cloth = Group(root, "14 [fade-in] - Banners");
            var lights = Group(root, "15 [snap] - Lights");

            if (footprint != null) { footprint.SetParent(logic, false); footprint.localPosition = Vector3.zero; }
            Marker(logic, "Footprint_center", 0, 0);

            // ── 1-2. The ishigaki: two courses of slanted stone, the upper one
            // the platform (its top edge on the square), the lower one sunk
            // below ground so the Fortress sits on slopes.
            Platform(ishigaki, H, 0f, gate: true);
            Platform(skirt, H + Batter, -Top, gate: false);

            // ── 3. The court, paved with castle stone.
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                {
                    float each = 2f * H / 4f;
                    var t = Put(court, "K_SM_Bld_Castle_Floor_Stone_01", -H + each * (i + 1), Top, -H + each * (j + 1), 0);
                    t.transform.localScale = new Vector3(each / 5f, 1f, each / 5f);
                }

            // ── 4/8/10. The keep: the Samurai kit's castle tower, replayed.
            Replay(level >= 2 ? "J_Building_Castle_Tower_02" : "J_Building_Castle_Tower_01",
                KeepAt, keepBase, keepWalls, keepRoofs, cloth);
            Slots(keepRoofs.gameObject, Roof05, "Roof_01");

            // ── 9. Fantasy Kingdom battlements round the platform's edge.
            for (int s = 0; s < 4; s++)
            {
                float yaw = s * 90f;
                Vector3 n = Rot(yaw, Vector3.forward), d = Rot(yaw, Vector3.left);
                Vector3 start = n * (H - 0.25f) - d * (H - 0.25f);
                float len = 2f * (H - 0.25f), each = len / 4f;
                for (int i = 0; i < 4; i++)
                {
                    var p = start + d * (each * i);
                    var b = Put(battlements, "K_SM_Bld_Castle_Battlements_01", p.x, Top, p.z, yaw);
                    b.transform.localScale = new Vector3(each / 5f, 1f, 1f);
                }
                var c = n * (H - 0.25f) - d * (H - 0.25f);
                Put(battlements, "K_SM_Bld_Castle_Battlements_Pillar_01", c.x, Top, c.z, yaw);
            }

            // ── 5. The gate: the slanted doorway framed by Roman marble columns
            // and a lintel (a grand frame, a small door).
            float gz = H + Batter + 0.35f;
            Put(gateFrame, "R_SM_Bld_Pillar_01", -2.1f, 0f, gz, 0);
            Put(gateFrame, "R_SM_Bld_Pillar_01", 2.1f, 0f, gz, 0);
            Put(gateFrame, "R_SM_Bld_Trim_Large_01", 3.75f, Top + 0.05f, gz - 0.27f, 0);

            // ── 6. L2: a marble colonnade across the court, a lintel along it.
            if (colonnade != null)
            {
                foreach (float x in new[] { -6.6f, -4.4f, -2.2f, 2.2f, 4.4f, 6.6f })
                    Put(colonnade, level >= 3 ? "R_SM_Bld_Pillar_02" : "R_SM_Bld_Pillar_01", x, Top, ColonnadeZ, 0);
                Put(colonnade, "R_SM_Bld_Trim_Large_01", 7.5f, Top + 3f, ColonnadeZ - 0.27f, 0);
                Put(colonnade, "R_SM_Bld_Trim_Large_01", 0f, Top + 3f, ColonnadeZ - 0.27f, 0);
            }

            // ── 7/11. L2: round stone turrets on the corners, conical caps.
            if (turrets != null)
                foreach (var (cx, cz) in new[] { (H, H), (-H, H), (H, -H), (-H, -H) })
                {
                    Turret(turrets, caps, cx, cz, level);
                }

            // ── 12. L3: gold on the keep's ridge and over the gate.
            if (gold != null)
            {
                var ridge = keepRoofs.GetComponentsInChildren<Transform>()
                    .Where(t => t.parent == keepRoofs && t.name.StartsWith("J_SM_Bld_Roof_Trim_Cap"))
                    .OrderByDescending(t => t.localPosition.y).Take(2).ToArray();
                foreach (var cap in ridge)
                    Put(gold, "J_SM_Bld_Ornament_04", cap.localPosition.x, cap.localPosition.y + 0.05f, cap.localPosition.z, cap.localEulerAngles.y);
                if (ridge.Length == 2)
                {
                    var mid = (ridge[0].localPosition + ridge[1].localPosition) * 0.5f;
                    Put(gold, "J_SM_Bld_Ornament_07", mid.x, mid.y + 0.3f, mid.z, ridge[0].localEulerAngles.y + 90f);
                }
                Put(gold, "J_SM_Bld_Ornament_07", 0f, Top + 1.05f, gz + 0.05f, 0);
            }

            // ── 13. Props: stone lanterns at the way in, the court's stores.
            Put(props, "J_SM_Prop_Lantern_Stone_01", -3.6f, 0f, gz + 0.6f, 0);
            Put(props, "J_SM_Prop_Lantern_Stone_01", 3.6f, 0f, gz + 0.6f, 0);
            TryPut(props, "J_SM_Prop_Barrel_01", -6.8f, Top, 6.9f, 20);
            TryPut(props, "J_SM_Prop_Sake_Barrel_01", -7.4f, Top, 5.7f, 0);
            TryPut(props, "R_SM_Prop_Vase_01", 6.9f, Top, 6.9f, 0);
            TryPut(props, "R_SM_Prop_Vase_03", 7.4f, Top, 6.0f, 40);
            TryPut(props, "R_SM_Prop_Sack_03", 6.2f, Top, 7.3f, 90);
            TryPut(props, "J_SM_Prop_Lantern_Stone_01", -1.6f, Top, ColonnadeZ + 1.6f, 0);
            TryPut(props, "J_SM_Prop_Lantern_Stone_01", 1.6f, Top, ColonnadeZ + 1.6f, 0);

            // ── 14. Banners: the player's nobori either side of the gate; at L3
            // on the platform's four corners too.
            foreach (float x in new[] { -4.8f, 4.8f })
                Slots(Put(cloth, "J_SM_Prop_Banner_04", x, 0f, gz + 0.2f, 180), BannerPlayer, "Kite");
            if (level >= 3)
                foreach (var (x, z) in new[] { (6.6f, 6.6f), (-6.6f, 6.6f), (6.6f, -7.6f), (-6.6f, -7.6f) })
                    Slots(Put(cloth, "J_SM_Prop_Banner_04", x, Top, z, 180), BannerPlayer, "Kite");
            Slots(cloth.gameObject, BannerPlayer, "Kite");

            // ── 15. One warm light at the gate.
            var lgo = new GameObject("Light");
            lgo.transform.SetParent(lights, false);
            lgo.transform.localPosition = new Vector3(0f, 2.2f, gz + 0.8f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.69f, 0.353f); l.intensity = 1.2f; l.range = 4f; l.shadows = LightShadows.None;
        }

        // ── The ishigaki ──────────────────────────────────────────────────

        /// <summary>A square of 3 m slanted stone walls, its top edge the square of
        /// half-side <paramref name="half"/>, standing at <paramref name="y"/>;
        /// the corners filled, the front's middle bay the slanted doorway.</summary>
        static void Platform(Transform parent, float half, float y, bool gate)
        {
            const float bay = 2.5f;
            int count = Mathf.RoundToInt(2f * half / bay);
            float each = 2f * half / count;
            for (int s = 0; s < 4; s++)
            {
                float yaw = s * 90f;
                Vector3 n = Rot(yaw, Vector3.forward), d = Rot(yaw, Vector3.left);
                Vector3 start = n * half - d * half;
                for (int i = 0; i < count; i++)
                {
                    var p = start + d * (each * i);
                    bool door = gate && s == 0 && i == count / 2;
                    var w = Put(parent, door ? "J_SM_Bld_Wall_Doorway_Slope_01" : "J_SM_Bld_Wall_Slope_02", p.x, y, p.z, yaw);
                    w.transform.localScale = new Vector3(each / bay, 1f, 1f);
                }
                // The corner where this side's run starts.
                Put(parent, "J_SM_Bld_Wall_Slope_Corner_02", start.x, y, start.z, yaw);
            }
        }

        /// <summary>World direction of a kit piece's local <paramref name="v"/> at <paramref name="yaw"/>.</summary>
        static Vector3 Rot(float yaw, Vector3 v) => Quaternion.Euler(0f, yaw, 0f) * v;

        // ── The corner turrets (L2+) ─────────────────────────────────────

        static void Turret(Transform body, Transform caps, float cx, float cz, int level)
        {
            var t = Group(body, "Turret");
            t.localPosition = new Vector3(cx, Top, cz);
            // Four quarter-round wall pieces round the centre, battlements above.
            // The drum rises from below ground through the battered corner, so
            // nothing overhangs the slope.
            foreach (var (ox, oz, yaw) in new[] { (2.5f, 0f, 0f), (0f, -2.5f, 90f), (-2.5f, 0f, 180f), (0f, 2.5f, 270f) })
            {
                Put(t, "K_SM_Bld_Castle_Wall_Corner_S_01", ox, -5f, oz, yaw);
                Put(t, "K_SM_Bld_Castle_Wall_Corner_S_01", ox, 0f, oz, yaw);
                Put(t, "K_SM_Bld_Castle_Battlements_S_Corner_01", ox, 5f, oz, yaw);
            }
            var cap = Put(caps, "K_SM_Bld_Castle_Roof_Cap_Round_05", cx, Top + 5f, cz, 0);
            cap.transform.localScale = new Vector3(2.1f, 0.85f, 2.1f);
            Slots(cap, RoofPlayer, "Castle_Roof");
        }

        // ── Replaying a Synty preset as nested kit prefabs ────────────────

        /// <summary>The preset's pieces (flat renderers named after their kit mesh,
        /// "SM_Bld_Roof_01 (3)") as nested "J_SM_..." prefab instances at the same
        /// transforms, offset by <paramref name="at"/>: the slanted base into
        /// <paramref name="baseGroup"/>, roofs into <paramref name="roofs"/>,
        /// banners into <paramref name="cloth"/>, the rest into <paramref name="walls"/>.</summary>
        static void Replay(string preset, Vector3 at, Transform baseGroup, Transform walls, Transform roofs, Transform cloth)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Presets + preset + ".prefab");
            if (src == null) throw new System.Exception("[Fortress] no preset " + preset);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            try
            {
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                inst.transform.localScale = Vector3.one;
                int missing = 0;
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                {
                    string mesh = r.gameObject.name;
                    int paren = mesh.IndexOf(" (");
                    if (paren > 0) mesh = mesh.Substring(0, paren);
                    Transform group = mesh.Contains("Slope") ? baseGroup
                        : mesh.Contains("Banner") ? cloth
                        : mesh.Contains("Roof") ? roofs : walls;
                    var t = r.transform;
                    var prefab = TryFind("J_" + mesh);
                    GameObject go;
                    if (prefab != null)
                        go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                    else
                    {
                        // No kit prefab: the same mesh and materials, plain.
                        missing++;
                        go = new GameObject(mesh);
                        go.transform.SetParent(group, false);
                        go.AddComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
                        go.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
                    }
                    go.transform.localPosition = t.position + at;
                    go.transform.localRotation = t.rotation;
                    go.transform.localScale = t.lossyScale;
                }
                if (missing > 0) Debug.Log($"[Fortress] {preset}: {missing} pieces had no kit prefab and were copied plain");
            }
            finally { Object.DestroyImmediate(inst); }
        }

        // ── helpers (as HouseLevelsAuthor) ────────────────────────────────

        static Transform Group(Transform root, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            return g;
        }

        static void Marker(Transform logic, string name, float x, float z)
        {
            var m = logic.Find(name);
            if (m == null) { m = new GameObject(name).transform; m.SetParent(logic, false); }
            m.localPosition = new Vector3(x, 0f, z);
        }

        static GameObject Put(Transform parent, string piece, float x, float y, float z, float yaw)
        {
            var src = TryFind(piece) ?? throw new System.Exception("[Fortress] no Synty prefab named " + piece);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static GameObject TryPut(Transform parent, string piece, float x, float y, float z, float yaw)
        {
            if (TryFind(piece) == null) { Debug.Log("[Fortress] skipped missing prop " + piece); return null; }
            return Put(parent, piece, x, y, z, yaw);
        }

        static void Slots(GameObject go, string matPath, string prefix)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { Debug.LogError("[Fortress] missing " + matPath); return; }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < m.Length; i++)
                    if (m[i] != null && m[i].name.StartsWith(prefix)) { m[i] = mat; changed = true; }
                if (changed) r.sharedMaterials = m;
            }
        }

        static GameObject TryFind(string name)
        {
            if (_cache.TryGetValue(name, out var g)) return g;
            g = null;
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/Synty" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) != name) continue;
                g = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                break;
            }
            _cache[name] = g;
            return g;
        }

        /// <summary>Twice the model's farthest reach on x or z about the root (as
        /// FootprintScalePass measures a prefab with corner markers).</summary>
        static float Span(GameObject root)
        {
            var rs = root.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return 2f * Mathf.Max(Mathf.Max(-b.min.x, b.max.x), Mathf.Max(-b.min.z, b.max.z));
        }
    }
}
