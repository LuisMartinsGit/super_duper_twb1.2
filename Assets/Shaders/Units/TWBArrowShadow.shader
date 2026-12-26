// TWBArrowShadow.shader
// The shadow of an arrow in flight: a thin soft streak on the ground, as long as the
// arrow and hardly wider (docs/Design/Art_Direction.md § 6.9). ProjectileVisualSystem
// lays one flat piece under each arrow, where the sun throws it, all of them in one
// draw call.
Shader "TWB/Units/ArrowShadow"
{
    Properties
    {
        _Dark("How Dark It Is", Float) = 0.42
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-60" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Streak"
            Tags { "LightMode" = "UniversalForward" }
            Blend Zero OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off
            Offset -2, -2

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StreakVertex
            #pragma fragment StreakFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Dark;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Streak)
            UNITY_DEFINE_INSTANCED_PROP(float4, _How)       // x: how much of it there is
            UNITY_INSTANCING_BUFFER_END(Streak)

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 at         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 at         : TEXCOORD0;
            };

            Varyings StreakVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.at = float3(v.at * 2.0 - 1.0, UNITY_ACCESS_INSTANCED_PROP(Streak, _How).x);
                return o;
            }

            half4 StreakFragment(Varyings i) : SV_Target0
            {
                float2 q = i.at.xy * i.at.xy;
                float a = (1.0 - q.x) * (1.0 - q.y * q.y) * i.at.z * _Dark;
                clip(a - 0.004);
                return half4(0, 0, 0, a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
