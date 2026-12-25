// TWBGroundLooks.hlsl
// The BLOOD ground look, shared (2026-10-16) between the terrain
// (TWBTerrainOverlays.hlsl) and the look material's preview
// (TWBBloodLook.shader). One copy of the code, so what the preview shows is
// exactly what the terrain draws. (The curse's look has its own files since
// 2026-12-24: Assets/Shaders/Curse.)
//
// It is a full surface, not a tint: a HEIGHT map drives parallax occlusion
// relief (the texture is displaced by its own depth along the view ray, so
// lumps stand up and pits sink as the camera moves), the same height gives
// NORMALS, and the look sets albedo, smoothness and occlusion so the
// terrain's PBR lighting adds the reflections.
//
// Tangent frame: the terrain's, T = +X, B = +Z, N = +Y (normalTS.x runs
// along world X, normalTS.y along world Z).
//
// The INCLUDING shader declares the uniforms these read before including:
//   _BloodAlbedo + sampler_BloodAlbedo, _BloodHeight, _BloodTint,
//   _BloodDriedTint, _BloodGutsTint, _BloodTiling, _BloodHeightScale,
//   _BloodNormalStrength, _BloodSmoothness, _BloodDrySmoothness,
//   _BloodDryness, _BloodPatchScale, _BloodNoiseScale
//   _OverlayNoiseScale
// Every texture is sampled through the look's ONE sampler, so the terrain
// shader stays inside the sampler limit.

#ifndef TWB_GROUND_LOOKS_INCLUDED
#define TWB_GROUND_LOOKS_INCLUDED

