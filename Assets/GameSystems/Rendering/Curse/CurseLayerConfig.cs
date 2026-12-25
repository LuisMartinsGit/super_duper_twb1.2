using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// The crystal layer over cursed ground, for <see cref="CurseLayer"/>
    /// (Art_Direction.md § 6.6). The asset is CurseLayer.asset, beside
    /// CurseLayer.cs; Waning Border > Art > Curse Crystal: Import Kit makes it.
    /// How high the layer stands is on the two materials. No field initialisers:
    /// the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Curse Layer", fileName = "CurseLayer")]
    public sealed class CurseLayerConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>The four kinds of tile (Curse Layer.fbx), 12 m a side, their corner at the origin.</summary>
        public Mesh[] tiles;
        /// <summary>TWB/Curse/Layer on land, and on water (drawn after the water).</summary>
        public Material land;
        public Material water;
    }
}
