// TWBWardLook.hlsl
// The pulse of a Litharch's ward (docs/Design/Art_Direction.md § 6.8): a wave of
// light that runs over the ground from the ward to the edge of its circle, and
// the small crystals it throws up. Plain functions without a Unity call: the
// decal on the ground (TWBWardPulse.shader) and the crystals
// (TWBWardShards.shader) go by one clock and one front, and the same code can be
// run outside the engine.
//
// Every ward has a hand of its own, so that it is known by its pulse alone, also
// by someone who cannot tell its colour from another's:
//   0  Cleansing   rings on still water; drops leap up
//   1  Healing     seven soft arms that turn inward; leaves drift to the ward
//   2  Lookout     a measured circle with its ticks, and a beam that looks once
//                  all round; pages rise out of the lens
//   3  Bounty      squares of gold, one in every build cell; cubes hop, and leap
//                  out of the ward when it has paid
//   4  Repair      a toothed ring, cracks that close behind it; slabs lock into
//                  place, sparks off the clamp
//
// The Cleansing Ward's wave does something where it arrives: it pushes back the
// curse. Its front runs on past the ward's circle through the band it thins
// (beyond), and wherever it meets the crystal a wall of light stands (WardWall),
// which it drives on. A Cleanse Pulse does the same.
//
// Times are seconds since the pulse. Places are metres from the middle of the
// ward, on the ground x along the world's x and y along its z: the wards stand
// square to the build grid, and so do the Bounty Ward's squares.

#ifndef TWB_WARD_LOOK_INCLUDED
#define TWB_WARD_LOOK_INCLUDED

#define WARD_WAVE 1.25                  // until the front is at the edge
#define WARD_CELL 2.0                   // a build cell (BuildGrid.CellSize)
#define WARD_ROUND 6.2831853

float WardHash(float2 p)
{
    p = frac(p * float2(0.1031, 0.1030));
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x);
}

float WardNoise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(WardHash(i), WardHash(i + float2(1.0, 0.0)), f.x), lerp(WardHash(i + float2(0.0, 1.0)), WardHash(i + float2(1.0, 1.0)), f.x), f.y);
}

float WardSoft(float from, float to, float x) { float u = saturate((x - from) / (to - from)); return u * u * (3.0 - 2.0 * u); }

float WardBump(float off, float wide) { float q = off / wide; return exp(-q * q); }

// A line so wide to either side. Thinner than a pixel it grows fainter, not broken.
float WardLine(float off, float wide, float pixel) { return saturate((wide - abs(off)) / pixel + 0.5) * min(1.0, wide * 2.0 / pixel); }

// How far the front is, as a share of the radius: fast at first, then slower.
float WardFront(float t) { return 1.0 - pow(1.0 - saturate(t / WARD_WAVE), 2.4); }

// When it gets so far.
float WardArrives(float share) { return WARD_WAVE * (1.0 - pow(1.0 - min(share, 0.999), 1.0 / 2.4)); }

// Metres to the nearest crack in a floor of stones about a metre and a half across.
float2 WardStone(float2 cell) { return cell + 0.15 + 0.7 * float2(WardHash(cell), WardHash(cell.yx + float2(7.3, 3.1))); }
float WardCracks(float2 p)
{
    p /= 1.7;
    float2 cell = floor(p), mine = 0.0;
    float nearest = 9.0, edge = 9.0;
    int a, b;
    for (a = -1; a <= 1; a++)
        for (b = -1; b <= 1; b++)
        {
            float2 q = WardStone(cell + float2(a, b)) - p;
            float d = dot(q, q);
            if (d < nearest) { nearest = d; mine = q; }
        }
    for (a = -2; a <= 2; a++)
        for (b = -2; b <= 2; b++)
        {
            float2 q = WardStone(cell + float2(a, b)) - p, across = q - mine;
            float l = dot(across, across);
            if (l > 1e-5) edge = min(edge, dot(0.5 * (mine + q), across) / sqrt(l));
        }
    return edge * 1.7;
}

