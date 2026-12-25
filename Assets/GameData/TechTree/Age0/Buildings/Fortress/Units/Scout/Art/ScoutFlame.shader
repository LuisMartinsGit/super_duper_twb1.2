// The fire on the Scout's torch: a small mesh that wavers more the higher it gets, white-hot
// at its heart and red at its tips. v of its uv is the height, 0 at the foot, 1 at the tip.
// Drawn by a one-particle system, so its vertices arrive in world space.
Shader "TWB/Units/Scout Flame"
{
    Properties
    {
        _Strength ("Brightness", Range(0, 4)) = 1.22
        _Sway ("Sway (m at the tip)", Range(0, .4)) = .11
        _Speed ("Speed", Range(0, 3)) = 1
        [PerRendererData] _Size ("How much of it burns (ScoutVisual)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Flame"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Strength, _Sway, _Speed, _Size;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float2 heightFog : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float h = v.uv.y, a = v.uv.x * 6.2831853, t = _Time.y * _Speed, reach = _Sway * _Size * h * h;
                p.x += reach * (sin(t * 7.3 - h * 6.1) * .65 + sin(t * 12.7 - h * 9.7) * .35);
                p.z += reach * (sin(t * 8.9 - h * 5.3 + 1.7) * .65 + sin(t * 15.1 - h * 10.9) * .35);
                p.y += reach * .8 * sin(t * 10.3 + a);
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.heightFog = float2(h, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half3 Ramp(float x)
            {
                const half3 heart = half3(1.10, .985, .478), yellow = half3(1.05, .675, .073), orange = half3(1, .323, .016), red = half3(.84, .089, .010), tip = half3(.41, .020, .006);
                half3 c = lerp(heart, yellow, saturate(x / .24));
                c = lerp(c, orange, saturate((x - .24) / .22));
                c = lerp(c, red, saturate((x - .46) / .26));
                return lerp(c, tip, saturate((x - .72) / .28));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float facing = 1.0 - pow(saturate(abs(dot(normalize(i.normalWS), normalize(GetWorldSpaceViewDir(i.positionWS))))), .92);
                float x = facing * .62 + i.heightFog.x * .66;
                return half4(MixFog(Ramp(x) * _Strength, i.heightFog.y), saturate((1.16 - x) / .22));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
