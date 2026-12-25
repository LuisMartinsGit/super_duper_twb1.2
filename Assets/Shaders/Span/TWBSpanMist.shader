// TWBSpanMist.shader
// The sea of mist between the islands of Stillspan, on the map's water plane,
// and the thin veils drifting over it (docs/Design/Maps/Stillspan.md § The
// look). What it looks like is TWBSpanMist.hlsl's, where everything that stands
// in it fades to the same picture.
//
//   the sea   solid, unlit; the map's WaterPlane wears it
//   _VEIL     a sheet of its own over the sea, seen only where the billows
//             stand high, and thicker along the walls, where mist gathers.
//             Drawn before the fog of war (queue 3000), which covers it like
//             everything else.
Shader "TWB/Span/Mist"
{
    Properties
    {
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Toggle(_VEIL)] _Sheet("A Veil Over It", Float) = 0
        _Thick("Veil: Seen From, Whole At (height of the billows)", Vector) = (0.40, 0.84, 0, 0)
        _Opacity("Veil: Opacity", Range(0, 1)) = 0.7
        _Walls("Veil: Thicker Along Walls", Range(0, 1)) = 0.42
        [NoScaleOffset] _Near("How Near A Wall Is (over the whole map)", 2D) = "black" {}
        _Shift("Veil: Moved Against The Sea (m)", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Src("", Float) = 1
        [HideInInspector] _Dst("", Float) = 0
        [HideInInspector] _Write("", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        LOD 100

        HLSLINCLUDE
        #include "TWBSpanLook.hlsl"

        TEXTURE2D(_Near);
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            half4 _Thick;
            float4 _Shift;
            half _Opacity;
            half _Walls;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float4 positionWS : TEXCOORD0;    // w: fog
            half3 normalWS    : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings MistVertex(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_TRANSFER_INSTANCE_ID(v, o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(p);
            o.positionWS = float4(p, ComputeFogFactor(o.positionCS.z));
            o.normalWS = half3(0.0h, 1.0h, 0.0h);
            return o;
        }

        void Cut(Varyings i) { }
        #include "../Citadel/TWBCitadelPasses.hlsl"
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite [_Write]
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex MistVertex
            #pragma fragment MistFragment
            #pragma shader_feature_local _VEIL
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            void MistFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS.xyz;
                float2 wide = fwidth(p.xz);
                half4 c = TWBMist_At(p.xz + _Shift.xy, max(max(wide.x, wide.y), 0.01) * 0.7);
                c.rgb *= _Tint.rgb;
            #if defined(_VEIL)
                half wall = SAMPLE_TEXTURE2D_LOD(_Near, sampler_LinearClamp, TWBS_MapUV(p.xz), 0).r;
                half steep = abs(GetWorldSpaceNormalizeViewDir(p).y);      // seen along its face it would be a line
                c.a = smoothstep(_Thick.x, _Thick.y, c.a + wall * _Walls) * _Opacity * smoothstep(0.18h, 0.62h, steep);
            #else
                c.a = 1.0h;
            #endif
                outColour = half4(MixFog(c.rgb, InitializeInputDataFog(float4(p, 1.0), i.positionWS.w)), c.a);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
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
            #pragma vertex MistVertex
            #pragma fragment CitadelDepthFragment
            #pragma multi_compile_instancing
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
            #pragma vertex MistVertex
            #pragma fragment CitadelDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            ENDHLSL
        }
    }

    FallBack Off
}
