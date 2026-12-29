// TWBWinterPine.shader
// Pines under heavy snow, planted as terrain trees on the snowy Broken Oath
// (docs/Design/Maps/Broken_Oath.md § The look). One atlas for the whole tree:
// hanging boughs of needles (cut out), bark, and the snow that lies on each
// bough as a modelled pad. The mesh says what a corner is: paint a = 1
// needles, 0.5 bark, 0 snow. Three levels of detail, all grown from one plan
// of boughs. Normals of the needles are bent outward, so a crown is lit like a
// volume. The wind leans the whole tree, a little; taken by the curse it stands
// still, and the crystal closes over it (CurseSkin.cs draws that shell from the
// mesh, which must not sway under it).
// Look: ../Citadel/TWBCitadelLook.hlsl.
Shader "TWB/Winter/Pine"
{
    Properties
    {
        [MainTexture] _Atlas("Atlas (RGB colour, A cut-out)", 2D) = "white" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Header(Needles times the atlas)]
        _NeedleInside("Inside The Tree", Vector) = (0.60, 0.72, 0.84, 0)
        _NeedleTips("At The Tips", Vector) = (2.35, 2.55, 2.15, 0)
        [Header(Snow times the atlas)]
        _SnowShade("Under A Pad", Vector) = (0.419, 0.488, 0.636, 0)
        _SnowLit("On Its Crest", Vector) = (0.811, 0.787, 0.756, 0)
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.45
        _Backlight("Light Through Needles", Range(0, 1)) = 0.12
        _Smoothness("Smoothness", Range(0, 1)) = 0.0
        _Bounce("Light From The Snow Below", Vector) = (0.315, 0.25, 0.136, 0)
        [Header(Wind)]
        _WindDir("Wind Direction (xz)", Vector) = (0.913, 0.408, 0, 0)
        _WindSpeed("Gust Speed (m per s)", Float) = 7.5
        _GustSize("Gust Size (m)", Float) = 17
        _Sway("Lean In A Gust (degrees)", Range(0, 8)) = 1.0
        _Flutter("Flutter (degrees)", Range(0, 4)) = 0.25
        [Header(To The Games Light)]
        _FitScale("Needles: Times", Vector) = (0.527, 0.701, 0.824, 0)
        _FitPower("Needles: Power", Vector) = (0.770, 0.895, 1.020, 0)
        _SnowFitScale("Snow: Times", Vector) = (0.793, 0.990, 1.466, 0)
        _SnowFitPower("Snow: Power", Vector) = (1.118, 1.246, 1.564, 0)
    }

    HLSLINCLUDE
    #include "../Citadel/TWBCitadelLook.hlsl"

    TEXTURE2D(_Atlas);  SAMPLER(sampler_Atlas);

    CBUFFER_START(UnityPerMaterial)
        float4 _Atlas_ST;
        half4 _Tint;
        half4 _NeedleInside;
        half4 _NeedleTips;
        half4 _SnowShade;
        half4 _SnowLit;
        half4 _Bounce;
        float4 _WindDir;
        half4 _FitScale;
        half4 _FitPower;
        half4 _SnowFitScale;
        half4 _SnowFitPower;
        half _Cutoff;
        half _Backlight;
        half _Smoothness;
        float _WindSpeed;
        float _GustSize;
        float _Sway;
        float _Flutter;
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
        float3 uv         : TEXCOORD2;    // z: fog
        half4 paint       : TEXCOORD3;
        nointerpolation half2 tree : TEXCOORD4;    // its own number, how far the curse has it
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // The whole tree tips over its root, down the gust and a little across it.
    float3 TreePosition(float3 positionOS, float3 pivot, float taken)
    {
        float3 p = TransformObjectToWorld(positionOS);
        float h = max(p.y - pivot.y, 0.0);
        float gust = TWBS_Gust(pivot.xz, TWBS_WIND_DIR(_WindDir), _Time.y, _WindSpeed, _GustSize);
        float rnd = TWBS_Hash(pivot.xz * 2.17 + 3.3);
        float beat = _Time.y * (1.9 + 1.6 * rnd) + rnd * 6.2831853;
        float flutter = _Flutter * (0.35 + 0.8 * gust);
        float down = radians(_Sway * (gust + 0.12) + flutter * sin(beat)), across = radians(flutter * 0.7 * cos(beat));
        float2 lean = TWBS_WIND_DIR(_WindDir) * down + float2(-TWBS_WIND_DIR(_WindDir).y, TWBS_WIND_DIR(_WindDir).x) * across;
        p.xz += lean * (h * (1.0 - taken));
        return p;
    }

    Varyings FoliageVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 pivot = TWBS_Pivot();
        float taken = Taken(pivot.xz);
        o.positionWS = TreePosition(v.positionOS.xyz, pivot, taken);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.uv = float3(v.uv, ComputeFogFactor(o.positionCS.z));
        o.paint = v.colour;
        o.tree = half2(TWBS_Hash(pivot.xz * 1.37 + 5.1), taken);
        return o;
    }

    Varyings FoliageShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        float3 pivot = TWBS_Pivot();
        o.uv = float3(v.uv, 0.0);
        o.paint = v.colour;
        o.positionCS = TWBS_ShadowClip(TreePosition(v.positionOS.xyz, pivot, Taken(pivot.xz)), TransformObjectToWorldNormal(v.normalOS));
        return o;
    }

    half4 Leaf(Varyings i)
    {
        half4 c = SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, i.uv.xy);
        clip((i.paint.a < 0.75h ? 1.0h : c.a) - _Cutoff);
        return c;
    }

    void Cut(Varyings i) { Leaf(i); }
    #include "../Citadel/TWBCitadelPasses.hlsl"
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
            #pragma target 3.5
            #pragma vertex FoliageVertex
            #pragma fragment FoliageFragment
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

            void FoliageFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                // At the edge of a far, tiny card MSAA reads the paint beyond the card itself, outside 0..1: colours far
                // too bright or below black, which bloom spreads.
                i.paint = saturate(i.paint);
                half4 leaf = Leaf(i);
                half rnd = i.tree.x, light = i.paint.r, tone = i.paint.b;
                bool needles = i.paint.a > 0.75h, snow = i.paint.a < 0.25h;
                // Beyond the reach of the game's shadows a wood still stands in its own shade.
                half away = GetMainLightShadowFade(i.positionWS);
                half3 c = leaf.rgb;
                if (needles)
                {
                    c *= lerp(_NeedleInside.rgb, _NeedleTips.rgb, light);        // dark inside, lit at the tips
                    c *= lerp(half3(0.82h, 0.88h, 0.94h), half3(1.16h, 1.12h, 1.04h), tone);
                    c *= lerp(half3(0.80h, 0.88h, 0.96h), half3(1.22h, 1.14h, 1.00h), rnd);
                    c = ToGameLight(c, _FitScale.rgb, _FitPower.rgb) * lerp(1.0h, lerp(0.30h, 0.80h, light), away);
                }
                else if (snow)
                {
                    c *= lerp(_SnowShade.rgb, _SnowLit.rgb, light) * lerp(half3(0.93h, 0.94h, 0.96h), half3(1.04h, 1.03h, 1.02h), tone);
                    c = ToGameLight(c, _SnowFitScale.rgb, _SnowFitPower.rgb) * lerp(1.0h, lerp(0.62h, 1.0h, light), away);
                }
                else c = ToGameLight(c * lerp(half3(0.40h, 0.38h, 0.44h), half3(1.05h, 0.98h, 0.92h), light), _FitScale.rgb, _FitPower.rgb);
                // Under the crystal it is dark and drained.
                c = lerp(c, TWBC_Inside(c) * 0.8, i.tree.y) * _Tint.rgb;
                half3 n = normalize(i.normalWS);
                outColour = TWBS_Shade(i.positionWS, i.positionCS, n, c, _Smoothness, needles ? _Backlight * (1.0h - 0.6h * i.tree.y) : 0.0h, i.uv.z);
                outColour.rgb += c * _Bounce.rgb * TWBS_DAYLIGHT * (1.0h - saturate(n.y));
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
            #pragma vertex FoliageShadowVertex
            #pragma fragment CitadelShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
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
            #pragma vertex FoliageVertex
            #pragma fragment CitadelDepthFragment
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
            #pragma vertex FoliageVertex
            #pragma fragment CitadelDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
