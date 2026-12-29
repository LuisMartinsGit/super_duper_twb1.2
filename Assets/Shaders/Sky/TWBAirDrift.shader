// TWBAirDrift.shader
// What falls and what the wind carries (docs/Design/Sky_And_Weather.md § 3, 4): rain,
// snow, dust, leaves, petals, spores, embers. AirDrift.cs draws one call for each kind,
// with no mesh and nothing to keep: a corner knows only its number, and works out from
// it and the clock where its piece is. The pieces fill a box round what the camera looks
// at and come in again on the other side when they leave it, so they hang in the world
// and not before the lens.
//
//   (none)     a puff: faces the camera, fades where it meets something; one drawn out
//              along the ground (dust, driven snow) lies on it and is torn into strands
//   _STREAK    a drop: drawn out along its way
//   _CARD      a leaf: turns over as it goes
//   _RING      where a drop lands: a ring on the ground or on the water
//
// Drawn before the mist (queue 2997), so that the fog of war covers it too.
Shader "TWB/AirDrift"
{
    Properties
    {
        [NoScaleOffset] _Sprites("What Drifts (4 x 4)", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-3" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Drift"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex DriftVertex
            #pragma fragment DriftFragment
            #pragma multi_compile_local _ _STREAK _CARD _RING
            #define _LIGHT_COOKIES 1
            #include "TWBSunCookie.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "TWBWeather.hlsl"
            #include "TWBSky.hlsl"
            #include "../Savannah/TWBSavannahLook.hlsl"
            #include "TWBLand.hlsl"

            TEXTURE2D(_Sprites);        SAMPLER(sampler_Sprites);
            TEXTURE2D(_TWBLavaLight);
            TEXTURE2D(_TWBGroundMaskB);         // b: which of the map's two lands lies there (TWBPaintedGround.hlsl)

            float4 _Middle;             // xyz: middle of the box (m), w: the clock
            float4 _Box;                // xyz: its size (m), w: how unlike each other their speeds are
            float4 _Walk;               // xyz: how far a middling piece has come (m), w: length of a streak (m)
            float4 _Lean;               // xyz: the way a drop falls, length 1
            float4 _Size;               // x: smallest, y: largest (m), z: pixels it is never smaller than, w: how much longer than wide
            float4 _Over;               // x: 1 = keeps to the ground, y..z: how high over it (m), w: metres over which it fades where it meets something
            float4 _Stray;              // x: how far it strays (m), y: how often a second, z: turns a second, w: how strongly gusts carry it
            float4 _Shine;              // x: opacity, y: how much it shines by itself, z: how much the day's light does, w: how it flickers
            float4 _Sheet;              // x: its first picture, y: how many, z: only where lava glows, w: how strong the shade round it is
            float4 _Where;              // x: how much of it there is over water, y: the land it keeps to (1 the first, 2 the second, 0 both)
            half4 _ColourA, _ColourB;   // one, and the other end of what they are

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4 colour      : TEXCOORD1;      // premultiplied but for the picture; a: opacity
                float eye         : TEXCOORD2;
                float3 strands    : TEXCOORD3;      // xy: along and across the wind (tiles), z: 1 = is torn into them
            };

            uint3 Pcg(uint3 v)
            {
                v = v * 1664525u + 1013904223u;
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                v ^= v >> 16u;
                v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
                return v;
            }

            float3 Any(uint id, uint salt) { return float3(Pcg(uint3(id, salt, 977u)) & 0xffffffu) / 16777216.0; }

            Varyings Nothing()
            {
                Varyings o = (Varyings)0;
                o.positionCS = float4(2.0, 2.0, 2.0, 1.0);
                return o;
            }

            // How much of it there may be at this spot. Asked for each corner, so that a
            // long sheet of dust thins out where the grass or the river begins.
            float Here(float2 xz)
            {
                float here = 1.0;
                if (_Where.x < 1.0) here = lerp(smoothstep(-0.3, 0.6, TWBLand_Height(xz) - _TWBLandSpan.z), 1.0, _Where.x);
                if (_Where.y > 0.5)
                {
                    float second = SAMPLE_TEXTURE2D_LOD(_TWBGroundMaskB, sampler_LinearClamp, (xz - _TWBLandRect.xy) / max(_TWBLandRect.zw, 1.0), 0).b;
                    here *= _Where.y > 1.5 ? second : 1.0 - second;
                }
                return here;
            }

            Varyings DriftVertex(uint vertex : SV_VertexID)
            {
                uint id = vertex / 6u, n = vertex % 6u;
                float2 q = float2(n == 1u || n == 2u || n == 4u ? 0.5 : -0.5, n == 2u || n == 4u || n == 5u ? 0.5 : -0.5);
                float3 r = Any(id, 1u), r2 = Any(id, 2u), r3 = Any(id, 3u), box = _Box.xyz;
                float clock = _Middle.w, size = lerp(_Size.x, _Size.y, r2.x * r2.x), fade = 1.0;
                float3 p, view, strands = 0.0;

            #if defined(_RING)
                // Each lands again and again, somewhere else every time.
                float beat = clock * _Stray.y * (0.7 + 0.6 * r2.y) + r.x, born = floor(beat), life = beat - born;
                float3 where = Any(id, 11u + (uint)(int)fmod(born, 65536.0));
                p.xz = _Middle.xz + (frac(where.xy - _Middle.xz / box.xz) - 0.5) * box.xz;
                float ground = TWBLand_Height(p.xz), wet = step(ground, _TWBLandSpan.z);
                p.y = max(ground, _TWBLandSpan.z) + 0.035;
                fade = (1.0 - life) * smoothstep(0.5, 0.40, max(abs(p.x - _Middle.x) / box.x, abs(p.z - _Middle.z) / box.z));
                size *= (0.25 + 0.95 * sqrt(life)) * lerp(0.38, 1.0, wet);      // on land it is only a splash
                fade *= lerp(0.6, 1.0, wet);
                view = GetCameraPositionWS() - p;
                float3 corner = p + float3(q.x, 0.0, q.y) * size;
            #else
                float own = 1.0 + (r2.y - 0.5) * _Box.w;
                float3 at = frac((r * box + _Walk.xyz * own - _Middle.xyz) / box);
                p = _Middle.xyz + (at - 0.5) * box;
                float3 rim = smoothstep(0.5, 0.42, abs(at - 0.5));
                fade = rim.x * rim.z;
                float phase = clock * _Stray.y * (0.7 + 0.6 * r3.x) + r3.y * 6.2831853;
                p += float3(sin(phase * 6.2831853 + r.z * 9.0), 0.35 * sin(phase * 4.1), cos(phase * 5.1 + r.x * 7.0)) * _Stray.x;
                if (_Over.x > 0.5)
                {
                    float ground = max(TWBLand_Height(p.xz), _TWBLandSpan.z);
                    p.y = ground + lerp(_Over.y, _Over.z, at.y);
                    fade *= rim.y;
                }
                else fade *= rim.y;
                view = GetCameraPositionWS() - p;
                float away = length(view);
                view /= max(away, 1e-3);
                float eyeZ = max(dot(p - GetCameraPositionWS(), -UNITY_MATRIX_V[2].xyz), 0.05);
                float pixel = eyeZ * 2.0 / (UNITY_MATRIX_P._m11 * _ScreenParams.y);
                // Right before the lens the smallest drop would be as large as an arrow.
                #if defined(_STREAK)
                    fade *= smoothstep(7.0, 17.0, eyeZ);
                #else
                    fade *= smoothstep(3.0, 9.0, eyeZ);
                #endif
                float wide = max(size, _Size.z * abs(pixel));
                fade *= saturate(size / wide * 1.5);                        // held up to its pixels, it is fainter for it
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz, corner;
                #if defined(_STREAK)
                    float3 along = _Lean.xyz;
                    float3 side = normalize(cross(along, view));
                    corner = p + side * (q.x * wide) + along * (q.y * _Walk.w * (0.7 + 0.6 * r3.z));
                #elif defined(_CARD)
                    float turn = clock * _Stray.z * (0.6 + 0.8 * r3.z) * 6.2831853 + r2.z * 6.2831853, s, c;
                    sincos(turn, s, c);
                    float3 axis = normalize(r3 * 2.0 - 1.0 + float3(0.01, 0.3, 0.0)), a = normalize(cross(axis, float3(0.31, 0.2, 0.93))), b = cross(axis, a);
                    float3 u = a * c + b * s, w = normalize(axis + 0.35 * (a * s - b * c));
                    corner = p + (u * q.x + w * q.y * _Size.w) * wide;
                    fade *= 0.75 + 0.25 * abs(dot(cross(u, w), view));
                #else
                    float turn = (r2.z + clock * _Stray.z * (r3.z - 0.5)) * 6.2831853, s, c;
                    sincos(turn * (_Size.w > 1.01 ? 0.0 : 1.0), s, c);
                    float2 k = float2(q.x * c - q.y * s, q.x * s + q.y * c);
                    bool drives = _Over.x > 0.5 && _Size.w > 1.01;
                    if (drives)
                    {
                        // What drives along the ground is drawn out the way it goes and lies on
                        // the ground: standing up, the ground would cut it into a wedge.
                        right = normalize(float3(_TWBWind.x, 0.0, _TWBWind.y) + float3(1e-4, 0.0, 0.0));
                        up = float3(-right.z, 0.0, right.x);
                    }
                    corner = p + (right * k.x * _Size.w + up * k.y) * wide;
                    if (drives)
                    {
                        corner.y = max(TWBLand_Height(corner.xz), _TWBLandSpan.z) + lerp(_Over.y, _Over.z, at.y);
                        float gone = dot(_Walk.xz, right.xz);
                        strands = float3((dot(corner.xz, right.xz) - gone * 0.86) * 0.017, dot(corner.xz, up.xz) * 0.085 + r.z * 0.13, 1.0);
                    }
                #endif
            #endif

                if (_Stray.w > 0.0)
                {
                #if !defined(_STREAK)
                    fade *= lerp(1.0, min(TWBS_Gust(p.xz, _TWBWind.xy, _Time.y, 7.5, 21.0), 1.3), saturate(_Stray.w));
                #endif
                }
                if (_Sheet.z > 0.0)
                {
                    float3 lava = SAMPLE_TEXTURE2D_LOD(_TWBLavaLight, sampler_LinearClamp, (p.xz - _TWBLandRect.xy) / max(_TWBLandRect.zw, 1.0), 0).rgb;
                    fade *= saturate(max(lava.r, max(lava.g, lava.b)) * _Sheet.z);
                }
                fade *= 1.0 - saturate(TWBLand_Outside(p.xz) * 0.2);
                float opacity = fade * _Shine.x;
                if (opacity < 0.004) return Nothing();

                Varyings o;
                o.positionCS = TransformWorldToHClip(corner);
                o.eye = o.positionCS.w;
                o.strands = strands;
                float picture = floor(_Sheet.x + min(r3.y, 0.999) * _Sheet.y), column = fmod(picture, 4.0), row = floor(picture / 4.0);
                o.uv = (float2(column, 3.0 - row) + q * 0.96 + 0.5) * 0.25;
            #if defined(_RING)
                o.uv = q * 2.0;
            #endif
                half3 light = _TWBSkyFill.rgb + _MainLightColor.rgb * SampleMainLightCookie(p).r * saturate(_MainLightPosition.y + 0.25) * 0.8;
                half3 colour = lerp(_ColourA.rgb, _ColourB.rgb, r3.z);
                float flicker = 1.0 - _Shine.w * (0.5 + 0.5 * sin(clock * (2.0 + 5.0 * r2.y) + r3.x * 40.0));
                o.colour = half4(colour * lerp(1.0h, light, _Shine.z), opacity * flicker * Here(corner.xz));
                return o;
            }

            half4 DriftFragment(Varyings i) : SV_Target
            {
            #if defined(_RING)
                float d = length(i.uv);
                half a = smoothstep(1.0, 0.86, d) * smoothstep(0.55, 0.84, d) * i.colour.a;
                return half4(i.colour.rgb * a, a);
            #elif defined(_STREAK)
                float2 q = frac(i.uv * 4.0);
                half a = i.colour.a * smoothstep(0.0, 0.35, q.y) * smoothstep(1.0, 0.75, q.y) * smoothstep(0.0, 0.5, q.x) * smoothstep(1.0, 0.5, q.x);
                return half4(i.colour.rgb * a, a);
            #else
                half4 c = SAMPLE_TEXTURE2D(_Sprites, sampler_Sprites, i.uv);
                // A soft shade round it: snow falling on snow would not be seen.
                half round_ = smoothstep(1.0h, 0.25h, length(frac(i.uv * 4.0) - 0.5) * 2.0) * _Sheet.w;
                c.rgb = lerp(c.rgb, lerp(half3(0.40h, 0.49h, 0.64h), c.rgb, c.a), saturate(_Sheet.w * 4.0h));
                half a = max(c.a, round_) * i.colour.a;
                if (i.strands.z > 0.5)
                {
                    // Two sets of strands that slide over each other: it snakes.
                    half one = SAMPLE_TEXTURE2D(_TWBSkyNoise, TWB_SKY_SAMPLER, i.strands.xy).r;
                    half two = SAMPLE_TEXTURE2D(_TWBSkyNoise, TWB_SKY_SAMPLER, i.strands.xy * float2(1.7, 2.3) + float2(0.37, 0.61)).g;
                    a *= smoothstep(0.42h, 0.82h, one * 0.72h + two * 0.42h);
                }
                float behind = LinearEyeDepth(LoadSceneDepth(uint2(i.positionCS.xy)), _ZBufferParams) - i.eye;
                a *= _Over.w > 0.0 ? saturate(behind / max(_Over.w, 1e-3)) : 1.0h;
                return half4(c.rgb * i.colour.rgb * a, a * (1.0h - _Shine.y));
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
