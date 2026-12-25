// TWBSavannahRock.shader
// Painted sandstone for the savannah kit (cliffs, buttes, outcrops, loose
// stones). No unwrapped UVs: the face texture is projected in the piece's own
// space, the edge light, height tone and block tone come from the mesh
// colours, and dry grass creeps over the faces that look up. Where the curse
// climbs it, a skin of crystal closes over the rock (Shaders/Curse).
// Look: TWBSavannahLook.hlsl. Lighting: TWBSavannahLit.hlsl.
Shader "TWB/Savannah/Rock"
{
    Properties
    {
        [MainTexture] _FaceTex("Rock Face", 2D) = "grey" {}
        _TopGrass("Top: Dry Grass", 2D) = "grey" {}
        _TopEarth("Top: Earth", 2D) = "grey" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        _FaceTile("Face Tile (m)", Float) = 8.5
        _TopGrassTile("Top Grass Tile (m)", Float) = 8
        _TopEarthTile("Top Earth Tile (m)", Float) = 9
        _Moss("Grass On Top Faces", Range(0, 1)) = 0.35
        _WaterLevel("Water Level (m)", Float) = 3.6
        _Smoothness("Smoothness", Range(0, 1)) = 0.12
    }

    HLSLINCLUDE
    #include "TWBSavannahLit.hlsl"
    #include "../Curse/TWBCurseField.hlsl"
    #include "../Curse/TWBCurseLit.hlsl"

    TEXTURE2D(_FaceTex);  SAMPLER(sampler_FaceTex);
    TEXTURE2D(_TopGrass);
    TEXTURE2D(_TopEarth);

    CBUFFER_START(UnityPerMaterial)
        float4 _FaceTex_ST;
        float4 _TopGrass_ST;
        float4 _TopEarth_ST;
        half4 _Tint;
        float _FaceTile;
        float _TopGrassTile;
        float _TopEarthTile;
        float _Moss;
        float _WaterLevel;
        half _Smoothness;
    CBUFFER_END

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        half4 colour      : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        half3 normalWS    : TEXCOORD1;
        float3 positionOS : TEXCOORD2;
        half3 normalOS    : TEXCOORD3;
        half4 paint       : TEXCOORD4;    // rgb: mesh paint, a: fog
        nointerpolation float rnd : TEXCOORD5;
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings RockVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.positionOS = v.positionOS.xyz;
        o.normalOS = v.normalOS;
        o.paint = half4(v.colour.rgb, ComputeFogFactor(o.positionCS.z));
        o.rnd = TWBS_Hash(TWBS_Pivot().xz * 1.37 + 5.1);
        return o;
    }

    Varyings RockShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        o.positionCS = TWBS_ShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS));
        return o;
    }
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
            #pragma target 3.0
            #pragma vertex RockVertex
            #pragma fragment RockFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half4 Face(float3 p, half3 n)
            {
                half3 w = abs(n);
                w = w * w * w;
                w = w * w;
                w /= max(w.x + w.y + w.z, 0.0001);
                half4 c = SAMPLE_TEXTURE2D(_FaceTex, sampler_FaceTex, p.zy) * w.x;
                c += SAMPLE_TEXTURE2D(_FaceTex, sampler_FaceTex, p.xz) * w.y;
                c += SAMPLE_TEXTURE2D(_FaceTex, sampler_FaceTex, p.xy) * w.z;
                return c;
            }

            struct Sealed
            {
                float amount, cover;
                float4 data;
                float3 facetWS, bendWS;
            };

            // The curse's crystal on this face: laid on from above or from the side.
            Sealed Seal(float3 positionWS, float3 normalWS, float height, float rnd)
            {
                Sealed o = (Sealed)0;
                o.facetWS = normalWS;
                float3 a = abs(normalWS);
                bool top = a.y > 0.62, side = !top && a.x > a.z;
                float2 q = top ? positionWS.xz : side ? positionWS.zy : positionWS.xy;
                float tile = max(_TWBCurseGround.x, 1.0) * 1.1;
                float2 qdx = ddx(q) / tile, qdy = ddy(q) / tile;
                float reach = TWBC_ReachAt(positionWS.xz);
                if (reach <= 0.01) return o;
                q = q / tile + rnd;
                o.data = TWBC_CRUSTDATA(q, qdx, qdy);
                o.amount = TWBC_Climb(reach + (o.data.a - 0.35) * 0.30, height, positionWS);
                float2 n = o.data.xy * 2.0 - 1.0;
                float3 lean = (side ? float3(0.0, 0.0, 1.0) : float3(1.0, 0.0, 0.0)) * n.x + (top ? float3(0.0, 0.0, 1.0) : float3(0.0, 1.0, 0.0)) * n.y;
                o.facetWS = normalize(lerp(normalWS, normalize(normalWS + lean * 0.95), o.amount));
                o.bendWS = -lean * (_TWBCurseGround.z * o.amount);
                o.cover = smoothstep(0.30, 0.60, TWBC_Fbm(positionWS.xz * 0.31 + positionWS.y * 0.23 + 9.0) + (o.data.a - 0.35) * 0.5 + normalWS.y * 0.18);
                return o;
            }

            void RockFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 normalWS = normalize(i.normalWS);
                Sealed crystal = Seal(i.positionWS, normalWS, i.paint.g, i.rnd);
                float3 seen = i.positionOS + TransformWorldToObjectDir(crystal.bendWS, false);
                half4 face = Face(seen / max(_FaceTile, 0.1) + i.rnd * float3(3.7, 2.3, 5.1), normalize(i.normalOS));
                half3 albedo = TWBS_RockColour(face.rgb, i.paint.rgb, i.rnd, i.positionWS);

                half earth;
                half cover = TWBS_TopCover(normalWS.y, i.paint.g, i.positionWS, _Moss, earth);
                half3 straw = SAMPLE_TEXTURE2D(_TopGrass, sampler_FaceTex, i.positionWS.xz / max(_TopGrassTile, 0.1)).rgb;
                half3 soil = SAMPLE_TEXTURE2D(_TopEarth, sampler_FaceTex, i.positionWS.xz / max(_TopEarthTile, 0.1)).rgb;
                albedo = lerp(albedo, lerp(straw, soil, earth), cover);

                // Wet and dark at the waterline.
                half wet = 1.0 - smoothstep(_WaterLevel + 0.15, _WaterLevel + 0.75, i.positionWS.y);
                albedo = lerp(albedo, half3(0.045, 0.060, 0.062), wet * 0.55);

                albedo *= _Tint.rgb;

                outColour = half4(0.0, 0.0, 0.0, 1.0);
                if (crystal.amount < 0.996)
                    outColour = TWBS_Shade(i.positionWS, i.positionCS, normalWS, albedo, _Smoothness, 0.0, i.paint.a);
                if (crystal.amount > 0.004)
                {
                    // The painted light on the rock's edges is where the crystal ends in points.
                    float lit = smoothstep(0.55, 0.95, i.paint.r);
                    float breath = TWBC_Breath(4.0, i.positionWS.xz, _Time.y);
                    TWBCGlass g = TWBC_Skin(crystal.facetWS, _MainLightPosition.xyz, GetWorldSpaceNormalizeViewDir(i.positionWS),
                        lerp(0.05, 0.36, crystal.cover), crystal.data, breath);
                    float3 inside = lerp(TWBC_Inside(albedo), g.albedo, g.alpha);
                    float3 skin = TWBC_Lit(i.positionWS, i.positionCS, crystal.facetWS, lerp(inside, _TWBCurseTip.rgb, lit * 0.16), 1.0)
                        + g.emission + _TWBCurseGlow.rgb * (_TWBCurseGlow.a * breath * lit * 0.05);
                    skin = MixFog(skin, InitializeInputDataFog(float4(i.positionWS, 1.0), i.paint.a));
                    outColour.rgb = lerp(outColour.rgb, skin, crystal.amount);
                }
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
            #pragma target 3.0
            #pragma vertex RockShadowVertex
            #pragma fragment RockShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half4 RockShadowFragment(Varyings i) : SV_Target { return 0; }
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
            #pragma target 3.0
            #pragma vertex RockVertex
            #pragma fragment RockDepthFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half RockDepthFragment(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex RockVertex
            #pragma fragment RockDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            void RockDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                outNormalWS = TWBS_PackNormal(i.normalWS);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer()), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
