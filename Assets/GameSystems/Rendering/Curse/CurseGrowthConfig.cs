using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// What stands on cursed ground and how thickly, for <see cref="CurseGrowth"/>
    /// (Art_Direction.md § 6.6). The asset is CurseGrowth.asset, beside
    /// CurseGrowth.cs; the meshes and the material are filled in by
    /// Waning Border > Art > Curse Crystal: Import Kit. No field initialisers:
    /// the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Curse Growth", fileName = "CurseGrowth")]
    public sealed class CurseGrowthConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>A thing of the map, and the crystal that breaks out of it.</summary>
        [System.Serializable]
        public struct Overgrowth
        {
            public Mesh of;
            public Mesh growth;
        }

        /// <summary>TWB/Curse/Crystal, with GPU instancing on.</summary>
        public Material material;

        // -- Meshes (Curse Growth.fbx; roots at the origin, y up, metres) --
        /// <summary>Tall blades: what grass turns into.</summary>
        public Mesh[] blades;
        /// <summary>Low shards for bare ground and water.</summary>
        public Mesh[] shards;
        /// <summary>Shards of the edge; they lean along +z, which is turned out of the curse.</summary>
        public Mesh[] teeth;
        /// <summary>Big clusters, only where nobody can walk.</summary>
        public Mesh[] spires;
        /// <summary>For each rock and shrub of a map's kit, its own crystal, in the same space.</summary>
        public Overgrowth[] overgrowth;

        // -- How thickly (a jittered grid: metres between spots, and the share of them planted) --
        public float bladeSpacing;
        public float bladeShare;
        /// <summary>Metres from one drift of tall blades to the next.</summary>
        public float bladeDrift;
        /// <summary>Times the mesh's own size: between the drifts, and in the middle of one.</summary>
        public Vector2 bladeWidth;
        public Vector2 bladeHeight;
        public float shardSpacing;
        public float shardShare;
        public Vector2 shardSize;
        public float spireSpacing;
        public float spireShare;
        public Vector2 spireSize;
        /// <summary>Shards of the edge: times their own size.</summary>
        public float toothSize;

        /// <summary>Everything is sunk this far into the ground, metres.</summary>
        public float sink;
        /// <summary>Overgrowth and spires cast shadows; the small crystal never does.</summary>
        public bool bigCastShadows;
    }
}
