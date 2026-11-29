// SiegeKit.cs
// The siege engines from Synty pieces, with a look per Siege Yard level and per
// upgrade (developer, 2026-11-26: "siege units need visuals to match their
// levels/upgrades"; "recreate all from synty pieces").
//
//   Engine    the Fantasy Kingdom model, unpacked so its parts can carry gear
//             (Catapult, Trebuchet, Rammer, mounted Ballista)
//   Level     Siege Yard 1 / 2 / 3: bare timber; a player-colour banner and
//             iron caps; two banners and gilt caps (UnitAgeKit.bodies)
//   Shot      Stone / Iron / Veilstone Shot: the payload in the bucket - a
//             rough rock, dressed stone, an iron ball, glowing veilstone
//             (UnitAgeKit.weapons; the payload hides when the arm fires, as
//             the bolt does - CatapultVisual.BoltChildName)
//   Plating   Iron / Veilstone / Reinforced Plating: plank armour on the
//             frame, iron, then studded with veilstone, then spiked and gilt
//             (UnitAgeKit.quivers)
//   One tech  Siege Screens (the Ram's mantlet), Torsion Arms (iron bands on
//             the Catapult's arm), Counterweight Tuning (ingots on the
//             Trebuchet's weight) (UnitAgeKit.techGear)
//   Ram head  the log bare, then iron-capped with Iron-Shod Ram (weapons)
//
//   Waning Border > Art > Units > Author Siege Engines
//   Waning Border > Art > Units > Render Siege Engines   (Temp/siege/)
//
// Placement can be tuned without recompiling: Temp/siege/tune.txt,
// "<name> x y z" for the Vector3 fields read in ReadTune.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Rendering;
using Object = UnityEngine.Object;

namespace TheWaningBorder.EditorTools
{
    public static class SiegeKit
    {
        const string SE = "Assets/Synty/PolygonFantasyKingdom/Prefabs/SiegeEngines/";
        const string KP = "Assets/Synty/PolygonFantasyKingdom/Prefabs/";
        const string Yard = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/SiegeYard/Units/";
        const string BallistaDir = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/BallistaEmplacement/Units/EmplacedBallista/";
        const string MatDir = Yard + "Materials/";
        const string YardLadder = "Alanthor_SiegeYard";
        static readonly string[] ShotTechs = { "StoneShotEngines", "IronShotEngines", "VeilstoneShot" };
        static readonly string[] PlatingTechs = { "IronPlating", "VeilstonePlating", "ReinforcedPlating" };

        static string Find(string name)
        {
            var guid = AssetDatabase.FindAssets(name + " t:Prefab").FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
            if (guid == null) throw new Exception("[SiegeKit] no prefab " + name);
            return AssetDatabase.GUIDToAssetPath(guid);
        }

        // ── Tunables (engine space, before the engine's scale) ─────────────

        static Vector3 CatapultBucket = new Vector3(0f, -1.55f, -3.45f);
        static Vector3 TrebuchetPouch = new Vector3(-0.13f, -3.6f, 0f);
        static Vector3 RamPivot = new Vector3(-0.07f, 3.0f, 0f);
        static Vector3 RamHead = new Vector3(0f, 0f, 3.25f);

        static void ReadTune()
        {
            const string f = "Temp/siege/tune.txt";
            if (!File.Exists(f)) return;
            foreach (var raw in File.ReadAllLines(f))
            {
                var q = raw.Trim().Split(' ');
                if (q.Length < 4) continue;
                float F(int i) => float.Parse(q[i], System.Globalization.CultureInfo.InvariantCulture);
                var v = new Vector3(F(1), F(2), F(3));
                switch (q[0])
                {
                    case "bucket": CatapultBucket = v; break;
                    case "pouch": TrebuchetPouch = v; break;
                    case "rampivot": RamPivot = v; break;
                    case "ramhead": RamHead = v; break;
                }
            }
        }

        // ── Materials ─────────────────────────────────────────────────────

        static Material _iron, _gilt, _veil, _stone;

