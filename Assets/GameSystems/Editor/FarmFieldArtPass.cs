// FarmFieldArtPass.cs
// EDITOR-ONLY: makes what the game loads for the fields of Alanthor's Farms out
// of their art (docs/Design/Age_1_Alanthor.md § The Farm, "The field's look").
// The art comes from Blender (tools/blender/farm_fields) and lies in
// Civs/Alanthor/Buildings/Farm/Field:
//
//   <Land> Crops.fbx                 the tall crop and the low one, three versions
//                                    of each, and the same again from afar
//   Textures/<Land>/Crops.jpg        their painting, ripe; "Crops Young": green
//   Textures/<Land>/Crops Snow.jpg   the snow on them; "Lies": when it gets there
//                                    (red) and how much it hides (green)
//   Textures/<Land>/Soil.jpg         the earth in ridges; "Soil Shape": tilt, height
//   Textures/Soil Snow.png           the snow on it, on every land the same
//   Textures/Channel.jpg             the stone channels; "Channel Shape": tilt, water, all of it
//
// What it does: sets the import settings, checks that every mesh arrived at the
// size and turn it was exported with (fields.csv), makes the materials (their
// numbers are written once and then tuned by hand), and one FarmFieldSet a land
// and one FarmFieldWeatherSet a land and weather in Resources/FarmFields.
//
// Re-runnable; run it after new art was exported. A project that has the art and not
// yet the sets runs it by itself, once a session. Reports to Temp/farm-fields.txt.

