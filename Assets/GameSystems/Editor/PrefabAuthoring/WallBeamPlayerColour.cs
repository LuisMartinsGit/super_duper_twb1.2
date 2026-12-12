// WallBeamPlayerColour.cs
// Waning Border > Art > Walls > Player Colour Beams (L3)
//
// The level 3 stone wall's horizontal lacquer beam — the red band across
// every segment's face and round the hub's base — wears the PLAYER's colour
// (2026-12-08); its golden boss in the middle stays gold. The beam samples a
// swatch palette (Al_Lacquer_Palette), so a plain tint would turn the gold
// too: instead its renderers move to Al_Lacquer_PlayerPalette, a copy of
// Al_Lacquer, whose RED swatches WallModuleArt.SetOwnerTint repaints per
// owner at runtime. The pillars and every other lacquer part keep Al_Lacquer.
//
// Only the material slot of the beam renderers in each prefab's "Beams"
// build group changes. Re-running is harmless.

using System.IO;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static class WallBeamPlayerColour
    {
        const string Root = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/StoneWall/";
        static readonly string[] Prefabs =
        {
            Root + "Lvl3/Hub_Tower/Alanthor_wall_hub_3.prefab",
            Root + "Lvl3/Segment/Alanthor_wall_segment_3.prefab",
        };
        const string Lacquer = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Art/Oriental/Al_Lacquer.mat";
        const string PlayerLacquer = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Art/Oriental/Al_Lacquer"
                                     + WallModuleArt.PlayerPaletteTag + ".mat";

        [MenuItem("Waning Border/Art/Walls/Player Colour Beams (L3)")]
        public static void Run()
        {
            var lacquer = AssetDatabase.LoadAssetAtPath<Material>(Lacquer);
            if (lacquer == null) { Debug.LogError("[WallBeams] Al_Lacquer.mat missing."); return; }
            if (AssetDatabase.LoadAssetAtPath<Material>(PlayerLacquer) == null)
                AssetDatabase.CopyAsset(Lacquer, PlayerLacquer);
            var player = AssetDatabase.LoadAssetAtPath<Material>(PlayerLacquer);

            foreach (var path in Prefabs)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                int changed = 0;
                try
                {
                    foreach (Transform group in root.transform)
                    {
                        if (group.name.IndexOf("- Beams", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                        foreach (var r in group.GetComponentsInChildren<MeshRenderer>(true))
                        {
                            var mf = r.GetComponent<MeshFilter>();
                            if (mf == null || mf.sharedMesh == null
                                || mf.sharedMesh.name.IndexOf("Lacquer_Beam", System.StringComparison.OrdinalIgnoreCase) < 0)
                                continue;
                            var mats = r.sharedMaterials;
                            bool any = false;
                            for (int i = 0; i < mats.Length; i++)
                                if (mats[i] == lacquer) { mats[i] = player; any = true; }
                            if (!any) continue;
                            r.sharedMaterials = mats;
                            changed++;
                        }
                    }
                    if (changed > 0) PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
                Debug.Log($"[WallBeams] {Path.GetFileName(path)}: {changed} beam renderer(s) on {player.name}.");
            }
            WallModuleArt.Invalidate();
        }
    }
}
