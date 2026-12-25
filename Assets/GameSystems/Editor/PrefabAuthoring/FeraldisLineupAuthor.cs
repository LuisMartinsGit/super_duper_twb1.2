// FeraldisLineupAuthor.cs
// Rough models of the five great Feraldis units (docs/Design/Feraldis_The_Bound.md
// § The five units), made to judge whether each can be told apart at game zoom.
// Posed, not animated, and no unit uses them yet. Composed from Synty pieces in
// the Barrow Reaver's materials; every run rebuilds the prefabs in Bound/Lineup/.
//
//   Waning Border > Art > Units > Author Feraldis Lineup
//
// A piece named "<Path>|..." belongs to one upgrade path: FeraldisLineupShots
// shows one path at a time. Units face +Z, one unit = one metre.

using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using TheWaningBorder.Rendering;

namespace TheWaningBorder.EditorTools
{
    public static partial class FeraldisLineupAuthor
    {
        public const string Dir = "Assets/GameData/TechTree/Civs/Feraldis/Bound/Lineup/";
        const string Reaver = "Assets/GameData/TechTree/Civs/Feraldis/Bound/BarrowReaver/";
        const string K = "Assets/Synty/PolygonFantasyKingdom/Prefabs/";
        const string J = "Assets/Synty/PolygonSamuraiEmpire/Prefabs/";
        const string G = "Assets/Synty/PolygonGeneric/Prefabs/";
        const string Siege = K + "SiegeEngines/";
        const string Skull = G + "Props/SM_Gen_Prop_Skull_01.prefab";
        const string Blade = K + "Weapons/Modular/K_SM_Wep_Mod_Sword_Blade_05.prefab";
        const string Bow = K + "Weapons/K_SM_Prop_Bow_02.prefab";
        const string Bolt = Siege + "K_SM_Wep_Ballista_Projectile_01.prefab";
        const string Rock = Siege + "K_SM_Wep_Rock_01.prefab";
        const string Drum = J + "Props/J_SM_Prop_Drum_01.prefab";

        static Material _flesh, _iron, _bone, _stone, _rune, _cloth, _fire, _wood;
        static StringBuilder _log;
        static string _path;       // the upgrade path being built; null = always shown

        [MenuItem("Waning Border/Art/Units/Author Feraldis Lineup")]
        public static void Author()
        {
            _log = new StringBuilder();
            Directory.CreateDirectory(Dir);
            Materials();
            Build("Berserker", Berserker);
            Build("ArrowEngine", ArrowEngine);
            Build("Chariot", Chariot);
            Build("SiegeEngine", SiegeEngine);
            Build("BorrowerGiant", BorrowerGiant);
            AssetDatabase.SaveAssets();
            Debug.Log("[FeraldisLineup] done. " + _log);
        }

        static void Materials()
        {
            Material Load(string n) => AssetDatabase.LoadAssetAtPath<Material>(Reaver + n + ".mat");
            _flesh = Load("BarrowFlesh"); _iron = Load("BarrowIron"); _bone = Load("BarrowBone");
            _stone = Load("BarrowStone");
            // Dimmer than the Reaver's: these strokes are large, and at full strength they bleach.
            _rune = Mat("LineupRune", new Color(0.35f, 0.02f, 0.01f), 0.3f);
            _rune.EnableKeyword("_EMISSION");
            _rune.SetColor("_EmissionColor", new Color(1f, 0.03f, 0.015f) * 1.0f);
            _cloth = Mat("LineupPlayerCloth", new Color(0.10f, 0.24f, 0.72f), 0.1f);
            _wood = Mat("LineupBlackWood", new Color(0.17f, 0.12f, 0.10f), 0.2f);
            _fire = Mat("LineupFire", new Color(0.3f, 0.08f, 0.01f), 0.2f);
            _fire.EnableKeyword("_EMISSION");
            _fire.SetColor("_EmissionColor", new Color(1f, 0.20f, 0.02f) * 1.8f);

            _rune.globalIlluminationFlags = _fire.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        static void Build(string name, System.Action<Transform> make)
        {
            var root = new GameObject(name);
            _path = null;
            try { make(root.transform); PrefabUtility.SaveAsPrefabAsset(root, Dir + name + ".prefab"); }
            finally { Object.DestroyImmediate(root); }
        }

        // ── 1. the Undead Berserker: hunched, horned, bare ─────────────────

        static void Berserker(Transform root)
        {
            var body = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Reaver + "BarrowReaver.prefab"), root);
            body.name = "Body";
            foreach (var s in body.GetComponent<BoundVisual>().sets)
                foreach (var p in s.pieces)
                {
                    if (p == null) continue;
                    bool damage = s.binding == "ThornedIron";
                    bool tank = s.binding == "GravePlate";
                    if (!damage && !tank) { Object.DestroyImmediate(p); continue; }
                    p.SetActive(true);
                    p.name = (damage ? "Damage|" : "Tank|") + p.name;
                }
            Still(body);
            foreach (var t in body.GetComponentsInChildren<Transform>(true))
                if (t != null && (t.name.Contains("Cape") || t.name == "Barrier")) Object.DestroyImmediate(t.gameObject);

