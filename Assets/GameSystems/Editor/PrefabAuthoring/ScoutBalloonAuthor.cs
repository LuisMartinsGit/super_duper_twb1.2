// ScoutBalloonAuthor.cs
// Builds the Runai Scout's balloon (docs/Design/Age_1_Runai.md § 6.7) from the files
// tools/blender/runai_units/balloon makes: its materials, the prefab its SO points at
// and its picture for the selection card.
//
//   Waning Border > Art > Units > Author Scouting Balloon     after a new export
//
// The prefab: ScoutBalloonView on the root; under it the Body that floats, whose origin
// is the floor of the basket, with the Basket and the Envelope, whose origin is its
// mouth (that is where it falls together when it is shot down); and the Rope, one metre
// pointing up, which the view stretches down to the ground where it hangs. One sheet for
// all of it, of which every player has a copy in his colour (UnitPlayerColor).

using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Rendering;
using Object = UnityEngine.Object;
using R = TheWaningBorder.EditorTools.RiderAndWorkerAuthor;
using S = TheWaningBorder.EditorTools.ScoutModelAuthor;

namespace TheWaningBorder.EditorTools
{
    public static class ScoutBalloonAuthor
    {
        const string Dir = "Assets/GameData/TechTree/Civs/Runai/Buildings/Fortress/Units/Scout/Balloon/";
        const string Sheet = Dir + "Art/ScoutBalloon", Prefab = Dir + "ScoutBalloon.prefab", So = Dir + "ScoutBalloon.asset";
        const string Picture = "Assets/Resources/UI/Icons/Units/Runai_ScoutBalloon_L0.png", Temp = "Temp/balloon/";
        const string SunStone = "SunStone";

        [MenuItem("Waning Border/Art/Units/Author Scouting Balloon")]
        public static void Author()
        {
            var log = new StringBuilder();
            try
            {
                ImportSheets();
                var saved = Build(log);
                Pictures(saved);
                AssetDatabase.SaveAssets();
                log.AppendLine("done");
            }
            catch (Exception e) { log.AppendLine("FAILED " + e); Debug.LogException(e); }
            Directory.CreateDirectory(Temp);
            File.WriteAllText(Temp + "author.txt", log.ToString());
            Debug.Log("[ScoutBalloonAuthor]\n" + log);
            EditorUtility.RequestScriptReload();                // UnitPlayerColor still keeps the dyed copies of the old textures
        }

        static void ImportSheets()
        {
            // Its copies are printed at 512 (UnitPlayerColor); the bumps and what is silver are read as they are.
            R.Sheet(Sheet + "_Albedo.png", true, false, 1024); R.Sheet(Sheet + "_Emission.png", true, false, 1024);
            R.Sheet(Sheet + "_Cloth.png", false, true, 1024); R.Sheet(Sheet + "_Mask.png", false, true, 512);
            R.BumpSheet(Sheet + "_Normal.png", 1024);
        }

