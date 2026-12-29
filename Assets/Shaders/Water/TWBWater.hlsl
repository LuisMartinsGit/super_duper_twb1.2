// TWBWater.hlsl
// Living water (docs/Design/Sky_And_Weather.md § 6), for the shader every painted map's
// water wears (Savannah/TWBSavannahWater.shader):
//
//   one sees into it   the bed behind it, bent by the waves, with the light they
//                      gather dancing on it, and lost in the painted colour the deeper it is
//   it mirrors         the match's one sky (Sky/TWBSky.hlsl) and what stands behind it on
//                      screen
//   it moves           by a film of real waves (tools/sky/waves.py); a river's run down its
//                      own current (tools/maps/water_flow.py), the sea's come in to the shore
//   it foams           along the shore, round what stands in it, on rapids and breakers
//
// Include after TWBSavannahLit.hlsl. The shader brings _Flow, _MapRect and the numbers, and
// says TWBW_Pixel first. Nothing here asks for gradients, so all of it may stand in a branch.

#ifndef TWB_WATER_INCLUDED
#define TWB_WATER_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#include "../Sky/TWBSky.hlsl"
#include "TWBWaves.hlsl"

struct TWBWSurface
{
    float2 slope;       // of the surface, east and north
    float light;        // gathered on the bed by the waves, 1 on average
    float foam;         // how much foam lies there, 0..1, before it is broken up
    float3 pattern;     // the foam's own picture there: lace, froth, what breaks it up
    float drawn;        // how much of it a current has drawn out, 0..1,
    float strands;      // and how white that is there: broken up already
    float open;         // how much of an open sea it is there, 0..1
    float shore;        // metres to the shore
};

struct TWBWStream
{
    float2 along;       // m/s
    float shore;        // metres to the shore
    float extra;        // white water, or how open the sea is there
};

TWBWStream TWBW_StreamAt(TEXTURE2D_PARAM(flow, s), float2 xz, float4 rect)
{
    float4 f = SAMPLE_TEXTURE2D_LOD(flow, s, (xz - rect.xy) / max(rect.zw, 1.0), 0);
    TWBWStream o;
    o.along = (f.xy * 2.0 - 1.0) * TWBW_FASTEST;
    o.along *= smoothstep(0.02, 0.07, length(o.along));      // the picture's half is not quite still
    o.shore = f.z * f.z * TWBW_REACH;
    o.extra = f.w;
    return o;
}

