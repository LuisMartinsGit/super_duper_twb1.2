// AlanthorSiegeAuthor.cs
// Builds the engines of the Siege Yard, the Battering Ram, the Catapult and the Cannon
// (docs/Design/Art_Direction.md § 6.10), from the files in their Art/ folders, inside the
// prefabs the unit SOs already point at. The files are tools/blender/siege_engines'. They
// took the place of the Synty engines SiegeKit used to write.
//
//   Waning Border > Art > Units > Author Alanthor Siege Engines         after a new export
//   Waning Border > Art > Units > Render Alanthor Siege Engine Icons    Resources/UI/Icons/Units
//   Waning Border > Art > Units > Check Alanthor Siege Engines          Temp/siege: pictures of every level
//
// An engine wears two sheets: Paint (stone, wood, gold) and Enamel (its plates, dyed in the
// player's colour as a soldier's coat is); what glows in it is TWB/Units/Aether, one material
// for all three. Which of its parts are there follows the yard's level and its techs
// (UnitAgeKit); what moves on it, and how its light behaves, is AetherEngine's.
//
// The Cannon's files and prefab are in Trebuchet/ and its id is Alanthor_Trebuchet: it took that
// engine's place (decision 138), and what already points at it goes on doing so.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Rendering;
using Object = UnityEngine.Object;
using S = TheWaningBorder.EditorTools.ScoutModelAuthor;

namespace TheWaningBorder.EditorTools
{
    public static class AlanthorSiegeAuthor
    {
        const string Yard = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/SiegeYard/Units/";
        const string UndoGrade = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Art/Soldiers/SoldierGradeUndo.png";
        const string UnitIcons = "Assets/Resources/UI/Icons/Units/", Temp = "Temp/siege/";
        const string Ladder = "Alanthor_SiegeYard";
        const int PaintSize = 2048, EnamelSize = 1024, Top = 3;

        static readonly string[] ShotTechs = { "StoneShotEngines", "IronShotEngines", "VeilstoneShot" };
        static readonly string[] PlateTechs = { "IronPlating", "VeilstonePlating", "ReinforcedPlating" };

        sealed class Engine
        {
            public string name, folder, prefab, id, mover;
            public AetherEngine.Works works;
            public int first;                                               // the yard's level it is first built at
            public (string part, float radius)[] wheels;
            public (string part, Vector3 turns, float bobs)[] floats;
            public string[] levels, weapons, weaponTechs;
            public string gear, gearTech, heart, payload;
            public Vector3 muzzle;
            public string Art => Yard + folder + "/Art/";
            public string Prefab => Yard + folder + "/" + prefab + ".prefab";
        }

        static readonly Engine Ram = new Engine
        {
            name = "Ram", folder = "BatteringRam", prefab = "BatteringRam", id = "Alanthor_BatteringRam", works = AetherEngine.Works.Ram, first = 1,
            wheels = new[] { ("Wheel_FR", 0.46f), ("Wheel_FL", 0.46f), ("Wheel_BR", 0.46f), ("Wheel_BL", 0.46f) },
            floats = Array.Empty<(string, Vector3, float)>(),
            mover = "Beam", muzzle = new Vector3(0f, 0f, 2.4f),
            levels = new[] { null, "Level_2", "Level_3" }, weapons = new[] { "Head_0", "Head_1" }, weaponTechs = new[] { "IronShodRam" },
            gear = "Screens", gearTech = "SiegeScreens",
        };

        static readonly Engine Catapult = new Engine
        {
            name = "Catapult", folder = "Catapult", prefab = "AlanthorCatapult", id = "Alanthor_Catapult", works = AetherEngine.Works.Catapult, first = 2,
            wheels = new[] { ("Wheel_FR", 0.44f), ("Wheel_FL", 0.44f), ("Wheel_BR", 0.44f), ("Wheel_BL", 0.44f) },
            floats = new[] { ("Halo", new Vector3(0f, 34f, 0f), 0f), ("Torsion", new Vector3(26f, 0f, 0f), 0f) },
            mover = "Arm", payload = "Shot_",
            levels = new[] { null, "Level_2", "Level_3" }, weapons = new[] { "Shot_0", "Shot_1", "Shot_2", "Shot_3" }, weaponTechs = ShotTechs,
            gear = "Torsion", gearTech = "TorsionArms",
        };

