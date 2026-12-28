// UnitGearIcons.cs
// Pictures for the action buttons, of the units InfantryKit mixes from the Synty kits.
// The Alanthor's soldiers draw their own (AlanthorSoldierAuthor), and so does the Scout.

using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    /// <summary>
    /// Pictures for the action buttons (ActionIcons): each unit as it
    /// looks at each level, and the weapon of a weapon tech.
    ///   Waning Border > Art > Units > Render Unit and Weapon Icons
    /// writes Assets/Resources/UI/Icons/Units/<unit id>_L<level>.png and
    /// Assets/Resources/UI/Icons/Tech/<tech id>.png.
    /// </summary>
    public static class UnitGearIcons
    {
        internal const string UnitsDir = "Assets/Resources/UI/Icons/Units/";
        const string TechDir = "Assets/Resources/UI/Icons/Tech/";
        // Cloth that is the player's colour in a match is drawn neutral here.
        static readonly Color Neutral = new Color(0.78f, 0.74f, 0.66f);

        /// <summary>Sample a pose onto the shown body and bake its skinned
        /// meshes (the editor skins once a frame, not per render).</summary>
        internal static void Pose(GameObject rig, GameObject shown, AnimationClip clip, Transform stage)
        {
            if (clip != null) clip.SampleAnimation(shown, 0f);
            shown.transform.localPosition = Vector3.zero;
            shown.transform.localRotation = Quaternion.identity;
            Bake(rig);
        }

        /// <summary>Replace each shown skinned mesh by a plain one in its current pose.</summary>
        internal static void Bake(GameObject rig)
        {
            foreach (var smr in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.enabled = false;
                if (!smr.gameObject.activeInHierarchy) continue;
                var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                smr.BakeMesh(mesh, true);
                var bg = new GameObject("Baked");
                bg.transform.SetParent(smr.transform.parent, false);
                bg.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                bg.AddComponent<MeshFilter>().sharedMesh = mesh;
                bg.AddComponent<MeshRenderer>().sharedMaterials = smr.sharedMaterials;
                Object.DestroyImmediate(smr);
            }
        }

        [MenuItem("Waning Border/Art/Units/Render Unit and Weapon Icons")]
        public static void Render()
        {
            Directory.CreateDirectory(UnitsDir);
            Directory.CreateDirectory(TechDir);
            var log = new StringBuilder();
            var stage = new GameObject("IconStage");
            bool warm = false;
            try
            {
                var idle = LegionarySpearmanAuthor.Clip(LegionarySpearmanAuthor.Clips[0]);
                void Unit(string file, GameObject rig, bool aged, int level)
                {
                    rig.transform.SetParent(stage.transform, false);
                    var kit = rig.GetComponent<UnitAgeKit>();
                    kit.Apply(aged, level, 0, 0, instant: true);
                    var pc = rig.GetComponent<UnitPlayerColor>();
                    if (pc != null) pc.Apply(Neutral);
                    var shown = InfantryKit.Rig(kit);
                    Pose(rig, shown, idle, stage.transform);
                    var b = LegionaryShot.BoundsOf(rig);
                    if (!warm) { LegionaryShot.Shoot(b, 200f, 8f, 64, 64, "Temp/icon_warm.png"); warm = true; }
                    LegionaryShot.Shoot(b, 200f, 8f, 256, 256, file, false, true);
                    log.AppendLine(file);
                    Object.DestroyImmediate(rig);
                }
                Unit(UnitsDir + "Spearman_L0.png", LegionarySpearmanAuthor.BuildRig(log, null), true, 1);
                foreach (var (id, prefab) in InfantryKit.MountPrefabs())
                    for (int l = 1; l <= (id == "Alanthor_Outrider" ? 3 : 1); l++)
                    {
                        var go = InfantryKit.MountPose(prefab, l, 0, l - 1, "Rig_Idle_Center", 0f, false, Neutral);
                        go.transform.SetParent(stage.transform, true);
                        go.transform.rotation = Quaternion.Euler(0f, 40f, 0f);
                        string file = UnitsDir + id + "_L" + (id == "Alanthor_Outrider" ? l : 0) + ".png";
                        LegionaryShot.Shoot(LegionaryShot.BoundsOf(go), 200f, 8f, 256, 256, file, false, true);
                        Object.DestroyImmediate(go);
                    }
                InfantryKit.EliteIcons((id, rig) => Unit(UnitsDir + id + "_L0.png", rig, true, 1), log);

                // The spear's head and the sword of a tier, crossed - the tech
                // upgrades both. Iron and Veilstone are the Alanthor's: his
                // soldiers' author draws those.
                foreach (var (tech, tierIndex) in new[] { ("StoneWeapons", 1), ("ShardInfusedWeapons", 4) })
                {
                    var gold = InfantryKit.GoldOfTier(tierIndex);
                    var go = InfantryKit.Piece("Spear_" + InfantryKit.TierNames[tierIndex], stage.transform, Vector3.zero, Vector3.zero, gold, InfantryKit.Spear(tierIndex), log);
                    // Leaning, and turned about its own shaft so the flat of the blade faces the camera.
                    go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, 0f, -35f) * Quaternion.Euler(0f, 90f, 0f));
                    // The head end only: the top third of the shaft fills the picture.
                    var b = LegionaryShot.BoundsOf(go);
                    Vector3 tip = go.transform.TransformPoint(go.transform.InverseTransformPoint(b.center) + Vector3.up * 10f);
                    Vector3 dir = go.transform.up;
                    float len = Vector3.Dot(b.size, new Vector3(Mathf.Abs(dir.x), Mathf.Abs(dir.y), Mathf.Abs(dir.z)));
                    Vector3 headEnd = b.center + dir * (len * 0.5f - 0.27f);
                    var crop = new Bounds(headEnd, new Vector3(0.6f, 0.6f, 0.2f));
                    // The sword of the same tier, leaning the other way, its
                    // middle on the middle of the picture.
                    var sword = InfantryKit.Piece("Sword_" + InfantryKit.TierNames[tierIndex], stage.transform, Vector3.zero, Vector3.zero, gold, InfantryKit.Sword(tierIndex), log);
                    {
                        // Its length is its own Y, as the spear's: lean it the
                        // other way, the flat of the blade to the camera.
                        sword.transform.SetPositionAndRotation(Vector3.zero,
                            Quaternion.Euler(0f, 0f, 35f) * Quaternion.Euler(0f, 90f, 0f));
                        var sb = LegionaryShot.BoundsOf(sword);
                        float fit = 0.62f / Mathf.Max(0.05f, Mathf.Max(sb.size.x, sb.size.y));
                        sword.transform.localScale *= fit;
                        sb = LegionaryShot.BoundsOf(sword);
                        sword.transform.position += crop.center - sb.center + new Vector3(0f, 0f, 0.1f);
                    }
                    LegionaryShot.Shoot(crop, 180f, 0f, 256, 256, TechDir + tech + ".png", true, true);
                    Object.DestroyImmediate(sword);
                    log.AppendLine(TechDir + tech + ".png");
                    Object.DestroyImmediate(go);
                }
            }
            finally
            {
                Object.DestroyImmediate(stage);
                AssetDatabase.Refresh();
                Directory.CreateDirectory("Temp/swordsman");
                File.WriteAllText("Temp/swordsman/icons.txt", log.ToString());
                Debug.Log("[UnitGearIcons] " + log);
            }
        }
    }
}
