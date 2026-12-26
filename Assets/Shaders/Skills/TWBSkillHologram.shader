// TWBSkillHologram.shader
// The unit skills that are made of tiles of light (docs/Design/Art_Direction.md
// § 6.11): the wall before a charge, the ball round a parry, the tower shields,
// the pavise, the sail over an engine. The meshes are Blender's
// (tools/blender/unit_skills/meshes.py), and say in their UVs what this needs to
// know: how near the edge of its tile a corner is, when the tile comes, where its
// middle is, and a number of its own. Drawn instanced (UnitSkillVfx), dozens at a
// time: each instance says how far it has come, and how far it has flown apart.
Shader "TWB/Skills/Hologram"
{
    Properties
    {
        _Neon("Its Light (linear)", Vector) = (0.03, 0.34, 1.35, 0)
        _Core("Its Light Where There Is Most (linear)", Vector) = (0.45, 1.15, 2.0, 0)
        _Body("Its Colour Over Bright Ground (linear)", Vector) = (0.004, 0.10, 0.52, 0)
        _Tile("A Tile: How Wide Its Rim, How Bright Its Middle, How Much Brighter At A Slant, How Much It Covers", Vector) = (0.15, 0.12, 0.35, 0.40)
        _Scan("Lines That Run Up It: A Metre, Metres A Second, How Strong, Flicker", Vector) = (9, 0.7, 0.35, 0.08)
        _Fly("When It Shatters: Metres Out, Metres Down, Turns, How Late The Far Side Goes", Vector) = (0.9, 0.55, 0.8, 0.25)
        _Foot("Where It Meets Something: Metres, How Bright", Vector) = (0.16, 0.9, 0, 0)
        _Middle("The Middle It Flies Apart From", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+30" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Hologram"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex HologramVertex
            #pragma fragment HologramFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "TWBSkillLook.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Neon;
                float4 _Core;
                float4 _Body;
                float4 _Tile;
                float4 _Scan;
                float4 _Fly;
                float4 _Foot;
                float4 _Middle;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Skill)
            UNITY_DEFINE_INSTANCED_PROP(float4, _How)       // how much of it has come, how far it has flown apart, how lately it was struck, how strong it is
            UNITY_DEFINE_INSTANCED_PROP(float4, _Whose)     // a number of its own, from where it was struck (its own x and z), -
            UNITY_INSTANCING_BUFFER_END(Skill)

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 tile       : TEXCOORD0;      // 0 in the middle of its tile and 1 at the edge; when the tile comes
                float2 middle     : TEXCOORD1;      // of the tile: x, y
                float2 more       : TEXCOORD2;      // its z; a number of its own
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 at         : TEXCOORD2;      // how near the edge of the tile, its number, how much of it has come, how far it is gone
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float3 Turned(float3 v, float3 axis, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return v * c + cross(axis, v) * s + axis * (dot(axis, v) * (1.0 - c));
            }

            Varyings HologramVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float4 how = UNITY_ACCESS_INSTANCED_PROP(Skill, _How), whose = UNITY_ACCESS_INSTANCED_PROP(Skill, _Whose);
                float3 middle = float3(v.middle, v.more.x), p = v.positionOS - middle, n = v.normalOS, off = 0.0;
                float own = v.more.y;

                // Tile after tile it comes, a little too large at first, out of the air before it.
                float come = saturate((how.x * 1.45 - v.tile.y) / 0.45);
                p *= come * (1.0 + 0.6 * come * (1.0 - come));
                off += n * (0.30 * (1.0 - come) * (1.0 - come));

                // Struck, it flies apart, there first where the blow fell.
                float gone = 0.0;
                if (how.y > 0.0)
                {
                    float3 from = float3(whose.y, 0.25, whose.z), out_ = middle - _Middle.xyz;
                    float far = 0.5 - 0.5 * dot(normalize(out_ + 1e-4), normalize(from));
                    gone = saturate((how.y - far * _Fly.w) / (1.0 - _Fly.w));
                    float3 axis = normalize(float3(own, frac(own * 7.31), frac(own * 13.73)) * 2.0 - 1.0 + 1e-3);
                    float angle = gone * _Fly.z * TWO_PI * (0.4 + own);
                    p = Turned(p, axis, angle) * (1.0 - 0.7 * gone * gone);
                    n = Turned(n, axis, angle);
                    off += (v.normalOS * (0.45 + own) + axis * 0.4 - from * 0.55) * (_Fly.x * (1.0 - exp(-3.2 * gone)));
                    off.y -= _Fly.y * gone * gone;
                }

                o.positionWS = TransformObjectToWorld(middle + p + off);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(n);
                o.at = float4(v.tile.x, own, come, gone);
                return o;
            }

            half4 HologramFragment(Varyings i) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 how = UNITY_ACCESS_INSTANCED_PROP(Skill, _How);
                float seed = UNITY_ACCESS_INSTANCED_PROP(Skill, _Whose).x;
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float pixel = SkillPixel(i.positionWS), slant = 1.0 - abs(dot(normalize(i.normalWS), view));

                // The rim of the tile: never thinner than a pixel, and what is lost in width from afar is not lost in light.
                float step_ = fwidth(i.at.x), wide = max(_Tile.x, 1.6 * step_);
                float rim = smoothstep(1.0 - wide, 1.0 - 0.4 * wide, i.at.x) * lerp(1.0, _Tile.x / wide, 0.5);
                float lines = 0.5 + 0.5 * sin((i.positionWS.y - _Time.y * _Scan.y) * _Scan.x * TWO_PI);
                lines = lerp(1.0, lines, _Scan.z * saturate(1.6 - 3.5 * pixel * _Scan.x));
                float flicker = 1.0 - _Scan.w * SkillHash(float2(floor(_Time.y * 17.0), seed * 91.0 + floor(i.at.y * 40.0)));
                float shimmer = 0.75 + 0.5 * SkillNoise(float2(i.at.y * 37.0, _Time.y * 1.3 + seed * 11.0));

                float light = rim * (0.85 + 0.35 * slant) + _Tile.y * lines * shimmer + _Tile.z * slant * slant * lines;
                // Its colour is what it covers, over snow as over grass: the rims nearly all, the middle hardly, so that whoever stands behind is seen.
                float cover = _Tile.w * (0.30 * lines + 0.70 * slant) + 0.95 * rim + 0.22 * smoothstep(1.0 - 4.0 * wide, 1.0, i.at.x);

                // Bright along the line where it stands on the ground, or something stands in it.
                float2 screen = i.positionCS.xy;
                TransformScreenUV(screen, _ScreenSize.y);
                float behind = LinearEyeDepth(LoadSceneDepth(screen), _ZBufferParams) - LinearEyeDepth(i.positionWS, UNITY_MATRIX_V);
                light += _Foot.y * exp(-max(behind, 0.0) / max(_Foot.x, 2.0 * pixel));

                // A tile that comes, and one that was struck, burn brighter.
                light += (1.0 - i.at.z) * 0.9 + how.z * (0.45 + 0.9 * rim) + i.at.w * (1.0 - i.at.w) * 1.6;
                float there = how.w * flicker * saturate(i.at.z * 3.0) * (1.0 - i.at.w) * (1.0 - 0.5 * i.at.w);
                clip(there - 0.004);
                return SkillLit(light * there, cover * there, _Neon.rgb, _Core.rgb, _Body.rgb);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
