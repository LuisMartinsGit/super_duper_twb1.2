// ScoutModelAuthor.cs
// Builds both Scouts (the ragged Age 0 one and the Alanthor's) from the files in their Art/
// folders, inside the prefabs the unit SOs already point at.
//
//   Waning Border > Art > Units > Author Scouts          after a re-export
//   Waning Border > Art > Units > Render Scout Icons     Resources/UI/icons/Units
//   Waning Border > Art > Units > Check Scouts           Temp/scout: numbers and pictures
//
// One man, two dresses, a skeleton each. What the Alanthor's gear shows is UnitAgeKit's work:
// the sword (with the fist that holds it) comes with Armed Scouts, the telescope with Scouting
// Celestarii. The telescope brings its own scarf, which lies over the barrel instead of on his
// back, on bones of its own.
//
// The clips carry the scarf and the tail of his tied hair. Both fly in Run and hang in every
// other clip. A second animator layer plays the same clips on those two alone with longer blends,
// so that they settle after he has stopped instead of dropping with him. (Not on the coat: it must
// keep time with his legs, or his knees come through it.) A third layer holds the sword arm:
// SwordIdle and SwordRun are Idle and Run with a left arm that carries a blade. ScoutVisual turns
// that layer on with the sword.
//
// The import settings are set HERE and not in an AssetPostprocessor on purpose, as in
// LedgerHeroAuthor: such a class makes Unity import every model and texture again.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static class ScoutModelAuthor
    {
        const string RaggedDir = "Assets/GameData/TechTree/Age0/Buildings/Fortress/Units/Scout/";
        const string AlanthorDir = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Fortress/Units/Scout/";
        const string Shared = RaggedDir + "Art/";
        const string Icons = "Assets/Resources/UI/Icons/Units/";
        const string Temp = "Temp/scout/";

        /// <summary>His body is modelled 1.842 m tall; the Spearman's is 1.79 (UnitHeightPass).</summary>
        const float RootScale = 0.972f;
        /// <summary>The Run clip is made for 5 m/s, the Scout's speed. UnitAnimationSync plays a clip without
        /// root motion as if it were made for its moveClipReferenceSpeed: this takes the difference back.</summary>
        const float RunClipSpeed = 5f;
        const string SyncConfig = "Assets/GameSystems/Rendering/Units/UnitAnimationSync.asset";
        /// <summary>The box he is culled and clicked by (FitSelectionCollider): the soldiers' own, or he would be
        /// picked from further away than anyone else. Only the flying scarf and a man on his face reach out of it.</summary>
        static readonly Bounds Reach = new Bounds(new Vector3(0f, 1.06f, 0.05f), new Vector3(2.2f, 2.14f, 2.2f));

        sealed class Look
        {
            public string dir, name, so, icon;
            public Color light;             // linear
            public float intensity, range, flicker, flickerRate;
            public string lightBone;
            public Vector3 lightAt, glowAt;
            public bool alanthor;
            public Vector4 tone; public float keep;
            public string Art => dir + "Art/";
            public string Model => Art + name + ".fbx";
            public string Prefab => dir + "Scout.prefab";
            public string Controller => dir + "Scout.controller";
        }

        static readonly Look Ragged = new Look
        {
            dir = RaggedDir, name = "ScoutRagged", so = "Scout.asset", icon = "Scout_L0.png",
            light = new Color(1f, 0.46f, 0.14f), intensity = 1.6f, range = 5f, flicker = 0.35f, flickerRate = 9f,
            lightBone = "light", lightAt = new Vector3(0f, 0.25f, 0f), glowAt = new Vector3(0f, 0.22f, 0f),
            tone = new Vector4(8f, 0.52f, 20f, 52f), keep = 0.62f,      // the smock: a faded dye
        };
        static readonly Look Alanthor = new Look
        {
            dir = AlanthorDir, name = "ScoutAlanthor", so = "Scout.asset", icon = "Alanthor_Scout_L0.png",
            light = new Color(0.10f, 0.36f, 1f), intensity = 1.5f, range = 5f, flicker = 0.12f, flickerRate = 0.6f,
            // Below the lamp, so that it lights the ground and the man and does not burn out its own cage.
            lightBone = "lamp", lightAt = new Vector3(0f, -0.63f, 0f), glowAt = new Vector3(0f, -0.272f, 0f),
            alanthor = true,
            tone = new Vector4(17f, 0.30f, 0f, 100f), keep = 0.92f,     // the coat: a dark one
        };

        [MenuItem("Waning Border/Art/Units/Author Scouts")]
        public static void Author()
        {
            var log = new StringBuilder();
            try
            {
                ImportShared();
                foreach (var look in new[] { Ragged, Alanthor }) Build(look, log);
                AssetDatabase.SaveAssets();
                log.AppendLine("done");
            }
            catch (System.Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Write("author.txt", log);
            EditorUtility.RequestScriptReload();                // UnitPlayerColor still keeps the dyed copies of the old textures
        }

        static void Write(string file, StringBuilder log)
        {
            Directory.CreateDirectory(Temp);
            File.WriteAllText(Temp + file, log.ToString());
            Debug.Log("[ScoutModelAuthor]\n" + log);
        }

        // ── one Scout ─────────────────────────────────────────────────────

        static void Build(Look look, StringBuilder log)
        {
            log.AppendLine("── " + look.name);
            ImportTexture(look.Art + look.name + "_Albedo.png", TextureImporterType.Default, true);
            ImportTexture(look.Art + look.name + "_Emission.png", TextureImporterType.Default, true);
            ImportTexture(look.Art + look.name + "_Normal.png", TextureImporterType.NormalMap, false);
            ImportTexture(look.Art + look.name + "_Cloth.png", TextureImporterType.Default, false);
            ImportModel(look.Model, true);

            var body = BodyMaterial(look);
            var dye = DyeMaterial(look);
            var clips = AssetDatabase.LoadAllAssetsAtPath(look.Model).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
            foreach (var c in clips.Values)
                log.AppendLine($"clip {c.name}: {c.length:0.000} s at {c.frameRate:0} fps, loop {c.isLooping}, ground speed {new Vector2(c.averageSpeed.x, c.averageSpeed.z).magnitude:0.00} m/s");

            // The root object of the prefab stays: the unit SOs point at it.
            var root = PrefabUtility.LoadPrefabContents(look.Prefab);
            try
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;

                var man = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(look.Model), root.transform);
                man.name = "Body";
                man.transform.localPosition = Vector3.zero;
                man.transform.localRotation = Quaternion.identity;
                var all = man.GetComponentsInChildren<Transform>(true);
                Transform Bone(string n) => all.FirstOrDefault(t => t.name == n) ?? throw new System.InvalidOperationException("no bone " + n);
                GameObject Piece(string n) => Bone(n).gameObject;

                foreach (var s in man.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    s.sharedMaterial = body;
                    s.rootBone = man.transform;                 // stands on the ground, so the bounds never tilt or turn
                    s.localBounds = Reach;
                    s.updateWhenOffscreen = false;
                    s.skinnedMotionVectors = false;
                    log.AppendLine($"{s.name}: {s.sharedMesh.vertexCount} vertices, {s.sharedMesh.triangles.Length / 3} triangles, {s.bones.Length} bones, mesh bounds {s.sharedMesh.bounds}");
                }

                var controller = BuildController(look, clips, log);
                var animator = man.GetComponent<Animator>();
                if (animator == null) animator = man.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                clips["Idle"].SampleAnimation(man, 0f);         // a picture of the prefab shows a man, not a mannequin

                var kit = Get<UnitAgeKit>(root);
                kit.firstAge = new GameObject[0];
                kit.aged = new[] { man };
                kit.levelLadderId = "";
                kit.helmets = kit.bodies = kit.shields = kit.firstAgeWeapons = new GameObject[0];
                kit.weapons = look.alanthor ? new[] { Piece("Scout_Hand"), Piece("Scout_Sword") } : new GameObject[0];
                kit.weaponTechs = look.alanthor ? new[] { "ArmedScouts" } : new string[0];
                kit.quivers = look.alanthor ? new[] { Piece("Scout_Scarf"), Piece("Scout_Telescope") } : new GameObject[0];
                kit.quiverTechs = look.alanthor ? new[] { "ScoutingCelestarii" } : new string[0];
                kit.techGear = null;
                kit.techGearTech = "";
                kit.Show(true);

                var colour = Get<UnitPlayerColor>(root);
                colour.garmentMaterial = null;
                colour.garmentColors = new Color32[0];
                colour.garmentTolerance = 0;
                colour.clothDye = dye;

                var visual = Get<ScoutVisual>(root);
                visual.animator = animator;
                visual.flicker = look.flicker;
                visual.flickerRate = look.flickerRate;
                visual.ring = look.alanthor ? Bone("orbit") : null;
                visual.sword = look.alanthor ? Piece("Scout_Sword") : null;
                visual.flame = null;
                Transform holder = Bone(look.lightBone);
                if (!look.alanthor)
                {
                    var fire = OneParticle("Flame", holder, new Vector3(0f, 0.41f, 0f), 1f, FlameMaterial(), FlameMesh());
                    fire.rotation = Quaternion.identity;
                    visual.flame = holder = fire;
                }
                visual.glow = OneParticle("Glow", holder, look.glowAt, GlowSize, GlowMaterial(look), null);

                var light = Child("Carried light", holder, look.lightAt).AddComponent<Light>();
                light.type = LightType.Point;
                light.color = look.light.gamma;
                light.intensity = look.intensity;
                light.range = look.range;
                light.shadows = LightShadows.None;
                visual.carried = light;

                root.transform.localScale = Vector3.one * RootScale;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, look.Prefab);

                var so = AssetDatabase.LoadMainAssetAtPath(look.dir + look.so);
                var ser = new SerializedObject(so);
                ser.FindProperty("prefab").objectReferenceValue = saved;
                ser.FindProperty("animatorController").objectReferenceValue = controller;
                if (ser.ApplyModifiedPropertiesWithoutUndo()) { EditorUtility.SetDirty(so); log.AppendLine(so.name + ".asset updated"); }
                log.AppendLine("saved " + look.Prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        internal static T Get<T>(GameObject go) where T : Component => go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();

        /// <summary>A new object under <paramref name="parent"/>. Made outside every scene: a plain new GameObject would
        /// start in the scene that happens to be open and leave it marked as changed.</summary>
        static GameObject Child(string name, Transform parent, Vector3 at)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.hideFlags = HideFlags.None;
            return go;
        }

        /// <summary>A particle system that holds one particle for ever: every system that dresses, dissolves,
        /// measures or tints a unit already leaves particle renderers alone, which a glow needs.</summary>
        static Transform OneParticle(string name, Transform parent, Vector3 at, float size, Material mat, Mesh mesh)
        {
            var go = Child(name, parent, at);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f; main.loop = true; main.playOnAwake = true; main.maxParticles = 1;
            main.startLifetime = 100000f; main.startSpeed = 0f; main.startSize = size;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission; emission.rateOverTime = 30f;
            var shape = ps.shape; shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.enableGPUInstancing = false;
            r.maxParticleSize = 4f;
            if (mesh != null) { r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = mesh; r.alignment = ParticleSystemRenderSpace.Local; }
            else { r.renderMode = ParticleSystemRenderMode.Billboard; r.alignment = ParticleSystemRenderSpace.View; }
            return go.transform;
        }

        // ── movement ──────────────────────────────────────────────────────

        static readonly string[] Scarf = { "scarfA", "scarfB", "scopeA", "scopeB", "pony" };    // on his back, over the telescope, and his hair
        static readonly string[] SwordArm = { "clav.L", "upper.L", "fore.L", "twist.L", "hand.L", "sword" };

        /// <summary>Taken from the model file, not from the man in the prefab: the paths must start at the Animator, as in the clips.</summary>
        static AvatarMask Mask(Look look, string name, System.Func<string, bool> belongs, StringBuilder log)
        {
            string path = look.Art + look.name + "_" + name + ".mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, path); }
            mask.transformCount = 0;
            mask.AddTransformPath(AssetDatabase.LoadAssetAtPath<GameObject>(look.Model).transform, true);
            int n = 0;
            for (int i = 0; i < mask.transformCount; i++)
            {
                string bone = mask.GetTransformPath(i);
                bool on = belongs(bone.Substring(bone.LastIndexOf('/') + 1));
                mask.SetTransformActive(i, on);
                if (on) n++;
            }
            EditorUtility.SetDirty(mask);
            log.AppendLine($"mask {name}: {n} of {mask.transformCount} transforms, such as {mask.GetTransformPath(mask.transformCount - 1)}");
            return mask;
        }

        internal static void Layer(AnimatorController c, string name, AvatarMask mask, float weight, System.Action<AnimatorStateMachine> fill)
        {
            var machine = new AnimatorStateMachine { name = name, hideFlags = HideFlags.HideInHierarchy };
            AssetDatabase.AddObjectToAsset(machine, c);
            fill(machine);
            c.AddLayer(new AnimatorControllerLayer { name = name, stateMachine = machine, avatarMask = mask, defaultWeight = weight, blendingMode = AnimatorLayerBlendingMode.Override });
        }

        static AnimatorController BuildController(Look look, Dictionary<string, AnimationClip> clips, StringBuilder log)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(look.Controller);
            if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(look.Controller);
            while (c.parameters.Length > 0) c.RemoveParameter(0);
            c.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            c.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
            c.AddParameter("IsDead", AnimatorControllerParameterType.Trigger);
            c.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

            if (c.layers.Length == 0) c.AddLayer("Base Layer");
            while (c.layers.Length > 1) c.RemoveLayer(1);
            Fill(c.layers[0].stateMachine, clips, "", run: 0.15f, stop: 0.20f, strike: 0.06f, recover: 0.15f, resume: 0.12f, die: 0.10f);
            Layer(c, "Scarf", Mask(look, "Scarf", b => Scarf.Any(l => b.StartsWith(l)), log), 1f,
                m => Fill(m, clips, "", run: 0.30f, stop: 0.60f, strike: 0.35f, recover: 0.25f, resume: 0.30f, die: 0.20f));
            if (look.alanthor)
                Layer(c, ScoutVisual.SwordLayer, Mask(look, "SwordArm", b => SwordArm.Contains(b), log), 0f,
                    m => Fill(m, clips, "Sword", run: 0.18f, stop: 0.22f, strike: 0.06f, recover: 0.15f, resume: 0.15f, die: 0.10f));

            Tidy(c, log);
            return c;
        }

        /// <summary>Saves a controller so that nothing of what it was before stays behind in the file.</summary>
        internal static void Tidy(AnimatorController c, StringBuilder log)
        {
            var kept = new HashSet<Object> { c };
            foreach (var l in c.layers)
            {
                kept.Add(l.stateMachine);
                foreach (var t in l.stateMachine.anyStateTransitions) kept.Add(t);
                foreach (var s in l.stateMachine.states) { kept.Add(s.state); foreach (var t in s.state.transitions) kept.Add(t); }
            }
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(c)))
                if (o != null && !kept.Contains(o)) { log.AppendLine("dropped from the controller: " + o.GetType().Name + " " + o.name); Object.DestroyImmediate(o, true); }
            EditorUtility.SetDirty(c);
            AssetDatabase.SaveAssetIfDirty(c);
        }

        /// <summary>Idle, Move, Attack, Death, as UnitAnimationSync drives them. <paramref name="set"/> names the clips to stand and run with.</summary>
        static void Fill(AnimatorStateMachine sm, Dictionary<string, AnimationClip> clips, string set, float run, float stop, float strike, float recover, float resume, float die)
        {
            foreach (var s in sm.states) sm.RemoveState(s.state);
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            AnimatorState State(string name, string clip, float x, float y)
            {
                var s = sm.AddState(name, new Vector3(x, y));
                s.motion = clips[clip];
                s.writeDefaultValues = true;
                return s;
            }
            var idle = State("Idle", set + "Idle", 260, 60);
            var move = State("Move", set + "Run", 520, 60);
            var attack = State("Attack", "Attack", 390, 200);
            var death = State("Death", "Death", 390, -80);
            sm.defaultState = idle;
            move.speed = AssetDatabase.LoadAssetAtPath<UnitAnimationSyncConfig>(SyncConfig).moveClipReferenceSpeed / RunClipSpeed;
            attack.speedParameter = "AttackSpeed";
            attack.speedParameterActive = true;

            void Link(AnimatorState from, AnimatorState to, string par, bool value, float blend)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = false; t.hasFixedDuration = true; t.duration = blend;
                t.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, par);
            }
            Link(idle, move, "IsMoving", true, run);
            Link(move, idle, "IsMoving", false, stop);
            Link(idle, attack, "IsAttacking", true, strike);
            Link(move, attack, "IsAttacking", true, strike);
            Link(attack, idle, "IsAttacking", false, recover);
            Link(attack, move, "IsMoving", true, resume);
            // As the soldiers' (AlanthorSoldierAuthor): the word that a blow is over comes a little after its clip has
            // ended, and he must not begin another one meanwhile.
            var again = attack.AddTransition(attack);
            again.hasExitTime = true; again.exitTime = 1.35f; again.hasFixedDuration = true; again.duration = strike;
            again.AddCondition(AnimatorConditionMode.If, 0f, "IsAttacking");
            var end = sm.AddAnyStateTransition(death);
            end.hasExitTime = false; end.hasFixedDuration = true; end.duration = die; end.canTransitionToSelf = false;
            end.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
        }

        // ── materials ─────────────────────────────────────────────────────

        /// <summary>Three quarters of the painted colour answer to the sun. Another share is in the emission map, with
        /// the crystals' shine, so that he never sinks into the shade. The map is stored darker by EmissionScale,
        /// because the crystals are brighter than a texture can hold.</summary>
        const float Lit = 0.75f, Floor = 0.45f, EmissionScale = 1.4f;

        static Material BodyMaterial(Look look)
        {
            var m = Mat(look.Art + look.name + ".mat", "Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", Tex(look.Art + look.name + "_Albedo.png"));
            m.SetColor("_BaseColor", new Color(Lit, Lit, Lit).gamma);
            m.SetTexture("_BumpMap", Tex(look.Art + look.name + "_Normal.png"));
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_EmissionMap", Tex(look.Art + look.name + "_Emission.png"));
            m.SetColor("_EmissionColor", new Color(EmissionScale, EmissionScale, EmissionScale));
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.28f);
            return Save(m);
        }

        static Material DyeMaterial(Look look)
        {
            var m = Mat(look.Art + look.name + "_Dye.mat", "Hidden/TWB/UnitClothDye");
            m.SetTexture("_MainTex", Tex(look.Art + look.name + "_Albedo.png"));
            m.SetTexture("_EmissionTex", Tex(look.Art + look.name + "_Emission.png"));
            m.SetTexture("_ClothTex", Tex(look.Art + look.name + "_Cloth.png"));
            m.SetTexture("_LutTex", Tex(Shared + "ScoutGradeUndo.png"));
            m.SetVector("_Tone", look.tone);
            m.SetFloat("_Keep", look.keep);
            m.SetFloat("_Floor", Floor / EmissionScale);
            return Save(m);
        }

        static Material FlameMaterial() => Save(Mat(Shared + "ScoutFlame.mat", "TWB/Units/Scout Flame"));

        /// <summary>Metres across. The glow is gone well before its edge.</summary>
        const float GlowSize = 2.6f;

        static Material GlowMaterial(Look look)
        {
            var m = Mat(look.Art + look.name + "_Glow.mat", "TWB/Units/Scout Glow");
            m.SetColor("_Color", look.light);
            m.SetFloat("_Width", GlowSize);
            return Save(m);
        }

        internal static Material Mat(string path, string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException("no shader " + shaderName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != shader) m.shader = shader;
            return m;
        }

        internal static Material Save(Material m) { EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); return m; }

        // ── files ─────────────────────────────────────────────────────────

        internal static Texture2D Tex(string path) => AssetDatabase.LoadAssetAtPath<Texture2D>(path) ?? throw new FileNotFoundException(path);
        static Mesh FlameMesh() => AssetDatabase.LoadAllAssetsAtPath(Shared + "ScoutFlame.fbx").OfType<Mesh>().First();

        static void ImportShared()
        {
            ImportModel(Shared + "ScoutFlame.fbx", false);
            var t = Texture(Shared + "ScoutGradeUndo.png");     // a table of colours, read texel by texel
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = true; t.mipmapEnabled = false; t.npotScale = TextureImporterNPOTScale.None;
            t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.SaveAndReimport();
        }

        internal static TextureImporter Texture(string path) => AssetImporter.GetAtPath(path) as TextureImporter ?? throw new FileNotFoundException(path);

        static void ImportTexture(string path, TextureImporterType type, bool colour)
        {
            var t = Texture(path);
            t.textureType = type;
            if (type == TextureImporterType.Default) { t.sRGBTexture = colour; t.alphaSource = TextureImporterAlphaSource.None; }
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.maxTextureSize = 1024;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SaveAndReimport();
        }

        static void ImportModel(string path, bool man)
        {
            var m = AssetImporter.GetAtPath(path) as ModelImporter ?? throw new FileNotFoundException(path);
            m.globalScale = 1f; m.useFileScale = true;
            m.importCameras = m.importLights = m.importVisibility = m.importBlendShapes = false;
            m.importNormals = ModelImporterNormals.Import;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.isReadable = !man;                                // a particle system draws a mesh from memory
            m.importTangents = man ? ModelImporterTangents.CalculateMikk : ModelImporterTangents.None;
            m.animationType = man ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            m.importAnimation = man;
            if (man)
            {
                m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                m.optimizeGameObjects = false;                  // the lamp, the flame and the ring hang from bones
                m.removeConstantScaleCurves = true;
                m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
                m.animationRotationError = 0.15f; m.animationPositionError = 0.15f; m.animationScaleError = 0.5f;
                var clips = m.defaultClipAnimations;
                foreach (var c in clips)
                {
                    c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                    c.loopTime = c.name != "Death" && c.name != "Attack";
                }
                m.clipAnimations = clips;
            }
            m.SaveAndReimport();
        }

        // ── pictures and checks ───────────────────────────────────────────

        // Cloth that is the player's colour in a match is drawn neutral on a button, as on every other unit's.
        static readonly Color Neutral = new Color(0.78f, 0.74f, 0.66f);

        [MenuItem("Waning Border/Art/Units/Render Scout Icons")]
        public static void RenderIcons()
        {
            foreach (var look in new[] { Ragged, Alanthor })
            {
                // On the run, from the side that shows his face beside the light he holds up.
                var go = Posed(look, "Run", 0.27f, Neutral, 0, 0);
                var b = LegionaryShot.BoundsOf(go);
                // His textures are made for the match's bright sun and grading; a button has neither.
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                {
                    var m = new Material(r.sharedMaterial);
                    m.SetColor("_BaseColor", m.GetColor("_BaseColor") * 1.5f);
                    m.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * 1.7f);
                    r.sharedMaterial = m;
                }
                var flame = go.GetComponent<ScoutVisual>().flame;
                if (flame != null) b.Encapsulate(flame.position + Vector3.up * 0.68f);
                b.extents *= look.alanthor ? 0.70f : 0.94f;     // he fills the button: Shoot leaves a wide margin
                LegionaryShot.Shoot(b, 154f, 8f, 64, 64, Temp + "warm.png");
                LegionaryShot.Shoot(b, 154f, 8f, 256, 256, Icons + look.icon, false, true);
                Object.DestroyImmediate(go);
            }
            AssetDatabase.Refresh();
        }

        /// <summary>A Scout in one instant of a clip, as plain meshes (the editor skins once a frame, not per picture).</summary>
        static GameObject Posed(Look look, string clip, float seconds, Color player, int sword, int scope)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(look.Prefab));
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.position = Vector3.zero;
            go.GetComponent<UnitAgeKit>().Apply(true, 1, sword, 0, true, scope);
            go.GetComponent<UnitPlayerColor>().Apply(player);
            var v = go.GetComponent<ScoutVisual>();
            if (sword > 0 && (clip == "Idle" || clip == "Run")) clip = "Sword" + clip;
            var c = AssetDatabase.LoadAllAssetsAtPath(look.Model).OfType<AnimationClip>().First(x => x.name == clip);
            c.SampleAnimation(v.animator.gameObject, seconds);
            if (v.flame != null) v.flame.rotation = Quaternion.identity;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(0.2f, false, true);
            foreach (var l in go.GetComponentsInChildren<Light>()) l.enabled = false;
            UnitGearIcons.Bake(go);
            return go;
        }

        [MenuItem("Waning Border/Art/Units/Check Scouts")]
        public static void Check()
        {
            var log = new StringBuilder();
            try
            {
                foreach (var look in new[] { Ragged, Alanthor }) { CheckMovement(look, log); CheckDye(look, log); }
                var poses = new[] { ("Idle", 0f), ("Idle", 4.2f), ("Run", 0f), ("Run", 0.27f), ("Attack", 0.1f), ("Attack", 0.23f), ("Death", 0.5f), ("Death", 1.9f) };
                for (int k = 0; k < 4; k++)
                {
                    var stage = new GameObject("ScoutStage") { hideFlags = HideFlags.HideAndDontSave };
                    for (int i = 0; i < poses.Length; i++)
                    {
                        var go = Posed(k == 0 ? Ragged : Alanthor, poses[i].Item1, poses[i].Item2, FactionColors.ColorPool[k == 0 ? 0 : k], k >= 2 ? 1 : 0, k >= 3 ? 1 : 0);
                        go.transform.SetParent(stage.transform, true);
                        go.transform.SetPositionAndRotation(new Vector3(-i * 2.3f, 0f, 0f), Quaternion.Euler(0f, 24f, 0f));
                    }
                    LegionaryShot.Shoot(new Bounds(new Vector3(-8f, 1f, 0f), new Vector3(18.4f, 2.4f, 2f)), 180f, 14f, 2400, 360, Temp + "row" + k + ".png", true);
                    Object.DestroyImmediate(stage);
                }
                log.AppendLine("done");
            }
            catch (System.Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Write("check.txt", log);
        }

        /// <summary>Does the animator do what UnitAnimationSync asks, on both layers, and does the scarf hang but in the run?</summary>
        static void CheckMovement(Look look, StringBuilder log)
        {
            log.AppendLine("── " + look.name + " movement");
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(look.Prefab));
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var a = go.GetComponentInChildren<Animator>();
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                a.Rebind();
                var tip = a.GetComponentsInChildren<Transform>().First(t => t.name == "scarfA.5");
                var neck = a.GetComponentsInChildren<Transform>().First(t => t.name == "scarfA.0");
                var hand = a.GetComponentsInChildren<Transform>().First(t => t.name == "hand.L");
                var arm = a.GetComponentsInChildren<Transform>().First(t => t.name == "upper.L");
                void Step(string what, float seconds)
                {
                    for (float t = 0f; t < seconds; t += 1f / 60f) a.Update(1f / 60f);
                    string S(int l) { var s = a.GetCurrentAnimatorStateInfo(l); foreach (var n in new[] { "Idle", "Move", "Attack", "Death" }) if (s.IsName(n)) return $"{n} {s.normalizedTime:0.00}{(a.IsInTransition(l) ? " blending" : "")}"; return "?"; }
                    Vector3 d = go.transform.InverseTransformVector(tip.position - neck.position).normalized;
                    log.AppendLine($"{what,-22} body {S(0),-18} scarf {S(1),-18} {(a.layerCount > 2 ? "sword arm " + S(2) : ""),-28} scarf points {(d.y < -0.7f ? "down" : d.z < -0.7f ? "back" : "between")} ({d.x:0.00}, {d.y:0.00}, {d.z:0.00}), left hand from its shoulder {go.transform.InverseTransformVector(hand.position - arm.position):0.00}");
                }
                Step("standing", 1.0f);
                a.SetBool("IsMoving", true); Step("0.1 s after setting off", 0.1f); Step("running", 1.0f);
                a.SetBool("IsMoving", false); Step("0.25 s after stopping", 0.25f); Step("1 s after stopping", 0.75f);
                a.SetBool("IsAttacking", true); Step("striking", 0.4f);
                a.SetBool("IsAttacking", false); Step("after the strike", 0.6f);
                a.SetBool("IsMoving", true); Step("running", 0.8f);
                if (look.alanthor)
                {
                    a.SetLayerWeight(a.GetLayerIndex(ScoutVisual.SwordLayer), 1f); Step("running, armed", 0.7f);
                    a.SetBool("IsMoving", false); Step("standing, armed", 1f);
                }
                a.SetBool("IsMoving", false); a.SetTrigger("IsDead"); Step("0.3 s into dying", 0.3f); Step("dead", 1.6f);
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Writes the textures the players get, to hold against the ones the look was chosen from.</summary>
        static void CheckDye(Look look, StringBuilder log)
        {
            var body = AssetDatabase.LoadAssetAtPath<Material>(look.Art + look.name + ".mat");
            for (int i = 0; i < FactionColors.ColorCount; i += 1)
            {
                var go = new GameObject("dye") { hideFlags = HideFlags.HideAndDontSave };
                go.AddComponent<MeshFilter>(); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = body;
                var p = go.AddComponent<UnitPlayerColor>(); p.clothDye = AssetDatabase.LoadAssetAtPath<Material>(look.Art + look.name + "_Dye.mat");
                var watch = System.Diagnostics.Stopwatch.StartNew();
                p.Apply(FactionColors.ColorPool[i]);
                double ms = watch.Elapsed.TotalMilliseconds;
                foreach (string map in new[] { "_BaseMap", "_EmissionMap" }) ReadBack(r.sharedMaterial.GetTexture(map), Temp + look.name + "_" + FactionColors.ColorNames[i] + map + ".png");
                if (i == 0) log.AppendLine($"{look.name}: dyed in {ms:0.0} ms, {r.sharedMaterial.GetTexture("_BaseMap").graphicsFormat}, {r.sharedMaterial.GetTexture("_BaseMap").mipmapCount} mips");
                Object.DestroyImmediate(go);
            }
        }

        internal static void ReadBack(Texture tex, string path)
        {
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var was = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var t = new Texture2D(tex.width, tex.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0); t.Apply();
            RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
    }
}
