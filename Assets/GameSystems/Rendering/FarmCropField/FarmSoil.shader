// FarmSoil.shader
// The ground of an Alanthor Farm's field (docs/Design/Age_1_Alanthor.md § The
// Farm, "The field's look"): the land's own earth in ridges, and the four stone
// channels that lead the mill's water from its sluices out to the rim. They part
// the field in four plots; each plot's ridges run away from the channel that
// feeds it, and near the water their furrows are wet.
//
// Painted (tools/blender/farm_fields/soil.py), as one picture of eight ridges a
// metre apart that repeats. FarmCropField lays it over the terrain on a mesh that
// follows the slopes; the mesh's alpha says where the ground is free. The edge
// breaks along clods, as the maps' own grounds do. Roads fade it out, so a road
// through the field keeps its own look; a channel goes under them, but across
// the Farm's own paving it lies open.
//
// Drawn straight after the terrain and blended into it, before anything stands
// on it: so it joins every edge smoothly, and rings and borders (decals) lie
// over it as over the terrain. Writes no depth and needs no depth passes.

Shader "TheWaningBorder/FarmSoil"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap("Earth In Ridges", 2D) = "gray" {}
        [NoScaleOffset] _ShapeMap("Its Tilt (rg) And Height (b)", 2D) = "gray" {}
        _Paint("Ground Paint Where The Map Has None", Vector) = (0.87, 0.89, 0.82, 0)
        [NoScaleOffset] _KerbMap("Channel: The Kerb", 2D) = "gray" {}
        [NoScaleOffset] _KerbShapeMap("Channel: Tilt (rg), Water (b), All Of It (a)", 2D) = "black" {}
        _Stone("Stone Of This Land", Vector) = (1, 1, 1, 0)
        [Header(Weather)]
        [NoScaleOffset] _WeatherMap("What Lies On It (rgb), How Much It Hides (a)", 2D) = "black" {}
        _Weather("How Far It Has Come", Range(0, 1)) = 0
    }

    SubShader
    {
        // After the terrain (Geometry-100), before whatever stands on it.
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry-90" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend 0 SrcAlpha OneMinusSrcAlpha, Zero One
            Blend 1 One Zero
            ZWrite Off
            Cull Back
            Offset -2, -2

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex SoilVertex
            #pragma fragment SoilFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog

            #include "Assets/Shaders/Citadel/TWBCitadelLook.hlsl"
            #include "Assets/Shaders/ResourceNodes/TWBResourceWeather.hlsl"

            #define TILE 8.0                   // metres of the soil's picture; the kerb's is 4 m long and 1 m wide
            #define KERB_IN 0.205              // half of the water
            #define KERB_OUT 0.365             // half of the channel

            TEXTURE2D(_BaseMap);      SAMPLER(sampler_BaseMap);
            TEXTURE2D(_ShapeMap);
            TEXTURE2D(_WeatherMap);
            TEXTURE2D(_KerbMap);      SAMPLER(sampler_KerbMap);
            TEXTURE2D(_KerbShapeMap);
            float _TWBGroundPaintOn;           // TerrainLook

            // RoadNetwork / InfluenceMaskTexture globals (Roads.md § 7): r how much road, b a plaza.
            TEXTURE2D(_TWB_RoadMask);
            float4 _TWB_MaskST;
            float  _TWB_RoadEnabled;

            CBUFFER_START(UnityPerMaterial)
                half4 _Paint;
                half4 _Stone;
                half _Weather;
            CBUFFER_END

            // From FarmCropField.asset, the same for every field; metres, in the Farm's own frame: x to its right, y to its back.
            float4 _TWBFieldPlan;              // the ring's radius, half of the Farm's paving, from a channel to the first ridge, from ridge to ridge
            float4 _TWBFieldSluices;           // the near pair of channels off the middle, the far pair, where a channel begins, how far before the rim it ends
            float4 _TWBFieldLook;              // zw: where the road mask clears it
            float4 _FieldFrame;                // xy: the Farm's middle (world xz), zw: to its right
            float _There;                      // 0: it has not come yet, or its Farm has fallen

            struct Attributes
            {
                float4 positionOS : POSITION;  // the world's
                float3 normalOS   : NORMAL;
                float4 colour     : COLOR;     // a: free ground
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 positionWS : TEXCOORD0; // w: fog
                float3 normalWS   : TEXCOORD1;
                half free         : TEXCOORD2;
            };

            Varyings SoilVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                o.positionCS = TransformWorldToHClip(v.positionOS.xyz);
                o.positionWS = float4(v.positionOS.xyz, ComputeFogFactor(o.positionCS.z));
                o.normalWS = v.normalOS;
                o.free = v.colour.a;
                return o;
            }

            void SoilFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                float3 world = i.positionWS.xyz;
                float2 d = world.xz - _FieldFrame.xy, right = _FieldFrame.zw, back = float2(-right.y, right.x);
                float2 p = float2(dot(d, right), dot(d, back)), px = ddx(p), py = ddy(p);
                float r = length(p), rough = TWBS_Noise(world.xz * 1.7) - 0.5;

                // ── the plot: front left, right, back right, left; the channels turn round the mill like the arms of a wheel
                float A = _TWBFieldSluices.x, B = _TWBFieldSluices.y;
                uint plot = p.x < A && p.y < A ? 0u : p.x >= A && p.y < B ? 1u : p.x >= B && p.y >= B ? 2u : 3u;
                bool turned = (plot & 1u) == 1u;
                float side = plot == 0u || plot == 3u ? -1.0 : 1.0;
                float2 along = turned ? float2(0.0, 1.0) : float2(1.0, 0.0), across = side * along.yx;
                float2 q = p - float2(plot < 2u ? A : B, plot == 1u || plot == 2u ? B : A);
                float2 uv = float2(dot(q, along) / TILE + plot * 0.37, ((dot(q, across) - _TWBFieldPlan.z) / _TWBFieldPlan.w + 0.5) / TILE);
                float2 dx = float2(dot(px, along), dot(px, across)) / TILE, dy = float2(dot(py, along), dot(py, across)) / TILE;
                half3 c = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, dx, dy).rgb;
                half3 shape = SAMPLE_TEXTURE2D_GRAD(_ShapeMap, sampler_BaseMap, uv, dx, dy).rgb;
                half2 lean = shape.rg * 2.0h - 1.0h;
                half2 tilt = (half2)along * lean.x + (half2)across * lean.y;
                half height = shape.b;

                half3 paint = _Paint.rgb;
                UNITY_BRANCH if (_TWBGroundPaintOn > 0.0) paint = SAMPLE_TEXTURE2D_LOD(_TWBGroundPaint, sampler_LinearClamp, TWBS_MapUV(world.xz), 0).rgb * 2.0h;
                c *= paint;

                // ── how much of it there is: it fills the low places of the ground first
                float free = smoothstep(0.15, 0.85, i.free);
                float w = smoothstep(_TWBFieldPlan.x + 0.15, _TWBFieldPlan.x - 0.95, r + rough * 0.9) * free;
                half cover = smoothstep(-0.22, 0.22, (height - 0.5) * 0.7 + w * 2.0 - 1.0) * smoothstep(0.0, 0.06, w);
                half road = 0.0h, plaza = 0.0h;
                if (_TWB_RoadEnabled > 0.5)
                {
                    half4 rm = SAMPLE_TEXTURE2D_LOD(_TWB_RoadMask, sampler_LinearClamp, world.xz * _TWB_MaskST.xy + _TWB_MaskST.zw, 0);
                    road = smoothstep(_TWBFieldLook.z, _TWBFieldLook.w, rm.r + rough * 0.12);
                    plaza = rm.b;
                }
                cover *= 1.0h - road;

                // ── the nearest channel: how far off its middle, how far out from the mill
                float4 off = p.xyxy - float4(A, A, B, B), reach = float4(-p.y, -p.x, p.y, p.x);
                float4 beside = abs(off) + step(reach, _TWBFieldSluices.z) * 1000.0;
                float s = min(min(beside.x, beside.y), min(beside.z, beside.w)), l = 0.0;
                float2 ds = 0.0, dl = 0.0;
                if (s < 900.0)
                {
                    bool upright = beside.x <= s || beside.z <= s;        // it runs front to back
                    float way = beside.x <= s || beside.y <= s ? -1.0 : 1.0;
                    l = way * (upright ? p.y : p.x);
                    s = upright ? (beside.x <= s ? off.x : off.z) : (beside.y <= s ? off.y : off.w);
                    dl = way * (upright ? float2(px.y, py.y) : float2(px.x, py.x));
                    ds = upright ? float2(px.x, py.x) : float2(px.y, py.y);
                }
                float away = abs(s), end = _TWBFieldPlan.x - _TWBFieldSluices.w - l;

                // ── wet furrows beside it
                half wet = smoothstep(3.2, 0.3, away) * smoothstep(0.62, 0.10, height) * step(0.0, end + 1.5);
                c *= lerp(half3(1.0h, 1.0h, 1.0h), half3(0.52h, 0.56h, 0.66h), wet * 0.8h);

                half amount = _Weather * _TWBNodeWeatherShare;
                UNITY_BRANCH if (amount > 0.0h)
                {
                    half4 lies = SAMPLE_TEXTURE2D_GRAD(_WeatherMap, sampler_BaseMap, uv, dx, dy);
                    c = lerp(c, lies.rgb * paint, lies.a * Arrived(1.0h - height, amount) * (1.0h - 0.7h * wet));
                }

                // ── the channel itself
                UNITY_BRANCH if (away < 0.5 && end > 0.0)
                {
                    // A stone lies across its end.
                    bool last = end < KERB_OUT - KERB_IN;
                    float2 k = last ? float2(s + 7.3, away < KERB_OUT ? KERB_OUT - end : 0.49) : float2(l, s);
                    float2 kx = last ? float2(ds.x, dl.x) : float2(dl.x, ds.x), ky = last ? float2(ds.y, dl.y) : float2(dl.y, ds.y);
                    k = float2(k.x * 0.25, k.y + 0.5); kx.x *= 0.25; ky.x *= 0.25;
                    half4 ks = SAMPLE_TEXTURE2D_GRAD(_KerbShapeMap, sampler_KerbMap, k, kx, ky);
                    half3 stone = SAMPLE_TEXTURE2D_GRAD(_KerbMap, sampler_KerbMap, k, kx, ky).rgb * _Stone.rgb;
                    stone = lerp(stone, half3(0.62h, 0.68h, 0.78h) * _Paint.rgb, 0.72h * Arrived(0.55h, amount));

                    float2 f = float2(l * 1.5 - _Time.y * 1.2, s * 8.0);
                    half run = TWBS_Noise(f) * 0.6 + TWBS_Noise(f * float2(2.1, 1.7) + float2(3.7 - _Time.y * 0.7, 3.7)) * 0.4;
                    half3 water = lerp(half3(0.016h, 0.062h, 0.088h), half3(0.034h, 0.140h, 0.190h), smoothstep(0.20h, 0.06h, away));
                    water = lerp(water, half3(0.135h, 0.330h, 0.400h), smoothstep(0.60h, 0.78h, run) * 0.55h);

                    bool home = max(abs(p.x), abs(p.y)) < _TWBFieldPlan.y + 0.3;             // the Farm's own paving
                    half shown = ks.a * free * (1.0h - road * (home ? 1.0h - smoothstep(0.3h, 0.7h, plaza) : 1.0h));
                    c = lerp(c, lerp(stone, water, ks.b), shown);
                    cover = max(cover, shown);
                    tilt *= 1.0h - shown;
                }

                cover *= _There * (1.0h - smoothstep(0.02h, 0.30h, TWBC_ReachAt(world.xz)));         // cursed ground is no field
                clip(cover - 0.004h);

                half3 n = normalize(half3(i.normalWS) + 0.9h * (tilt.x * half3(right.x, 0.0h, right.y) + tilt.y * half3(back.x, 0.0h, back.y)));
                half3 melt = TWBLavaGlow(TWBS_MapUV(world.xz), world, n, 1.15h, c);
                outColour = TWBS_Shade(world, i.positionCS, n, c, 0.0h, 0.0h, i.positionWS.w);
                outColour = half4(max(outColour.rgb + melt, 0.0h), cover);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
