// CursedNodeVisualConfig.cs
// How a node of the curse comes and goes (docs/Design/Art_Direction.md § 6.12).
// The asset is CursedNodeVisual.asset, beside CursedNodeVisual.cs. No field initialisers.

using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Cursed Node Visual", fileName = "CursedNodeVisual")]
    public sealed class CursedNodeVisualConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>A resource node this near (m) is the one it grew on: the curse builds in a cell beside the
        /// middle of a node, never in it (VeilstoneNodeStateSystem looks as far).</summary>
        public float nodeReach;
        /// <summary>It has eaten the node, and stands there, after this many seconds.</summary>
        public float growSeconds;
        /// <summary>Destroyed, its last piece is gone after this many.</summary>
        public float fallSeconds;
        /// <summary>On bare ground there is nothing to take the shape of: a taken veilstone of the land, so many times as large.</summary>
        public float bareSize;
        /// <summary>One of these is heard when it breaks (none: in silence).</summary>
        public AudioClip[] shatter;
        public float shatterVolume;
    }
}
