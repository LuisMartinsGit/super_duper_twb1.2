// TWBSpanMist.hlsl
// The sea of mist round the islands of Stillspan (docs/Design/Maps/Stillspan.md
// § The look, 2026-12-25). One tiling picture of slow billows, painted, in two
// sizes that drift past each other, is
//
//   the sea itself and the thin veils over it   TWBSpanMist.shader
//   what everything that stands in it fades to  TWBMist_Sink: the bridges, the
//                                               cliffs and the terrain
//
// so a pier does not end at a surface, it is lost in the same cloud that is
// painted there. The picture holds the colours as the camera must see them
// BEFORE the game's grading, at the hour the maps are painted for; at every other
// hour it has that hour's share of light (TWBWeather.hlsl).
//
// MistSea.cs, on the map's water plane, sets all of this. On every other map
// _TWBMist.z is 0 and one test of a constant is all it costs.

#ifndef TWB_SPAN_MIST_INCLUDED
#define TWB_SPAN_MIST_INCLUDED

#include "../Sky/TWBWeather.hlsl"

// The terrain shader has no sampler to spare and names one of its own.
#ifndef TWB_MIST_SAMPLER
#define TWB_MIST_SAMPLER sampler_TrilinearRepeat
#endif

TEXTURE2D(_TWBMistPicture);     // rgb: the billows, a: how high they stand
float4 _TWBMist;                // x: the surface (m), y: from this height up nothing is veiled, z: 1 = the map has such a sea, w: pixels of the picture across
float4 _TWBMistTile;            // xy: 1 / metres of its two sizes, zw: how far each is turned (radians)
float4 _TWBMistDrift;           // metres a second: xy the first size, zw the second

float2 TWBMist_Turn(float2 p, float angle)
{
    float s, c;
    sincos(angle, s, c);
    return float2(c * p.x - s * p.y, s * p.x + c * p.y);
}

// The sea at xz. metresPerPixel: how finely it is looked at. a: how high its billows stand there (0..1).
half4 TWBMist_At(float2 xz, float metresPerPixel)
{
    float lod = max(0.0, log2(metresPerPixel * _TWBMist.w * _TWBMistTile.x));
    float2 a = TWBMist_Turn(xz - _TWBMistDrift.xy * _Time.y, _TWBMistTile.z) * _TWBMistTile.x;
    float2 b = TWBMist_Turn(xz - _TWBMistDrift.zw * _Time.y, _TWBMistTile.w) * _TWBMistTile.y + float2(0.31, 0.17);
    // Which size shows where, and how light it lies there: broad patches, read off the same picture seen from very far.
    half2 far = half2(SAMPLE_TEXTURE2D_LOD(_TWBMistPicture, TWB_MIST_SAMPLER, xz * 0.0031 + 0.40, 4.5).a,
                      SAMPLE_TEXTURE2D_LOD(_TWBMistPicture, TWB_MIST_SAMPLER, xz * 0.0017 + 0.13, 4.5).a);
    half4 c = lerp(SAMPLE_TEXTURE2D_LOD(_TWBMistPicture, TWB_MIST_SAMPLER, a, lod),
                   SAMPLE_TEXTURE2D_LOD(_TWBMistPicture, TWB_MIST_SAMPLER, b, lod + 0.6), smoothstep(0.38h, 0.62h, far.x));
    c.rgb *= lerp(half3(0.80h, 0.84h, 0.89h), half3(1.08h, 1.06h, 1.05h), smoothstep(0.30h, 0.70h, far.y)) * TWBS_DAYLIGHT;
    return c;
}

// How deep in it a point is: 0 = clear of it, 1 = lost.
half TWBMist_Depth(float3 positionWS)
{
    if (_TWBMist.z < 0.5 || positionWS.y > _TWBMist.y) return 0.0h;
    half wisp = SAMPLE_TEXTURE2D_LOD(_TWBMistPicture, TWB_MIST_SAMPLER, float2(positionWS.x + positionWS.z * 0.37, positionWS.z - positionWS.x * 0.21 + positionWS.y * 0.9) * 0.021, 3.0).a - 0.5h;
    // It reaches up in wisps, but none over that height: the low islands lie just above it and must stay clear.
    float under = _TWBMist.y - positionWS.y;
    half f = saturate((under - wisp * 4.0 * saturate(under * 0.4)) / max(_TWBMist.y - _TWBMist.x - 0.3, 0.1));
    return f * sqrt(f);
}

// What stands in the mist loses its colour to it.
half3 TWBMist_Sink(half3 lit, float3 positionWS)
{
    half f = TWBMist_Depth(positionWS);
    UNITY_BRANCH if (f > 0.004h) lit = lerp(lit, TWBMist_At(positionWS.xz, 0.25).rgb, f);
    return lit;
}

#endif