// ── the wave on the ground ──────────────────────────────────────────────
// x: light. y: how much of the ward's own colour covers the ground under it. The light is what shows on dark ground, the colour
// what shows on snow and bright sand. front: metres it has come.
float2 WardWave(int kind, float2 p, float t, float radius, float front, float pixel)
{
    if (t < 0.0 || t > WARD_WAVE + 0.95) return 0.0;
    float r = length(p), a = atan2(p.y, p.x), u = saturate(t / WARD_WAVE), d = front - r;     // d: metres behind the front
    float goes = 1.0 - WardSoft(0.72, 1.0, u), behind = WardSoft(-pixel, pixel, d);
    float2 wave = 0.0;
    if (kind == 0)
    {
        // Each ring has a bright crest and a dark trough at its heel, as on water.
        float e = d + 0.22 * (WardNoise(p * 0.9 + float2(3.0, 0.0)) - 0.5);
        for (int k = 0; k < 3; k++)
        {
            float wide = 0.13 + 0.05 * k + pixel * 0.5, high = k == 0 ? 1.0 : k == 1 ? 0.60 : 0.34, off = e - 0.14 - 0.95 * k;
            wave += high * float2(WardBump(off, wide), 0.95 * WardBump(off - 0.30, wide * 1.35));
        }
        float film = exp(-max(e, 0.0) / 1.8) * behind;
        wave = (wave + film * float2(0.14, 0.30)) * goes;
    }
    else if (kind == 1)
    {
        float arm = 0.5 + 0.5 * cos(7.0 * (a + 0.16 * r) + 1.5 * t), trail = exp(-max(d, 0.0) / 1.9) * behind, crest = WardBump(d - 0.12, 0.16 + pixel * 0.5);
        wave = float2(trail * (0.22 + 0.72 * arm * arm) + crest * (0.40 + 0.60 * arm), trail * (0.35 + 0.65 * arm) + 0.6 * crest) * goes;
    }
    else if (kind == 2)
    {
        const float ticks = 48.0;
        float turn = a / WARD_ROUND * ticks, off = (frac(turn + 0.5) - 0.5) * WARD_ROUND / ticks * r, n = floor(turn + 0.5);
        bool longer = abs(n - 4.0 * floor(n / 4.0 + 0.5)) < 0.5;
        float reach = longer ? 1.25 : 0.60, wide = longer ? 0.060 : 0.038;
        float ring = WardLine(d - 0.05, 0.055, pixel), tick = WardLine(off, wide, pixel) * WardSoft(-pixel, pixel, d - 0.12) * WardSoft(-pixel, pixel, reach - d);
        float mark = max(ring, 0.9 * tick);
        wave = float2(1.25 * mark + 0.08 * exp(-max(d, 0.0) / 1.2) * behind, 2.8 * mark + 0.30 * exp(-max(d, 0.0) / 1.2) * behind) * goes;
        // The beam turns once, out as far as the ward's circle: a sharp edge, and close behind it the light dies away. It covers more
        // than it lights, for blue light on sand is violet, and violet is the curse's.
        float back = frac((WARD_ROUND * saturate(t / 1.5) - a - 2.3562) / WARD_ROUND) * WARD_ROUND;             // how long ago it passed here, as an angle
        float2 beam = 0.34 * exp(-back / 0.20) * float2(1.0, 4.0) + (back < 1.0 ? 0.70 * WardLine(back * r, 0.055, pixel) : 0.0) * float2(1.0, 3.0);
        wave += beam * (WardSoft(0.9, 2.2, r) * (1.0 - WardSoft(0.8, 1.0, t / 1.5)));
    }
    else if (kind == 3)
    {
        float2 cell = floor(p / WARD_CELL + 0.5) * WARD_CELL, off = abs(p - cell);
        float far = max(abs(cell.x), abs(cell.y)), one = WardHash(cell + 31.0), other = WardHash(cell.yx + 57.0);
        float v = (t - WardArrives(far / radius)) / 0.68;
        if (far > 0.5 && length(cell) < radius - 0.8 && v > 0.0 && v < 1.0)
        {
            float grown = 0.86 * (1.0 - pow(1.0 - v, 3.0)) * (0.60 + 0.40 * one), e = max(off.x, off.y), rim = WardLine(e - grown + 0.06, 0.065, pixel), body = saturate((grown - e) / pixel + 0.5);
            wave = float2(1.50 * rim + 0.26 * body, 0.60 * rim + 2.20 * body) * pow(1.0 - v, 1.3) * (0.60 + 0.40 * other);
        }
    }
    else
    {
        const float teeth = 40.0;
        float tooth = 0.32 * WardSoft(0.44, 0.56, abs(frac(a / WARD_ROUND * teeth) - 0.5) * 2.0), e = d - tooth;
        float band = WardSoft(-pixel, pixel, e) * WardSoft(-pixel, pixel, 0.52 - e), trail = e > 0.5 ? exp(-(e - 0.5) / 1.0) : 0.0;
        wave = float2(0.95 * band + 0.20 * trail, 1.15 * band + 0.65 * trail) * goes;
        // Behind it the ground is cracked for a moment, and the cracks close.
        float v = (t - WardArrives(r / radius)) / 0.85;
        if (v > 0.0 && v < 1.0)
        {
            float crack = saturate((0.095 * (1.0 - v) - WardCracks(p)) / pixel + 0.5) * pow(1.0 - v, 0.7);
            wave += crack * float2(0.75, 1.25);
        }
    }
    return wave * (1.0 - 0.45 * saturate(r / radius));
}

