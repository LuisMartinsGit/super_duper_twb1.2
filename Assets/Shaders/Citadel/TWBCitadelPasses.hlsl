// TWBCitadelPasses.hlsl
// The depth, normals and shadow passes the Citadel shaders share. The includer
// gives struct Varyings (positionCS, normalWS) and void Cut(Varyings), which
// discards what a cut-out leaves open.

#ifndef TWB_CITADEL_PASSES_INCLUDED
#define TWB_CITADEL_PASSES_INCLUDED

half4 CitadelShadowFragment(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    Cut(i);
    return 0;
}

half CitadelDepthFragment(Varyings i) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    Cut(i);
    return i.positionCS.z;
}

#ifndef CITADEL_LAYERS
#define CITADEL_LAYERS 0u     // extra rendering layers it answers for
#endif

void CitadelDepthNormalsFragment(Varyings i
    , out half4 outNormalWS : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out float4 outRenderingLayers : SV_Target1
#endif
)
{
    UNITY_SETUP_INSTANCE_ID(i);
    Cut(i);
    outNormalWS = TWBS_PackNormal(i.normalWS);
#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer() | CITADEL_LAYERS), 0, 0, 0);
#endif
}

#endif
