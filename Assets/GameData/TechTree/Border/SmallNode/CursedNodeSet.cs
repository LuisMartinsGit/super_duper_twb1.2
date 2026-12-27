// CursedNodeSet.cs
// What the curse turns one land's resource nodes into (docs/Design/Art_Direction.md
// § 6.12): for every node of the land's ResourceNodeSet the same node, taken.
// Lives in Resources/ResourceNodes/Cursed <Land>.asset and is loaded with the first
// curse node of a map that lies in that land. Made by Waning Border > Art > Cursed Nodes.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class CursedNodeSet : ScriptableObject
    {
        [System.Serializable]
        public struct Model
        {
            public Mesh mesh;
            /// <summary>Where its heart hangs, in the model's own space.</summary>
            public Vector3 heart;
            /// <summary>The height the curse goes out from, right under the heart, and how tall the node was, metres.</summary>
            public float floor, top;
        }

        /// <summary>The versions of each, A to D, as the land's own.</summary>
        public Model[] supplies, iron, veilstone;
        /// <summary>The one heart they all have.</summary>
        public Mesh heart;
        public Material crystal, light;

        public Model[] Of(NodeKind kind) => kind == NodeKind.Supplies ? supplies : kind == NodeKind.Iron ? iron : veilstone;
    }
}