        static readonly Engine Cannon = new Engine
        {
            name = "Cannon", folder = "Trebuchet", prefab = "Trebuchet", id = "Alanthor_Trebuchet", works = AetherEngine.Works.Cannon, first = 3,
            wheels = new[] { ("Wheel_R", 0.74f), ("Wheel_L", 0.74f) },
            floats = new[]
            {
                ("Heart", new Vector3(0f, 40f, 0f), 0.025f), ("Orbit", new Vector3(18f, -55f, 9f), 0f),
                ("Ring_A", new Vector3(0f, 0f, 28f), 0f), ("Ring_B", new Vector3(0f, 0f, -44f), 0f),
            },
            mover = "Barrel", muzzle = new Vector3(0f, 0f, 1.9f), heart = "Heart",
            levels = null, weapons = new[] { "Shot_0", "Shot_1", "Shot_2", "Shot_3" }, weaponTechs = ShotTechs,
            gear = "Ring_B", gearTech = "CounterweightTuning",
        };

        static readonly Engine[] All = { Ram, Catapult, Cannon };

        [MenuItem("Waning Border/Art/Units/Author Alanthor Siege Engines")]
        public static void Author()
        {
            var log = new StringBuilder();
            try
            {
                foreach (var e in All) Import(e, log);
                foreach (var e in All) Build(e, log);
                AssetDatabase.SaveAssets();
                log.AppendLine("done");
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Write("author.txt", log);
        }

        static void Write(string file, StringBuilder log)
        {
            Directory.CreateDirectory(Temp);
            File.WriteAllText(Temp + file, log.ToString());
            Debug.Log("[AlanthorSiegeAuthor]\n" + log);
        }

        // ── one engine ────────────────────────────────────────────────────

        static void Build(Engine e, StringBuilder log)
        {
            log.AppendLine("── " + e.name);
            string sheet = e.Art + e.name;
            var paint = Painted(sheet, true);
            var enamel = Painted(sheet + "Enamel", false);
            var dye = Dye(sheet + "Enamel");
            var aether = S.Save(S.Mat(Yard + "Materials/Siege_Aether.mat", "TWB/Units/Aether"));

            // The root object of the prefab stays: the unit's SO points at it.
            var root = PrefabUtility.LoadPrefabContents(e.Prefab);
            try
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                foreach (var old in root.GetComponents<MonoBehaviour>())
                    if (old != null && !(old is UnitAgeKit) && !(old is UnitPlayerColor) && !(old is AetherEngine)) { log.AppendLine("took off " + old.GetType().Name); Object.DestroyImmediate(old); }
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                root.transform.localScale = Vector3.one;

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(sheet + ".fbx");
                var body = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
                body.name = "Engine";
                PrefabUtility.UnpackPrefabInstance(body, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.identity;
                var parts = body.GetComponentsInChildren<Transform>(true);
                Transform Part(string n) => parts.FirstOrDefault(t => t.name == n) ?? throw new InvalidOperationException(e.name + " has no " + n + "; it has " + string.Join(", ", parts.Select(t => t.name)));
                GameObject[] Set(IEnumerable<string> names) => names == null ? Array.Empty<GameObject>() : names.Select(n => n == null ? null : Part(n).gameObject).ToArray();

                // Its materials, by the names the model gives their places.
                foreach (var r in body.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var slots = Slots(sheet + ".fbx", r.name, mesh);
                    r.sharedMaterials = slots.Select(n => n.StartsWith("Enamel") ? enamel : n.StartsWith("Aether") ? aether : n.StartsWith("Paint") ? paint
                        : throw new InvalidOperationException(e.name + "/" + r.name + " has a place for " + n)).ToArray();
                    r.shadowCastingMode = ShadowCastingMode.On;
                    log.AppendLine($"{Way(r.transform, root.transform)}: at {r.transform.localPosition:F3}, turned {r.transform.localEulerAngles:F1}, {mesh.vertexCount} vertices, {string.Join(" + ", slots)}");
                }

                // What lies on the arm is taken away together.
                Transform payload = null;
                if (e.payload != null)
                {
                    var arm = Part(e.mover);
                    var shots = parts.Where(t => t.name.StartsWith(e.payload)).ToArray();
                    payload = new GameObject("Payload").transform;
                    payload.SetParent(arm, false);
                    payload.localPosition = arm.InverseTransformPoint(shots[0].position);
                    foreach (var t in shots) t.SetParent(payload, true);
                }

                var kit = S.Get<UnitAgeKit>(root);
                kit.firstAge = kit.firstAgeWeapons = kit.helmets = kit.shields = Array.Empty<GameObject>();
                kit.aged = new[] { body };
                kit.levelLadderId = e.levels != null ? Ladder : "";
                kit.bodies = Set(e.levels);
                kit.weapons = Set(e.weapons);
                kit.weaponTechs = e.weaponTechs;
                kit.quivers = Set(new[] { null, "Plate_1", "Plate_2", "Plate_3" });
                kit.quiverTechs = PlateTechs;
                kit.techGear = Part(e.gear).gameObject;
                kit.techGearTech = e.gearTech;
                foreach (var set in new[] { kit.bodies, kit.weapons, kit.quivers }) foreach (var o in set) if (o != null) o.SetActive(o == set[0]);
                kit.techGear.SetActive(false);

                var colour = S.Get<UnitPlayerColor>(root);
                colour.garmentMaterial = null;
                colour.garmentColors = Array.Empty<Color32>();
                colour.garmentTolerance = 0;
                colour.clothDye = null;
                colour.clothDyes = new[] { dye };

                var moves = S.Get<AetherEngine>(root);
                moves.works = e.works;
                moves.shootsBalls = e.works == AetherEngine.Works.Cannon;
                moves.wheels = e.wheels.Select(w => new AetherEngine.Wheel { part = Part(w.part), radius = w.radius }).ToArray();
                moves.floating = e.floats.Select(f => new AetherEngine.Floating { part = Part(f.part), turns = f.turns, bobs = f.bobs }).ToArray();
                moves.body = body.transform;
                moves.mover = Part(e.mover);
                moves.payload = payload;
                moves.heart = e.heart != null ? Part(e.heart) : null;
                moves.muzzle = e.muzzle;

                var saved = PrefabUtility.SaveAsPrefabAsset(root, e.Prefab);
                log.AppendLine($"saved {e.Prefab}, {body.GetComponentsInChildren<MeshFilter>(true).Sum(f => (int)f.sharedMesh.GetIndexCount(0) / 3)} triangles in the first places, box {LegionaryShot.BoundsOf(root)}");
                if (saved == null) throw new InvalidOperationException("not saved");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static string Way(Transform t, Transform root) => t.parent == null || t.parent == root ? t.name : Way(t.parent, root) + "/" + t.name;

        /// <summary>The names of a part's places for materials, in order, as Import has found them in the file.</summary>
        static string[] Slots(string model, string part, Mesh mesh)
        {
            if (!_slots.TryGetValue(model + "/" + part, out var names)) throw new InvalidOperationException(model + " was not asked for the places of " + part);
            if (names.Length != mesh.subMeshCount) throw new InvalidOperationException($"{part}: {mesh.subMeshCount} places in the mesh, {string.Join(", ", names)} in the file");
            return names;
        }
        static readonly Dictionary<string, string[]> _slots = new Dictionary<string, string[]>();

        // ── materials ─────────────────────────────────────────────────────

        // As the soldiers' (AlanthorSoldierAuthor, tools/blender/siege_engines/kit.py): the painted light is split so that
        // so much of it answers to the sun and the rest is there in the shade too.
        const float Lit = 0.75f, Floor = 0.45f, EmissionScale = 1.4f;

        static Material Painted(string sheet, bool masked)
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
            if (masked)
            {
                // Red: metal. Green: how open it lies. Alpha: how smooth it is.
                var mask = S.Tex(sheet + "_Mask.png");
                m.SetTexture("_MetallicGlossMap", mask);
                m.SetTexture("_OcclusionMap", mask);
                m.SetFloat("_OcclusionStrength", 0.7f);
                m.SetFloat("_Metallic", 1f);
                m.SetFloat("_Smoothness", 1f);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.EnableKeyword("_OCCLUSIONMAP");
            }
            else
            {
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Smoothness", 0.5f);
            }
            return S.Save(m);
        }

        static Material Dye(string sheet)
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

        static void Import(Engine e, StringBuilder log)
        {
            string sheet = e.Art + e.name;
            // The pictures first: Unity asks about a normal map that is not marked as one the moment a material wears it.
            Texture(sheet + "_Albedo.png", TextureImporterType.Default, true, false, PaintSize);
            Texture(sheet + "_Emission.png", TextureImporterType.Default, true, false, PaintSize);
            Texture(sheet + "_Normal.png", TextureImporterType.NormalMap, false, false, PaintSize);
            Texture(sheet + "_Mask.png", TextureImporterType.Default, false, true, PaintSize);
            Texture(sheet + "Enamel_Albedo.png", TextureImporterType.Default, true, false, EnamelSize);
            Texture(sheet + "Enamel_Emission.png", TextureImporterType.Default, true, false, EnamelSize);
            Texture(sheet + "Enamel_Normal.png", TextureImporterType.NormalMap, false, false, EnamelSize);
            Texture(sheet + "Enamel_Cloth.png", TextureImporterType.Default, false, true, EnamelSize);

            var m = AssetImporter.GetAtPath(sheet + ".fbx") as ModelImporter ?? throw new FileNotFoundException(sheet + ".fbx");
            m.globalScale = 1f; m.useFileScale = true; m.bakeAxisConversion = false;     // Blender has turned the meshes already (bake_space_transform)
            m.importCameras = m.importLights = m.importVisibility = m.importBlendShapes = m.importAnimation = false;
            m.animationType = ModelImporterAnimationType.None;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.CalculateMikk;
            m.isReadable = false;
            m.preserveHierarchy = true;
            // Once with the file's own materials, only for their names: they say which sheet each place of a mesh wears.
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            m.materialLocation = ModelImporterMaterialLocation.InPrefab;
            m.SaveAndReimport();
            foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(sheet + ".fbx").GetComponentsInChildren<MeshRenderer>(true))
                _slots[sheet + ".fbx/" + r.name] = r.sharedMaterials.Select(o => o != null ? o.name : "nothing").ToArray();
            m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.SaveAndReimport();
        }

        static void Texture(string path, TextureImporterType type, bool colour, bool alpha, int size)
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
        }

