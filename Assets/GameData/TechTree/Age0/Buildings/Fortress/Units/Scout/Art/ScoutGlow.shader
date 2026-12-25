// The soft light round the Scout's flame or crystal: one particle that always faces the camera,
// drawn with no picture. A bright heart and a wide faint skirt, added to what is behind it.
Shader "TWB/Units/Scout Glow"
{
    Properties
    {
        [HDR] _Color ("Colour of the light (linear)", Color) = (1, .46, .14, 1)
        _Width ("Width of the particle (m)", Float) = 2.6
        _Heart ("Heart: strength, radius (m)", Vector) = (.42, .13, 0, 0)
        _Skirt ("Skirt: strength, radius (m)", Vector) = (.15, .36, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Heart, _Skirt;
                float _Width;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 awayFog : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.awayFog = float3((v.uv - .5) * _Width, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float d = dot(i.awayFog.xy, i.awayFog.xy), edge = _Width * _Width * .25;
                float2 bell = exp(-d / (2 * float2(_Heart.y * _Heart.y, _Skirt.y * _Skirt.y)));
                float glow = dot(bell, float2(_Heart.x, _Skirt.x)) * saturate(1 - d / edge);       // nothing is left at the rim
                return half4(MixFogColor(_Color.rgb * glow, half3(0, 0, 0), i.awayFog.z), 0);      // fog hides it, and adds nothing
            }
            ENDHLSL
        }
    }
    FallBack Off
}
