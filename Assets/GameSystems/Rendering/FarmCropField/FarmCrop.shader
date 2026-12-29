// FarmCrop.shader
// What grows on an Alanthor Farm's field (docs/Design/Age_1_Alanthor.md § The
// Farm, "The field's look"). Drawn by FarmCropField with
// Graphics.RenderMeshPrimitives: one plant's mesh for hundreds of places, read
// from _CropInstances by SV_InstanceID. No object matrix is used.
//
// The plants are painted (Blender, tools/blender/farm_fields), ripe and green:
// lit like the resource nodes (../../../Shaders/ResourceNodes), of whose land
// they are, with the same weather over them. The mesh tells how it grows:
//   uv0       the painting
//   uv1, uv2.x  the joint: where this part hangs on its plant
//   uv2.y     when it begins to come, 0 as it is sown .. 1 ripe
//
// The vertex stage does the rest:
//   * growth: the plant rises from a sprout; ears, heads and fruit swell out of
//     their joints late. The fragment turns green to ripe, patch by patch.
//   * roads: nothing stands on a road (the road mask), shorter on its rim. On
//     cursed ground nothing stands either, and it stops short of the edge, so
//     the line where the damage starts is never hidden (as the tall grass).
//   * wind: every plant tips over its root as the gusts pass.
//   * feet: round a unit it lies flat, away from it (FarmCropField.Feet.cs).

