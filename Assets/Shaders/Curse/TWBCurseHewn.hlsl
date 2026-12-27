// TWBCurseHewn.hlsl
// What the curse has cut its own bodies from: one dark mineral, violet in the
// depth, green where light gets in, pale on the cut, with facets within the
// facets and a heart's light in it (docs/Design/Art_Direction.md § 6.12).
// The look was approved on a page in the browser: the numbers in here are that
// page's. The game's own light comes in from outside.
//
// The mesh (tools/blender/curse/crystal.py) carries
//   colour     r 0 at the root of a piece .. 1 at its tip, g how much sky it
//              sees, b the facet's own tone, a the heart's light on it
//   uv0        1 on the cut edge .. 0 in the facet's middle, metres between them
//   uv1, uv2.x the piece's root: it grows out of that point
//   uv2.y      when it grows, 0 first .. 1 last; + 2 when it is the heart itself
//   uv3        what it was before: 1 + red * 32 + green, blue (five bits each);
//              0: it was never anything else
// Include after URP's Core.hlsl.

#ifndef TWB_CURSE_HEWN_INCLUDED
#define TWB_CURSE_HEWN_INCLUDED

float TWBCH_Hash(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

float3 TWBCH_Hash3(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973) * 7.31 + 0.17);
    p += dot(p, p.yxz + 33.33);
    return frac((p.xxy + p.yxx) * p.zyx);
}

float3 TWBCH_Turned(float3 v, float3 axis, float angle)
{
    float s, c;
    sincos(angle, s, c);
    return v * c + cross(axis, v) * s + axis * (dot(axis, v) * (1.0 - c));
}

// ── growing, and falling to pieces ──────────────────────────────────────
#define TWBCH_GRAVITY 14.0

// 0..1: how much of a piece is there. grown: of the whole; order: when its turn is.
float TWBCH_Grown(float grown, float order)
{
    float g = saturate((grown * 1.35 - order) / 0.35);
    return g * g * (3.0 - 2.0 * g);
}

// A piece that broke off t seconds ago: every one flies on its own, turning, lands,
// lies for a moment and is gone. at, n: the point and its normal, world. root: where
// the piece grew, world; own: any number that is the piece's. foot: a point of the
// ground it falls to, up: that ground's normal.
void TWBCH_Break(inout float3 at, inout float3 n, float3 root, float3 own, float t, float3 foot, float3 up)
{
    float3 h = TWBCH_Hash3(own);
    float3 v = float3((h.x - 0.5) * 7.0, 1.5 + 4.0 * h.z, (h.y - 0.5) * 7.0);
    float2 lean = up.xz / max(up.y, 0.2);
    float high = max(root.y - (foot.y - dot(root.xz - foot.xz, lean)) - 0.08, 0.0);
    float land = (v.y + sqrt(v.y * v.y + 2.0 * TWBCH_GRAVITY * high)) / TWBCH_GRAVITY;
    float f = min(t, land), turn = f * (4.0 + 9.0 * h.x);
    float3 axis = normalize(h - 0.5 + 1e-3);
    n = TWBCH_Turned(n, axis, turn);
    float left = 0.85 * (1.0 - smoothstep(land + 0.5, land + 1.5 + h.y, t));
    at = root + float3(v.x * f, v.y * f - 0.5 * TWBCH_GRAVITY * f * f, v.z * f) + TWBCH_Turned(at - root, axis, turn) * left;
    at.y = max(at.y, foot.y - dot(at.xz - foot.xz, lean) + 0.01);
}

// What it was: linear colour, and in w whether it was anything.
half4 TWBCH_Was(float2 was)
{
    float v = max(was.x - 1.0, 0.0);
    float3 c = float3(floor(v / 32.0 + 0.001), 0.0, was.y);
    c.y = v - c.x * 32.0;
    c = pow(saturate(c / 31.0), 2.2);
    return half4(c, was.x > 0.5 ? 1.0 : 0.0);
}

// ── the mineral ─────────────────────────────────────────────────────────
float TWBCH_Cut(float3 p, float3 d, float s) { return floor(dot(p, d) * s); }

// All that lights it, as the page had it: the sun, the sky from above and from below.
struct TWBCHLight
{
    float3 toSun, sun, sky, low;
    float3 more;                 // fires and lamps, as they fall on this face
    float shadow;                // 1 in the sun
};

// The match's sky, above or below: as strong as it is, but mostly of the hue the mineral was
// cut under. A dusk that is blue all through makes sapphire of what is violet and green.
float3 TWBCH_Sky(float3 sky, bool above)
{
    float3 hue = above ? float3(0.933, 1.003, 1.167) : float3(1.08, 0.96, 1.14);
    return lerp(dot(sky, float3(0.2126, 0.7152, 0.0722)) * hue, sky, 0.2);
}

