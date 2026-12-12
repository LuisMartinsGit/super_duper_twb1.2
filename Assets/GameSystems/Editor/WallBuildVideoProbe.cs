// WallBuildVideoProbe.cs
// THE ALANTHOR WALL'S AUTHORED BUILD, ON VIDEO (2026-12-08). Developer:
// "three wall sections with 5 segments and a hub on either side are built
// (incl animation). Building a wall takes only 9 seconds, but builds one
// segment at a time; once the first segment is 1/3rd done, start the next;
// second hub is last. The walls are level 1, 2 and 3 respectively."
//
// A STAGING, not the sim's wall build: the game draws a curtain as one baked
// mesh that rises as a whole, so it cannot yet play a per-piece sequence.
// Here every piece is the level's own prefab (Wall_Lvl1..3 slots), placed and
// scaled exactly as the game places it (WallModuleArt: the curtain's scale,
// its roof pitch, the "origin" marker on the ground, hubs on the run's ends),
// and each runs the prefab's own "<n> [effect] - <name>" groups through
// BuildingConstructionSequence — the component every hand-built building uses.
//
// Timing: 7 pieces (hub, 5 segments, hub) each take 3 s and start 1 s apart
// (a third of the previous one), so the second hub finishes at 9 s.
//
// Use: in play mode, "Wall Build Video: Launch Empty Scenario + Record" —
// the Sandbox scenario (nothing spawned, no AI, no economy, no fog), then the
// recording on its open ground. "Record" alone records in whatever is loaded.
// Frames: JPG, 30 a second, in Temp/wall-build-video/frames (done.txt last).

