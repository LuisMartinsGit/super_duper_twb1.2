// ResourceNodeWeatherSet.cs
// What one weather makes of one land's resource nodes: for each of them a second
// painting and the moment every spot of it is reached (TWBResourceWeather.hlsl).
// Lives in Resources/ResourceNodes/<Land> <Weather>.asset and is only loaded on a
// map that has that weather. Made by Waning Border > Art > Resource Nodes.

using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public sealed class ResourceNodeWeatherSet : ScriptableObject
    {
        [System.Serializable]
        public struct Layer
        {
            public Texture2D paint;
            /// <summary>Red: when the weather gets there (white first). Green: how much of the veilstone's light is left.</summary>
            public Texture2D arrival;
        }

        public Layer supplies, iron, veilstone, bed;
        /// <summary>How high it piles up on an open top, metres.</summary>
        public float pile;
        /// <summary>The light its ground throws back on what stands there, times that of the clear ground.</summary>
        public Vector3 bounce;

        public Layer LayerOf(NodeKind kind) =>
            kind == NodeKind.Supplies ? supplies : kind == NodeKind.Iron ? iron : veilstone;
    }
}
