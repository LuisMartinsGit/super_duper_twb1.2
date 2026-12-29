using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Feraldis
{
    /// <summary>
    /// Numbers for <see cref="GreatUnitAutoCastSystem"/>. The asset is
    /// GreatUnitAutoCastSystem.asset, beside the class.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Feraldis/GreatUnitAutoCastSystem",
                     fileName = "GreatUnitAutoCastSystem")]
    public sealed class GreatUnitAutoCastSystemConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>Seconds between two looks.</summary>
        public float lookEvery;
        /// <summary>Enemies in the circle that make a blast, a push or a hold worth it.</summary>
        public int crowd;
        /// <summary>Share of its health at which a giant counts as badly hurt.</summary>
        public float hurtShare;
        /// <summary>Share of its Glow at which it borrows some.</summary>
        public float lowGlowShare;
        /// <summary>Share of its Glow that blows, holds and bursts leave in hand.</summary>
        public float keepGlowShare;
        /// <summary>Least share of health worth coming back to (the Returning Hour).</summary>
        public float returnFromShare;
        /// <summary>Metres that count as near: a crowd for the Returning Hour, a target for a burst.</summary>
        public float nearRadius;
    }
}
