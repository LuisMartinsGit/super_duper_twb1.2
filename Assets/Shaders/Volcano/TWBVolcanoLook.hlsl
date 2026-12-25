// TWBVolcanoLook.hlsl
// What the shaders of Trine Hollow v2 share (docs/Design/Maps/V2_Maps.md
// § Trine Hollow v2): basalt columns and lava rock, the lava works that carry
// the melt over the saddles, the melt itself and its steam. Lighting and noise
// are the savannah's, the painted grounds and the curse's skin come the way
// they do on Fiendstone Pass (TWBCitadelLook.hlsl); what is new:
//
//   LavaGlow   the melt lights what stands near it (TWBLavaLight.hlsl)
//   Veil       the works stand over ground units fight on; where they hide one
//              they open up (SeeThroughWorks.cs) in a fine lattice

#ifndef TWB_VOLCANO_LOOK_INCLUDED
#define TWB_VOLCANO_LOOK_INCLUDED

#include "../Citadel/TWBCitadelLook.hlsl"
#include "../Curse/TWBCurseLit.hlsl"

// What a surface sends on of the lava's light; its own colour turns warmer in it.
half3 LavaGlow(float3 positionWS, half3 n, half strength, inout half3 albedo)
{
    return TWBLavaGlow(TWBS_MapUV(positionWS.xz), positionWS, n, strength, albedo);
}

// The painter's light and shade of the ground under xz (1 = as the ground is), from the map's ground paint.
half PaintedShade(float2 xz)
{
    half3 p = SAMPLE_TEXTURE2D_LOD(_TWBGroundPaint, sampler_LinearClamp, TWBS_MapUV(xz), 0).rgb;
    return clamp(dot(p, 0.6667h), 0.35h, 1.6h);
}

// ── the works open up ───────────────────────────────────────────────────
TEXTURE2D(_TWBVeil);         // how far they stand open: x along a line of them, a row a line
float _TWBVeilOn;            // 0 = no such works in the scene, or not in a match
float4 _TWBVeilLine;         // x: where a line begins (its own z), y: 1 / its length

// For the vertex shader. Three lines radiate from the map's middle, a third of a turn apart: which one
// this piece belongs to is read off its own turn, where along it, off its own z. xy: into _TWBVeil.
float2 VeilUV(float3 positionOS)
{
    float turn = frac(atan2(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m22) * 0.15915494 + 1.0);
    float row = fmod(floor(turn * 3.0 + 0.5), 3.0);
    return float2((positionOS.z - _TWBVeilLine.x) * _TWBVeilLine.y, (row + 0.5) / 3.0);
}

// Gives up the pixels a unit behind is to be seen through. rise: metres over the ground; the foot of a pier stays whole.
void Veil(float2 uv, float4 positionCS, half rise)
{
    if (_TWBVeilOn < 0.5) return;
    half open = SAMPLE_TEXTURE2D_LOD(_TWBVeil, sampler_LinearClamp, uv, 0).r * smoothstep(0.4h, 1.6h, rise);
    static const half lattice[16] = { 0.03125h, 0.53125h, 0.15625h, 0.65625h, 0.78125h, 0.28125h, 0.90625h, 0.40625h,
                                      0.21875h, 0.71875h, 0.09375h, 0.59375h, 0.96875h, 0.46875h, 0.84375h, 0.34375h };
    uint2 q = uint2(positionCS.xy) & 3u;
    clip(lattice[q.y * 4u + q.x] - open * 0.80h);
}

#endif
