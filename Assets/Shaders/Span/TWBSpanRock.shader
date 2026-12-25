// TWBSpanRock.shader
// The cliffs of Stillspan (docs/Design/Maps/Stillspan.md § The look): pale rock
// in level courses round every island that was not built, and needles of it in
// the chasm. Planted as terrain trees, so the curse's shell comes from
// CurseSkin.cs. The grass above grows over their tops, in the map's own painted
// ground (PaintedGround); their feet are lost in the mist (TWBSpanMist.hlsl).
//
// No unwrapped UVs: every face is projected in the piece's own space.
// Mesh paint: r = painted light (0.5 = plain face, above that an edge that
// looks up), g = height in the piece, b = tone of the block.
Shader "TWB/Span/Rock"
{
    Properties
    {
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Header(Slices of the maps painted ground and metres of a tile)]
        _Face("Rock", Vector) = (7, 9, 0, 0)
        _Grass("Grass On Top (islands xy and plateaus zw)", Vector) = (0, 9.5, 1, 10)
        _GrassAbove("Plateaus Begin At (m)", Float) = 19
        [Header(Rock)]
        _Foot("At Its Foot", Vector) = (0.62, 0.68, 0.78, 0)
        _Head("At Its Head", Vector) = (1.10, 1.07, 1.00, 0)
        _Edge("Edges Facing Up (times)", Vector) = (1.75, 1.70, 1.60, 0.70)
        _Under("Edges Facing Down", Vector) = (0.05, 0.055, 0.07, 0.55)
        [Header(To The Games Light)]
        _FitScale("Times", Vector) = (0.807, 0.904, 1.158, 0)
        _FitPower("Power", Vector) = (0.982, 1.025, 1.193, 0)
        _Bounce("Light From Around On What Stands Upright", Vector) = (0.42, 0.44, 0.42, 0)
        _Smoothness("Smoothness", Range(0, 1)) = 0.0
    }

    HLSLINCLUDE
    #include "TWBSpanLook.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float4 _Face;
        float4 _Grass;
        half4 _Foot;
        half4 _Head;
        half4 _Edge;
        half4 _Under;
        half4 _FitScale;
        half4 _FitPower;
        half4 _Bounce;
        float _GrassAbove;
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
        half3 paint       : TEXCOORD2;
        float3 positionOS : TEXCOORD3;
        half3 normalOS    : TEXCOORD4;
        nointerpolation half rnd : TEXCOORD5;
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings RockVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 p = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(p);
        o.positionWS = float4(p, ComputeFogFactor(o.positionCS.z));
        o.paint = v.colour.rgb;
        float3 scale = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
        o.positionOS = v.positionOS.xyz * scale;      // metres: a big piece shows more of the painting, not a bigger one
        o.normalOS = normalize(v.normalOS / max(scale, 0.001));
        o.rnd = TWBS_Hash(TWBS_Pivot().xz * 1.37 + 5.1);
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

            half3 Face(float3 p, half3 n)
            {
                half3 w = abs(n);
                w = w * w * w;
                w = w * w;
                w /= max(w.x + w.y + w.z, 0.0001);
                half3 c = 0.0h;
                UNITY_BRANCH if (w.x > 0.02h) c += GroundColour(_Face.xy, p.zy) * w.x;
                UNITY_BRANCH if (w.y > 0.02h) c += GroundColour(_Face.xy, p.xz) * w.y;
                UNITY_BRANCH if (w.z > 0.02h) c += GroundColour(_Face.xy, p.xy) * w.z;
                return c;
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
                float3 p = i.positionWS.xyz;
                half3 c = Face(i.positionOS + i.rnd * float3(33.3, 0.0, 45.9), normalize(i.normalOS));      // moved along its beds, not across them
                c *= lerp(_Foot.rgb, _Head.rgb, i.paint.g);
                c *= lerp(half3(0.74h, 0.77h, 0.83h), half3(1.20h, 1.16h, 1.08h), i.paint.b);
                c *= lerp(half3(0.86h, 0.89h, 0.94h), half3(1.10h, 1.07h, 1.02h), smoothstep(0.35, 0.65, TWBS_Fbm(p.xz * 0.10 + p.y * 0.08)));
                half lit = smoothstep(0.52h, 0.95h, i.paint.r), dark = 1.0h - smoothstep(0.12h, 0.48h, i.paint.r);
                c = lerp(c, min(c * _Edge.rgb, 1.0h), lit * _Edge.w);
                c = lerp(c, _Under.rgb, dark * _Under.w);
                c = ToGameLight(c, _FitScale.rgb, _FitPower.rgb);
                // The meadow comes over the brink in tongues.
                half tongue = smoothstep(0.86h, 1.02h, n.y + (TWBS_Fbm(p.xz * 0.9) - 0.5h) * 2.2h) * smoothstep(0.70h, 0.95h, i.paint.g);
                UNITY_BRANCH if (tongue > 0.004h) c = lerp(c, p.y > _GrassAbove ? GroundColour(_Grass.zw, p.xz) : GroundColour(_Grass.xy, p.xz), tongue);
                outColour = ShadeStanding(p, i.positionCS, n, c * _Tint.rgb, _Smoothness, i.positionWS.w, _Bounce.rgb);
                outColour.rgb = TWBMist_Sink(outColour.rgb, p);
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