        /// <summary>The stone that lifts it: the light of a window.</summary>
        static Material Stone()
        {
            var m = S.Mat(Dir + "Art/" + SunStone + ".mat", "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", new Color(0.95f, 0.70f, 0.36f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.55f);
            m.SetColor("_EmissionColor", EmissiveLadder.Window);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return S.Save(m);
        }

        static GameObject Build(StringBuilder log)
        {
            var model = R.Plain(Sheet + ".fbx");
            model.importTangents = ModelImporterTangents.CalculateMikk;
            model.animationType = ModelImporterAnimationType.None;
            model.importAnimation = false;
            model.preserveHierarchy = true;
            var places = R.Places(model);
            Material cloth = R.Painted(Sheet, true, true), stone = Stone(), dye = R.Dye(Sheet);
            var parts = AssetDatabase.LoadAssetAtPath<GameObject>(Sheet + ".fbx").GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.name);

            // Made outside every scene: a plain new GameObject would start in the open one and leave it marked as changed.
            Transform Empty(string name, Transform under, params Type[] with)
            {
                var go = EditorUtility.CreateGameObjectWithHideFlags(name, HideFlags.HideAndDontSave, with);
                if (under != null) go.transform.SetParent(under, false);
                go.hideFlags = under != null ? HideFlags.None : HideFlags.HideAndDontSave;
                return go.transform;
            }
            Transform Piece(string name, Transform under, bool shadow)
            {
                var from = parts[name];
                var t = Empty(name, under, typeof(MeshFilter), typeof(MeshRenderer));
                t.localPosition = from.transform.localPosition;
                if (Quaternion.Angle(from.transform.localRotation, Quaternion.identity) > 0.1f || (from.transform.lossyScale - Vector3.one).magnitude > 1e-3f)
                    throw new InvalidOperationException(name + " came in turned or scaled: " + from.transform.localRotation.eulerAngles + " " + from.transform.lossyScale);
                t.GetComponent<MeshFilter>().sharedMesh = from.sharedMesh;
                var r = t.GetComponent<MeshRenderer>();
                r.sharedMaterials = places[name].Select(p => p == SunStone ? stone : cloth).ToArray();
                r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                log.AppendLine($"{name}: {from.sharedMesh.vertexCount} vertices, {from.sharedMesh.triangles.Length / 3} triangles, at {t.localPosition}, {string.Join(" + ", places[name])}, box {from.sharedMesh.bounds}");
                return t;
            }

            var root = Empty("ScoutBalloon", null, typeof(ScoutBalloonView), typeof(UnitPlayerColor)).gameObject;
            try
            {
                var view = root.GetComponent<ScoutBalloonView>();
                view.body = Empty("Body", root.transform);
                Piece("Basket", view.body, true);
                view.envelope = Piece("Envelope", view.body, true);
                view.rope = Piece("Rope", root.transform, false);
                var colour = root.GetComponent<UnitPlayerColor>();
                colour.garmentMaterial = null;
                colour.garmentColors = Array.Empty<Color32>();
                colour.garmentTolerance = 0;
                colour.clothDye = null;
                colour.clothDyes = new[] { dye };

                root.hideFlags = HideFlags.None;
                var saved = PrefabUtility.SaveAsPrefabAsset(root, Prefab) ?? throw new InvalidOperationException("not saved: " + Prefab);
                var so = AssetDatabase.LoadMainAssetAtPath(So);
                var ser = new SerializedObject(so);
                ser.FindProperty("prefab").objectReferenceValue = saved;
                if (ser.ApplyModifiedPropertiesWithoutUndo()) { EditorUtility.SetDirty(so); log.AppendLine(so.name + ".asset updated"); }
                log.AppendLine("saved " + Prefab);
                return saved;
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>Its picture for the card, in no player's colour, and two to look at.</summary>
        static void Pictures(GameObject prefab)
        {
            Directory.CreateDirectory(Temp);
            GameObject Stand(Color player, bool rope)
            {
                var go = Object.Instantiate(prefab);
                go.hideFlags = HideFlags.HideAndDontSave;
                go.GetComponent<UnitPlayerColor>().Apply(player);
                go.transform.Find("Rope").gameObject.SetActive(rope);
                return go;
            }
            var one = Stand(new Color(0.78f, 0.74f, 0.66f), false);
            try
            {
                foreach (var r in one.GetComponentsInChildren<MeshRenderer>())
                {
                    // Made for the match's bright sun and grading; a button has neither.
                    var worn = r.sharedMaterials;
                    for (int i = 0; i < worn.Length; i++)
                    {
                        if (worn[i].name.StartsWith(SunStone)) continue;
                        worn[i] = new Material(worn[i]) { hideFlags = HideFlags.HideAndDontSave };
                        worn[i].SetColor("_BaseColor", worn[i].GetColor("_BaseColor") * 1.5f);
                        worn[i].SetColor("_EmissionColor", worn[i].GetColor("_EmissionColor") * 1.7f);
                    }
                    r.sharedMaterials = worn;
                }
                var b = LegionaryShot.BoundsOf(one);
                b.extents *= 0.94f;
                LegionaryShot.Shoot(b, 200f, 12f, 64, 64, Temp + "warm.png");
                LegionaryShot.Shoot(b, 200f, 12f, 256, 256, Picture, false, true);
            }
            finally { Object.DestroyImmediate(one); }
            var row = new GameObject("BalloonStage") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    var go = Stand(FactionColors.ColorPool[i], false);
                    go.transform.SetParent(row.transform, false);
                    go.transform.SetLocalPositionAndRotation(new Vector3(-i * 3f, 0f, 0f), Quaternion.Euler(0f, 25f + 40f * i, 0f));
                }
                LegionaryShot.Shoot(new Bounds(new Vector3(-4.5f, 2.4f, 0f), new Vector3(11.5f, 5.2f, 2f)), 180f, 12f, 1900, 900, Temp + "side.png", true);
                LegionaryShot.Shoot(new Bounds(new Vector3(-4.5f, 2.4f, 0f), new Vector3(11.5f, 5.2f, 2f)), 180f, 47f, 1900, 900, Temp + "above.png", true);
            }
            finally { Object.DestroyImmediate(row); }
            AssetDatabase.ImportAsset(Picture);
        }
    }
}
