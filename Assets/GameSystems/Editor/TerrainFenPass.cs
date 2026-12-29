// TerrainFenPass.cs
// DRESSES Moatwatch (docs/Design/Maps/Moatwatch.md § The look, 2026-12-27):
// green water-meadows. Four quiet garths behind painted moats with reeds, lilies
// and willows; between them buttercup meadow round the shell of an old keep,
// with a mossy watchtower on every outcrop that looks at a ford.
//
// The design is data, made by tools/maps/painted (its README says how):
//   Fen/ (beside the scene)   the kit: textures and FBX meshes
//   tools/maps/moatwatch/fen   the plan: where everything goes
//     grounds.csv, kit.csv   the grounds and the meshes, and how each must arrive
//     trees.csv              every tree, shrub and rock: kind, place, turn, size
//     works.csv              what was built here: piece, place, turn in degrees
//     *.png                  undergrowth: how many of a kind on each cell
//
// It works as TerrainCitadelPass does, with the same tools (PaintedMapKit) and
// the same shaders: a painted ground in place of the terrain layers, trees and
// rocks as terrain trees, undergrowth as terrain details, one prefab of ruins,
// painted water, the painted minimap. A material's numbers are written ONCE,
// when it is made; after that they are tuned by hand and a re-run leaves them
// alone. So with Fen Ground.asset.
//
// WALKABILITY IS NOT TOUCHED: the NoWalk slice is never changed, and the pass
// refuses to save if a single texel of it would. What was built stands on
// ground nobody could walk on before; nothing carries a collider.
//
// Re-runnable; MapBuilderMoatwatch runs it after every rebuild. Reports to
// Temp/terrain-fen.txt.

