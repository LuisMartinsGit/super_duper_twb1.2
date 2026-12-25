// CivilianKit.cs
// The Worker and the Litharch (developer, 2026-11-25), mixed from the three
// Synty kits with InfantryKit's fusing and palette. One look each. The Scout was
// the third until he got a model of his own (2026-12-24, ScoutModelAuthor).
//
// Since decision 121 (2026-11-26) the looks below are the ALANTHOR units'
// (Alanthor_Worker / _Litharch, own SOs under Civs/Alanthor); the Age 0
// units are ragged peasants of the Militia's kind, with no culture in them
// (developer: "All age 0 units must be age-agnostic (no culture, just ragged)").
//
//   Worker    a smith's apron over a kimono, Roman sandals, a headcloth, a hammer;
//             his own controller (idle, walk, build, mine, death)
//   Litharch  the healing and cleansing priest: white and gold vestments, a
//             mitre ringed with a golden laurel, a white beard, a living staff with a glowing crystal;
//             the Mage clips, plus a death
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
        const string FortUnits = "Assets/GameData/TechTree/Age0/Buildings/Fortress/Units/";
        const string LitharchDir = "Assets/GameData/TechTree/Age0/Buildings/TempleOfRidan/Units/Litharch/";
        const string WorkerAnim = FortUnits + "Worker/Animations/";
        const string AlanthorFort = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Fortress/Units/";
        const string AlanthorLitharch = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/TempleOfRidan/Units/Litharch/";

        /// <summary>Undyed sackcloth: every colour of a piece brought down to
        /// rough beige and brown (the Age 0 look has no culture in it).</summary>
        static (Role, Color32)? Sackcloth(Color32 c)
        {
            float v = V(c);
            return Is(Role.Matte, (byte)(78 + 120 * v), (byte)(66 + 104 * v), (byte)(50 + 82 * v));
        }

        /// <summary>The Age 0 units: ragged peasants (decision 121).</summary>
        static Elite[] RaggedCivilians() => new[]
        {
            new Elite
            {
                name = "Worker", id = "Worker", dir = FortUnits + "Worker/", clips = WorkerClips, gold = Role.Matte, tiers = 1, keepController = true,
                body = () => LevyBody(),
                head = () => LevyHat(),
                off = t => Fixed(new Part { prefab = K + "Items/K_SM_Item_Hammer_04.prefab", scale = 1.15f }),
            },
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
        static readonly string[] WorkerClips =
        {
            WorkerAnim + "idle.fbx", WorkerAnim + "Walk.fbx", WorkerAnim + "Build/left_loop.fbx", WorkerAnim + "death.fbx", WorkerAnim + "Mine.fbx",
        };

        static Part[] Fixed(Part p) => new[] { p };

        /// <summary>The knights' kit's dull reds (a scarf, a stole): the player's colour.</summary>
        static (Role, Color32)? Reds(Color32 c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            return (h < 0.045f || h > 0.94f) && s > 0.45f && v > 0.3f ? Cloth(Mathf.Lerp(0.5f, 0.95f, v)) : null;
        }

        static (Role, Color32)? Vestment(Color32 c)
        {
            if (IsRole(c, Role.Gold)) return Gilt(c);
            return Reds(c);
        }

        static Elite[] Civilians() => new[]
        {
            new Elite
            {
                name = "Worker", id = "Alanthor_Worker", dir = AlanthorFort + "Worker/", ctrl = FortUnits + "Worker/Worker.controller",
                clips = WorkerClips, gold = Role.Matte, tiers = 1, keepController = true,
                body = () => new[] { Body(KChr + "Blacksmith_Male_01.prefab", Zone.Head | Zone.Torso | Zone.Thigh), Body(JGeneric, Zone.UpperArm | Zone.ForeArm), Body(RSoldier, Zone.Shin) },
                head = () => new[] { new Part { prefab = JAtt + "Hat_04.prefab", paint = (c, p) => Cloth(Mathf.Lerp(0.5f, 0.85f, V(c))) } },
                // His build and mine clips swing the LEFT arm.
                off = t => Fixed(new Part { prefab = K + "Items/K_SM_Item_Hammer_04.prefab", scale = 1.15f }),
            },
            new Elite
            {
                name = "Litharch", id = "Alanthor_Litharch", dir = AlanthorLitharch, ctrl = LitharchDir + "Litharch.controller",
                clips = MageClips, tiers = 1, keepController = true,
                body = () => new[] { Paint(Body(KChr + "Priest_01.prefab", Zone.All), (c, p) => Vestment(c)) },
                head = () => new[]
                {
                    new Part { prefab = KAtt + "Priest_Hat_01.prefab", paint = (c, p) => Vestment(c) },
                    new Part { prefab = JAtt + "Facial_Hair_04.prefab", paint = (c, p) => Is(Role.Matte, (byte)(170 + 70 * V(c)), (byte)(168 + 70 * V(c)), (byte)(160 + 70 * V(c))) },
                    new Part { prefab = RAtt + "Crown_Leaf_02.prefab", material = RMat, scale = 1.04f, paint = (c, p) => Gilt(c) },
                },
                back = () => new[] { new Part { prefab = KAtt + "Mage_Cape_01.prefab", paint = (c, p) => IsRole(c, Role.Gold) ? Gilt(c) : Is(Role.Matte, 232, 228, 218) } },
                main = t => Fixed(new Part { prefab = K + "Weapons/K_SM_Wep_Staff_09.prefab", scale = 1.2f, paint = (c, p) =>
                {
                    Color.RGBToHSV(c, out float h, out float s, out float v);
                    if (h > 0.45f && h < 0.6f && v > 0.5f) return Is(Role.Holy, 255, 232, 176);          // the crystal
                    if (h > 0.2f && h < 0.42f) return Is(Role.Gold, (byte)(250 * Mathf.Lerp(0.65f, 1f, v)), (byte)(188 * Mathf.Lerp(0.65f, 1f, v)), 84);  // the leaves
                    return Is(Role.Matte, (byte)Mathf.Min(255, c.r + 90), (byte)Mathf.Min(255, c.g + 95), (byte)Mathf.Min(255, c.b + 95));   // pale wood
                } }),
            },
        };

        internal static void AuthorCivilians()
        {
            Directory.CreateDirectory("Temp/civilians");
            var log = new StringBuilder();
            foreach (var e in Civilians().Concat(RaggedCivilians()))
            {
                string ctrl = e.ctrl ?? e.dir + e.name + ".controller";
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
            foreach (var e in Civilians().Concat(RaggedCivilians()))
                Row("Temp/civilians/" + e.id + ".png", e.clips.SelectMany(c => new[] { 0.15f, 0.55f }.Select<float, Func<GameObject>>(t => () =>
                    Posed(e.dir + e.name + ".prefab", c, t, 1, 0))).ToArray(), true);
        }
    }
}
