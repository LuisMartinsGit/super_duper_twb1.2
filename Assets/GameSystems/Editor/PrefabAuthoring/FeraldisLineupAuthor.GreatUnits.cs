// FeraldisLineupAuthor.GreatUnits.cs
// The five Feraldis great units as playable prefabs, plus the Blood Pool
// (docs/Design/Age_1_Feraldis.md, amendment 2026-12-20). The three machines are
// the lineup's models with wheels, arm and bolts that move; the two giants keep
// their animated rigs. Each prefab is set on its SO.
//
//   Waning Border > Art > Units > Author Feraldis Great Units
//
// Pieces are merged into one mesh per material, upgrade path and moving part,
// saved in <Unit>Meshes.asset beside the prefab. Every run rebuilds everything.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Data;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static partial class FeraldisLineupAuthor
    {
        const string Fer = "Assets/GameData/TechTree/Civs/Feraldis/Buildings/";
        const string Pool = Fer + "BloodPool/";
        const string Temple = "Assets/GameData/TechTree/Age0/Buildings/TempleOfRidan/TempleOfRidan";
        /// <summary>The giants' weapons and walk: the Barrow Reaver's controller.</summary>
        const string Walk = Reaver + "BarrowReaver.asset";
        /// <summary>Path worn while nothing is fitted.</summary>
        const string Plain = "Plain";

        /// <summary>A lineup path and the bindings (Rituals.asset) that show it.</summary>
        static readonly Dictionary<string, string[]> Shown = new Dictionary<string, string[]>
        {
            { Plain, new string[0] },
            { "Rate of fire", new[] { "Rain" } }, { "Bleed", new[] { "Barbs" } }, { "Fire", new[] { "Pitch" } },
            { "Buff", new[] { "Banner" } }, { "Debuff", new[] { "Dread" } }, { "Heavy cavalry", new[] { "Juggernaut" } },
            { "Walls", new[] { "Breaker" } }, { "Armies", new[] { "Harvester" } },
            { "Butcher", new[] { "Butcher" } }, { "Bulwark", new[] { "Bulwark" } },
            { "Axes", new[] { "Butcher", "Bulwark" } }, { "Bows", new[] { "Rain", "Barbs", "Pitch" } },
            { "Drums", new[] { "Banner", "Dread", "Juggernaut" } }, { "Boulder", new[] { "Breaker", "Harvester" } },
            { "Rebuke", null },
        };

        [MenuItem("Waning Border/Art/Units/Author Feraldis Great Units")]
        public static void AuthorGreatUnits()
        {
            _log = new System.Text.StringBuilder();
            Materials();
            // A solid cloth swatch, so UnitPlayerColor finds it and swaps the hue.
            string swatch = Dir + "LineupPlayerCloth_Swatch.asset";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(swatch);
            if (tex == null)
            {
                tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var px = new Color32[16];
                for (int i = 0; i < 16; i++) px[i] = new Color32(26, 66, 200, 255);
                tex.SetPixels32(px);
                tex.Apply();
                AssetDatabase.CreateAsset(tex, swatch);
            }
            _cloth.SetTexture("_BaseMap", tex);
            _cloth.SetColor("_BaseColor", Color.white);

            Great("WarHall", "UndeadBerserker", LiveBerserker, null);
            Great("HallOfAxes", "ArrowEngine", ArrowEngine, null);
            Great("Pasture", "MechanicalChariot", Chariot, null);
            Great("SiegeYard", "SiegeEngine", SiegeEngine, "Arm");
            Great("FiendstoneKeep", "SpecialGiant", LiveGiant, null);
            BloodPool();
            AssetDatabase.SaveAssets();
            Debug.Log("[FeraldisGreatUnits] done. " + _log);
        }

        static void Great(string building, string name, System.Action<Transform> make, string arm)
        {
            string dir = Fer + building + "/Units/" + name + "/";
            var root = new GameObject(name);
            _path = null;
            _pieces = new List<GameObject>();
            try
            {
                make(root.transform);
                var paths = Merge(dir + name + "Meshes.asset");

                var v = root.AddComponent<BoundVisual>();
                var sets = new List<BoundPieces>();
                foreach (var p in paths) sets.Add(new BoundPieces { binding = Bindings(p.Key), pieces = p.Value.ToArray() });
                foreach (var p in paths)
                    foreach (var go in p.Value) go.SetActive(p.Key == Plain || p.Key == "Rebuke");
                v.sets = sets.ToArray();
                var glow = new List<Renderer>();
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    if (r.sharedMaterial == _rune || (r.sharedMaterial != null && r.sharedMaterial.name == "BarrowRune")) glow.Add(r);
                v.glowing = glow.ToArray();
                v.strength = 0.4f;
                // The Reaver's effects were drawn for its own scale.
                var fx = new GameObject("Effects").transform;
                fx.SetParent(root.transform, false);
                fx.localScale = Vector3.one * 2.05f;
                BarrowReaverAuthor.Effects(fx, v);
                root.AddComponent<UnitPlayerColor>();

                var wheels = new List<Transform>();
                var radii = new List<float>();
                Transform throwing = null;
                GameObject loaded = null;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("Wheel_")) { wheels.Add(t); radii.Add(float.Parse(t.name.Substring(6), System.Globalization.CultureInfo.InvariantCulture)); }
                    if (t.name == arm) throwing = t;
                    if (t.name == "Loaded") loaded = t.gameObject;
                }
                if (wheels.Count > 0)
                {
                    var m = root.AddComponent<GreatEngineVisual>();
                    m.wheels = wheels.ToArray();
                    m.radii = radii.ToArray();
                    m.arm = throwing;
                    m.throwDegrees = 120f;
                    m.loaded = loaded;
                }
                Wire(dir + name + ".asset", PrefabUtility.SaveAsPrefabAsset(root, dir + name + ".prefab"));
            }
            finally { Object.DestroyImmediate(root); _pieces = null; }
        }

        /// <summary>The ids that show a path, every rank of it, as BoundVisual reads them.</summary>
        static string Bindings(string path)
        {
            var of = Shown[path];
            if (of == null) return "RuneOfRebuke";
            if (of.Length == 0) return "";
            var ids = new List<string>();
            foreach (var b in of) for (int i = 1; i <= 3; i++) ids.Add(b + "_" + i);
            return string.Join("|", ids);
        }

        static void Wire(string so, GameObject prefab)
        {
            var s = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(so));
            s.FindProperty("prefab").objectReferenceValue = prefab;
            s.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── merging ───────────────────────────────────────────────────────

        static List<GameObject> _pieces;

        /// <summary>Merge every piece into one mesh per parent, path and material.
        /// Returns what each path is made of.</summary>
        static Dictionary<string, List<GameObject>> Merge(string assetPath)
        {
            var paths = new Dictionary<string, List<GameObject>>();
            var groups = new Dictionary<(Transform, string, Material), List<(Mesh, int, Matrix4x4)>>();
            foreach (var go in _pieces)
            {
                if (go == null) continue;
                var parent = go.transform.parent;
                int cut = go.name.IndexOf('|');
                string path = cut > 0 ? go.name.Substring(0, cut) : null;
                if (go.GetComponent<ParticleSystem>() != null) { Add(paths, path, go); continue; }
                foreach (var f in go.GetComponentsInChildren<MeshFilter>())
                {
                    var r = f.GetComponent<MeshRenderer>();
                    if (r == null || !r.enabled || f.sharedMesh == null || f.name.Contains("_LOD1") || f.name.Contains("_LOD2") || f.name.Contains("_LOD3")) continue;
                    for (int s = 0; s < Mathf.Min(f.sharedMesh.subMeshCount, r.sharedMaterials.Length); s++)
                    {
                        var key = (parent, path, r.sharedMaterials[s]);
                        if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<(Mesh, int, Matrix4x4)>();
                        list.Add((f.sharedMesh, s, parent.worldToLocalMatrix * f.transform.localToWorldMatrix));
                    }
                }
            }
            var old = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            foreach (var o in old) if (!AssetDatabase.IsMainAsset(o)) Object.DestroyImmediate(o, true);
            bool first = old.Length == 0;
            int n = 0;
            foreach (var g in groups)
            {
                var mesh = Join(g.Value);
                mesh.name = (g.Key.Item2 ?? "Body") + "_" + g.Key.Item3.name + "_" + n++;
                if (first) { AssetDatabase.CreateAsset(new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) }, assetPath); first = false; }
                AssetDatabase.AddObjectToAsset(mesh, assetPath);
                var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = g.Key.Item3;
                go.transform.SetParent(g.Key.Item1, false);
                if (g.Key.Item2 != null) Add(paths, g.Key.Item2, go);
            }
            foreach (var go in _pieces)
                if (go != null && go.GetComponent<ParticleSystem>() == null) Object.DestroyImmediate(go);
            _log.AppendLine(Path.GetFileName(assetPath) + ": " + _pieces.Count + " pieces in " + n + " meshes");
            return paths;
        }

        static void Add(Dictionary<string, List<GameObject>> paths, string path, GameObject go)
        {
            if (!paths.TryGetValue(path, out var list)) paths[path] = list = new List<GameObject>();
            list.Add(go);
        }

        /// <summary>Mesh.CombineMeshes refuses the packs' unreadable meshes; this reads them through the editor.</summary>
        static Mesh Join(List<(Mesh mesh, int sub, Matrix4x4 at)> parts)
        {
            var pos = new List<Vector3>(); var nor = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            foreach (var p in parts)
                using (var data = MeshUtility.AcquireReadOnlyMeshData(p.mesh))
                {
                    var d = data[0];
                    int count = d.vertexCount, start = pos.Count;
                    var va = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp);
                    var na = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.Temp);
                    var ua = new Unity.Collections.NativeArray<Vector2>(count, Unity.Collections.Allocator.Temp);
                    d.GetVertices(va);
                    if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal)) d.GetNormals(na);
                    if (d.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0)) d.GetUVs(0, ua);
                    var ix = new Unity.Collections.NativeArray<int>(d.GetSubMesh(p.sub).indexCount, Unity.Collections.Allocator.Temp);
                    d.GetIndices(ix, p.sub);
                    var turn = p.at.inverse.transpose;
                    bool flip = p.at.determinant < 0f;
                    var map = new Dictionary<int, int>();
                    for (int i = 0; i < ix.Length; i += 3)
                        for (int c = 0; c < 3; c++)
                        {
                            int v = ix[i + (flip ? 2 - c : c)];
                            if (!map.TryGetValue(v, out int to))
                            {
                                map[v] = to = pos.Count;
                                pos.Add(p.at.MultiplyPoint3x4(va[v]));
                                nor.Add(turn.MultiplyVector(na[v]).normalized);
                                uv.Add(ua[v]);
                            }
                            tri.Add(to);
                        }
                    va.Dispose(); na.Dispose(); ua.Dispose(); ix.Dispose();
                }
            var m = new Mesh { indexFormat = pos.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(pos); m.SetNormals(nor); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            return m;
        }

        // ── the two giants on living rigs ─────────────────────────────────

        static void LiveBerserker(Transform root)
        {
            var body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Reaver + "BarrowReaver.prefab"), root);
            body.name = "Body";
            body.transform.localScale *= 1.18f;
            var v = body.GetComponent<BoundVisual>();
            var keep = new Dictionary<string, string> { { "HookedAxes", "Butcher" }, { "ThornedIron", "Butcher" }, { "GravePlate", "Bulwark" }, { "RuneMaul", "Bulwark" } };
            foreach (var s in v.sets)
                foreach (var p in s.pieces)
                {
                    if (p == null) continue;
                    if (!keep.TryGetValue(s.binding, out string path)) { Object.DestroyImmediate(p); continue; }
                    p.SetActive(true);
                    p.name = path + "|" + p.name;
                    if (s.binding == "HookedAxes")
                    {
                        // The same axes when no path is built.
                        var plain = Object.Instantiate(p, p.transform.parent);
                        plain.name = Plain + "|" + plain.name;
                        _pieces.Add(plain);
                        p.transform.localScale *= 1.35f;
                    }
                    _pieces.Add(p);
                }
            Object.DestroyImmediate(v);
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
                if (t != null && (t.name.Contains("Cape") || t.GetComponent<ParticleSystem>() != null || t.GetComponent<LineRenderer>() != null || t.GetComponent<Light>() != null || t.name == "Barrier"))
                    Object.DestroyImmediate(t.gameObject);
            foreach (var f in body.GetComponentsInChildren<MeshFilter>(true))
                if (!_pieces.Exists(p => p != null && f.transform.IsChildOf(p.transform)) && f.transform.parent.GetComponentInParent<MeshFilter>(true) == null)
                    _pieces.Add(f.gameObject);

            var hips = Bone(body, "Hips");
            for (int i = -1; i <= 1; i++)
                foreach (int s in new[] { -1, 1 })
                    Box(hips, hips.position + new Vector3(i * 0.20f, -0.55f, s * 0.42f), new Vector3(s * -8f, 0f, i * 4f), new Vector3(0.22f, 1.0f, 0.04f), _cloth);
            var back = Bone(body, "Spine_03");
            for (int i = 0; i < 4; i++)
                Spike(back, back.position + new Vector3(0f, 0.30f - i * 0.22f, -0.30f), new Vector3(-58f - i * 10f, 0f, 0f), 1.35f - i * 0.2f, 0.22f, _bone);

            _path = "Bulwark";
            var arm = Bone(body, "Elbow_L");
            var at = Bone(body, "Hand_L").position;
            // In the rig's T-pose a shield strapped to the forearm faces down the arm's underside.
            Box(arm, at + new Vector3(0f, -0.14f, 0f), Vector3.zero, new Vector3(1.9f, 0.12f, 1.35f), _iron);
            foreach (int s in new[] { -1, 1 })
            {
                Box(arm, at + new Vector3(s * 0.95f, -0.18f, 0f), Vector3.zero, new Vector3(0.14f, 0.2f, 1.5f), _bone);
                Bar(arm, at + new Vector3(s * 0.35f, -0.22f, 0f), new Vector3(0f, s * 35f, 0f), new Vector3(0.08f, 0.06f, 0.9f));
            }
            _path = null;
        }

        static void LiveGiant(Transform root)
        {
            const float scale = 3.7f;
            var walk = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(Walk)).FindProperty("animatorController").objectReferenceValue as RuntimeAnimatorController;
            var rig = LegionarySpearmanAuthor.Character(G + "Characters/SM_Gen_Chr_Charred_01.prefab", "Body", root, walk, true);
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = _flesh;
            rig.transform.localScale = Vector3.one * scale;

            // The robe hangs on the hips and hides the legs; its hem clears the ground as they swing.
            var hipBone = Bone(rig, "Hips");
            var hips = hipBone.position;
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 14; i++)
                {
                    var dir = Quaternion.Euler(0f, (i + ring * 0.5f) * 360f / 14f, 0f) * Vector3.forward;
                    float wide = 1.30f - ring * 0.2f;
                    var top = new Vector3(dir.x * 0.62f, hips.y + 0.3f, dir.z * 0.46f);
                    var hem = new Vector3(dir.x * wide, ring == 0 ? 0.25f : 1.2f, dir.z * (wide - 0.1f));
                    var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(dir, (top - hem).normalized), top - hem);
                    Make("Robe", Cube, hipBone, (top + hem) * 0.5f, rot.eulerAngles, new Vector3(0.58f, Vector3.Distance(top, hem), 0.07f), ring == 0 ? _wood : _iron);
                }
            Box(hipBone, hips + Vector3.up * 0.3f, Vector3.zero, new Vector3(1.45f, 0.26f, 1.1f), _iron);
            Box(hipBone, new Vector3(0f, hips.y - 1.0f, 1.12f), new Vector3(-15f, 0f, 0f), new Vector3(0.62f, 2.6f, 0.07f), _cloth);

            var chestBone = Bone(rig, "Spine_03");
            var chest = chestBone.position;
            Box(chestBone, new Vector3(0f, hips.y + 0.9f, -0.80f), new Vector3(9f, 0f, 0f), new Vector3(1.6f, 3.2f, 0.08f), _cloth);
            foreach (int s in new[] { -1, 1 })
            {
                var sh = Bone(rig, s > 0 ? "Shoulder_R" : "Shoulder_L");
                for (int i = 0; i < 3; i++)
                    Box(chestBone, sh.position + new Vector3(s * (0.02f + i * 0.20f), 0.36f - i * 0.12f, 0f), new Vector3(0f, 0f, s * (-14f - i * 12f)), new Vector3(0.62f, 0.12f, 1.05f - i * 0.12f), _iron);
                Bar(chestBone, chest + new Vector3(s * 0.14f, 0.05f, 0.60f), new Vector3(0f, 0f, s * 20f), new Vector3(0.08f, 0.75f, 0.10f));
            }
            var head = Bone(rig, "Head");
            var face = head.position + new Vector3(0f, 0.42f, 0.05f);
            Box(head, face + new Vector3(0f, -0.10f, 0.38f), new Vector3(-14f, 0f, 0f), new Vector3(0.66f, 1.05f, 0.12f), _iron);
            Bar(head, face + new Vector3(0f, 0.08f, 0.44f), new Vector3(-14f, 0f, 0f), new Vector3(0.50f, 0.12f, 0.08f));
            Bar(head, face + new Vector3(0f, -0.22f, 0.50f), new Vector3(-14f, 0f, 0f), new Vector3(0.11f, 0.60f, 0.08f));
            Cylinder(head, face + Vector3.up * 0.22f, Vector3.zero, 0.80f, 0.16f, _iron);
            for (int i = 0; i < 9; i++)
            {
                var dir = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward;
                var rot = Quaternion.FromToRotation(Vector3.up, (Vector3.up + dir * 0.24f).normalized) * Quaternion.Euler(0f, i * 40f + 90f, 0f);
                var b = Kit(head, Blade, face + dir * 0.37f + Vector3.up * 0.12f, rot.eulerAngles, 1f, _iron);
                b.transform.localScale = new Vector3(2.4f, i % 2 == 0 ? 1.6f : 1.05f, 2.4f) / scale;
            }

            // Held as the Reaver holds its own, scaled to this hand.
            var right = Bone(rig, "Hand_R");
            var left = Bone(rig, "Hand_L");
            var grip = new Vector3(0.09f, 0.03f, 0f) * scale;
            foreach (string path in new[] { "Rebuke", "Bows", "Drums" })
            {
                _path = path;
                Kit(right, K + "Weapons/K_SM_Wep_Hammer_04.prefab", right.position + grip, new Vector3(-90f, 0f, 0f), 3.4f, _iron);
            }
            _path = "Axes";
            Kit(right, K + "Weapons/K_SM_Wep_Axe_08.prefab", right.position + grip, new Vector3(-90f, 0f, 0f), 3.9f, _iron);
            Kit(left, K + "Weapons/K_SM_Wep_Axe_08.prefab", left.position - grip, new Vector3(90f, 0f, 0f), 3.9f, _iron);

            _path = "Bows";
            for (int i = 0; i < 10; i++)
            {
                var rot = Quaternion.Euler(0f, 0f, -Mathf.Lerp(-74f, 74f, i / 9f));
                var at = new Vector3(0f, 4.7f, -1.35f) + rot * Vector3.up * 3.4f;
                Beam(chestBone, new Vector3(0f, 4.4f, -1.1f), at, 0.10f, _iron);
                Kit(chestBone, Bow, at, rot.eulerAngles, 2.0f, _bone);
                Kit(chestBone, Bolt, at, Vector3.zero, 1.0f, _iron);
            }

            _path = "Drums";
            foreach (int s in new[] { -1, 1 })
            {
                Kit(hipBone, Drum, new Vector3(s * 1.15f, hips.y - 1.0f, 0.55f), new Vector3(-15f, s * 25f, 0f), 1.5f, _flesh);
                Cylinder(chestBone, new Vector3(s * 1.0f, 6.2f, -0.95f), new Vector3(0f, 0f, s * -10f), 0.12f, 4.6f, _iron);
                Box(chestBone, new Vector3(s * 1.95f, 7.3f, -0.95f), new Vector3(0f, 0f, s * -10f), new Vector3(1.3f, 2.2f, 0.06f), _cloth);
            }

            _path = "Boulder";
            Boulder(right, right.position + new Vector3(1.1f, 0f, 0f), 3.4f, 2.15f);

            _path = "Rebuke";
            for (int i = 0; i < 10; i++)
            {
                float a = (i * 25f - 22.5f) * Mathf.Deg2Rad;
                Bar(chestBone, face + new Vector3(Mathf.Cos(a) * 1.75f, Mathf.Sin(a) * 1.75f, -0.8f), new Vector3(0f, 0f, i * 25f - 22.5f), new Vector3(0.20f, 0.62f, 0.20f));
            }
            _path = null;
        }

        // ── the Blood Pool ────────────────────────────────────────────────

        /// <summary>The stone ring that was the Feraldis Temple, round a red pool;
        /// the Temple itself keeps its own look for Feraldis.</summary>
        static void BloodPool()
        {
            var temple = PrefabUtility.LoadPrefabContents(Temple + ".prefab");
            var root = new GameObject("BloodPool");
            try
            {
                var ring = temple.transform.Find("Feraldis/Lv1");
                if (ring == null) { _log.AppendLine("MISSING Feraldis/Lv1 in the Temple prefab"); return; }
                var copy = Object.Instantiate(ring.gameObject, root.transform);
                copy.name = "Ring";
                copy.SetActive(true);
                copy.transform.localPosition = Vector3.zero;

                string path = Pool + "BloodPoolSurface.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
                m.SetColor("_BaseColor", new Color(0.30f, 0.01f, 0.01f));
                m.SetFloat("_Smoothness", 0.92f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.SetColor("_EmissionColor", new Color(0.35f, 0.012f, 0.008f));
                EditorUtility.SetDirty(m);
                var b = BoundsOf(copy);
                // The stepped altar in the middle makes way for a basin of blood.
                Material stone = null;
                foreach (var r in copy.GetComponentsInChildren<Renderer>())
                {
                    if (r == null) continue;
                    string n = r.name;
                    if (n == "K_TierA") stone = r.sharedMaterial;
                    if (n.StartsWith("K_Tier") || n.StartsWith("K_Blood") || n == "K_Altar" || n == "K_Skull" || n == "K_Cauldron" || n == "K_Bodies" || n == "K_Cage")
                        r.gameObject.SetActive(false);
                }
                Cylinder(root.transform, new Vector3(0f, 0.45f, 0f), Vector3.zero, PoolWidth * 0.5f, 0.2f, m);   // the rod mesh is two units across
                const int Rim = 16;
                for (int i = 0; i < Rim; i++)
                {
                    float w = 360f / Rim * i;
                    Box(root.transform, Quaternion.Euler(0f, w, 0f) * new Vector3(0f, 0.4f, PoolWidth * 0.5f), new Vector3(0f, w, 0f),
                        new Vector3(PoolWidth * 0.21f, i % 2 == 0 ? 0.75f : 0.62f, 0.42f), stone);
                }
                Wire(Pool + "BloodPool.asset", PrefabUtility.SaveAsPrefabAsset(root, Pool + "BloodPool.prefab"));
                _log.AppendLine("Blood Pool ring " + b.size);
            }
            finally { Object.DestroyImmediate(root); PrefabUtility.UnloadPrefabContents(temple); }

            var plain = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Buildings/TempleOfRidan.prefab");
            var so = AssetDatabase.LoadAssetAtPath<BuildingDefSO>(Temple + ".asset");
            so.culturePrefabs.RemoveAll(c => c.culture == "Feraldis");
            so.culturePrefabs.Add(new BuildingDefSO.CulturePrefab { culture = "Feraldis", prefab = plain });
            EditorUtility.SetDirty(so);
        }

        const float PoolWidth = 5.2f;
    }
}
