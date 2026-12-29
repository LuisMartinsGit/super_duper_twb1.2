// TWBSavannahLook.hlsl
// The savannah's hand-painted look as plain colour functions: no Unity
// calls, so the rock, shrub and tall-grass shaders share one copy and the
// same code can be run outside the engine. First used by Yiel Lymwérra
// (docs/Design/Maps/Yiel_Lymwerra.md § The look).
//
// Mesh colours ("paint", from the Blender kit):
//   rock   r = painted edge light (0.5 = plain face), g = height in the piece, b = tone of the block
//   shrub  r = light from inside to top, b = tone of the leaf card
//   grass  r = 0 at the root, 1 at the tip, g = 1 on seed heads, b = tone of the blade
//
// The last step of each colour is a fit: it takes the colours of the approved
// Blender renders to the albedo that shows the same colours under the game's
// light and grading (DayNightCycle.asset).

#ifndef TWB_SAVANNAH_LOOK_INCLUDED
#define TWB_SAVANNAH_LOOK_INCLUDED

float TWBS_Hash(float2 p)
{
    p = frac(p * float2(0.1031, 0.1030));
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x);
}

float TWBS_Noise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(TWBS_Hash(i), TWBS_Hash(i + float2(1.0, 0.0)), f.x),
                lerp(TWBS_Hash(i + float2(0.0, 1.0)), TWBS_Hash(i + float2(1.0, 1.0)), f.x), f.y);
}

// Two octaves round 0.5, about as wide as Blender's noise texture.
float TWBS_Fbm(float2 p)
{
    float n = TWBS_Noise(p) * 0.6 + TWBS_Noise(p * 2.03 + 17.7) * 0.4;
    return 0.5 + (n - 0.5) * 0.85;
}

// ── wind ────────────────────────────────────────────────────────────────
// Gusts travel over the map; 0 = calm, 1 = the middle of a gust. In a match the wind
// is the weather's (Sky/TWBWeather.hlsl, included before this): a light one has fewer
// and weaker gusts, a strong one more, and up to a third above 1.
#ifndef TWBS_GUST_WALK
#define TWBS_WIND_DIR(own) ((own).xy)
#define TWBS_GUST_WALK(dir, time, speed) ((dir) * ((time) * (speed)))
#define TWBS_GUST_FORCE 1.0
#endif

float TWBS_Gust(float2 xz, float2 dir, float time, float speed, float size)
{
    float force = TWBS_GUST_FORCE, rare = 0.11 * (1.0 - force);
    return smoothstep(0.39 + rare, 0.67 + rare, TWBS_Fbm((xz - TWBS_GUST_WALK(dir, time, speed)) / size)) * min(force, 1.35);
}

// ── rock ────────────────────────────────────────────────────────────────
half3 TWBS_RockColour(half3 face, half3 paint, float rnd, float3 posWS)
{
    half3 c = face * lerp(half3(0.56, 0.47, 0.56), half3(1.22, 1.15, 1.04), smoothstep(0.0, 0.95, paint.g));
    c *= lerp(half3(0.88, 0.86, 0.88), half3(1.10, 1.06, 1.00), paint.b);
    c *= lerp(half3(0.93, 0.92, 0.94), half3(1.07, 1.04, 0.98), rnd);
    // Beds of sandstone: soft level bands that run through neighbouring pieces.
    float band = TWBS_Fbm(float2((posWS.x + posWS.z * 0.83) * 0.035, posWS.y * 0.95));
    c *= lerp(half3(0.80, 0.76, 0.78), half3(1.14, 1.09, 1.02), smoothstep(0.38, 0.62, band));
    // Edges facing up catch a brush of light, edges facing down go dark.
    half lit = smoothstep(0.52, 0.95, paint.r);
    half dark = 1.0 - smoothstep(0.12, 0.48, paint.r);
    c = lerp(c, min(c * half3(1.62, 1.55, 1.36), half3(1.0, 1.0, 1.0)), lit * 0.62);
    c = lerp(c, half3(0.085, 0.040, 0.050), dark * 0.50);
    return half3(0.905, 0.680, 0.752) * pow(max(c, half3(0.001, 0.001, 0.001)), half3(1.085, 0.908, 0.911));
}

// How much dry grass lies on a face (0..1), and how much of that is bare earth.
half TWBS_TopCover(float up, float gradient, float3 posWS, float moss, out half earth)
{
    float n = TWBS_Fbm(posWS.xz * 0.55);
    float w = up + (n - 0.5) * 0.55 + (TWBS_Noise(posWS.xz * 3.1) - 0.5) * 0.26;
    earth = smoothstep(0.42, 0.62, n);
    return smoothstep(-0.05, 0.07, w - (0.98 - 0.55 * moss)) * smoothstep(0.35, 0.70, gradient);
}