Shader "TheWaningBorder/FarmCrop"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap("Paint, Ripe", 2D) = "white" {}
        [NoScaleOffset] _YoungMap("Paint, Green", 2D) = "white" {}
        _Bounce("Light From The Ground On What Stands Upright", Vector) = (0.5, 0.4, 0.3, 0)
        _Lava("Light Of The Lava", Range(0, 3)) = 1.0
        [Header(Weather)]
        [NoScaleOffset] _WeatherMap("What Lies On It", 2D) = "white" {}
        [NoScaleOffset] _ArrivalMap("When It Arrives (r) And How Much It Hides (g)", 2D) = "black" {}
        _Weather("How Far It Has Come", Range(0, 1)) = 0
    }

    HLSLINCLUDE
    #include "Assets/Shaders/Citadel/TWBCitadelLook.hlsl"
    #include "Assets/Shaders/ResourceNodes/TWBResourceWeather.hlsl"

    struct CropInstance
    {
        float4 placeTurn;   // its foot on the terrain, and how far it is turned (rad)
        float4 nature;      // size, a number of its own 0..1, how much of the wind takes it, how much it lies flat under feet
    };
    StructuredBuffer<CropInstance> _CropInstances;
    float _First;                        // where this mesh's plants begin

    TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
    TEXTURE2D(_YoungMap);
    TEXTURE2D(_WeatherMap);
    TEXTURE2D(_ArrivalMap);
    TEXTURE2D(_FieldFeet);               // how trodden, over the field alone
    float4 _FieldFeetST;                 // xy: 1 / its size, zw: -its corner / size; x = 0: nobody walks there

    // RoadNetwork / InfluenceMaskTexture globals (Roads.md § 7).
    TEXTURE2D(_TWB_RoadMask);
    float4 _TWB_MaskST;
    float  _TWB_RoadEnabled;

    CBUFFER_START(UnityPerMaterial)
        half4 _Bounce;
        half _Lava;
        half _Weather;
    CBUFFER_END

    // From FarmCropField.asset, the same for every field.
    float4 _TWBFieldGrow;                // how high and how wide a sprout is (shares of the plant), growth at which the green turns, light at the foot of the rows
    float4 _TWBFieldWind;                // xy: downwind, z: how fast a gust travels, w: how wide it is
    float4 _TWBFieldSway;                // how far downwind the tip of a plant 1 m high rests, how far a gust tips it (deg), how much it trembles (deg)
    float4 _TWBFieldLook;                // brightness from plant to plant, light through the leaves, zw: where the road mask clears it
    float _Growth;
    float _There;                        // 0: it has not come yet, or its Farm has fallen

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float2 uv         : TEXCOORD0;
        float2 jointXY    : TEXCOORD1;
        float2 jointZLate : TEXCOORD2;
        uint instanceID   : SV_InstanceID;
    };

    // 1 where the ground lets a plant stand, 0 where it is taken.
    float Standing(float2 xz)
    {
        float taken = 0.0;
        if (_TWB_RoadEnabled > 0.5)
            taken = smoothstep(_TWBFieldLook.z, _TWBFieldLook.w, SAMPLE_TEXTURE2D_LOD(_TWB_RoadMask, sampler_LinearClamp, xz * _TWB_MaskST.xy + _TWB_MaskST.zw, 0).r);
        float4 curse = TWBC_FieldAt(xz);
        taken = max(taken, max(smoothstep(-1.55, -0.55, curse.x + TWBC_Chip(xz)), smoothstep(0.05, 0.20, curse.y)));
        return 1.0 - taken;
    }

    float FeetAt(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_FieldFeet, sampler_LinearClamp, uv, 0).r; }

    // How far it is trodden down (0..1), and the way out of the feet.
    float Trodden(float2 xz, out float2 away)
    {
        away = 0.0;
        if (_FieldFeetST.x <= 0.0) return 0.0;
        float2 uv = xz * _FieldFeetST.xy + _FieldFeetST.zw;
        float press = FeetAt(uv);
        if (press > 0.01)
        {
            float2 e = 0.5 * _FieldFeetST.xy;
            away = float2(FeetAt(uv - float2(e.x, 0.0)) - FeetAt(uv + float2(e.x, 0.0)),
                          FeetAt(uv - float2(0.0, e.y)) - FeetAt(uv + float2(0.0, e.y)));
            away *= min(4.0, 1.0 / max(length(away), 1e-3));
        }
        return press;
    }

    struct Plant
    {
        float3 positionWS;
        half3 normalWS;
        half height;                     // over its foot, metres
        half ripe;
        half seed;
    };

    float2 Turned(float2 v, float s, float c) { return float2(v.x * c - v.y * s, v.x * s + v.y * c); }

    Plant Grow(Attributes v)
    {
        CropInstance inst = _CropInstances[(uint)_First + v.instanceID];
        float3 foot = inst.placeTurn.xyz;
        float size = inst.nature.x, seed = inst.nature.y, windy = inst.nature.z, lies = inst.nature.w;

        // Each a little ahead of its neighbour or behind it, so the field is not of one height.
        float g = saturate(_Growth * (0.90 + 0.20 * seed));
        float tall = lerp(_TWBFieldGrow.x, 1.0, smoothstep(0.0, 0.85, g));
        float wide = lerp(_TWBFieldGrow.y, 1.0, smoothstep(0.0, 0.62, g));
        float3 joint = float3(v.jointXY, v.jointZLate.x), grown = float3(wide, tall, wide);
        float late = v.jointZLate.y;
        float3 part = v.positionOS.xyz - joint;
        part *= late <= 0.0 ? grown : (0.5 * (wide + tall) * smoothstep(late, late + 0.36, g)).xxx;
        float3 arm = (joint * grown + part) * (size * _There * Standing(foot.xz));

        float s, c;
        sincos(inst.placeTurn.w, s, c);
        arm.xz = Turned(arm.xz, s, c);
        float3 n = v.normalOS;
        n.xz = Turned(n.xz, s, c);

        // The wind has set it, and tips it over its root as the gusts pass.
        float2 dir = TWBS_WIND_DIR(normalize(_TWBFieldWind.xy + 1e-4));
        float gust = TWBS_Gust(foot.xz, dir, _Time.y, _TWBFieldWind.z, _TWBFieldWind.w);
        float beat = _Time.y * (2.1 + 1.9 * seed) + seed * 6.2831853;
        float flutter = _TWBFieldSway.z * (0.35 + 0.8 * gust);
        float down = radians(_TWBFieldSway.y * gust + flutter * sin(beat)) * windy, across = radians(flutter * 0.7 * cos(beat)) * windy;
        float h = max(arm.y, 0.0);
        arm.xz += dir * (h * (sin(down) + _TWBFieldSway.x * windy * h)) + float2(-dir.y, dir.x) * (h * sin(across));
        arm.y -= h * (1.0 - cos(down) * cos(across));

        // Under feet it lies down, away from them.
        float2 away;
        float laid = Trodden(foot.xz, away) * lies;
        if (laid > 0.0)
        {
            float a = laid * 1.35;
            arm.xz += away * (sin(a) * h);
            arm.y = arm.y > 0.0 ? arm.y * cos(a) : arm.y;
            n = normalize(lerp(n, float3(0.0, 1.0, 0.0), 0.6 * laid));
        }

        Plant o;
        o.positionWS = foot + arm;
        o.normalWS = n;
        o.height = h;
        // It ripens in patches; at the end all of it is ripe.
        float spot = TWBS_Noise(foot.xz * 0.35) - 0.5;
        o.ripe = saturate((g - _TWBFieldGrow.z) / max(1.0 - _TWBFieldGrow.z, 1e-3) + spot * 0.5 * (1.0 - smoothstep(0.85, 1.0, _Growth)) + smoothstep(0.93, 1.0, _Growth));
        o.seed = seed;
        return o;
    }

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float4 positionWS : TEXCOORD0;    // w: fog
        half3 normalWS    : TEXCOORD1;
        float2 uv         : TEXCOORD2;
        half3 nature      : TEXCOORD3;    // height, ripe, its own number
    };

    Varyings CropVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        Plant p = Grow(v);
        o.positionCS = TransformWorldToHClip(p.positionWS);
        o.positionWS = float4(p.positionWS, ComputeFogFactor(o.positionCS.z));
        o.normalWS = p.normalWS;
        o.uv = v.uv;
        o.nature = half3(p.height, p.ripe, p.seed);
        return o;
    }

    // For the pencil ink and SSAO: biased hard toward up, so that a field reads as one
    // surface and the ink does not scribble every stalk.
    Varyings CropNormalsVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        Plant p = Grow(v);
        o.positionCS = TransformWorldToHClip(p.positionWS);
        o.normalWS = lerp(p.normalWS, half3(0.0h, 1.0h, 0.0h), 0.75h);
        return o;
    }

    Varyings CropShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        Plant p = Grow(v);
        o.positionCS = TWBS_ShadowClip(p.positionWS, p.normalWS);
        return o;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex CropVertex
            #pragma fragment CropFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog

            void CropFragment(Varyings i, bool front : SV_IsFrontFace
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 p = i.positionWS.xyz;
                half3 n = normalize(front ? i.normalWS : -i.normalWS);      // a leaf is seen from both its sides
                half ripe = i.nature.y, seed = i.nature.z;

                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                UNITY_BRANCH if (_Growth < 1.0) c = lerp(SAMPLE_TEXTURE2D(_YoungMap, sampler_BaseMap, i.uv).rgb, c, ripe);
                c *= 1.0h + (seed - 0.5h) * 2.0h * _TWBFieldLook.x;
                c *= seed > 0.6h ? half3(1.05h, 1.0h, 0.92h) : half3(1.0h, 1.0h, 1.0h);

                half amount = _Weather * _TWBNodeWeatherShare;
                UNITY_BRANCH if (amount > 0.0h)
                {
                    half2 when = SAMPLE_TEXTURE2D(_ArrivalMap, sampler_BaseMap, i.uv).rg;
                    c = lerp(c, SAMPLE_TEXTURE2D(_WeatherMap, sampler_BaseMap, i.uv).rgb, when.g * Arrived(when.r, amount));
                }
                // Between the rows it is dark: the field has no other shade there.
                c *= lerp(_TWBFieldGrow.w, 1.0h, smoothstep(-0.02h, 0.55h, i.nature.x));

                half3 melt = TWBLavaGlow(TWBS_MapUV(p.xz), p, n, _Lava, c);
                outColour = TWBS_Shade(p, i.positionCS, n, c, 0.0h, _TWBFieldLook.y, i.positionWS.w);
                outColour.rgb += c * _Bounce.rgb * (1.0h - saturate(n.y)) + melt;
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
            #pragma target 4.5
            #pragma vertex CropShadowVertex
            #pragma fragment CropShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            half4 CropShadowFragment(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex CropVertex
            #pragma fragment CropDepthFragment

            half CropDepthFragment(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex CropNormalsVertex
            #pragma fragment CropDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            void CropDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                outNormalWS = TWBS_PackNormal(i.normalWS);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
