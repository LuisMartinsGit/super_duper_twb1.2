// TWBCurseNode.shader
// A resource node the curse has taken, and the heart that hangs over it
// (docs/Design/Art_Direction.md § 6.12). CursedNodeVisual.cs puts it in the
// place of the node it was; TWBCurseHewn.hlsl says what it is made of.
//
// It grows out of the node from the heart outward (_Grown) and falls to pieces
// when it is destroyed (_Broken): those two change on a copy of the material,
// so a node that only stands there shares one with all the others.
// The heart (_Heart 1) floats and turns. All of them beat to one pulse, which
// runs over the map as a wave: neighbours beat nearly together.
Shader "TWB/Curse/Node"
{
    Properties
    {
        [MainColor] _BaseColor("Tint (lighter under the cursor)", Color) = (1, 1, 1, 1)
        _Ink("Crystal, In The Deep", Color) = (0.15, 0.09, 0.25, 1)
        _Violet("Crystal, In The Shade", Color) = (0.40, 0.23, 0.58, 1)
        _Green("Crystal, With Light In It", Color) = (0.50, 0.64, 0.47, 1)
        _Pale("Crystal, On The Cut", Color) = (0.85, 0.91, 0.81, 1)
        [HDR] _Light("The Heart's Light", Color) = (0.81, 0.24, 0.98, 1)
        _Keeps("How Much It Keeps Of What It Was", Range(0, 1)) = 0.72
        _SunShare("The Match's Sun On It", Range(0, 2)) = 0.55
        _SkyShare("The Match's Sky On It", Range(0, 8)) = 5.0
        _Through("How Far The Sun Gets Round It", Range(0, 1)) = 0.4
        _Rich("How Rich Its Colours Are (the grade adds to it)", Range(0, 1.5)) = 0.78
        [Toggle] _Heart("The Heart Itself", Float) = 0
        _Grown("How Far It Has Grown", Range(0, 1)) = 1
        _Broken("Seconds Since It Broke (0: it has not)", Float) = 0
        _Charge("How Hard It Burns", Range(0, 1)) = 0
        _Foot("Height Of The Ground In Its Own Space (m)", Float) = 0
    }

    HLSLINCLUDE
    #include "../Savannah/TWBSavannahLit.hlsl"
    #include "TWBCurseHewn.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        half4 _Ink;
        half4 _Violet;
        half4 _Green;
        half4 _Pale;
        half4 _Light;
        half _Keeps;
        half _SunShare;
        half _SkyShare;
        half _Through;
        half _Rich;
        half _Heart;
        float _Grown;
        float _Broken;
        half _Charge;
        float _Foot;
    CBUFFER_END

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float4 paint      : COLOR;
        float2 cut        : TEXCOORD0;
        float2 rootXY     : TEXCOORD1;
        float2 rootZ      : TEXCOORD2;
        float2 was        : TEXCOORD3;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 positionWS : TEXCOORD0;                     // w: fog
        float3 normalWS   : TEXCOORD1;
        float3 glass      : TEXCOORD2;                     // the point in the crystal's own space; no two pieces have the same planes within
        float4 paint      : TEXCOORD3;
        float edge        : TEXCOORD4;
        nointerpolation float2 piece : TEXCOORD5;          // metres from the facet's middle to its edge, the pulse's phase here
        nointerpolation half4 old : TEXCOORD6;             // what it was
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // The wave the pulse runs over the map in: 15 m from beat to beat.
    float Phase(float3 pivot) { return dot(pivot.xz, float2(0.35, 0.22)); }

    void Place(Attributes v, out float3 at, out float3 n)
    {
        float3 root = float3(v.rootXY, v.rootZ.x), p = v.positionOS.xyz, up = TransformObjectToWorldDir(float3(0.0, 1.0, 0.0));
        n = v.normalOS;
        if (_Heart > 0.5)
        {
            // It comes last of all, and then never rests.
            float phase = Phase(TWBS_Pivot()), size = smoothstep(0.70, 1.0, _Grown), turn = _Time.y * 0.5 + phase;
            float3 lift = float3(0.0, 0.07 * sin(_Time.y * 1.5 + phase), 0.0), axis = float3(0.0, 1.0, 0.0);
            p = TWBCH_Turned(p, axis, turn) * size + lift;
            root = TWBCH_Turned(root, axis, turn) * size + lift;
            n = TWBCH_Turned(n, axis, turn);
        }
        else p = lerp(root, p, TWBCH_Grown(_Grown, v.rootZ.y));
        at = TransformObjectToWorld(p);
        n = TransformObjectToWorldNormal(n);
        if (_Broken > 0.0) TWBCH_Break(at, n, TransformObjectToWorld(root), float3(v.rootXY, v.rootZ.x) * 9.0 + TWBS_Pivot(), _Broken, TransformObjectToWorld(float3(0.0, _Foot, 0.0)), up);
    }

    Varyings NodeVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 p;
        Place(v, p, o.normalWS);
        o.positionCS = TransformWorldToHClip(p);
        o.positionWS = float4(p, ComputeFogFactor(o.positionCS.z));
        o.glass = v.positionOS.xyz + float3(v.rootXY, v.rootZ.x) * 0.37;
        o.paint = v.paint;
        o.edge = v.cut.x;
        o.piece = float2(v.cut.y, Phase(TWBS_Pivot()));
        o.old = TWBCH_Was(v.was);
        return o;
    }

    Varyings NodeShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        float3 p;
        Place(v, p, o.normalWS);
        o.positionCS = TWBS_ShadowClip(p, o.normalWS);
        return o;
    }

    // Leaves and torn rock are open: whichever side one sees is the outside.
    float3 Facing(Varyings i, float3 view)
    {
        float3 n = normalize(i.normalWS);
        return dot(n, view) < 0.0 ? -n : n;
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
            #pragma vertex NodeVertex
            #pragma fragment NodeFragment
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

            void NodeFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS.xyz, view = GetWorldSpaceNormalizeViewDir(p), n = Facing(i, view), colour;
                float beat = 0.86 + 0.14 * sin(_Time.y * 2.6 + i.piece.y);
                if (_Heart > 0.5) colour = TWBCH_Heart(n, view, i.glass, beat, _Charge, _Light.rgb);
                else
                {
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(p);
                #else
                    float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
                #endif
                    Light sun = GetMainLight(shadowCoord, p, half4(1.0, 1.0, 1.0, 1.0));
                    TWBCHLight l;
                    l.toSun = sun.direction;
                    l.sun = sun.color * (sun.distanceAttenuation * _SunShare);
                    l.shadow = sun.shadowAttenuation;
                    l.sky = TWBCH_Sky(SampleSH(half3(0.0, 1.0, 0.0)), true) * _SkyShare;
                    l.low = TWBCH_Sky(SampleSH(half3(0.0, -1.0, 0.0)), false) * _SkyShare;
                    l.more = MoreLight(p, i.positionCS, n) * _SunShare;
                    TWBCHColours k;
                    k.ink = _Ink.rgb;
                    k.violet = _Violet.rgb;
                    k.green = _Green.rgb;
                    k.pale = _Pale.rgb;
                    k.heart = _Light.rgb;
                    k.keeps = _Keeps;
                    k.through = _Through;
                    k.rich = _Rich;
                    float within = TWBCH_Within(i.glass, TransformWorldToObjectDir(refract(-view, n, 0.66), false));
                    float charge = _Charge + 0.15 * sin(_Time.y * 1.4 + i.piece.y);
                    colour = TWBCH_Crystal(n, view, i.paint, within, (1.0 - saturate(i.edge)) * i.piece.x, i.old, beat, charge, l, k);
                }
                outColour = half4(MixFog(colour * _BaseColor.rgb, InitializeInputDataFog(float4(p, 1.0), i.positionWS.w)), 1.0);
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

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex NodeShadowVertex
            #pragma fragment NodeShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            half4 NodeShadowFragment(Varyings i) : SV_Target { return 0; }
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
            #pragma vertex NodeVertex
            #pragma fragment NodeDepthFragment
            #pragma multi_compile_instancing

            half NodeDepthFragment(Varyings i) : SV_Target { return i.positionCS.z; }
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
            #pragma vertex NodeVertex
            #pragma fragment NodeDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            void NodeDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                outNormalWS = TWBS_PackNormal(Facing(i, GetWorldSpaceNormalizeViewDir(i.positionWS.xyz)));
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
