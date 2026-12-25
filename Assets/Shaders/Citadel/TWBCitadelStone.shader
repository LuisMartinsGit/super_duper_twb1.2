// TWBCitadelStone.shader
// The masonry of the ruined citadel (Fiendstone Pass): slate blocks, sand-worn
// blocks of the old city, rubble cores, broken floors and torn bronze gates,
// one material for all of them (the mesh's paint says which is which).
//
// EVERY FACE OF A BLOCK IS ONE QUAD. The ruins are some eighty thousand blocks;
// their worn edges, which the Blender model cuts as bevels, are drawn here
// instead: a face knows where on it a pixel lies (uv, metres) and how large it
// is (uv2), so the shader rounds the light over the last centimetres, brushes
// the edges that look up with light and lets those that look down go dark.
// Far off, where an edge is thinner than a pixel, it fades and does not flicker.
//
// Where the curse climbs the ruins a skin of crystal closes over them, as over
// the savannah's rock (TWBSavannahRock.shader, Shaders/Curse).
// Look: TWBCitadelLook.hlsl; the edges and the skin: TWBCitadelMasonry.hlsl.
Shader "TWB/Citadel/Stone"
{
    Properties
    {
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Header(Slices of the maps painted ground and metres of a tile)]
        _Masonry("Masonry", Vector) = (15, 6.4, 0, 0)
        _Paving("Floor: Paving", Vector) = (6, 13.5, 0, 0)
        _Rubble("Floor And Wall Core: Rubble", Vector) = (5, 8.2, 0, 0)
        _Dust("Floor: Dust", Vector) = (4, 11.5, 0, 0)
        [Header(Worn Edges)]
        _EdgeWidth("Width (m)", Range(0.01, 0.2)) = 0.085
        _EdgeLight("Light On Edges Facing Up", Range(0, 1)) = 0.85
        _EdgeDark("Dark Under Edges Facing Down", Range(0, 1)) = 0.72
        _EdgeRound("Roundness", Range(0, 1.5)) = 0.80
        _Joint("Dark Joints Between Blocks", Range(0, 1)) = 0.65
        [Header(Weather)]
        _Ledges("Dust On Ledges", Range(0, 1)) = 0.78
        _Streaks("Rain Streaks", Range(0, 1)) = 0.42
        _Bounce("Light From The Ground On What Stands Upright", Vector) = (0.62, 0.49, 0.34, 0)
        _Smoothness("Smoothness", Range(0, 1)) = 0.0
    }

    HLSLINCLUDE
    #include "TWBCitadelLook.hlsl"
    #include "../Curse/TWBCurseLit.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float4 _Masonry;
        float4 _Paving;
        float4 _Rubble;
        float4 _Dust;
        float _EdgeWidth;
        half _EdgeLight;
        half _EdgeDark;
        half _EdgeRound;
        half _Joint;
        half4 _Bounce;
        half _Ledges;
        half _Streaks;
        half _Smoothness;
    CBUFFER_END

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float2 uv         : TEXCOORD0;    // metres from the face's corner
        float2 size       : TEXCOORD1;    // metres of the face
        half4 colour      : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        half3 normalWS    : TEXCOORD1;
        float4 face       : TEXCOORD2;    // xy: metres from the corner, zw: size
        half2 rise        : TEXCOORD3;    // x: height over the ground / 14 m, y: fog
        nointerpolation half2 block : TEXCOORD4;    // kind, tone
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings StoneVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.face = float4(v.uv, v.size);
        o.rise = half2(v.colour.g, ComputeFogFactor(o.positionCS.z));
        o.block = half2(round(v.colour.r * 255.0), v.colour.b);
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
            #pragma vertex StoneVertex
            #pragma fragment StoneFragment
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

            #include "TWBCitadelMasonry.hlsl"

            void StoneFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS;
                half3 n = normalize(i.normalWS);
                half kind = i.block.x, tone = i.block.y;

                half3 across, up;
                float2 px;
                FaceAxes(p, i.face.xy, across, up, px);

                half3 c;
                half3 lightN = n;
                if (kind > 2.5h && kind < 3.5h)
                {
                    // Floors: slabs under blown dust, broken through to rubble.
                    float2 q = float2(p.x * 0.98163 - p.z * 0.19081, p.x * 0.19081 + p.z * 0.98163);
                    half4 slab = Ground(_Paving.xy, q);
                    half4 broken = Ground(_Rubble.xy, p.xz), blown = Ground(_Dust.xy, p.xz);
                    float a = TWBS_Fbm(p.xz * 0.085), b = TWBS_Fbm(p.zx * 0.19 + 13.0);
                    c = slab.rgb * lerp(half3(0.80h, 0.80h, 0.84h), half3(1.02h, 1.0h, 0.96h), smoothstep(0.35, 0.65, TWBS_Fbm(p.xz * 0.05 + 31.0)));
                    c = lerp(c, broken.rgb * half3(0.90h, 0.91h, 0.94h), smoothstep(0.54, 0.66, b + (broken.a - slab.a) * 0.10) * 0.75);
                    c = lerp(c, blown.rgb * half3(0.95h, 0.96h, 0.96h), smoothstep(0.47, 0.62, a - (slab.a - 0.7) * 0.05) * 0.85);
                }
                else if (kind > 1.5h && kind < 2.5h)
                {
                    // The wall's rubble core, dark between its two faces.
                    float2 q = n.y > 0.6h ? p.xz : abs(n.x) > abs(n.z) ? p.zy : p.xy;
                    c = GroundColour(_Rubble.xy, q) * lerp(half3(0.16h, 0.155h, 0.18h), half3(0.70h, 0.69h, 0.71h), smoothstep(0.2h, 0.8h, n.y));
                }
                else
                {
                    bool bronze = kind > 0.5h && kind < 1.5h, old = kind > 3.5h;
                    float e = _EdgeWidth * (0.68 + 0.64 * frac(tone * 13.7));
                    Edges w = WearAll(i.face, e, px, n, across, up);

                    half4 paint = Ground(bronze ? float2(_Masonry.x, _Masonry.y * 0.48) : _Masonry.xy, i.face.xy + tone * float2(171.3, 93.1));
                    float grain = TWBS_Fbm(p.xz * 0.9 + p.y * 0.37);
                    if (bronze)
                    {
                        c = lerp(half3(0.135h, 0.072h, 0.034h), half3(0.062h, 0.060h, 0.052h), smoothstep(0.40, 0.62, TWBS_Fbm(float2(p.x + p.z, p.y) * 0.7))) * paint.rgb * half3(5.2h, 5.0h, 4.8h);
                        c = lerp(c, half3(0.36h, 0.215h, 0.10h), w.lit * 0.6h);
                        c = lerp(c, half3(0.012h, 0.010h, 0.012h), w.dark * 0.6h);
                        c = ToGameLight(c, half3(0.588h, 0.586h, 0.556h), half3(0.829h, 0.825h, 0.848h));
                    }
                    else
                    {
                        c = paint.rgb * half3(0.84h, 0.83h, 0.78h) * lerp(0.76h, 1.24h, tone);
                        c *= lerp(half3(0.93h, 0.98h, 1.08h), half3(1.10h, 1.02h, 0.90h), frac(tone * 7.31));          // block by block between cool slate and warm grey
                        c *= lerp(half3(0.80h, 0.79h, 0.84h), half3(1.13h, 1.10h, 1.05h), smoothstep(0.0h, 0.85h, i.rise.x));
                        c *= lerp(half3(0.86h, 0.86h, 0.90h), half3(1.12h, 1.10h, 1.05h), smoothstep(0.35, 0.65, TWBS_Fbm(float2(p.x + p.y * 0.6, p.z + p.y * 0.35) * 0.10)));
                        if (old) c = lerp(c * half3(1.55h, 1.28h, 1.05h), half3(0.34h, 0.245h, 0.172h), 0.50h);
                        // Rain-dark streaks down the faces.
                        half streak = smoothstep(0.56, 0.74, TWBS_Fbm(float2((p.x + p.z * 0.83) * 1.3, p.y * 0.11)));
                        c = lerp(c, half3(0.050h, 0.052h, 0.066h), streak * _Streaks * smoothstep(0.5h, 0.1h, n.y));
                        c = lerp(c, min(c * half3(1.95h, 1.86h, 1.68h), 1.0h), w.lit * _EdgeLight);
                        c = lerp(c, half3(0.020h, 0.020h, 0.030h), max(w.dark * _EdgeDark, w.joint * _Joint * (1.0h - 0.6h * w.lit)));
                        // Dust has blown up against the foot.
                        half foot = smoothstep(0.34, 0.0, i.rise.x * 4.667) * smoothstep(0.30, 0.62, grain);
                        c = lerp(c, half3(0.33h, 0.235h, 0.155h), foot * 0.70h);
                        c = ToGameLight(c, half3(0.735h, 0.725h, 0.770h), half3(0.973h, 0.975h, 1.060h));
                        // It lies on every ledge, the land's own dust, thinner where the stone stands proud.
                        half ledge = smoothstep(0.62, 0.86, n.y + (grain - 0.5) * 0.55) * (old ? min(_Ledges * 1.21h, 1.0h) : _Ledges);
                        UNITY_BRANCH if (ledge > 0.01h)
                        {
                            half thick = smoothstep(0.30h, 0.62h, grain * 0.70h + (0.62h - paint.a) * 0.55h + 0.12h);
                            half3 blown = GroundColour(_Dust.xy, p.xz) * half3(0.92h, 0.95h, 1.02h);
                            c = lerp(c, blown, ledge * lerp(0.42h, 1.0h, thick) * (1.0h - 0.35h * w.lit));
                        }
                    }
                    lightN = normalize(n + w.bend * _EdgeRound);
                }

                Sealed crystal = Seal(p, n, saturate(i.rise.x * 1.4), tone);
                outColour = half4(0.0, 0.0, 0.0, 1.0);
                if (crystal.amount < 0.996)
                    outColour = ShadeStanding(p, i.positionCS, lightN, c * _Tint.rgb, _Smoothness, i.rise.y, _Bounce.rgb);
                outColour.rgb = Sealing(crystal, outColour.rgb, c, p, i.positionCS, i.rise.y);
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
            #pragma vertex StoneVertex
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
            #pragma vertex StoneVertex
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
