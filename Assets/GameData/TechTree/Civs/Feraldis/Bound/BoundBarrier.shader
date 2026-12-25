// The Rune of Rebuke's sphere: light gathers on the rim, so the units inside
// stay readable (docs/Design/Feraldis_The_Bound.md).
Shader "TWB/VFX/BoundBarrier"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, 0.1, 0.06, 1)
        _Rim ("Rim power", Float) = 2.6
        _Fade ("Fade", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Rim;
                float _Fade;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float3 o : TEXCOORD2; };
            V vert (A i)
            {
                V o;
                o.w = TransformObjectToWorld(i.p.xyz);
                o.p = TransformWorldToHClip(o.w);
                o.n = TransformObjectToWorldNormal(i.n);
                o.o = i.p.xyz;
                return o;
            }
            half4 frag (V i) : SV_Target
            {
                float3 v = normalize(GetWorldSpaceViewDir(i.w));
                float rim = pow(saturate(1.0 - abs(dot(normalize(i.n), v))), _Rim);
                // Rune bands sliding round the sphere.
                float a = atan2(i.o.z, i.o.x) * 1.9098593;
                float band = smoothstep(0.96, 1.0, sin(i.o.y * 62.0)) * step(0.35, frac(a + _Time.y * 0.6 + floor(i.o.y * 9.87) * 0.37));
                float k = (0.07 + rim * 0.9 + band * 0.30) * _Fade;
                return half4(_Color.rgb, saturate(k));
            }
            ENDHLSL
        }
    }
}
