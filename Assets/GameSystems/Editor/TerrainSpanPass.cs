// TerrainSpanPass.cs
// DRESSES Stillspan (docs/Design/Maps/Stillspan.md § The look, 2026-12-25):
// the works of an age that ran on aether, whole, and unused. Bridges, two
// levels of them, and round walled islands of plain pale stone cut with
// patterns; the lines that once carried the aether lie flush in the meadows of
// the main islands; pale cliffs; and round all of it a sea of mist.
//
// The design is data, exported from the approved Blender scene:
//   Span/ (beside the scene)        the kit: textures and FBX meshes
//   tools/maps/stillspan/look       the plan: where everything goes
//     grounds.csv   the painted grounds, slice by slice, and their mean colour
//     kit.csv       the meshes that are planted and the box each must fill
//     trees.csv     every cliff, needle, shrub and strand of ivy: kind, place, turn, size
//     works.csv     the carved stone: one mesh a bridge or island, drawn for one
//                   quarter of the map and turned to the others
//
// What it does, in order (the tools are PaintedMapKit's, shared with the passes
// of the other painted maps):
//   1. Sets the kit's import settings and makes the ground and its materials;
//      their numbers are written once and tuned by hand after that.
//   2. The builder's layers become four, which the game reads and nobody sees.
//   3. Plants cliffs and growth as terrain trees, so that the curse's crystal
//      closes over them (CurseSkin.cs). The cliffs have a second, plainer mesh
//      for afar ("<kind> far" in the kit).
//   4. Builds "Span Stone.prefab", what the bridges LOOK like, and "Bridges
//      Walk.prefab", what they ARE to the rules (SpanBridges.cs, from
//      decks.json), and keeps one of each in the scene. The two never touch:
//      the stone can be remodelled without moving a step of anybody's way.
//   5. The map's WaterPlane, the surface nothing walks below, wears the mist
//      (MistSea.cs), with two thin veils drifting over it.
//   6. Sets TerrainLook.
//
// WALKABILITY IS NOT TOUCHED: heights and NoWalk stay what the layout made
// them, and the pass refuses to save if a single NoWalk texel would change.
// Nothing in the kit carries a collider.
//
// Re-runnable; MapBuilderStillspan runs it after every rebuild. Reports to
// Temp/terrain-span.txt.

