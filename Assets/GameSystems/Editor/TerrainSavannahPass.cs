// TerrainSavannahPass.cs
// DRESSES Yiel Lymwerra as a savannah (docs/Design/Maps/Yiel_Lymwerra.md
// § The look, 2026-12-23): cracked earth and tall swaying grass, sandstone
// cliffs and buttes, ROCK OUTCROPS AND THICK SHRUBS where the layout says
// "forest", a painted sea.
//
// The design is data, exported from the approved Blender scene:
//   Savannah/ (beside the scene)       the kit: textures and FBX meshes
//   tools/maps/yiel_lymwerra/savannah  the plan: where everything goes
//     weights_a/b.png  the ground layers' weights, 512 x 512, north up
//     grass.png        clumps per detail cell (red: tall grass, green: tufts)
//     props.csv        every rock and shrub: mesh, place, turn, scale
//     kit.csv          the size each mesh must arrive with (an import check)
//
// What it does, in order:
//   1. Sets the kit's import settings and makes its materials. A material's
//      numbers are written ONCE, when it is made; after that they are tuned
//      by hand and a re-run leaves them alone.
//   2. Puts the painted textures on the layers the builder paints (Grass =
//      cracked earth, Meadow = sand, Rock and NoWalk = sandstone, Dirt) and
//      adds two: Scrub = straw ground under the grass, Hardpan = stone plates.
//   3. Repaints the weights BETWEEN the walkable layers.
//   4. Clears the trees; rebuilds the terrain details as tall grass.
//   5. Builds "Savannah Props.prefab" from props.csv and keeps one in the scene.
//   6. Sets TerrainLook (the map-wide paint, the minimap picture), the tall
//      grass's building mask and the water's material on the scene.
//
// WALKABILITY IS NOT TOUCHED: the NoWalk slice is never written, and the pass
// refuses to save if a single texel of it would change. The outcrops stand on
// the cells the trees stood on; props carry no colliders.
//
// Re-runnable; MapBuilderYielLymwerra runs it after every rebuild. Reports to
// Temp/terrain-savannah.txt.

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class TerrainSavannahPass
    {
        const string Folder = "Assets/GameData/Scenes/Maps/Yiel Lymwerra";
        const string Kit = Folder + "/Savannah";
        const string DataPath = Folder + "/YielLymwerra TerrainData.asset";
        const string ScenePath = Folder + "/YielLymwerra.unity";
        const string PrefabPath = Kit + "/Savannah Props.prefab";
        const string MinimapPath = Folder + "/Yiel Lymwerra Minimap.png";
        const string Plan = "tools/maps/yiel_lymwerra/savannah";
        const string PropsName = "Savannah Props";

        // Layers of earlier looks that fold back into the builder's five.
        static readonly string[] FoldToGrass = { "Hardpan", "Scrub", "Undergrowth", "Wild Grass" };
        static readonly string[] FoldToSand = { "Seabed" };

        [MenuItem("Waning Border/Maps/Yiel Lymwerra: Dress Terrain (savannah)")]
        public static void Run() => Dress();

        [MenuItem("Waning Border/Maps/Yiel Lymwerra: Dress Terrain (savannah) + Bake Lobby")]
        public static void RunAndBake()
        {
            if (!Dress()) return;
            MapGenKit.BakeLobbyAssets("Yiel Lymwerra");
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        static bool Dress()
        {
            var report = new StringBuilder();
            bool ok = false;
            try { ok = Dress(report); }
            catch (System.Exception e) { report.AppendLine("FAILED: " + e); }
            report.AppendLine(ok ? "DONE" : "NOTHING SAVED PAST THE FAILURE ABOVE");
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/terrain-savannah.txt", report.ToString());
            if (ok) Debug.Log("[Savannah] " + report); else Debug.LogError("[Savannah] " + report);
            return ok;
        }

        static bool Dress(StringBuilder report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { report.AppendLine("FAILED: play mode"); return false; }
            foreach (var need in new[] { "weights_a.png", "weights_b.png", "grass.png", "props.csv", "kit.csv" })
                if (!File.Exists($"{Plan}/{need}")) { report.AppendLine($"FAILED: {Plan}/{need} is missing"); return false; }
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(DataPath);
            if (data == null) { report.AppendLine("FAILED: no TerrainData at " + DataPath); return false; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { report.AppendLine("FAILED: another scene has unsaved changes"); return false; }
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            var terrain = Object.FindFirstObjectByType<Terrain>();
            if (terrain == null) { report.AppendLine("FAILED: no Terrain in " + ScenePath); return false; }

            // ── 1. The kit ──────────────────────────────────────────────
            ImportKit(report);
            var meshes = LoadMeshes(report, out bool sized);
            if (!sized) return false;
            var mats = MakeMaterials();

            // ── 2 + 3. The ground ───────────────────────────────────────
            if (!PaintGround(data, terrain.transform.position, report)) return false;

            // ── 4. Trees out, tall grass in ─────────────────────────────
            int trees = data.treeInstanceCount;
            data.treeInstances = new TreeInstance[0];
            data.treePrototypes = new TreePrototype[0];
            report.AppendLine($"trees cleared: {trees}");
            report.AppendLine(GrowGrass(data, meshes, mats));
            EditorUtility.SetDirty(data);

            // ── 5. Rocks and shrubs ─────────────────────────────────────
            var prefab = BuildProps(terrain, meshes, mats, report);
            if (prefab == null) return false;

            // ── 6. The scene ────────────────────────────────────────────
            BindScene(terrain, prefab, mats, report);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return true;
        }

        // ════════════════════════════════════════════════════════════════
        // THE KIT
        // ════════════════════════════════════════════════════════════════

        static string Tex(string name) => $"{Kit}/Textures/{name}.png";

        static void ImportKit(StringBuilder report)
        {
            int changed = 0;
            foreach (var n in new[] { "Earth", "Sand", "Sandstone", "Dirt", "Straw", "Plates" })
            {
                changed += ImportTexture(Tex(n), i => { i.alphaSource = TextureImporterAlphaSource.None; Tiled(i); });
                changed += ImportTexture(Tex(n + " Normal"), i => { i.textureType = TextureImporterType.NormalMap; Tiled(i); });
            }
            changed += ImportTexture(Tex("Rock Face"), i => { i.alphaSource = TextureImporterAlphaSource.None; Tiled(i); });
            changed += ImportTexture(Tex("Ground Paint"), i => WholeMap(i, 4));
            changed += ImportTexture(Tex("Water Paint"), i => WholeMap(i, 4));
            changed += ImportTexture(Tex("Shrub Leaves"), i =>
            {
                WholeMap(i, 2);
                i.maxTextureSize = 1024;
                i.alphaIsTransparency = true;
                i.mipMapsPreserveCoverage = true;
                i.alphaTestReferenceValue = 0.45f;
            });
            // The minimap reads this one on the CPU (MinimapPanelBinder), so it stays exact and readable.
            changed += ImportTexture(MinimapPath, i =>
            {
                i.isReadable = true;
                i.mipmapEnabled = false;
                i.npotScale = TextureImporterNPOTScale.None;
                i.wrapMode = TextureWrapMode.Clamp;
                i.textureCompression = TextureImporterCompression.Uncompressed;
            });
            foreach (var n in new[] { "Savannah Rocks", "Savannah Shrubs", "Savannah Grass" }) changed += ImportModel($"{Kit}/{n}.fbx");
            report.AppendLine($"kit import settings: {changed} file(s) set");
        }

        static void Tiled(TextureImporter i)
        {
            i.wrapMode = TextureWrapMode.Repeat;
            i.filterMode = FilterMode.Trilinear;
            i.anisoLevel = 8;
            i.maxTextureSize = 2048;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        static void WholeMap(TextureImporter i, int aniso)
        {
            i.alphaSource = TextureImporterAlphaSource.FromInput;
            i.wrapMode = TextureWrapMode.Clamp;
            i.filterMode = FilterMode.Trilinear;
            i.anisoLevel = aniso;
            i.maxTextureSize = 4096;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        static int ImportTexture(string path, System.Action<TextureImporter> set)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("not imported as a texture", path);
            return Reimport(importer, () => set(importer));
        }

        static int ImportModel(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new FileNotFoundException("not imported as a model", path);
            return Reimport(importer, () =>
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                importer.importBlendShapes = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.isReadable = path.EndsWith("Grass.fbx", System.StringComparison.Ordinal);   // terrain details may read theirs
            });
        }

        /// <summary>Apply settings and re-import only when one of them changed.</summary>
        static int Reimport(AssetImporter importer, System.Action set)
        {
            string before = EditorJsonUtility.ToJson(importer);
            set();
            if (EditorJsonUtility.ToJson(importer) == before) return 0;
            importer.SaveAndReimport();
            return 1;
        }

        static Dictionary<string, Mesh> LoadMeshes(StringBuilder report, out bool ok)
        {
            var meshes = new Dictionary<string, Mesh>();
            foreach (var n in new[] { "Savannah Rocks", "Savannah Shrubs", "Savannah Grass" })
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{Kit}/{n}.fbx"))
                    if (o is Mesh m) meshes[m.name] = m;

            // The placements only fit if the meshes arrive at the size and turn
            // they were exported with. An importer setting (axis conversion,
            // scale) that changes either is caught here, not in the game.
            int wrong = 0, missing = 0, n0 = 0;
            foreach (var row in Rows("kit.csv"))
            {
                n0++;
                if (!meshes.TryGetValue(row[0], out var mesh)) { missing++; report.AppendLine("  mesh missing: " + row[0]); continue; }
                var min = new Vector3(F(row[1]), F(row[2]), F(row[3]));
                var max = new Vector3(F(row[4]), F(row[5]), F(row[6]));
                float off = Mathf.Max((mesh.bounds.min - min).magnitude, (mesh.bounds.max - max).magnitude);
                if (off > 0.02f) { wrong++; report.AppendLine($"  {row[0]}: arrives {mesh.bounds.min} .. {mesh.bounds.max}, wants {min} .. {max}"); }
            }
            ok = wrong == 0 && missing == 0;
            report.AppendLine((ok ? "" : "FAILED: ") + $"kit meshes: {n0} checked, {wrong} of the wrong size or turn, {missing} missing");
            return meshes;
        }

        sealed class Materials { public Material Bare, Rock, Grassy, Shrub, Grass, Water; }

        static Materials MakeMaterials()
        {
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex(n));
            Material Stone(string name, float moss) => Mat(name, "TWB/Savannah/Rock", m =>
            {
                m.SetTexture("_FaceTex", T("Rock Face"));
                m.SetTexture("_TopGrass", T("Straw"));
                m.SetTexture("_TopEarth", T("Earth"));
            }, m => m.SetFloat("_Moss", moss));

            MapAssetFolders.Ensure(Kit + "/Materials");
            return new Materials
            {
                Bare = Stone("Sandstone Bare", 0.12f),
                Rock = Stone("Sandstone", 0.35f),
                Grassy = Stone("Sandstone Grassy", 0.60f),
                Shrub = Mat("Shrub", "TWB/Savannah/Shrub", m => m.SetTexture("_Atlas", T("Shrub Leaves"))),
                Grass = Mat("Tall Grass", "TWB/Savannah/Tall Grass", null),
                Water = Mat("Savannah Water", "TWB/Savannah/Water", m => { m.SetTexture("_Paint", T("Water Paint")); m.SetTexture("_Flow", T("Water Flow")); }, m => PaintedMapKit.WaterIs(m, 2, 0.65f)),
            };
        }

        /// <summary>A kit material: references always, numbers only when it is made.</summary>
        static Material Mat(string name, string shader, System.Action<Material> references, System.Action<Material> numbers = null)
        {
            string path = $"{Kit}/Materials/{name}.mat";
            var s = Shader.Find(shader);
            if (s == null) throw new System.InvalidOperationException("no shader " + shader);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(s);
                AssetDatabase.CreateAsset(mat, path);
                numbers?.Invoke(mat);
            }
            if (mat.shader != s) mat.shader = s;
            mat.enableInstancing = true;
            references?.Invoke(mat);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ════════════════════════════════════════════════════════════════
        // THE GROUND
        // ════════════════════════════════════════════════════════════════

        static TerrainLayer Layer(string name, string texture, float tile, Vector3 origin)
        {
            string path = $"{Folder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }
            layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex(texture));
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex(texture + " Normal"));
            layer.maskMapTexture = null;
            layer.tileSize = new Vector2(tile, tile);
            // Tiles count from the middle of the map, as they were painted: the
            // ground paint's edges run round the stones and tufts of the layers.
            layer.tileOffset = new Vector2(origin.x, origin.z);
            layer.diffuseRemapMin = Vector4.zero;
            layer.diffuseRemapMax = Vector4.one;      // tints are in the textures
            MapGenKit.ApplyMatteSurface(layer);
            // These textures are BC7, which always reports an alpha channel: read as
            // gloss it would make the whole ground glitter. The layer's own 0 counts.
            layer.smoothnessSource = TerrainLayerSmoothnessSource.Constant;
            layer.normalScale = 0.8f;                 // painted relief: these do not shimmer
            EditorUtility.SetDirty(layer);
            return layer;
        }

        static bool PaintGround(TerrainData data, Vector3 origin, StringBuilder report)
        {
            Layer("Grass", "Earth", 9f, origin);
            Layer("Meadow", "Sand", 9.5f, origin);
            Layer("Rock", "Sandstone", 26f, origin);
            Layer("Dirt", "Dirt", 7.4f, origin);
            Layer("NoWalk", "Sandstone", 26f, origin);
            var straw = Layer("Scrub", "Straw", 8f, origin);
            var plates = Layer("Hardpan", "Plates", 9.4f, origin);

            var old = data.terrainLayers;
            int oldCount = data.alphamapLayers;
            int aw = data.alphamapWidth, ah = data.alphamapHeight;
            var src = data.GetAlphamaps(0, 0, aw, ah);

            // The builder's five stay where they are; layers of an earlier look
            // go (their weight is repainted below anyway).
            var layers = new List<TerrainLayer>();
            var from = new List<int>();
            for (int l = 0; l < oldCount; l++)
            {
                if (old[l] == null) continue;
                if (System.Array.IndexOf(FoldToGrass, old[l].name) >= 0 || System.Array.IndexOf(FoldToSand, old[l].name) >= 0) continue;
                layers.Add(old[l]); from.Add(l);
            }
            int Find(string n) => layers.FindIndex(x => x.name == n);
            int iEarth = Find("Grass"), iSand = Find("Meadow"), iRock = Find("Rock"), iDirt = Find("Dirt"), iNoWalk = Find("NoWalk");
            if (iEarth < 0 || iSand < 0 || iRock < 0 || iDirt < 0 || iNoWalk < 0)
            {
                report.AppendLine($"FAILED: the builder's layers are not all there (Grass {iEarth}, Meadow {iSand}, Rock {iRock}, Dirt {iDirt}, NoWalk {iNoWalk})");
                return false;
            }
            int iStraw = layers.Count, iPlates = layers.Count + 1;
            layers.Add(straw); layers.Add(plates);

            var a = Pixels("weights_a.png", out int pw, out int ph);
            var b = Pixels("weights_b.png", out int qw, out int qh);
            if (pw != aw || ph != ah || qw != aw || qh != ah)
            {
                report.AppendLine($"FAILED: the weights are {pw} x {ph}, the alphamap is {aw} x {ah}");
                return false;
            }

            var map = new float[ah, aw, layers.Count];
            int srcNoWalk = from[iNoWalk];
            for (int y = 0; y < ah; y++)
                for (int x = 0; x < aw; x++)
                {
                    float wall = src[y, x, srcNoWalk];
                    map[y, x, iNoWalk] = wall;
                    var p = a[y * aw + x]; var q = b[y * aw + x];
                    float sum = p.r + p.g + p.b + p.a + q.r + q.g;
                    if (sum <= 0f) { map[y, x, iEarth] = 1f - wall; continue; }
                    float k = (1f - wall) / sum;
                    map[y, x, iEarth] = p.r * k;
                    map[y, x, iSand] = p.g * k;
                    map[y, x, iRock] = p.b * k;
                    map[y, x, iDirt] = p.a * k;
                    map[y, x, iStraw] = q.r * k;
                    map[y, x, iPlates] = q.g * k;
                }

            // THE CONTRACT: the NoWalk slice is exactly what it was.
            int differs = 0, blocked = 0;
            for (int y = 0; y < ah; y++)
                for (int x = 0; x < aw; x++)
                {
                    if (map[y, x, iNoWalk] != src[y, x, srcNoWalk]) differs++;
                    if (src[y, x, srcNoWalk] >= 0.5f) blocked++;
                }
            if (differs != 0) { report.AppendLine($"FAILED: {differs} NoWalk texels would change; nothing saved"); return false; }

            Undo.RegisterCompleteObjectUndo(data, "Dress terrain (savannah)");
            data.terrainLayers = layers.ToArray();
            data.SetAlphamaps(0, 0, map);

            // Read back what the game will load.
            var back = data.GetAlphamaps(0, 0, aw, ah);
            int moved = 0, blockedAfter = 0;
            var share = new double[layers.Count];
            for (int y = 0; y < ah; y++)
                for (int x = 0; x < aw; x++)
                {
                    if (back[y, x, iNoWalk] != src[y, x, srcNoWalk]) moved++;
                    if (back[y, x, iNoWalk] >= 0.5f) blockedAfter++;
                    for (int l = 0; l < layers.Count; l++) share[l] += back[y, x, l];
                }
            report.AppendLine($"ground: {aw} x {ah}, {layers.Count} layers; NoWalk texels blocked before {blocked}, after {blockedAfter}, values changed {moved}");
            for (int l = 0; l < layers.Count; l++)
                report.AppendLine($"  {layers[l].name,-10} {share[l] / (aw * (double)ah) * 100.0:F1} %");
            return moved == 0;
        }

        // ════════════════════════════════════════════════════════════════
        // TALL GRASS (terrain details)
        // ════════════════════════════════════════════════════════════════

        const int GrassKinds = 6;

        static string GrowGrass(TerrainData data, Dictionary<string, Mesh> meshes, Materials mats)
        {
            MapAssetFolders.Ensure(Kit + "/Grass");
            var plan = Pixels("grass.png", out int gw, out int gh);

            // Sway is the shader's: these are instanced meshes, not Unity's waving grass.
            var protos = new DetailPrototype[GrassKinds + 1];
            for (int k = 0; k < GrassKinds; k++) protos[k] = Clump(k + 1, 1.02f, 1.34f, 0.80f, 1.22f);
            protos[GrassKinds] = Clump(3, 0.55f, 0.90f, 0.42f, 0.72f);       // short tufts on the open earth

            DetailPrototype Clump(int kind, float w0, float w1, float h0, float h1)
            {
                string mesh = "Tall_Grass_" + kind, path = $"{Kit}/Grass/{mesh}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null || prefab.GetComponent<MeshFilter>().sharedMesh != meshes[mesh] || prefab.GetComponent<MeshRenderer>().sharedMaterial != mats.Grass)
                {
                    var go = new GameObject(mesh);
                    go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh];
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = mats.Grass;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
                    Object.DestroyImmediate(go);
                }
                return new DetailPrototype
                {
                    usePrototypeMesh = true,
                    prototype = prefab,
                    renderMode = DetailRenderMode.VertexLit,
                    useInstancing = true,
                    minWidth = w0, maxWidth = w1, minHeight = h0, maxHeight = h1,
                    noiseSpread = 0.4f,
                    noiseSeed = 7 * kind,
                    healthyColor = Color.white, dryColor = Color.white,
                    density = 1f,
                    positionJitter = 1f,
                    alignToGround = 0f,
                    useDensityScaling = true,
                };
            }

            data.SetDetailResolution(gw, 32);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.detailPrototypes = protos;
            var layers = new int[protos.Length][,];
            for (int l = 0; l < layers.Length; l++) layers[l] = new int[gh, gw];
            int tall = 0, tufts = 0;
            uint rng = 0x7E11u;
            for (int y = 0; y < gh; y++)
                for (int x = 0; x < gw; x++)
                {
                    var p = plan[y * gw + x];
                    int n = Mathf.RoundToInt(p.r / 40f), t = Mathf.RoundToInt(p.g / 40f);
                    for (int i = 0; i < n; i++)
                    {
                        rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                        layers[(int)(rng % GrassKinds)][y, x]++;
                        tall++;
                    }
                    layers[GrassKinds][y, x] = t;
                    tufts += t;
                }
            for (int l = 0; l < layers.Length; l++) data.SetDetailLayer(0, 0, l, layers[l]);
            string bad = "";
            for (int l = 0; l < protos.Length; l++)
                if (!protos[l].Validate(out string why)) bad += $" [{l}] {why}";
            return $"tall grass: {tall} clumps in {GrassKinds} shapes, {tufts} tufts, on a {gw} x {gh} grid" + (bad.Length > 0 ? "; PROTOTYPE PROBLEMS:" + bad : "");
        }

        // ════════════════════════════════════════════════════════════════
        // ROCKS AND SHRUBS
        // ════════════════════════════════════════════════════════════════

        static GameObject BuildProps(Terrain terrain, Dictionary<string, Mesh> meshes, Materials mats, StringBuilder report)
        {
            var root = new GameObject(PropsName);
            var groups = new Dictionary<string, Transform>();
            var counts = new SortedDictionary<string, int>();
            int n = 0, drifted = 0; float worst = 0f;
            float baseY = terrain.transform.position.y;
            foreach (var row in Rows("props.csv"))
            {
                string group = row[0], mesh = row[1];
                var at = new Vector3(F(row[2]), F(row[3]), F(row[4]));
                float ground = F(row[10]), moss = F(row[9]);
                float off = Mathf.Abs(terrain.SampleHeight(at) + baseY - ground);
                if (off > 0.35f) drifted++;
                worst = Mathf.Max(worst, off);

                if (!groups.TryGetValue(group, out var parent))
                {
                    parent = new GameObject(group).transform;
                    parent.SetParent(root.transform, false);
                    groups[group] = parent;
                }
                var go = new GameObject(mesh);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = at;
                go.transform.localRotation = Quaternion.Euler(0f, F(row[5]), 0f);
                go.transform.localScale = new Vector3(F(row[6]), F(row[7]), F(row[8]));
                go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh];
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = group == "Shrubs" ? mats.Shrub : moss <= 0.2f ? mats.Bare : moss <= 0.45f ? mats.Rock : mats.Grassy;
                r.shadowCastingMode = group == "Stones" ? ShadowCastingMode.Off : ShadowCastingMode.On;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                counts[group] = counts.TryGetValue(group, out int c) ? c + 1 : 1;
                n++;
            }
            if (drifted > n / 50)
            {
                Object.DestroyImmediate(root);
                report.AppendLine($"FAILED: {drifted} of {n} props no longer meet the ground (worst {worst:F2} m) - the layout has changed since the savannah was placed");
                return null;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            var parts = new List<string>();
            foreach (var kv in counts) parts.Add($"{kv.Key} {kv.Value}");
            report.AppendLine($"props: {n} ({string.Join(", ", parts)}); {drifted} off the ground by more than 0.35 m, worst {worst:F2} m");
            return prefab;
        }

        // ════════════════════════════════════════════════════════════════
        // THE SCENE
        // ════════════════════════════════════════════════════════════════

        static void BindScene(Terrain terrain, GameObject prefab, Materials mats, StringBuilder report)
        {
            GameObject props = null;
            foreach (var go in terrain.gameObject.scene.GetRootGameObjects())
                if (go.name == PropsName) { props = go; break; }
            if (props == null)
            {
                props = (GameObject)PrefabUtility.InstantiatePrefab(prefab, terrain.gameObject.scene);
                props.name = PropsName;
            }

            var look = terrain.GetComponent<TheWaningBorder.World.Terrain.TerrainLook>();
            if (look == null) look = terrain.gameObject.AddComponent<TheWaningBorder.World.Terrain.TerrainLook>();
            // No anti-tiling and no drift here: the paint breaks the tiles up, and
            // its edges only fit the layers where the tiles really are.
            look.antiTile = 0f;
            look.antiTileCells = 0.45f;
            look.macroVariation = 0f;
            look.macroCells = new Vector2(terrain.terrainData.size.x / 30f, terrain.terrainData.size.z / 30f);
            look.cliffProjection = true;
            look.groundPaint = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex("Ground Paint"));
            look.minimap = AssetDatabase.LoadAssetAtPath<Texture2D>(MinimapPath);
            look.Apply();
            EditorUtility.SetDirty(look);
            if (terrain.GetComponent<TheWaningBorder.World.Terrain.TallGrassMask>() == null)
                terrain.gameObject.AddComponent<TheWaningBorder.World.Terrain.TallGrassMask>();

            // The far "base map" is baked without the paint, so it must never show.
            terrain.basemapDistance = 1000f;
            terrain.detailObjectDistance = 150f;
            terrain.detailObjectDensity = 1f;
            EditorUtility.SetDirty(terrain);

            var water = Object.FindFirstObjectByType<TheWaningBorder.World.Terrain.WaterPlane>();
            var wr = water != null ? water.GetComponent<MeshRenderer>() : null;
            if (wr != null)
            {
                wr.sharedMaterial = mats.Water;
                EditorUtility.SetDirty(wr);
                foreach (var m in new[] { mats.Bare, mats.Rock, mats.Grassy })
                    if (!Mathf.Approximately(m.GetFloat("_WaterLevel"), water.waterLevel)) { m.SetFloat("_WaterLevel", water.waterLevel); EditorUtility.SetDirty(m); }
            }
            report.AppendLine($"scene: props {(props != null ? "placed" : "MISSING")}, paint {(look.groundPaint != null ? "on" : "MISSING")}, " +
                              $"minimap picture {(look.minimap != null ? "on" : "MISSING")}, water {(wr != null ? "painted" : "NO WATER PLANE")}");
        }

        // ════════════════════════════════════════════════════════════════
        // READING THE PLAN
        // ════════════════════════════════════════════════════════════════

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        static IEnumerable<string[]> Rows(string file)
        {
            var lines = File.ReadAllLines($"{Plan}/{file}");
            for (int i = 1; i < lines.Length; i++)
                if (lines[i].Length > 0) yield return lines[i].Split(',');
        }

        /// <summary>A plan image's pixels, first row = south (the images are north up).</summary>
        static Color32[] Pixels(string file, out int w, out int h)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                if (!t.LoadImage(File.ReadAllBytes($"{Plan}/{file}"))) throw new IOException("not an image: " + file);
                w = t.width; h = t.height;
                return t.GetPixels32();
            }
            finally { Object.DestroyImmediate(t); }
        }
    }
}
