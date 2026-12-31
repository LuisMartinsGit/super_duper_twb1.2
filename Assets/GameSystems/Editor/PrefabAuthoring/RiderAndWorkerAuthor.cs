// RiderAndWorkerAuthor.cs
// Builds the riders of the Royal Stable (Outrider, Cataphract), the Alanthor's Litharch and both
// Workers, the ragged one of Age 0 and the tailored one of the Alanthor (docs/Design/Art_Direction.md
// § 6.14), and the Runai's Worker, from the files in their Art/ folders, inside the prefabs the unit SOs
// already point at. The riders' and the Litharch's files are tools/blender/riders_and_workers', the Workers'
// tools/blender/worker's, the Runai Worker's tools/blender/runai_units/worker's. They took the place of the
// kit mixes CavalryKit and CivilianKit used to write.
//
//   Waning Border > Art > Units > Author Riders, Litharch and Workers         after a new export
//   Waning Border > Art > Units > Render Rider, Litharch and Worker Icons     Resources/UI/Icons/Units
//   Waning Border > Art > Units > Check Riders, Litharch and Workers          Temp/riders: numbers and pictures
//   Waning Border > Art > Units > Author Runai Worker                         all three, for him alone
//
// The two Workers are one man, sculpted (tools/blender/worker): each file holds him twice, <File>_LOD0
// and <File>_LOD1, as many triangles as the Ledger's two (LedgerHeroAuthor), under one LODGroup. He wears
// two sheets with bumps: what is painted once for all players, and the cloth every player has a copy of.
//
// A rider and his horse are ONE skeleton with one Animator (no MountedRider). His body wears two
// sheets: what is painted once for all players, and his cloth, of which every player has a copy in
// his colour (UnitPlayerColor). What he gains is worn over that body: Level_n with the stable's level,
// Barding_n and Lance_Tn with its techs (UnitAgeKit). It is painted on one sheet both riders share
// (Units/Art/CavalryGear); a wooden or a stone lance head is the infantry's (SoldierWeapons).
//
// As on the soldiers his bones are not objects of the scene (optimizeGameObjects), but for the one that
// carries the lance.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using TheWaningBorder.Rendering;
using Object = UnityEngine.Object;
using S = TheWaningBorder.EditorTools.ScoutModelAuthor;

namespace TheWaningBorder.EditorTools
{
    public static class RiderAndWorkerAuthor
    {
        const string Buildings = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/";
        const string Stable = Buildings + "RoyalStable/Units/";
        const string Gear = Stable + "Art/CavalryGear", Weapons = Buildings + "Art/Soldiers/SoldierWeapons";
        const string UndoGrade = Buildings + "Art/Soldiers/SoldierGradeUndo.png";
        const string UnitIcons = "Assets/Resources/UI/Icons/Units/";
        const string SyncConfig = "Assets/GameSystems/Rendering/Units/UnitAnimationSync.asset";
        const string Temp = "Temp/riders/";

        /// <summary>The men on foot are modelled as large as the Alanthor's soldiers, and drawn as large as they are.</summary>
        const float ManScale = 0.962f;
        /// <summary>The horses stand as high as the King's.</summary>
        const float HorseScale = 0.90f;
        /// <summary>A Worker's full mesh is drawn while he is at least this share of the screen's height, as the Ledger's
        /// (LedgerHeroAuthor.FullModelAbove); below it his second, down to next to nothing.</summary>
        const float FullModelAbove = 0.7f, SecondModelAbove = 0.005f;

        static readonly string[] LanceTechs = { "StoneBardedLances", "IronBardedLances", "VeilstoneLances" };
        static readonly string[] BardingTechs = { "IronBarding", "VeilstoneBarding", "PlateBarding" };

        sealed class Look
        {
            public string name, dir, id, ladder = "";                       // name: his prefab's and his SO's
            public string file;                                             // his sheets', his model's and his controller's; null = name
            public float scale = ManScale;
            public float runs;                                              // ground speed (m/s) his Run is made for, unscaled
            public string strike = "Attack";                                // the take his blow is cut from
            public int from, to;                                            // and its first and last picture (30 a second)
            public string[] levels, barding;                                // what he wears over his body; null = nothing
            public bool rides;
            public bool sculpted;                                           // two meshes under a LODGroup, two sheets with bumps
            public Bounds box;                                              // of his meshes: also what a click must hit
            /// <summary>He has a weapon that shoots, too: seconds into his file's take "Attack" at which the shot leaves (UnitShotClip); 0 = he has none.</summary>
            public float release;
            public int dyed = 512, dyedBumps = 1024;                        // import sizes of the sheets a player has a copy of
            public bool Shoots => release > 0f;
            public string Art => dir + "Art/";
            public string File => file ?? name;
            public string Sheet => Art + File;
            public string Model => Sheet + ".fbx";
            public string Lances => Sheet + "_Lances.fbx";
            public string Prefab => dir + name + ".prefab";
            public string Controller => dir + File + ".controller";
            public string So => dir + name + ".asset";
            /// <summary>The sheet every player has a copy of.</summary>
            public string Dyed => rides || sculpted ? Sheet + "Cloth" : Sheet;
        }

