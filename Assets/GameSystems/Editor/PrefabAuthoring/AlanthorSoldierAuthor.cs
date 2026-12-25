// AlanthorSoldierAuthor.cs
// Builds the soldiers of the Garrison (Spearman, Swordsman) and of the Archery Range (Archer,
// Crossbowman, Longbowman) from the files in their Art/ folders, inside the prefabs the unit SOs
// already point at. They took the place of the kit mixes InfantryKit used to write.
//
//   Waning Border > Art > Units > Author Alanthor Soldiers         after a re-export
//   Waning Border > Art > Units > Render Alanthor Soldier Icons    Resources/UI/Icons/Units and Tech
//   Waning Border > Art > Units > Check Alanthor Soldiers          Temp/soldiers: numbers and pictures
//
// One skeleton a man, and on it a body for each building level, shield and all, with a sheet of
// textures of its own. What he holds follows the weapon techs and is painted on ONE sheet that all
// five share (Buildings/Art/Soldiers): a spear or a sword is a plain mesh that hangs from the hand,
// a bow or a crossbow bends and is skinned. UnitAgeKit shows the right pieces.
//
// His bones are not objects of the scene (optimizeGameObjects), because there are armies of him.
// Only the bone that carries a spear or a sword is one.
//
// The Swordsman's half cape flies in Run and hangs in every other clip. A second animator layer
// plays the cape's share of the same clips with longer blends, so that it settles after he has
// stopped instead of dropping with him (as the Scout's scarf does).
//
// The import settings are set HERE and not in an AssetPostprocessor on purpose, as in
// LedgerHeroAuthor: such a class makes Unity import every model and texture again.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Rendering;
using Object = UnityEngine.Object;
using S = TheWaningBorder.EditorTools.ScoutModelAuthor;

namespace TheWaningBorder.EditorTools
{
    public static class AlanthorSoldierAuthor
    {
        const string Buildings = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/";
        const string Shared = Buildings + "Art/Soldiers/";
        const string UnitIcons = "Assets/Resources/UI/Icons/Units/", TechIcons = "Assets/Resources/UI/Icons/Tech/";
        const string SyncConfig = "Assets/GameSystems/Rendering/Units/UnitAnimationSync.asset";
        const string Temp = "Temp/soldiers/";

        /// <summary>A man is modelled a little taller than the Militia's 1.79 m (UnitHeightPass).</summary>
        const float RootScale = 0.962f;
        /// <summary>The Run clips are made for 4 m/s at that scale.</summary>
        const float RunClipSpeed = 4f;
        /// <summary>Colour sheets are only ever read to print a player's copy, which is no larger (UnitPlayerColor).</summary>
        const int ColourSize = 512, NormalSize = 1024, WeaponSize = 1024;

        sealed class Soldier
        {
            public string name, building, id, ladder;
            public int first = 1;                           // the building level he is first trained at
            public string[] weaponTechs = Array.Empty<string>(), arrowTechs = Array.Empty<string>();
            public float release;                           // seconds into Attack at which the string lets go; 0 = he strikes
            public bool stiff, cape;                        // a plain weapon in the hand; a cape on a layer of its own
            public string Dir => Buildings + building + "/Units/" + name + "/";
            public string Art => Dir + "Art/";
            public string Model => Art + name + ".fbx";
            public string Weapons => Art + name + "_Weapons.fbx";
            public string Prefab => Dir + name + ".prefab";
            public string Controller => Dir + name + ".controller";
            public string So => Dir + name + ".asset";
            public string Sheet(int level) => Art + name + "_L" + level;
            public bool Shoots => release > 0f;
        }

        static readonly string[] WeaponTechs = { "StoneWeapons", "IronWeapons", "VeilstoneWeapons" };
        static readonly string[] ArrowTechs = { "StoneTippedArrows", "IronTippedArrows", "VeilstoneTippedArrows" };

