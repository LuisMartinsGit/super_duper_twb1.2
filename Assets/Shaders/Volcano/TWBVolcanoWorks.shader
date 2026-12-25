// TWBVolcanoWorks.shader
// The lava works of Trine Hollow v2: the aqueducts that carry the melt over
// the saddles and the ruined forges they feed. Dressed basalt worn pale at its
// edges, ash on the ledges, and the old bronze that shods it; soot and
// firelight where the melt runs past.
//
// EVERY FACE OF A STONE IS ONE QUAD, its worn edges drawn here
// (TWBCitadelMasonry.hlsl, which explains it). uv: metres on the face, uv2:
// its size. Mesh paint: r = kind x 255 (0 stone, 1 bronze, 5 round bronze:
// crucible and chains), g = height over the ground (x 14 m), b = tone of the
// stone (round bronze: painted edge light), a = the melt's heat on it.
//
// Where the works hide a unit they open up (TWBVolcanoLook.hlsl, Veil); their
// shadow stays whole.
Shader "TWB/Volcano/Works"
{
    Properties
    {
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Header(Slices of the maps painted ground and metres of a tile)]
        _Masonry("Masonry", Vector) = (11, 3.6, 0, 0)
        _Ash("Ash On Ledges", Vector) = (2, 11, 0, 0)
        [Header(Worn Edges)]
        _EdgeWidth("Width (m)", Range(0.01, 0.2)) = 0.075
        _EdgeLight("Light On Edges Facing Up", Range(0, 1)) = 0.72
        _EdgeDark("Dark Under Edges Facing Down", Range(0, 1)) = 0.62
        _EdgeRound("Roundness", Range(0, 1.5)) = 0.70
        _Joint("Dark Joints Between Blocks", Range(0, 1)) = 0.60
        [Header(Weather)]
        _Gain("Brightness", Range(0, 2)) = 0.90
        _Side("Brightness Of What Stands Upright (times)", Range(0, 1)) = 0.74
        _Ledges("Ash On Ledges", Range(0, 1)) = 0.62
        _Streaks("Rain Streaks", Range(0, 1)) = 0.34
        [Header(Fire)]
        _Heat("Light Of The Melt In The Works", Range(0, 20)) = 6.5
        _Lava("Light Of The Lava Below", Range(0, 2)) = 0.34
        _Soot("Soot", Range(0, 1)) = 0.62
        [Header(To The Games Light)]
        _FitScale("Stone: Times", Vector) = (0.731, 0.763, 0.917, 0)
        _FitPower("Stone: Power", Vector) = (0.916, 0.917, 1.029, 0)
        _Bounce("Light From The Ground On What Stands Upright", Vector) = (0.44, 0.42, 0.32, 0)
        _Smoothness("Smoothness", Range(0, 1)) = 0.0
    }

    HLSLINCLUDE
    #include "TWBVolcanoLook.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float4 _Masonry;
        float4 _Ash;
        half4 _FitScale;
        half4 _FitPower;
        half4 _Bounce;
        float _EdgeWidth;
        half _EdgeLight;
        half _EdgeDark;
        half _EdgeRound;
        half _Joint;
        half _Gain;
        half _Side;
        half _Ledges;
        half _Streaks;
        half _Heat;
        half _Lava;
        half _Soot;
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
        half4 rise        : TEXCOORD3;    // x: height over the ground / 14 m, y: fog, z: heat, w: painted edge light of round bronze
        nointerpolation half2 block : TEXCOORD4;    // kind, tone
        float2 veil       : TEXCOORD5;
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings WorksVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.face = float4(v.uv, v.size);
        o.rise = half4(v.colour.g, ComputeFogFactor(o.positionCS.z), v.colour.a, v.colour.b);
        o.block = half2(round(v.colour.r * 255.0), v.colour.b);
        o.veil = VeilUV(v.positionOS.xyz);
        return o;
    }

    Varyings WorksShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.positionCS = TWBS_ShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS));
        return o;
    }

    void Cut(Varyings i) { Veil(i.veil, i.positionCS, i.rise.x * 14.0h); }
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
            #pragma vertex WorksVertex
            #pragma fragment WorksFragment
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

            #include "../Citadel/TWBCitadelMasonry.hlsl"

            void WorksFragment(Varyings i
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
                half3 n = normalize(i.normalWS);
                half kind = i.block.x, tone = i.block.y;
                bool round_ = kind > 2.5h, bronze = kind > 0.5h;

                half3 across, up;
                float2 px;
                FaceAxes(p, i.face.xy, across, up, px);
                Edges w = (Edges)0;
                if (!round_) w = WearAll(i.face, _EdgeWidth * (0.68 + 0.64 * frac(tone * 13.7)), px, n, across, up);
                else
                {
                    w.lit = smoothstep(0.52h, 0.95h, i.rise.w);
                    w.dark = 1.0h - smoothstep(0.12h, 0.48h, i.rise.w);
                }

                float2 on = round_ ? (abs(n.y) > 0.6h ? p.xz : abs(n.x) > abs(n.z) ? p.zy : p.xy) : i.face.xy + tone * float2(171.3, 93.1);
                half4 paint = Ground(_Masonry.xy, on);
                float grain = TWBS_Fbm(p.xz * 0.9 + p.y * 0.37);
                half3 c;
                if (bronze)
                {
                    c = lerp(half3(0.150h, 0.082h, 0.040h), half3(0.058h, 0.060h, 0.054h), smoothstep(0.40, 0.62, TWBS_Fbm(float2(p.x + p.z, p.y) * 1.3))) * paint.rgb * 6.6h;
                    c = lerp(c, half3(0.42h, 0.265h, 0.125h), w.lit * 0.62h);
                    c = lerp(c, half3(0.012h, 0.010h, 0.012h), w.dark * 0.6h);
                }
                else
                {
                    c = paint.rgb * half3(1.06h, 1.03h, 1.0h) * lerp(0.74h, 1.28h, tone);
                    c *= lerp(half3(0.93h, 0.97h, 1.07h), half3(1.10h, 1.01h, 0.91h), frac(tone * 7.31h));
                    c *= lerp(half3(0.78h, 0.77h, 0.82h), half3(1.12h, 1.09h, 1.05h), smoothstep(0.0h, 0.8h, i.rise.x));
                    c *= lerp(half3(0.84h, 0.84h, 0.88h), half3(1.12h, 1.10h, 1.06h), smoothstep(0.35, 0.65, TWBS_Fbm(float2(p.x + p.y * 0.6, p.z + p.y * 0.35) * 0.22)));
                    half streak = smoothstep(0.54, 0.72, TWBS_Fbm(float2((p.x + p.z * 0.83) * 1.7, p.y * 0.14)));
                    c = lerp(c, half3(0.040h, 0.036h, 0.042h), streak * _Streaks * smoothstep(0.5h, 0.1h, n.y));
                    c = lerp(c, min(c * half3(1.80h, 1.70h, 1.52h), 1.0h), w.lit * _EdgeLight);
                    c = lerp(c, half3(0.020h, 0.019h, 0.026h), max(w.dark * _EdgeDark, w.joint * _Joint * (1.0h - 0.6h * w.lit)));
                }
                // Black where the melt runs past.
                half heat = i.rise.z, soot = smoothstep(0.10h, 0.55h, heat + (grain - 0.5) * 0.25) * _Soot;
                c = lerp(c, half3(0.045h, 0.026h, 0.022h), soot);
                half3 bare = c;
                c = bronze ? ToGameLight(c, half3(0.656h, 0.640h, 0.682h), half3(0.868h, 0.855h, 0.903h)) : ToGameLight(c, _FitScale.rgb, _FitPower.rgb);
                // Ash on every ledge, thinner where the stone stands proud.
                half ledge = bronze ? 0.0h : smoothstep(0.66, 0.94, n.y + (grain - 0.5) * 0.6) * _Ledges * (1.0h - soot);
                UNITY_BRANCH if (ledge > 0.01h) c = lerp(c, GroundColour(_Ash.xy, p.xz) * half3(1.25h, 1.22h, 1.18h), ledge * (1.0h - 0.35h * w.lit));
                c *= _Tint.rgb * (_Gain * lerp(_Side, 1.0h, saturate(n.y * 1.4h)));
                half3 lightN = normalize(n + w.bend * _EdgeRound);

                // The melt flickers; it is never the same fire twice.
                half flicker = 1.0h + 0.06h * sin(_Time.y * 5.1 + p.z * 0.7 + p.x * 0.4) + 0.05h * sin(_Time.y * 8.7 - p.x * 0.9);
                half3 fire = TWBLavaSeen(lerp(bare, half3(0.34h, 0.27h, 0.24h), 0.35h) * TWB_LAVA_COLOUR * (heat * _Heat * flicker)) * smoothstep(0.0h, 0.03h, heat);
                c = TWBLavaWarm(c, heat * _Heat * 0.9h, p, n);
                fire += LavaGlow(p, n, _Lava * smoothstep(15.0, 9.0, p.y), c);

                Sealed crystal = Seal(p, n, saturate(i.rise.x * 1.4), tone);
                outColour = half4(0.0h, 0.0h, 0.0h, 1.0h);
                if (crystal.amount < 0.996)
                {
                    outColour = ShadeStanding(p, i.positionCS, lightN, c, _Smoothness, i.rise.y, _Bounce.rgb);
                    outColour.rgb += fire;
                }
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
            #pragma vertex WorksShadowVertex
            #pragma fragment WorksShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half4 WorksShadowFragment(Varyings i) : SV_Target { return 0; }      // whole, whatever is seen through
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
            #pragma vertex WorksVertex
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
            #pragma vertex WorksVertex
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
