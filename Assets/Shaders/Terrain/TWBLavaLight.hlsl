// TWBLavaLight.hlsl
// The light lava throws on what stands near it (2026-12-24, first used by
// Trine Hollow v2). Lava is no lamp: a river of it would need dozens. One
// picture over the whole map says instead, for every place, which way the melt
// lies and how strong its light is there; ground, rock and stone each add it to
// their own colour. TerrainLook sets the picture (PaintedGround.lavaLight);
// off, one test of a constant, on every map without lava.
//
// The colours are fitted: they take the glow of the approved Blender renders
// to what shows the same under the game's light and grading.
//
// Include after URP's Lighting.hlsl.

#ifndef TWB_LAVA_LIGHT_INCLUDED
#define TWB_LAVA_LIGHT_INCLUDED

TEXTURE2D(_TWBLavaLight);            // r, g: the way to the melt (x east, y north) x 0.5 + 0.5, b: root of half its light
float _TWBLavaOn;                    // 0 = no lava on this map

#define TWB_LAVA_COLOUR half3(1.0h, 0.30h, 0.05h)

// Light as the approved renders add it to a colour, to what adds the same to the game's.
half3 TWBLavaSeen(half3 light)
{
    return half3(0.70h, 0.72h, 0.90h) * pow(max(light, half3(1e-4h, 1e-4h, 1e-4h)), half3(1.05h, 0.955h, 0.948h));
}

// Firelight drowns the blue of the sky: what it falls on is warmer than its own colour. In the shade, that
// is; where the sun stands on a surface it is only added.
half3 TWBLavaWarm(half3 albedo, half light, float3 positionWS, half3 n)
{
    if (light < 0.02h) return albedo;
    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS));
    #else
        Light sun = GetMainLight();
    #endif
    half shade = 1.0h - saturate(dot(n, sun.direction) * 1.6h) * sun.shadowAttenuation;
    return albedo * lerp(half3(1.0h, 1.0h, 1.0h), half3(1.0h, 0.80h, 0.52h), saturate(light) * shade);
}

// What a surface of this colour, facing n, sends on of it; the colour itself turns warmer. mapUV: 0..1 over the terrain.
half3 TWBLavaGlow(float2 mapUV, float3 positionWS, half3 n, half strength, inout half3 albedo)
{
    if (_TWBLavaOn < 0.5) return half3(0.0h, 0.0h, 0.0h);
    half3 g = SAMPLE_TEXTURE2D_LOD(_TWBLavaLight, sampler_LinearClamp, mapUV, 0).rgb;
    half light = 2.0h * g.b * g.b * strength;
    if (light < 0.002h) return half3(0.0h, 0.0h, 0.0h);
    half facing = max(dot(n, half3(g.r * 2.0h - 1.0h, 0.15h, g.g * 2.0h - 1.0h)), 0.0h) * 0.80h + 0.30h;
    light *= facing * 1.9h;
    half3 seen = TWBLavaSeen((albedo * half3(2.141h, 1.745h, 0.575h) + half3(0.066h, 0.057h, 0.055h)) * TWB_LAVA_COLOUR * light);
    albedo = TWBLavaWarm(albedo, light * 1.4h, positionWS, n);
    return seen;
}

// The cracks between stones glow where the melt is close under them.
// height: the painted height of the ground, heat: 0..1 from the map's mask.
half3 TWBLavaCracks(half height, half heat)
{
    half c = smoothstep(0.46h, 0.15h, height) * smoothstep(0.10h, 0.85h, heat);
    return lerp(half3(0.80h, 0.125h, 0.027h), half3(2.60h, 0.68h, 0.20h), c) * c;
}

#endif