// Water that runs. The map is laid with squares; in each the waves are drawn down its own current, at its
// own speed for ever, and one fades into the next: nothing is stretched, and nothing jumps back.
// Headings and speeds are told in steps, so neighbours mostly have the same ones and their pictures run
// on as one: when each square had its own, the foam lay in a clot in the middle of every square.
TWBWSurface TWBW_River(TEXTURE2D_PARAM(flow, s), float2 p, float4 rect, float time)
{
    const float cell = 6.5, tile = 7.5, turn = 0.19634954, step_ = 0.15, home = 5.0;
    float2 g = p / cell - 0.5, first = floor(g), k = g - first;
    k = k * k * (3.0 - 2.0 * k);
    TWBWSurface o = (TWBWSurface)0;
    TWBWStream mid = TWBW_StreamAt(TEXTURE2D_ARGS(flow, s), p, rect);
    float quick = saturate(length(mid.along) * 0.55 - 0.18);
    // On the rapids the current draws the foam out; what drifts elsewhere is flakes, and where the water tumbles it is froth.
    float rapid = max(mid.extra, quick * 0.42);
    o.drawn = smoothstep(0.04, 0.24, rapid) * (1.0 - smoothstep(0.48, 0.80, mid.extra));
    float weight[4], like[4], strands = 0.0, lanes = 0.0;
    int c;
    UNITY_UNROLL
    for (c = 0; c < 4; c++)
    {
        float2 corner = float2(c & 1, c >> 1), id = first + corner, middle = (id + 0.5) * cell, block = floor(id / home);
        float w = lerp(1.0 - k.x, k.x, corner.x) * lerp(1.0 - k.y, k.y, corner.y);
        TWBWStream here = TWBW_StreamAt(TEXTURE2D_ARGS(flow, s), middle, rect);
        float pace = round(length(here.along) / step_), way = pace > 0.5 ? round(atan2(here.along.y, here.along.x) / turn) : 0.0;
        float2 heading = float2(cos(way * turn), sin(way * turn)), across = float2(-heading.y, heading.x);
        // 420 m is a whole number of every picture's lengths below, so starting again is not seen.
        float2 at = float2(dot(p, heading) - fmod(pace * step_ * time, 420.0), dot(p, across)) + TWBW_Hash2(block) * 19.0;
        float4 wave = TWBW_Wave(at, tile, time);
        float rough = 0.30 + 0.62 * min(pace * step_, 1.1);
        o.slope += (heading * wave.x + across * wave.y) * (w * rough);
        o.light += w * wave.w;
        // It goes up and down with the waves it is torn from.
        float2 torn = at + float2(wave.y * 0.22, wave.x * 0.17 + wave.z * 0.13);
        o.pattern += w * TWBW_FoamPicture(torn, float2(7.0, 5.0)).rga;
        UNITY_BRANCH
        if (o.drawn > 0.01)
        {
            strands += w * max(TWBW_FoamPicture(torn, float2(12.0, 6.0)).b, TWBW_FoamPicture(torn + float2(2.7, 1.9), float2(5.0, 2.5)).b * 0.62);
            lanes += w * TWBW_FoamPicture(torn, float2(30.0, 15.0)).a;
        }
        weight[c] = w;
        like[c] = way + 64.0 * pace + 4096.0 * frac(dot(block, float2(0.137, 0.731)));
    }
    // Unlike waves on one another flatten each other.
    float square = 0.0;
    UNITY_UNROLL
    for (c = 0; c < 4; c++)
        square += weight[c] * (weight[0] * (abs(like[c] - like[0]) < 0.5 ? 1.0 : 0.0) + weight[1] * (abs(like[c] - like[1]) < 0.5 ? 1.0 : 0.0) +
                               weight[2] * (abs(like[c] - like[2]) < 0.5 ? 1.0 : 0.0) + weight[3] * (abs(like[c] - like[3]) < 0.5 ? 1.0 : 0.0));
    float whole = 1.0 / sqrt(max(square, 0.2));
    o.slope *= whole;
    strands = saturate(0.30 + (strands - 0.30) * whole);
    lanes = saturate(0.50 + (lanes - 0.50) * whole);
    // The current's foam lies in lanes, and between them one sees the bed.
    float much = min(rapid * 1.18, 0.86), lane = smoothstep(0.95 - much, 1.35 - much, lanes + 0.12);
    o.strands = smoothstep(0.30, 0.80, strands * lane) * (0.72 + 0.28 * o.pattern.y) * 0.60 + lane * (0.05 + strands * 0.15);
    o.foam = min(mid.extra * 0.90 + quick * 0.26, 0.84);
    o.shore = mid.shore;
    return o;
}

// Ponds and pools: only the wind on them.
TWBWSurface TWBW_Still(float2 p, float2 wind, float force, float time)
{
    TWBWSurface o = (TWBWSurface)0;
    float4 a = TWBW_WaveAlong(p, wind, 9.5, time * 0.75), b = TWBW_WaveAlong(p + 3.7, float2(wind.x * 0.80 - wind.y * 0.60, wind.x * 0.60 + wind.y * 0.80), 4.1, time * 1.1);
    o.slope = (a.xy * 0.42 + b.xy * 0.26) * (0.35 + 0.65 * force);
    o.light = lerp(a.w, b.w, 0.35);
    o.foam = 0.0;
    o.pattern = TWBW_FoamPicture(p + o.slope * 0.2, float2(6.0, 6.0)).rga;
    return o;
}

