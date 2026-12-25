// TWBCitadelRock.shader
// Painted rock of Fiendstone Pass: cliffs, crags, buttes, boulders, planted as
// terrain trees. One material for both banks: a piece asks the map which land
// it stands on and wears that land's stone, ground and snow. No unwrapped UVs:
// the face is projected in the piece's own space. The curse needs nothing
// here: it closes its shell over every terrain tree (CurseSkin.cs).
// Look: TWBCitadelLook.hlsl.
Shader "TWB/Citadel/Rock"
{
    Properties
    {
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Header(Slices of the maps painted ground and metres of a tile)]
        _FaceForest("Forest: Rock Face", Vector) = (9, 8.5, 0, 0)
        _FaceDry("Dry Land: Rock Face", Vector) = (11, 8.5, 0, 0)
        _TopForest("Forest: Ground On Top (first, second)", Vector) = (0, 9, 1, 8)
        _TopDry("Dry Land: Ground On Top (first, second)", Vector) = (4, 11.5, 14, 11)
        _Snow("Snow", Vector) = (12, 12, 0, 0)
        [Header(Cover)]
        _CoverForest("Forest: Ground On Top (least, most)", Vector) = (0.30, 0.80, 0, 0)
        _CoverDry("Dry Land: Ground On Top (least, most)", Vector) = (0.02, 0.35, 0, 0)
        _WaterLevel("Water Level (m)", Float) = 3.6
        [Header(Light From The Ground On What Stands Upright)]
        _BounceForest("Forest", Vector) = (0.55, 0.50, 0.39, 0)
        _BounceDry("Dry Land", Vector) = (0.46, 0.36, 0.24, 0)
        _Smoothness("Smoothness", Range(0, 1)) = 0.0
    }

    HLSLINCLUDE
    #include "TWBCitadelLook.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float4 _FaceForest;
        float4 _FaceDry;
        float4 _TopForest;
        float4 _TopDry;
        float4 _Snow;
        float4 _CoverForest;
        float4 _CoverDry;
        half4 _BounceForest;
        half4 _BounceDry;
        float _WaterLevel;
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
        float3 positionOS : TEXCOORD2;
        half3 normalOS    : TEXCOORD3;
        half4 paint       : TEXCOORD4;    // rgb: mesh paint, a: fog
        nointerpolation half4 piece : TEXCOORD5;    // its own number, land, snow, size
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
        float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
        o.positionOS = v.positionOS.xyz * scale;      // metres: a big piece shows more of the painting, not a bigger one
        o.normalOS = normalize(v.normalOS / max(scale, 0.001));
        o.paint = half4(v.colour.rgb, ComputeFogFactor(o.positionCS.z));
        float2 pivot = TWBS_Pivot().xz, land = LandAt(pivot);
        o.piece = half4(TWBS_Hash(pivot * 1.37 + 5.1), step(0.5, land.x), SnowOnRock(land.y), scale.y);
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
    #include "TWBCitadelPasses.hlsl"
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
                half rnd = i.piece.x, forest = i.piece.y, snow = i.piece.z;

                half3 c = Face(forest > 0.5h ? _FaceForest.xy : _FaceDry.xy, i.positionOS + rnd * float3(31.0, 19.0, 43.0), normalize(i.normalOS));
                c *= forest > 0.5h ? half3(1.02h, 1.00h, 0.92h) : half3(0.90h, 0.87h, 0.82h);
                // Cool in the shade at its foot, warm and pale at its head; no two blocks and no two pieces quite the same.
                half rise = smoothstep(0.0h, 0.95h, i.paint.g);
                c *= forest > 0.5h ? lerp(half3(0.56h, 0.54h, 0.62h), half3(1.20h, 1.17h, 1.10h), rise)
                                   : lerp(half3(0.60h, 0.53h, 0.58h), half3(1.18h, 1.13h, 1.03h), rise);
                c *= lerp(half3(0.86h, 0.87h, 0.90h), half3(1.12h, 1.08h, 1.02h), i.paint.b);
                c *= lerp(half3(0.92h, 0.93h, 0.96h), half3(1.08h, 1.05h, 0.99h), rnd);
                // Edges facing up catch a brush of light, edges facing down go dark.
                half lit = smoothstep(0.52h, 0.95h, i.paint.r), dark = 1.0h - smoothstep(0.12h, 0.48h, i.paint.r);
                c = lerp(c, min(c * half3(1.62h, 1.55h, 1.36h), 1.0h), lit * 0.62h);
                c = lerp(c, forest > 0.5h ? half3(0.024h, 0.029h, 0.046h) : half3(0.060h, 0.034h, 0.044h), dark * 0.50h);

                // The ground creeps over what looks up, along its own tufts and drifts.
                float patches = TWBS_Fbm(p.xz * 0.55);
                float4 top = forest > 0.5h ? _TopForest : _TopDry;
                float2 share = forest > 0.5h ? _CoverForest.xy : _CoverDry.xy;
                half4 first = Ground(top.xy, p.xz);
                half reach = n.y + (patches - 0.5) * 0.55 + (first.a - 0.5h) * 0.30h - (1.02h - 0.42h * lerp(share.x, share.y, frac(rnd * 7.3)));
                half cover = smoothstep(-0.05h, 0.07h, reach) * smoothstep(0.30h, 0.65h, i.paint.g);
                UNITY_BRANCH if (cover > 0.004h)
                    c = lerp(c, lerp(first.rgb, GroundColour(top.zw, p.xz), smoothstep(0.42, 0.62, patches)), cover);
                UNITY_BRANCH if (snow > 0.02h)
                {
                    half q = n.y + (TWBS_Fbm(p.xz * 0.80 + p.y * 0.31 + 7.7) - 0.5) * 0.50 - (1.18h - 0.75h * snow);
                    c = lerp(c, GroundColour(_Snow.xy, p.xz), smoothstep(-0.04h, 0.05h, q) * smoothstep(0.02h, 0.10h, snow));
                }

                // Wet and dark at the waterline.
                half wet = 1.0 - smoothstep(_WaterLevel + 0.10, _WaterLevel + 0.55, p.y);
                c = lerp(c, half3(0.030h, 0.050h, 0.056h), wet * 0.55h);
                outColour = ShadeStanding(p, i.positionCS, n, c * _Tint.rgb, _Smoothness, i.paint.a, forest > 0.5h ? _BounceForest.rgb : _BounceDry.rgb);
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
            Cull Back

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