using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TheWaningBorder.CameraRig;
using TheWaningBorder.Rendering;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static class WallBuildVideoProbe
    {
        const int Fps = 30;
        const int Segments = 5;
        const float PieceSeconds = 3f;               // one piece's build
        const float StaggerSeconds = PieceSeconds / 3f;
        const float LeadSeconds = 0.7f, TailSeconds = 2.5f;
        const float RowGap = 15f;                     // metres between the three walls
        const string OutDir = "Temp/wall-build-video";

        sealed class Piece { public GameObject Go; public BuildingConstructionSequence Seq; public float Start; }

        static int _settle;
        static float _deadline;

        [MenuItem("Waning Border/Debug/Wall Build Video: Launch Empty Scenario + Record")]
        public static void LaunchEmpty()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[WallBuildVideo] enter play mode (any scene) first"); return; }
            string scene = ScenarioCatalog.Prepare(ScenarioType.Sandbox);
            Debug.Log("[WallBuildVideo] launching the empty Sandbox scenario");
            TheWaningBorder.UI.Menus.LoadingScreen.Show(scene);
            _settle = 0; _deadline = Time.realtimeSinceStartup + 180f;
            EditorApplication.update -= WaitForScenario;
            EditorApplication.update += WaitForScenario;
        }

        static void WaitForScenario()
        {
            if (!EditorApplication.isPlaying || Time.realtimeSinceStartup > _deadline)
            { EditorApplication.update -= WaitForScenario; Debug.LogWarning("[WallBuildVideo] scenario never came up"); return; }
            if (Object.FindFirstObjectByType<TheWaningBorder.UI.Ingame.SandboxPanel>() == null
                || Object.FindFirstObjectByType<CameraController>() == null) { _settle = 0; return; }
            if (++_settle < 150) return;   // let the terrain, nav and lighting settle
            EditorApplication.update -= WaitForScenario;
            Record();
        }

        [MenuItem("Waning Border/Debug/Wall Build Video: Record (L1, L2, L3)")]
        public static void Record()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[WallBuildVideo] enter play mode first"); return; }
            float3 cap;
            if (!TryCapital(out cap))
            {
                // No capital (the empty scenario): where its camera looks, player 1's start.
                var r0 = Object.FindFirstObjectByType<CameraController>();
                var f0 = typeof(CameraController).GetField("_targetPosition", BindingFlags.NonPublic | BindingFlags.Instance);
                if (r0 == null || f0 == null) { Debug.LogWarning("[WallBuildVideo] no capital and no camera rig"); return; }
                var v = (Vector3)f0.GetValue(r0);
                cap = new float3(v.x, 0f, v.z);
            }

            var root = new GameObject("WallBuildVideo");
            var pieces = new List<Piece>();
            float span = AlanthorWallSpacing * Segments;
            var origin = FlattestSite(cap, span);
            var log = new System.Text.StringBuilder();
            for (byte level = 1; level <= 3; level++)
            {
                var row = origin + new float3(0f, 0f, (level - 1) * RowGap);
                var curtain = WallModuleArt.For(level);
                if (curtain == null) { log.AppendLine($"L{level}: NO CURTAIN ART"); continue; }
                float scale = curtain.Scale;
                var hub = WallModuleArt.ForTier(WallModuleArt.WallPart.Hub, level,
                    TheWaningBorder.Entities.AlanthorWall.HubWidth, orientAlongZ: false, explicitScale: scale);
                log.AppendLine($"L{level}: curtain '{curtain.Prefab.name}' length {curtain.Length:F2} scale {scale:F3} height {curtain.Height:F2}; hub '{(hub != null ? hub.Prefab.name : "NONE")}'");

                // hub, 5 segments, hub — in build order, one stagger apart.
                int k = 0;
                pieces.Add(Place(root, hub, row, $"L{level}_Hub_A", k++));
                for (int i = 0; i < Segments; i++)
                    pieces.Add(Place(root, curtain, row + new float3(AlanthorWallSpacing * (i + 0.5f), 0f, 0f), $"L{level}_Segment_{i + 1}", k++));
                pieces.Add(Place(root, hub, row + new float3(span, 0f, 0f), $"L{level}_Hub_B", k++));
            }
            pieces.RemoveAll(p => p == null);
            Directory.CreateDirectory(OutDir);
            File.WriteAllText(Path.Combine(OutDir, "setup.txt"), log.ToString());

            ProportionVideoProbe.HideUi();
            foreach (var sp in Object.FindObjectsByType<TheWaningBorder.UI.Ingame.SandboxPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                sp.gameObject.SetActive(false);
            foreach (var w in Object.FindObjectsByType<TheWaningBorder.UI.Ingame.AIBudgetWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                w.enabled = false;
            var culture = GameObject.Find("GameUI_CultureSelectionMenu");
            if (culture != null) culture.SetActive(false);
            var rig = Object.FindFirstObjectByType<CameraController>();
            if (rig == null) { Debug.LogError("[WallBuildVideo] no camera rig"); return; }
            var focus = new Vector3(origin.x + span * 0.5f, 0f, origin.z + RowGap);
            focus.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(focus.x, focus.z);
            rig.StartCoroutine(Run(rig, pieces, focus));
        }

        static float AlanthorWallSpacing => TheWaningBorder.Entities.AlanthorWall.InstanceSpacing;

        static Piece Place(GameObject parent, WallModuleArt art, float3 at, string name, int order)
        {
            if (art == null) return null;
            at.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(at.x, at.z);
            var holder = new GameObject(name);
            holder.transform.SetParent(parent.transform, false);
            holder.transform.position = at;
            holder.transform.rotation = Quaternion.Euler(0f, 90f, 0f);   // the run (+Z of the art) along +X
            var go = WallModuleArt.Instantiate(art, holder.transform, "Art");
            if (go == null) return null;
            WallModuleArt.ApplyOwnerColor(go, FactionColors.Get(Faction.Blue));
            var seq = go.AddComponent<BuildingConstructionSequence>();
            seq.Build();
            seq.Apply(0f);
            return new Piece { Go = go, Seq = seq, Start = LeadSeconds + order * StaggerSeconds };
        }

        static IEnumerator Run(CameraController rig, List<Piece> pieces, Vector3 focus)
        {
            string frames = Path.Combine(OutDir, "frames");
            Directory.CreateDirectory(frames);
            foreach (var old in Directory.GetFiles(frames, "frame_*.jpg")) File.Delete(old);
            if (File.Exists(Path.Combine(OutDir, "done.txt"))) File.Delete(Path.Combine(OutDir, "done.txt"));

            var eof = new WaitForEndOfFrame();
            // A fixed shot of our own: the rig's view is tilted and far.
            rig.enabled = false;
            var cam = Camera.main;
            cam.transform.position = focus + new Vector3(0f, 30f, -40f);
            cam.transform.LookAt(focus + new Vector3(0f, 1f, -2f));
            for (int i = 0; i < 20; i++) yield return eof;

            Time.captureFramerate = Fps;
            float end = LeadSeconds + 6 * StaggerSeconds + PieceSeconds + TailSeconds;
            int total = Mathf.CeilToInt(end * Fps);
            for (int f = 0; f < total; f++)
            {
                float t = f / (float)Fps;
                foreach (var p in pieces)
                {
                    float r = Mathf.Clamp01((t - p.Start) / PieceSeconds);
                    if (r >= 1f) { if (p.Seq != null) { p.Seq.Complete(); WallModuleArt.ApplyOwnerColor(p.Go, FactionColors.Get(Faction.Blue)); p.Seq = null; } }
                    else p.Seq?.Apply(r);
                }
                yield return eof;
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(frames, $"frame_{f:D4}.jpg"), shot.EncodeToJPG(92));
                Object.Destroy(shot);
            }
            Time.captureFramerate = 0;
            rig.enabled = true;
            File.WriteAllText(Path.Combine(OutDir, "done.txt"), total + " frames at " + Fps + " fps");
            Debug.Log("[WallBuildVideo] recorded " + total + " frames");
        }

        /// <summary>The flattest open ground 35-80 m from the capital for the
        /// three rows (span long, 2 x RowGap deep); returns row 1's start.</summary>
        static float3 FlattestSite(float3 cap, float span)
        {
            float best = float.MaxValue; float3 at = cap + new float3(-span * 0.5f, 0f, 30f);
            for (float r = 0f; r <= 80f; r += 5f)
                for (int a = 0; a < 24; a++)
                {
                    float ang = a * math.PI * 2f / 24f;
                    var c = cap + new float3(math.cos(ang), 0f, math.sin(ang)) * r;
                    float lo = float.MaxValue, hi = float.MinValue;
                    for (float x = -span * 0.5f - 4f; x <= span * 0.5f + 4f; x += 2.5f)
                        for (float z = -RowGap - 5f; z <= RowGap + 5f; z += 2.5f)
                        {
                            float h = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(c.x + x, c.z + z);
                            lo = math.min(lo, h); hi = math.max(hi, h);
                        }
                    float score = hi - lo + r * 0.01f + Crowd(c, span) * 5f;
                    if (score < best) { best = score; at = c + new float3(-span * 0.5f, 0f, -RowGap); }
                }
            return at;
        }

        /// <summary>Entities (buildings, units, trees) standing in the area.</summary>
        static int Crowd(float3 c, float span)
        {
            var em = Unity.Entities.World.DefaultGameObjectInjectionWorld.EntityManager;
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<LocalTransform>());
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            q.Dispose();
            int n = 0;
            foreach (var x in xfs)
                if (math.abs(x.Position.x - c.x) < span * 0.5f + 6f && math.abs(x.Position.z - c.z) < RowGap + 8f) n++;
            return n;
        }

        static bool TryCapital(out float3 pos)
        {
            pos = default;
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null) return false;
            var em = w.EntityManager;
            var q = em.CreateEntityQuery(ComponentType.ReadOnly<HallTag>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<LocalTransform>());
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            q.Dispose();
            for (int i = 0; i < facs.Length; i++)
                if (facs[i].Value == Faction.Blue) { pos = xfs[i].Position; return true; }
            return false;
        }
    }
}
