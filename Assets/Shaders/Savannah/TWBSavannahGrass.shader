// TWBSavannahGrass.shader
// The savannah's tall grass: modelled blades (no cut-outs), drawn as instanced
// terrain details. Clumps lean downwind and gusts roll through them; their
// pale undersides flash as a gust passes.
//
// WHERE GRASS GIVES WAY. A clump shrinks to nothing on a road or plaza, on
// cursed ground and under a building: the shader reads the road mask the ground
// overlays use, the curse's field (Shaders/Curse) and the building mask
// TallGrassMask keeps. Before the curse it stops short of the edge, so nothing
// ever hides the line where the damage starts.
// Round units and along the territory borders it is trodden flat, leaning
// away from whoever stands in it (TallGrassMask's second mask).
//
// The ground's decals (selection rings, contours, spell marks) are drawn over
// the grass as over the terrain: this shader answers for the terrain's decal
// layer (GroundDecals.TerrainDecalLayerBit), or a ring would vanish in it.
// Look: TWBSavannahLook.hlsl. Lighting: TWBSavannahLit.hlsl.
Shader "TWB/Savannah/Tall Grass"
{
    Properties
    {
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        _HeightScale("Height", Range(0.2, 1.5)) = 1
        _Backlight("Light Through Blades", Range(0, 1)) = 0.35
        [Header(Wind)]
        _WindDir("Wind Direction (xz)", Vector) = (0.913, 0.408, 0, 0)
        _WindSpeed("Gust Speed (m per s)", Float) = 7.5
        _GustSize("Gust Size (m)", Float) = 17
        _Lean("Resting Lean (m at the tip)", Range(0, 1)) = 0.58
        _Sway("Sway In A Gust (degrees)", Range(0, 45)) = 19
        _Flutter("Flutter (degrees)", Range(0, 15)) = 3.4
    }

    HLSLINCLUDE
    #include "TWBSavannahLit.hlsl"
    #include "../Curse/TWBCurseField.hlsl"

    // The overlay system's road mask (TWBTerrainOverlays.hlsl) and TallGrassMask's.
    TEXTURE2D(_TWB_RoadMask);
    TEXTURE2D(_TWBGrassCut);
    TEXTURE2D(_TWBGrassPress);
    float4 _TWB_MaskST;
    float _TWB_RoadEnabled;
    float4 _TWBGrassCutST;       // xy: 1 / size, zw: -origin / size
    float _TWBGrassCutOn;
    float _TWBGrassPressOn;

    CBUFFER_START(UnityPerMaterial)
        half4 _Tint;
        float4 _WindDir;
        float _HeightScale;
        half _Backlight;
        float _WindSpeed;
        float _GustSize;
        float _Lean;
        float _Sway;
        float _Flutter;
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
        half3 albedo      : TEXCOORD2;
        half fog          : TEXCOORD3;
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // 1 where the clump stands, 0 where the ground is taken.
    float Standing(float2 xz)
    {
        float taken = 0.0;
        float2 maskUV = xz * _TWB_MaskST.xy + _TWB_MaskST.zw;
        if (_TWB_RoadEnabled > 0.5)
            taken = max(taken, smoothstep(0.15, 0.55, SAMPLE_TEXTURE2D_LOD(_TWB_RoadMask, sampler_LinearClamp, maskUV, 0).r));
        float4 curse = TWBC_FieldAt(xz);
        taken = max(taken, max(smoothstep(-1.55, -0.55, curse.x + TWBC_Chip(xz)), smoothstep(0.05, 0.20, curse.y)));
        if (_TWBGrassCutOn > 0.5)
            taken = max(taken, smoothstep(0.20, 0.60, SAMPLE_TEXTURE2D_LOD(_TWBGrassCut, sampler_LinearClamp, xz * _TWBGrassCutST.xy + _TWBGrassCutST.zw, 0).r));
        return 1.0 - taken;
    }

    float PressAt(float2 uv)
    {
        return SAMPLE_TEXTURE2D_LOD(_TWBGrassPress, sampler_LinearClamp, uv, 0).r;
    }

    // How far a clump is trodden down (0..1), and the way out of the feet.
    float Trodden(float2 xz, out float2 away)
    {
        away = 0.0;
        if (_TWBGrassPressOn < 0.5) return 0.0;
        float2 uv = xz * _TWBGrassCutST.xy + _TWBGrassCutST.zw;
        float press = PressAt(uv);
        if (press > 0.01)
        {
            float2 e = 0.6 * _TWBGrassCutST.xy;
            away = float2(PressAt(uv - float2(e.x, 0.0)) - PressAt(uv + float2(e.x, 0.0)),
                          PressAt(uv - float2(0.0, e.y)) - PressAt(uv + float2(0.0, e.y)));
            away *= min(3.0, 1.0 / max(length(away), 1e-3));
        }
        // It also ducks for what its blades would hang over (downwind) or
        // stand in front of (away from the camera).
        float2 view = -UNITY_MATRIX_V[2].xz;
        float2 over = TWBS_WIND_DIR(_WindDir) * 0.7 + view * (0.7 / max(length(view), 0.35));
        return max(press, PressAt(uv + over * _TWBGrassCutST.xy));
    }

    struct Clump
    {
        float3 positionWS;
        half3 normalWS;
        float2 pivotXZ;
        float rnd, rnd2, gust;
    };

    Clump Place(Attributes v)
    {
        Clump c;
        float3 pivot = TWBS_Pivot();
        float3 arm = TransformObjectToWorld(v.positionOS.xyz) - pivot;
        c.pivotXZ = pivot.xz;
        c.rnd = TWBS_Hash(pivot.xz * 3.17 + 1.7);
        c.rnd2 = TWBS_Hash(pivot.zx * 2.41 + 9.3);
        float standing = Standing(pivot.xz);
        arm *= standing;
        arm.y *= _HeightScale;

        // Rest: tips lean downwind, each clump a little its own way.
        float turn = (c.rnd2 - 0.5) * 1.5;
        float2 dir = float2(TWBS_WIND_DIR(_WindDir).x * cos(turn) - TWBS_WIND_DIR(_WindDir).y * sin(turn), TWBS_WIND_DIR(_WindDir).x * sin(turn) + TWBS_WIND_DIR(_WindDir).y * cos(turn));
        float t = v.colour.r;
        arm.xz += dir * (_Lean * (0.55 + 0.8 * v.colour.b) * t * t * standing);

        // Wind: the whole clump tips over its root, down the gust and a little across it.
        c.gust = TWBS_Gust(pivot.xz, TWBS_WIND_DIR(_WindDir), _Time.y, _WindSpeed, _GustSize);
        float beat = _Time.y * (3.1 + 3.8 * c.rnd) + c.rnd2 * 6.2831853;
        float flutter = _Flutter * (0.35 + 0.8 * c.gust);
        float down = radians(_Sway * (c.gust + 0.30) + flutter * sin(beat));
        float across = radians(flutter * 0.7 * cos(beat));
        float h = max(arm.y, 0.0);
        arm.xz += TWBS_WIND_DIR(_WindDir) * (sin(down) * h) + float2(-TWBS_WIND_DIR(_WindDir).y, TWBS_WIND_DIR(_WindDir).x) * (sin(across) * h);
        arm.y -= h * (1.0 - cos(down) * cos(across));

        // Trodden grass lies down and out; right under the feet none is left.
        float2 away;
        float press = Trodden(pivot.xz, away);
        arm.xz += away * (press * 0.75 * h);
        arm.y *= 1.0 - 0.72 * press;
        arm *= 1.0 - smoothstep(0.62, 0.96, press);

        c.positionWS = pivot + arm;
        // Blades are lit as the sward they make: mostly upward, turned a little by their own lean.
        float3 n = TransformObjectToWorldNormal(v.normalOS);
        c.normalWS = normalize(float3(n.x * 0.35 + dir.x * 0.18, 1.0, n.z * 0.35 + dir.y * 0.18));
        return c;
    }

    Varyings GrassVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        Clump c = Place(v);
        o.positionWS = c.positionWS;
        o.positionCS = TransformWorldToHClip(c.positionWS);
        o.normalWS = c.normalWS;
        float tone = SAMPLE_TEXTURE2D_LOD(_TWBGroundPaint, sampler_LinearClamp, TWBS_MapUV(c.pivotXZ), 0).a * 1.15 + (c.rnd2 - 0.5) * 0.34;
        o.albedo = TWBS_GrassColour(v.colour.rgb, tone, c.rnd, c.gust) * _Tint.rgb;
        o.fog = ComputeFogFactor(o.positionCS.z);
        return o;
    }

    Varyings GrassDepthVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        Clump c = Place(v);
        o.positionCS = TransformWorldToHClip(c.positionWS);
        o.normalWS = c.normalWS;
        return o;
    }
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
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassVertex
            #pragma fragment GrassFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            // No ambient occlusion on the blades: it speckles anything this thin, and their
            // depth is painted already. They still darken the ground they stand on.
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            void GrassFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                outColour = TWBS_Shade(i.positionWS, i.positionCS, i.normalWS, i.albedo, 0.05, _Backlight, i.fog);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer() | 2u), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassDepthVertex
            #pragma fragment GrassDepthFragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half GrassDepthFragment(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex GrassDepthVertex
            #pragma fragment GrassDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            void GrassDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                outNormalWS = TWBS_PackNormal(i.normalWS);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer() | 2u), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
