// TWBWetGround.hlsl
// Water that stands on the ground (docs/Design/Sky_And_Weather.md § 3 and 6): the pools a
// map has painted on its ground, and the puddles rain leaves in the low places of flat
// ground until it has dried. It mirrors the match's sky, shivers in the wind and is full
// of rings while it rains. It is no water of the game's: units walk through it.
//
// For the terrain's shader: include after TWBWeather.hlsl, with TWBW_SAMPLER and
// TWB_SKY_SAMPLER naming a repeating sampler it has. Dry ground without a pool pays for
// one test.

#ifndef TWB_WET_GROUND_INCLUDED
#define TWB_WET_GROUND_INCLUDED

#include "../Sky/TWBSky.hlsl"
#include "TWBWaves.hlsl"

// How surely water stands here. pool: the map's own, height: how high the ground's picture
// stands here (its low places fill first), paved: the slabs of a road drain better.
half TWBG_Stands(float2 xz, half upright, half pool, half height, half paved)
{
    half level = smoothstep(0.965h, 0.992h, upright), stands = 0.0h, wet = _TWBWeather.z;
    if (_TWBWater.x < 0.5) level = 0.0h;
    UNITY_BRANCH
    if (wet > 0.02h && level > 0.01h)
    {
        half wide = SAMPLE_TEXTURE2D_LOD(_TWBSkyNoise, TWB_SKY_SAMPLER, xz / 61.0, TWBW_Lod(1024.0, 61.0)).r;
        half near = SAMPLE_TEXTURE2D_LOD(_TWBSkyNoise, TWB_SKY_SAMPLER, xz / 16.0 + 0.37, TWBW_Lod(1024.0, 16.0)).r;
        half low = wide * 0.48h + near * 0.52h + (0.4h - height) * 0.20h - paved * 0.05h;
        half shore = lerp(1.10h, 0.76h, sqrt(wet));
        stands = smoothstep(shore, shore + 0.06h, low);
    }
    return max(stands, pool) * level;
}

// What is seen there. ground: the lit ground under it, already dark with wet.
half3 TWBG_Seen(half3 ground, half stands, float3 at, float3 view, Light sun)
{
    float2 p = at.xz, wind = _TWBWind.w > 0.5 ? _TWBWind.xy : float2(0.913, 0.408);
    float force = _TWBWind.w > 0.5 ? _TWBWind.z : 1.0, time = _Time.y;
    float2 slope = TWBW_WaveAlong(p, wind, 5.2, time * 0.8).xy * (0.10 + 0.14 * force);
    if (_TWBWeather.x > 0.01) slope += TWBW_Rings(p, _TWBWeather.x, time) * 0.50;
    float3 r = reflect(-view, normalize(float3(-slope.x * 0.30, 1.0, -slope.y * 0.30)));
    r = normalize(float3(r.x, max(r.y, 0.06), r.z));
    float side = 1.0 - saturate(dot(normalize(float3(-slope.x, 1.0, -slope.y)), view));
    half mirrors = lerp(0.10, 0.80, side * side * (0.35 + 0.65 * side));
    half3 above = TWBSky_Above(at, r, 2.0);
    above = lerp(dot(above, half3(0.30h, 0.59h, 0.11h)) * half3(0.97h, 1.03h, 0.97h), above, 0.34h);     // it is earthy water: most of the sky's blue is lost in it, or it is violet on brown ground
    half3 c = lerp(ground, above, mirrors);
    c += sun.color * (min(TWBW_Sun(p, slope, _MainLightPosition.xyz, view, time), 2.5) * 0.8 * sun.shadowAttenuation * sun.distanceAttenuation);
    return lerp(ground, c, stands);
}

#endif