        static Material Mat(string name, Color baseColor, float metallic, float smooth, Color emission)
        {
            Directory.CreateDirectory(MatDir);
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else m.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Materials()
        {
            _iron = Mat("Siege_Iron", new Color(0.36f, 0.38f, 0.42f), 0.75f, 0.45f, Color.clear);
            // The gold shines as on the buildings and the infantry (Art_Direction.md).
            _gilt = Mat("Siege_Gilt", new Color(0.98f, 0.74f, 0.33f), 0.9f, 0.6f, new Color(0.98f, 0.74f, 0.33f) * 0.6f);
            // Veilstone is cyan and glows (Art_Direction.md: cyan = veilstone).
            _veil = Mat("Siege_Veilstone", new Color(0.2f, 0.62f, 0.72f), 0.1f, 0.8f, new Color(0.37f, 0.85f, 0.91f) * 0.9f);
            _stone = Mat("Siege_DressedStone", new Color(0.72f, 0.69f, 0.63f), 0f, 0.2f, Color.clear);
            _bannerMats.Clear();
            int n = 0;
            foreach (var r in AssetDatabase.LoadAssetAtPath<GameObject>(Find("J_SM_Prop_Banner_03")).GetComponentsInChildren<Renderer>(true))
                foreach (var src in r.sharedMaterials)
                    if (src != null && !_bannerMats.ContainsKey(src)) _bannerMats[src] = BannerMaterial(src, n++);
        }

        static readonly Dictionary<Material, Material> _bannerMats = new();
        static readonly string[] AtlasProps = { "_Albedo_Map", "_BaseMap", "_MainTex", "_Leaf_Texture", "_Trunk_Texture" };

        /// <summary>A banner material as plain URP Lit, its atlas's navy cloth
        /// re-inked a saturated red that UnitPlayerColor turns to the player's
        /// colour (the pack's banner draws through a wind shader whose atlas
        /// property UnitPlayerColor does not read, so the cloth no longer waves).</summary>
        static Material BannerMaterial(Material src, int index)
        {
            string prop = AtlasProps.First(p => src.HasProperty(p) && src.GetTexture(p) != null);
            var tex = src.GetTexture(prop);
            var (px, w, h) = KitPart.Pixels(tex);
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                if (c.b > c.r + 20 && c.b >= c.g && c.b < 140)
                {
                    float v = Mathf.Max(c.b, Mathf.Max(c.r, c.g)) / 255f;
                    float k = Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(0.05f, 0.5f, v));
                    px[i] = new Color32((byte)(205 * k), (byte)(26 * k), (byte)(26 * k), 255);
                }
            }
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            outTex.SetPixels32(px);
            string pngPath = MatDir + "Siege_Banner_" + index + ".png";
            File.WriteAllBytes(pngPath, outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);
            AssetDatabase.ImportAsset(pngPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            imp.sRGBTexture = true; imp.isReadable = true; imp.mipmapEnabled = true;
            imp.SaveAndReimport();
            string matPath = MatDir + "Siege_Banner_" + index + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, matPath);
            }
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(pngPath));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.15f);
            // The cloth's fringe is cut out of the atlas.
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>The banner, its materials swapped for the player-colour copies.</summary>
        static GameObject Banner(Transform parent, Vector3 at, float scale)
        {
            var go = Piece("J_SM_Prop_Banner_03", parent, at, new Vector3(0f, 90f, 0f), scale);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = r.sharedMaterials.Select(m => m != null && _bannerMats.TryGetValue(m, out var c) ? c : m).ToArray();
            return go;
        }

        // ── Building blocks ───────────────────────────────────────────────

        static GameObject Group(string name, Transform parent)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            return g;
        }

        /// <summary>A Synty piece, nested (editable), placed in its parent's space.</summary>
        static GameObject Piece(string prefabName, Transform parent, Vector3 at, Vector3 euler, float scale, Material mat = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Find(prefabName)));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = Vector3.one * scale;
            if (mat != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return go;
        }

        /// <summary>The engine model, unpacked so parts can be re-parented and carry gear.</summary>
        static GameObject Engine(string prefabName, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SE + prefabName + ".prefab"));
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.SetParent(parent, false);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return go;
        }

        static Transform Deep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root) { var f = Deep(c, name); if (f != null) return f; }
            return null;
        }

        /// <summary>Level gear: [L1, L2, L3]. L1 is bare timber; L2 a banner in
        /// the player's colour with an iron finial; L3 two, with gilt finials.</summary>
        static GameObject[] Levels(Transform model, Vector3[] banners, float bannerScale)
        {
            var levels = new GameObject[3];
            for (int l = 0; l < 3; l++)
            {
                var g = Group("Level_" + (l + 1), model);
                if (l >= 1)
                    for (int b = 0; b < Mathf.Min(l, banners.Length); b++)
                    {
                        Banner(g.transform, banners[b], bannerScale);
                        Piece("J_SM_Prop_Metal_Block_01", g.transform, banners[b] + Vector3.up * 5.2f * bannerScale, Vector3.zero, 2.2f * bannerScale, l == 1 ? _iron : _gilt);
                    }
                g.SetActive(l == 0);
                levels[l] = g;
            }
            return levels;
        }

        /// <summary>Plating: [none, iron, veilstone-studded, reinforced]. Iron
        /// plank panels (a plank wall, 2.3 x 1.1 m, in iron) on the frame: each
        /// panel is a centre and a yaw (90 = along the engine's length).</summary>
        static GameObject[] Plating(Transform model, (Vector3 at, float yaw)[] panels, float scale)
        {
            var tiers = new GameObject[4];
            for (int t = 1; t <= 3; t++)
            {
                var g = Group("Plating_" + t, model);
                foreach (var (s, yaw) in panels)
                {
                    var rot = Quaternion.Euler(0f, yaw, 0f);
                    var face = rot * Vector3.forward;
                    var flat = new Vector3(s.x, 0f, s.z);
                    var outward = flat.sqrMagnitude > 0.0001f && Vector3.Dot(face, flat) < 0f ? -face : face;
                    var along = rot * Vector3.right;
                    Piece("K_SM_Prop_Plank_Wall_01", g.transform, s, new Vector3(0f, yaw, 0f), scale, _iron);
                    if (t >= 2)
                        for (int k = -1; k <= 1; k++)
                            Piece("K_SM_Item_Crystal_02", g.transform, s + outward * 0.05f + along * (k * 0.6f * scale),
                                Quaternion.LookRotation(Vector3.up, outward).eulerAngles, 1.3f * scale, _veil);
                    if (t == 3)
                        for (int k = -1; k <= 1; k += 2)
                            Piece("J_SM_Wep_Spikes_01", g.transform, s + outward * 0.04f + Vector3.up * (0.3f * k * scale),
                                Quaternion.LookRotation(along, outward).eulerAngles, 3f * scale, _gilt);
                }
                g.SetActive(false);
                tiers[t] = g;
            }
            return tiers;
        }

        /// <summary>The bucket's payload: [rough rock, dressed stone, iron ball, veilstone].</summary>
        static GameObject[] Payloads(Transform payload, float scale)
        {
            var tiers = new GameObject[4];
            tiers[0] = Piece("K_SM_Wep_Rock_01", payload, Vector3.zero, Vector3.zero, 0.75f * scale);
            tiers[1] = Piece("K_SM_Wep_Rock_01", payload, Vector3.zero, new Vector3(0f, 40f, 0f), 1f * scale, _stone);
            tiers[2] = Piece("K_SM_Wep_Rock_01", payload, Vector3.zero, new Vector3(20f, 0f, 30f), 0.9f * scale, _iron);
            var veil = Group("Shot_Veilstone", payload);
            for (int i = 0; i < 5; i++)
                Piece("K_SM_Item_Crystal_02", veil.transform, new Vector3((i % 3 - 1) * 0.12f, 0f, (i / 3 - 0.5f) * 0.14f) * scale,
                    new Vector3(0f, i * 72f, (i % 2 == 0 ? 12f : -14f)), 2.2f * scale, _veil);
            tiers[3] = veil;
            for (int i = 1; i < 4; i++) tiers[i].SetActive(false);
            return tiers;
        }

        static UnitAgeKit Kit(GameObject root)
        {
            var kit = root.AddComponent<UnitAgeKit>();
            root.AddComponent<UnitPlayerColor>();
            return kit;
        }

        static CatapultVisual Driver(GameObject root, string arm, string bolt, float released, float muzzleHeight, float muzzleForward)
        {
            var v = root.AddComponent<CatapultVisual>();
            v.ArmChildName = arm ?? "";
            v.BoltChildName = bolt ?? "";
            v.ReleasedAngle = released;
            v.SnapSeconds = 0.12f;
            v.HoldSeconds = 0.6f;
            v.RewindSeconds = 2.2f;
            v.TemplateElevation = 30f;
            v.MuzzleHeight = muzzleHeight;
            v.MuzzleForward = muzzleForward;
            return v;
        }

        // ── The four engines ──────────────────────────────────────────────

        static GameObject Catapult()
        {
            var root = new GameObject("AlanthorCatapult");
            var model = Group("Model", root.transform);
            var engine = Engine("K_SM_Wep_Catapult_01", model.transform);
            var arm = Deep(engine.transform, "SM_Wep_Catapult_Arm_01");
            var kit = Kit(root);
            kit.levelLadderId = YardLadder;
            kit.bodies = Levels(model.transform,
                new[] { new Vector3(-1.05f, 0.9f, -1.7f), new Vector3(1.05f, 0.9f, -1.7f) }, 0.42f);
            var payload = Group("Payload", arm);
            payload.transform.localPosition = CatapultBucket;
            kit.weapons = Payloads(payload.transform, 1f);
            kit.weaponTechs = ShotTechs;
            kit.quivers = Plating(model.transform, new[] { (new Vector3(-1.0f, 0.95f, 0f), 90f), (new Vector3(1.0f, 0.95f, 0f), 90f) }, 1.1f);
            kit.quiverTechs = PlatingTechs;
            // Torsion Arms: iron bands where the arm meets its axle.
            var bands = Group("TorsionArms", arm);
            for (int s = -1; s <= 1; s += 2)
                Piece("J_SM_Prop_Metal_Block_01", bands.transform, new Vector3(0.3f * s, -0.1f, -0.2f), new Vector3(0f, 0f, 90f), 2.4f, _iron);
            bands.SetActive(false);
            kit.techGear = bands;
            kit.techGearTech = "TorsionArms";
            Driver(root, "SM_Wep_Catapult_Arm_01", "Payload", 75f, 2.4f, 1.2f);
            return root;
        }

        static GameObject Trebuchet()
        {
            var root = new GameObject("Trebuchet");
            var model = Group("Model", root.transform);
            model.transform.localScale = Vector3.one * 0.7f;
            var engine = Engine("K_SM_Wep_Trebuchet_01", model.transform);
            var bucket = Deep(engine.transform, "SM_Wep_Trebuchet_Bucket_01");
            var weight = Deep(engine.transform, "SM_Wep_Trebuchet_Weight_01");
            var kit = Kit(root);
            kit.levelLadderId = YardLadder;
            kit.bodies = Levels(model.transform,
                new[] { new Vector3(-2.0f, 0.3f, 1.6f), new Vector3(2.0f, 0.3f, 1.6f) }, 0.6f);
            var payload = Group("Payload", bucket);
            payload.transform.localPosition = TrebuchetPouch;
            kit.weapons = Payloads(payload.transform, 1.3f);
            kit.weaponTechs = ShotTechs;
            kit.quivers = Plating(model.transform, new[] { (new Vector3(-1.6f, 1.2f, -0.4f), 90f), (new Vector3(1.6f, 1.2f, -0.4f), 90f) }, 1.4f);
            kit.quiverTechs = PlatingTechs;
            // Counterweight Tuning: iron ingots stacked on the weight box.
            var ingots = Group("CounterweightTuning", weight);
            for (int i = 0; i < 6; i++)
                Piece("K_SM_Item_Ingot_Iron_01", ingots.transform, new Vector3((i % 3 - 1) * 0.3f, -0.05f + (i / 3) * 0.16f, 0f), new Vector3(0f, 90f, 0f), 2.6f, _iron);
            ingots.SetActive(false);
            kit.techGear = ingots;
            kit.techGearTech = "CounterweightTuning";
            Driver(root, "SM_Wep_Trebuchet_Arm_01", "Payload", 70f, 3.2f, 0.8f);
            return root;
        }

        static GameObject Ram()
        {
            var root = new GameObject("BatteringRam");
            var model = Group("Model", root.transform);
            model.transform.localScale = Vector3.one * 0.62f;
            var engine = Engine("K_SM_Wep_Rammer_01", model.transform);
            var log = Deep(engine.transform, "SM_Wep_Rammer_Log_01");
            // The log hangs from a pivot under the roof, so it swings like a
            // pendulum (BatteringRamAnimator drives "Ram_Pivot").
            var pivot = Group("Ram_Pivot", engine.transform);
            pivot.transform.localPosition = RamPivot;
            log.SetParent(pivot.transform, true);
            var kit = Kit(root);
            kit.levelLadderId = YardLadder;
            kit.bodies = Levels(model.transform,
                new[] { new Vector3(-1.9f, 1.0f, -2.5f), new Vector3(1.9f, 1.0f, -2.5f) }, 0.5f);
            // The head: the bare log, then iron-shod.
            var cap = Piece("K_SM_Wep_Rammer_Alt_Cap_01", log, RamHead, Vector3.zero, 0.85f, _iron);
            cap.SetActive(false);
            kit.weapons = new GameObject[] { null, cap };
            kit.weaponTechs = new[] { "IronShodRam" };
            kit.quivers = Plating(model.transform, new[] { (new Vector3(-2.1f, 1.5f, 0.9f), 90f), (new Vector3(2.1f, 1.5f, 0.9f), 90f), (new Vector3(-2.1f, 1.5f, -1.2f), 90f), (new Vector3(2.1f, 1.5f, -1.2f), 90f) }, 0.95f);
            kit.quiverTechs = PlatingTechs;
            // Siege Screens: a plank mantlet across the front.
            var screen = Group("SiegeScreens", model.transform);
            // Low enough that the iron-shod head still shows above it.
            Piece("K_SM_Prop_Plank_Wall_01", screen.transform, new Vector3(0f, 0.75f, 3.4f), new Vector3(-8f, 0f, 0f), 1.4f);
            screen.SetActive(false);
            kit.techGear = screen;
            kit.techGearTech = "SiegeScreens";
            var anim = root.AddComponent<BatteringRamAnimator>();
            anim.WheelPrefix = "SM_Wep_Rammer_Wheel";
            anim.WheelAxis = Vector3.right;
            anim.WheelRadius = 0.48f * 0.62f;
            return root;
        }

        static GameObject Ballista()
        {
            var root = new GameObject("Ballista");
            var model = Group("Model", root.transform);
            model.transform.localScale = Vector3.one * 0.85f;
            Engine("K_SM_Wep_Ballista_Mounted_01", model.transform);
            var kit = Kit(root);
            // A wall engine: no Siege Yard level, only the plating it shares.
            kit.quivers = Plating(model.transform, new[] { (new Vector3(0f, 0.75f, 1.0f), 0f) }, 0.8f);
            kit.quiverTechs = PlatingTechs;
            Driver(root, null, "SM_Wep_Ballista_Mounted_Bolt_01", 0f, 1.4f, 1.2f);
            return root;
        }

        static void Save(GameObject go, string prefabPath, string soPath)
        {
            try
            {
                var saved = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                if (soPath == null) return;
                var so = AssetDatabase.LoadMainAssetAtPath(soPath);
                var ser = new SerializedObject(so);
                ser.FindProperty("prefab").objectReferenceValue = saved;
                ser.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(so);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [MenuItem("Waning Border/Art/Units/Author Siege Engines")]
        public static void Author()
        {
            ReadTune();
            Materials();
            Save(Catapult(), Yard + "Catapult/AlanthorCatapult.prefab", Yard + "Catapult/Catapult.asset");
            Save(Trebuchet(), Yard + "Trebuchet/Trebuchet.prefab", Yard + "Trebuchet/Trebuchet.asset");
            Save(Ram(), Yard + "BatteringRam/BatteringRam.prefab", Yard + "BatteringRam/BatteringRam.asset");
            Save(Ballista(), BallistaDir + "Ballista.prefab", BallistaDir + "EmplacedBallista.asset");
            AssetDatabase.SaveAssets();
        }

        // ── Pictures ──────────────────────────────────────────────────────

        /// <summary>Each engine at (level, shot, plating, tech): bare, then
        /// every step up (Temp/siege/&lt;engine&gt;.png).</summary>
        [MenuItem("Waning Border/Art/Units/Render Siege Engines")]
        public static void Render()
        {
            Directory.CreateDirectory("Temp/siege");
            var states = new[] { (1, 0, 0, 0), (2, 1, 1, 0), (2, 2, 2, 1), (3, 3, 3, 1) };
            foreach (var (name, path) in new[]
            {
                ("catapult", Yard + "Catapult/AlanthorCatapult.prefab"),
                ("trebuchet", Yard + "Trebuchet/Trebuchet.prefab"),
                ("ram", Yard + "BatteringRam/BatteringRam.prefab"),
                ("ballista", BallistaDir + "Ballista.prefab"),
            })
            {
                var list = new List<Func<GameObject>>();
                foreach (var s in states)
                    list.Add(() =>
                    {
                        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
                        var kit = go.GetComponent<UnitAgeKit>();
                        kit.Apply(true, s.Item1, s.Item2, s.Item4, instant: true, quiver: s.Item3);
                        var pc = go.GetComponent<UnitPlayerColor>();
                        if (pc != null) pc.Apply(new Color(0.15f, 0.35f, 0.95f));
                        return go;
                    });
                InfantryKit.RowShot("Temp/siege/" + name + ".png", list.ToArray());
            }
        }
    }
}
