// ResourceNodeSet.cs
// One land's resource nodes (docs/Design/Art_Direction.md § 6.7): four supplies,
// four irons, four veilstones and the ground they stand on, in clear weather.
// Lives in Resources/ResourceNodes/<Land>.asset and is loaded with the first node
// of a map that lies in that land. Made by Waning Border > Art > Resource Nodes.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public enum NodeKind { Supplies, Iron, Veilstone }

    /// <summary>The lands the painted nodes are made for. The order is saved in assets: add at the end.</summary>
    public enum NodeLand { Savannah, Forest, Citadel, Volcano }

    /// <summary>The order is saved in assets: add at the end.</summary>
    public enum NodeWeather { Clear, Rain, Snow, Dust, Ash }

    public sealed class ResourceNodeSet : ScriptableObject
    {
        /// <summary>The versions of each, A to D.</summary>
        public Mesh[] supplies, iron, veilstone;
        public Material suppliesMaterial, ironMaterial, veilstoneMaterial;
        /// <summary>The ground under all of them: a sheet of four beds (TWBResourceBed.shader).</summary>
        public Material bedMaterial;

        public Mesh MeshOf(NodeKind kind, int version)
        {
            var all = kind == NodeKind.Supplies ? supplies : kind == NodeKind.Iron ? iron : veilstone;
            return all != null && all.Length > 0 ? all[version % all.Length] : null;
        }

        public Material MaterialOf(NodeKind kind) =>
            kind == NodeKind.Supplies ? suppliesMaterial : kind == NodeKind.Iron ? ironMaterial : veilstoneMaterial;
    }
}
