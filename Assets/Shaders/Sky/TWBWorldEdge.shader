// TWBWorldEdge.shader
// The cliffs a map breaks off in at its edge, and the falls its rivers leave by
// (WorldEdge.cs builds both; docs/Design/Sky_And_Weather.md § 2). Down in the sea of
// mist they are the mist itself: the same function the sky draws it with
// (TWBSky_Below), so there is no line where one ends and the other begins.
//
// TEXCOORD0  x metres along the border, y metres under the rim, z 1 = falling water,
//            w height of the rim
Shader "TWB/World Edge"
{
    Properties
    {
        _Rock("Rock", Color) = (0.4, 0.36, 0.32, 1)
        [NoScaleOffset] _Face("Rock Face (tools/sky/edge_rock.py)", 2D) = "gray" {}
        _Relief("Metres Of The Picture, How Deep Its Relief, Snow On Its Ledges", Vector) = (28, 1, 0, 0)
        _Fall("Speed Of Falling Water (m/s)", Vector) = (7, 0, 0, 0)
    }

    HLSLINCLUDE
    #include "../Savannah/TWBSavannahLit.hlsl"
    #include "TWBSky.hlsl"

    TEXTURE2D(_TWBFoam);
    TEXTURE2D(_Face);       // r: how light, g: looks to the side, b: looks up, a: stands out

    CBUFFER_START(UnityPerMaterial)
        half4 _Rock;
        float4 _Relief;
        float4 _Fall;
    CBUFFER_END

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float4 along      : TEXCOORD0;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        half3 normalWS    : TEXCOORD1;
        float4 along      : TEXCOORD2;
        half fog          : TEXCOORD3;
    };

    Varyings EdgeVertex(Attributes v)
    {
        Varyings o;
        o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.along = v.along;
        o.fog = ComputeFogFactor(o.positionCS.z);
        return o;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex EdgeVertex
            #pragma fragment EdgeFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog

            // The face of the rock at a place on the cliff. The picture is laid on twice, at two sizes and
            // one of them mirrored, in stretches that come and go: seen along a border it does not repeat.
            half4 Face(float2 q)
            {
                float2 at = q / max(_Relief.x, 1.0);
                half4 a = SAMPLE_TEXTURE2D(_Face, sampler_LinearRepeat, float2(at.x, -at.y));
                half4 b = SAMPLE_TEXTURE2D(_Face, sampler_LinearRepeat, float2(-at.x, -at.y) * 0.73 + 0.37);
                b.g = 1.0h - b.g;
                half which = TWBS_Noise(float2(q.x * 0.045, 5.0)) + (a.a - b.a) * 0.35h;
                return lerp(b, a, smoothstep(0.46h, 0.54h, which));
            }

            half4 EdgeFragment(Varyings i) : SV_Target
            {
                float3 eye = GetCameraPositionWS(), view = normalize(i.positionWS - eye);
                float under = i.along.y;
                half3 c;
                if (i.along.z > 0.5)
                {
                    // Water going over: it whitens as it falls.
                    float down = under - _Time.y * _Fall.x, side = i.along.x;
                    half a = SAMPLE_TEXTURE2D(_TWBFoam, sampler_LinearRepeat, float2(down / 13.0, side / 4.1)).b;
                    half b = SAMPLE_TEXTURE2D(_TWBFoam, sampler_LinearRepeat, float2(down * 1.35 / 9.0 + 0.3, side / 2.3 + 0.6)).b;
                    half white = saturate(max(a, b * 0.9h) * (0.75h + min(under, 8.0) * 0.06h) + saturate(under * 0.02h - 0.05h));
                    half3 albedo = lerp(half3(0.10h, 0.17h, 0.17h), half3(0.50h, 0.56h, 0.57h), white);
                    c = TWBS_Shade(i.positionWS, i.positionCS, normalize(i.normalWS + half3(0.0h, 0.5h, 0.0h)), albedo, 0.0h, 0.2h, i.fog).rgb;
                }
                else
                {
                    float2 q = i.along.xy;
                    half4 face = Face(q);
                    half2 to = (face.gb * 2.0h - 1.0h) * _Relief.y;
                    float3 out_ = normalize(i.normalWS), side = normalize(cross(float3(0.0, 1.0, 0.0), out_));
                    half3 n = normalize(out_ + side * to.x + float3(0.0, 1.0, 0.0) * to.y);
                    // Wide patches lighter and darker, and damper towards the mist.
                    half tone = 0.86h + 0.28h * TWBS_Noise(q * float2(0.07, 0.16) + 3.0);
                    half3 albedo = _Rock.rgb * (face.r * 2.1h) * tone * (0.62h + 0.38h * smoothstep(0.0h, 0.34h, face.a));
                    // The soil it carries, and roots of what grows on it.
                    half soil = 1.0h - smoothstep(0.35h, 1.25h, under + (TWBS_Noise(float2(q.x * 0.8, 21.0)) - 0.5h) * 0.9h);
                    albedo = lerp(albedo, _Rock.rgb * half3(0.42h, 0.36h, 0.30h), soil * 0.8h);
                    // Snow lies wherever the rock offers it a ledge.
                    half lies = smoothstep(0.30h, 0.52h, to.y + (TWBS_Noise(q * 0.9) - 0.5h) * 0.25h) * _Relief.z;
                    albedo = lerp(albedo, half3(0.80h, 0.86h, 0.95h), lies);
                    c = TWBS_Shade(i.positionWS, i.positionCS, n, albedo, 0.05h, 0.0h, i.fog).rgb;
                    // The mist below throws light back up at it: on the side away from the sun it is all it has.
                    c += albedo * half3(0.62h, 0.66h, 0.74h) * TWBS_DAYLIGHT * (1.0h - saturate(n.y));
                }
                float top = _TWBSkyBelow.x + 1.5;
                half drowned = smoothstep(top + min(4.0, max(i.along.w - top, 0.0) * 0.6), top - _TWBSkyBelow.y * 0.55, i.positionWS.y);
                if (drowned > 0.001h && view.y < 0.0) c = lerp(c, TWBSky_Below(eye, view), drowned);
                return half4(c, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex EdgeVertex
            #pragma fragment EdgeDepth
            half EdgeDepth(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex EdgeVertex
            #pragma fragment EdgeNormals
            half4 EdgeNormals(Varyings i) : SV_Target { return TWBS_PackNormal(normalize(i.normalWS)); }
            ENDHLSL
        }
    }

    FallBack Off
}
