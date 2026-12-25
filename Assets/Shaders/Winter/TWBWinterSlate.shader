// TWBWinterSlate.shader
// The cliffs of the snowy Broken Oath (docs/Design/Maps/Broken_Oath.md § The
// look): split slate, the deep snow on its ledges, and ice. The mesh says what
// a corner is: paint a = 1 stone, 0.5 ice, 0 snow. Two kinds of piece:
//
//   rock     walls, steps, crags and boulders, planted as terrain trees; the
//            stone is painted in the piece's own space, the curse's shell
//            comes from CurseSkin.cs
//   _BRINKS  what stands along the edges of the cliffs as placed meshes: the
//            snow hanging over them, icicles, frozen falls; the curse's crystal
//            closes over these here (TWBCitadelMasonry.hlsl)
//
// No unwrapped UVs: every face is projected. The snow is the map's own painted
// ground (PaintedGround), so it runs on over ledge and brink.
// Look: ../Citadel/TWBCitadelLook.hlsl. Mesh paint: r = painted light (stone:
// 0.5 = plain face, above that an edge that looks up), g = height in the
// piece, b = tone of the block.
Shader "TWB/Winter/Slate"
{
    Properties
    {
        [Toggle(_BRINKS)] _Brinks("Snow And Ice On The Brinks (else rock)", Float) = 0
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Header(Slices of the maps painted ground and metres of a tile)]
        _Face("Slate", Vector) = (12, 7, 0, 0)
        _Lying("Lying Snow", Vector) = (13, 7.5, 0, 0)
        _Rime("Snow Blown Against The Stone", Vector) = (0, 6, 0, 0)
        [Header(Slate)]
        _Foot("At Its Foot", Vector) = (0.42, 0.48, 0.63, 0)
        _Head("At Its Head", Vector) = (1.02, 1.08, 1.20, 0)
        _Edge("Edges Facing Up (times)", Vector) = (2.35, 2.28, 2.15, 0)
        _Under("Edges Facing Down", Vector) = (0.022, 0.025, 0.038, 0)
        _Frost("Frost In Streaks", Vector) = (0.36, 0.40, 0.48, 0.42)
        [Header(Snow)]
        _SnowShade("Under The Lip", Vector) = (0.47, 0.53, 0.68, 0)
        _SnowLit("On Top", Vector) = (0.79, 0.775, 0.755, 0)
        [Header(Ice)]
        _IceDeep("Deep", Vector) = (0.060, 0.110, 0.165, 0)
        _IceClear("Clear", Vector) = (0.47, 0.57, 0.655, 0)
        _IceStreak("Streaks", Vector) = (0.74, 0.78, 0.80, 0.55)
        [Header(To The Games Light)]
        _FitScale("Slate: Times", Vector) = (0.638, 0.730, 0.985, 0)
        _FitPower("Slate: Power", Vector) = (0.863, 0.916, 1.118, 0)
        _SnowFitScale("Snow: Times", Vector) = (0.793, 0.990, 1.466, 0)
        _SnowFitPower("Snow: Power", Vector) = (1.118, 1.246, 1.564, 0)
        _IceFitScale("Ice: Times", Vector) = (0.730, 0.928, 1.253, 0)
        _IceFitPower("Ice: Power", Vector) = (0.914, 1.049, 1.304, 0)
        _Bounce("Light From The Snow On What Stands Upright", Vector) = (0.50, 0.42, 0.30, 0)
        _Smoothness("Smoothness", Range(0, 1)) = 0.0
    }

    HLSLINCLUDE
    #include "../Citadel/TWBCitadelLook.hlsl"
    #if defined(_BRINKS)
    #include "../Curse/TWBCurseLit.hlsl"
    #endif

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float4 _Face;
        float4 _Lying;
        float4 _Rime;
        half4 _Foot;
        half4 _Head;
        half4 _Edge;
        half4 _Under;
        half4 _Frost;
        half4 _SnowShade;
        half4 _SnowLit;
        half4 _IceDeep;
        half4 _IceClear;
        half4 _IceStreak;
        half4 _FitScale;
        half4 _FitPower;
        half4 _SnowFitScale;
        half4 _SnowFitPower;
        half4 _IceFitScale;
        half4 _IceFitPower;
        half4 _Bounce;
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
        float4 positionWS : TEXCOORD0;    // w: fog
        half3 normalWS    : TEXCOORD1;
        half4 paint       : TEXCOORD2;
        #if !defined(_BRINKS)
        float3 positionOS : TEXCOORD3;
        half3 normalOS    : TEXCOORD4;
        nointerpolation half rnd : TEXCOORD5;
        #endif
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings SlateVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 p = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(p);
        o.positionWS = float4(p, ComputeFogFactor(o.positionCS.z));
        o.paint = v.colour;
        #if !defined(_BRINKS)
        float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
        o.positionOS = v.positionOS.xyz * scale;      // metres: a big piece shows more of the painting, not a bigger one
        o.normalOS = normalize(v.normalOS / max(scale, 0.001));
        o.rnd = TWBS_Hash(TWBS_Pivot().xz * 1.37 + 5.1);
        #endif
        return o;
    }

    Varyings SlateShadowVertex(Attributes v)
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
            #pragma vertex SlateVertex
            #pragma fragment SlateFragment
            #pragma shader_feature_local _BRINKS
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

            #if defined(_BRINKS)
            #include "../Citadel/TWBCitadelMasonry.hlsl"
            #endif

            half3 Face(float2 slice, float3 p, half3 n)
            {
                half3 w = abs(n);
                w = w * w * w;
                w = w * w;
                w /= max(w.x + w.y + w.z, 0.0001);
                half3 c = 0.0h;
                UNITY_BRANCH if (w.x > 0.02h) c += GroundColour(slice, p.zy) * w.x;
                UNITY_BRANCH if (w.y > 0.02h) c += GroundColour(slice, p.xz) * w.y;
                UNITY_BRANCH if (w.z > 0.02h) c += GroundColour(slice, p.xy) * w.z;
                return c;
            }

            #if !defined(_BRINKS)
            half3 Stone(Varyings i, float3 p, half3 n)
            {
                half rnd = i.rnd, tone = i.paint.b;
                half3 c = Face(_Face.xy, i.positionOS + rnd * float3(25.9, 35.7, 16.1), normalize(i.normalOS));
                c *= lerp(1.0h, clamp(dot(c, half3(2.2h, 4.7h, 0.8h)), 0.5h, 1.7h), 0.4h);      // the brush strokes a little stronger: what a pixel is to the mean of the tile
                // Cool in the shade at its foot, pale at its head; no two blocks and no two pieces quite the same.
                c *= lerp(_Foot.rgb, _Head.rgb, smoothstep(0.0h, 0.95h, i.paint.g));
                c *= lerp(half3(0.64h, 0.67h, 0.76h), half3(1.36h, 1.30h, 1.20h), tone);
                c *= lerp(half3(0.90h, 0.93h, 0.98h), half3(1.10h, 1.05h, 0.99h), rnd);
                c *= lerp(half3(0.84h, 0.86h, 0.92h), half3(1.14h, 1.11h, 1.06h), smoothstep(0.38, 0.62, TWBS_Fbm(p.xz * 0.16 + p.y * 0.11)));
                // Edges facing up catch a brush of light, edges facing down go dark.
                half lit = smoothstep(0.52h, 0.95h, i.paint.r), dark = 1.0h - smoothstep(0.12h, 0.48h, i.paint.r);
                c = lerp(c, min(c * _Edge.rgb, 1.0h), lit * 0.80h);
                c = lerp(c, _Under.rgb, dark * 0.55h);
                // Frost runs down the faces in streaks.
                half frost = smoothstep(0.58h, 0.70h, TWBS_Fbm(float2((p.x + p.z * 0.83) * 2.3, p.y * 0.21)) + n.y * 0.25h) * _Frost.w;
                c = ToGameLight(lerp(c, _Frost.rgb, frost), _FitScale.rgb, _FitPower.rgb);
                // Snow is blown against it and lies about its foot.
                half drift = TWBS_Fbm(p.xz * 1.3 + p.y * 0.7);
                half rime = smoothstep(0.50h, 0.66h, n.y + (drift - 0.5h) * 0.9h);
                half foot = (1.0h - smoothstep(0.02h, 0.20h, i.paint.g)) * smoothstep(0.34h, 0.56h, drift) * 0.85h;
                UNITY_BRANCH if (max(rime, foot) > 0.004h)
                {
                    half3 snow = GroundColour(_Rime.xy, n.y > 0.55h ? p.xz : float2(p.x + p.z, p.y));
                    c = lerp(lerp(c, snow, rime), snow * half3(0.80h, 0.84h, 0.92h), foot);
                }
                return c;
            }
            #endif

            half3 Snow(half light, float3 p, half3 n)
            {
                return ToGameLight(Face(_Lying.xy, p, n) * lerp(_SnowShade.rgb, _SnowLit.rgb, light), _SnowFitScale.rgb, _SnowFitPower.rgb);
            }

            half3 Ice(half light, float3 p, half3 n)
            {
                half streak = smoothstep(0.38h, 0.64h, TWBS_Fbm(float2((p.x + p.z) * 2.6, p.y * 0.30)));
                half3 c = lerp(_IceDeep.rgb, _IceClear.rgb, light);
                c = lerp(c, lerp(half3(0.17h, 0.255h, 0.33h), _IceStreak.rgb, light), streak * _IceStreak.w);
                half rim = 1.0h - saturate(dot(n, GetWorldSpaceNormalizeViewDir(p)));
                return ToGameLight(lerp(c, half3(0.52h, 0.62h, 0.70h), rim * rim * 0.45h), _IceFitScale.rgb, _IceFitPower.rgb);
            }

            void SlateFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n = normalize(i.normalWS);
                float3 p = i.positionWS.xyz;
                half3 c;
            #if defined(_BRINKS)
                UNITY_BRANCH if (i.paint.a > 0.25h) c = Ice(i.paint.r, p, n);
                else c = Snow(i.paint.r, p, n);
            #else
                UNITY_BRANCH if (i.paint.a > 0.5h) c = Stone(i, p, n);
                else c = Snow(i.paint.r, p, n);
            #endif
                c *= _Tint.rgb;

                outColour = half4(0.0h, 0.0h, 0.0h, 1.0h);
            #if defined(_BRINKS)
                Sealed crystal = Seal(p, n, 0.5, 0.37);
                if (crystal.amount < 0.996)
            #endif
                    outColour = ShadeStanding(p, i.positionCS, n, c, _Smoothness, i.positionWS.w, _Bounce.rgb);
            #if defined(_BRINKS)
                outColour.rgb = Sealing(crystal, outColour.rgb, c, p, i.positionCS, i.positionWS.w);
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
            #pragma vertex SlateShadowVertex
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
            #pragma vertex SlateVertex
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
            #pragma vertex SlateVertex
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
