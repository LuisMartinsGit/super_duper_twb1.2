// TerrainWinterPass.cs
// DRESSES Broken Oath, the large map (docs/Design/Maps/Broken_Oath.md § The
// look, 2026-12-25): pines under heavy snow. The low moor lies in wind-carved
// drifts with dead heath sticking out of them, the Highmarch above it in deep
// crusted snow with two frozen tarns; the cliffs are split slate with snow on
// every ledge, cornices along their brinks, icicles and frozen falls. The
// Oathstone is swept down to its flags.
//
// The design is data, exported from the approved Blender scene:
//   Winter/ (beside the scene)        the kit: textures and FBX meshes
//   tools/maps/broken_oath/winter     the plan: where everything goes
//     grounds.csv   the painted grounds, slice by slice, and their mean colour
//     kit.csv       the meshes and the box each must fill
//     trees.csv     every pine and every piece of slate: kind, place, turn, size
//     works.csv     the snow and ice along the brinks, in blocks of 64 m
//     heath.png     dead heath: how many tufts on each cell
//
// What it does, in order (the tools are PaintedMapKit's, shared with
// TerrainCitadelPass and TerrainVolcanoPass):
//   1. Sets the kit's import settings and makes the ground and its materials;
//      their numbers are written once and tuned by hand after that.
//   2. The builder's layers become four, which the game reads and nobody sees.
//   3. Plants pines and slate as terrain trees, so that the curse's crystal
//      closes over them (CurseSkin.cs). Pines have three levels of detail,
//      slate two: "<kind> far", "<kind> farthest" in the kit.
//   4. Sows the heath as terrain details.
//   5. Builds "Winter Brinks.prefab" from works.csv and keeps one in the scene.
//   6. Sets TerrainLook.
//
// WALKABILITY IS NOT TOUCHED: heights and NoWalk stay what the layout made
// them, and the pass refuses to save if a single NoWalk texel would change.
// Nothing here carries a collider.
//
// Re-runnable; MapBuilderBrokenOath runs it after every rebuild. Reports to
// Temp/terrain-winter.txt.

