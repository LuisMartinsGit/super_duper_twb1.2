// SkillArtAuthor.cs
// Brings the art of the unit skills and of the arrows into the game (docs/Design/
// Art_Direction.md § 6.9, 6.11): the import settings of the files that
// tools/blender/unit_skills makes, the materials they are drawn with, and the
// places in UnitSkillVfx.asset and ProjectileVisualSystem.asset that point at them.
// The numbers in those two assets are not touched: they are the developer's.
//
//   Waning Border > Art > Units > Author Skill Effects And Arrows     after a new export
//
// A material that exists keeps its colours and its strengths. Everything here is
// one neon blue; to change it, change it in all of them (Recolour does).

using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Rendering;
using S = TheWaningBorder.EditorTools.ScoutModelAuthor;

namespace TheWaningBorder.EditorTools
{
    public static class SkillArtAuthor
    {
        const string Skills = "Assets/GameData/Art/Skills/", Arrows = "Assets/GameData/Art/Arrows/";
        const string SkillConfig = "Assets/GameSystems/Abilities/UnitSkills/UnitSkillVfx/UnitSkillVfx.asset";
        const string ShotConfig = "Assets/GameSystems/Rendering/Vfx/ProjectileVisualSystem.asset";
        const string Hologram = "TWB/Skills/Hologram", Energy = "TWB/Skills/Energy";
        const string Log = "Temp/skills/author.txt";

        /// <summary>In the order of SkillShape: the mesh in Unit Skills.fbx, its shader, which of Energy's kinds it is, and
        /// the middle that a shape of tiles flies apart from.</summary>
        static readonly (string mesh, string shader, int kind, Vector3 middle)[] Shapes =
        {
            ("Parry Shell",    Hologram, 0, Vector3.zero),
            ("Charge Wall",    Hologram, 0, new Vector3(0f, 1.0f, -0.8f)),
            ("Tower Shield",   Hologram, 0, new Vector3(0f, 0.95f, -0.8f)),
            ("Pavise",         Hologram, 0, new Vector3(0f, 0.8f, -0.8f)),
            ("Siege Screens",  Hologram, 0, new Vector3(0f, 0.6f, -1.6f)),
            ("Prow",           Energy,   0, Vector3.zero),
            ("Sweep",          Energy,   1, Vector3.zero),
            ("Wave",           Energy,   2, Vector3.zero),
            ("Orb",            Energy,   3, Vector3.zero),
            ("Arrow Glow",     Energy,   4, Vector3.zero),
            ("Gather",         Energy,   5, Vector3.zero),
            ("Ring",           Energy,   6, Vector3.zero),
            ("Sight",          Energy,   6, Vector3.zero),
            ("Lance",          Energy,   7, Vector3.zero),
            ("Flash",          Energy,   8, Vector3.zero),
        };

