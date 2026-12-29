// TWBSky.hlsl
// The one sky of a match (docs/Design/Sky_And_Weather.md § 2). What stands in it is
// seen past the map's edge (TWBSky.shader), throws the clouds' shadows
// (TWBCloudShadow.shader) and is mirrored in the water (Water/TWBWater.hlsl), so all
// of them read it here. DayNightCycle.cs says what it is like, once a frame.
//
// Clouds are one picture of noise on a level plane, drifting. A share of the sky is
// covered by exactly as much of the picture as stands above a line.
//
// Include after URP's Core.hlsl. A shader without room for a sampler more names a
// repeating one it has as TWB_SKY_SAMPLER.

#ifndef TWB_SKY_INCLUDED
#define TWB_SKY_INCLUDED

#ifndef TWB_SKY_SAMPLER
#define TWB_SKY_SAMPLER sampler_LinearRepeat
#endif

float4 _TWBSkyLight;        // xyz: towards the sun or the moon, w: 1 the sun, 0 the moon
half4 _TWBSkyFill;          // rgb: what the whole of it sheds on level ground, sun and moon apart
half4 _TWBSkyZenith;        // rgb, w: how strongly the stars shine
half4 _TWBSkyHorizon;       // rgb, w: how low its colour stays (power)
half4 _TWBSkyGlow;          // rgb: the light round sun or moon, w: how close it keeps to it (power)
half4 _TWBSkyDisc;          // rgb: sun or moon itself, w: the cosine of half its width
half4 _TWBSkyCloudLit;      // rgb: clouds in the light, w: their edges against it
half4 _TWBSkyCloudShade;    // rgb: and away from it, w: high veils when nothing else is up there
float4 _TWBSkyClouds;       // x: share of the sky they take, y: how soft they end, z: their height (m), w: metres of the picture's side
float4 _TWBSkyDrift;        // xy: how far the heaps have come, zw: the veils (m)
half4 _TWBSkyMist;          // rgb: the sea of mist past the map in the light, w: how much of the horizon it has at a kilometre
half4 _TWBSkyMistShade;     // rgb: and in the shade
float4 _TWBSkyBelow;        // x: where its billows end above, y: how high they stand, z: metres of the picture's side for it
TEXTURE2D(_TWBSkyNoise);    // tools/sky/noise.py: r heaps, g what eats into their edges, b where many are, a veils

// How thick the clouds are over a place on their plane: 0 open sky .. 1 closed.
half TWBSky_Heaps(float2 xz, float lod)
{
    float2 p = (xz - _TWBSkyDrift.xy) / _TWBSkyClouds.w;
    half3 big = SAMPLE_TEXTURE2D_LOD(_TWBSkyNoise, TWB_SKY_SAMPLER, p, lod).rgb;
    half2 fine = SAMPLE_TEXTURE2D_LOD(_TWBSkyNoise, TWB_SKY_SAMPLER, p * 3.3 + 0.37 - _TWBSkyDrift.xy * (0.55 / _TWBSkyClouds.w), lod + 1.7).rg;
    // Seen coarser they end softer, over the same place: a picture blurred first and cut
    // afterwards still has hard edges, and in the waves of a pond they were camouflage.
    half soft = _TWBSkyClouds.y, softer = soft * (1.0h + 0.85h * half(max(lod - 0.5, 0.0)));
    half form = big.r * 0.80h + fine.x * 0.20h + (big.b - 0.5h) * 0.22h;
    half d = saturate((form - lerp(1.12h, -0.12h - soft, _TWBSkyClouds.x) + (softer - soft) * 0.5h) / softer);
    d = saturate(d - (1.0h - d) * fine.y * 0.6h);
    return d * d * (3.0h - 2.0h * d);
}

// The air alone. d: where one looks, length 1, upwards.
half3 TWBSky_Air(float3 d)
{
    half3 c = lerp(_TWBSkyZenith.rgb, _TWBSkyHorizon.rgb, pow(saturate(1.0 - d.y), _TWBSkyHorizon.w));
    half to = saturate(dot(d, _TWBSkyLight.xyz));
    return c + _TWBSkyGlow.rgb * (pow(to, _TWBSkyGlow.w) + 0.22h * to * to * to);
}

