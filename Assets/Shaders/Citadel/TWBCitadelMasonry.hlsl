// TWBCitadelMasonry.hlsl
// Stone cut in blocks, for the shaders that draw it: the citadel's masonry
// (TWBCitadelStone.shader) and the lava works and basalt of Trine Hollow v2
// (Shaders/Volcano). Two parts:
//
//   Wear   a block's face is one flat quad that knows where on it a pixel lies
//          and how large it is; its worn edges are drawn here instead of cut:
//          light on those that look up, dark on those that look down, a dark
//          joint, and the normal rounded over the last centimetres
//   Seal   the curse's crystal closing over a face, as TWBSavannahRock.shader
//          lays it
//
// Include after TWBCitadelLook.hlsl and TWBCurseLit.hlsl, in the lit pass only.

#ifndef TWB_CITADEL_MASONRY_INCLUDED
#define TWB_CITADEL_MASONRY_INCLUDED

// How much of a pixel lies within e metres of an edge that is d metres
// away; px: metres a pixel covers along that way.
half Near(float d, float e, float px)
{
    return saturate((e - d) / max(px, e * 0.45) + 0.5) * saturate(e / px);
}

struct Edges { half lit, dark, joint; half3 bend; };

// One edge: out is the way out of the face over it.
void Wear(inout Edges w, float d, float e, float px, half3 n, half3 out_)
{
    half near_ = Near(d, e, px), up = 0.60h + 0.3253h * (n.y + out_.y);
    w.lit = max(w.lit, near_ * smoothstep(0.52h, 0.95h, up));
    w.dark = max(w.dark, near_ * (1.0h - smoothstep(0.12h, 0.48h, up)));
    w.joint = max(w.joint, Near(d, 0.016, px));
    w.bend += out_ * near_;
}

// The face's own axes, from how its metres run over the screen. px: metres a pixel covers along them.
void FaceAxes(float3 positionWS, float2 face, out half3 across, out half3 up, out float2 px)
{
    float3 dpx = ddx(positionWS), dpy = ddy(positionWS);
    float2 dux = ddx(face), duy = ddy(face);
    float det = dux.x * duy.y - dux.y * duy.x;
    float flip = det < 0.0 ? -1.0 : 1.0;
    across = normalize((dpx * duy.y - dpy * dux.y) * flip + 1e-7);
    up = normalize((dpy * dux.x - dpx * duy.x) * flip + 1e-7);
    px = max(abs(dux) + abs(duy), 0.0005);
}

// All four edges of a face. face: metres from its corner (xy) and its size (zw).
Edges WearAll(float4 face, float e, float2 px, half3 n, half3 across, half3 up)
{
    Edges w = (Edges)0;
    Wear(w, face.x, e, px.x, n, -across);
    Wear(w, face.z - face.x, e, px.x, n, across);
    Wear(w, face.y, e, px.y, n, -up);
    Wear(w, face.w - face.y, e, px.y, n, up);
    return w;
}

struct Sealed
{
    float amount, cover;
    float4 data;
    float3 facetWS;
};

// The curse's crystal on this face. height: 0 at the thing's foot, 1 at its head.
Sealed Seal(float3 positionWS, float3 normalWS, float height, float rnd)
{
    Sealed o = (Sealed)0;
    o.facetWS = normalWS;
    float3 a = abs(normalWS);
    bool top = a.y > 0.62, side = !top && a.x > a.z;
    float2 q = top ? positionWS.xz : side ? positionWS.zy : positionWS.xy;
    float tile = max(_TWBCurseGround.x, 1.0) * 1.1;
    float2 qdx = ddx(q) / tile, qdy = ddy(q) / tile;
    float reach = TWBC_ReachAt(positionWS.xz);
    if (reach <= 0.01) return o;
    q = q / tile + rnd;
    o.data = TWBC_CRUSTDATA(q, qdx, qdy);
    o.amount = TWBC_Climb(reach + (o.data.a - 0.35) * 0.30, height, positionWS);
    float2 n = o.data.xy * 2.0 - 1.0;
    float3 lean = (side ? float3(0.0, 0.0, 1.0) : float3(1.0, 0.0, 0.0)) * n.x + (top ? float3(0.0, 0.0, 1.0) : float3(0.0, 1.0, 0.0)) * n.y;
    o.facetWS = normalize(lerp(normalWS, normalize(normalWS + lean * 0.95), o.amount));
    o.cover = smoothstep(0.30, 0.60, TWBC_Fbm(positionWS.xz * 0.31 + positionWS.y * 0.23 + 9.0) + (o.data.a - 0.35) * 0.5 + normalWS.y * 0.18);
    return o;
}

// The crystal over what was drawn. under: the colour of what it closes over.
half3 Sealing(Sealed crystal, half3 lit, half3 under, float3 positionWS, float4 positionCS, half fog)
{
    if (crystal.amount <= 0.004) return lit;
    float breath = TWBC_Breath(4.0, positionWS.xz, _Time.y);
    TWBCGlass g = TWBC_Skin(crystal.facetWS, _MainLightPosition.xyz, GetWorldSpaceNormalizeViewDir(positionWS),
        lerp(0.05, 0.36, crystal.cover), crystal.data, breath);
    float3 skin = TWBC_Lit(positionWS, positionCS, crystal.facetWS, lerp(TWBC_Inside(under), g.albedo, g.alpha), 1.0) + g.emission;
    skin = MixFog(skin, InitializeInputDataFog(float4(positionWS, 1.0), fog));
    return lerp(lit, skin, crystal.amount);
}

#endif
