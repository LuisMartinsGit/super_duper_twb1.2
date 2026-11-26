// HouseLevelsAuthor.cs
// The Alanthor House, levels 1-3 (2026-11-26, developer: "author the lvl 1 house ...
// the same level of detail as the garrison and archery range ... japanese and
// roman elements ... only synty objects"; then "add lvl 2 (small foundation +
// better fence around it) and 3 (second story, gold details and roof
// ornamentations)").
//   Waning Border > Art > Author House Levels   (or -executeMethod ...HouseLevelsAuthor.Run)
// One frame for the ladder: a level ADDS to the one below, and all three share
// one root scale (the largest, level 2-3's walled compound, sets it).
//   L2  a stepped Roman stone course round the plot carrying a white Roman
//       balustrade between marble posts, open for the stairs; the bamboo goes
//       (2026-11-26: the dobei wall was tried and rejected)
// The podium is 1.5 m high, as on the Archery Range, with Roman stairs: a
// 0.5 m plinth read squat. Nothing may reach past ~4.9 m from the centre:
// the farthest point sets the whole house's scale in its tile.
//   L3  a second storey: the first roof becomes a skirt, walls rise 3 m, the
//       gable roof and its ridge move up; gold shachihoko on the ridge, a gold
//       medallion mid-ridge, gold eave tips, gold-capital columns
//
// Composed like the Archery Range: nested Synty prefab instances at the kits'
// own size, in the construction groups BuildingConstructionSequence reads, the
// root scaled as a whole to fit the 4 m tile (tools/art/footprint-scale.txt's
// 3.92 m). Front (the door) is +Z; ground is y 0.
//   Roman      a brick podium with corner piers, sunk 4 m (sits on slopes),
//              a stucco doorway and door, two marble columns at the entrance,
//              amphorae and sacks
//   Japanese   the timber-post hall with shoji walls, the gable roof with its
//              curved eaves, ridge trim and caps (Synty's own small-house
//              recipe), stone lanterns, a well, bamboo fences, banners
//   Player     striped parapets round the hall's foot and the banners, as on
//              the Archery Range (Stucco_White_Pattern_01_Striped,
//              Banner_Samurai_Player); the roof wears Roof_05 as it does
// Only the "Footprint" object of the old prefab is kept; everything else is
// rebuilt on each run, so the prefab can be tweaked by hand afterwards and this
// is not re-run.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static class HouseLevelsAuthor
    {
        const string Dir = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/House/";
        static string PathOf(int level) => Dir + "House " + level + ".prefab";
        // The Archery Range's own player-colour and roof materials.
        const string Striped = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Art/StripeBand/Stucco_White_Pattern_01_Striped.mat";
        const string BannerPlayer = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Art/Banner_Samurai_Player.mat";
        const string Roof05 = "Assets/Synty/PolygonSamuraiEmpire/Materials/Building/Roof_05.mat";
        const float TileFit = 3.92f;     // tools/art/footprint-scale.txt, group "house"
        const float Half = 4.9f;         // the plot at the kits' size (corner markers)
        const float Zc = -0.9f;          // the hall's centre on z: room in front for the steps and yard
        const float Floor = 1.5f;        // podium top = hall floor (the Archery Range's height)

        static readonly Dictionary<string, GameObject> _cache = new();

        [MenuItem("Waning Border/Art/Author House Levels")]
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
                    // The footprint marker may already sit in the Logic group (an earlier run).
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
                    roots[level].transform.localScale = Vector3.one * scale;
                    PrefabUtility.SaveAsPrefabAsset(roots[level], PathOf(level));
                }
                Debug.Log($"[House] levels 1-3 saved, root scale {scale:0.0000}");
            }
            finally { for (int level = 1; level <= 3; level++) if (roots[level] != null) PrefabUtility.UnloadPrefabContents(roots[level]); }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Run, then render each level from three sides into Build/house/.</summary>
        [MenuItem("Waning Border/Art/Author House Levels + Shots")]
        public static void RunAndShoot()
        {
            Run();
            Directory.CreateDirectory("Build/house");
            string jobs = Path.GetFullPath("Build/house/jobs.txt");
            string Out(string n) => Path.GetFullPath("Build/house/" + n + ".png").Replace('\\', '/');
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
            var found = Group(root, "1 [rise] - Foundation");
            var floors = Group(root, "2 [rise] - Floors_and_steps");
            var posts = Group(root, "3 [rise sequential] - Posts_and_columns");
            var compoundBase = level >= 2 ? Group(root, "4 [rise] - Stone_course") : null;
            var walls = Group(root, "6 [disolve] - Hall_walls");
            var upper = level >= 3 ? Group(root, "8 [disolve] - Upper_story") : null;
            var compound = level >= 2 ? Group(root, "9 [disolve sequential] - Balustrade") : null;
            var trim = Group(root, "7 [disolve] - Band_and_trim");
            var roof = Group(root, "10 [disolve] - Roof");
            var ridge = Group(root, "11 [disolve] - Roof_ridge_and_ornaments");
            var gold = level >= 3 ? Group(root, "12 [disolve] - Gold") : null;
            var decor = Group(root, "13 [fade-in] - Lanterns_and_fences");
            var props = Group(root, "14 [fade-in] - Props");
            var cloth = Group(root, "15 [fade-in] - Banners");
            var lights = Group(root, "16 [snap] - Lights");

            // ── Logic: the plot, as the Archery Range marks it ─────────────
            if (footprint != null) { footprint.SetParent(logic, false); footprint.localPosition = Vector3.zero; }
            Marker(logic, "Footprint_center", 0, 0);
            Marker(logic, "N_corner", -Half, -Half); Marker(logic, "E_corner", -Half, Half);
            Marker(logic, "S_corner", Half, Half); Marker(logic, "W_corner", Half, -Half);
            Marker(logic, "NE_corner", -Half, 0); Marker(logic, "SE_corner", 0, Half);
            Marker(logic, "SW_corner", Half, 0); Marker(logic, "NW_corner", 0, -Half);

            // ── 1. The Roman podium: brick walls on the hall's edge lines
            // pushed out to 2.95 m, piers on the corners, sunk 4 m.
            const float P = 2.95f, sunk = Floor - 4.51f;
            Put(found, "R_SM_Bld_Wall_Large_01", 2.5f, sunk, Zc + P, 0);        // front
            Put(found, "R_SM_Bld_Wall_Large_01", 2.5f, sunk, Zc - P, 0);        // back
            Put(found, "R_SM_Bld_Wall_Large_01", P, sunk, Zc - 2.5f, 90);       // right
            Put(found, "R_SM_Bld_Wall_Large_01", -P, sunk, Zc - 2.5f, 90);      // left
            foreach (var (x, z) in new[] { (P, P), (-P, P), (P, -P), (-P, -P) })
                Put(found, "R_SM_Bld_Wall_Large_Pillar_01", x, Floor - 4.55f + 0.08f, Zc + z, 0);
            // Roman stairs from the ground up to the door.
            Put(found, "R_SM_Bld_Stairs_01", -1.25f, 0f, Zc + P + 0.34f, 180);

            // ── 2. Floors and the steps up to the door ───────────────────
            foreach (var (x, z) in new[] { (0f, -2.5f), (2.5f, -2.5f), (0f, 0f), (2.5f, 0f) })
                Put(floors, "R_SM_Bld_Base_Floor_Combined_01", x, Floor, Zc + z, 0);

            // ── 3. Posts: the hall's timber corners, the Roman columns at the
            // entrance (under the front eave, cut to its height).
            foreach (var (x, z) in new[] { (2.5f, 2.5f), (2.5f, -2.5f), (-2.5f, 2.5f), (-2.5f, -2.5f) })
                Put(posts, "J_SM_Bld_Wall_Pillar_01", x, Floor, Zc + z, 0);
            foreach (float x in new[] { -1.6f, 1.6f })
            {
                var c = Put(posts, level >= 3 ? "R_SM_Bld_Pillar_01" : "R_SM_Bld_Pillar_06", x, 0f, Zc + 3.55f, 0);
                c.transform.localScale = new Vector3(1f, (Floor + 3f - 0.72f) / 3f, 1f);
            }

            // ── 6. Hall walls: Roman doorway between Japanese shoji halves,
            // shoji windows down the right, plain plaster left and back.
            float F = Zc + 2.5f, B = Zc - 2.5f;
            Put(walls, "R_SM_Bld_Base_Wall_Door_Large_01", 1.25f, Floor, F, 0);
            Put(walls, "R_SM_Bld_Door_Large_01", 0.56f, Floor, F + 0.02f, 0);
            Put(walls, "J_SM_Bld_Wall_Window_Half_01", 2.5f, Floor, F, 0);
            Put(walls, "J_SM_Bld_Wall_Window_Half_01", -1.25f, Floor, F, 0);
            Put(walls, "J_SM_Bld_Wall_01", 0f, Floor, B, 0);
            Put(walls, "J_SM_Bld_Wall_Window_02", 2.5f, Floor, B, 0);
            Put(walls, "J_SM_Bld_Wall_Window_02", 2.5f, Floor, Zc, 270);
            Put(walls, "J_SM_Bld_Wall_Window_02", 2.5f, Floor, Zc + 2.5f, 270);
            Put(walls, "J_SM_Bld_Wall_01", -2.5f, Floor, Zc, 270);
            Put(walls, "J_SM_Bld_Wall_Window_02", -2.5f, Floor, Zc + 2.5f, 270);

            // ── 7. The player band: Roman parapets round the hall's foot,
            // stucco striped in the player colour (the Archery Range's trim),
            // the doorway left open.
            Parapet(trim, 2.5f, F + 0.07f, 0, 0.5f);
            Parapet(trim, -1.25f, F + 0.07f, 0, 0.5f);
            Parapet(trim, 2.57f, Zc - 2.5f, 90, 1f);
            Parapet(trim, 2.57f, Zc, 90, 1f);
            Parapet(trim, -2.57f, Zc + 2.5f, 270, 1f);
            Parapet(trim, -2.57f, Zc, 270, 1f);
            Parapet(trim, -2.5f, B - 0.07f, 180, 1f);
            Parapet(trim, 0f, B - 0.07f, 180, 1f);
            float eaveTrim = Floor + 3f - 0.36f;
            Put(trim, "R_SM_Bld_Trim_03", 2.5f, eaveTrim, F, 0);
            Put(trim, "R_SM_Bld_Trim_03", 0f, eaveTrim, F, 0);

            // ── 10. The gable roof (ridge along z), Synty's small-house recipe
            // at the hall's centre, the floor at 0.5 as there.
            float R = Floor + 3f;
            // Level 3 lifts the gable a storey; the eaves at R stay as its skirt.
            float Rr = level >= 3 ? R + 3f : R;
            Put(roof, "J_SM_Bld_Roof_01", -2.5f, Rr, Zc + 2.5f, 270);
            Put(roof, "J_SM_Bld_Roof_01", -2.5f, Rr, Zc, 270);
            Put(roof, "J_SM_Bld_Roof_01", 2.5f, Rr, Zc, 90);
            Put(roof, "J_SM_Bld_Roof_01", 2.5f, Rr, Zc - 2.5f, 90);
            Put(roof, "J_SM_Bld_Roof_End_02", -2.5f, Rr, Zc - 2.5f, 270);
            Put(roof, "J_SM_Bld_Roof_End_02", 2.5f, Rr, Zc - 2.5f, 90);
            Put(roof, "J_SM_Bld_Roof_End_02", -2.5f, Rr, Zc + 2.5f, 270);
            Put(roof, "J_SM_Bld_Roof_End_02", 2.5f, Rr, Zc + 2.5f, 90);
            Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 0f, R, Zc + 2.5f, 0);
            Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 2.5f, R, Zc + 2.5f, 0);
            Put(roof, "J_SM_Bld_Roof_Edge_Small_01", -2.5f, R, Zc + 2.5f, 270);
            Put(roof, "J_SM_Bld_Roof_Edge_Small_01", -2.5f, R, Zc, 270);
            Put(roof, "J_SM_Bld_Roof_Edge_Small_01", -2.5f, R, Zc - 2.5f, 180);
            Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 0f, R, Zc - 2.5f, 180);
            Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 2.5f, R, Zc - 2.5f, 90);
            Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 2.5f, R, Zc, 90);
            Put(roof, "J_SM_Bld_Roof_Corner_Small_01", 2.5f, R, Zc + 2.5f, 0);
            Put(roof, "J_SM_Bld_Roof_Corner_Small_01", -2.5f, R, Zc + 2.5f, 270);
            Put(roof, "J_SM_Bld_Roof_Corner_Small_01", 2.5f, R, Zc - 2.5f, 90);
            Put(roof, "J_SM_Bld_Roof_Corner_Small_01", -2.5f, R, Zc - 2.5f, 180);

            if (level >= 3)
            {
                // The upper storey's own eaves.
                Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 0f, Rr, Zc + 2.5f, 0);
                Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 2.5f, Rr, Zc + 2.5f, 0);
                Put(roof, "J_SM_Bld_Roof_Edge_Small_01", -2.5f, Rr, Zc + 2.5f, 270);
                Put(roof, "J_SM_Bld_Roof_Edge_Small_01", -2.5f, Rr, Zc, 270);
                Put(roof, "J_SM_Bld_Roof_Edge_Small_01", -2.5f, Rr, Zc - 2.5f, 180);
                Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 0f, Rr, Zc - 2.5f, 180);
                Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 2.5f, Rr, Zc - 2.5f, 90);
                Put(roof, "J_SM_Bld_Roof_Edge_Small_01", 2.5f, Rr, Zc, 90);
                Put(roof, "J_SM_Bld_Roof_Corner_Small_01", 2.5f, Rr, Zc + 2.5f, 0);
                Put(roof, "J_SM_Bld_Roof_Corner_Small_01", -2.5f, Rr, Zc + 2.5f, 270);
                Put(roof, "J_SM_Bld_Roof_Corner_Small_01", 2.5f, Rr, Zc - 2.5f, 90);
                Put(roof, "J_SM_Bld_Roof_Corner_Small_01", -2.5f, Rr, Zc - 2.5f, 180);
            }

            // ── 11. Ridge, gable trims, caps, gold finials ───────────────
            Put(ridge, "J_SM_Bld_Roof_Trim_End_01", 2.5f, Rr, Zc - 2.5f, 90);
            Put(ridge, "J_SM_Bld_Roof_Trim_End_01", -2.5f, Rr, Zc - 2.5f, 270);
            Put(ridge, "J_SM_Bld_Roof_Trim_End_01", -2.5f, Rr, Zc + 2.5f, 270);
            Put(ridge, "J_SM_Bld_Roof_Trim_End_01", 2.5f, Rr, Zc + 2.5f, 90);
            Put(ridge, "J_SM_Bld_Roof_Trim_Top_01", 0f, Rr + 2.02f, Zc + 2.5f, 270);
            Put(ridge, "J_SM_Bld_Roof_Trim_Top_01", 0f, Rr + 2.02f, Zc, 270);
            Put(ridge, "J_SM_Bld_Roof_Trim_Cap_01", 0f, Rr + 2f, Zc + 2.5f, 270);
            Put(ridge, "J_SM_Bld_Roof_Trim_Cap_01", 0f, Rr + 2f, Zc - 2.5f, 90);
            Put(ridge, "J_SM_Bld_Roof_Trim_Cap_02", 0f, Rr + 2.55f, Zc + 2.62f, 270);
            Put(ridge, "J_SM_Bld_Roof_Trim_Cap_02", 0f, Rr + 2.55f, Zc - 2.62f, 90);

            if (level >= 2) Compound(compoundBase, compound);
            if (level >= 3) UpperStory(upper, gold, Rr);
            Slots(roof.gameObject, Roof05, "Roof_01");
            if (upper != null) Slots(upper.gameObject, Roof05, "Roof_01");
            Slots(ridge.gameObject, Roof05, "Roof_01");

            // ── 13. Lanterns at the way in, bamboo fences round the back ──
            Put(decor, "J_SM_Prop_Lantern_Stone_01", -2.55f, 0f, 3.85f, 0);
            Put(decor, "J_SM_Prop_Lantern_Stone_01", 2.55f, 0f, 3.85f, 0);
            Put(decor, "J_SM_Prop_Lantern_Wall_01", -1.75f, Floor + 1.95f, F + 0.3f, 0);
            Put(decor, "J_SM_Prop_Lantern_Wall_01", 1.75f, Floor + 1.95f, F + 0.3f, 0);
            if (level == 1)   // from level 2 the balustrade replaces it
            {
                Lay(decor, "J_SM_Bld_Fence_Bamboo_02", 0f, 2.51f, 0f, -Line, -Line, Line, -Line, 3);
                Lay(decor, "J_SM_Bld_Fence_Bamboo_02", 0f, 2.51f, 0f, Line, -Line, Line, 0.5f, 2);
                Lay(decor, "J_SM_Bld_Fence_Bamboo_02", 0f, 2.51f, 0f, -Line, -Line, -Line, 0.5f, 2);
            }

            // ── 14. The yards: water on the left, stores on the right ─────
            Put(props, "J_SM_Prop_Barrel_01", -3.9f, 0f, -2.1f, 20);
            Put(props, "J_SM_Prop_Bucket_01", -3.9f, 0f, -0.7f, 35);
            Put(props, "J_SM_Prop_Bucket_02", -3.75f, 0f, -0.1f, 0);
            Put(props, "J_SM_Prop_Wood_01", -3.9f, 0f, -3.55f, 90);
            Put(props, "J_SM_Prop_Wood_01", -3.9f, 0.36f, -3.55f, 80);
            Put(props, "R_SM_Prop_Vase_01", 3.85f, 0f, -0.35f, 0);
            Put(props, "R_SM_Prop_Vase_03", 3.9f, 0f, 0.45f, 40);
            Put(props, "R_SM_Prop_Sack_03", 3.85f, 0f, -1.8f, 90);
            Put(props, "J_SM_Prop_Sake_Barrel_01", 3.85f, 0f, -3.45f, 10);
            Put(props, "J_SM_Prop_Pot_03", -2.15f, 0f, 2.95f, 0);
            Put(props, "R_SM_Prop_Basket_04", 2.15f, 0f, 2.95f, 25);

            // On the podium: plants by the door, Roman vases on the corners,
            // an umbrella left by the steps; lanterns hung at the eave corners.
            Put(props, "J_SM_Prop_Pot_02", -2.75f, Floor, F + 0.45f, 0);
            Put(props, "J_SM_Prop_Pot_02", 2.75f, Floor, F + 0.45f, 30);
            Put(props, "R_SM_Prop_Vase_04", -2.85f, Floor, B - 0.35f, 0);
            Put(props, "R_SM_Prop_Vase_04", 2.85f, Floor, B - 0.35f, 60);
            Put(props, "J_SM_Prop_Umbrella_Closed_01", 0.95f, Floor, F + 0.55f, 0).transform.localRotation = Quaternion.Euler(-12f, 20f, 0f);
            Put(decor, "J_SM_Prop_Lantern_04", -3.2f, Floor + 2.35f, F + 1.0f, 0);
            Put(decor, "J_SM_Prop_Lantern_04", 3.2f, Floor + 2.35f, F + 1.0f, 0);

            // ── 15. Cloth: banners beside the door, the player's flag ─────
            Slots(Put(cloth, "J_SM_Prop_Banner_06", -1.85f, Floor + 2.85f, F + 0.22f, 0), BannerPlayer, "Kite");
            Slots(Put(cloth, "J_SM_Prop_Banner_06", 1.85f, Floor + 2.85f, F + 0.22f, 0), BannerPlayer, "Kite");
            var nobori = Put(cloth, "J_SM_Prop_Banner_04", 3.75f, 0f, 3.9f, 180);   // cloth toward -z: inside the plot
            Slots(nobori, BannerPlayer, "Kite");

            // ── 16. One warm light at the door (lights cost; one is enough) ─
            var lgo = new GameObject("Light");
            lgo.transform.SetParent(lights, false);
            lgo.transform.localPosition = new Vector3(0f, Floor + 2.3f, F + 0.9f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, 0.69f, 0.353f); l.intensity = 1.05f; l.range = 3f; l.shadows = LightShadows.None;
        }

        // ── Level 2: the balustraded yard ────────────────────────────────

        const float Line = 4.45f;       // the fence line, all four sides (inside the ~4.9 m reach)
        const float Gap = 1.45f;        // half the opening in front, where the stairs come down
        const float BaseTop = 0.46f;    // the stepped stone course the balustrade stands on

        static void Compound(Transform course, Transform rail)
        {
            // Stone course: back, both sides, and the two front segments either
            // side of the stairs (pieces run along local -X from their pivot).
            void Seg(Transform parent, string piece, float y, float len, float depth)
            {
                // back, from x = -Line to +Line (yaw 180 runs toward +x)
                Lay(parent, piece, y, len, depth, -Line, -Line, Line, -Line, 3);
                // sides, from z = -Line to +Line
                Lay(parent, piece, y, len, depth, Line, -Line, Line, Line, 3);
                Lay(parent, piece, y, len, depth, -Line, -Line, -Line, Line, 3);
                // front, the two segments outside the stairs
                Lay(parent, piece, y, len, depth, Gap, Line, Line, Line, 1);
                Lay(parent, piece, y, len, depth, -Line, Line, -Gap, Line, 1);
            }
            Seg(course, "R_SM_Bld_Floor_Trim_02", 0f, 2.5f, 1.03f);
            Seg(rail, "R_SM_Bld_Wall_Balcony_05", BaseTop, 2.5f, 0f);

            // Marble posts: the four corners and both sides of the opening.
            foreach (var (x, z) in new[] { (Line, Line), (-Line, Line), (Line, -Line), (-Line, -Line), (Gap, Line), (-Gap, Line), (Line, 0f), (-Line, 0f) })
                Put(rail, "R_SM_Bld_Base_Pillar_Half_01", x, BaseTop, z, 0);
        }

        /// <summary>Pieces from (x0, z0) to (x1, z1) - one axis constant - each running
        /// along its local -X from the pivot, scaled to fit, centred on the line across
        /// its <paramref name="depth"/> (local +Z).</summary>
        static void Lay(Transform parent, string piece, float y, float len, float depth, float x0, float z0, float x1, float z1, int count)
        {
            bool alongX = Mathf.Abs(z1 - z0) < 0.001f;
            float span = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0), each = span / count;
            for (int i = 0; i < count; i++)
            {
                GameObject g;
                if (alongX)
                {
                    // yaw 0: local -X is world -X, so the pivot is the segment's +x end
                    float start = Mathf.Max(x0, x1) - each * i;
                    g = Put(parent, piece, start, y, z0 - depth * 0.5f, 0);
                }
                else
                {
                    // yaw 90: local -X is world +Z, local +Z is world +X
                    float start = Mathf.Min(z0, z1) + each * i;
                    g = Put(parent, piece, x0 - depth * 0.5f, y, start, 90);
                }
                g.transform.localScale = new Vector3(each / len, 1f, 1f);
            }
        }

        // ── Level 3: the second storey and the gold ──────────────────────

        static void UpperStory(Transform upper, Transform gold, float roofY)
        {
            float y = Floor + 3f, F = Zc + 2.5f, B = Zc - 2.5f;
            foreach (var (x, z) in new[] { (2.5f, 2.5f), (2.5f, -2.5f), (-2.5f, 2.5f), (-2.5f, -2.5f) })
                Put(upper, "J_SM_Bld_Wall_Pillar_01", x, y, Zc + z, 0);
            Put(upper, "J_SM_Bld_Wall_Window_02", 2.5f, y, F, 0);
            Put(upper, "J_SM_Bld_Wall_Window_02", 0f, y, F, 0);
            Put(upper, "J_SM_Bld_Wall_01", 0f, y, B, 0);
            Put(upper, "J_SM_Bld_Wall_01", 2.5f, y, B, 0);
            foreach (float x in new[] { 2.5f, -2.5f })
            {
                Put(upper, "J_SM_Bld_Wall_Window_02", x, y, Zc, 270);
                Put(upper, "J_SM_Bld_Wall_Window_02", x, y, Zc + 2.5f, 270);
            }
            // A railing along the upper front, over the skirt roof.
            Put(upper, "J_SM_Bld_Railing_01", 2.5f, y, F + 0.45f, 0);
            Put(upper, "J_SM_Bld_Railing_01", 0f, y, F + 0.45f, 0);

            // Gold: shachihoko on the ridge ends, a medallion mid-ridge, tips on all eight eave corners.
            Put(gold, "J_SM_Bld_Ornament_04", 0f, roofY + 2.1f, Zc + 2.35f, 0);
            Put(gold, "J_SM_Bld_Ornament_04", 0f, roofY + 2.1f, Zc - 2.35f, 180);
            Put(gold, "J_SM_Bld_Ornament_07", 0f, roofY + 2.38f, Zc, 90);
            foreach (float ry in new[] { Floor + 3f, roofY })
                foreach (var (x, z, yaw) in new[] { (3.75f, 3.75f, 45f), (-3.75f, 3.75f, 135f), (3.75f, -3.75f, -45f), (-3.75f, -3.75f, -135f) })
                    Put(gold, "J_SM_Bld_Roof_Trim_Cap_06", x, ry - 0.55f, Zc + z, yaw);
        }

        // ── helpers ───────────────────────────────────────────────────────

        static Transform Group(Transform root, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            return g;
        }

        static void Marker(Transform logic, string name, float x, float z)
        {
            var m = new GameObject(name).transform;
            m.SetParent(logic, false);
            m.localPosition = new Vector3(x, 0f, z);
        }

        static GameObject Put(Transform parent, string piece, float x, float y, float z, float yaw)
        {
            var src = Find(piece);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            go.transform.localPosition = new Vector3(x, y, z);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        /// <summary>A Roman parapet against the hall's foot, its stucco striped in the
        /// player colour (slots 1 and 2, as on the Archery Range).</summary>
        static void Parapet(Transform parent, float x, float z, float yaw, float lengthScale)
        {
            var p = Put(parent, "R_SM_Bld_Wall_Balcony_06", x, Floor, z, yaw);
            p.transform.localScale = new Vector3(lengthScale, 1f, 1f);
            Slots(p, Striped, "Stucco_");
        }

        /// <summary>Every material slot whose name starts with <paramref name="prefix"/>
        /// takes <paramref name="matPath"/>, on every renderer under <paramref name="go"/>.</summary>
        static void Slots(GameObject go, string matPath, string prefix)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { Debug.LogError("[House] missing " + matPath); return; }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < m.Length; i++)
                    if (m[i] != null && m[i].name.StartsWith(prefix)) { m[i] = mat; changed = true; }
                if (changed) r.sharedMaterials = m;
            }
        }

        static GameObject Find(string name)
        {
            if (_cache.TryGetValue(name, out var g) && g != null) return g;
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Prefab", new[] { "Assets/Synty" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) != name) continue;
                g = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                _cache[name] = g;
                return g;
            }
            throw new System.Exception("[House] no Synty prefab named " + name);
        }

        /// <summary>The model's span about the root, as FootprintScalePass measures a
        /// prefab with corner markers: twice its farthest reach on x or z.</summary>
        static float Span(GameObject root)
        {
            var rs = root.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return 2f * Mathf.Max(Mathf.Max(-b.min.x, b.max.x), Mathf.Max(-b.min.z, b.max.z));
        }
    }
}
