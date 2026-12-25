// ResourceNodeVisualConfig.cs
// How the resource nodes look on each map (docs/Design/Art_Direction.md § 6.7).
// The asset is ResourceNodeVisual.asset, beside ResourceNodeVisual.cs. A row
// changed while the game runs shows at once. No field initialisers.

using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Resource Node Visual", fileName = "ResourceNodeVisual")]
    public sealed class ResourceNodeVisualConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>The nodes of one map.</summary>
        [System.Serializable]
        public struct MapLook
        {
            /// <summary>The map's scene, by name.</summary>
            public string scene;
            public NodeLand land;
            /// <summary>A painted map can have two lands (PaintedGround: Fiendstone Pass has a river between them).
            /// This is what stands on the second one; the same as land on every other map.</summary>
            public NodeLand secondLand;
            public NodeWeather weather;
            /// <summary>How far that weather has come: 0 none of it, 1 all of it.</summary>
            public float amount;
            /// <summary>Only as far as the painted ground there has it: the snow it lays on its own rocks.</summary>
            public bool asOnTheGround;
        }

        public MapLook[] maps;
        /// <summary>Every map that has no row: generated ones, tutorials, scenarios, a map still being made.</summary>
        public MapLook otherMaps;

        /// <summary>The side of the ground a node wears, metres, and how far up and down it looks for the terrain.</summary>
        public float bedMetres, bedDepth;

        /// <summary>A spent node sinks into the ground in this many seconds; its ground is overgrown in these.</summary>
        public float collapseSeconds, bedFadeSeconds;
        /// <summary>One of these is heard when it does (none: in silence).</summary>
        public AudioClip[] ironShatter, veilstoneShatter;
        public float shatterVolume;

        public MapLook LookOf(string scene)
        {
            if (maps != null)
                foreach (var m in maps)
                    if (m.scene == scene) return m;
            return otherMaps;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying) UnityEditor.EditorApplication.delayCall += ResourceNodeVisual.DressAll;
        }
#endif
    }
}
