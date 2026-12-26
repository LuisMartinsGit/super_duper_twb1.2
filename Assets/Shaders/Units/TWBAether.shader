// TWBAether.shader
// The aether of the siege engines (docs/Design/Art_Direction.md § 6.10): what runs
// in their glass, their crystals, the signs in the air about them, the lenses. The
// models are Blender's (tools/blender/siege_engines); a corner's colour says which
// of the four it is (red), what number it has in its circle (green) and how bright
// it is (blue). AetherEngine tells it how much is gathered for the next shot, and
// when the engine shoots.
Shader "TWB/Units/Aether"
{
    Properties
    {
        _Neon("Its Light (linear)", Vector) = (0.02, 0.27, 1.25, 0)
        _Core("Its Light Where There Is Most (linear)", Vector) = (0.42, 1.10, 1.95, 0)
        _Deep("Its Depth (linear)", Vector) = (0.004, 0.030, 0.16, 0)
        _Bright("At Rest, Gathered, As It Shoots, Slow Pulse", Vector) = (0.75, 0.75, 2.6, 0.12)
        _Swirl("Swirls A Metre, Metres A Second, Of A Crystal's Veins, -", Vector) = (7, 0.35, 5, 0)
        // Not read here: a level-up dissolves in a shader of its own, which takes these (BuildingDissolveTransition).
        [HideInInspector] _BaseColor("Its Colour While It Dissolves", Color) = (0.02, 0.16, 0.75, 1)
        [HideInInspector] [HDR] _EmissionColor("Its Light While It Dissolves", Color) = (0.05, 0.55, 2.2, 1)
        [HideInInspector] _Charge("How Much Is Gathered, How Lately It Shot, A Number Of Its Own", Vector) = (0, 0, 0, 0)
    }

    HLSLINCLUDE
    #pragma target 3.5
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "../Skills/TWBSkillLook.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _Neon;
        float4 _Core;
        float4 _Deep;
        float4 _Bright;
        float4 _Swirl;
        float4 _Charge;
        float4 _BaseColor;
        float4 _EmissionColor;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float4 own        : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        float3 normalWS   : TEXCOORD1;
        float3 positionOS : TEXCOORD2;
        float4 own        : TEXCOORD3;      // w: fog
    };

    Varyings AetherVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        o.positionOS = v.positionOS;
        o.positionWS = TransformObjectToWorld(v.positionOS);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.own = float4(v.own.rgb, ComputeFogFactor(o.positionCS.z));
        return o;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex AetherVertex
            #pragma fragment AetherFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            void AetherFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS), n = normalize(i.normalWS);
                n = dot(n, view) < 0.0 ? -n : n;
                float now = _Time.y, facing = saturate(dot(n, view)), kind = i.own.r * 3.0, light;
                float pulse = 1.0 + _Bright.w * sin(now * 1.7 + (i.own.g + _Charge.z) * TWO_PI);
                float power = (_Bright.x + _Bright.y * _Charge.x) * pulse + _Bright.z * _Charge.y;
                Light sun = GetMainLight();
                if (kind < 0.5)                 // it runs in glass
                {
                    float3 p = i.positionOS * _Swirl.x + float3(0, 0, _Charge.z * 9.0);
                    float warp = SkillNoise3(p * 0.7 + float3(now * 0.31, -now * _Swirl.y * _Swirl.x * 0.5, now * 0.23));
                    float veins = SkillNoise3(p * 1.4 + warp * 2.6 + float3(0, -now * _Swirl.y * _Swirl.x, 0));
                    light = 0.30 + 1.45 * pow(saturate(1.0 - abs(veins - 0.5) * 4.5), 2.0) + 0.45 * (1.0 - facing) + 0.35 * warp;
                    light += 1.2 * pow(saturate(dot(reflect(-view, n), sun.direction)), 40.0) / max(power, 0.4);
                }
                else if (kind < 1.5)            // it has set to crystal
                {
                    float3 p = i.positionOS * _Swirl.z + _Charge.z * 7.0;
                    float facet = 0.5 + 0.5 * sin(dot(n, float3(3.1, 4.7, 2.3)) * 2.2), veins = SkillNoise3(p * float3(1, 0.45, 1) + SkillNoise3(p * 2.1) * 1.8);
                    light = 0.34 + 0.55 * facet * facet + 1.10 * pow(saturate(1.0 - abs(veins - 0.5) * 6.0), 2.0) + 0.55 * pow(1.0 - facing, 2.0);
                }
                else if (kind < 2.5)            // it is written in the air: a light runs from sign to sign
                    light = 1.05 + 0.65 * pow(0.5 + 0.5 * sin((i.own.g - now * (0.10 + 0.35 * _Charge.x)) * TWO_PI * 2.0), 6.0);
                else                            // it looks out of a lens
                    light = 0.55 + 1.30 * pow(facing, 3.0);
                light *= power * lerp(1.0, i.own.b * 2.0, 0.6);

                float hot = saturate((light - 0.55) * 0.75);
                float3 c = _Deep.rgb * (0.6 + SampleSH(n) + sun.color * saturate(dot(n, sun.direction))) + lerp(_Neon.rgb, _Core.rgb, hot * hot * (3.0 - 2.0 * hot)) * light;
                outColour = half4(MixFog(c, InitializeInputDataFog(float4(i.positionWS, 1.0), i.own.w)), 1.0);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex AetherShadowVertex
            #pragma fragment AetherShadowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float3 _LightPosition;

            float4 AetherShadowVertex(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 world = TransformObjectToWorld(v.positionOS), n = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 to = normalize(_LightPosition - world);
                #else
                float3 to = _LightDirection;
                #endif
                float4 p = TransformWorldToHClip(ApplyShadowBias(world, n, to));
                #if UNITY_REVERSED_Z
                p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                // What is written in the air throws no shadow.
                float kind = v.own.r * 3.0;
                return kind > 1.5 && kind < 2.5 ? float4(2, 2, 2, 1) : p;
            }

            half4 AetherShadowFragment() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex AetherVertex
            #pragma fragment AetherDepthFragment
            #pragma multi_compile_instancing
            half AetherDepthFragment(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma vertex AetherVertex
            #pragma fragment AetherDepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            void AetherDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 n = normalize(i.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n);
                outNormalWS = half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0.0);
            #else
                outNormalWS = half4(n, 0.0);
            #endif
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
