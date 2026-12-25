// What the shaders that print a player's copy of a painted unit share: colour measured the way
// the eye does (CIE Lab), and the table that undoes the game's light and grading.
#ifndef TWB_UNIT_DYE_INCLUDED
#define TWB_UNIT_DYE_INCLUDED

static const float3 White = float3(.95047, 1, 1.08883);

float3 Decode(float3 c) { return c <= .04045 ? c / 12.92 : pow((c + .055) / 1.055, 2.4); }

float3 LabOf(float3 rgb)
{
    float3 x = float3(dot(rgb, float3(.4124564, .3575761, .1804375)), dot(rgb, float3(.2126729, .7151522, .0721750)), dot(rgb, float3(.0193339, .1191920, .9503041))) / White;
    const float d = 6.0 / 29.0;
    float3 f = x > d * d * d ? pow(max(x, 1e-9), 1.0 / 3.0) : x / (3.0 * d * d) + 4.0 / 29.0;
    return float3(116.0 * f.y - 16.0, 500.0 * (f.x - f.y), 200.0 * (f.y - f.z));
}

float3 RgbOf(float3 lab)
{
    const float d = 6.0 / 29.0;
    float fy = (lab.x + 16.0) / 116.0;
    float3 f = float3(fy + lab.y / 500.0, fy, fy - lab.z / 200.0);
    float3 x = (f > d ? f * f * f : 3.0 * d * d * (f - 4.0 / 29.0)) * White;
    return float3(dot(x, float3(3.2404542, -1.5371385, -.4985314)), dot(x, float3(-.9692660, 1.8760108, .0415560)), dot(x, float3(.0556434, -.2040259, 1.0572252)));
}

// What undoes the grade: 25 x 25 x 25 colours in square-root steps, the blue slices side by side.
Texture2D _LutTex;

float3 Undo(float3 c)
{
    float3 q = sqrt(saturate(c)) * 24.0;
    int3 i = min((int3)q, 23);
    float3 f = q - i, o = 0;
    [loop] for (int k = 0; k < 8; k++)
    {
        int3 s = int3(k & 1, (k >> 1) & 1, k >> 2);
        float3 w = s ? f : 1.0 - f;
        o += _LutTex.Load(int3((i.z + s.z) * 25 + i.x + s.x, i.y + s.y, 0)).rgb * (w.x * w.y * w.z);
    }
    return o;
}

#endif
