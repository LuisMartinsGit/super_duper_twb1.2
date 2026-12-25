// FeraldisLineupShots.cs
// Photographs the Feraldis lineup prefabs (FeraldisLineupAuthor) in the running
// Bound Trial scenario, through the game camera's own lens and light.
//
//   Waning Border > Debug > Feraldis Lineup: Shoot
//
// Temp/lineup-shots.txt, one shot a line:
//   <file> <colour|black> <distance, 0 = the game camera's own> <yaw> <spacing> <unit>[:<path>] ...
// A path's spaces are written "_". The unit "Soldier" is an Alanthor Swordsman.

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheWaningBorder.EditorTools
{
    public static class FeraldisLineupShots
    {
        const string Orders = "Temp/lineup-shots.txt";
        const int Layer = 31;
        static readonly Vector3 Stage = new Vector3(0f, 0f, 75f);

        [MenuItem("Waning Border/Debug/Feraldis Lineup: Shoot")]
        public static void Run()
        {
            var cam = UnityEngine.Camera.main;
            if (!EditorApplication.isPlaying || cam == null) { Debug.LogWarning("[Lineup] enter the Bound Trial first."); return; }
            foreach (string line in File.ReadAllLines(Orders))
                if (line.Trim().Length > 0) Shoot(cam, line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));
        }

        static void Shoot(UnityEngine.Camera main, string[] a)
        {
            bool black = a[1] == "black";
            float pitch = main.transform.eulerAngles.x;
            float own = main.transform.position.y / Mathf.Sin(pitch * Mathf.Deg2Rad);
            float distance = F(a[2]), yaw = F(a[3]), gap = F(a[4]);
            if (distance <= 0f) distance = own;
            var made = new List<GameObject>();
            var ink = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            ink.SetColor("_BaseColor", Color.black);
            var ground = UnityEngine.Terrain.activeTerrain;
            int n = a.Length - 5;
            for (int i = 0; i < n; i++)
            {
                var q = a[5 + i].Split(':');
                string file = q[0] == "Soldier" ? Soldier() : FeraldisLineupAuthor.Dir + q[0] + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(file);
                if (prefab == null) { Debug.LogWarning("[Lineup] no " + file); continue; }
                var at = Stage + new Vector3((i - (n - 1) * 0.5f) * gap, 0f, 0f);
                at.y = ground.SampleHeight(at) + ground.GetPosition().y;
                var go = Object.Instantiate(prefab, at, Quaternion.Euler(0f, 180f - 28f, 0f));
                made.Add(go);
                string path = q.Length > 1 ? q[1].Replace('_', ' ') : "";
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    int cut = t.name.IndexOf('|');
                    if (cut > 0) t.gameObject.SetActive(t.name.Substring(0, cut) == path);
                    t.gameObject.layer = Layer;
                }
                foreach (var an in go.GetComponentsInChildren<Animator>()) an.Update(0.4f);
                foreach (var p in go.GetComponentsInChildren<ParticleSystem>())
                    if (p.name.Contains("|")) p.Simulate(3f, true, true);
                if (!black) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer) { r.enabled = false; continue; }
                    var m = new Material[r.sharedMaterials.Length];
                    for (int k = 0; k < m.Length; k++) m[k] = ink;
                    r.sharedMaterials = m;
                }
            }

            var host = new GameObject("LineupCamera");
            var cam = host.AddComponent<UnityEngine.Camera>();
            cam.CopyFrom(main);
            var from = main.GetUniversalAdditionalCameraData();
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = !black && from.renderPostProcessing;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.volumeLayerMask = from.volumeLayerMask;
            var rot = Quaternion.Euler(pitch, yaw, 0f);
            var look = Stage + Vector3.up * (ground.SampleHeight(Stage) + ground.GetPosition().y + 2.2f);
            host.transform.SetPositionAndRotation(look - rot * Vector3.forward * distance, rot);
            bool fog = RenderSettings.fog;
            cam.cullingMask = black ? 1 << Layer : cam.cullingMask | 1 << Layer;
            if (black)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.86f, 0.86f, 0.84f);
                RenderSettings.fog = false;
            }

            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();   // a new camera's first frame has no history to blend with
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = null;
            RenderSettings.fog = fog;
            Directory.CreateDirectory("Temp/lineup");
            File.WriteAllBytes("Temp/lineup/" + a[0] + ".png", tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(host);
            foreach (var g in made) Object.DestroyImmediate(g);
            Object.DestroyImmediate(ink);
            Debug.Log($"[Lineup] {a[0]}: pitch {pitch:0}, fov {main.fieldOfView:0}, game camera distance {own:0}, used {distance:0}");
        }

        static string Soldier()
        {
            foreach (var u in AssetDatabase.LoadAssetAtPath<TheWaningBorder.Data.TechTreeCatalog>("Assets/Resources/TechTreeCatalog.asset").units)
                if (u != null && u.id == "Alanthor_Swordsman") return AssetDatabase.GetAssetPath(u.prefab);
            return "";
        }

        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }
}