        static readonly Soldier Spearman = new Soldier
        {
            name = "Spearman", building = "Garrison", id = "Alanthor_Spearman", ladder = "Barracks", weaponTechs = WeaponTechs, stiff = true,
        };
        static readonly Soldier Swordsman = new Soldier
        {
            name = "Swordsman", building = "Garrison", id = "Alanthor_Swordsman", ladder = "Barracks", first = 2, weaponTechs = WeaponTechs, stiff = true, cape = true,
        };
        static readonly Soldier Archer = new Soldier
        {
            name = "Archer", building = "ArcheryRange", id = "Alanthor_Archer", ladder = "ArcheryRange", weaponTechs = new[] { "RecurveBows", "CompoundBows" }, arrowTechs = ArrowTechs, release = 0.5f,
        };
        static readonly Soldier Crossbowman = new Soldier
        {
            name = "Crossbowman", building = "ArcheryRange", id = "Alanthor_Crossbowman", ladder = "ArcheryRange", first = 2, weaponTechs = ArrowTechs, release = 0.35f,
        };
        static readonly Soldier Longbowman = new Soldier
        {
            name = "Longbowman", building = "ArcheryRange", id = "Alanthor_Longbowman", ladder = "ArcheryRange", first = 3, arrowTechs = ArrowTechs, release = 0.5f,
        };
        static readonly Soldier[] All = { Spearman, Swordsman, Archer, Crossbowman, Longbowman };
        const int Top = 3;

        [MenuItem("Waning Border/Art/Units/Author Alanthor Soldiers")]
        public static void Author()
        {
            var log = new StringBuilder();
            try
            {
                ImportSheets(log);
                foreach (var s in All) Build(s, log);
                AssetDatabase.SaveAssets();
                log.AppendLine("done");
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Write("author.txt", log);
            EditorUtility.RequestScriptReload();                // UnitPlayerColor still keeps the dyed copies of the old textures
        }

        static void Write(string file, StringBuilder log)
        {
            Directory.CreateDirectory(Temp);
            File.WriteAllText(Temp + file, log.ToString());
            Debug.Log("[AlanthorSoldierAuthor]\n" + log);
        }

        // ── one soldier ───────────────────────────────────────────────────

        static void Build(Soldier s, StringBuilder log)
        {
            log.AppendLine("── " + s.name);
            ImportMan(s, log);
            if (s.stiff) ImportWeapons(s.Weapons);

            var weapons = WeaponMaterial();
            var bodies = new Dictionary<int, Material>();
            var dyes = new List<Material>();
            for (int l = s.first; l <= Top; l++) { bodies[l] = BodyMaterial(s.Sheet(l)); dyes.Add(DyeMaterial(s.Sheet(l))); }
            var clips = Clips(s);
            foreach (var c in clips.Values)
                log.AppendLine($"clip {c.name}: {c.length:0.000} s at {c.frameRate:0} fps, loop {c.isLooping}, {AnimationUtility.GetCurveBindings(c).Length} curves");
            var controller = BuildController(s, clips, log);

            // The root object of the prefab stays: the unit SOs point at it.
            var root = PrefabUtility.LoadPrefabContents(s.Prefab);
            try
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;

                var man = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(s.Model), root.transform);
                man.name = "Body";
                man.transform.localPosition = Vector3.zero;
                man.transform.localRotation = Quaternion.identity;
                var parts = man.GetComponentsInChildren<Transform>(true);
                GameObject Piece(string n) => (parts.FirstOrDefault(t => t.name == n) ?? throw new InvalidOperationException(s.name + " has no " + n + "; he has " + string.Join(", ", parts.Select(t => t.name)))).gameObject;

                foreach (var r in man.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    bool body = r.name.StartsWith("Body_L");
                    r.sharedMaterial = body ? bodies[r.name[r.name.Length - 1] - '0'] : weapons;
                    // Measured from the skeleton's own root, which stands on the ground and never turns. (No rootBone here:
                    // on an optimised rig another one lays the mesh on its face.) No larger than the kit units' boxes:
                    // this is also what a click must hit (FitSelectionCollider).
                    r.localBounds = new Bounds(new Vector3(0f, 1.06f, 0.05f), new Vector3(2.2f, 2.14f, 2.2f));
                    r.updateWhenOffscreen = false;
                    r.skinnedMotionVectors = false;
                    if (r.name.StartsWith("Arrows")) r.shadowCastingMode = ShadowCastingMode.Off;      // too thin for one to be seen
                    log.AppendLine($"{r.name}: {r.sharedMesh.vertexCount} vertices, {r.sharedMesh.triangles.Length / 3} triangles, {r.sharedMesh.bindposes.Length} bones");
                }

                var animator = man.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                var held = new List<GameObject>();
                if (s.stiff)
                {
                    var meshes = AssetDatabase.LoadAllAssetsAtPath(s.Weapons).OfType<Mesh>().ToDictionary(m => m.name);
                    for (int t = 0; t <= s.weaponTechs.Length; t++) held.Add(InHand("Weapon_T" + t, Piece("weapon").transform, meshes["Weapon_T" + t], weapons));
                }
                else for (int t = 0; t <= s.weaponTechs.Length; t++) held.Add(Piece((s == Crossbowman ? "Crossbow_T" : "Bow_T") + t));

                var kit = S.Get<UnitAgeKit>(root);
                kit.firstAge = kit.firstAgeWeapons = kit.helmets = kit.shields = Array.Empty<GameObject>();
                kit.aged = new[] { man };
                kit.levelLadderId = s.ladder;
                // A level below the one he is first trained at never shows on him, but the slots count from level 1.
                kit.bodies = Enumerable.Range(1, Top).Select(l => Piece("Body_L" + Mathf.Max(l, s.first))).ToArray();
                kit.weapons = held.ToArray();
                kit.weaponTechs = s.weaponTechs;
                kit.quivers = s.arrowTechs.Length == 0 ? Array.Empty<GameObject>() : Enumerable.Range(0, s.arrowTechs.Length + 1).Select(t => Piece("Arrows_T" + t)).ToArray();
                kit.quiverTechs = s.arrowTechs;
                kit.techGear = null;
                kit.techGearTech = "";
                foreach (var set in new[] { kit.bodies, kit.weapons, kit.quivers }) foreach (var o in set) o.SetActive(o == set[0]);

                var colour = S.Get<UnitPlayerColor>(root);
                colour.garmentMaterial = null;
                colour.garmentColors = Array.Empty<Color32>();
                colour.garmentTolerance = 0;
                colour.clothDye = null;
                colour.clothDyes = dyes.ToArray();

                if (s.Shoots) S.Get<UnitShotClip>(root).releaseSeconds = s.release;

                root.transform.localScale = Vector3.one * RootScale;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, s.Prefab);

