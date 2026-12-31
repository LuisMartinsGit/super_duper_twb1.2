// GuildmasterHeroAuthor.cs
// Builds Guildmaster.prefab, his material, his controller and the gold that flies about
// him (GuildmasterGold.asset) from the files in his Art/ folder
// (tools/blender/heroes/guildmaster makes them).
//
//   Waning Border > Art > Units > Author Guildmaster
//
// Run it after a re-export: it sets the import settings again and rebuilds what hangs
// on them. The prefab and the controller keep their GUIDs, so his unit SO still finds
// them; values tuned on his materials and on GuildmasterGold.asset are kept.
//
// He wears the shader the Ledger's sheets were made for (TWB/Ledger/Body): painted
// light, the player's colour from a mask, lines that glow. The import settings are set
// HERE and not in an AssetPostprocessor on purpose, see LedgerHeroAuthor.

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Rendering;
using S = TheWaningBorder.EditorTools.ScoutModelAuthor;

namespace TheWaningBorder.EditorTools
{
    public static class GuildmasterHeroAuthor
    {
        const string Dir = "Assets/GameData/TechTree/Sects/Prosperity/Units/Guildmaster/";
        const string Art = Dir + "Art/";
        const string Model = Art + "Guildmaster.fbx";
        const string GoldModel = Art + "GuildmasterGold.fbx";
        const string GoldConfig = Dir + "GuildmasterGold.asset";
        /// <summary>The materials of the one shader that draws glows, stars and rings on any ground; he gets copies.</summary>
        const string LightFrom = "Assets/GameData/TechTree/Border/Units/CreatureLook/Art/Materials/Curse Light.mat";
        const string GroundFrom = "Assets/GameData/TechTree/Border/Units/CreatureLook/Art/Materials/Curse Light On The Ground.mat";
        public const string Prefab = Dir + "Guildmaster.prefab";
        const string Controller = Dir + "Guildmaster.controller";
        const string So = Dir + "Guildmaster.asset";
        const string SyncConfig = "Assets/GameSystems/Rendering/Units/UnitAnimationSync.asset";
        const string Report = "Temp/guildmaster/author.txt";

        /// <summary>He is modelled at his size in the game, 1.18 times a man. Heroes are drawn eliteScale larger
        /// than their prefab (UnitWorldScale.asset), which is the same 1.18; this takes that back.</summary>
        const float RootScale = 1f / 1.18f;

        /// <summary>Metres a second his Run is made for, at the model's own size.</summary>
        const float RunSpeed = 7f;

        /// <summary>Share of the screen's height the box round him must fill before the full model shows; Quality's LOD
        /// bias multiplies it. At 2 (PC) that is a little closer in than the starting zoom, as for the Ledger.</summary>
        const float FullModelAbove = 0.32f, SecondModelAbove = 0.004f;

        /// <summary>Of both meshes, from the skeleton's root, which stands on the ground and never turns: room for every gesture.</summary>
        static readonly Bounds Box = new Bounds(new Vector3(0f, 1.7f, 0f), new Vector3(3.8f, 3.7f, 3.8f));

        static readonly string[] Loops = { "Idle", "Run" };

