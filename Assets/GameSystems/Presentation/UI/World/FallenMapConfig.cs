using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.UI.World
{
    /// <summary>
    /// Tunables for <see cref="FallenMap"/> (docs/Design/Art_Direction.md § 6.3,
    /// "Own dead who can return"). The asset is FallenMap.asset, beside
    /// FallenMap.cs. No field initialisers: the values live in the asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Fallen Map",
                     fileName = "FallenMap")]
    public sealed class FallenMapConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>How far the patch of one dead reaches on the ground, metres.</summary>
        public float reach;
        // One hue: the more dead, the lighter and the denser.
        public Color faint;
        /// <summary>Where they lie densest on the whole map.</summary>
        public Color strong;
        /// <summary>The scale never ends below as many patches in one place as this:
        /// two or three dead are no battlefield.</summary>
        public float leastTop;
        /// <summary>The share of one patch at which its edge is fully drawn.</summary>
        public float softEdge;

        /// <summary>Texels along the map's longer side, on the ground and on the minimap.</summary>
        public int groundTexels;
        public int minimapTexels;
        /// <summary>The least reach of one dead on the minimap, as a share of the map's longer side.</summary>
        public float minimapLeastShare;
        /// <summary>How far the minimap darkens under it.</summary>
        public float minimapVeil;

        /// <summary>How long it stays after The Great Rewind is cast.</summary>
        public float rewindSeconds;

        public float fadeInSeconds;
        public float fadeOutSeconds;
        /// <summary>The shortest time between two paintings while somebody still falls.</summary>
        public float repaintSeconds;
    }
}
