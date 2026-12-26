// TWBSkillGround.shader
// The circles the unit skills draw on the ground (docs/Design/Art_Direction.md
// § 6.11), out of one sheet (tools/blender/unit_skills/marks.py). A screen space
// decal on the terrain (URP's DecalProjector), so it goes over every slope and
// never over what stands there. What URP would take for the tiling and the offset of
// a texture tells this which of the four drawings it is, how it is turned, how much
// of it is drawn and how much is filled: so all of them share one material, and are
// drawn together.
Shader "TWB/Skills/Ground"
{
    Properties
    {
        [NoScaleOffset] _Marks("The Four Drawings: Lines, Their Light, What Fills", 2D) = "black" {}
        _Neon("Its Light (linear)", Vector) = (0.03, 0.34, 1.35, 0)
        _Core("Its Light Where There Is Most (linear)", Vector) = (0.45, 1.15, 2.0, 0)
        _Body("Its Colour Over Bright Ground (linear)", Vector) = (0.004, 0.10, 0.52, 0)
        _Bright("Lines, Their Light, What Is Filled, How Much It Covers", Vector) = (1.15, 0.6, 0.30, 0.80)
        [HideInInspector] _DrawOrder("Draw Order", Int) = 6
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
            #pragma vertex GroundVertex
            #pragma fragment GroundFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _DECAL_LAYERS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #ifdef _DECAL_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareRenderingLayerTexture.hlsl"
            #endif
            #include "TWBSkillLook.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Neon;
                float4 _Core;
                float4 _Body;
                float4 _Bright;
                float _DrawOrder;
            CBUFFER_END
            TEXTURE2D(_Marks);
            SAMPLER(sampler_Marks);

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
            };

            Varyings GroundVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS.xyz));
                return o;
            }

            half4 GroundFragment(Varyings i) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(i);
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
                float there = saturate(frame[0][3]);
                float4 own = frame[3];                      // which drawing (0..3), how far it is turned, how much is filled, how much is drawn
                float2 p = q.xz * 2.0, way;
                float r = length(p);
                clip(1.0 - r);

                // As blurred as a pixel is wide on the ground: the derivatives leap where the ground does.
                float metres = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));
                float wide = SkillPixel(world) / max(0.30, GetWorldSpaceNormalizeViewDir(world).y) / max(metres, 0.01);
                sincos(own.y, way.y, way.x);
                float2 t = float2(p.x * way.x - p.y * way.y, p.x * way.y + p.y * way.x);
                float which = floor(own.x + 0.5);
                float2 uv = (t * 0.4995 + 0.5 + float2(fmod(which, 2.0), floor(which * 0.5))) * 0.5;
                float3 s = SAMPLE_TEXTURE2D_LOD(_Marks, sampler_Marks, uv, log2(max(wide * 1024.0, 1.0)) - 0.35).rgb;

                // It is drawn in six strokes at once, round the middle; and then it fills, from the middle to the rim.
                float turn = frac(atan2(t.y, t.x) * (6.0 / TWO_PI)), pen = saturate((own.w * 1.12 - turn) * 9.0), fills = 0.0, front = 0.0;
                if (own.z > 0.0)
                {
                    float at = own.z * 0.955;
                    fills = 1.0 - smoothstep(at - 0.03, at, r);
                    front = exp(-abs(r - at) / 0.03) * (1.0 - smoothstep(0.93, 1.0, own.z));
                }
                float light = (s.r * _Bright.x + s.g * _Bright.y) * pen + fills * (_Bright.z * (0.45 + 0.55 * r)) + front * 0.8;
                light += s.r * exp(-pow(abs(turn - own.w * 1.12), 2.0) * 90.0) * step(own.w, 0.99) * 1.5;
                light *= there;
                clip(light - 0.004);
                return SkillLit(light, _Bright.w * saturate(s.r + 0.5 * s.g * pen + 0.8 * fills) * there, _Neon.rgb, _Core.rgb, _Body.rgb);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
