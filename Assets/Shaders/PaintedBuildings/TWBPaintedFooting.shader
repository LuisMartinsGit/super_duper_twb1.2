// TWBPaintedFooting.shader
// The ground round a painted building (docs/Design/Art_Direction.md § 6.8): the
// land's own trodden earth fading into the terrain, the shade the walls throw on
// it, and what a fire has burnt. A screen space decal (URP's DecalProjector) on
// the terrain alone, so it lies on every slope and never on what stands there.
Shader "TWB/Buildings/Painted Footing"
{
    Properties
    {
        [NoScaleOffset] _GroundMap("Metres From The Foot (r), Open To The Sky (g)", 2D) = "white" {}
        [NoScaleOffset] _NextMap("The Same In The Next State", 2D) = "white" {}
        _Between("Between The Two", Range(0, 1)) = 0
        [NoScaleOffset] _Brush("Brushwork And Grounds", 2DArray) = "" {}
        [NoScaleOffset] _BurntMap("Burnt Earth", 2D) = "black" {}
        _Trodden("Trodden", Range(0, 1)) = 1
        _Burnt("Burnt", Range(0, 1)) = 0
        _BurntSize("Size Of The Burnt Patch (1: a fortress's)", Vector) = (1, 1, 0, 0)
        _Land("Land", Float) = 1
        _Wet("Rain", Range(0, 1)) = 0
        _Place("Its Middle (world x, z)", Vector) = (0, 0, 0, 0)
        _Axes("To The Right And To The Back (world x, z each)", Vector) = (-1, 0, 0, -1)
        _Reach("How Far It Goes From The Middle (m)", Float) = 9
        _Walls("Where Its Walls End (to the right, to the back, m)", Vector) = (5, 5, 0, 0)
        _Fade("How Much Of It Is There", Range(0, 1)) = 1
        [HideInInspector] _DrawOrder("Draw Order", Int) = -25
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
            #pragma vertex FootingVertex
            #pragma fragment FootingFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _DECAL_LAYERS

            #include "../Citadel/TWBCitadelLook.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #ifdef _DECAL_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareRenderingLayerTexture.hlsl"
            #endif
            #include "TWBPaintedLands.hlsl"

            TEXTURE2D(_GroundMap);      SAMPLER(sampler_GroundMap);
            TEXTURE2D(_NextMap);
            TEXTURE2D(_BurntMap);       SAMPLER(sampler_BurntMap);
            TEXTURE2D_ARRAY(_Brush);    SAMPLER(sampler_Brush);

            CBUFFER_START(UnityPerMaterial)
                float4 _Place;
                float4 _Axes;
                float4 _BurntSize;
                float4 _Walls;
                float _Between;
                float _Trodden;
                float _Burnt;
                float _Land;
                float _Wet;
                float _Reach;
                float _Fade;
                float _DrawOrder;
            CBUFFER_END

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

            Varyings FootingVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS.xyz));
                return o;
            }

            // What is seen in the middle of a pixel: where it is, and whether it is ground.
            float3 FootingPlace(float2 at)
            {
                float2 pixel = at;
                TransformScreenUV(pixel, _ScreenSize.y);
                #if UNITY_REVERSED_Z
                float depth = LoadSceneDepth(pixel);
                #else
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, LoadSceneDepth(pixel));
                #endif
                return ComputeWorldSpacePosition(at * _ScreenSize.zw, depth, UNITY_MATRIX_I_VP);
            }
            #ifdef _DECAL_LAYERS
            bool FootingGround(float2 at, uint asked)
            {
                float2 pixel = at;
                TransformScreenUV(pixel, _ScreenSize.y);
                return (LoadSceneRenderingLayer(pixel) & asked) != 0;
            }
            #endif

            half4 FootingFragment(Varyings i) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float3 world = FootingPlace(i.positionCS.xy);
                #ifdef _DECAL_LAYERS
                uint asked = uint(UNITY_ACCESS_INSTANCED_PROP(Decal, _DecalLayerMaskFromDecal));
                UNITY_BRANCH if (!FootingGround(i.positionCS.xy, asked))
                {
                    // On the outline of its own walls a part of the pixel is ground all the same, and would shine through as a row
                    // of light specks. It is painted as the ground beside it; the stencil keeps the walls clean.
                    float2 e = world.xz - _Place.xy;
                    clip(0.3 - max(abs(dot(e, _Axes.xy)) - _Walls.x, abs(dot(e, _Axes.zw)) - _Walls.y));
                    const float2 beside[4] = { float2(0, 1), float2(0, -1), float2(1, 0), float2(-1, 0) };
                    int k = 0;
                    UNITY_LOOP while (k < 4 && !FootingGround(i.positionCS.xy + beside[k], asked)) k++;
                    clip(3.5 - k);
                    world = FootingPlace(i.positionCS.xy + beside[min(k, 3)]);
                }
                #endif
                float3 q = TransformWorldToObject(world);
                clip(0.5 - Max3(abs(q.x), abs(q.y), abs(q.z)));

                // In the building's own space: right, back.
                float2 d = world.xz - _Place.xy, p = float2(dot(d, _Axes.xy), dot(d, _Axes.zw));
                float4x4 frame = UNITY_ACCESS_INSTANCED_PROP(Decal, _NormalToWorld);
                half stays = saturate(frame[0][3]) * _Fade * (1.0h - smoothstep(0.02h, 0.30h, TWBC_ReachAt(world.xz)));
                clip(stays - 0.004h);

                // How open to the sky: the picture is 32 m wide; what the decal does not reach is plain.
                float2 wide = (p + 16.0) / 32.0;
                half open = lerp(SAMPLE_TEXTURE2D_LOD(_GroundMap, sampler_GroundMap, wide, 0).g, SAMPLE_TEXTURE2D_LOD(_NextMap, sampler_GroundMap, wide, 0).g, _Between);
                open = lerp(1.0h, open, stays * (1.0h - smoothstep(_Reach - 1.6, _Reach, Max3(abs(p.x), abs(p.y), 0.0))));

                // Trodden round the foot, its rim torn up by the brush.
                int land = clamp(int(_Land + 0.5), 0, 4);
                half trodden = 0.0h, burnt = 0.0h;
                float3 earth = 0.0, ash = 0.0;
                float eye = LinearEyeDepth(world, UNITY_MATRIX_V), metres = 2.0 * eye / max(abs(UNITY_MATRIX_P._m11) * _ScreenSize.y, 1.0);
                UNITY_BRANCH if (max(abs(p.x), abs(p.y)) < 7.98)
                {
                    float2 near = p / 16.0 + 0.5;
                    float away = SAMPLE_TEXTURE2D_LOD(_GroundMap, sampler_GroundMap, near, 0).r * 3.0;
                    float k = 0.55 * TWBS_Noise(p / 0.9 + 5.0) + 0.30 * TWBS_Noise(p / 0.38 + 11.0) + 0.15 * TWBS_Noise(p / 0.16);
                    float r = saturate((1.5 * (0.35 + 1.15 * k) - away) / 0.825);
                    trodden = r * r * (3.0 - 2.0 * r) * 0.85 * _Trodden * stays;
                    float4 yard = TWBPB_Yard[land];
                    earth = SAMPLE_TEXTURE2D_ARRAY_LOD(_Brush, sampler_Brush, float2(p.x, p.y) / yard.w, TWBPB_Slices[land].z, max(0.0, log2(metres * 512.0 / yard.w))).rgb * yard.rgb;
                    float2 patch_ = p / (16.0 * max(_BurntSize.xy, 0.01)) + 0.5;
                    half4 b = SAMPLE_TEXTURE2D_LOD(_BurntMap, sampler_BurntMap, float2(patch_.x, 1.0 - patch_.y), 0);
                    burnt = Max3(abs(patch_.x - 0.5), abs(patch_.y - 0.5), 0.0) < 0.5 ? b.a * _Burnt * stays : 0.0;
                    ash = b.rgb;
                }
                half cover = 1.0h - (1.0h - trodden) * (1.0h - burnt);
                float3 albedo = earth * trodden * (1.0h - burnt) + ash * burnt;
                albedo *= 1.0 - 0.40 * _Wet;

                // Lit as the ground is; what shows through it only takes the shade.
                half3 n = normalize(float3(frame[0][2], frame[1][2], frame[2][2]));
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                Light sun = GetMainLight(TransformWorldToShadowCoord(world), world, half4(1, 1, 1, 1));
                #else
                Light sun = GetMainLight();
                #endif
                float3 direct = sun.color * (saturate(dot(n, sun.direction)) * sun.shadowAttenuation * sun.distanceAttenuation), sky = SampleSH(n);
                float3 here = direct * (1.0 - 0.22 * (1.0 - open)) + sky * (0.30 + 0.70 * open), whole = direct + sky;
                half shade = saturate(dot(here, half3(0.33h, 0.34h, 0.33h)) / max(dot(whole, half3(0.33h, 0.34h, 0.33h)), 1e-4));
                half alpha = 1.0h - (1.0h - cover) * shade;
                clip(alpha - 0.004h);
                float3 c = albedo * 0.96 * here;
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                half clear = ComputeFogIntensity(InitializeInputDataFog(float4(world, 1.0), 0.0h));
                c = c * clear + unity_FogColor.rgb * (1.0h - clear) * cover;
                #endif
                return half4(max(c, 0.0), alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