using System.Text;
using TheWaningBorder.World.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TheWaningBorder.Core.Maps.EditorTools.PaintedMapKit;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class TerrainFenPass
    {
        const string Folder = "Assets/GameData/Scenes/Maps/Moatwatch";
        const string Kit = Folder + "/Fen";
        const string DataPath = Folder + "/Moatwatch TerrainData.asset";
        const string ScenePath = Folder + "/Moatwatch.unity";
        const string PrefabPath = Kit + "/Fen Works.prefab";
        const string GroundPath = Kit + "/Fen Ground.asset";
        const string MinimapPath = Folder + "/Moatwatch Minimap.png";
        const string WorksName = "Fen Works";

        static readonly PaintedMapKit _kit = new PaintedMapKit(Kit, "tools/maps/moatwatch/fen");
        static readonly string[] Planted = { "Fen Rocks", "Fen Trees", "Fen Undergrowth" };

        [MenuItem("Waning Border/Maps/Moatwatch: Dress Terrain (water meadows)")]
        public static void Run() => Dress();

        [MenuItem("Waning Border/Maps/Moatwatch: Dress Terrain (water meadows) + Bake Lobby")]
        public static void RunAndBake()
        {
            if (Dress()) BakeLobby();
        }

        [MenuItem("Waning Border/Maps/Moatwatch: Bake Lobby")]
        public static void BakeLobby() => _kit.BakeLobby("Fen", ScenePath, "Moatwatch");

        static bool Dress() => Reported("Fen", "terrain-fen.txt", Dress);

        static bool Dress(StringBuilder report)
        {
            if (!_kit.Open(ScenePath, DataPath, new[] { "grounds.csv", "kit.csv", "trees.csv", "works.csv" }, report, out var terrain, out var data)) return false;
            ImportKit(report);
            var meshes = _kit.LoadMeshes(new[] { Planted[0], Planted[1], Planted[2], WorksName }, report, out bool sized, ("kit.csv", 2));
            if (!sized) return false;
            var ground = _kit.MakeGround(GroundPath, report, Lands, "Water meadow", "Garth turf");
            if (ground == null) return false;
            var mats = MakeMaterials();

            if (!_kit.Layers(data, null, report)) return false;
            if (!_kit.Plant(terrain, data, "trees.csv", meshes, n => Wears(n, mats), report)) return false;
            report.AppendLine(_kit.Sow(data, meshes,
                new Sown { plan = "meadow_grass.png", mesh = "Meadow grass", kinds = 3, mat = mats.Grass, wide = new Vector2(0.90f, 1.55f), tall = new Vector2(0.62f, 1.15f) },
                new Sown { plan = "reed.png", mesh = "Reed", kinds = 2, mat = mats.Reed, wide = new Vector2(0.80f, 1.40f), tall = new Vector2(0.80f, 1.40f) },
                new Sown { plan = "fern.png", mesh = "Fern", kinds = 3, mat = mats.Fern, wide = new Vector2(0.75f, 1.40f), tall = new Vector2(0.75f, 1.40f) },
                new Sown { plan = "buttercup.png", mesh = "Buttercup", kinds = 3, mat = mats.Buttercup, wide = new Vector2(0.95f, 1.55f), tall = new Vector2(0.80f, 1.35f) },
                new Sown { plan = "daisy.png", mesh = "Daisy", kinds = 2, mat = mats.Daisy, wide = new Vector2(0.95f, 1.50f), tall = new Vector2(0.80f, 1.35f) },
                new Sown { plan = "pebbles.png", mesh = "Pebbles", kinds = 3, mat = mats.Pebble, wide = new Vector2(0.70f, 1.40f), tall = new Vector2(0.70f, 1.20f) }));
            EditorUtility.SetDirty(data);

            // The prefab keeps its identity, so the copy in the scene follows it.
            var works = Keep(terrain, _kit.Works(WorksName, PrefabPath, "works.csv", meshes, mats.Stone, report), WorksName);
            var look = _kit.BindTerrain(terrain, ground, MinimapPath);
            bool water = BindWater(mats.Water, mats.Rock);
            report.AppendLine($"scene: works {(works != null ? "placed" : "MISSING")}, ground {(look.ground != null ? "on" : "MISSING")}, paint {(look.groundPaint != null ? "on" : "MISSING")}, " +
                              $"minimap picture {(look.minimap != null ? "on" : "MISSING")}, water {(water ? "painted" : "NO WATER PLANE")}");
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            EditorSceneManager.SaveScene(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            return true;
        }

        static void ImportKit(StringBuilder report)
        {
            int changed = _kit.ImportGround(MinimapPath);
            changed += ImportTexture(_kit.Tex("Water Paint.png"), i => WholeMap(i, 4));
            changed += ImportTexture(_kit.Tex("Leaves.png"), i =>
            {
                WholeMap(i, 2);
                i.maxTextureSize = 1024;
                i.alphaIsTransparency = true;
                i.mipMapsPreserveCoverage = true;
                i.alphaTestReferenceValue = 0.45f;
            });
            foreach (var n in Planted) changed += _kit.ImportModel(n, false, true);
            changed += _kit.ImportModel(WorksName, true, false);      // a face of the masonry is one flat quad
            report.AppendLine($"kit import settings: {changed} file(s) set");
        }

        // ════════════════════════════════════════════════════════════════
        // THE PAINTED GROUND
        // ════════════════════════════════════════════════════════════════

        /// <summary>First the expanse, second what lies inside the moats.</summary>
        static void Lands(PaintedGround ground)
        {
            PaintedGround.Cover[] Covers(PaintedGround.Cover a, PaintedGround.Cover b) => new[]
            {
                a, b, _kit.Cover("Loam", 0.42f), _kit.Cover("Mud", 0.36f), _kit.Cover("Old flags", 0.26f), _kit.Cover("Moat bed", 0.30f), _kit.Cover("Rock face", 0.18f, 0.84f, true),
            };
            ground.first = new PaintedGround.Land
            {
                slice = _kit.Slice("Water meadow"), tile = 10f, secondTile = 15.2f, turned = 0.9f, bounce = new Vector3(0.70f, 0.80f, 0.50f),
                covers = Covers(_kit.Cover("Buttercups", 0.44f), _kit.Cover("Sedge", 0.42f)),
            };
            ground.second = new PaintedGround.Land
            {
                slice = _kit.Slice("Garth turf"), tile = 9.5f, secondTile = 14.3f, turned = 0.38f, bounce = new Vector3(0.66f, 0.78f, 0.52f),
                covers = Covers(_kit.Cover("Moss", 0.38f), _kit.Cover("Willow litter", 0.36f)),
            };
        }

        // ════════════════════════════════════════════════════════════════
        // MATERIALS
        // ════════════════════════════════════════════════════════════════

        sealed class Materials { public Material Rock, Pebble, Willow, Alder, Shrub, Grass, Reed, Fern, Buttercup, Daisy, Stone, Water; }

        /// <summary>What a kind of tree or rock wears, and whether its foot is on the ground it stands over.</summary>
        static (Material mat, bool stands) Wears(string n, Materials mats) =>
            n.StartsWith("Willow") ? (mats.Willow, true) : n.StartsWith("Alder") ? (mats.Alder, true) :
            n.StartsWith("Shrub") ? (mats.Shrub, true) : (mats.Rock, n.StartsWith("Boulder"));

        static Materials MakeMaterials()
        {
            var leaves = _kit.Texture("Leaves.png");
            void Atlas(Material m) => m.SetTexture("_Atlas", leaves);
            void Grounds(Material m, params (string property, Vector4 value)[] all) { foreach (var (p, v) in all) m.SetVector(p, v); }
            void Leafy(Material m)
            {
                Atlas(m);
                m.SetFloat("_Leaves", 1f);
                m.EnableKeyword("_LEAVES");
            }
            // Broad leaves: the conifers' last step to the game's light would take the red and the yellow out of them.
            void Broad(Material m, Vector4 tint, float sway, float flutter)
            {
                m.SetVector("_LeafTint", tint);
                m.SetFloat("_Backlight", 0.30f);
                m.SetFloat("_Sway", sway);
                m.SetFloat("_Flutter", flutter);
                Fit(m, 0.773f, 0.675f, 0.905f, 0.961f, 0.874f, 0.917f);
            }
            void Grass(Material m, float sway, float flutter, float lean)
            {
                m.SetFloat("_Sway", sway);
                m.SetFloat("_Flutter", flutter);
                m.SetFloat("_Lean", lean);
            }

            return new Materials
            {
                Rock = _kit.Mat("Fen Rock", "TWB/Citadel/Rock", m => Grounds(m,
                    ("_FaceForest", _kit.Ground("Rock face")), ("_FaceDry", _kit.Ground("Rock face")),
                    ("_TopForest", _kit.Ground("Moss", "Garth turf")), ("_TopDry", _kit.Ground("Moss", "Water meadow")), ("_Snow", _kit.Ground("Moss"))),
                    m => { m.SetVector("_CoverDry", new Vector4(0.20f, 0.70f)); m.SetColor("_Tint", new Color(0.90f, 1f, 1.05f)); }),
                // Nothing grows on a loose stone: with the turf's dark green on it, it looked like glass.
                Pebble = _kit.Mat("Fen Pebble", "TWB/Citadel/Rock", m => Grounds(m,
                    ("_FaceForest", _kit.Ground("Rock face")), ("_FaceDry", _kit.Ground("Rock face")),
                    ("_TopForest", _kit.Ground("Moss", "Garth turf")), ("_TopDry", _kit.Ground("Moss", "Water meadow")), ("_Snow", _kit.Ground("Moss"))),
                    m => { m.SetVector("_CoverDry", new Vector4(-1.2f, -1.2f)); m.SetVector("_CoverForest", new Vector4(-1.2f, -1.2f)); m.SetColor("_Tint", new Color(0.87f, 0.92f, 1.03f)); }),
                Stone = _kit.Mat("Fen Stone", "TWB/Citadel/Stone", m => Grounds(m,
                    ("_Masonry", _kit.Ground("Masonry")), ("_Paving", _kit.Ground("Old flags")), ("_Rubble", _kit.Ground("Rubble")), ("_Dust", _kit.Ground("Moss")))),
                Willow = _kit.Mat("Willow", "TWB/Citadel/Foliage", Atlas, m => Broad(m, new Vector4(0.44f, 0.60f, 0.68f), 2.4f, 1.2f)),
                Alder = _kit.Mat("Alder", "TWB/Citadel/Foliage", Atlas, m => Broad(m, new Vector4(0.70f, 0.76f, 0.72f), 1.5f, 0.9f)),
                Shrub = _kit.Mat("Shrub", "TWB/Citadel/Foliage", Atlas, m => Broad(m, new Vector4(0.70f, 0.76f, 0.72f), 2.2f, 0.9f)),
                Fern = _kit.Mat("Fern", "TWB/Citadel/Undergrowth", Leafy, m =>
                {
                    m.SetVector("_LeafTint", new Vector4(0.92f, 0.98f, 0.86f));
                    m.SetFloat("_Sway", 4f);
                    m.SetFloat("_Flutter", 1.6f);
                    Fit(m, 0.773f, 0.675f, 0.905f, 0.961f, 0.874f, 0.917f);
                }),
                Grass = _kit.Mat("Meadow Grass", "TWB/Citadel/Undergrowth", Atlas, m =>
                {
                    Blade(m, 1.5f, new Color(0.040f, 0.075f, 0.028f), new Color(0.115f, 0.215f, 0.070f), new Color(0.270f, 0.400f, 0.130f), new Color(0.42f, 0.44f, 0.16f));
                    Grass(m, 9f, 2.5f, 0.05f);
                }),
                Buttercup = _kit.Mat("Buttercup", "TWB/Citadel/Undergrowth", Atlas, m =>
                {
                    Blade(m, 1.5f, new Color(0.040f, 0.075f, 0.028f), new Color(0.115f, 0.215f, 0.070f), new Color(0.270f, 0.400f, 0.130f), new Color(0.44f, 0.30f, 0.035f));
                    Grass(m, 9f, 2.5f, 0.05f);
                }),
                Daisy = _kit.Mat("Daisy", "TWB/Citadel/Undergrowth", Atlas, m =>
                {
                    Blade(m, 1.5f, new Color(0.034f, 0.066f, 0.030f), new Color(0.085f, 0.165f, 0.070f), new Color(0.170f, 0.290f, 0.110f), new Color(0.50f, 0.50f, 0.46f));
                    Grass(m, 6f, 2.0f, 0.03f);
                }),
                Reed = _kit.Mat("Reed", "TWB/Citadel/Undergrowth", Atlas, m =>
                {
                    Blade(m, 1.5f, new Color(0.030f, 0.060f, 0.034f), new Color(0.095f, 0.150f, 0.060f), new Color(0.250f, 0.270f, 0.110f), new Color(0.26f, 0.15f, 0.075f));
                    Grass(m, 9f, 2.6f, 0.12f);
                    Fit(m, 0.789f, 0.961f, 1.006f, 0.957f, 1.075f, 0.999f);
                }),
                Water = _kit.Mat("Fen Moat", "TWB/Savannah/Water", m => { m.SetTexture("_Paint", _kit.Texture("Water Paint.png")); m.SetTexture("_Flow", _kit.Texture("Water Flow.png")); }, m =>
                {
                    m.SetVector("_MapRect", new Vector4(-256f, -256f, 512f, 512f));
                    m.SetFloat("_Drift", 0.2f);
                    WaterIs(m, 1, 1.1f);
                }),
            };
        }
    }
}
