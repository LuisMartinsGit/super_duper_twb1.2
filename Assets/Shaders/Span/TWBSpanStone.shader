// TWBSpanStone.shader
// The carved stone of Stillspan (docs/Design/Maps/Stillspan.md § The look): its
// bridges, the walls of its round islands, and the ways, great rounds and
// aether lines that lie flush in the ground. Plain pale stone cut with
// patterns; it stood the test of time and is merely unused, so there is moss
// in the cuts and not one chip out of an edge.
//
// Six hand-painted pictures in one texture array; the mesh says which (paint
// g). uv: into the picture; the square ones stand twice, one over the other.
// Mesh paint: r = painted edge light (0.5 = plain face, above that a worn edge,
// below it a cut), g = picture / 8 + 1 / 16, b = tone of the part, a = how much
// of it is there: what lies in the ground breaks along its own pattern where
// the grass has come in.
//
//   _WAYS   lies on the ground: cut out by paint a, and the curse's crystal
//           closes over it (TWBCitadelMasonry.hlsl). Decks are never cursed.
//   _VEIL   a high bridge over ground units fight on: opens up over them
//           (TWBSpanLook.hlsl); its shadow stays whole
Shader "TWB/Span/Stone"
{
    Properties
    {
        [NoScaleOffset] _Stone("Carved Stone (RGB colour, A height)", 2DArray) = "" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Toggle(_WAYS)] _Ways("Lies In The Ground", Float) = 0
        [Toggle(_VEIL)] _Opens("Opens Over Units", Float) = 0
        [Header(Stone)]
        _Gain("Colour (times the picture)", Vector) = (1.10, 1.075, 1.03, 0)
        _Edge("Worn Edges (times)", Vector) = (1.62, 1.58, 1.50, 0.62)
        _Cuts("In The Cuts", Vector) = (0.055, 0.058, 0.066, 0.58)
        _Damp("Damp Over The Mist (times)", Vector) = (0.46, 0.60, 0.52, 0.55)
        [Header(To The Games Light)]
        _FitScale("Times", Vector) = (0.922, 0.991, 1.178, 0)
        _FitPower("Power", Vector) = (1.061, 1.075, 1.161, 0)
        _Bounce("Light From Around On What Stands Upright", Vector) = (0.44, 0.45, 0.42, 0)
        _Smoothness("Smoothness", Range(0, 1)) = 0.0
        [HideInInspector] _RowsFlipped("", Float) = 0
    }

    HLSLINCLUDE
    #include "TWBSpanLook.hlsl"
    #if defined(_WAYS)
    #include "../Curse/TWBCurseLit.hlsl"
    #endif

    TEXTURE2D_ARRAY(_Stone);  SAMPLER(sampler_Stone);

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        half4 _Gain;
        half4 _Edge;
        half4 _Cuts;
        half4 _Damp;
        half4 _FitScale;
        half4 _FitPower;
        half4 _Bounce;
        half _Smoothness;
        float _RowsFlipped;               // the importer cut the sheet of 3 x 2 from the bottom up
    CBUFFER_END

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float2 uv         : TEXCOORD0;
        half4 colour      : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 positionWS : TEXCOORD0;    // w: fog
        half3 normalWS    : TEXCOORD1;
        float3 uv         : TEXCOORD2;    // z: which picture
        half3 paint       : TEXCOORD3;    // edge light, tone, how much is there
        #if defined(_VEIL)
        float2 veil       : TEXCOORD4;
        #endif
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings StoneVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 p = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(p);
        o.positionWS = float4(p, ComputeFogFactor(o.positionCS.z));
        float picture = floor(v.colour.g * 8.0);
        o.uv = float3(v.uv, _RowsFlipped > 0.5 ? (picture < 2.5 ? picture + 3.0 : picture - 3.0) : picture);
        o.paint = v.colour.rba;
        #if defined(_VEIL)
        o.veil = VeilUV(v.positionOS.xyz);
        #endif
        return o;
    }

    Varyings StoneShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.positionCS = TWBS_ShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS));
        return o;
    }

    void Cut(Varyings i)
    {
        #if defined(_WAYS)
        UNITY_BRANCH if (i.paint.z < 0.995h)
        {
            half height = SAMPLE_TEXTURE2D_ARRAY(_Stone, sampler_Stone, i.uv.xy, i.uv.z).a;
            clip(i.paint.z * 2.0h - 1.0h + (height * 0.6h + TWBS_Fbm(i.positionWS.xz * 0.55) * 0.9h - 0.72h) * 1.5h);
        }
        #endif
        #if defined(_VEIL)
        Veil(i.veil, i.positionCS, i.positionWS.y - 9.5h);
        #endif
    }
    #include "../Citadel/TWBCitadelPasses.hlsl"
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StoneVertex
            #pragma fragment StoneFragment
            #pragma shader_feature_local _WAYS
            #pragma shader_feature_local _VEIL
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #if defined(_WAYS)
            #include "../Citadel/TWBCitadelMasonry.hlsl"
            #endif

            void StoneFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Cut(i);
                float3 p = i.positionWS.xyz;
                half3 n = normalize(i.normalWS);
                half3 c = SAMPLE_TEXTURE2D_ARRAY(_Stone, sampler_Stone, i.uv.xy, i.uv.z).rgb * _Gain.rgb;
                // No two parts quite the same, and broad drifts of light and shade over all of them.
                c *= lerp(half3(0.80h, 0.82h, 0.86h), half3(1.18h, 1.16h, 1.10h), i.paint.y);
                c *= lerp(half3(0.86h, 0.89h, 0.92h), half3(1.10h, 1.07h, 1.02h), smoothstep(0.34, 0.66, TWBS_Fbm(p.xz * 0.11 + p.y * 0.07)));
                // Edges facing up are worn pale, what lies under a moulding is dark.
                half lit = smoothstep(0.52h, 0.95h, i.paint.x), dark = 1.0h - smoothstep(0.12h, 0.48h, i.paint.x);
                c = lerp(c, min(c * _Edge.rgb, 1.0h), lit * _Edge.w);
                c = lerp(c, _Cuts.rgb, dark * _Cuts.w);
                // Damp climbs from the mist.
                half damp = (1.0h - smoothstep(0.10h, 0.42h, (p.y - _TWBMist.x) / 24.0h)) * smoothstep(0.36h, 0.60h, TWBS_Fbm(p.xz * 0.55 + p.y * 0.41)) * _TWBMist.z;
                #if !defined(_WAYS)
                c = lerp(c, c * _Damp.rgb, damp * _Damp.w);
                #endif
                c = ToGameLight(c, _FitScale.rgb, _FitPower.rgb) * _Tint.rgb;

                outColour = half4(0.0h, 0.0h, 0.0h, 1.0h);
            #if defined(_WAYS)
                Sealed crystal = Seal(p, n, 0.5, 0.37);
                if (crystal.amount < 0.996)
            #endif
                    outColour = ShadeStanding(p, i.positionCS, n, c, _Smoothness, i.positionWS.w, _Bounce.rgb);
            #if defined(_WAYS)
                outColour.rgb = Sealing(crystal, outColour.rgb, c, p, i.positionCS, i.positionWS.w);
            #else
                outColour.rgb = TWBMist_Sink(outColour.rgb, p);
            #endif
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StoneShadowVertex
            #pragma fragment WholeShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half4 WholeShadow(Varyings i) : SV_Target { return 0; }      // whole, whatever is seen through
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StoneVertex
            #pragma fragment CitadelDepthFragment
            #pragma shader_feature_local _WAYS
            #pragma shader_feature_local _VEIL
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex StoneVertex
            #pragma fragment CitadelDepthNormalsFragment
            #pragma shader_feature_local _WAYS
            #pragma shader_feature_local _VEIL
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
