// TWBSunCookie.hlsl
// The clouds' shadows hang before the sun as its cookie (TWBCloudShadow.shader), and
// GetMainLight(shadowCoord, positionWS, shadowMask) lays them on whatever is lit. Here
// the cookie is read without gradients and with a shared sampler: it has no smaller
// pictures, it may be asked for inside a branch, and the terrain's shader has no
// sampler of its own to spare.
//
// Include BEFORE URP's Lighting.hlsl. A shader that has no _LIGHT_COOKIES keyword
// defines it, and is asked for no more variants: without a cookie the light is white.

#ifndef TWB_SUN_COOKIE_INCLUDED
#define TWB_SUN_COOKIE_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#define SampleMainLightCookieTexture TWB_MainLightCookieWithItsOwnSampler
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LightCookie/LightCookieInput.hlsl"
#undef SampleMainLightCookieTexture

real4 SampleMainLightCookieTexture(float2 uv)
{
    return SAMPLE_TEXTURE2D_LOD(_MainLightCookieTexture, sampler_LinearClamp, uv, 0);
}

#endif
