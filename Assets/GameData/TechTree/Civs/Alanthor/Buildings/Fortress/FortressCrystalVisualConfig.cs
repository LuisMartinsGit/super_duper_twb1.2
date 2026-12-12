using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// Tunables for <see cref="FortressCrystalVisual"/>. The asset is
    /// FortressCrystalVisual.asset, beside FortressCrystalVisual.cs. No field
    /// initialisers. The crystals, their material and their fire are authored
    /// by <c>Waning Border &gt; Art &gt; Fortress 4 &gt; Arrange And Dress</c>.
    /// Distances are in the prefab's own metres (the Fortress root is scaled).
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Fortress Crystal Visual",
                     fileName = "FortressCrystalVisual")]
    public sealed class FortressCrystalVisualConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>Turn of each crystal about its vertical axis, degrees per second.</summary>
        public float spinDegreesPerSecond;
        /// <summary>How far the crystal floats above where it was authored, metres.</summary>
        public float hoverMetres;
        /// <summary>Height of the bob either side of the hover, metres.</summary>
        public float bobMetres;
        /// <summary>Seconds for one bob.</summary>
        public float bobCycleSeconds;
    }
}
