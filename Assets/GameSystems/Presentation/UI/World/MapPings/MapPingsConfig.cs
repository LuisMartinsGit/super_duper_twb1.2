using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.UI.World
{
    /// <summary>
    /// Every number and picture of the players' map pings (MapPings.cs). The
    /// asset is MapPings.asset, beside this file. No field initialisers: the
    /// values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Map Pings", fileName = "MapPings")]
    public sealed class MapPingsConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>Seconds a ping shows, on the ground and on the minimap.</summary>
        public float seconds;
        /// <summary>The last part of that time, over which it fades out.</summary>
        public float fadeSeconds;

        /// <summary>Side of the hexagon over the pinged spot, in pixels at 1080 lines.</summary>
        public float markerSize;
        /// <summary>Metres above the ground the hexagon is centred on.</summary>
        public float markerLift;

        /// <summary>Side of each of the three buttons beside the minimap, in canvas units.</summary>
        public float buttonSize;
        /// <summary>Gap between two buttons.</summary>
        public float buttonGap;
        /// <summary>Gap between the buttons and the minimap.</summary>
        public float buttonMargin;

        /// <summary>Side of the icon that flashes on the minimap, in canvas units.</summary>
        public float minimapIconSize;
        public float minimapFlashesPerSecond;

        /// <summary>Seconds a player must wait between two pings.</summary>
        public float cooldownSeconds;
        /// <summary>Pings shown at once; the oldest goes first.</summary>
        public int maxLive;

        public Color referenceColor;
        public Color attackColor;
        public Color defendColor;

        /// <summary>Resources paths of the three Synty pictures (textures).</summary>
        public string referenceIcon;
        public string attackIcon;
        public string defendIcon;
    }
}