            // Bent double under its own shoulders, knees folded, arms hanging wide.
            Turn(body, "Spine_01", Vector3.right, 24f);
            Turn(body, "Spine_02", Vector3.right, 18f);
            Turn(body, "Neck", Vector3.right, -14f);
            Turn(body, "Head", Vector3.right, -16f);
            foreach (int s in new[] { -1, 1 })
            {
                string side = s > 0 ? "R" : "L";
                Turn(body, "UpperLeg_" + side, Vector3.right, -34f);
                Turn(body, "UpperLeg_" + side, Vector3.forward, s * 12f);
                Turn(body, "LowerLeg_" + side, Vector3.right, 48f);
                Turn(body, "Ankle_" + side, Vector3.right, -14f);
                Turn(body, "Ankle_" + side, Vector3.forward, s * -12f);
                Turn(body, "Shoulder_" + side, Vector3.forward, s * -44f);
                Turn(body, "Shoulder_" + side, Vector3.right, -22f);
                Turn(body, "Elbow_" + side, Vector3.up, s * -38f);
            }
            float low = Mathf.Min(Bone(body, "Ankle_L").position.y, Bone(body, "Ankle_R").position.y);
            body.transform.position += Vector3.down * (low - 0.2f);

            var hips = Bone(body, "Hips");
            for (int i = -1; i <= 1; i++)
            {
                Box(hips, hips.position + new Vector3(i * 0.20f, -0.55f, 0.42f), new Vector3(-8f, 0f, i * 4f), new Vector3(0.22f, 1.0f, 0.04f), _cloth);
                Box(hips, hips.position + new Vector3(i * 0.20f, -0.55f, -0.40f), new Vector3(14f, 0f, i * 4f), new Vector3(0.22f, 1.0f, 0.04f), _cloth);
            }
            // Bone spines down the bent back: the highest thing on it.
            var back = Bone(body, "Spine_03");
            for (int i = 0; i < 4; i++)
                Spike(back, back.position + new Vector3(0f, 0.10f - i * 0.20f, -0.34f - i * 0.10f), new Vector3(-50f - i * 10f, 0f, 0f), 1.35f - i * 0.2f, 0.22f, _bone);

            _path = "Damage";
            foreach (int s in new[] { -1, 1 })
            {
                var grip = Bone(body, s > 0 ? "Hand_R" : "Hand_L");
                var shaft = new Vector3(s * 0.75f, 0.62f, 0.35f).normalized;
                var edge = Vector3.ProjectOnPlane(new Vector3(s * 0.4f, -0.9f, 0.2f), shaft).normalized;
                Kit(grip, K + "Weapons/K_SM_Wep_Axe_08.prefab", grip.position + shaft * 0.35f, Quaternion.LookRotation(edge, shaft).eulerAngles, 2.1f, _iron);
            }

            _path = "Tank";
            var hand = Bone(body, "Hand_L");
            var shield = hand.position + new Vector3(0.12f, 0.30f, 0.42f);
            Box(hand, shield, Vector3.zero, new Vector3(1.50f, 2.5f, 0.12f), _iron);
            foreach (int s in new[] { -1, 1 })
            {
                Box(hand, shield + new Vector3(s * 0.72f, 0f, 0.05f), Vector3.zero, new Vector3(0.14f, 2.7f, 0.2f), _bone);
                Box(hand, shield + new Vector3(0f, s * 0.95f, 0.05f), Vector3.zero, new Vector3(1.55f, 0.14f, 0.2f), _bone);
                Bar(hand, shield + new Vector3(s * 0.40f, -0.45f, 0.09f), new Vector3(0f, 0f, s * 24f), new Vector3(0.06f, 0.7f, 0.06f));
            }
            Face(hand, shield + new Vector3(0f, 0.1f, 0.12f), 0f, 2.4f);
            var right = Bone(body, "Hand_R");
            Kit(right, K + "Weapons/K_SM_Wep_Hammer_04.prefab", right.position, new Vector3(68f, 0f, 0f), 1.9f, _iron);
            body.transform.localPosition *= 1.18f;
            body.transform.localScale *= 1.18f;
        }

        // ── 2. the Arrow Engine: a fan of ten bows on a low carriage ──────

        /// <summary>Metres up the lower fan stands: clear of the carriage, so the bows read first.</summary>
        const float High = 3.0f;

