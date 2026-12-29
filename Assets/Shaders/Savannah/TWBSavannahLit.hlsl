// TWBSavannahLit.hlsl
// URP side of the savannah shaders: one lighting call and the shadow, depth
// and normals helpers their passes share. The project renders Forward+, with
// a DepthNormals prepass (SSAO) that the fog of war and the decals read, so
// every opaque shader here writes all of them.

#ifndef TWB_SAVANNAH_LIT_INCLUDED
#define TWB_SAVANNAH_LIT_INCLUDED

// The clouds' shadows are asked for always, not by a keyword.
#ifndef _LIGHT_COOKIES
#define _LIGHT_COOKIES 1
#endif
#include "../Sky/TWBSunCookie.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#if defined(_DBUFFER_MRT1) || defined(_DBUFFER_MRT2) || defined(_DBUFFER_MRT3)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DBuffer.hlsl"
#endif
#include "../Sky/TWBWeather.hlsl"
#include "TWBSavannahLook.hlsl"

// Set for all shaders by TerrainLook.
TEXTURE2D(_TWBGroundPaint);
float4 _TWBMapRect;          // xy: the terrain's south-west corner, zw: its size, metres

float2 TWBS_MapUV(float2 xz)
{
    return (xz - _TWBMapRect.xy) / max(_TWBMapRect.zw, 1.0);
}

float3 TWBS_Pivot()
{
    return TransformObjectToWorld(float3(0.0, 0.0, 0.0));
}

half4 TWBS_Shade(float3 positionWS, float4 positionCS, half3 normalWS, half3 albedo,
    half smoothness, half backlight, half fogFactor)
{
    InputData input = (InputData)0;
    input.positionWS = positionWS;
    input.positionCS = positionCS;
    input.normalWS = NormalizeNormalPerPixel(normalWS);
    input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(positionWS);
    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        input.shadowCoord = TransformWorldToShadowCoord(positionWS);
    #else
        input.shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
    #endif
    input.fogCoord = InitializeInputDataFog(float4(positionWS, 1.0), fogFactor);
    input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    input.shadowMask = half4(1.0, 1.0, 1.0, 1.0);

    SurfaceData surface = (SurfaceData)0;
    surface.albedo = TWBS_Wetted(albedo, 0.26h);
    surface.smoothness = smoothness;
    surface.occlusion = 1.0;
    surface.alpha = 1.0;
    surface.normalTS = half3(0.0, 0.0, 1.0);

    #if defined(_DBUFFER)
        ApplyDecalToSurfaceData(positionCS, surface, input);
    #endif

    input.bakedGI = SampleSH(input.normalWS);
    half4 colour = UniversalFragmentPBR(input, surface);

    // Light through thin leaves: the side turned away from the sun still glows.
    Light sun = GetMainLight(input.shadowCoord, positionWS, input.shadowMask);
    half through = saturate(dot(-input.normalWS, sun.direction)) * backlight;
    colour.rgb += surface.albedo * sun.color * (sun.distanceAttenuation * sun.shadowAttenuation * through);

    colour.rgb = MixFog(colour.rgb, input.fogCoord);
    return half4(colour.rgb, 1.0);
}

// The caster's light direction, set by URP per shadow slice.
float3 _LightDirection;
float3 _LightPosition;

float4 TWBS_ShadowClip(float3 positionWS, float3 normalWS)
{
    #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
        float3 lightDirectionWS = normalize(_LightPosition - positionWS);
    #else
        float3 lightDirectionWS = _LightDirection;
    #endif
    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
    return ApplyShadowClamping(positionCS);
}

half4 TWBS_PackNormal(half3 normalWS)
{
    #if defined(_GBUFFER_NORMALS_OCT)
        float2 oct = saturate(PackNormalOctQuadEncode(normalize(normalWS)) * 0.5 + 0.5);
        return half4(PackFloat2To888(oct), 0.0);
    #else
        return half4(NormalizeNormalPerPixel(normalWS), 0.0);
    #endif
}

#endif
