// TWBTerrainLitPasses.hlsl
// Copy of URP TerrainLitPasses.hlsl (com.unity.render-pipelines.universal
// 17.x / Unity 6) with additions marked TWB. In SplatmapFragment:
// ApplyTWBGroundOverlays() after the splat mix and before lighting blends the
// dynamic world-mask overlays (Alanthor slate / blood) per-pixel; the curse's
// crystal shell (Shaders/Curse) bends the layers' coordinates before they are
// read and is laid over the result. See TWBTerrainOverlays.hlsl. If the URP
// package is upgraded, re-diff this file against the package original.

#ifndef UNIVERSAL_TERRAIN_LIT_PASSES_INCLUDED
#define UNIVERSAL_TERRAIN_LIT_PASSES_INCLUDED

#include "../Sky/TWBSunCookie.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "../Sky/TWBWeather.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/UnityGBuffer.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#include "TWBTerrainOverlays.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float2 texcoord : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 uvMainAndLM              : TEXCOORD0; // xy: control, zw: lightmap
    #ifndef TERRAIN_SPLAT_BASEPASS
        float4 uvSplat01                : TEXCOORD1; // xy: splat0, zw: splat1
        float4 uvSplat23                : TEXCOORD2; // xy: splat2, zw: splat3
    #endif

    #if defined(_NORMALMAP) && !defined(ENABLE_TERRAIN_PERPIXEL_NORMAL)
        half4 normal                    : TEXCOORD3;    // xyz: normal, w: viewDir.x
        half4 tangent                   : TEXCOORD4;    // xyz: tangent, w: viewDir.y
        half4 bitangent                 : TEXCOORD5;    // xyz: bitangent, w: viewDir.z
    #else
        half3 normal                    : TEXCOORD3;
        half3 vertexSH                  : TEXCOORD4; // SH
    #endif

    #ifdef _ADDITIONAL_LIGHTS_VERTEX
        half4 fogFactorAndVertexLight   : TEXCOORD6; // x: fogFactor, yzw: vertex light
    #else
        half  fogFactor                 : TEXCOORD6;
    #endif

    float3 positionWS               : TEXCOORD7;

    #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
        float4 shadowCoord              : TEXCOORD8;
    #endif

#if defined(DYNAMICLIGHTMAP_ON)
    float2 dynamicLightmapUV        : TEXCOORD9;
#endif

#ifdef USE_APV_PROBE_OCCLUSION
    float4 probeOcclusion           : TEXCOORD10;
#endif

    float4 clipPos                  : SV_POSITION;
    UNITY_VERTEX_OUTPUT_STEREO
};

void InitializeInputData(Varyings IN, half3 normalTS, out InputData inputData)
{
    inputData = (InputData)0;

    inputData.positionWS = IN.positionWS;
    inputData.positionCS = IN.clipPos;

    #if defined(_NORMALMAP) && !defined(ENABLE_TERRAIN_PERPIXEL_NORMAL)
        half3 viewDirWS = half3(IN.normal.w, IN.tangent.w, IN.bitangent.w);
        inputData.tangentToWorld = half3x3(-IN.tangent.xyz, IN.bitangent.xyz, IN.normal.xyz);
        inputData.normalWS = TransformTangentToWorld(normalTS, inputData.tangentToWorld);
        half3 SH = 0;
    #elif defined(ENABLE_TERRAIN_PERPIXEL_NORMAL)
        half3 viewDirWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
        float2 sampleCoords = (IN.uvMainAndLM.xy / _TerrainHeightmapRecipSize.zw + 0.5f) * _TerrainHeightmapRecipSize.xy;
        half3 normalWS = TransformObjectToWorldNormal(normalize(SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, sampleCoords).rgb * 2 - 1));
        half3 tangentWS = cross(GetObjectToWorldMatrix()._13_23_33, normalWS);
        inputData.normalWS = TransformTangentToWorld(normalTS, half3x3(-tangentWS, cross(normalWS, tangentWS), normalWS));
        half3 SH = IN.vertexSH;
    #else
        half3 viewDirWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
        inputData.normalWS = IN.normal;
        half3 SH = IN.vertexSH;
    #endif

    inputData.normalWS = NormalizeNormalPerPixel(inputData.normalWS);
    inputData.viewDirectionWS = viewDirWS;

    #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
        inputData.shadowCoord = IN.shadowCoord;
    #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        inputData.shadowCoord = TransformWorldToShadowCoord(inputData.positionWS);
    #else
        inputData.shadowCoord = float4(0, 0, 0, 0);
    #endif

    #ifdef _ADDITIONAL_LIGHTS_VERTEX
        inputData.fogCoord = InitializeInputDataFog(float4(IN.positionWS, 1.0), IN.fogFactorAndVertexLight.x);
        inputData.vertexLighting = IN.fogFactorAndVertexLight.yzw;
    #else
    inputData.fogCoord = InitializeInputDataFog(float4(IN.positionWS, 1.0), IN.fogFactor);
    #endif

    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.clipPos);

    #if defined(DEBUG_DISPLAY)
    #if defined(DYNAMICLIGHTMAP_ON)
    inputData.dynamicLightmapUV = IN.dynamicLightmapUV;
    #endif
    #if defined(LIGHTMAP_ON)
    inputData.staticLightmapUV = IN.uvMainAndLM.zw;
    #else
    inputData.vertexSH = SH;
    #endif
    #if defined(USE_APV_PROBE_OCCLUSION)
    inputData.probeOcclusion = input.probeOcclusion;
    #endif
    #endif
}