        static readonly Look Outrider = new Look
        {
            name = "Outrider", dir = Stable + "Outrider/", id = "Alanthor_Outrider", ladder = "Alanthor_RoyalStable", rides = true, scale = HorseScale, runs = 6f, from = 12, to = 42,
            levels = new[] { null, "Level_2", "Level_3" }, barding = new[] { null, "Barding_1", "Barding_2", "Barding_3" },
            box = new Bounds(new Vector3(0f, 1.48f, 0f), new Vector3(1.7f, 2.92f, 2.9f)),
        };
        static readonly Look Cataphract = new Look
        {
            name = "Cataphract", dir = Stable + "Cataphract/", id = "Alanthor_Cataphract", rides = true, scale = HorseScale, runs = 5.6f, from = 8, to = 38,
            barding = new[] { null, "Barding_2", "Barding_3", "Barding_4" },
            box = new Bounds(new Vector3(0f, 1.50f, 0f), new Vector3(1.8f, 2.96f, 2.9f)),
        };
        static readonly Look Litharch = new Look
        {
            name = "Litharch", dir = Buildings + "TempleOfRidan/Units/Litharch/", id = "Alanthor_Litharch", runs = 3.6f, from = 9, to = 39,
            box = new Bounds(new Vector3(0f, 1.18f, 0.05f), new Vector3(2.0f, 2.36f, 2.0f)),
        };
        static readonly Look Worker = new Look
        {
            name = "Worker", dir = Buildings + "Fortress/Units/Worker/", id = "Alanthor_Worker", sculpted = true, runs = 3.2f, strike = "Build", from = 8, to = 32,
            box = new Bounds(new Vector3(0f, 1.06f, 0.05f), new Vector3(2.2f, 2.14f, 2.2f)),
        };
        /// <summary>The same man before any culture: his controller is his own, for Worker.controller still drives the Slave and the Tinker.</summary>
        static readonly Look RaggedWorker = new Look
        {
            name = "Worker", file = "WorkerRagged", dir = "Assets/GameData/TechTree/Age0/Buildings/Fortress/Units/Worker/", id = "Worker", sculpted = true, runs = 3.2f, strike = "Build", from = 8, to = 32,
            box = Worker.box,
        };
        /// <summary>The same man in the Runai's dress. He strikes with his hammer until Desert Trials puts a sling in his other hand;
        /// his cloth is a sheet twice as wide as high.</summary>
        static readonly Look RunaiWorker = new Look
        {
            name = "Worker", file = "RunaiWorker", dir = "Assets/GameData/TechTree/Civs/Runai/Buildings/Fortress/Units/Worker/", id = "Runai_Worker", sculpted = true, runs = 3.2f, strike = "Build", from = 8, to = 32,
            release = 28f / 30f, dyed = 1024, dyedBumps = 2048,
            box = Worker.box,
        };
        static readonly Look[] All = { Outrider, Cataphract, Litharch, Worker, RaggedWorker, RunaiWorker };

        [MenuItem("Waning Border/Art/Units/Author Riders, Litharch and Workers")]
        public static void Author() => Author(All);

        /// <summary>What is his and nothing else: no other prefab is saved again.</summary>
        [MenuItem("Waning Border/Art/Units/Author Runai Worker")]
        public static void AuthorRunaiWorker()
        {
            Author(new[] { RunaiWorker });
            RenderIcons(new[] { RunaiWorker });
            Check(new[] { RunaiWorker });
        }

