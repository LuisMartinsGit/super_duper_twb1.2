// TWBPaintedBuilding.shader
// A painted building (TWBPaintedBuilding.hlsl, docs/Design/Art_Direction.md § 6.8):
// standing, coming apart or going up. The table of its pieces is made with its
// mesh (PaintedBuildingImporter); the brushwork is the same for all of them.
Shader "TWB/Buildings/Painted"
{
    Properties
    {
        [MainColor] _BaseColor("Tint (see-through: a plan)", Color) = (1, 1, 1, 1)
        _StripeColor("Its Owner's Colour", Color) = (0.2, 0.549, 1, 1)
        [NoScaleOffset] _Pieces("The Table Of Its Pieces", 2D) = "black" {}
        [NoScaleOffset] _Brush("Brushwork And Grounds", 2DArray) = "" {}
        [NoScaleOffset] _Pictures("Woven, Carved And Flowing Things", 2DArray) = "" {}
        _Top("Painted From Dark To Light Over (m)", Float) = 9
        _LampCount("Lamps", Float) = 0
        [Header(Where it stands)]
        [Enum(Dry, 0, Forest, 1, Winter, 2, Volcano, 3, Savannah, 4)] _Land("Land", Float) = 1
        _Snow("Snow Over That", Range(0, 1)) = 0
        _Wet("Rain", Range(0, 1)) = 0
        _GroundPlane("The Ground Under It (rise to the right, to the back, height, given)", Vector) = (0, 0, 0, 0)
        _Clock("Added To The Clock", Float) = 0
        _Open("How Far Its Doors Are Open", Range(0, 1)) = 0
        _Bend("Along A Wall (turn per metre, stretch, ground left, ground right)", Vector) = (0, 0, 0, 0)
        _Gaps("What Is Left Out Of It (sixteen numbers in each)", Vector) = (0, 0, 0, 0)
        _Beat("The Pulse Of A Ward (height, half as wide, light in the crystals, more of all other light)", Vector) = (0, 1, 0, 0)

        [HideInInspector] [NoScaleOffset] _Live("Now", 2D) = "black" {}
        [HideInInspector] [NoScaleOffset] _Pose("Tracks", 2D) = "black" {}
        [HideInInspector] [NoScaleOffset] _Plan("Plan", 2D) = "black" {}
        [HideInInspector] [NoScaleOffset] _Frames("Frames", 2D) = "black" {}

        // A level-up passes over it: the names of BuildingLitDissolve (BuildingDissolveTransition).
        [HideInInspector] _WaveOn("Wave", Float) = 0
        [HideInInspector] _DissolveAmount("Dissolve Amount", Float) = 0
        [HideInInspector] _Inverted("Inverted", Float) = 0
        [HideInInspector] _WaveOriginY("Wave Origin Y", Float) = 0
        [HideInInspector] _WaveSpan("Wave Span", Float) = 5
        [HideInInspector] _NoiseScale("Noise Scale", Float) = 4.5
        [HideInInspector] _NoiseStrength("Noise Strength", Float) = 0.3
        [HideInInspector] _AmountPad("Amount Pad", Float) = 0.25
        [HideInInspector] _SrcBlend("Src Blend", Float) = 1
        [HideInInspector] _DstBlend("Dst Blend", Float) = 0
        [HideInInspector] _ZWrite("Z Write", Float) = 1
        [Enum(Off, 0, Front, 1, Back, 2)] _Cull("Leaves Out", Float) = 2
    }

    HLSLINCLUDE
    #pragma target 4.5
    #include "TWBPaintedBuilding.hlsl"
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend]
            ZWrite [_ZWrite]
            Cull [_Cull]
            // The ground's own paint (TWBPaintedFooting.shader) leaves out what is covered here.
            Stencil { Ref 8 WriteMask 8 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex PB_Vertex
            #pragma fragment PaintedFragment
            #pragma shader_feature_local _ _TWB_FALLING _TWB_CLOTH _TWB_RISING
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            void PaintedFragment(PBVaryings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                PB_Cut(i);
                outColour = PB_Shade(i);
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
            #pragma vertex PB_ShadowVertex
            #pragma fragment PaintedShadowFragment
            #pragma shader_feature_local _ _TWB_FALLING _TWB_CLOTH _TWB_RISING
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half4 PaintedShadowFragment(PBVaryings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                PB_Cut(i);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex PB_Vertex
            #pragma fragment PaintedDepthFragment
            #pragma shader_feature_local _ _TWB_FALLING _TWB_CLOTH _TWB_RISING
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half PaintedDepthFragment(PBVaryings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                PB_Cut(i);
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex PB_Vertex
            #pragma fragment PaintedDepthNormalsFragment
            #pragma shader_feature_local _ _TWB_FALLING _TWB_CLOTH _TWB_RISING
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            void PaintedDepthNormalsFragment(PBVaryings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                PB_Cut(i);
                float3 n = normalize(i.normalWS);
                outNormalWS = TWBS_PackNormal(dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)) < 0.0 ? -n : n);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