        [MenuItem("Waning Border/Art/Units/Author Guildmaster")]
        public static void Author()
        {
            var log = new StringBuilder();
            try { Build(log); log.AppendLine("done"); }
            catch (System.Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Directory.CreateDirectory(Path.GetDirectoryName(Report));
            File.WriteAllText(Report, log.ToString());
            Debug.Log("[GuildmasterHeroAuthor]\n" + log);
        }

        static void Build(StringBuilder log)
        {
            ImportTexture("Guildmaster_Albedo", true);
            foreach (string mask in new[] { "Guildmaster_Glow", "Guildmaster_Mask" }) ImportTexture(mask, false);
            ImportModel(log);
            var body = Material(log);
            Gold(body, log);
            var clips = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
            foreach (var c in clips.Values) log.AppendLine($"clip {c.name}: {c.length:0.000} s, loop {c.isLooping}, {AnimationUtility.GetCurveBindings(c).Length} curves");
            var controller = BuildController(clips, log);
            Slides(clips["Run"], log);

            // The root object of the prefab stays: his unit SO points at it.
            var root = PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                foreach (var old in root.GetComponents<MonoBehaviour>())
                    if (old != null && !(old is GuildmasterHero) && !(old is CorpseDissolver)) { log.AppendLine("took off " + old.GetType().Name); Object.DestroyImmediate(old); }
                root.name = "Guildmaster";
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;

                var man = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), root.transform);
                man.name = "Body";
                man.transform.localPosition = Vector3.zero;
                man.transform.localRotation = Quaternion.identity;
                var all = man.GetComponentsInChildren<Transform>(true);
                Transform Bone(string n) => all.FirstOrDefault(t => t.name == n) ?? throw new System.InvalidOperationException("no bone " + n);
                var skins = man.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                SkinnedMeshRenderer Skin(string n) => skins.FirstOrDefault(s => s.name == n) ?? throw new System.InvalidOperationException("no mesh " + n);

                foreach (var s in skins)
                {
                    s.sharedMaterial = body;
                    s.rootBone = Bone("root");
                    s.localBounds = Box;
                    s.updateWhenOffscreen = false;
                    s.skinnedMotionVectors = false;
                    s.shadowCastingMode = ShadowCastingMode.On;
                    log.AppendLine($"{s.name}: {s.sharedMesh.vertexCount} vertices, {s.sharedMesh.triangles.Length / 3} triangles, {s.bones.Length} bones, mesh bounds {s.sharedMesh.bounds}");
                }

                // Unity makes the group from the _LOD0 / _LOD1 names.
                var group = man.GetComponentInChildren<LODGroup>(true);
                if (group == null) group = man.AddComponent<LODGroup>();
                group.SetLODs(new[]
                {
                    new LOD(FullModelAbove, new Renderer[] { Skin("Guildmaster_LOD0") }),
                    new LOD(SecondModelAbove, new Renderer[] { Skin("Guildmaster_LOD1") }),
                });
                group.RecalculateBounds();
                log.AppendLine($"LOD group {group.size:0.00} m, full above {FullModelAbove}");

                var animator = man.GetComponent<Animator>();
                if (animator == null) animator = man.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                var hero = S.Get<GuildmasterHero>(root);
                hero.gold = Enumerable.Range(0, 9).Select(i => Bone("gold" + i)).ToArray();
                hero.dice = Measure(Skin("Guildmaster_LOD0"), hero.gold, log);
                hero.hoard = Bone("hoard");
                hero.palm = Bone("palm");
                hero.door = Bone("door");
                hero.skins = skins.OfType<Renderer>().ToArray();
                S.Get<CorpseDissolver>(root);               // his corpse stays a while, as a soldier's does

                root.transform.localScale = Vector3.one * RootScale;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, Prefab);
                if (saved == null) throw new System.InvalidOperationException("not saved: " + Prefab);

                var so = AssetDatabase.LoadMainAssetAtPath(So);
                var ser = new SerializedObject(so);
                ser.FindProperty("prefab").objectReferenceValue = saved;
                ser.FindProperty("animatorController").objectReferenceValue = controller;
                if (ser.ApplyModifiedPropertiesWithoutUndo()) { EditorUtility.SetDirty(so); log.AppendLine(so.name + ".asset updated"); }
                AssetDatabase.SaveAssetIfDirty(so);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ── what he spills ────────────────────────────────────────────────

