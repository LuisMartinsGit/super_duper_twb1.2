// TWBCurseField.hlsl
// Where the curse is, for any shader: the maps CurseField.cs keeps, and the
// crystal layer as a picture. Include after URP's Core.hlsl; brings the look with
// it. A shader still on UnityCG.cginc (AnimatedWater) can include it as well.

#ifndef TWB_CURSE_FIELD_INCLUDED
#define TWB_CURSE_FIELD_INCLUDED

#include "TWBCurseLook.hlsl"

#ifndef TEXTURE2D
#define TEXTURE2D(t) Texture2D t
#define SAMPLER(s) SamplerState s
#define SAMPLE_TEXTURE2D_LOD(t, s, uv, lod) t.SampleLevel(s, uv, lod)
#define SAMPLE_TEXTURE2D_GRAD(t, s, uv, dx, dy) t.SampleGrad(s, uv, dx, dy)
SAMPLER(sampler_LinearClamp);
#endif

TEXTURE2D(_TWBCurseField);      // metres to the curse's edge, r: before the last change, g: after it; b: 1 where a wall of light is to take it
TEXTURE2D(_TWBCurseInfo);       // climb r: before, g: after; b: open clean ground about; a: walkable
TEXTURE2D(_TWBCurseCrustData);  // the layer as a picture; rg: facet normal, b: cut edges, a: height
SAMPLER(sampler_TWBCurseCrustData);
float4 _TWBCurseST;             // xy: 1 / the field's size, zw: -its corner / size
float4 _TWBCurseState;          // x: 1 while there is a curse, y: seconds since the last change, z: how many walls of light are on their way, w: 1 / the seconds the front glides
#define TWBC_WALLS 8
float4 _TWBCurseWall[TWBC_WALLS];   // the walls of light that wards drive over the ground (CurseField.Push); xy: the middle one comes from, z: metres that the curse has given way to it, w: how hard it pushes, 0..1
float4 _TWBCurseWallLight;      // rgb: their light (WardPulseVfx)
float4 _TWBCurseShove;          // what they do to the crystal before them; x: metres it is shoved, y: how much higher it is heaped (1: twice as high), z: metres it is felt ahead
float4 _TWBCurseMap;            // xy: 1 / the terrain's size
TEXTURE2D(_TWBCurseHeight);     // the terrain's heights
float4 _TWBCurseHeightST;       // world xz -> the middles of its texels
float4 _TWBCurseHeightSpan;     // x: metres of a whole texel, y: the terrain's own height, z: water level

// Metres until the nearest wall of light is here; less than 0 where one has been.
float TWBC_ToWall(float2 xz)
{
    int many = min(int(_TWBCurseState.z + 0.5), TWBC_WALLS);
    float to = many > 0 ? 1000.0 : -1000.0;
    UNITY_LOOP
    for (int i = 0; i < many; i++) to = min(to, distance(xz, _TWBCurseWall[i].xy) - _TWBCurseWall[i].z);
    return to;
}

// x: metres to the edge (+ inside), y: climb, z: open, w: walkable
float4 TWBC_FieldAt(float2 xz)
{
    if (_TWBCurseState.x < 0.5) return float4(-16.0, 0.0, 1.0, 1.0);
    float2 uv = xz * _TWBCurseST.xy + _TWBCurseST.zw;
    float4 d = SAMPLE_TEXTURE2D_LOD(_TWBCurseField, sampler_LinearClamp, uv, 0);
    float4 i = SAMPLE_TEXTURE2D_LOD(_TWBCurseInfo, sampler_LinearClamp, uv, 0);
    float2 now = lerp(float2(d.x, i.r), float2(d.y, i.g), saturate(_TWBCurseState.y * _TWBCurseState.w));    // the front glides
    if (d.z > 0.5)                                              // but crystal that a wall takes stands until that has come, and ends right up against it
    {
        float to = TWBC_ToWall(xz);
        now = float2(max(d.y, min(d.x, to)), lerp(i.g, i.r, saturate(to + 0.5)));
    }
    return float4(now, i.b, i.a);
}

// The most it was there, before the last change and after it: less than 0 where no curse can be at this moment.
float TWBC_EverAt(float2 xz)
{
    float4 d = SAMPLE_TEXTURE2D_LOD(_TWBCurseField, sampler_LinearClamp, xz * _TWBCurseST.xy + _TWBCurseST.zw, 0);
    return max(d.x, d.y);
}

// x of FieldAt alone.
float TWBC_EdgeAt(float2 xz)
{
    float4 d = SAMPLE_TEXTURE2D_LOD(_TWBCurseField, sampler_LinearClamp, xz * _TWBCurseST.xy + _TWBCurseST.zw, 0);
    return d.z > 0.5 ? max(d.y, min(d.x, TWBC_ToWall(xz))) : lerp(d.x, d.y, saturate(_TWBCurseState.y * _TWBCurseState.w));
}

// What the walls of light do to crystal that stands at xz. xy: metres it is shoved on; z: how much higher it is heaped, as a
// share of its height; w: 0..1, how much of their light falls on it. Only as far as each of them has come, and hardest right
// at the edge, for that is where it stands (TWBWardWall.shader).
float4 TWBC_PushAt(float2 xz)
{
    float4 push = 0.0;
    int many = min(int(_TWBCurseState.z + 0.5), TWBC_WALLS);
    if (many < 1) return push;
    float inside = TWBC_EdgeAt(xz) / _TWBCurseShove.z, hard = inside > 0.0 ? exp(-1.6 * inside * inside) : exp(4.0 * inside), lit = exp(-2.4 * abs(inside));
    UNITY_LOOP
    for (int i = 0; i < many; i++)
    {
        float4 wall = _TWBCurseWall[i];
        float2 way = xz - wall.xy;
        float r = max(length(way), 0.01), here = wall.w * smoothstep(1.0, 0.25, (r - wall.z) / _TWBCurseShove.z);
        push.xy += way / r * (here * hard * _TWBCurseShove.x);
        push.z = max(push.z, here * hard * _TWBCurseShove.y);
        push.w = max(push.w, here * lit);
    }
    return push;
}

// The light of a wall on a face of the crystal. wall: xy the way to it, z how much of it falls here (TWBC_PushAt).
float3 TWBC_WallLight(float3 n, float3 wall)
{
    return _TWBCurseWallLight.rgb * (wall.z * (0.07 + 0.50 * saturate(dot(n, normalize(float3(wall.x, 0.55, wall.y))))));
}

// The ground's height at xz. (One 16 bit channel: Direct3D 11 and up, Vulkan, Metal.)
float TWBC_GroundAt(float2 xz)
{
    return SAMPLE_TEXTURE2D_LOD(_TWBCurseHeight, sampler_LinearClamp, xz * _TWBCurseHeightST.xy + _TWBCurseHeightST.zw, 0).r * _TWBCurseHeightSpan.x + _TWBCurseHeightSpan.y;
}

// How far a thing standing at xz is in the curse (0..1): where one can walk,
// whether it is inside the edge; elsewhere, how far the curse has climbed.
float TWBC_ReachAt(float2 xz)
{
    float4 f = TWBC_FieldAt(xz);
    return max(f.y, smoothstep(-0.2, 0.6, f.x) * step(0.5, f.w) * 0.9);
}

#define TWBC_FIELD(xz) TWBC_FieldAt(xz)
#define TWBC_CRUSTDATA(uv, dx, dy) SAMPLE_TEXTURE2D_GRAD(_TWBCurseCrustData, sampler_TWBCurseCrustData, uv, dx, dy)

#endif
