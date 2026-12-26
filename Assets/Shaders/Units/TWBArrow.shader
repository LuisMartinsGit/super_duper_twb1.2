// TWBArrow.shader
// An arrow in flight, and a crossbow's bolt (docs/Design/Art_Direction.md § 6.9).
// The mesh is Blender's (tools/blender/unit_skills/arrow.py), its colours are in its
// corners. From afar an arrow is thinner than a pixel and is not drawn at all, or
// only here and there; so it is drawn thicker the farther away it is, and longer: it
// never gets thinner than a certain share of the picture's height. Head and feathers
// grow less than the shaft does, or it would be a stick with a block at its end.
// A dark line runs round it, as wide on the screen from near as from afar: a pale
// arrow is lost on snow without it, a dark one on dark earth.
// It casts no shadow of the sun: in the shadow map it would be one texel, a blot as
// wide as a man. The streak that runs along the ground below it is ArrowShadow's.
Shader "TWB/Units/Arrow"
{
    Properties
    {
        _Thin("How Thin It May Get: Half The Shaft, As A Share Of The Picture's Height", Float) = 0.0011
        _Long("How Much Longer It Is Drawn, As Its Shaft Is Drawn So Many Times Thicker (a time, at most)", Vector) = (0.2, 0.9, 0, 0)
        _Lit("By The Sun, By The Sky, Of Its Own", Vector) = (0.75, 0.75, 0.32, 0)
        _Shaft("Half The Shaft Of The Mesh, Metres", Float) = 0.013
        _Wide("Head And Feathers Grow By The Shaft's Growth To The Power Of", Float) = 0.6
        _Ink("The Dark Line Round It, As A Share Of The Picture's Height", Float) = 0.0009
        _InkColour("Its Colour", Color) = (0.045, 0.035, 0.03, 1)
    }

    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _Long;
        float4 _Lit;
        float4 _InkColour;
        float _Thin;
        float _Shaft;
        float _Wide;
        float _Ink;
    CBUFFER_END

    struct Attributes
    {
        float3 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float4 colour     : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    // The mesh as it is to be seen from here. ink: 1 for the line round it.
    float3 Drawn(float3 p, float3 n, float ink)
    {
        float3 middle = TransformObjectToWorld(float3(0, 0, 0));
        float scale = max(0.01, length(TransformObjectToWorldDir(float3(0, 0, 1), false)));
        float high = 2.0 * LinearEyeDepth(middle, UNITY_MATRIX_V) / max(abs(UNITY_MATRIX_P._m11), 0.01) / scale;      // metres of the picture, there
        float times = max(1.0, _Thin * high / _Shaft);
        float r = length(p.xy);
        float outer = saturate((r / _Shaft - 1.0) / 3.0);
        p.xy *= pow(times, lerp(1.0, _Wide, outer));
        p.z *= 1.0 + min(_Long.y, _Long.x * (times - 1.0));
        float line_ = ink * _Ink * high;
        p.xy += (r > 1e-4 ? p.xy / max(length(p.xy), 1e-5) : 0.0) * line_;
        p.z += (n.z + (r > 1e-4 ? 0.0 : 2.0 * sign(p.z))) * line_;                                                    // its point is sharp: farther out there
        return p;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        // (No DepthNormals pass: the ink of the picture would draw its line round it too, and from afar it would be nothing but that.)
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ArrowVertex
            #pragma fragment ArrowFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 colour     : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float fog         : TEXCOORD3;
            };

            Varyings ArrowVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = TransformObjectToWorld(Drawn(v.positionOS, v.normalOS, 0.0));
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.colour = v.colour.rgb;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            void ArrowFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                Light sun = GetMainLight();
                float3 n = normalize(i.normalWS);
                float3 c = i.colour * (_Lit.x * sun.color * saturate(dot(n, sun.direction) * 0.7 + 0.3) + _Lit.y * SampleSH(n) + _Lit.z);
                outColour = half4(MixFog(c, InitializeInputDataFog(float4(i.positionWS, 1.0), i.fog)), 1.0);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }

        // The line: the inside of an arrow that is a little larger all round.
        Pass
        {
            Name "Line"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LineVertex
            #pragma fragment LineFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fog         : TEXCOORD1;
            };

            Varyings LineVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = TransformObjectToWorld(Drawn(v.positionOS, v.normalOS, 1.0));
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            void LineFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                outColour = half4(MixFog(_InkColour.rgb, InitializeInputDataFog(float4(i.positionWS, 1.0), i.fog)), 1.0);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