using System.Collections.Generic;
using System.Globalization;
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
    public static class TerrainSpanPass
    {
        const string Folder = "Assets/GameData/Scenes/Maps/Stillspan";
        const string Kit = Folder + "/Span";
        const string DataPath = Folder + "/Stillspan TerrainData.asset";
        const string ScenePath = Folder + "/Stillspan.unity";
        const string Plan = "tools/maps/stillspan";
        const string StonePath = Kit + "/Span Stone.prefab";
        const string WalkPath = Kit + "/Bridges Walk.prefab";
        const string GroundPath = Kit + "/Span Ground.asset";
        const string MinimapPath = Folder + "/Stillspan Minimap.png";
        const string StoneName = "Span Stone";
        const string VeilsName = "Mist Veils";
        const string Crossing = "High bridge";            // the ones ground units fight under

        /// <summary>The surface of the mist, over the layout's water level: high enough to hide the feet of the piers.</summary>
        const float Surface = 3.6f;

        static readonly PaintedMapKit _kit = new PaintedMapKit(Kit, Plan + "/look");
        static readonly string[] Planted = { "Span Cliffs", "Span Growth" };

        [MenuItem("Waning Border/Maps/Stillspan: Dress Terrain (carved stone)")]
        public static void Run() => Dress();

        [MenuItem("Waning Border/Maps/Stillspan: Dress Terrain (carved stone) + Bake Lobby")]
        public static void RunAndBake()
        {
            if (Dress()) BakeLobby();
        }

        [MenuItem("Waning Border/Maps/Stillspan: Bake Lobby")]
        public static void BakeLobby() => _kit.BakeLobby("Span", ScenePath, "Stillspan");

        static bool Dress() => Reported("Span", "terrain-span.txt", Dress);

        static bool Dress(StringBuilder report)
        {
            if (!_kit.Open(ScenePath, DataPath, new[] { "grounds.csv", "kit.csv", "trees.csv", "works.csv" }, report, out var terrain, out var data)) return false;
            var decks = SpanBridges.Load(Plan);
            if (decks == null) { report.AppendLine($"FAILED: {Plan}/decks.json is missing"); return false; }
            ImportKit(report);
            var models = new List<string>(Planted) { "Span Stone" };
            var meshes = _kit.LoadMeshes(models.ToArray(), report, out bool sized, ("kit.csv", 2), ("works.csv", 4));
            if (!sized) return false;
            var ground = _kit.MakeGround(GroundPath, report, Lands, "Moss", "Meadow");
            if (ground == null) return false;
            var mats = MakeMaterials(report);
            if (mats == null) return false;

            if (!_kit.Layers(data, null, report)) return false;
            if (!_kit.Plant(terrain, data, "trees.csv", meshes, n => (n.StartsWith("Cliff") || n.StartsWith("Needle") ? mats.Rock : mats.Growth, false), report)) return false;
            EditorUtility.SetDirty(data);

            var stone = Keep(terrain, Build(meshes, mats, report), StoneName);
            var walk = Keep(terrain, SpanBridges.Build(decks, WalkPath, report), SpanBridges.RootName);
            bool mist = Mist(terrain, mats, report);
            var look = _kit.BindTerrain(terrain, ground, MinimapPath);
            // What lies flush in the meadows is a mesh a hand's breadth over the ground: the ground must not be drawn higher than it is.
            terrain.heightmapPixelError = 1.5f;
            report.AppendLine($"scene: stone {(stone != null ? "placed" : "MISSING")}, walk {(walk != null ? "placed" : "MISSING")}, mist {(mist ? "on" : "MISSING")}, " +
                              $"ground {(look.ground != null ? "on" : "MISSING")}, paint {(look.groundPaint != null ? "on" : "MISSING")}, minimap picture {(look.minimap != null ? "on" : "MISSING")}");
            EditorSceneManager.MarkSceneDirty(terrain.gameObject.scene);
            EditorSceneManager.SaveScene(terrain.gameObject.scene);
            AssetDatabase.SaveAssets();
            return true;
        }

        static void ImportKit(StringBuilder report)
        {
            int changed = _kit.ImportGround(MinimapPath);
            changed += ImportTexture(_kit.Tex("Carved Stone.png"), i =>
            {
                i.textureShape = TextureImporterShape.Texture2DArray;
                var s = new TextureImporterSettings();
                i.ReadTextureSettings(s);
                s.flipbookColumns = StoneColumns;
                s.flipbookRows = StoneRows;
                i.SetTextureSettings(s);
                i.sRGBTexture = true;
                i.alphaSource = TextureImporterAlphaSource.FromInput;
                i.mipmapEnabled = true;
                i.npotScale = TextureImporterNPOTScale.None;      // the sheet is 3 wide; each picture in it is a power of two
                Tiled(i);
            });
            changed += ImportTexture(_kit.Tex("Growth.png"), i =>
            {
                WholeMap(i, 2);
                i.maxTextureSize = 1024;
                i.alphaIsTransparency = true;
                i.mipMapsPreserveCoverage = true;
                i.alphaTestReferenceValue = 0.45f;
            });
            changed += ImportTexture(_kit.Tex("Mist.png"), i =>
            {
                i.alphaSource = TextureImporterAlphaSource.FromInput;
                Tiled(i);
                i.maxTextureSize = 1024;
                i.anisoLevel = 2;
            });
            changed += ImportTexture(_kit.Tex("Mist Near Walls.png"), i =>
            {
                WholeMap(i, 1);
                i.sRGBTexture = false;
                i.maxTextureSize = 512;
            });
            foreach (var n in Planted) changed += _kit.ImportModel(n, false, true);
            changed += _kit.ImportModel("Span Stone", false, false);
            report.AppendLine($"kit import settings: {changed} file(s) set");
        }

        // ════════════════════════════════════════════════════════════════
        // THE PAINTED GROUND
        // ════════════════════════════════════════════════════════════════

        /// <summary>First the small islands, second the main ones.</summary>
        static void Lands(PaintedGround ground)
        {
            ground.cliff = new Vector2(0.80f, 0.62f);
            PaintedGround.Cover[] Covers(string own, float edge) => new[]
            {
                _kit.Cover(own, edge), _kit.Cover("Dry turf", 0.45f), _kit.Cover("Loam", 0.40f), _kit.Cover("Rubble", 0.32f),
                _kit.Cover("Pale rock", 0.20f), _kit.Cover("Loam", 0.40f), _kit.Cover("Pale rock", 0.20f, 1f, true),
            };
            var bounce = new Vector3(0.30f, 0.32f, 0.28f);
            ground.first = new PaintedGround.Land { slice = _kit.Slice("Moss"), tile = 9.5f, secondTile = 13.4f, turned = 0.5f, bounce = bounce, covers = Covers("Rubble", 0.34f) };
            ground.second = new PaintedGround.Land { slice = _kit.Slice("Meadow"), tile = 10f, secondTile = 13.7f, turned = 0.8f, bounce = bounce, covers = Covers("Flower meadow", 0.50f) };
        }

        // ════════════════════════════════════════════════════════════════
        // MATERIALS
        // ════════════════════════════════════════════════════════════════

        const int StoneColumns = 3, StoneRows = 2;        // the sheet of carved stone; its fourth picture is the plain one, with no height

        sealed class Materials { public Material Stone, Crossing, Ways, Rock, Growth, Mist; public Material[] Veils; }

        static Materials MakeMaterials(StringBuilder report)
        {
            var stone = AssetDatabase.LoadAssetAtPath<Texture2DArray>(_kit.Tex("Carved Stone.png"));
            if (stone == null || stone.depth != StoneColumns * StoneRows) { report.AppendLine($"FAILED: the carved stone did not arrive as an array of {StoneColumns * StoneRows}"); return null; }
            // Which way round the importer cut the sheet is found by looking: only the plain picture has no height.
            float first = Height(stone, 0), fourth = Height(stone, 3);
            bool flipped = first < fourth;
            if (Mathf.Min(first, fourth) > 0.05f || Mathf.Max(first, fourth) < 0.4f) { report.AppendLine($"FAILED: the carved stone is not the sheet the meshes were made for (heights {first:F2}, {fourth:F2})"); return null; }
            report.AppendLine($"carved stone: {stone.depth} pictures of {stone.width} x {stone.height}, first row {(flipped ? "at the bottom" : "on top")}");
            void Pictures(Material m) { m.SetTexture("_Stone", stone); m.SetFloat("_RowsFlipped", flipped ? 1f : 0f); }
            void Switched(Material m, string property, string keyword) { m.SetFloat(property, 1f); m.EnableKeyword(keyword); }
            Material Veil(int i, Vector2 thick, float opacity, Vector2 shift) => _kit.Mat($"Mist Veil {i}", "TWB/Span/Mist", m =>
            {
                Switched(m, "_Sheet", "_VEIL");
                m.SetTexture("_Near", _kit.Texture("Mist Near Walls.png"));
                m.SetFloat("_Src", (float)BlendMode.SrcAlpha);
                m.SetFloat("_Dst", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_Write", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent - 20 + i;      // under the fog of war
            }, m =>
            {
                m.SetVector("_Thick", thick);
                m.SetFloat("_Opacity", opacity);
                m.SetVector("_Shift", shift);
            });
            return new Materials
            {
                Stone = _kit.Mat("Carved Stone", "TWB/Span/Stone", Pictures),
                Crossing = _kit.Mat("Carved Stone Crossing", "TWB/Span/Stone", m => { Pictures(m); Switched(m, "_Opens", "_VEIL"); }),
                Ways = _kit.Mat("Carved Stone Ways", "TWB/Span/Stone", m => { Pictures(m); Switched(m, "_Ways", "_WAYS"); }),
                Rock = _kit.Mat("Pale Cliffs", "TWB/Span/Rock", m =>
                {
                    m.SetVector("_Face", _kit.Ground("Rock face"));
                    m.SetVector("_Grass", _kit.Ground("Moss", "Meadow"));
                }),
                Growth = _kit.Mat("Growth", "TWB/Citadel/Foliage", m => m.SetTexture("_Atlas", _kit.Texture("Growth.png")), m =>
                {
                    m.SetVector("_LeafTint", new Vector4(0.90f, 0.88f, 0.90f));
                    m.SetFloat("_SnowShare", 0f);
                    m.SetFloat("_Backlight", 0.18f);
                    m.SetFloat("_Around", 0.42f);
                    m.SetFloat("_Sway", 2.2f);
                    m.SetFloat("_Flutter", 0.8f);
                    Fit(m, 0.656f, 0.820f, 0.959f, 0.867f, 0.975f, 0.999f);
                }),
                Mist = _kit.Mat("Mist", "TWB/Span/Mist", m => m.renderQueue = (int)RenderQueue.Geometry + 10),
                Veils = new[] { Veil(1, new Vector2(0.40f, 0.84f), 0.70f, new Vector2(37f, -21f)), Veil(2, new Vector2(0.52f, 0.95f), 0.60f, new Vector2(74f, -42f)) },
            };
        }

        /// <summary>The mean of a picture's alpha.</summary>
        static float Height(Texture2DArray array, int slice)
        {
            var small = RenderTexture.GetTemporary(64, 128, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var active = RenderTexture.active;
            var pixels = new Texture2D(small.width, small.height, TextureFormat.RGBAFloat, false, true);
            try
            {
                Graphics.Blit(array, small, slice, 0);
                RenderTexture.active = small;
                pixels.ReadPixels(new Rect(0, 0, small.width, small.height), 0, 0);
                float sum = 0f;
                var all = pixels.GetPixels();
                foreach (var c in all) sum += c.a;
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
        // THE CARVED STONE
        // ════════════════════════════════════════════════════════════════

        static GameObject Build(Dictionary<string, Mesh> meshes, Materials mats, StringBuilder report)
        {
            var root = new GameObject(StoneName);
            var lines = new List<Transform>();
            int pieces = 0; long triangles = 0;
            foreach (var row in _kit.Rows("works.csv"))
            {
                bool way = row[1] == "1", crossing = row[0] == Crossing;
                var go = new GameObject($"{row[0]} {row[2]}");
                go.transform.SetParent(root.transform, false);
                go.transform.localRotation = Quaternion.Euler(0f, F(row[3]), 0f);
                var r = Draw(go, meshes[row[0]], way ? mats.Ways : crossing ? mats.Crossing : mats.Stone);
                if (way) r.shadowCastingMode = ShadowCastingMode.Off;
                if (crossing) lines.Add(Line(go.transform));
                pieces++;
                triangles += long.Parse(row[10], CultureInfo.InvariantCulture);
            }

            // Where a high bridge hides a unit on the ground below, it opens up. The bridge as
            // tools/maps/stillspan/layout.py has it: deck at 18.6 m, one wide arch over the island, one to each side.
            var see = root.AddComponent<SeeThroughWorks>();
            see.lines = lines.ToArray();
            see.round = lines.Count;
            see.from = -48.4f; see.to = 48.4f; see.middle = 0f; see.halfWidth = 8.4f; see.top = 19.5f; see.above = 17.5f;
            see.openings = new[]
            {
                new SeeThroughWorks.Opening { at = 0f, half = 15.2f, spring = 11.0f, rise = 5.8f },
                new SeeThroughWorks.Opening { at = -30.3f, half = 11.2f, spring = 9.4f, rise = 7.4f },
                new SeeThroughWorks.Opening { at = 30.3f, half = 11.2f, spring = 9.4f, rise = 7.4f },
            };

            // No resource node on a carved way, nor before the mouth of a bridge.
            var clear = root.AddComponent<ClearWays>();
            var strips = new List<Vector4>();
            var widths = new List<float>();
            foreach (var row in _kit.Rows("clear.csv"))
            {
                strips.Add(new Vector4(F(row[0]), F(row[1]), F(row[2]), F(row[3])));
                widths.Add(F(row[4]));
            }
            clear.strips = strips.ToArray();
            clear.halfWidths = widths.ToArray();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, StonePath);
            Object.DestroyImmediate(root);
            report.AppendLine($"carved stone: {pieces} pieces, {triangles:N0} triangles, {lines.Count} bridges that open up, {strips.Count} strips clear of nodes");
            return prefab;
        }

        /// <summary>The middle line of a high bridge, along its own z; the mesh stands where the first of them does, 70 m south of the middle.</summary>
        static Transform Line(Transform bridge)
        {
            var line = new GameObject("Line").transform;
            line.SetParent(bridge, false);
            line.localPosition = new Vector3(0f, 0f, -70f);
            line.localRotation = Quaternion.Euler(0f, 90f, 0f);
            return line;
        }

        // ════════════════════════════════════════════════════════════════
        // THE MIST
        // ════════════════════════════════════════════════════════════════

        static bool Mist(Terrain terrain, Materials mats, StringBuilder report)
        {
            var water = Object.FindFirstObjectByType<WaterPlane>();
            var drawn = water != null ? water.GetComponent<MeshRenderer>() : null;
            if (drawn == null) { report.AppendLine("  no WaterPlane to wear the mist"); return false; }
            drawn.sharedMaterial = mats.Mist;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            var sea = water.GetComponent<MistSea>();
            if (sea == null) sea = water.gameObject.AddComponent<MistSea>();
            sea.picture = _kit.Texture("Mist.png");
            sea.surface = water.waterLevel;
            sea.Apply();
            EditorUtility.SetDirty(sea);

            // Two sheets over it. They are made anew: a plane has nothing to tune but its material.
            foreach (var go in terrain.gameObject.scene.GetRootGameObjects())
                if (go.name == VeilsName) Object.DestroyImmediate(go);
            var veils = new GameObject(VeilsName);
            EditorSceneManager.MoveGameObjectToScene(veils, terrain.gameObject.scene);
            var plane = Resources.GetBuiltinResource<Mesh>("New-Plane.fbx");      // 10 x 10 m
            var size = terrain.terrainData.size;
            var middle = terrain.transform.position + new Vector3(size.x * 0.5f, 0f, size.z * 0.5f);
            for (int i = 0; i < mats.Veils.Length; i++)
            {
                var go = new GameObject($"Veil {i + 1}");
                go.transform.SetParent(veils.transform, false);
                go.transform.position = new Vector3(middle.x, water.waterLevel + 1.7f * (i + 1), middle.z);
                go.transform.localScale = new Vector3(size.x * 0.1f, 1f, size.z * 0.1f);
                var r = Draw(go, plane, mats.Veils[i]);
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            report.AppendLine($"mist: surface at {water.waterLevel:F1} m, {mats.Veils.Length} veils over it, everything clear of it above {sea.clearAbove:F1} m");
            return Mathf.Abs(water.waterLevel - Surface) < 0.01f;
        }
    }
}
