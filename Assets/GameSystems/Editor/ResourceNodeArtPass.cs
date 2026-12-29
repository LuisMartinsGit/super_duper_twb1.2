// ResourceNodeArtPass.cs
// EDITOR-ONLY: makes the resource nodes the game loads out of their art
// (docs/Design/Art_Direction.md § 6.7). The art comes from Blender
// (tools/blender/resource_nodes) and lies in TechTree/ResourceNodes/Art:
//
//   <Land> <Kind>.fbx                  four versions, A to D, in metres
//   Textures/<Land>/<Kind>.jpg         the painting; "Veilstone Glow": its own light
//   Textures/<Land>/<Kind> <Weather>   the painting in that weather
//   ... <Weather> Arrival              when it gets there (red), light left (green)
//   Textures/<Land>/Bed ...            the ground under them, four on a sheet; "Bed Shape": tilt, light, cover
//
// What it does: sets the import settings, checks that every mesh arrived at the
// size and turn it was exported with (nodes.csv), makes the materials (their
// numbers are written once and then tuned by hand), one ResourceNodeSet a land and
// one ResourceNodeWeatherSet a land and weather in Resources/ResourceNodes, and,
// if there is none yet, the table of maps (ResourceNodeVisual.asset).
//
// Re-runnable; run it after new art was exported. Reports to Temp/resource-nodes.txt.

