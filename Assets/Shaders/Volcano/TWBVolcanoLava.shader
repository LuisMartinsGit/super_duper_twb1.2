// TWBVolcanoLava.shader
// The melt of Trine Hollow v2: rivers, lakes, the channels of the aqueducts,
// the falls and the casting pools. It lights itself; what it throws on its
// surroundings is TWBLavaLight.hlsl's. Two paintings, melt and crust, slide
// downstream; how far it has cooled is in the mesh. It is kept below what the
// game reserves the brightest light for, owned borders and the curse's
// crystals.
//
// uv: tiles of the painting, v runs downstream. Mesh paint: r = how far it has
// cooled, g = its dark rim, b = its speed (x 4 m/s), a = 1 where it stands (a
// lake: it only heaves).
//
// Where the curse closes over the ground the melt crusts over under its
// crystal. In the works it opens up with them (_VEILED, TWBVolcanoLook.hlsl).
Shader "TWB/Volcano/Lava"
{
    Properties
    {
        [Toggle(_VEILED)] _Veiled("Runs In The Lava Works", Float) = 0
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Header(Slices of the maps painted ground)]
        _Melt("Melt", Float) = 12
        _Crust("Crust", Float) = 13
        [Header(Fire)]
        _Brightness("Brightness", Range(0, 3)) = 1.0
        _Cool("Further Cooled", Range(-0.5, 1)) = 0
        _Speed("Speed", Range(0, 3)) = 1.0
        _Heave("How Far A Lake Heaves (tiles)", Range(0, 0.2)) = 0.035
        _Hottest("Never Brighter Than", Vector) = (2.6, 2.0, 0.5, 0)
    }

    HLSLINCLUDE
    #include "TWBVolcanoLook.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        half4 _Hottest;
        float _Melt;
        float _Crust;
        half _Brightness;
        half _Cool;
        float _Speed;
        float _Heave;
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
        float3 positionWS : TEXCOORD0;
        half3 normalWS    : TEXCOORD1;
        half fog          : TEXCOORD4;
        float4 uv         : TEXCOORD2;    // zw: into the veil
        half4 paint       : TEXCOORD3;
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings LavaVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.fog = ComputeFogFactor(o.positionCS.z);
        o.uv = float4(v.uv, VeilUV(v.positionOS.xyz));
        o.paint = v.colour;
        return o;
    }

    void Cut(Varyings i)
    {
        #if defined(_VEILED)
        Veil(i.uv.zw, i.positionCS, 2.0h);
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
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LavaVertex
            #pragma fragment LavaFragment
            #pragma shader_feature_local _VEILED
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "../Citadel/TWBCitadelMasonry.hlsl"

            // From the approved renders to what shows the same through the game's tone mapping and grading, as far as it may shine.
            half3 Shown(half3 c)
            {
                half3 q = min(c, 1.25h);
                q *= q;
                q *= q;
                return min(pow(max(c, half3(1e-4h, 1e-4h, 1e-4h)), half3(0.886h, 0.807h, 0.942h)) * (half3(0.944h, 0.802h, 1.765h) + half3(0.286h, 1.382h, 0.0h) * q), _Hottest.rgb);
            }

            half3 Painting(float slice, float2 tiles) { return GroundColour(float2(slice, 1.0), tiles); }

            void LavaFragment(Varyings i, half front : VFACE
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                Cut(i);
                float3 p = i.positionWS;
                half3 n = normalize(i.normalWS) * (front > 0.0h ? 1.0h : -1.0h);
                half stands = i.paint.a;

                // Downstream; a lake turns over in itself.
                float t = _Time.y * _Speed, tiles = 6.6;
                float run = i.paint.b * 4.0 / tiles * t;
                float2 uv = i.uv.xy + stands * _Heave * float2(sin(i.uv.y * 9.1 + t * 0.31) + sin(i.uv.x * 5.3 - t * 0.19), cos(i.uv.x * 8.3 + t * 0.27) + cos(i.uv.y * 6.1 - t * 0.23));
                half3 a = Painting(_Melt, uv - float2(0.0, frac(run))), b = Painting(_Crust, uv - float2(0.0, frac(run)));
                half3 deep = Painting(_Melt, uv / 1.7 + 0.57 - float2(0.0, frac(run * 0.83 + stands * t * 0.006)));

                float reach = TWBC_ReachAt(p.xz);
                half cool = smoothstep(0.25h, 0.75h, i.paint.r + _Cool + (TWBS_Fbm(i.uv.xy * float2(4.2, 6.6) * 0.35 + stands * t * 0.02) - 0.5) * 0.7h);
                cool = max(cool, smoothstep(0.1, 0.8, reach));
                half3 c = lerp(lerp(a, deep, 0.30h), b, cool);
                c = lerp(c, half3(0.055h, 0.022h, 0.020h), smoothstep(0.0h, 0.9h, i.paint.g));
                half3 fire = min(c * ((c.r * c.r * 1.35h + 0.55h) * lerp(1.0h, 0.80h, stands) + 0.35h), 2.2h);
                fire = Shown(fire) * _Tint.rgb * _Brightness;
                fire *= 1.0h - 0.85h * smoothstep(0.1, 0.8, reach);

                outColour = half4(MixFog(fire, InitializeInputDataFog(float4(p, 1.0), i.fog)), 1.0h);
                if (reach > 0.01)
                {
                    Sealed crystal = Seal(p, n, 0.0, 0.37);
                    outColour.rgb = Sealing(crystal, outColour.rgb, c * 0.3h, p, i.positionCS, i.fog);
                }
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LavaVertex
            #pragma fragment CitadelDepthFragment
            #pragma shader_feature_local _VEILED
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LavaVertex
            #pragma fragment LavaDepthNormalsFragment
            #pragma shader_feature_local _VEILED
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            void LavaDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Cut(i);
                outNormalWS = TWBS_PackNormal(i.normalWS);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