// The edge of the ward's circle, there as long as the ward stands. x: line, y: how much of the ward's colour lies under it.
float2 WardEdge(int kind, float2 p, float radius, float pixel)
{
    float r = length(p), a = atan2(p.y, p.x), off = r - radius, on = 0.0;
    if (kind == 0) on = WardLine(off + 0.10, 0.045, pixel) + 0.6 * WardLine(off + 0.46, 0.025, pixel);
    else if (kind == 1)
    {
        float q = frac(7.0 * (a + 0.16 * r) / WARD_ROUND);
        on = WardLine(off + 0.14 + 0.6 * (q - 0.5), 0.055, pixel) * WardSoft(0.02, 0.12, q) * WardSoft(0.98, 0.88, q);
    }
    else if (kind == 2)
    {
        const float ticks = 48.0;
        float turn = a / WARD_ROUND * ticks, n = floor(turn + 0.5), away = (frac(turn + 0.5) - 0.5) * WARD_ROUND / ticks * r;
        bool longer = abs(n - 4.0 * floor(n / 4.0 + 0.5)) < 0.5;
        on = WardLine(off + 0.06, 0.045, pixel) + 0.8 * WardLine(away, longer ? 0.055 : 0.035, pixel) * WardSoft(-pixel, pixel, -off - 0.12) * WardSoft(-pixel, pixel, (longer ? 0.95 : 0.45) + off);
    }
    else if (kind == 3)
    {
        // The outermost cells of the circle, each with its own square.
        float2 cell = floor(p / WARD_CELL + 0.5) * WARD_CELL, away = abs(p - cell), next = abs(cell) + WARD_CELL;
        if (length(cell) < radius && max(length(float2(next.x, cell.y)), length(float2(cell.x, next.y))) >= radius) on = WardLine(max(away.x, away.y) - 0.62, 0.045, pixel);
    }
    else
    {
        const float teeth = 40.0;
        float e = -off - 0.32 * WardSoft(0.44, 0.56, abs(frac(a / WARD_ROUND * teeth) - 0.5) * 2.0);
        on = WardSoft(-pixel, pixel, e) * WardSoft(-pixel, pixel, 0.11 - e);
    }
    return on;
}

// ── the wall of light ───────────────────────────────────────────────────
// Where the Cleansing Ward's pulse, or a Cleanse Pulse, meets the curse, a wall of light stands (TWBWardWall.shader). The pulse
// drives it on, and it pushes the crystal before it (CurseField.Push, TWBC_PushAt); between two pulses it stands low, and holds.

#define WARD_PANE 1.50796               // a pane of it is so wide, metres: 25 of them on half a circle of 12 m

// How high it stands along its length, as a share of its height: it waves, slowly.
float WardWallTop(float s, float time) { return 0.84 + 0.10 * WardNoise(float2(s * 0.42, time * 0.55)) + 0.06 * WardNoise(float2(s * 1.7 + 9.0, time * 1.3)); }