        // ── pictures ──────────────────────────────────────────────────────

        // What is the player's colour in a match is drawn neutral on a button, as on every other unit's.
        static readonly Color Neutral = new Color(0.78f, 0.74f, 0.66f);

        static GameObject Posed(Engine e, int level, int shot, bool gear, int plates, Color player)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(e.Prefab));
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.position = Vector3.zero;
            go.GetComponent<UnitAgeKit>().Apply(true, level, shot, 0, gear, plates);
            go.GetComponent<UnitPlayerColor>().Apply(player);
            var full = new MaterialPropertyBlock();
            full.SetVector("_Charge", new Vector4(0.9f, 0f, 0.2f, 0f));
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                var worn = r.sharedMaterials;
                for (int i = 0; i < worn.Length; i++) if (worn[i] != null && worn[i].HasProperty("_Charge")) r.SetPropertyBlock(full, i);
            }
            return go;
        }

        [MenuItem("Waning Border/Art/Units/Render Alanthor Siege Engine Icons")]
        public static void RenderIcons()
        {
            bool warm = false;
            foreach (var e in All)
                for (int l = e.first; l <= Top; l++)
                {
                    // An upgrade of each kind for every level of the yard, as they come.
                    var go = Posed(e, l, Mathf.Min(l, e.weaponTechs.Length), l == Top, l, Neutral);
                    foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                    {
                        // Its textures are made for the match's bright sun and grading; a button has neither.
                        var worn = r.sharedMaterials;
                        for (int i = 0; i < worn.Length; i++)
                        {
                            if (worn[i] == null || !worn[i].HasProperty("_BumpMap")) continue;
                            worn[i] = new Material(worn[i]) { hideFlags = HideFlags.HideAndDontSave };
                            worn[i].SetColor("_BaseColor", worn[i].GetColor("_BaseColor") * 1.1f);
                            worn[i].SetColor("_EmissionColor", worn[i].GetColor("_EmissionColor") * 1.3f);
                        }
                        r.sharedMaterials = worn;
                    }
                    var b = Body(go);
                    if (!warm) LegionaryShot.Shoot(b, 215f, 18f, 64, 64, Temp + "warm.png", true, true);
                    warm = true;
                    LegionaryShot.Shoot(Square(b, 215f, 18f), 215f, 18f, 256, 256, UnitIcons + e.id + "_L" + l + ".png", true, true);
                    Object.DestroyImmediate(go);
                }
            AssetDatabase.Refresh();
            Debug.Log("[AlanthorSiegeAuthor] icons rendered");
        }

        /// <summary>The engine without its banners: they run out of the top of its picture, so that it fills the button.</summary>
        static Bounds Body(GameObject go)
        {
            var b = new Bounds();
            bool any = false;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name.StartsWith("Level_") || r.name == "Ring_B") continue;
                if (any) b.Encapsulate(r.bounds); else b = r.bounds;
                any = true;
            }
            return b;
        }

        /// <summary>The box a square picture from there has to hold.</summary>
        static Bounds Square(Bounds b, float yaw, float pitch)
        {
            var turn = Quaternion.Inverse(Quaternion.Euler(pitch, yaw, 0f));
            float wide = 0f, high = 0f;
            for (int i = 0; i < 8; i++)
            {
                var c = turn * Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1));
                wide = Mathf.Max(wide, Mathf.Abs(c.x));
                high = Mathf.Max(high, Mathf.Abs(c.y));
            }
            float half = Mathf.Max(wide, high) * 0.94f;
            return new Bounds(b.center, new Vector3(half * 0.02f, half * 2f / 1.1f, half * 0.02f));
        }

        [MenuItem("Waning Border/Art/Units/Check Alanthor Siege Engines")]
        public static void Check()
        {
            var log = new StringBuilder();
            SkillArtAuthor.Errors(Shader.Find("TWB/Units/Aether"), log);
            foreach (var e in All)
            {
                var row = new GameObject("row") { hideFlags = HideFlags.HideAndDontSave };
                float x = 0f;
                for (int l = 0; l <= Top; l++)
                {
                    var go = Posed(e, Mathf.Max(1, l), Mathf.Min(l, e.weaponTechs.Length), l == Top, l, new Color(0.16f, 0.42f, 0.95f));
                    go.transform.SetParent(row.transform, false);
                    go.transform.localPosition = new Vector3(-x, 0f, 0f);
                    go.transform.localRotation = Quaternion.Euler(0f, 30f, 0f);
                    x += 4.6f;
                    log.AppendLine($"{e.name} at {l}: {go.GetComponentsInChildren<MeshRenderer>().Length} parts shown, box {LegionaryShot.BoundsOf(go).size:F2}");
                }
                var b = LegionaryShot.BoundsOf(row);
                LegionaryShot.Shoot(b, 180f, 28f, 1900, 640, Temp + e.name + ".png", true);
                Object.DestroyImmediate(row);
            }
            Write("check.txt", log);
        }
    }
}