                var so = AssetDatabase.LoadMainAssetAtPath(s.So);
                var ser = new SerializedObject(so);
                ser.FindProperty("prefab").objectReferenceValue = saved;
                ser.FindProperty("animatorController").objectReferenceValue = controller;
                if (ser.ApplyModifiedPropertiesWithoutUndo()) { EditorUtility.SetDirty(so); log.AppendLine(so.name + ".asset updated"); }
                log.AppendLine("saved " + s.Prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>A plain mesh made in the frame of the bone that carries it. The object is made outside every scene:
        /// a plain new GameObject would start in the open one and leave it marked as changed.</summary>
        static GameObject InHand(string name, Transform bone, Mesh mesh, Material mat)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(bone, false);
            go.hideFlags = HideFlags.None;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        // ── movement ──────────────────────────────────────────────────────

        const string CapeTake = "Cape";     // a clip that holds only the cape's bones: "CapeRun"
        static bool OfCape(string path) => path.Substring(path.LastIndexOf('/') + 1).StartsWith("tail.");

        static Dictionary<string, AnimationClip> Clips(Soldier s) => AssetDatabase.LoadAllAssetsAtPath(s.Model).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);

        static AnimatorController BuildController(Soldier s, Dictionary<string, AnimationClip> clips, StringBuilder log)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(s.Controller);
            if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(s.Controller);
            while (c.parameters.Length > 0) c.RemoveParameter(0);
            c.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            if (!s.Shoots)
            {
                c.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
                c.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            }
            c.AddParameter("IsDead", AnimatorControllerParameterType.Trigger);

