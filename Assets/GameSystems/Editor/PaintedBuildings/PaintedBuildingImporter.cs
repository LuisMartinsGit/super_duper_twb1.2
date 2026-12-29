// PaintedBuildingImporter.cs
// EDITOR-ONLY: a .twbbuilding file becomes a PaintedBuildingModel with its mesh,
// tables and flames inside (docs/Design/Art_Direction.md § 6.8). The files come
// from Blender by way of tools/blender/painted_buildings; the prefabs that use
// them are made by PaintedBuildingPass.

using System.IO;
using TheWaningBorder.Rendering;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    [ScriptedImporter(2, "twbbuilding")]
    public sealed class PaintedBuildingImporter : ScriptedImporter
    {
        /// <summary>Kept in main memory: only the palisade, whose pieces are bent along the wall when it is built (WallArtMesh).</summary>
        public bool readable;

        public override void OnImportAsset(AssetImportContext ctx)
        {
            var file = PaintedBuildingFile.Read(File.ReadAllBytes(ctx.assetPath));
            var model = ScriptableObject.CreateInstance<PaintedBuildingModel>();
            model.id = Path.GetFileNameWithoutExtension(ctx.assetPath);
            model.name = model.id;

            var raw = PaintedBuildingMesh.Assemble(file, "", PaintedBuildingMesh.Use.Standing);
            model.body = PaintedBuildingMesh.Make(raw, model.id + " body", PaintedBuildingMesh.Room, true);
            model.height = raw.High.z;
            PaintedBuildingShape.Measure(raw, model);
            var lamps = file.Numbers("lamps");
            var table = PaintedBuildingMesh.Table(file, lamps, out int height);
            model.pieces = PaintedBuildingMesh.Texels(model.id + " pieces", PaintedBuildingMesh.TableWidth, height, table, false);
            model.ground = PaintedBuildingMesh.GroundPicture(model.id + " ground", file.Whole("ring"), file.Whole("shade"), 0, false);
            model.flames = PaintedBuildingMesh.Flames(model.id + " flames", file.Numbers("flames"));
            model.top = file.Numbers("top")[0];
            model.lamps = new PaintedBuildingModel.Lamp[lamps.Length / 7];
            for (int i = 0; i < model.lamps.Length; i++)
                model.lamps[i] = new PaintedBuildingModel.Lamp
                {
                    place = PaintedBuildingMesh.FromOwn(new Vector3(lamps[i * 7], lamps[i * 7 + 1], lamps[i * 7 + 2])),
                    light = new Vector3(lamps[i * 7 + 3], lamps[i * 7 + 4], lamps[i * 7 + 5]),
                    reach = lamps[i * 7 + 6],
                };

            if (!readable) ForgetInMainMemory(model.body);
            ForgetInMainMemory(model.pieces);
            ForgetInMainMemory(model.ground);
            ctx.AddObjectToAsset("model", model);
            ctx.SetMainObject(model);
            ctx.AddObjectToAsset("body", model.body);
            ctx.AddObjectToAsset("pieces", model.pieces);
            ctx.AddObjectToAsset("ground", model.ground);
            if (model.flames != null)
            {
                ForgetInMainMemory(model.flames);
                ctx.AddObjectToAsset("flames", model.flames);
            }
        }

        /// <summary>Saved as a mesh or texture only the graphics card keeps.</summary>
        private static void ForgetInMainMemory(Object made)
        {
            var saved = new SerializedObject(made);
            var flag = saved.FindProperty("m_IsReadable");
            if (flag == null) return;
            if (flag.propertyType == SerializedPropertyType.Boolean) flag.boolValue = false; else flag.intValue = 0;
            saved.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
