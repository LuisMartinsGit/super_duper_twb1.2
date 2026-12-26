// TWBSkillEnergy.shader
// The unit skills that are one sheet of energy (docs/Design/Art_Direction.md
// § 6.11): the bow wave before a rider, the circle of a reckless blow, the ring a
// horn sends out, the light that gathers at a crossbow, the lance it shoots, and
// the trails of the arrows that shine. The meshes are Blender's
// (tools/blender/unit_skills/meshes.py); a trail is Unity's TrailRenderer. Drawn
// instanced (UnitSkillVfx): each instance says how far along it is.
Shader "TWB/Skills/Energy"
{
    Properties
    {
        [Enum(Prow, 0, Sweep, 1, Wave, 2, Orb, 3, Glow, 4, Gather, 5, Ring, 6, Lance, 7, Flash, 8, Trail, 9)] _Kind("What It Is", Float) = 0
        _Neon("Its Light (linear)", Vector) = (0.03, 0.34, 1.35, 0)
        _Core("Its Light Where There Is Most (linear)", Vector) = (0.45, 1.15, 2.0, 0)
        _Body("Its Colour Over Bright Ground (linear)", Vector) = (0.004, 0.10, 0.52, 0)
        _Bright("How Bright, How Much It Covers", Vector) = (1, 0.85, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+31" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Energy"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex EnergyVertex
            #pragma fragment EnergyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TWBSkillLook.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Neon;
                float4 _Core;
                float4 _Body;
                float4 _Bright;
                float _Kind;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Skill)
            UNITY_DEFINE_INSTANCED_PROP(float4, _How)       // how far along it is, 0..1; -; -; how strong it is
            UNITY_DEFINE_INSTANCED_PROP(float4, _Whose)     // a number of its own
            UNITY_INSTANCING_BUFFER_END(Skill)

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 colour     : COLOR;          // of a trail
                float2 at         : TEXCOORD0;      // once round it, or across; along it
                float2 which      : TEXCOORD1;      // when it comes; a number of its own
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 at         : TEXCOORD2;
                float there       : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings EnergyVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionWS = TransformObjectToWorld(v.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                // A ball is round, however few triangles it has.
                o.normalWS = _Kind > 8.5 ? float3(0, 1, 0) : TransformObjectToWorldNormal(_Kind > 2.5 && _Kind < 3.5 ? normalize(v.positionOS) : v.normalOS);
                o.at = float4(v.at, v.which);
                o.there = _Kind > 8.5 ? v.colour.a : UNITY_ACCESS_INSTANCED_PROP(Skill, _How).w;
                return o;
            }

            #define SQ(x) ((x) * (x))

            half4 EnergyFragment(Varyings i) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float far = UNITY_ACCESS_INSTANCED_PROP(Skill, _How).x, seed = UNITY_ACCESS_INSTANCED_PROP(Skill, _Whose).x;
                // Kept to 0..1: with MSAA the middle of a pixel may lie outside the triangle, and what falls off along it would run away there.
                float now = _Time.y, own = i.at.w, across = saturate(abs(i.at.x * 2.0 - 1.0)), along = saturate(i.at.y), light = 0.0, cover = 1.0;
                float facing = abs(dot(normalize(i.normalWS), GetWorldSpaceNormalizeViewDir(i.positionWS)));
                int kind = int(_Kind + 0.5);

                if (kind == 0)          // the bow wave: it streams back from the point; and the streaks it leaves
                {
                    if (own < 0.05)
                    {
                        float stream = SkillNoise(float2(i.at.x * 26.0 + seed * 40.0, along * 2.0 - now * 3.0));
                        float fine = SkillNoise(float2(i.at.x * 61.0 + seed * 17.0, along * 4.5 - now * 5.5));
                        light = smoothstep(0.50, 0.95, stream) * 0.75 + smoothstep(0.62, 1.0, fine) * 0.45 + 0.42 * SQ(1.0 - facing) + 1.5 * exp(-along * 7.0) + 0.10;
                        light *= pow(saturate(1.0 - along), 1.25) * (1.0 - pow(saturate(across), 8.0));
                    }
                    else
                    {
                        float k = frac(now * 1.7 + own * 7.13 + seed * 3.0);
                        light = 1.7 * exp(-SQ((along - k) / 0.20)) * (1.0 - SQ(across)) * (1.0 - 0.6 * along) * saturate(k * 6.0);
                    }
                    cover = 0.7;
                }
                else if (kind == 1)     // the blade that goes round, and two thinner ones behind it
                {
                    float d = far * 1.30 - own * 0.10 - i.at.x;
                    float tail = d > 0.0 ? exp(-d * 5.0) : 0.0, streak = SkillNoise(float2(along * 9.0 + own * 5.0, i.at.x * 3.0 + seed * 9.0));
                    light = tail * (1.9 * pow(saturate(along), 5.0) + 0.75 * along * streak + 0.9 * exp(-SQ(d * 26.0))) * (own < 0.25 ? 1.0 : 0.55);
                    light *= 1.0 - smoothstep(0.72, 1.0, far);
                }
                else if (kind == 2)     // a ring that runs out
                {
                    float teeth = SkillNoise(float2(i.at.x * 90.0 + seed * 13.0, along * 1.5 - now * 1.2));
                    light = (pow(saturate(1.0 - along), 2.4) * (0.55 + 0.75 * teeth) + 1.2 * exp(-along * 14.0)) * pow(saturate(1.0 - far), 1.3);
                    cover = 0.6;
                }
                else if (kind == 3)     // a ball of it
                {
                    // It has no edge: there is less and less of it the farther from the middle.
                    float swirl = SkillNoise(float2(i.at.x * 9.0 + now * 1.1, along * 7.0 - now * 1.9 + seed * 5.0));
                    light = 1.45 * pow(facing, 5.0) + 0.60 * SQ(facing) * (0.45 + 0.75 * smoothstep(0.30, 0.95, swirl));
                    cover = 0.9;
                }
                else if (kind == 4)     // the light about an arrow
                {
                    light = 1.5 * pow(facing, 2.2) * lerp(0.35, 1.0, along) + 0.25 * facing;
                    cover = 0.35;
                }
                else if (kind == 5)     // what draws in to a charge, faster as it grows
                {
                    float k = frac(own * 5.31 + seed + now * (1.1 + 1.5 * far)), place = 1.0 - k;
                    light = 2.0 * exp(-SQ((along - place) / 0.16)) * (1.0 - SQ(across)) * saturate(k * 5.0) * (0.35 + 0.65 * far);
                    cover = 0.3;
                }
                else if (kind == 6)     // a ring, or a sight, that turns
                {
                    light = own > 0.5 ? 1.1 : (0.55 + 0.75 * step(0.30, frac(i.at.x * 8.0 + 0.15))) * (1.0 - SQ(SQ(along * 2.0 - 1.0)));
                }
                else if (kind == 7)     // the lance: its needle, its fins, the two ribbons about it
                {
                    if (own < 0.2) light = 2.2 * pow(facing, 1.6) + 0.5;
                    else if (own < 0.5) light = 0.35 + 1.1 * SQ(1.0 - i.at.x);
                    else light = 1.5 * sin(PI * saturate(along)) * (1.0 - SQ(across)) * (0.6 + 0.6 * SkillNoise(float2(along * 9.0 - now * 12.0, own)));
                }
                else if (kind == 8)     // what breaks out
                {
                    // Its blades lie over each other where they begin. Each covers what is behind it: or they would add up to white.
                    light = (1.35 * (1.0 - along) * (1.0 - SQ(across)) + 0.95 * exp(-along * 5.0)) * (1.0 - SQ(far));
                    cover = 1.2;
                }
                else                    // a trail
                {
                    // A ribbon of it, not a hair: on snow it is its whole width that has to be seen.
                    float y = saturate(abs(i.at.y * 2.0 - 1.0)), run = SkillNoise(float2(i.at.x * 22.0 - now * 3.0, i.at.y * 3.0));
                    light = 1.15 * pow(1.0 - y, 2.5) + 0.75 * SQ(1.0 - SQ(y)) * (0.65 + 0.6 * run);
                }
                light *= _Bright.x * i.there;
                clip(light - 0.004);
                return SkillLit(light, cover * _Bright.y * saturate(light * 1.6), _Neon.rgb, _Core.rgb, _Body.rgb);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
