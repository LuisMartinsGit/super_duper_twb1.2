// TWBWaves.hlsl
// What every water of ours is made of: a film of real waves (tools/sky/waves.py), a
// picture of foam, the sun on the waves and the rings of raindrops. The rivers and
// seas read it (TWBWater.hlsl) and what stands on the ground (TWBWetGround.hlsl).
//
// Include after URP's Core.hlsl. A shader without room for two samplers more names a
// repeating one it has as TWBW_SAMPLER. The including pass says TWBW_Pixel first. Nothing
// here asks for gradients, so all of it may stand in a branch.

#ifndef TWB_WAVES_INCLUDED
#define TWB_WAVES_INCLUDED

TEXTURE2D_ARRAY(_TWBWaves);     // the film: rg slope, b height, a light gathered on the bed
TEXTURE2D(_TWBFoam);            // r lace, g froth, b streaks along x, a what breaks them up
#ifdef TWBW_SAMPLER
#define TWBW_FILM_SAMPLER TWBW_SAMPLER
#define TWBW_FOAM_SAMPLER TWBW_SAMPLER
#else
SAMPLER(sampler_TWBWaves);
SAMPLER(sampler_TWBFoam);
#define TWBW_FILM_SAMPLER sampler_TWBWaves
#define TWBW_FOAM_SAMPLER sampler_TWBFoam
#endif
float4 _TWBWater;               // x: 1 while a match runs and all this is there

#define TWBW_FRAMES 32.0
#define TWBW_LOOP 4.0
#define TWBW_SLOPE 0.62
#define TWBW_FASTEST 3.0
#define TWBW_REACH 40.0

static float TWBW_Pixel;        // metres of water under a pixel

// The smaller picture to read, for one of so many pixels over so many metres.
float TWBW_Lod(float pixels, float metres) { return max(log2(max(TWBW_Pixel, 1e-4) * pixels / metres), 0.0); }

float2 TWBW_Hash2(float2 p)
{
    float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.xx + q.yz) * q.zy);
}

float4 TWBW_FoamPicture(float2 at, float2 metres)
{
    return SAMPLE_TEXTURE2D_LOD(_TWBFoam, TWBW_FOAM_SAMPLER, at / metres, TWBW_Lod(512.0, metres.y));
}

// xy: slope along the picture's x and y, z: height -1..1, w: light on the bed (1 on average)
float4 TWBW_Wave(float2 at, float metres, float time)
{
    float2 uv = at / metres;
    float lod = TWBW_Lod(256.0, metres);
    float f = frac(time / TWBW_LOOP) * TWBW_FRAMES, a = min(floor(f), TWBW_FRAMES - 1.0);
    float4 s = lerp(SAMPLE_TEXTURE2D_ARRAY_LOD(_TWBWaves, TWBW_FILM_SAMPLER, uv, a, lod),
                    SAMPLE_TEXTURE2D_ARRAY_LOD(_TWBWaves, TWBW_FILM_SAMPLER, uv, fmod(a + 1.0, TWBW_FRAMES), lod), f - a);
    return float4((s.xy * 2.0 - 1.0) * TWBW_SLOPE, s.z * 2.0 - 1.0, s.w * s.w * 6.0);
}

// The same with the picture's x turned to a heading.
float4 TWBW_WaveAlong(float2 p, float2 heading, float metres, float time)
{
    float2 across = float2(-heading.y, heading.x);
    float4 w = TWBW_Wave(float2(dot(p, heading), dot(p, across)), metres, time);
    w.xy = heading * w.x + across * w.y;
    return w;
}

// The sun on the faces of the waves: a broad sheen, and on what is steep and near its glitter. From
// afar a pixel holds many faces and none of them alone, so it is a softer light then, not more dots.
float TWBW_Sun(float2 p, float2 slope, float3 toSun, float3 view, float time)
{
    float far = saturate(TWBW_Pixel * 11.0 - 0.15);
    float2 fine = TWBW_Wave(float2(p.x * 0.80 - p.y * 0.60, p.x * 0.60 + p.y * 0.80), 2.6, time * 1.9).xy * (0.55 * (1.0 - far));
    float2 f = slope * 1.15 + float2(fine.x * 0.80 + fine.y * 0.60, fine.y * 0.80 - fine.x * 0.60);
    float3 middle = normalize(toSun + view);
    float face = saturate(dot(normalize(float3(-f.x, 1.0, -f.y)), middle)), whole = saturate(dot(normalize(float3(-slope.x * 0.8, 1.0, -slope.y * 0.8)), middle));
    return pow(face, lerp(2200.0, 700.0, far)) * lerp(5.5, 1.5, far) + pow(whole, 70.0) * 0.13;
}

// Rings where drops fall: the slope they add.
float2 TWBW_Rings(float2 p, float rain, float time)
{
    float2 slope = 0.0;
    UNITY_UNROLL
    for (int layer = 0; layer < 3; layer++)
    {
        float2 g = p * (1.55 + 0.45 * layer) + layer * 11.3, cell = floor(g);
        float2 r = TWBW_Hash2(cell + layer * 31.0);
        float beat = time * (0.85 + 0.3 * r.y) + r.x, born = floor(beat), life = beat - born;
        float2 again = TWBW_Hash2(cell + born * 3.7 + layer * 17.0), way = g - (cell + 0.5 + (again - 0.5) * 0.36);
        float d = length(way), ring = d - life * 0.34;
        float wave = sin(ring * 46.0) * exp(-ring * ring * 520.0) * (1.0 - life) * smoothstep(0.50, 0.38, d);
        slope += way / max(d, 1e-3) * wave * step(again.x, rain * 0.9);
    }
    return slope;
}

#endif
