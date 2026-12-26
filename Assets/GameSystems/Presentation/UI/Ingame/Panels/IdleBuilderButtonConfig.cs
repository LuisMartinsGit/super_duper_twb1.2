using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.UI.Ingame
{
    /// <summary>
    /// How often <see cref="IdleBuilderButton"/> counts the idle. The asset is
    /// IdleBuilderButton.asset, beside IdleBuilderButton.cs. No field
    /// initialisers: the values live in the asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/UI/IdleBuilderButton",
                     fileName = "IdleBuilderButton")]
    public sealed class IdleBuilderButtonConfig : ScriptableObject, IComponentConfig
    {
        static IdleBuilderButtonConfig _i;
        public static IdleBuilderButtonConfig I
            => _i != null ? _i : (_i = ComponentConfig.Require<IdleBuilderButtonConfig>());

        /// <summary>Real seconds between idle-count refreshes.</summary>
        public float refreshSeconds;
    }
}
