// TWBWardPulse.hlsl
// The pulse of a Litharch's ward at a place of the world: on the ground
// (TWBWardPulse.shader), on the water (TWBWardPulseWater.shader), and the wall of
// light it drives against the curse (TWBWardWall.shader). The wave, the edge of
// the circle, the light about the ward's foot, and the light of the wall. Include
// after URP's Core.hlsl and Lighting.hlsl.

#ifndef TWB_WARD_PULSE_INCLUDED
#define TWB_WARD_PULSE_INCLUDED

#include "TWBWardLook.hlsl"
#include "../Curse/TWBCurseField.hlsl"

CBUFFER_START(UnityPerMaterial)
    float4 _Light;
    float4 _Body;
    float4 _Place;
    float4 _Shape;
    float4 _Now;
    float4 _Push;
    float4 _Wall;
    float _Kind;
    float _DrawOrder;
    float _Far;                         // metres the wall has come at most
CBUFFER_END

// So many metres from the middle its wave comes to an end.
float WardWhole() { return _Shape.x + _Push.x; }

// So many metres from the middle nothing is left of it.
float WardEnds() { return WardWhole() + (_Wall.w > 0.0 ? 1.6 : 0.5); }

// How hard the wall pushes so far from the ward (x), and how high it rears up there (y), 0..1: only where the pulse has come up with it.
float2 WardPress(float r) { return _Push.zw * WardSoft(r - 1.2, r - 0.1, _Push.y); }

// x: how bright it is there, y: how much of the ward's colour lies there.
float2 WardPulseAt(float3 world)
{
    float2 p = world.xz - _Place.xz;
    // How wide a pixel is on the ground: wider the flatter one looks at it.
    float3 toEye = GetWorldSpaceNormalizeViewDir(world);
    float eye = LinearEyeDepth(world, UNITY_MATRIX_V), wide = 2.0 * eye / max(abs(UNITY_MATRIX_P._m11) * _ScreenSize.y, 1.0) * 0.85 / max(0.25, toEye.y);
    wide = max(wide, 0.012);
    float front = _Now.w < 0.0 ? WardWhole() * WardFront(_Now.x) : _Now.w;               // the wave of a ward that has a wall runs no farther than that
    float2 s = WardGround(int(_Kind + 0.5), p, _Now.x, _Shape.x, _Shape.y, wide, _Now.z, _Shape.z, _Now.y, _Push.x, front, _Shape.x - _Place.w);
    float snow = _Body.w;
    if (_Wall.w > 0.0)
    {
        float4 curse = TWBC_FieldAt(world.xz);
        float tile = max(_TWBCurseGround.x, 1.0), per = wide / (2.0 * tile), r = length(p);
        float facet = saturate(2.5 * TWBC_CRUSTDATA(TWBC_LayerUV(world.xz, tile), float2(per, 0.0), float2(0.0, per)).z);
        float walk = smoothstep(0.30, 0.70, curse.w);
        s *= 1.0 - 0.85 * walk * smoothstep(-0.1, 0.5, curse.x);    // the wave ends at the wall
        s += WardWallGlow(curse.x, WardPress(r).x, facet) * (_Wall.w * walk * (1.0 - WardSoft(0.2, 1.4, r - WardWhole())));
        snow *= 1.0 - walk * smoothstep(-0.1, 0.4, curse.x);        // none lies on the crystal
    }
    return s * float2(1.0 - 0.6 * snow, 1.0 + snow);                // on snow light is lost, and colour shows
}

// That in the light of the day. n: the way the ground faces; there: how much of it is to be seen.
half4 WardPulseLit(float2 s, float3 light, float3 n, float3 world, float there)
{
    Light sun = GetMainLight();
    float3 lit = sun.color * saturate(dot(n, sun.direction)) + SampleSH(n);
    float cover = min(1.0 - exp(-1.5 * s.y), 0.88) * there;
    float3 c = _Body.rgb * lit * cover + light * s.x * there;
    #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
    float clear = ComputeFogIntensity(InitializeInputDataFog(float4(world, 1.0), 0.0));
    c = c * clear + unity_FogColor.rgb * (1.0 - clear) * cover;
    #endif
    return half4(max(c, 0.0), cover);
}

#endif
