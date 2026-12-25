// TWBCurseLook.hlsl
// The curse is the world sealing itself in crystal. Whatever it reaches is
// still there, caught inside: ground and water under a sheet of cut crystal,
// rock and trees in a skin of it, grass as standing blades, and at the edge it
// all ends in one bright cut line.
// Plain colour functions: no Unity calls and no textures, so every shader
// shares one copy and the same code can be run outside the engine.
// docs/Design/Art_Direction.md § 6.6.
//
// Where the curse is comes from TWBCurseField.hlsl; the colours are globals
// published from Resources/Curse.mat (CurseField.cs), so one material tunes
// ground, water, rock and crystal together, live.
//
// Distances are metres to the curse's edge: + inside, - outside.

#ifndef TWB_CURSE_LOOK_INCLUDED
#define TWB_CURSE_LOOK_INCLUDED

// CurseField.cs sets these for every shader; the look material's preview, which
// has them as properties of its own, makes them static.
#ifndef TWBC_UNIFORM
#define TWBC_UNIFORM
#endif
TWBC_UNIFORM float4 _TWBCurseDeep;         // rgb: crystal where no light gets (violet), a: how much of the world's own colour survives inside
TWBC_UNIFORM float4 _TWBCurseBody;         // rgb: crystal with light in it (sickly green)
TWBC_UNIFORM float4 _TWBCurseTip;          // rgb: tips and cut edges
TWBC_UNIFORM float4 _TWBCurseGlow;         // rgb: the light the crystal gives, a: its strength
TWBC_UNIFORM float4 _TWBCurseEdge;         // x: half width of the edge line (m), y: its strength, z: light spilt over the edge, w: dark contour outside it
TWBC_UNIFORM float4 _TWBCurseGround;       // x: metres of a tile of the layer, y: light in the cut edges within, z: how far facets bend what lies beneath (m), w: facet flash

float TWBC_Hash(float2 p)
{
    float3 p3 = frac(p.xyx * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float TWBC_Noise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(TWBC_Hash(i), TWBC_Hash(i + float2(1.0, 0.0)), f.x),
                lerp(TWBC_Hash(i + float2(0.0, 1.0)), TWBC_Hash(i + float2(1.0, 1.0)), f.x), f.y);
}

float TWBC_Fbm(float2 p)
{
    return TWBC_Noise(p) * 0.57 + TWBC_Noise(p * 2.03 + 17.7) * 0.29 + TWBC_Noise(p * 4.09 + 5.3) * 0.14;
}