        static void Author(Look[] who)
        {
            var log = new StringBuilder();
            try
            {
                ImportSheets(who, log);
                foreach (var l in who) Build(l, log);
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
            Debug.Log("[RiderAndWorkerAuthor]\n" + log);
        }

        // ── one of them ───────────────────────────────────────────────────

        static void Build(Look l, StringBuilder log)
        {
            log.AppendLine("── " + l.id);
            var places = ImportModel(l, log);
            if (l.rides) foreach (var kv in ImportLances(l)) places[kv.Key] = kv.Value;
            var dye = Dye(l.Dyed);
            var worn = new Dictionary<string, Material> { [l.File] = Painted(l.Sheet, l.rides || l.sculpted, l.sculpted) };
            if (l.sculpted) worn[l.File + "Cloth"] = Painted(l.Dyed, false, true);
            if (l.rides)
            {
                worn[l.name + "Cloth"] = Painted(l.Dyed, false, false);
                worn["CavalryGear"] = Painted(Gear, true, false);
                worn["SoldierWeapons"] = AssetDatabase.LoadAssetAtPath<Material>(Weapons + ".mat") ?? throw new FileNotFoundException(Weapons + ".mat");
            }
            Material[] Worn(string part) => (places.TryGetValue(part, out var names) ? names : throw new InvalidOperationException(l.id + " has no " + part + "; it has " + string.Join(", ", places.Keys)))
                .Select(n => worn.TryGetValue(n, out var m) ? m : throw new InvalidOperationException(l.id + "/" + part + " has a place for " + n)).ToArray();

            var clips = Clips(l);
            foreach (var c in clips.Values) log.AppendLine($"clip {c.name}: {c.length:0.000} s at {c.frameRate:0} fps, loop {c.isLooping}, {AnimationUtility.GetCurveBindings(c).Length} curves");
            var controller = BuildController(l, clips, log);

            // The root object of the prefab stays: the unit SOs point at it.
            var root = PrefabUtility.LoadPrefabContents(l.Prefab);
            try
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                foreach (var old in root.GetComponents<MonoBehaviour>())
                    if (old != null && !(old is UnitAgeKit) && !(old is UnitPlayerColor) && !(l.Shoots && old is UnitShotClip)) { log.AppendLine("took off " + old.GetType().Name); Object.DestroyImmediate(old); }
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;

                var man = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(l.Model), root.transform);
                man.name = "Body";
                man.transform.localPosition = Vector3.zero;
                man.transform.localRotation = Quaternion.identity;
                var parts = man.GetComponentsInChildren<Transform>(true);
                GameObject Piece(string n) => n == null ? null : (parts.FirstOrDefault(t => t.name == n && t != man.transform) ?? throw new InvalidOperationException(l.id + " has no " + n + "; it has " + string.Join(", ", parts.Select(t => t.name)))).gameObject;
                GameObject[] Set(string[] names) => names == null ? Array.Empty<GameObject>() : names.Select(Piece).ToArray();

                foreach (var r in man.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    r.sharedMaterials = Worn(r.name);
                    // Measured from the skeleton's own root, which stands on the ground and never turns (as on the soldiers).
                    r.localBounds = l.box;
                    r.updateWhenOffscreen = false;
                    r.skinnedMotionVectors = false;
                    log.AppendLine($"{r.name}: {r.sharedMesh.vertexCount} vertices, {r.sharedMesh.triangles.Length / 3} triangles, {r.sharedMesh.bindposes.Length} bones, {string.Join(" + ", places[r.name])}");
                }

                if (l.sculpted)
                {
                    // Unity makes the group from the _LOD0 / _LOD1 names; its steps are the Ledger's.
                    var skins = man.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                    Renderer Skin(string n) => skins.FirstOrDefault(r => r.name == n) ?? throw new InvalidOperationException(l.id + " has no " + n + "; it has " + string.Join(", ", skins.Select(r => r.name)));
                    var group = man.GetComponentInChildren<LODGroup>(true);
                    if (group == null) group = man.AddComponent<LODGroup>();
                    group.SetLODs(new[]
                    {
                        new LOD(FullModelAbove, new[] { Skin(l.File + "_LOD0") }),
                        new LOD(SecondModelAbove, new[] { Skin(l.File + "_LOD1") }),
                    });
                    group.RecalculateBounds();
                    log.AppendLine($"LOD group on {group.name}: full above {FullModelAbove}, second above {SecondModelAbove}");
                }

                var animator = man.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                var lances = new List<GameObject>();
                if (l.rides)
                {
                    var meshes = AssetDatabase.LoadAllAssetsAtPath(l.Lances).OfType<Mesh>().ToDictionary(m => m.name);
                    for (int t = 0; t <= LanceTechs.Length; t++) lances.Add(InHand("Lance_T" + t, Piece("weapon").transform, meshes["Lance_T" + t], Worn("Lance_T" + t)));
                }

                var kit = S.Get<UnitAgeKit>(root);
                kit.firstAge = kit.firstAgeWeapons = kit.helmets = kit.shields = Array.Empty<GameObject>();
                kit.aged = new[] { man };
                kit.levelLadderId = l.ladder;
                kit.bodies = Set(l.levels);
                kit.weapons = lances.ToArray();
                kit.weaponTechs = l.rides ? LanceTechs : Array.Empty<string>();
                kit.quivers = Set(l.barding);
                kit.quiverTechs = l.rides ? BardingTechs : Array.Empty<string>();
                kit.techGear = null;
                kit.techGearTech = "";
                foreach (var set in new[] { kit.bodies, kit.weapons, kit.quivers }) foreach (var o in set) if (o != null) o.SetActive(o == set[0]);

                var colour = S.Get<UnitPlayerColor>(root);
                colour.garmentMaterial = null;
                colour.garmentColors = Array.Empty<Color32>();
                colour.garmentTolerance = 0;
                colour.clothDye = null;
                colour.clothDyes = new[] { dye };

                if (l.Shoots) S.Get<UnitShotClip>(root).releaseSeconds = l.release;

                root.transform.localScale = Vector3.one * l.scale;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, l.Prefab);
                if (saved == null) throw new InvalidOperationException("not saved: " + l.Prefab);

                var so = AssetDatabase.LoadMainAssetAtPath(l.So);
                var ser = new SerializedObject(so);
                ser.FindProperty("prefab").objectReferenceValue = saved;
                ser.FindProperty("animatorController").objectReferenceValue = controller;
                if (ser.ApplyModifiedPropertiesWithoutUndo()) { EditorUtility.SetDirty(so); log.AppendLine(so.name + ".asset updated"); }
                log.AppendLine("saved " + l.Prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>A plain mesh made in the frame of the bone that carries it. The object is made outside every scene:
        /// a plain new GameObject would start in the open one and leave it marked as changed.</summary>
        static GameObject InHand(string name, Transform bone, Mesh mesh, Material[] worn)
        {
            var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(bone, false);
            go.hideFlags = HideFlags.None;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterials = worn;
            return go;
        }

        // ── movement ──────────────────────────────────────────────────────

        const string Shot = "Shot";         // the clip of a weapon that shoots (Look.release)

        static Dictionary<string, AnimationClip> Clips(Look l) => AssetDatabase.LoadAllAssetsAtPath(l.Model).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);