struct TWBCHColours
{
    half3 ink, violet, green, pale, heart;
    half keeps;                  // how much of its own drained colour a taken thing keeps
    half through;                // how far the sun gets round it, and in: a face 90 degrees from it is lit so much
    half rich;                   // of its colours, how much is left for the match's grade to deepen again
};

// Which of the planes inside the glass one looks at: seen along the bent ray, so
// that they slide as it turns. p: the point in the thing's own space; ray: there too.
float TWBCH_Within(float3 p, float3 ray)
{
    float3 q = p + ray * 0.16;
    return TWBCH_Hash(TWBCH_Cut(q, float3(0.62, 0.66, 0.42), 4.6) + 3.0 * TWBCH_Cut(q, float3(-0.72, 0.30, 0.62), 5.3) + 11.0 * TWBCH_Cut(q, float3(0.15, -0.55, 0.82), 3.9));
}

// paint: root to tip, sky, tone, heart's light. within: TWBCH_Within. cut: metres to
// the facet's nearest cut edge. beat: the heart's, about 1. charge: 0..1, how hard it burns.
float3 TWBCH_Crystal(float3 n, float3 v, float4 paint, float within, float cut, half4 was, float beat, float charge, TWBCHLight l, TWBCHColours k)
{
    float t = paint.x, sky = paint.y, tone = paint.z, glow = saturate(paint.w), face = saturate(dot(n, v));
    float sun = max(dot(n, l.toSun), 0.0) * l.shadow, up = n.y * 0.5 + 0.5;
    float lit = saturate((dot(n, l.toSun) + k.through) / (1.0 + k.through)) * l.shadow;
    float x = saturate(0.05 + 0.38 * lit + 0.25 * up * sky + 0.44 * (tone - 0.42) + 0.28 * (t - 0.25) + 0.30 * (within - 0.5));
    float3 c = lerp(k.ink, k.violet, smoothstep(0.0, 0.34, x));
    c = lerp(c, k.green, smoothstep(0.36, 0.62, x));
    c = lerp(c, k.pale, smoothstep(0.70, 1.0, x));
    // Drained, but still its own.
    float3 old = lerp(dot(was.rgb, float3(0.3, 0.6, 0.1)).xxx, was.rgb, 1.15) * float3(1.05, 0.92, 1.1);
    c = lerp(c, max(old, 0.0) * (0.26 + 0.60 * x) + k.violet * 0.22 * (1.2 - x), k.keeps * was.a);
    float3 light = lerp(l.low, l.sky, up) * (0.30 + 0.70 * sky) + l.sun * sun + l.more;
    c *= light;
    // What it mirrors: the sky at a glance, the sun in a point.
    float3 r = reflect(-v, n);
    c += l.sky * lerp(float3(0.5, 0.4, 0.7), float3(0.75, 0.95, 0.8), r.y * 0.5 + 0.5) * (0.05 + 0.45 * pow(1.0 - face, 4.0)) * sky;
    c += l.sun * (pow(saturate(dot(r, l.toSun)), 48.0) * 0.75 * l.shadow);
    // Its cut edges: never thinner than the screen can show, fainter instead.
    float px = max(fwidth(cut), 1e-4);
    float edge = (1.0 - smoothstep(0.006, 0.006 + max(px * 1.2, 0.007), cut)) * min(1.0, 0.009 / px);
    c = lerp(c, k.pale * (light * 0.75 + 0.06), edge * (0.10 + 0.35 * t + 0.30 * sun));
    c = lerp(dot(c, float3(0.2126, 0.7152, 0.0722)).xxx, c, k.rich);
    // And the heart's light, in it and through it.
    return c + k.heart * (pow(glow, 1.5) * (1.1 + 0.5 * within) * (beat + 0.55 * charge) + 0.03 * charge + (1.0 - sky) * 0.035);
}

// The heart itself: light with a cut in it. p: the point in its own space.
float3 TWBCH_Heart(float3 n, float3 v, float3 p, float beat, float charge, half3 heart)
{
    float face = saturate(dot(n, v));
    float f = TWBCH_Hash(TWBCH_Cut(p, float3(0.6, 0.7, 0.3), 9.0) + TWBCH_Cut(p, float3(-0.7, 0.3, 0.6), 8.0) * 7.0);
    // Where one looks straight into it, it is nearly white: of its own hue all the same.
    float3 hot = lerp(heart, max(max(heart.r, heart.g), heart.b).xxx, float3(0.95, 0.50, 0.95));
    // Its planes differ so much that they are still seen through the glow a light has on the screen.
    float plane = (0.42 + 0.72 * f) * (0.65 + 0.35 * face);
    return lerp(heart * 1.15, hot, pow(face, 3.0) * (0.35 + 0.25 * charge)) * (plane * (beat + 0.25 * charge));
}

#endif