float TWBC_Lum(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

// Light travels slowly through the crystal, from its middle out to the edge.
float TWBC_Breath(float d, float2 p, float time)
{
    float w = sin(d * 0.42 + time * 0.85 + TWBC_Noise(p * 0.07) * 5.0);
    return 0.72 + 0.28 * w;
}

// ── the edge ────────────────────────────────────────────────────────────
// Broken like glass, in straight chips: never more than 0.2 m off the line.
float TWBC_Chip(float2 p)
{
    float2 q = float2(p.x * 0.80 + p.y * 0.60, p.y * 0.80 - p.x * 0.60);
    float a = abs(frac(q.x * 0.47 + TWBC_Hash(floor(q.yy * 0.31)) ) - 0.5) * 2.0;
    float b = abs(frac(q.y * 0.61 + 0.37) - 0.5) * 2.0;
    float c = abs(frac((p.x - p.y) * 0.83) - 0.5) * 2.0;
    return (a + b + c * 0.7 - 1.35) * 0.115;
}

struct TWBCEdge
{
    float inside;     // 1 in the curse, 0 out of it: one pixel wide
    float seam;       // the cut edge itself
    float spill;      // its light on the clean ground
    float guide;      // 1 on the facets behind the edge that are full of its light: whole faces, no haze
};

// px: metres a pixel covers. The line never gets thinner than the screen can show.
// border: 1 where the edge is one units can cross, 0 along cliffs and round tiny pockets.
// face: 0..1, the facet's own number.
TWBCEdge TWBC_EdgeAt(float d, float px, float border, float face, float2 p, float time)
{
    TWBCEdge e;
    float aa = max(px, 0.02) * 0.75;
    e.inside = smoothstep(-aa, aa, d);
    float w = max(_TWBCurseEdge.x, px * 1.1);
    float flick = 0.82 + 0.18 * TWBC_Noise(p * 0.9 + float2(time * 0.30, -time * 0.21));
    e.seam = (1.0 - smoothstep(w - aa, w + aa, abs(d - w * 0.9))) * border * flick;
    e.spill = exp2(min(d, 0.0) / 0.38) * (1.0 - e.inside) * border * flick;
    float deep = d - 0.40 - face * 1.10;
    e.guide = (1.0 - smoothstep(-aa, aa, deep)) * lerp(1.0, 0.45, saturate(d / 1.6)) * e.inside * border;
    return e;
}

// ── the shell ───────────────────────────────────────────────────────────
// What lies inside: its own colours, drained and stained by the crystal over it.
float3 TWBC_Inside(float3 albedo)
{
    float v = saturate(pow(max(TWBC_Lum(albedo), 0.0001), 0.60) * 1.30);
    float3 c = _TWBCurseDeep.rgb * (0.35 + 2.1 * v);
    c = lerp(c, _TWBCurseBody.rgb, smoothstep(0.55, 1.05, v) * 0.35);
    return lerp(c, albedo * 0.60, _TWBCurseDeep.a);
}

// A cut face flashes whole when it catches the sun: hard on, hard off, never a hot spot.
float TWBC_Flash(float3 facetN, float3 sun, float3 view)
{
    float3 h = normalize(sun + view);
    return smoothstep(0.955, 0.985, dot(facetN, h));
}

// ── the layer ───────────────────────────────────────────────────────────
// One continuous sheet of grown crystal, in real facets (Curse Layer.fbx): tiles
// of four kinds, laid side by side, whose borders all match.

// Which kind lies on a square of the map. CurseLayer.cs asks the same.
float TWBC_Kind(float2 square) { return floor(TWBC_Hash(square) * 3.999); }

// Where a point of the map is on the sheet that shows all four from above.
float2 TWBC_LayerUV(float2 p, float tile)
{
    float2 square = floor(p / tile);
    float kind = TWBC_Kind(square);
    return (p / tile - square + float2(kind - 2.0 * floor(kind * 0.5), floor(kind * 0.5))) * 0.5;
}

// 1 where the ground is level enough for the layer to lie on.
float TWBC_Lies(float normalY) { return smoothstep(0.50, 0.68, normalY); }

// How thick the layer has grown about a point, times its own height: drifts of
// it, far wider than a tile, so no tile is seen to repeat.
float TWBC_Drift(float2 p) { return lerp(0.72, 1.40, smoothstep(0.25, 0.75, TWBC_Noise(p * 0.045 + 3.3) * 0.7 + TWBC_Noise(p * 0.12 + 8.1) * 0.3)); }

// What a facet shows is how much crystal the eye goes through: where the sheet is
// thin the ground lies clear in it, smoky with violet; the thicker it has grown
// the greener it is, and pale at the tips.
struct TWBCGlass
{
    float3 albedo;
    float3 emission;
    float alpha;        // how much of it one sees, against what lies inside
    float light;        // what the facet mirrors and how much sky it sees: its shade among the others
};

// Inside there are more facets, where the crystal grew together. Where the eye's
// ray, bent at the surface, meets them: metres over the ground from the point it
// went in at. depth: how far down they lie.
float2 TWBC_Into(float3 n, float3 view, float depth)
{
    float3 ray = refract(-view, n, 0.66);
    return ray.xz * (depth / max(-ray.y, 0.35));
}

// thick: metres of crystal under this point. lift: the same for the facet as a
// whole, so a facet is one cut face. tone: 0..1, the facet's own. open:
// 0..1, how much sky it sees. cut: metres to the facet's nearest cut edge. px:
// metres a pixel covers. inside: the facets within (TWBC_Into), as the layer's
// picture has them: their lean (xy), their cut edges (z).
TWBCGlass TWBC_Glass(float3 n, float3 toSun, float3 view, float thick, float lift, float tone, float open, float cut, float px, float breath, float3 inside)
{
    TWBCGlass o;
    float sun = dot(n, toSun);
    float facing = saturate(dot(n, view));
    // What a face mirrors: a little tilt turns it from the dark to the bright side of the sky.
    float sky = saturate(dot(reflect(-view, n), toSun) * 0.5 + 0.5);
    sky *= sky;
    // One mineral all over: smoky where it is thin, greener the thicker it has
    // grown, pale at the tips. No face is another colour than its neighbour.
    float grown = saturate((lerp(thick, lift, 0.25) - 0.10) / 0.52);
    float green = smoothstep(0.05, 0.95, grown + (tone - 0.5) * 0.16);
    float3 c = lerp(_TWBCurseDeep.rgb * 1.3 + 0.040, _TWBCurseBody.rgb * 0.56, green);
    c = lerp(c, _TWBCurseTip.rgb, smoothstep(0.68, 1.25, grown + tone * 0.15) * 0.17);
    o.light = (0.40 + 0.96 * sky) * lerp(0.34, 1.0, saturate(open * 1.15));
    c *= o.light;
    // The facets within: dark ones and bright ones, which slide against the surface as the eye moves.
    float2 lean = inside.xy * 2.0 - 1.0;
    float plane = saturate(0.5 + dot(lean, toSun.xz) * 1.8);
    float seen = saturate(grown * 1.5) * smoothstep(0.15, 0.65, facing);
    c *= lerp(1.0, lerp(0.48, 1.34, smoothstep(0.15, 0.85, plane)), 0.85 * seen);
    c *= 1.0 + inside.z * _TWBCurseGround.y * 3.0 * seen * saturate(0.06 / px);
    // At a glance a face is only a mirror, and the sky in it is pale.
    c = lerp(c, lerp(_TWBCurseDeep.rgb, _TWBCurseTip.rgb, 0.20 + 0.40 * sky), (1.0 - smoothstep(0.08, 0.50, facing)) * 0.40);
    float through = exp2(-thick * 2.0 / max(facing, 0.40)) * facing * (1.0 - 0.35 * green) * (1.0 - 0.35 * sky);
    o.alpha = 1.0 - 0.95 * through;
    // The cut edges carry light, most where they face the sun.
    float w = max(0.010, px * 0.5);
    float edge = (1.0 - smoothstep(w * 0.6, w * 1.6, cut)) * saturate(sun * 1.6 - 0.60) * lerp(0.10, 0.9, grown) * saturate(0.035 / px);
    c = lerp(c, _TWBCurseTip.rgb, edge * 0.55);
    o.alpha = max(o.alpha, edge * 0.6);
    o.albedo = c;
    float flash = TWBC_Flash(n, toSun, view);
    o.emission = _TWBCurseGlow.rgb * (_TWBCurseGlow.a * breath * edge * 0.06) + _TWBCurseTip.rgb * (flash * _TWBCurseGround.w * 0.6);
    return o;
}

// The same crystal where it is a skin and not a sheet: on cliffs, rocks and
// trees. facetN: the thing's own face with the picture's facet laid on it. data:
// the layer's picture there. thick: metres.
TWBCGlass TWBC_Skin(float3 facetN, float3 toSun, float3 view, float thick, float4 data, float breath)
{
    TWBCGlass g = TWBC_Glass(facetN, toSun, view, thick, thick, data.a, 1.0, 1.0, 1.0, breath, float3(data.yx, 0.0));
    g.albedo *= 1.0 + data.z * _TWBCurseGround.y * 3.0;
    return g;
}

// The crystal behind the edge, full of the light it leaks there: pale, but cut
// like the rest. tone: 0..1, the facet's own.
float3 TWBC_Rim(float tone) { return lerp(_TWBCurseBody.rgb, _TWBCurseTip.rgb, 0.25 + 0.55 * tone) * 0.56; }

// ── climbing ────────────────────────────────────────────────────────────
// amount: how far the curse has climbed here; height: 0..1 up the thing it climbs.
float TWBC_Climb(float amount, float height, float3 posWS)
{
    float n = TWBC_Fbm(posWS.xz * 0.42 + posWS.y * 0.31);
    return smoothstep(-0.04, 0.06, amount * 1.45 - height * 0.62 + (n - 0.5) * 0.75);
}

// Crystal lets light through: a face turned from the sun still glows with it.
float TWBC_Through(float ndl) { return ndl > 0.0 ? 0.20 + 0.92 * ndl : 0.20 - 0.34 * ndl; }

// ── standing crystal ────────────────────────────────────────────────────
// t: 0 at the root, 1 at the tip. cut: x = -1..1 across a facet, y = 1 on the
// shoulder where the tip is cut. near_: 1 where the facet is wide enough on
// screen to show its cut edges, which would only flicker far off. tone: 0..1,
// the facet's own. facing: |N.V|.
float3 TWBC_Crystal(float t, float2 cut, float near_, float tone, float rnd, float facing, float breath, out float3 emission)
{
    // The layer's own mineral, standing up out of it: smoky at the root, greener up
    // the stem, pale at the tip. Faces differ hard, as cut ones do.
    float3 body = lerp(_TWBCurseDeep.rgb * 1.9, _TWBCurseBody.rgb * 0.80, smoothstep(0.02, 0.40, tone));
    body = lerp(body, _TWBCurseTip.rgb * 0.86, smoothstep(0.42, 0.90, tone) * 0.72);
    float3 c = lerp(_TWBCurseDeep.rgb * 1.3 + 0.02, body, smoothstep(0.02, 0.60 + 0.20 * rnd, t));
    c = lerp(c, _TWBCurseTip.rgb, smoothstep(0.60, 1.0, t) * 0.45);
    // Looking through a face you see into the dark of it; at a glance it is all light.
    c = lerp(c, _TWBCurseTip.rgb * 0.8, (1.0 - smoothstep(0.05, 0.50, facing)) * 0.30 * smoothstep(0.0, 0.5, t));
    float edge = max(smoothstep(0.80, 0.99, abs(cut.x)), smoothstep(0.93, 1.0, cut.y)) * smoothstep(0.05, 0.35, t) * near_;
    c = lerp(c, _TWBCurseTip.rgb, edge * 0.70);
    float tip = smoothstep(0.40, 1.0, t);
    emission = _TWBCurseGlow.rgb * (tip * tip * 0.16 + edge * 0.10) * breath;
    return c;
}

#endif