        /// <summary>Idle, Move, Attack, Death as on the soldiers (UnitAnimationSync drives them), and what else he can do:
        /// the Cataphract charges, the Litharch heals, the Worker builds and digs with the same blow.</summary>
        static AnimatorController BuildController(Look l, Dictionary<string, AnimationClip> clips, StringBuilder log)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(l.Controller);
            if (c == null) c = AnimatorController.CreateAnimatorControllerAtPath(l.Controller);
            bool charges = clips.ContainsKey("Charge"), heals = clips.ContainsKey("Heal"), builds = clips.ContainsKey("Build");
            while (c.parameters.Length > 0) c.RemoveParameter(0);
            c.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            c.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
            c.AddParameter(new AnimatorControllerParameter { name = "AttackSpeed", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            if (charges) c.AddParameter("IsCharging", AnimatorControllerParameterType.Bool);
            if (heals) c.AddParameter("IsHealing", AnimatorControllerParameterType.Bool);
            if (builds) { c.AddParameter("IsBuilding", AnimatorControllerParameterType.Bool); c.AddParameter("IsMining", AnimatorControllerParameterType.Bool); }
            c.AddParameter("IsDead", AnimatorControllerParameterType.Trigger);

            if (c.layers.Length == 0) c.AddLayer("Base Layer");
            while (c.layers.Length > 1) c.RemoveLayer(1);
            var sm = c.layers[0].stateMachine;
            foreach (var x in sm.states) sm.RemoveState(x.state);
            foreach (var t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);
            AnimatorState State(string name, string take, float x, float y)
            {
                var made = sm.AddState(name, new Vector3(x, y));
                made.motion = clips[take];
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
            float run = l.rides ? 0.20f : 0.14f, stop = l.rides ? 0.28f : 0.18f, strike = 0.10f, recover = 0.18f;
            float pace = AssetDatabase.LoadAssetAtPath<UnitAnimationSyncConfig>(SyncConfig).moveClipReferenceSpeed / (l.runs * l.scale);
            var idle = State("Idle", "Idle", 260, 60);
            var move = State("Move", "Run", 520, 60);
            // UnitAnimationSync starts "Attack" by its name where he shoots: the blow has another there.
            var attack = State(l.Shoots ? "Strike" : "Attack", "Attack", 390, 200);
            var death = State("Death", "Death", 390, -80);
            sm.defaultState = idle;
            move.speed = pace;
            if (l.Shoots)
            {
                // Started so that the shot leaves on its tick; it runs to its end and gives way only to his legs.
                var shot = State("Attack", Shot, 130, 200);
                Link(shot, move, 0.12f, "IsMoving");
                var rest = Link(shot, idle, 0.16f);
                rest.hasExitTime = true;
                rest.exitTime = 1f - 0.16f / clips[Shot].length;
            }
            attack.speedParameter = "AttackSpeed";
            attack.speedParameterActive = true;
            Link(idle, move, run, "IsMoving");
            if (builds)
            {
                var build = State("Build", "Build", 640, 200);
                foreach (var why in new[] { "IsBuilding", "IsMining" })
                {
                    Link(idle, build, 0.16f, why);
                    Link(move, build, 0.18f, "!IsMoving", why);
                }
                Link(build, move, run, "IsMoving");
                Link(build, idle, 0.22f, "!IsBuilding", "!IsMining");
            }
            if (heals)
            {
                var heal = State("Heal", "Heal", 640, 200);
                Link(idle, heal, 0.25f, "IsHealing");
                Link(move, heal, 0.25f, "!IsMoving", "IsHealing");
                Link(heal, move, run, "IsMoving");
                Link(heal, attack, strike, "IsAttacking");
                Link(heal, idle, 0.35f, "!IsHealing");
            }
            if (charges)
            {
                var charge = State("Charge", "Charge", 700, 60);
                charge.speed = pace;
                Link(move, charge, 0.22f, "IsCharging");
                Link(charge, attack, strike, "IsAttacking");
                Link(charge, idle, stop, "!IsMoving");
                Link(charge, move, 0.30f, "!IsCharging");
            }
            Link(move, idle, stop, "!IsMoving");
            Link(idle, attack, strike, "IsAttacking");
            Link(move, attack, strike, "IsAttacking");
            Link(attack, move, 0.14f, "IsMoving");
            Link(attack, idle, recover, "!IsAttacking");
            // The word that a blow is over comes up to a tenth of a second after its clip has ended (see AlanthorSoldierAuthor).
            var again = Link(attack, attack, 0.08f, "IsAttacking");
            again.hasExitTime = true;
            again.exitTime = 1.35f;
            var end = sm.AddAnyStateTransition(death);
            end.hasExitTime = false; end.hasFixedDuration = true; end.duration = 0.12f; end.canTransitionToSelf = false;
            end.AddCondition(AnimatorConditionMode.If, 0f, "IsDead");
            S.Tidy(c, log);
            return c;
        }

        // ── materials ─────────────────────────────────────────────────────

        // As the soldiers' (AlanthorSoldierAuthor): three quarters of the painted colour answer to the sun, another share is
        // in the emission with what glows, so that nobody sinks into the shade.
        const float Lit = 0.75f, Floor = 0.45f, EmissionScale = 1.4f;

        /// <summary>masked: the sheet says what of it is steel (red: metal, green: open, alpha: how smooth).
        /// bumps: it has a normal map beside it, baked from the sculpture.</summary>
        internal static Material Painted(string sheet, bool masked, bool bumps)
        {
            var m = S.Mat(sheet + ".mat", "Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", S.Tex(sheet + "_Albedo.png"));
            m.SetColor("_BaseColor", new Color(Lit, Lit, Lit).gamma);
            m.SetTexture("_EmissionMap", S.Tex(sheet + "_Emission.png"));
            m.SetColor("_EmissionColor", new Color(EmissionScale, EmissionScale, EmissionScale));
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (masked)
            {
                m.SetTexture("_MetallicGlossMap", S.Tex(sheet + "_Mask.png"));
                m.SetFloat("_Metallic", 1f);
                m.SetFloat("_Smoothness", 1f);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Smoothness", 0.28f);
            }
            if (bumps)
            {
                m.SetTexture("_BumpMap", S.Tex(sheet + "_Normal.png"));
                m.SetFloat("_BumpScale", 1f);
                m.EnableKeyword("_NORMALMAP");
            }
            else m.DisableKeyword("_NORMALMAP");
            return S.Save(m);
        }

        internal static Material Dye(string sheet)
        {
            var m = S.Mat(sheet + "_Dye.mat", "Hidden/TWB/UnitCoatDye");
            m.SetTexture("_MainTex", S.Tex(sheet + "_Albedo.png"));
            m.SetTexture("_EmissionTex", S.Tex(sheet + "_Emission.png"));
            m.SetTexture("_ClothTex", S.Tex(sheet + "_Cloth.png"));
            m.SetTexture("_LutTex", S.Tex(UndoGrade));
            m.SetFloat("_Floor", Floor / EmissionScale);
            return S.Save(m);
        }

        // ── files ─────────────────────────────────────────────────────────

        static void ImportSheets(Look[] who, StringBuilder log)
        {
            int changed = 0;
            void Set(string path, bool colour, bool alpha, int size) { if (Sheet(path, colour, alpha, size)) changed++; }
            void Bumps(string path, int size) { if (BumpSheet(path, size)) changed++; }
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var l in who)
                {
                    // Only ever read to print a player's copy, which is no larger (UnitPlayerColor).
                    Set(l.Dyed + "_Albedo.png", true, false, l.dyed); Set(l.Dyed + "_Emission.png", true, false, l.dyed); Set(l.Dyed + "_Cloth.png", false, true, l.dyed);
                    if (l.rides) { Set(l.Sheet + "_Albedo.png", true, false, 1024); Set(l.Sheet + "_Emission.png", true, false, 1024); Set(l.Sheet + "_Mask.png", false, true, 1024); }
                    if (l.sculpted)
                    {
                        // As large as the Ledger's sheets; the cloth's bumps as large as its own sheet is made.
                        Set(l.Sheet + "_Albedo.png", true, false, 2048); Set(l.Sheet + "_Emission.png", true, false, 2048); Set(l.Sheet + "_Mask.png", false, true, 2048);
                        Bumps(l.Sheet + "_Normal.png", 2048); Bumps(l.Dyed + "_Normal.png", l.dyedBumps);
                    }
                }
                if (who.Any(l => l.rides)) { Set(Gear + "_Albedo.png", true, false, 1024); Set(Gear + "_Emission.png", true, false, 1024); Set(Gear + "_Mask.png", false, true, 1024); }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            log.AppendLine($"{changed} textures given their import settings");
        }

        /// <summary>Import settings of a painted sheet; false when it had them. alpha: its fourth channel says something, too.</summary>
        internal static bool Sheet(string path, bool colour, bool alpha, int size)
        {
            var t = S.Texture(path);
            var source = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            if (t.textureType == TextureImporterType.Default && t.sRGBTexture == colour && t.alphaSource == source && t.maxTextureSize == size && t.anisoLevel == 4
                && t.filterMode == FilterMode.Trilinear && t.wrapMode == TextureWrapMode.Clamp && t.textureCompression == TextureImporterCompression.CompressedHQ) return false;
            t.textureType = TextureImporterType.Default;
            t.sRGBTexture = colour; t.alphaSource = source; t.alphaIsTransparency = false;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.maxTextureSize = size;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SaveAndReimport();
            return true;
        }

        /// <summary>The same for a sheet of bumps.</summary>
        internal static bool BumpSheet(string path, int size)
        {
            var t = S.Texture(path);
            if (t.textureType == TextureImporterType.NormalMap && t.maxTextureSize == size && t.anisoLevel == 4 && t.filterMode == FilterMode.Trilinear
                && t.wrapMode == TextureWrapMode.Clamp && t.textureCompression == TextureImporterCompression.CompressedHQ) return false;
            t.textureType = TextureImporterType.NormalMap;
            t.mipmapEnabled = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.maxTextureSize = size;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SaveAndReimport();
            return true;
        }

        internal static ModelImporter Plain(string path)
        {
            var m = AssetImporter.GetAtPath(path) as ModelImporter ?? throw new FileNotFoundException(path);
            m.globalScale = 1f; m.useFileScale = true; m.bakeAxisConversion = false;
            m.importCameras = m.importLights = m.importVisibility = m.importBlendShapes = false;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.None;                  // no sheet of theirs has bumps, but the Workers' (ImportModel)
            m.isReadable = false;
            return m;
        }

        /// <summary>Imports a file twice: first with its own materials, only for their names, which say what sheet each
        /// place of a mesh wears; then as the game gets it.</summary>
        internal static Dictionary<string, string[]> Places(ModelImporter m)
        {
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            m.materialLocation = ModelImporterMaterialLocation.InPrefab;
            m.SaveAndReimport();
            var found = new Dictionary<string, string[]>();
            foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(m.assetPath).GetComponentsInChildren<Renderer>(true))
                found[r.name] = r.sharedMaterials.Select(o => o != null ? o.name : "nothing").ToArray();
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.SaveAndReimport();
            return found;
        }

