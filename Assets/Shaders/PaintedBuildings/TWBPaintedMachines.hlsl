// TWBPaintedMachines.hlsl
// What the shaders of the painted buildings share: the building's own space, its
// moving parts and the wave of a level-up (TWBPaintedBuilding.hlsl,
// docs/Design/Art_Direction.md § 6.8). The includer declares _Pieces and the
// wave's numbers (_WaveOn, _DissolveAmount, _Inverted, _WaveOriginY, _WaveSpan,
// _NoiseScale, _NoiseStrength, _AmountPad), and may say how far the doors are
// open (PB_DOORS).

#ifndef TWB_PAINTED_MACHINES_INCLUDED
#define TWB_PAINTED_MACHINES_INCLUDED

// ── spaces ──────────────────────────────────────────────────────────────
// Own: x to the right as one looks at the front, y away to the back, z up. The prefabs look along +Z.
float3 PB_ToOwn(float3 v) { return float3(-v.x, -v.z, v.y); }
float3 PB_FromOwn(float3 v) { return float3(-v.x, v.z, -v.y); }

float3 PB_Turn(float4 q, float3 v) { float3 t = 2.0 * cross(q.yzw, v); return v + q.x * t + cross(q.yzw, t); }
float4 PB_Mul(float4 a, float4 b) { return float4(a.x * b.x - dot(a.yzw, b.yzw), a.x * b.yzw + b.x * a.yzw + cross(a.yzw, b.yzw)); }

float4 PB_Row(uint column, uint row) { return LOAD_TEXTURE2D_LOD(_Pieces, uint2(column, row), 0); }

// ── machines ────────────────────────────────────────────────────────────
// Four rows of the table each: pivot and kind (0 turns, 1 a bellows board, 2 rocks, 3 floats, 4 a door), axis and seconds,
// the bellows' linkage or the angle, share of the turn and how it floats.
#ifndef PB_DOORS
#define PB_DOORS 0.0
#endif

float PB_Press(float4 m, float p)
{
    // A bellows board under its off-centre wheel: the wheel presses, the board follows.
    float y = m.x - m.z * sin(p), z = m.y + m.z * cos(p);
    return atan2(y, z) + acos(clamp(m.w / max(length(float2(y, z)), 1e-4), -1.0, 1.0));
}

// run: how long it has been working, seconds. middle: p is measured from there. hangs: 1 while a door is on its hinges.
void PB_Crank(uint j, float run, inout float3 p, inout float4 q, float3 middle, float hangs)
{
    float4 a = PB_Row(j, 2), b = PB_Row(j, 3), c = PB_Row(j, 4), d = PB_Row(j, 5);
    float way = 6.2831853 * frac(run / b.w), turn = 0.0;
    if (a.w < 0.5) turn = way;
    else if (a.w < 1.5) turn = d.x * (PB_Press(c, way) - PB_Press(c, 0.0));
    else if (a.w < 2.5) turn = c.x * (cos(way) - 1.0);
    else if (a.w > 3.5) turn = c.x * PB_DOORS * hangs;
    float4 r = float4(cos(turn * 0.5), b.xyz * sin(turn * 0.5));
    p = PB_Turn(r, p + middle - a.xyz) + a.xyz - middle;
    if (d.y != 0.0) p.z += d.y * sin(6.2831853 * frac(run / d.z));
    q = PB_Mul(r, q);
}

// ── a level-up passes over it ───────────────────────────────────────────
// The same wave as BuildingLitDissolve and BuildingWaveBand, so the bright seam sits where the building ends.
float PB_WaveHash(float3 p)
{
    p = frac(p * 0.3183099 + float3(0.71, 0.113, 0.419));
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float PB_WaveNoise(float3 p)
{
    float3 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(PB_WaveHash(i), PB_WaveHash(i + float3(1, 0, 0)), f.x), lerp(PB_WaveHash(i + float3(0, 1, 0)), PB_WaveHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(PB_WaveHash(i + float3(0, 0, 1)), PB_WaveHash(i + float3(1, 0, 1)), f.x), lerp(PB_WaveHash(i + float3(0, 1, 1)), PB_WaveHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

void PB_WaveCut(float3 positionWS)
{
    UNITY_BRANCH if (_WaveOn > 0.5)
    {
        float threshold = saturate((positionWS.y - _WaveOriginY) / max(_WaveSpan, 0.001)) + (PB_WaveNoise(positionWS * _NoiseScale) - 0.5) * _NoiseStrength;
        float amount = lerp(-_AmountPad, 1.0 + _AmountPad, _DissolveAmount);
        clip(-(_Inverted > 0.5 ? threshold - amount : amount - threshold));
    }
}

#endif
