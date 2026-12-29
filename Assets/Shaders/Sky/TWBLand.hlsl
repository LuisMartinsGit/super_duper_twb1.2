// TWBLand.hlsl
// How high the land lies, for whatever drifts or lies over it: the terrain's own height
// map (DayNightCycle.cs hands it out). Include after URP's Core.hlsl.

#ifndef TWB_LAND_INCLUDED
#define TWB_LAND_INCLUDED

TEXTURE2D(_TWBLand);
float4 _TWBLandST;          // world xz -> the middles of its texels
float4 _TWBLandSpan;        // x: metres of a whole texel, y: the terrain's own height, z: height of the water, w: 1 while there is a terrain
float4 _TWBLandRect;        // xy: its south-west corner, zw: its size, metres

float TWBLand_Height(float2 xz)
{
    return SAMPLE_TEXTURE2D_LOD(_TWBLand, sampler_LinearClamp, xz * _TWBLandST.xy + _TWBLandST.zw, 0).r * _TWBLandSpan.x + _TWBLandSpan.y;
}

// Metres past the map's edge; 0 on the map.
float TWBLand_Outside(float2 xz)
{
    float2 half_ = _TWBLandRect.zw * 0.5, d = max(abs(xz - _TWBLandRect.xy - half_) - half_, 0.0);
    return length(d);
}

#endif