        static Dictionary<string, string[]> ImportLances(Look l)
        {
            var m = Plain(l.Lances);
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = false;
            m.preserveHierarchy = true;
            return Places(m);
        }

        static Dictionary<string, string[]> ImportModel(Look l, StringBuilder log)
        {
            var m = Plain(l.Model);
            if (l.sculpted) m.importTangents = ModelImporterTangents.CalculateMikk;     // the tangents his normal maps were baked in
            m.animationType = ModelImporterAnimationType.Generic;
            m.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            m.importAnimation = true;
            var paths = m.transformPaths;
            m.optimizeGameObjects = true;
            m.extraExposedTransformPaths = l.rides ? paths.Where(p => p.EndsWith("/weapon")).ToArray() : Array.Empty<string>();
            m.removeConstantScaleCurves = true;
            m.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            m.animationRotationError = 0.15f; m.animationPositionError = 0.15f; m.animationScaleError = 0.5f;

            var clips = m.defaultClipAnimations.ToList();
            foreach (var c in clips)
            {
                c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                c.loopTime = c.name != "Death" && c.name != "Attack";
                if (l.Shoots && c.name == "Attack") c.name = Shot;          // UnitAnimationSync takes the clip named so for his blow
            }
            // The simulation deals a blow the moment it begins: the clip starts where the arm is already up.
            var whole = clips.First(c => c.name == l.strike);
            if (l.strike != "Attack") { whole = new ModelImporterClipAnimation { name = "Attack", takeName = whole.takeName, loopTime = false }; clips.Add(whole); }
            whole.firstFrame = l.from;
            whole.lastFrame = l.to;
            m.clipAnimations = clips.ToArray();
            var places = Places(m);
            log.AppendLine($"{paths.Length} transforms, exposed: {string.Join(", ", m.extraExposedTransformPaths)}");
            return places;
        }

