// TWBPaintedBuilding.hlsl
// Buildings painted the way the maps are (docs/Design/Art_Direction.md § 6.8):
// brushwork laid on along every piece, edges worn light on top and dark below,
// the land's own sand, moss, snow or ash on every ledge and at the foot.
//
// There is no texture atlas. A mesh knows which PIECE each of its triangles
// belongs to (a stone, a beam, a strip of cloth) and how far each corner is from
// the four closest worn edges of its face; a small table holds nine numbers of
// four for every piece (colour, brushwork, how it wears, what lies on it), and
// the paint is laid on here. So it is as sharp as the screen from any distance,
// a building that comes down keeps its paint, and one mesh serves every land
// and every owner.
//
// THE BUILDING'S OWN SPACE. The paint is worked out in the space it was designed
// in: x to the right as one looks at the front, y away to the back, z up, metres.
// The prefabs look along +Z, so right is -X and back is -Z there.
//
// Variants (one material each, PaintedBuildingArt):
//   (none)            standing; its machines turn by the clock
//   _TWB_FALLING      coming apart: every loose thing on a track (PaintedBuildingFall)
//   _TWB_CLOTH        the same, for the cloth that sinks onto the rubble
//   _TWB_RISING       being built: one row of the plan for every piece (PaintedBuildingRise)
//
// What changes from frame to frame comes in through _Live, a small texture of the
// one building, never through material numbers: a level-up copies the materials
// while the building may be burning.

#ifndef TWB_PAINTED_BUILDING_INCLUDED
#define TWB_PAINTED_BUILDING_INCLUDED

#include "../Citadel/TWBCitadelLook.hlsl"
#include "TWBPaintedLands.hlsl"

TEXTURE2D(_Pieces);                                         // the table: lamps, moving parts, then the pieces
TEXTURE2D(_Live);                                           // this building now (see the Live rows below)
TEXTURE2D(_Pose);                                           // falling: where every track is
TEXTURE2D(_Plan);                                           // rising: how every piece comes
TEXTURE2D(_Frames);                                         // rising: the few frames that carry whole sections
TEXTURE2D_ARRAY(_Brush);        SAMPLER(sampler_Brush);     // brushwork and grounds
TEXTURE2D_ARRAY(_Pictures);     SAMPLER(sampler_Pictures);  // woven, carved and flowing things

CBUFFER_START(UnityPerMaterial)
    half4 _BaseColor;            // white; see-through for a plan; lighter under the cursor (HoverTint)
    half4 _StripeColor;          // the owner's lobby colour (BuildingFactionColorMarker)
    float4 _GroundPlane;         // the ground under it: height = x * right + y * back + z; w: 1 = given
    float _Land;                 // TWBPaintedLands.hlsl
    float _Snow;                 // snow over another land, 0..1
    float _Wet;                  // rain
    float _Top;                  // how high the building is painted from dark to light, m
    float _LampCount;
    float _Clock;                // added to the time its machines and cloth run by
    float _Open;                 // how far its doors are open, 0..1
    float4 _Bend;                // a section of a wall follows the wall (PaintedBend): its turn per metre, how far it is stretched along the
                                 // wall (0: this is no section), the ground under its left and its right end
    float4 _Gaps;                // which of its numbered pieces are left out, sixteen in each (PaintedWallGaps)
    float4 _Beat;                // a ward pulses (WardPulseVfx): the height the light in its crystals has reached and half as wide as it is, m;
                                 // how strong it is there; how much brighter everything is that shines by itself
    float _WaveOn;               // a level-up passes over it (BuildingDissolveTransition)
    float _DissolveAmount;
    float _Inverted;
    float _WaveOriginY;
    float _WaveSpan;
    float _NoiseScale;
    float _NoiseStrength;
    float _AmountPad;
    float _SrcBlend;
    float _DstBlend;
    float _ZWrite;
    float _Cull;
CBUFFER_END

#define PB_LAMPS 24
#define PB_FIRST 8               // rows of the table before the pieces
#define PB_ROWS 9

static const half3 PB_Lumi = half3(0.2126, 0.7152, 0.0722);
static const half3 PB_EdgeLight = half3(1.95, 1.86, 1.68);

#if defined(_TWB_FALLING) || defined(_TWB_CLOTH) || defined(_TWB_RISING)
#define PB_ALIVE
#define PB_DOORS LOAD_TEXTURE2D_LOD(_Live, uint2(0, 2), 0).y
#else
#define PB_DOORS _Open
#endif

#include "TWBPaintedMachines.hlsl"

// ── the table ───────────────────────────────────────────────────────────
float4 PB_Piece(uint id, uint row) { return LOAD_TEXTURE2D_LOD(_Pieces, uint2(id & 255u, PB_FIRST + (id >> 8) * PB_ROWS + row), 0); }

// Some pieces have a number: they are left out while its bit is set (PaintedWallGaps). The parapet of a wall-walk is open
// where another wall comes in, and a bolt is gone while the next one is laid on.
bool PB_LeftOut(uint id)
{
    UNITY_BRANCH if (dot(_Gaps, 1.0) < 0.5) return false;
    uint n = uint(PB_Piece(id, 8).w + 0.5) >> 8;
    return n > 0u && n <= 64u && ((uint(_Gaps[(n - 1u) >> 4] + 0.5) >> ((n - 1u) & 15u)) & 1u) != 0u;
}