        /// <summary>Every cube of gold in the space of its own bone, which starts in its middle: which way its sides look, and how long they are.</summary>
        static GuildmasterHero.Die[] Measure(SkinnedMeshRenderer skin, Transform[] gold, StringBuilder log)
        {
            var mesh = skin.sharedMesh;                         // the editor reads any mesh, Read/Write or not
            var verts = mesh.vertices; var weights = mesh.boneWeights; var tris = mesh.triangles; var bind = mesh.bindposes;
            var dice = new GuildmasterHero.Die[gold.Length];
            for (int g = 0; g < gold.Length; g++)
            {
                int bone = System.Array.IndexOf(skin.bones, gold[g]);
                var sides = new List<Vector3>();                // the normals of its faces, as long as the faces are large, both directions of one axis taken together
                float reach = 0f;
                for (int t = 0; t < tris.Length; t += 3)
                {
                    if (weights[tris[t]].boneIndex0 != bone) continue;
                    Vector3 a = bind[bone].MultiplyPoint3x4(verts[tris[t]]), b = bind[bone].MultiplyPoint3x4(verts[tris[t + 1]]), c = bind[bone].MultiplyPoint3x4(verts[tris[t + 2]]);
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    int same = sides.FindIndex(x => Mathf.Abs(Vector3.Dot(x.normalized, n.normalized)) > 0.99f);
                    if (same < 0) sides.Add(n); else sides[same] += Vector3.Dot(sides[same], n) < 0f ? -n : n;
                }
                sides = sides.OrderByDescending(x => x.magnitude).ToList();
                Vector3 first = sides[0].normalized, second = sides.First(x => Mathf.Abs(Vector3.Dot(x.normalized, first)) < 0.05f).normalized;
                for (int v = 0; v < verts.Length; v++)
                    if (weights[v].boneIndex0 == bone) reach = Mathf.Max(reach, Mathf.Abs(Vector3.Dot(bind[bone].MultiplyPoint3x4(verts[v]), first)));
                dice[g] = new GuildmasterHero.Die { centre = Vector3.zero, turn = Quaternion.LookRotation(first, second), side = 2f * reach };
            }
            log.AppendLine("cubes of gold, side in metres: " + string.Join(", ", dice.Select(d => d.side.ToString("0.000"))));
            return dice;
        }

        // ── what flies about him ──────────────────────────────────────────

        /// <summary>The art of GuildmasterGold.asset. Its numbers are tuned there, and the materials', once they are made, on themselves.</summary>
        static void Gold(Material body, StringBuilder log)
        {
            var m = AssetImporter.GetAtPath(GoldModel) as ModelImporter;
            if (m == null) throw new FileNotFoundException(GoldModel);
            m.globalScale = 1f;
            m.useFileScale = true;
            m.bakeAxisConversion = false;
            m.importCameras = m.importLights = m.importVisibility = m.importBlendShapes = m.importAnimation = false;
            m.isReadable = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.None;
            m.SaveAndReimport();
            var meshes = AssetDatabase.LoadAllAssetsAtPath(GoldModel).OfType<Mesh>().ToDictionary(x => x.name);
            foreach (var x in meshes.Values) log.AppendLine($"{x.name}: {x.vertexCount} vertices, {x.triangles.Length / 3} triangles, {x.bounds.size.x:0.00} x {x.bounds.size.y:0.00} x {x.bounds.size.z:0.00} m");

            var cfg = AssetDatabase.LoadAssetAtPath<GuildmasterGoldConfig>(GoldConfig);
            if (cfg == null) throw new FileNotFoundException(GoldConfig);
            cfg.coin = meshes["Coin"];
            cfg.cube = meshes["Cube"];
            // Small and far away: brighter than on him, and less left to the night.
            cfg.coinPaint = Copy("GuildmasterCoin", body, x => { x.SetColor("_BaseColor", new Color(1.7f, 1.7f, 1.6f)); x.SetFloat("_Fill", 0.45f); }, log);
            cfg.cubePaint = Copy("GuildmasterCube", body, x => { x.SetColor("_BaseColor", new Color(1.25f, 1.25f, 1.2f)); x.SetFloat("_Fill", 0.35f); }, log);
            cfg.light = Copy("GuildmasterLight", AssetDatabase.LoadAssetAtPath<Material>(LightFrom), null, log);
            cfg.ground = Copy("GuildmasterLightOnTheGround", AssetDatabase.LoadAssetAtPath<Material>(GroundFrom), null, log);
            EditorUtility.SetDirty(cfg);
            AssetDatabase.SaveAssetIfDirty(cfg);
        }

