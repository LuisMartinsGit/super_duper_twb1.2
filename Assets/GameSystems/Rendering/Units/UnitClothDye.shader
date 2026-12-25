// Prints a player's copy of a painted unit's textures: the cloth named by _ClothTex is dyed in
// the player's colour, everything else is left as painted. Pass 0 writes the albedo, pass 1 the
// emission. Used once per player and texture by UnitPlayerColor, never while drawing the unit.
//
// The dye keeps the painter's light and dark (_ClothTex: R how much of a texel is cloth, G its
// lightness against its piece's mean, B that mean, on the CIE scale over 100) and takes hue and
// strength from the player's colour. _LutTex then undoes what the game's light and grading do to
// a colour, so the cloth comes out on screen as it was chosen (25 x 25 x 25, square-root steps).
Shader "Hidden/TWB/UnitClothDye"
{
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        [NoScaleOffset] _EmissionTex ("Emission", 2D) = "black" {}
        [NoScaleOffset] _ClothTex ("Cloth (R share, G lightness, B mean)", 2D) = "black" {}
        [NoScaleOffset] _LutTex ("What undoes the grade", 2D) = "white" {}
        _Dye ("Player colour (sRGB)", Vector) = (.2, .55, 1, 1)
        _Tone ("Lightness: base, per player lightness, least, most", Vector) = (17, .30, 0, 100)
        _Keep ("Strength of the colour", Range(0, 1)) = .92
        _Floor ("Share of the albedo that is in the emission", Range(0, 1)) = .32
    }

    HLSLINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    #include "UnitDye.hlsl"

    sampler2D _MainTex, _EmissionTex, _ClothTex;
    float4 _Dye, _Tone;
    float _Keep, _Floor;

    // Gives up strength, never lightness, until the colour can be shown.
    float3 Fit(float3 lab)
    {
        float3 c = RgbOf(lab);
        [loop] for (int i = 0; i < 16; i++)
        {
            if (min(c.r, min(c.g, c.b)) >= .002 && max(c.r, max(c.g, c.b)) <= .93) break;
            lab.yz *= .87;
            c = RgbOf(lab);
        }
        return clamp(c, .002, .93);
    }

    float3 Cloth(float2 uv)
    {
        float3 cloth = tex2D(_ClothTex, uv).rgb, dye = LabOf(Decode(_Dye.rgb));
        float tone = clamp(_Tone.x + _Tone.y * dye.x, _Tone.z, _Tone.w), mean = max(cloth.b * 100.0, 1.0);
        float light = clamp(tone + (cloth.g * 100.0 - 50.0) * (tone > 24.0 ? .85 : .6) * pow(tone / mean, .35), 3.0, 96.0);
        float strength = length(dye.yz) > 6.0 ? min(pow(light / max(dye.x, 8.0), .62), 1.25) * _Keep : 0.0;
        return Undo(Fit(float3(light, dye.yz * strength)));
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
