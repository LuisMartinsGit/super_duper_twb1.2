// SiegeKit.cs
// The Synty ballista (Ballista.prefab), an upgrade at a time: plank armour on
// the frame, iron, then studded with veilstone, then spiked and gilt
// (UnitAgeKit.quivers). The emplaced ballista in play is the painted one
// (PaintedBuildingPass); this prefab is what the old wall section still names,
// so the SO is left alone.
//
// The Siege Yard's own engines - Battering Ram, Catapult and Cannon - are
// modelled in Blender since 2026-12-26: AlanthorSiegeAuthor.
//
//   Waning Border > Art > Units > Author Synty Ballista
//   Waning Border > Art > Units > Render Synty Ballista   (Temp/siege/)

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
        const string Yard = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/SiegeYard/Units/";
        const string BallistaDir = "Assets/GameData/TechTree/Civs/Alanthor/Buildings/BallistaEmplacement/Units/EmplacedBallista/";
        const string MatDir = Yard + "Materials/";
        static readonly string[] PlatingTechs = { "IronPlating", "VeilstonePlating", "ReinforcedPlating" };

        static string Find(string name)
        {
            var guid = AssetDatabase.FindAssets(name + " t:Prefab").FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == name);
            if (guid == null) throw new Exception("[SiegeKit] no prefab " + name);
            return AssetDatabase.GUIDToAssetPath(guid);
        }

        // ── Materials ─────────────────────────────────────────────────────

        static Material _iron, _gilt, _veil;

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

        // ── The ballista ──────────────────────────────────────────────────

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

        [MenuItem("Waning Border/Art/Units/Author Synty Ballista")]
        public static void Author()
        {
            Materials();
            var go = Ballista();
            try { PrefabUtility.SaveAsPrefabAsset(go, BallistaDir + "Ballista.prefab"); }
            finally { Object.DestroyImmediate(go); }
            AssetDatabase.SaveAssets();
        }

        /// <summary>It bare, then with each plating (Temp/siege/ballista.png).</summary>
        [MenuItem("Waning Border/Art/Units/Render Synty Ballista")]
        public static void Render()
        {
            Directory.CreateDirectory("Temp/siege");
            var list = new List<Func<GameObject>>();
            for (int plating = 0; plating <= 3; plating++)
            {
                int tier = plating;
                list.Add(() =>
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(BallistaDir + "Ballista.prefab"));
                    go.GetComponent<UnitAgeKit>().Apply(true, 1, 0, 0, instant: true, quiver: tier);
                    if (go.TryGetComponent<UnitPlayerColor>(out var colour)) colour.Apply(new Color(0.15f, 0.35f, 0.95f));
                    return go;
                });
            }
            InfantryKit.RowShot("Temp/siege/ballista.png", list.ToArray());
        }
    }
}