// Strands of light that climb in it. 0..1
float WardStrands(float s, float h, float time)
{
    float bend = WardNoise(float2(s * 0.50 + 3.0, h * 0.45 - time * 0.55)) - 0.5;
    float a = abs(2.0 * WardNoise(float2(s * 1.55 + 2.6 * bend, h * 0.42 - time * 0.95)) - 1.0), b = abs(2.0 * WardNoise(float2(s * 3.4 - 2.0 * bend + 7.0, h * 0.95 - time * 1.7)) - 1.0);
    a = saturate(1.0 - a * 3.2);
    b = saturate(1.0 - b * 2.6);
    return a * a * 0.8 + b * b * 0.35;
}

// Its panes: a lattice of triangles, points up and points down by turns. x: the lines between them, y: a number of its own for each.
float2 WardPanes(float s, float h, float tall, float pixel)
{
    float row = floor(h / tall), v = h / tall - row, u = s / WARD_PANE + 0.5 * (row - 2.0 * floor(row * 0.5)), k = floor(u), f = u - k;
    float left = f - 0.5 * v, right = 1.0 - f - 0.5 * v, slant = WARD_PANE / sqrt(1.0 + 0.25 * WARD_PANE * WARD_PANE / (tall * tall));
    float off = min(min(abs(left), abs(right)) * slant, min(v, 1.0 - v) * tall), one = left < 0.0 ? k - 0.5 : right < 0.0 ? k + 0.5 : k;
    return float2(WardLine(off, 0.020, pixel), WardHash(float2(one * 2.0 + 0.5, row * 3.0 + 1.5)));
}

// The wall at one place of it. s: metres along it, h: metres over its foot, high: how high it stands here. press: 0..1, how hard it
// pushes. facing: 1 where one looks straight at it, 0 along it. x: light, y: how much of the ward's colour covers what is behind.
float2 WardWall(float s, float h, float high, float press, float time, float facing, float pixel)
{
    float top = high * WardWallTop(s, time), v = h / max(top, 0.05);
    if (v > 1.25 || h < -0.3) return 0.0;
    float body = 1.0 - WardSoft(0.92, 1.00, v), glance = 1.0 - saturate(facing), up = saturate(v);
    glance = 0.30 + 0.70 * glance * glance;                             // one looks through more of it at a glance
    float2 pane = WardPanes(s, h, 1.15, pixel);
    float glint = pane.y * pane.y * (0.40 + 0.60 * sin(time * 1.7 + pane.y * 40.0) * sin(time * 1.7 + pane.y * 40.0));
    float marks = pane.x * 0.50 + WardStrands(s, h, time) * lerp(0.75, 0.40, up);
    float foot = exp(-max(h, 0.0) / (0.10 + 0.12 * press)), crest = WardBump(h - top * 0.97, 0.035 + 0.02 * press + pixel * 0.5) + 0.22 * exp(-abs(top - h) / 0.22) * body;
    float light = body * (glance * (0.12 + 0.24 * press) + glint * (0.10 + 0.34 * press) + marks * (0.28 + 0.62 * press)) + foot * (0.40 + 0.75 * press) + crest * (0.62 + 0.95 * press);
    float cover = body * (0.34 + 0.26 * press) * lerp(1.0, 0.60, up) * lerp(0.8, 1.3, glance) + 0.35 * crest + 0.10 * body * marks;
    return float2(light, cover);
}

// Its light on the ground on both sides of it. d: metres inside the crystal's edge, less than 0 outside. facet: 1 on the cut edges of the
// crystal that lies there.
float2 WardWallGlow(float d, float press, float facet)
{
    float in_ = exp(-max(d, 0.0) / (0.7 + 1.1 * press)) * (0.45 + 1.0 * facet), out_ = exp(min(d, 0.0) / (0.30 + 0.45 * press));
    return (d > 0.0 ? in_ : out_) * float2(0.10 + 0.34 * press, 0.10 + 0.25 * press);
}

