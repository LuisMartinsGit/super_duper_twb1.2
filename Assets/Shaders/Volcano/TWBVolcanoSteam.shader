// TWBVolcanoSteam.shader
// Steam over the vents of Forgefall: white, low, thin, and only out in
// the mountains (smoke from anything built means a building on fire). No
// particle system: one small mesh of quads for all vents
// (TerrainVolcanoPass.cs), and every puff rises, drifts, grows and thins here,
// over and over, each a little behind the last.
//
// Mesh: uv = corner of the quad (-1..1), uv2 = when in the round it starts, a
// number of its own. The object's scale is the size of the vent. Drawn before
// the fog of war (queue 3000), so the fog covers it like everything else.
Shader "TWB/Volcano/Steam"
{
    Properties
    {
        _Colour("Colour", Color) = (0.93, 0.92, 0.92, 1)
        _Opacity("Opacity", Range(0, 1)) = 0.24
        _Seconds("A Puff's Life (s)", Float) = 11
        _Rise("Rise (m)", Float) = 3.9
        _WindDir("Wind Direction (xz)", Vector) = (0.913, 0.408, 0, 0)
        _Drift("Drift (m)", Float) = 8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex SteamVertex
            #pragma fragment SteamFragment
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "../Savannah/TWBSavannahLit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Colour;
                half _Opacity;
                float _Seconds;
                float _Rise;
                float4 _WindDir;
                float _Drift;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 corner     : TEXCOORD0;
                float2 own        : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 puff       : TEXCOORD1;    // xy: corner, z: its number, w: how far through its life
                half2 thin        : TEXCOORD2;    // x: opacity, y: fog
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings SteamVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 vent = TWBS_Pivot();
                float size = length(UNITY_MATRIX_M._m01_m11_m21);
                float when = _Time.y / max(_Seconds, 0.1) + v.own.x + TWBS_Hash(vent.xz * 0.71);
                float life = frac(when), rnd = frac(v.own.y + floor(when) * 0.618);
                float2 stray = float2(rnd - 0.5, frac(rnd * 7.7) - 0.5) * (0.6 + 2.2 * life);
                float3 middle = vent + float3(0.0, 0.1 + life * _Rise * size, 0.0);
                middle.xz += TWBS_WIND_DIR(_WindDir) * (pow(life, 1.5) * _Drift) + stray;
                float s = size * (0.75 + 1.9 * life) * (0.8 + 0.4 * rnd);
                float3 right = UNITY_MATRIX_V._m00_m01_m02, up = UNITY_MATRIX_V._m10_m11_m12;
                o.positionWS = middle + (right * v.corner.x + up * v.corner.y) * s;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.puff = float4(v.corner, rnd, life);
                o.thin = half2(_Opacity * pow(saturate(1.0 - life), 0.9) * smoothstep(0.0, 0.10, life), ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 SteamFragment(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 q = i.puff.xy;
                float swirl = TWBS_Fbm(q * 1.7 + i.puff.z * 31.0 - float2(0.0, i.puff.w * 1.3)) - 0.5;
                float r = length(q) + swirl * 0.55;
                half a = i.thin.x * smoothstep(1.0, 0.15, r) * smoothstep(1.0, 0.8, length(q));
                // Lit from above like a cloud: bright on top, a little grey below.
                half3 c = _Colour.rgb * TWBS_DAYLIGHT * lerp(0.72h, 1.0h, smoothstep(-0.8, 0.7, q.y + swirl));
                return half4(MixFog(c, InitializeInputDataFog(float4(i.positionWS, 1.0), i.thin.y)), a);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