        static void ArrowEngine(Transform root)
        {
            Box(root, new Vector3(0f, 0.95f, -0.5f), Vector3.zero, new Vector3(1.5f, 0.34f, 3.4f), _wood);
            Box(root, new Vector3(0f, 1.00f, 0.75f), Vector3.zero, new Vector3(3.7f, 0.30f, 0.7f), _iron);
            foreach (int s in new[] { -1, 1 })
            {
                Wheel(root, new Vector3(s * 1.15f, 0.8f, 0.55f), 0.80f, 0.20f, 0, 0f);
                Wheel(root, new Vector3(s * 1.05f, 0.65f, -1.7f), 0.65f, 0.18f, 0, 0f);
                Spike(root, new Vector3(s * 0.55f, 1.1f, -2.2f), new Vector3(-60f, s * 18f, 0f), 1.1f, 0.2f, _bone);
                Box(root, new Vector3(s * 0.78f, 0.85f, -0.6f), new Vector3(0f, 0f, s * 6f), new Vector3(0.05f, 0.85f, 1.5f), _cloth);
                // What draws the strings: a rib cage round a red heart.
                for (int i = 0; i < 4; i++)
                    Box(root, new Vector3(s * 0.46f, 1.55f, -0.2f - i * 0.45f), new Vector3(0f, 0f, s * -20f), new Vector3(0.10f, 1.05f, 0.12f), _bone);
            }
            Box(root, new Vector3(0f, 2.05f, -0.9f), Vector3.zero, new Vector3(0.5f, 0.12f, 1.9f), _iron);
            Bar(root, new Vector3(0f, 1.5f, -0.9f), new Vector3(0f, 45f, 0f), new Vector3(0.42f, 0.62f, 0.42f));
            Face(root, new Vector3(0f, 1.05f, 1.35f), 25f, 2.8f);

            var bolts = Part(root, "Loaded", Vector3.zero);
            Fan(root, bolts, 3.0f, High, 0.35f, 2.1f, 56f, 0.95f);

            _path = "Rate of fire";
            Fan(root, bolts, 2.5f, High + 1.9f, -0.95f, 1.8f, 50f, 0.8f);
            foreach (int s in new[] { -1, 1 })
                Box(root, new Vector3(s * 0.75f, 3.2f, -0.7f), new Vector3(-8f, 0f, s * -18f), new Vector3(0.18f, 3.6f, 0.18f), _iron);

            _path = "Bleed";
            Arrows(3.0f, High, 0.35f, 56f, (at, rot) =>
            {
                var tip = at + rot * new Vector3(0f, 0f, 1.15f);
                Spike(root, tip, (rot * Quaternion.Euler(90f, 0f, 0f)).eulerAngles, 0.85f, 0.32f, _iron);
                foreach (int s in new[] { -1, 1 })
                    Spike(root, tip + rot * new Vector3(s * 0.08f, 0f, 0.25f), (rot * Quaternion.Euler(0f, s * 145f, 0f) * Quaternion.Euler(90f, 0f, 0f)).eulerAngles, 0.42f, 0.14f, _iron);
                Bar(root, at + rot * new Vector3(0f, 0.04f, 0.75f), rot.eulerAngles, new Vector3(0.07f, 0.07f, 0.7f));
            });

            _path = "Fire";
            Arrows(3.0f, High, 0.35f, 56f, (at, rot) => Flame(root, at + rot * new Vector3(0f, 0f, 1.25f), 0.55f));
            foreach (int s in new[] { -1, 1 })
            {
                Kit(root, K + "Props/BattleGround/K_SM_Prop_Camp_Brazier_01.prefab", new Vector3(s * 1.0f, 1.15f, -1.5f), Vector3.zero, 2.0f, _iron);
                Flame(root, new Vector3(s * 1.0f, 2.0f, -1.5f), 1.2f);
            }
        }

