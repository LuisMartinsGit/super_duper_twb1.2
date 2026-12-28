// TWBCurseLight.shader
// The light about the curse's creatures and the dust they raise (docs/Design/
// Art_Direction.md § 6.13): glows, lines, stars, and what lies on the ground. All
// of it is one list of small sheets (CurseLights.cs), drawn in one go:
//   0  a glow, turned to the eye        3  a glow on the ground
//   1  a line from one place to another 4  a ring on the ground
//   2  a star of four rays
// _Ground 1 draws only the last two: they lie on whatever is there, hill or stair,
// and so they ask the depth of the picture where the ground is.
//
// Light covers as well as it adds: what only adds cannot be seen over snow.
Shader "TWB/Curse/Light"
{
    Properties
    {
        [Toggle] _Ground("What Lies On The Ground", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _Test("Depth Test", Float) = 4
        _Bright("How Bright", Range(0, 8)) = 1
        _Covers("How Much It Covers", Range(0, 1)) = 0.5
        _Dust("The Match's Sun And Sky On Dust", Vector) = (0.4, 3.0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+30" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Light"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            ZTest [_Test]
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma editor_sync_compilation
            #pragma vertex LightVertex
            #pragma fragment LightFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Dust;
                float _Ground;
                float _Test;
                float _Bright;
                float _Covers;
            CBUFFER_END

            struct Sheet
            {
                float4 at;          // where, how large (a line: half as wide)
                float4 to;          // a line: where to; a star: how turned; a ring: how thick. w: which of the five
                float4 colour;      // a: 0 light, more: dust that covers so much
            };
            StructuredBuffer<Sheet> _Sheets;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 q          : TEXCOORD0;
                float4 more       : TEXCOORD1;                      // how deep it lies, how soft it meets what is behind it
                nointerpolation float4 colour : TEXCOORD2;
                nointerpolation float4 at     : TEXCOORD3;
                nointerpolation float2 kind   : TEXCOORD4;
            };

            static const float2 Corner[6] = { float2(-1, -1), float2(1, -1), float2(1, 1), float2(-1, -1), float2(1, 1), float2(-1, 1) };

            Varyings LightVertex(uint id : SV_VertexID)
            {
                Varyings o = (Varyings)0;
                Sheet s = _Sheets[id / 6];
                float2 q = Corner[id % 6];
                float kind = s.to.w;
                float3 p = s.at.xyz, v;
                if (kind < 0.5) v = TransformWorldToView(p) + float3(q * s.at.w, 0.0);
                else if (kind < 1.5)
                {
                    float3 d = s.to.xyz - p, side = normalize(cross(d, GetCameraPositionWS() - p) + float3(1e-6, 0.0, 0.0));
                    v = TransformWorldToView(p + d * (q.y * 0.5 + 0.5) + side * q.x * s.at.w);
                }
                else if (kind < 2.5)
                {
                    float a = sin(s.to.x), b = cos(s.to.x);
                    v = TransformWorldToView(p) + float3(float2(q.x * b - q.y * a, q.x * a + q.y * b) * s.at.w, 0.12);
                }
                else v = TransformWorldToView(p + float3(q.x, 0.0, q.y) * s.at.w * 1.25);      // a little more than it needs: the ground may rise towards the eye
                o.positionCS = TransformWViewToHClip(v);
                o.q = q;
                o.more = float4(-v.z, s.colour.a > 0.0 ? s.at.w * 0.7 : 0.25, 0.0, 0.0);
                o.colour = s.colour;
                if (s.colour.a > 0.0)
                    o.colour.rgb *= GetMainLight().color * _Dust.x + max(SampleSH(float3(0.0, 1.0, 0.0)), 0.0) * _Dust.y;
                o.at = s.at;
                o.kind = float2(kind, s.to.x);
                return o;
            }

            float4 LightFragment(Varyings i) : SV_Target
            {
                float kind = i.kind.x, k = 0.0, depth = LoadSceneDepth(uint2(i.positionCS.xy));
                if (_Ground > 0.5)
                {
                #if !UNITY_REVERSED_Z
                    depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
                #endif
                    float3 g = ComputeWorldSpacePosition(GetNormalizedScreenSpaceUV(i.positionCS), depth, UNITY_MATRIX_I_VP) - i.at.xyz;
                    float r = length(g.xz) / i.at.w, level = saturate(1.6 - abs(g.y) / (0.35 * i.at.w + 0.6));
                    if (kind < 3.5) k = pow(saturate(1.0 - r), 2.2);
                    else
                    {
                        float e = (r - 0.84) / max(i.kind.y, 0.02);
                        k = exp(-e * e) * smoothstep(1.0, 0.94, r);
                    }
                    k *= level;
                }
                else
                {
                    float2 q = clamp(i.q, -1.0, 1.0);                                          // the edge of a thin sheet is asked for outside of it
                    float r = length(q);
                    if (kind < 0.5) k = pow(saturate(1.0 - r), 2.2);
                    else if (kind < 1.5) k = pow(saturate(1.0 - abs(q.x)), 2.0);
                    else
                    {
                        float2 a = abs(q);
                        k = (exp(-a.x * 26.0) * pow(saturate(1.0 - a.y), 2.0) + exp(-a.y * 26.0) * pow(saturate(1.0 - a.x), 2.0) + exp(-r * 13.0)) * 0.8 * saturate(6.0 - 6.0 * r);
                    }
                    k *= smoothstep(0.0, 1.0, saturate((LinearEyeDepth(depth, _ZBufferParams) - i.more.x) / max(i.more.y, 0.01)));
                }
                if (i.colour.a > 0.0)
                {
                    k = saturate(k * 1.5) * i.colour.a;
                    return float4(i.colour.rgb * k, k);
                }
                // Most of it is its colour; where there is most light it is white.
                float l = max(i.colour.r, max(i.colour.g, i.colour.b)), lies = _Ground > 0.5 ? 1.0 : 0.0;
                float3 c = lerp(i.colour.rgb, l, lies > 0.5 ? 0.12 * k : saturate(k * k * 0.8)) * k * lerp(1.0, 0.8, lies);
                return float4(c * _Bright, saturate(min(l, 1.0) * k * lerp(_Covers, 0.8, lies)));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
