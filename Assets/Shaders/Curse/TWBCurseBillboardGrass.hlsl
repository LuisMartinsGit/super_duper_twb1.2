// TWBCurseBillboardGrass.hlsl
// Puts itself between URP's grass input and its passes: every pass spreads a
// blade's corners from its foot with TerrainBillboardGrass, and here that asks
// first whether the foot stands in the curse.

#ifndef TWB_CURSE_BILLBOARD_GRASS_INCLUDED
#define TWB_CURSE_BILLBOARD_GRASS_INCLUDED

#include "TWBCurseField.hlsl"

void TWBC_BillboardGrass(inout float4 pos, float2 offset)
{
    float2 xz = TransformObjectToWorld(pos.xyz).xz;
    float4 curse = TWBC_FieldAt(xz);
    offset *= 1.0 - max(smoothstep(-1.55, -0.55, curse.x + TWBC_Chip(xz)), smoothstep(0.05, 0.20, curse.y));
    TerrainBillboardGrass(pos, offset);
}

#define TerrainBillboardGrass TWBC_BillboardGrass

#endif
