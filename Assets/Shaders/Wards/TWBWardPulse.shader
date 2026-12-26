// TWBWardPulse.shader
// The pulse of a Litharch's ward on the ground (docs/Design/Art_Direction.md
// § 6.8; TWBWardLook.hlsl draws it): the wave that runs out to the edge of the
// ward's circle, the edge itself, the light about the ward's foot, and the light of
// the wall that stands against the curse (TWBWardWall.shader). A screen space decal
// (URP's DecalProjector) on the terrain and the crystal that lies on it, so it goes
// over every slope and never over what stands there. WardPulseVfx tells it the time.
Shader "TWB/Wards/Pulse"
{
    Properties
    {
        [Enum(Cleansing, 0, Healing, 1, Lookout, 2, Bounty, 3, Repair, 4)] _Kind("Which Ward", Float) = 0
        _Light("Its Light (linear)", Vector) = (1, 1, 1, 0)
        _Body("Its Colour (linear), How Much Snow Lies There", Vector) = (0.2, 0.2, 0.2, 0)
        _Place("Its Middle (world), Metres The Edge Of Its Circle Is Not There Yet", Vector) = (0, 0, 0, 0)
        _Shape("Radius, Half The Slab, How Bright The Edge Stands, How Much Of It Is There", Vector) = (15, 1, 0.2, 1)
        _Now("Seconds Since It Pulsed (less than 0: not yet), Light It Draws In, Strength, Metres Its Front Has Come (less than 0: by the seconds)", Vector) = (0.5, 0, 1, -1)
        _Push("Metres It Runs On Past The Circle, Metres The Wall Has Come, How Hard It Pushes, How High It Rears Up", Vector) = (0, 0, 0, 0)
        _Wall("The Wall (TWBWardWall.shader): How Bright It Stands, In w", Vector) = (0, 0, 0, 0)
        [HideInInspector] _DrawOrder("Draw Order", Int) = 5
    }

    SubShader
    {
        // Among the opaque things: the pass that draws the decals looks for them there.
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" "PreviewType" = "Plane" }

        // Found by its name (DecalProjector.IsValid) and drawn by its light mode (DecalScreenSpaceRenderPass).
        Pass
        {
            Name "DecalScreenSpaceProjector"
            Tags { "LightMode" = "DecalScreenSpaceProjector" }
            Cull Front
            ZTest Greater
            ZWrite Off
            Blend One OneMinusSrcAlpha, Zero One
            // Not on what a painted building covers, sample by sample (TWBPaintedBuilding.shader).
            Stencil { Ref 8 ReadMask 8 Comp NotEqual }

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PulseVertex
            #pragma fragment PulseFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _DECAL_LAYERS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #ifdef _DECAL_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareRenderingLayerTexture.hlsl"
            #endif
            #include "TWBWardPulse.hlsl"

            UNITY_INSTANCING_BUFFER_START(Decal)
            UNITY_DEFINE_INSTANCED_PROP(float4x4, _NormalToWorld)
            UNITY_DEFINE_INSTANCED_PROP(float, _DecalLayerMaskFromDecal)
            UNITY_INSTANCING_BUFFER_END(Decal)

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings PulseVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS.xyz));
                return o;
            }

            half4 PulseFragment(Varyings i) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float2 pixel = i.positionCS.xy;
                TransformScreenUV(pixel, _ScreenSize.y);
                #ifdef _DECAL_LAYERS
                uint asked = uint(UNITY_ACCESS_INSTANCED_PROP(Decal, _DecalLayerMaskFromDecal));
                clip((LoadSceneRenderingLayer(pixel) & asked) - 0.1);
                #endif
                #if UNITY_REVERSED_Z
                float depth = LoadSceneDepth(pixel);
                #else
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, LoadSceneDepth(pixel));
                #endif
                float3 world = ComputeWorldSpacePosition(i.positionCS.xy * _ScreenSize.zw, depth, UNITY_MATRIX_I_VP), q = TransformWorldToObject(world);
                clip(0.5 - Max3(abs(q.x), abs(q.y), abs(q.z)));

                float4x4 frame = UNITY_ACCESS_INSTANCED_PROP(Decal, _NormalToWorld);
                float there = saturate(frame[0][3]) * _Shape.w;
                clip(WardEnds() - length(world.xz - _Place.xz));
                float2 s = WardPulseAt(world);
                clip(max(s.x, s.y) - 0.004);

                return WardPulseLit(s, _Light.rgb, normalize(float3(frame[0][2], frame[1][2], frame[2][2])), world, there);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
