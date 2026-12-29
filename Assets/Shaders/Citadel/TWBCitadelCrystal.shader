// TWBCitadelCrystal.shader
// The crystals of a wild land (docs/Design/Maps/Trine_Hollow.md § The look): one
// looks into them. Behind every face lie its painted depths, and behind those the
// faces of the far side, each turning the light another way; they move against
// one another as the camera does. The sun shines through, and the face that
// mirrors it flashes.
//
// They have no light of their own: by night they are as dark as the rock. What
// they mirror of a blue sky is nearly grey, or a rose crystal would look purple,
// which is the curse's.
//
// Paint as for rock (TWBCitadelLook.hlsl): r above 0.8 is the thin cut between two
// faces, g the height in the piece, b another tone for every face.
//
// The Sanctum's crystal (_LIGHT_INSIDE, Art_Direction.md § 6.5) is the one that
// shines: from inside, strongest at its foot, so that its faces stay to be seen.
// It stands on every map and brings its own picture; its mesh has no paint but
// uvs: x another tone for every face, and in the second set how far it is to each
// edge (SanctumCrystalAuthor.cs).
Shader "TWB/Citadel/Crystal"
{
    Properties
    {
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        [Header(What it is painted with inside)]
        _Inside("Slice Of The Maps Painted Ground, Metres Of A Tile", Vector) = (10, 7, 0, 0)
        _Finer("How Much Finer Inside", Float) = 2.4
        _Bends("Refraction", Range(1, 2)) = 1.5
        _FarSide("Far Side: How Deep (m), How Wide Its Faces Are (m), How Much They Show", Vector) = (0.75, 0.62, 0.62, 0)
        [Header(Light)]
        _Through("Sun Through It", Range(0, 2)) = 0.8
        _Mirrors("Mirrors (straight on, at its rim)", Vector) = (0.06, 0.62, 0, 0)
        _SkyHue("How Much Of The Skys Hue It Mirrors", Range(0, 1)) = 0.22
        _Flash("Flash Of A Face Against The Sun", Range(0, 4)) = 1.5
        _Edge("Light On Its Edges", Range(0, 2)) = 0.7
        _Bounce("Light From The Ground", Vector) = (0.62, 0.52, 0.46, 0)
        [Header(A crystal that shines by itself)]
        [Toggle(_LIGHT_INSIDE)] _LightInside("It Has A Light Inside", Float) = 0
        [HDR] _EmissionColor("Its Light", Color) = (0, 0, 0, 1)
        [NoScaleOffset] _Picture("Painted With This Inside, Whatever The Map", 2D) = "gray" {}
        _Height("How High The Piece Is (m)", Float) = 5.5
    }

    HLSLINCLUDE
    #include "TWBCitadelLook.hlsl"

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float4 _Inside;
        float4 _FarSide;
        float4 _Mirrors;
        half4 _Bounce;
        float _Finer;
        float _Bends;
        half _Through;
        half _SkyHue;
        half _Flash;
        half _Edge;
        half4 _EmissionColor;
        float _Height;
    CBUFFER_END

    TEXTURE2D(_Picture);

    // What it is painted with inside.
    half3 Painted(float2 slice, float2 metres)
    {
    #if defined(_LIGHT_INSIDE)
        return SAMPLE_TEXTURE2D(_Picture, sampler_LinearRepeat, metres / max(slice.y, 0.1)).rgb;
    #else
        return GroundColour(slice, metres);
    #endif
    }

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        half4 colour      : COLOR;
    #if defined(_LIGHT_INSIDE)
        float2 face       : TEXCOORD0;
        float3 edges      : TEXCOORD1;
    #endif
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        half3 normalWS    : TEXCOORD1;
        half4 paint       : TEXCOORD2;                    // rgb: mesh paint, a: fog
        nointerpolation float4 piece : TEXCOORD3;         // xyz: where it stands, w: its own number
    #if defined(_LIGHT_INSIDE)
        float3 edges      : TEXCOORD4;                    // how far to each edge of the face, in metres
    #endif
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings CrystalVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.paint = half4(v.colour.rgb, ComputeFogFactor(o.positionCS.z));
    #if defined(_LIGHT_INSIDE)
        o.paint.rgb = half3(0.0h, half(saturate(v.positionOS.y / _Height)), half(v.face.x));
        o.edges = v.edges;
    #endif
        float3 pivot = TWBS_Pivot();
        o.piece = float4(pivot, TWBS_Hash(pivot.xz * 1.37 + 5.1));
        return o;
    }

    Varyings CrystalShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.positionCS = TWBS_ShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS));
        return o;
    }

    void Cut(Varyings i) { }
    #include "TWBCitadelPasses.hlsl"
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CrystalVertex
            #pragma fragment CrystalFragment
            #pragma shader_feature_local _LIGHT_INSIDE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            #include "../Sky/TWBSky.hlsl"

            half Bright(half3 c) { return dot(c, half3(0.30h, 0.59h, 0.11h)); }

            // The sky or the ground, from a direction. Of the sky's blue only a little.
            half3 Around(float3 d, half3 sky, half3 ground)
            {
                half3 air = TWBSky_Air(normalize(float3(d.x, max(d.y, 0.05), d.z)));
                air = lerp(Bright(air).xxx, air, _SkyHue);
                return lerp(ground, air + sky * 0.25h, smoothstep(-0.25, 0.20, d.y));
            }

            void CrystalFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS, v = GetWorldSpaceNormalizeViewDir(p);
                half3 n = normalize(i.normalWS);
                half cut = smoothstep(0.62h, 0.84h, i.paint.r), rise = saturate((i.paint.g - 0.16h) * 1.19h), tone = i.paint.b;
                #if defined(_LIGHT_INSIDE)
                    float brink = min(i.edges.x, min(i.edges.y, i.edges.z)), fine = max(0.030, fwidth(brink) * 1.2);
                    cut = half(smoothstep(fine * 1.25, fine * 0.55, brink) * (0.030 / fine));
                #endif
                float own = frac(tone * 37.7 + i.piece.w * 11.3);

                // Metres on this face, and how far one looks aside for every metre one looks in.
                float3 up = abs(n.y) > 0.95h ? float3(1.0, 0.0, 0.0) : float3(0.0, 1.0, 0.0);
                float3 s = normalize(cross(up, n)), t = cross(n, s), q = p - i.piece.xyz;
                float2 at = float2(dot(q, s), dot(q, t));
                float3 d = refract(-v, n, 1.0 / _Bends);
                float2 aside = float2(dot(d, s), dot(d, t)) / max(-dot(d, n), 0.35);
                float2 off = float2(own, frac(own * 7.31)) * 7.0, slice = float2(_Inside.x, _Inside.y / _Finer);

                half3 first = Painted(slice, at + off + aside * 0.08);
                half3 second = Painted(slice * float2(1.0, 1.55), at + off * 1.7 + aside * 0.38);
                half3 third = Painted(slice * float2(1.0, 0.85), at + off * 2.9 + aside * 0.95);
                half3 inside = first * 0.30h + second * 0.38h + third * 0.32h;

                // The faces of the far side: strips that lean, each with a turn of its own.
                float shows = 0.0, spark = 0.0, seam = 0.0;
                #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(p);
                #else
                    float4 shadowCoord = float4(0.0, 0.0, 0.0, 0.0);
                #endif
                Light sun = GetMainLight(shadowCoord, p, half4(1.0, 1.0, 1.0, 1.0));
                float lit = sun.shadowAttenuation * sun.distanceAttenuation;
                half3 sky = SampleSH(half3(0.0h, 1.0h, 0.0h)), ground = _Bounce.rgb * (sun.color * (lit * saturate(sun.direction.y)) * 0.55h + sky * 0.45h);
                UNITY_UNROLL
                for (int k = 0; k < 2; k++)
                {
                    float seed = frac(own * (3.7 + 5.1 * k) + 0.31 * k), wide = _FarSide.y * (1.0 - 0.42 * k) * (0.75 + 0.5 * seed);
                    float2 far = at + aside * (_FarSide.x * (1.0 - 0.45 * k)) + seed * 9.0;
                    float x = (far.x + far.y * (seed - 0.5) * 0.7) / wide, id = floor(x), part = x - id;
                    // They end in a point too: every strip is cut across somewhere.
                    float y = far.y / (wide * 2.6) + TWBS_Hash(float2(id, 3.0 + k)) * 5.0 + abs(part - 0.5) * 0.35, id2 = floor(y);
                    float2 r = float2(TWBS_Hash(float2(id, id2 + 17.0 * k)), TWBS_Hash(float2(id + 31.0, id2 + 5.0 * k))) * 2.0 - 1.0;
                    float3 turned = normalize(-n + s * (r.x * 1.05) + t * (r.y * 0.55));
                    float3 from = reflect(d, turned);
                    half3 there = Around(from, sky, ground);
                    shows += Bright(there) * (k == 0 ? 0.6 : 0.4);
                    spark += pow(saturate(dot(from, sun.direction)), 26.0) * (k == 0 ? 0.6 : 0.4);
                    float rim = min(part, 1.0 - part) * wide, rim2 = min(frac(y), 1.0 - frac(y)) * wide * 2.6;
                    seam += smoothstep(0.045, 0.0, min(rim, rim2)) * (0.5 - 0.2 * k);
                }
                half whole = Bright(sky) * 0.9h + Bright(sun.color) * lit * 0.32h + 1e-3h;          // what an ordinary face would show
                half far_ = saturate(half(shows) / (whole + half(shows)));                           // 0.5: neither more nor less

                half3 c = inside * _Tint.rgb;
                c *= lerp(1.0h, 0.45h + far_ * 1.15h, half(_FarSide.z));
                c = lerp(c, min(c * 1.5h + 0.05h, 1.0h), saturate(half(seam)) * 0.55h);
                c *= lerp(0.80h, 1.22h, tone) * lerp(half3(0.58h, 0.56h, 0.58h), half3(1.12h, 1.12h, 1.12h), smoothstep(0.0h, 0.62h, rise));
                half3 deep = c * c / max(max(c.r, max(c.g, c.b)), 1e-3h);                            // the further light comes through it, the more it has its hue

                // Light: half as on any face, half of it wandering about inside.
                half facing = saturate(dot(n, sun.direction));
                half occlusion = 1.0h;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                    occlusion = lerp(1.0h, ao.indirectAmbientOcclusion, 0.6h);
                #endif
                half3 falls = sun.color * (lit * (facing * 0.62h + 0.24h)) + (SampleSH(n) * 0.62h + sky * 0.30h) * occlusion;
                half3 colour = c * (falls + ground * (1.0h - saturate(n.y)) * 0.6h);
                half behind = saturate(dot(-v, sun.direction)) * 0.9h + saturate(dot(-n, sun.direction)) * 0.55h;
                colour += deep * sun.color * (lit * _Through * (behind * (0.55h + 0.65h * far_) + half(spark) * 1.6h));

                #if defined(_LIGHT_INSIDE)
                    // Deep at its foot; what lies in front of it, veins and far faces, stands before the light.
                    half heart = lerp(1.25h, 0.42h, smoothstep(0.0h, 0.85h, rise)) * (0.30h + 1.05h * far_) * lerp(0.62h, 1.25h, tone);
                    half3 clear_ = lerp(second, third, 0.6h);
                    colour += _EmissionColor.rgb * clear_ * clear_ * heart;
                #endif

                // What it mirrors, and the flash of a face that has the sun in it.
                float3 r_ = reflect(-v, n);
                half rim_ = 1.0h - saturate(dot(n, v));
                half mirrors = lerp(half(_Mirrors.x), half(_Mirrors.y), rim_ * rim_ * rim_ * rim_);
                mirrors = lerp(mirrors, min(mirrors + 0.22h, 0.8h), cut * _Edge);
                colour = lerp(colour, Around(r_, sky, ground), saturate(mirrors));
                half toSun = saturate(dot(r_, sun.direction));
                colour += sun.color * (lit * _Flash * (pow(toSun, 220.0h) * 1.4h + pow(toSun, 34.0h) * 0.14h * (0.4h + first.r)));
                colour += (sun.color * (lit * 0.24h * saturate(0.35h + facing)) + sky * 0.16h) * cut * _Edge * lerp(c, half3(1.0h, 1.0h, 1.0h), 0.45h);

                #if defined(_ADDITIONAL_LIGHTS)
                    InputData inputData = (InputData)0;
                    inputData.positionWS = p;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount)
                        Light lamp = GetAdditionalLight(lightIndex, p, half4(1.0, 1.0, 1.0, 1.0));
                        colour += c * lamp.color * (lamp.distanceAttenuation * lamp.shadowAttenuation * (0.35h + 0.65h * saturate(dot(n, lamp.direction))));
                    LIGHT_LOOP_END
                #endif

                colour = MixFog(colour, InitializeInputDataFog(float4(p, 1.0), i.paint.a));
                outColour = half4(colour, 1.0h);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CrystalShadowVertex
            #pragma fragment CitadelShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CrystalVertex
            #pragma fragment CitadelDepthFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex CrystalVertex
            #pragma fragment CitadelDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