void InitializeBakedGIData(Varyings IN, inout InputData inputData)
{
    #if defined(_NORMALMAP) && !defined(ENABLE_TERRAIN_PERPIXEL_NORMAL)
    half3 SH = 0;
    #else
    half3 SH = IN.vertexSH;
    #endif

#if defined(DYNAMICLIGHTMAP_ON)
    inputData.bakedGI = SAMPLE_GI(IN.uvMainAndLM.zw, IN.dynamicLightmapUV, SH, inputData.normalWS);
    inputData.shadowMask = SAMPLE_SHADOWMASK(IN.uvMainAndLM.zw);
#elif !defined(LIGHTMAP_ON) && (defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2))
    inputData.bakedGI = SAMPLE_GI(SH,
        GetAbsolutePositionWS(inputData.positionWS),
        inputData.normalWS,
        inputData.viewDirectionWS,
        inputData.positionCS.xy,
        IN.probeOcclusion,
        inputData.shadowMask);
#else
    inputData.bakedGI = SAMPLE_GI(IN.uvMainAndLM.zw, SH, inputData.normalWS);
    inputData.shadowMask = SAMPLE_SHADOWMASK(IN.uvMainAndLM.zw);
#endif
}

#ifndef TERRAIN_SPLAT_BASEPASS

// ── TWB: anti-tiling (2026-11-12) ───────────────────────────────────────
// A tiled layer repeats visibly from an RTS camera. Each layer is sampled
// TWICE, each sample shifted by an offset that changes from one soft noise
// cell to the next, and the two are blended across the cell — the texture
// keeps its scale and its look, but no two neighbouring repeats line up
// (the "virtual pattern" trick). A broad brightness / warmth drift is then
// laid over the mixed ground. Both are OFF unless a map's TerrainLook
// component sets the globals, so every other map samples exactly as before.
float  _TWBAntiTile;        // 0 = off; else the offset strength, in repeats
float  _TWBAntiTileCells;   // noise cells per texture repeat
float  _TWBMacroVariation;  // 0 = off; else the brightness drift, 0..1
float4 _TWBMacroCells;      // xy: noise cells across the terrain

float TWBHash(float2 p)
{
    p = frac(p * float2(0.1031, 0.1030));
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x);
}

float TWBNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(TWBHash(i), TWBHash(i + float2(1, 0)), f.x),
                lerp(TWBHash(i + float2(0, 1)), TWBHash(i + float2(1, 1)), f.x), f.y);
}

struct TWBTile
{
    float2 uv, uvA, uvB, dx, dy;
    half f;
};

// Gradients given: safe to call inside a branch (no ddx there).
TWBTile TWBTileSetupGrad(float2 uv, float2 dx, float2 dy)
{
    TWBTile t;
    t.uv = uv; t.uvA = uv; t.uvB = uv; t.f = 0;
    t.dx = dx; t.dy = dy;
    if (_TWBAntiTile > 0.0)
    {
        float2 q = uv * _TWBAntiTileCells;
        float k = TWBNoise(q) * 0.65 + TWBNoise(q * 2.7 + 13.1) * 0.35;
        float l = k * 8.0;
        float i = floor(l);
        t.f = frac(l);
        t.uvA = uv + _TWBAntiTile * sin(float2(3.0, 7.0) * i);
        t.uvB = uv + _TWBAntiTile * sin(float2(3.0, 7.0) * (i + 1.0));
    }
    return t;
}

TWBTile TWBTileSetup(float2 uv) { return TWBTileSetupGrad(uv, ddx(uv), ddy(uv)); }

half4 TWBTileColor(TEXTURE2D_PARAM(tex, smp), TWBTile t)
{
    half4 a = SAMPLE_TEXTURE2D_GRAD(tex, smp, t.uvA, t.dx, t.dy);
    if (_TWBAntiTile <= 0.0) return a;
    half4 b = SAMPLE_TEXTURE2D_GRAD(tex, smp, t.uvB, t.dx, t.dy);
    half3 d = a.rgb - b.rgb;
    return lerp(a, b, smoothstep(0.2, 0.8, t.f - 0.1 * (d.r + d.g + d.b)));
}

half4 TWBTileNormal(TEXTURE2D_PARAM(tex, smp), TWBTile t)
{
    // smoothstep(0.2, 0.8, f) is exactly 0 below 0.2 and 1 above 0.8: there
    // only one of the two reads is used, so only that one is made (2026-11-26).
    if (_TWBAntiTile <= 0.0 || t.f <= 0.2) return SAMPLE_TEXTURE2D_GRAD(tex, smp, t.uvA, t.dx, t.dy);
    if (t.f >= 0.8) return SAMPLE_TEXTURE2D_GRAD(tex, smp, t.uvB, t.dx, t.dy);
    half4 a = SAMPLE_TEXTURE2D_GRAD(tex, smp, t.uvA, t.dx, t.dy);
    half4 b = SAMPLE_TEXTURE2D_GRAD(tex, smp, t.uvB, t.dx, t.dy);
    return lerp(a, b, smoothstep(0.2, 0.8, t.f));
}

// ── TWB: cliff projection ───────────────────────────────────────────────
// Terrain layers are mapped from above, so a steep face smears each texel
// down the cliff. Where the ground is steep the layer is instead projected
// from the side (along world X and Z, blended by the direction the face
// looks) at the layer's own tile size, and the layer's normal map fades to
// the geometric normal there. Off unless TerrainLook switches it on.
float  _TWBCliffProjection;  // 0 = off
float4 _TWBTerrainSize;      // xy: the terrain's size on X and Z, metres