// ── Cheap hash value noise (no texture needed) ─────────────────────────
// NOTE: the classic frac(sin(dot)) hash DEGENERATES at world-scale
// coordinates (fp32 sin precision collapses for large inputs), turning the
// noise into a regular grid of constant cells — which rendered as gray
// checkered tiles across the overlays. This sin-free hash (Dave Hoskins'
// hash12) stays uniform at any world position.
float TWB_Hash(float2 p)
{
    float3 p3 = frac(p.xyx * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float TWB_ValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = TWB_Hash(i);
    float b = TWB_Hash(i + float2(1, 0));
    float c = TWB_Hash(i + float2(0, 1));
    float d = TWB_Hash(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float TWB_Fbm(float2 p)
{
    return TWB_ValueNoise(p) * 0.5 + TWB_ValueNoise(p * 2.03) * 0.3 + TWB_ValueNoise(p * 4.11) * 0.2;
}

// Cellular (Voronoi) cracks: distance to the nearest cell border, in cell
// units (0 on a border). Cells are the plates dried blood splits into.
float TWB_CellEdge(float2 p)
{
    float2 i = floor(p), f = frac(p);
    float f1 = 8.0, f2 = 8.0;
    [unroll] for (int y = -1; y <= 1; y++)
    [unroll] for (int x = -1; x <= 1; x++)
    {
        float2 g = float2(x, y);
        float2 o = float2(TWB_Hash(i + g), TWB_Hash(i + g + 19.19));
        float d = length(g + o - f);
        if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) { f2 = d; }
    }
    return f2 - f1;
}

// Organic front: the boundary erodes through two octaves of noise as
// coverage rises. coverage 0 → 0 everywhere, 1 → 1 everywhere; in between
// the edge is fingered, and because coverage is eased on the CPU the front
// creeps continuously.
half TWB_Edge(half coverage, float2 wpos, half feather)
{
    float n = TWB_ValueNoise(wpos * _OverlayNoiseScale) * 0.65
            + TWB_ValueNoise(wpos * _OverlayNoiseScale * 3.7) * 0.35;
    // Keep the threshold band strictly inside (0, 1): n - feather must stay
    // positive so ZERO coverage is exactly zero everywhere (no ghost
    // patches where the noise dips), and coverage is over-driven slightly
    // so FULL coverage saturates past n + feather.
    n = lerp(0.25, 0.85, n);
    return smoothstep(n - feather, n + feather, coverage * 1.15h);
}

// ── Relief helpers ─────────────────────────────────────────────────────

// Parallax occlusion mapping: march the view ray down through the height
// field (1 = surface top) and return the uv where it lands. viewTS is the
// direction TO the camera in the terrain's tangent frame; depthUV is the
// relief depth in uv units. Gradients are passed in so sampling inside the
// loop stays filtered.
float2 TWB_ParallaxUV(TEXTURE2D_PARAM(heightTex, heightSampler), float2 uv,
    float2 dx, float2 dy, float3 viewTS, float depthUV, int steps)
{
    float layer = 1.0 / steps;
    float2 delta = viewTS.xy / max(viewTS.z, 0.25) * depthUV * layer;
    float depth = 0.0;
    float2 cur = uv;
    float surf = 1.0 - SAMPLE_TEXTURE2D_GRAD(heightTex, heightSampler, cur, dx, dy).r;
    [loop] for (int i = 0; i < steps && depth < surf; i++)
    {
        cur -= delta;
        surf = 1.0 - SAMPLE_TEXTURE2D_GRAD(heightTex, heightSampler, cur, dx, dy).r;
        depth += layer;
    }
    // Linear refinement between the last two layers.
    float2 prev = cur + delta;
    float after = surf - depth;
    float before = (1.0 - SAMPLE_TEXTURE2D_GRAD(heightTex, heightSampler, prev, dx, dy).r) - (depth - layer);
    float w = after / (after - before + 1e-5);
    return lerp(cur, prev, saturate(w));
}

// Tangent-space normal from a height map's slope (central differences).
half3 TWB_HeightNormal(TEXTURE2D_PARAM(heightTex, heightSampler), float2 uv,
    float2 dx, float2 dy, float texel, float strength)
{
    float hL = SAMPLE_TEXTURE2D_GRAD(heightTex, heightSampler, uv - float2(texel, 0), dx, dy).r;
    float hR = SAMPLE_TEXTURE2D_GRAD(heightTex, heightSampler, uv + float2(texel, 0), dx, dy).r;
    float hD = SAMPLE_TEXTURE2D_GRAD(heightTex, heightSampler, uv - float2(0, texel), dx, dy).r;
    float hU = SAMPLE_TEXTURE2D_GRAD(heightTex, heightSampler, uv + float2(0, texel), dx, dy).r;
    return normalize(half3((hL - hR) * strength, (hD - hU) * strength, 1.0h));
}

// ── Blood: drying blood and guts ───────────────────────────────────────
// Where the blood mask is low, high-frequency noise breaks it into
// droplets; where it is high it pools. The guts height map gives the pool
// relief (parallax + normals): chunks stand proud, blood settles in the
// hollows. WET blood — in the hollows, in thick pools, in patches — is a
// bright glossy red film that smooths the relief; DRY blood — on lumps, at
// thin edges, in other patches — is dark brown and matte, and keeps every
// bump. Guts chunks read as lighter flesh; noise streaks add darker and
// lighter paths through it all.
void TWB_ApplyBloodLook(float3 positionWS, half blood, half3 viewWS,
    inout half3 albedo, inout half3 normalTS, inout half smoothness, inout half occlusion)
{
    float2 wpos = positionWS.xz;
    float tiling = max(_BloodTiling, 0.01);
    float2 uv0 = wpos / tiling;
    float2 dx = ddx(uv0), dy = ddy(uv0);
    if (blood <= 0.003h) return;

    float3 viewTS = float3(viewWS.x, viewWS.z, viewWS.y);
    float2 uv = TWB_ParallaxUV(TEXTURE2D_ARGS(_BloodHeight, sampler_BloodAlbedo), uv0, dx, dy,
                               viewTS, _BloodHeightScale / tiling, 10);
    half h = SAMPLE_TEXTURE2D_GRAD(_BloodHeight, sampler_BloodAlbedo, uv, dx, dy).r;

    // Coverage: spatter noise vs the blood amount, with the relief biting
    // in so the outline follows the guts (chunks reach out first).
    float spatN = TWB_ValueNoise(wpos * _BloodNoiseScale) * 0.7
                + TWB_ValueNoise(wpos * _BloodNoiseScale * 3.1) * 0.3;
    half spat = smoothstep(spatN - 0.06, spatN + 0.06, blood * 1.25h + (h - 0.5h) * 0.3h);
    if (spat <= 0.003h) return;

    // Wet or dry. Patches from slow noise against the dryness setting;
    // hollows stay wet, lumps dry; thin blood (the spatter rim) dries first.
    half patch = (half)TWB_Fbm(wpos * _BloodPatchScale);
    half wet = saturate((patch - _BloodDryness) * 7.0h + 0.5h);
    wet = saturate(wet + (0.5h - h) * 0.9h);
    wet *= saturate(blood * 1.6h);
    half dry = 1.0h - wet;

    // Dried blood CRACKS into plates as it shrinks in the sun: dark seams
    // that also dent the normal. Only where it is dry.
    float crackD = TWB_CellEdge(wpos * _BloodPatchScale * 14.0);
    half crack = (half)(1.0 - smoothstep(0.0, 0.09, crackD)) * dry;

    half3 detail = SAMPLE_TEXTURE2D_GRAD(_BloodAlbedo, sampler_BloodAlbedo, uv, dx, dy).rgb;
    half3 col = lerp(_BloodDriedTint.rgb, _BloodTint.rgb, wet);
    half chunks = smoothstep(0.6h, 0.85h, h);
    col = lerp(col, _BloodGutsTint.rgb, chunks * (1.0h - wet * 0.6h));
    half streak = (half)TWB_Fbm(wpos * _BloodPatchScale * 5.3 + 17.0);
    col *= lerp(0.6h, 1.3h, streak) * lerp(0.65h, 1.15h, h);
    col *= detail;
    col *= 1.0h - crack * 0.75h;                     // dark crack seams
    // A darker drying rim where a pool thins out to nothing.
    col *= lerp(0.55h, 1.0h, smoothstep(0.0h, 0.45h, spat));
    albedo = lerp(albedo, col, spat);

    float texel = 2.5 / 1024.0;
    half3 n = TWB_HeightNormal(TEXTURE2D_ARGS(_BloodHeight, sampler_BloodAlbedo), uv, dx, dy,
                               texel, _BloodNormalStrength);
    // Crack seams: a dent across the seam, from the cell-edge gradient.
    float2 cp = wpos * _BloodPatchScale * 14.0;
    float ce = 0.02;
    float2 cg = float2(TWB_CellEdge(cp + float2(ce, 0)) - crackD, TWB_CellEdge(cp + float2(0, ce)) - crackD) / ce;
    n = normalize(half3(n.xy + (half2)cg * crack * 0.15h, n.z));
    n = normalize(lerp(n, half3(0, 0, 1), wet * 0.7h));   // a liquid film smooths the relief
    normalTS = normalize(lerp(normalTS, n, spat));

    smoothness = lerp(smoothness, lerp(_BloodDrySmoothness, _BloodSmoothness, wet), spat);
    occlusion = lerp(occlusion, occlusion * lerp(0.4h, 1.0h, h) * (1.0h - crack * 0.5h), spat);
}

#endif
