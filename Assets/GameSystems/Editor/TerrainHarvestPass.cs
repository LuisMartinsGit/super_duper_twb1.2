// TerrainHarvestPass.cs
// DRESSES Highfold (docs/Design/Maps/Highfold.md § The look, 2026-12-27):
// autumn in the highlands. Harvested fields and copses in gold round the seats
// in the open; grey crags with larch and fir round the seats in the valleys,
// and snow on the summits alone.
//
// The design is data, made by tools/maps/painted (its README says how):
//   Harvest/ (beside the scene)   the kit: textures and FBX meshes
//   tools/maps/highfold/harvest   the plan: where everything goes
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
// alone. So with Harvest Ground.asset.
//
// WALKABILITY IS NOT TOUCHED: the NoWalk slice is never changed, and the pass
// refuses to save if a single texel of it would. What was built stands on
// ground nobody could walk on before; nothing carries a collider.
//
// Re-runnable; MapBuilderHighfold runs it after every rebuild. Reports to
// Temp/terrain-harvest.txt.

using System.Text;
using TheWaningBorder.World.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static TheWaningBorder.Core.Maps.EditorTools.PaintedMapKit;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class TerrainHarvestPass
    {
        const string Folder = "Assets/GameData/Scenes/Maps/Highfold";
        const string Kit = Folder + "/Harvest";
        const string DataPath = Folder + "/Highfold TerrainData.asset";
        const string ScenePath = Folder + "/Highfold.unity";
        const string PrefabPath = Kit + "/Harvest Works.prefab";
        const string GroundPath = Kit + "/Harvest Ground.asset";
        const string MinimapPath = Folder + "/Highfold Minimap.png";
        const string WorksName = "Harvest Works";

        static readonly PaintedMapKit _kit = new PaintedMapKit(Kit, "tools/maps/highfold/harvest");
        static readonly string[] Planted = { "Harvest Rocks", "Harvest Trees", "Harvest Undergrowth" };

        [MenuItem("Waning Border/Maps/Highfold: Dress Terrain (autumn highlands)")]
        public static void Run() => Dress();

        [MenuItem("Waning Border/Maps/Highfold: Dress Terrain (autumn highlands) + Bake Lobby")]
        public static void RunAndBake()
        {
            if (Dress()) BakeLobby();
        }

        [MenuItem("Waning Border/Maps/Highfold: Bake Lobby")]
        public static void BakeLobby() => _kit.BakeLobby("Harvest", ScenePath, "Highfold");

        static bool Dress() => Reported("Harvest", "terrain-harvest.txt", Dress);

        static bool Dress(StringBuilder report)
        {
            if (!_kit.Open(ScenePath, DataPath, new[] { "grounds.csv", "kit.csv", "trees.csv", "works.csv" }, report, out var terrain, out var data)) return false;
            ImportKit(report);
            var meshes = _kit.LoadMeshes(new[] { Planted[0], Planted[1], Planted[2], WorksName }, report, out bool sized, ("kit.csv", 2));
            if (!sized) return false;
            var ground = _kit.MakeGround(GroundPath, report, Lands, "Autumn turf", "Alp turf");
            if (ground == null) return false;
            var mats = MakeMaterials();

            if (!_kit.Layers(data, null, report)) return false;
            if (!_kit.Plant(terrain, data, "trees.csv", meshes, n => Wears(n, mats), report)) return false;
            report.AppendLine(_kit.Sow(data, meshes,
                new Sown { plan = "golden_grass.png", mesh = "Golden grass", kinds = 3, mat = mats.Grass, wide = new Vector2(0.90f, 1.55f), tall = new Vector2(0.60f, 1.12f) },
                new Sown { plan = "bilberry.png", mesh = "Bilberry", kinds = 3, mat = mats.Bilberry, wide = new Vector2(0.70f, 1.25f), tall = new Vector2(0.70f, 1.25f) }));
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

        /// <summary>First the fields, second the massifs.</summary>
        static void Lands(PaintedGround ground)
        {
            ground.first = new PaintedGround.Land
            {
                slice = _kit.Slice("Autumn turf"), tile = 10f, secondTile = 15.2f, turned = 0.9f, bounce = new Vector3(0.92f, 0.78f, 0.52f),
                covers = new[]
                {
                    _kit.Cover("Stubble", 0.42f), _kit.Cover("Late meadow", 0.44f), _kit.Cover("Fallen leaves", 0.34f), _kit.Cover("Loam", 0.42f),
                    _kit.Cover("Old flags", 0.26f), _kit.Cover("Pond bed", 0.30f), _kit.Cover("Crag face", 0.18f, 1.15f, true),
                },
            };
            ground.second = new PaintedGround.Land
            {
                slice = _kit.Slice("Alp turf"), tile = 9f, secondTile = 13.6f, turned = 0.38f, bounce = new Vector3(0.80f, 0.76f, 0.64f),
                covers = new[]
                {
                    _kit.Cover("Larch litter", 0.34f), _kit.Cover("Bilberry", 0.36f), _kit.Cover("Trodden earth", 0.42f), _kit.Cover("Crag", 0.26f, 1f, true, "Crag face", 0.42f),
                    _kit.Cover("Snow", 0.34f), _kit.Cover("Scree", 0.32f), _kit.Cover("Crag face", 0.18f, 1.15f, true),
                },
            };
        }

        // ════════════════════════════════════════════════════════════════
        // MATERIALS
        // ════════════════════════════════════════════════════════════════

        sealed class Materials { public Material Rock, Fir, Larch, Maple, Shrub, Grass, Bilberry, Stone, Water; }

        /// <summary>What a kind of tree or rock wears, and whether its foot is on the ground it stands over.</summary>
        static (Material mat, bool stands) Wears(string n, Materials mats) =>
            n.StartsWith("Fir") ? (mats.Fir, true) : n.StartsWith("Larch") ? (mats.Larch, true) : n.StartsWith("Maple") ? (mats.Maple, true) :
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
                Rock = _kit.Mat("Harvest Rock", "TWB/Citadel/Rock", m => Grounds(m,
                    ("_FaceForest", _kit.Ground("Crag face")), ("_FaceDry", _kit.Ground("Crag face")),
                    ("_TopForest", _kit.Ground("Alp turf", "Larch litter")), ("_TopDry", _kit.Ground("Autumn turf", "Stubble")), ("_Snow", _kit.Ground("Snow")))),
                Stone = _kit.Mat("Harvest Stone", "TWB/Citadel/Stone", m => Grounds(m,
                    ("_Masonry", _kit.Ground("Masonry")), ("_Paving", _kit.Ground("Old flags")), ("_Rubble", _kit.Ground("Scree")), ("_Dust", _kit.Ground("Alp turf")))),
                Fir = _kit.Mat("Fir", "TWB/Citadel/Foliage", Atlas),
                Larch = _kit.Mat("Larch", "TWB/Citadel/Foliage", Atlas, m => Broad(m, new Vector4(0.92f, 0.94f, 1.15f), 1.6f, 0.5f)),
                Maple = _kit.Mat("Maple", "TWB/Citadel/Foliage", Atlas, m => Broad(m, new Vector4(0.80f, 0.90f, 1.00f), 1.5f, 0.9f)),
                Shrub = _kit.Mat("Shrub", "TWB/Citadel/Foliage", Atlas, m => { Broad(m, new Vector4(1.05f, 1.10f, 1.0f), 2.2f, 0.9f); m.SetFloat("_SnowShare", 0f); }),
                Bilberry = _kit.Mat("Bilberry", "TWB/Citadel/Undergrowth", Leafy, m =>
                {
                    m.SetVector("_LeafTint", new Vector4(0.26f, 0.40f, 0.55f));
                    m.SetFloat("_Backlight", 0.30f);
                    m.SetFloat("_Sway", 1.6f);
                    m.SetFloat("_Flutter", 0.8f);
                    Fit(m, 0.773f, 0.675f, 0.905f, 0.961f, 0.874f, 0.917f);
                }),
                Grass = _kit.Mat("Golden Grass", "TWB/Citadel/Undergrowth", Atlas, m =>
                {
                    Blade(m, 1.5f, new Color(0.150f, 0.115f, 0.045f), new Color(0.400f, 0.310f, 0.120f), new Color(0.660f, 0.530f, 0.250f), new Color(0.72f, 0.57f, 0.29f));
                    Grass(m, 13f, 3f, 0.10f);
                    Fit(m, 0.834f, 0.801f, 0.786f, 1.023f, 0.962f, 0.902f);
                }),
                Water = _kit.Mat("Harvest Pond", "TWB/Savannah/Water", m => { m.SetTexture("_Paint", _kit.Texture("Water Paint.png")); m.SetTexture("_Flow", _kit.Texture("Water Flow.png")); }, m =>
                {
                    m.SetVector("_MapRect", new Vector4(-56f, -56f, 112f, 112f));
                    m.SetFloat("_Drift", 0.2f);
                    WaterIs(m, 0, 1.6f);
                }),
            };
        }
    }
}
