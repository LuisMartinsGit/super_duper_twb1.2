// MapBuilderCompact.cs
// EDITOR-ONLY: build the compact maps, the five closer-quarters redesigns of
// 2026-11-14 (docs/Design/Maps/Compact_Maps.md).
//   Waning Border > Maps > Build + Bake <map>
//
// Each keeps the CONCEPT of a larger map on half its ground with the players
// closer, redrawn so every territory still holds its nodes, a Farm with its
// whole field and Houses (tools/maps/layoutkit.py's building-room probe). They
// carried their originals' names until 2026-12-28; MapRegistry.CurrentName
// still knows the old scene names.
//
// THE LAYOUT IS DATA: tools/maps/<map>/layout.py --export writes heights.r16,
// the masks and layout.json; MapBuilderFromLayout builds the scene with
// LayoutMapStandardSpec. Each has a land of its own: Forgefall is a volcano
// (TerrainVolcanoPass), the other four are wild lands (TerrainWildsPass).

using System.IO;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class MapBuilderCompact
    {
        // Tree ATTEMPTS and the share of the mountain fringe planted: only what
        // the builder scatters before the map's own pass replaces it.
        private static LayoutMapSpec Make(string name, int seed, int trees, System.Action dress = null, System.Action bake = null) =>
            LayoutMapStandardSpec.Make(name, name, "tools/maps/" + name.ToLowerInvariant(), seed, trees, name, fringePercent: 45, dress: dress, bake: bake);

        private static LayoutMapSpec Sallowmere => Make("Sallowmere", 0x4A02, 30000, TerrainWildsPass.Sallowmere.Run, TerrainWildsPass.Sallowmere.BakeLobby);
        private static LayoutMapSpec Palecap => Make("Palecap", 0x4F02, 60000, TerrainWildsPass.Palecap.Run, TerrainWildsPass.Palecap.BakeLobby);
        private static LayoutMapSpec Redmarch => Make("Redmarch", 0x5B02, 40000, TerrainWildsPass.Redmarch.Run, TerrainWildsPass.Redmarch.BakeLobby);
        private static LayoutMapSpec Forgefall => Make("Forgefall", 0x7302, 40000, TerrainVolcanoPass.Run, TerrainVolcanoPass.BakeLobby);
        private static LayoutMapSpec Petalford => Make("Petalford", 0xF502, 60000, TerrainWildsPass.Petalford.Run, TerrainWildsPass.Petalford.BakeLobby);
        private static LayoutMapSpec[] All => new[] { Sallowmere, Palecap, Redmarch, Forgefall, Petalford };

        [MenuItem("Waning Border/Maps/Build + Bake Sallowmere (256 m, 4P)")]
        public static void BuildSallowmere() => MapBuilderFromLayout.BuildAndBake(Sallowmere);

        [MenuItem("Waning Border/Maps/Build + Bake Palecap (384 m, 8P)")]
        public static void BuildPalecap() => MapBuilderFromLayout.BuildAndBake(Palecap);

        [MenuItem("Waning Border/Maps/Build + Bake Redmarch (384 x 224 m, 5P)")]
        public static void BuildRedmarch() => MapBuilderFromLayout.BuildAndBake(Redmarch);

        [MenuItem("Waning Border/Maps/Build + Bake Forgefall (320 m, 3P)")]
        public static void BuildForgefall() => MapBuilderFromLayout.BuildAndBake(Forgefall);

        [MenuItem("Waning Border/Maps/Build + Bake Petalford (512 m, 6P)")]
        public static void BuildPetalford() => MapBuilderFromLayout.BuildAndBake(Petalford);

        /// <summary>Batch entry: every compact map
        /// (-executeMethod TheWaningBorder.Core.Maps.EditorTools.MapBuilderCompact.BuildAll).</summary>
        public static void BuildAll()
        {
            foreach (var spec in All) MapBuilderFromLayout.BuildAndBake(spec);
        }

        /// <summary>Batch entry: open each built scene and photograph it
        /// (BiomeShotProbe -> Temp/biome-shots/, copied to Build/_shots).</summary>
        public static void ShootAll()
        {
            Directory.CreateDirectory("Build/_shots");
            foreach (var spec in All)
            {
                string scene = $"{spec.Folder}/{spec.SceneName}.unity";
                if (!File.Exists(scene)) continue;
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene);
                TheWaningBorder.EditorTools.BiomeShotProbe.Shoot();
                // Temp/ is wiped when a batch-mode editor exits: keep the shots.
                foreach (var f in Directory.GetFiles("Temp/biome-shots", spec.SceneName + "_*.png"))
                    File.Copy(f, Path.Combine("Build/_shots", Path.GetFileName(f)), true);
            }
        }

        /// <summary>Batch entry for one map by scene name (-twbMapBuild Sallowmere).</summary>
        public static void BuildOne()
        {
            string want = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-twbMapBuild") want = args[i + 1];
            foreach (var spec in All)
                if (spec.SceneName == want) { MapBuilderFromLayout.BuildAndBake(spec); return; }
            Debug.LogError($"[MapBuilderCompact] no compact map called \"{want}\"");
        }
    }
}