        /// <summary>Where the ten bows of a fan stand, and which way each shoots.</summary>
        static void Arrows(float radius, float y, float z, float half, System.Action<Vector3, Quaternion> each)
        {
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.Lerp(-half, half, i / 9f), r = a * Mathf.Deg2Rad;
                each(new Vector3(Mathf.Sin(r) * radius, y + Mathf.Cos(r) * 0.55f, z + Mathf.Cos(r) * radius * 0.45f), Quaternion.Euler(-4f, a * 0.55f, 0f));
            }
        }

        static void Fan(Transform root, Transform bolts, float radius, float y, float z, float size, float half, float bolt)
        {
            int n = 0;
            Arrows(radius, y, z, half, (at, rot) =>
            {
                float a = Mathf.Lerp(-half, half, n++ / 9f);
                Kit(root, Bow, at, (rot * Quaternion.Euler(0f, 0f, -a * 0.45f)).eulerAngles, size, _bone);
                Kit(bolts, Bolt, at + rot * new Vector3(0f, 0f, 0.1f), rot.eulerAngles, bolt, _iron);
                Beam(root, new Vector3(at.x * 0.45f, y - 0.6f, z), at, 0.10f, _iron);
            });
        }

        // ── 3. the Chariot: long, low, two great bladed wheels ────────────

        static void Chariot(Transform root)
        {
            var axle = new Vector3(0f, 1.75f, -0.5f);
            Box(root, new Vector3(0f, 1.15f, 0.1f), new Vector3(3f, 0f, 0f), new Vector3(1.25f, 0.30f, 5.0f), _wood);
            Box(root, new Vector3(0f, 1.5f, 0.1f), new Vector3(3f, 0f, 0f), new Vector3(0.36f, 0.5f, 5.4f), _iron);
            Bar(root, new Vector3(0f, 1.75f, 1.0f), Vector3.zero, new Vector3(0.28f, 0.28f, 1.5f));
            Kit(root, K + "Props/K_SM_Prop_Animal_Head_Antler_01.prefab", new Vector3(0f, 1.95f, 2.35f), new Vector3(-30f, 0f, 0f), 1.6f, _bone);
            Face(root, new Vector3(0f, 1.2f, 2.85f), 25f, 4.0f);
            foreach (int s in new[] { -1, 1 })
            {
                var great = Wheel(root, axle + Vector3.right * s * 1.35f, 1.75f, 0.30f, 14, 0.42f);
                // Scythes on the hub.
                for (int i = 0; i < 3; i++)
                    Kit(great, Blade, axle + Vector3.right * s * 1.5f, (Quaternion.Euler(i * 120f, 0f, 0f) * Quaternion.Euler(0f, 0f, s * -72f)).eulerAngles, 1.25f, _iron);
                Wheel(root, new Vector3(s * 0.62f, 0.6f, 2.15f), 0.6f, 0.18f, 0, 0f);
                Box(root, new Vector3(s * 0.66f, 1.65f, -1.3f), new Vector3(0f, 0f, s * -14f), new Vector3(0.10f, 0.9f, 2.0f), _iron);
                Box(root, new Vector3(s * 0.60f, 1.0f, 1.2f), new Vector3(0f, 0f, s * 8f), new Vector3(0.05f, 0.8f, 1.1f), _cloth);
                for (int i = 0; i < 4; i++)
                    Box(root, new Vector3(s * 0.40f, 1.75f, 0.5f + i * 0.42f), new Vector3(0f, 0f, s * 26f), new Vector3(0.09f, 0.95f - i * 0.1f, 0.12f), _bone);
            }

            _path = "Buff";
            foreach (int s in new[] { -1, 1 })
            {
                Kit(root, Drum, new Vector3(s * 0.62f, 1.5f, -1.75f), new Vector3(-20f, s * 24f, 0f), 1.35f, _flesh);
                Cylinder(root, new Vector3(s * 0.75f, 3.4f, -2.5f), new Vector3(0f, 0f, s * -9f), 0.10f, 4.2f, _iron);
                Box(root, new Vector3(s * 1.05f, 4.4f, -2.5f), new Vector3(0f, 0f, s * -9f), new Vector3(1.15f, 2.1f, 0.06f), _cloth);
                Spike(root, new Vector3(s * 1.08f, 5.45f, -2.5f), new Vector3(0f, 0f, s * -9f), 0.7f, 0.2f, _bone);
            }

            _path = "Debuff";
            foreach (int s in new[] { -1, 1 })
            {
                var hang = new Vector3(s * 1.3f, 3.0f, -3.0f);
                Beam(root, new Vector3(s * 0.5f, 1.5f, -1.4f), hang + Vector3.up * 0.75f, 0.10f, _iron);
                Beam(root, hang + Vector3.up * 0.75f, hang, 0.05f, _iron);
                Kit(root, J + "Props/J_SM_Prop_Incense_Burner_02.prefab", hang + Vector3.down * 1.2f, Vector3.zero, 3.2f, _iron);
                Bar(root, hang + Vector3.down * 0.45f, Vector3.zero, new Vector3(0.5f, 0.18f, 0.5f));
                Smoke(root, hang);
            }
            Smoke(root, new Vector3(0f, 0.6f, -2.9f));

            _path = "Heavy cavalry";
            foreach (int s in new[] { -1, 1 })
            {
                var hub = axle + Vector3.right * s * 1.36f;
                for (int i = 0; i < 5; i++)
                    Box(root, hub + Quaternion.Euler(-70f + i * 35f, 0f, 0f) * new Vector3(0f, 2.15f, 0f), new Vector3(-70f + i * 35f, 0f, 0f), new Vector3(0.75f, 0.12f, 1.36f), _iron);
                for (int i = 0; i < 3; i++)
                    Spike(root, hub + Quaternion.Euler(-35f + i * 35f, 0f, 0f) * new Vector3(0f, 2.2f, 0f), new Vector3(-35f + i * 35f, 0f, s * -20f), 0.8f, 0.24f, _iron);
                Box(root, new Vector3(s * 0.55f, 2.2f, 0.9f), new Vector3(8f, 0f, s * -38f), new Vector3(0.10f, 0.95f, 2.6f), _iron);
                Box(root, new Vector3(s * 0.62f, 1.2f, 3.15f), new Vector3(0f, s * -38f, 0f), new Vector3(0.14f, 1.5f, 1.7f), _iron);
            }
            Spike(root, new Vector3(0f, 1.2f, 3.6f), new Vector3(90f, 0f, 0f), 1.7f, 0.6f, _iron);
        }

        // ── 4. the Siege Engine: tall, one throwing arm ending in a claw ──

        static void SiegeEngine(Transform root)
        {
            var frame = Kit(root, Siege + "K_SM_Wep_Trebuchet_01.prefab", new Vector3(0f, 0.55f, 0f), Vector3.zero, 1f, _wood);
            if (frame == null) return;
            var arm = Bone(frame, "SM_Wep_Trebuchet_Arm_01");
            var weight = Bone(frame, "SM_Wep_Trebuchet_Weight_01");
            Object.DestroyImmediate(Bone(frame, "SM_Wep_Trebuchet_Bucket_01").gameObject);
            arm.rotation = Quaternion.Euler(50f, 0f, 0f);
            arm.localScale = new Vector3(1.15f, 1.15f, 0.66f);
            weight.rotation = Quaternion.identity;
            arm.GetComponent<Renderer>().sharedMaterial = _bone;
            foreach (var r in weight.GetComponentsInChildren<Renderer>()) r.sharedMaterial = _iron;
            foreach (int s in new[] { -1, 1 })
            {
                Wheel(root, new Vector3(s * 1.9f, 1.0f, 1.5f), 1.0f, 0.30f, 0, 0f);
                Wheel(root, new Vector3(s * 1.9f, 1.0f, -2.6f), 1.0f, 0.30f, 0, 0f);
                // Bone horns on the uprights, runes down them, cloth at the sides.
                Spike(root, new Vector3(s * 0.95f, 5.1f, 0f), new Vector3(0f, 0f, s * -28f), 1.9f, 0.42f, _bone);
                Bar(root, new Vector3(s * 1.15f, 3.4f, 0.32f), new Vector3(0f, 0f, s * 9f), new Vector3(0.10f, 2.0f, 0.10f));
                Box(root, new Vector3(s * 1.35f, 2.4f, -1.2f), new Vector3(0f, 0f, s * 8f), new Vector3(0.06f, 1.7f, 1.5f), _cloth);
            }
            var wb = BoundsOf(weight.gameObject);
            foreach (float a in new[] { 45f, -45f })
                Bar(root, wb.center + Vector3.forward * (wb.extents.z + 0.02f), new Vector3(0f, 0f, a), new Vector3(0.95f, 0.12f, 0.12f));
            Face(root, new Vector3(0f, 1.0f, 2.75f), 25f, 5.0f);

            // The claw at the end of the arm, open upward. Arm, claw and load swing as one.
            var tip = arm.TransformPoint(new Vector3(0f, 0.15f, -8.6f));
            var swing = Part(root, "Arm", arm.position);
            arm.SetParent(swing, true);
            _pieces?.Add(arm.gameObject);
            for (int i = 0; i < 5; i++)
            {
                var away = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward;
                var knuckle = tip + away * 0.95f + Vector3.up * 0.45f;
                Beam(swing, tip, knuckle, 0.24f, _bone);
                Spike(swing, knuckle, Quaternion.FromToRotation(Vector3.up, (Vector3.up * 1.5f - away * 0.25f).normalized).eulerAngles, 1.35f, 0.28f, _bone);
            }

            _path = "Plain";
            Boulder(swing, tip + Vector3.up * 1.1f, 2.8f, 1.7f);

            _path = "Walls";
            Boulder(swing, tip + Vector3.up * 1.35f, 3.9f, 2.45f);

            _path = "Armies";
            for (int i = 0; i < 6; i++)
            {
                var at = tip + (i == 5 ? Vector3.up * 1.7f : Vector3.up * 0.95f + Quaternion.Euler(0f, i * 72f + 36f, 0f) * Vector3.forward * 0.62f);
                Kit(swing, Rock, at, new Vector3(i * 50f, i * 70f, 0f), 1.25f, _stone);
                Flame(swing, at + Vector3.up * 0.1f, 1.3f);
            }
        }

        // ── 5. the Special Giant: upright, robed, crowned; it borrows ──────

        static void BorrowerGiant(Transform root)
        {
            const float scale = 3.7f;
            var rig = LegionarySpearmanAuthor.Character(G + "Characters/SM_Gen_Chr_Charred_01.prefab", "Body", root, null, true);
            foreach (var r in rig.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = _flesh;
            Still(rig);
            foreach (int s in new[] { -1, 1 })
            {
                Turn(rig, "Shoulder_" + (s > 0 ? "R" : "L"), Vector3.forward, s * -58f);
                Turn(rig, "Elbow_" + (s > 0 ? "R" : "L"), Vector3.right, -32f);
            }
            Bone(rig, "Spine_03").localScale = Vector3.one * 1.18f;
            Bone(rig, "Neck").localScale = Vector3.one / 1.18f;
            rig.transform.localScale = Vector3.one * scale;

            // The robe: long panels from waist to ground, no legs to be seen.
            var hips = Bone(rig, "Hips").position;
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < 14; i++)
                {
                    var dir = Quaternion.Euler(0f, (i + ring * 0.5f) * 360f / 14f, 0f) * Vector3.forward;
                    float wide = 1.30f - ring * 0.2f;
                    var top = new Vector3(dir.x * 0.62f, hips.y + 0.3f, dir.z * 0.46f);
                    var hem = new Vector3(dir.x * wide, ring == 0 ? 0.05f : 1.1f, dir.z * (wide - 0.1f));
                    var rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(dir, (top - hem).normalized), top - hem);
                    Make("Robe", Cube, root, (top + hem) * 0.5f, rot.eulerAngles, new Vector3(0.58f, Vector3.Distance(top, hem), 0.07f), ring == 0 ? _wood : _iron);
                }
            Box(root, hips + Vector3.up * 0.3f, Vector3.zero, new Vector3(1.45f, 0.26f, 1.1f), _iron);
            Box(root, new Vector3(0f, hips.y - 1.0f, 1.12f), new Vector3(-15f, 0f, 0f), new Vector3(0.62f, 2.6f, 0.07f), _cloth);
            Box(root, new Vector3(0f, hips.y + 0.2f, -1.05f), new Vector3(13f, 0f, 0f), new Vector3(1.7f, 4.8f, 0.08f), _cloth);

            var chest = Bone(rig, "Spine_03").position;
            foreach (int s in new[] { -1, 1 })
            {
                var sh = Bone(rig, s > 0 ? "Shoulder_R" : "Shoulder_L").position;
                for (int i = 0; i < 3; i++)
                    Box(root, sh + new Vector3(s * (0.02f + i * 0.20f), 0.36f - i * 0.16f, 0f), new Vector3(0f, 0f, s * (-14f - i * 16f)), new Vector3(0.62f, 0.12f, 1.05f - i * 0.12f), _iron);
                Bar(root, chest + new Vector3(s * 0.14f, 0.05f, 0.60f), new Vector3(0f, 0f, s * 20f), new Vector3(0.08f, 0.75f, 0.10f));
            }
            // A blank iron face under a crown of swords.
            var face = Bone(rig, "Head").position + new Vector3(0f, 0.42f, 0.05f);
            Box(root, face + new Vector3(0f, -0.10f, 0.38f), new Vector3(-14f, 0f, 0f), new Vector3(0.66f, 1.05f, 0.12f), _iron);
            Bar(root, face + new Vector3(0f, 0.08f, 0.44f), new Vector3(-14f, 0f, 0f), new Vector3(0.50f, 0.12f, 0.08f));
            Bar(root, face + new Vector3(0f, -0.22f, 0.50f), new Vector3(-14f, 0f, 0f), new Vector3(0.11f, 0.60f, 0.08f));
            Cylinder(root, face + Vector3.up * 0.22f, Vector3.zero, 0.80f, 0.16f, _iron);
            for (int i = 0; i < 9; i++)
            {
                var dir = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward;
                var rot = Quaternion.FromToRotation(Vector3.up, (Vector3.up + dir * 0.24f).normalized) * Quaternion.Euler(0f, i * 40f + 90f, 0f);
                var b = Kit(root, Blade, face + dir * 0.37f + Vector3.up * 0.12f, rot.eulerAngles, 1f, _iron);
                b.transform.localScale = new Vector3(2.4f, i % 2 == 0 ? 1.6f : 1.05f, 2.4f);
            }

            var hand = Bone(rig, "Hand_R").position;
            var left = Bone(rig, "Hand_L").position;

            _path = "Axes";
            BigAxe(root, hand, 1);
            BigAxe(root, left, -1);

            _path = "Bows";
            for (int i = 0; i < 10; i++)
            {
                var rot = Quaternion.Euler(0f, 0f, -Mathf.Lerp(-74f, 74f, i / 9f));
                var at = new Vector3(0f, 4.7f, -0.95f) + rot * Vector3.up * 2.7f;
                Beam(root, new Vector3(0f, 4.4f, -0.95f), at, 0.10f, _iron);
                Kit(root, Bow, at, rot.eulerAngles, 2.0f, _bone);
                Kit(root, Bolt, at, Vector3.zero, 1.0f, _iron);
            }

            _path = "Drums";
            foreach (int s in new[] { -1, 1 })
            {
                Kit(root, Drum, new Vector3(s * 1.15f, hips.y - 1.0f, 0.55f), new Vector3(-15f, s * 25f, 0f), 1.5f, _flesh);
                Cylinder(root, new Vector3(s * 1.0f, 6.2f, -0.95f), new Vector3(0f, 0f, s * -10f), 0.12f, 4.6f, _iron);
                Box(root, new Vector3(s * 1.95f, 7.3f, -0.95f), new Vector3(0f, 0f, s * -10f), new Vector3(1.3f, 2.2f, 0.06f), _cloth);
            }

            _path = "Boulder";
            var stone = hand + new Vector3(0.5f, -0.9f, 0.5f);
            Boulder(root, stone, 3.4f, 2.15f);
            Beam(root, hand, stone + Vector3.up * 0.4f, 0.14f, _iron);

            _path = "Rebuke";
            for (int i = 0; i < 10; i++)
            {
                float a = (i * 25f - 22.5f) * Mathf.Deg2Rad;
                Bar(root, face + new Vector3(Mathf.Cos(a) * 1.75f, Mathf.Sin(a) * 1.75f, -0.8f), new Vector3(0f, 0f, i * 25f - 22.5f), new Vector3(0.20f, 0.62f, 0.20f));
            }
        }

        // ── shared parts ──────────────────────────────────────────────────

        /// <summary>An iron-shod wheel, with spikes round the tread when asked.</summary>
        static Transform Wheel(Transform body, Vector3 at, float radius, float width, int spikes, float spike)
        {
            var root = Part(body, "Wheel_" + radius.ToString(System.Globalization.CultureInfo.InvariantCulture), at);
            const int n = 16;
            float chord = 2f * radius * Mathf.Tan(Mathf.PI / n) * 1.04f;
            for (int i = 0; i < n; i++)
            {
                var q = Quaternion.Euler(i * 360f / n, 0f, 0f);
                Box(root, at + q * new Vector3(0f, radius * 0.93f, 0f), q.eulerAngles, new Vector3(width, radius * 0.14f, chord), _iron);
                if (i % 2 == 0)
                    Box(root, at + q * new Vector3(0f, radius * 0.48f, 0f), q.eulerAngles, new Vector3(width * 0.5f, radius * 0.9f, radius * 0.10f), _wood);
            }
            Cylinder(root, at, new Vector3(0f, 0f, 90f), radius * 0.42f, width * 1.6f, _iron);
            for (int i = 0; i < spikes; i++)
            {
                var q = Quaternion.Euler((i + 0.5f) * 360f / spikes, 0f, 0f);
                Spike(root, at + q * new Vector3(0f, radius * 0.95f, 0f), q.eulerAngles, spike, 0.2f, _iron);
            }
            return root;
        }

        /// <summary>An empty that moves on its own at runtime; what hangs on it is merged apart.</summary>
        static Transform Part(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.position = at;
            return t;
        }

        static void BigAxe(Transform root, Vector3 grip, int s)
        {
            var shaft = new Vector3(s * 0.45f, 0.75f, 0.5f).normalized;
            var edge = Vector3.ProjectOnPlane(new Vector3(s * 0.8f, -0.5f, 0.2f), shaft).normalized;
            Kit(root, K + "Weapons/K_SM_Wep_Axe_08.prefab", grip + shaft * 0.4f, Quaternion.LookRotation(edge, shaft).eulerAngles, 3.0f, _iron);
        }

        /// <summary>A great skull looking forward and <paramref name="up"/> degrees up,
        /// with black sockets and red eyes: the kit skull's own features are painted on.</summary>
        static void Face(Transform parent, Vector3 at, float up, float scale)
        {
            Kit(parent, Skull, at, new Vector3(-up, 0f, 0f), scale, _bone);
            var b = AssetDatabase.LoadAssetAtPath<GameObject>(Skull).GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
            var q = Quaternion.Euler(-up, 0f, 0f);
            Vector3 On(float x, float y, float z) => at + q * (scale * (b.center + new Vector3(b.extents.x * x, b.extents.y * y, b.extents.z * z)));
            Vector3 Size(float x, float y, float z) => scale * new Vector3(b.extents.x * x, b.extents.y * y, b.extents.z * z);
            foreach (int s in new[] { -1, 1 })
            {
                Box(parent, On(s * 0.42f, 0.08f, 0.82f), new Vector3(-up, 0f, s * 14f), Size(0.60f, 0.42f, 0.5f), _iron);
                Bar(parent, On(s * 0.40f, 0.06f, 1.04f), new Vector3(-up, 0f, s * 14f), Size(0.32f, 0.16f, 0.16f));
            }
            Box(parent, On(0f, -0.36f, 0.88f), new Vector3(-up, 0f, 45f), Size(0.24f, 0.24f, 0.4f), _iron);
        }

        /// <summary>A rune-banded stone.</summary>
        static void Boulder(Transform parent, Vector3 at, float scale, float band)
        {
            Kit(parent, Rock, at, new Vector3(20f, 40f, 0f), scale, _stone);
            for (int i = 0; i < 3; i++) Bar(parent, at, new Vector3(i * 60f, 25f, 0f), new Vector3(0.14f, band, 0.14f));
        }

        static void Flame(Transform parent, Vector3 at, float size)
        {
            for (int i = 0; i < 4; i++)
            {
                var q = Quaternion.Euler(0f, i * 90f + 20f, 0f) * Quaternion.Euler(i == 0 ? 0f : 24f, 0f, 0f);
                Spike(parent, at, q.eulerAngles, size * (i == 0 ? 1f : 0.65f), size * 0.36f, _fire);
            }
        }

        /// <summary>Heavy dark smoke that trails behind.</summary>
        static void Smoke(Transform parent, Vector3 at)
        {
            var go = new GameObject(Name("Smoke"), typeof(ParticleSystem));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var p = go.GetComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
            m.startSpeed = 0.3f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.9f, 1.9f);
            m.startColor = new Color(0.10f, 0.05f, 0.07f, 0.55f);
            var e = p.emission; e.rateOverTime = 16f;
            var s = p.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 0.3f;
            var v = p.velocityOverLifetime; v.enabled = true;
            v.x = new ParticleSystem.MinMaxCurve(0f); v.y = new ParticleSystem.MinMaxCurve(0.1f); v.z = new ParticleSystem.MinMaxCurve(-1.3f);
            string path = Dir + "LineupSmoke.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")), path);
            mat.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
            mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            _pieces?.Add(go);
        }

        static string Name(string n) => _path == null ? n : _path + "|" + n;

        static Transform Bone(GameObject rig, string n) => LegionarySpearmanAuthor.Bone(rig, n, _log);

        /// <summary>Strip everything that moves or drives it: these are posed models.</summary>
        static void Still(GameObject rig)
        {
            foreach (var c in rig.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(c);
            foreach (var c in rig.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(c);
            foreach (var c in rig.GetComponentsInChildren<ParticleSystem>(true)) Object.DestroyImmediate(c.gameObject);
            foreach (var c in rig.GetComponentsInChildren<LineRenderer>(true)) Object.DestroyImmediate(c.gameObject);
        }

        /// <summary>Turn a bone about an axis of the world, its children with it.</summary>
        static void Turn(GameObject rig, string bone, Vector3 axis, float degrees)
        {
            var b = Bone(rig, bone);
            if (b != null) b.rotation = Quaternion.AngleAxis(degrees, axis) * b.rotation;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static GameObject Kit(Transform parent, string prefab, Vector3 pos, Vector3 euler, float scale, Material m)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefab) == null) { _log.AppendLine("MISSING " + prefab); return null; }
            var go = LegionarySpearmanAuthor.Attach(prefab, Name(Path.GetFileNameWithoutExtension(prefab)), parent, Vector3.zero, Vector3.zero, m);
            Place(go.transform, pos, euler, Vector3.one * scale);
            _pieces?.Add(go);
            return go;
        }

        /// <summary>World position, rotation and size, whatever the parent's scale.</summary>
        static void Place(Transform t, Vector3 pos, Vector3 euler, Vector3 size)
        {
            t.SetPositionAndRotation(pos, Quaternion.Euler(euler));
            t.localScale = size / Mathf.Max(0.0001f, t.parent != null ? t.parent.lossyScale.x : 1f);
        }

        static void Make(string name, Mesh mesh, Transform parent, Vector3 pos, Vector3 euler, Vector3 size, Material m)
        {
            var go = new GameObject(Name(name), typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            go.transform.SetParent(parent, false);
            Place(go.transform, pos, euler, size);
            _pieces?.Add(go);
        }

        static Mesh Cube => Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        static Mesh Tube => Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
        static Mesh Cone => AssetDatabase.LoadAssetAtPath<Mesh>(Reaver + "BarrowSpike.asset");

        static void Box(Transform p, Vector3 pos, Vector3 euler, Vector3 size, Material m) => Make("Plate", Cube, p, pos, euler, size, m);
        static void Bar(Transform p, Vector3 pos, Vector3 euler, Vector3 size) => Make("Rune", Cube, p, pos, euler, size, _rune);
        static void Spike(Transform p, Vector3 pos, Vector3 euler, float length, float width, Material m) => Make("Spike", Cone, p, pos, euler, new Vector3(width, length, width), m);
        static void Cylinder(Transform p, Vector3 pos, Vector3 euler, float across, float length, Material m) => Make("Rod", Tube, p, pos, euler, new Vector3(across, length * 0.5f, across), m);
        static void Beam(Transform p, Vector3 a, Vector3 b, float thick, Material m)
            => Make("Beam", Cube, p, (a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, (b - a).normalized).eulerAngles, new Vector3(thick, Vector3.Distance(a, b), thick), m);

        static Material Mat(string name, Color c, float smooth)
        {
            string path = Dir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
