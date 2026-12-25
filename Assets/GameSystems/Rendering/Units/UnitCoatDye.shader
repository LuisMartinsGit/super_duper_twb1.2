// Prints a player's copy of a soldier's textures, as UnitClothDye does for the Scout, for sheets
// that say more about their cloth (AlanthorSoldierAuthor). _ClothTex: R how much of a texel is
// cloth, G its lightness against its piece's mean, B how bright a cloth it is (0 a coat, 1 a
// shield's face or a crest), A how warm or cool the stroke is. Coat, crest and shield so keep
// their own steps of the player's colour. Pass 0 writes the albedo, pass 1 the emission.
Shader "Hidden/TWB/UnitCoatDye"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        [NoScaleOffset] _EmissionTex ("Emission", 2D) = "black" {}
        [NoScaleOffset] _ClothTex ("Cloth (R share, G lightness, B brightness, A warmth)", 2D) = "black" {}
        [NoScaleOffset] _LutTex ("What undoes the grade", 2D) = "white" {}
        _Dye ("Player colour (sRGB)", Vector) = (.2, .55, 1, 1)
        _Floor ("Share of the albedo that is in the emission", Range(0, 1)) = .32
    }

    HLSLINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    #include "UnitDye.hlsl"

    sampler2D _MainTex, _EmissionTex, _ClothTex;
    float4 _Dye;
    float _Floor;

    // smoothstep that also runs downwards (from > to).
    float Ease(float from, float to, float x) { float t = saturate((x - from) / (to - from)); return t * t * (3.0 - 2.0 * t); }

    bool Shown(float3 c) { return min(c.r, min(c.g, c.b)) >= .002 && max(c.r, max(c.g, c.b)) <= .93; }

    // Gives up as much strength as the screen cannot show, never lightness, and without steps:
    // a stroke that crosses the limit gets no hard edge.
    float3 Fit(float3 lab)
    {
        float3 c = RgbOf(lab);
        if (!Shown(c) || !Shown(RgbOf(float3(lab.x, lab.yz * 1.06))))
        {
            float least = 0.0, most = 1.12;
            [loop] for (int i = 0; i < 9; i++)
            {
                float k = (least + most) * .5;
                if (Shown(RgbOf(float3(lab.x, lab.yz * k)))) least = k; else most = k;
            }
            c = RgbOf(float3(lab.x, lab.yz * min(1.0, least * .95)));
        }
        return clamp(c, .002, .93);
    }

    float3 Cloth(float2 uv)
    {
        float4 cloth = tex2D(_ClothTex, uv);
        float3 dye = LabOf(Decode(_Dye.rgb));
        float strength = length(dye.yz), hue = degrees(atan2(dye.z, dye.y));
        float warm = strength > 12.0 ? Ease(38, 62, hue) * Ease(128, 100, hue) : 0.0;
        float tone = max(15.5, 10.3 - 1.3 * cloth.b + (.25 + .35 * cloth.b) * dye.x + (11.0 - 6.5 * cloth.b) * warm * Ease(50, 72, dye.x));
        float light = clamp(tone + (cloth.g - .5) * 24.0 * (tone > 26.0 ? 1.0 : .8) * pow(tone, .35), 8.0, 95.0);
        float2 ab;
        if (strength < 6.0) ab = float2(dye.y * .5 + 1.0, (dye.z * .5 - 3.0) * Ease(60, 20, light));
        else
        {
            float keep = strength * clamp(pow(light / max(dye.x, 10.0), .55), .25, 1.12) * (.76 + .04 * cloth.b);
            // Yellow and orange go brown in the shade, never green; blue stays clear of purple.
            float turned = radians(hue - warm * 34.0 * saturate(1.0 - light / dye.x) - 11.0 * Ease(-105, -85, hue) * Ease(-50, -65, hue));
            ab = keep * float2(cos(turned), sin(turned));
        }
        float stroke = (cloth.a - .5) * 60.0;
        return Undo(Fit(float3(clamp(light, 10.0, 95.0), ab.x + .12 * stroke, ab.y + stroke)));
    }

    float4 Albedo(v2f_img i) : SV_Target
    {
        float3 painted = tex2D(_MainTex, i.uv).rgb;
        return float4(lerp(painted, Cloth(i.uv), tex2D(_ClothTex, i.uv).r), 1);
    }

    float4 Emission(v2f_img i) : SV_Target
    {
        float3 painted = tex2D(_MainTex, i.uv).rgb;
        return float4(max(tex2D(_EmissionTex, i.uv).rgb + (Cloth(i.uv) - painted) * (tex2D(_ClothTex, i.uv).r * _Floor), 0), 1);
    }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Albedo
            ENDHLSL }
        Pass { HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Emission
            ENDHLSL }
    }
    FallBack Off
}