using System.Collections.Generic;
using System.Text;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Rendering;
using UnityEditor;
using UnityEngine;
using static TheWaningBorder.Core.Maps.EditorTools.PaintedMapKit;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class ResourceNodeArtPass
    {
        const string Home = "Assets/GameData/TechTree/ResourceNodes";
        internal const string Sets = "Assets/Resources/ResourceNodes";
        const string ConfigPath = Home + "/ResourceNodeVisual.asset";
        internal const string CatalogPath = "Assets/Resources/ComponentConfigCatalog.asset";

        static readonly PaintedMapKit _kit = new PaintedMapKit(Home + "/Art", "tools/blender/resource_nodes");
        static readonly NodeKind[] Kinds = { NodeKind.Supplies, NodeKind.Iron, NodeKind.Veilstone };
        static readonly NodeLand[] Lands = { NodeLand.Savannah, NodeLand.Forest, NodeLand.Citadel, NodeLand.Volcano };
        static readonly NodeWeather[] Weathers = { NodeWeather.Rain, NodeWeather.Snow, NodeWeather.Dust, NodeWeather.Ash };

        /// <summary>What a land's own ground does to its nodes: the light it throws on what stands upright, and the mean of its map's ground paint.</summary>
        static (Vector4 bounce, Vector4 paint) Ground(NodeLand land)
        {
            switch (land)
            {
                case NodeLand.Savannah: return (new Vector4(0.36f, 0.265f, 0.19f), new Vector4(0.853f, 0.870f, 0.849f));
                case NodeLand.Forest: return (new Vector4(0.55f, 0.50f, 0.39f), new Vector4(0.870f, 0.905f, 0.790f));
                case NodeLand.Citadel: return (new Vector4(0.62f, 0.49f, 0.34f), new Vector4(0.867f, 0.891f, 0.787f));
                default: return (new Vector4(0.46f, 0.37f, 0.26f), new Vector4(0.981f, 0.960f, 0.916f));
            }
        }

        /// <summary>How high a weather piles up (m), and what it makes of the light from the ground.</summary>
        static (float pile, Vector3 bounce) Nature(NodeWeather weather)
        {
            switch (weather)
            {
                case NodeWeather.Rain: return (0f, new Vector3(0.62f, 0.66f, 0.72f));
                case NodeWeather.Snow: return (0.068f, new Vector3(0.84f, 1.00f, 1.34f));
                case NodeWeather.Dust: return (0.022f, new Vector3(1.00f, 0.92f, 0.80f));
                default: return (0.026f, new Vector3(0.80f, 0.74f, 0.72f));
            }
        }

        [MenuItem("Waning Border/Art/Resource Nodes: Import Art And Build Sets")]
        public static void Run() => Reported("Resource nodes", "resource-nodes.txt", Build);

        static bool Build(StringBuilder report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { report.AppendLine("FAILED: play mode"); return false; }

            var models = new List<string>();
            foreach (var land in Lands) foreach (var kind in Kinds) models.Add($"{land} {kind}");
            int changed = 0;
            foreach (var n in models) changed += _kit.ImportModel(n, false, false);
            foreach (var land in Lands) changed += ImportPictures(land);
            report.AppendLine($"import settings: {changed} file(s) set");

            var meshes = _kit.LoadMeshes(models.ToArray(), report, out bool sized, ("nodes.csv", 1));
            if (!sized) return false;

            MapAssetFolders.Ensure(Sets);
            foreach (var land in Lands)
            {
                MakeSet(land, meshes);
                foreach (var weather in Weathers) MakeWeather(land, weather);
            }
            report.AppendLine($"sets: {Lands.Length} lands, {Lands.Length * Weathers.Length} weathers in {Sets}");
            MakeConfig(report);
            AssetDatabase.SaveAssets();
            ComponentConfig.Invalidate();
            return true;
        }

        // ─── Import ───────────────────────────────────────────────────────

        static int ImportPictures(NodeLand land)
        {
            int changed = 0;
            changed += Picture($"{land}/Bed.jpg", 2048, true, false);
            changed += Picture($"{land}/Bed Shape.png", 1024, false, true);
            changed += Picture($"{land}/{NodeKind.Veilstone} Glow.jpg", 1024, false, false);
            foreach (var kind in Kinds) changed += Picture($"{land}/{kind}.jpg", 2048, true, false);
            foreach (var weather in Weathers)
                foreach (var what in new[] { "Bed", "Supplies", "Iron", "Veilstone" })
                {
                    changed += Picture($"{land}/{what} {weather}.jpg", 1024, true, false);
                    changed += Picture($"{land}/{what} {weather} Arrival.jpg", 1024, false, false);
                }
            return changed;
        }

        static int Picture(string file, int size, bool colour, bool alpha) => ImportTexture(_kit.Tex(file), i =>
        {
            i.sRGBTexture = colour;
            i.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            i.wrapMode = TextureWrapMode.Clamp;
            i.filterMode = FilterMode.Trilinear;
            i.anisoLevel = 4;
            i.maxTextureSize = size;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
        });

        // ─── Sets ─────────────────────────────────────────────────────────

        internal static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Mesh[] Versions(NodeLand land, NodeKind kind, Dictionary<string, Mesh> meshes)
        {
            var all = new Mesh[4];
            for (int v = 0; v < all.Length; v++) all[v] = meshes[$"{land} {kind} {"ABCD"[v]}"];
            return all;
        }

        /// <summary>The veilstone's own light (EmissiveLadder.Veilstone, a screen colour so many times as bright), linear: that is how a material's HDR colour is read.</summary>
        static Color Shine()
        {
            const float Times = 3f;
            var c = (EmissiveLadder.Veilstone / Times).linear * Times;
            c.a = 1f;
            return c;
        }

        static void MakeSet(NodeLand land, Dictionary<string, Mesh> meshes)
        {
            var ground = Ground(land);
            Material Node(NodeKind kind) => _kit.Mat($"{land} {kind}", "TWB/ResourceNodes/Node", m =>
            {
                m.SetTexture("_BaseMap", _kit.Texture($"{land}/{kind}.jpg"));
                if (kind == NodeKind.Veilstone) m.SetTexture("_GlowMap", _kit.Texture($"{land}/{kind} Glow.jpg"));
            }, m =>
            {
                m.SetVector("_Bounce", ground.bounce);
                if (kind == NodeKind.Veilstone) m.SetColor("_Glow", Shine());
            });

            var set = Asset<ResourceNodeSet>($"{Sets}/{land}.asset");
            set.supplies = Versions(land, NodeKind.Supplies, meshes);
            set.iron = Versions(land, NodeKind.Iron, meshes);
            set.veilstone = Versions(land, NodeKind.Veilstone, meshes);
            set.suppliesMaterial = Node(NodeKind.Supplies);
            set.ironMaterial = Node(NodeKind.Iron);
            set.veilstoneMaterial = Node(NodeKind.Veilstone);
            set.bedMaterial = _kit.Mat($"{land} Bed", "TWB/ResourceNodes/Bed", m =>
            {
                m.SetTexture("_BaseMap", _kit.Texture($"{land}/Bed.jpg"));
                m.SetTexture("_ShapeMap", _kit.Texture($"{land}/Bed Shape.png"));
            }, m =>
            {
                m.SetVector("_Paint", ground.paint);
                m.SetColor("_Glow", Shine());
            });
            EditorUtility.SetDirty(set);
        }

        static void MakeWeather(NodeLand land, NodeWeather weather)
        {
            ResourceNodeWeatherSet.Layer Layer(string what) => new ResourceNodeWeatherSet.Layer
            {
                paint = _kit.Texture($"{land}/{what} {weather}.jpg"),
                arrival = _kit.Texture($"{land}/{what} {weather} Arrival.jpg"),
            };
            string path = $"{Sets}/{land} {weather}.asset";
            bool made = AssetDatabase.LoadAssetAtPath<ResourceNodeWeatherSet>(path) == null;
            var set = Asset<ResourceNodeWeatherSet>(path);
            set.supplies = Layer("Supplies");
            set.iron = Layer("Iron");
            set.veilstone = Layer("Veilstone");
            set.bed = Layer("Bed");
            if (made) (set.pile, set.bounce) = Nature(weather);
            EditorUtility.SetDirty(set);
        }

        // ─── The table of maps ────────────────────────────────────────────

        static ResourceNodeVisualConfig.MapLook Row(string scene, NodeLand land, NodeWeather weather = NodeWeather.Clear, float amount = 0f) =>
            new ResourceNodeVisualConfig.MapLook { scene = scene, land = land, secondLand = land, weather = weather, amount = amount };

        static void MakeConfig(StringBuilder report)
        {
            bool made = AssetDatabase.LoadAssetAtPath<ResourceNodeVisualConfig>(ConfigPath) == null;
            var cfg = Asset<ResourceNodeVisualConfig>(ConfigPath);
            if (made)
            {
                cfg.maps = new[]
                {
                    Row("YielLymwerra", NodeLand.Savannah),
                    new ResourceNodeVisualConfig.MapLook
                    {
                        scene = "FiendstonePass", land = NodeLand.Citadel, secondLand = NodeLand.Forest,
                        weather = NodeWeather.Snow, amount = 1f, asOnTheGround = true,
                    },
                    new ResourceNodeVisualConfig.MapLook { scene = "TrineHollow", land = NodeLand.Savannah, secondLand = NodeLand.Citadel },
                    Row("Forgefall", NodeLand.Volcano),
                    Row("BrokenOath", NodeLand.Forest, NodeWeather.Snow, 1f),
                    Row("Redmarch", NodeLand.Savannah),
                    Row("Highfold", NodeLand.Forest, NodeWeather.Snow, 1f),
                    Row("Palecap", NodeLand.Forest),
                };
                cfg.otherMaps = Row("", NodeLand.Forest);
                cfg.bedMetres = 7.2f;
                cfg.bedDepth = 5f;
                cfg.collapseSeconds = 1.6f;
                cfg.bedFadeSeconds = 5f;
                cfg.shatterVolume = 1f;
                cfg.ironShatter = ClipsOf("Prefabs/Iron/P_IronDeposit_3a");
                cfg.veilstoneShatter = ClipsOf("Prefabs/Veilstone/P_VeilstoneOutcropping_GemA");
                EditorUtility.SetDirty(cfg);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<ComponentConfigCatalog>(CatalogPath);
            if (!catalog.configs.Contains(cfg))
            {
                catalog.configs.Add(cfg);
                EditorUtility.SetDirty(catalog);
            }
            report.AppendLine($"table of maps: {(made ? "made" : "kept as it was tuned")}, {cfg.maps.Length} rows");
        }

        /// <summary>What the models of before broke with: the same sounds go on. Read off their prefab by name:
        /// the asset pack's assembly is not one the editor's knows.</summary>
        internal static AudioClip[] ClipsOf(string prefab)
        {
            var clips = new List<AudioClip>();
            var old = Resources.Load<GameObject>(prefab);
            if (old == null) return clips.ToArray();
            foreach (var part in old.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var found = part != null ? new SerializedObject(part).FindProperty("shatterClips") : null;
                for (int i = 0; found != null && i < found.arraySize; i++)
                    if (found.GetArrayElementAtIndex(i).objectReferenceValue is AudioClip clip) clips.Add(clip);
            }
            return clips.ToArray();
        }
    }
}