// The clouds seen from a place in a direction: colour, and how much of the sky they hide.
half4 TWBSky_Cloud(float3 from, float3 d, float lod)
{
    float up = max(d.y, 0.05);
    float2 at = from.xz + d.xz * (max(_TWBSkyClouds.z - from.y, 10.0) / up);
    half here = TWBSky_Heaps(at, lod);
    // Lit where less cloud lies between it and the light.
    float2 to = _TWBSkyLight.xz / max(_TWBSkyLight.y, 0.3);
    half before = TWBSky_Heaps(at + to * 34.0, lod + 1.0);
    half lit = saturate(0.74h + (here - before) * 0.85h - here * 0.34h);
    half toward = saturate(dot(d, _TWBSkyLight.xyz));
    half edge = here * (1.0h - here) * 4.0h * pow(toward, 5.0h) * _TWBSkyCloudLit.w;
    half4 c = half4(lerp(_TWBSkyCloudShade.rgb, _TWBSkyCloudLit.rgb, lit) + _TWBSkyGlow.rgb * edge, here);
    half veil = SAMPLE_TEXTURE2D_LOD(_TWBSkyNoise, TWB_SKY_SAMPLER, (at - _TWBSkyDrift.zw) / (_TWBSkyClouds.w * 1.9), lod).a;
    veil = smoothstep(0.52h, 1.0h, veil) * _TWBSkyCloudShade.w * (1.0h - here);
    c.rgb = (c.rgb * c.a + _TWBSkyCloudLit.rgb * veil) / max(c.a + veil, 1e-3h);
    c.a = saturate(c.a + veil) * smoothstep(0.03, 0.20, d.y);
    return c;
}

// What is up there, without sun, moon and stars themselves (the water has its own glints).
half3 TWBSky_Above(float3 from, float3 d, float lod)
{
    half4 cloud = TWBSky_Cloud(from, d, lod);
    return lerp(TWBSky_Air(d), cloud.rgb, cloud.a);
}

float TWBSky_Hash(float2 p)
{
    p = frac(p * float2(0.1031, 0.1030));
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x);
}

half TWBSky_Stars(float3 d)
{
    float2 p = d.xz / (1.0 + d.y) * 95.0;
    float2 cell = floor(p);
    float r = TWBSky_Hash(cell);
    float2 middle = cell + 0.25 + 0.5 * float2(TWBSky_Hash(cell + 7.1), TWBSky_Hash(cell + 13.7));
    float size = 0.055 + 0.09 * TWBSky_Hash(cell + 3.3) * TWBSky_Hash(cell + 5.9);
    half star = saturate(1.0 - distance(p, middle) / size) * step(0.80, r);
    return star * star * (0.65h + 0.35h * sin(_Time.y * (1.5 + 3.0 * r) + r * 40.0));
}

float TWBSky_Billow(float2 xz, float lod)
{
    half a = SAMPLE_TEXTURE2D_LOD(_TWBSkyNoise, TWB_SKY_SAMPLER, (xz - _TWBSkyDrift.xy * 0.30) / _TWBSkyBelow.z, lod).r;
    half2 b = SAMPLE_TEXTURE2D_LOD(_TWBSkyNoise, TWB_SKY_SAMPLER, (xz - _TWBSkyDrift.xy * 0.42) / (_TWBSkyBelow.z * 0.29) + 0.53, lod + 0.7).rg;
    return a * 0.60 + b.x * 0.24 + b.y * 0.16;
}

// Past the map's edge the land ends in a sea of mist that reaches to the horizon.
half3 TWBSky_Below(float3 eye, float3 d)
{
    float down = max(-d.y, 0.015), top = _TWBSkyBelow.x, high = _TWBSkyBelow.y;
    float3 p = eye + d * (max(eye.y - top, 0.5) / down);
    float away = distance(p, eye);
    float lod = clamp(log2(away / 260.0), 0.0, 5.0);
    float3 pace = d * (high / down / 7.0);
    float h = TWBSky_Billow(p.xz, lod), over = p.y - (top - high + h * high);
    UNITY_LOOP
    for (int i = 0; i < 7 && over > 0.0; i++)
    {
        float3 q = p + pace;
        float hq = TWBSky_Billow(q.xz, lod), next = q.y - (top - high + hq * high);
        if (next <= 0.0)
        {
            float k = over / max(over - next, 1e-3);
            p += pace * k;
            h = lerp(h, hq, k);
            break;
        }
        p = q; h = hq; over = next;
    }
    float2 to = _TWBSkyLight.xz / max(_TWBSkyLight.y, 0.3);
    half lit = saturate(0.50 + (h - TWBSky_Billow(p.xz + to * 7.0, lod + 0.5)) * 2.1) * lerp(0.45, 1.0, h);
    lit *= 1.0h - 0.55h * TWBSky_Heaps(p.xz + to * (_TWBSkyClouds.z - p.y), 1.0);
    half3 c = lerp(_TWBSkyMistShade.rgb, _TWBSkyMist.rgb, lit);
    half far = 1.0 - exp(-away * away * 1e-6 * _TWBSkyMist.w);
    half3 rim = TWBSky_Air(normalize(float3(d.x, 0.02, d.z)));
    return lerp(c, rim, far);
}

#endif
