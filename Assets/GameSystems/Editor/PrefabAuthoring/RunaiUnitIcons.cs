// RunaiUnitIcons.cs
// Pictures of the Runai caravan, its soldiers and the two heroes of the
// Fortress for the round frames of the panels (Portraits). They wear stand-ins
// for now (developer, 2026-12-30): run this again when they get models of their
// own.

using System.Text;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Data;

namespace TheWaningBorder.EditorTools
{
    /// <summary>
    ///   Waning Border > Art > Units > Render Runai Unit Icons
    /// writes Assets/Resources/UI/Icons/Units/&lt;unit id&gt;_L0.png.
    /// </summary>
    public static class RunaiUnitIcons
    {
        [MenuItem("Waning Border/Art/Units/Render Runai Unit Icons")]
        public static void Render()
        {
            var log = new StringBuilder("[RunaiUnitIcons]\n");
            // Else a shader that is not compiled yet is drawn as a flat cyan shape.
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                foreach (var guid in AssetDatabase.FindAssets("t:UnitDefSO", new[]
                         { "Assets/GameData/TechTree/Civs/Runai/Units", "Assets/GameData/TechTree/Civs/Runai/Buildings/Fortress/Units" }))
                {
                    var so = AssetDatabase.LoadAssetAtPath<UnitDefSO>(AssetDatabase.GUIDToAssetPath(guid));
                    if (so != null && so.prefab != null && Closer(so.id) > 0f) Render(so, log);
                }
            }
            finally { ShaderUtil.allowAsyncCompilation = async; }
            AssetDatabase.Refresh();
            Debug.Log(log.ToString());
        }

        /// <summary>How much of its size the picture is taken by: what is long, or carries
        /// a tall flag, would be small in the frame. 0: no picture of it here.</summary>
        private static float Closer(string id) => id switch
        {
            "Runai_Caravan" => 0.62f,
            "Runai_EscortRider" => 0.85f,
            "Runai_Wayfinder" => 0.55f,
            "Runai_EscortGuard" or "Runai_EscortArcher" or "Runai_CaravanMaster" => 1f,
            _ => 0f,
        };

        private static void Render(UnitDefSO so, StringBuilder log)
        {
            var go = Object.Instantiate(so.prefab);
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                // Standing at ease, not with the arms out as it was modelled.
                foreach (var a in go.GetComponentsInChildren<Animator>())
                {
                    if (so.animatorController != null && a.runtimeAnimatorController == null) a.runtimeAnimatorController = so.animatorController;
                    if (a.runtimeAnimatorController == null) continue;
                    a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    a.Rebind();
                    a.Update(0.1f);
                }
                UnitGearIcons.Bake(go);
                var b = LegionaryShot.BoundsOf(go);
                log.AppendLine(so.id + "  " + b.size.ToString("0.0"));
                b.extents *= Closer(so.id);
                LegionaryShot.Shoot(b, 200f, 12f, 256, 256, UnitGearIcons.UnitsDir + so.id + "_L0.png", false, true);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
