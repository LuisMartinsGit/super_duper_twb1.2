// TWBWardPulseWater.shader
// The pulse of a Litharch's ward on water (docs/Design/Art_Direction.md § 6.8).
// The decal (TWBWardPulse.shader) lies on the bed; what there is of the wave on
// top, and the light of the wall on the curse that has sealed the water, is drawn
// here: on a flat sheet just over the surface, weighed as if it lay a little nearer the
// eye, so that it goes over the crystal on the water as well. WardPulseVfx puts it
// there, and only where there is water in the ward's circle.
Shader "TWB/Wards/Pulse On Water"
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
        // Right after the water and the crystal on it (Curse Layer Water.mat). What stands out of the water hides it.
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-18" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        Pass
        {
            Name "PulseOnWater"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex PulseVertex
            #pragma fragment PulseFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "TWBWardPulse.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings PulseVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                float4 nearer = TransformWorldToHClip(o.positionWS + 0.8 * GetWorldSpaceNormalizeViewDir(o.positionWS));
                o.positionCS.z = nearer.z / nearer.w * o.positionCS.w;
                return o;
            }

            // Metres of water under a place on it.
            float Deep(float3 world, float2 pixel)
            {
                if (_TWBCurseState.x > 0.5) return world.y - TWBC_GroundAt(world.xz);
                TransformScreenUV(pixel, _ScreenSize.y);
                float under = LinearEyeDepth(LoadSceneDepth(pixel), _ZBufferParams) - LinearEyeDepth(world, UNITY_MATRIX_V);
                return under * GetWorldSpaceNormalizeViewDir(world).y;
            }

            half4 PulseFragment(Varyings i) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 world = i.positionWS;
                // The crystal on the water is this high where it is whole, and is seen in front of the water it hides.
                float3 toEye = GetWorldSpaceNormalizeViewDir(world);
                world.xz += toEye.xz / max(toEye.y, 0.3) * 0.16 * smoothstep(0.0, 1.0, TWBC_FieldAt(world.xz).x);
                clip(WardEnds() - length(world.xz - _Place.xz));
                // At the water's edge one still sees the decal through it.
                float there = _Shape.w * smoothstep(0.05, 0.45, Deep(world, i.positionCS.xy));
                clip(there - 0.004);
                float2 s = WardPulseAt(world);
                clip(max(s.x, s.y) - 0.004);
                return WardPulseLit(s, _Light.rgb, float3(0.0, 1.0, 0.0), world, there);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
