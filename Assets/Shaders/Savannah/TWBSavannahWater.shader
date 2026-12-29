// TWBSavannahWater.shader
// The water of every painted map (docs/Design/Sky_And_Weather.md § 6). One texture
// over the whole of it is the colour the map's water was painted in, a second one
// says how it moves (tools/maps/water_flow.py): _Kind tells whether that is a river's
// current, a sea's shore, or nothing but the shore of a pond.
//
// In a match it is living water (Water/TWBWater.hlsl). Outside of one, in the scene
// view and in the lobby's pictures, there is no sky to mirror and nothing behind it to
// see: it wears the painting then, pushed about a little by two drifting noises, as it
// did before 2026-12-28.
//
// Under the curse it stops and seals: the crystal shell lies on it as on the ground
// (Shaders/Curse). The WaterPlane keeps its level and wade rule; this is only what it
// wears.
Shader "TWB/Savannah/Water"
{
    Properties
    {
        [MainTexture] _Paint("Painted Water (RGB colour, A opacity)", 2D) = "white" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        _MapRect("Map Rect (x, z of the south-west corner, size x, size z)", Vector) = (-192, -96, 384, 192)

        [Header(In A Match)]
        [NoScaleOffset] _Flow("How It Moves (RG current, B shore, A white water or open sea)", 2D) = "gray" {}
        [Enum(Still, 0, River, 1, Sea, 2)] _Kind("What It Is", Float) = 0
        _Clear("How Far One Sees Into It (m)", Range(0.1, 6)) = 1.5
        _Shelf("Colour Of The Sea Past The Map, Over The Bank", Color) = (0.204, 0.380, 0.369, 1)
        _Open("And Out On The Open Sea", Color) = (0.150, 0.215, 0.262, 1)
        _Bed("Colour Of Its Bed There", Color) = (0.62, 0.53, 0.36, 1)
        _Mirrors("How Much It Mirrors: Seen From Above, From The Side", Vector) = (0.16, 0.85, 0, 0)
        _Bends("How Much It Bends What Lies In It", Range(0, 2)) = 0.6
        _Dances("Light Dancing On The Bed", Range(0, 2)) = 0.6
        _Sparkle("Sparks Of The Sun", Range(0, 4)) = 1.2
        _Foam("Foam", Range(0, 2)) = 1
        [HDR] _FoamColour("Colour Of The Foam", Color) = (0.86, 0.90, 0.88, 1)

        [Header(As A Painting)]
        _Drift("Paint Drift (m)", Range(0, 2)) = 0.55
        _DriftSize("Drift Size (m)", Float) = 6
        _DriftSpeed("Drift Speed", Range(0, 1)) = 0.16
        _Ripple("Ripple Strength", Range(0, 1)) = 0.10
        _Glint("Brushed Glints", Range(0, 1)) = 0.09
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex WaterVertex
            #pragma fragment WaterFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #define _SPECULARHIGHLIGHTS_OFF
            #define _ENVIRONMENTREFLECTIONS_OFF
            #include "TWBSavannahLit.hlsl"
            #include "../Curse/TWBCurseField.hlsl"
            #include "../Curse/TWBCurseGround.hlsl"
            #include "../Water/TWBWater.hlsl"
            #include "../Sky/TWBLand.hlsl"

            TEXTURE2D(_Paint);  SAMPLER(sampler_Paint);
            TEXTURE2D(_Flow);

            CBUFFER_START(UnityPerMaterial)
                float4 _Paint_ST;
                float4 _Paint_TexelSize;
                half4 _Tint;
                float4 _MapRect;
                half4 _FoamColour;
                half4 _Shelf;
                half4 _Open;
                half4 _Bed;
                float4 _Mirrors;
                float _Kind;
                float _Clear;
                float _Bends;
                float _Dances;
                float _Sparkle;
                float _Foam;
                float _Drift;
                float _DriftSize;
                float _DriftSpeed;
                float _Ripple;
                half _Glint;
            CBUFFER_END

            half4 PaintAt(float2 p, float coarser)
            {
                return SAMPLE_TEXTURE2D_LOD(_Paint, sampler_Paint, (p - _MapRect.xy) / max(_MapRect.zw, 1.0), TWBW_Lod(_Paint_TexelSize.z, max(_MapRect.z, 1.0)) + coarser);
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fog          : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings WaterVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // The painting, and the crystal over it where the curse has it.
            half4 Painted(Varyings i, TWBCShell shell, float3 toSun, float3 view)
            {
                float2 p = i.positionWS.xz;
                float t = _Time.y * _DriftSpeed, flows = 1.0 - shell.cursed;
                half4 paint = PaintAt(p + shell.bend + TWBS_WaterPush(p / max(_DriftSize, 0.1), t) * (_Drift * flows), 0.0);

                float e = 0.35;
                float r = TWBS_Ripples(p, _Time.y);
                float2 slope = float2(r - TWBS_Ripples(p + float2(e, 0.0), _Time.y), r - TWBS_Ripples(p + float2(0.0, e), _Time.y));
                half3 n = normalize(half3(slope.x * _Ripple, e, slope.y * _Ripple));
                float3 albedo = lerp(paint.rgb * _Tint.rgb, half3(0.92, 0.97, 0.90), TWBS_WaterGlint(p, _Time.y) * _Glint * paint.a * flows);

                float smoothness = 0.0, metallic = 0.0, occlusion = 1.0;
                float3 emission;
                float3 facet = TWBC_FacetNormal(shell, n);
                TWBC_Seal(shell, i.positionWS, facet, toSun, view, _Time.y, albedo, smoothness, metallic, occlusion, emission);
                float alpha = lerp(paint.a, max(paint.a, 0.96 * smoothstep(0.0, 0.10, paint.a)), shell.cursed) * _Tint.a;

                half4 c = TWBS_Shade(i.positionWS, i.positionCS, facet, albedo, smoothness, 0.0, i.fog);
                return half4(c.rgb + emission / max(alpha, 0.05), alpha);
            }

            half4 Living(Varyings i, float3 toSun, float3 view)
            {
                float3 at = i.positionWS;
                float2 p = at.xz, wind = _TWBWind.w > 0.5 ? _TWBWind.xy : float2(0.913, 0.408);
                float force = _TWBWind.w > 0.5 ? _TWBWind.z : 1.0, time = _Time.y;

                TWBWSurface s;
                if (_Kind > 1.5) s = TWBW_Sea(TEXTURE2D_ARGS(_Flow, sampler_LinearClamp), p, _MapRect, wind, force, time);
                else if (_Kind > 0.5)
                {
                    s = TWBW_River(TEXTURE2D_ARGS(_Flow, sampler_LinearClamp), p, _MapRect, time);
                    TWBWSurface breeze = TWBW_Still(p, wind, force, time);
                    s.slope += breeze.slope * 0.45;
                }
                else s = TWBW_Still(p, wind, force, time);
                if (_TWBWeather.x > 0.01) s.slope += TWBW_Rings(p, _TWBWeather.x, time) * 0.55;

                // The bed behind it. Close to the shore nothing is bent, so the shore stays where it is.
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float raw = TWBW_SceneRaw(uv);
                float3 bed = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP);
                float deep = max(at.y - bed.y, 0.0), eye;
                float2 bentUV = TWBW_ScreenOf(at + float3(s.slope.x, 0.0, s.slope.y) * (_Bends * min(deep, 1.6)), eye);
                float bentRaw = TWBW_SceneRaw(bentUV);
                float3 bent = ComputeWorldSpacePosition(bentUV, bentRaw, UNITY_MATRIX_I_VP);
                float2 seenUV = uv;
                float3 seen = bed;
                if (bent.y < at.y - 0.01 && all(bentUV > 0.0) && all(bentUV < 1.0)) { seenUV = bentUV; seen = bent; }
                float depth = max(at.y - seen.y, 0.0), way = distance(at, seen);
                half3 under = TWBW_SceneColour(seenUV);

                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(at);
                #else
                    float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
                #endif
                Light sun = GetMainLight(shadowCoord, at, half4(1.0, 1.0, 1.0, 1.0));
                float lit = sun.shadowAttenuation * sun.distanceAttenuation;
                float3 n = normalize(float3(-s.slope.x, 1.0, -s.slope.y));
                half3 sky = SampleSH(half3(0.0h, 1.0h, 0.0h));
                half3 falls = sun.color * (lit * saturate(toSun.y)) + sky;

                // What the painter made of it, without the strokes of foam: those are real now. A sea goes on
                // past the map as it is before its edge, and there is no bed under it any more: it goes down
                // a little before, or the map would end in a line.
                float2 centre = _MapRect.xy + _MapRect.zw * 0.5, over = abs(p - centre) - _MapRect.zw * 0.5;
                float outside = max(over.x, over.y), uneven = (TWBS_Noise(p * 0.10 + 5.0) - 0.5) * 9.0;
                half4 paint = PaintAt(centre + sign(p - centre) * (abs(p - centre) - 2.0 * max(over, 0.0)), 2.5 + clamp(outside * 0.35, 0.0, 4.5));
                float gone = _Kind > 1.5 ? smoothstep(-15.0, -1.0, outside + uneven) * smoothstep(0.35, 0.80, s.open) * smoothstep(0.6, 5.0, s.shore) : 0.0;
                // Nor is there a bed where one looks through its last metre and out past the edge.
                float2 past = abs(seen.xz - centre) - _MapRect.zw * 0.5;
                float none = max(step(0.0, outside), smoothstep(_Kind > 1.5 ? -5.0 : -1.5, _Kind > 1.5 ? 0.0 : 0.5, max(past.x, past.y)));
                if (_Kind > 1.5)
                {
                    // The bank before the map's edge goes on past it and down to where one sees no bed any more.
                    // Past a rim that is land there is nothing to go on with: the open sea at once.
                    float atRim = at.y - TWBLand_Height(clamp(p, _MapRect.xy + 1.0, _MapRect.xy + _MapRect.zw - 1.0));
                    float down = max(atRim, 0.0) + max(outside + uneven * 0.12, 0.0) * 0.34;
                    under = lerp(under, _Bed.rgb * falls, none);
                    way = lerp(way, down / max(view.y, 0.30), none);
                    depth = lerp(depth, down, none);
                    gone = max(gone, none * max(1.0 - smoothstep(0.02, 0.25, atRim), smoothstep(2.0, 6.0, down)));
                    // The sea is painted by the way to the shore, green over the bank and blue further out, and so
                    // it goes on out there. The painting itself has given way to that before its edge.
                    half3 sea = lerp(_Shelf.rgb, _Open.rgb, smoothstep(7.0, 26.0, s.shore + uneven * 0.4));
                    sea = lerp(_Open.rgb, sea, smoothstep(0.02, 0.25, atRim));
                    paint.rgb = lerp(paint.rgb, sea, smoothstep(-7.0, -0.5, outside + uneven * 0.3));
                }
                else gone = max(gone, none);
                half bright = dot(paint.rgb, half3(0.30h, 0.59h, 0.11h));
                half3 own = paint.rgb * _Tint.rgb * min(1.0h, 0.15h / max(bright, 1e-3h));
                // In the shallows it is the bed one sees, greenish, and little of the sky: blue over brown is purple.
                half shallow = 1.0h - smoothstep(0.30, 2.0, depth);
                own *= lerp(half3(1.0h, 1.0h, 1.0h), half3(1.20h, 1.25h, 0.62h), shallow);
                half most = max(own.r, max(own.g, own.b)) + 1e-3h;

                float dance = (s.light - 1.0) * _Dances * lit * saturate(toSun.y * 1.4) * smoothstep(0.02, 0.35, depth) * exp(-depth * 0.75);
                dance = dance > 0.0 ? dance / (1.0 + dance * 0.7) : max(dance, -0.35);
                float beam = dot(sun.color, float3(0.3, 0.59, 0.11)) * lit * saturate(toSun.y);
                dance *= smoothstep(0.0, 0.75, beam / (beam + dot(sky, half3(0.3h, 0.59h, 0.11h)) + 1e-3));      // only what comes from one side is gathered
                under *= 1.0 + dance * lerp(1.0, 0.45, saturate(TWBW_Pixel * 14.0 - 0.25));      // from afar it is only a shimmer
                float3 lost = (1.35 - own / most) / max(_Clear, 0.05);
                float3 left = exp(-way * lost) * (1.0 - gone);
                half3 c = under * left + own * falls * (1.0 - left) * 1.05;

                // What it mirrors: the sky, and before it whatever stands behind the water on screen.
                float3 nm = normalize(float3(-s.slope.x * 0.20, 1.0, -s.slope.y * 0.20));       // little bent, or clouds would be seen as patches
                float3 r = reflect(-view, nm);
                r = normalize(float3(r.x, max(r.y, 0.06), r.z));
                float side = 1.0 - saturate(dot(normalize(float3(-s.slope.x * 0.8, 1.0, -s.slope.y * 0.8)), view));
                float mirrors = lerp(_Mirrors.x, _Mirrors.y, side * side * (0.35 + 0.65 * side)) * smoothstep(0.0, 0.22, depth) * (1.0 - 0.45 * shallow);
                half3 seenIn = TWBSky_Above(at, r, 3.2);
                half4 banks = TWBW_Banks(at + float3(0.0, 0.02, 0.0), r, i.positionCS.xy);
                seenIn = lerp(seenIn, banks.rgb, banks.a);
                seenIn = lerp(seenIn, dot(seenIn, half3(0.30h, 0.59h, 0.11h)) * half3(0.96h, 1.04h, 0.92h), shallow * 0.75h);
                c = lerp(c, seenIn, saturate(mirrors));

                c += sun.color * (min(TWBW_Sun(p, s.slope, toSun, view, time), 3.0) * _Sparkle * lit * smoothstep(0.03, 0.3, depth));

                // Foam: what the surface says, and wherever the water runs out against something.
                float touch = deep < 4.0 ? saturate(1.0 - distance(at, bed) / 0.42) : 0.0;
                float foam = saturate(s.foam + touch * (0.42 + 0.25 * sin(time * 1.7 + TWBS_Noise(p * 0.6) * 9.0))) * _Foam;
                float broken = max(s.pattern.x, s.pattern.y * 0.85) * (0.55 + 0.75 * s.pattern.z);
                float white = smoothstep(1.0 - foam * 0.88, 1.24 - foam * 0.62, broken + foam * 0.24) * step(0.01, foam);
                half3 froth = _FoamColour.rgb * lerp(0.70h, 1.08h, saturate(broken)) * (sun.color * (lit * saturate(dot(n, toSun)) * 0.55) + sky * 1.05);
                white *= lerp(0.40, 0.92, saturate(foam * 1.6 - 0.15));       // what is left of it out there is thin
                float edge = smoothstep(0.02, 0.30, touch);                   // where it runs out it is froth, on a rapid too
                c = lerp(c, froth, saturate(lerp(white, s.strands * _Foam, s.drawn * (1.0 - edge))));

                // Pads and duckweed were painted on it: green far beyond what the water is.
                half4 floats = PaintAt(p + s.slope * 0.10, 0.0);
                half pad = smoothstep(1.75h, 2.15h, floats.g / max(floats.b, 1e-3h)) * smoothstep(1.04h, 1.22h, floats.g / max(floats.r, 1e-3h)) * floats.a * (outside > 0.0 ? 0.0h : 1.0h);
                c = lerp(c, floats.rgb * falls * 0.96, pad);

                c = MixFog(c, InitializeInputDataFog(float4(at, 1.0), i.fog));
                // Out at sea it is lost in the mist it ends in.
                return half4(c, max(smoothstep(0.0, 0.05, max(deep, gone)), pad) * smoothstep(230.0, 40.0, outside));
            }

            half4 WaterFragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 toSun = _MainLightPosition.xyz;
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                TWBCShell shell = TWBC_Shell(i.positionWS, float3(0.0, 1.0, 0.0), toSun, _Time.y, 1.0);
                TWBW_Pixel = 0.5 * (length(ddx(i.positionWS.xz)) + length(ddy(i.positionWS.xz)));
                UNITY_BRANCH
                if (_TWBWater.x < 0.5 || shell.cursed > 0.995) return Painted(i, shell, toSun, view);
                half4 c = Living(i, toSun, view);
                UNITY_BRANCH
                if (shell.cursed > 0.005)
                {
                    half4 sealed = Painted(i, shell, toSun, view);
                    c = lerp(c, sealed, shell.cursed);
                }
                else c.rgb += shell.emission;
                return c;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