            if (c.layers.Length == 0) c.AddLayer("Base Layer");
            while (c.layers.Length > 1) c.RemoveLayer(1);
            Fill(c.layers[0].stateMachine, s, n => clips[n], run: 0.14f, stop: 0.18f, strike: 0.06f, recover: 0.16f, resume: 0.12f, die: 0.10f);
            if (s.cape)
                S.Layer(c, "Cape", AssetDatabase.LoadAssetAtPath<AvatarMask>(s.Art + s.name + "_Cape.mask"), 1f,
                    m => Fill(m, s, n => clips[CapeTake + n], run: 0.30f, stop: 0.60f, strike: 0.35f, recover: 0.25f, resume: 0.30f, die: 0.20f));
            S.Tidy(c, log);
            return c;
        }

        /// <summary>Idle, Move, Attack, Death, as UnitAnimationSync drives them. A shooter's Attack and Hold are
        /// started by its UpdateShot: the shot then runs to its end and gives way only to his legs.</summary>
        static void Fill(AnimatorStateMachine sm, Soldier s, Func<string, AnimationClip> clip, float run, float stop, float strike, float recover, float resume, float die)
        {
            foreach (var x in sm.states) sm.RemoveState(x.state);
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            AnimatorState State(string name, string take, float x, float y)
            {
                var made = sm.AddState(name, new Vector3(x, y));
                made.motion = clip(take);
                made.writeDefaultValues = true;
                return made;
            }
            AnimatorStateTransition Link(AnimatorState from, AnimatorState to, float blend, string par, bool value = true)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = false; t.hasFixedDuration = true; t.duration = blend;
                if (par != null) t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, par);
                return t;
            }
            var idle = State("Idle", "Idle", 260, 60);
            var move = State("Move", "Run", 520, 60);
            var attack = State("Attack", "Attack", 390, 200);
            var death = State("Death", "Death", 390, -80);
            sm.defaultState = idle;
            move.speed = AssetDatabase.LoadAssetAtPath<UnitAnimationSyncConfig>(SyncConfig).moveClipReferenceSpeed / RunClipSpeed;
            Link(idle, move, run, "IsMoving");
            Link(move, idle, stop, "IsMoving", false);
            Link(attack, move, resume, "IsMoving");
            if (s.Shoots)
            {
                var rest = Link(attack, idle, recover, null);
                rest.hasExitTime = true;
                rest.exitTime = 1f - recover / clip("Attack").length;
                Link(State("Hold", "Hold", 640, 200), move, resume, "IsMoving");
            }
            else
            {
                attack.speedParameter = "AttackSpeed";
                attack.speedParameterActive = true;
                Link(idle, attack, strike, "IsAttacking");
                Link(move, attack, strike, "IsAttacking");
                Link(attack, idle, recover, "IsAttacking", false);
                // The word that a blow is over comes up to a tenth of a second after its clip has ended (UnitAnimationSync
                // polls): he waits that long before he takes it that the next one follows at once.
                var again = Link(attack, attack, 0.06f, "IsAttacking");
                again.hasExitTime = true;
                again.exitTime = 1.35f;
            }
            var end = sm.AddAnyStateTransition(death);
            end.hasExitTime = false; end.hasFixedDuration = true; end.duration = die; end.canTransitionToSelf = false;
            end.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
        }

        // ── materials ─────────────────────────────────────────────────────

        /// <summary>As on the Scout: three quarters of the painted colour answer to the sun, another share is in the
        /// emission map with the crystals' shine, so that he never sinks into the shade. The map is stored darker by
        /// EmissionScale, because the crystals are brighter than a texture can hold.</summary>
        const float Lit = 0.75f, Floor = 0.45f, EmissionScale = 1.4f;

        static Material Painted(string sheet, float smoothness)
        {
            var m = S.Mat(sheet + ".mat", "Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", S.Tex(sheet + "_Albedo.png"));
            m.SetColor("_BaseColor", new Color(Lit, Lit, Lit).gamma);
            m.SetTexture("_BumpMap", S.Tex(sheet + "_Normal.png"));
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_EmissionMap", S.Tex(sheet + "_Emission.png"));
            m.SetColor("_EmissionColor", new Color(EmissionScale, EmissionScale, EmissionScale));
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", smoothness);
            return S.Save(m);
        }

        static Material BodyMaterial(string sheet) => Painted(sheet, 0.28f);
        static Material WeaponMaterial() => Painted(Shared + "SoldierWeapons", 0.28f);

        static Material DyeMaterial(string sheet)
        {
            var m = S.Mat(sheet + "_Dye.mat", "Hidden/TWB/UnitCoatDye");
            m.SetTexture("_MainTex", S.Tex(sheet + "_Albedo.png"));
            m.SetTexture("_EmissionTex", S.Tex(sheet + "_Emission.png"));
            m.SetTexture("_ClothTex", S.Tex(sheet + "_Cloth.png"));
            m.SetTexture("_LutTex", S.Tex(Shared + "SoldierGradeUndo.png"));
            m.SetFloat("_Floor", Floor / EmissionScale);
            return S.Save(m);
        }

        // ── files ─────────────────────────────────────────────────────────

        static void ImportSheets(StringBuilder log)
        {
            int changed = 0;
            void Set(string path, TextureImporterType type, bool colour, bool alpha, int size)
            {
                var t = S.Texture(path);
                var source = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                if (t.textureType == type && t.maxTextureSize == size && t.anisoLevel == 4 && t.filterMode == FilterMode.Trilinear && t.wrapMode == TextureWrapMode.Clamp
                    && t.textureCompression == TextureImporterCompression.CompressedHQ && (type != TextureImporterType.Default || (t.sRGBTexture == colour && t.alphaSource == source))) return;
                t.textureType = type;
                if (type == TextureImporterType.Default) { t.sRGBTexture = colour; t.alphaSource = source; t.alphaIsTransparency = false; }
                t.mipmapEnabled = true;
                t.wrapMode = TextureWrapMode.Clamp;
                t.filterMode = FilterMode.Trilinear;
                t.anisoLevel = 4;
                t.maxTextureSize = size;
                t.textureCompression = TextureImporterCompression.CompressedHQ;
                t.SaveAndReimport();
                changed++;
            }
            void Sheet(string sheet, int colourSize, bool cloth)
            {
                Set(sheet + "_Albedo.png", TextureImporterType.Default, true, false, colourSize);
                Set(sheet + "_Emission.png", TextureImporterType.Default, true, false, colourSize);
                Set(sheet + "_Normal.png", TextureImporterType.NormalMap, false, false, NormalSize);
                if (cloth) Set(sheet + "_Cloth.png", TextureImporterType.Default, false, true, colourSize);
            }
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var s in All) for (int l = s.first; l <= Top; l++) Sheet(s.Sheet(l), ColourSize, true);
                Sheet(Shared + "SoldierWeapons", WeaponSize, false);
                var lut = S.Texture(Shared + "SoldierGradeUndo.png");       // a table of colours, read texel by texel
                if (lut.mipmapEnabled || lut.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    lut.textureType = TextureImporterType.Default;
                    lut.sRGBTexture = true; lut.mipmapEnabled = false; lut.npotScale = TextureImporterNPOTScale.None;
                    lut.filterMode = FilterMode.Point; lut.wrapMode = TextureWrapMode.Clamp;
                    lut.textureCompression = TextureImporterCompression.Uncompressed;
                    lut.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            log.AppendLine($"{changed} textures given their import settings");
        }

        static void ImportWeapons(string path)
        {
            var m = AssetImporter.GetAtPath(path) as ModelImporter ?? throw new FileNotFoundException(path);
            Plain(m);
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = false;
            m.SaveAndReimport();
        }

        static void Plain(ModelImporter m)
        {
            m.globalScale = 1f; m.useFileScale = true;
            m.importCameras = m.importLights = m.importVisibility = m.importBlendShapes = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.CalculateMikk;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.isReadable = false;
        }

        static void ImportMan(Soldier s, StringBuilder log)
        {
            var m = AssetImporter.GetAtPath(s.Model) as ModelImporter ?? throw new FileNotFoundException(s.Model);
            Plain(m);
            m.animationType = ModelImporterAnimationType.Generic;
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.importAnimation = true;
            var paths = m.transformPaths;
            m.optimizeGameObjects = true;
            m.extraExposedTransformPaths = s.stiff ? paths.Where(p => p.EndsWith("/weapon")).ToArray() : Array.Empty<string>();
            m.removeConstantScaleCurves = true;
            m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            m.animationRotationError = 0.15f; m.animationPositionError = 0.15f; m.animationScaleError = 0.5f;

            var clips = m.defaultClipAnimations.ToList();
            foreach (var c in clips)
            {
                c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                c.loopTime = c.name != "Death" && c.name != "Attack";
            }
            if (s.cape)
            {
                var mask = Mask(s.Art + s.name + "_Cape.mask", paths);
                clips.AddRange(clips.Select(c => new ModelImporterClipAnimation
                {
                    name = CapeTake + c.name, takeName = c.takeName, firstFrame = c.firstFrame, lastFrame = c.lastFrame, loopTime = c.loopTime,
                    maskType = ClipAnimationMaskType.CopyFromOther, maskSource = mask,
                }).ToArray());
            }
            m.clipAnimations = clips.ToArray();
            m.SaveAndReimport();
            log.AppendLine($"{paths.Length} transforms, exposed: {string.Join(", ", m.extraExposedTransformPaths)}");
        }

        static AvatarMask Mask(string path, string[] paths)
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, path); }
            mask.transformCount = paths.Length;
            for (int i = 0; i < paths.Length; i++) { mask.SetTransformPath(i, paths[i]); mask.SetTransformActive(i, OfCape(paths[i])); }
            EditorUtility.SetDirty(mask);
            AssetDatabase.SaveAssetIfDirty(mask);
            return mask;
        }

        // ── pictures and checks ───────────────────────────────────────────

        // Cloth that is the player's colour in a match is drawn neutral on a button, as on every other unit's.
        static readonly Color Neutral = new Color(0.78f, 0.74f, 0.66f);

        /// <summary>A soldier in one instant of a clip, as plain meshes (the editor skins once a frame, not per picture).</summary>
        static GameObject Posed(Soldier s, int level, int weapon, int arrows, string state, float seconds, Color player)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(s.Prefab));
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.position = Vector3.zero;
            go.GetComponent<UnitAgeKit>().Apply(true, level, weapon, 0, true, arrows);
            go.GetComponent<UnitPlayerColor>().Apply(player);
            var a = go.GetComponentInChildren<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            var clip = Clips(s)[state == "Move" ? "Run" : state];
            for (int l = 0; l < a.layerCount; l++) a.Play(state, l, seconds / clip.length);
            a.Update(0f);
            UnitGearIcons.Bake(go);
            return go;
        }

        /// <summary>His textures are made for the match's bright sun and grading; a button has neither.</summary>
        static void Brighten(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                var m = new Material(r.sharedMaterial) { hideFlags = HideFlags.HideAndDontSave };
                m.SetColor("_BaseColor", m.GetColor("_BaseColor") * 1.5f);
                m.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * 1.7f);
                r.sharedMaterial = m;
            }
        }

        [MenuItem("Waning Border/Art/Units/Render Alanthor Soldier Icons")]
        public static void RenderIcons()
        {
            bool warm = false;
            void Shot(GameObject go, Bounds b, float yaw, float pitch, string path, bool ortho)
            {
                Brighten(go);
                if (!warm) LegionaryShot.Shoot(b, yaw, pitch, 64, 64, Temp + "warm.png");
                warm = true;
                LegionaryShot.Shoot(b, yaw, pitch, 256, 256, path, ortho, true);
                Object.DestroyImmediate(go);
            }
            foreach (var s in All)
                for (int l = s == Longbowman ? Top : 1; l <= Top; l++)
                {
                    if (l < s.first && !File.Exists(UnitIcons + s.id + "_L" + l + ".png")) continue;
                    // Head to belt, from the side he turns his chest to: at button size legs say nothing.
                    var go = Posed(s, l, Mathf.Min(l, s.weaponTechs.Length), Mathf.Min(l, s.arrowTechs.Length), "Idle", 0f, Neutral);
                    var focus = s.Shoots ? new Vector3(0f, 1.22f, 0.12f) : new Vector3(0f, 1.24f, 0.08f);
                    Shot(go, new Bounds(focus * RootScale, Vector3.one * 1.02f), s.Shoots ? 168f : 196f, 8f, UnitIcons + s.id + "_L" + l + ".png", true);
                }
            // The weapons of a tier, the spear's head and the sword crossed: the tech gives both.
            for (int t = 2; t <= WeaponTechs.Length; t++)
            {
                var go = new GameObject("weapons") { hideFlags = HideFlags.HideAndDontSave };
                Mesh Of(Soldier s) => AssetDatabase.LoadAllAssetsAtPath(s.Weapons).OfType<Mesh>().First(m => m.name == "Weapon_T" + t);
                var spear = InHand("spear", go.transform, Of(Spearman), WeaponMaterial()).transform;
                var sword = InHand("sword", go.transform, Of(Swordsman), WeaponMaterial()).transform;
                spear.localRotation = Quaternion.Euler(0f, 0f, 35f);
                spear.localPosition = -(spear.localRotation * new Vector3(0f, 1.24f, 0f));
                sword.localRotation = Quaternion.Euler(0f, 0f, -35f);
                sword.localScale = Vector3.one * 0.72f;
                sword.localPosition = new Vector3(0f, -0.02f, -0.12f) - sword.localRotation * new Vector3(0f, 0.36f, 0f);
                Shot(go, new Bounds(Vector3.zero, new Vector3(0.66f, 0.66f, 0.2f)), 180f, 0f, TechIcons + WeaponTechs[t - 1] + ".png", true);
            }
            AssetDatabase.Refresh();
        }

        [MenuItem("Waning Border/Art/Units/Check Alanthor Soldiers")]
        public static void Check()
        {
            var log = new StringBuilder();
            try
            {
                foreach (var s in All) { CheckMovement(s, log); CheckDye(s, log); }
                foreach (var s in All)
                {
                    int w = s.weaponTechs.Length, q = s.arrowTechs.Length, f = s.first;
                    var levels = new List<(int level, int weapon, int arrows, string state, float t)>();
                    for (int l = f; l <= Top; l++) levels.Add((l, Mathf.Min(l - 1, w), Mathf.Min(l - 1, q), "Idle", 0f));
                    for (int t = 0; t <= Mathf.Max(w, q); t++) levels.Add((Top, Mathf.Min(t, w), Mathf.Min(t, q), "Idle", 1f));
                    Row(s, levels, FactionColors.ColorPool[0], "levels");
                    var moves = new List<(int, int, int, string, float)>();
                    foreach (var (state, t) in new[] { ("Move", 0f), ("Move", 0.23f), ("Move", 0.35f) }) moves.Add((Top, w, q, state, t));
                    foreach (float t in s.Shoots ? new[] { 0.2f, s.release - 0.02f, s.release + 0.06f, s.release + 0.45f, 1.2f } : new[] { 0.06f, 0.15f, 0.2f, 0.3f, 0.5f }) moves.Add((Top, w, q, "Attack", t));
                    foreach (float t in new[] { 0.45f, 0.8f, 1.99f }) moves.Add((Top, w, q, "Death", t));
                    if (s.Shoots) moves.Add((Top, w, q, "Hold", 0f));
                    Row(s, moves, FactionColors.ColorPool[1], "moves");
                }
                log.AppendLine("done");
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Write("check.txt", log);
        }

        static void Row(Soldier s, List<(int level, int weapon, int arrows, string state, float t)> poses, Color player, string file)
        {
            const float Step = 2.6f;
            var stage = new GameObject("SoldierStage") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                for (int i = 0; i < poses.Count; i++)
                {
                    var p = poses[i];
                    var go = Posed(s, p.level, p.weapon, p.arrows, p.state, p.t, player);
                    go.transform.SetParent(stage.transform, true);
                    go.transform.SetPositionAndRotation(new Vector3(-i * Step, 0f, 0f), Quaternion.Euler(0f, 24f, 0f));
                }
                float wide = poses.Count * Step;
                LegionaryShot.Shoot(new Bounds(new Vector3(-(wide - Step) * 0.5f, 1.25f, 0f), new Vector3(wide, 2.7f, 2f)), 180f, 14f, poses.Count * 280, 330, Temp + s.name + "_" + file + ".png", true);
            }
            finally { Object.DestroyImmediate(stage); }
        }

        /// <summary>Does the animator do what UnitAnimationSync asks of it, on both layers?</summary>
        static void CheckMovement(Soldier s, StringBuilder log)
        {
            log.AppendLine("── " + s.name + " movement");
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(s.Prefab));
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var a = go.GetComponentInChildren<Animator>();
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                a.Rebind();
                void Step(string what, float seconds)
                {
                    for (float t = 0f; t < seconds - 1e-4f; t += 1f / 60f) a.Update(1f / 60f);
                    string Of(int l) { var i = a.GetCurrentAnimatorStateInfo(l); foreach (var n in new[] { "Idle", "Move", "Attack", "Hold", "Death" }) if (i.IsName(n)) return $"{n} {i.normalizedTime * i.length:0.00} s{(a.IsInTransition(l) ? " blending" : "")}"; return "?"; }
                    log.AppendLine($"{what,-26} {Of(0),-24} {(a.layerCount > 1 ? "cape " + Of(1) : "")}");
                }
                Step("standing", 1f);
                a.SetBool("IsMoving", true); Step("0.1 s after setting off", 0.1f); Step("running", 1f);
                a.SetBool("IsMoving", false); Step("0.1 s after stopping", 0.1f); Step("standing", 0.9f);
                if (s.Shoots)
                {
                    a.CrossFadeInFixedTime("Attack", 0.08f, 0, 0f); Step("the string lets go", s.release); Step("he fetches an arrow", 0.6f); Step("and stands again", 1.2f);
                    a.CrossFadeInFixedTime("Hold", 0.18f, 0, 0f); Step("held", 1.5f); a.CrossFadeInFixedTime("Attack", 0.04f, 0, s.release - 0.05f); Step("the string lets go", 0.05f); Step("he goes on", 0.3f);
                }
                else
                {
                    a.SetBool("IsAttacking", true); Step("striking", 0.4f); Step("still striking", 0.6f);
                    a.SetBool("IsAttacking", false); Step("after the strike", 0.5f);
                }
                a.SetBool("IsMoving", true); Step("running", 0.5f);
                a.SetBool("IsMoving", false); a.SetTrigger("IsDead"); Step("0.3 s into dying", 0.3f); Step("dead", 2f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Writes the textures some players get, to hold against the ones the look was chosen from.</summary>
        static void CheckDye(Soldier s, StringBuilder log)
        {
            for (int l = s.first; l <= Top; l++)
                foreach (int i in new[] { 0, 1, 3 })
                {
                    var go = new GameObject("dye") { hideFlags = HideFlags.HideAndDontSave };
                    go.AddComponent<MeshFilter>();
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(s.Sheet(l) + ".mat");
                    var p = go.AddComponent<UnitPlayerColor>();
                    p.clothDyes = new[] { AssetDatabase.LoadAssetAtPath<Material>(s.Sheet(l) + "_Dye.mat") };
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    p.Apply(FactionColors.ColorPool[i]);
                    double ms = watch.Elapsed.TotalMilliseconds;
                    foreach (string map in new[] { "_BaseMap", "_EmissionMap" }) S.ReadBack(r.sharedMaterial.GetTexture(map), Temp + "dye/" + s.name + "_L" + l + "_" + FactionColors.ColorNames[i] + map + ".png");
                    if (i == 0) log.AppendLine($"{s.name} level {l}: dyed in {ms:0.0} ms, {r.sharedMaterial.GetTexture("_BaseMap").width} px");
                    Object.DestroyImmediate(go);
                }
        }
    }
}
