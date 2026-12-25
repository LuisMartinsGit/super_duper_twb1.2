// The runes over the Ledger's pages and its holographic screen: light only, drawn
// over what is behind them.
Shader "TWB/Ledger/Runes"
{
    Properties
    {
        [MainTexture] _BaseMap ("Runes (R line, G halo)", 2D) = "black" {}
        _NeonColor ("Neon colour", Color) = (.201, .776, .852, 1)
        _CoreColor ("Line colour", Color) = (.584, .965, .978, 1)
        _Strength ("Strength", Range(0, 6)) = 1
        _RuneFade ("Fade (0 hidden, 1 shown)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Runes"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _NeonColor;
                float4 _CoreColor;
                float _Strength, _RuneFade;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 driftOS : NORMAL;            // the direction each rune floats along, stored in the normal
                float2 uv : TEXCOORD0;
                float2 phaseSize : TEXCOORD1;       // x where in the cycle, y half height in metres
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float phase : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = v.positionOS.xyz + v.driftOS * (v.phaseSize.y * .10 * sin(_Time.y * 1.1 + v.phaseSize.x * 6.2831853));
                o.positionCS = TransformObjectToHClip(p);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.phase = v.phaseSize.x;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 r = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rg;
                float f = _RuneFade * (.86 + .14 * sin(_Time.y * 2.3 + i.phase * 21.0));
                float3 colour = (_CoreColor.rgb * r.r + _NeonColor.rgb * r.g * .30) * _Strength * f;
                return half4(colour, saturate(r.r * .95 + r.g * .20) * f);
            }
            ENDHLSL
        }
    }
}
