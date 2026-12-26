// CurseLayer.cs
// The crystal the curse lays over the ground (docs/Design/Art_Direction.md
// § 6.6): one continuous sheet of real facets. Tiles (Curse Layer.fbx), four kinds
// of them whose borders all match, lie side by side on a fixed grid; only those the
// curse stands on are drawn. The shader (TWB/Curse/Layer) sets every corner on
// the ground, as high as the layer has grown there, and cuts the sheet off at
// the edge, so nothing here moves when the curse does.
//
// Drawn instanced, without GameObjects, by squares of three by three tiles for the
// camera to leave out. A tile over land and a tile over water are drawn at
// different times; one across a shore, twice. Presentation only.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Rendering
{
    [DefaultExecutionOrder(2002)]   // after CurseField, which mounts it
    public sealed class CurseLayer : MonoBehaviour
    {
        private const int Block = 3;                   // tiles a side drawn and culled together
        private const float MeshSize = 12f;            // side of a tile in the file, metres
        private const float Tallest = 3f;              // the layer never stands this high, metres, not even heaped up before a ward's wall of light
        private const byte Dry = 1, Wet = 2;

        private struct Batch
        {
            public Mesh Mesh;
            public Matrix4x4[] At;
            public Bounds Bounds;
        }

        private CurseLayerConfig _cfg;
        private CurseLayerConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<CurseLayerConfig>());

        private byte[] _ground;                        // by tile: Dry, Wet or both; 0 not asked yet
        private Vector2[] _heights;                    // by tile: its lowest and highest ground
        private readonly List<Batch> _onLand = new List<Batch>(), _onWater = new List<Batch>();
        private int _version = -1;

        private void LateUpdate()
        {
            var field = CurseField.Instance;
            if (field == null || !field.Live || Cfg == null || _cfg.land == null || _cfg.water == null || _cfg.tiles == null || _cfg.tiles.Length == 0) return;
            if (!field.Busy && field.Version != _version) Follow(field);
            Draw(_onLand, _cfg.land);
            Draw(_onWater, _cfg.water);
        }

        private static void Draw(List<Batch> batches, Material material)
        {
            for (int i = 0; i < batches.Count; i++)
            {
                var how = new RenderParams(material)
                {
                    worldBounds = batches[i].Bounds,
                    receiveShadows = true,
                    shadowCastingMode = ShadowCastingMode.Off,
                };
                Graphics.RenderMeshInstanced(how, batches[i].Mesh, 0, batches[i].At);
            }
        }

        private void Follow(CurseField field)
        {
            _version = field.Version;
            _onLand.Clear();
            _onWater.Clear();
            Vector2Int count = field.Tiles, first = field.FirstTile;
            if (_ground == null || _ground.Length != count.x * count.y)
            {
                _ground = new byte[count.x * count.y];
                _heights = new Vector2[count.x * count.y];
            }
            int kinds = _cfg.tiles.Length;
            var dry = new List<Matrix4x4>[kinds];
            var wet = new List<Matrix4x4>[kinds];
            for (int k = 0; k < kinds; k++) { dry[k] = new List<Matrix4x4>(); wet[k] = new List<Matrix4x4>(); }

            for (int bz = 0; bz < count.y; bz += Block)
                for (int bx = 0; bx < count.x; bx += Block)
                {
                    Vector2 heights = new Vector2(float.MaxValue, float.MinValue);
                    for (int z = bz; z < Mathf.Min(bz + Block, count.y); z++)
                        for (int x = bx; x < Mathf.Min(bx + Block, count.x); x++)
                        {
                            int i = z * count.x + x;
                            if (!field.TileCursed(i)) continue;
                            var tile = new Vector2(first.x + x, first.y + z);
                            if (_ground[i] == 0) _ground[i] = Ask(tile * CurseField.TileSize, out _heights[i]);
                            heights = new Vector2(Mathf.Min(heights.x, _heights[i].x), Mathf.Max(heights.y, _heights[i].y));
                            var at = Matrix4x4.TRS(new Vector3(tile.x * CurseField.TileSize, 0f, tile.y * CurseField.TileSize), Quaternion.identity,
                                new Vector3(CurseField.TileSize / MeshSize, 1f, CurseField.TileSize / MeshSize));
                            int kind = Kind(tile) % kinds;
                            if ((_ground[i] & Dry) != 0) dry[kind].Add(at);
                            if ((_ground[i] & Wet) != 0) wet[kind].Add(at);
                        }
                    if (heights.x > heights.y) continue;
                    var bounds = new Bounds();
                    bounds.SetMinMax(
                        new Vector3((first.x + bx) * CurseField.TileSize, heights.x - 0.5f, (first.y + bz) * CurseField.TileSize),
                        new Vector3((first.x + bx + Block) * CurseField.TileSize, heights.y + Tallest, (first.y + bz + Block) * CurseField.TileSize));
                    Hand(dry, _onLand, bounds);
                    Hand(wet, _onWater, bounds);
                }
        }

        private void Hand(List<Matrix4x4>[] from, List<Batch> into, Bounds bounds)
        {
            for (int k = 0; k < from.Length; k++)
            {
                if (from[k].Count == 0) continue;
                into.Add(new Batch { Mesh = _cfg.tiles[k], At = from[k].ToArray(), Bounds = bounds });
                from[k].Clear();
            }
        }

        /// <summary>Is there land in this tile, or water, or both; and how high does it lie?</summary>
        private static byte Ask(Vector2 corner, out Vector2 heights)
        {
            const int steps = 10;
            float water = WaterPlane.Instance != null ? WaterPlane.Instance.waterLevel : float.NegativeInfinity;
            byte ground = 0;
            heights = new Vector2(float.MaxValue, float.MinValue);
            for (int z = 0; z <= steps; z++)
                for (int x = 0; x <= steps; x++)
                {
                    float y = TerrainUtility.GetHeight(corner.x + x * CurseField.TileSize / steps, corner.y + z * CurseField.TileSize / steps);
                    // Near the line a tile may have either between two samples.
                    // Mist carries no crystal, and hides the ground under it.
                    if (y > water - (MistSea.Here ? 0f : 0.5f)) ground |= Dry;
                    if (y < water + 0.5f && !MistSea.Here) ground |= Wet;
                    y = Mathf.Max(y, water);
                    heights = new Vector2(Mathf.Min(heights.x, y), Mathf.Max(heights.y, y));
                }
            return ground;
        }

        /// <summary>Which kind of tile lies on a square of the map: TWBC_Kind of TWBCurseLook.hlsl.</summary>
        private static int Kind(Vector2 square) => (int)(Hash(square.x, square.y) * 3.999f);

        private static float Hash(float x, float y)
        {
            float a = Frac(x * 0.1031f), b = Frac(y * 0.1031f), c = a;
            float d = a * (b + 33.33f) + b * (c + 33.33f) + c * (a + 33.33f);
            return Frac((a + d + b + d) * (c + d));
        }

        private static float Frac(float v) => v - Mathf.Floor(v);
    }
}