// All of it at one place. strength: of the wave. ring: how bright the edge stands. gathers: 0..1, the light the ward draws in
// before it pulses. half_: half as wide as what stands in the middle. beyond: metres the front runs on past the circle; front: metres
// it has come (WardFront, or once there is a wall to drive on, as fast as that goes).
float2 WardGround(int kind, float2 p, float t, float radius, float half_, float pixel, float strength, float ring, float gathers, float beyond, float front, float edge)
{
    float whole = radius + beyond, r = length(p), out_ = max(abs(p.x), abs(p.y)) - half_, inside = WardSoft(-pixel, pixel, whole - r), beside = WardSoft(0.0, 0.35, out_);
    float2 sum = 0.0;
    if (inside > 0.0) sum = WardWave(kind, p, t, whole, front, pixel) * (strength * inside * beside);
    if (abs(r - edge) < 3.0)
    {
        // The front lights it up as it passes, or as it takes it along.
        const float at = WARD_WAVE * 0.86;
        float struck = beyond > 0.0 ? WardSoft(-0.8, 0.1, front - edge) * exp(-max(front - edge, 0.0) / 0.9) : WardSoft(at - WARD_WAVE * 0.16, at + WARD_WAVE * 0.04, t) * exp(-5.0 * max(t - at, 0.0));
        struck *= t >= 0.0 ? strength : 0.0;
        sum += WardEdge(kind, p, edge, pixel) * float2(ring + 0.85 * struck, min(1.0, 2.2 * ring + 0.6 * struck));
    }
    // The light of the ward itself on the ground about its foot.
    float foot = exp(-max(out_, 0.0) / 0.60) * beside * (0.90 * gathers + (t >= 0.0 ? 0.90 * strength * exp(-4.0 * t) : 0.0));
    return sum + foot * float2(1.0, 0.6);
}

// ── the crystals it throws up ───────────────────────────────────────────
float3 WardTurn(float3 v, float3 axis, float by) { float s, c; sincos(by, s, c); return v * c + cross(axis, v) * s + axis * (dot(axis, v) * (1.0 - c)); }

