// TWBWardShards.shader
// The small crystals a Litharch's ward throws up as it pulses
// (docs/Design/Art_Direction.md § 6.8; TWBWardLook.hlsl says where each of them
// is). One mesh of plain crystals (WardPulseVfx) that the vertex shader moves,
// turns and shrinks by the clock of the pulse; nothing is simulated.
Shader "TWB/Wards/Shards"
{
    Properties
    {
        [Enum(Cleansing, 0, Healing, 1, Lookout, 2, Bounty, 3, Repair, 4)] _Kind("Which Ward", Float) = 0
        _Light("Its Light (linear)", Vector) = (1, 1, 1, 0)
        _Body("Its Colour (linear)", Vector) = (0.2, 0.2, 0.2, 0)
        _Place("The Foot Of The Ward (world), How High Its Crystal Is", Vector) = (0, 0, 0, 2)
        _Shape("Radius, -, How Much Of The Light They Carry", Vector) = (15, 1, 0.2, 1)
        _Now("Seconds Since It Pulsed (less than 0: not yet), Light It Draws In, Strength, Seconds Since It Paid", Vector) = (0.5, 0, 1, -1)
    }

    HLSLINCLUDE
    #pragma target 4.5
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
    #include "TWBWardLook.hlsl"

    CBUFFER_START(UnityPerMaterial)
        float4 _Light;
        float4 _Body;
        float4 _Place;
        float4 _Shape;
        float4 _Now;
        float _Kind;
    CBUFFER_END

    #define WARD_SHARDS 48
    float4 _Spots[WARD_SHARDS];                 // where each of them belongs: x, height of the ground there, z, from the foot of the ward

    struct Attributes
    {
        float3 positionOS : POSITION;           // of the plain crystal
        float3 normalOS   : NORMAL;
        float4 own        : TEXCOORD0;          // four numbers of its own
        float2 which      : TEXCOORD1;
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        float3 normalWS   : TEXCOORD1;
        float2 shine      : TEXCOORD2;          // y: fog
    };

    Varyings ShardVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        float3 p = v.positionOS, n = v.normalOS;
        uint i = uint(v.which.x + 0.5);
        float shine = WardShard(int(_Kind + 0.5), v.which.x, v.own, _Spots[min(i, WARD_SHARDS - 1u)].xyz, _Now.x, _Now.w, _Shape.x, _Place.w, _Now.z, p, n);
        if (shine < 0.0) { o.positionCS = float4(2.0, 2.0, 2.0, 1.0); return o; }
        o.positionWS = _Place.xyz + p;
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.normalWS = n;
        o.shine = float2(shine, ComputeFogFactor(o.positionCS.z));
        return o;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShardVertex
            #pragma fragment ShardFragment
            #pragma multi_compile_fog
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            void ShardFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 n = normalize(i.normalWS);
                Light sun = GetMainLight();
                // Bright where it looks up into the light it was thrown out of, deep below: it is crystal, not a spark.
                float3 c = _Body.rgb * 1.6 * (sun.color * saturate(dot(n, sun.direction)) + SampleSH(n)) + _Light.rgb * i.shine.x * _Shape.z * (0.5 + saturate(n.y));
                outColour = half4(MixFog(c, InitializeInputDataFog(float4(i.positionWS, 1.0), i.shine.y)), 1.0);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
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
            #pragma vertex ShardVertex
            #pragma fragment ShardDepthFragment
            half ShardDepthFragment(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShardVertex
            #pragma fragment ShardDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            void ShardDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 n = normalize(i.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n);
                outNormalWS = half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0.0);
            #else
                outNormalWS = half4(n, 0.0);
            #endif
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
