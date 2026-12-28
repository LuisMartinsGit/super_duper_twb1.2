using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// Tunables for <see cref="FeraldisSectsVfx"/>. The asset is
    /// FeraldisSectsVfx.asset, beside it. No field initialisers.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Feraldis Sects Vfx",
                     fileName = "FeraldisSectsVfx")]
    public sealed class FeraldisSectsVfxConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>One flame of burning ground: width and height, metres.</summary>
        public Vector2 flameSize;
        public float flameGlow;
        /// <summary>Metres between flames, and how many one fire has at most.</summary>
        public float flameSpacing;
        public int flamesPerFire;
        /// <summary>The dark, glowing smoke that lies on it: one puff to so many flames, metres across, colour (alpha: how thick).</summary>
        public int hazeEvery;
        public float hazeSize;
        public Color hazeColour;
        public float hazeGlow;
        /// <summary>One puff of an Ashen Veil, metres across; the space between, and the most of one cloud.</summary>
        public float puffSize;
        public float puffSpacing;
        public int puffsPerCloud;
        /// <summary>Alpha: how thick.</summary>
        public Color puffColour;
        /// <summary>On a unit alight, or that walks the Pyre: width and height, shares of its height.</summary>
        public Vector2 unitFlame;
        /// <summary>The red haze on a unit under Final Hour. Alpha: how thick.</summary>
        public Color hourColour;
        /// <summary>One Chain: the line between the chained.</summary>
        public Color chainColour;
        public float chainWidth;
        public float chainSag;
        /// <summary>Dust from walls a Wrecker works on. Alpha: how thick.</summary>
        public Color dustColour;
        public float dustSize;
        /// <summary>Seconds the burst lasts that marks a hero's deed.</summary>
        public float burstSeconds;
        /// <summary>Seconds a fire or a cloud takes to come and to go.</summary>
        public float fadeSeconds;
    }
}
