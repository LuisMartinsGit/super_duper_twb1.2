// TWBCurseCreature.shader
// The curse's three creatures, and what they throw (docs/Design/Art_Direction.md
// § 6.13): painted crystal in the match's light, colours that turn with the eye,
// light that runs through the dark body while it gathers itself, ink round every
// crystal. The models are Blender's (tools/blender/curse).
//
// A creature is ONE mesh. Each of its corners knows which part it belongs to, and
// CurseCreatures.cs says every frame where each part is: a table all of them share,
// a row for each creature and three texels for each part. Row 0 is the pose the
// model was built in, so it stands whole wherever no match is running.
//
// A burst (_Grows 1) needs no row: its crystals come out of the ground one after
// the other and sink back, by how long ago it began.
//
// Not for the SRP Batcher, on purpose: _Own differs from creature to creature, so
// Unity draws all of a kind instanced in one go.
Shader "TWB/Curse/Creature"
{
    Properties
    {
        [MainColor] _BaseColor("Tint (lighter under the cursor)", Color) = (1, 1, 1, 1)
        [MainTexture] [NoScaleOffset] _Paint("Its Paint", 2D) = "white" {}
        [NoScaleOffset] _Mask("Glows, Shines, Open To The Light", 2D) = "black" {}
        _SunShare("The Match's Sun On It", Range(0, 2)) = 0.55
        _SkyShare("The Match's Sky On It", Range(0, 8)) = 5.0
        _Rich("How Rich Its Colours Are (the grade adds to it)", Range(0, 1.5)) = 0.9
        _Undo("What The Match's Light And Grade Take From Its Colours", Vector) = (1, 1, 1, 0)
        _Glow("How Brightly It Glows", Range(0, 6)) = 1
        _Play("How Much Its Colours Turn With The Eye", Range(0, 2)) = 1
        _Ink("Ink", Color) = (0.12, 0.14, 0.26, 1)
        _InkWide("Ink: Pixels At Least, Metres", Vector) = (0.85, 0.0062, 0, 0)
        [Toggle] _Grows("A Burst: Its Crystals Grow And Sink", Float) = 0
        [HideInInspector] _Own("Row Of Its Pose (a burst: how long it stays), Charge, Light, Seconds Since It Began", Vector) = (0, 0, 1, 0)
    }

    HLSLINCLUDE
    #include "../Savannah/TWBSavannahLit.hlsl"

    TEXTURE2D(_Paint);
    SAMPLER(sampler_Paint);
    TEXTURE2D(_Mask);
    SAMPLER(sampler_Mask);
    TEXTURE2D(_TWBCreaturePoses);

    CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        half4 _Ink;
        float4 _InkWide;
        half4 _Undo;
        half _SunShare;
        half _SkyShare;
        half _Rich;
        half _Glow;
        half _Play;
        half _Grows;
    CBUFFER_END

    #if defined(UNITY_INSTANCING_ENABLED)
        UNITY_INSTANCING_BUFFER_START(Creature)
        UNITY_DEFINE_INSTANCED_PROP(float4, _Own)
        UNITY_INSTANCING_BUFFER_END(Creature)
        #define OWN UNITY_ACCESS_INSTANCED_PROP(Creature, _Own)
    #else
        float4 _Own;
        #define OWN _Own
    #endif

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float2 paint      : TEXCOORD0;
        float2 part       : TEXCOORD1;                     // which part of it, which shade of the play its facet has
        float2 play       : TEXCOORD2;                     // how much it plays; 1: a vein, dark until light runs through it
        float2 outXY      : TEXCOORD3;                     // the way out of its piece (a burst: the foot its crystal grows from)
        float2 outZ       : TEXCOORD4;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 positionWS : TEXCOORD0;                     // w: fog
        float3 normalWS   : TEXCOORD1;
        float2 paint      : TEXCOORD2;
        nointerpolation half3 kind : TEXCOORD3;            // shade of the play, how much of it, a vein
        nointerpolation half2 own  : TEXCOORD4;            // charge, light
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // Where a corner is just now, in the creature's own space; two directions turn with it.
    float3 Posed(Attributes v, float4 own, inout float3 n, inout float3 o)
    {
        float3 p = v.positionOS.xyz;
        if (_Grows > 0.5)
        {
            // The middle one first (it is the seventh), the others after it; they overshoot, stay, and sink.
            float which = v.part.x, t = own.w - (abs(which - 6.0) < 0.5 ? 0.0 : 0.02 + 0.014 * which);
            float up = saturate(t / 0.11), down = saturate((own.w - own.x - which * 0.03) / 0.6), still = 1.0 - up;
            float size = t <= 0.0 ? 0.0 : (1.0 + 0.20 * sin(up * PI)) * (1.0 - still * still * still) * (1.0 - down * down);
            float3 foot = float3(v.outXY, v.outZ.x);
            return foot + (p - foot) * size;
        }
        if (own.x < 0.5) return p;
        int row = (int)(own.x + 0.5), at = (int)(v.part.x + 0.5) * 3;
        float4 a = LOAD_TEXTURE2D_LOD(_TWBCreaturePoses, int2(at, row), 0);
        float4 b = LOAD_TEXTURE2D_LOD(_TWBCreaturePoses, int2(at + 1, row), 0);
        float4 c = LOAD_TEXTURE2D_LOD(_TWBCreaturePoses, int2(at + 2, row), 0);
        n = float3(dot(a.xyz, n), dot(b.xyz, n), dot(c.xyz, n));
        o = float3(dot(a.xyz, o), dot(b.xyz, o), dot(c.xyz, o));
        return float3(dot(a, float4(p, 1.0)), dot(b, float4(p, 1.0)), dot(c, float4(p, 1.0)));
    }

    // A part that is gone has no size, and then no normal either.
    float3 Unit(float3 v) { return v * rsqrt(max(dot(v, v), 1e-12)); }

    Varyings CreatureVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float4 own = OWN;
        float3 n = v.normalOS, out_ = 0.0, p = TransformObjectToWorld(Posed(v, own, n, out_));
        o.normalWS = Unit(TransformObjectToWorldNormal(n, false));
        o.positionCS = TransformWorldToHClip(p);
        o.positionWS = float4(p, ComputeFogFactor(o.positionCS.z));
        o.paint = v.paint;
        o.kind = half3(v.part.y, v.play);
        o.own = own.yz;
        return o;
    }

    Varyings CreatureShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        float3 n = v.normalOS, out_ = 0.0, p = TransformObjectToWorld(Posed(v, OWN, n, out_));
        o.positionCS = TWBS_ShadowClip(p, Unit(TransformObjectToWorldNormal(n, false)));
        return o;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex CreatureVertex
            #pragma fragment CreatureFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            // Fires and lamps beside it (Forward+ keeps them in clusters).
            float3 MoreLight(float3 positionWS, float4 positionCS, float3 n)
            {
                float3 light = 0.0;
            #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                #if USE_FORWARD_PLUS
                for (uint di = 0; di < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); di++)
                {
                    FORWARD_PLUS_SUBTRACTIVE_LIGHT_CHECK
                    Light l = GetAdditionalLight(di, positionWS);
                    light += l.color * (l.distanceAttenuation * saturate(dot(n, l.direction)));
                }
                #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light l = GetAdditionalLight(lightIndex, positionWS);
                    light += l.color * (l.distanceAttenuation * saturate(dot(n, l.direction)));
                LIGHT_LOOP_END
            #endif
                return light;
            }

            // The match's sky, above or below: as strong as it is, but mostly of the hue the creatures were
            // painted under. A dusk that is blue all through leaves nothing of the opal.
            float3 Sky(float3 sky, float3 hue)
            {
                return lerp(dot(sky, float3(0.2126, 0.7152, 0.0722)) * hue, sky, 0.25) * _SkyShare;
            }

            float3 Crystal(Varyings i, float3 p, float3 n, float3 v, float inside)
            {
            #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                float4 shadowCoord = TransformWorldToShadowCoord(p);
            #else
                float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
            #endif
                Light sun = GetMainLight(shadowCoord, p, half4(1.0, 1.0, 1.0, 1.0));
                float3 key = sun.color * (sun.distanceAttenuation * _SunShare);
                float3 above = Sky(SampleSH(half3(0.0, 1.0, 0.0)), float3(0.87, 1.00, 1.25)), below = Sky(SampleSH(half3(0.0, -1.0, 0.0)), float3(1.00, 0.95, 1.35));
                float3 c = SAMPLE_TEXTURE2D(_Paint, sampler_Paint, i.paint).rgb, k = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, i.paint).rgb;
                float nl = dot(n, sun.direction), nv = saturate(dot(n, v)), up = n.y, charge = i.own.x, vein = i.kind.z;
                float glow = k.r, gloss = k.g * (1.0 - inside), open_ = k.b, bright = dot(key, 0.333);

                // Light: soft across the edge of the shadow, from the sky above and the ground below.
                float d = pow(saturate(0.5 + 0.5 * nl), 1.8) * lerp(0.42, 1.0, lerp(1.0, sun.shadowAttenuation, smoothstep(-0.1, 0.35, nl)));
                float3 light = d * key + (0.5 + 0.5 * up) * above + (0.5 - 0.5 * up) * below + MoreLight(p, i.positionCS, n) * _SunShare;
                light *= (1.0 - 0.62 * inside) * _Undo.rgb;

                // Light runs through the dark body only while the creature gathers itself.
                float lit = clamp((charge - 0.15) / 0.85, 0.0, 1.4);
                glow = lerp(glow * (1.0 + 0.55 * max(charge - 0.15, 0.0)), glow * lit * 1.5, vein);
                c = lerp(c, float3(0.24, 0.13, 0.50), vein * min(glow, 1.0));

                float3 o = c * light, h = normalize(sun.direction + v);
                o += pow(saturate(dot(n, h)), 28.0) * gloss * 0.55 * (float3(0.48, 0.57, 0.60) + c * 0.8) * bright * (0.35 + 0.65 * sun.shadowAttenuation);
                o += pow(1.0 - nv, 3.0) * (0.35 + 0.65 * saturate(up)) * open_ * float3(0.30, 0.62, 0.78) * 1.6 * dot(above, 0.333) * (1.0 - inside);

                // Each face turns from aqua over blue to pink as it turns to the eye, never through green or brown.
                float w = cos((nv * 2.6 + i.kind.x) * TWO_PI), play = i.kind.y * _Play * (1.0 - inside);
                o *= 1.0 + float3(0.26 * w, -0.10 * w, 0.08 * w * w - 0.04) * play;
                o = lerp(dot(o, float3(0.2126, 0.7152, 0.0722)).xxx, o, _Rich);

                // Violet, and pale where it is strongest: the page these numbers come from is graded afterwards, the game is not.
                float strong = pow(max(glow, 0.0), 1.5);
                float3 own = strong * (c * 0.75 + float3(0.10, 0.28, 0.32)), runs = 1.12 * (1.0 - exp(-strong * float3(0.40, 0.25, 0.95)));
                o += lerp(own, runs, vein) * _Glow;
                return o * i.own.y;
            }

            void CreatureFragment(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS.xyz, n = Unit(i.normalWS), v = GetWorldSpaceNormalizeViewDir(p);
                float inside = IS_FRONT_VFACE(face, 0.0, 1.0);
                float3 colour = Crystal(i, p, inside > 0.5 ? -n : n, v, inside);
                outColour = half4(MixFog(colour * _BaseColor.rgb, InitializeInputDataFog(float4(p, 1.0), i.positionWS.w)), 1.0);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }

        // Ink: the back of every crystal a little larger. From afar it lies further behind, so that only the outline
        // of the whole is left of it and not every crystal's own.
        Pass
        {
            Name "Ink"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On
            Cull Front

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex InkVertex
            #pragma fragment InkFragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            Varyings InkVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float4 own = OWN;
                float3 n = v.normalOS, out_ = float3(v.outXY, v.outZ.x), rest = out_, p = TransformObjectToWorld(Posed(v, own, n, out_));
                // A burst carries its feet where the others carry their ways out: its ink goes along its faces.
                if (_Grows > 0.5) { out_ = v.normalOS; rest = out_; }
                float3 at = TransformWorldToView(p);
                bool level = unity_OrthoParams.w > 0.5;                                    // a picture without perspective (its icon)
                float deep = level ? 1.0 : max(-at.z, 0.05), tall = UNITY_MATRIX_P[1][1], metre = deep * 2.0 / (abs(tall) * _ScreenParams.y);      // how many a pixel covers there
                float behind = max(0.0, metre - 0.0045) * 9.0;
                at += level ? float3(0.0, 0.0, -behind) : at * (behind / deep);
                float4 q = mul(UNITY_MATRIX_P, float4(at, 1.0));
                float3 way = TransformWorldToViewDir(TransformObjectToWorldDir(out_, false), false);
                float2 s = mul(UNITY_MATRIX_P, float4(way, 0.0)).xy * _ScreenParams.xy;
                float size = length(way) / max(length(rest), 0.001);
                s /= max(length(s), 1e-5);
                float wide = max(_InkWide.x, _InkWide.y * abs(tall) * 0.5 * _ScreenParams.y / q.w);
                q.xy += s * wide * saturate(size * 1.4) * 2.0 / _ScreenParams.xy * q.w;
                o.positionCS = q;
                o.positionWS = float4(p, ComputeFogFactor(q.z));
                return o;
            }

            half4 InkFragment(Varyings i) : SV_Target
            {
                return half4(MixFog(_Ink.rgb, InitializeInputDataFog(float4(i.positionWS.xyz, 1.0), i.positionWS.w)), 1.0);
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

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex CreatureShadowVertex
            #pragma fragment CreatureShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            half4 CreatureShadowFragment(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex CreatureVertex
            #pragma fragment CreatureDepthFragment
            #pragma multi_compile_instancing

            half CreatureDepthFragment(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex CreatureVertex
            #pragma fragment CreatureDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            void CreatureDepthNormalsFragment(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = Unit(i.normalWS);
                outNormalWS = TWBS_PackNormal(IS_FRONT_VFACE(face, n, -n));
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