// ── this building now ───────────────────────────────────────────────────
// row 0, 1: lamps (place and reach; light), row 2: the time every machine has run, how far the doors are open,
// row 3: 0 (rising: progress, seconds since it was finished, 1 = on its own rubble, how far the ruin has come out of the ground;
//           falling: w = how much of the old stones is wiped away, less than 0: nothing)
//        1 (how strongly things glow, how far the old stones have become the new walls, height, lamps)
//        2 (dust on everything: colour, how much)   3 (which of the four soots, shares)
//        4 (the new walls close round the old stones: from, to; first track of the old stones, the one after their last)
//        5 (falling: stretch 1..3, the track of what never moves; rising: the site's clock, seconds of the work as designed)
//        6 (light of the magic that carries a piece)
// row 4: rising: when, by the site's clock, the work passed each PB_STEP of its progress, four of them in every texel
float4 PB_Now(uint column, uint row) { return LOAD_TEXTURE2D_LOD(_Live, uint2(column, row), 0); }

float PB_Time() { return _Time.y + _Clock; }

float PB_Run(uint j)
{
#ifdef PB_ALIVE
    return PB_Now(j, 2).x;
#else
    return PB_Time();
#endif
}

// ── a section of a wall ─────────────────────────────────────────────────
// It is painted and moved as if it stood straight and level; this is where that is on the wall's own line.
float PB_BendAt(float right) { return _Bend.x * _Bend.y * right; }
float3 PB_AboutUp(float3 v, float turn) { float s, c; sincos(turn, s, c); return float3(v.x * c - v.y * s, v.x * s + v.y * c, v.z); }

float3 PB_Follow(float3 p)
{
    if (_Bend.y == 0.0) return p;
    float along = p.x * _Bend.y, turn = _Bend.x * along, s, c;
    sincos(turn, s, c);
    float2 line_ = abs(turn) > 1e-3 ? float2(s, 1.0 - c) / _Bend.x : float2(along, 0.5 * turn * along);
    return float3(line_.x - p.y * s, line_.y + p.y * c, p.z + lerp(_Bend.z, _Bend.w, p.x / 3.0 + 0.5));
}

