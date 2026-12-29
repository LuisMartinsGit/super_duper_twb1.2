// TWBPaintedGround.hlsl
// A map painted as a whole (2026-12-24, first used by Fiendstone Pass). The
// terrain's own layers stop at eight, count NoWalk among them, and look the
// same on ground nobody walks as they were painted for the game; here a map
// brings up to sixteen tiled grounds of its own, laid over one another in a
// fixed order, each where the map's masks say. The layers stay what the game
// reads (NoWalk, the roads' dirt) and are not drawn.
//
//   grounds   a texture array, colour ready for the game's light
//   relief    the same slices: rg = tilt, b = the painted height
//   masks     two over the whole map; seven covers and the land they lie on
//
// TWO LANDS. A map can have two climates (a river between forest and dry
// land): mask B's blue says which, and every cover has one ground for each.
// Edges do not fade: a cover fills the low places of what lies under it first,
// so it breaks along tufts, stones and slabs.
// The last cover needs no mask: it is the bare cliff, wherever the ground is
// steep. The map's ground paint is multiplied over all of it, as over layers.
//
// A MAP WITH LAVA (TWBLavaLight.hlsl) reads mask B's alpha as the heat in the
// ground's cracks instead of the snow on what stands there, and the ground takes
// the melt's light: twbGroundGlow. A MAP DEEP IN SNOW (Broken Oath, 2026-12-25)
// needs neither and lays an eighth cover there, over all the others. A MAP OVER A
// SEA OF MIST (Stillspan, 2026-12-25; ../Span/TWBSpanMist.hlsl) lets the ground
// that falls away into it fade to it.
//
// PaintedGround.cs holds a map's table and TerrainLook sets it. Off (one test
// of a constant) on every other map.

#ifndef TWB_PAINTED_GROUND_INCLUDED
#define TWB_PAINTED_GROUND_INCLUDED

#define TWB_GROUND_COVERS 7

// The includer names a repeating, trilinear sampler, or the grounds bring their
// own: the terrain shader already uses all sixteen a pixel shader may have.
#ifndef TWB_GROUND_SAMPLER
SAMPLER(sampler_TWBGrounds);
#define TWB_GROUND_SAMPLER sampler_TWBGrounds
#else
#define TWB_MIST_SAMPLER TWB_GROUND_SAMPLER      // no room for the mist's own either
#endif

#include "TWBLavaLight.hlsl"
#include "../Span/TWBSpanMist.hlsl"

TEXTURE2D_ARRAY(_TWBGrounds);
TEXTURE2D_ARRAY(_TWBGroundRelief);
TEXTURE2D(_TWBGroundMaskA);          // covers 1-4
TEXTURE2D(_TWBGroundMaskB);          // r, g: covers 5 and 6, b: the land (0 first, 1 second), a: how deep snow lies on what stands here (with lava: heat in the cracks; or the eighth cover)
float _TWBPaintedGroundOn;           // 0 = off
float4 _TWBGroundBase[2];            // each land's own ground. x: slice, y: 1 / tile (m), z: 1 / its second tile, w: how far that one is turned
float4 _TWBGroundCover[14];          // first land's covers, then the second's. x: slice, y: 1 / tile, z: how soft its edge is, w: its brightness
float4 _TWBGroundWithin[14];         // a finer ground worked into the cover. x: slice, y: 1 / tile, z: its share, w: 1 = seen from the side where the ground is steep
float4 _TWBGroundExtra[2];           // the eighth cover, one for each land, as _TWBGroundBase: two sizes of one ground
float4 _TWBGroundExtraEdge[2];       // x: how soft its edge is, y: its brightness, z: 1 = the map has one
float4 _TWBGroundCliff;              // how steep ground is bare cliff. x: from this height of its normal on, y: altogether
float4 _TWBGroundBounce[2];          // rgb: light each land's ground throws on a cliff, as strong as an upright face gets it, w: which of its covers is standing water, counted from 1 (0: none)

// What of that light falls here; none on a map that is not painted.
static half3 twbGroundBounce = half3(0.0h, 0.0h, 0.0h);
// The melt's light on this ground, and the fire in its cracks; none on a map without lava.
static half3 twbGroundGlow = half3(0.0h, 0.0h, 0.0h);
// How surely the painted ground is standing water here, and how high it stands (../Water/TWBWetGround.hlsl).
static half twbGroundPool = 0.0h;
static half twbGroundHeight = 0.5h;

struct TWBGroundView
{
    float2 top, x, z;                // metres: from above, and along world X and Z
    float4 dTop, dX, dZ;             // their screen gradients (xy = ddx, zw = ddy)
    half side;                       // 0 = from above, 1 = from the side
    half faceX;                      // share of the X-facing view in the side part
};

