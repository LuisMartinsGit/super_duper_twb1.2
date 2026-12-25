// TWBCurseGround.hlsl
// The world inside the crystal: open ground and water, over whatever was
// painted there. The crystal itself is real geometry lying on it
// (TWBCurseLayer.shader); here is what one sees through that, drained and bent by
// the facets above, and the edge, which the two draw together. Ground too steep
// for the layer wears a skin of the same crystal instead.
//
// The includer supplies the reads:
//   TWBC_FIELD(xz)              the curse's field: d, climb, open, walkable
//   TWBC_CRUSTDATA(uv, dx, dy)  the layer as a picture: facet normal (xy), cut edges, height
//
// In three steps, because facets bend what is seen through them: TWBC_Shell;
// then the surface underneath, painted at posWS + bend; then TWBC_Seal over it.
// TWBC_FacetNormal gives the normal to light the result with.

#ifndef TWB_CURSE_GROUND_INCLUDED
#define TWB_CURSE_GROUND_INCLUDED

struct TWBCShell
{
    float cursed;       // 0..1 how much of this pixel is sealed
    float cover;        // how much of it wears the skin: steep ground only
    float d;            // metres inside the edge
    float2 bend;        // metres the surface underneath seems shifted by
    float4 data;
    float3 normal;      // x east, y north, z out of the surface
    float under;        // shadow of the shell on clean ground
    float3 emission;    // light of the edge, on both sides
    TWBCEdge edge;
    float border;
    float wet;          // 1 on water
};

// toSun: unit vector to the sun. wet: 1 on water.
TWBCShell TWBC_Shell(float3 posWS, float3 geoN, float3 toSun, float time, float wet)
{
    TWBCShell o;
    o.cursed = 0.0;
    o.cover = 0.0;
    o.d = -16.0;
    o.bend = float2(0.0, 0.0);
    o.data = float4(0.5, 0.5, 0.0, 0.0);
    o.normal = float3(0.0, 0.0, 1.0);
    o.under = 0.0;
    o.emission = float3(0.0, 0.0, 0.0);
    o.border = 0.0;
    o.wet = wet;
    o.edge.inside = 0.0;
    o.edge.seam = 0.0;
    o.edge.spill = 0.0;
    o.edge.guide = 0.0;
    float2 p = posWS.xz;
    float2 dx = ddx(p);
    float2 dy = ddy(p);
    float px = max(length(dx), length(dy));
    float4 f = TWBC_FIELD(p);
    if (f.x > -3.0 || f.y > 0.01)
    {
        float walk = smoothstep(0.30, 0.70, f.w);
        o.border = walk * smoothstep(0.035, 0.14, f.z);
        o.d = f.x + TWBC_Chip(p);                    // the line breaks in chips
        o.edge = TWBC_EdgeAt(o.d, px, o.border, 0.35, p, time);
        o.cursed = lerp(smoothstep(0.30, 0.42, f.y + (TWBC_Fbm(p * 0.35) - 0.5) * 0.45), o.edge.inside, walk);

        // Outside: the shell stands proud of the clean ground, shades it and lights it.
        float2 cast2 = toSun.xz / max(length(toSun.xz), 0.001) * 0.42;
        float shade = smoothstep(-0.10, 0.12, TWBC_FIELD(p + cast2).x + TWBC_Chip(p + cast2));
        // Right against the line it is dark, never thinner than the screen can show:
        // on snow and pale sand that contour is what tells the bright line apart.
        float w = max(0.15, px * 1.4);
        float contour = 1.0 - smoothstep(w, w * 2.0, -o.d);
        o.under = max(shade * 0.60, contour) * (1.0 - o.edge.inside) * o.border;
        o.emission = _TWBCurseGlow.rgb * (_TWBCurseGlow.a * (o.edge.spill * _TWBCurseEdge.z + o.edge.seam * _TWBCurseEdge.y));
    }
    if (o.cursed > 0.004)
    {
        float tile = max(_TWBCurseGround.x, 1.0);
        o.cover = 1.0 - TWBC_Lies(geoN.y);
        float2 uv = TWBC_LayerUV(p, tile);
        if (o.cover > 0.5) uv = (abs(geoN.x) > abs(geoN.z) ? float2(p.y, posWS.y) : float2(p.x, posWS.y)) / (tile * 2.0);
        o.data = TWBC_CRUSTDATA(uv, dx / (tile * 2.0), dy / (tile * 2.0));
        float2 nxy = o.data.xy * 2.0 - 1.0;
        o.bend = -nxy * _TWBCurseGround.z;
        nxy *= lerp(0.30, 1.0, o.cover);
        o.normal = float3(nxy, sqrt(saturate(1.0 - dot(nxy, nxy))));
    }
    return o;
}

// The surface's normal once sealed: the facet's, laid on the ground's own.
float3 TWBC_FacetNormal(TWBCShell s, float3 normalWS)
{
    if (s.cursed <= 0.004) return normalWS;
    float3 axis = abs(normalWS.x) > 0.9 ? float3(0.0, 0.0, 1.0) : float3(1.0, 0.0, 0.0);
    float3 t = normalize(axis - normalWS * dot(axis, normalWS));
    float3 b = cross(t, normalWS);
    float3 n = t * s.normal.x + b * s.normal.y + normalWS * s.normal.z;
    return normalize(lerp(normalWS, n, s.cursed));
}

// albedo: the surface under the shell, painted at posWS + bend. facetWS: from
// TWBC_FacetNormal. viewWS: unit vector to the eye. emission: what to add.
void TWBC_Seal(TWBCShell s, float3 posWS, float3 facetWS, float3 toSun, float3 viewWS, float time,
    inout float3 albedo, inout float smoothness, inout float metallic, inout float occlusion, out float3 emission)
{
    albedo *= 1.0 - _TWBCurseEdge.w * s.under;
    emission = s.emission;
    if (s.cursed > 0.004)
    {
        float3 glow = _TWBCurseGlow.rgb * _TWBCurseGlow.a;
        float3 c = lerp(TWBC_Inside(albedo), albedo * 0.75, s.wet * 0.45);
        TWBCGlass skin = TWBC_Skin(facetWS, toSun, viewWS, 0.10 + 0.40 * TWBC_Noise(posWS.xz * 0.21 + posWS.y * 0.27), s.data,
            TWBC_Breath(s.d, posWS.xz, time));
        c = lerp(c, skin.albedo, skin.alpha * s.cover);
        // Behind the edge the shell is full of the light it leaks there.
        c = lerp(c, TWBC_Rim(s.data.a), s.edge.guide * 0.85);
        c = lerp(c, _TWBCurseTip.rgb, s.edge.seam * 0.85);
        emission += (glow * (s.edge.guide * 0.03) + skin.emission * s.cover) * s.cursed;
        albedo = lerp(albedo, c, s.cursed);
        smoothness = lerp(smoothness, 0.0, s.cursed);
        metallic = lerp(metallic, 0.0, s.cursed);
        occlusion = lerp(occlusion, 1.0, s.cursed * s.cover);
    }
}

#endif