        static Material Copy(string name, Material from, System.Action<Material> change, StringBuilder log)
        {
            string path = Art + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            if (from == null) throw new FileNotFoundException("nothing to make " + path + " from");
            m = new Material(from) { name = name, enableInstancing = true };
            change?.Invoke(m);
            AssetDatabase.CreateAsset(m, path);
            log.AppendLine(name + ".mat is new, from " + from.name);
            return m;
        }

        // ── movement ──────────────────────────────────────────────────────

        static readonly string[] Cloth = { "cloak_F", "cloak_L", "cloak_B", "cloak_C", "coins" };         // what hangs on him comes to rest later than he does
        static readonly string[] Opens = { "door", "drawer", "arm0", "arm1", "arm2" };

        /// <summary>Taken from the model file: the paths must start at the Animator, as in the clips.</summary>
        static AvatarMask Mask(string name, System.Func<Transform, bool> belongs, StringBuilder log)
        {
            string path = Art + "Guildmaster_" + name + ".mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask == null) { mask = new AvatarMask(); AssetDatabase.CreateAsset(mask, path); }
            var top = AssetDatabase.LoadAssetAtPath<GameObject>(Model).transform;
            var all = top.GetComponentsInChildren<Transform>(true).Where(t => t != top).ToArray();
            mask.transformCount = all.Length;
            for (int i = 0; i < all.Length; i++) { mask.SetTransformPath(i, AnimationUtility.CalculateTransformPath(all[i], top)); mask.SetTransformActive(i, belongs(all[i])); }
            EditorUtility.SetDirty(mask);
            AssetDatabase.SaveAssetIfDirty(mask);
            log.AppendLine($"mask {name}: {all.Count(belongs)} of {all.Length} transforms");
            return mask;
        }

        static bool Under(Transform t, string bone) { for (; t != null; t = t.parent) if (t.name == bone) return true; return false; }

