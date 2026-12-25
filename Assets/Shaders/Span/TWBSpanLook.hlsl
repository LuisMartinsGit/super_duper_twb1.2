// TWBSpanLook.hlsl
// What the shaders of Stillspan share (docs/Design/Maps/Stillspan.md § The
// look): the carved stone of its bridges and walled islands, the cliffs, and
// the mist all of it stands in. Lighting, noise and the painted grounds come
// the way they do on Fiendstone Pass (TWBCitadelLook.hlsl).
//
//   TWBMist_Sink   TWBSpanMist.hlsl: whatever stands in the mist fades into it
//   Veil           the high bridges pass over ground units fight on; where they
//                  hide one they open up in a fine lattice (SeeThroughWorks.cs)

#ifndef TWB_SPAN_LOOK_INCLUDED
#define TWB_SPAN_LOOK_INCLUDED

#include "../Citadel/TWBCitadelLook.hlsl"
#include "TWBSpanMist.hlsl"

TEXTURE2D(_TWBVeil);         // how far they stand open: x along a line of them, a row a line
float _TWBVeilOn;            // 0 = no such works in the scene, or not in a match
float4 _TWBVeilLine;         // x: where a line begins, y: 1 / its length

// For the vertex shader. Four bridges, a quarter turn apart, each running along its own x: which of them this
// one is is read off its turn. SeeThroughWorks counts by its lines, which run along THEIR z: a quarter turn on.
float2 VeilUV(float3 positionOS)
{
    float turn = frac(atan2(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m22) * 0.15915494 + 1.25);
    float row = fmod(floor(turn * 4.0 + 0.5), 4.0);
    return float2((positionOS.x - _TWBVeilLine.x) * _TWBVeilLine.y, (row + 0.5) / 4.0);
}

// Gives up the pixels a unit behind is to be seen through. rise: metres over the ground below; the foot of a pier stays whole.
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
