// KitPieceSizes.cs
// Measures Synty kit prefabs (bounds relative to the pivot, at scale 1) so a
// composition can place pieces by what they are, not by guessed pivots.
//   Waning Border > Art > Kit Piece Sizes   (or -executeMethod ...KitPieceSizes.Run)
// Writes Build/kit-piece-sizes.txt: name | size | min | max | materials.

using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.EditorTools
{
    public static class KitPieceSizes
    {
        static readonly (string dir, string pattern)[] Sets =
        {
            ("Assets/Synty/PolygonSamuraiEmpire/Prefabs/Buildings", "J_SM_Bld_"),
            ("Assets/Synty/PolygonAncientEmpire/Prefabs/Buildings", "R_SM_Bld_"),
            ("Assets/Synty/PolygonSamuraiEmpire/Prefabs/Props", "J_SM_Prop_"),
            ("Assets/Synty/PolygonAncientEmpire/Prefabs/Props", "R_SM_Prop_"),
            ("Assets/Synty/PolygonFantasyKingdom/Prefabs", "K_SM_Prop_"),
        };

        [MenuItem("Waning Border/Art/Kit Piece Sizes")]
        public static void Run()
        {
            var sb = new StringBuilder("name | size | min | max | materials\n");
            foreach (var (dir, pattern) in Sets)
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { dir }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string name = Path.GetFileNameWithoutExtension(path);
                    if (!name.StartsWith(pattern)) continue;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var rs = prefab.GetComponentsInChildren<Renderer>(true).Where(r => r is MeshRenderer || r is SkinnedMeshRenderer).ToArray();
                    if (rs.Length == 0) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    go.transform.localScale = Vector3.one;
                    var b = new Bounds();
                    bool first = true;
                    foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    {
                        if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                        if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                    }
                    string mats = string.Join(",", rs.SelectMany(r => r.sharedMaterials).Where(m => m != null).Select(m => m.name).Distinct().Take(4));
                    sb.Append($"{name} | {V(b.size)} | {V(b.min)} | {V(b.max)} | {mats}\n");
                    Object.DestroyImmediate(go);
                }
            }
            Directory.CreateDirectory("Build");
            File.WriteAllText("Build/kit-piece-sizes.txt", sb.ToString());
            Debug.Log("[KitPieceSizes] written");
        }

        /// <summary>Batch mode: Dump Prefab Pieces over Build/piece-dump-jobs.txt, results copied
        /// to Build/piece-dump/ (batch mode clears Temp/ on exit).</summary>
        public static void DumpPieces()
        {
            Directory.CreateDirectory("Temp");
            File.Copy("Build/piece-dump-jobs.txt", "Temp/piece-dump.txt", true);
            TheWaningBorder.EditorTools.PrefabAuthoring.PrefabPieceDump.Run();
            Directory.CreateDirectory("Build/piece-dump");
            foreach (var f in Directory.GetFiles("Temp/piece-dump")) File.Copy(f, Path.Combine("Build/piece-dump", Path.GetFileName(f)), true);
        }

        static string V(Vector3 v) => $"{v.x:0.00},{v.y:0.00},{v.z:0.00}";
    }
}