// v, n: a corner of the plain crystal and the way it faces; comes back as where it is now, in metres from the foot of the ward,
// height up. i: which crystal; own: four numbers of its own; place: where on the ground it belongs, and how high the ground is
// there. paid: seconds since a Bounty Ward paid, less than 0: never. top: how high the crystal, lens or clamp of the ward is.
// Returns how much it shines; less than 0: it is not there.
float WardShard(int kind, float i, float4 own, float3 place, float t, float paid, float radius, float top, float strength, inout float3 v, inout float3 n)
{
    float r = length(place.xz), a = atan2(place.z, place.x), k = -1.0, shine = 1.0, about = 0.0, over = 0.0;        // k: how far it is on its way
    float3 at = place, size = 1.0, axis = float3(1.0, 0.0, 0.0);
    const float3 up = float3(0.0, 1.0, 0.0);
    bool some = t >= 0.0 && own.w < 0.05 + 0.95 * strength;              // a common pulse throws up few of them
    if (kind == 3 && paid >= 0.0 && paid < 1.8)
    {
        k = (paid - 0.35 * own.w) / (1.0 + 0.40 * own.x);
        if (k > 0.0 && k < 1.0)
        {
            float out_ = 0.3 + (1.4 + 4.6 * own.y) * k, way = WARD_ROUND * own.z;
            at = float3(cos(way) * out_, lerp(top, 0.12, k) + (4.0 + 5.2 * own.x) * k * (1.0 - k), sin(way) * out_);
            size = 0.125 * WardSoft(0.0, 0.08, k) * WardSoft(1.0, 0.86, k);
            axis = float3(cos(way + 1.5708), 0.0, sin(way + 1.5708));
            over = 3.0 * WARD_ROUND * k;
            shine = 1.4 - k;
        }
    }
    else if (!some) return -1.0;
    else if (kind == 0)
    {
        k = (t - WardArrives(r / radius)) / (0.85 + 0.35 * own.x);
        float s = pow(saturate(sin(3.14159 * saturate(k))), 0.7) * (0.60 + 0.40 * own.z);
        at.y += 0.10 + (0.20 + 1.5 * own.y) * (1.0 - (1.0 - k) * (1.0 - k));
        size = float3(0.11, 0.42, 0.11) * s;
        about = WARD_ROUND * own.w + 2.5 * k;
        shine = 1.2 - 0.7 * k;
    }
    else if (kind == 1)
    {
        k = (t - WardArrives(r / radius)) / (1.10 + 0.30 * own.x);
        float way = a - 1.0 * k, out_ = r * (1.0 - 0.34 * k), s = pow(saturate(sin(3.14159 * saturate(k))), 0.6) * (0.65 + 0.35 * own.z);
        at = float3(cos(way) * out_, place.y + 0.12 + (0.6 + 1.5 * own.y) * k, sin(way) * out_);
        size = float3(0.19, 0.44, 0.045) * s;
        about = 1.5708 - way + 0.7 * sin(5.0 * k + WARD_ROUND * own.w);
        axis = float3(cos(way), 0.0, sin(way));
        over = 0.75 + 0.45 * sin(4.0 * k + WARD_ROUND * own.y);
        shine = 1.0 - 0.6 * k;
    }
    else if (kind == 2 && i < 15.5)
    {
        k = (t - 0.02 - 0.05 * i) / 1.05;
        float way = 2.4 * i + 3.0 * k, out_ = 0.12 + 0.75 * k;
        at = float3(cos(way) * out_, top + 4.4 * (1.0 - pow(1.0 - saturate(k), 1.7)), sin(way) * out_);
        size = float3(0.24, 0.24, 0.022) * (pow(1.0 - saturate(k), 0.6) * WardSoft(0.0, 0.12, k));
        about = way * 1.5;
        axis = float3(cos(way), 0.0, sin(way));
        over = 0.35;
        shine = 1.3 - 0.7 * k;
    }
    else if (kind == 2)
    {
        float way = floor(a / WARD_ROUND * 48.0 + 0.5) / 48.0 * WARD_ROUND;             // on a tick of the circle
        k = (t - WardArrives(r / radius)) / 0.75;
        at = float3(cos(way) * r, place.y + 0.20, sin(way) * r);
        size = float3(0.24, 0.24, 0.024) * WardSoft(1.0, 0.62, k);
        about = -way;
        axis = float3(cos(way), 0.0, sin(way));
        over = 1.5708 * (1.0 - WardSoft(0.0, 0.42, k));
        shine = 1.1 - 0.6 * k;
    }
    else if (kind == 3)
    {
        float2 cell = floor(place.xz / WARD_CELL + 0.5) * WARD_CELL;
        k = (t - WardArrives(max(abs(cell.x), abs(cell.y)) / radius)) / 0.80;
        float s = 0.175 * WardSoft(0.0, 0.15, k) * WardSoft(1.0, 0.86, k);
        at = float3(cell.x, place.y + s + (2.6 + 2.2 * own.x) * k * (1.0 - k), cell.y);
        size = s;
        axis = own.y < 0.5 ? float3(1.0, 0.0, 0.0) : float3(0.0, 0.0, 1.0);
        over = 3.14159 * k;
        shine = 1.0 - 0.4 * k;
    }
    else if (i < 13.5)
    {
        k = t / (0.30 + 0.30 * own.x);
        float way = WARD_ROUND * own.z, out_ = 0.55 + (0.5 + 1.9 * own.y) * k;
        at = float3(cos(way) * out_, top * (1.0 - 0.8 * k * k) + 3.2 * k * (1.0 - k) * own.x, sin(way) * out_);
        size = 0.050 * (1.0 - saturate(k));
        shine = 3.0;
    }
    else
    {
        k = (t - WardArrives(r / radius)) / 1.05;
        float stands = WardSoft(0.0, 0.10, k) * WardSoft(1.0, 0.70, k);
        at.y += -0.36 + 0.64 * stands;
        size = float3(0.38, 0.34, 0.075);
        about = 1.5708 - a;
        axis = float3(-sin(a), 0.0, cos(a));
        over = 0.40 * (1.0 - WardSoft(0.06, 0.20, k));
        shine = 0.9 - 0.7 * k;
    }
    if (k <= 0.0 || k >= 1.0) return -1.0;
    n = normalize(WardTurn(WardTurn(n / max(size, 1e-4), up, about), axis, over));
    v = at + WardTurn(WardTurn(v * size, up, about), axis, over);
    return shine;
}

#endif
