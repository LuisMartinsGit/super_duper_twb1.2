using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// How the curse engulfs trees and buildings, for <see cref="CurseSkin"/>
    /// (Art_Direction.md § 6.6). The asset is CurseSkin.asset, beside
    /// CurseSkin.cs; Waning Border > Art > Curse Crystal: Import Kit makes it.
    /// How high the shell climbs and how thick it is, is on its material; the
    /// crystal round the foot is the kit's (CurseGrowthConfig). No field
    /// initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Curse Skin", fileName = "CurseSkin")]
    public sealed class CurseSkinConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>TWB/Curse/Skin, with GPU instancing on.</summary>
        public Material material;
        /// <summary>Seconds between two looks at which buildings stand in the curse.</summary>
        public float lookEvery;
        /// <summary>A building counts as reached when the curse is this near its middle, metres.</summary>
        public float buildingReach;

        // -- The clusters round a thing's foot --
        /// <summary>Metres from one to the next, and the share of them that stand.</summary>
        public float footSpacing;
        public float footShare;
        /// <summary>Times the size of the kit's spires.</summary>
        public Vector2 footSize;
    }
}