using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TheWaningBorder.World.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TheWaningBorder.Core.Maps.EditorTools.PaintedMapKit;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class TerrainWinterPass
    {
        const string Folder = "Assets/GameData/Scenes/Maps/Broken Oath";
        const string Kit = Folder + "/Winter";
        const string DataPath = Folder + "/BrokenOath TerrainData.asset";
        const string ScenePath = Folder + "/BrokenOath.unity";
        const string PrefabPath = Kit + "/Winter Brinks.prefab";
        const string GroundPath = Kit + "/Winter Ground.asset";
        const string MinimapPath = Folder + "/Broken Oath Minimap.png";
        const string BrinksName = "Winter Brinks";

        static readonly PaintedMapKit _kit = new PaintedMapKit(Kit, "tools/maps/broken_oath/winter") { LobbyLight = new Color(0.64f, 0.63f, 0.56f) };
        static readonly string[] Planted = { "Winter Pines", "Winter Slate", "Winter Heath" };
        static readonly string[] Placed = { "Winter Brinks" };

        [MenuItem("Waning Border/Maps/Broken Oath: Dress Terrain (pine and snow)")]
        public static void Run() => Dress();

        [MenuItem("Waning Border/Maps/Broken Oath: Dress Terrain (pine and snow) + Bake Lobby")]
        public static void RunAndBake()
        {
            if (Dress()) BakeLobby();
        }

        [MenuItem("Waning Border/Maps/Broken Oath: Bake Lobby")]
        public static void BakeLobby() => _kit.BakeLobby("Winter", ScenePath, "Broken Oath");

        static bool Dress() => Reported("Winter", "terrain-winter.txt", Dress);

        static bool Dress(StringBuilder report)
        {
            if (!_kit.Open(ScenePath, DataPath, new[] { "grounds.csv", "kit.csv", "trees.csv", "works.csv", "heath.png" }, report, out var terrain, out var data)) return false;
            ImportKit(report);
            var models = new List<string>(Planted);
            models.AddRange(Placed);
            var meshes = _kit.LoadMeshes(models.ToArray(), report, out bool sized, ("kit.csv", 2), ("works.csv", 4));
            if (!sized) return false;
            var ground = _kit.MakeGround(GroundPath, report, Lands, "Deep snow", "Wind drift");
            if (ground == null) return false;
            var mats = MakeMaterials();

            if (!_kit.Layers(data, null, report)) return false;
            if (!_kit.Plant(terrain, data, "trees.csv", meshes, n => n.StartsWith("Pine") ? (mats.Pine, true) : (mats.Slate, n.StartsWith("Boulder")), report)) return false;
            report.AppendLine(_kit.Sow(data, meshes,
                new Sown { plan = "heath.png", mesh = "Heath", kinds = 3, mat = mats.Heath, wide = new Vector2(0.80f, 1.25f), tall = new Vector2(0.70f, 1.15f) }));
            EditorUtility.SetDirty(data);

            var prefab = Build(meshes, mats, report);
            var brinks = Keep(terrain, prefab, BrinksName);
            var look = _kit.BindTerrain(terrain, ground, MinimapPath);
            report.AppendLine($"scene: brinks {(brinks != null ? "placed" : "MISSING")}, ground {(look.ground != null ? "on" : "MISSING")}, paint {(look.groundPaint != null ? "on" : "MISSING")}, " +
                              $"minimap picture {(look.minimap != null ? "on" : "MISSING")}");
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            EditorSceneManager.SaveScene(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            return true;
        }

        static void ImportKit(StringBuilder report)
        {
            int changed = _kit.ImportGround(MinimapPath);
            changed += ImportTexture(_kit.Tex("Pine.png"), i =>
            {
                WholeMap(i, 2);
                i.maxTextureSize = 1024;
                i.alphaIsTransparency = true;
                i.mipMapsPreserveCoverage = true;
                i.alphaTestReferenceValue = 0.45f;
            });
            foreach (var n in Planted) changed += _kit.ImportModel(n, false, true);
            foreach (var n in Placed) changed += _kit.ImportModel(n, false, false);
            report.AppendLine($"kit import settings: {changed} file(s) set");
        }

        // ════════════════════════════════════════════════════════════════
        // THE PAINTED GROUND
        // ════════════════════════════════════════════════════════════════

        /// <summary>First the low moor, second the Highmarch.</summary>
        static void Lands(PaintedGround ground)
        {
            var bounce = new Vector3(0.62f, 0.60f, 0.56f);
            ground.cliff = new Vector2(0.70f, 0.52f);     // snow holds on all but the steepest
            ground.first = new PaintedGround.Land
            {
                slice = _kit.Slice("Deep snow"), tile = 12f, secondTile = 17.5f, turned = 0.8f, bounce = bounce,
                covers = new[]
                {
                    _kit.Cover("Wind drift", 0.60f), _kit.Cover("Heath under snow", 0.40f), _kit.Cover("Trodden snow", 0.42f), _kit.Cover("Frozen earth", 0.34f),
                    _kit.Cover("Needle floor", 0.36f), _kit.Cover("Snow blocks", 0.32f), _kit.Cover("Bare slate", 0.20f, 1.65f, true),
                },
                extra = _kit.Extra("Swept flags", 1f, 0f, 0.24f),
            };
            ground.second = new PaintedGround.Land
            {
                slice = _kit.Slice("Wind drift"), tile = 14f, secondTile = 19f, turned = 0.35f, bounce = bounce,
                covers = new[]
                {
                    _kit.Cover("Deep snow", 0.60f), _kit.Cover("Snow crust", 0.34f), _kit.Cover("Trodden snow", 0.42f), _kit.Cover("Slate scree", 0.34f),
                    _kit.Cover("Needle floor", 0.36f), _kit.Cover("Snow blocks", 0.32f), _kit.Cover("Bare slate", 0.20f, 1.65f, true),
                },
                extra = _kit.Extra("Tarn ice", 1.55f, 0.45f, 0.30f),
            };
        }

        // ════════════════════════════════════════════════════════════════
        // MATERIALS
        // ════════════════════════════════════════════════════════════════

        sealed class Materials { public Material Pine, Slate, Brinks, Heath; }

        static Materials MakeMaterials()
        {
            void Slices(Material m)
            {
                m.SetVector("_Face", _kit.Ground("Slate face"));
                m.SetVector("_Lying", _kit.Ground("Lying snow"));
                m.SetVector("_Rime", new Vector4(_kit.Slice("Deep snow"), 6f, 0f, 0f));
            }
            return new Materials
            {
                Pine = _kit.Mat("Winter Pine", "TWB/Winter/Pine", m => m.SetTexture("_Atlas", _kit.Texture("Pine.png"))),
                Slate = _kit.Mat("Winter Slate", "TWB/Winter/Slate", Slices),
                Brinks = _kit.Mat("Winter Brinks", "TWB/Winter/Slate", m =>
                {
                    Slices(m);
                    m.SetFloat("_Brinks", 1f);
                    m.EnableKeyword("_BRINKS");
                }, m => m.SetVector("_Bounce", new Vector4(0.38f, 0.28f, 0.155f))),
                Heath = _kit.Mat("Winter Heath", "TWB/Citadel/Undergrowth", null, m =>
                {
                    Blade(m, 1f, new Color(0.090f, 0.062f, 0.045f), new Color(0.255f, 0.170f, 0.095f), new Color(0.520f, 0.385f, 0.215f), new Color(0.60f, 0.62f, 0.66f));
                    m.SetFloat("_Sway", 9f);
                    m.SetFloat("_Flutter", 2.4f);
                    m.SetFloat("_Lean", 0.06f);
                    Fit(m, 0.931f, 0.864f, 0.921f, 1.097f, 1.002f, 0.984f);
                }),
            };
        }

        // ════════════════════════════════════════════════════════════════
        // SNOW AND ICE ALONG THE BRINKS
        // ════════════════════════════════════════════════════════════════

        static GameObject Build(Dictionary<string, Mesh> meshes, Materials mats, StringBuilder report)
        {
            var root = new GameObject(BrinksName);
            int pieces = 0; long triangles = 0;
            foreach (var row in _kit.Rows("works.csv"))
            {
                var go = new GameObject(row[0]);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(F(row[1]), F(row[2]), F(row[3]));
                Draw(go, meshes[row[0]], mats.Brinks);
                pieces++;
                triangles += long.Parse(row[10], CultureInfo.InvariantCulture);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            report.AppendLine($"brinks: {pieces} pieces, {triangles:N0} triangles");
            return prefab;
        }
    }
}
