// TerrainVolcanoPass.cs
// DRESSES Trine Hollow v2 (docs/Design/Maps/V2_Maps.md § Trine Hollow v2,
// 2026-12-24): a volcanic hollow. Volcanoes stand in the corners of the map,
// their lava runs to three aqueducts that carry it over the saddles, high
// enough to fight under, and falls into the ruined forges at the edge of the
// basin. Cliffs are basalt columns, the ground young lava below and old ash
// with the first green above.
//
// The design is data, exported from the approved Blender scene:
//   Volcano/ (beside the scene)         the kit: textures and FBX meshes
//   tools/maps/trine_hollow_v2/volcano  the plan: where everything goes
//     relief.r16   the volcanoes, craters and river beds as terrain heights:
//                  one number a height sample, south row first, 0 = leave it
//     blocked.png  the ground the works stand on, one pixel an alpha texel
//     grounds.csv  the painted grounds, slice by slice, and their mean colour
//     kit.csv      the meshes and the box each must fill
//     rocks.csv    every wall, boulder, spine and stone of lava rock
//     pieces.csv   the placed meshes: columns, lava works, the melt
//     steam.csv    the vents
//     *.png        what grows, how many on each square metre
//
// What it does, in order (the tools are PaintedMapKit's, shared with
// TerrainCitadelPass):
//   1. Sets the kit's import settings and makes the ground and its materials.
//   2. RAISES THE VOLCANOES in the terrain itself, so that the camera, the
//      curse and the shadows know them. They stand in the mountains, on ground
//      nobody walks: the pass refuses to save if a height within reach of a
//      walkable cell changes, or if a single cell changes sides.
//   3. The builder's layers become four; the NoWalk slice stays what it was,
//      but for the ground under the aqueducts' piers and the forges.
//   4. Plants the lava rock as terrain trees, sows the first plants.
//   5. Builds "Volcano Works.prefab" from pieces.csv and steam.csv and keeps
//      one in the scene. Nothing in it carries a collider: units are kept off
//      by NoWalk, as everywhere.
//   6. Sets TerrainLook.
//
// Where the works hide a unit from the camera they open up: SeeThroughWorks.cs.
//
// Re-runnable; MapBuilderV2 runs it after every rebuild of the map. Reports to
// Temp/terrain-volcano.txt.

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TheWaningBorder.CameraRig;
using TheWaningBorder.World.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static TheWaningBorder.Core.Maps.EditorTools.PaintedMapKit;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class TerrainVolcanoPass
    {
        const string Folder = "Assets/GameData/Scenes/Maps/Trine Hollow_v2";
        const string Kit = Folder + "/Volcano";
        const string DataPath = Folder + "/TrineHollow_v2 TerrainData.asset";
        const string ScenePath = Folder + "/TrineHollow_v2.unity";
        const string PrefabPath = Kit + "/Volcano Works.prefab";
        const string GroundPath = Kit + "/Volcano Ground.asset";
        const string SteamPath = Kit + "/Steam Puffs.asset";
        const string MinimapPath = Folder + "/Trine Hollow_v2 Minimap.png";
        const string WorksName = "Volcano Works";

        static readonly PaintedMapKit _kit = new PaintedMapKit(Kit, "tools/maps/trine_hollow_v2/volcano");
        static readonly string[] Planted = { "Volcano Rocks", "Volcano Plants" };
        static readonly string[] Placed = { "Basalt Columns South", "Basalt Columns North", "Lava Works", "Lava" };

        [MenuItem("Waning Border/Maps/v2/Trine Hollow v2: Dress Terrain (volcano)")]
        public static void Run() => Dress();

        [MenuItem("Waning Border/Maps/v2/Trine Hollow v2: Dress Terrain (volcano) + Bake Lobby")]
        public static void RunAndBake()
        {
            if (Dress()) BakeLobby();
        }

        [MenuItem("Waning Border/Maps/v2/Trine Hollow v2: Bake Lobby")]
        public static void BakeLobby() => _kit.BakeLobby("Volcano", ScenePath, "Trine Hollow_v2");

        static bool Dress() => Reported("Volcano", "terrain-volcano.txt", Dress);

        static bool Dress(StringBuilder report)
        {
            var needs = new[] { "relief.r16", "blocked.png", "grounds.csv", "kit.csv", "rocks.csv", "pieces.csv", "steam.csv", "ash_grass.png", "rosettes.png", "cushions.png" };
            if (!_kit.Open(ScenePath, DataPath, needs, report, out var terrain, out var data)) return false;
            ImportKit(report);
            var models = new List<string>(Planted);
            models.AddRange(Placed);
            var meshes = _kit.LoadMeshes(models.ToArray(), report, out bool sized, ("kit.csv", 2));
            if (!sized) return false;
            var ground = _kit.MakeGround(GroundPath, report, Lands, "Lava plates", "Ash");
            if (ground == null) return false;
            ground.lavaLight = _kit.Texture("Lava Light.png");
            EditorUtility.SetDirty(ground);
            var mats = MakeMaterials();

            if (!Raise(data, report)) return false;
            var works = _kit.Pixels("blocked.png", out int bw, out int bh);
            if (bw != data.alphamapWidth || bh != data.alphamapHeight) { report.AppendLine($"FAILED: blocked.png is {bw} x {bh}, the map's alphamap {data.alphamapWidth} x {data.alphamapHeight}"); return false; }
            if (!_kit.Layers(data, System.Array.ConvertAll(works, p => p.r > 127), report)) return false;
            if (!_kit.Plant(terrain, data, "rocks.csv", meshes, n => (mats.Rock, n.StartsWith("Lava boulder") || n.StartsWith("Loose stone")), report)) return false;
            report.AppendLine(Sow(data, meshes, mats));
            EditorUtility.SetDirty(data);

            var prefab = Build(meshes, mats, report);
            Bind(terrain, prefab, ground, report);
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            EditorSceneManager.SaveScene(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            return true;
        }

        static void ImportKit(StringBuilder report)
        {
            int changed = _kit.ImportGround(MinimapPath);
            changed += ImportTexture(_kit.Tex("Lava Light.png"), i =>
            {
                WholeMap(i, 1);
                i.sRGBTexture = false;
                i.alphaSource = TextureImporterAlphaSource.None;
            });
            foreach (var n in Planted) changed += _kit.ImportModel(n, false, true);
            foreach (var n in Placed) changed += _kit.ImportModel(n, true, false);
            report.AppendLine($"kit import settings: {changed} file(s) set");
        }

        // ════════════════════════════════════════════════════════════════
        // THE PAINTED GROUND
        // ════════════════════════════════════════════════════════════════

        /// <summary>First the young lava of the basin and the mountains, second the old ash of the terraces.</summary>
        static void Lands(PaintedGround ground)
        {
            var bounce = new Vector3(0.42f, 0.34f, 0.25f);
            ground.cliff = new Vector2(0.70f, 0.52f);     // the flanks of a cone are scree, not cliff
            ground.first = new PaintedGround.Land
            {
                slice = _kit.Slice("Lava plates"), tile = 10.5f, secondTile = 15.5f, turned = 0.9f, bounce = bounce,
                covers = new[]
                {
                    _kit.Cover("Ropy lava", 0.24f), _kit.Cover("Cinder", 0.34f), _kit.Cover("Ash", 0.34f), _kit.Cover("Moss", 0.28f),
                    _kit.Cover("Clinker", 0.26f), _kit.Cover("Column heads", 0.20f), _kit.Cover("Bare cliff", 0.20f, 1f, true),
                },
            };
            ground.second = new PaintedGround.Land
            {
                slice = _kit.Slice("Ash"), tile = 11f, secondTile = 16.5f, turned = 0.6f, bounce = bounce,
                covers = new[]
                {
                    _kit.Cover("Lava plates", 0.22f), _kit.Cover("Cinder", 0.34f), _kit.Cover("First grass", 0.34f), _kit.Cover("Sulphur", 0.36f),
                    _kit.Cover("Clinker", 0.26f), _kit.Cover("Column heads", 0.20f), _kit.Cover("Bare cliff", 0.20f, 1f, true),
                },
            };
        }

        // ════════════════════════════════════════════════════════════════
        // MATERIALS
        // ════════════════════════════════════════════════════════════════

        sealed class Materials { public Material Rock, Basalt, Works, Melt, MeltInWorks, Steam, AshGrass, Rosette, Cushion; }

        static Materials MakeMaterials()
        {
            void Rock(Material m)
            {
                m.SetVector("_Face", _kit.Ground("Lava rock"));
                m.SetVector("_Dust", _kit.Ground("Cinder", "Ash"));
            }
            void Basalt(Material m)
            {
                m.SetVector("_Face", _kit.Ground("Basalt"));
                m.SetVector("_Dust", _kit.Ground("Ash", "Moss"));
                m.SetFloat("_Columns", 1f);
                m.EnableKeyword("_COLUMNS");
            }
            void Melt(Material m)
            {
                m.SetFloat("_Melt", _kit.Slice("Melt"));
                m.SetFloat("_Crust", _kit.Slice("Crust"));
            }
            return new Materials
            {
                Rock = _kit.Mat("Lava Rock", "TWB/Volcano/Rock", Rock),
                Basalt = _kit.Mat("Basalt Columns", "TWB/Volcano/Rock", Basalt, m =>
                {
                    m.SetFloat("_Gain", 0.86f);
                    m.SetFloat("_Side", 0.70f);
                    m.SetVector("_Bounce", new Vector4(0.46f, 0.37f, 0.26f));
                    m.SetVector("_Foot", new Vector4(0.58f, 0.55f, 0.62f));
                    m.SetVector("_Head", new Vector4(1.16f, 1.12f, 1.06f));
                    m.SetVector("_Edge", new Vector4(1.70f, 1.60f, 1.48f));
                    m.SetVector("_Under", new Vector4(0.022f, 0.020f, 0.026f));
                    m.SetVector("_Ledge", new Vector4(0.98f, 0.98f));
                    Fit(m, 0.631f, 0.681f, 0.853f, 0.854f, 0.877f, 1.023f);
                }),
                Works = _kit.Mat("Lava Works", "TWB/Volcano/Works", m =>
                {
                    m.SetVector("_Masonry", _kit.Ground("Ashlar"));
                    m.SetVector("_Ash", _kit.Ground("Ash"));
                }),
                Melt = _kit.Mat("Melt", "TWB/Volcano/Lava", Melt),
                MeltInWorks = _kit.Mat("Melt In The Works", "TWB/Volcano/Lava", m =>
                {
                    Melt(m);
                    m.SetFloat("_Veiled", 1f);
                    m.EnableKeyword("_VEILED");
                }),
                Steam = _kit.Mat("Steam", "TWB/Volcano/Steam", null),
                AshGrass = _kit.Mat("Ash Grass", "TWB/Citadel/Undergrowth", null, m =>
                {
                    Blade(m, 0.72f, new Color(0.060f, 0.066f, 0.034f), new Color(0.190f, 0.190f, 0.088f), new Color(0.360f, 0.360f, 0.175f), new Color(0.46f, 0.42f, 0.22f));
                    m.SetFloat("_Sway", 12f);
                    m.SetFloat("_Flutter", 3f);
                    m.SetFloat("_Lean", 0.05f);
                    Fit(m, 0.850f, 0.919f, 0.960f, 1.015f, 1.039f, 0.993f);
                }),
                Rosette = _kit.Mat("Silver Rosette", "TWB/Citadel/Undergrowth", null, m =>
                {
                    Blade(m, 0.52f, new Color(0.120f, 0.180f, 0.120f), new Color(0.270f, 0.360f, 0.250f), new Color(0.460f, 0.540f, 0.400f), new Color(0.60f, 0.64f, 0.50f));
                    m.SetFloat("_Sway", 0.6f);
                    m.SetFloat("_Flutter", 0.5f);
                    m.SetFloat("_Backlight", 0.25f);
                    Fit(m, 0.665f, 0.846f, 1.023f, 0.761f, 0.854f, 1.017f);
                }),
                Cushion = _kit.Mat("Moss Cushion", "TWB/Citadel/Undergrowth", null, m =>
                {
                    Blade(m, 0.85f, new Color(0.030f, 0.044f, 0.016f), new Color(0.085f, 0.115f, 0.038f), new Color(0.215f, 0.250f, 0.090f), new Color(0.30f, 0.30f, 0.13f));
                    m.SetFloat("_Sway", 0.8f);
                    m.SetFloat("_Flutter", 0.5f);
                    Fit(m, 0.648f, 0.772f, 0.936f, 0.863f, 0.941f, 0.954f);
                }),
            };
        }

        // ════════════════════════════════════════════════════════════════
        // THE VOLCANOES
        // ════════════════════════════════════════════════════════════════

        /// <summary>Set the heights the plan names. The game's walkable cells must be, cell for cell, the ones they were.</summary>
        static bool Raise(TerrainData data, StringBuilder report)
        {
            int res = data.heightmapResolution;
            var bytes = File.ReadAllBytes($"{_kit.Plan}/relief.r16");
            if (bytes.Length != res * res * 2) { report.AppendLine($"FAILED: relief.r16 holds {bytes.Length / 2} heights, the terrain has {res * res}"); return false; }
            var was = data.GetHeights(0, 0, res, res);
            var now = (float[,])was.Clone();
            int raised = 0; float most = 0f;
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    int v = bytes[2 * (y * res + x)] | bytes[2 * (y * res + x) + 1] << 8;
                    if (v == 0) continue;
                    now[y, x] = v / 65535f;
                    raised++;
                    most = Mathf.Max(most, (now[y, x] - was[y, x]) * data.size.y);
                }
            var before = Walkable(data, was, out _);
            Undo.RegisterCompleteObjectUndo(data, "Raise the volcanoes");
            data.SetHeights(0, 0, now);
            var back = data.GetHeights(0, 0, res, res);
            var after = Walkable(data, back, out _);

            // THE CONTRACT: every cell is on the side it was, and under a walkable one no sample has moved.
            int sides = 0, moved = 0, cellsX = before.GetLength(1), cellsY = before.GetLength(0);
            float step = data.size.x / (res - 1);
            for (int y = 0; y < cellsY; y++)
                for (int x = 0; x < cellsX; x++)
                {
                    if (before[y, x] != after[y, x]) sides++;
                    if (!before[y, x]) continue;
                    for (int sy = Mathf.FloorToInt(y / step); sy <= Mathf.CeilToInt((y + 1) / step); sy++)
                        for (int sx = Mathf.FloorToInt(x / step); sx <= Mathf.CeilToInt((x + 1) / step); sx++)
                            if (sy >= 0 && sx >= 0 && sy < res && sx < res && back[sy, sx] != was[sy, sx]) moved++;
                }
            if (sides != 0 || moved != 0)
            {
                data.SetHeights(0, 0, was);
                report.AppendLine($"FAILED: the relief moves {moved} height(s) under walkable ground and changes {sides} cell(s); put back as it was");
                return false;
            }
            int open = 0;
            foreach (bool b in after) if (b) open++;
            report.AppendLine($"relief: {raised} heights set, up to {most:F1} m above what they were; {open} walkable cells before and after, none moved");
            return true;
        }

        /// <summary>The game's rule (PassabilityGrid): a 1 m cell is walkable when no NoWalk is painted on it and the ground
        /// rises less than 45 degrees over it, taken between points 1.5 m away on each side.</summary>
        static bool[,] Walkable(TerrainData data, float[,] heights, out int count)
        {
            int w = Mathf.RoundToInt(data.size.x), h = Mathf.RoundToInt(data.size.z), res = data.heightmapResolution;
            int layer = System.Array.FindIndex(data.terrainLayers, l => l != null && l.name == "NoWalk");
            int aw = data.alphamapWidth, ah = data.alphamapHeight;
            var alpha = data.GetAlphamaps(0, 0, aw, ah);
            float At(float x, float z)
            {
                float fx = Mathf.Clamp(x / w, 0f, 1f) * (res - 1), fz = Mathf.Clamp(z / h, 0f, 1f) * (res - 1);
                int ix = Mathf.Min((int)fx, res - 2), iz = Mathf.Min((int)fz, res - 2);
                float u = fx - ix, v = fz - iz;
                return Mathf.Lerp(Mathf.Lerp(heights[iz, ix], heights[iz, ix + 1], u), Mathf.Lerp(heights[iz + 1, ix], heights[iz + 1, ix + 1], u), v) * data.size.y;
            }
            var open = new bool[h, w];
            count = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float cx = x + 0.5f, cz = y + 0.5f;
                    int ax = Mathf.Clamp((int)(cx / w * aw), 0, aw - 1), ay = Mathf.Clamp((int)(cz / h * ah), 0, ah - 1);
                    if (layer >= 0 && alpha[ay, ax, layer] >= 0.5f) continue;
                    float gx = (At(cx + 1.5f, cz) - At(cx - 1.5f, cz)) / 3f, gz = (At(cx, cz + 1.5f) - At(cx, cz - 1.5f)) / 3f;
                    if (gx * gx + gz * gz > PassabilityGrid.MaxWalkableSlope * PassabilityGrid.MaxWalkableSlope) continue;
                    open[y, x] = true;
                    count++;
                }
            return open;
        }

        // ════════════════════════════════════════════════════════════════
        // WHAT GROWS FIRST
        // ════════════════════════════════════════════════════════════════

        static string Sow(TerrainData data, Dictionary<string, Mesh> meshes, Materials mats) => _kit.Sow(data, meshes,
            new Sown { plan = "ash_grass.png", mesh = "Ash grass",      kinds = 3, mat = mats.AshGrass, wide = new Vector2(0.80f, 1.45f), tall = new Vector2(0.70f, 1.30f) },
            new Sown { plan = "rosettes.png",  mesh = "Silver rosette", kinds = 3, mat = mats.Rosette,  wide = new Vector2(0.70f, 1.25f), tall = new Vector2(0.70f, 1.25f) },
            new Sown { plan = "cushions.png",  mesh = "Moss cushion",   kinds = 3, mat = mats.Cushion,  wide = new Vector2(0.80f, 1.70f), tall = new Vector2(0.75f, 1.45f) });

        // ════════════════════════════════════════════════════════════════
        // COLUMNS, WORKS, LAVA AND STEAM
        // ════════════════════════════════════════════════════════════════

        static GameObject Build(Dictionary<string, Mesh> meshes, Materials mats, StringBuilder report)
        {
            var root = new GameObject(WorksName);
            var groups = new Dictionary<string, Transform>();
            var lines = new List<Transform>();
            var wears = new Dictionary<string, Material> { ["Basalt"] = mats.Basalt, ["Works"] = mats.Works, ["Melt"] = mats.Melt, ["Melt in the works"] = mats.MeltInWorks };
            int pieces = 0; long triangles = 0;
            foreach (var row in _kit.Rows("pieces.csv"))
            {
                // The works are drawn once, for the southern saddle; a group's turn takes them to the others.
                bool turned = row[1].StartsWith("Lava works", System.StringComparison.Ordinal);
                float turn = F(row[6]);
                if (!groups.TryGetValue(row[1], out var group))
                {
                    group = new GameObject(row[1]).transform;
                    group.SetParent(root.transform, false);
                    if (turned) { group.localRotation = Quaternion.Euler(0f, turn, 0f); lines.Add(group); }
                    groups[row[1]] = group;
                }
                var mesh = meshes[row[0]];
                var go = new GameObject(row[0]);
                go.transform.SetParent(group, false);
                go.transform.localPosition = new Vector3(F(row[3]), F(row[4]), F(row[5]));
                var r = Draw(go, mesh, wears[row[2]]);
                if (row[2].StartsWith("Melt", System.StringComparison.Ordinal)) r.shadowCastingMode = ShadowCastingMode.Off;
                pieces++;
                for (int s = 0; s < mesh.subMeshCount; s++) triangles += mesh.GetIndexCount(s) / 3;
            }

            var see = root.AddComponent<SeeThroughWorks>();
            see.lines = lines.ToArray();

            var puffs = Puffs();
            var steam = new GameObject("Steam").transform;
            steam.SetParent(root.transform, false);
            int vents = 0;
            foreach (var row in _kit.Rows("steam.csv"))
            {
                var go = new GameObject($"Vent {++vents}");
                go.transform.SetParent(steam, false);
                go.transform.localPosition = new Vector3(F(row[0]), F(row[1]), F(row[2]));
                go.transform.localScale = Vector3.one * F(row[3]);
                Draw(go, puffs, mats.Steam).shadowCastingMode = ShadowCastingMode.Off;
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            report.AppendLine($"works: {pieces} pieces in {groups.Count} groups, {triangles:N0} triangles, {lines.Count} lines that open up; {vents} vents");
            return prefab;
        }

        /// <summary>The quads of one vent (TWBVolcanoSteam.shader moves them); its box holds them wherever they drift.</summary>
        static Mesh Puffs()
        {
            const int count = 12;
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SteamPath);
            bool made = mesh == null;
            if (made) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "Steam Puffs";
            var at = new Vector3[count * 4];
            var corner = new Vector2[count * 4];
            var own = new Vector2[count * 4];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                for (int k = 0; k < 4; k++)
                {
                    corner[4 * i + k] = new Vector2(k == 1 || k == 2 ? 1f : -1f, k >= 2 ? 1f : -1f);
                    own[4 * i + k] = new Vector2(i / (float)count, Mathf.Repeat(i * 0.382f + 0.13f, 1f));
                }
                new[] { 0, 2, 1, 0, 3, 2 }.CopyTo(triangles, 6 * i);
                for (int t = 6 * i; t < 6 * i + 6; t++) triangles[t] += 4 * i;
            }
            mesh.vertices = at;
            mesh.uv = corner;
            mesh.uv2 = own;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(new Vector3(1.5f, 2.5f, 1f), new Vector3(10f, 8f, 8f));
            if (made) AssetDatabase.CreateAsset(mesh, SteamPath);
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // ════════════════════════════════════════════════════════════════
        // THE SCENE
        // ════════════════════════════════════════════════════════════════

        static void Bind(Terrain terrain, GameObject prefab, PaintedGround ground, StringBuilder report)
        {
            var works = Keep(terrain, prefab, WorksName);
            var look = _kit.BindTerrain(terrain, ground, MinimapPath);
            terrain.heightmapPixelError = 3f;             // the river beds are narrow
            EditorUtility.SetDirty(terrain);
            report.AppendLine($"scene: works {(works != null ? "placed" : "MISSING")}, ground {(look.ground != null ? "on" : "MISSING")}, lava light {(ground.lavaLight != null ? "on" : "MISSING")}, " +
                              $"paint {(look.groundPaint != null ? "on" : "MISSING")}, minimap picture {(look.minimap != null ? "on" : "MISSING")}");
        }
    }
}
