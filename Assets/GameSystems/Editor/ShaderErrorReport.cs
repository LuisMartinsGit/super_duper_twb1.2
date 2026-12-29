// ShaderErrorReport.cs
// Waning Border > Debug > Report Terrain Shader Errors — logs every compile
// message of the terrain shader, the ground looks and everything the curse is
// drawn with. Unity's
// import log only says "All subshaders removed" for a shader that failed;
// this prints WHY (file, line, message).

using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static class ShaderErrorReport
    {
        static readonly string[] Shaders =
        {
            "TWB/Terrain/Lit", "Hidden/TWB/Terrain/Lit (Add Pass)", "TWB/Terrain/Blood Look", "TWB/Terrain/Curse Look", "TWB/Curse/Crystal",
            "TWB/Savannah/Rock", "TWB/Savannah/Shrub", "TWB/Savannah/Tall Grass", "TWB/Savannah/Water",
            "TWB/Citadel/Rock", "TWB/Citadel/Crystal", "TWB/Citadel/Foliage", "TWB/Citadel/Undergrowth", "TWB/Citadel/Stone",
            "TWB/Volcano/Rock", "TWB/Volcano/Works", "TWB/Volcano/Lava", "TWB/Volcano/Steam",
            "TWB/Winter/Pine", "TWB/Winter/Slate",
            "TWB/ResourceNodes/Node", "TWB/ResourceNodes/Bed",
            "TWB/Sky", "Hidden/TWB/CloudShadow", "Hidden/TWB/GroundMist", "TWB/AirDrift", "TWB/World Edge", "TWB/Span/Mist",
            "Unlit/FogOfWar",
        };

        /// <summary>
        /// Compiles what the game draws, whether it has been drawn yet or not: the picture pass
        /// of every shader above as a match has it (sun with shadows and cloud shadows, lights),
        /// and what the other passes make of its shape. Says how many samplers the fullest one
        /// needs (the machine has sixteen). Temp/shader-check.txt; with names of shaders, one a
        /// line, in Temp/shader-check-only.txt it asks only those.
        /// </summary>
        [MenuItem("Waning Border/Debug/Compile Terrain And Sky Shaders")]
        public static void CompileAll()
        {
            const string only = "Temp/shader-check-only.txt", said = "Temp/shader-check.txt";
            string[] names = System.IO.File.Exists(only) ? System.IO.File.ReadAllLines(only) : Shaders;
            var match = new[] { "_FORWARD_PLUS", "_MAIN_LIGHT_SHADOWS_CASCADE", "_ADDITIONAL_LIGHTS", "_ADDITIONAL_LIGHT_SHADOWS", "_SHADOWS_SOFT", "_LIGHT_COOKIES" };
            var none = new string[0];
            int wrong = 0, made = 0;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            System.IO.File.WriteAllText(said, "");
            foreach (var raw in names)
            {
                string name = raw.Trim();
                if (name.Length == 0) continue;
                var line = new System.Text.StringBuilder();
                var shader = Shader.Find(name);
                if (shader == null) { System.IO.File.AppendAllText(said, $"MISSING {name}\n"); wrong++; continue; }
                var known = new System.Collections.Generic.HashSet<string>(shader.keywordSpace.keywordNames);
                var lit = System.Array.FindAll(match, known.Contains);
                var data = ShaderUtil.GetShaderData(shader).ActiveSubshader;
                for (int p = 0; data != null && p < data.PassCount; p++)
                {
                    var pass = data.GetPass(p);
                    string mode = pass.FindTagValue(new UnityEngine.Rendering.ShaderTagId("LightMode")).name ?? "";
                    bool picture = mode == "" || mode == "UniversalForward" || mode == "TWBMist" || mode == "SRPDefaultUnlit";
                    if (mode == "Meta" || mode == "UniversalGBuffer") continue;
                    var sets = new System.Collections.Generic.List<string[]>();
                    foreach (var own in new[] { "_STREAK", "_CARD", "_RING" })
                        if (picture && known.Contains(own)) { var with = new string[lit.Length + 1]; lit.CopyTo(with, 0); with[lit.Length] = own; sets.Add(with); }
                    if (sets.Count == 0) sets.Add(picture ? lit : none);
                    foreach (var keywords in sets)
                        foreach (var stage in picture ? new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment } : new[] { UnityEditor.Rendering.ShaderType.Vertex })
                        {
                            var v = pass.CompileVariant(stage, keywords, UnityEditor.Rendering.ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64);
                            made++;
                            var used = new System.Collections.Generic.HashSet<int>();
                            if (v.Success) foreach (var t in v.TextureBindings) if (t.SamplerIndex >= 0) used.Add(t.SamplerIndex);
                            if (!v.Success) wrong++;
                            if (!v.Success || v.Messages.Length > 0 || (picture && stage == UnityEditor.Rendering.ShaderType.Fragment))
                                line.AppendLine($"{name} / {pass.Name} {stage} [{string.Join(" ", keywords)}]: {(v.Success ? used.Count + " samplers" : "FAILED")}");
                            foreach (var m in v.Messages) line.AppendLine($"    {m.severity} {m.file}:{m.line} {m.message}");
                        }
                }
                System.IO.File.AppendAllText(said, line.ToString());
            }
            string end = $"DONE {made} variants, {wrong} wrong, {watch.Elapsed.TotalSeconds:F0} s";
            System.IO.File.AppendAllText(said, end + "\n");
            if (wrong > 0) Debug.LogError("[ShaderCheck] " + end); else Debug.Log("[ShaderCheck] " + end);
        }

        [MenuItem("Waning Border/Debug/Report Terrain Shader Errors")]
        public static void Report()
        {
            foreach (var name in Shaders)
            {
                var shader = Shader.Find(name);
                if (shader == null) { Debug.LogError($"[ShaderErrors] {name}: not found"); continue; }
                var msgs = ShaderUtil.GetShaderMessages(shader);
                Debug.Log($"[ShaderErrors] {name}: {msgs.Length} message(s), supported={shader.isSupported}");
                foreach (var m in msgs)
                    Debug.Log($"[ShaderErrors] {name} {m.severity} {m.file}:{m.line} {m.message} ({m.platform})");
            }
        }

        /// <summary>Play mode: move the camera to the world "x z" written in
        /// Temp/agent-bridge/focus.txt (for repeatable screenshots).</summary>
        [MenuItem("Waning Border/Debug/Focus Camera On Point (Temp focus.txt)")]
        public static void FocusOnPoint()
        {
            var path = System.IO.Path.Combine("Temp", "agent-bridge", "focus.txt");
            if (!EditorApplication.isPlaying || !System.IO.File.Exists(path)) { Debug.LogWarning("[FocusOnPoint] needs play mode and " + path); return; }
            var parts = System.IO.File.ReadAllText(path).Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries);
            float x = float.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture);
            float z = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
            float y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(x, z);
            TheWaningBorder.CameraRig.CameraController.FocusOn(new Vector3(x, y, z), instant: true);
            // Optional third value: the zoom distance (clamped by the rig to its config range).
            if (parts.Length > 2)
            {
                const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var t = typeof(TheWaningBorder.CameraRig.CameraController);
                var rig = t.GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)?.GetValue(null);
                float zoom = float.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture);
                if (rig != null) { t.GetField("_targetZoom", F)?.SetValue(rig, zoom); t.GetField("_currentZoom", F)?.SetValue(rig, zoom); }
                // Optional fourth value: the heading in degrees (0 = looking north).
                if (rig != null && parts.Length > 3)
                {
                    float yaw = float.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture);
                    t.GetField("_targetRotation", F)?.SetValue(rig, yaw);
                    t.GetField("_currentRotation", F)?.SetValue(rig, yaw);
                    t.GetField("_rotationVelocity", F)?.SetValue(rig, 0f);
                }
            }
            Debug.Log($"[FocusOnPoint] camera on ({x:0},{z:0}), cursed={TheWaningBorder.Border.CurseGroundSystem.IsCursed(x, z)}, " +
                      $"fieldReady={TheWaningBorder.Border.CurseGroundSystem.Ready}");
        }

        /// <summary>Set properties on a material asset from
        /// Temp/agent-bridge/matprops.txt: first line the asset path, then one
        /// "name value" per line — a float, "r g b a" for a colour, or
        /// "+KEYWORD" / "-KEYWORD". Works in play mode (live tuning).</summary>
        [MenuItem("Waning Border/Debug/Set Material Props (Temp matprops.txt)")]
        public static void SetMaterialProps()
        {
            var path = System.IO.Path.Combine("Temp", "agent-bridge", "matprops.txt");
            var lines = System.IO.File.ReadAllLines(path);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(lines[0].Trim());
            if (mat == null) { Debug.LogError("[MatProps] no material at " + lines[0]); return; }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 1; i < lines.Length; i++)
            {
                var p = lines[i].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (p.Length == 0) continue;
                if (p[0][0] == '+') { mat.EnableKeyword(p[0].Substring(1)); mat.SetFloat(p[0].Substring(1), 1f); continue; }
                if (p[0][0] == '-') { mat.DisableKeyword(p[0].Substring(1)); mat.SetFloat(p[0].Substring(1), 0f); continue; }
                if (p.Length >= 4)
                    mat.SetColor(p[0], new Color(float.Parse(p[1], inv), float.Parse(p[2], inv), float.Parse(p[3], inv),
                                                 p.Length > 4 ? float.Parse(p[4], inv) : 1f));
                else mat.SetFloat(p[0], float.Parse(p[1], inv));
            }
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            Debug.Log("[MatProps] applied " + (lines.Length - 1) + " values to " + lines[0]);
        }

        /// <summary>Play mode, Fiendstone Pass: walk the nav grid north-south
        /// across the river at each ford and at two deep reaches, and log how
        /// many 1 m steps are impassable. A ford must read 0; deep water must
        /// not (the river line is layout.py's river_y = 34 sin(x / 160)).</summary>
        [MenuItem("Waning Border/Debug/Report Ford Passability (Fiendstone Pass)")]
        public static void ReportFordPassability()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Fords] needs a running match"); return; }
            var sb = new System.Text.StringBuilder("[Fords] impassable 1 m steps across the river:\n");
            foreach (float x in new[] { -380f, 0f, 380f, -200f, 200f })
            {
                float zc = 34f * Mathf.Sin(x / 160f);
                int blocked = 0, steps = 0, under = 0;
                float water = TheWaningBorder.World.Terrain.WaterPlane.Instance != null
                    ? TheWaningBorder.World.Terrain.WaterPlane.Instance.waterLevel : float.MinValue;
                for (float z = zc - 30f; z <= zc + 30f; z += 1f, steps++)
                {
                    var p = new Unity.Mathematics.float3(x, 0f, z);
                    var cell = TheWaningBorder.Navigation.NavGridQuery.WorldToCellInt2(p);
                    if (!TheWaningBorder.Navigation.NavGridQuery.IsCellPassable(cell)) blocked++;
                    if (TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(x, z) < water) under++;
                }
                sb.AppendLine($"  x={x,5:0}: {blocked}/{steps} blocked, {under} under water");
            }
            Debug.Log(sb.ToString());
        }

        /// <summary>Play mode: log each territory's resource type and the nodes
        /// actually laid in it (supply / iron / veilstone) — finds the
        /// territories too small for their type's node set.</summary>
        [MenuItem("Waning Border/Debug/Report Nodes Per Territory")]
        public static void ReportNodesPerTerritory()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Nodes] needs a running match"); return; }
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            int n = TheWaningBorder.World.Regions.RegionMap.Count;
            var counts = new int[n, 3];
            void Count<T>(int k) where T : unmanaged, Unity.Entities.IComponentData
            {
                var q = em.CreateEntityQuery(Unity.Entities.ComponentType.ReadOnly<T>(),
                                             Unity.Entities.ComponentType.ReadOnly<Unity.Transforms.LocalTransform>());
                using var xfs = q.ToComponentDataArray<Unity.Transforms.LocalTransform>(Unity.Collections.Allocator.Temp);
                foreach (var x in xfs)
                {
                    int r = TheWaningBorder.World.Regions.RegionMap.RegionAt(x.Position.x, x.Position.z);
                    if (r >= 0 && r < n) counts[r, k]++;
                }
                q.Dispose();   // one-shot editor query, created and disposed here
            }
            Count<SupplyNodeTag>(0); Count<IronMineTag>(1); Count<VeilstoneOutcroppingTag>(2);
            var sb = new System.Text.StringBuilder("[Nodes] per territory (supply/iron/veilstone):\n");
            for (int r = 0; r < n; r++)
                sb.AppendLine($"  {r:00} {TheWaningBorder.World.Regions.RegionMap.NameOf(r),-22} " +
                              $"{TheWaningBorder.World.Regions.TerritoryResources.TypeOf(r),-16} " +
                              $"{counts[r, 0]}/{counts[r, 1]}/{counts[r, 2]}");
            Debug.Log(sb.ToString());
        }

        /// <summary>Play mode: write Temp/agent-bridge/curse_field.png — the
        /// cursed-ground CELLS, which hurt (left), beside the curse as it is
        /// drawn (right), both over the same world square, north up.</summary>
        [MenuItem("Waning Border/Debug/Dump Curse Field vs Drawn")]
        public static void DumpCurseField()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[CurseDump] needs play mode"); return; }
            Vector2 min = TheWaningBorder.Influence.PlayerInfluenceMap.WorldMin;
            Vector2 size = TheWaningBorder.Influence.PlayerInfluenceMap.WorldSize;
            const int R = 256;
            var tex = new Texture2D(R * 2, R, TextureFormat.RGB24, false);
            int f = 0, m = 0;
            for (int y = 0; y < R; y++)
            for (int x = 0; x < R; x++)
            {
                float wx = min.x + (x + 0.5f) / R * size.x, wz = min.y + (y + 0.5f) / R * size.y;
                bool c = TheWaningBorder.Border.CurseGroundSystem.IsCursed(wx, wz);
                float k = TheWaningBorder.Rendering.CurseField.DrawnDistance(wx, wz) > 0f ? 1f : 0f;
                if (c) f++; if (k > 0.1f) m++;
                tex.SetPixel(x, y, c ? new Color(0.7f, 0.3f, 1f) : new Color(0.15f, 0.15f, 0.15f));
                tex.SetPixel(R + x, y, new Color(k * 0.7f, k * 0.3f, k));
            }
            var path = System.IO.Path.Combine("Temp", "agent-bridge", "curse_field.png");
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            var cam = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            Debug.Log($"[CurseDump] field px {f}, drawn px {m}, world min {min} size {size}, " +
                      $"field origin {TheWaningBorder.Border.CurseGroundSystem.Origin}, version " +
                      $"{TheWaningBorder.Border.CurseGroundSystem.Version}, camera {cam} -> {path}");
        }

        /// <summary>Play mode: is the drawn curse the ground that hurts?
        /// (CurseLookProbe.DrawnAgainstTrue; Art_Direction.md § 6.6)</summary>
        [MenuItem("Waning Border/Debug/Report Curse Cells vs Drawn Edge")]
        public static void ReportCurseEdge()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[CurseEdge] needs a running match with the curse field"); return; }
            Debug.Log("[CurseEdge] " + CurseLookProbe.DrawnAgainstTrue());
        }

        /// <summary>Play mode, a map running: write the minimap's terrain image
        /// as "&lt;Map&gt; Minimap.png" beside the map's lobby image — the picture
        /// tools/twb-match-data.py puts under the Muster Rolls replay.</summary>
        [MenuItem("Waning Border/Maps/Bake Minimap Image (play mode)")]
        public static void BakeMinimapImage()
        {
            var mm = TheWaningBorder.UI.Ingame.MinimapPanelBinder.Active;
            byte[] png = mm != null ? mm.BakeTerrainPng() : null;
            if (!EditorApplication.isPlaying || png == null)
            { Debug.LogWarning("[MinimapBake] needs a running match with its minimap built"); return; }
            string folder = null;
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            {
                string p = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).path;
                const string root = "Assets/GameData/Scenes/Maps/";
                if (p.StartsWith(root)) { folder = System.IO.Path.GetDirectoryName(p).Replace('\\', '/'); break; }
            }
            if (folder == null) { Debug.LogWarning("[MinimapBake] no map scene loaded"); return; }
            string name = System.IO.Path.GetFileName(folder);
            string path = $"{folder}/{name} Minimap.png";
            System.IO.File.WriteAllBytes(path, png);
            Debug.Log($"[MinimapBake] wrote {path} ({png.Length / 1024} KB)");
        }

        [MenuItem("Waning Border/Debug/Focus Camera On Curse")]
        public static void FocusOnCurse()
        {
            if (!EditorApplication.isPlaying || TheWaningBorder.Rendering.CurseField.Instance == null || !TheWaningBorder.Rendering.CurseField.Instance.Live)
            {
                Debug.LogWarning("[FocusOnCurse] needs a running match");
                return;
            }
            Vector2 min = TheWaningBorder.Influence.PlayerInfluenceMap.WorldMin;
            Vector2 size = TheWaningBorder.Influence.PlayerInfluenceMap.WorldSize;
            // The EDGE of the curse is the interesting part: aim a little inside it.
            float bestScore = -1f; Vector2 best = min + size * 0.5f;
            for (int j = 0; j < 96; j++)
            for (int i = 0; i < 96; i++)
            {
                float x = min.x + size.x * (i + 0.5f) / 96f, z = min.y + size.y * (j + 0.5f) / 96f;
                float d = TheWaningBorder.Rendering.CurseField.DrawnDistance(x, z);
                float score = d > 0f && d < 6f ? 1f - Mathf.Abs(d - 2f) / 6f : -1f;
                if (score > bestScore) { bestScore = score; best = new Vector2(x, z); }
            }
            float y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(best.x, best.y);
            TheWaningBorder.CameraRig.CameraController.FocusOn(new Vector3(best.x, y, best.y), instant: true);
            Debug.Log($"[FocusOnCurse] camera on ({best.x:0},{best.y:0}), score {bestScore:0.00}");
        }
    }
}
