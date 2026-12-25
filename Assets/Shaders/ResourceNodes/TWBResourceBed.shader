// TWBResourceBed.shader
// The ground a resource node stands on: tilled soil round a field, rust round
// iron, the seam's light in the cracks round veilstone (docs/Design/
// Art_Direction.md § 6.7). A screen space decal (URP's DecalProjector) on the
// terrain alone, so it lies on every slope and never on what stands there.
//
// The sheet holds soil already times its cover, and is laid over the ground
// with what the cover leaves of it. It is lit as the ground is and wears the
// map's own paint; where the curse has come, its crystal lies over it.
Shader "TWB/ResourceNodes/Bed"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap("Soil Times Cover", 2D) = "black" {}
        [NoScaleOffset] _ShapeMap("Tilt (rg), Light (b), Cover (a)", 2D) = "black" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        _Paint("Ground Paint Where The Map Has None", Vector) = (0.87, 0.89, 0.82, 0)
        [HDR] _Glow("Colour Of The Seams Light", Color) = (0, 0, 0, 0)
        [Header(Weather)]
        [NoScaleOffset] _WeatherMap("Soil In This Weather", 2D) = "black" {}
        [NoScaleOffset] _ArrivalMap("When It Arrives (r) And The Light Left (g)", 2D) = "black" {}
        _Weather("How Far It Has Come", Range(0, 1)) = 0
        [HideInInspector] _DrawOrder("Draw Order", Int) = -20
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

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex BedVertex
            #pragma fragment BedFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _DECAL_LAYERS

            #include "../Citadel/TWBCitadelLook.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #ifdef _DECAL_LAYERS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareRenderingLayerTexture.hlsl"
            #endif
            #include "TWBResourceWeather.hlsl"

            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
            TEXTURE2D(_ShapeMap);
            TEXTURE2D(_WeatherMap);
            TEXTURE2D(_ArrivalMap);
            float _TWBGroundPaintOn;           // TerrainLook

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_TexelSize;
                float4 _ShapeMap_TexelSize;
                float4 _WeatherMap_TexelSize;
                float4 _ArrivalMap_TexelSize;
                half4 _Tint;
                half4 _Paint;
                half4 _Glow;
                half _Weather;
                float _DrawOrder;
            CBUFFER_END

            // Given to every projector by URP (ShaderVariablesDecal.hlsl): its axes, and in
            // the last row and column how far it has faded and which part of the sheet it shows.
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

            Varyings BedVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS.xyz));
                return o;
            }

            // Which mip a sheet of so many texels a metre is read at. From the distance, not from the
            // neighbouring pixels: those may lie on a rock before the ground, and leave a seam round it.
            float Mip(float metresPerPixel, float texelsPerMetre)
            {
                return max(0.0, log2(metresPerPixel * texelsPerMetre));
            }

            half4 BedFragment(Varyings i) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                float2 pixel = i.positionCS.xy;
                TransformScreenUV(pixel, _ScreenSize.y);
                #ifdef _DECAL_LAYERS
                uint lies = LoadSceneRenderingLayer(pixel);
                uint asked = uint(UNITY_ACCESS_INSTANCED_PROP(Decal, _DecalLayerMaskFromDecal));
                clip((lies & asked) - 0.1);
                #endif
                #if UNITY_REVERSED_Z
                float depth = LoadSceneDepth(pixel);
                #else
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, LoadSceneDepth(pixel));
                #endif
                float3 p = ComputeWorldSpacePosition(i.positionCS.xy * _ScreenSize.zw, depth, UNITY_MATRIX_I_VP);
                float3 q = TransformWorldToObject(p);
                clip(0.5 - Max3(abs(q.x), abs(q.y), abs(q.z)));

                float4x4 frame = UNITY_ACCESS_INSTANCED_PROP(Decal, _NormalToWorld);
                float2 part = float2(frame[3][0], frame[3][1]);
                float2 uv = (q.xz + 0.5) * part + float2(frame[3][2], frame[3][3]);
                half stays = saturate(frame[0][3]) * (1.0h - smoothstep(0.02h, 0.30h, TWBC_ReachAt(p.xz)));
                clip(stays - 0.004h);

                float3 across = float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20);
                float sheet = length(across) / max(abs(part.x), 0.01);                       // metres of the whole sheet
                float3 up = normalize(float3(frame[0][2], frame[1][2], frame[2][2]));
                float eye = LinearEyeDepth(p, UNITY_MATRIX_V);
                float metres = 2.0 * eye / max(abs(UNITY_MATRIX_P._m11) * _ScreenSize.y, 1.0);
                metres /= sqrt(max(abs(dot(GetWorldSpaceNormalizeViewDir(p), up)), 0.2));

                half4 shape = SAMPLE_TEXTURE2D_LOD(_ShapeMap, sampler_BaseMap, uv, Mip(metres, _ShapeMap_TexelSize.z / sheet));
                clip(max(shape.a, shape.b) - 0.004h);
                half3 soil = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv, Mip(metres, _BaseMap_TexelSize.z / sheet)).rgb;
                half shine = shape.b, level = 1.0h, amount = _Weather * _TWBNodeWeatherShare;
                UNITY_BRANCH if (amount > 0.0h)
                {
                    half2 when = SAMPLE_TEXTURE2D_LOD(_ArrivalMap, sampler_BaseMap, uv, Mip(metres, _ArrivalMap_TexelSize.z / sheet)).rg;
                    half there = Arrived(when.r, amount);
                    soil = lerp(soil, SAMPLE_TEXTURE2D_LOD(_WeatherMap, sampler_BaseMap, uv, Mip(metres, _WeatherMap_TexelSize.z / sheet)).rgb, there);
                    shine = lerp(shine, when.g, there);
                    level = 1.0h - 0.5h * there;
                }

                half3 paint = _Paint.rgb;
                UNITY_BRANCH if (_TWBGroundPaintOn > 0.0) paint = SAMPLE_TEXTURE2D_LOD(_TWBGroundPaint, sampler_LinearClamp, TWBS_MapUV(p.xz), 0).rgb * 2.0h;
                soil *= paint * _Tint.rgb * stays;
                half cover = shape.a * stays;

                half2 tilt = (shape.rg * 2.0h - 1.0h) * level * (half2)sign(part);
                half3 n = normalize(mul((float3x3)frame, float3(tilt, sqrt(saturate(1.0h - dot(tilt, tilt))))));
                half3 melt = TWBLavaGlow(TWBS_MapUV(p.xz), p, n, 1.15h, soil);
                half4 c = TWBS_Shade(p, i.positionCS, n, soil, 0.0h, 0.0h, 0.0h);
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                // The fog came whole; only as much of it as there is soil may stay.
                c.rgb -= unity_FogColor.rgb * (1.0h - ComputeFogIntensity(InitializeInputDataFog(float4(p, 1.0), 0.0h))) * (1.0h - cover);
                #endif
                c.rgb += melt * cover + shine * stays * _Glow.rgb;
                return half4(max(c.rgb, 0.0h), cover);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
