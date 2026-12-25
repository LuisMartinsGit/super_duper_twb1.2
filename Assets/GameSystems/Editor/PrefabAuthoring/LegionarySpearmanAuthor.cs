// LegionarySpearmanAuthor.cs
// Builds the Militia, the Age 0 spearman: a peasant with a plain spear, mixed from the
// three Synty kits by InfantryKit's recipes on the Roman soldier's skeleton
// (Idle / Move / Attack / Death). Cloth takes the player's colour at spawn
// (UnitPlayerColor). Run it through InfantryKit.AuthorAll, which also writes the
// palette the kit units share. The Alanthor Spearman he becomes is modelled by hand
// since 2026-12-25: AlanthorSoldierAuthor.
//
//   Waning Border > Art > Units > Author Garrison Infantry
//       writes Militia.prefab and Militia.controller in the unit folder and points
//       Militia.asset at them.
//   Waning Border > Art > Units > Render Garrison Infantry  (Temp/infantry/)
//
// The prefab root carries ONE scale factor, measured here, that makes his body as
// tall as the Worker's. The helpers below also serve the other kit units.

using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static class LegionarySpearmanAuthor
    {
        const string UnitDir = "Assets/GameData/TechTree/Age0/Buildings/Barracks/Units/Militia/";
        const string PrefabPath = UnitDir + "Militia.prefab";
        const string ControllerPath = UnitDir + "Militia.controller";
        const string SoPath = UnitDir + "Militia.asset";
        const string AE = "Assets/Synty/PolygonAncientEmpire/";
        const string KI = "Assets/Tools/Kevin Iglesias/Human Animations/Animations/Male/";
        const string Knight = "Assets/Tools/ExplosiveLLC/Warrior Pack Bundle 2 FREE/Knight Warrior Mecanim Animation Pack/Animations/";
        const string Out = "Temp/legionary/";

        // Sword and shield clips: other kit soldiers play them too.
        internal static readonly string[] Clips =
        {
            Knight + "Knight@Idle.FBX",
            Knight + "Knight@Run.FBX",
            Knight + "Knight@Attack1.FBX",
            KI + "Combat/HumanM@Death01.fbx",
        };

        // Where the kit sits on the rig (bone-local).
        internal static readonly Vector3 SpearPos = new Vector3(0.09f, 0.03f, -0.25f);
        internal static readonly Vector3 SpearEuler = new Vector3(-90f, 0f, 0f);
        // Scutum: face away from the back of the forearm, long side across it
        // (upright when the forearm is held level in the guard stance).
        internal static readonly Vector3 ShieldPos = new Vector3(-0.22f, 0.09f, -0.18f);
        internal static readonly Vector3 ShieldFace = new Vector3(0f, 1f, 0f);
        internal static readonly Vector3 ShieldUp = new Vector3(0f, 0f, 1f);
        /// <summary>The height every unit's body is drawn at (the first Worker's).</summary>
        internal const float UnitHeight = 1.734f;

        // The Spearman's root only matches its body to the Worker's. How large
        // units are DRAWN is UnitWorldScale.asset, for every unit at once.
        const float WorldScale = 1f;

        /// <summary>Sets only the root scale of the existing prefab (nothing is re-authored).</summary>
        [MenuItem("Waning Border/Art/Units/Spearman: match Worker height (root only)")]
        public static void ApplyWorldScale()
        {
            float workerHeight = UnitHeight;
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                float was = root.transform.localScale.x;
                root.transform.localScale = Vector3.one;
                root.transform.position = Vector3.zero;
                float body = BodyHeight(root);
                float k = workerHeight / body * WorldScale;
                root.transform.localScale = Vector3.one * k;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                string msg = $"worker body {workerHeight:0.000} m, spearman body {body:0.000} m at scale 1; root scale {was:0.000} -> {k:0.000}; spearman body now {body * k:0.000} m";
                Directory.CreateDirectory(Out);
                File.WriteAllText(Out + "world_scale.txt", msg);
                Debug.Log("[Spearman] " + msg);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static void Author()
        {
            var log = new StringBuilder();
            var levy = BuildController(ControllerPath, Clips, log);
            if (AssetDatabase.LoadMainAssetAtPath(UnitDir + "SpearmanLegionary.controller") != null)
                AssetDatabase.DeleteAsset(UnitDir + "SpearmanLegionary.controller");
            try
            {
                // As tall as the Worker (developer, 2026-11-13), measured on
                // his body: skinned meshes only, so the spear does not count.
                Save(levy, log);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                Directory.CreateDirectory(Out);
                File.WriteAllText(Out + "author.txt", log.ToString());
                Debug.Log("[LegionarySpearmanAuthor] " + log);
            }
        }

        static void Save(RuntimeAnimatorController controller, StringBuilder log)
        {
            var go = BuildRig(log, controller);
            try
            {
                float body = BodyHeight(go);
                float k = body > 0.1f ? UnitHeight / body * WorldScale : 1f;
                log.AppendLine($"militia body {body:0.000} m -> root scale {k:0.000}");
                go.transform.localScale = Vector3.one * k;
                InfantryKit.Grow(go);
                var saved = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
                var so = AssetDatabase.LoadMainAssetAtPath(SoPath);
                var ser = new SerializedObject(so);
                ser.FindProperty("prefab").objectReferenceValue = saved;
                ser.FindProperty("animatorController").objectReferenceValue = controller;
                ser.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(so);
                log.AppendLine($"saved {PrefabPath}; height {LegionaryShot.BoundsOf(go).max.y:0.00}");
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Top of the shown skinned bodies above the root, in metres.</summary>
        internal static float BodyHeight(GameObject go)
        {
            float top = 0f;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(false))
                top = Mathf.Max(top, smr.bounds.max.y - go.transform.position.y);
            return top;
        }

        internal static Transform Bone(GameObject rig, string n, StringBuilder log)
        {
            foreach (var t in rig.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            log.AppendLine("MISSING BONE " + n + " on " + rig.name);
            return null;
        }

        internal static GameObject Attach(string prefabPath, string name, Transform bone, Vector3 lp, Vector3 le, Material mat)
        {
            var a = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(a, bone);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.name = name;
            inst.transform.localPosition = lp;
            inst.transform.localRotation = Quaternion.Euler(le);
            inst.transform.localScale = Vector3.one;
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            if (mat != null) foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = mat;
            return inst;
        }

        /// <summary>Slide a spear along its own shaft until the hand grips its middle.</summary>
        internal static void HoldAtMiddle(GameObject spear)
        {
            var t = spear.transform;
            Vector3 grip = t.parent.TransformPoint(new Vector3(SpearPos.x, SpearPos.y, 0f));
            Vector3 axis = t.up;
            t.position += axis * Vector3.Dot(grip - LegionaryShot.BoundsOf(spear).center, axis);
        }

        /// <summary>A Synty character prefab as a plain rig: its one shown body, none of the hidden ones.</summary>
        internal static GameObject Character(string prefabPath, string name, Transform parent, RuntimeAnimatorController controller, bool dropAttachments)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            var kill = new List<GameObject>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
            {
                if (t == go.transform) continue;
                var smr = t.GetComponent<SkinnedMeshRenderer>();
                if (smr != null)
                {
                    if (!t.gameObject.activeSelf) kill.Add(t.gameObject);
                    else { t.localPosition = Vector3.zero; smr.updateWhenOffscreen = false; }
                }
                else if (!t.gameObject.activeSelf && t.GetComponent<Renderer>() != null) kill.Add(t.gameObject);
                else if (dropAttachments && t.name.StartsWith("SM_Chr_Attach_")) kill.Add(t.gameObject);
            }
            foreach (var k in kill) if (k != null) Object.DestroyImmediate(k);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            var anim = go.GetComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            return go;
        }

        /// <summary>The Roman soldier's skeleton, avatar and Animator with none of its meshes.</summary>
        internal static GameObject Skeleton(string name, Transform parent, RuntimeAnimatorController controller)
        {
            var go = Character(AE + "Prefabs/Characters/R_SM_Chr_Soldier_Male_01.prefab", name, parent, controller, true);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) Object.DestroyImmediate(r.gameObject);
            return go;
        }

        internal static GameObject BuildRig(StringBuilder log, RuntimeAnimatorController controller)
        {
            var root = new GameObject("Militia");
            var rig = Skeleton("Body", root.transform, controller);
            var head = Bone(rig, "Head", log);
            var hand = Bone(rig, "Hand_R", log);

            // A peasant in a straw hat.
            var body = InfantryKit.Body(rig, "Levy_Body", InfantryKit.Role.Matte, InfantryKit.LevyBody(), log);
            InfantryKit.Weld(body, rig, InfantryKit.Piece("Levy_Hat", head, Vector3.zero, Vector3.zero, InfantryKit.Role.Matte, InfantryKit.LevyHat(), log));
            var held = new GameObject("Levy_Spears");
            held.transform.SetParent(hand, false);
            var spears = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                spears[i] = InfantryKit.Piece("Spear_" + InfantryKit.TierNames[i], held.transform, SpearPos, SpearEuler, InfantryKit.Role.Matte, InfantryKit.Spear(i), log);
                HoldAtMiddle(spears[i]);
                spears[i].SetActive(i == 0);
            }
            InfantryKit.Finish(rig);

            var kit = root.AddComponent<UnitAgeKit>();
            kit.aged = new[] { body, held };
            kit.weapons = spears;
            kit.weaponTechs = new[] { "StoneWeapons" };
            // The cloth cells take the player's colour at spawn.
            root.AddComponent<UnitPlayerColor>();
            return root;
        }

        internal static AnimationClip Clip(string fbx)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx))
                if (o is AnimationClip c && !c.name.StartsWith("__preview__")) return c;
            return null;
        }

        /// <summary>Idle / Move / Attack / Death from clips[0..3], rebuilt in place so the asset keeps its guid.</summary>
        internal static AnimatorController BuildController(string path, string[] clips, StringBuilder log)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(path);

            while (c.parameters.Length > 0) c.RemoveParameter(0);
            c.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            c.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
            c.AddParameter("IsDead", AnimatorControllerParameterType.Trigger);
            c.AddParameter("AttackSpeed", AnimatorControllerParameterType.Float);
            var pars = c.parameters;
            pars[3].defaultFloat = 1f;
            c.parameters = pars;

            var sm = c.layers[0].stateMachine;
            foreach (var s in sm.states) sm.RemoveState(s.state);
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);

            AnimatorState State(string name, string fbx, Vector3 pos)
            {
                var st = sm.AddState(name, pos);
                st.motion = Clip(fbx);
                st.writeDefaultValues = true;
                if (st.motion == null) log.AppendLine("MISSING CLIP " + fbx);
                else
                {
                    var clip = (AnimationClip)st.motion;
                    log.AppendLine($"{Path.GetFileNameWithoutExtension(path)} {name}: {clip.name} {clip.length:0.00}s loop={clip.isLooping} ground speed {new Vector2(clip.averageSpeed.x, clip.averageSpeed.z).magnitude:0.00} m/s");
                }
                return st;
            }
            var idle = State("Idle", clips[0], new Vector3(260, 60));
            var move = State("Move", clips[1], new Vector3(520, 60));
            var attack = State("Attack", clips[2], new Vector3(390, 200));
            var death = State("Death", clips[3], new Vector3(390, -80));
            sm.defaultState = idle;
            attack.speedParameter = "AttackSpeed";
            attack.speedParameterActive = true;

            void Link(AnimatorState from, AnimatorState to, string par, bool value, float blend)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = false; t.hasFixedDuration = true; t.duration = blend;
                t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, par);
            }
            Link(idle, move, "IsMoving", true, 0.12f);
            Link(move, idle, "IsMoving", false, 0.12f);
            Link(idle, attack, "IsAttacking", true, 0.06f);
            Link(move, attack, "IsAttacking", true, 0.06f);
            Link(attack, idle, "IsAttacking", false, 0.15f);
            Link(attack, move, "IsMoving", true, 0.12f);
            var die = sm.AddAnyStateTransition(death);
            die.hasExitTime = false; die.hasFixedDuration = true; die.duration = 0.1f;
            die.canTransitionToSelf = false;
            die.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");

            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssets();
            return c;
        }
    }
}