struct TWBLayer
{
    TWBTile top;
    float2 uvX, uvZ;   // the side projections' coordinates; set up only where a face is steep
    float4 dX, dZ;     // their screen gradients (xy = ddx, zw = ddy), taken outside any branch
    half side;   // 0 = mapped from above, 1 = from the side
    half faceX;  // share of the X-facing projection in the side part
};

TWBLayer TWBLayerSetup(float2 uv, float2 tiling, float3 positionWS, half3 normalWS)
{
    TWBLayer l;
    l.top = TWBTileSetup(uv);
    float2 perMetre = tiling / max(_TWBTerrainSize.xy, 1.0);
    // Only the coordinates here: the noise for the side views is worked out in
    // TWBLayerColor, and only on a steep face (2026-11-26; it used to be done
    // for all three views of every layer on every pixel).
    l.uvX = float2(positionWS.z * perMetre.y, positionWS.y * perMetre.y);
    l.uvZ = float2(positionWS.x * perMetre.x, positionWS.y * perMetre.x);
    l.dX = float4(ddx(l.uvX), ddy(l.uvX));
    l.dZ = float4(ddx(l.uvZ), ddy(l.uvZ));
    l.side = _TWBCliffProjection > 0.0 ? smoothstep(0.78, 0.58, normalWS.y) : 0.0;
    half2 a = abs(normalWS.xz);
    half fx = a.x / max(a.x + a.y, 1e-4);
    l.faceX = smoothstep(0.3, 0.7, fx);
    return l;
}

half4 TWBLayerColor(TEXTURE2D_PARAM(tex, smp), TWBLayer l)
{
    half4 c = 0;
    if (l.side < 1.0) c += (1.0 - l.side) * TWBTileColor(TEXTURE2D_ARGS(tex, smp), l.top);
    if (l.side > 0.0)
    {
        if (l.faceX > 0.0) c += l.side * l.faceX * TWBTileColor(TEXTURE2D_ARGS(tex, smp), TWBTileSetupGrad(l.uvX, l.dX.xy, l.dX.zw));
        if (l.faceX < 1.0) c += l.side * (1.0 - l.faceX) * TWBTileColor(TEXTURE2D_ARGS(tex, smp), TWBTileSetupGrad(l.uvZ, l.dZ.xy, l.dZ.zw));
    }
    return c;
}

half3 TWBLayerNormal(TEXTURE2D_PARAM(tex, smp), TWBLayer l, half scale)
{
    half3 n = UnpackNormalScale(TWBTileNormal(TEXTURE2D_ARGS(tex, smp), l.top), scale);
    return lerp(n, half3(0, 0, 1), l.side);
}

half3 TWBMacroTint(float2 terrainUV)
{
    if (_TWBMacroVariation <= 0.0) return half3(1, 1, 1);
    float2 q = terrainUV * _TWBMacroCells.xy;
    float n = TWBNoise(q) * 0.6 + TWBNoise(q * 2.3 + 7.7) * 0.4;        // brightness
    float w = TWBNoise(q * 0.6 + 41.3);                                  // warm / cool
    half3 tint = lerp(half3(0.96, 1.0, 1.05), half3(1.05, 1.0, 0.94), w);
    return tint * (1.0 + _TWBMacroVariation * (n - 0.5) * 2.0);
}

// ── TWB: ground paint (2026-12-23) ──────────────────────────────────────
// A map can lay ONE texture over its whole terrain: the painter's colours,
// edges and shading, multiplied x2 over the layer mix (linear 0.5 = leave the
// layers as they are). The layers keep the close detail, the paint decides
// what the ground reads as from the RTS camera. Under the overlays, so
// curse, blood, roads and region lines are untouched. Off unless the map's
// TerrainLook carries a paint texture; its alpha is the tall grass's tone.
TEXTURE2D(_TWBGroundPaint);
float  _TWBGroundPaintOn;   // 0 = off

half3 TWBGroundPaint(float2 terrainUV, float2 dx, float2 dy)
{
    if (_TWBGroundPaintOn <= 0.0) return half3(1, 1, 1);
    return SAMPLE_TEXTURE2D_GRAD(_TWBGroundPaint, sampler_LinearClamp, terrainUV, dx, dy).rgb * 2.0;
}

// ── TWB: a map painted as a whole (2026-12-24): its own grounds in place of the layers.
// It borrows the first layer's sampler: this shader has none left to give it.
#define TWB_GROUND_SAMPLER sampler_Splat0
#include "TWBPaintedGround.hlsl"
#define TWBW_SAMPLER sampler_Splat0
#define TWB_SKY_SAMPLER sampler_Splat0
#include "../Water/TWBWetGround.hlsl"

void NormalMapMix(TWBLayer t0, TWBLayer t1, TWBLayer t2, TWBLayer t3, inout half4 splatControl, inout half3 mixedNormal)
{
    #if defined(_NORMALMAP)
        half3 nrm = half(0.0);
        // A layer with no weight here adds nothing: it is not read (2026-11-26).
        UNITY_BRANCH if (splatControl.r > 0.0h) nrm += splatControl.r * TWBLayerNormal(TEXTURE2D_ARGS(_Normal0, sampler_Normal0), t0, _NormalScale0);
        UNITY_BRANCH if (splatControl.g > 0.0h) nrm += splatControl.g * TWBLayerNormal(TEXTURE2D_ARGS(_Normal1, sampler_Normal0), t1, _NormalScale1);
        UNITY_BRANCH if (splatControl.b > 0.0h) nrm += splatControl.b * TWBLayerNormal(TEXTURE2D_ARGS(_Normal2, sampler_Normal0), t2, _NormalScale2);
        UNITY_BRANCH if (splatControl.a > 0.0h) nrm += splatControl.a * TWBLayerNormal(TEXTURE2D_ARGS(_Normal3, sampler_Normal0), t3, _NormalScale3);

        // avoid risk of NaN when normalizing.
        #if !HALF_IS_FLOAT
            nrm.z += half(0.01);
        #else
            nrm.z += 1e-5f;
        #endif

        mixedNormal = normalize(nrm.xyz);
    #endif
}

