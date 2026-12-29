// TWBCloudShadow.shader
// The clouds as the sun sees the ground through them: the picture that hangs before
// the sun as its cookie (DayNightCycle.cs), so that whatever the sun lights has the
// clouds' shadows on it. A texel stands for one ray of light; the cloud on it is where
// the ray comes through the clouds' plane.
Shader "Hidden/TWB/CloudShadow"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TWBSky.hlsl"

            float4 _LightRight, _LightUp, _LightForward;    // the light's own axes
            float4 _Window;                                 // xy: the middle of the picture along them (m), z: its side (m), w: what a closed sky takes

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            Varyings ShadowVertex(uint id : SV_VertexID)
            {
                Varyings o;
                o.positionCS = GetFullScreenTriangleVertexPosition(id);
                o.uv = GetFullScreenTriangleTexCoord(id);
                return o;
            }

            half4 ShadowFragment(Varyings i) : SV_Target
            {
                float2 q = _Window.xy + (i.uv - 0.5) * _Window.z;
                float3 p = _LightRight.xyz * q.x + _LightUp.xyz * q.y;
                p += _LightForward.xyz * ((_TWBSkyClouds.z - p.y) / min(_LightForward.y, -0.05));
                half open = 1.0h - TWBSky_Heaps(p.xz, 0.0) * _Window.w;
                return half4(open, open, open, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
