#ifndef LEDGER_COMMON_INCLUDED
#define LEDGER_COMMON_INCLUDED

// Every pass must see the same block, or the SRP Batcher drops the material.
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float4 _BaseColor;      // white, raised by HoverTint while the cursor is on the unit
    float4 _TeamColor;      // linear, set by LedgerRig
    float4 _NeonColor;
    float4 _RimColor;
    float _Light, _Saturation, _Neon, _Crystal, _CrystalDepth, _Fill, _FlowSpeed, _Power, _Dissolve;
CBUFFER_END

TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
TEXTURE2D(_GlowMap); SAMPLER(sampler_GlowMap);
TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);

static const float3 LedgerLuma = float3(.2126, .7152, .0722);

struct LedgerSurface
{
    float3 albedo;
    float3 emission;
    float lit;              // 0 on the crystal, which is painted light and ignores the sun
};

// A corpse goes as every unit's does (CorpseDissolve.shader), but by its place in the world and not on the sheet:
// on a sheet of small pieces each piece would go on its own. Returns the glow of the edge that eats it.
float LedgerHash(float3 p)
{
    p = frac(p * float3(.1031, .1030, .0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float LedgerDissolve(float3 positionWS)
{
    if (_Dissolve <= 0.0) return 0.0;
    float3 p = positionWS * 6.0, i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float2 e = float2(0.0, 1.0);
    float n = lerp(lerp(lerp(LedgerHash(i), LedgerHash(i + e.yxx), f.x), lerp(LedgerHash(i + e.xyx), LedgerHash(i + e.yyx), f.x), f.y),
                   lerp(lerp(LedgerHash(i + e.xxy), LedgerHash(i + e.yxy), f.x), lerp(LedgerHash(i + e.xyy), LedgerHash(i + e.yyy), f.x), f.y), f.z);
    clip(n - _Dissolve);
    return 1.0 - smoothstep(_Dissolve, _Dissolve + .08, n);
}

// Glow map: R neon lines, G soft halo (edge glints inside the crystal), B light the crystal throws on nearby parts.
// Mask map: R player colour, G what kind of area (1 crystal, .62 tabs and gems, .30 cloth), B how far along the energy line, 0 at the crystal.
// Player areas of the albedo hold a grey lightness, so the painted folds and facets survive any player colour.
LedgerSurface SampleLedger(float2 uv, float time)
{
    float3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
    float3 glow = SAMPLE_TEXTURE2D(_GlowMap, sampler_GlowMap, uv).rgb;
    float3 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv).rgb;
    float3 team = _TeamColor.rgb;

    float y = max(base.g, .001);
    float value = (116.0 * pow(y, 1.0 / 3.0) - 16.0) / 100.0;                       // perceived lightness, 0 to 1
    float lum = dot(team, LedgerLuma);
    float peak = max(max(team.r, max(team.g, team.b)), .02);

    // crystal: deep, true and pale tones of the player colour, picked by painted lightness
    float t = saturate((value - .635) / .30);
    float3 bright = team / peak * min(1.0, 1.12 * pow(peak, .45));
    float3 pale = lerp(bright, float3(1, 1, 1), (.13 + .42 * sqrt(max(lum, 0.0))) / _CrystalDepth);
    float3 crystal = lerp(team * (.55 - .32 * lum), lerp(team, bright, .38) * (1.0 - .33 * lum), saturate(t * 2.0));
    crystal = lerp(crystal, pale, smoothstep(.5, 1.0, t));
    crystal *= pow(clamp(dot(crystal, LedgerLuma) / dot(pale, LedgerLuma), .0001, 1.0), _CrystalDepth - 1.0);     // darker where it is dark, and still the player's hue

    float isCrystal = step(.8, mask.g), isTab = step(.45, mask.g) * (1.0 - isCrystal);
    crystal += (1.0 - crystal) * glow.g * .8 * isCrystal;

    // cloth and tabs: player colour times painted lightness, with a little lift so black and brown keep their folds
    float3 cloth = team * y / .1927 + max(.05 - lum, 0.0) * .45;
    float3 tab = team * y / .4366 + .02 + (lum < .05 ? .012 : 0.0);

    base = max(lerp(dot(base, LedgerLuma).xxx, base, _Saturation), 0.0);                  // the player areas stay out of this

    LedgerSurface s;
    s.lit = 1.0 - isCrystal;
    s.albedo = lerp(base, clamp(lerp(cloth, tab, isTab), 0.0, .9), mask.r) * s.lit * _BaseColor.rgb;

    float wave = max(0.0, sin(6.2831853 * (mask.b * 2.0 - time * _FlowSpeed)));     // a pulse runs from the crystal out to the shins
    float pulse = .74 + .9 * pow(wave, 6.0);
    float3 neon = (_NeonColor.rgb * 1.15 + .10) * glow.r * 1.1 + _NeonColor.rgb * glow.g * .42 * s.lit;
    float3 thrown = team / peak * max(.35, sqrt(peak)) * glow.b * .19 * (1.0 - .45 * lum);
    float beat = 1.34 - .42 * lum + .07 * sin(time * 1.6);
    s.emission = neon * pulse * _Neon * _Power + thrown * _Crystal * _Power + crystal * isCrystal * lerp(.10, beat * _Crystal, _Power);
    return s;
}
#endif
