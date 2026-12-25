// LedgerHeroAuthor.cs
// Builds LedgerHero.prefab from the files in the Ledger's Art/ folder and points
// Ledger.asset at it.
//
//   Waning Border > Art > Units > Author Ledger Hero
//
// Run it after a re-export: it sets the import settings again (Blender's export
// resets them), rebuilds the prefab and measures the pieces it falls into. Values
// tuned on the three materials are kept.
//
// The import settings are set HERE and not in an AssetPostprocessor on purpose: a
// new OnPreprocessModel / OnPreprocessTexture class changes the import hash of
// every model and texture in the project, and Unity then imports them all again.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static class LedgerHeroAuthor
    {
        const string Dir = "Assets/GameData/TechTree/Civs/Alanthor/Units/Ledger/";
        const string Art = Dir + "Art/";
        const string Model = Art + "LedgerHero.fbx";
        public const string Prefab = Dir + "LedgerHero.prefab";
        const string Report = "Temp/ledger-hero/author.txt";

        /// <summary>The model is authored at its size in the game, two and a half soldiers tall. Heroes are
        /// drawn eliteScale larger than their prefab (UnitWorldScale.asset); this takes that back.</summary>
        const float RootScale = 0.85f;

        /// <summary>Share of the screen height the 7.5 m bounds must fill before the full model shows.
        /// Quality's LOD bias multiplies it; at 2 (PC) that is a little closer in than the starting zoom.</summary>
        const float FullModelAbove = 0.7f;

        /// <summary>What it falls into: each of these bones with everything below it that is not in the list.</summary>
        static readonly string[] Pieces = new[] { "lower", "turret", "torso", "crystal", "book", "ribbon1" }
            .Concat(Enumerable.Range(0, 5).SelectMany(i => new[] { $"leg{i}_hip", $"leg{i}_tibia", $"leg{i}_tarsus" }))
            .Concat(new[] { "L", "R" }.SelectMany(s => new[]
                { $"cover_{s}", $"page1_{s}", $"page2_{s}", $"page3_{s}", $"page4_{s}", $"cog_{s}", $"cogb_{s}", $"cogc_{s}", $"upperarm_{s}", $"forearm_{s}" }))
            .ToArray();

        [MenuItem("Waning Border/Art/Units/Author Ledger Hero")]
        public static void Author()
        {
            var log = new StringBuilder();
            try { Build(log); }
            catch (System.Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report, log.ToString());
            Debug.Log("[LedgerHeroAuthor]\n" + log);
        }

        static void Build(StringBuilder log)
        {
            ImportTexture("Ledger_Albedo", true);
            foreach (string mask in new[] { "Ledger_Glow", "Ledger_Mask", "Ledger_Runes", "Ledger_Screen" }) ImportTexture(mask, false);
            ImportModel();

            var body = Mat("LedgerBody", "TWB/Ledger/Body");
            var runes = Mat("LedgerRunes", "TWB/Ledger/Runes");
            var screen = Mat("LedgerScreen", "TWB/Ledger/Runes");
            body.SetTexture("_BaseMap", Tex("Ledger_Albedo"));
            body.SetTexture("_GlowMap", Tex("Ledger_Glow"));
            body.SetTexture("_MaskMap", Tex("Ledger_Mask"));
            runes.SetTexture("_BaseMap", Tex("Ledger_Runes"));
            screen.SetTexture("_BaseMap", Tex("Ledger_Screen"));
            foreach (var m in new[] { body, runes, screen }) { EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); }
            foreach (string shader in new[] { "TWB/Ledger/Body", "TWB/Ledger/Runes" }) Messages(shader, log);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            try
            {
                go.name = "LedgerHero";
                go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var all = go.GetComponentsInChildren<Transform>(true);
                Transform Bone(string n) => all.FirstOrDefault(t => t.name == n) ?? throw new System.InvalidOperationException("no bone " + n);
                var skins = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                SkinnedMeshRenderer Skin(string n) => skins.FirstOrDefault(s => s.name == n) ?? throw new System.InvalidOperationException("no mesh " + n);

                foreach (var s in skins)
                {
                    bool isScreen = s.name == "Ledger_Screen", hologram = isScreen || s.name == "Ledger_Runes";
                    s.sharedMaterial = isScreen ? screen : hologram ? runes : body;
                    s.rootBone = Bone("root");                  // stays on the ground, so the bounds never tilt or turn
                    s.localBounds = new Bounds(new Vector3(0f, 1.9f, 0f), new Vector3(7.5f, 5f, 7.5f));
                    s.updateWhenOffscreen = false;
                    s.skinnedMotionVectors = false;
                    s.quality = SkinQuality.Bone2;              // one bone a vertex, two on the ribbon
                    if (hologram) { s.shadowCastingMode = ShadowCastingMode.Off; s.receiveShadows = false; }
                    if (isScreen) s.enabled = false;            // LedgerRig shows it while it works
                    log.AppendLine($"{s.name}: {s.sharedMesh.vertexCount} vertices, {s.sharedMesh.triangles.Length / 3} triangles, {s.bones.Length} bones, mesh bounds {s.sharedMesh.bounds}");
                }

                // Unity makes the group from the _LOD0 / _LOD1 names.
                var group = go.GetComponentInChildren<LODGroup>(true);
                if (group == null) group = go.AddComponent<LODGroup>();
                group.SetLODs(new[]
                {
                    new LOD(FullModelAbove, new Renderer[] { Skin("Ledger_LOD0") }),
                    new LOD(0.005f, new Renderer[] { Skin("Ledger_LOD1") }),
                });
                group.RecalculateBounds();

                // LedgerRig poses the bones. With no Animator the spawn system also leaves UnitAnimationSync off.
                foreach (var a in go.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);

                var lamp = new GameObject("Core light").AddComponent<Light>();
                lamp.transform.SetParent(Bone("socket_core"), false);
                lamp.type = LightType.Point; lamp.range = 7f; lamp.shadows = LightShadows.None; lamp.enabled = false;

                var rig = go.AddComponent<LedgerRig>();
                rig.coreLight = lamp;
                rig.Capture();
                go.AddComponent<LedgerHero>().parts = Measure(Skin("Ledger_LOD0"), Bone, log);

                go.transform.localScale = Vector3.one * RootScale;
                var saved = PrefabUtility.SaveAsPrefabAsset(go, Prefab);

                var so = AssetDatabase.LoadMainAssetAtPath(Dir + "Ledger.asset");
                var ser = new SerializedObject(so);
                var field = ser.FindProperty("prefab");
                log.AppendLine($"Ledger.asset prefab: {(field.objectReferenceValue != null ? field.objectReferenceValue.name : "none")} -> {saved.name}");
                field.objectReferenceValue = saved;
                ser.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssetIfDirty(so);
            }
            finally { Object.DestroyImmediate(go); }
            log.AppendLine("done");
        }

        // ── what it falls into ────────────────────────────────────────────

        static LedgerHero.Part[] Measure(SkinnedMeshRenderer skin, System.Func<string, Transform> bone, StringBuilder log)
        {
            var pieces = Pieces.Select(bone).ToArray();
            var owner = skin.bones.Select(b => { while (b != null && System.Array.IndexOf(pieces, b) < 0) b = b.parent; return System.Array.IndexOf(pieces, b); }).ToArray();
            var mesh = skin.sharedMesh;                         // the editor reads any mesh, Read/Write or not
            var verts = mesh.vertices; var weights = mesh.boneWeights; var bind = mesh.bindposes;
            var toWorld = skin.bones.Select((b, i) => b.localToWorldMatrix * bind[i]).ToArray();
            var min = pieces.Select(_ => Vector3.one * float.MaxValue).ToArray();
            var max = pieces.Select(_ => Vector3.one * float.MinValue).ToArray();
            for (int v = 0; v < verts.Length; v++)
            {
                int b = weights[v].boneIndex0, p = owner[b];
                if (p < 0) continue;
                Vector3 at = pieces[p].InverseTransformPoint(toWorld[b].MultiplyPoint3x4(verts[v]));
                min[p] = Vector3.Min(min[p], at); max[p] = Vector3.Max(max[p], at);
            }
            var parts = new List<LedgerHero.Part>();
            for (int p = 0; p < pieces.Length; p++)
            {
                if (min[p].x > max[p].x) { log.AppendLine("no geometry on piece " + pieces[p].name); continue; }
                parts.Add(new LedgerHero.Part { bone = pieces[p], centre = (min[p] + max[p]) * 0.5f, size = max[p] - min[p] });
            }
            log.AppendLine($"{parts.Count} pieces to fall into");
            return parts.ToArray();
        }

        // ── files ─────────────────────────────────────────────────────────

        static void ImportModel()
        {
            var m = AssetImporter.GetAtPath(Model) as ModelImporter;
            if (m == null) throw new FileNotFoundException(Model);
            m.globalScale = 1f;
            m.useFileScale = true;
            m.importCameras = false;
            m.importLights = false;
            m.importVisibility = false;
            m.importBlendShapes = false;
            m.isReadable = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;      // no normal map
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.Generic;
            m.optimizeGameObjects = false;                      // LedgerRig needs every bone as a Transform
            m.optimizeBones = false;                            // the sockets and foot markers carry no vertices
            var clips = m.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                c.loopTime = c.name == "idle" || c.name == "scuttle" || c.name == "operate";
            }
            m.clipAnimations = clips;
            m.SaveAndReimport();
        }

        static void ImportTexture(string name, bool colour)
        {
            var t = AssetImporter.GetAtPath(Art + name + ".png") as TextureImporter;
            if (t == null) throw new FileNotFoundException(Art + name + ".png");
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = colour;                             // the others are masks, not pictures
            t.alphaSource = TextureImporterAlphaSource.None;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SaveAndReimport();
        }

        static Material Mat(string name, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException("no shader " + shaderName);
            string path = Art + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Art + name + ".png");

        static void Messages(string shaderName, StringBuilder log)
        {
            var shader = Shader.Find(shaderName);
            var messages = ShaderUtil.GetShaderMessages(shader);
            log.AppendLine($"{shaderName}: supported {shader.isSupported}, {messages.Length} message(s)");
            foreach (var m in messages) log.AppendLine($"  {m.severity} {m.file}:{m.line} {m.message} ({m.platform})");
        }
    }
}
