// TWBCurseField.hlsl
// Where the curse is, for any shader: the maps CurseField.cs keeps, and the
// crystal layer as a picture. Include after URP's Core.hlsl; brings the look with
// it. A shader still on UnityCG.cginc (AnimatedWater) can include it as well.

#ifndef TWB_CURSE_FIELD_INCLUDED
#define TWB_CURSE_FIELD_INCLUDED

#include "TWBCurseLook.hlsl"

#ifndef TEXTURE2D
#define TEXTURE2D(t) Texture2D t
#define SAMPLER(s) SamplerState s
#define SAMPLE_TEXTURE2D_LOD(t, s, uv, lod) t.SampleLevel(s, uv, lod)
#define SAMPLE_TEXTURE2D_GRAD(t, s, uv, dx, dy) t.SampleGrad(s, uv, dx, dy)
SAMPLER(sampler_LinearClamp);
#endif

TEXTURE2D(_TWBCurseField);      // metres to the curse's edge, r: before the last change, g: after it
TEXTURE2D(_TWBCurseInfo);       // climb r: before, g: after; b: open clean ground about; a: walkable
TEXTURE2D(_TWBCurseCrustData);  // the layer as a picture; rg: facet normal, b: cut edges, a: height
SAMPLER(sampler_TWBCurseCrustData);
float4 _TWBCurseST;             // xy: 1 / the field's size, zw: -its corner / size
float4 _TWBCurseState;          // x: 1 while there is a curse, y: 0..1 from before to after
float4 _TWBCurseMap;            // xy: 1 / the terrain's size
TEXTURE2D(_TWBCurseHeight);     // the terrain's heights
float4 _TWBCurseHeightST;       // world xz -> the middles of its texels
float4 _TWBCurseHeightSpan;     // x: metres of a whole texel, y: the terrain's own height, z: water level

// x: metres to the edge (+ inside), y: climb, z: open, w: walkable
float4 TWBC_FieldAt(float2 xz)
{
    if (_TWBCurseState.x < 0.5) return float4(-16.0, 0.0, 1.0, 1.0);
    float2 uv = xz * _TWBCurseST.xy + _TWBCurseST.zw;
    float2 d = SAMPLE_TEXTURE2D_LOD(_TWBCurseField, sampler_LinearClamp, uv, 0).rg;
    float4 i = SAMPLE_TEXTURE2D_LOD(_TWBCurseInfo, sampler_LinearClamp, uv, 0);
    return float4(lerp(d.x, d.y, _TWBCurseState.y), lerp(i.r, i.g, _TWBCurseState.y), i.b, i.a);
}

// The ground's height at xz. (One 16 bit channel: Direct3D 11 and up, Vulkan, Metal.)
float TWBC_GroundAt(float2 xz)
{
    return SAMPLE_TEXTURE2D_LOD(_TWBCurseHeight, sampler_LinearClamp, xz * _TWBCurseHeightST.xy + _TWBCurseHeightST.zw, 0).r * _TWBCurseHeightSpan.x + _TWBCurseHeightSpan.y;
}

// How far a thing standing at xz is in the curse (0..1): where one can walk,
// whether it is inside the edge; elsewhere, how far the curse has climbed.
float TWBC_ReachAt(float2 xz)
{
    float4 f = TWBC_FieldAt(xz);
    return max(f.y, smoothstep(-0.2, 0.6, f.x) * step(0.5, f.w) * 0.9);
}

#define TWBC_FIELD(xz) TWBC_FieldAt(xz)
#define TWBC_CRUSTDATA(uv, dx, dy) SAMPLE_TEXTURE2D_GRAD(_TWBCurseCrustData, sampler_TWBCurseCrustData, uv, dx, dy)

#endif
