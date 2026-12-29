// TerrainCitadelPass.cs
// DRESSES Fiendstone Pass (docs/Design/Maps/Fiendstone_Pass.md § The look,
// 2026-12-24): a dark green forest under snowy heights on the north bank; on
// the south bank dry land under the ruins of a monumental citadel, with a
// broken gate on every ramp.
//
// The design is data, exported from the approved Blender scene:
//   Citadel/ (beside the scene)         the kit: textures and FBX meshes
//   tools/maps/fiendstone_pass/citadel  the plan: where everything goes
//     grounds.csv   the painted grounds, slice by slice, and their mean colour
//                   (an import check: which way round the sheet was cut)
//     kit.csv       the meshes and the size each must arrive with (likewise)
//     trees.csv     every tree, shrub and rock: kind, place, turn, size
//     ruins.csv     the pieces of the ruins and where they stand
//     *.png         undergrowth: how many of a kind on each square metre
//
// What it does, in order (the tools are PaintedMapKit's, shared with
// TerrainVolcanoPass):
//   1. Sets the kit's import settings and makes its materials. A material's
//      numbers are written ONCE, when it is made; after that they are tuned
//      by hand and a re-run leaves them alone. So with Citadel Ground.asset.
//   2. THE GROUND IS PAINTED AS A WHOLE (PaintedGround.cs): sixteen grounds
//      and two masks, drawn by the terrain shader in place of the layers. The
//      layers stay for what the game reads and shrink to four, which is one
//      pass over the terrain instead of two: Dirt (the roads wear it), Grass,
//      Rock and NoWalk.
//   3. Plants trees, shrubs AND ROCKS as terrain trees, so that the curse's
//      crystal closes over them (CurseSkin.cs). Each prefab has a LODGroup:
//      without one the terrain neither turns nor sizes what it plants.
//   4. Sows the undergrowth as terrain details.
//   5. Builds "Citadel Ruins.prefab" from ruins.csv and keeps one in the scene.
//   6. Sets TerrainLook (ground, paint, the minimap picture), the mask that
//      parts the undergrowth, and the river's painted material.
//
// WALKABILITY IS NOT TOUCHED: the NoWalk slice is never changed, and the pass
// refuses to save if a single texel of it would. The ruins stand on hills and
// in forest cells nobody could walk on before; nothing carries a collider.
//
// Re-runnable; MapBuilderFiendstonePass runs it after every rebuild. Reports to
// Temp/terrain-citadel.txt.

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
    public static class TerrainCitadelPass
    {
        const string Folder = "Assets/GameData/Scenes/Maps/Fiendstone Pass";
        const string Kit = Folder + "/Citadel";
        const string DataPath = Folder + "/FiendstonePass TerrainData.asset";
        const string ScenePath = Folder + "/FiendstonePass.unity";
        const string PrefabPath = Kit + "/Citadel Ruins.prefab";
        const string GroundPath = Kit + "/Citadel Ground.asset";
        const string MinimapPath = Folder + "/Fiendstone Pass Minimap.png";
        const string RuinsName = "Citadel Ruins";

        static readonly PaintedMapKit _kit = new PaintedMapKit(Kit, "tools/maps/fiendstone_pass/citadel");
        static readonly string[] Models = { "Citadel Rocks", "Citadel Trees", "Citadel Undergrowth", "Ruins Walls", "Ruins Citadel", "Ruins City", "Ruins Passes" };

        [MenuItem("Waning Border/Maps/Fiendstone Pass: Dress Terrain (forest and citadel)")]
        public static void Run() => Dress();

        [MenuItem("Waning Border/Maps/Fiendstone Pass: Dress Terrain (forest and citadel) + Bake Lobby")]
        public static void RunAndBake()
        {
            if (Dress()) BakeLobby();
        }

        // The citadel's walls are swept for the picture: from above, dust on dusty ground is all one would see.
        [MenuItem("Waning Border/Maps/Fiendstone Pass: Bake Lobby")]
        public static void BakeLobby() => _kit.BakeLobby("Citadel", ScenePath, "Fiendstone Pass", ("Citadel Stone", "_Ledges", 0f));

        static bool Dress() => Reported("Citadel", "terrain-citadel.txt", Dress);

        static bool Dress(StringBuilder report)
        {
            if (!_kit.Open(ScenePath, DataPath, new[] { "grounds.csv", "kit.csv", "trees.csv", "ruins.csv" }, report, out var terrain, out var data)) return false;
            ImportKit(report);
            var meshes = _kit.LoadMeshes(Models, report, out bool sized, ("kit.csv", 2), ("ruins.csv", 5));
            if (!sized) return false;
            var ground = _kit.MakeGround(GroundPath, report, Lands, "Dry earth", "Moss");
            if (ground == null) return false;
            var mats = MakeMaterials();

            if (!_kit.Layers(data, null, report)) return false;
            if (!_kit.Plant(terrain, data, "trees.csv", meshes, n => Planted(n, mats), report)) return false;
            report.AppendLine(Sow(data, meshes, mats));
            EditorUtility.SetDirty(data);

            var prefab = BuildRuins(meshes, mats, report);
            BindScene(terrain, prefab, ground, mats, report);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            EditorSceneManager.SaveScene(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            return true;
        }

        static void ImportKit(StringBuilder report)
        {
            int changed = _kit.ImportGround(MinimapPath);
            changed += ImportTexture(_kit.Tex("River Paint.png"), i => WholeMap(i, 4));
            changed += ImportTexture(_kit.Tex("Leaves.png"), i =>
            {
                WholeMap(i, 2);
                i.maxTextureSize = 1024;
                i.alphaIsTransparency = true;
                i.mipMapsPreserveCoverage = true;
                i.alphaTestReferenceValue = 0.45f;
            });
            foreach (var n in Models)
            {
                // A face of the ruins is one flat quad with corners of its own.
                bool ruins = n.StartsWith("Ruins", System.StringComparison.Ordinal);
                changed += _kit.ImportModel(n, ruins, !ruins);
            }
            report.AppendLine($"kit import settings: {changed} file(s) set");
        }

        // ════════════════════════════════════════════════════════════════
        // THE PAINTED GROUND
        // ════════════════════════════════════════════════════════════════

        static void Lands(PaintedGround ground)
        {
            ground.first = new PaintedGround.Land
            {
                slice = _kit.Slice("Dry earth"), tile = 11f, secondTile = 16.5f, turned = 0.9f, bounce = new Vector3(1.0f, 0.74f, 0.50f),
                covers = new[]
                {
                    _kit.Cover("Dry grass", 0.30f), _kit.Cover("Dust", 0.50f), _kit.Cover("Rubble", 0.24f), _kit.Cover("Paving", 0.26f),
                    _kit.Cover("Dry rock", 0.25f, 1f, true, "Dry rock face", 0.45f), _kit.Cover("Riverbed", 0.30f), _kit.Cover("Dry rock face", 0.18f, 0.57f, true),
                },
            };
            ground.second = new PaintedGround.Land
            {
                slice = _kit.Slice("Moss"), tile = 9f, secondTile = 13.6f, turned = 0.38f, bounce = new Vector3(0.85f, 0.78f, 0.62f),
                covers = new[]
                {
                    _kit.Cover("Needle litter", 0.34f), _kit.Cover("Undergrowth", 0.30f), _kit.Cover("Forest dirt", 0.40f), _kit.Cover("Forest rock", 0.25f, 1f, true, "Forest rock face", 0.42f),
                    _kit.Cover("Snow", 0.34f), _kit.Cover("Riverbed", 0.30f), _kit.Cover("Forest rock face", 0.18f, 0.545f, true),
                },
            };
        }

        // ════════════════════════════════════════════════════════════════
        // MATERIALS
        // ════════════════════════════════════════════════════════════════

        sealed class Materials { public Material Rock, Conifer, Shrub, Fern, Bilberry, ForestGrass, DryGrass, Reed, Stone, River; }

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

            return new Materials
            {
                Rock = _kit.Mat("Citadel Rock", "TWB/Citadel/Rock", m => Grounds(m,
                    ("_FaceForest", _kit.Ground("Forest rock face")), ("_FaceDry", _kit.Ground("Dry rock face")),
                    ("_TopForest", _kit.Ground("Moss", "Needle litter")), ("_TopDry", _kit.Ground("Dust", "Dry earth")), ("_Snow", _kit.Ground("Snow")))),
                Stone = _kit.Mat("Citadel Stone", "TWB/Citadel/Stone", m => Grounds(m,
                    ("_Masonry", _kit.Ground("Masonry")), ("_Paving", _kit.Ground("Paving")), ("_Rubble", _kit.Ground("Rubble")), ("_Dust", _kit.Ground("Dust")))),
                Conifer = _kit.Mat("Conifer", "TWB/Citadel/Foliage", Atlas),
                Shrub = _kit.Mat("Dry Shrub", "TWB/Citadel/Foliage", Atlas, m =>
                {
                    m.SetVector("_LeafTint", new Vector4(1.42f, 1.06f, 0.78f));
                    m.SetFloat("_Backlight", 0.30f);
                    m.SetFloat("_Sway", 2.2f);
                    m.SetFloat("_Flutter", 0.9f);
                    m.SetFloat("_SnowShare", 0f);
                    Fit(m, 0.773f, 0.675f, 0.905f, 0.961f, 0.874f, 0.917f);
                }),
                Fern = _kit.Mat("Fern", "TWB/Citadel/Undergrowth", Leafy, m =>
                {
                    m.SetVector("_LeafTint", new Vector4(0.92f, 0.98f, 0.86f));
                    m.SetFloat("_Sway", 4f);
                    m.SetFloat("_Flutter", 1.6f);
                    Fit(m, 0.455f, 0.645f, 0.80f, 0.775f, 0.902f, 0.907f);
                }),
                Bilberry = _kit.Mat("Bilberry", "TWB/Citadel/Undergrowth", Leafy, m =>
                {
                    m.SetVector("_LeafTint", new Vector4(0.27f, 0.74f, 0.74f));
                    m.SetFloat("_Backlight", 0.30f);
                    m.SetFloat("_Sway", 1.6f);
                    m.SetFloat("_Flutter", 0.8f);
                    Fit(m, 0.42f, 0.60f, 0.72f, 0.748f, 0.873f, 0.904f);
                }),
                ForestGrass = _kit.Mat("Forest Grass", "TWB/Citadel/Undergrowth", Atlas, m =>
                    Blade(m, 1.5f, new Color(0.012f, 0.040f, 0.026f), new Color(0.040f, 0.120f, 0.052f), new Color(0.120f, 0.225f, 0.085f), new Color(0.20f, 0.24f, 0.10f))),
                DryGrass = _kit.Mat("Dry Grass", "TWB/Citadel/Undergrowth", Atlas, m =>
                {
                    Blade(m, 1.6f, new Color(0.200f, 0.140f, 0.075f), new Color(0.480f, 0.365f, 0.190f), new Color(0.760f, 0.630f, 0.390f), new Color(0.80f, 0.66f, 0.42f));
                    m.SetFloat("_Sway", 13f);
                    m.SetFloat("_Flutter", 3f);
                    m.SetFloat("_Lean", 0.10f);
                    Fit(m, 0.834f, 0.801f, 0.786f, 1.023f, 0.962f, 0.902f);
                }),
                Reed = _kit.Mat("Reed", "TWB/Citadel/Undergrowth", Atlas, m =>
                {
                    Blade(m, 1.5f, new Color(0.030f, 0.060f, 0.034f), new Color(0.095f, 0.150f, 0.060f), new Color(0.250f, 0.270f, 0.110f), new Color(0.26f, 0.15f, 0.075f));
                    m.SetFloat("_Sway", 9f);
                    m.SetFloat("_Flutter", 2.6f);
                    m.SetFloat("_Lean", 0.12f);
                    Fit(m, 0.789f, 0.961f, 1.006f, 0.957f, 1.075f, 0.999f);
                }),
                River = _kit.Mat("Citadel River", "TWB/Savannah/Water", m => { m.SetTexture("_Paint", _kit.Texture("River Paint.png")); m.SetTexture("_Flow", _kit.Texture("Water Flow.png")); }, m =>
                {
                    m.SetVector("_MapRect", new Vector4(-512f, -112f, 1024f, 224f));
                    m.SetFloat("_Drift", 0.2f);
                    WaterIs(m, 1, 1.4f);
                }),
            };
        }

        // ════════════════════════════════════════════════════════════════
        // TREES, SHRUBS, ROCKS AND UNDERGROWTH
        // ════════════════════════════════════════════════════════════════

        /// <summary>What a kind of tree or rock wears, and whether its foot is on the ground it stands over.</summary>
        static (Material mat, bool stands) Planted(string n, Materials mats)
        {
            var mat = n.StartsWith("Conifer") ? mats.Conifer : n.StartsWith("Dry shrub") ? mats.Shrub : mats.Rock;
            return (mat, mat != mats.Rock || n.StartsWith("Boulder"));
        }

        static string Sow(TerrainData data, Dictionary<string, Mesh> meshes, Materials mats) => _kit.Sow(data, meshes,
            new Sown { plan = "ferns.png",        mesh = "Fern",         kinds = 3, mat = mats.Fern,        wide = new Vector2(0.75f, 1.40f), tall = new Vector2(0.75f, 1.40f) },
            new Sown { plan = "bilberries.png",   mesh = "Bilberry",     kinds = 3, mat = mats.Bilberry,    wide = new Vector2(0.70f, 1.25f), tall = new Vector2(0.70f, 1.25f) },
            new Sown { plan = "forest_grass.png", mesh = "Forest grass", kinds = 3, mat = mats.ForestGrass, wide = new Vector2(0.70f, 1.26f), tall = new Vector2(0.60f, 1.10f) },
            new Sown { plan = "dry_grass.png",    mesh = "Dry grass",    kinds = 3, mat = mats.DryGrass,    wide = new Vector2(0.65f, 1.21f), tall = new Vector2(0.55f, 1.10f) },
            new Sown { plan = "reeds.png",        mesh = "Reed",         kinds = 2, mat = mats.Reed,        wide = new Vector2(0.80f, 1.40f), tall = new Vector2(0.80f, 1.40f) });

        // ════════════════════════════════════════════════════════════════
        // THE RUINS
        // ════════════════════════════════════════════════════════════════

        static GameObject BuildRuins(Dictionary<string, Mesh> meshes, Materials mats, StringBuilder report)
        {
            var root = new GameObject(RuinsName);
            var works = new Dictionary<string, Transform>();
            int pieces = 0; long triangles = 0;
            foreach (var row in _kit.Rows("ruins.csv"))
            {
                if (!works.TryGetValue(row[1], out var work))
                {
                    work = new GameObject(row[1]).transform;
                    work.SetParent(root.transform, false);
                    works[row[1]] = work;
                }
                var go = new GameObject(row[0]);
                go.transform.SetParent(work, false);
                go.transform.localPosition = new Vector3(F(row[2]), F(row[3]), F(row[4]));
                Draw(go, meshes[row[0]], mats.Stone);
                pieces++;
                triangles += long.Parse(row[11], CultureInfo.InvariantCulture);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            report.AppendLine($"ruins: {works.Count} works in {pieces} pieces, {triangles:N0} triangles");
            return prefab;
        }

        // ════════════════════════════════════════════════════════════════
        // THE SCENE
        // ════════════════════════════════════════════════════════════════

        static void BindScene(Terrain terrain, GameObject prefab, PaintedGround ground, Materials mats, StringBuilder report)
        {
            var ruins = Keep(terrain, prefab, RuinsName);
            var look = _kit.BindTerrain(terrain, ground, MinimapPath);

            var water = Object.FindFirstObjectByType<WaterPlane>();
            var wr = water != null ? water.GetComponent<MeshRenderer>() : null;
            if (wr != null)
            {
                wr.sharedMaterial = mats.River;
                EditorUtility.SetDirty(wr);
                if (!Mathf.Approximately(mats.Rock.GetFloat("_WaterLevel"), water.waterLevel)) { mats.Rock.SetFloat("_WaterLevel", water.waterLevel); EditorUtility.SetDirty(mats.Rock); }
            }
            report.AppendLine($"scene: ruins {(ruins != null ? "placed" : "MISSING")}, ground {(look.ground != null ? "on" : "MISSING")}, paint {(look.groundPaint != null ? "on" : "MISSING")}, " +
                              $"minimap picture {(look.minimap != null ? "on" : "MISSING")}, water {(wr != null ? "painted" : "NO WATER PLANE")}");
        }
    }
}
