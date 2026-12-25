// TWBPaintedSmoke.shader
// Smoke over a burning building and the dust it throws up, in the maps' manner:
// few tones, a lit side and a shaded one (docs/Design/Art_Direction.md § 6.8).
// PaintedSmoke.cs lays the puffs of all buildings into one mesh, far ones first.
//
// Mesh, in world space: position = the middle of the puff,
//   uv0  which corner (-0.5..0.5 twice), size, turn
//   uv1  mirrored (-1 or 1), picture, glow from below, height over the ground
//   uv2  colour, how thick (2 more: it is dust, and takes the light of the ground)
Shader "TWB/Buildings/Painted Smoke"
{
    Properties
    {
        [NoScaleOffset] _SmokePictures("Sixteen Puffs: Thickness (r), Light (g)", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Smoke"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SmokeVertex
            #pragma fragment SmokeFragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_SmokePictures);  SAMPLER(sampler_SmokePictures);

            CBUFFER_START(UnityPerMaterial)
                float4 _SmokePictures_TexelSize;
            CBUFFER_END

            struct Attributes
            {
                float3 positionWS : POSITION;
                float4 corner     : TEXCOORD0;
                float4 nature     : TEXCOORD1;
                float4 colour     : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                nointerpolation float2 which : TEXCOORD1;   // picture, glow
                float2 height     : TEXCOORD2;              // over the ground, fog
                nointerpolation half4 colour : TEXCOORD3;
                nointerpolation half3 sky : TEXCOORD4;
                nointerpolation half3 side : TEXCOORD5;
            };

            Varyings SmokeVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float c = cos(v.corner.w), s = sin(v.corner.w);
                float2 q = v.corner.xy;
                o.uv = float2((q.x * c - q.y * s) * v.nature.x, q.x * s + q.y * c) + 0.5;
                float3 p = v.positionWS + (right * q.x + up * q.y) * v.corner.z;
                o.positionCS = TransformWorldToHClip(p);
                // It is as deep as it is wide: drawn where it is, tested a little closer to the eye.
                float4 closer = TransformWorldToHClip(p + normalize(GetCameraPositionWS() - p) * v.corner.z * 0.30);
                o.positionCS.z = closer.z / max(closer.w, 1e-3) * o.positionCS.w;
                o.which = v.nature.yz;
                o.height = float2(v.nature.w + up.y * q.y * v.corner.z, ComputeFogFactor(o.positionCS.z));
                o.colour = v.colour;
                o.sky = SampleSH(half3(0.0h, 1.0h, 0.0h));
                o.side = 0.25h * (SampleSH(half3(1, 0, 0)) + SampleSH(half3(-1, 0, 0)) + SampleSH(half3(0, 0, 1)) + SampleSH(half3(0, 0, -1)));
                return o;
            }

            half4 SmokeFragment(Varyings i) : SV_Target
            {
                clip(0.5 - max(abs(i.uv.x - 0.5), abs(i.uv.y - 0.5)));
                uint k = uint(i.which.x + 0.5) & 15u;
                float2 q = clamp(float2(i.uv.x, 1.0 - i.uv.y), 0.01, 0.99);
                q = (float2(float(k & 3u), float(k >> 2)) + q) * 0.25;
                half2 t = SAMPLE_TEXTURE2D(_SmokePictures, sampler_SmokePictures, float2(q.x, 1.0 - q.y)).rg;
                half dust = step(1.5h, i.colour.a), light = t.g, lit = 0.35h + 0.45h * light + 0.55h * smoothstep(0.28h, 0.66h, light);
                half a = min(1.0h, smoothstep(0.04h, 0.62h, t.r) * (i.colour.a - 2.0h * dust) * 1.05h * smoothstep(-0.1h, 0.5h, i.height.x));
                half3 around = i.side * 0.9h + i.sky * 0.55h;
                around = lerp(around, around * 0.35h + dot(i.side, half3(0.3375h, 0.3375h, 0.3375h)), dust);
                half3 c = (i.colour.rgb * (around * 1.10h + _MainLightColor.rgb * 0.33h * lit * lit) + i.which.y * half3(1.0h, 0.32h, 0.06h) * (1.0h - light) * t.r) * a;
                c = MixFogColor(c, unity_FogColor.rgb * a, i.height.y);
                return half4(c, a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