// ── vertices ────────────────────────────────────────────────────────────
struct PBAttributes
{
    float3 positionOS : POSITION;       // metres, as every other building
    float3 normalOS   : NORMAL;
    float4 tag        : TEXCOORD0;      // x, y: place on its picture, z: its piece, w: open to the sky (and the moving part), or its track
    float4 away       : TEXCOORD1;      // how far it is from the four worn edges
    float4 edge0      : TEXCOORD2;      // the way out over each edge, and how far that edge looks up
    float4 edge1      : TEXCOORD3;
    float4 edge2      : TEXCOORD4;
    float4 edge3      : TEXCOORD5;
#ifdef PB_ALIVE
    float4 more       : COLOR;          // falling: two bytes in each, low: open to the sky in the four states, high: soot in the three broken ones and its moving part
#endif                                  // rising: open to the sky on the site and at the end, its moving part
#ifdef _TWB_CLOTH
    float4 lie1       : TANGENT;        // how it lies after each stretch, w: which way it faces
    float4 lie2       : TEXCOORD6;
    float4 lie3       : TEXCOORD7;
#endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct PBVaryings
{
    float4 positionCS : SV_POSITION;
    nointerpolation uint2 tag : TEXCOORD0;          // piece; 1 = an old stone or something that never moves
    nointerpolation float4 edge0 : TEXCOORD1;
    nointerpolation float4 edge1 : TEXCOORD2;
    nointerpolation float4 edge2 : TEXCOORD3;
    nointerpolation float4 edge3 : TEXCOORD4;
    float4 own      : TEXCOORD5;                    // in the building's own space, w: fog
    float4 normal   : TEXCOORD6;                    // w: how much of a glowing sign is still there
    float3 rest     : TEXCOORD7;                    // where it is when the building stands: the paint stays on it
    float3 restNormal : TEXCOORD8;
    float4 away     : TEXCOORD9;
    float4 open     : TEXCOORD10;                   // x: open to the sky, y: soot, z: light of a machine that starts, w: magic
    float2 uv       : TEXCOORD11;
    nointerpolation half3 owner : TEXCOORD12;
    float3 positionWS : TEXCOORD13;
    float3 normalWS : TEXCOORD14;                   // for the passes that only want the shape
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

// A lobby colour as a building wears it: vivid, not too bright (BuildingFactionColorMarker.PlayerTint), and
// a grey one lighter than the stone behind it.
half3 PB_Owner()
{
    float3 c = LinearToSRGB(max(_StripeColor.rgb, 0.0));
    float hi = max(c.r, max(c.g, c.b)), lo = min(c.r, min(c.g, c.b));
    float s = hi > 1e-4 ? (hi - lo) / hi : 0.0;
    float t = s > 1e-3 ? 1.0 - (1.0 - s) * 0.25 : s;
    // pull every channel away from the brightest until the saturation is t
    c = s > 1e-3 ? hi - (hi - c) * (t / s) : c;
    c = SRGBToLinear(c * 0.8);
    float top = max(c.r, max(c.g, c.b)), low = min(c.r, min(c.g, c.b));
    return c * (1.0 + 0.55 * low / max(top, 1e-6) * min(1.0, dot(c, PB_Lumi) / 0.2));
}

float3 PB_Wind(uint id, float3 p, inout float3 n)
{
    float a = PB_Piece(id, 7).z * clamp(TWBS_GUST_FORCE, 0.5, 1.5);
    if (a == 0.0) return p;
    const float3 k1 = float3(2.1, 1.3, 0.9), k2 = float3(-1.2, 3.1, 1.7), d = float3(0.55, -0.40, 0.62);
    float t = PB_Time(), x = dot(p, k1) - t * 2.1, y = dot(p, k2) - t * 3.3;
    n -= a * dot(n, d) * (cos(x) * k1 + 0.5 * cos(y) * k2) * 2.2;
    return p + d * a * (sin(x) + 0.5 * sin(y));
}

#ifdef _TWB_CLOTH
float3 PB_Unfold(float w)
{
    int i = int(round(w * 32767.0)) + 32768;
    float2 e = float2(float(i & 255), float(i >> 8)) / 255.0 * 2.0 - 1.0;
    float3 n = float3(e, 1.0 - abs(e.x) - abs(e.y));
    if (n.z < 0.0) n.xy = (1.0 - abs(n.yx)) * float2(n.x >= 0.0 ? 1.0 : -1.0, n.y >= 0.0 ? 1.0 : -1.0);
    return normalize(n);
}
#endif

#ifdef _TWB_RISING
#define PB_STEP 0.00055
#define PB_STEPS 2048u

float PB_Passed(uint i) { return PB_Now(i >> 2, 4)[i & 3u]; }

// Seconds since the work passed this much of its progress; less than 0: not yet. The pieces fly at their own
// pace, however slowly the work goes on, and those in the air come down when the workers leave.
float PB_Since(float progress)
{
    float at = max(progress, 0.0) / PB_STEP;
    uint i = uint(at);
    return i + 1u < PB_STEPS ? PB_Now(5, 3).x - lerp(PB_Passed(i), PB_Passed(i + 1u), at - float(i)) : -1.0;
}

float4 PB_Plan(uint id, uint row) { return LOAD_TEXTURE2D_LOD(_Plan, uint2(id & 1023u, (id >> 10) * 6 + row), 0); }

#define PB_SLOW 2.5              // seconds (PaintedRiseData.Slow)

float PB_Ease(uint how, float u)
{
    if (how == 0u) return pow(max(u, 0.0), 1.9);
    if (how == 1u) return pow(min(1.0, u / 0.92), 3.2);
    if (how == 2u) return u * u * (3.0 - 2.0 * u);
    if (how == 3u) return 1.0 - (1.0 - u) * (1.0 - u);
    return u;
}
#endif

// Where this corner is now. False: it is not there.
bool PB_Stand(PBAttributes v, uint id, inout float3 p, inout float3 n, inout float3 rest, inout float4 q, inout PBVaryings o)
{
#if defined(_TWB_FALLING) || defined(_TWB_CLOTH)
    // One column of _Pose for every loose thing: place and size, turn, how much a cloth lies the old and the new way, its middle.
    uint k = uint(v.tag.w * 32767.0 + 0.5);
    float4 l = LOAD_TEXTURE2D_LOD(_Pose, uint2(k, 0), 0), m = LOAD_TEXTURE2D_LOD(_Pose, uint2(k, 2), 0), four = PB_Now(3, 3), old = PB_Now(4, 3), last = PB_Now(5, 3);
    float3 middle = LOAD_TEXTURE2D_LOD(_Pose, uint2(k, 3), 0).xyz;
    uint4 both = uint4(v.more * 65535.0 + 0.5);
    rest = p + middle;
    o.open.x = dot(float4(both & 255u), four) / 255.0;
    o.open.y = dot(float3(both.xyz >> 8), four.yzw) / 255.0;
    o.tag.y = (float(k) > old.z - 0.5 && float(k) < old.w - 0.5) || float(k) == last.y ? 1u : 0u;
    if (l.w < 0.02) return false;
    uint part = both.w >> 8;
    float4 r = LOAD_TEXTURE2D_LOD(_Pose, uint2(k, 1), 0);
    // An open door falls as a shut one does: it swings to as soon as it leaves its hinges.
    if (part > 0u) PB_Crank(part - 1u, PB_Run(part - 1u), p, q, middle, saturate((abs(r.x) - 0.94) / 0.06));
    if (m.z > 0.5) { o.normal.w = l.w; l.w = 1.0; }          // glowing signs go out where they are, they do not shrink into the stone
    p = PB_Turn(r, p * l.w) + l.xyz;
    q = PB_Mul(r, q);
    n = PB_Turn(q, n);
    #ifdef _TWB_CLOTH
    if (m.x + m.y > 0.001)
    {
        float own = 1.0 - m.x - m.y;
        float4 before = last.x < 2.5 ? v.lie1 : v.lie2, after = last.x < 1.5 ? v.lie1 : last.x < 2.5 ? v.lie2 : v.lie3;
        p = p * own + before.xyz * 16.0 * m.x + after.xyz * 16.0 * m.y;
        n = normalize(n * own + PB_Unfold(before.w) * m.x + PB_Unfold(after.w) * m.y + 1e-5);
    }
    #endif
    return true;
#elif defined(_TWB_RISING)
    // One row of the plan for every piece: when it comes, from where, turned how far, how it arrives, on which moving
    // frame it hangs. Scaffolding goes again (its last numbers); on the rubble the ruin's own stones are not repeated.
    float4 a = PB_Plan(id, 0), k = PB_Plan(id, 4), now = PB_Now(0, 3);
    float progress = now.x, age = PB_Since(a.w), designed = PB_Now(5, 3).y;
    uint how = uint(k.x + 0.5), kind = how / 10u, ease = how % 10u;
    if (age < 0.0 || (now.z > 0.5 && kind == 1u)) return false;
    float leaves = saturate(PB_Since(k.z) / (k.w * designed));
    if (leaves >= 1.0) return false;
    float4 b = PB_Plan(id, 1), c = PB_Plan(id, 2), g = PB_Plan(id, 3), f = PB_Plan(id, 5);
    uint part = uint(v.more.z * 255.0 + 0.5);
    if (part > 0u) PB_Crank(part - 1u, PB_Run(part - 1u), p, q, float3(0.0, 0.0, 0.0), 1.0);
    // What takes long (a column that grows with its wall, a balloon that fills) keeps pace with the work itself.
    float takes = b.w * designed, u = saturate(takes > PB_SLOW ? (progress - a.w) / b.w : age / takes), e = PB_Ease(ease, u), left = 1.0 - e;
    float size = (k.y > 0.0 ? saturate(u / k.y) : 1.0) * (1.0 - leaves);
    float3 w = c.xyz * left;
    float angle = length(w);
    float4 r = angle > 1e-5 ? float4(cos(angle * 0.5), w / angle * sin(angle * 0.5)) : float4(1.0, 0.0, 0.0, 0.0);
    p = PB_Turn(r, (p - a.xyz) * (g.xyz + (1.0 - g.xyz) * e) * size) + a.xyz + b.xyz * left;
    q = PB_Mul(r, q);
    p.z += c.w * 4.0 * e * left - 0.35 * leaves * leaves;
    if (g.w != 0.0) { float h = g.w * left; float4 z = float4(cos(h * 0.5), 0.0, 0.0, sin(h * 0.5)); p = PB_Turn(z, p); q = PB_Mul(z, q); }
    int j = int(f.x + 0.5);
    if (j > 0)
    {
        float4 bq = LOAD_TEXTURE2D_LOD(_Frames, uint2(j - 1, 0), 0), bo = LOAD_TEXTURE2D_LOD(_Frames, uint2(j - 1, 1), 0);
        p = PB_Turn(bq, p * float3(1.0, 1.0, bo.w)) + bo.xyz;
        q = PB_Mul(bq, q);
    }
    // On bare ground the ruin comes out of the earth first, stone after stone.
    if (kind == 1u && now.w < 1.0) p.z -= 9.0 * (1.0 - smoothstep(0.0, 1.0, saturate(now.w * 1.5 - 0.5 * frac(float(id) * 0.6180340))));
    n = PB_Turn(q, n);
    float since = now.y - f.w;
    o.open.x = lerp(v.more.x, v.more.y, smoothstep(0.0, 0.16, progress - a.w - b.w));
    o.open.z = f.z > 0.5 ? 0.05 + 0.95 * saturate(since / 0.35) * (1.0 + 0.5 * exp(-3.0 * max(since, 0.0))) : 1.0;
    o.open.w = f.y * 4.0 * u * (1.0 - u);
    o.tag.y = 1u;
    return true;
#else
    uint both = uint(v.tag.w * 32767.0 + 0.5), part = both >> 8;
    o.open.x = float(both & 255u) / 255.0;
    if (part > 0u) { PB_Crank(part - 1u, PB_Run(part - 1u), p, q, float3(0.0, 0.0, 0.0), 1.0); n = PB_Turn(q, n); }
    return true;
#endif
}

PBVaryings PB_Vertex(PBAttributes v)
{
    PBVaryings o = (PBVaryings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    uint id = uint(v.tag.z * 32767.0 + 0.5);
    float3 p = PB_ToOwn(v.positionOS), n = PB_ToOwn(v.normalOS), rest = p, first = n;
    float4 q = float4(1.0, 0.0, 0.0, 0.0);
    o.tag = uint2(id, 0u);
    o.open = float4(1.0, 0.0, 1.0, 0.0);
    o.normal.w = 1.0;
    if (PB_LeftOut(id) || !PB_Stand(v, id, p, n, rest, q, o)) { o.positionCS = float4(2.0, 2.0, 2.0, 1.0); return o; }
    p = PB_Wind(id, p, n);
    o.positionWS = TransformObjectToWorld(PB_FromOwn(PB_Follow(p)));
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS = TransformObjectToWorldNormal(PB_FromOwn(PB_AboutUp(n, PB_BendAt(p.x))));
    o.own = float4(p, ComputeFogFactor(o.positionCS.z));
    o.normal.xyz = n;
    o.rest = rest;
    o.restNormal = first;
    o.uv = v.tag.xy * 32767.0 / 800.0;
    o.away = v.away * 32767.0 / 1024.0;
    o.edge0 = float4(PB_Turn(q, v.edge0.xyz), v.edge0.w);
    o.edge1 = float4(PB_Turn(q, v.edge1.xyz), v.edge1.w);
    o.edge2 = float4(PB_Turn(q, v.edge2.xyz), v.edge2.w);
    o.edge3 = float4(PB_Turn(q, v.edge3.xyz), v.edge3.w);
    o.owner = PB_Owner();
    return o;
}

PBVaryings PB_ShadowVertex(PBAttributes v)
{
    PBVaryings o = PB_Vertex(v);
    if (o.positionCS.x == 2.0 && o.positionCS.w == 1.0 && o.positionCS.y == 2.0) return o;
    o.positionCS = TWBS_ShadowClip(o.positionWS, normalize(o.normalWS));
    return o;
}

// What is not to be drawn here, in every pass.
void PB_Cut(PBVaryings i)
{
    PB_WaveCut(i.positionWS);
#if defined(_TWB_FALLING) || defined(_TWB_CLOTH)
    if (i.normal.w < 0.99 && frac(52.9829189 * frac(dot(floor(i.positionCS.xy), float2(0.06711056, 0.00583715)))) >= i.normal.w) discard;
    // Work begins on the rubble: the new walls close round the old stones from the ground up.
    float wiped = PB_Now(0, 3).w;
    if (i.tag.y > 0u && wiped > -0.5)
    {
        float4 w = PB_Now(4, 3);
        if (w.x + (w.y - w.x) * (0.55 * saturate(i.own.z / 6.5) + 0.45 * frac((atan2(i.own.y, i.own.x) + 2.35619) / 6.28318)) < wiped) discard;
    }
#endif
}

// ── the paint ───────────────────────────────────────────────────────────
// The gradients come with the place, so that only what is needed is read (a branch may not work them out itself).
struct PBSpot { float2 at, dx, dy; };

// first and second axis of a picture that lies over the building, in metres; the pictures are stored bottom up
PBSpot PB_Over(float3 p, float3 dx, float3 dy, float3 across, float3 down, float metres)
{
    PBSpot s;
    s.at = float2(dot(p, across), -dot(p, down)) / metres;
    s.dx = float2(dot(dx, across), -dot(dx, down)) / metres;
    s.dy = float2(dot(dy, across), -dot(dy, down)) / metres;
    return s;
}

half3 PB_Ground(float slice, PBSpot s) { return SAMPLE_TEXTURE2D_ARRAY_GRAD(_Brush, sampler_Brush, s.at, slice, s.dx, s.dy).rgb; }
half3 PB_Picture(float slice, PBSpot s) { return SAMPLE_TEXTURE2D_ARRAY_GRAD(_Pictures, sampler_Pictures, s.at, slice, s.dx, s.dy).rgb; }

float3 PB_Unit(float3 v) { float l = dot(v, v); return l > 1e-12 ? v / sqrt(l) : float3(0.0, 0.0, 1.0); }

float PB_Near(float d, float width, float pixel) { return saturate((width - d) / max(pixel, width * 0.45) + 0.5) * saturate(width / pixel); }

void PB_Edge(float4 edge, float d, float width, float pixel, float wobble, bool flipped, inout float lit, inout float dark, inout float joint, inout float3 bend)
{
    if (d > width * 2.2 + pixel) return;
    d = max(0.0, d) * wobble;
    float up = edge.w;
    if (up < -0.5) { dark = max(dark, 0.55 * PB_Near(d, width * 0.7, pixel)); return; }
    if (flipped) up = 0.6;
    float k = PB_Near(d, width, pixel);
    lit = max(lit, k * smoothstep(0.52, 0.95, up));
    dark = max(dark, k * (1.0 - smoothstep(0.12, 0.48, up)));
    joint = max(joint, PB_Near(d, 0.016, pixel));
    bend += edge.xyz * k;
}

struct PBPaint
{
    float3 albedo;
    float3 light;           // its own
    float3 normal;          // in the building's space, facing the eye
    float open, sheen;
};

float PB_FootHeight(float3 p) { return p.z - dot(_GroundPlane.xyz, float3(p.xy, 1.0)); }

PBPaint PB_LayOn(PBVaryings i, float3 toEye, float metresPerPixel)
{
    PBPaint o;
    uint id = i.tag.x;
    int land = clamp(int(_Land + 0.5), 0, 4);
    float4 t0 = PB_Piece(id, 0), t3 = PB_Piece(id, 3), t4 = PB_Piece(id, 4), t8 = PB_Piece(id, 8);
    int code = int(t8.w + 0.5), kind = int(t4.y + 0.5), stuff = (code >> 5) & 3;
    bool owned = (code & 16) != 0;
    float3 p = i.rest, dx = ddx(p), dy = ddy(p), n = PB_Unit(i.normal.xyz), n0 = PB_Unit(i.restNormal), c = cross(dx, dy);
    PBSpot picture;                                         // its place on its picture
    picture.at = float2(i.uv.x, -i.uv.y);
    picture.dx = ddx(picture.at);
    picture.dy = ddy(picture.at);
    float size = dot(c, c);
    float3 m0 = size > 1e-24 ? c / sqrt(size) : n0;
    if (dot(m0, n0) < 0.0) m0 = -m0;
    bool flipped = dot(n, toEye) < 0.0;
    if (flipped) { n = -n; n0 = -n0; m0 = -m0; }

    float glows = 1.0, grown = 1.0, top = _Top;
#ifdef PB_ALIVE
    float4 state = PB_Now(1, 3);
    glows = state.x; grown = state.y; top = state.z;
#endif

    float3 albedo = t0.rgb, light = 0.0;
    float open = i.open.x * lerp(0.60, 1.0, saturate(p.z * 2.5 + 1.0)), sheen = 0.0;
    float pixel = metresPerPixel * 1.25 / max(0.3, abs(dot(n, toEye)));

    UNITY_BRANCH if (kind == 2)
    {
        // what shines by itself: windows, seams of light, blood, coal
        if (owned) albedo *= i.owner;
        float4 e = PB_Piece(id, 6), s = PB_Piece(id, 7);
        light = e.rgb * (i.open.z * (1.0 + _Beat.w));
        float how = e.w, t = PB_Time(), sky = 0.16 + 0.84 * open;
        if (s.x > -0.5)
        {
            picture.at.y += frac(s.y * t);                  // blood, sand and light run along it
            half3 drawn = PB_Picture(s.x, picture);
            albedo *= drawn;
            if (how < -1.5) light *= drawn;
        }
        if (how < -1.5) light *= (0.72 + 0.34 * sky) * (s.y == 0.0 ? 1.0 + 0.16 * sin(t * 4.3 + i.own.x * 5.0 + i.own.z * 3.0) * sin(t * 2.7 + i.own.y * 4.0) : 1.0 + 0.06 * sin(t * 2.1));
        else if (how < -0.5) { float f = abs(dot(n, toEye)); f = f * f * f; light *= 0.30 + 0.95 * f + float3(0.5, 0.5, 0.0) * f * abs(dot(n, toEye)); light *= 1.0 + 0.05 * sin(t * 1.7); }
        else light *= 0.50 + 0.62 * min(1.0, sky * 1.25);
        int own = code & 15;
        if (own > 3) { if (own > 7) { float g = min(1.0, glows / 0.6); albedo *= 0.05 + 0.95 * g; light *= g; } light *= min(1.0, glows); }
        float so = smoothstep(0.15, 0.9, i.open.y);
        if (how > -1.5) { light *= 1.0 - so; albedo = albedo * (1.0 - so) + 0.016 * so; }
    }
    else
    {
        if (owned)
        {
            albedo *= i.owner;
            float y = dot(albedo, PB_Lumi);
            albedo = max(0.0, y + (albedo - y) * 0.95);
            y = max(1e-4 * t8.y, dot(albedo, PB_Lumi));
            float floor_ = (code & 128) != 0 ? 0.028 * t8.y : 0.0;
            albedo *= sqrt(y * y + floor_ * floor_) / y;                 // no cloth is darker than the painting's darkest
        }
        if (stuff == 1) albedo *= TWBPB_Rock[land];
        else if (stuff == 2) albedo *= 0.84 * pow(TWBPB_Rock[land], 0.8);
        else if (stuff == 3) albedo *= TWBPB_Wood[land];

        float grain = TWBS_Fbm(p.xy * 0.9 + p.z * 0.37);
        int4 slices = TWBPB_Slices[land];
        UNITY_BRANCH if (kind == 1)
        {
            // trodden ground that belongs to the building
            float4 yard = TWBPB_Yard[land];
            float k = smoothstep(0.42, 0.62, TWBS_Fbm(p.xy * 0.55 + float2(3.1, 0.0)));
            albedo = lerp(PB_Ground(slices.z, PB_Over(p, dx, dy, float3(1, 0, 0), float3(0, -1, 0), yard.w)), PB_Ground(slices.w, PB_Over(p, dx, dy, float3(1, 0, 0), float3(0, -1, 0), TWBPB_Blown[land].w)), k) * yard.rgb * (0.88 + 0.24 * TWBS_Fbm(p.xy * 0.31 + float2(0.0, 9.0)));
        }
        else
        {
            float4 t1 = PB_Piece(id, 1), t2 = PB_Piece(id, 2), t5 = PB_Piece(id, 5);
            albedo *= 1.0 + (t8.z - 1.0) * (1.0 - grown);

            // the brush goes along the piece, or across it
            int way = int(t4.z + 0.5);
            float3 a;
            if (way == 2 || (way == 0 && abs(m0.z) > 0.965)) { float h = way == 2 ? 0.0 : t3.x * 6.283; a = float3(cos(h), sin(h), 0.0); }
            else if (way == 1) a = t5.xyz;
            else a = float3(-m0.y, m0.x, 0.0);
            a -= m0 * dot(a, m0);
            if (dot(a, a) < 1e-4) a = abs(m0.y) > 0.99 ? float3(1.0, 0.0, 0.0) : float3(m0.z, 0.0, -m0.x);
            a = normalize(a);
            float3 b = cross(m0, a);
            if (way == 0 && b.z < 0.0) b = -b;
            PBSpot brush = PB_Over(p, dx, dy, a, -b, t2.w);
            brush.at += float2(t3.x * 171.3, -t3.x * 93.1) / t2.w;
            float3 stroke = PB_Ground(t0.w, brush) * TWBPB_OWN_LIGHT;
            albedo *= 1.0 + (stroke - 1.0) * t5.w;
            UNITY_BRANCH if (t8.x > 0.0) albedo *= 1.0 + (PB_Picture(PB_Piece(id, 7).x, picture) * 1.18 - 1.0) * t8.x;

            // dark and cool at the foot, light and warm at the head: in every piece, and over the whole building
            float inPiece = saturate((p.z - t3.z) / max(0.05, t3.w)), inAll = smoothstep(0.0, 0.85, p.z / top);
            float broad = smoothstep(0.35, 0.65, TWBS_Fbm(float2(p.x + p.z * 0.6, p.y + p.z * 0.35) * 0.30 + float2(5.0, 0.0))), g1 = min(1.0, t3.w / 0.8) * 0.13;
            albedo *= 1.0 - g1 + 2.0 * g1 * inPiece;
            float plain = owned ? 0.75 : 1.0;
            albedo *= 1.0 + (lerp(float3(0.80, 0.79, 0.85), float3(1.13, 1.10, 1.04), inAll) - 1.0) * plain;
            albedo *= 1.0 + (lerp(float3(0.86, 0.87, 0.92), float3(1.12, 1.09, 1.03), broad) - 1.0) * plain;
            albedo *= 1.0 + t4.w * (n0.z * 0.62 - 0.10);
            albedo = lerp(albedo, float3(0.050, 0.050, 0.060), t2.z * smoothstep(0.56, 0.74, TWBS_Fbm(float2((p.x + p.y * 0.83) * 1.3, p.z * 0.16))) * (1.0 - smoothstep(0.1, 0.5, n0.z)));

            // worn edges
            float lit = 0.0, dark = 0.0, joint = 0.0, width = t1.x * (0.68 + 0.64 * frac(t3.x * 13.7)), px = pixel * 0.85;
            float3 bend = 0.0;
            UNITY_BRANCH if (width > 0.0 && min(min(i.away.x, i.away.y), min(i.away.z, i.away.w)) < width * 2.2 + px)
            {
                float wobble = 0.72 + 0.56 * TWBS_Noise(float2(p.x * 6.1 + p.z * 4.3, p.y * 6.1 - p.z * 3.7));
                PB_Edge(i.edge0, i.away.x, width, px, wobble, flipped, lit, dark, joint, bend);
                PB_Edge(i.edge1, i.away.y, width, px, wobble, flipped, lit, dark, joint, bend);
                PB_Edge(i.edge2, i.away.z, width, px, wobble, flipped, lit, dark, joint, bend);
                PB_Edge(i.edge3, i.away.w, width, px, wobble, flipped, lit, dark, joint, bend);
            }
            albedo = lerp(albedo, min(1.0, albedo * PB_EdgeLight), lit * t1.y);
            albedo = lerp(albedo, float3(0.020, 0.019, 0.028), max(dark * t1.z, joint * t1.w * (1.0 - 0.6 * lit)) * (0.30 + 0.70 * saturate(dot(albedo, PB_Lumi) / 0.13)));

            // the land lies on it: blown against the foot, and on every ledge
            float4 blown = TWBPB_Blown[land], lies = TWBPB_Lies[land];
            float over = PB_FootHeight(p), above = blown.x * (0.7 + 0.6 * grain);
            float foot = blown.y * t2.y * (1.0 - smoothstep(0.0, above, over)) * smoothstep(0.24, 0.60, grain + 0.25 * (1.0 - saturate(over / blown.x)));
            UNITY_BRANCH if (foot > 0.01) { float4 f = TWBPB_Foot[land]; albedo = lerp(albedo, PB_Ground(slices.y, PB_Over(p, dx, dy, float3(1.0, 0.3, 0.0), float3(0, -1, -1), f.w)) * f.rgb, foot); }
            float hold = owned ? t2.x : min(1.0, t2.x * blown.z);
            float ledge = lies.x * hold * smoothstep(lies.y, lies.z, n0.z + (grain - 0.5) * 0.55), deep = grain * 0.70 + (1.25 - (stroke.x + stroke.y + stroke.z) * 0.3333) * 0.55;
            UNITY_BRANCH if (ledge > 0.01) { float4 f = TWBPB_Ledge[land]; albedo = lerp(albedo, PB_Ground(slices.x, PB_Over(p, dx, dy, float3(1, 0, 0), float3(0, -1, 0), f.w)) * f.rgb, ledge * (0.42 + 0.58 * smoothstep(0.30, 0.62, deep + lies.w)) * (1.0 - 0.35 * lit)); }
            UNITY_BRANCH if (_Snow > 0.0)
            {
                float4 s = TWBPB_Lies[2], f = TWBPB_Ledge[2];
                float snow = _Snow * s.x * (owned ? t2.x : min(1.0, t2.x * TWBPB_Blown[2].z)) * smoothstep(s.y, s.z, n0.z + (grain - 0.5) * 0.55);
                UNITY_BRANCH if (snow > 0.01) albedo = lerp(albedo, PB_Ground(TWBPB_Slices[2].x, PB_Over(p, dx, dy, float3(1, 0, 0), float3(0, -1, 0), f.w)) * f.rgb, snow * (0.42 + 0.58 * smoothstep(0.30, 0.62, deep + s.w)) * (1.0 - 0.35 * lit));
            }
            if (t4.x > 0.0) n = normalize(n + bend * t4.x);
            sheen = t3.y;
            // painted crystal has a light of its own in the table, and it wakes when the ward pulses
            UNITY_BRANCH if (_Beat.z > 0.0) { float off = (p.z - _Beat.x) / max(_Beat.y, 1e-3); light = PB_Piece(id, 6).rgb * (_Beat.z * exp(-off * off) * (1.0 - smoothstep(0.15, 0.9, i.open.y))); }
        }

        // soot in broad strokes, dust on whatever looks up now, water
        float so = i.open.y;
        UNITY_BRANCH if (so > 0.003)
        {
            float z = 0.55 * TWBS_Fbm(float2(p.x + 0.4 * p.y, p.z + 0.5 * p.y)) + 0.45 * TWBS_Noise(float2((p.x - 0.6 * p.y) * 3.1, (p.z - 0.4 * p.y) * 1.7));
            so = smoothstep(0.10, 0.85, so * 1.45 - 0.60 * z * (1.2 - so));
            albedo = albedo * (1.0 - so) + (float3(0.021, 0.018, 0.019) + 0.10 * albedo) * so;
            sheen *= 1.0 - 0.8 * so;
        }
#if defined(_TWB_FALLING) || defined(_TWB_CLOTH)
        float4 coat = PB_Now(2, 3);
        UNITY_BRANCH if (coat.w > 0.0 && (code & 1) == 1)
        {
            float a = 0.62 * TWBS_Fbm(float2(i.own.x / 1.1 + 0.1 * i.own.z, i.own.y / 1.1)) + 0.38 * TWBS_Noise(float2(i.own.x + i.own.z, i.own.y - i.own.z) * 2.6);
            float k = min(0.92, coat.w * ((code & 2) == 2 ? 0.55 : 1.0) * (0.34 + 0.66 * max(0.0, n.z)) * (0.35 + 1.15 * a));
            albedo = albedo * (1.0 - k) + coat.rgb * (0.85 + 0.3 * a) * k;
            sheen *= 1.0 - 0.8 * k;
        }
#endif
        UNITY_BRANCH if (_Wet > 0.0)
        {
            float w = _Wet * min(1.0, PB_Piece(id, 7).w + 0.25);
            albedo *= 1.0 - 0.42 * w * saturate(1.3 - albedo);
            sheen = max(sheen, w * (0.25 + 0.5 * max(0.0, n.z)));
        }
    }
    o.albedo = albedo;
    o.light = light;
    o.normal = n;
    o.open = open;
    o.sheen = sheen;
    return o;
}

// ── light ───────────────────────────────────────────────────────────────
// Its own lamps and fires, by the table or as they burn now. The lights the game hangs in the world come on top.
float3 PB_Lamps(float3 p, float3 n)
{
#ifdef PB_ALIVE
    int count = int(PB_Now(1, 3).w + 0.5);
#else
    int count = int(_LampCount + 0.5);
#endif
    float3 sum = 0.0;
    UNITY_LOOP for (int j = 0; j < min(count, PB_LAMPS); j++)
    {
#ifdef PB_ALIVE
        float4 a = PB_Now(j, 0);
#else
        float4 a = PB_Row(j, 0);
#endif
        float3 v = a.xyz - p;
        float d2 = dot(v, v), reach = a.w * a.w;
        if (d2 < reach)
        {
#ifdef PB_ALIVE
            float3 c = PB_Now(j, 1).rgb;
#else
            float3 c = PB_Row(j, 1).rgb;
#endif
            float w = d2 / reach;
            w = 1.0 - w * w;
            w *= w;
            sum += c * max(dot(v, n) / (sqrt(d2) + 1e-5), 0.0) * w / max(d2, 0.08);
        }
    }
    return sum;
}

float PB_MetresPerPixel(float3 positionWS)
{
    float away = unity_OrthoParams.w > 0.5 ? 1.0 : distance(GetCameraPositionWS(), positionWS);
    return 2.0 * away / max(abs(UNITY_MATRIX_P._m11) * _ScreenSize.y, 1.0);
}

half4 PB_Shade(PBVaryings i)
{
    float3 toEyeWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    float bent = PB_BendAt(i.own.x);
    float3 toEye = PB_AboutUp(PB_ToOwn(TransformWorldToObjectDir(toEyeWS)), -bent);
    PBPaint s = PB_LayOn(i, toEye, PB_MetresPerPixel(i.positionWS));
    int land = clamp(int(_Land + 0.5), 0, 4);
    float3 nWS = TransformObjectToWorldDir(PB_FromOwn(PB_AboutUp(s.normal, bent))), albedo = s.albedo, glow = s.light;
#ifdef _TWB_RISING
    glow += PB_Now(6, 3).rgb * i.open.w;               // desert magic carries it
#endif

    if (_BaseColor.a < 0.999)
    {
        // A plan of it: white and see-through (PlannedBuildingVisualSystem).
        albedo = _BaseColor.rgb;
        glow = 0.0;
        s.open = 1.0;
        s.sheen = 0.0;
    }
    else albedo *= _BaseColor.rgb;

    InputData inputData = (InputData)0;                    // the light loop of Forward+ asks for it by this name
    inputData.positionWS = i.positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1, 1, 1, 1));
#else
    Light sun = GetMainLight();
#endif
    float nl = saturate(dot(nWS, sun.direction)), seen = sun.shadowAttenuation * sun.distanceAttenuation;
    const float3 deep = float3(0.36, 0.32, 0.42);
    float3 lit = sun.color * (nl * seen * (1.0 - 0.22 * (1.0 - s.open)));
    float3 around = SampleSH(nWS) * (deep + (1.0 - deep) * s.open) + TWBPB_Bounce[land] * TWBS_DAYLIGHT * ((1.0 - max(0.0, s.normal.z)) * (0.45 + 0.55 * s.open)) + PB_Lamps(i.own.xyz, s.normal);
#if defined(_ADDITIONAL_LIGHTS)
    uint layers = GetMeshRenderingLayer(), pixelLightCount = GetAdditionalLightsCount();
    #if USE_FORWARD_PLUS
    for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
    {
        FORWARD_PLUS_SUBTRACTIVE_LIGHT_CHECK
        Light lamp = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
        #ifdef _LIGHT_LAYERS
        if (IsMatchingLightLayer(lamp.layerMask, layers))
        #endif
        around += lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(nWS, lamp.direction)));
    }
    #endif
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light lamp = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1));
        #ifdef _LIGHT_LAYERS
        if (IsMatchingLightLayer(lamp.layerMask, layers))
        #endif
        around += lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * saturate(dot(nWS, lamp.direction)));
    LIGHT_LOOP_END
#endif
    // Beside the lava it is lit by the melt, as the map's own rocks are.
    half3 warm = albedo;
    float3 melt = _BaseColor.a < 0.999 ? 0.0 : TWBLavaGlow(TWBS_MapUV(i.positionWS.xz), i.positionWS, nWS, 1.0, warm);
    albedo = warm;

    float3 colour = albedo * 0.96 * (lit + around) + glow + melt;
    if (s.sheen > 0.0)
    {
        float3 h = normalize(sun.direction + toEyeWS);
        colour += s.sheen * smoothstep(0.80, 0.985, saturate(dot(nWS, h))) * (0.25 + 0.75 * seen) * nl * sun.color * (0.70 * albedo + 0.10);
    }
    colour = MixFog(max(colour, 0.0), InitializeInputDataFog(float4(i.positionWS, 1.0), i.own.w));
    return half4(colour, _BaseColor.a);
}

#endif
