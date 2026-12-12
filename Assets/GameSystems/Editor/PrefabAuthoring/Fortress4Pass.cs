// Arranges and dresses the hand-built Fortress 4 (2026-12-12), the treatment
// FortressOnePass gave Fortress 1-3 and GarrisonRangePass the Garrison:
//   - the 717 loose pieces sorted into numbered construction groups
//     (BuildingConstructionSequence reads "N [effect] - Name");
//   - the model centred on its plot and turned so its portico faces +Z (it
//     was authored facing +X, off the plot by half a plot), rigidly: nothing
//     inside the composition is scaled or re-posed relative to the rest;
//   - player colour: hanging cloth under the gold parapet band, two standing
//     banners flanking the front stair (Banner_Samurai_Player, rule 2);
//     paper lanterns in the colonnade's gaps;
//   - the six crystals: each wrapped in a holder with FortressCrystalVisual
//     (hover + spin about the vertical axis), a static HDR emissive blue
//     material, and a swirl of blue fire (two particle systems). Blue, never
//     the player colour.
// ONE-SHOT: a prefab that already has its Crystals group is skipped, so later
// hand edits are safe. Backup of the hand build: Build/fortress4-backup/.
//   Waning Border > Art > Fortress 4 > Arrange And Dress
//   Waning Border > Art > Fortress 4 > Render Shots      (TWB_OUT, default Temp/f4shots)

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools.PrefabAuthoring
{
    public static class Fortress4Pass
    {
        const string Dir = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/Fortress/";
        const string Path4 = Dir + "Fortress 4.prefab";
        const string CrystalArt = Dir + "Art/Crystal/";
        const string ConfigPath = Dir + "FortressCrystalVisual.asset";
        const string DoneGroup = "- Crystals";
        // Authored facing +X; the game's front is +Z (Alanthor_Building_Authoring.md).
        static readonly Quaternion Turn = Quaternion.Euler(0f, -90f, 0f);
        static readonly StringBuilder Log = new StringBuilder();
        static Dictionary<string, string> _props;

        static string OutDir
        {
            get
            {
                string o = System.Environment.GetEnvironmentVariable("TWB_OUT");
                return string.IsNullOrEmpty(o) ? "Temp/f4shots" : o;
            }
        }

        // ── The pass ──────────────────────────────────────────────────────

        [MenuItem("Waning Border/Art/Fortress 4/Arrange And Dress")]
        public static void Run()
        {
            Log.Clear(); _props = null;
            EnsureConfig();
            var mats = CrystalMaterials();
            var root = PrefabUtility.LoadPrefabContents(Path4);
            try
            {
                var t = root.transform;
                foreach (Transform c in t)
                    if (c.name.EndsWith(DoneGroup)) { Log.AppendLine("SKIP (already dressed) " + Path4); Flush(); return; }
                Vector3 scale = t.localScale;
                t.localScale = Vector3.one;
                t.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                int before = t.GetComponentsInChildren<Renderer>(false).Length;

                ResetGroups(t);
                Reframe(t);
                Arrange(t);
                Crystals(t, mats);
                Dress(t);
                Number(t);

                t.localScale = scale;
                Log.AppendLine($"renderers {before} -> {t.GetComponentsInChildren<Renderer>(false).Length}");
                foreach (Transform c in t) Log.AppendLine($"   {c.name} ({c.childCount})");
                PrefabUtility.SaveAsPrefabAsset(root, Path4);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Flush();
        }

        static void Flush()
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/fortress-four.txt", Log.ToString());
            Debug.Log("[Fortress4]\n" + Log);
        }

        // ── Helpers ───────────────────────────────────────────────────────

        static List<Transform> Kids(Transform t)
        {
            var l = new List<Transform>();
            foreach (Transform c in t) l.Add(c);
            return l;
        }

        static Bounds Box(Transform t)
        {
            bool any = false; Bounds b = new Bounds(t.position, Vector3.zero);
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static Bounds Box(IEnumerable<Transform> ts)
        {
            bool any = false; Bounds b = default;
            foreach (var t in ts)
            { if (!any) { b = Box(t); any = true; } else b.Encapsulate(Box(t)); }
            return b;
        }

        static bool IsGroup(Transform c) => c.name.Contains("[");
        static bool IsLogic(Transform c) => c.name.StartsWith("0 [");

        static Transform Group(Transform root, string name)
        {
            var g = new GameObject(name).transform;
            g.SetParent(root, false);
            return g;
        }

        static GameObject Place(Transform group, string prop, Vector3 pos, float yaw, float s = 1f, Material player = null)
        {
            if (_props == null)
            {
                _props = new Dictionary<string, string>();
                foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Synty" }))
                {
                    var p = AssetDatabase.GUIDToAssetPath(g);
                    _props[Path.GetFileNameWithoutExtension(p)] = p;
                }
            }
            if (!_props.TryGetValue(prop, out var path)) { Log.AppendLine("   MISSING " + prop); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), group);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * s;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            if (player != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterials;
                    for (int i = 0; i < m.Length; i++) m[i] = player;
                    r.sharedMaterials = m;
                }
            return go;
        }

        // ── Frame ─────────────────────────────────────────────────────────

        /// <summary>The empty groups the author left sit at an old corner
        /// frame (12.5, 0, -12.5): back to the root's frame, children kept where they are.</summary>
        static void ResetGroups(Transform root)
        {
            foreach (var g in Kids(root))
            {
                if (!IsGroup(g) || IsLogic(g)) continue;
                var kids = Kids(g);
                foreach (var c in kids) c.SetParent(root, true);
                g.localPosition = Vector3.zero; g.localRotation = Quaternion.identity; g.localScale = Vector3.one;
                foreach (var c in kids) c.SetParent(g, true);
            }
        }

        /// <summary>Plot centred on the root, portico turned to +Z.</summary>
        static void Reframe(Transform root)
        {
            var pieces = Kids(root).Where(c => !IsGroup(c)).ToList();
            var b = Box(pieces);
            var shift = new Vector3(-Mathf.Round(b.center.x * 4f) / 4f, 0f, -Mathf.Round(b.center.z * 4f) / 4f);
            Log.AppendLine($"model {b.min} .. {b.max}; shift {shift}, turn -90");
            foreach (var c in Kids(root))
            {
                if (IsLogic(c)) continue;
                var targets = IsGroup(c) ? Kids(c) : new List<Transform> { c };
                foreach (var x in targets)
                {
                    x.position = Turn * (x.position + shift);
                    x.rotation = Turn * x.rotation;
                }
            }
            var nb = Box(Kids(root).Where(c => !IsGroup(c)));
            Log.AppendLine($"now {nb.min} .. {nb.max}");
        }

        // ── The construction groups ───────────────────────────────────────

        static void Arrange(Transform root)
        {
            var lights = Kids(root).FirstOrDefault(c => c.name.Contains("Lights"));
            foreach (var g in Kids(root))
                if (IsGroup(g) && !IsLogic(g) && g != lights)
                {
                    foreach (var c in Kids(g)) c.SetParent(root, true);
                    Object.DestroyImmediate(g.gameObject);
                }

            var podium   = Group(root, "1 [rise] - Podium");
            var deck     = Group(root, "2 [rise] - Podium_deck");
            var inner    = Group(root, "3 [rise] - Hall_walls");
            var colonn   = Group(root, "4 [rise sequential] - Colonnade");
            var cornice  = Group(root, "5 [disolve] - Colonnade_parapet");
            var roofLow  = Group(root, "6 [disolve] - Roof_lower");
            var portico  = Group(root, "7 [disolve] - Portico_pediment");
            var first    = Group(root, "8 [disolve] - Keep_first_floor_walls");
            var roofMid  = Group(root, "9 [disolve] - Keep_roof_middle");
            var balcony  = Group(root, "10 [disolve] - Keep_balcony");
            var second   = Group(root, "11 [disolve] - Keep_second_floor_walls");
            var roofTop  = Group(root, "12 [disolve] - Keep_roof_upper");
            Group(root, "13 [disolve] - Crystals");
            Group(root, "14 [fade-in] - Decor");
            Group(root, "15 [fade-in] - Banners");
            if (lights != null) lights.name = "16 [snap] - Lights";

            // The colonnade rises a side at a time, not 48 single columns.
            Transform Side(string n) { var s = colonn.Find(n); if (s == null) { s = new GameObject(n).transform; s.SetParent(colonn, false); } return s; }

            foreach (var c in Kids(root))
            {
                if (IsGroup(c) || c == lights) continue;
                if (c.GetComponentInChildren<Renderer>(true) == null) { Log.AppendLine("   left loose (no renderer): " + c.name); continue; }
                string s = c.name;
                var b = Box(c);
                float y0 = b.min.y, y1 = b.max.y;
                bool front = b.center.z > 4.9f && Mathf.Abs(b.center.x) < 5.1f;   // the portico's span
                Transform to;
                if (s.Contains("Item_Crystal")) continue;   // Crystals() takes them
                else if (s.Contains("Base_Floor_Combined"))
                    to = y1 < 0.5f ? podium : y1 < 2f ? deck : y1 < 5.5f ? cornice : roofLow;
                else if (s.Contains("Step_01") || s.Contains("Ground_Edge")) to = podium;
                else if (s.Contains("Wall_Large")) to = y0 < 0f ? podium : inner;
                else if (s.Contains("Wall_Alcove")) to = inner;
                else if (s.Contains("Bridge_Pillar") || s.Contains("R_SM_Bld_Pillar_06"))
                {
                    var p = b.center;
                    to = Mathf.Abs(p.x) > 8.5f && p.z > -8.5f ? Side(p.x > 0 ? "East" : "West") : p.z > 0f ? Side("Front") : Side("Back");
                }
                else if (s.Contains("Trim_Large") || s.Contains("Pillar_Base_02") && y0 < 10f) to = cornice;
                else if (s.Contains("Pillar_Base_02")) to = roofTop;
                else if (s.Contains("Stairs_Wall_Edge")) to = y0 < 5.5f ? cornice : roofLow;
                else if (s.Contains("R_SM_Bld_Trim_02")) to = roofLow;
                else if (s.StartsWith("R_SM_Bld_Roof") || s.Contains("Ornament_06")) to = portico;
                else if (s.Contains("Wall_Block")) to = y1 < 10.2f ? first : second;
                else if (s.Contains("Floor_02") || s.Contains("Railing_02")) to = balcony;
                else if (s.StartsWith("J_SM_Bld_Roof"))
                    to = y0 < 8f ? (front ? portico : roofLow) : y0 < 12.5f ? roofMid : roofTop;
                else to = null;
                if (to == null) { Log.AppendLine("   UNSORTED: " + s); continue; }
                c.SetParent(to, true);
            }
            // Sides in the order they rise: front first.
            foreach (var n in new[] { "Front", "East", "West", "Back" }) { var x = colonn.Find(n); if (x != null) x.SetAsLastSibling(); }
            foreach (Transform x in colonn) Log.AppendLine($"   colonnade {x.name}: {x.childCount}");
        }

        // ── The crystals ──────────────────────────────────────────────────

        struct CrystalMats { public Material Shell, Core, Fire, Spark; }

        static void EnsureConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<FortressCrystalVisualConfig>(ConfigPath);
            if (cfg != null) return;
            cfg = ScriptableObject.CreateInstance<FortressCrystalVisualConfig>();
            cfg.spinDegreesPerSecond = 40f;
            cfg.hoverMetres = 0.25f;
            cfg.bobMetres = 0.12f;
            cfg.bobCycleSeconds = 3.2f;
            AssetDatabase.CreateAsset(cfg, ConfigPath);
            Log.AppendLine("config created: " + ConfigPath + " (run Component Config > Rebuild Catalog)");
        }

        static Material MatAsset(string name, Shader shader)
        {
            string path = CrystalArt + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            return m;
        }

        static CrystalMats CrystalMaterials()
        {
            if (!AssetDatabase.IsValidFolder(CrystalArt.TrimEnd('/')))
                AssetDatabase.CreateFolder(Dir + "Art", "Crystal");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material Gem(string n, Color baseCol, Color glow, float smooth)
            {
                var m = MatAsset(n, lit);
                m.SetColor("_BaseColor", baseCol);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", 0.1f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", glow);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                EditorUtility.SetDirty(m);
                return m;
            }
            var shell = Gem("FortressCrystal", new Color(0.1f, 0.3f, 0.9f), EmissiveLadder.FortressCrystal, 0.9f);
            var core = Gem("FortressCrystal_Core", new Color(0.7f, 0.86f, 1f), EmissiveLadder.FortressCrystalCore, 0.6f);

            // The fire: URP particle unlit, ADDITIVE, set up from the converted
            // Hovl material (its transparent keywords and queue are right).
            Material Particle(string n, string tex, Color tint)
            {
                string path = CrystalArt + n + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    AssetDatabase.CopyAsset("Assets/GameData/Art/Vfx/Hovl/Materials/Flare.mat", path);
                    m = AssetDatabase.LoadAssetAtPath<Material>(path);
                }
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex));
                m.SetColor("_BaseColor", tint);
                m.SetFloat("_Blend", 2f);                                       // additive
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                m.SetFloat("_ZWrite", 0f);
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.DisableKeyword("_ALPHAMODULATE_ON");
                m.renderQueue = 3000;
                EditorUtility.SetDirty(m);
                return m;
            }
            var fire = Particle("FortressCrystal_Fire", "Assets/GameData/Art/Vfx/LanaStudio/Textures/circle_soft01.png", new Color(0.55f, 0.85f, 1.6f, 1f));
            var spark = Particle("FortressCrystal_Spark", "Assets/GameData/Art/Vfx/LanaStudio/Textures/circle_soft01.png", new Color(0.9f, 1.2f, 2f, 1f));
            AssetDatabase.SaveAssets();
            return new CrystalMats { Shell = shell, Core = core, Fire = fire, Spark = spark };
        }

        static void Crystals(Transform root, CrystalMats mats)
        {
            var group = Kids(root).First(c => c.name.EndsWith(DoneGroup));
            var cfg = AssetDatabase.LoadAssetAtPath<FortressCrystalVisualConfig>(ConfigPath);
            float hover = cfg != null ? cfg.hoverMetres : 0f;
            var gems = Kids(root).Where(c => c.name.Contains("Item_Crystal")).OrderBy(c => c.position.y).ThenBy(c => c.position.x).ToList();
            int n = 0;
            foreach (var gem in gems)
            {
                n++;
                var b = Box(gem);
                var holder = new GameObject("Crystal_" + n).transform;
                holder.SetParent(group, false);
                holder.position = gem.position;
                holder.rotation = Quaternion.identity;
                var shard = new GameObject("Shard").transform;
                shard.SetParent(holder, false);
                gem.SetParent(shard, true);

                foreach (var r in gem.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var m = r.sharedMaterials;
                    var to = r.name.EndsWith("_Inner") ? mats.Core : mats.Shell;
                    for (int i = 0; i < m.Length; i++) m[i] = to;
                    r.sharedMaterials = m;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                // The fire burns round where the crystal floats, not with its bob.
                float h = b.size.y, w = Mathf.Max(b.size.x, b.size.z);
                var flames = new GameObject("Flames").transform;
                flames.SetParent(holder, false);
                flames.localPosition = new Vector3(0f, hover, 0f);
                Fire(flames, mats.Fire, w, h);
                Sparks(flames, mats.Spark, w, h);

                holder.gameObject.AddComponent<FortressCrystalVisual>();
                Log.AppendLine($"crystal {n} at {holder.position} size {b.size}");
            }
            Log.AppendLine("crystals wrapped: " + n);
        }

        static Gradient Fade(Color a, Color b, Color c, float peak)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 0.4f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(peak, 0.15f), new GradientAlphaKey(peak * 0.6f, 0.55f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        static ParticleSystem NewSystem(Transform parent, string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;          // FortressCrystalVisual lights it once the crystal is built
            main.loop = true;
            main.duration = 2f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;   // the Fortress root is scaled
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        /// <summary>Soft blue flames rising from a ring round the crystal and
        /// swirling about it.</summary>
        static void Fire(Transform parent, Material mat, float w, float h)
        {
            var ps = NewSystem(parent, "Fire", mat);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(h * 0.13f, h * 0.26f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.75f, 1f), new Color(0.25f, 0.5f, 1f));
            main.maxParticles = 120;
            var em = ps.emission; em.rateOverTime = 75f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = w * 0.75f;
            sh.radiusThickness = 0.35f;
            sh.rotation = new Vector3(90f, 0f, 0f);     // the ring lies flat
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);   // every axis in one mode, or Unity ignores the module
            vel.y = new ParticleSystem.MinMaxCurve(h * 1.1f, h * 1.6f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f); vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(3.5f, 5f);   // the swirl, radians a second
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);   // a pull inward hides the fire inside the crystal
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = h * 0.18f;
            noise.frequency = 1.4f;
            noise.scrollSpeed = 0.8f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.25f, 1f), new Keyframe(1f, 0f)));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(new Color(0.85f, 0.95f, 1f), new Color(0.35f, 0.65f, 1f), new Color(0.12f, 0.25f, 0.9f), 0.9f);
            // Tongues, not puffs: each flame drawn along its swirl.
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.09f;
            r.lengthScale = 1.3f;
        }

        /// <summary>Bright motes orbiting faster and wider, streaking with the swirl.</summary>
        static void Sparks(Transform parent, Material mat, float w, float h)
        {
            var ps = NewSystem(parent, "Sparks", mat);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(h * 0.05f, h * 0.1f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.9f, 1f), new Color(0.4f, 0.7f, 1f));
            main.maxParticles = 40;
            var em = ps.emission; em.rateOverTime = 18f;
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = w * 1.1f;
            sh.radiusThickness = 0.3f;
            sh.rotation = new Vector3(90f, 0f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(0f, 0f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);   // every axis in one mode, or Unity ignores the module
            vel.y = new ParticleSystem.MinMaxCurve(h * 0.4f, h * 0.9f);
            vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f); vel.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
            vel.orbitalY = new ParticleSystem.MinMaxCurve(4f, 5.5f);
            vel.radial = new ParticleSystem.MinMaxCurve(0f, 0f);
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f)));
            var col = ps.colorOverLifetime;
            col.enabled = true;
            col.color = Fade(Color.white, new Color(0.5f, 0.8f, 1f), new Color(0.2f, 0.45f, 1f), 1f);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.12f;
            r.lengthScale = 1.5f;
        }

        /// <summary>Re-author only the crystals' materials and fire on the
        /// dressed prefab (for tuning: the pass itself is one-shot).</summary>
        [MenuItem("Waning Border/Art/Fortress 4/Refresh Crystal Fire")]
        public static void RefreshCrystals()
        {
            Log.Clear();
            var mats = CrystalMaterials();
            var root = PrefabUtility.LoadPrefabContents(Path4);
            try
            {
                var t = root.transform;
                Vector3 scale = t.localScale;
                t.localScale = Vector3.one;
                foreach (var v in root.GetComponentsInChildren<FortressCrystalVisual>(true))
                {
                    var holder = v.transform;
                    var old = holder.Find("Flames");
                    if (old != null) Object.DestroyImmediate(old.gameObject);
                    var shard = holder.Find("Shard");
                    var b = Box(shard);
                    foreach (var r in shard.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        var m = r.sharedMaterials;
                        var to = r.name.EndsWith("_Inner") ? mats.Core : mats.Shell;
                        for (int i = 0; i < m.Length; i++) m[i] = to;
                        r.sharedMaterials = m;
                    }
                    var cfg = AssetDatabase.LoadAssetAtPath<FortressCrystalVisualConfig>(ConfigPath);
                    float hover = cfg != null ? cfg.hoverMetres : 0f;
                    float h = b.size.y, w = Mathf.Max(b.size.x, b.size.z);
                    var flames = new GameObject("Flames").transform;
                    flames.SetParent(holder, false);
                    flames.localPosition = new Vector3(0f, hover, 0f);
                    Fire(flames, mats.Fire, w, h);
                    Sparks(flames, mats.Spark, w, h);
                    Log.AppendLine("refreshed " + holder.name);
                }
                t.localScale = scale;
                PrefabUtility.SaveAsPrefabAsset(root, Path4);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            Flush();
        }

        // ── Player colour and lanterns ────────────────────────────────────

        static void Dress(Transform root)
        {
            Transform G(string starts) => Kids(root).First(c => c.name.StartsWith(starts));
            var decor = G("14 ["); var banners = G("15 [");
            var bm = AssetDatabase.LoadAssetAtPath<Material>(GarrisonRangeMaterials.BannerMat);
            if (bm == null) Log.AppendLine("   MISSING banner material " + GarrisonRangeMaterials.BannerMat);

            // The gold parapet band round the colonnade.
            var trims = Kids(G("5 [")).Where(c => c.name.Contains("Trim_Large")).ToList();
            var band = Box(trims);
            float wingFront = trims.Select(Box).Where(b => Mathf.Abs(b.center.x) > 5.5f).Max(b => b.max.z);
            float clothTop = band.min.y - 0.08f;     // Banner_06's pivot is its top
            Log.AppendLine($"parapet band {band.min} .. {band.max}, wing front z {wingFront}");

            // Cloth hanging under the band: three a side, three at the back, one on each front wing.
            foreach (float z in new[] { 3.75f, -1.25f, -6.25f })
            {
                Place(banners, "J_SM_Prop_Banner_06", new Vector3(band.max.x + 0.07f, clothTop, z), 90, 1f, bm);
                Place(banners, "J_SM_Prop_Banner_06", new Vector3(band.min.x - 0.07f, clothTop, z), 270, 1f, bm);
            }
            foreach (float x in new[] { -5f, 0f, 5f })
                Place(banners, "J_SM_Prop_Banner_06", new Vector3(x, clothTop, band.min.z - 0.07f), 180, 1f, bm);
            foreach (float x in new[] { -7.5f, 7.5f })
                Place(banners, "J_SM_Prop_Banner_06", new Vector3(x, clothTop, wingFront + 0.07f), 0, 1f, bm);

            // Two standing banners on the front stair's flank copings, flags outward.
            foreach (var edge in Kids(G("1 [")).Where(c => c.name.Contains("Ground_Edge")))
            {
                var b = Box(edge);
                float side = Mathf.Sign(b.center.x);
                Place(banners, "J_SM_Prop_Banner_04", new Vector3(b.center.x, b.max.y - 0.02f, b.max.z - 0.6f), side > 0 ? 90 : 270, 0.9f, bm);
            }

            // Paper lanterns hung from the deck in the colonnade's gaps.
            var deck = Box(Kids(G("5 [")).Where(c => c.name.Contains("Base_Floor")));
            float ly = deck.min.y + 0.02f;
            foreach (float z in new[] { 2.64f, 1.01f, -1.37f, -3.74f, -6.74f })
            {
                Place(decor, "J_SM_Prop_Lantern_07", new Vector3(9.0f, ly, z), 90, 1.8f);
                Place(decor, "J_SM_Prop_Lantern_07", new Vector3(-9.0f, ly, z), 270, 1.8f);
            }
            foreach (float x in new[] { 6.76f, 2.26f, -2.24f, -6.74f })
                Place(decor, "J_SM_Prop_Lantern_07", new Vector3(x, ly, -8.99f), 180, 1.8f);
            foreach (float x in new[] { 6.6f, -6.6f })
                Place(decor, "J_SM_Prop_Lantern_07", new Vector3(x, ly, 6.51f), 0, 1.8f);
            Log.AppendLine($"deck underside y {deck.min.y}");

            // The warm light: was outside the plot; now inside the portico.
            var lights = Kids(root).FirstOrDefault(c => c.name.Contains("Lights"));
            if (lights != null)
                foreach (var l in lights.GetComponentsInChildren<Light>(true))
                    l.transform.position = new Vector3(0f, 3.2f, 6.2f);
        }

        /// <summary>Groups in build order in the hierarchy; empty ones dropped.</summary>
        static void Number(Transform root)
        {
            foreach (var c in Kids(root))
                if (IsGroup(c) && c.childCount == 0) { Log.AppendLine("   empty group dropped: " + c.name); Object.DestroyImmediate(c.gameObject); }
            var list = Kids(root).OrderBy(c => { int i = c.name.IndexOf(' '); return i > 0 && int.TryParse(c.name.Substring(0, i), out int v) ? v : 999; }).ToList();
            for (int i = 0; i < list.Count; i++) list[i].SetSiblingIndex(i);
        }

        // ── Shots ─────────────────────────────────────────────────────────

        [MenuItem("Waning Border/Art/Fortress 4/Render Shots")]
        public static void Shots()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Path4);
            Directory.CreateDirectory(OutDir);
            bool async = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            try
            {
                Shot(prefab, null, 0, 30, 64, 64, false);
                Shot(prefab, OutDir + "/front.png", 200, 32, 1400, 1000, false);
                Shot(prefab, OutDir + "/back.png", 20, 32, 1400, 1000, false);
                Shot(prefab, OutDir + "/crystal.png", 215, 18, 1000, 1000, true);
            }
            finally { ShaderUtil.allowAsyncCompilation = async; }
            Debug.Log("[Fortress4] shots in " + OutDir);
        }

        static void Shot(GameObject prefab, string outPng, float yaw, float pitch, int w, int h, bool closeUp)
        {
            var created = new List<Object>();
            var stage = new Vector3(0f, -4500f, 0f);
            try
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.hideFlags = HideFlags.HideAndDontSave;
                go.transform.position = stage;
                created.Add(go);
                BuildingFactionColorMarker.Apply(go, new Color(0.85f, 0.15f, 0.15f));
                foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true)) ps.Simulate(2.2f, true, true);

                Bounds b = default; bool any = false;
                IEnumerable<Renderer> rs = go.GetComponentsInChildren<Renderer>(false).Where(r => !(r is ParticleSystemRenderer));
                if (closeUp)
                {
                    var c = go.GetComponentsInChildren<FortressCrystalVisual>(true).OrderByDescending(v => v.transform.position.z).ThenBy(v => v.transform.position.x).First();
                    rs = c.GetComponentsInChildren<Renderer>(false);
                }
                foreach (var r in rs) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                if (!any) return;

                var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ground.hideFlags = HideFlags.HideAndDontSave; created.Add(ground);
                ground.transform.position = stage + new Vector3(0f, -0.25f, 0f);
                ground.transform.localScale = new Vector3(60f, 0.5f, 60f);
                var gm = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave };
                gm.SetColor("_BaseColor", new Color(0.36f, 0.4f, 0.3f)); created.Add(gm);
                ground.GetComponent<Renderer>().sharedMaterial = gm;

                var camGo = new GameObject("ShotCam") { hideFlags = HideFlags.HideAndDontSave }; created.Add(camGo);
                var cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 30f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = closeUp ? new Color(0.12f, 0.14f, 0.2f) : new Color(0.55f, 0.66f, 0.78f);
                cam.allowHDR = false; cam.allowMSAA = true;
                var rot = Quaternion.Euler(pitch, yaw, 0f);
                float radius = b.extents.magnitude * (closeUp ? 1.3f : 1f);
                float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.92f;
                camGo.transform.rotation = rot;
                camGo.transform.position = b.center - rot * Vector3.forward * dist;
                cam.nearClipPlane = 0.05f; cam.farClipPlane = dist + radius * 6f + 50f;

                var sunGo = new GameObject("ShotSun") { hideFlags = HideFlags.HideAndDontSave }; created.Add(sunGo);
                var sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional; sun.intensity = closeUp ? 0.6f : 1.5f; sun.shadows = LightShadows.Soft;
                sunGo.transform.rotation = Quaternion.Euler(46f, yaw - 40f, 0f);

                bool fog = RenderSettings.fog;
                var ambMode = RenderSettings.ambientMode; var ambCol = RenderSettings.ambientLight;
                RenderSettings.fog = false;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = closeUp ? new Color(0.2f, 0.22f, 0.28f) : new Color(0.46f, 0.5f, 0.58f);
                var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                cam.targetTexture = rt;
                cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                RenderSettings.fog = fog; RenderSettings.ambientMode = ambMode; RenderSettings.ambientLight = ambCol;
                cam.targetTexture = null;
                if (outPng != null) File.WriteAllBytes(outPng, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                rt.Release(); Object.DestroyImmediate(rt);
            }
            finally { foreach (var c in created) if (c != null) Object.DestroyImmediate(c); }
        }
    }
}
