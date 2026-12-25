// TWBPaintedLands.hlsl
// What each kind of land lays on a painted building: the sand, moss, snow or ash
// on its ledges and at its foot, the trodden ground round it, and the light the
// ground throws up. Written by the export (tools/blender/painted_buildings);
// the numbers are those of the approved pictures.
//
//   0 dry   1 forest   2 winter   3 volcano   4 savannah
#ifndef TWB_PAINTED_LANDS_INCLUDED
#define TWB_PAINTED_LANDS_INCLUDED

#define TWBPB_OWN_LIGHT 3.33333      // the brushwork is stored this much darker than it is

// x: the ground on the ledges, y: at the foot, z, w: trodden, two of them. Slices of the brushwork.
static const int4 TWBPB_Slices[5] =
{
    int4(11, 11, 12, 11),
    int4(14, 15, 16, 15),
    int4(18, 18, 19, 20),
    int4(23, 23, 24, 25),
    int4(27, 28, 28, 27)
};

// rgb: colour, a: metres of a tile
static const float4 TWBPB_Ledge[5] =
{
    float4(0.92, 0.95, 1.02, 11.5),
    float4(1.25, 1.2, 1.15, 9),
    float4(1.12, 1.12, 1.1, 12),
    float4(1.42, 1.36, 1.3, 11),
    float4(0.95, 0.93, 0.92, 9)
};

static const float4 TWBPB_Foot[5] =
{
    float4(0.86, 0.85, 0.88, 11.5),
    float4(1, 1, 1, 8),
    float4(1.02, 1.02, 1.02, 12),
    float4(1, 0.97, 0.95, 11),
    float4(1, 1, 1, 8)
};

static const float4 TWBPB_Yard[5] =
{
    float4(0.8, 0.76, 0.76, 11),
    float4(1.25, 1.18, 1.1, 8),
    float4(1, 1, 1, 9),
    float4(1.15, 1.12, 1.08, 10.5),
    float4(1, 1, 1, 8)
};

// x: how much lies on a ledge, y, z: from which slope of its normal, w: how whole the cover is
static const float4 TWBPB_Lies[5] =
{
    float4(0.66, 0.62, 0.88, 0.1),
    float4(0.52, 0.66, 0.92, 0.02),
    float4(0.98, 0.34, 0.6, 0.2),
    float4(0.86, 0.56, 0.86, 0.16),
    float4(0.56, 0.62, 0.9, 0.08)
};

// x: how high it is blown against the foot (m), y: how much, z: how well it holds, w: metres of a tile of the second trodden ground
static const float4 TWBPB_Blown[5] =
{
    float4(0.95, 0.8, 1, 11.5),
    float4(0.7, 0.8, 1, 8),
    float4(0.5, 0.92, 2.4, 9),
    float4(0.8, 0.72, 1.35, 8.6),
    float4(0.8, 0.66, 1.15, 9)
};

static const float3 TWBPB_Bounce[5] =
{
    float3(0.62, 0.49, 0.34),
    float3(0.55, 0.5, 0.39),
    float3(0.52, 0.5, 0.47),
    float3(0.44, 0.42, 0.32),
    float3(0.46, 0.36, 0.24)
};

// The old stones and the timber take a little of the land's own colour.
static const float3 TWBPB_Rock[5] =
{
    float3(1.02, 1, 0.96),
    float3(0.96, 1, 0.97),
    float3(0.84, 0.95, 1.17),
    float3(0.9, 0.95, 1.03),
    float3(1.08, 0.98, 0.88)
};

static const float3 TWBPB_Wood[5] =
{
    float3(1, 1, 1),
    float3(0.97, 1, 0.97),
    float3(0.86, 0.95, 1.1),
    float3(0.93, 0.97, 1.02),
    float3(1, 1, 1)
};

// What is stirred up when a building falls.
static const float3 TWBPB_Dust[5] =
{
    float3(0.36, 0.26, 0.17),
    float3(0.16, 0.13, 0.1),
    float3(0.44, 0.48, 0.56),
    float3(0.155, 0.15, 0.14),
    float3(0.36, 0.24, 0.14)
};

#endif