void SplatmapMix(float3 positionWS, half3 geoNormalWS, float4 uvMainAndLM, float4 uvSplat01, float4 uvSplat23, inout half4 splatControl, out half weight, out half4 mixedDiffuse, out half4 defaultSmoothness, inout half3 mixedNormal)
{
    half4 diffAlbedo[4];

    // TWB: a painted map (TWBPaintedGround.hlsl) is drawn once, by the first pass.
    float4 twbDxz = float4(ddx(positionWS.xz), ddy(positionWS.xz));
    float2 twbDy = float2(ddx(positionWS.y), ddy(positionWS.y));
    float4 twbDuv = float4(ddx(uvMainAndLM.xy), ddy(uvMainAndLM.xy));
    weight = 1.0h;
    mixedDiffuse = 0.0h;
    defaultSmoothness = 0.0h;
    UNITY_BRANCH if (_TWBPaintedGroundOn > 0.5)
    {
    #ifdef TERRAIN_SPLAT_ADDPASS
        clip(-1.0h);
    #endif
        half3 painted, paintedNormal;
        float2 q = positionWS.xz * 0.045;
        TWBPaintedGround(positionWS, geoNormalWS, uvMainAndLM.xy, twbDuv, twbDxz, twbDy,
            TWBNoise(q) * 0.65 + TWBNoise(q * 2.1 + 17.7) * 0.35, painted, paintedNormal);
        mixedDiffuse = half4(painted * TWBGroundPaint(uvMainAndLM.xy, twbDuv.xy, twbDuv.zw), 1.0h);
        mixedNormal = paintedNormal;
        splatControl = half4(1.0h, 0.0h, 0.0h, 0.0h);
        return;
    }

#ifdef TERRAIN_SPLAT_ADDPASS
    // The second pass draws layers 5-8 over the first: where none of them has
    // any weight the pixel is discarded below anyway, so before any reading.
    clip(dot(splatControl, 1.0h) <= 0.005h ? -1.0h : 1.0h);
#endif

    TWBLayer t0 = TWBLayerSetup(uvSplat01.xy, _Splat0_ST.xy, positionWS, geoNormalWS);
    TWBLayer t1 = TWBLayerSetup(uvSplat01.zw, _Splat1_ST.xy, positionWS, geoNormalWS);
    TWBLayer t2 = TWBLayerSetup(uvSplat23.xy, _Splat2_ST.xy, positionWS, geoNormalWS);
    TWBLayer t3 = TWBLayerSetup(uvSplat23.zw, _Splat3_ST.xy, positionWS, geoNormalWS);
    // A layer with no weight here is not read (2026-11-26). Its alpha only
    // ever meets that zero weight (smoothness, density blend), so 0 is exact.
    diffAlbedo[0] = 0; diffAlbedo[1] = 0; diffAlbedo[2] = 0; diffAlbedo[3] = 0;
    UNITY_BRANCH if (splatControl.r > 0.0h) diffAlbedo[0] = TWBLayerColor(TEXTURE2D_ARGS(_Splat0, sampler_Splat0), t0);
    UNITY_BRANCH if (splatControl.g > 0.0h) diffAlbedo[1] = TWBLayerColor(TEXTURE2D_ARGS(_Splat1, sampler_Splat0), t1);
    UNITY_BRANCH if (splatControl.b > 0.0h) diffAlbedo[2] = TWBLayerColor(TEXTURE2D_ARGS(_Splat2, sampler_Splat0), t2);
    UNITY_BRANCH if (splatControl.a > 0.0h) diffAlbedo[3] = TWBLayerColor(TEXTURE2D_ARGS(_Splat3, sampler_Splat0), t3);

    // This might be a bit of a gamble -- the assumption here is that if the diffuseMap has no
    // alpha channel, then diffAlbedo[n].a = 1.0 (and _DiffuseHasAlphaN = 0.0)
    // Prior to coming in, _SmoothnessN is actually set to max(_DiffuseHasAlphaN, _SmoothnessN)
    // This means that if we have an alpha channel, _SmoothnessN is locked to 1.0 and
    // otherwise, the true slider value is passed down and diffAlbedo[n].a == 1.0.
    defaultSmoothness = half4(diffAlbedo[0].a, diffAlbedo[1].a, diffAlbedo[2].a, diffAlbedo[3].a);
    defaultSmoothness *= half4(_Smoothness0, _Smoothness1, _Smoothness2, _Smoothness3);

#ifndef _TERRAIN_BLEND_HEIGHT // density blending
    if(_NumLayersCount <= 4)
    {
        // 20.0 is the number of steps in inputAlphaMask (Density mask. We decided 20 empirically)
        half4 opacityAsDensity = saturate((half4(diffAlbedo[0].a, diffAlbedo[1].a, diffAlbedo[2].a, diffAlbedo[3].a) - (1 - splatControl)) * 20.0);
        opacityAsDensity += 0.001h * splatControl;      // if all weights are zero, default to what the blend mask says
        half4 useOpacityAsDensityParam = { _DiffuseRemapScale0.w, _DiffuseRemapScale1.w, _DiffuseRemapScale2.w, _DiffuseRemapScale3.w }; // 1 is off
        splatControl = lerp(opacityAsDensity, splatControl, useOpacityAsDensityParam);
    }
#endif

    // Now that splatControl has changed, we can compute the final weight and normalize
    weight = dot(splatControl, 1.0h);

#ifdef TERRAIN_SPLAT_ADDPASS
    clip(weight <= 0.005h ? -1.0h : 1.0h);
#endif

#ifndef _TERRAIN_BASEMAP_GEN
    // Normalize weights before lighting and restore weights in final modifier functions so that the overal
    // lighting result can be correctly weighted.
    splatControl /= (weight + HALF_MIN);
#endif

    mixedDiffuse = 0.0h;
    mixedDiffuse += diffAlbedo[0] * half4(_DiffuseRemapScale0.rgb * splatControl.rrr, 1.0h);
    mixedDiffuse += diffAlbedo[1] * half4(_DiffuseRemapScale1.rgb * splatControl.ggg, 1.0h);
    mixedDiffuse += diffAlbedo[2] * half4(_DiffuseRemapScale2.rgb * splatControl.bbb, 1.0h);
    mixedDiffuse += diffAlbedo[3] * half4(_DiffuseRemapScale3.rgb * splatControl.aaa, 1.0h);

    mixedDiffuse.rgb *= TWBMacroTint(uvMainAndLM.xy);
    mixedDiffuse.rgb *= TWBGroundPaint(uvMainAndLM.xy, ddx(uvMainAndLM.xy), ddy(uvMainAndLM.xy));

    NormalMapMix(t0, t1, t2, t3, splatControl, mixedNormal);
}