        [MenuItem("Waning Border/Art/Units/Author Skill Effects And Arrows")]
        public static void Author()
        {
            var log = new StringBuilder();
            try
            {
                Model(Skills + "Unit Skills.fbx");
                Model(Arrows + "Arrow.fbx");
                Marks(Skills + "Skill Marks.png");

                // The arrows.
                var arrow = Paint("Arrow", "TWB/Units/Arrow", m => m.SetFloat("_Shaft", 0.013f));
                var bolt = Paint("Bolt", "TWB/Units/Arrow", m => m.SetFloat("_Shaft", 0.018f));
                var ballista = Paint("Ballista Bolt", "TWB/Units/Arrow", m => m.SetFloat("_Shaft", BallistaBoltVisual.ShaftRadius));
                var streak = Paint("Arrow Shadow", "TWB/Units/ArrowShadow", null);
                var trail = Paint("Shot Trail", Energy, m => m.SetFloat("_Kind", 9f));
                var ball = Paint("Cannon Shot", "TWB/Units/Aether", null);

                // The skills.
                var meshes = AssetDatabase.LoadAllAssetsAtPath(Skills + "Unit Skills.fbx").OfType<Mesh>().ToDictionary(m => m.name);
                Mesh Of(string name) => meshes.TryGetValue(name, out var m) ? m : throw new InvalidOperationException("no mesh " + name + " among " + string.Join(", ", meshes.Keys));
                var ground = Material(Skills + "Skill Ground.mat", "TWB/Skills/Ground", m => m.SetTexture("_Marks", S.Tex(Skills + "Skill Marks.png")));
                var skills = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(SkillConfig));
                var list = skills.FindProperty("shapes");
                list.arraySize = Enum.GetValues(typeof(SkillShape)).Length;
                void Shape(SkillShape which, Mesh mesh, Material mat)
                {
                    var p = list.GetArrayElementAtIndex((int)which);
                    p.FindPropertyRelative("mesh").objectReferenceValue = mesh;
                    p.FindPropertyRelative("material").objectReferenceValue = mat;
                    log.AppendLine($"{which}: {mesh.name}, {mesh.vertexCount} vertices, {mesh.bounds}, {mat.shader.name}");
                }
                for (int i = 0; i < Shapes.Length; i++)
                {
                    var s = Shapes[i];
                    Shape((SkillShape)i, Of(s.mesh), Material(Skills + "Skill " + s.mesh + ".mat", s.shader, m =>
                    {
                        if (s.shader == Energy) m.SetFloat("_Kind", s.kind);
                        else m.SetVector("_Middle", s.middle);
                    }));
                }
                var shafts = AssetDatabase.LoadAllAssetsAtPath(Arrows + "Arrow.fbx").OfType<Mesh>().ToDictionary(m => m.name);
                Shape(SkillShape.Arrow, shafts["Arrow"], arrow);
                Shape(SkillShape.Streak, Flat(Arrows + "Arrow Shadow.asset"), streak);
                Shape(SkillShape.Fan, Of("Fan"), Material(Skills + "Skill Fan.mat", Energy, m => m.SetFloat("_Kind", 8f)));
                skills.FindProperty("ground").objectReferenceValue = ground;
                Saved(skills);

                var shots = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(ShotConfig));
                shots.FindProperty("arrow").objectReferenceValue = shafts["Arrow"];
                shots.FindProperty("bolt").objectReferenceValue = shafts["Bolt"];
                shots.FindProperty("arrowPaint").objectReferenceValue = arrow;
                shots.FindProperty("boltPaint").objectReferenceValue = bolt;
                shots.FindProperty("ballistaPaint").objectReferenceValue = ballista;
                shots.FindProperty("trail").objectReferenceValue = trail;
                shots.FindProperty("cannonPaint").objectReferenceValue = ball;
                Saved(shots);
                foreach (var m in shafts.Values) log.AppendLine($"{m.name}: {m.vertexCount} vertices, {m.bounds}");
                AssetDatabase.SaveAssets();
                SkillLight.Forget();

                foreach (var name in new[] { Hologram, Energy, "TWB/Skills/Ground", "TWB/Units/Arrow", "TWB/Units/ArrowShadow", "TWB/Units/Aether" })
                    Errors(Shader.Find(name), log);
                log.AppendLine("done");
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Directory.CreateDirectory(Path.GetDirectoryName(Log));
            File.WriteAllText(Log, log.ToString());
            Debug.Log("[SkillArtAuthor]\n" + log);
        }

        internal static void Errors(Shader shader, StringBuilder log)
        {
            if (shader == null) { log.AppendLine("a shader is missing"); return; }
            var told = ShaderUtil.GetShaderMessages(shader);
            log.AppendLine($"{shader.name}: {(ShaderUtil.ShaderHasError(shader) ? "HAS ERRORS" : "ok")}, {told.Length} messages");
            foreach (var t in told) log.AppendLine($"   {t.severity} {t.platform} {Path.GetFileName(t.file)}({t.line}): {t.message}");
        }

        static Material Paint(string name, string shader, Action<Material> set) => Material(Arrows + name + ".mat", shader, set);

        static Material Material(string path, string shader, Action<Material> set)
        {
            var m = S.Mat(path, shader);
            m.enableInstancing = true;
            set?.Invoke(m);
            return S.Save(m);
        }

        static void Saved(SerializedObject so)
        {
            if (so.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(so.targetObject);
            AssetDatabase.SaveAssetIfDirty(so.targetObject);
        }

        /// <summary>A metre by a metre, lying on the ground, across X and along Z.</summary>
        static Mesh Flat(string path)
        {
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;
            m = new Mesh
            {
                name = "Arrow Shadow",
                vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                triangles = new[] { 0, 2, 1, 1, 2, 3 },
            };
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void Model(string path)
        {
            var m = AssetImporter.GetAtPath(path) as ModelImporter ?? throw new FileNotFoundException(path);
            m.globalScale = 1f; m.useFileScale = true; m.bakeAxisConversion = false;     // Blender has turned the meshes already (bake_space_transform)
            m.importCameras = m.importLights = m.importVisibility = m.importBlendShapes = m.importAnimation = false;
            m.animationType = ModelImporterAnimationType.None;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.generateSecondaryUV = false;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.isReadable = false;
            m.SaveAndReimport();
        }

        static void Marks(string path)
        {
            var t = S.Texture(path);
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.None;
            t.mipmapEnabled = true; t.streamingMipmaps = false;
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 1; t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SaveAndReimport();
        }
    }
}