        // ── pictures and checks ───────────────────────────────────────────

        // Cloth that is the player's colour in a match is drawn neutral on a button, as on every other unit's.
        static readonly Color Neutral = new Color(0.78f, 0.74f, 0.66f);

        /// <summary>The clip a state plays.</summary>
        static string Take(Look l, string state) => state == "Move" ? "Run" : state == "Strike" && l.Shoots ? "Attack" : state == "Attack" && l.Shoots ? Shot : state;

        /// <summary>One of them in one instant of a clip, as plain meshes (the editor skins once a frame, not per picture).</summary>
        static GameObject Posed(Look l, int level, int lance, int barding, string state, float seconds, Color player)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(l.Prefab));
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.position = Vector3.zero;
            go.GetComponent<UnitAgeKit>().Apply(true, level, lance, 0, true, barding);
            go.GetComponent<UnitPlayerColor>().Apply(player);
            // A picture shows his full mesh, never both.
            var lods = go.GetComponentInChildren<LODGroup>(true);
            if (lods != null) Object.DestroyImmediate(lods);
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.EndsWith("_LOD1")) r.gameObject.SetActive(false);
            var a = go.GetComponentInChildren<Animator>();
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.Rebind();
            a.Play(state, 0, seconds / Clips(l)[Take(l, state)].length);
            a.Update(0f);
            UnitGearIcons.Bake(go);
            return go;
        }

        [MenuItem("Waning Border/Art/Units/Render Rider, Litharch and Worker Icons")]
        public static void RenderIcons() => RenderIcons(All);

        static void RenderIcons(Look[] who)
        {
            bool warm = false;
            foreach (var l in who)
                for (int n = 1; n <= (l.levels != null ? 3 : 1); n++)
                {
                    // Its upgrades come with the stable's level, as they do in most matches.
                    var go = Posed(l, n, l == Cataphract ? 3 : n, l == Cataphract ? 0 : n - 1, "Idle", 0f, Neutral);
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                    {
                        // Made for the match's bright sun and grading; a button has neither.
                        var worn = r.sharedMaterials;
                        for (int i = 0; i < worn.Length; i++)
                        {
                            worn[i] = new Material(worn[i]) { hideFlags = HideFlags.HideAndDontSave };
                            worn[i].SetColor("_BaseColor", worn[i].GetColor("_BaseColor") * 1.5f);
                            worn[i].SetColor("_EmissionColor", worn[i].GetColor("_EmissionColor") * 1.7f);
                        }
                        r.sharedMaterials = worn;
                    }
                    // A man from his hat to his belt, a rider with the head of his horse.
                    var focus = l.rides ? new Vector3(-0.04f, 2.06f, 0.42f) : l == Litharch ? new Vector3(-0.08f, 1.62f, 0.08f) : new Vector3(0f, 1.33f, 0.08f);
                    float wide = l.rides ? 2.02f : l == Litharch ? 1.46f : 1.14f;
                    var b = new Bounds(focus * l.scale, Vector3.one * wide * l.scale);
                    if (!warm) LegionaryShot.Shoot(b, 200f, 8f, 64, 64, Temp + "warm.png");
                    warm = true;
                    string picture = UnitIcons + l.id + "_L" + (l.levels != null ? n : 0) + ".png";
                    if (l == RaggedWorker)
                    {
                        // The people of Age 0 stand whole in their pictures (FieldGuidePages.Closer).
                        b = LegionaryShot.BoundsOf(go);
                        b.extents *= 0.94f;
                        LegionaryShot.Shoot(b, 198f, 8f, 256, 256, picture, false, true);
                    }
                    else LegionaryShot.Shoot(b, l.rides ? 212f : 198f, l.rides ? 10f : 8f, 256, 256, picture, true, true);
                    Object.DestroyImmediate(go);
                }
            AssetDatabase.Refresh();
            Debug.Log("[RiderAndWorkerAuthor] icons rendered");
        }

        [MenuItem("Waning Border/Art/Units/Check Riders, Litharch and Workers")]
        public static void Check() => Check(All);

        static void Check(Look[] who)
        {
            var log = new StringBuilder();
            try
            {
                Directory.CreateDirectory(Temp);
                foreach (var l in who)
                {
                    CheckMovement(l, log);
                    var worn = new List<(int, int, int, string, float)>();
                    if (l.rides) for (int t = 0; t <= 3; t++) worn.Add((Mathf.Max(1, t), t, t, "Idle", 0f));
                    else worn.Add((1, 0, 0, "Idle", 0f));
                    Row(l, worn, FactionColors.ColorPool[0], "looks");
                    var moves = new List<(int, int, int, string, float)>();
                    int top = l.rides ? 3 : 0;
                    void Moves(string state, params float[] at) { foreach (float t in at) moves.Add((Mathf.Max(1, top), top, top, state, t)); }
                    var clips = Clips(l);
                    foreach (var state in new[] { "Move", "Charge", "Heal", "Build", "Strike", "Attack" })
                        if (clips.TryGetValue(Take(l, state), out var c)) Moves(state, c.length * 0.1f, c.length * 0.45f, c.length * 0.8f);
                    Moves("Death", 0.4f, 0.8f, clips["Death"].length - 0.01f);
                    Row(l, moves, FactionColors.ColorPool[1], "moves");
                    if (l.sculpted) Close(l);
                }
                // All of them and a soldier, in one row: they have to be of one size and one light.
                var stage = new GameObject("RiderStage") { hideFlags = HideFlags.HideAndDontSave };
                try
                {
                    float x = 0f;
                    void Stand(GameObject go, float step) { go.transform.SetParent(stage.transform, true); go.transform.SetPositionAndRotation(new Vector3(x, 0f, 0f), Quaternion.Euler(0f, 24f, 0f)); x -= step; }
                    var soldier = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Buildings + "Garrison/Units/Spearman/Spearman.prefab"));
                    soldier.hideFlags = HideFlags.HideAndDontSave;
                    soldier.GetComponent<UnitAgeKit>().Apply(true, 1, 0, 0, true, 0);
                    soldier.GetComponent<UnitPlayerColor>().Apply(FactionColors.ColorPool[0]);
                    var a = soldier.GetComponentInChildren<Animator>();
                    a.cullingMode = AnimatorCullingMode.AlwaysAnimate; a.Rebind(); a.Play("Idle", 0, 0f); a.Update(0f);
                    UnitGearIcons.Bake(soldier);
                    Stand(soldier, 1.7f);
                    Stand(Posed(RaggedWorker, 1, 0, 0, "Idle", 0f, FactionColors.ColorPool[0]), 1.7f);
                    Stand(Posed(Worker, 1, 0, 0, "Idle", 0f, FactionColors.ColorPool[0]), 1.7f);
                    Stand(Posed(RunaiWorker, 1, 0, 0, "Idle", 0f, FactionColors.ColorPool[0]), 1.9f);
                    Stand(Posed(Litharch, 1, 0, 0, "Idle", 0f, FactionColors.ColorPool[0]), 2.6f);
                    Stand(Posed(Outrider, 1, 0, 0, "Idle", 0f, FactionColors.ColorPool[0]), 2.8f);
                    Stand(Posed(Cataphract, 1, 0, 0, "Idle", 0f, FactionColors.ColorPool[0]), 0f);
                    LegionaryShot.Shoot(new Bounds(new Vector3(x * 0.5f, 1.6f, 0f), new Vector3(-x + 3f, 3.4f, 2f)), 180f, 14f, 1900, 640, Temp + "size.png", true);
                }
                finally { Object.DestroyImmediate(stage); }
                log.AppendLine("done");
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Write("check.txt", log);
        }

        /// <summary>A sculpted man from near: all of him from the front and from behind, and his face. What the bumps of
        /// his sheets do to the light shows here and nowhere smaller.</summary>
        static void Close(Look l)
        {
            var go = Posed(l, 1, 0, 0, "Idle", 0f, FactionColors.ColorPool[0]);
            try
            {
                var all = new Bounds(new Vector3(0f, 0.95f, 0.05f) * l.scale, new Vector3(1.5f, 1.95f, 1.5f) * l.scale);
                LegionaryShot.Shoot(all, 200f, 8f, 900, 1100, Temp + l.id + "_close.png");
                LegionaryShot.Shoot(all, 20f, 8f, 900, 1100, Temp + l.id + "_behind.png");
                LegionaryShot.Shoot(new Bounds(new Vector3(0f, 1.62f, 0.06f) * l.scale, Vector3.one * 0.44f * l.scale), 196f, 4f, 900, 900, Temp + l.id + "_face.png");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static void Row(Look l, List<(int level, int lance, int barding, string state, float t)> poses, Color player, string file)
        {
            float step = l.rides ? 4.2f : 2.6f, high = l.rides ? 4.4f : 2.7f;
            var stage = new GameObject("RiderStage") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                for (int i = 0; i < poses.Count; i++)
                {
                    var p = poses[i];
                    var go = Posed(l, p.level, p.lance, p.barding, p.state, p.t, player);
                    go.transform.SetParent(stage.transform, true);
                    go.transform.SetPositionAndRotation(new Vector3(-i * step, 0f, 0f), Quaternion.Euler(0f, l.rides ? 40f : 24f, 0f));
                }
                float wide = poses.Count * step;
                LegionaryShot.Shoot(new Bounds(new Vector3(-(wide - step) * 0.5f, high * 0.47f, 0f), new Vector3(wide, high, 2f)), 180f, 14f, Mathf.Min(4000, poses.Count * 300), l.rides ? 360 : 330, Temp + l.id + "_" + file + ".png", true);
            }
            finally { Object.DestroyImmediate(stage); }
        }

        /// <summary>Does the animator do what UnitAnimationSync asks of it?</summary>
        static void CheckMovement(Look l, StringBuilder log)
        {
            log.AppendLine("── " + l.id + " movement");
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(l.Prefab));
            go.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                var a = go.GetComponentInChildren<Animator>();
                a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                a.Rebind();
                var states = new[] { "Idle", "Move", "Attack", "Strike", "Charge", "Heal", "Build", "Death" };
                void Step(string what, float seconds)
                {
                    for (float t = 0f; t < seconds - 1e-4f; t += 1f / 60f) a.Update(1f / 60f);
                    var i = a.GetCurrentAnimatorStateInfo(0);
                    log.AppendLine($"{what,-26} {states.FirstOrDefault(n => i.IsName(n)) ?? "?"} {i.normalizedTime * i.length:0.00} s{(a.IsInTransition(0) ? " blending" : "")}");
                }
                bool Has(string p) => a.parameters.Any(x => x.name == p);
                Step("standing", 1f);
                a.SetBool("IsMoving", true); Step("0.1 s after setting off", 0.1f); Step("running", 1f);
                if (Has("IsCharging")) { a.SetBool("IsCharging", true); Step("charging", 1f); a.SetBool("IsCharging", false); Step("no longer", 0.6f); }
                a.SetBool("IsMoving", false); Step("standing", 1f);
                foreach (var p in new[] { "IsHealing", "IsBuilding", "IsMining" })
                    if (Has(p)) { a.SetBool(p, true); Step(p, 1.5f); a.SetBool(p, false); Step("done", 0.6f); }
                a.SetBool("IsAttacking", true); Step("striking", 0.4f); Step("still striking", 0.6f);
                a.SetBool("IsAttacking", false); Step("after the strike", 0.5f);
                if (l.Shoots)
                {
                    a.CrossFadeInFixedTime("Attack", 0.08f, 0, 0f); Step("0.5 s into a shot", 0.5f); Step("after the shot", 1.4f);
                    a.CrossFadeInFixedTime("Attack", 0.08f, 0, 0f); Step("0.5 s into a shot", 0.5f);
                    a.SetBool("IsMoving", true); Step("called away", 0.3f); a.SetBool("IsMoving", false); Step("standing", 1f);
                }
                a.SetTrigger("IsDead"); Step("0.3 s into dying", 0.3f); Step("dead", 2f);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
