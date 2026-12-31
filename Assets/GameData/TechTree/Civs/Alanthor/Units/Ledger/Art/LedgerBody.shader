// The Ledger hero: painted albedo with the light painted in, player colour from a
// mask, neon lines with a pulse that runs from the crystal to the shins, and a
// crystal that ignores the sun. Colours and strengths are on LedgerBody.mat:
// Light, Colour strength and Crystal are set for DayNightCycle.asset's sun and
// grading, which would turn the painted brass lemon yellow.
Shader "TWB/Ledger/Body"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [NoScaleOffset] _GlowMap ("Glow (R neon, G halo, B crystal light)", 2D) = "black" {}
        [NoScaleOffset] _MaskMap ("Mask (R player, G kind, B flow)", 2D) = "black" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _TeamColor ("Player colour", Color) = (.180, .439, .878, 1)
        _NeonColor ("Neon colour", Color) = (.201, .776, .852, 1)
        _Light ("Answer to the light", Range(0, 2)) = .62
        _Saturation ("Colour strength of the painted parts", Range(0, 1.5)) = .82
        _Neon ("Neon strength", Range(0, 6)) = 1
        _Crystal ("Crystal strength", Range(0, 6)) = 2
        _CrystalDepth ("Crystal contrast", Range(1, 3)) = 2
        _FlowSpeed ("Energy flow speed", Range(0, 2)) = .32
        _Power ("Power (0 off, 1 on)", Range(0, 1)) = 1
        _Fill ("Painted light kept in shade", Range(0, 1)) = .15
        _RimColor ("Rim light", Color) = (.25, .28, .31, 1)
        [HideInInspector] _Dissolve ("Gone (CorpseDissolver)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "LedgerCommon.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float2 heightFog : TEXCOORD3;       // x height above the feet, y fog
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.heightFog = float2(o.positionWS.y - GetObjectToWorldMatrix()._m13, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half3 Diffuse(Light l, float3 n)
            {
                return l.color * (l.distanceAttenuation * l.shadowAttenuation * saturate(dot(n, l.direction)));
            }

            // The second target tells the decals which layer this is. Without it they take the
            // body for the ground behind it, and territory borders and rings are painted on it.
            void Frag(Varyings i, out half4 target : SV_Target0
                #ifdef _WRITE_RENDERING_LAYERS
                , out float4 layers : SV_Target1
                #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float burns = LedgerDissolve(i.positionWS);
                LedgerSurface s = SampleLedger(i.uv, _Time.y);
                float3 n = normalize(i.normalWS), view = normalize(GetWorldSpaceViewDir(i.positionWS));

                InputData inputData = (InputData)0;                                 // the clustered light loop reads these two
                inputData.positionWS = i.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);

                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = float4(inputData.normalizedScreenSpaceUV, 0, 1);
                #else
                    float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                #endif
                Light sun = GetMainLight(shadowCoord);
                half3 ambient = SampleSH(n), direct = Diffuse(sun, n);

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(inputData.normalizedScreenSpaceUV);
                    ambient *= ao.indirectAmbientOcclusion; direct *= ao.directAmbientOcclusion;
                #endif

                #if defined(_ADDITIONAL_LIGHTS)
                    uint count = GetAdditionalLightsCount();
                    #if USE_FORWARD_PLUS || USE_CLUSTER_LIGHT_LOOP
                    for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++)
                        direct += Diffuse(GetAdditionalLight(k, i.positionWS, half4(1, 1, 1, 1)), n);
                    #endif
                    LIGHT_LOOP_BEGIN(count)
                        direct += Diffuse(GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1)), n);
                    LIGHT_LOOP_END
                #endif

                float edge = pow(1.0 - saturate(abs(dot(n, view))), 2.5) * smoothstep(.5, 1.5, i.heightFog.x);      // none on the feet: they must stay dark
                float3 colour = s.albedo * (ambient + direct + _Fill) * _Light + s.emission + _RimColor.rgb * edge * s.lit;
                colour = lerp(colour, float3(4.0, 1.2, .25), burns);
                target = half4(MixFog(colour, i.heightFog.y), 1);
                #ifdef _WRITE_RENDERING_LAYERS
                    layers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
                #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"      // Shadows.hlsl calls LerpWhiteTo
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "LedgerCommon.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 positionWS = TransformObjectToWorld(v.positionOS.xyz), normalWS = TransformObjectToWorldNormal(v.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 toLight = normalize(_LightPosition - positionWS);
                #else
                    float3 toLight = _LightDirection;
                #endif
                float4 p = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, toLight));
                #if UNITY_REVERSED_Z
                    p.z = min(p.z, p.w * UNITY_NEAR_CLIP_VALUE);
                #else
                    p.z = max(p.z, p.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = p;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LedgerCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half Frag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LedgerCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            void Frag(Varyings i, out half4 target : SV_Target0
                #ifdef _WRITE_RENDERING_LAYERS
                , out float4 layers : SV_Target1
                #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                target = half4(normalize(i.normalWS), 0);
                #ifdef _WRITE_RENDERING_LAYERS
                    layers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
                #endif
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
