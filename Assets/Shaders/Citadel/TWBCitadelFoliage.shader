// TWBCitadelFoliage.shader
// Conifers and dry shrubs of Fiendstone Pass, planted as terrain trees:
// cut-out cards from one atlas, trunks and twigs plain colour. Normals are bent
// outward in the mesh, so a crown is lit like a volume. Snow lies on the
// branches as deep as the map says where the tree stands. The wind leans the
// whole tree; taken by the curse it stands still, and the crystal closes over
// it (CurseSkin.cs draws that shell from the mesh, which must not sway under it).
// Look: TWBCitadelLook.hlsl.
Shader "TWB/Citadel/Foliage"
{
    Properties
    {
        [MainTexture] _Atlas("Leaf Atlas (RGB colour, A cut-out)", 2D) = "white" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        _LeafTint("Leaves (times the atlas)", Vector) = (1.50, 1.46, 1.28, 0)
        _Bark("Bark", Color) = (0.267, 0.221, 0.210, 1)
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.45
        _Backlight("Light Through Leaves", Range(0, 1)) = 0.12
        _Around("Light From Around, In The Shade Too", Range(0, 1)) = 0
        _Smoothness("Smoothness", Range(0, 1)) = 0.0
        _SnowShare("Snow (times the maps)", Range(0, 2)) = 1
        [Header(Wind)]
        _WindDir("Wind Direction (xz)", Vector) = (0.913, 0.408, 0, 0)
        _WindSpeed("Gust Speed (m per s)", Float) = 7.5
        _GustSize("Gust Size (m)", Float) = 17
        _Sway("Lean In A Gust (degrees)", Range(0, 8)) = 1.4
        _Flutter("Flutter (degrees)", Range(0, 4)) = 0.35
        [Header(To The Games Light)]
        _FitScale("Times", Vector) = (0.405, 0.70, 0.51, 0)
        _FitPower("Power", Vector) = (0.67, 0.848, 0.893, 0)
    }

    HLSLINCLUDE
    #include "TWBCitadelLook.hlsl"

    TEXTURE2D(_Atlas);  SAMPLER(sampler_Atlas);

    CBUFFER_START(UnityPerMaterial)
        float4 _Atlas_ST;
        half4 _Tint;
        half4 _LeafTint;
        half4 _Bark;
        float4 _WindDir;
        half4 _FitScale;
        half4 _FitPower;
        half _Cutoff;
        half _Backlight;
        half _Around;
        half _Smoothness;
        half _SnowShare;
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
        nointerpolation half3 tree : TEXCOORD4;    // its own number, snow, how far the curse has it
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
        o.tree = half3(TWBS_Hash(pivot.xz * 1.37 + 5.1), SnowOnLeaves(LandAt(pivot.xz).y) * _SnowShare, taken);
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
        clip((i.paint.a < 0.5h ? 1.0h : c.a) - _Cutoff);
        return c;
    }

    void Cut(Varyings i) { Leaf(i); }
    #include "TWBCitadelPasses.hlsl"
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
                // At the edge of a far, tiny card MSAA reads the paint beyond the card itself, outside 0..1: the root of the
                // shade below was then NaN, and bloom made a glaring ball of that one pixel.
                i.paint = saturate(i.paint);
                half4 leaf = Leaf(i);
                half rnd = i.tree.x, light = i.paint.r;
                bool bark = i.paint.a < 0.5h;
                half3 c = bark ? _Bark.rgb * lerp(half3(0.45h, 0.42h, 0.50h), half3(1.25h, 1.15h, 1.0h), light) : leaf.rgb * _LeafTint.rgb;
                if (!bark)
                {
                    c *= lerp(half3(1.06h, 1.00h, 0.94h), half3(0.94h, 1.00h, 1.06h), frac(rnd * 3.1));
                    c *= lerp(half3(0.30h, 0.36h, 0.46h), half3(1.34h, 1.36h, 1.16h), light);        // dark inside, lit at the tips
                    c *= lerp(half3(0.84h, 0.88h, 0.92h), half3(1.14h, 1.12h, 1.06h), i.paint.b);
                    c *= lerp(half3(0.68h, 0.78h, 0.88h), half3(1.34h, 1.24h, 0.98h), frac(rnd * 5.7));
                }
                c = ToGameLight(c, _FitScale.rgb, _FitPower.rgb);
                // Beyond the reach of the game's shadows a forest still stands in its own shade.
                half own = lerp(1.0h, lerp(0.24h, 0.72h, light), GetMainLightShadowFade(i.positionWS));
                if (!bark) c *= own;
                UNITY_BRANCH if (i.tree.y > 0.001h && !bark)
                {
                    half q = i.paint.g * 0.62h + TWBS_Fbm(i.positionWS.xz * 1.15 + i.positionWS.y * 0.63) * 0.75;
                    half w = smoothstep(-0.03h, 0.06h, q - (1.16h - 1.02h * i.tree.y)) * smoothstep(0.0h, 0.08h, i.tree.y);
                    c = lerp(c, lerp(half3(0.23h, 0.32h, 0.55h), half3(0.36h, 0.48h, 0.80h), light) * sqrt(own), w);
                }
                // Under the crystal it is dark and drained.
                c = lerp(c, TWBC_Inside(c) * 0.8, i.tree.z);
                outColour = TWBS_Shade(i.positionWS, i.positionCS, i.normalWS, c * _Tint.rgb, _Smoothness, bark ? 0.0h : _Backlight * (1.0h - 0.6h * i.tree.z), i.uv.z);
                UNITY_BRANCH if (_Around > 0.0h && !bark)
                    outColour.rgb += c * _Tint.rgb * (_Around * (1.0h - 0.85h * saturate(dot(normalize(i.normalWS), _MainLightPosition.xyz))));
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