#endif

#ifdef _TERRAIN_BLEND_HEIGHT
void HeightBasedSplatModify(inout half4 splatControl, in half4 masks[4])
{
    // heights are in mask blue channel, we multiply by the splat Control weights to get combined height
    half4 splatHeight = half4(masks[0].b, masks[1].b, masks[2].b, masks[3].b) * splatControl.rgba;
    half maxHeight = max(splatHeight.r, max(splatHeight.g, max(splatHeight.b, splatHeight.a)));

    // Ensure that the transition height is not zero.
    half transition = max(_HeightTransition, 1e-5);

    // This sets the highest splat to "transition", and everything else to a lower value relative to that, clamping to zero
    // Then we clamp this to zero and normalize everything
    half4 weightedHeights = splatHeight + transition - maxHeight.xxxx;
    weightedHeights = max(0, weightedHeights);

    // We need to add an epsilon here for active layers (hence the blendMask again)
    // so that at least a layer shows up if everything's too low.
    weightedHeights = (weightedHeights + 1e-6) * splatControl;

    // Normalize (and clamp to epsilon to keep from dividing by zero)
    half sumHeight = max(dot(weightedHeights, half4(1, 1, 1, 1)), 1e-6);
    splatControl = weightedHeights / sumHeight.xxxx;
}
#endif

void SplatmapFinalColor(inout half4 color, half fogCoord)
{
    color.rgb *= color.a;

    #ifndef TERRAIN_GBUFFER // Technically we don't need fogCoord, but it is still passed from the vertex shader.

    #ifdef TERRAIN_SPLAT_ADDPASS
        color.rgb = MixFogColor(color.rgb, half3(0,0,0), fogCoord);
    #else
        color.rgb = MixFog(color.rgb, fogCoord);
    #endif

    #endif
}

void SetupTerrainDebugTextureData(inout InputData inputData, float2 uv)
{
    #if defined(DEBUG_DISPLAY)
        #if defined(TERRAIN_SPLAT_ADDPASS)
            if (_DebugMipInfoMode != DEBUGMIPINFOMODE_NONE)
            {
                discard; // Layer 4 & beyond are done additively, doesn't make sense for the mipmap streaming debug views -> stop.
            }
        #endif

        switch (_DebugMipMapTerrainTextureMode)
        {
            case DEBUGMIPMAPMODETERRAINTEXTURE_CONTROL:
                SETUP_DEBUG_TEXTURE_DATA_FOR_TEX(inputData, TRANSFORM_TEX(uv, _Control), _Control);
                break;
            case DEBUGMIPMAPMODETERRAINTEXTURE_LAYER0:
                SETUP_DEBUG_TEXTURE_DATA_FOR_TEX(inputData, TRANSFORM_TEX(uv, _Splat0), _Splat0);
                break;
            case DEBUGMIPMAPMODETERRAINTEXTURE_LAYER1:
                SETUP_DEBUG_TEXTURE_DATA_FOR_TEX(inputData, TRANSFORM_TEX(uv, _Splat1), _Splat1);
                break;
            case DEBUGMIPMAPMODETERRAINTEXTURE_LAYER2:
                SETUP_DEBUG_TEXTURE_DATA_FOR_TEX(inputData, TRANSFORM_TEX(uv, _Splat2), _Splat2);
                break;
            case DEBUGMIPMAPMODETERRAINTEXTURE_LAYER3:
                SETUP_DEBUG_TEXTURE_DATA_FOR_TEX(inputData, TRANSFORM_TEX(uv, _Splat3), _Splat3);
                break;
            default:
                break;
        }

        // TERRAIN_STREAM_INFO: no streamInfo will have been set (no MeshRenderer); set status to "6" to reflect in the debug status that this is a terrain
        // also, set the per-material status to "4" to indicate warnings
        inputData.streamInfo = TERRAIN_STREAM_INFO;
    #endif
}

///////////////////////////////////////////////////////////////////////////////
//                  Vertex and Fragment functions                            //
///////////////////////////////////////////////////////////////////////////////

