// SpanBridges.cs
// EDITOR-ONLY: the WALKING half of a map's bridges, from the decks.json that
// tools/maps/spankit.py writes (docs/Design/Maps/Stillspan.md, 2026-12-25).
//
// A deck arrives as its joints, points along the middle of its walking surface;
// between two of them it is straight. Each stretch becomes one box, invisible,
// whose TOP is the surface units walk on: BridgeSurface reads the box from its
// mesh, and its collider is what a click on the bridge hits. What the bridge
// looks like is another object's business (the map's dressing pass), so the
// stone can be remodelled without moving a single step of anybody's way.
//
// Every deck is its own BridgeSurface, marked as an overpass: that is what
// switches the map to the planner that keeps the two levels apart
// (Navigation/Grid/NavDeckNodes.cs).

using System.IO;
using System.Text;
using TheWaningBorder.World.Terrain;
using UnityEditor;
using UnityEngine;

namespace TheWaningBorder.Core.Maps.EditorTools
{
    public static class SpanBridges
    {
        public const string RootName = "Bridges Walk";

        /// <summary>Thickness of a walking box: more than anybody could step
        /// through in one tick, less than the stone that stands in for it.</summary>
        private const float Thick = 0.5f;

        [System.Serializable] public class Deck
        {
            public string name;
            public int copy;
            public float halfWidth;
            /// <summary>How far along it (m from its first joint) it passes over a lower way.</summary>
            public float[] over;
            /// <summary>x, y, z of every joint.</summary>
            public float[] joints;
            /// <summary>Where its arches meet, m from the first joint.</summary>
            public float[] stations;
        }

        [System.Serializable] public class Decks { public float overlap, lift; public Deck[] decks; }

        public static Decks Load(string plan)
        {
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), plan, "decks.json");
            return File.Exists(path) ? JsonUtility.FromJson<Decks>(File.ReadAllText(path)) : null;
        }

        /// <summary>Build the walking boxes of every deck as a prefab and return it.
        /// With <paramref name="show"/> they are drawn in it, to look at a map before
        /// it has its bridges' stone.</summary>
        public static GameObject Build(Decks plan, string prefabPath, StringBuilder report, Material show = null)
        {
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var root = new GameObject(RootName);
            int boxes = 0;
            float length = 0f;
            foreach (var d in plan.decks)
            {
                var deck = new GameObject($"{d.name} {d.copy + 1}");
                deck.transform.SetParent(root.transform, false);
                for (int i = 0; i + 5 < d.joints.Length; i += 3)
                {
                    var a = new Vector3(d.joints[i], d.joints[i + 1], d.joints[i + 2]);
                    var b = new Vector3(d.joints[i + 3], d.joints[i + 4], d.joints[i + 5]);
                    var turn = Quaternion.LookRotation(b - a, Vector3.up);
                    var box = new GameObject("Walk");
                    box.transform.SetParent(deck.transform, false);
                    box.transform.SetPositionAndRotation((a + b) * 0.5f - turn * Vector3.up * (Thick * 0.5f), turn);
                    box.transform.localScale = new Vector3(2f * d.halfWidth, Thick, (b - a).magnitude);
                    box.AddComponent<MeshFilter>().sharedMesh = cube;
                    box.AddComponent<BoxCollider>();
                    if (show != null) box.AddComponent<MeshRenderer>().sharedMaterial = show;
                    boxes++;
                    length += (b - a).magnitude;
                }
                deck.AddComponent<BridgeSurface>().overpass = true;
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            report.AppendLine($"bridges: {plan.decks.Length} decks of {boxes} walking boxes, {length:0} m");
            return prefab;
        }
    }
}
