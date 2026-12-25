// TWBPaintedFlame.shader
// The fires of the painted buildings (docs/Design/Art_Direction.md § 6.8): soft
// cards that always turn to the eye, sixteen pictures of one flame in a loop.
//
// Mesh: every corner of a card lies on the flame's foot, so any other shader
// draws nothing of it (the placement ghost wears its own material).
//   uv0  which corner (-0.5..0.5, 0..1), width, height
//   uv1  first picture, mirrored (-1 or 1), glow, moving part it burns on + 1
Shader "TWB/Buildings/Painted Flame"
{
    Properties
    {
        [MainColor] _BaseColor("Tint (see-through: a plan, no fire)", Color) = (1, 1, 1, 1)
        [NoScaleOffset] _FirePictures("Sixteen Pictures", 2D) = "black" {}
        [NoScaleOffset] _Pieces("The Building's Table", 2D) = "black" {}
        _Clock("Added To The Clock", Float) = 0
        [HideInInspector] _WaveOn("Wave", Float) = 0
        [HideInInspector] _DissolveAmount("Dissolve Amount", Float) = 0
        [HideInInspector] _Inverted("Inverted", Float) = 0
        [HideInInspector] _WaveOriginY("Wave Origin Y", Float) = 0
        [HideInInspector] _WaveSpan("Wave Span", Float) = 5
        [HideInInspector] _NoiseScale("Noise Scale", Float) = 4.5
        [HideInInspector] _NoiseStrength("Noise Strength", Float) = 0.3
        [HideInInspector] _AmountPad("Amount Pad", Float) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Flame"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex FlameVertex
            #pragma fragment FlameFragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_FirePictures);   SAMPLER(sampler_FirePictures);
            TEXTURE2D(_Pieces);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Clock;
                float _WaveOn;
                float _DissolveAmount;
                float _Inverted;
                float _WaveOriginY;
                float _WaveSpan;
                float _NoiseScale;
                float _NoiseStrength;
                float _AmountPad;
            CBUFFER_END

            #define PB_TIME (_Time.y + _Clock)
            #include "TWBPaintedMachines.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 corner     : TEXCOORD0;
                float4 nature     : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 now        : TEXCOORD1;      // which picture, glow, fog
                float3 positionWS : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings FlameVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p = PB_ToOwn(v.positionOS.xyz);
                float4 q = float4(1.0, 0.0, 0.0, 0.0);
                uint part = uint(v.nature.w + 0.5);
                if (part > 0u) PB_Crank(part - 1u, PB_TIME, p, q, float3(0.0, 0.0, 0.0), 1.0);
                float size = length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21));
                float3 right = UNITY_MATRIX_V[0].xyz, up = normalize(UNITY_MATRIX_V[1].xyz * 0.45 + float3(0.0, 0.55, 0.0));
                o.positionWS = TransformObjectToWorld(PB_FromOwn(p)) + (right * v.corner.x * v.corner.z + up * v.corner.y * v.corner.w) * size;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = float2(0.5 + v.corner.x * v.nature.y, v.corner.y);
                o.now = float3(v.nature.x + PB_TIME * 14.0, v.nature.z, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half3 Picture(uint i, float2 uv)
            {
                float2 q = clamp(float2(uv.x, 1.0 - uv.y), 0.012, 0.988);
                q = (float2(float(i & 3u), float(i >> 2)) + q) * 0.25;
                return SAMPLE_TEXTURE2D(_FirePictures, sampler_FirePictures, float2(q.x, 1.0 - q.y)).rgb;
            }

            half4 FlameFragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                clip(_BaseColor.a - 0.999);
                PB_WaveCut(i.positionWS);
                float k = fmod(i.now.x, 16.0);
                uint first = uint(k);
                half3 c = lerp(Picture(first, i.uv), Picture((first + 1u) & 15u, i.uv), frac(k));
                half a = min(1.0h, Max3(c.r, c.g, c.b) * 1.25h) * 0.72h;
                c *= i.now.y;
                // The fog comes whole in MixFog; a card keeps only as much of it as there is of the flame.
                c = MixFogColor(c, unity_FogColor.rgb * a, i.now.z);
                return half4(c, a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
