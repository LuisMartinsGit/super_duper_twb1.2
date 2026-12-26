// TWBCurseCrystal.shader
// The crystal that stands on cursed ground, drawn instanced by CurseGrowth.cs
// and CurseSkin.cs.
// Every piece is planted once and sized here, by the curse's own field: it
// comes up behind the front, stands lower near the edge, and is gone where the
// curse is lifted, on a road or plaza, under a building and round units' feet.
// Before a wall of light that a ward drives at it (TWBC_PushAt) it is shoved on,
// rises with the sheet it stands in, and leans over.
//
// _CurseKind (set per draw): 0 blades and shards on open ground, 1 shards of
// the edge, turned to point out of the curse, 2 clusters where nobody walks,
// 3 crystal breaking out of a rock or a shrub, growing from each spike's root,
// 4 clusters round the foot of a tree, a boulder, a building.
//
// The mesh (Curse Growth.fbx, Savannah Rocks Curse.fbx) carries: colour r = 0
// at the root, 1 at the tip, b = the facet's tone, a = height in the rock;
// UV0 = place on the facet (x -1..1 across it, y 1 at the cut shoulder);
// UV1 + UV2.x = the spike's root.
// Look: TWBCurseLook.hlsl. docs/Design/Art_Direction.md § 6.6.
Shader "TWB/Curse/Crystal"
{
    Properties
    {
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        _WindDir("Leaning Downwind, As The Grass Did (xz)", Vector) = (0.913, 0.408, 0, 0)
        _Lean("Lean", Range(0, 0.6)) = 0.16
        [HideInInspector] _CurseKind("Kind", Float) = 0
    }

    HLSLINCLUDE
    #include "../Savannah/TWBSavannahLit.hlsl"
    #include "TWBCurseField.hlsl"
    #include "TWBCurseLit.hlsl"

    // Roads and plazas (TWBTerrainOverlays.hlsl), buildings and feet (TallGrassMask).
    TEXTURE2D(_TWB_RoadMask);
    TEXTURE2D(_TWBGrassCut);
    TEXTURE2D(_TWBGrassPress);
    float4 _TWB_MaskST;
    float _TWB_RoadEnabled;
    float4 _TWBGrassCutST;
    float _TWBGrassCutOn;
    float _TWBGrassPressOn;

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float4 _WindDir;
        float _Lean;
        float _CurseKind;
    CBUFFER_END

    struct Attributes
    {
        float4 positionOS : POSITION;
        float3 normalOS   : NORMAL;
        float4 colour     : COLOR;
        float2 cut        : TEXCOORD0;
        float2 rootXY     : TEXCOORD1;
        float2 rootZ      : TEXCOORD2;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        float3 normalWS   : TEXCOORD1;
        float4 paint      : TEXCOORD2;                     // t, cut xy, tone
        nointerpolation float3 piece : TEXCOORD3;          // its own number, metres inside the edge, big (1) or small (0)
        half fog          : TEXCOORD4;
        nointerpolation float3 wall : TEXCOORD5;           // the way to the wall of light, how much of that falls on it
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // 1 where the ground is free for crystal.
    float Free(float2 xz)
    {
        float taken = 0.0;
        if (_TWB_RoadEnabled > 0.5)
            taken = smoothstep(0.15, 0.55, SAMPLE_TEXTURE2D_LOD(_TWB_RoadMask, sampler_LinearClamp, xz * _TWB_MaskST.xy + _TWB_MaskST.zw, 0).r);
        float2 uv = xz * _TWBGrassCutST.xy + _TWBGrassCutST.zw;
        if (_TWBGrassCutOn > 0.5)
            taken = max(taken, smoothstep(0.20, 0.60, SAMPLE_TEXTURE2D_LOD(_TWBGrassCut, sampler_LinearClamp, uv, 0).r));
        if (_TWBGrassPressOn > 0.5)
            taken = max(taken, smoothstep(0.05, 0.75, SAMPLE_TEXTURE2D_LOD(_TWBGrassPress, sampler_LinearClamp, uv, 0).r));
        return 1.0 - taken;
    }

    struct Piece
    {
        float3 positionWS;
        float3 normalWS;
        float rnd, d, size;
        float4 push;
    };

    Piece Grow(Attributes v)
    {
        Piece o = (Piece)0;
        float3 pivot = TWBS_Pivot();
        float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
        o.normalWS = TransformObjectToWorldNormal(v.normalOS);

        if (_CurseKind > 3.5)
        {
            // Up against a tree, a boulder, a building: with whatever the curse has there, walked on or not.
            float reach = TWBC_ReachAt(pivot.xz);
            float rnd2 = TWBC_Hash(pivot.zx * 2.41 + 9.3);
            o.rnd = TWBC_Hash(pivot.xz * 3.17 + 1.7);
            o.d = 4.0;
            o.size = smoothstep(0.25 + 0.30 * rnd2, 0.60 + 0.30 * rnd2, reach);
            if (_TWBGrassPressOn > 0.5)
                o.size *= 1.0 - smoothstep(0.05, 0.75, SAMPLE_TEXTURE2D_LOD(_TWBGrassPress, sampler_LinearClamp, pivot.xz * _TWBGrassCutST.xy + _TWBGrassCutST.zw, 0).r);
            o.positionWS = pivot + (positionWS - pivot) * o.size;
        }
        else if (_CurseKind > 2.5)
        {
            // Out of the rock, from its own root, as the curse climbs past it.
            pivot = TransformObjectToWorld(float3(v.rootXY, v.rootZ.x));
            float reach = TWBC_ReachAt(pivot.xz);
            o.rnd = TWBC_Hash(pivot.xz * 3.17 + pivot.y);
            o.d = 4.0;
            o.size = smoothstep(0.35, 0.85, TWBC_Climb(reach, v.colour.a, pivot) * smoothstep(0.02, 0.20, reach));
            o.positionWS = pivot + (positionWS - pivot) * o.size;
        }
        else
        {
            float rnd2 = TWBC_Hash(pivot.zx * 2.41 + 9.3);
            o.rnd = TWBC_Hash(pivot.xz * 3.17 + 1.7);
            float3 arm = positionWS - pivot;
            o.push = TWBC_PushAt(pivot.xz);
            pivot.xz += o.push.xy;
            float4 f = TWBC_FieldAt(pivot.xz);
            float hard = saturate(o.push.z);
            o.d = f.x + TWBC_Chip(pivot.xz);
            if (_CurseKind > 1.5)
            {
                o.size = smoothstep(0.20, 0.55, f.y + (o.rnd - 0.5) * 0.35) * (1.0 - smoothstep(0.3, 0.6, f.w));
            }
            else if (_CurseKind > 0.5)
            {
                // Turned so that the mesh's +z points out of the curse.
                float2 g = float2(TWBC_FieldAt(pivot.xz + float2(0.8, 0.0)).x - TWBC_FieldAt(pivot.xz - float2(0.8, 0.0)).x,
                                  TWBC_FieldAt(pivot.xz + float2(0.0, 0.8)).x - TWBC_FieldAt(pivot.xz - float2(0.0, 0.8)).x);
                g = -g / max(length(g), 1e-3);
                float j = (rnd2 - 0.5) * 0.9;
                g = float2(g.x * cos(j) - g.y * sin(j), g.x * sin(j) + g.y * cos(j));
                float2 r = float2(g.y, -g.x);
                arm = float3(r.x * arm.x + g.x * arm.z, arm.y, r.y * arm.x + g.y * arm.z);
                o.normalWS = float3(r.x * o.normalWS.x + g.x * o.normalWS.z, o.normalWS.y, r.y * o.normalWS.x + g.y * o.normalWS.z);
                o.size = smoothstep(-0.02, 0.16, o.d) * (1.0 - smoothstep(0.75, 0.95, o.d))
                       * smoothstep(0.6, 0.9, f.w) * smoothstep(0.035, 0.14, f.z) * Free(pivot.xz);
            }
            else
            {
                o.size = smoothstep(lerp(0.45, 0.05, hard), lerp(1.20, 0.35, hard), o.d - rnd2 * 0.5 * (1.0 - hard)) * lerp(0.50, 1.0, max(smoothstep(0.8, 4.0, o.d), hard))
                       * smoothstep(0.45, 0.55, f.w) * Free(pivot.xz);
                arm.xz += _WindDir.xy * (_Lean * max(arm.y, 0.0));
            }
            // What pokes at the wall is pressed in; the rest leans away from it.
            float2 on = o.push.xy / max(length(o.push.xy), 1e-4);
            arm.xz += on * (hard * (max(arm.y, 0.0) * (0.35 + 0.35 * rnd2) - 0.8 * min(dot(arm.xz, on), 0.0)));
            arm.y *= 1.0 + 0.5 * hard;
            o.positionWS = pivot + arm * o.size;
        }
        return o;
    }

    // A piece that is not there is folded away behind the camera.
    float4 Clip(Piece p, float4 positionCS) { return p.size <= 0.001 ? float4(2.0, 2.0, 2.0, 1.0) : positionCS; }

    Varyings CrystalVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        Piece p = Grow(v);
        o.positionWS = p.positionWS;
        o.normalWS = p.normalWS;
        o.positionCS = Clip(p, TransformWorldToHClip(p.positionWS));
        o.paint = float4(v.colour.r, v.cut, v.colour.b);
        o.piece = float3(p.rnd, p.d, _CurseKind > 1.5 ? 1.0 : 0.0);
        o.fog = ComputeFogFactor(o.positionCS.z);
        o.wall = float3(-p.push.xy / max(length(p.push.xy), 1e-4), p.push.w);
        return o;
    }

    Varyings CrystalShadowVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        Piece p = Grow(v);
        o.positionCS = Clip(p, TWBS_ShadowClip(p.positionWS, p.normalWS));
        return o;
    }

    // What the ground's decals (selection rings, spell marks) are drawn over:
    // small crystal counts as ground, as tall grass does; big crystal does not.
    uint Layers(Varyings i) { return i.piece.z > 0.5 ? GetMeshRenderingLayer() : GetMeshRenderingLayer() | 2u; }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex CrystalVertex
            #pragma fragment CrystalFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            void CrystalFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 n = normalize(i.normalWS);
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float3 emission;
                float3 albedo = TWBC_Crystal(i.paint.x, i.paint.yz, 1.0 - smoothstep(0.35, 0.90, fwidth(i.paint.y)), i.paint.w, i.piece.x, abs(dot(n, view)),
                    TWBC_Breath(i.piece.y, i.positionWS.xz, _Time.y), emission) * _Tint.rgb;
                float3 colour = TWBC_Lit(i.positionWS, i.positionCS, n, albedo, lerp(0.45, 1.0, smoothstep(0.0, 0.4, i.paint.x)));
                colour += emission * _TWBCurseGlow.a + _TWBCurseTip.rgb * (TWBC_Flash(n, _MainLightPosition.xyz, view) * _TWBCurseGround.w) + TWBC_WallLight(n, i.wall);
                outColour = half4(MixFog(colour, InitializeInputDataFog(float4(i.positionWS, 1.0), i.fog)), 1.0);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(Layers(i)), 0, 0, 0);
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
            #pragma editor_sync_compilation
            #pragma vertex CrystalShadowVertex
            #pragma fragment CrystalShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing

            half4 CrystalShadowFragment(Varyings i) : SV_Target { return 0; }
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
            #pragma editor_sync_compilation
            #pragma vertex CrystalVertex
            #pragma fragment CrystalDepthFragment
            #pragma multi_compile_instancing

            half CrystalDepthFragment(Varyings i) : SV_Target { return i.positionCS.z; }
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
            #pragma editor_sync_compilation
            #pragma vertex CrystalVertex
            #pragma fragment CrystalDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            void CrystalDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                // Only big crystal is inked facet by facet (PencilOutline reads these
                // normals); the small would turn to scribble, so it answers as ground.
                outNormalWS = TWBS_PackNormal(i.piece.z > 0.5 ? (half3)normalize(i.normalWS) : half3(0.0, 1.0, 0.0));
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(Layers(i)), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