struct TWBGroundRead
{
    half3 colour;
    half2 tilt;
    half height;
};

TWBGroundRead TWBGround_Slice(float slice, float perMetre, TWBGroundView v, half side)
{
    TWBGroundRead g;
    half3 c = 0.0h, r = 0.0h;
    UNITY_BRANCH if (side < 1.0h)
    {
        c += (1.0h - side) * SAMPLE_TEXTURE2D_ARRAY_GRAD(_TWBGrounds, TWB_GROUND_SAMPLER, v.top * perMetre, slice, v.dTop.xy * perMetre, v.dTop.zw * perMetre).rgb;
        r += (1.0h - side) * SAMPLE_TEXTURE2D_ARRAY_GRAD(_TWBGroundRelief, TWB_GROUND_SAMPLER, v.top * perMetre, slice, v.dTop.xy * perMetre, v.dTop.zw * perMetre).rgb;
    }
    UNITY_BRANCH if (side > 0.0h)
    {
        half wx = side * v.faceX, wz = side - wx;
        c += wx * SAMPLE_TEXTURE2D_ARRAY_GRAD(_TWBGrounds, TWB_GROUND_SAMPLER, v.x * perMetre, slice, v.dX.xy * perMetre, v.dX.zw * perMetre).rgb;
        c += wz * SAMPLE_TEXTURE2D_ARRAY_GRAD(_TWBGrounds, TWB_GROUND_SAMPLER, v.z * perMetre, slice, v.dZ.xy * perMetre, v.dZ.zw * perMetre).rgb;
        half hx = SAMPLE_TEXTURE2D_ARRAY_GRAD(_TWBGroundRelief, TWB_GROUND_SAMPLER, v.x * perMetre, slice, v.dX.xy * perMetre, v.dX.zw * perMetre).b;
        half hz = SAMPLE_TEXTURE2D_ARRAY_GRAD(_TWBGroundRelief, TWB_GROUND_SAMPLER, v.z * perMetre, slice, v.dZ.xy * perMetre, v.dZ.zw * perMetre).b;
        r += half3(side * 0.5h, side * 0.5h, wx * hx + wz * hz);
    }
    g.colour = c;
    g.tilt = r.rg * 2.0h - 1.0h;
    g.height = r.b;
    return g;
}

// Two scales of one ground, in broad patches: no tile is seen to repeat.
TWBGroundRead TWBGround_Base(float4 base, TWBGroundView v, half patch)
{
    TWBGroundRead g = (TWBGroundRead)0;
    UNITY_BRANCH if (patch < 1.0h) g = TWBGround_Slice(base.x, base.y, v, 0.0h);
    UNITY_BRANCH if (patch > 0.0h)
    {
        float s = sin(base.w), c = cos(base.w);
        float2x2 turn = float2x2(c, -s, s, c);
        TWBGroundView w = v;
        w.top = mul(turn, v.top);
        w.dTop = float4(mul(turn, v.dTop.xy), mul(turn, v.dTop.zw));
        TWBGroundRead b = TWBGround_Slice(base.x, base.z, w, 0.0h);
        b.tilt = mul(b.tilt, turn);
        g.colour = lerp(g.colour, b.colour, patch);
        g.tilt = lerp(g.tilt, b.tilt, patch);
        g.height = lerp(g.height, b.height, patch);
    }
    return g;
}

