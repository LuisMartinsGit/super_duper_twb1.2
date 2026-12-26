// TWBSkillLook.hlsl
// What the unit skills' shaders have in common (docs/Design/Art_Direction.md
// § 6.11): the noise they are drawn with, and how their light lies over what is
// behind it. Include after URP's Core.hlsl.

#ifndef TWB_SKILL_LOOK_INCLUDED
#define TWB_SKILL_LOOK_INCLUDED

float SkillHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float SkillNoise(float2 p)
{
    float2 c = floor(p), f = p - c;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(SkillHash(c), SkillHash(c + float2(1, 0)), f.x), lerp(SkillHash(c + float2(0, 1)), SkillHash(c + 1.0), f.x), f.y);
}

float SkillHash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float SkillNoise3(float3 p)
{
    float3 c = floor(p), f = p - c;
    f = f * f * (3.0 - 2.0 * f);
    float2 o = float2(0, 1);
    float4 a = float4(SkillHash3(c), SkillHash3(c + o.yxx), SkillHash3(c + o.xyx), SkillHash3(c + o.yyx));
    float4 b = float4(SkillHash3(c + o.xxy), SkillHash3(c + o.yxy), SkillHash3(c + o.xyy), SkillHash3(c + 1.0));
    a = lerp(a, b, f.z);
    a.xy = lerp(a.xz, a.yw, f.x);
    return lerp(a.x, a.y, f.y);
}

// Metres that a pixel is wide at this place.
float SkillPixel(float3 world)
{
    return 2.0 * LinearEyeDepth(world, UNITY_MATRIX_V) / max(abs(UNITY_MATRIX_P._m11) * _ScreenSize.y, 1.0);
}

// So much light of that colour: deep where there is little of it, almost white where there is most. Over dark ground it adds up,
// over snow it is what it covers that shows its colour. Premultiplied.
half4 SkillLit(float light, float cover, float3 neon, float3 core, float3 body)
{
    float hot = saturate((light - 0.80) * 0.62);
    float a = saturate(cover);
    return half4(lerp(neon, core, hot * hot * (3.0 - 2.0 * hot)) * light + body * a, a);
}

#endif
