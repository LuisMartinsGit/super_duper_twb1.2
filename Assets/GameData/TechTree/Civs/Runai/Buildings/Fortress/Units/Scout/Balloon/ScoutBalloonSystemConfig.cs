using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Runai
{
    /// <summary>
    /// The numbers of the balloons a Runai Scout leaves behind (docs/Design/Age_1_Runai.md
    /// § 6.7). The asset is ScoutBalloonSystem.asset beside <see cref="ScoutBalloonSystem"/>.
    /// What a balloon itself is (health, speed, sight) is on its unit SO, ScoutBalloon.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Runai/ScoutBalloonSystem",
                     fileName = "ScoutBalloonSystem")]
    public sealed class ScoutBalloonSystemConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>A Scout leaves a balloon behind every this many seconds.</summary>
        public float dropSeconds;
        /// <summary>How long it hangs.</summary>
        public float hangSeconds;
        /// <summary>A Scout within this many metres of its last balloon leaves no other.</summary>
        public float sameSpotRadius;
        /// <summary>How high over the ground a balloon floats.</summary>
        public float floatMetres;
    }
}
