using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Abilities
{
    /// <summary>
    /// Numbers for <see cref="UnitAutoCastSystem"/>: when a normal unit uses
    /// its cast skills by itself. The asset is UnitAutoCastSystem.asset,
    /// beside the class.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Abilities/UnitAutoCastSystem",
                     fileName = "UnitAutoCastSystem")]
    public sealed class UnitAutoCastSystemConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>Seconds between two passes over the units.</summary>
        public float interval;
        /// <summary>Full Gallop (the sprint) is used only on a plain move
        /// order whose destination is at least this far, in metres.</summary>
        public float gallopMinDistance;
    }
}