// Used in Standard Terrain shader
Varyings SplatmapVert(Attributes v)
{
    Varyings o = (Varyings)0;

    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    TerrainInstancing(v.positionOS, v.normalOS, v.texcoord);

    VertexPositionInputs Attributes = GetVertexPositionInputs(v.positionOS.xyz);

    o.uvMainAndLM.xy = v.texcoord;
    o.uvMainAndLM.zw = v.texcoord * unity_LightmapST.xy + unity_LightmapST.zw;

    #ifndef TERRAIN_SPLAT_BASEPASS
        o.uvSplat01.xy = TRANSFORM_TEX(v.texcoord, _Splat0);
        o.uvSplat01.zw = TRANSFORM_TEX(v.texcoord, _Splat1);
        o.uvSplat23.xy = TRANSFORM_TEX(v.texcoord, _Splat2);
        o.uvSplat23.zw = TRANSFORM_TEX(v.texcoord, _Splat3);
    #endif

#if defined(DYNAMICLIGHTMAP_ON)
    o.dynamicLightmapUV = v.texcoord * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
#endif

    #if defined(_NORMALMAP) && !defined(ENABLE_TERRAIN_PERPIXEL_NORMAL)
        half3 viewDirWS = GetWorldSpaceNormalizeViewDir(Attributes.positionWS);
        float4 vertexTangent = float4(cross(float3(0, 0, 1), v.normalOS), 1.0);
        VertexNormalInputs normalInput = GetVertexNormalInputs(v.normalOS, vertexTangent);

        o.normal = half4(normalInput.normalWS, viewDirWS.x);
        o.tangent = half4(normalInput.tangentWS, viewDirWS.y);
        o.bitangent = half4(normalInput.bitangentWS, viewDirWS.z);
    #else
        o.normal = TransformObjectToWorldNormal(v.normalOS);
        OUTPUT_SH4(Attributes.positionWS, o.normal.xyz, GetWorldSpaceNormalizeViewDir(Attributes.positionWS), o.vertexSH, o.probeOcclusion);
    #endif

    half fogFactor = 0;
    #if !defined(_FOG_FRAGMENT)
        fogFactor = ComputeFogFactor(Attributes.positionCS.z);
    #endif

    #ifdef _ADDITIONAL_LIGHTS_VERTEX
        o.fogFactorAndVertexLight.x = fogFactor;
        o.fogFactorAndVertexLight.yzw = VertexLighting(Attributes.positionWS, o.normal.xyz);
    #else
        o.fogFactor = fogFactor;
    #endif

    o.positionWS = Attributes.positionWS;
    o.clipPos = Attributes.positionCS;

    #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
        o.shadowCoord = GetShadowCoord(Attributes);
    #endif

    return o;
}

void ComputeMasks(out half4 masks[4], half4 hasMask, Varyings IN)
{
    masks[0] = 0.5h;
    masks[1] = 0.5h;
    masks[2] = 0.5h;
    masks[3] = 0.5h;

#ifdef _MASKMAP
    masks[0] = lerp(masks[0], SAMPLE_TEXTURE2D(_Mask0, sampler_Mask0, IN.uvSplat01.xy), hasMask.x);
    masks[1] = lerp(masks[1], SAMPLE_TEXTURE2D(_Mask1, sampler_Mask0, IN.uvSplat01.zw), hasMask.y);
    masks[2] = lerp(masks[2], SAMPLE_TEXTURE2D(_Mask2, sampler_Mask0, IN.uvSplat23.xy), hasMask.z);
    masks[3] = lerp(masks[3], SAMPLE_TEXTURE2D(_Mask3, sampler_Mask0, IN.uvSplat23.zw), hasMask.w);
#endif

    masks[0] *= _MaskMapRemapScale0.rgba;
    masks[0] += _MaskMapRemapOffset0.rgba;
    masks[1] *= _MaskMapRemapScale1.rgba;
    masks[1] += _MaskMapRemapOffset1.rgba;
    masks[2] *= _MaskMapRemapScale2.rgba;
    masks[2] += _MaskMapRemapOffset2.rgba;
    masks[3] *= _MaskMapRemapScale3.rgba;
    masks[3] += _MaskMapRemapOffset3.rgba;
}

// Used in Standard Terrain shader
#ifdef TERRAIN_GBUFFER
FragmentOutput SplatmapFragment(Varyings IN)
#else
void SplatmapFragment(
    Varyings IN
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out float4 outRenderingLayers : SV_Target1
#endif
    )
#endif
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
#ifdef _ALPHATEST_ON
    ClipHoles(IN.uvMainAndLM.xy);
#endif

    half3 normalTS = half3(0.0h, 0.0h, 1.0h);
    // TWB: the geometric world normal. The cliff projection and the
    // overlays' slope detection both read it.
    half3 twbGeoNormal;
    #if defined(_NORMALMAP) && !defined(ENABLE_TERRAIN_PERPIXEL_NORMAL)
        twbGeoNormal = IN.normal.xyz;
    #elif defined(ENABLE_TERRAIN_PERPIXEL_NORMAL)
        float2 twbNormalCoords = (IN.uvMainAndLM.xy / _TerrainHeightmapRecipSize.zw + 0.5f) * _TerrainHeightmapRecipSize.xy;
        twbGeoNormal = TransformObjectToWorldNormal(normalize(SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, twbNormalCoords).rgb * 2 - 1));
    #else
        twbGeoNormal = IN.normal;
    #endif

    // TWB: the curse's crystal shell comes first, because its facets bend what
    // is seen through them: the ground below is read where they send the eye.
    // The lightmap and height coordinates stay the pixel's own.
    float3 twbToSun = _MainLightPosition.xyz;
    float3 twbViewWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
    TWBCShell twbShell = TWBC_Shell(IN.positionWS, normalize(twbGeoNormal), twbToSun, _Time.y, 0.0);
    float3 twbSeenWS = IN.positionWS + float3(twbShell.bend.x, 0.0, twbShell.bend.y);
    float2 twbBend = twbShell.bend * _TWBCurseMap.xy;
    float4 twbSeenUV = float4(IN.uvMainAndLM.xy + twbBend, IN.uvMainAndLM.zw);