// The sea: waves before the wind, and breakers that follow the shore, however it bends.
TWBWSurface TWBW_Sea(TEXTURE2D_PARAM(flow, s), float2 p, float4 rect, float2 wind, float force, float time)
{
    TWBWSurface o = (TWBWSurface)0;
    TWBWStream here = TWBW_StreamAt(TEXTURE2D_ARGS(flow, s), p, rect);
    // Past the map's edge there is nothing but sea.
    float2 middle = rect.xy + rect.zw * 0.5;
    float outside = length(max(abs(p - middle) - rect.zw * 0.5, 0.0));
    here.shore += outside;
    here.extra = lerp(here.extra, 1.0, saturate(outside * 0.04));
    float open = saturate(here.extra * 1.15);
    o.open = open;
    o.shore = here.shore;
    float4 a = TWBW_WaveAlong(p, wind, 15.0, time), b = TWBW_WaveAlong(p + 5.3, float2(wind.x * 0.80 - wind.y * 0.60, wind.x * 0.60 + wind.y * 0.80), 5.3, time * 1.6);
    o.slope = (a.xy * (0.45 + 0.55 * open) + b.xy * 0.42) * (0.50 + 0.50 * force);
    o.light = lerp(a.w, b.w, 0.4);
    o.pattern = TWBW_FoamPicture(p + o.slope * 0.45 + wind * time * 0.10, float2(8.5, 8.5)).rga;

    // Which way the shore is.
    const float e = 1.2;
    float2 to = float2(TWBW_StreamAt(TEXTURE2D_ARGS(flow, s), p + float2(e, 0.0), rect).shore - TWBW_StreamAt(TEXTURE2D_ARGS(flow, s), p - float2(e, 0.0), rect).shore,
                       TWBW_StreamAt(TEXTURE2D_ARGS(flow, s), p + float2(0.0, e), rect).shore - TWBW_StreamAt(TEXTURE2D_ARGS(flow, s), p - float2(0.0, e), rect).shore) / (2.0 * e);
    float steady = saturate(length(to) * 1.4);
    const float apart = 6.8, every = 3.6;
    float uneven = TWBS_Noise(p * 0.075 + 3.0) * 1.7;
    float phase = here.shore / apart + time / every + uneven;
    float turn = floor(phase), part = phase - turn;                                    // 0: the crest is here, 1: the next one comes
    float each = TWBW_Hash2(float2(turn, 7.0)).x;                                       // no two alike
    float height = smoothstep(17.0, 4.0, here.shore) * smoothstep(0.0, 0.9, here.shore) * steady * (0.25 + 0.75 * open) * (0.55 + 0.45 * each) * (0.6 + 0.4 * force);
    float gap = TWBS_Noise(float2(dot(p, float2(-to.y, to.x)) * 0.16 + each * 40.0, turn * 3.1));   // a crest is not one line from end to end
    height *= smoothstep(0.20, 0.55, gap);
    float front = exp(-part * part * 170.0), back = exp(-part * 4.2);                    // steep before, long behind
    float rise = exp(-(1.0 - part) * (1.0 - part) * 26.0);
    o.slope += to * ((rise * 0.34 - front * 0.14) * height);
    o.foam = height * (front * 0.92 + back * 0.46 * smoothstep(9.0, 2.5, here.shore));
    // The last of it runs up the sand and back.
    float wash = 0.55 + 0.45 * sin((time / every + uneven) * 6.2831853);
    o.foam = max(o.foam, (0.35 + 0.65 * open) * smoothstep(0.9 + 1.5 * wash, 0.2 + 0.9 * wash, here.shore) * 0.62);
    return o;
}

float2 TWBW_ScreenOf(float3 p, out float eye)
{
    float4 c = TransformWorldToHClip(p);
    eye = c.w;
    return float2(c.x, c.y * _ProjectionParams.x) / max(c.w, 1e-3) * 0.5 + 0.5;
}

// No gradients: these are asked in loops.
float TWBW_SceneRaw(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, UnityStereoTransformScreenSpaceTex(uv), 0).r; }
float TWBW_SceneEye(float2 uv) { return LinearEyeDepth(TWBW_SceneRaw(uv), _ZBufferParams); }
half3 TWBW_SceneColour(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, UnityStereoTransformScreenSpaceTex(uv), 0).rgb; }

// What stands behind the water on screen, seen in it. a: how surely it was found.
half4 TWBW_Banks(float3 p, float3 r, float2 pixel)
{
    const float reach = 26.0;
    float jitter = InterleavedGradientNoise(pixel, 0), last = 0.0, eye;
    UNITY_LOOP
    for (int i = 0; i < 15; i++)
    {
        float k = (i + jitter) / 15.0, t = 0.10 + reach * k * k;
        float2 uv = TWBW_ScreenOf(p + r * t, eye);
        if (any(uv < 0.0) || any(uv > 1.0) || eye <= 0.1) break;
        float gap = eye - TWBW_SceneEye(uv);
        if (gap > 0.0 && gap < 0.7 + t * 0.30)
        {
            float low = last, high = t;
            UNITY_UNROLL
            for (int j = 0; j < 4; j++)
            {
                float mid = 0.5 * (low + high);
                float2 at = TWBW_ScreenOf(p + r * mid, eye);
                if (eye - TWBW_SceneEye(at) > 0.0) { high = mid; uv = at; } else low = mid;
            }
            float2 rim = smoothstep(0.0, 0.07, uv) * smoothstep(1.0, 0.93, uv);
            return half4(TWBW_SceneColour(uv), rim.x * rim.y * smoothstep(1.0, 0.55, high / reach));
        }
        last = t;
    }
    return half4(0.0h, 0.0h, 0.0h, 0.0h);
}

#endif
