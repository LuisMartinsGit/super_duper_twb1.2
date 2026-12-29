using UnityEngine;

namespace TheWaningBorder.World.Terrain
{
    /// <summary>
    /// The ground of a map that is painted as a whole: which tiled grounds it is
    /// made of, in what order they lie on one another, and the two masks that say
    /// where. TerrainLook hands it to the terrain shader
    /// (TWBPaintedGround.hlsl, which explains what each part does). The terrain's
    /// own layers are then not drawn; they stay what the game reads.
    ///
    /// Made by a map's dressing pass (TerrainCitadelPass, TerrainVolcanoPass,
    /// TerrainWinterPass); its numbers may be tuned by hand, live.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Maps/Painted Ground", fileName = "Painted Ground")]
    public sealed class PaintedGround : ScriptableObject
    {
        /// <summary>Covers over a land's own ground: TWB_GROUND_COVERS in the shader.</summary>
        public const int Covers = 7;

        /// <summary>The grounds, one tile a slice, colours ready for the game's light.</summary>
        public Texture2DArray grounds;
        /// <summary>The same slices: red and green the tilt, blue the painted height.</summary>
        public Texture2DArray relief;
        /// <summary>Covers 1 to 4, over the whole map, north up.</summary>
        public Texture2D maskA;
        /// <summary>Red and green: covers 5 and 6. Blue: the land (0 the first, 1 the second).
        /// Alpha: how deep snow lies on the trees and rocks that stand here, or, on a map
        /// with lava, how hot the cracks of the ground are, or where the lands' eighth
        /// cover lies (<see cref="Land.extra"/>).</summary>
        public Texture2D maskB;
        /// <summary>The light of a map's lava, north up: red and green the way to the melt
        /// (east, north), blue its strength (TWBLavaLight.hlsl). None = no lava.</summary>
        public Texture2D lavaLight;

        /// <summary>How steep ground must be to be bare cliff, as the height of its normal: from the
        /// first number on (0.80 = 37 degrees), altogether at the second (0.66 = 49).</summary>
        public Vector2 cliff = new Vector2(0.80f, 0.66f);

        public Land first = new Land(), second = new Land();

        /// <summary>One of a map's two climates.</summary>
        [System.Serializable]
        public sealed class Land
        {
            /// <summary>Its own ground, under everything: a slice at two tile sizes (metres), the second turned (radians).</summary>
            public int slice;
            public float tile, secondTile, turned;
            /// <summary>Light the sunlit ground throws back on a cliff, as strong as an upright face gets it. 0 = none.</summary>
            public Vector3 bounce;
            /// <summary>What lies on it, lowest first. The last one is the bare cliff: it needs no mask.</summary>
            public Cover[] covers = new Cover[0];
            /// <summary>Which of the covers is standing water, counted from 1; 0 = none. It mirrors the sky (TWBWetGround.hlsl).</summary>
            public int pool;
            /// <summary>One more over all of them, where mask B's alpha says. A map that has one uses
            /// that alpha for nothing else, and has no lava.</summary>
            public Extra extra;
        }

        /// <summary>The eighth cover: like a land's own ground at two tile sizes, for wide open sheets (ice). tile 0 = none.</summary>
        [System.Serializable]
        public struct Extra
        {
            public string name;
            public int slice;
            public float tile, secondTile, turned;
            public float edge, brightness;
        }

        [System.Serializable]
        public struct Cover
        {
            public string name;
            public int slice;
            public float tile;
            /// <summary>How soft its edge breaks over what lies under it.</summary>
            public float edge;
            public float brightness;
            /// <summary>Mapped from the side where the ground is steep.</summary>
            public bool steep;
            /// <summary>A finer ground worked into it, and its share. 0 = none.</summary>
            public int within;
            public float withinTile, withinShare;
        }

