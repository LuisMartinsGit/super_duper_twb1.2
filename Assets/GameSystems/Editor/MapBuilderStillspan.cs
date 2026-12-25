// MapBuilderStillspan.cs
// EDITOR-ONLY: build "Stillspan" — four plateaus in a sea of mist, joined by bridges that cross over each other.
//   Waning Border > Maps > Build Stillspan (640m, 4 players)
//
// THE DESIGN (docs/Design/Maps/Stillspan.md, 2026-12-25): one plateau for each
// player, six territories wide and with nothing rich on it; everything rich lies
// on small islands far below, between the bridges. Every crossing is a real
// overpass: one army walks over it while another walks under.
//
// THE LAYOUT IS DATA: tools/maps/stillspan/layout.py (over spankit.py, which
// adds bridges to layoutkit.py) writes heights.r16, the masks, layout.json and
// decks.json with --export; MapBuilderFromLayout builds the ground and
// SpanBridges the walking surface of the bridges. The chasm is the layout's
// deep water: its WaterPlane is the surface of the mist.
//
// THE LOOK is TerrainSpanPass's, which runs at the end of every build.

using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class MapBuilderStillspan
    {
        private static readonly LayoutMapSpec Spec =
            LayoutMapStandardSpec.Make("Stillspan", "Stillspan", "tools/maps/stillspan", 0x5B4A, 0,
                dress: TerrainSpanPass.Run, bake: TerrainSpanPass.BakeLobby);

        [MenuItem("Waning Border/Maps/Build Stillspan (640m, 4 players)")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog(Spec.MapName,
                    $"Generate {Spec.MapName}?\n\n  640x640m, 4 players\n" +
                    $"  Layout from {Spec.LayoutFolder}/ (run layout.py --export first)\n\n" +
                    $"Overwrites {Spec.SceneName}.unity and its TerrainData.",
                    "Build", "Cancel"))
                return;
            MapBuilderFromLayout.Build(Spec);
        }

        [MenuItem("Waning Border/Maps/Build + Bake Stillspan")]
        public static void BuildAndBake() => MapBuilderFromLayout.BuildAndBake(Spec);
    }
}
