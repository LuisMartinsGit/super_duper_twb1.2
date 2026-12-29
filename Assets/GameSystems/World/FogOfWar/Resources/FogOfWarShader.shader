Shader "Unlit/FogOfWar"
{
    // FULL-SCREEN, DEPTH-BASED fog of war (2026-10-16).
    //
    // The fog used to be a terrain-hugging sheet drawn over everything, so
    // every pixel was fogged by the GROUND point the sheet passed through —
    // the top of a tree was fogged as the ground BEHIND it, and as the camera
    // panned the tree tops slid in and out of the fog (parallax). Now one
    // full-screen triangle-pair reads the camera depth texture, rebuilds each
    // pixel's real world position, and looks the fog up THERE: a tree top
    // gets its own trunk's fog, a unit is fogged where it stands.
    //
    // Two sources of "visible":
    //   _MainTex  the CPU grid, 4 Hz, crossfaded prev->current: STATIC sight
    //             (buildings) in R/B, explored in G/A.
    //   _LiveVis  the GPU live layer, redrawn every sim tick from the moving
    //             sighted units — no stamp latency, so the fog edge keeps up
    //             with the unit instead of trailing it by up to half a second.
    //   _LiveRev  the same circles accumulated (never cleared), so ground a
    //             unit just uncovered counts as explored before the next CPU
    //             stamp lands — no black flash behind a fast scout.
    Properties
    {
        _MainTex ("Fog Coverage (static vis, revealed, prev)", 2D) = "black" {}
        _LiveVis ("Live Sight", 2D) = "black" {}
        _LiveRev ("Live Explored", 2D) = "black" {}
        _Tint    ("Tint", Color)   = (0,0,0,1)
        _WorldMin("World Min (x,z)", Vector) = (-125, 0, -125, 0)
        _WorldMax("World Max (x,z)", Vector) = ( 125, 0,  125, 0)
        _ExploredA("Explored Alpha", Range(0,1)) = 0.65
        _HiddenA  ("Hidden Alpha",   Range(0,1)) = 1
        _Blend    ("Prev->Current Blend", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            Name "FogOfWar"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_LiveVis); SAMPLER(sampler_LiveVis);
            TEXTURE2D(_LiveRev); SAMPLER(sampler_LiveRev);

            // The map's rectangle and what lies past it (DayNightCycle.cs, WorldEdge.cs).
            float4 _TWBLandRect;
            float4 _TWBLandSpan;    // z: height of the water, w: 1 while there is a terrain
            float4 _TWBSkyBelow;    // x: height of the mist past the edge
            float  _TWBSeaBeyond;     // 1 where the sea goes on past the edge

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Tint;
                float4 _WorldMin;
                float4 _WorldMax;
                float  _ExploredA;
                float  _HiddenA;
                float  _Blend;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings   { float4 positionCS : SV_POSITION; };

            // The mesh is a quad already in clip space (-1..1): no matrices,
            // so it covers the whole screen whatever the camera does.
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = float4(v.positionOS.xy, 0.5, 1.0);
                return o;
            }

            float2 GridUv(float2 xz) { return (xz - _WorldMin.xz) / (_WorldMax.xz - _WorldMin.xz); }

            // What is seen (x) and what was ever seen (y) there. Coverage channels: RG = current
            // (static visible, revealed), BA = the previous push's. Crossfading BEFORE sharpening
            // slides the contour between pushes instead of popping.
            float2 Coverage(float2 uv)
            {
                float4 covs = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0);
                float2 cov = lerp(covs.ba, covs.rg, _Blend);
                float live    = SAMPLE_TEXTURE2D_LOD(_LiveVis, sampler_LiveVis, uv, 0).r;
                float liveRev = SAMPLE_TEXTURE2D_LOD(_LiveRev, sampler_LiveRev, uv, 0).r;
                return float2(max(cov.x, live), max(cov.y, max(liveRev, live)));
            }

            // Where the eye's ray comes down to a height: far away, if it never does.
            float2 Meets(float3 eye, float3 way, float level)
            {
                return eye.xz + way.xz * (way.y < -0.01 ? min((level - eye.y) / way.y, 4000.0) : 4000.0);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 screenUV = i.positionCS.xy / _ScaledScreenParams.xy;

                #if UNITY_REVERSED_Z
                    float depth = SampleSceneDepth(screenUV);
                    bool sky = depth <= 0.0;
                #else
                    float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, SampleSceneDepth(screenUV));
                    bool sky = depth >= 1.0;
                #endif
                float3 worldPos = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
                float2 seen = worldPos.xz, cover = 0.0;
                float off = 0.0;                                // how far past the map's edge
                if (_TWBLandSpan.w > 0.5)
                {
                    // Past the map's edge there is a sky (2026-12-28): it is as dark as
                    // the border before it, or it would show the shape of a map
                    // nobody has explored. The border itself is asked a step inside:
                    // the cells outside of it are never seen.
                    // Water leaves no depth, only its bed does: it is asked where its face is.
                    float2 low = _TWBLandRect.xy, high = low + _TWBLandRect.zw;
                    float water = _TWBLandSpan.z, mist = _TWBSkyBelow.x;
                    bool sea = _TWBSeaBeyond > 0.5, map = all(seen >= low) && all(seen <= high);
                    float3 eye = GetCameraPositionWS(), way = normalize(worldPos - eye);
                    // The cliff a map breaks off in goes on below the mist and is painted as the mist
                    // there (TWBWorldEdge.shader), so the mist's face before it is what is seen. Asked
                    // where the rock is, an unexplored piece of the border stood in the mist as a black
                    // wedge, and the cliff's foot, half of its depth the empty sky's, drew a dark line.
                    float2 face = Meets(eye, way, sea ? water : mist);
                    bool drowned = !sea && worldPos.y < mist && (any(face < low) || any(face > high));
                    if (sky || drowned) seen = face;
                    else if (worldPos.y < water && (map || sea)) seen = Meets(eye, way, water);
                    const float inside = 3.0;
                    low += inside; high -= inside;
                    float2 rim = clamp(seen, low, high), past = seen - rim;
                    // The cliff the map breaks off in leans out by a step or two on its way down
                    // (WorldEdge.asset, leansOut): its foot counts as far out as the mist there.
                    off = max(length(past) - inside - 0.1, 0.0);
                    if (!sea) off += min(off, 2.5) * 4.0;
                    seen = rim;
                    // The further out, the more of the border is asked (2026-12-29): a glimpse over an
                    // explored piece of it is lost in the dark, where it was a strip to the horizon.
                    UNITY_BRANCH if (off > 0.0)
                    {
                        float2 along = float2(-past.y, past.x) / length(past) * (0.4 + min(off, 36.0) / 9.0);
                        for (int k = -8; k <= 8; k++) cover += Coverage(GridUv(clamp(rim + along * k, low, high))) * (9 - abs(k));
                        cover /= 81.0;
                    }
                }
                // Nothing rendered here (the void past the map): no fog, as
                // the old sheet never covered it either.
                else if (sky) return half4(0, 0, 0, 0);

                float2 uv = GridUv(seen);

                // Beyond the fog grid (which already pads the map) is never
                // seen: the same opaque black as unexplored ground.
                if (any(uv < 0.0) || any(uv > 1.0))
                    return half4(_Tint.rgb, _HiddenA);

                if (off <= 0.0) cover = Coverage(uv);

                // Moderate sharpen: tight enough to read as a crisp RTS
                // edge, wide enough not to re-expose texel scallops. Out past
                // the map there is no edge to read, and it only fades.
                float far = saturate(off / 25.0);
                float2 clear = smoothstep(lerp(0.35, 0.45, far), lerp(0.65, 0.98, far), cover);

                float a = lerp(lerp(_HiddenA, _ExploredA, clear.y), 0.0, clear.x);
                return half4(_Tint.rgb, a);
            }
            ENDHLSL
        }
    }
}
