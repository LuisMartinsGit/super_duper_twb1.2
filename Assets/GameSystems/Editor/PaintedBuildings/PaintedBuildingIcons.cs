// PaintedBuildingIcons.cs
// EDITOR-ONLY: the build menu's picture of a painted building (docs/Design/
// Art_Direction.md § 6.8). BuildingIconRenderer hands every painted prefab to this
// one: it is seen from the same corner and in the same light as all other icons,
// but its front is its other side, half of its foundation is under the ground, and
// its fires are see-through. So it is taken twice, over black and over white ground,
// and what differs is how much of the ground shows through. A building that lies open
// to the side a match is looked at from is taken from there (Open), one that is built
// round a resource node has a node in it, and an emplacement its machine on it.

using System.Collections.Generic;
using System.IO;
using System.Text;
using TheWaningBorder.Rendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static class PaintedBuildingIcons
    {
        private const int Size = 256, Finer = 4;            // pixels, and how many times as many are taken
        private const float Margin = 1.06f;
        private const int Tries = 100;                      // for shaders that are still being compiled, a tenth of a second each

        private static readonly Vector3 Stage = new Vector3(0f, -4500f, 0f), From = new Vector3(1f, 1.15f, -1f).normalized;

        /// <summary>By the model's id without its level: buildings with their garden, sails or stalls on the side the match camera sees, and the node in them.</summary>
        private static readonly Dictionary<string, (NodeLand land, NodeKind kind, int version, float yaw)?> Open = new Dictionary<string, (NodeLand, NodeKind, int, float)?>
        {
            { "guild", (NodeLand.Citadel, NodeKind.Supplies, 0, 270f) }, { "mine", (NodeLand.Forest, NodeKind.Iron, 3, 155f) }, { "farm", null }, { "market", null },
            { "gatherer", (NodeLand.Forest, NodeKind.Supplies, 2, 0f) }, { "ironpit", (NodeLand.Forest, NodeKind.Iron, 3, 155f) },
            { "veilpit", (NodeLand.Forest, NodeKind.Veilstone, 0, 40f) }, { "veilmine", (NodeLand.Forest, NodeKind.Veilstone, 0, 40f) },
            { "laborcamp", (NodeLand.Forest, NodeKind.Supplies, 2, 0f) }, { "bloodmine", (NodeLand.Forest, NodeKind.Iron, 3, 155f) }, { "shardmine", (NodeLand.Forest, NodeKind.Veilstone, 0, 40f) },
            { "tradepost", (NodeLand.Savannah, NodeKind.Supplies, 2, 0f) }, { "pithead", (NodeLand.Savannah, NodeKind.Iron, 3, 155f) }, { "sanctuary", (NodeLand.Savannah, NodeKind.Veilstone, 0, 40f) },
            { "stonehold", null }, { "reliquary", null }, { "mendinghall", null }, { "treasury", null },
            { "wardcleanse", null }, { "wardheal", null }, { "wardlookout", null }, { "wardbounty", null }, { "wardrepair", null },
        };

        /// <summary>The signs left out of the picture of those that show their state (PaintedSigns): the pool is full, every bay runs.</summary>
        private static readonly Dictionary<string, int> LeftOut = new Dictionary<string, int> { { "bloodpool", 7 }, { "greatforge", 0 } };

        /// <summary>Takes the picture of a painted prefab and writes it. False: there is none, and the log says why.</summary>
        public static bool Draw(GameObject prefab, string path, StringBuilder log)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            var painted = prefab.GetComponent<PaintedBuilding>();
            var engine = prefab.GetComponent<PaintedEngine>();
            var model = painted != null ? painted.model : engine != null ? engine.model : null;
            if (model == null || model.body == null) { log.AppendLine($"FAIL {name}: no model"); return false; }
            var made = new List<Object>();
            bool fog = RenderSettings.fog, async = ShaderUtil.allowAsyncCompilation;
            var mode = RenderSettings.ambientMode;
            var ambient = RenderSettings.ambientLight;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                RenderSettings.fog = false;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.48f, 0.52f, 0.6f);

                // As it stands in a match: turned half round (PresentationSpawnSystem.VisualRotation).
                var go = Object.Instantiate(prefab);
                made.Add(go);
                go.hideFlags = HideFlags.HideAndDontSave;
                bool open = Open.TryGetValue(model.id.TrimEnd('1', '2', '3'), out var node);
                go.transform.SetPositionAndRotation(Stage, Quaternion.Euler(0f, open ? 90f : 180f, 0f));
                float tall = model.height;
                if (LeftOut.TryGetValue(model.id.TrimEnd('1', '2', '3'), out int gone))
                    foreach (var part in go.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (part.sharedMaterial == null || !part.sharedMaterial.HasProperty("_Gaps")) continue;
                        var worn = new Material(part.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
                        made.Add(worn);
                        worn.SetVector("_Gaps", new Vector4(gone, 0f, 0f, 0f));
                        part.sharedMaterial = worn;
                    }
                var mounted = PaintedBuildingPass.MachineOn(model.id, out float up);
                if (mounted != null)
                {
                    var machine = Object.Instantiate(mounted);
                    made.Add(machine);
                    machine.hideFlags = HideFlags.HideAndDontSave;
                    machine.transform.SetPositionAndRotation(Stage + Vector3.up * up, go.transform.rotation);
                    tall = Mathf.Max(tall, up + mounted.GetComponent<PaintedEngine>().model.height);
                }
                if (node.HasValue) Node(made, node.Value.land, node.Value.kind, node.Value.version, node.Value.yaw);
                Lamp(made, 1.6f, new Color(1f, 0.95f, 0.88f), Quaternion.Euler(48f, -30f, 0f), LightShadows.Soft);
                Lamp(made, 0.5f, new Color(0.78f, 0.84f, 1f), Quaternion.Euler(30f, 150f, 0f), LightShadows.None);
                var ground = Ground(made);

                var holder = new GameObject("IconCam") { hideFlags = HideFlags.HideAndDontSave };
                made.Add(holder);
                var cam = holder.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.allowHDR = false;
                cam.allowMSAA = true;
                var wide = model.body.bounds.extents;
                float reach = Mathf.Max(wide.x, wide.z, tall) * 2f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = reach * 12f;
                holder.transform.SetPositionAndRotation(Stage + Vector3.up * tall * 0.5f + From * reach * 4f, Quaternion.LookRotation(-From, Vector3.up));
                cam.orthographicSize = reach;

                // Once from afar, to see how much room it takes, and then as large as that allows.
                if (!Taken(cam, ground, Size, out var first)) { log.AppendLine($"FAIL {name}: its shaders are not compiled yet"); return false; }
                int left = Size, right = -1, low = Size, high = -1;
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    if (first[y * Size + x].a < 0.1f) continue;
                    left = Mathf.Min(left, x); right = Mathf.Max(right, x);
                    low = Mathf.Min(low, y); high = Mathf.Max(high, y);
                }
                if (right < 0) { log.AppendLine($"FAIL {name}: nothing to be seen"); return false; }
                float pixel = reach * 2f / Size;
                holder.transform.position += holder.transform.right * (((left + right + 1) * 0.5f - Size * 0.5f) * pixel) + holder.transform.up * (((low + high + 1) * 0.5f - Size * 0.5f) * pixel);
                cam.orthographicSize = Mathf.Max(right + 1 - left, high + 1 - low) * 0.5f * pixel * Margin;
                if (!Taken(cam, ground, Size * Finer, out var fine)) { log.AppendLine($"FAIL {name}: its shaders are not compiled yet"); return false; }

                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
                made.Add(tex);
                var pixels = new Color[Size * Size];
                int drawn = 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    int x0 = i % Size * Finer, y0 = i / Size * Finer;
                    var sum = Color.clear;
                    for (int j = 0; j < Finer * Finer; j++) sum += fine[(y0 + j / Finer) * Size * Finer + x0 + j % Finer];
                    sum /= Finer * Finer;
                    if (sum.a < 0.004f) { pixels[i] = Color.clear; continue; }
                    var c = new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a).gamma;
                    c.a = Mathf.Min(1f, sum.a);
                    pixels[i] = c;
                    drawn++;
                }
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                log.AppendLine($"OK {name}: painted, {wide.x * 2f:F1} x {tall:F1} x {wide.z * 2f:F1} m, {drawn * 100 / pixels.Length}% covered");
                return true;
            }
            finally
            {
                foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
                ShaderUtil.allowAsyncCompilation = async;
                RenderSettings.fog = fog;
                RenderSettings.ambientMode = mode;
                RenderSettings.ambientLight = ambient;
            }
        }

        private static void Lamp(List<Object> made, float strength, Color colour, Quaternion turned, LightShadows shadows)
        {
            var go = new GameObject("IconLight") { hideFlags = HideFlags.HideAndDontSave };
            made.Add(go);
            go.transform.rotation = turned;
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Directional;
            lamp.intensity = strength;
            lamp.color = colour;
            lamp.shadows = shadows;
        }

        /// <summary>A resource node in clear weather, on a patch of earth: its own ground is a decal on the terrain, and here is none.</summary>
        private static void Node(List<Object> made, NodeLand land, NodeKind kind, int version, float yaw)
        {
            var set = ResourceNodeArt.Set(land);
            if (set == null || set.MeshOf(kind, version) == null) return;
            var go = new GameObject("IconNode") { hideFlags = HideFlags.HideAndDontSave };
            made.Add(go);
            go.transform.SetPositionAndRotation(Stage + Vector3.down * 0.04f, Quaternion.Euler(0f, yaw, 0f));
            go.AddComponent<MeshFilter>().sharedMesh = set.MeshOf(kind, version);
            go.AddComponent<MeshRenderer>().sharedMaterial = set.MaterialOf(kind);

            var earth = GameObject.CreatePrimitive(PrimitiveType.Quad);
            earth.hideFlags = HideFlags.HideAndDontSave;
            made.Add(earth);
            Object.DestroyImmediate(earth.GetComponent<Collider>());
            earth.transform.SetPositionAndRotation(Stage + Vector3.up * 0.01f, Quaternion.Euler(90f, 0f, 0f));
            earth.transform.localScale = Vector3.one * 3.8f;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave };
            made.Add(material);
            material.SetColor("_BaseColor", new Color(0.40f, 0.31f, 0.23f));
            material.SetFloat("_Smoothness", 0f);
            earth.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>The ground it stands on. It hides what is below, and is of the same colour as the empty picture round it.</summary>
        private static Material Ground(List<Object> made)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.hideFlags = HideFlags.HideAndDontSave;
            made.Add(go);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = Stage;
            go.transform.localScale = Vector3.one * 40f;
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { hideFlags = HideFlags.HideAndDontSave };
            made.Add(material);
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return material;
        }

        /// <summary>What the camera sees, without the ground: linear, multiplied by how much there is of it.</summary>
        private static bool Taken(Camera cam, Material ground, int size, out Color[] seen)
        {
            seen = null;
            Color[] over = null;
            for (int k = 0; k < 2; k++)
            {
                var colour = k == 0 ? Color.black : Color.white;
                ground.SetColor("_BaseColor", colour);
                cam.backgroundColor = colour;
                for (int again = 0; ; again++)
                {
                    over = Picture(cam, size);
                    if (!ShaderUtil.anythingCompiling && !StandIn(over)) break;
                    if (again >= Tries) return false;
                    System.Threading.Thread.Sleep(100);
                }
                if (k == 0) seen = over;
            }
            for (int i = 0; i < seen.Length; i++)
            {
                Color b = seen[i], w = over[i];
                float there = 1f - Mathf.Max(0f, ((w.r - b.r) + (w.g - b.g) + (w.b - b.b)) / 3f);
                // A glow has no body of its own, and is seen all the same.
                b.a = Mathf.Clamp01(Mathf.Max(there, Mathf.Max(b.r, Mathf.Max(b.g, b.b))));
                if (there < 0.004f && b.a < 0.01f) b = Color.clear;
                seen[i] = b;
            }
            return true;
        }

        private static Color[] Picture(Camera cam, int size)
        {
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var active = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                var pixels = tex.GetPixels();
                for (int i = 0; i < pixels.Length; i++) pixels[i] = pixels[i].linear;
                return pixels;
            }
            finally
            {
                RenderTexture.active = active;
                cam.targetTexture = null;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
            }
        }

        /// <summary>The editor paints cyan what it has no shader for yet.</summary>
        private static bool StandIn(Color[] pixels)
        {
            int n = 0;
            foreach (var p in pixels) if (p.r < 0.01f && p.g > 0.98f && p.b > 0.98f) n++;
            return n > pixels.Length / 500;
        }
    }
}
