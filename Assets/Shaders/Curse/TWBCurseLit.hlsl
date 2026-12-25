// TWBCurseLit.hlsl
// How crystal takes the light, for everything that is made of it: standing
// crystal, the layer on the ground, the shell over trees and buildings.
// Include after TWBSavannahLit.hlsl and TWBCurseField.hlsl.

#ifndef TWB_CURSE_LIT_INCLUDED
#define TWB_CURSE_LIT_INCLUDED

// Light goes through crystal: no side of it is ever simply in the dark. shade:
// how much of the sky's light gets here (a root in a crowd gets little).
float3 TWBC_Lit(float3 positionWS, float4 positionCS, float3 n, float3 albedo, float shade)
{
    #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
        float4 shadowCoord = TransformWorldToShadowCoord(positionWS);
    #else
        float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
    #endif
    Light sun = GetMainLight(shadowCoord, positionWS, half4(1.0, 1.0, 1.0, 1.0));
    float3 light = sun.color * sun.distanceAttenuation * lerp(0.45, 1.0, sun.shadowAttenuation) * TWBC_Through(dot(n, sun.direction));
    light += SampleSH(n) * shade;
    #if defined(_ADDITIONAL_LIGHTS)
        InputData inputData = (InputData)0;
        inputData.positionWS = positionWS;
        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
        uint pixelLightCount = GetAdditionalLightsCount();
        #if USE_FORWARD_PLUS
        for (uint di = 0; di < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); di++)
        {
            FORWARD_PLUS_SUBTRACTIVE_LIGHT_CHECK
            Light l = GetAdditionalLight(di, positionWS);
            light += l.color * l.distanceAttenuation * TWBC_Through(dot(n, l.direction));
        }
        #endif
        LIGHT_LOOP_BEGIN(pixelLightCount)
            Light l = GetAdditionalLight(lightIndex, positionWS);
            light += l.color * l.distanceAttenuation * TWBC_Through(dot(n, l.direction));
        LIGHT_LOOP_END
    #endif
    return albedo * light;
}

#endif
