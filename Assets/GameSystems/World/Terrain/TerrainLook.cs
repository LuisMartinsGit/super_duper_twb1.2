// TerrainLook.cs
// Per-map switches for the terrain shader's anti-tiling and broad colour
// drift (TWBTerrainLitPasses.hlsl, "TWB: anti-tiling"), and the pictures a map
// can bring of itself: its painted grounds, the paint laid over them and its
// minimap. Sits on a map's Terrain object; the values are that map's authored
// look. A map without this component renders its ground exactly as before: the
// globals are zeroed when the component goes away.

using UnityEngine;

namespace TheWaningBorder.World.Terrain
{
    [ExecuteAlways]
    public sealed class TerrainLook : MonoBehaviour
    {
        public float antiTile;
        public float antiTileCells;
        public float macroVariation;
        public Vector2 macroCells;
        public bool cliffProjection;

        /// <summary>One texture over the whole terrain, multiplied x2 over the
        /// layers (TWBTerrainLitPasses.hlsl, "ground paint"): the painter's
        /// colours, edges and shading. Its alpha is the tone of the tall grass
        /// (0 gold, 1 olive). None = off.</summary>
        public Texture2D groundPaint;

        /// <summary>The grounds of a map that is painted as a whole: drawn in
        /// place of the terrain's layers (TWBPaintedGround.hlsl). None = the
        /// layers are drawn, as on every map before Fiendstone Pass.</summary>
        public PaintedGround ground;

        /// <summary>The minimap's picture of this map, north up, framed on the
        /// terrain's bounds; must be readable. None = the minimap draws its own
        /// from the heights (MinimapPanelBinder.Elevation.cs).</summary>
        public Texture2D minimap;

        static readonly int AntiTileId = Shader.PropertyToID("_TWBAntiTile");
        static readonly int AntiTileCellsId = Shader.PropertyToID("_TWBAntiTileCells");
        static readonly int MacroVariationId = Shader.PropertyToID("_TWBMacroVariation");
        static readonly int MacroCellsId = Shader.PropertyToID("_TWBMacroCells");
        static readonly int CliffProjectionId = Shader.PropertyToID("_TWBCliffProjection");
        static readonly int TerrainSizeId = Shader.PropertyToID("_TWBTerrainSize");
        static readonly int GroundPaintId = Shader.PropertyToID("_TWBGroundPaint");
        static readonly int GroundPaintOnId = Shader.PropertyToID("_TWBGroundPaintOn");
        static readonly int MapRectId = Shader.PropertyToID("_TWBMapRect");

        void OnEnable() => Apply();
        void OnValidate() { if (isActiveAndEnabled) Apply(); }

        void OnDisable()
        {
            Shader.SetGlobalFloat(AntiTileId, 0f);
            Shader.SetGlobalFloat(MacroVariationId, 0f);
            Shader.SetGlobalFloat(CliffProjectionId, 0f);
            Shader.SetGlobalFloat(GroundPaintOnId, 0f);
            PaintedGround.Clear();
        }

        public void Apply()
        {
            Shader.SetGlobalFloat(AntiTileId, antiTile);
            Shader.SetGlobalFloat(AntiTileCellsId, antiTileCells);
            Shader.SetGlobalFloat(MacroVariationId, macroVariation);
            Shader.SetGlobalVector(MacroCellsId, new Vector4(macroCells.x, macroCells.y, 0f, 0f));
            var terrain = GetComponent<UnityEngine.Terrain>();
            bool cliffs = cliffProjection && terrain != null && terrain.terrainData != null;
            Shader.SetGlobalFloat(CliffProjectionId, cliffs ? 1f : 0f);
            if (cliffs)
            {
                var size = terrain.terrainData.size;
                Shader.SetGlobalVector(TerrainSizeId, new Vector4(size.x, size.z, 0f, 0f));
            }
            if (ground != null) ground.Publish(); else PaintedGround.Clear();
            bool painted = groundPaint != null && terrain != null && terrain.terrainData != null;
            Shader.SetGlobalFloat(GroundPaintOnId, painted ? 1f : 0f);
            if (painted)
            {
                Vector3 origin = terrain.transform.position, extent = terrain.terrainData.size;
                Shader.SetGlobalTexture(GroundPaintId, groundPaint);
                Shader.SetGlobalVector(MapRectId, new Vector4(origin.x, origin.z, extent.x, extent.z));
            }
        }
    }
}