#ifndef TERRAIN_SPLAT_BASEPASS
    IN.uvSplat01 += float4(twbBend * _Splat0_ST.xy, twbBend * _Splat1_ST.xy);
    IN.uvSplat23 += float4(twbBend * _Splat2_ST.xy, twbBend * _Splat3_ST.xy);
#endif

#ifdef TERRAIN_SPLAT_BASEPASS
    half3 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uvMainAndLM.xy).rgb;
    half smoothness = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uvMainAndLM.xy).a;
    half metallic = SAMPLE_TEXTURE2D(_MetallicTex, sampler_MetallicTex, IN.uvMainAndLM.xy).r;
    half alpha = 1;
    half occlusion = 1;
#else

    half4 hasMask = half4(_LayerHasMask0, _LayerHasMask1, _LayerHasMask2, _LayerHasMask3);
    half4 masks[4];
    ComputeMasks(masks, hasMask, IN);

    float2 splatUV = (twbSeenUV.xy * (_Control_TexelSize.zw - 1.0f) + 0.5f) * _Control_TexelSize.xy;
    half4 splatControl = SAMPLE_TEXTURE2D(_Control, sampler_Control, splatUV);

    half alpha = dot(splatControl, 1.0h);
#ifdef _TERRAIN_BLEND_HEIGHT
    // disable Height Based blend when there are more than 4 layers (multi-pass breaks the normalization)
    if (_NumLayersCount <= 4)
        HeightBasedSplatModify(splatControl, masks);
#endif

    half weight;
    half4 mixedDiffuse;
    half4 defaultSmoothness;
    SplatmapMix(twbSeenWS, normalize(twbGeoNormal), twbSeenUV, IN.uvSplat01, IN.uvSplat23, splatControl, weight, mixedDiffuse, defaultSmoothness, normalTS);
    half3 albedo = mixedDiffuse.rgb;
    if (_TWBPaintedGroundOn > 0.5) alpha = 1.0h;     // TWB: whatever the layers' weights are

    half4 defaultMetallic = half4(_Metallic0, _Metallic1, _Metallic2, _Metallic3);
    half4 defaultOcclusion = half4(_MaskMapRemapScale0.g, _MaskMapRemapScale1.g, _MaskMapRemapScale2.g, _MaskMapRemapScale3.g) +
                            half4(_MaskMapRemapOffset0.g, _MaskMapRemapOffset1.g, _MaskMapRemapOffset2.g, _MaskMapRemapOffset3.g);

    half4 maskSmoothness = half4(masks[0].a, masks[1].a, masks[2].a, masks[3].a);
    defaultSmoothness = lerp(defaultSmoothness, maskSmoothness, hasMask);
    half smoothness = dot(splatControl, defaultSmoothness);

    half4 maskMetallic = half4(masks[0].r, masks[1].r, masks[2].r, masks[3].r);
    defaultMetallic = lerp(defaultMetallic, maskMetallic, hasMask);
    half metallic = dot(splatControl, defaultMetallic);

    half4 maskOcclusion = half4(masks[0].g, masks[1].g, masks[2].g, masks[3].g);
    defaultOcclusion = lerp(defaultOcclusion, maskOcclusion, hasMask);
    half occlusion = dot(splatControl, defaultOcclusion);
#endif

    // TWB: the weather wets the ground itself, before anything lies on it.
    albedo = TWBS_Wetted(albedo, 0.34h);

    // ── TWB: dynamic world-mask ground overlays (Alanthor slate,
    // blood). Applied after the splat mix, before lighting, so overlays are
    // lit exactly like authored ground. The geometric world normal is passed
    // for the overlays' slope tests.
    ApplyTWBGroundOverlays(twbSeenWS, twbGeoNormal, albedo, normalTS, smoothness, metallic, occlusion);

#ifndef TERRAIN_SPLAT_BASEPASS
    // ── TWB: pools and puddles. What lies under them is darker, and level.
    TWBW_Pixel = 0.5 * (length(ddx(IN.positionWS.xz)) + length(ddy(IN.positionWS.xz)));
    half twbStands = TWBG_Stands(IN.positionWS.xz, normalize(twbGeoNormal).y, twbGroundPool, twbGroundHeight, twbGroundPaved)
        * half(1.0 - saturate(twbShell.cursed));
    albedo *= 1.0h - 0.42h * twbStands;
    normalTS = lerp(normalTS, half3(0.0h, 0.0h, 1.0h), twbStands);
#endif

    InputData inputData;
    InitializeInputData(IN, normalTS, inputData);

    // ── TWB: the crystal shell over it all, then the region lines.
    float3 twbAlbedo = albedo, twbEmission;
    float twbSmoothness = smoothness, twbMetallic = metallic, twbOcclusion = occlusion;
    float3 twbFacet = TWBC_FacetNormal(twbShell, inputData.normalWS);
    TWBC_Seal(twbShell, IN.positionWS, twbFacet, twbToSun, twbViewWS, _Time.y,
        twbAlbedo, twbSmoothness, twbMetallic, twbOcclusion, twbEmission);
    inputData.normalWS = twbFacet;
    albedo = twbAlbedo;
    smoothness = twbSmoothness;
    metallic = twbMetallic;
    occlusion = twbOcclusion;
    ApplyTWBRegionEdges(IN.positionWS, albedo, smoothness);
    SetupTerrainDebugTextureData(inputData, IN.uvMainAndLM.xy);

