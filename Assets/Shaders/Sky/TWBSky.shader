// TWBSky.shader
// What lies past the map's edge: the sky with its clouds, sun, moon and stars, and
// under the horizon the sea of mist the land ends in (docs/Design/Sky_And_Weather.md
// § 2). Worn by RenderSettings.skybox while a match runs (DayNightCycle.cs).
Shader "TWB/Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Sky"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SkyVertex
            #pragma fragment SkyFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TWBSky.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 to         : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings SkyVertex(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.to = v.positionOS.xyz;
                return o;
            }

            half4 SkyFragment(Varyings i) : SV_Target
            {
                float3 d = normalize(i.to), eye = GetCameraPositionWS();
                if (d.y <= 0.0) return half4(TWBSky_Below(eye, d), 1.0h);
                half3 c = TWBSky_Air(d) + TWBSky_Stars(d) * _TWBSkyZenith.w;
                half disc = smoothstep(_TWBSkyDisc.w - 0.0006h, _TWBSkyDisc.w + 0.0002h, dot(d, _TWBSkyLight.xyz));
                c = lerp(c, _TWBSkyDisc.rgb, disc);
                half4 cloud = TWBSky_Cloud(eye, d, 0.0);
                return half4(lerp(c, cloud.rgb, cloud.a), 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
