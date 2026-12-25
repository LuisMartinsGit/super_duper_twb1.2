// TWBVolcanoRock.shader
// The stone of Trine Hollow v2: basalt columns (_COLUMNS: placed meshes, every
// column with a tone of its own) and lava rock (walls, boulders, spines and
// loose stones, planted as terrain trees). One painting on the faces, worn
// pale edges, cool feet, ash settled on every ledge, and the melt's light on
// the sides that look at it. No unwrapped UVs: the face is projected, for the
// columns in the world, for a rock in its own space.
//
// The curse closes over the columns here (TWBCitadelMasonry.hlsl); a terrain
// tree gets its shell from CurseSkin.cs.
// Look: TWBVolcanoLook.hlsl. Mesh paint: r = painted edge light (0.5 = plain
// face), g = height in the piece, b = tone of the stone.
Shader "TWB/Volcano/Rock"
{
    Properties
    {
        [Toggle(_COLUMNS)] _Columns("Basalt Columns (else rock)", Float) = 0
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Header(Slices of the maps painted ground and metres of a tile)]
        _Face("Face", Vector) = (14, 7.5, 0, 0)
        _Dust("What Settles On Ledges (first, second)", Vector) = (3, 8.6, 2, 11)
        [Header(Painting)]
        _Gain("Brightness", Range(0, 2)) = 0.72
        _Side("Brightness Of What Stands Upright (times)", Range(0, 1)) = 0.95
        _Foot("At Its Foot", Vector) = (0.56, 0.53, 0.58, 0)
        _Head("At Its Head", Vector) = (1.12, 1.06, 1.0, 0)
        _Edge("Edges Facing Up (times)", Vector) = (1.62, 1.50, 1.38, 0)
        _Under("Edges Facing Down", Vector) = (0.020, 0.017, 0.021, 0)
        _Ledge("Dust Lies Where It Is Flatter Than (least, most)", Vector) = (0.88, 1.10, 0, 0)
        [Header(To The Games Light)]
        _FitScale("Times", Vector) = (0.603, 0.630, 0.736, 0)
        _FitPower("Power", Vector) = (0.839, 0.849, 0.957, 0)
        _Bounce("Light From The Ground On What Stands Upright", Vector) = (0.68, 0.60, 0.48, 0)
        _Lava("Light Of The Lava", Range(0, 3)) = 1.25
        _Smoothness("Smoothness", Range(0, 1)) = 0.0
    }

    HLSLINCLUDE
    #include "TWBVolcanoLook.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float4 _Face;
        float4 _Dust;
        half4 _Foot;
        half4 _Head;
        half4 _Edge;
        half4 _Under;
        half4 _Ledge;
        half4 _FitScale;
        half4 _FitPower;
        half4 _Bounce;
        half _Gain;
        half _Side;
        half _Lava;
        half _Smoothness;
    CBUFFER_END

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        half4 colour      : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        half3 normalWS    : TEXCOORD1;
        half4 paint       : TEXCOORD2;    // rgb: mesh paint, a: fog
        #if !defined(_COLUMNS)
        float3 positionOS : TEXCOORD3;
        half3 normalOS    : TEXCOORD4;
        nointerpolation half rnd : TEXCOORD5;
        #endif
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings RockVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.paint = half4(v.colour.rgb, ComputeFogFactor(o.positionCS.z));
        #if !defined(_COLUMNS)
        float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
        o.positionOS = v.positionOS.xyz * scale;      // metres: a big piece shows more of the painting, not a bigger one
        o.normalOS = normalize(v.normalOS / max(scale, 0.001));
        o.rnd = TWBS_Hash(TWBS_Pivot().xz * 1.37 + 5.1);
        #endif
        return o;
    }

    Varyings RockShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.positionCS = TWBS_ShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS));
        return o;
    }

    void Cut(Varyings i) { }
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
            #pragma vertex RockVertex
            #pragma fragment RockFragment
            #pragma shader_feature_local _COLUMNS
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

            #if defined(_COLUMNS)
            #include "../Citadel/TWBCitadelMasonry.hlsl"
            #endif

            half3 Face(float2 slice, float3 p, half3 n)
            {
                half3 w = abs(n);
                w = w * w * w;
                w = w * w;
                w /= max(w.x + w.y + w.z, 0.0001);
                return GroundColour(slice, p.zy) * w.x + GroundColour(slice, p.xz) * w.y + GroundColour(slice, p.xy) * w.z;
            }

            void RockFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.normalWS);
                float3 p = i.positionWS;
                half tone = i.paint.b;
            #if defined(_COLUMNS)
                half rnd = tone;
                half3 c = Face(_Face.xy, p + rnd * float3(17.3, 23.7, 9.1), n);
            #else
                half rnd = i.rnd;
                half3 c = Face(_Face.xy, i.positionOS + rnd * float3(17.3, 23.7, 9.1), normalize(i.normalOS));
            #endif
                // Cool in the shade at its foot, pale at its head; no two stones quite the same.
                c *= _Gain * lerp(_Side, 1.0h, saturate(n.y * 1.4h)) * lerp(_Foot.rgb, _Head.rgb, smoothstep(0.0h, 0.95h, i.paint.g)) * lerp(0.80h, 1.20h, tone);
                c *= lerp(half3(0.93h, 0.96h, 1.08h), half3(1.09h, 1.00h, 0.92h), frac((tone + rnd) * 7.31h));
                // Edges facing up catch a brush of light, edges facing down go dark.
                half lit = smoothstep(0.52h, 0.95h, i.paint.r), dark = 1.0h - smoothstep(0.12h, 0.48h, i.paint.r);
                c = lerp(c, min(c * _Edge.rgb, 1.0h), lit * 0.64h);
                c = lerp(c, _Under.rgb, dark * 0.55h);
                c = ToGameLight(c, _FitScale.rgb, _FitPower.rgb);

                // Ash and cinders lie on whatever is level enough, along no straight line.
                half ledge = n.y + (TWBS_Fbm(p.xz * 0.55 + p.y * 0.31) - 0.5) * 0.8 - lerp(_Ledge.x, _Ledge.y, frac(rnd * 7.3h));
                half dust = smoothstep(0.0h, 0.16h, ledge) * smoothstep(0.55h, 0.80h, n.y) * 0.92h;
                UNITY_BRANCH if (dust > 0.004h)
                    c = lerp(c, lerp(GroundColour(_Dust.xy, p.xz), GroundColour(_Dust.zw, p.xz), smoothstep(0.50, 0.60, TWBS_Fbm(p.xz * 0.16))), dust);
                c *= lerp(1.0h, PaintedShade(p.xz), 0.55h);
                c *= _Tint.rgb;

                half3 glow = LavaGlow(p, n, _Lava, c);
                outColour = half4(0.0h, 0.0h, 0.0h, 1.0h);
            #if defined(_COLUMNS)
                Sealed crystal = Seal(p, n, i.paint.g, tone);
                if (crystal.amount < 0.996)
            #endif
                {
                    outColour = ShadeStanding(p, i.positionCS, n, c, _Smoothness, i.paint.a, _Bounce.rgb);
                    outColour.rgb += glow;
                }
            #if defined(_COLUMNS)
                outColour.rgb = Sealing(crystal, outColour.rgb, c, p, i.positionCS, i.paint.a);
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
            #pragma vertex RockShadowVertex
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex RockVertex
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex RockVertex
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