using System.Collections.Generic;
using System.Text;
using TheWaningBorder.Rendering;
using UnityEditor;
using UnityEngine;
using static TheWaningBorder.Core.Maps.EditorTools.PaintedMapKit;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class FarmFieldArtPass
    {
        const string Home = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Farm/Field";
        const string Sets = "Assets/Resources/FarmFields";
        const int Versions = 3;

        static readonly PaintedMapKit _kit = new PaintedMapKit(Home, "tools/blender/farm_fields");
        static readonly NodeLand[] Lands = { NodeLand.Savannah, NodeLand.Forest, NodeLand.Citadel, NodeLand.Volcano };

        /// <summary>What a land's own ground does to what grows there: the light it throws on what stands upright, the mean of its map's
        /// ground paint (as for its resource nodes), and what it makes of dressed stone (as for a painted building).</summary>
        static (Vector4 bounce, Vector4 paint, Vector4 stone) Ground(NodeLand land)
        {
            switch (land)
            {
                case NodeLand.Savannah: return (new Vector4(0.36f, 0.265f, 0.19f), new Vector4(0.853f, 0.870f, 0.849f), new Vector4(1.12f, 1.00f, 0.88f));
                case NodeLand.Forest: return (new Vector4(0.55f, 0.50f, 0.39f), new Vector4(0.870f, 0.905f, 0.790f), new Vector4(0.96f, 1.00f, 0.97f));
                case NodeLand.Citadel: return (new Vector4(0.62f, 0.49f, 0.34f), new Vector4(0.867f, 0.891f, 0.787f), new Vector4(1.10f, 1.02f, 0.92f));
                default: return (new Vector4(0.46f, 0.37f, 0.26f), new Vector4(0.981f, 0.960f, 0.916f), new Vector4(0.90f, 0.92f, 0.96f));
            }
        }

        /// <summary>How the two crops of a land are sown and how they stand.</summary>
        static (FarmFieldSet.Crop tall, FarmFieldSet.Crop low) Sown(NodeLand land)
        {
            FarmFieldSet.Crop Crop(float spacing, bool alongRow, float wind, float lies) => new FarmFieldSet.Crop { spacing = spacing, alongRow = alongRow, wind = wind, lies = lies };
            var corn = Crop(0.34f, false, 1f, 1f);
            switch (land)
            {
                case NodeLand.Savannah: return (Crop(0.46f, false, 0.8f, 1f), Crop(0.90f, true, 0.12f, 0.55f));     // sorghum, melons
                case NodeLand.Forest: return (corn, Crop(0.58f, false, 0.06f, 0.50f));                               // corn, cabbages
                case NodeLand.Citadel: return (corn, Crop(0.94f, true, 0.12f, 0.55f));                               // corn, pumpkins
                default: return (corn, Crop(0.86f, true, 0.16f, 0.65f));                                             // corn, vines
            }
        }

        [MenuItem("Waning Border/Art/Farm Fields: Import Art And Build Sets")]
        public static void Run() => Reported("Farm fields", "farm-fields.txt", Build);

        [InitializeOnLoadMethod]
        static void RunWhereMissing() => EditorApplication.delayCall += () =>
        {
            const string Tried = "TWB.FarmFieldArtPass.Tried";
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(Tried, false)) return;
            if (AssetDatabase.LoadAssetAtPath<FarmFieldSet>($"{Sets}/{NodeLand.Forest}.asset") != null) return;
            SessionState.SetBool(Tried, true);
            Run();
        };

        static bool Build(StringBuilder report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { report.AppendLine("FAILED: play mode"); return false; }

            var models = System.Array.ConvertAll(Lands, l => $"{l} Crops");
            int changed = 0;
            foreach (var n in models) changed += _kit.ImportModel(n, false, false);
            foreach (var land in Lands)
            {
                changed += Painting($"{land}/Crops.jpg", true) + Painting($"{land}/Crops Young.jpg", true);
                changed += Painting($"{land}/Crops Snow.jpg", true) + Painting($"{land}/Crops Snow Lies.jpg", false);
                changed += Tiles($"{land}/Soil.jpg", true, false) + Tiles($"{land}/Soil Shape.jpg", false, false);
            }
            changed += Tiles("Soil Snow.png", true, true) + Tiles("Channel.jpg", true, false) + Tiles("Channel Shape.png", false, true);
            report.AppendLine($"import settings: {changed} file(s) set");

            var meshes = _kit.LoadMeshes(models, report, out bool sized, ("fields.csv", 1));
            if (!sized) return false;

            MapAssetFolders.Ensure(Sets);
            foreach (var land in Lands)
            {
                MakeSet(land, meshes);
                MakeSnow(land);
            }
            report.AppendLine($"sets: {Lands.Length} lands in {Sets}, each clear and in snow");
            AssetDatabase.SaveAssets();
            return true;
        }

        // ─── Import ───────────────────────────────────────────────────────

        static int Painting(string file, bool colour) => ImportTexture(_kit.Tex(file), i =>
        {
            i.sRGBTexture = colour;
            i.alphaSource = TextureImporterAlphaSource.None;
            i.wrapMode = TextureWrapMode.Clamp;
            i.filterMode = FilterMode.Trilinear;
            i.anisoLevel = 4;
            i.maxTextureSize = 1024;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
        });

        static int Tiles(string file, bool colour, bool alpha) => ImportTexture(_kit.Tex(file), i =>
        {
            i.sRGBTexture = colour;
            i.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            i.wrapMode = TextureWrapMode.Repeat;
            i.filterMode = FilterMode.Trilinear;
            i.anisoLevel = 8;
            i.maxTextureSize = 1024;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
        });

        // ─── Sets ─────────────────────────────────────────────────────────

        static T Asset<T>(string path, out bool made) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            made = asset == null;
            if (!made) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Mesh[] Kind(NodeLand land, string which, bool far, Dictionary<string, Mesh> meshes)
        {
            var all = new Mesh[Versions];
            for (int v = 0; v < all.Length; v++) all[v] = meshes[$"{land} {which} {"ABC"[v]}{(far ? " far" : "")}"];
            return all;
        }

        static void MakeSet(NodeLand land, Dictionary<string, Mesh> meshes)
        {
            var ground = Ground(land);
            var set = Asset<FarmFieldSet>($"{Sets}/{land}.asset", out bool made);
            if (made) (set.tall, set.low) = Sown(land);
            set.tall.near = Kind(land, "Tall", false, meshes);
            set.tall.far = Kind(land, "Tall", true, meshes);
            set.low.near = Kind(land, "Low", false, meshes);
            set.low.far = Kind(land, "Low", true, meshes);
            set.crops = _kit.Mat($"{land} Crops", "TheWaningBorder/FarmCrop", m =>
            {
                m.SetTexture("_BaseMap", _kit.Texture($"{land}/Crops.jpg"));
                m.SetTexture("_YoungMap", _kit.Texture($"{land}/Crops Young.jpg"));
            }, m => m.SetVector("_Bounce", ground.bounce * 0.8f));
            set.soil = _kit.Mat($"{land} Soil", "TheWaningBorder/FarmSoil", m =>
            {
                m.SetTexture("_BaseMap", _kit.Texture($"{land}/Soil.jpg"));
                m.SetTexture("_ShapeMap", _kit.Texture($"{land}/Soil Shape.jpg"));
                m.SetTexture("_KerbMap", _kit.Texture("Channel.jpg"));
                m.SetTexture("_KerbShapeMap", _kit.Texture("Channel Shape.png"));
            }, m =>
            {
                m.SetVector("_Paint", ground.paint);
                m.SetVector("_Stone", ground.stone);
            });
            EditorUtility.SetDirty(set);
        }

        static void MakeSnow(NodeLand land)
        {
            var set = Asset<FarmFieldWeatherSet>($"{Sets}/{land} {NodeWeather.Snow}.asset", out bool made);
            set.cropsPaint = _kit.Texture($"{land}/Crops Snow.jpg");
            set.cropsArrival = _kit.Texture($"{land}/Crops Snow Lies.jpg");
            set.soilPaint = _kit.Texture("Soil Snow.png");
            if (made) set.bounce = new Vector3(0.84f, 1.00f, 1.34f);          // as for the resource nodes
            EditorUtility.SetDirty(set);
        }
    }
}