        private static readonly int GroundsId = Shader.PropertyToID("_TWBGrounds");
        private static readonly int ReliefId = Shader.PropertyToID("_TWBGroundRelief");
        private static readonly int MaskAId = Shader.PropertyToID("_TWBGroundMaskA");
        private static readonly int MaskBId = Shader.PropertyToID("_TWBGroundMaskB");
        private static readonly int BaseId = Shader.PropertyToID("_TWBGroundBase");
        private static readonly int CoverId = Shader.PropertyToID("_TWBGroundCover");
        private static readonly int WithinId = Shader.PropertyToID("_TWBGroundWithin");
        private static readonly int ExtraId = Shader.PropertyToID("_TWBGroundExtra");
        private static readonly int ExtraEdgeId = Shader.PropertyToID("_TWBGroundExtraEdge");
        private static readonly int CliffId = Shader.PropertyToID("_TWBGroundCliff");
        private static readonly int BounceId = Shader.PropertyToID("_TWBGroundBounce");
        private static readonly int OnId = Shader.PropertyToID("_TWBPaintedGroundOn");
        private static readonly int LavaLightId = Shader.PropertyToID("_TWBLavaLight");
        private static readonly int LavaOnId = Shader.PropertyToID("_TWBLavaOn");

        /// <summary>Whether every picture is there and both lands name all their covers.</summary>
        public bool Complete => grounds != null && relief != null && maskA != null && maskB != null
            && first.covers.Length == Covers && second.covers.Length == Covers;

        public static void Clear()
        {
            Shader.SetGlobalFloat(OnId, 0f);
            Shader.SetGlobalFloat(LavaOnId, 0f);
        }

        public void Publish()
        {
            if (!Complete) { Clear(); return; }
            Shader.SetGlobalTexture(GroundsId, grounds);
            Shader.SetGlobalTexture(ReliefId, relief);
            Shader.SetGlobalTexture(MaskAId, maskA);
            Shader.SetGlobalTexture(MaskBId, maskB);
            if (lavaLight != null) Shader.SetGlobalTexture(LavaLightId, lavaLight);
            Shader.SetGlobalFloat(LavaOnId, lavaLight != null ? 1f : 0f);
            Shader.SetGlobalVector(CliffId, cliff);
            Shader.SetGlobalVectorArray(BounceId, new[] { Bounce(first), Bounce(second) });
            var bases = new Vector4[2];
            var covers = new Vector4[2 * Covers];
            var within = new Vector4[2 * Covers];
            var extra = new Vector4[2];
            var extraEdge = new Vector4[2];
            for (int l = 0; l < 2; l++)
            {
                var land = l == 0 ? first : second;
                bases[l] = new Vector4(land.slice, 1f / Mathf.Max(land.tile, 0.1f), 1f / Mathf.Max(land.secondTile, 0.1f), land.turned);
                var x = land.extra;
                extra[l] = new Vector4(x.slice, 1f / Mathf.Max(x.tile, 0.1f), 1f / Mathf.Max(x.secondTile, 0.1f), x.turned);
                extraEdge[l] = new Vector4(Mathf.Max(x.edge, 0.01f), x.brightness, x.tile > 0f && lavaLight == null ? 1f : 0f);
                for (int k = 0; k < Covers; k++)
                {
                    var c = land.covers[k];
                    covers[l * Covers + k] = new Vector4(c.slice, 1f / Mathf.Max(c.tile, 0.1f), Mathf.Max(c.edge, 0.01f), c.brightness);
                    within[l * Covers + k] = new Vector4(c.within, 1f / Mathf.Max(c.withinTile, 0.1f), c.withinShare, c.steep ? 1f : 0f);
                }
            }
            Shader.SetGlobalVectorArray(BaseId, bases);
            Shader.SetGlobalVectorArray(CoverId, covers);
            Shader.SetGlobalVectorArray(WithinId, within);
            Shader.SetGlobalVectorArray(ExtraId, extra);
            Shader.SetGlobalVectorArray(ExtraEdgeId, extraEdge);
            Shader.SetGlobalFloat(OnId, 1f);
        }

        private static Vector4 Bounce(Land land) => new Vector4(land.bounce.x, land.bounce.y, land.bounce.z, land.pool);

        private void OnValidate()
        {
            // Tuned by hand: the map that wears this one is told at once.
            foreach (var look in FindObjectsByType<TerrainLook>(FindObjectsSortMode.None))
                if (look.isActiveAndEnabled && look.ground == this) look.Apply();
        }
    }
}
