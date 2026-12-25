// ArcheryKit.cs
// Pieces of the Archery Range's old kit mixes that other kit units still use: the bow
// clips, the arrow techs, the straw hat, the crossbow's prod. The Archer, the Crossbowman
// and the Longbowman themselves are modelled by hand since 2026-12-25
// (AlanthorSoldierAuthor).

using System;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using L = TheWaningBorder.EditorTools.LegionarySpearmanAuthor;

namespace TheWaningBorder.EditorTools
{
    public static partial class InfantryKit
    {
        const string KI = "Assets/Tools/Kevin Iglesias/Human Animations/Animations/Male/";
        const string ArcherSet = "Assets/Tools/ExplosiveLLC/Warrior Pack Bundle 2 FREE/Archer Warrior Mecanim Animation Pack/Animations/";
        const string KMat = "Assets/Synty/PolygonFantasyKingdom/Materials/Alts/PolygonFantasyKingdom_Mat_01_A.mat";
        const string JGeneric = JChr + "Generic_Male_01.prefab";

        // The Kevin Iglesias bow clips aim with the RIGHT hand.
        static readonly string[] BowClips =
        {
            KI + "Combat/Bow/HumanM@BowIdle01.fbx",
            ArcherSet + "Archer@Run.FBX",
            KI + "Combat/Bow/HumanM@BowShot01 - Release.fbx",
            KI + "Combat/HumanM@Death01.fbx",
        };

        /// <summary>0 straw, 1 lacquer, 2 gilt.</summary>
        static Part Jingasa(int finish) => new Part
        {
            prefab = JAtt + "Helmet_05.prefab", headSpace = true,
            paint = (c, p) =>
            {
                Color.RGBToHSV(c, out float h, out float s, out float v);
                if (finish == 0 && s >= 0.3f)   // the hair under it keeps its colour
                {
                    float k = Mathf.Lerp(0.88f, 1f, v);   // keeps a little of the weave's shading
                    return Is(Role.Matte, (byte)(238 * k), (byte)(206 * k), (byte)(150 * k));
                }
                if (s < 0.3f) return finish == 2 ? Cloth(Mathf.Lerp(0.6f, 0.95f, v)) : null;   // the neck cloth
                return finish == 2 ? Gilt(c) : Cloth(Mathf.Lerp(0.5f, 0.85f, v));
            },
        };

        /// <summary>The crossbow's dark iron bow, by arrow tier.</summary>
        static (Role, Color32)? Prod(Color32 c, int tier)
        {
            Color.RGBToHSV(c, out _, out float s, out _);
            if (s >= 0.25f) return null;
            byte v = (byte)Mathf.Clamp(Mathf.Max(c.r, Mathf.Max(c.g, c.b)) + 70, 0, 235);
            return Edge(new Color32(v, v, v, 255), tier);
        }

        static readonly string[] ArrowTechs = { "StoneTippedArrows", "IronTippedArrows", "VeilstoneTippedArrows" };

        static GameObject[] OnePerLevel(int n, Func<int, GameObject> make)
        {
            var set = new GameObject[n];
            for (int i = 0; i < n; i++) { set[i] = make(i + 1); set[i].SetActive(i == 0); }
            return set;
        }

        static void Save(GameObject go, string dir, string unit, RuntimeAnimatorController controller, StringBuilder log)
        {
            try
            {
                float body = L.BodyHeight(go);
                float want = L.UnitHeight;
                go.transform.localScale = Vector3.one * (want / body);
                Grow(go);
                log.AppendLine($"{unit}: body {body:0.000} -> root scale {want / body:0.000}");
                var saved = PrefabUtility.SaveAsPrefabAsset(go, dir + unit + ".prefab");
                var so = AssetDatabase.LoadMainAssetAtPath(dir + unit + ".asset");
                var ser = new SerializedObject(so);
                ser.FindProperty("prefab").objectReferenceValue = saved;
                ser.FindProperty("animatorController").objectReferenceValue = controller;
                ser.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(so);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
