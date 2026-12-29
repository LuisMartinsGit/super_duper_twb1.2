// TWBCitadelLook.hlsl
// What the shaders of Fiendstone Pass share (docs/Design/Maps/Fiendstone_Pass.md
// § The look): rock, trees and undergrowth of the forest bank, the dry bank and
// the citadel's masonry. Lighting, wind and noise are the savannah's
// (TWBSavannahLit.hlsl); what is new here is that things wear the ground they
// stand on: the map's painted grounds are one texture array for the whole
// world (TWBPaintedGround.hlsl), so moss, dust and snow on a boulder are the
// very moss, dust and snow about its foot.
//
// Mesh colours ("paint", from the Blender kit):
//   rock     r = painted edge light (0.5 = plain face), g = height in the piece, b = tone of the block
//   leaves   r = light from inside to top, g = how readily snow stays, b = tone of the card, a = 0 on bark
//   blades   r = 0 at the root, 1 at the tip, g = 1 on seed heads, b = tone of the blade
//   masonry  r = kind of stone (x 255), g = height over the ground (x 14 m), b = tone of the block
//
// The last step of each colour is a fit: it takes the colours of the approved
// Blender renders to the albedo that shows the same colours under the game's
// light and grading (DayNightCycle.asset).

#ifndef TWB_CITADEL_LOOK_INCLUDED
#define TWB_CITADEL_LOOK_INCLUDED

// Matte, like the rest of the painting: neither sun nor sky is mirrored.
#define _SPECULARHIGHLIGHTS_OFF
#define _ENVIRONMENTREFLECTIONS_OFF
#include "../Savannah/TWBSavannahLit.hlsl"
#include "../Terrain/TWBPaintedGround.hlsl"
#include "../Curse/TWBCurseField.hlsl"

// One of the map's grounds. slice: x = which, y = metres of a tile. a: its painted height.
half4 Ground(float2 slice, float2 metres)
{
    float2 uv = metres / max(slice.y, 0.1);
    return half4(SAMPLE_TEXTURE2D_ARRAY(_TWBGrounds, sampler_TWBGrounds, uv, slice.x).rgb,
                 SAMPLE_TEXTURE2D_ARRAY(_TWBGroundRelief, sampler_TWBGrounds, uv, slice.x).b);
}

half3 GroundColour(float2 slice, float2 metres)
{
    return SAMPLE_TEXTURE2D_ARRAY(_TWBGrounds, sampler_TWBGrounds, metres / max(slice.y, 0.1), slice.x).rgb;
}

// For the vertex shader. x: the land at xz (0 the dry one, 1 the forest), y: how deep snow lies there (0..1.65).
float2 LandAt(float2 xz)
{
    if (_TWBPaintedGroundOn < 0.5) return float2(0.0, 0.0);
    float4 m = SAMPLE_TEXTURE2D_LOD(_TWBGroundMaskB, sampler_LinearClamp, TWBS_MapUV(xz), 0);
    return float2(m.b, m.a * 1.65);
}

float SnowOnRock(float depth) { return saturate(depth * 1.25); }
float SnowOnLeaves(float depth) { return saturate((depth - 0.35) / 1.4) * 0.36; }

// Lit like everything else, and by the ground: what the sun leaves dark on a
// wall or a cliff, the bright ground before it lights again. bounce: that
// light, as strong as a face standing upright gets it at the hour the maps were
// painted at; by night there is only as much of it as there is light on the ground.
half4 ShadeStanding(float3 positionWS, float4 positionCS, half3 n, half3 albedo, half smoothness, half fog, half3 bounce)
{
    half4 c = TWBS_Shade(positionWS, positionCS, n, albedo, smoothness, 0.0h, fog);
    c.rgb += albedo * bounce * TWBS_DAYLIGHT * (1.0h - saturate(n.y));
    return c;
}

half3 ToGameLight(half3 c, half3 scale, half3 power)
{
    return scale * pow(max(c, half3(0.001, 0.001, 0.001)), power);
}

// How far the curse has a thing that stands at xz (0..1): it holds still then.
float Taken(float2 xz) { return smoothstep(0.12, 0.40, TWBC_ReachAt(xz)); }

#endif
