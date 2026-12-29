// PaintedMapKit.cs
// EDITOR-ONLY: what the dressing passes of the painted maps share. Such a map
// is designed in Blender and arrives as data: a KIT beside the scene (textures
// and FBX meshes) and a PLAN under tools/maps (CSV lists and images that say
// where everything goes). A pass (TerrainCitadelPass for Fiendstone Pass,
// TerrainVolcanoPass for Forgefall, TerrainWinterPass for Broken Oath,
// TerrainHarvestPass for Highfold, TerrainFenPass for Moatwatch)
// names its files and materials and tells the kit what to do with them:
//
//   import      the kit's textures and meshes, their settings set once
//   grounds     the sheet of painted grounds as a texture array (PaintedGround)
//   materials   a material's numbers are written ONCE, when it is made; after
//               that they are tuned by hand and a re-run leaves them alone
//   layers      the terrain's own four, which the game reads and nobody sees
//   trees       and rocks, planted as terrain trees: the curse's crystal closes
//               over those (CurseSkin.cs). Each prefab has a LODGroup: without
//               one the terrain neither turns nor sizes what it plants. A mesh
//               named "<kind> far" (and "<kind> farthest") stands for it from afar
//   details     the undergrowth
//   lobby       pictures taken under a match's own sun
//
// Everything is checked against the plan on the way in: meshes must arrive at
// the size and turn they were exported with, the grounds with the colours the
// plan names, trees on the ground they were placed on.

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TheWaningBorder.World;
using TheWaningBorder.World.Terrain;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    internal sealed class PaintedMapKit
    {
        public const int Sheet = 4;                       // the grounds come as a sheet of 4 x 4
        public const float TreeDistance = 260f;

        /// <summary>The folder of the kit, and of the plan.</summary>
        public readonly string Kit, Plan;

        /// <summary>How much of a match's light falls on the lobby's pictures (linear). A map of snow is too bright for the
        /// lines drawn over it, and too blue: these pictures are not graded.</summary>
        public Color LobbyLight = Color.white;

        public PaintedMapKit(string kit, string plan) { Kit = kit; Plan = plan; }

        // ════════════════════════════════════════════════════════════════
        // RUNNING A PASS
        // ════════════════════════════════════════════════════════════════

        /// <summary>Run a pass and write its report to Temp/&lt;file&gt;; whatever goes wrong is in it.</summary>
        public static bool Reported(string tag, string file, System.Func<StringBuilder, bool> dress)
        {
            var report = new StringBuilder();
            bool ok = false;
            try { ok = dress(report); }
            catch (System.Exception e) { report.AppendLine("FAILED: " + e); }
            report.AppendLine(ok ? "DONE" : "NOTHING SAVED PAST THE FAILURE ABOVE");
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/" + file, report.ToString());
            if (ok) Debug.Log($"[{tag}] " + report); else Debug.LogError($"[{tag}] " + report);
            return ok;
        }

        /// <summary>The map's scene, terrain and data, open and ready to be written. False = said why in the report.</summary>
        public bool Open(string scenePath, string dataPath, string[] needs, StringBuilder report, out Terrain terrain, out TerrainData data)
        {
            terrain = null;
            data = null;
            if (EditorApplication.isPlayingOrWillChangePlaymode) { report.AppendLine("FAILED: play mode"); return false; }
            foreach (var need in needs)
                if (!File.Exists($"{Plan}/{need}")) { report.AppendLine($"FAILED: {Plan}/{need} is missing"); return false; }
            data = AssetDatabase.LoadAssetAtPath<TerrainData>(dataPath);
            if (data == null) { report.AppendLine("FAILED: no TerrainData at " + dataPath); return false; }
            if (EditorSceneManager.GetActiveScene().path != scenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { report.AppendLine("FAILED: another scene has unsaved changes"); return false; }
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }
            terrain = Object.FindFirstObjectByType<Terrain>();
            if (terrain == null) { report.AppendLine("FAILED: no Terrain in " + scenePath); return false; }
            return true;
        }

        // ════════════════════════════════════════════════════════════════
        // IMPORT
        // ════════════════════════════════════════════════════════════════

        public string Tex(string file) => $"{Kit}/Textures/{file}";
        public Texture2D Texture(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex(file));

        /// <summary>The pictures every painted map has: the sheets, the masks, the paint, the roads' dirt, the minimap.</summary>
        public int ImportGround(string minimapPath)
        {
            int changed = 0;
            changed += ImportTexture(Tex("Grounds.jpg"), i => Sheets(i, true));
            changed += ImportTexture(Tex("Grounds Relief.png"), i => Sheets(i, false));
            foreach (var n in new[] { "Ground Mask A.png", "Ground Mask B.png" })
                changed += ImportTexture(Tex(n), i => { WholeMap(i, 1); i.sRGBTexture = false; i.maxTextureSize = 2048; });
            changed += ImportTexture(Tex("Ground Paint.jpg"), i => { WholeMap(i, 4); i.alphaSource = TextureImporterAlphaSource.None; });
            changed += ImportTexture(Tex("Dirt.png"), i =>
            {
                i.alphaSource = TextureImporterAlphaSource.None;
                Tiled(i);
            });
            // The minimap reads this one on the CPU (MinimapPanelBinder), so it stays exact and readable.
            changed += ImportTexture(minimapPath, i =>
            {
                i.isReadable = true;
                i.mipmapEnabled = false;
                i.npotScale = TextureImporterNPOTScale.None;
                i.wrapMode = TextureWrapMode.Clamp;
                i.textureCompression = TextureImporterCompression.Uncompressed;
            });
            return changed;
        }

        public static void Tiled(TextureImporter i)
        {
            i.wrapMode = TextureWrapMode.Repeat;
            i.filterMode = FilterMode.Trilinear;
            i.anisoLevel = 8;
            i.maxTextureSize = 4096;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        /// <summary>A sheet of tiles that becomes a texture array, a tile a slice.</summary>
        private static void Sheets(TextureImporter i, bool colour)
        {
            i.textureShape = TextureImporterShape.Texture2DArray;
            var s = new TextureImporterSettings();
            i.ReadTextureSettings(s);
            s.flipbookColumns = Sheet;
            s.flipbookRows = Sheet;
            i.SetTextureSettings(s);
            i.sRGBTexture = colour;
            i.alphaSource = TextureImporterAlphaSource.None;
            i.mipmapEnabled = true;
            Tiled(i);
        }

        /// <summary>One picture over the whole map.</summary>
        public static void WholeMap(TextureImporter i, int aniso)
        {
            i.alphaSource = TextureImporterAlphaSource.FromInput;
            i.wrapMode = TextureWrapMode.Clamp;
            i.filterMode = FilterMode.Trilinear;
            i.anisoLevel = aniso;
            i.maxTextureSize = 4096;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        public static int ImportTexture(string path, System.Action<TextureImporter> set)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new FileNotFoundException("not imported as a texture", path);
            return Reimport(importer, () => set(importer));
        }

        /// <summary>One of the kit's meshes. flat: its faces are flat and their corners their own;
        /// readable: the curse asks a tree or a rock how wide its foot is (CurseSkin.cs), and terrain details may read theirs.</summary>
        public int ImportModel(string name, bool flat, bool readable)
        {
            string path = $"{Kit}/{name}.fbx";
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
                importer.importNormals = flat ? ModelImporterNormals.Calculate : ModelImporterNormals.Import;
                importer.normalSmoothingAngle = 12f;
                importer.importTangents = ModelImporterTangents.None;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.isReadable = readable;
            });
        }

        /// <summary>Apply settings and re-import only when one of them changed.</summary>
        private static int Reimport(AssetImporter importer, System.Action set)
        {
            string before = EditorJsonUtility.ToJson(importer);
            set();
            if (EditorJsonUtility.ToJson(importer) == before) return 0;
            importer.SaveAndReimport();
            return 1;
        }

        /// <summary>The meshes of these models by name. lists: the plan's lists that name a mesh in their first column
        /// and the box it must fill in the six columns from the given one.</summary>
        public Dictionary<string, Mesh> LoadMeshes(string[] models, StringBuilder report, out bool ok, params (string file, int box)[] lists)
        {
            var meshes = new Dictionary<string, Mesh>();
            foreach (var n in models)
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath($"{Kit}/{n}.fbx"))
                    if (o is Mesh m) meshes[m.name] = m;

            // The placements only fit if the meshes arrive at the size and turn
            // they were exported with. An importer setting (axis conversion,
            // scale) that changes either is caught here, not in the game.
            int wrong = 0, missing = 0, seen = 0;
            foreach (var (file, at) in lists)
                foreach (var row in Rows(file))
                {
                    seen++;
                    if (!meshes.TryGetValue(row[0], out var mesh)) { missing++; report.AppendLine("  mesh missing: " + row[0]); continue; }
                    var min = new Vector3(F(row[at]), F(row[at + 1]), F(row[at + 2]));
                    var max = new Vector3(F(row[at + 3]), F(row[at + 4]), F(row[at + 5]));
                    float off = Mathf.Max((mesh.bounds.min - min).magnitude, (mesh.bounds.max - max).magnitude);
                    if (off > 0.03f) { wrong++; report.AppendLine($"  {row[0]}: arrives {mesh.bounds.min} .. {mesh.bounds.max}, wants {min} .. {max}"); }
                }
            ok = wrong == 0 && missing == 0;
            report.AppendLine((ok ? "" : "FAILED: ") + $"meshes: {seen} checked, {wrong} of the wrong size or turn, {missing} missing");
            return meshes;
        }

        // ════════════════════════════════════════════════════════════════
        // THE PAINTED GROUND
        // ════════════════════════════════════════════════════════════════

        /// <summary>Which slice each ground is, and the metres of its tile.</summary>
        private readonly Dictionary<string, Vector2> _grounds = new Dictionary<string, Vector2>();

        public int Slice(string ground) => (int)_grounds[ground].x;

        /// <summary>For a shader: slice and tile of one ground, or of two.</summary>
        public Vector4 Ground(string a) => new Vector4(_grounds[a].x, _grounds[a].y, 0f, 0f);
        public Vector4 Ground(string a, string b) => new Vector4(_grounds[a].x, _grounds[a].y, _grounds[b].x, _grounds[b].y);

        public PaintedGround.Cover Cover(string name, float edge, float brightness = 1f, bool steep = false, string within = null, float share = 0f) => new PaintedGround.Cover
        {
            name = name, slice = Slice(name), tile = _grounds[name].y, edge = edge, brightness = brightness, steep = steep,
            within = within != null ? Slice(within) : 0, withinTile = within != null ? _grounds[within].y : 1f, withinShare = share,
        };

        /// <summary>A land's eighth cover, where mask B's alpha says; its second size is as much larger, and turned.</summary>
        public PaintedGround.Extra Extra(string name, float larger, float turned, float edge, float brightness = 1f) => new PaintedGround.Extra
        {
            name = name, slice = Slice(name), tile = _grounds[name].y, secondTile = _grounds[name].y * larger, turned = turned, edge = edge, brightness = brightness,
        };

        /// <summary>The map's painted ground: made when it is not there yet (lands), then left as it was tuned; the pictures are always set.</summary>
        public PaintedGround MakeGround(string path, StringBuilder report, System.Action<PaintedGround> lands, string firstGround, string secondGround)
        {
            var colours = AssetDatabase.LoadAssetAtPath<Texture2DArray>(Tex("Grounds.jpg"));
            var relief = AssetDatabase.LoadAssetAtPath<Texture2DArray>(Tex("Grounds Relief.png"));
            if (colours == null || relief == null || colours.depth != Sheet * Sheet || relief.depth != Sheet * Sheet)
            {
                report.AppendLine($"FAILED: the grounds did not arrive as arrays of {Sheet * Sheet}");
                return null;
            }

            // Which way round the importer cut the sheet is found by looking.
            var rows = new List<string[]>(Rows("grounds.csv"));
            var seen = new Vector3[colours.depth];
            for (int i = 0; i < seen.Length; i++) seen[i] = Mean(colours, i);
            int Flipped(int i) => (Sheet - 1 - i / Sheet) * Sheet + i % Sheet;
            float straight = 0f, flipped = 0f;
            foreach (var row in rows)
            {
                var want = new Vector3(F(row[3]), F(row[4]), F(row[5]));
                int i = int.Parse(row[1], CultureInfo.InvariantCulture);
                straight = Mathf.Max(straight, (seen[i] - want).magnitude);
                flipped = Mathf.Max(flipped, (seen[Flipped(i)] - want).magnitude);
            }
            if (Mathf.Min(straight, flipped) > 0.06f) { report.AppendLine($"FAILED: the grounds are not the ones the plan names (off by {straight:F3} / {flipped:F3})"); return null; }
            _grounds.Clear();
            foreach (var row in rows)
            {
                int i = int.Parse(row[1], CultureInfo.InvariantCulture);
                _grounds[row[0]] = new Vector2(straight <= flipped ? i : Flipped(i), F(row[2]));
            }
            report.AppendLine($"grounds: {rows.Count}, first row {(straight <= flipped ? "on top" : "at the bottom")}, colours within {Mathf.Min(straight, flipped):F3}");

            var ground = AssetDatabase.LoadAssetAtPath<PaintedGround>(path);
            bool made = ground == null;
            if (made)
            {
                ground = ScriptableObject.CreateInstance<PaintedGround>();
                AssetDatabase.CreateAsset(ground, path);
                lands(ground);
            }
            ground.grounds = colours;
            ground.relief = relief;
            ground.maskA = Texture("Ground Mask A.png");
            ground.maskB = Texture("Ground Mask B.png");
            // The slices follow the sheet, whatever was tuned beside them.
            foreach (var land in new[] { ground.first, ground.second })
            {
                for (int k = 0; k < land.covers.Length; k++)
                    if (_grounds.ContainsKey(land.covers[k].name)) land.covers[k].slice = Slice(land.covers[k].name);
                if (!string.IsNullOrEmpty(land.extra.name) && _grounds.ContainsKey(land.extra.name)) land.extra.slice = Slice(land.extra.name);
            }
            ground.first.slice = Slice(firstGround);
            ground.second.slice = Slice(secondGround);
            EditorUtility.SetDirty(ground);
            if (!ground.Complete) { report.AppendLine("FAILED: the painted ground is not complete"); return null; }
            report.AppendLine($"painted ground: {(made ? "made" : "kept, its numbers untouched")}");
            return ground;
        }

        private static Vector3 Mean(Texture2DArray array, int slice)
        {
            var small = RenderTexture.GetTemporary(array.width / 4, array.height / 4, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var active = RenderTexture.active;
            var pixels = new Texture2D(small.width, small.height, TextureFormat.RGBAFloat, false, true);
            try
            {
                Graphics.Blit(array, small, slice, 0);
                RenderTexture.active = small;
                pixels.ReadPixels(new Rect(0, 0, small.width, small.height), 0, 0);
                var all = pixels.GetPixels();
                var sum = Vector3.zero;
                foreach (var c in all) sum += new Vector3(c.r, c.g, c.b);
                return sum / all.Length;
            }
            finally
            {
                RenderTexture.active = active;
                Object.DestroyImmediate(pixels);
                RenderTexture.ReleaseTemporary(small);
            }
        }

        // ════════════════════════════════════════════════════════════════
        // MATERIALS
        // ════════════════════════════════════════════════════════════════

        /// <summary>A kit material: references always, numbers only when it is made.</summary>
        public Material Mat(string name, string shader, System.Action<Material> references, System.Action<Material> numbers = null)
        {
            MapAssetFolders.Ensure(Kit + "/Materials");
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

        /// <summary>The last step of a kit colour: from the approved renders to the game's light.</summary>
        public static void Fit(Material m, float r, float g, float b, float pr, float pg, float pb)
        {
            m.SetVector("_FitScale", new Vector4(r, g, b));
            m.SetVector("_FitPower", new Vector4(pr, pg, pb));
        }

        /// <summary>A blade's colours. They are linear, as the design has them; the inspector's are not.</summary>
        public static void Blade(Material m, float gain, Color root, Color body, Color tip, Color head)
        {
            m.SetFloat("_Gain", gain);
            m.SetColor("_Root", root.gamma);
            m.SetColor("_Body", body.gamma);
            m.SetColor("_Tip", tip.gamma);
            m.SetColor("_Head", head.gamma);
        }

        // ════════════════════════════════════════════════════════════════
        // WHAT THE GAME READS: the terrain's own layers
        // ════════════════════════════════════════════════════════════════

        /// <summary>
        /// The builder's layers become four, which is one pass over the terrain: Dirt (the roads wear it), Grass,
        /// Rock and NoWalk. THE CONTRACT: the NoWalk slice the game will load is exactly what it was, but for the
        /// texels alsoBlocked names (row 0 = south; null = none), which are now blocked. Otherwise all is put back.
        /// </summary>
        public bool Layers(TerrainData data, bool[] alsoBlocked, StringBuilder report)
        {
            var old = data.terrainLayers;
            int aw = data.alphamapWidth, ah = data.alphamapHeight, count = data.alphamapLayers;
            var src = data.GetAlphamaps(0, 0, aw, ah);
            int Find(string n) => System.Array.FindIndex(old, l => l != null && l.name == n);
            // Dirt comes first: the painted ground borrows the first layer's sampler
            // (TWBTerrainLitPasses.hlsl), and Dirt's texture is ours to set up.
            var names = new[] { "Dirt", "Grass", "Rock", "NoWalk" };
            var from = new int[names.Length];
            for (int l = 0; l < names.Length; l++) from[l] = Find(names[l]);
            if (System.Array.IndexOf(from, -1) >= 0)
            {
                report.AppendLine($"FAILED: the builder's layers are not all there ({string.Join(", ", System.Array.ConvertAll(old, l => l != null ? l.name : "(none)"))})");
                return false;
            }
            if (alsoBlocked != null && alsoBlocked.Length != aw * ah) { report.AppendLine($"FAILED: the plan blocks {alsoBlocked.Length} texels, the map has {aw * ah}"); return false; }
            const int grass = 1, noWalk = 3;

            var dirt = old[from[0]];
            dirt.diffuseTexture = Texture("Dirt.png");
            dirt.tileSize = new Vector2(8f, 8f);
            dirt.diffuseRemapMin = Vector4.zero;
            dirt.diffuseRemapMax = Vector4.one;
            MapGenKit.ApplyMatteSurface(dirt);
            dirt.smoothnessSource = TerrainLayerSmoothnessSource.Constant;
            EditorUtility.SetDirty(dirt);

            bool Also(int x, int y) => alsoBlocked != null && alsoBlocked[y * aw + x];
            var map = new float[ah, aw, names.Length];
            for (int y = 0; y < ah; y++)
                for (int x = 0; x < aw; x++)
                {
                    if (Also(x, y)) { map[y, x, noWalk] = 1f; continue; }
                    float rest = 1f;
                    for (int l = 0; l < names.Length; l++)
                    {
                        if (l == grass) continue;
                        float w = src[y, x, from[l]];
                        map[y, x, l] = w;
                        rest -= w;
                    }
                    map[y, x, grass] = Mathf.Max(0f, rest);      // every other layer was grass of some kind
                }
            Undo.RegisterCompleteObjectUndo(data, "Dress terrain");
            data.terrainLayers = System.Array.ConvertAll(from, i => old[i]);
            data.SetAlphamaps(0, 0, map);

            var back = data.GetAlphamaps(0, 0, aw, ah);
            int differs = 0, before = 0, after = 0, also = 0;
            for (int y = 0; y < ah; y++)
                for (int x = 0; x < aw; x++)
                {
                    float was = src[y, x, from[noWalk]], now = back[y, x, noWalk];
                    if (Also(x, y)) { also++; if (now < 0.99f) differs++; }
                    else if (now != was) differs++;
                    if (was >= 0.5f) before++;
                    if (now >= 0.5f) after++;
                }
            if (differs != 0)
            {
                data.terrainLayers = old;
                data.SetAlphamaps(0, 0, src);
                report.AppendLine($"FAILED: {differs} NoWalk texels are not what they must be; put back as it was");
                return false;
            }
            report.AppendLine($"layers: {count} before, {data.alphamapLayers} now ({string.Join(", ", names)}); NoWalk texels blocked before {before}, after {after}" +
                              (alsoBlocked != null ? $" ({also} named by the plan)" : "") + $", values changed {differs}");
            return true;
        }

        // ════════════════════════════════════════════════════════════════
        // TREES, SHRUBS AND ROCKS (terrain trees)
        // ════════════════════════════════════════════════════════════════

        /// <summary>Plant everything a list names (kind, x, y, z, turn, width, height); the kinds are numbered in kit.csv.
        /// material: what a kind wears, and whether its foot is on the ground it stands over.</summary>
        public bool Plant(Terrain terrain, TerrainData data, string list, Dictionary<string, Mesh> meshes, System.Func<string, (Material mat, bool stands)> material, StringBuilder report)
        {
            MapAssetFolders.Ensure(Kit + "/Trees");
            var kinds = new SortedDictionary<int, string>();
            foreach (var row in Rows("kit.csv"))
                if (int.Parse(row[1], CultureInfo.InvariantCulture) is int k && k >= 0) kinds[k] = row[0];
            var prototypes = new TreePrototype[kinds.Count];
            var stands = new bool[kinds.Count];
            foreach (var kv in kinds)
            {
                string n = kv.Value;
                var (mat, onGround) = material(n);
                stands[kv.Key] = onGround;
                prototypes[kv.Key] = new TreePrototype { prefab = Prefab($"{Kit}/Trees/{n}.prefab", meshes[n], mat, true, FromAfar(meshes, n)), bendFactor = 0f };
            }

            Vector3 origin = terrain.transform.position, size = data.size;
            var trees = new List<TreeInstance>();
            var counts = new int[kinds.Count];
            int drifted = 0, standing = 0; float worst = 0f;
            foreach (var row in Rows(list))
            {
                int k = int.Parse(row[0], CultureInfo.InvariantCulture);
                var at = new Vector3(F(row[1]), F(row[2]), F(row[3]));
                if (stands[k])
                {
                    standing++;
                    float off = Mathf.Abs(terrain.SampleHeight(at) + origin.y - at.y);
                    worst = Mathf.Max(worst, off);
                    if (off > 0.45f) drifted++;
                }
                trees.Add(new TreeInstance
                {
                    prototypeIndex = k,
                    position = new Vector3((at.x - origin.x) / size.x, (at.y - origin.y) / size.y, (at.z - origin.z) / size.z),
                    rotation = F(row[4]),
                    widthScale = F(row[5]),
                    heightScale = F(row[6]),
                    color = Color.white,
                    lightmapColor = Color.white,
                });
                counts[k]++;
            }
            if (drifted > standing / 50)
            {
                report.AppendLine($"FAILED: {drifted} of {standing} trees no longer meet the ground (worst {worst:F2} m) - the layout has changed since they were placed");
                return false;
            }
            int had = data.treeInstanceCount;
            data.treeInstances = new TreeInstance[0];
            data.treePrototypes = prototypes;
            data.RefreshPrototypes();
            data.SetTreeInstances(trees.ToArray(), false);            // each keeps the height it was given: rocks sit deep
            var by = new SortedDictionary<string, int>();
            foreach (var kv in kinds)
            {
                string n = kv.Value.Substring(0, kv.Value.LastIndexOf(' '));
                by[n] = (by.TryGetValue(n, out int c) ? c : 0) + counts[kv.Key];
            }
            var parts = new List<string>();
            foreach (var kv in by) parts.Add($"{kv.Key} {kv.Value}");
            report.AppendLine($"trees: {had} before, {data.treeInstanceCount} now in {prototypes.Length} kinds ({string.Join(", ", parts)}); {drifted} of {standing} off the ground by more than 0.45 m, worst {worst:F2} m");
            return data.treeInstanceCount == trees.Count;
        }

        /// <summary>How much of the screen's height a tree still fills when the next of its one, two or three levels takes over
        /// (LODGroup's measure; the PC quality level's bias of 2 doubles the distance). The last is never too small to draw.</summary>
        private static readonly float[][] Handover = { new[] { 0.0001f }, new[] { 0.34f, 0.0001f }, new[] { 0.55f, 0.26f, 0.0001f } };

        private static Mesh[] FromAfar(Dictionary<string, Mesh> meshes, string name)
        {
            var levels = new List<Mesh>();
            foreach (var at in new[] { " far", " farthest" })
                if (meshes.TryGetValue(name + at, out var mesh)) levels.Add(mesh);
            return levels.ToArray();
        }

        /// <summary>What the terrain plants or sows: a mesh and its material. afar: what stands for a tree farther away, nearest first.</summary>
        public static GameObject Prefab(string path, Mesh mesh, Material mat, bool tree, params Mesh[] afar)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null && Wears(prefab, mesh, mat) && (prefab.GetComponent<LODGroup>() != null) == tree && prefab.transform.childCount == afar.Length)
            {
                int same = 0;
                while (same < afar.Length && Wears(prefab.transform.GetChild(same).gameObject, afar[same], mat)) same++;
                if (same == afar.Length) return prefab;
            }
            var go = new GameObject(Path.GetFileNameWithoutExtension(path));
            var r = Draw(go, mesh, mat);
            r.shadowCastingMode = tree ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (tree)
            {
                var group = go.AddComponent<LODGroup>();
                var levels = new LOD[1 + afar.Length];
                levels[0] = new LOD(Handover[afar.Length][0], new Renderer[] { r });
                for (int i = 0; i < afar.Length; i++)
                {
                    var far = new GameObject(afar[i].name);
                    far.transform.SetParent(go.transform, false);
                    levels[i + 1] = new LOD(Handover[afar.Length][i + 1], new Renderer[] { Draw(far, afar[i], mat) });
                }
                group.SetLODs(levels);
                group.RecalculateBounds();
            }
            prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static bool Wears(GameObject go, Mesh mesh, Material mat) =>
            go.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh == mesh && go.TryGetComponent<MeshRenderer>(out var r) && r.sharedMaterial == mat;

        public static MeshRenderer Draw(GameObject go, Mesh mesh, Material mat)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }

        // ════════════════════════════════════════════════════════════════
        // UNDERGROWTH (terrain details)
        // ════════════════════════════════════════════════════════════════

        /// <summary>One plant: the plan's image (red / 60 = how many on each cell), its meshes "&lt;mesh&gt; 1" to "&lt;mesh&gt; &lt;kinds&gt;" and their sizes.</summary>
        public struct Sown { public string plan, mesh; public int kinds; public Material mat; public Vector2 wide, tall; }

        public string Sow(TerrainData data, Dictionary<string, Mesh> meshes, params Sown[] sown)
        {
            MapAssetFolders.Ensure(Kit + "/Undergrowth");
            var protos = new List<DetailPrototype>();
            var layers = new List<int[,]>();
            var parts = new List<string>();
            int gw = 0, gh = 0;
            uint rng = 0x7E11u;
            foreach (var s in sown)
            {
                var plan = Pixels(s.plan, out int w, out int h);
                if (gw != 0 && (w != gw || h != gh)) throw new IOException($"{s.plan} is {w} x {h}, the others are {gw} x {gh}");
                gw = w; gh = h;
                int first = layers.Count, n = 0;
                for (int k = 0; k < s.kinds; k++)
                {
                    string mesh = $"{s.mesh} {k + 1}";
                    protos.Add(new DetailPrototype
                    {
                        usePrototypeMesh = true,
                        prototype = Prefab($"{Kit}/Undergrowth/{mesh}.prefab", meshes[mesh], s.mat, false),
                        renderMode = DetailRenderMode.VertexLit,
                        useInstancing = true,
                        minWidth = s.wide.x, maxWidth = s.wide.y, minHeight = s.tall.x, maxHeight = s.tall.y,
                        noiseSpread = 0.4f,
                        noiseSeed = 7 * protos.Count + 3,
                        healthyColor = Color.white, dryColor = Color.white,
                        density = 1f,
                        positionJitter = 1f,
                        alignToGround = 0f,
                        useDensityScaling = true,
                    });
                    layers.Add(new int[gh, gw]);
                }
                for (int y = 0; y < gh; y++)
                    for (int x = 0; x < gw; x++)
                        for (int i = Mathf.RoundToInt(plan[y * gw + x].r / 60f); i > 0; i--)
                        {
                            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
                            layers[first + (int)(rng % (uint)s.kinds)][y, x]++;
                            n++;
                        }
                parts.Add($"{s.mesh} {n}");
            }
            data.SetDetailResolution(gw, 32);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.detailPrototypes = protos.ToArray();
            for (int l = 0; l < layers.Count; l++) data.SetDetailLayer(0, 0, l, layers[l]);
            string bad = "";
            for (int l = 0; l < protos.Count; l++)
                if (!protos[l].Validate(out string why)) bad += $" [{l}] {why}";
            return $"undergrowth: {string.Join(", ", parts)}, on a {gw} x {gh} grid" + (bad.Length > 0 ? "; PROTOTYPE PROBLEMS:" + bad : "");
        }

        // ════════════════════════════════════════════════════════════════
        // THE SCENE
        // ════════════════════════════════════════════════════════════════

        /// <summary>The scene's one copy of a prefab; put there when it is missing.</summary>
        public static GameObject Keep(Terrain terrain, GameObject prefab, string name)
        {
            foreach (var go in terrain.gameObject.scene.GetRootGameObjects())
                if (go.name == name) return go;
            var made = (GameObject)PrefabUtility.InstantiatePrefab(prefab, terrain.gameObject.scene);
            made.name = name;
            return made;
        }

        /// <summary>A prefab of what is built on the map: each row of the list names a mesh, its place and its turn in degrees.</summary>
        public GameObject Works(string name, string prefabPath, string list, Dictionary<string, Mesh> meshes, Material mat, StringBuilder report)
        {
            var root = new GameObject(name);
            int pieces = 0; long triangles = 0;
            foreach (var row in Rows(list))
            {
                var mesh = meshes[row[0]];
                var go = new GameObject(row[0]);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(F(row[1]), F(row[2]), F(row[3]));
                go.transform.localRotation = Quaternion.Euler(0f, F(row[4]), 0f);
                Draw(go, mesh, mat);
                pieces++;
                triangles += mesh.GetIndexCount(0) / 3;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            report.AppendLine($"{name}: {pieces} pieces, {triangles:N0} triangles");
            return prefab;
        }

        /// <summary>
        /// What a map's water is while a match runs: 0 still, 1 a river, 2 the sea, and how many metres one sees into
        /// it (Shaders/Water; how it moves is in Water Flow.png, from tools/maps/water_flow.py).
        /// </summary>
        public static void WaterIs(Material m, int kind, float clear)
        {
            m.SetFloat("_Kind", kind);
            m.SetFloat("_Clear", clear);
        }

        /// <summary>The scene's water wears the map's painted water, and the rocks know how high it stands.</summary>
        public static bool BindWater(Material painted, Material rock)
        {
            var water = Object.FindFirstObjectByType<WaterPlane>();
            var r = water != null ? water.GetComponent<MeshRenderer>() : null;
            if (r == null) return false;
            r.sharedMaterial = painted;
            EditorUtility.SetDirty(r);
            if (!Mathf.Approximately(rock.GetFloat("_WaterLevel"), water.waterLevel)) { rock.SetFloat("_WaterLevel", water.waterLevel); EditorUtility.SetDirty(rock); }
            return true;
        }

        /// <summary>The terrain wears its painted ground, the undergrowth parts for what walks and stands in it.</summary>
        public TerrainLook BindTerrain(Terrain terrain, PaintedGround ground, string minimapPath)
        {
            var look = terrain.GetComponent<TerrainLook>();
            if (look == null) look = terrain.gameObject.AddComponent<TerrainLook>();
            // What breaks up the layers of other maps has no part in a painted ground.
            look.antiTile = 0f;
            look.antiTileCells = 0.45f;
            look.macroVariation = 0f;
            look.macroCells = new Vector2(terrain.terrainData.size.x / 30f, terrain.terrainData.size.z / 30f);
            look.cliffProjection = true;
            look.ground = ground;
            look.groundPaint = Texture("Ground Paint.jpg");
            look.minimap = AssetDatabase.LoadAssetAtPath<Texture2D>(minimapPath);
            look.Apply();
            EditorUtility.SetDirty(look);
            if (terrain.GetComponent<TallGrassMask>() == null) terrain.gameObject.AddComponent<TallGrassMask>();

            // The far "base map" is baked from the layers, so it must never show.
            terrain.basemapDistance = 1500f;
            terrain.treeDistance = TreeDistance;
            terrain.detailObjectDistance = 130f;
            terrain.detailObjectDensity = 1f;
            EditorUtility.SetDirty(terrain);
            return look;
        }

        // ════════════════════════════════════════════════════════════════
        // THE LOBBY'S PICTURES
        // ════════════════════════════════════════════════════════════════

        /// <summary>
        /// The lobby's pictures. They are taken from straight above, higher than
        /// the terrain draws its trees in a match, and under a match's own sun:
        /// the scene's lamp throws no shadow that far down, and without shadows
        /// whatever stands on the map is a stain. swept: numbers of the kit's
        /// materials for the picture only (material, property, value).
        /// </summary>
        public void BakeLobby(string tag, string scenePath, string mapName, params (string material, string property, float value)[] swept)
        {
            if (EditorSceneManager.GetActiveScene().path != scenePath) { Debug.LogError($"[{tag}] open {scenePath} first"); return; }
            var terrain = Object.FindFirstObjectByType<Terrain>();
            var day = AssetDatabase.LoadAssetAtPath<DayNightCycleConfig>("Assets/GameSystems/World/DayNightCycle.asset");
            var put = new List<(Material mat, string property, float was)>();
            foreach (var (material, property, value) in swept)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Kit}/Materials/{material}.mat");
                if (mat == null) continue;
                put.Add((mat, property, mat.GetFloat(property)));
                mat.SetFloat(property, value);
            }
            if (terrain != null) terrain.treeDistance = 4000f;
            try
            {
                using (day != null ? new MatchLight(day, 900f, LobbyLight) : null)
                    MapGenKit.BakeLobbyAssets(mapName);
            }
            finally
            {
                if (terrain != null) terrain.treeDistance = TreeDistance;
                foreach (var (mat, property, was) in put) mat.SetFloat(property, was);
            }
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
        }

        /// <summary>A match's sun and sky at the hour pictures are taken, over the open scene, for as long as this lives.</summary>
        private sealed class MatchLight : System.IDisposable
        {
            readonly List<Light> _off = new List<Light>();
            readonly GameObject _sun;
            readonly AmbientMode _mode = RenderSettings.ambientMode;
            readonly Color _sky = RenderSettings.ambientSkyColor, _equator = RenderSettings.ambientEquatorColor, _ground = RenderSettings.ambientGroundColor;
            readonly bool _fog = RenderSettings.fog;
            readonly UniversalRenderPipelineAsset _urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            readonly float _reach;

            public MatchLight(DayNightCycleConfig day, float shadowReach, Color share)
            {
                Color Share(Color c) => share == Color.white ? c : (c.linear * share).gamma;
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.enabled && l.type == LightType.Directional) { l.enabled = false; _off.Add(l); }
                _sun = new GameObject("Match Sun") { hideFlags = HideFlags.HideAndDontSave };
                var at = day.At(day.pictureHour);
                _sun.transform.rotation = day.Turn(day.pictureHour);
                var sun = _sun.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.color = Share(at.light);
                sun.intensity = at.strength;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = at.shadows;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = Share(at.ambientSky);
                RenderSettings.ambientEquatorColor = Share(at.ambientEquator);
                RenderSettings.ambientGroundColor = Share(at.ambientGround);
                RenderSettings.fog = false;
                if (_urp == null) return;
                _reach = _urp.shadowDistance;
                _urp.shadowDistance = shadowReach;
            }

            public void Dispose()
            {
                foreach (var l in _off) if (l != null) l.enabled = true;
                Object.DestroyImmediate(_sun);
                RenderSettings.ambientMode = _mode;
                RenderSettings.ambientSkyColor = _sky;
                RenderSettings.ambientEquatorColor = _equator;
                RenderSettings.ambientGroundColor = _ground;
                RenderSettings.fog = _fog;
                if (_urp != null) _urp.shadowDistance = _reach;
            }
        }

        // ════════════════════════════════════════════════════════════════
        // READING THE PLAN
        // ════════════════════════════════════════════════════════════════

        public static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        public IEnumerable<string[]> Rows(string file)
        {
            var lines = File.ReadAllLines($"{Plan}/{file}");
            for (int i = 1; i < lines.Length; i++)
                if (lines[i].Length > 0) yield return lines[i].Split(',');
        }

        /// <summary>A plan image's pixels, first row = south (the images are north up).</summary>
        public Color32[] Pixels(string file, out int w, out int h)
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