#if defined(_DBUFFER)
    half3 specular = half3(0.0h, 0.0h, 0.0h);
    ApplyDecal(IN.clipPos,
        albedo,
        specular,
        inputData.normalWS,
        metallic,
        occlusion,
        smoothness);
#endif

    InitializeBakedGIData(IN, inputData);

#ifndef TERRAIN_SPLAT_BASEPASS
    // TWB: the sunlit ground of a painted map lights its cliffs from below, as it does the rock before them.
    // And lava lights what lies near it.
    twbEmission += (albedo * twbGroundBounce * TWBS_DAYLIGHT + twbGroundGlow) * (1.0 - twbShell.cursed);
#endif

#ifdef TERRAIN_GBUFFER

    BRDFData brdfData;
    InitializeBRDFData(albedo, metallic, /* specular */ half3(0.0h, 0.0h, 0.0h), smoothness, alpha, brdfData);

    // Baked lighting.
    half4 color;
    Light mainLight = GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask);
    MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI, inputData.shadowMask);
    color.rgb = GlobalIllumination(brdfData, inputData.bakedGI, occlusion, inputData.positionWS, inputData.normalWS, inputData.viewDirectionWS);
    color.a = alpha;
    SplatmapFinalColor(color, inputData.fogCoord);

    // Dynamic lighting: emulate SplatmapFinalColor() by scaling gbuffer material properties. This will not give the same results
    // as forward renderer because we apply blending pre-lighting instead of post-lighting.
    // Blending of smoothness and normals is also not correct but close enough?
    brdfData.albedo.rgb *= alpha;
    brdfData.diffuse.rgb *= alpha;
    brdfData.specular.rgb *= alpha;
    brdfData.reflectivity *= alpha;
    inputData.normalWS = inputData.normalWS * alpha;
    smoothness *= alpha;

    return BRDFDataToGbuffer(brdfData, inputData, smoothness, color.rgb, occlusion);

#else

    half4 color = UniversalFragmentPBR(inputData, albedo, metallic, /* specular */ half3(0.0h, 0.0h, 0.0h), smoothness, occlusion, /* emission */ twbEmission, alpha);

#ifndef TERRAIN_SPLAT_BASEPASS
    UNITY_BRANCH if (twbStands > 0.004h)
        color.rgb = TWBG_Seen(color.rgb, twbStands, IN.positionWS, twbViewWS, GetMainLight(inputData.shadowCoord, inputData.positionWS, inputData.shadowMask));
#endif

    SplatmapFinalColor(color, inputData.fogCoord);

    outColor = half4(color.rgb, 1.0h);

#ifdef _WRITE_RENDERING_LAYERS
    uint renderingLayers = GetMeshRenderingLayer();
    outRenderingLayers = float4(EncodeMeshRenderingLayer(renderingLayers), 0, 0, 0);
#endif
#endif
}

// Shadow pass

// Shadow Casting Light geometric parameters. These variables are used when applying the shadow Normal Bias and are set by UnityEngine.Rendering.Universal.ShadowUtils.SetupShadowCasterConstantBuffer in com.unity.render-pipelines.universal/Runtime/ShadowUtils.cs
// For Directional lights, _LightDirection is used when applying shadow Normal Bias.
// For Spot lights and Point lights, _LightPosition is used to compute the actual light direction because it is different at each shadow caster geometry vertex.
float3 _LightDirection;
float3 _LightPosition;

struct AttributesLean
{
    float4 position     : POSITION;
    float3 normalOS       : NORMAL;
    float2 texcoord     : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct VaryingsLean
{
    float4 clipPos      : SV_POSITION;
    float2 texcoord     : TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
};

VaryingsLean ShadowPassVertex(AttributesLean v)
{
    VaryingsLean o = (VaryingsLean)0;
    UNITY_SETUP_INSTANCE_ID(v);
    TerrainInstancing(v.position, v.normalOS, v.texcoord);

    float3 positionWS = TransformObjectToWorld(v.position.xyz);
    float3 normalWS = TransformObjectToWorldNormal(v.normalOS);

#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
#else
    float3 lightDirectionWS = _LightDirection;
#endif

    float4 clipPos = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));

#if UNITY_REVERSED_Z
    clipPos.z = min(clipPos.z, UNITY_NEAR_CLIP_VALUE);
#else
    clipPos.z = max(clipPos.z, UNITY_NEAR_CLIP_VALUE);
#endif

    o.clipPos = clipPos;

    o.texcoord = v.texcoord;

    return o;
}

half4 ShadowPassFragment(VaryingsLean IN) : SV_TARGET
{
#ifdef _ALPHATEST_ON
    ClipHoles(IN.texcoord);
#endif
    return 0;
}

// Depth pass

VaryingsLean DepthOnlyVertex(AttributesLean v)
{
    VaryingsLean o = (VaryingsLean)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    TerrainInstancing(v.position, v.normalOS);
    o.clipPos = TransformObjectToHClip(v.position.xyz);
    o.texcoord = v.texcoord;
    return o;
}

half4 DepthOnlyFragment(VaryingsLean IN) : SV_TARGET
{
#ifdef _ALPHATEST_ON
    ClipHoles(IN.texcoord);
#endif
#ifdef SCENESELECTIONPASS
    // We use depth prepass for scene selection in the editor, this code allow to output the outline correctly
    return half4(_ObjectId, _PassValue, 1.0, 1.0);
#endif
    return IN.clipPos.z;
}

#endif
