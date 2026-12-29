using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.UI.World
{
    /// <summary>
    /// How much lighter the unit or building under the cursor is drawn. The
    /// asset is HoverTint.asset, beside HoverTint.cs.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Hover Tint",
                     fileName = "HoverTint")]
    public sealed class HoverTintConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>How far the base colour moves toward white (0..1).</summary>
        public float towardWhite;

        /// <summary>Brightness on top of that by day, so a texture whose base
        /// colour is already white still reads lighter. Less than by night:
        /// pale stone in the midday sun has little room left before it burns
        /// out.</summary>
        public float boostByDay;

        /// <summary>The same in the dark.</summary>
        public float boostByNight;
    }
}
