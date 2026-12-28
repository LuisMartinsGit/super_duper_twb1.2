// CurseCreatureArtPass.cs
// EDITOR-ONLY: makes the curse's three creatures the game loads out of their art
// (docs/Design/Art_Direction.md § 6.13). Everything comes from Blender by
// tools/blender/curse/to_unity.py and lies in TechTree/Border/Units:
//
//   <Creature>/Art/<Creature>.fbx, Colour.png, Mask.png, Moves.bytes
//   CreatureLook/Art/Dart, Great, Burst, Chip (.fbx, Colour.png, Mask.png)    what they throw
//                                and what comes up where it lands; Great.fbx is the ball and its ring
//   creatures.csv (tools)        the box each has to fill
//
// What it does: sets the import settings, checks that every mesh arrived at the size and turn
// it was exported with, that each corner still knows its part and which way is out of it, and
// that the motions are whole; makes the materials (their numbers are written once and then
// tuned by hand), the three prefabs their SOs name, and, if there is none yet,
// CurseCreatures.asset.
//
// Re-runnable; run it after new art was exported. Reports to Temp/curse-creatures.txt.
// "Render Icons" then takes the three pictures the interface shows of them (Portraits.cs).

using System.Collections.Generic;
using System.IO;
using System.Text;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Data;
using TheWaningBorder.Rendering;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static TheWaningBorder.Core.Maps.EditorTools.PaintedMapKit;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class CurseCreatureArtPass
    {
        const string Home = "Assets/GameData/TechTree/Border/Units";
        const string Look = Home + "/CreatureLook";
        const string Plan = "tools/blender/curse";
        const string List = "creatures.csv";

        static readonly string[] Creatures = { "Crystalling", "Veilstinger", "Godsplinter" };        // in the order of CurseCreatureKind
        static readonly string[] Thrown = { "Dart", "Great", "Burst", "Chip" };

        /// <summary>What each does besides standing, walking, rising and dying.</summary>
        static readonly CreatureClip[][] Acts =
        {
            new[] { CreatureClip.Slash }, new[] { CreatureClip.Shoot, CreatureClip.Link }, new[] { CreatureClip.Bombard, CreatureClip.Ram, CreatureClip.Volley },
        };

        [MenuItem("Waning Border/Art/Curse Creatures: Import Art")]
        public static void Run() => Reported("Curse creatures", "curse-creatures.txt", Build);

        [MenuItem("Waning Border/Art/Curse Creatures: Render Icons")]
        public static void Icons()
        {
            const float yaw = 215f, pitch = 20f;
            foreach (var n in Creatures)
            {
                var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"{Home}/{n}/{n}.prefab"));
                go.hideFlags = HideFlags.HideAndDontSave;
                var r = go.GetComponent<MeshRenderer>();
                // In the light of a button and not of a match; a little of its own light gathered.
                var worn = new Material(r.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
                worn.SetFloat("_SkyShare", 1.05f);
                worn.SetFloat("_SunShare", 0.62f);
                r.sharedMaterial = worn;
                var block = new MaterialPropertyBlock();
                block.SetVector("_Own", new Vector4(0f, 0.45f, 1f, 0f));
                r.SetPropertyBlock(block);

                // The square that holds all of it, seen from there.
                Bounds b = r.bounds;
                var turn = Quaternion.Inverse(Quaternion.Euler(pitch, yaw, 0f));
                float half = 0f;
                for (int i = 0; i < 8; i++)
                {
                    var c = turn * Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1));
                    half = Mathf.Max(half, Mathf.Abs(c.x), Mathf.Abs(c.y));
                }
                half *= 0.86f;
                var square = new Bounds(b.center, new Vector3(half * 0.02f, half * 2f / 1.1f, half * 0.02f));
                TheWaningBorder.EditorTools.LegionaryShot.Shoot(square, yaw, pitch, 256, 256, $"Assets/Resources/UI/Icons/Units/{n}_L0.png", true, true);
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(worn);
            }
            AssetDatabase.Refresh();
            Debug.Log("[Curse creatures] icons rendered");
        }

        static bool Build(StringBuilder report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { report.AppendLine("FAILED: play mode"); return false; }

            var look = new PaintedMapKit(Look + "/Art", Plan);
            var kits = new Dictionary<string, PaintedMapKit>();
            foreach (var n in Creatures) kits[n] = new PaintedMapKit($"{Home}/{n}/Art", Plan);
            foreach (var n in Thrown) kits[n] = look;

            int changed = 0;
            var meshes = new Dictionary<string, Mesh>();
            foreach (var pair in kits)
            {
                bool creature = System.Array.IndexOf(Creatures, pair.Key) >= 0;
                string at = pair.Value.Kit + "/" + pair.Key;
                changed += pair.Value.ImportModel(pair.Key, false, false);
                changed += ImportTexture(at + " Colour.png", i => Sheet(i, true, creature ? 2048 : 512));
                changed += ImportTexture(at + " Mask.png", i => Sheet(i, false, creature ? 1024 : 256));
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(at + ".fbx"))
                    if (o is Mesh m) meshes[m.name] = m;
            }
            report.AppendLine($"import settings: {changed} file(s) set");
            if (!Sized(meshes, look, report)) return false;

            Material Paint(string name) => kits[name].Mat(name, "TWB/Curse/Creature", m =>
            {
                m.SetTexture("_Paint", AssetDatabase.LoadAssetAtPath<Texture2D>($"{kits[name].Kit}/{name} Colour.png"));
                m.SetTexture("_Mask", AssetDatabase.LoadAssetAtPath<Texture2D>($"{kits[name].Kit}/{name} Mask.png"));
                m.SetFloat("_Grows", name == "Burst" ? 1f : 0f);
            }, m =>
            {
                // From the approved pictures to the match's light and grade (measured on Moatwatch); the materials
                // keep what is tuned on them afterwards.
                if (name == "Godsplinter") m.SetVector("_Undo", new Vector4(1.16f, 1f, 0.86f, 0f));
                else if (System.Array.IndexOf(Creatures, name) >= 0) m.SetVector("_Undo", new Vector4(1.24f, 1.06f, 0.88f, 0f));
                if (name == "Crystalling") m.SetFloat("_SkyShare", 5.8f);
            });

            var kinds = new CurseCreaturesConfig.Kind[Creatures.Length];
            for (int i = 0; i < Creatures.Length; i++)
            {
                string n = Creatures[i];
                kinds[i].mesh = meshes[n];
                kinds[i].material = Paint(n);
                kinds[i].moves = AssetDatabase.LoadAssetAtPath<TextAsset>($"{kits[n].Kit}/{n} Moves.bytes");
                if (kinds[i].moves == null) { report.AppendLine($"FAILED: no motions for {n}"); return false; }
                if (!Whole(n, meshes[n], new CurseCreatureMoves(kinds[i].moves), Acts[i], report)) return false;
                Wear(n, (CurseCreatureKind)i, kinds[i], report);
            }

            Material light = look.Mat("Curse Light", "TWB/Curse/Light", m => { m.SetFloat("_Ground", 0f); m.SetFloat("_Test", (float)CompareFunction.LessEqual); });
            Material ground = look.Mat("Curse Light On The Ground", "TWB/Curse/Light", m => { m.SetFloat("_Ground", 1f); m.SetFloat("_Test", (float)CompareFunction.Always); });

            string path = Look + "/CurseCreatures.asset";
            bool made = AssetDatabase.LoadAssetAtPath<CurseCreaturesConfig>(path) == null;
            var cfg = ResourceNodeArtPass.Asset<CurseCreaturesConfig>(path);
            for (int i = 0; i < kinds.Length; i++)
            {
                kinds[i].stepsTurning = made ? new[] { 0.35f, 0.35f, 1.1f }[i] : cfg.kinds[i].stepsTurning;
                kinds[i].big = made ? new[] { 0.5f, 0.75f, 2f }[i] : cfg.kinds[i].big;
                kinds[i].breaksAt = made ? new[] { 0.55f, 0.72f, 1.12f }[i] : cfg.kinds[i].breaksAt;
                kinds[i].click = made ? new[] { new Vector3(0.62f, 1f, 0.62f), new Vector3(0.6f, 1f, 0.6f), new Vector3(0.42f, 0.75f, 0.45f) }[i] : cfg.kinds[i].click;
            }
            cfg.kinds = kinds;
            cfg.dart = meshes["Dart"];
            cfg.orb = meshes["Orb"];
            cfg.ring = meshes["Ring"];
            cfg.burst = meshes["Burst"];
            cfg.chip = meshes["Chip"];
            cfg.dartPaint = Paint("Dart");
            cfg.greatPaint = Paint("Great");
            cfg.burstPaint = Paint("Burst");
            cfg.chipPaint = Paint("Chip");
            cfg.light = light;
            cfg.ground = ground;
            if (made)
            {
                cfg.ice = new Color(0.40f, 0.90f, 1.00f);
                cfg.violet = new Color(0.60f, 0.34f, 1.00f);
                cfg.pale = new Color(0.80f, 0.92f, 1.00f);
                cfg.dust = new Color(0.30f, 0.30f, 0.36f);
                cfg.threads = 1f;
                cfg.beams = 1f;
                cfg.dusty = 1f;
                cfg.detailWithin = 70f;
                cfg.shake = 0.35f;
                cfg.shakeWithin = 70f;
            }
            EditorUtility.SetDirty(cfg);
            var catalog = AssetDatabase.LoadAssetAtPath<ComponentConfigCatalog>(ResourceNodeArtPass.CatalogPath);
            if (!catalog.configs.Contains(cfg))
            {
                catalog.configs.Add(cfg);
                EditorUtility.SetDirty(catalog);
            }
            report.AppendLine($"numbers: {(made ? "made" : "kept as they were tuned")}");
            AssetDatabase.SaveAssets();
            ComponentConfig.Invalidate();
            return true;
        }

        static void Sheet(TextureImporter i, bool colour, int size)
        {
            i.sRGBTexture = colour;
            i.alphaSource = TextureImporterAlphaSource.None;
            i.mipmapEnabled = true;
            i.streamingMipmaps = false;
            i.wrapMode = TextureWrapMode.Clamp;
            i.filterMode = FilterMode.Trilinear;
            i.anisoLevel = 4;
            i.maxTextureSize = size;
            i.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        /// <summary>Did every mesh arrive at the size and turn it was exported with?</summary>
        static bool Sized(Dictionary<string, Mesh> meshes, PaintedMapKit look, StringBuilder report)
        {
            int seen = 0, wrong = 0;
            foreach (var row in look.Rows(List))
            {
                seen++;
                if (!meshes.TryGetValue(row[0], out var mesh)) { wrong++; report.AppendLine("  mesh missing: " + row[0]); continue; }
                Vector3 min = new Vector3(F(row[1]), F(row[2]), F(row[3])), max = new Vector3(F(row[4]), F(row[5]), F(row[6]));
                int triangles = (int)mesh.GetIndexCount(0) / 3;
                bool ok = Mathf.Max((mesh.bounds.min - min).magnitude, (mesh.bounds.max - max).magnitude) < 0.02f && triangles == int.Parse(row[7]);
                report.AppendLine($"  {row[0]}: {mesh.vertexCount} corners, {triangles} triangles{(ok ? "" : $" - WRONG: {mesh.bounds.min} .. {mesh.bounds.max}, wants {min} .. {max} and {row[7]} triangles")}");
                if (!ok) wrong++;
            }
            report.AppendLine((wrong == 0 ? "" : "FAILED: ") + $"meshes: {seen} checked, {wrong} wrong");
            return wrong == 0;
        }

        /// <summary>Which part a corner belongs to and which way is out of it travel as texture coordinates, which no
        /// importer turns with the mesh. A corner lies near the joint of its part, and its face looks out.</summary>
        static bool Whole(string name, Mesh mesh, CurseCreatureMoves moves, CreatureClip[] acts, StringBuilder report)
        {
            using var all = MeshUtility.AcquireReadOnlyMeshData(mesh);
            int count = all[0].vertexCount, most = -1;
            using var at = new NativeArray<Vector3>(count, Allocator.TempJob);
            using var looks = new NativeArray<Vector3>(count, Allocator.TempJob);
            using var part = new NativeArray<Vector2>(count, Allocator.TempJob);
            using var xy = new NativeArray<Vector2>(count, Allocator.TempJob);
            using var z = new NativeArray<Vector2>(count, Allocator.TempJob);
            all[0].GetVertices(at);
            all[0].GetNormals(looks);
            all[0].GetUVs(1, part);
            all[0].GetUVs(3, xy);
            all[0].GetUVs(4, z);
            float near = 0f, mirrored = 0f, outward = 0f, turned = 0f;
            for (int i = 0; i < count; i++)
            {
                int p = Mathf.RoundToInt(part[i].x);
                most = Mathf.Max(most, p);
                if (p < 0 || p >= moves.Parts.Length) break;
                Vector3 joint = moves.Joints[p], way = new Vector3(xy[i].x, xy[i].y, z[i].x), m = new Vector3(-at[i].x, at[i].y, at[i].z);
                near += Vector3.Distance(at[i], joint) / count;
                mirrored += Vector3.Distance(m, joint) / count;
                outward += Vector3.Dot(looks[i], way) / count;
                turned += Vector3.Dot(looks[i], new Vector3(-way.x, way.y, way.z)) / count;
            }
            string lacks = "";
            foreach (var c in new List<CreatureClip>(acts) { CreatureClip.Stand, CreatureClip.Walk, CreatureClip.Rise, CreatureClip.Die })
                if (moves[c] == null || moves[c].Keys.Length != moves[c].Frames * moves.Parts.Length) lacks += " " + c;
            bool ok = most == moves.Parts.Length - 1 && near < mirrored && outward > 0.3f && outward > turned && lacks == "";
            report.AppendLine((ok ? "  " : "FAILED: ") + $"{name}: {moves.Parts.Length} parts, the highest a corner names is {most}; {near:F2} m from its joint ({mirrored:F2} m if mirrored); out of its piece {outward:F2} ({turned:F2} if mirrored)" +
                              (lacks == "" ? "" : "; lacks:" + lacks));
            return ok;
        }

        /// <summary>The prefab at the place the SO has always named, so that whoever refers to it still does.</summary>
        static void Wear(string name, CurseCreatureKind kind, in CurseCreaturesConfig.Kind look, StringBuilder report)
        {
            string path = $"{Home}/{name}/{name}.prefab";
            var go = new GameObject(name);
            Draw(go, look.mesh, look.material).shadowCastingMode = ShadowCastingMode.On;
            go.AddComponent<CurseCreatureView>().kind = kind;
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);

            var so = AssetDatabase.LoadAssetAtPath<UnitDefSO>($"{Home}/{name}/{name}.asset");
            if (so == null) throw new FileNotFoundException("no unit", name);
            if (so.prefab != prefab)
            {
                so.prefab = prefab;
                EditorUtility.SetDirty(so);
            }
            report.AppendLine($"  {path}");
        }
    }
}
