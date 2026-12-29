// CivilianKit.cs
// The Litharch of Age 0, mixed from the three Synty kits with InfantryKit's fusing
// and palette: a hedge priest in sackcloth, a hood, a plain staff with a glowing
// crystal; the Mage clips, plus a death. Like every Age 0 unit he has no culture in
// him (decision 121, developer: "All age 0 units must be age-agnostic (no culture,
// just ragged)").
//
// The Worker, the Scout and the Alanthor's Litharch were mixed here too, until they
// got models of their own (ScoutModelAuthor 2026-12-24, RiderAndWorkerAuthor 2026-12-29).
//
//   Waning Border > Art > Units > Render Civilians   (Temp/civilians/)

using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;
using L = TheWaningBorder.EditorTools.LegionarySpearmanAuthor;

namespace TheWaningBorder.EditorTools
{
    public static partial class InfantryKit
    {
        const string LitharchDir = "Assets/GameData/TechTree/Age0/Buildings/TempleOfRidan/Units/Litharch/";

        /// <summary>Undyed sackcloth: every colour of a piece brought down to
        /// rough beige and brown (the Age 0 look has no culture in it).</summary>
        static (Role, Color32)? Sackcloth(Color32 c)
        {
            float v = V(c);
            return Is(Role.Matte, (byte)(78 + 120 * v), (byte)(66 + 104 * v), (byte)(50 + 82 * v));
        }

        /// <summary>The Age 0 units still mixed here: ragged peasants (decision 121).</summary>
        static Elite[] RaggedCivilians() => new[]
        {
            new Elite
            {
                name = "Litharch", id = "Litharch", dir = LitharchDir, clips = MageClips, gold = Role.Matte, tiers = 1, keepController = true,
                // A hedge priest: the priest's robe in sackcloth, a hood, a plain
                // staff; the crystal still glows (it is how he heals).
                body = () => new[] { Paint(Body(KChr + "Priest_01.prefab", Zone.All), (c, p) => IsRole(c, Role.Cloth) ? Cloth(0.7f) : Sackcloth(c)) },
                head = () => new[]
                {
                    new Part { prefab = JAtt + "Hood_01.prefab", headSpace = true, paint = (c, p) => Sackcloth(c) },
                    new Part { prefab = JAtt + "Facial_Hair_04.prefab", paint = (c, p) => Is(Role.Matte, (byte)(120 + 60 * V(c)), (byte)(110 + 60 * V(c)), (byte)(100 + 60 * V(c))) },
                },
                main = t => Fixed(new Part { prefab = K + "Weapons/K_SM_Wep_Staff_09.prefab", scale = 1.2f, paint = (c, p) =>
                {
                    Color.RGBToHSV(c, out float h, out float s, out float v);
                    if (h > 0.45f && h < 0.6f && v > 0.5f) return Is(Role.Holy, 255, 232, 176);          // the crystal
                    return Sackcloth(c);
                } }),
            },
        };

        static Part[] Fixed(Part p) => new[] { p };

        internal static void AuthorCivilians()
        {
            Directory.CreateDirectory("Temp/civilians");
            var log = new StringBuilder();
            foreach (var e in RaggedCivilians())
            {
                string ctrl = e.dir + e.name + ".controller";
                RuntimeAnimatorController c = e.keepController
                    ? AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ctrl)
                    : L.BuildController(ctrl, e.clips, log);
                if (e.name == "Litharch") AddDeath((AnimatorController)c, e.clips[3]);
                Save(EliteRig(e, c, log), e.dir, e.name, c, log);
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText("Temp/civilians/author.txt", log.ToString());
        }

        /// <summary>The Litharch's controller had no death state.</summary>
        static void AddDeath(AnimatorController c, string clip)
        {
            var sm = c.layers[0].stateMachine;
            if (sm.states.Any(s => s.state.name == "Death")) return;
            var st = sm.AddState("Death");
            st.motion = L.Clip(clip);
            var t = sm.AddAnyStateTransition(st);
            t.hasExitTime = false;
            t.duration = 0.1f;
            t.canTransitionToSelf = false;
            t.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
            EditorUtility.SetDirty(c);
        }

        [MenuItem("Waning Border/Art/Units/Render Civilians")]
        public static void RenderCivilians()
        {
            Directory.CreateDirectory("Temp/civilians");
            foreach (var e in RaggedCivilians())
                Row("Temp/civilians/" + e.id + ".png", e.clips.SelectMany(c => new[] { 0.15f, 0.55f }.Select<float, Func<GameObject>>(t => () =>
                    Posed(e.dir + e.name + ".prefab", c, t, 1, 0))).ToArray(), true);
        }
    }
}
