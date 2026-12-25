// ClearWays.cs
// The roads a map lays in its ground (docs/Design/Maps/Stillspan.md): strips on
// which no resource node may stand, so that a node never closes the mouth of a
// bridge or grows on carved stone. Asked by ResourceNodeSite.IsLegal, the one
// test every node goes through. Units and buildings take no notice of it.
//
// Part of the map's scene, the same on every peer. A map without one keeps
// nothing clear.

using Unity.Mathematics;
using UnityEngine;

namespace TheWaningBorder.World.Terrain
{
    [DisallowMultipleComponent]
    public sealed class ClearWays : MonoBehaviour
    {
        [Tooltip("One strip each: from x, z to x, z (m). Both ends alike = a round.")]
        public Vector4[] strips = System.Array.Empty<Vector4>();
        [Tooltip("Half the width of each strip (m).")]
        public float[] halfWidths = System.Array.Empty<float>();

        static ClearWays _map;

        void OnEnable() => _map = this;
        void OnDisable() { if (_map == this) _map = null; }

        /// <summary>True when a square of half-size <paramref name="half"/> centred on
        /// <paramref name="centre"/> (XZ) reaches onto one of the map's roads.</summary>
        public static bool Covers(float3 centre, float half)
        {
            if (_map == null) return false;
            var strips = _map.strips;
            var widths = _map.halfWidths;
            int n = math.min(strips.Length, widths.Length);
            for (int i = 0; i < n; i++)
            {
                float2 a = new float2(strips[i].x, strips[i].y), along = new float2(strips[i].z, strips[i].w) - a, to = centre.xz - a;
                float2 off = math.abs(to - along * math.saturate(math.dot(to, along) / math.max(math.lengthsq(along), 1e-4f)));
                // From the strip's nearest point to the square's.
                if (math.lengthsq(math.max(off - half, 0f)) < widths[i] * widths[i]) return true;
            }
            return false;
        }
    }
}
