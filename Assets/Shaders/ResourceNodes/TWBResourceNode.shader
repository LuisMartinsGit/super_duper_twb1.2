// TWBResourceNode.shader
// The resource nodes: supplies, iron and veilstone, four of each for each of
// the lands the maps lie in (docs/Design/Art_Direction.md § 6.7).
//
// Everything is painted (Blender, tools/blender/resource_nodes): the shader
// lights it like the maps' own rocks (../Citadel/TWBCitadelLook.hlsl), lays the
// weather over it (TWBResourceWeather.hlsl) and lets the veilstone shine.
// Mesh: uv0 the painting, uv1.x how high snow, dust and ash pile up on a top.
Shader "TWB/ResourceNodes/Node"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap("Paint", 2D) = "white" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _GlowMap("Its Own Light (veilstone)", 2D) = "black" {}
        [HDR] _Glow("Colour Of That Light", Color) = (0, 0, 0, 0)
        _Bounce("Light From The Ground On What Stands Upright", Vector) = (0.5, 0.4, 0.3, 0)
        _Lava("Light Of The Lava", Range(0, 3)) = 1.0
        [Header(Weather)]
        [NoScaleOffset] _WeatherMap("Paint In This Weather", 2D) = "white" {}
        [NoScaleOffset] _ArrivalMap("When It Arrives (r) And The Light Left (g)", 2D) = "black" {}
        _Weather("How Far It Has Come", Range(0, 1)) = 0
        _Pile("How High It Lies On Top (m)", Range(0, 0.2)) = 0
        [HideInInspector] _Took("How Much Of It The Curse Has Eaten", Range(0, 1)) = 0
        [HideInInspector] _TookAt("From Where: x, z; Height y; How Tall w", Vector) = (0, 0, 0, 1)
    }

    HLSLINCLUDE
    #include "../Citadel/TWBCitadelLook.hlsl"
    #include "TWBResourceWeather.hlsl"

    TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
    TEXTURE2D(_GlowMap);
    TEXTURE2D(_WeatherMap);
    TEXTURE2D(_ArrivalMap);

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        half4 _Glow;
        half4 _Bounce;
        half _Lava;
        half _Weather;
        float _Pile;
        float _Took;
        float4 _TookAt;
    CBUFFER_END

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float2 uv         : TEXCOORD0;
        float2 pile       : TEXCOORD1;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 positionWS : TEXCOORD0;    // w: fog
        half3 normalWS    : TEXCOORD1;
        float2 uv         : TEXCOORD2;
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    float3 PiledUp(Attributes v)
    {
        return v.positionOS.xyz + float3(0.0, v.pile.x * _Pile * _Weather * _TWBNodeWeatherShare, 0.0);
    }

    Varyings NodeVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 p = TransformObjectToWorld(PiledUp(v));
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(p);
        o.positionWS = float4(p, ComputeFogFactor(o.positionCS.z));
        o.uv = v.uv;
        return o;
    }

    Varyings NodeShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        float3 p = TransformObjectToWorld(PiledUp(v));
        o.positionWS = float4(p, 0.0);
        o.positionCS = TWBS_ShadowClip(p, TransformObjectToWorldNormal(v.normalOS));
        return o;
    }

    // What the curse has eaten of it is gone, from the heart outward and just behind the crystal that
    // grows in its place (CursedNodeVisual.cs; the same distances as nodes.py gives that crystal).
    void Cut(Varyings i)
    {
        UNITY_BRANCH if (_Took > 0.0)
        {
            float3 p = TransformWorldToObject(i.positionWS.xyz);
            float far = min(0.55, 0.6 * (length(p.xz - _TookAt.xz) / 2.6 + 0.25 * abs(p.y - _TookAt.y) / max(_TookAt.w, 1.0)));
            if (_Took * 1.35 - far > 0.17) discard;
        }
    }
    #include "../Citadel/TWBCitadelPasses.hlsl"
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NodeVertex
            #pragma fragment NodeFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            void NodeFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Cut(i);
                half3 n = normalize(i.normalWS);
                float3 p = i.positionWS.xyz;
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half shine = 0.0h;
                UNITY_BRANCH if (_Glow.a > 0.0h) shine = SAMPLE_TEXTURE2D(_GlowMap, sampler_BaseMap, i.uv).r;

                half amount = _Weather * _TWBNodeWeatherShare;
                UNITY_BRANCH if (amount > 0.0h)
                {
                    half2 when = SAMPLE_TEXTURE2D(_ArrivalMap, sampler_BaseMap, i.uv).rg;
                    half there = Arrived(when.r, amount);
                    c = lerp(c, SAMPLE_TEXTURE2D(_WeatherMap, sampler_BaseMap, i.uv).rgb, there);
                    shine = lerp(shine, when.g, there);
                }
                c *= _Tint.rgb;

                // Beside the lava it is lit by the melt, as the map's own rocks are.
                half3 melt = TWBLavaGlow(TWBS_MapUV(p.xz), p, n, _Lava, c);
                outColour = ShadeStanding(p, i.positionCS, n, c, 0.0h, i.positionWS.w, _Bounce.rgb);
                outColour.rgb += melt + shine * _Glow.rgb;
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
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NodeShadowVertex
            #pragma fragment CitadelShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NodeVertex
            #pragma fragment CitadelDepthFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex NodeVertex
            #pragma fragment CitadelDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
