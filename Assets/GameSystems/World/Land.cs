// Land.cs
// The lie of a map's ground as the sky needs it (docs/Design/Sky_And_Weather.md § 2, 5):
// where its edges are, how high its low ground lies, where its water stands. Measured
// once a map, off the terrain; presentation only.

using UnityEngine;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.World
{
    public readonly struct Land
    {
        private const int Looks = 64;           // places a side it looks at the ground
        private const float Deep = 0.12f;       // the share of the ground that lies lower than "low"

        public readonly TerrainData Data;
        /// <summary>The map from above, metres (x, z).</summary>
        public readonly Rect Rect;
        /// <summary>Height the terrain itself stands at.</summary>
        public readonly float Ground;
        /// <summary>Height of the water, or far below everything where there is none.</summary>
        public readonly float Water;
        public readonly bool HasWater;
        /// <summary>Height of the low ground: mist lies there. Never under the water.</summary>
        public readonly float Low;
        /// <summary>The lowest of the map's border, its water counted as ground.</summary>
        public readonly float Edge;
        /// <summary>The lowest and the highest there is, its water counted as ground.</summary>
        public readonly float Bottom, Top;

        private Land(TerrainData data, Rect rect, float ground, float water, bool hasWater, float low, float edge, float bottom, float top)
        {
            Data = data; Rect = rect; Ground = ground; Water = water; HasWater = hasWater; Low = low; Edge = edge; Bottom = bottom; Top = top;
        }

        /// <summary>How high the ground lies there; the water where it stands higher.</summary>
        public float HeightAt(float x, float z)
            => Data == null ? Mathf.Max(Ground, Water)
                : Mathf.Max(Ground + Data.GetInterpolatedHeight(Mathf.Clamp01((x - Rect.xMin) / Rect.width), Mathf.Clamp01((z - Rect.yMin) / Rect.height)), Water);

        public static Land Of(UnityEngine.Terrain terrain, WaterPlane plane)
        {
            bool wet = plane != null;
            float water = wet ? plane.waterLevel : -1000f;
            if (terrain == null || terrain.terrainData == null)
                return new Land(null, new Rect(-125f, -125f, 250f, 250f), 0f, water, wet, Mathf.Max(0f, water), 0f, 0f, 20f);

            var data = terrain.terrainData;
            Vector3 at = terrain.transform.position, size = data.size;
            var heights = new float[Looks * Looks];
            float edge = float.MaxValue;
            for (int z = 0; z < Looks; z++)
                for (int x = 0; x < Looks; x++)
                {
                    float h = Mathf.Max(at.y + data.GetInterpolatedHeight(x / (Looks - 1f), z / (Looks - 1f)), water);
                    heights[z * Looks + x] = h;
                    if (x == 0 || z == 0 || x == Looks - 1 || z == Looks - 1) edge = Mathf.Min(edge, h);
                }
            System.Array.Sort(heights);
            return new Land(data, new Rect(at.x, at.z, size.x, size.z), at.y, water, wet, heights[(int)(heights.Length * Deep)], edge, heights[0], heights[heights.Length - 1]);
        }
    }
}
