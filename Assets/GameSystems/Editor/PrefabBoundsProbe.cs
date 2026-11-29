// PrefabBoundsProbe.cs
// Writes the local-space mesh bounds of the prefabs listed in
// Temp/probe/bounds_in.txt to Temp/probe/bounds.txt (agent tooling: place kit
// pieces without guessing their axes).
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static class PrefabBoundsProbe
    {
        [MenuItem("Waning Border/Debug/Prefab Bounds Probe")]
        public static void Run()
        {
            var sb = new StringBuilder();
            foreach (var raw in File.ReadAllLines("Temp/probe/bounds_in.txt"))
            {
                var path = raw.Trim();
                if (path.Length == 0) continue;
                // "far <prefab> <child>": the child's vertices farthest from its pivot, in its local space.
                if (path.StartsWith("far "))
                {
                    var q = path.Split(' ');
                    var host = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(q[1]));
                    Transform Find(Transform t) { if (t.name == q[2]) return t; foreach (Transform c in t) { var f = Find(c); if (f != null) return f; } return null; }
                    var part = Find(host.transform);
                    var mesh = part.GetComponent<MeshFilter>().sharedMesh;
                    var vs = mesh.vertices;
                    System.Array.Sort(vs, (a, b) => b.sqrMagnitude.CompareTo(a.sqrMagnitude));
                    sb.AppendLine($"far {q[2]}: " + string.Join(" ", System.Linq.Enumerable.Take(vs, 6)));
                    // The extremes along each axis.
                    var mn = System.Linq.Enumerable.Aggregate(mesh.vertices, (a, b) => b.z < a.z ? b : a);
                    var mx = System.Linq.Enumerable.Aggregate(mesh.vertices, (a, b) => b.z > a.z ? b : a);
                    var hi = System.Linq.Enumerable.Aggregate(mesh.vertices, (a, b) => b.y > a.y ? b : a);
                    var lo = System.Linq.Enumerable.Aggregate(mesh.vertices, (a, b) => b.y < a.y ? b : a);
                    sb.AppendLine($"  minZ {mn} maxZ {mx} maxY {hi} minY {lo}");
                    Object.DestroyImmediate(host);
                    continue;
                }
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (go == null) { sb.AppendLine(path + " MISSING"); continue; }
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = mf.sharedMesh; if (m == null) continue;
                    var b = m.bounds;
                    sb.AppendLine($"{Path.GetFileNameWithoutExtension(path)} [{mf.name}] center {b.center} size {b.size} tris {m.triangles.Length / 3} localRot {mf.transform.localEulerAngles}");
                }
                foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    sb.AppendLine($"{Path.GetFileNameWithoutExtension(path)} [skinned {smr.name}] size {smr.sharedMesh.bounds.size}");
                // The hierarchy, with each renderer's bounds in the prefab root's space.
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(go);
                inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                inst.transform.localScale = Vector3.one;
                void Walk(Transform t, string indent)
                {
                    var r = t.GetComponent<Renderer>();
                    string b = r != null ? $" bounds c{r.bounds.center} s{r.bounds.size}" : "";
                    sb.AppendLine($"{indent}{t.name} pos{t.position} rot{t.eulerAngles}{b}");
                    foreach (Transform c in t) Walk(c, indent + "  ");
                }
                Walk(inst.transform, "    ");
                var comps = inst.GetComponentsInChildren<MonoBehaviour>(true);
                foreach (var c in comps) if (c != null) sb.AppendLine("    component " + c.GetType().Name + " on " + c.name);
                Object.DestroyImmediate(inst);
            }
            File.WriteAllText("Temp/probe/bounds.txt", sb.ToString());
        }
    }
}
