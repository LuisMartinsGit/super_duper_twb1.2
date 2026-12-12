// WallArtReadablePostprocessor.cs
// Every model a WALL PIECE draws must be Read/Write: a curtain is not
// instantiated, WallArtMesh bakes the piece's meshes along the drawn curve
// by reading their vertices, and WallModuleArt rejects the whole piece when
// one mesh is unreadable (the procedural wall is drawn instead).
//
// TechTreeModelPostprocessor only reaches FBXs inside the Wall folder. A
// kit-composed piece (StoneWall/Lvl<N>/<Piece>/*.prefab) nests models from
// anywhere — Synty packs included, whose .meta files are gitignored — so a
// roof that renders fine on a House silently kills a wall segment.
//
// So after any prefab, asset or model import, every model used by a piece in
// WallModuleArt.asset (pieces and culture sets), by any WallPieceArtSO and by
// any slot of a WallLevelDefSO (Wall_Lvl1..3) is
// made bakeable — and again on every Play, because a slot dragged in the
// Inspector is not imported until the project is saved.
//
// An EMPTY slot is Unity's fake null, not C# null: it must be filtered with
// Unity's == (Add below). Letting one through threw on the first empty
// ballista slot and silently stopped every sweep (2026-12-08). Only those models, and only Read/Write, cameras and lights:
// never the rig or the materials (see TechTreeModelPostprocessor on why).

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    [InitializeOnLoad]
    public sealed class WallArtReadablePostprocessor : AssetPostprocessor
    {
        static bool _queued;

        static WallArtReadablePostprocessor()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.ExitingEditMode) Sweep();
            };
        }

        static void Add(HashSet<GameObject> set, GameObject prefab)
        {
            if (prefab != null) set.Add(prefab);   // Unity null: empty slots too
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (_queued) return;
            foreach (var p in imported)
            {
                // A model too: its import settings may just have been reset
                // (a re-export, a .meta from another machine).
                if (!p.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase)
                    && !p.EndsWith(".asset", System.StringComparison.OrdinalIgnoreCase)
                    && !p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)
                    && !p.EndsWith(".blend", System.StringComparison.OrdinalIgnoreCase)
                    && !p.EndsWith(".obj", System.StringComparison.OrdinalIgnoreCase)) continue;
                // Reimporting a model from inside an import is not allowed:
                // sweep once the editor is idle again.
                _queued = true;
                EditorApplication.delayCall += Sweep;
                return;
            }
        }

        [MenuItem("Waning Border/Art/Make Wall Art Bakeable")]
        static void Sweep()
        {
            _queued = false;
            var prefabs = new HashSet<GameObject>();
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(WallModuleArtConfig)))
            {
                var cfg = AssetDatabase.LoadAssetAtPath<WallModuleArtConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (cfg == null) continue;
                if (cfg.pieces != null)
                    foreach (var piece in cfg.pieces) if (piece != null) Add(prefabs, piece.prefab);
                if (cfg.cultureSets != null)
                    foreach (var s in cfg.cultureSets)
                    {
                        if (s == null) continue;
                        Add(prefabs, s.curtain); Add(prefabs, s.hub); Add(prefabs, s.gate);
                        Add(prefabs, s.tower); Add(prefabs, s.ballistaMount); Add(prefabs, s.trebuchetMount);
                    }
            }
            // The stone wall: every slot of every Wall_Lvl SO, listed or not.
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(TheWaningBorder.Data.WallLevelDefSO)))
            {
                var l = AssetDatabase.LoadAssetAtPath<TheWaningBorder.Data.WallLevelDefSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (l == null) continue;
                Add(prefabs, l.hub); Add(prefabs, l.segment); Add(prefabs, l.gate);
                Add(prefabs, l.tower); Add(prefabs, l.ballistaMount); Add(prefabs, l.trebuchetMount);
            }
            // Pieces not yet listed in the config (Bind Building Art adds them).
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(WallPieceArtSO)))
            {
                var piece = AssetDatabase.LoadAssetAtPath<WallPieceArtSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (piece != null) Add(prefabs, piece.prefab);
            }

            var models = new HashSet<string>();
            foreach (var prefab in prefabs)
                foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null) models.Add(AssetDatabase.GetAssetPath(mf.sharedMesh));

            bool changed = false;
            foreach (var path in models)
            {
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null || (imp.isReadable && !imp.importCameras && !imp.importLights)) continue;
                imp.isReadable = true; imp.importCameras = false; imp.importLights = false;
                imp.SaveAndReimport();
                Debug.Log($"[WallArt] {path}: Read/Write on, cameras/lights off — a wall piece bakes it.");
                changed = true;
            }
            if (changed) WallModuleArt.Invalidate();
        }
    }
}
