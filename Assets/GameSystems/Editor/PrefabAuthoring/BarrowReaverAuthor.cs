// BarrowReaverAuthor.cs
// Composes BarrowReaver.prefab from Synty pieces (docs/Design/Feraldis_The_Bound.md):
// a dried corpse broadened at the shoulders, iron helm and antlers, and one set
// of pieces per binding, switched at runtime by BoundVisual. Iron, bone and
// runes first, crystal second, blood-red light only.
//
//   Waning Border > Art > Units > Author Barrow Reaver
//
// Every run rebuilds the prefab and its materials. Pieces are placed in the
// rig's own frame (T-pose, facing +Z, 1.8 m tall) and parented to a bone; the
// root scale makes the giant.

using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static class BarrowReaverAuthor
    {
        const string Dir = "Assets/GameData/TechTree/Civs/Feraldis/Bound/BarrowReaver/";
        const string G = "Assets/Synty/PolygonGeneric/Prefabs/Characters/";
        const string K = "Assets/Synty/PolygonFantasyKingdom/Prefabs/";
        const string Helm = "Assets/Synty/PolygonAncientEmpire/Prefabs/Characters/Attach/R_SM_Chr_Attach_Helmet_05.prefab";
        const float RootScale = 2.05f;
        const float Shoulders = 1.22f;

        static StringBuilder _log;
        static GameObject _rig;
        static Material _flesh, _iron, _bone, _stone, _rune, _cloth;
        static Dictionary<string, List<GameObject>> _sets;
        static List<Renderer> _glow;

        [MenuItem("Waning Border/Art/Units/Author Barrow Reaver")]
        public static void Author()
        {
            _log = new StringBuilder();
            _sets = new Dictionary<string, List<GameObject>>();
            _glow = new List<Renderer>();
            _flesh = Mat("BarrowFlesh", new Color(0.40f, 0.41f, 0.36f), 0f, 0.2f);
            _iron = Mat("BarrowIron", new Color(0.20f, 0.19f, 0.20f), 0.55f, 0.45f);
            _bone = Mat("BarrowBone", new Color(0.72f, 0.65f, 0.52f), 0f, 0.25f);
            _stone = Mat("BarrowStone", new Color(0.33f, 0.32f, 0.33f), 0f, 0.15f);
            _rune = Mat("BarrowRune", new Color(0.10f, 0.01f, 0.01f), 0f, 0.5f);
            _rune.EnableKeyword("_EMISSION");
            _rune.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            _rune.SetColor("_EmissionColor", EmissiveLadder.Bound);

            var root = new GameObject("BarrowReaver");
            try
            {
                _rig = LegionarySpearmanAuthor.Character(G + "SM_Gen_Chr_Charred_01.prefab", "Body", root.transform, null, true);
                foreach (var r in _rig.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = _flesh;
                Body();
                Bindings();

                var v = root.AddComponent<BoundVisual>();
                var sets = new List<BoundPieces>();
                foreach (var s in _sets) sets.Add(new BoundPieces { binding = s.Key, pieces = s.Value.ToArray() });
                // Saved dressed in what is known from the start, as the asset's look.
                foreach (var s in _sets)
                    foreach (var p in s.Value) if (p != null) p.SetActive(s.Key == "HookedAxes" || s.Key == "GravePlate" || s.Key == "WakingFury");
                v.sets = sets.ToArray();
                v.glowing = _glow.ToArray();
                Effects(root.transform, v);

                // Broaden the trunk and arms; the head keeps its size. Last, so
                // the pieces grow with the bone they hang on.
                Bone("Spine_03").localScale = Vector3.one * Shoulders;
                Bone("Neck").localScale = Vector3.one * (1.0f / Shoulders);
                foreach (string side in new[] { "L", "R" })
                {
                    Bone("Shoulder_" + side).localScale = Vector3.one * 1.12f;
                    Bone("UpperLeg_" + side).localScale = new Vector3(1f, 1.28f, 1.28f);
                }

                root.transform.localScale = Vector3.one * RootScale;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, Dir + "BarrowReaver.prefab");
                var ser = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(Dir + "BarrowReaver.asset"));
                ser.FindProperty("prefab").objectReferenceValue = saved;
                ser.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(root); }
            Debug.Log("[BarrowReaverAuthor] done. " + _log);
        }

        // ── the corpse ────────────────────────────────────────────────────

        static void Body()
        {
            Piece(null, Helm, "Head", Vector3.zero, Vector3.zero, 1.12f, _iron, true);
            At(null, K + "Props/K_SM_Prop_Animal_Head_Antler_01.prefab", "Head", new Vector3(0f, 1.74f, -0.06f), new Vector3(-24f, 0f, 0f), 0.95f, _bone);
            // Eyes, and the crack the light leaks through.
            Bar("Head", new Vector3(0.042f, 1.655f, 0.125f), new Vector3(0f, 0f, -12f), new Vector3(0.045f, 0.018f, 0.03f));
            Bar("Head", new Vector3(-0.042f, 1.655f, 0.125f), new Vector3(0f, 0f, 12f), new Vector3(0.045f, 0.018f, 0.03f));
            Bar("Spine_03", new Vector3(0.015f, 1.33f, 0.135f), new Vector3(0f, 0f, 14f), new Vector3(0.018f, 0.15f, 0.03f));
            Bar("Spine_03", new Vector3(-0.02f, 1.22f, 0.13f), new Vector3(0f, 0f, -22f), new Vector3(0.016f, 0.10f, 0.03f));
            // The burial cloak.
            _cloth = Mat("BarrowCloth", new Color(0.26f, 0.10f, 0.08f), 0f, 0.1f);
            At(null, "Assets/Synty/PolygonAncientEmpire/Prefabs/Characters/Attach/R_SM_Chr_Attach_Cape_01.prefab", "Spine_03", new Vector3(0f, 1.46f, -0.15f), Vector3.zero, 0.95f, _cloth);
            // Iron at the waist, wrists and shins; a short kilt of plates.
            for (int i = -2; i <= 2; i++)
            {
                Box("Hips", new Vector3(i * 0.072f, 0.80f, 0.135f - Mathf.Abs(i) * 0.018f), new Vector3(-6f, i * 16f, 0f), new Vector3(0.066f, 0.24f, 0.018f), _iron);
                Box("Hips", new Vector3(i * 0.072f, 0.80f, -0.135f + Mathf.Abs(i) * 0.018f), new Vector3(6f, -i * 16f, 0f), new Vector3(0.066f, 0.24f, 0.018f), _iron);
            }
            Box("Hips", new Vector3(0f, 0.945f, 0f), Vector3.zero, new Vector3(0.36f, 0.06f, 0.27f), _iron);
            foreach (int s in new[] { -1, 1 })
            {
                string side = s > 0 ? "R" : "L";
                // The rig faces +Z, so its right hand is on +X.
                var elbow = Bone("Elbow_" + side).position;
                var hand = Bone("Hand_" + side).position;
                Box("Elbow_" + side, Vector3.Lerp(elbow, hand, 0.62f), Vector3.zero, new Vector3(0.15f, 0.10f, 0.10f), _iron);
                var knee = Bone("LowerLeg_" + side).position;
                Box("LowerLeg_" + side, knee + new Vector3(0f, -0.20f, 0.035f), Vector3.zero, new Vector3(0.11f, 0.28f, 0.09f), _iron);
            }
        }

        // ── the bindings ──────────────────────────────────────────────────

        static void Bindings()
        {
            const string W = K + "Weapons/";
            var grip = new Vector3(0.09f, 0.03f, 0f);
            var up = new Vector3(-90f, 0f, 0f);

            // Arms
            Piece("HookedAxes", W + "K_SM_Wep_Axe_08.prefab", "Hand_R", grip, up, 1.05f, _iron);
            Piece("HookedAxes", W + "K_SM_Wep_Axe_08.prefab", "Hand_L", -grip, -up, 1.05f, _iron);

            Piece("ChainHook", W + "K_SM_Wep_Axe_05.prefab", "Hand_R", grip, up, 1.05f, _iron);
            Piece("ChainHook", K + "Props/K_SM_Prop_Hook_01.prefab", "Hand_L", new Vector3(-0.09f, -0.03f, 0.25f), -up, 2.6f, _iron);
            var arm = (Bone("Elbow_L").position + Bone("Hand_L").position) * 0.5f;
            for (int i = 0; i < 5; i++)
                Set("ChainHook", Box("Elbow_L", arm + new Vector3((i - 2) * 0.045f, 0f, 0f), new Vector3(i * 24f, 0f, 14f), new Vector3(0.022f, 0.14f, 0.14f), _iron));

            Piece("RuneMaul", W + "K_SM_Wep_Hammer_04.prefab", "Hand_R", grip, up, 1.35f, _stone);
            Glyph("RuneMaul", "Hand_R", true);

            Piece("WitchfireCenser", W + "K_SM_Wep_Mace_03.prefab", "Hand_R", grip, up, 1.3f, _iron);
            Piece("WitchfireCenser", K + "Props/K_SM_Prop_Candle_Skull_01.prefab", "Hand_L", new Vector3(-0.09f, -0.03f, 0.1f), -up, 1.9f, _bone);

            // Burial armour
            foreach (int s in new[] { -1, 1 })
            {
                string sh = s > 0 ? "Shoulder_R" : "Shoulder_L";
                var p = Bone(sh).position;
                for (int i = 0; i < 3; i++)
                    Set("GravePlate", Box(sh, p + new Vector3(s * (0.02f + i * 0.055f), 0.10f - i * 0.028f, 0f), new Vector3(0f, 0f, s * (-18f - i * 14f)), new Vector3(0.13f, 0.03f, 0.25f - i * 0.02f), _iron));
                for (int i = 0; i < 4; i++)
                    Set("ThornedIron", Spike(sh, p + new Vector3(s * (0.01f + i * 0.05f), 0.08f - i * 0.015f, (i % 2 - 0.5f) * 0.09f), new Vector3(0f, 0f, s * (-12f - i * 16f)), 0.28f - i * 0.03f));
                Set("ThornedIron", Box(sh, p + new Vector3(s * 0.06f, 0.07f, 0f), new Vector3(0f, 0f, s * -20f), new Vector3(0.20f, 0.04f, 0.20f), _iron));
                var e = Vector3.Lerp(Bone("Elbow_" + (s > 0 ? "R" : "L")).position, Bone("Hand_" + (s > 0 ? "R" : "L")).position, 0.5f);
                for (int i = 0; i < 2; i++)
                    Set("ThornedIron", Spike("Elbow_" + (s > 0 ? "R" : "L"), e + new Vector3(s * (i * 0.08f - 0.04f), 0.03f, 0f), Vector3.zero, 0.17f));
            }
            At("GravePlate", W + "K_SM_Wep_Shield_04.prefab", "Spine_03", new Vector3(0f, 1.33f, 0.15f), Vector3.zero, 0.52f, _iron);

            for (int i = -1; i <= 1; i++)
            {
                var at = new Vector3(i * 0.24f, 1.28f + (i == 0 ? 0.12f : 0f), -0.20f);
                // Gravestone_02 and _03 are crosses; the plain one is broad, so it is drawn in.
                var stone = At("WardStones", K + "Props/K_SM_Prop_Gravestone_05.prefab", "Spine_03", at, new Vector3(-8f, 0f, -i * 16f), 0.62f, _stone);
                if (stone != null) stone.transform.localScale = new Vector3(0.4f, 0.62f, 0.35f);
                Set("WardStones", Bar("Spine_03", at + new Vector3(i * 0.10f, 0.42f, -0.10f), new Vector3(-8f, 0f, -i * 16f + 25f), new Vector3(0.02f, 0.16f, 0.02f)));
                Set("WardStones", Bar("Spine_03", at + new Vector3(i * 0.10f, 0.42f, 0.10f), new Vector3(-8f, 0f, -i * 16f + 25f), new Vector3(0.02f, 0.16f, 0.02f)));
            }

            // Runes
            Set("VeilstoneHeart", Shard("Spine_03", new Vector3(0f, 1.30f, 0.15f), new Vector3(60f, 0f, 0f), 0.15f));
            Set("VeilstoneHeart", Shard("Spine_03", new Vector3(0.10f, 1.42f, -0.12f), new Vector3(-50f, 0f, -20f), 0.30f));
            Set("VeilstoneHeart", Shard("Spine_03", new Vector3(-0.08f, 1.38f, -0.12f), new Vector3(-60f, 0f, 25f), 0.24f));
            foreach (string side in new[] { "L", "R" })
            {
                var e = Bone("Elbow_" + side).position;
                var h = Bone("Hand_" + side).position;
                for (int i = 0; i < 3; i++)
                {
                    Set("RuneOfThirst", Bar("Elbow_" + side, Vector3.Lerp(e, h, 0.18f + i * 0.16f), new Vector3(0f, 0f, 0f), new Vector3(0.016f, 0.115f, 0.115f)));
                    Set("WakingFury", Bar("Shoulder_" + side, Vector3.Lerp(Bone("Shoulder_" + side).position, e, 0.45f + i * 0.16f), new Vector3(0f, 0f, 20f), new Vector3(0.014f, 0.125f, 0.125f)));
                }
                var hip = Bone("UpperLeg_" + side).position;
                At("DeathWail", K + "Props/K_SM_Prop_Candle_Skull_01.prefab", "Hips", hip + new Vector3(0f, -0.04f, 0.17f), Vector3.zero, 0.9f, _bone);
            }
            At("DeathWail", K + "Props/K_SM_Prop_Candle_Skull_01.prefab", "Hips", new Vector3(0f, 0.84f, 0.19f), Vector3.zero, 1.1f, _bone);

            // Relics
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Set("Unbinding", Shard("Spine_02", new Vector3(Mathf.Cos(a) * 0.13f, 1.12f + (i % 2) * 0.12f, Mathf.Sin(a) * 0.10f),
                    new Vector3(Mathf.Sin(a) * 65f, 0f, -Mathf.Cos(a) * 65f), 0.24f));
            }

            // A broken ring of rune strokes standing behind the head.
            for (int i = 0; i < 9; i++)
            {
                float a = (i * 30f - 30f) * Mathf.Deg2Rad;
                Set("RuneOfRebuke", Bar("Spine_03", new Vector3(Mathf.Cos(a) * 0.46f, 1.62f + Mathf.Sin(a) * 0.46f, -0.24f),
                    new Vector3(0f, 0f, i * 30f - 30f), new Vector3(0.13f, 0.035f, 0.035f)));
            }
        }

        /// <summary>Two crossed strokes of light on the maul's head.</summary>
        static void Glyph(string set, string bone, bool _)
        {
            foreach (float a in new[] { 35f, -35f })
            {
                var b = Bar(bone, Vector3.zero, Vector3.zero, new Vector3(0.40f, 0.03f, 0.20f));
                b.transform.localPosition = new Vector3(0.09f, 0.03f, 1.02f);
                b.transform.localRotation = Quaternion.Euler(0f, a, 0f);
                b.transform.localScale = new Vector3(0.515f, 0.035f, 0.03f);
                b.transform.localPosition += new Vector3(0f, 0f, 0f);
                Set(set, b);
            }
        }

        // ── pieces ────────────────────────────────────────────────────────

        static Transform Bone(string n) => LegionarySpearmanAuthor.Bone(_rig, n, _log);

        static GameObject Set(string set, GameObject go)
        {
            if (set == null) return go;
            if (!_sets.TryGetValue(set, out var list)) _sets[set] = list = new List<GameObject>();
            list.Add(go);
            return go;
        }

        /// <summary>A kit prefab in a bone's own frame (weapons, helm).</summary>
        static GameObject Piece(string set, string prefab, string bone, Vector3 lp, Vector3 le, float scale, Material m, bool _ = false)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefab) == null) { _log.AppendLine("MISSING " + prefab); return null; }
            var go = LegionarySpearmanAuthor.Attach(prefab, System.IO.Path.GetFileNameWithoutExtension(prefab), Bone(bone), lp, le, m);
            go.transform.localScale = Vector3.one * scale;
            return Set(set, go);
        }

        /// <summary>A kit prefab placed in the rig's frame.</summary>
        static GameObject At(string set, string prefab, string bone, Vector3 pos, Vector3 euler, float scale, Material m)
        {
            var go = Piece(set, prefab, bone, Vector3.zero, Vector3.zero, 1f, m);
            if (go == null) return null;
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static GameObject Make(string name, Mesh mesh, string bone, Vector3 pos, Vector3 euler, Vector3 size, Material m)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.transform.SetParent(Bone(bone), false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            go.transform.localScale = size;
            if (m == _rune) _glow.Add(go.GetComponent<Renderer>());
            return go;
        }

        static GameObject Box(string bone, Vector3 pos, Vector3 euler, Vector3 size, Material m) => Make("Plate", Cube, bone, pos, euler, size, m);
        static GameObject Bar(string bone, Vector3 pos, Vector3 euler, Vector3 size) => Make("Rune", Cube, bone, pos, euler, size, _rune);
        static GameObject Spike(string bone, Vector3 pos, Vector3 euler, float length) => Make("Spike", Cone(), bone, pos, euler, new Vector3(0.055f, length, 0.055f), _iron);
        static GameObject Shard(string bone, Vector3 pos, Vector3 euler, float length) => Make("Shard", Cone(), bone, pos, euler, new Vector3(length * 0.34f, length, length * 0.34f), _rune);

        static Mesh Cube => Resources.GetBuiltinResource<Mesh>("Cube.fbx");

        /// <summary>A five-sided spike one unit tall on a unit-wide base, saved beside the prefab.</summary>
        static Mesh Cone()
        {
            string path = Dir + "BarrowSpike.asset";
            var m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (m != null) return m;
            const int n = 5;
            var v = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                int at = v.Count;
                v.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f));
                v.Add(new Vector3(0f, 1f, 0f));
                v.Add(new Vector3(Mathf.Cos(b) * 0.5f, 0f, Mathf.Sin(b) * 0.5f));
                t.AddRange(new[] { at, at + 1, at + 2 });
            }
            m = new Mesh { name = "BarrowSpike" };
            m.SetVertices(v);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Material Mat(string name, Color c, float metallic, float smooth, string shader = "Universal Render Pipeline/Lit")
        {
            string path = Dir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), path);
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Metallic")) { m.SetFloat("_Metallic", metallic); m.SetFloat("_Smoothness", smooth); }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // ── effects ───────────────────────────────────────────────────────

        internal static void Effects(Transform root, BoundVisual v)
        {
            var glow = Mat("BarrowParticle", Color.white, 0f, 0f, "Universal Render Pipeline/Particles/Unlit");
            glow.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            glow.SetFloat("_Surface", 1f);
            glow.SetFloat("_Blend", 2f);
            glow.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glow.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            glow.SetInt("_ZWrite", 0);
            glow.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glow.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            var red = new Color(1f, 0.10f, 0.06f, 0.9f);
            // Blood rises off the ground round it and is drawn in.
            v.drink = Particles(root, "Drink", glow, red, 60f, 0.9f, 0.22f, 0.05f, 1.6f, rise: 2.6f, inward: -2.2f);
            v.unravel = Particles(root, "Unravel", glow, new Color(1f, 0.35f, 0.12f, 0.8f), 40f, 1.1f, 0.18f, 1.6f, 0.5f, rise: 1.8f, inward: 0.8f);
            v.fury = Particles(root, "Fury", glow, red, 50f, 0.6f, 0.5f, 1.2f, 0.6f, rise: 3.2f, inward: 0f);
            v.fire = Particles(root, "Witchfire", glow, new Color(1f, 0.22f, 0.05f, 0.75f), 170f, 0.7f, 0.9f, 0.1f, 2.3f, rise: 2.2f, inward: 0f);

            v.chain = Line(root, "Chain", glow, new Color(0.8f, 0.12f, 0.08f), 2, 0.16f, false);
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            ball.name = "Barrier";
            ball.transform.SetParent(root, false);
            v.barrier = ball.GetComponent<Renderer>();
            var shell = Mat("BarrowBarrier", Color.white, 0f, 0f, "TWB/VFX/BoundBarrier");
            shell.SetColor("_Color", new Color(2.2f, 0.24f, 0.14f, 1f));
            v.barrier.sharedMaterial = shell;
            v.barrier.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            v.barrier.enabled = false;
            v.ring = Line(root, "Ring", glow, red, 40, 1f, true);

            var l = new GameObject("Heart", typeof(Light));
            l.transform.SetParent(root, false);
            l.transform.localPosition = new Vector3(0f, 1.2f, 0.45f);
            v.heart = l.GetComponent<Light>();
            v.heart.type = LightType.Point;
            v.heart.color = new Color(1f, 0.16f, 0.10f);
            v.heart.range = 6f;
            v.heart.intensity = 1.6f;
            v.heart.shadows = LightShadows.None;
        }

        static ParticleSystem Particles(Transform root, string name, Material m, Color c, float rate, float life,
            float size, float height, float radius, float rise, float inward)
        {
            var go = new GameObject(name, typeof(ParticleSystem));
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var p = go.GetComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = c;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = 250;
            var em = p.emission;
            em.rateOverTime = rate;
            var sh = p.shape;
            sh.shapeType = ParticleSystemShapeType.Circle;
            sh.radius = radius;
            sh.radiusThickness = inward < 0f ? 0.25f : 1f;
            // One curve mode on every axis of a block, or Unity rejects it.
            var vel = p.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0f);
            vel.y = new ParticleSystem.MinMaxCurve(rise);
            vel.z = new ParticleSystem.MinMaxCurve(0f);
            vel.radial = new ParticleSystem.MinMaxCurve(inward);
            var fade = p.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = m;
            return p;
        }

        static LineRenderer Line(Transform root, string name, Material m, Color c, int points, float width, bool loop)
        {
            var go = new GameObject(name, typeof(LineRenderer));
            go.transform.SetParent(root, false);
            var l = go.GetComponent<LineRenderer>();
            l.sharedMaterial = m;
            l.useWorldSpace = true;
            l.positionCount = points;
            l.loop = loop;
            l.widthMultiplier = width;
            l.startColor = l.endColor = c;
            l.enabled = false;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return l;
        }
    }
}
