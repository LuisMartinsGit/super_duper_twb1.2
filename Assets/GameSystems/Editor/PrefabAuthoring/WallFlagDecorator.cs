// WallFlagDecorator.cs
// Waning Border > Art > Walls > Add Player Flags
//
// The player's colour on a stone wall is its FLAGS (2026-12-08): the roofs
// keep their own colour (WallModuleArt.IsOwnershipPart). This pass decorates
// the six hub and segment prefabs the Wall_Lvl1..3 SOs use with the same
// wind-animated Samurai banners the Garrison flies, wearing the same white
// player cloth (Banner_Samurai_Player — Synty's Foliage graph sways it from
// the mesh's vertex colours; WallModuleArt.SetOwnerTint paints it).
//
//   hubs      two pole banners (J_SM_Prop_Banner_04) on opposite corners of
//             the roof, cloth turned outward;
//   segments  a hanging banner (J_SM_Prop_Banner_06) on each face, centred,
//             under the eave or the parapet.
//
// ADDS ONLY: one new last build group, "<n> [disolve] - Flags", so the flags
// appear once the piece is otherwise built. Nothing that was in the prefab
// is moved, renamed or changed. Placement is measured on the prefab's own
// meshes (rays against its triangles), so it follows the art if it changes.
// Re-running replaces only that Flags group.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static class WallFlagDecorator
    {
        const string Root = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/StoneWall/";
        static readonly (string path, bool hub)[] Pieces =
        {
            (Root + "Lvl1/Hub/Alanthor_wall_hub_1.prefab", true),
            (Root + "Lvl1/Hub/Alanthor_wall_segment_1.prefab", false),
            (Root + "Lvl2/Hub/Alanthor_wall_hub_2.prefab", true),
            (Root + "Lvl2/Segment/Alanthor_wall_segment_2.prefab", false),
            (Root + "Lvl3/Hub_Tower/Alanthor_wall_hub_3.prefab", true),
            (Root + "Lvl3/Segment/Alanthor_wall_segment_3.prefab", false),
        };
        const string PoleBanner = "Assets/Synty/PolygonSamuraiEmpire/Prefabs/Props/J_SM_Prop_Banner_04.prefab";
        const string HangingBanner = "Assets/Synty/PolygonSamuraiEmpire/Prefabs/Props/J_SM_Prop_Banner_06.prefab";
        const string Cloth = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Art/Banner_Samurai_Player.mat";
        const string GroupSuffix = "- Flags";

        [MenuItem("Waning Border/Art/Walls/Add Player Flags")]
        public static void Run()
        {
            var pole = AssetDatabase.LoadAssetAtPath<GameObject>(PoleBanner);
            var hanging = AssetDatabase.LoadAssetAtPath<GameObject>(HangingBanner);
            var cloth = AssetDatabase.LoadAssetAtPath<Material>(Cloth);
            if (pole == null || hanging == null || cloth == null)
            {
                Debug.LogError("[WallFlags] banner prefab or Banner_Samurai_Player material missing.");
                return;
            }
            foreach (var (path, hub) in Pieces)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int next = 0;
                    var old = new List<GameObject>();
                    foreach (Transform c in root.transform)
                    {
                        if (c.name.EndsWith(GroupSuffix)) { old.Add(c.gameObject); continue; }
                        int sp = c.name.IndexOf(' ');
                        if (sp > 0 && int.TryParse(c.name.Substring(0, sp), out int n)) next = Mathf.Max(next, n + 1);
                    }
                    foreach (var o in old) Object.DestroyImmediate(o);

                    var tris = Collect(root);
                    var group = new GameObject($"{next} [disolve] - Flags");
                    group.transform.SetParent(root.transform, false);
                    group.transform.SetAsLastSibling();

                    if (hub) DecorateHub(root, group.transform, tris, pole, cloth);
                    else DecorateSegment(root, group.transform, tris, hanging, cloth);

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    Debug.Log($"[WallFlags] {Path.GetFileName(path)}: '{group.name}' with {group.transform.childCount} banner(s).");
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            WallModuleArt.Invalidate();
            AssetDatabase.SaveAssets();
        }

        // ── Hubs: two pole banners on opposite roof corners ──
        static void DecorateHub(GameObject root, Transform group, List<Vector3> tris, GameObject pole, Material cloth)
        {
            var roof = GroupBounds(root, "roof");
            float e = roof.HasValue ? Mathf.Max(roof.Value.extents.x, roof.Value.extents.z) : 3.5f;
            float c = e * 0.8f;
            int i = 0;
            foreach (var s in new[] { 1f, -1f })
            {
                float x = c * s, z = c * s;
                float y = RayDown(tris, x, z) ?? (roof.HasValue ? roof.Value.max.y : 6f);
                var go = Place(pole, group, $"Flag_Pole_{++i}", cloth);
                go.transform.localPosition = new Vector3(x, y - 0.15f, z);
                // The cloth hangs off the pole along +Z: turn it outward.
                go.transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(x, z) * Mathf.Rad2Deg, 0f);
            }
        }

        // ── Segments: a hanging banner centred on each face ──
        static void DecorateSegment(GameObject root, Transform group, List<Vector3> tris, GameObject hanging, Material cloth)
        {
            var roof = GroupBounds(root, "roof");
            if (!roof.HasValue) { Debug.LogWarning($"[WallFlags] {root.name}: no roof group, skipped."); return; }
            bool alongX = roof.Value.size.x > roof.Value.size.z;
            Vector3 across = alongX ? Vector3.forward : Vector3.right;
            var wall = GroupBounds(root, "- wall");
            float wallTop = wall.HasValue ? wall.Value.max.y : roof.Value.min.y;
            int i = 0;
            foreach (var s in new[] { 1f, -1f })
            {
                Vector3 dir = across * s;
                // The face at two-thirds of the wall's height, then what
                // overhangs it (eave, parapet): the banner hangs just under that.
                float probeY = wallTop * 0.66f;
                float face = RayIn(tris, dir, probeY) ?? 0.6f;
                float top = RayUp(tris, dir * (face + 0.1f), probeY) ?? wallTop;
                top = Mathf.Min(top, wallTop) - 0.08f;
                // The face where the cloth actually hangs (top and bottom).
                float f1 = RayIn(tris, dir, top - 0.3f) ?? face;
                float f2 = RayIn(tris, dir, top - 1.8f) ?? face;
                float d = Mathf.Max(f1, f2) + 0.06f;

                var go = Place(hanging, group, s > 0 ? "Flag_Banner_Front" : "Flag_Banner_Back", cloth);
                go.transform.localPosition = dir * d + Vector3.up * (top - 0.06f);
                // The cloth's face is its local Z: face away from the wall.
                go.transform.localRotation = Quaternion.LookRotation(dir, Vector3.up);
                i++;
            }
        }

        static GameObject Place(GameObject prefab, Transform parent, string name, Material cloth)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int k = 0; k < mats.Length; k++) mats[k] = cloth;
                r.sharedMaterials = mats;
            }
            // Wall pieces never collide by their art (WallModuleArt.Instantiate).
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            return go;
        }

        // ── Measuring the prefab's own meshes ──

        static Bounds? GroupBounds(GameObject root, string nameContains)
        {
            Bounds? total = null;
            foreach (Transform g in root.transform)
            {
                if (g.name.IndexOf(nameContains, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (g.name.EndsWith(GroupSuffix)) continue;
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var m = root.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    var b = mf.sharedMesh.bounds;
                    for (int k = 0; k < 8; k++)
                    {
                        var p = m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents,
                            new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                        if (total == null) total = new Bounds(p, Vector3.zero);
                        else { var t = total.Value; t.Encapsulate(p); total = t; }
                    }
                }
            }
            return total;
        }

        /// <summary>Every triangle of the prefab, in its root's space, three
        /// points per triangle. Unreadable meshes are read through a copy.</summary>
        static List<Vector3> Collect(GameObject root)
        {
            var list = new List<Vector3>();
            var inv = root.transform.worldToLocalMatrix;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                if (!mesh.isReadable) continue;
                var m = inv * mf.transform.localToWorldMatrix;
                var v = mesh.vertices;
                var t = mesh.triangles;
                for (int i = 0; i < t.Length; i++) list.Add(m.MultiplyPoint3x4(v[t[i]]));
            }
            return list;
        }

        static float? RayDown(List<Vector3> tris, float x, float z)
        {
            float? d = Cast(tris, new Vector3(x, 100f, z), Vector3.down);
            return d.HasValue ? 100f - d.Value : (float?)null;
        }

        /// <summary>How far out the outermost surface is along
        /// <paramref name="dir"/> at height <paramref name="y"/>, at the
        /// module's middle.</summary>
        static float? RayIn(List<Vector3> tris, Vector3 dir, float y)
        {
            float? d = Cast(tris, dir * 50f + Vector3.up * y, -dir);
            return d.HasValue ? 50f - d.Value : (float?)null;
        }

        static float? RayUp(List<Vector3> tris, Vector3 at, float y)
        {
            float? d = Cast(tris, at + Vector3.up * y, Vector3.up);
            return d.HasValue ? y + d.Value : (float?)null;
        }

        static float? Cast(List<Vector3> tris, Vector3 o, Vector3 dir)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 2 < tris.Count; i += 3)
            {
                // Möller–Trumbore, both faces.
                Vector3 a = tris[i], e1 = tris[i + 1] - a, e2 = tris[i + 2] - a;
                Vector3 p = Vector3.Cross(dir, e2);
                float det = Vector3.Dot(e1, p);
                if (Mathf.Abs(det) < 1e-8f) continue;
                float inv = 1f / det;
                Vector3 s = o - a;
                float u = Vector3.Dot(s, p) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 q = Vector3.Cross(s, e1);
                float v = Vector3.Dot(dir, q) * inv;
                if (v < 0f || u + v > 1f) continue;
                float t = Vector3.Dot(e2, q) * inv;
                if (t > 1e-4f && t < best) best = t;
            }
            return best < float.MaxValue ? best : (float?)null;
        }

        // ── A look at the result: Temp/wall-flags/<prefab>.png ──
        [MenuItem("Waning Border/Art/Walls/Render Wall Flag Previews")]
        public static void RenderPreviews()
        {
            Directory.CreateDirectory("Temp/wall-flags");
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var camGo = new GameObject("cam");
                SceneManager_Move(camGo, scene);
                var cam = camGo.AddComponent<Camera>();
                cam.scene = scene;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.55f, 0.65f, 0.75f);
                cam.fieldOfView = 35f;
                var lightGo = new GameObject("sun");
                SceneManager_Move(lightGo, scene);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.3f;
                lightGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
                var rt = new RenderTexture(900, 700, 24);
                cam.targetTexture = rt;

                foreach (var (path, hub) in Pieces)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (prefab == null) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    WallModuleArt.ApplyOwnerColor(go, global::FactionColors.Get(global::Faction.Blue));
                    float dist = hub ? 26f : 16f;
                    float h = hub ? 5f : 2.5f;
                    int k = 0;
                    foreach (var yaw in new[] { 30f, 120f, 210f })
                    {
                        var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                        camGo.transform.position = -dir * dist + Vector3.up * (h + dist * 0.35f);
                        camGo.transform.LookAt(Vector3.up * h);
                        cam.Render();
                        Save(rt, $"Temp/wall-flags/{Path.GetFileNameWithoutExtension(path)}_{k++}.png");
                    }
                    Object.DestroyImmediate(go);
                }
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            Debug.Log("[WallFlags] previews in Temp/wall-flags");
        }

        static void SceneManager_Move(GameObject go, UnityEngine.SceneManagement.Scene scene)
            => UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);

        static void Save(RenderTexture rt, string file)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
