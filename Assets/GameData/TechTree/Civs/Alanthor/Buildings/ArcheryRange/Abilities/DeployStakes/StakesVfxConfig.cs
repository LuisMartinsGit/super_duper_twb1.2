using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// The look of a Longbowman's planted stake (<see cref="StakesVfx"/>). The
    /// asset is StakesVfx.asset, beside the class. Presentation only: the
    /// stake's reach and damage are DeployStakes.asset's.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Rendering/StakesVfx", fileName = "StakesVfx")]
    public sealed class StakesVfxConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>The stake model, its points toward +Z.</summary>
        public GameObject stakePrefab;
        /// <summary>Uniform scale of the model.</summary>
        public float scale;
        /// <summary>Degrees added to the stake's heading, for a model whose
        /// points do not face +Z.</summary>
        public float yawOffset;
        /// <summary>Seconds a stake takes to rise out of the ground.</summary>
        public float riseSeconds;
    }
}
