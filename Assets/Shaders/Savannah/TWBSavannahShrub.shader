// TWBSavannahShrub.shader
// Thick savannah shrubs: cut-out leaf cards on short woody stems, one atlas
// (olive, sage, dry leaves, bark). Normals are bent outward in the mesh, so a
// clump is lit like a volume; the wind only stirs it. Taken by the curse it
// stands still and dark, and crystal breaks out of it (Shaders/Curse,
// CurseGrowth.cs).
// Look: TWBSavannahLook.hlsl. Lighting: TWBSavannahLit.hlsl.
Shader "TWB/Savannah/Shrub"
{
    Properties
    {
        [MainTexture] _Atlas("Leaf Atlas (RGB colour, A cut-out)", 2D) = "white" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.45
        _Backlight("Light Through Leaves", Range(0, 1)) = 0.30
        _Smoothness("Smoothness", Range(0, 1)) = 0.10
        [Header(Wind)]
        _WindDir("Wind Direction (xz)", Vector) = (0.913, 0.408, 0, 0)
        _WindSpeed("Gust Speed (m per s)", Float) = 7.5
        _GustSize("Gust Size (m)", Float) = 17
        _Sway("Sway (m at the top)", Range(0, 0.3)) = 0.07
    }

    HLSLINCLUDE
    #include "TWBSavannahLit.hlsl"
    #include "../Curse/TWBCurseField.hlsl"

    TEXTURE2D(_Atlas);  SAMPLER(sampler_Atlas);

    CBUFFER_START(UnityPerMaterial)
        float4 _Atlas_ST;
        half4 _Tint;
        float4 _WindDir;
        half _Cutoff;
        half _Backlight;
        half _Smoothness;
        float _WindSpeed;
        float _GustSize;
        float _Sway;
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
        float2 uv         : TEXCOORD2;
        half4 paint       : TEXCOORD3;    // rgb: mesh paint, a: fog
        nointerpolation float2 rnd : TEXCOORD4;    // its own number, how far the curse has it
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // How far the curse has this shrub (0..1).
    float Taken() { return smoothstep(0.12, 0.40, TWBC_ReachAt(TWBS_Pivot().xz)); }

    float3 ShrubPosition(float3 positionOS)
    {
        float3 p = TransformObjectToWorld(positionOS);
        float3 pivot = TWBS_Pivot();
        float up = saturate((p.y - pivot.y) / 1.6);
        float gust = TWBS_Gust(pivot.xz, TWBS_WIND_DIR(_WindDir), _Time.y, _WindSpeed, _GustSize);
        float phase = dot(p.xz, float2(2.3, 1.9)) + TWBS_Hash(pivot.xz) * 6.28;
        float sway = _Sway * up * up * (0.35 + gust + 0.45 * sin(_Time.y * 3.1 + phase) * (0.4 + gust));
        p.xz += TWBS_WIND_DIR(_WindDir) * (sway * (1.0 - Taken()));
        return p;
    }

    Varyings ShrubVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionWS = ShrubPosition(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.uv = v.uv;
        o.paint = half4(v.colour.rgb, ComputeFogFactor(o.positionCS.z));
        o.rnd = float2(TWBS_Hash(TWBS_Pivot().xz * 1.37 + 5.1), Taken());
        return o;
    }

    Varyings ShrubShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.uv = v.uv;
        o.positionCS = TWBS_ShadowClip(ShrubPosition(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS));
        return o;
    }

    half4 Leaf(float2 uv)
    {
        half4 c = SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, uv);
        clip(c.a - _Cutoff);
        return c;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShrubVertex
            #pragma fragment ShrubFragment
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

            void ShrubFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 leaf = Leaf(i.uv);
                half3 albedo = TWBS_LeafColour(leaf.rgb, i.paint.rgb, i.rnd.x) * _Tint.rgb;
                float3 sealedLeaf = lerp(TWBC_Inside(albedo) * 0.8, _TWBCurseBody.rgb, smoothstep(0.72, 1.0, i.paint.r) * 0.45);
                albedo = lerp(albedo, sealedLeaf, i.rnd.y);
                outColour = TWBS_Shade(i.positionWS, i.positionCS, i.normalWS, albedo, _Smoothness, _Backlight * (1.0 - 0.6 * i.rnd.y), i.paint.a);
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
            #pragma target 3.0
            #pragma vertex ShrubShadowVertex
            #pragma fragment ShrubShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half4 ShrubShadowFragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Leaf(i.uv);
                return 0;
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
            #pragma target 3.0
            #pragma vertex ShrubVertex
            #pragma fragment ShrubDepthFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half ShrubDepthFragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Leaf(i.uv);
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShrubVertex
            #pragma fragment ShrubDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            void ShrubDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Leaf(i.uv);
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
