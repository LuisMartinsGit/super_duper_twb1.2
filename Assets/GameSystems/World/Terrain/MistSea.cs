// MistSea.cs
// A map whose chasms are filled with mist instead of water (Stillspan,
// 2026-12-25). Sits beside the map's WaterPlane, which stays what the rules
// read (nothing walks or builds below it), and tells the shaders what the mist
// looks like: its picture, how high it stands, how it drifts
// (Shaders/Span/TWBSpanMist.hlsl). Whatever stands in it fades to it: bridges,
// cliffs, the terrain itself.
//
// Without one the shaders skip all of it: the switch is off on every other map.

using UnityEngine;

namespace TheWaningBorder.World.Terrain
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class MistSea : MonoBehaviour
    {
        /// <summary>Slow billows, painted; tiles. Alpha: how high they stand.</summary>
        public Texture2D picture;

        /// <summary>The surface of the mist, and from which height up nothing is veiled by it (metres).</summary>
        public float surface = 3.6f, clearAbove = 9.6f;

        /// <summary>The picture lies there in two sizes (metres of a tile), each turned (radians) and drifting (metres a second).</summary>
        public Vector2 tiles = new Vector2(96f, 61f), turned = new Vector2(0.35f, 1.75f);
        public Vector2 drift = new Vector2(0.42f, 0.16f), otherDrift = new Vector2(-0.24f, 0.33f);

        /// <summary>The camera flies over the terrain; over a chasm it holds this height instead of diving into it (metres).</summary>
        public float cameraFloor = 16f;

        /// <summary>The lowest ground the camera follows on this map; far below everything where no such sea is.</summary>
        public static float CameraFloor { get; private set; } = float.NegativeInfinity;

        /// <summary>Is the map's sea mist? Then nothing lies on its surface: the curse, whose crystal closes over water, leaves it open.</summary>
        public static bool Here { get; private set; }

        private static readonly int PictureId = Shader.PropertyToID("_TWBMistPicture");
        private static readonly int MistId = Shader.PropertyToID("_TWBMist");
        private static readonly int TileId = Shader.PropertyToID("_TWBMistTile");
        private static readonly int DriftId = Shader.PropertyToID("_TWBMistDrift");

        private void OnEnable() => Apply();
        private void OnValidate() { if (isActiveAndEnabled) Apply(); }

        private void OnDisable()
        {
            Shader.SetGlobalVector(MistId, Vector4.zero);
            CameraFloor = float.NegativeInfinity;
            Here = false;
        }

        public void Apply()
        {
            if (picture == null) { OnDisable(); return; }
            Shader.SetGlobalTexture(PictureId, picture);
            Shader.SetGlobalVector(MistId, new Vector4(surface, clearAbove, 1f, picture.width));
            Shader.SetGlobalVector(TileId, new Vector4(1f / Mathf.Max(tiles.x, 1f), 1f / Mathf.Max(tiles.y, 1f), turned.x, turned.y));
            Shader.SetGlobalVector(DriftId, new Vector4(drift.x, drift.y, otherDrift.x, otherDrift.y));
            CameraFloor = cameraFloor;
            Here = true;
        }
    }
}