// ── shrub ───────────────────────────────────────────────────────────────
half3 TWBS_LeafColour(half3 atlas, half3 paint, float rnd)
{
    half3 c = atlas * half3(1.50, 1.42, 1.24) * lerp(half3(1.06, 1.00, 0.94), half3(0.94, 1.00, 1.06), rnd);
    c *= lerp(half3(0.34, 0.42, 0.54), half3(1.38, 1.30, 1.06), paint.r);
    c *= lerp(half3(0.88, 0.90, 0.94), half3(1.12, 1.10, 1.04), paint.b);
    c *= half3(0.709, 0.689, 0.797) * lerp(0.80, 1.0, paint.r);
    return half3(0.587, 0.710, 0.581) * pow(max(c, half3(0.001, 0.001, 0.001)), half3(0.819, 0.904, 0.801));
}

// ── tall grass ──────────────────────────────────────────────────────────
half3 TWBS_Blade(half3 root, half3 body, half3 tip, float t)
{
    return lerp(lerp(root, body, smoothstep(0.0, 0.46, t)), tip, smoothstep(0.38, 1.0, t));
}

half3 TWBS_GrassColour(half3 paint, float tone, float rnd, float gust)
{
    float t = paint.r;
    gust = min(gust, 1.0);
    half3 gold  = TWBS_Blade(half3(0.400, 0.250, 0.095), half3(0.820, 0.560, 0.205), half3(1.000, 0.800, 0.430), t);
    half3 olive = TWBS_Blade(half3(0.147, 0.136, 0.040), half3(0.328, 0.305, 0.086), half3(0.516, 0.489, 0.194), t);
    half3 rust  = TWBS_Blade(half3(0.200, 0.095, 0.045), half3(0.560, 0.285, 0.115), half3(0.860, 0.560, 0.280), t);
    half3 c = lerp(gold, olive, smoothstep(0.30, 0.92, tone));
    c = lerp(c, rust, smoothstep(0.80, 0.90, rnd));
    c = lerp(c, lerp(half3(0.70, 0.44, 0.20), half3(1.28, 1.12, 0.68), paint.b), paint.g);      // seed heads: some catch the sun
    c *= lerp(half3(0.720, 0.720, 0.727), half3(1.040, 1.019, 0.978), paint.b);
    // A gust turns the blades over: their pale side flashes as it passes.
    c *= lerp(half3(0.859, 0.846, 0.842), half3(1.359, 1.325, 1.223), gust);
    // The blades cast no shadow in game, so the depth of the sward is painted:
    // dark at the root, and the tips of the lighter blades catch the sun.
    c *= half3(0.472, 0.356, 0.265) * lerp(0.415, 1.0, smoothstep(0.02, 1.304, t));
    float sheen = 0.25 * smoothstep(0.52, 1.0, t) * smoothstep(0.30, 0.90, paint.b) * lerp(0.45, 1.0, gust);
    c = lerp(c, half3(0.86, 0.55, 0.33), sheen);
    return pow(max(c, half3(0.001, 0.001, 0.001)), half3(1.020, 0.979, 0.870));
}

// ── water ───────────────────────────────────────────────────────────────
// How far the drift pushes the paint (-0.7..0.7 on each axis); p in drift sizes.
float2 TWBS_WaterPush(float2 p, float t)
{
    float2 a = float2(TWBS_Noise(p + float2(t, -t * 0.7)), TWBS_Noise(p + float2(31.7 - t * 0.8, 12.9 + t))) - 0.5;
    float2 b = float2(TWBS_Noise(p * 2.7 - t * 1.9 + 3.1), TWBS_Noise(p * 2.7 + t * 1.6 + 47.0)) - 0.5;
    return a + 0.45 * b;
}

float TWBS_Ripples(float2 p, float time)
{
    return TWBS_Noise(p * 0.55 + float2(time * 0.21, -time * 0.13)) + 0.5 * TWBS_Noise(p * 1.31 - float2(time * 0.17, time * 0.29) + 7.3);
}

// Thin brushed dashes of light, in drifting patches (0..1).
float TWBS_WaterGlint(float2 p, float time)
{
    float2 w = p + 1.1 * (float2(TWBS_Noise(p * 0.37 + time * 0.11), TWBS_Noise(p * 0.37 + 23.7 - time * 0.09)) - 0.5);
    float dash = TWBS_Noise(float2(w.x * 0.62 + time * 0.10, w.y * 2.9 - time * 0.23)) * 0.62 + TWBS_Noise(float2(w.x * 1.35 - time * 0.16, w.y * 5.3 + time * 0.12) + 11.3) * 0.38;
    float drift = smoothstep(0.50, 0.78, TWBS_Noise(p * 0.085 + float2(time * 0.021, 5.0 - time * 0.017)));
    return smoothstep(0.735, 0.845, dash) * drift;
}

#endif