// dxz, dy_: the screen gradients of the world position (xy = ddx, zw = ddy; x = ddx, y = ddy).
void TWBPaintedGround(float3 positionWS, half3 geoNormalWS, float2 terrainUV, float4 dUV, float4 dxz, float2 dy_, float patchNoise,
    out half3 albedo, out half3 normalTS)
{
    TWBGroundView v;
    v.top = positionWS.xz;
    v.x = positionWS.zy;
    v.z = positionWS.xy;
    v.dTop = dxz;
    v.dX = float4(dxz.y, dy_.x, dxz.w, dy_.y);
    v.dZ = float4(dxz.x, dy_.x, dxz.z, dy_.y);
    v.side = smoothstep(0.78h, 0.58h, geoNormalWS.y);
    half2 facing = abs(geoNormalWS.xz);
    v.faceX = smoothstep(0.3h, 0.7h, facing.x / max(facing.x + facing.y, 1e-4h));

    half4 a = SAMPLE_TEXTURE2D_GRAD(_TWBGroundMaskA, sampler_LinearClamp, terrainUV, dUV.xy, dUV.zw);
    half4 b = SAMPLE_TEXTURE2D_GRAD(_TWBGroundMaskB, sampler_LinearClamp, terrainUV, dUV.xy, dUV.zw);

    // What each land is made of.
    half land = b.b, patch = smoothstep(0.44, 0.56, patchNoise);
    TWBGroundRead g = (TWBGroundRead)0;
    UNITY_BRANCH if (land < 0.65h) g = TWBGround_Base(_TWBGroundBase[0], v, patch);
    UNITY_BRANCH if (land > 0.35h)
    {
        TWBGroundRead other = TWBGround_Base(_TWBGroundBase[1], v, patch);
        half w = smoothstep(0.35h, 0.65h, land);
        g.colour = lerp(g.colour, other.colour, w);
        g.tilt = lerp(g.tilt, other.tilt, w);
        g.height = lerp(g.height, other.height, w);
    }

    twbGroundBounce = lerp(_TWBGroundBounce[0].rgb, _TWBGroundBounce[1].rgb, smoothstep(0.35h, 0.65h, land)) * (1.0h - saturate(geoNormalWS.y));

    // What lies on it. A cover belongs to one land and gives way along the seam, but for
    // what both have there: a track or the mud of a ford goes through.
    int first = land > 0.5h ? TWB_GROUND_COVERS : 0;
    half seam = saturate(abs(land - 0.5h) * 4.0h);
    half weights[TWB_GROUND_COVERS];
    weights[0] = a.r;
    weights[1] = a.g;
    weights[2] = a.b;
    weights[3] = a.a;
    weights[4] = b.r;
    weights[5] = b.g;
    weights[6] = smoothstep(_TWBGroundCliff.x, _TWBGroundCliff.y, geoNormalWS.y) * (1.0h - smoothstep(0.05h, 0.5h, b.g));
    int pool = (int)round(_TWBGroundBounce[land > 0.5h ? 1 : 0].w) - 1;
    UNITY_UNROLL for (int k = 0; k < TWB_GROUND_COVERS; k++)
    {
        half w = weights[k] * (k > 4 || abs(_TWBGroundCover[k].x - _TWBGroundCover[k + TWB_GROUND_COVERS].x) < 0.5 ? 1.0h : seam);
        UNITY_BRANCH if (w > 0.004h)
        {
            float4 cover = _TWBGroundCover[first + k], within = _TWBGroundWithin[first + k];
            half side = within.w > 0.5 ? v.side : 0.0h;
            TWBGroundRead t = TWBGround_Slice(cover.x, cover.y, v, side);
            half e = (t.height - g.height) * 0.55h + w * 2.0h - 1.0h;
            half f = smoothstep(-cover.z, cover.z, e) * smoothstep(0.0h, 0.06h, w);
            UNITY_BRANCH if (within.z > 0.0)
            {
                TWBGroundRead fine = TWBGround_Slice(within.x, within.y, v, side);
                t.colour = lerp(t.colour, fine.colour, within.z);
                t.tilt = lerp(t.tilt, fine.tilt, within.z);
            }
            g.colour = lerp(g.colour, t.colour * cover.w, f);
            g.tilt = lerp(g.tilt, t.tilt, f);
            g.height = lerp(g.height, t.height, f);
            // Pads and duckweed stand above the water they float on.
            twbGroundPool = k == pool ? f * smoothstep(0.285h, 0.240h, t.height) : twbGroundPool * (1.0h - f);
        }
    }

    // The eighth cover lies on top.
    int which = land > 0.5h ? 1 : 0;
    float4 last = _TWBGroundExtraEdge[which];
    half most = b.a * seam * last.z;
    UNITY_BRANCH if (most > 0.004h)
    {
        TWBGroundRead t = TWBGround_Base(_TWBGroundExtra[which], v, patch);
        half e = (t.height - g.height) * 0.55h + most * 2.0h - 1.0h;
        half f = smoothstep(-last.x, last.x, e) * smoothstep(0.0h, 0.06h, most);
        g.colour = lerp(g.colour, t.colour * last.y, f);
        g.tilt = lerp(g.tilt, t.tilt, f);
        g.height = lerp(g.height, t.height, f);
        twbGroundPool *= 1.0h - f;
    }

    twbGroundHeight = g.height;
    albedo = g.colour;
    if (_TWBLavaOn > 0.5) twbGroundGlow = TWBLavaGlow(terrainUV, positionWS, geoNormalWS, 1.15h, albedo) + TWBLavaCracks(g.height, b.a);
    half sunk = TWBMist_Depth(positionWS);
    UNITY_BRANCH if (sunk > 0.004h)
    {
        twbGroundGlow += TWBMist_At(positionWS.xz, 0.25).rgb * sunk;
        albedo *= 1.0h - sunk;
    }
    half2 tilt = g.tilt * 0.85h;
    normalTS = half3(tilt, sqrt(saturate(1.0h - dot(tilt, tilt))));
}

#endif