        /// <summary>
        /// Idle, Move, Attack, Death as on every unit (UnitAnimationSync drives them); his second idle and his four gestures beside
        /// them (GuildmasterHero starts those). His cloak and the coins on his belt follow on a layer of their own, more slowly.
        /// Two more layers stand at nothing until he makes a gesture: his left arm, and the vault that opens.
        /// </summary>
        static AnimatorController BuildController(Dictionary<string, AnimationClip> clips, StringBuilder log)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(Controller);
            while (c.parameters.Length > 0) c.RemoveParameter(0);
            c.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            c.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
            c.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            c.AddParameter("IsDead", AnimatorControllerParameterType.Trigger);
            c.AddParameter(new AnimatorControllerParameter { name = GuildmasterHero.SteadyParameter, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

            if (c.layers.Length == 0) c.AddLayer("Base Layer");
            while (c.layers.Length > 1) c.RemoveLayer(1);
            Fill(c.layers[0].stateMachine, clips, log, run: 0.16f, stop: 0.22f, strike: 0.08f, recover: 0.35f, resume: 0.14f, back: 0.20f, die: 0.12f);
            S.Layer(c, GuildmasterHero.CloakLayer, Mask("Cloak", t => Cloth.Any(t.name.StartsWith), log), 1f,
                m => Fill(m, clips, log, run: 0.30f, stop: 0.55f, strike: 0.14f, recover: 0.45f, resume: 0.30f, back: 0.35f, die: 0.20f));
            void Gestures(AnimatorStateMachine m, params string[] takes)
            {
                m.defaultState = m.AddState("Nothing", new Vector3(260, 0));
                for (int i = 0; i < takes.Length; i++)
                {
                    var made = m.AddState(takes[i], new Vector3(260, 80 + 60 * i));
                    made.motion = clips[takes[i]];
                    made.writeDefaultValues = true;
                    made.speedParameter = GuildmasterHero.SteadyParameter;
                    made.speedParameterActive = true;
                }
            }
            S.Layer(c, GuildmasterHero.ArmLayer, Mask("LeftArm", t => Under(t, "clavicle_L"), log), 0f, m => Gestures(m, "Throw", "Bounty", "Restock", "Seize"));
            S.Layer(c, GuildmasterHero.VaultLayer, Mask("Vault", t => Opens.Any(t.name.StartsWith), log), 0f, m => Gestures(m, "Restock", "Seize"));
            S.Tidy(c, log);
            return c;
        }

        static void Fill(AnimatorStateMachine sm, Dictionary<string, AnimationClip> clips, StringBuilder log, float run, float stop, float strike, float recover, float resume, float back, float die)
        {
            foreach (var x in sm.states) sm.RemoveState(x.state);
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            AnimatorState State(string name, string take, float x, float y)
            {
                var made = sm.AddState(name, new Vector3(x, y));
                if (!clips.TryGetValue(take, out var clip)) { log.AppendLine($"no clip {take} yet: state {name} stands still"); clip = clips["Idle"]; }
                made.motion = clip;
                made.writeDefaultValues = true;
                return made;
            }
            // par: "IsMoving", or "!IsMoving" for while he does not.
            AnimatorStateTransition Link(AnimatorState from, AnimatorState to, float blend, params string[] pars)
            {
                var t = from.AddTransition(to);
                t.hasExitTime = false; t.hasFixedDuration = true; t.duration = blend;
                foreach (var p in pars) t.AddCondition(p[0] == '!' ? AnimatorConditionMode.IfNot : AnimatorConditionMode.If, 0f, p.TrimStart('!'));
                return t;
            }
            var idle = State("Idle", "Idle", 260, 60);
            var move = State("Move", "Run", 520, 60);
            var attack = State("Attack", "Attack", 390, 200);
            var death = State("Death", "Death", 390, -80);
            sm.defaultState = idle;
            // UnitAnimationSync plays Move at ground speed over this reference; the clip is made for RunSpeed, drawn at 1.18 x RootScale = 1.
            move.speed = AssetDatabase.LoadAssetAtPath<UnitAnimationSyncConfig>(SyncConfig).moveClipReferenceSpeed / RunSpeed;
            attack.speedParameter = "AttackSpeed";
            attack.speedParameterActive = true;
            Link(idle, move, run, "IsMoving");
            Link(move, idle, stop, "!IsMoving");
            Link(idle, attack, strike, "IsAttacking");
            Link(move, attack, strike, "IsAttacking");
            Link(attack, move, resume, "IsMoving");
            // A blow a second: between two of them he has a fifth of a second. He goes toward his stance slowly, and the next blow takes him from there.
            var rest = Link(attack, idle, recover, "!IsAttacking");
            rest.interruptionSource = TransitionInterruptionSource.Destination;
            // The word that a blow is over comes up to a tenth of a second after its clip has ended (see AlanthorSoldierAuthor).
            var again = Link(attack, attack, 0.06f, "IsAttacking");
            again.hasExitTime = true;
            again.exitTime = 1.35f;
            // His second idle and his gestures: started by GuildmasterHero, over when they are over or when the simulation wants something else.
            string[] own = { "Trade", "Throw", "Bounty", "Restock", "Seize" };
            for (int i = 0; i < own.Length; i++)
            {
                var made = State(own[i], own[i], -20, -60 + 60 * i);
                made.speedParameter = GuildmasterHero.SteadyParameter;
                made.speedParameterActive = true;
                Link(made, move, resume, "IsMoving");
                Link(made, attack, strike, "IsAttacking");
                var done = Link(made, idle, back);
                done.hasExitTime = true;
                done.exitTime = Mathf.Max(0f, 1f - back / made.motion.averageDuration);
            }
            var end = sm.AddAnyStateTransition(death);
            end.hasExitTime = false; end.hasFixedDuration = true; end.duration = die; end.canTransitionToSelf = false;
            end.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
        }

        /// <summary>The run as Unity plays it after its own compression: how far a foot slides while it stands, and how well the clip closes.</summary>
        static void Slides(AnimationClip run, StringBuilder log)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var all = go.GetComponentsInChildren<Transform>(true);
                foreach (string side in new[] { "L", "R" })
                {
                    var foot = all.First(t => t.name == "foot_" + side);
                    Vector3 sole = foot.InverseTransformPoint(new Vector3(foot.position.x, 0f, 0.3009f));     // the front edge of his boot, in the bind pose the model file stands in
                    int n = Mathf.RoundToInt(run.length * 30f);
                    var at = new Vector3[n + 1];
                    for (int i = 0; i <= n; i++) { run.SampleAnimation(go, i / 30f); at[i] = foot.TransformPoint(sole); }
                    float low = at.Min(p => p.y) + 0.012f, worst = 0f;
                    Vector3? from = null;
                    for (int i = 0; i <= n; i++)
                    {
                        if (at[i].y > low) { from = null; continue; }
                        Vector3 p = at[i] + Vector3.forward * (RunSpeed / 30f * i);      // on the spot the ground runs backward under him
                        from ??= p;
                        worst = Mathf.Max(worst, new Vector2(p.x - from.Value.x, p.z - from.Value.z).magnitude);
                    }
                    log.AppendLine($"run, foot {side}: slides {1000f * worst:0.0} mm while it stands, lowest {1000f * at.Min(p => p.y):0.0} mm, first and last picture {1000f * (at[n] - at[0]).magnitude:0.00} mm apart");
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ── files ─────────────────────────────────────────────────────────

        static void ImportModel(StringBuilder log)
        {
            var m = AssetImporter.GetAtPath(Model) as ModelImporter;
            if (m == null) throw new FileNotFoundException(Model);
            m.globalScale = 1f;
            m.useFileScale = true;
            m.bakeAxisConversion = false;                       // the file stands Y up and looks along +Z already
            m.importCameras = m.importLights = m.importVisibility = m.importBlendShapes = false;
            m.isReadable = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;      // no normal map
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.Generic;
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.importAnimation = true;
            m.optimizeGameObjects = false;                      // GuildmasterHero moves the gold, the coins and what lies behind the door
            m.optimizeBones = false;
            m.removeConstantScaleCurves = true;                 // that script scales them: no clip may write there
            m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            m.animationRotationError = 0.02f; m.animationPositionError = 0.02f; m.animationScaleError = 0.5f;      // finer than usual: a foot must stay where it stands
            var clips = m.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                c.loopTime = Loops.Contains(c.name);
            }
            m.clipAnimations = clips;
            m.SaveAndReimport();
            log.AppendLine($"model imported, {clips.Length} clip(s): {string.Join(", ", clips.Select(c => c.name))}");
        }

        static void ImportTexture(string name, bool colour)
        {
            var t = AssetImporter.GetAtPath(Art + name + ".png") as TextureImporter;
            if (t == null) throw new FileNotFoundException(Art + name + ".png");
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = colour;                             // the others are masks, not pictures
            t.alphaSource = TextureImporterAlphaSource.None;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SaveAndReimport();
        }

        static Material Material(StringBuilder log)
        {
            string path = Art + "GuildmasterBody.mat";
            bool made = AssetDatabase.LoadAssetAtPath<Material>(path) == null;
            var m = S.Mat(path, "TWB/Ledger/Body");
            m.SetTexture("_BaseMap", S.Tex(Art + "Guildmaster_Albedo.png"));
            m.SetTexture("_GlowMap", S.Tex(Art + "Guildmaster_Glow.png"));
            m.SetTexture("_MaskMap", S.Tex(Art + "Guildmaster_Mask.png"));
            log.AppendLine(made ? "GuildmasterBody.mat is new, with the Ledger's settings for the game's light" : "GuildmasterBody.mat keeps its values");
            return S.Save(m);
        }
    }
}
