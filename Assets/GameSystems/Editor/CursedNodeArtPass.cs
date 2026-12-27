// CursedNodeArtPass.cs
// EDITOR-ONLY: makes the curse's nodes the game loads out of their art
// (docs/Design/Art_Direction.md § 6.12). The models come from Blender
// (tools/blender/curse/nodes.py) and lie in TechTree/Border/SmallNode/Art:
//
//   Cursed <Land> <Kind>.fbx     the four versions of that resource node, taken, in metres
//   Cursed Heart.fbx             the one heart that hangs over each
//   cursed_nodes.csv (tools)     the box each has to fill, where its heart hangs,
//                                where the curse goes out from
//
// What it does: sets the import settings, checks that every mesh arrived at the
// size and turn it was exported with and that the points its pieces grow from came
// along, makes the two materials (their numbers are written once and then tuned by
// hand), one CursedNodeSet a land in Resources/ResourceNodes, beside the land's own,
// and, if there is none yet, CursedNodeVisual.asset.
//
// Re-runnable; run it after new art was exported. Reports to Temp/cursed-nodes.txt.

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Rendering;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using static TheWaningBorder.Core.Maps.EditorTools.PaintedMapKit;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class CursedNodeArtPass
    {
        const string Home = "Assets/GameData/TechTree/Border/SmallNode";
        const string Plan = "tools/blender/curse";
        const string List = "cursed_nodes.csv";
        const string HeartName = "Cursed Heart";

        static readonly PaintedMapKit _kit = new PaintedMapKit(Home + "/Art", Plan);
        static readonly NodeKind[] Kinds = { NodeKind.Supplies, NodeKind.Iron, NodeKind.Veilstone };
        static readonly NodeLand[] Lands = { NodeLand.Savannah, NodeLand.Forest, NodeLand.Citadel, NodeLand.Volcano };

        [MenuItem("Waning Border/Art/Cursed Nodes: Import Art And Build Sets")]
        public static void Run() => Reported("Cursed nodes", "cursed-nodes.txt", Build);

        static bool Build(StringBuilder report)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { report.AppendLine("FAILED: play mode"); return false; }

            var models = new List<string> { HeartName };
            foreach (var land in Lands) foreach (var kind in Kinds) models.Add($"Cursed {land} {kind}");
            int changed = 0;
            foreach (var n in models) changed += _kit.ImportModel(n, false, false);
            report.AppendLine($"import settings: {changed} file(s) set");

            var meshes = _kit.LoadMeshes(models.ToArray(), report, out bool sized, (List, 1));
            if (!sized || !Rooted(meshes, report)) return false;

            Material crystal = _kit.Mat("Cursed Crystal", "TWB/Curse/Node", null, m =>
            {
                Stone(m);
                m.SetColor("_Light", Glow(EmissiveLadder.CurseHeart, 0.42f));
            });
            Material light = _kit.Mat("Cursed Heart", "TWB/Curse/Node", m => m.SetFloat("_Heart", 1f), m =>
            {
                Stone(m);
                m.SetColor("_Light", Glow(EmissiveLadder.CurseHeart, 1f));
            });

            var places = Places();
            foreach (var land in Lands)
            {
                CursedNodeSet.Model[] Versions(NodeKind kind)
                {
                    var all = new CursedNodeSet.Model[4];
                    for (int v = 0; v < all.Length; v++)
                    {
                        string name = $"Cursed {land} {kind} {"ABCD"[v]}";
                        all[v] = places[name];
                        all[v].mesh = meshes[name];
                    }
                    return all;
                }
                var set = ResourceNodeArtPass.Asset<CursedNodeSet>($"{ResourceNodeArtPass.Sets}/Cursed {land}.asset");
                set.supplies = Versions(NodeKind.Supplies);
                set.iron = Versions(NodeKind.Iron);
                set.veilstone = Versions(NodeKind.Veilstone);
                set.heart = meshes[HeartName];
                set.crystal = crystal;
                set.light = light;
                EditorUtility.SetDirty(set);
            }
            report.AppendLine($"sets: {Lands.Length} lands in {ResourceNodeArtPass.Sets}");
            MakeConfig(report);
            AssetDatabase.SaveAssets();
            ComponentConfig.Invalidate();
            return true;
        }

        /// <summary>The mineral's four colours, linear as the approved page has them.</summary>
        static void Stone(Material m)
        {
            m.SetColor("_Ink", new Color(0.020f, 0.008f, 0.050f).gamma);
            m.SetColor("_Violet", new Color(0.152f, 0.045f, 0.272f).gamma);
            m.SetColor("_Green", new Color(0.215f, 0.370f, 0.185f).gamma);
            m.SetColor("_Pale", new Color(0.700f, 0.800f, 0.620f).gamma);
        }

        /// <summary>A rung of the ladder (a screen colour so many times as bright), linear: that is how a material's HDR
        /// colour is read. share: how much of it.</summary>
        static Color Glow(Color rung, float share)
        {
            float times = Mathf.Max(rung.r, rung.g, rung.b);
            var c = (rung / times).linear * (times * share);
            c.a = 1f;
            return c;
        }

        /// <summary>Where the heart hangs and where the curse goes out from, by the mesh's name.</summary>
        static Dictionary<string, CursedNodeSet.Model> Places()
        {
            float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            var all = new Dictionary<string, CursedNodeSet.Model>();
            var lines = File.ReadAllLines($"{Plan}/{List}");
            for (int i = 1; i < lines.Length; i++)
            {
                var c = lines[i].Split(',');
                if (c.Length < 13) continue;
                all[c[0]] = new CursedNodeSet.Model { heart = new Vector3(F(c[8]), F(c[9]), F(c[10])), floor = F(c[11]), top = F(c[12]) };
            }
            return all;
        }

        /// <summary>Did the points the pieces grow from arrive in the mesh's own space? They travel as texture
        /// coordinates, which no importer turns with the mesh: a piece whose root is mirrored would grow across the node.</summary>
        static bool Rooted(Dictionary<string, Mesh> meshes, StringBuilder report)
        {
            float worst = 0f, best = float.MaxValue;
            bool ok = true;
            foreach (var pair in meshes)
            {
                if (pair.Key == HeartName) continue;
                using var all = MeshUtility.AcquireReadOnlyMeshData(pair.Value);
                int count = all[0].vertexCount;
                using var at = new NativeArray<Vector3>(count, Allocator.TempJob);
                using var xy = new NativeArray<Vector2>(count, Allocator.TempJob);
                using var z = new NativeArray<Vector2>(count, Allocator.TempJob);
                using var was = new NativeArray<Vector2>(count, Allocator.TempJob);
                all[0].GetVertices(at);
                all[0].GetUVs(1, xy);
                all[0].GetUVs(2, z);
                all[0].GetUVs(3, was);
                float straight = 0f, mirrored = 0f, its = 0f;
                for (int i = 0; i < count; i++)
                {
                    var root = new Vector3(xy[i].x, xy[i].y, z[i].x);
                    straight += Vector3.Distance(at[i], root) / count;
                    mirrored += Vector3.Distance(new Vector3(-at[i].x, at[i].y, at[i].z), root) / count;
                    if (was[i].x > 0.5f) its += 1f / count;
                }
                worst = Mathf.Max(worst, straight);
                best = Mathf.Min(best, mirrored);
                if (straight < mirrored * 0.8f && its > 0.02f) continue;
                ok = false;
                report.AppendLine($"  {pair.Key}: {straight:F2} m from its roots, {mirrored:F2} m if they were mirrored; {its:P0} keeps an old colour");
            }
            report.AppendLine((ok ? "" : "FAILED: ") + $"roots: a corner is at most {worst:F2} m from its own on the mean of a mesh, at least {best:F2} m if they were mirrored");
            return ok;
        }

        static void MakeConfig(StringBuilder report)
        {
            string path = Home + "/CursedNodeVisual.asset";
            bool made = AssetDatabase.LoadAssetAtPath<CursedNodeVisualConfig>(path) == null;
            var cfg = ResourceNodeArtPass.Asset<CursedNodeVisualConfig>(path);
            if (made)
            {
                cfg.nodeReach = 3f;
                cfg.growSeconds = 2.2f;
                cfg.fallSeconds = 3.8f;
                cfg.bareSize = 0.62f;
                cfg.shatter = ResourceNodeArtPass.ClipsOf("Prefabs/Veilstone/P_VeilstoneOutcropping_GemA");
                cfg.shatterVolume = 0.7f;
                EditorUtility.SetDirty(cfg);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<ComponentConfigCatalog>(ResourceNodeArtPass.CatalogPath);
            if (!catalog.configs.Contains(cfg))
            {
                catalog.configs.Add(cfg);
                EditorUtility.SetDirty(catalog);
            }
            report.AppendLine($"numbers: {(made ? "made" : "kept as they were tuned")}, {cfg.shatter.Length} sounds");
        }
    }
}
