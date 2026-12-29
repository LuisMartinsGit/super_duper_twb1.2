// TWBGroundMist.shader
// Mist with a body (docs/Design/Sky_And_Weather.md § 5): the eye's ray is walked through
// it at half the screen's size, asking at every step how thick it is there, and whether
// the sun gets there past trees, walls and clouds. It lies low, in hollows and over
// water, thinner over the ground elsewhere, and drifts with the wind.
//
//   March    half size: rgb what shines in it, a what still comes through
//   Smooth   takes the grain of the steps out again, within one thing's depth
//   LayOver  over the picture, after the water (its queue is 2999) and before the fog of
//            war (3000), which covers it like everything else
Shader "Hidden/TWB/GroundMist"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-1" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZTest Always
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #pragma target 4.5
        #define _LIGHT_COOKIES 1
        #include "TWBSunCookie.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "TWBSky.hlsl"
        #include "TWBLand.hlsl"

        TEXTURE2D(_TWBAirMist);
        float4 _MistSize;           // xy: the half picture's size, zw: 1 / it

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv         : TEXCOORD0;
        };

        Varyings MistVertex(uint id : SV_VertexID)
        {
            Varyings o;
            o.positionCS = GetFullScreenTriangleVertexPosition(id);
            o.uv = GetFullScreenTriangleTexCoord(id);
            return o;
        }

        float RawAt(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r; }
        float EyeAt(float2 uv) { return LinearEyeDepth(RawAt(uv), _ZBufferParams); }
        ENDHLSL

        Pass
        {
            Name "March"
            Tags { "LightMode" = "TWBMist" }

            HLSLPROGRAM
            #pragma vertex MistVertex
            #pragma fragment March
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            float4 _MistShape;      // x: where the low ground is (m), y: 1 / the metres it thins over above that, z: 1 / the metres it stands over any ground, w: how much of that
            float4 _MistBody;       // x: how thick it is (1/m), y: how torn, z: where it ends above (m), w: how far it is asked for from the eye (m)
            float4 _MistSpan;       // x: metres over what the eye sees that are asked at all, y: nothing lies lower than this (m), z: the most it hides of anything, 0..1
            float4 _MistDrift;      // xy: how far it has come (m), z: metres of its large shapes, w: of its small ones
            float4 _MistSun;        // rgb: the sun in it, w: how much more against the light
            float4 _MistSky;        // rgb: the sky in it

            float Thick(float3 p)
            {
                float land = max(TWBLand_Height(p.xz), _TWBLandSpan.z);
                float over = max(p.y - land, 0.0);
                float low = exp(-max(p.y - _MistShape.x, 0.0) * _MistShape.y) + _MistShape.w * exp(-over * _MistShape.z);
                float2 a = (p.xz - _MistDrift.xy) / _MistDrift.z, b = (p.xz - _MistDrift.xy * 1.45 + p.y * 0.9) / _MistDrift.w;
                float big = SAMPLE_TEXTURE2D_LOD(_TWBSkyNoise, sampler_LinearRepeat, a, 1.0).a, small = SAMPLE_TEXTURE2D_LOD(_TWBSkyNoise, sampler_LinearRepeat, b, 1.0).r;
                float torn = smoothstep(0.30, 0.95, big * 0.62 + small * 0.38);
                // It has no edge against the bare ground, or every blade would cut it.
                low *= lerp(1.0, torn * 1.9, _MistBody.y) * saturate((_MistBody.z - p.y) * 0.25);
                return low * _MistBody.x * saturate(1.0 - TWBLand_Outside(p.xz) * 0.05);
            }

            half4 March(Varyings i) : SV_Target
            {
                float raw = RawAt(i.uv);
                float3 eye = GetCameraPositionWS(), end = ComputeWorldSpacePosition(i.uv, raw, UNITY_MATRIX_I_VP), way = end - eye;
                float far = length(way);
                float3 d = way / max(far, 1e-3);
                float last = min(far, _MistBody.w), first = 0.0;
                if (d.y < -1e-3)
                {
                    first = max(first, (_MistBody.z - eye.y) / d.y);
                    last = min(last, (max(_MistSpan.y, _TWBLandSpan.z) - eye.y) / d.y);      // the water's face, not its bed
                    // A look goes down: what lies on the ground lies at its end.
                    first = max(first, last + _MistSpan.x / d.y);
                }
                else if (eye.y > _MistBody.z) return half4(0.0h, 0.0h, 0.0h, 1.0h);
                if (last <= first) return half4(0.0h, 0.0h, 0.0h, 1.0h);

                const int steps = 14;
                float pace = (last - first) / steps, at = first + pace * InterleavedGradientNoise(i.positionCS.xy, 0);
                float toSun = dot(d, _MainLightPosition.xyz);
                float3 sun = _MistSun.rgb * (1.0 + _MistSun.w * pow(saturate(toSun * 0.5 + 0.5), 4.0));
                float3 shines = 0.0;
                float through = 1.0;
                UNITY_LOOP
                for (int s = 0; s < steps; s++, at += pace)
                {
                    float3 p = eye + d * at;
                    float thick = Thick(p) * pace;
                    if (thick < 1e-4) continue;
                    float lit = MainLightRealtimeShadow(TransformWorldToShadowCoord(p)) * SampleMainLightCookie(p).r;
                    float stays = exp(-thick);
                    shines += through * (1.0 - stays) * (sun * lit + _MistSky.rgb);
                    through *= stays;
                }
                // The thicker it is the less any more of it adds: what stands in it is always seen.
                float hides = 1.0 - through, kept = 1.0 / (1.0 + hides * (1.0 / _MistSpan.z - 1.0));
                return half4(shines * kept, 1.0 - hides * kept);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Smooth"
            Tags { "LightMode" = "TWBMist" }

            HLSLPROGRAM
            #pragma vertex MistVertex
            #pragma fragment Smooth

            half4 Smooth(Varyings i) : SV_Target
            {
                float mine = EyeAt(i.uv), all = 0.0;
                half4 sum = 0.0h;
                UNITY_UNROLL
                for (int y = -1; y <= 1; y++)
                    UNITY_UNROLL
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 uv = i.uv + float2(x, y) * 1.35 * _MistSize.zw;
                        float w = (2.0 - abs(x)) * (2.0 - abs(y)) * saturate(1.15 - abs(EyeAt(uv) - mine) * 0.22 / max(mine * 0.05, 0.5));
                        sum += SAMPLE_TEXTURE2D_LOD(_TWBAirMist, sampler_LinearClamp, uv, 0) * w;
                        all += w;
                    }
                return sum / max(all, 1e-3);
            }
            ENDHLSL
        }

        Pass
        {
            Name "LayOver"
            Tags { "LightMode" = "UniversalForward" }
            Blend One SrcAlpha, Zero One

            HLSLPROGRAM
            #pragma vertex LayVertex
            #pragma fragment LayOver

            Varyings LayVertex(uint id : SV_VertexID)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(id);
                o.uv = 0.0;
                return o;
            }

            // Of the four texels round it, those that belong to what is seen here.
            half4 LayOver(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS), at = uv * _MistSize.xy - 0.5, first = floor(at), k = at - first;
                float mine = EyeAt(uv), all = 0.0;
                half4 sum = 0.0h;
                UNITY_UNROLL
                for (int c = 0; c < 4; c++)
                {
                    float2 corner = float2(c & 1, c >> 1), there = (first + corner + 0.5) * _MistSize.zw;
                    float w = lerp(1.0 - k.x, k.x, corner.x) * lerp(1.0 - k.y, k.y, corner.y) + 1e-3;
                    w /= 1.0 + abs(EyeAt(there) - mine) * 6.0 / max(mine * 0.02, 0.05);
                    sum += SAMPLE_TEXTURE2D_LOD(_TWBAirMist, sampler_PointClamp, there, 0) * w;
                    all += w;
                }
                return sum / all;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
