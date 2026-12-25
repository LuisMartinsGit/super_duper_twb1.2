// CurseCrystalPass.cs
// Waning Border > Art > Curse Crystal: Import Kit
//
// Takes the curse's crystal from its files to the game (Art_Direction.md § 6.6):
//   Assets/GameData/Art/Curse/Curse Layer.fbx             the layer over the ground
//   Assets/GameData/Art/Curse/Crust Data.png              the same layer as a flat
//       map, for cliffs, trees and buildings
//   Assets/GameData/Art/Curse/Curse Growth.fbx            standing crystal
//   Assets/GameData/Art/Curse/Savannah Rocks Curse.fbx    one piece per rock and
//       shrub of the savannah kit, named "On_" + that mesh
// It sets their import settings, makes the materials, hands the map to
// Resources/Curse.mat, and fills the meshes into CurseLayer.asset and
// CurseGrowth.asset. It also gives Unity the billboard grass that leaves the
// curse's ground (URP Global Settings, which are not in git: run this once on a
// new machine). Run it again after replacing any of the files. Values already in
// the materials and the config assets are left alone. The sources are in
// tools/blender/curse.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static class CurseCrystalPass
    {
        const string Art = "Assets/GameData/Art/Curse";
        const string CrystalMaterial = Art + "/Curse Crystal.mat";
        const string CrystalShader = "TWB/Curse/Crystal";
        const string LayerShader = "TWB/Curse/Layer";
        const string LandMaterial = Art + "/Curse Layer.mat";
        const string WaterMaterial = Art + "/Curse Layer Water.mat";
        const int AfterTheWater = (int)RenderQueue.Transparent - 19;     // both waters draw at -20
        const string SkinMaterial = Art + "/Curse Skin.mat";
        const string SkinShader = "TWB/Curse/Skin";
        const string GrassShader = "Hidden/TWB/Terrain/Billboard Grass";
        const string LookMaterial = "Assets/Resources/Curse.mat";
        const string ConfigPath = "Assets/GameSystems/Rendering/Curse/CurseGrowth.asset";
        const string SkinConfigPath = "Assets/GameSystems/Rendering/Curse/CurseSkin.asset";
        const string LayerConfigPath = "Assets/GameSystems/Rendering/Curse/CurseLayer.asset";
        const string SavannahKit = "Assets/GameData/Scenes/Maps/Yiel Lymwerra/Savannah";
        const string GrowsOn = "On_";

        [MenuItem("Waning Border/Art/Curse Crystal: Import Kit")]
        public static void Import()
        {
            var report = new StringBuilder("[CurseCrystal] ");
            Texture(Art + "/Crust Data.png");
            Model(Art + "/Curse Layer.fbx");
            Model(Art + "/Curse Growth.fbx");
            Model(Art + "/Savannah Rocks Curse.fbx");

            var look = AssetDatabase.LoadAssetAtPath<Material>(LookMaterial);
            look.SetTexture("_CurseCrustData", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "/Crust Data.png"));
            EditorUtility.SetDirty(look);

            var crystal = Instanced(CrystalMaterial, CrystalShader);
            var skin = Instanced(SkinMaterial, SkinShader);
            var land = Instanced(LandMaterial, LayerShader);
            var water = Instanced(WaterMaterial, LayerShader);
            if (crystal == null || skin == null || land == null || water == null) return;
            water.SetFloat("_LayerWet", 1f);
            water.renderQueue = AfterTheWater;

            var cfg = AssetDatabase.LoadAssetAtPath<CurseGrowthConfig>(ConfigPath);
            if (cfg == null) AssetDatabase.CreateAsset(cfg = Fresh(), ConfigPath);
            var kit = Meshes(Art + "/Curse Growth.fbx");
            cfg.material = crystal;
            cfg.blades = Named(kit, "Curse_Blades_");
            cfg.shards = Named(kit, "Curse_Shards_");
            cfg.teeth = Named(kit, "Curse_Teeth_");
            cfg.spires = Named(kit, "Curse_Spires_");
            cfg.overgrowth = Overgrowth(report);
            EditorUtility.SetDirty(cfg);

            var layer = AssetDatabase.LoadAssetAtPath<CurseLayerConfig>(LayerConfigPath);
            if (layer == null) AssetDatabase.CreateAsset(layer = ScriptableObject.CreateInstance<CurseLayerConfig>(), LayerConfigPath);
            layer.tiles = Named(Meshes(Art + "/Curse Layer.fbx"), "Curse_Layer_");
            layer.land = land;
            layer.water = water;
            EditorUtility.SetDirty(layer);

            var over = AssetDatabase.LoadAssetAtPath<CurseSkinConfig>(SkinConfigPath);
            if (over == null)
            {
                AssetDatabase.CreateAsset(over = ScriptableObject.CreateInstance<CurseSkinConfig>(), SkinConfigPath);
                over.lookEvery = 0.5f;
                over.buildingReach = 5f;
                over.footSpacing = 1.6f;
                over.footShare = 0.7f;
                over.footSize = new Vector2(0.35f, 0.85f);
            }
            over.material = skin;
            EditorUtility.SetDirty(over);
            BillboardGrass(report);
            AssetDatabase.SaveAssets();
            EditorApplication.ExecuteMenuItem("Waning Border/Component Config/Rebuild Catalog");

            report.Append($"layer tiles {layer.tiles.Length}, blades {cfg.blades.Length}, shards {cfg.shards.Length}, teeth {cfg.teeth.Length}, spires {cfg.spires.Length}, overgrowth {cfg.overgrowth.Length}");
            Debug.Log(report.ToString());
        }

        static Material Instanced(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) { Debug.LogError("[CurseCrystal] shader not found: " + shaderName); return null; }
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(shader), path);
            m.shader = shader;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Terrain details take their shaders from a setting Unity shows nowhere.</summary>
        static void BillboardGrass(StringBuilder report)
        {
            var ours = Shader.Find(GrassShader);
            var settings = GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>();
            if (ours == null || settings == null) { Debug.LogError("[CurseCrystal] billboard grass not set: shader or URP Global Settings missing"); return; }
            var all = new SerializedObject(settings);
            var p = all.GetIterator();
            bool set = false;
            while (p.Next(true))
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference || p.name != "m_TerrainDetailGrassBillboard") continue;
                p.objectReferenceValue = ours;
                set = true;
            }
            all.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            report.Append(set ? "billboard grass set, " : "(m_TerrainDetailGrassBillboard not found in the URP Global Settings) ");
        }

        static CurseGrowthConfig Fresh()
        {
            var c = ScriptableObject.CreateInstance<CurseGrowthConfig>();
            c.bladeSpacing = 1.5f;
            c.bladeShare = 0.95f;
            c.bladeDrift = 6f;
            c.bladeWidth = new Vector2(1.00f, 1.23f);
            c.bladeHeight = new Vector2(0.50f, 1.25f);
            c.shardSpacing = 3.4f;
            c.shardShare = 0.40f;
            c.shardSize = new Vector2(0.85f, 1.60f);
            c.spireSpacing = 4.2f;
            c.spireShare = 0.62f;
            c.spireSize = new Vector2(0.45f, 1.05f);
            c.toothSize = 1f;
            c.sink = 0.03f;
            c.bigCastShadows = true;
            return c;
        }

        static List<Mesh> Meshes(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToList();

        static Mesh[] Named(List<Mesh> kit, string prefix) =>
            kit.Where(m => m.name.StartsWith(prefix, System.StringComparison.Ordinal)).OrderBy(m => m.name, System.StringComparer.Ordinal).ToArray();

        static CurseGrowthConfig.Overgrowth[] Overgrowth(StringBuilder report)
        {
            var grown = Meshes(Art + "/Savannah Rocks Curse.fbx").ToDictionary(m => m.name);
            var pairs = new List<CurseGrowthConfig.Overgrowth>();
            foreach (var file in new[] { "Savannah Rocks.fbx", "Savannah Shrubs.fbx" })
                foreach (var of in Meshes(SavannahKit + "/" + file).OrderBy(m => m.name, System.StringComparer.Ordinal))
                {
                    if (grown.TryGetValue(GrowsOn + of.name, out var growth)) pairs.Add(new CurseGrowthConfig.Overgrowth { of = of, growth = growth });
                    else report.Append($"(no crystal for {of.name}) ");
                }
            return pairs.ToArray();
        }

        static void Texture(string path)
        {
            var i = AssetImporter.GetAtPath(path) as TextureImporter;
            if (i == null) throw new FileNotFoundException("not imported as a texture", path);
            string before = EditorJsonUtility.ToJson(i);
            i.textureType = TextureImporterType.Default;
            i.sRGBTexture = false;
            i.alphaSource = TextureImporterAlphaSource.FromInput;
            i.alphaIsTransparency = false;
            i.mipmapEnabled = true;
            i.wrapMode = TextureWrapMode.Repeat;
            i.filterMode = FilterMode.Trilinear;
            i.anisoLevel = 8;
            i.maxTextureSize = 2048;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
            if (EditorJsonUtility.ToJson(i) != before) i.SaveAndReimport();
        }

        static void Model(string path)
        {
            var i = AssetImporter.GetAtPath(path) as ModelImporter;
            if (i == null) throw new FileNotFoundException("not imported as a model", path);
            string before = EditorJsonUtility.ToJson(i);
            i.materialImportMode = ModelImporterMaterialImportMode.None;
            i.animationType = ModelImporterAnimationType.None;
            i.importAnimation = false;
            i.importBlendShapes = false;
            i.importCameras = false;
            i.importLights = false;
            i.importNormals = ModelImporterNormals.Import;
            i.importTangents = ModelImporterTangents.None;
            i.meshCompression = ModelImporterMeshCompression.Off;
            i.generateSecondaryUV = false;      // UV1 and UV2 carry each spike's root
            i.isReadable = false;
            if (EditorJsonUtility.ToJson(i) != before) i.SaveAndReimport();
        }
    }
}
