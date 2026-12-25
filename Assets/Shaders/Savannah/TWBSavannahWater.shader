// TWBSavannahWater.shader
// Painted water over a whole map: one texture carries the colour, the opacity
// and the foam strokes (north up, laid over the terrain); two drifting noise
// fields push the paint about so shoreline and strokes breathe. The water is
// matte like the rest of the painting: no sky or sun is mirrored in it, a few
// brushed glints drift over it instead. The WaterPlane keeps its level and
// wade rule; this is only what it wears. Under the curse it stops and seals:
// the crystal shell lies on it as on the ground (Shaders/Curse).
Shader "TWB/Savannah/Water"
{
    Properties
    {
        [MainTexture] _Paint("Painted Water (RGB colour, A opacity)", 2D) = "white" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        _MapRect("Map Rect (x, z of the south-west corner, size x, size z)", Vector) = (-192, -96, 384, 192)
        _Drift("Paint Drift (m)", Range(0, 2)) = 0.55
        _DriftSize("Drift Size (m)", Float) = 6
        _DriftSpeed("Drift Speed", Range(0, 1)) = 0.16
        _Ripple("Ripple Strength", Range(0, 1)) = 0.10
        _Glint("Brushed Glints", Range(0, 1)) = 0.09
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #define _SPECULARHIGHLIGHTS_OFF
            #define _ENVIRONMENTREFLECTIONS_OFF
            #include "TWBSavannahLit.hlsl"
            #include "../Curse/TWBCurseField.hlsl"
            #include "../Curse/TWBCurseGround.hlsl"

            TEXTURE2D(_Paint);  SAMPLER(sampler_Paint);

            CBUFFER_START(UnityPerMaterial)
                float4 _Paint_ST;
                half4 _Tint;
                float4 _MapRect;
                float _Drift;
                float _DriftSize;
                float _DriftSpeed;
                float _Ripple;
                half _Glint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fog          : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings WaterVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 WaterFragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.positionWS.xz;
                float t = _Time.y * _DriftSpeed;
                float3 toSun = _MainLightPosition.xyz;
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                TWBCShell shell = TWBC_Shell(i.positionWS, float3(0.0, 1.0, 0.0), toSun, _Time.y, 1.0);
                float flows = 1.0 - shell.cursed;
                half4 paint = SAMPLE_TEXTURE2D(_Paint, sampler_Paint, (p + shell.bend + TWBS_WaterPush(p / max(_DriftSize, 0.1), t) * (_Drift * flows) - _MapRect.xy) / max(_MapRect.zw, 1.0));

                float e = 0.35;
                float r = TWBS_Ripples(p, _Time.y);
                float2 slope = float2(r - TWBS_Ripples(p + float2(e, 0.0), _Time.y), r - TWBS_Ripples(p + float2(0.0, e), _Time.y));
                half3 n = normalize(half3(slope.x * _Ripple, e, slope.y * _Ripple));
                float3 albedo = lerp(paint.rgb * _Tint.rgb, half3(0.92, 0.97, 0.90), TWBS_WaterGlint(p, _Time.y) * _Glint * paint.a * flows);

                float smoothness = 0.0, metallic = 0.0, occlusion = 1.0;
                float3 emission;
                float3 facet = TWBC_FacetNormal(shell, n);
                TWBC_Seal(shell, i.positionWS, facet, toSun, view, _Time.y, albedo, smoothness, metallic, occlusion, emission);
                float alpha = lerp(paint.a, max(paint.a, 0.96 * smoothstep(0.0, 0.10, paint.a)), shell.cursed) * _Tint.a;

                half4 c = TWBS_Shade(i.positionWS, i.positionCS, facet, albedo, smoothness, 0.0, i.fog);
                return half4(c.rgb + emission / max(alpha, 0.05), alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
