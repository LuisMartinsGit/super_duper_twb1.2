// TWBCitadelUndergrowth.shader
// What grows low on Fiendstone Pass, drawn as instanced terrain details:
// ferns and bilberries (cut-out cards, keyword _LEAVES) and tufts of forest
// grass, thin dry grass and reeds (modelled blades). It gives way as the
// savannah's tall grass does (TWBSavannahGrass.shader, which tells the whole
// rule): nothing stands on a road, on cursed ground or under a building, and
// it is trodden flat round units and along the territory borders.
// Look: TWBCitadelLook.hlsl.
Shader "TWB/Citadel/Undergrowth"
{
    Properties
    {
        [Toggle(_LEAVES)] _Leaves("Leaves (else blades)", Float) = 0
        [MainTexture] _Atlas("Leaf Atlas (RGB colour, A cut-out)", 2D) = "white" {}
        [MainColor] _Tint("Tint", Color) = (1, 1, 1, 1)
        _LeafTint("Leaves (times the atlas)", Vector) = (1, 1, 1, 0)
        _Root("Blade: Root", Color) = (0.110, 0.221, 0.173, 1)
        _Body("Blade: Body", Color) = (0.221, 0.383, 0.253, 1)
        _Tip("Blade: Tip", Color) = (0.383, 0.512, 0.323, 1)
        _Head("Seed Head", Color) = (0.485, 0.527, 0.349, 1)
        _Gain("Blade: Brightness", Range(0, 3)) = 1.5
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.45
        _Backlight("Light Through Leaves", Range(0, 1)) = 0.35
        [Header(Wind)]
        _WindDir("Wind Direction (xz)", Vector) = (0.913, 0.408, 0, 0)
        _WindSpeed("Gust Speed (m per s)", Float) = 7.5
        _GustSize("Gust Size (m)", Float) = 17
        _Lean("Resting Lean (m at the tip)", Range(0, 1)) = 0
        _Sway("Lean In A Gust (degrees)", Range(0, 45)) = 9
        _Flutter("Flutter (degrees)", Range(0, 15)) = 2.5
        [Header(To The Games Light)]
        _FitScale("Times", Vector) = (0.614, 0.908, 0.994, 0)
        _FitPower("Power", Vector) = (0.814, 1.037, 1.005, 0)
    }

    HLSLINCLUDE
    #include "TWBCitadelLook.hlsl"

    TEXTURE2D(_Atlas);  SAMPLER(sampler_Atlas);
    // The overlay system's road mask (TWBTerrainOverlays.hlsl) and TallGrassMask's.
    TEXTURE2D(_TWB_RoadMask);
    TEXTURE2D(_TWBGrassCut);
    TEXTURE2D(_TWBGrassPress);
    float4 _TWB_MaskST;
    float _TWB_RoadEnabled;
    float4 _TWBGrassCutST;
    float _TWBGrassCutOn;
    float _TWBGrassPressOn;

    CBUFFER_START(UnityPerMaterial)
        float4 _Atlas_ST;
        half4 _Tint;
        half4 _LeafTint;
        half4 _Root;
        half4 _Body;
        half4 _Tip;
        half4 _Head;
        float4 _WindDir;
        half4 _FitScale;
        half4 _FitPower;
        half _Cutoff;
        half _Backlight;
        half _Gain;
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
        float2 uv         : TEXCOORD0;
        half4 colour      : COLOR;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        half3 normalWS    : TEXCOORD1;
        float2 uv         : TEXCOORD2;
        half4 colour      : TEXCOORD3;    // rgb: what the leaf is multiplied with, or the blade's colour; a: fog
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    // 1 where it stands, 0 where the ground is taken.
    float Standing(float2 xz)
    {
        float taken = 0.0;
        if (_TWB_RoadEnabled > 0.5)
            taken = max(taken, smoothstep(0.15, 0.55, SAMPLE_TEXTURE2D_LOD(_TWB_RoadMask, sampler_LinearClamp, xz * _TWB_MaskST.xy + _TWB_MaskST.zw, 0).r));
        float4 curse = TWBC_FieldAt(xz);
        taken = max(taken, max(smoothstep(-1.55, -0.55, curse.x + TWBC_Chip(xz)), smoothstep(0.05, 0.20, curse.y)));
        if (_TWBGrassCutOn > 0.5)
            taken = max(taken, smoothstep(0.20, 0.60, SAMPLE_TEXTURE2D_LOD(_TWBGrassCut, sampler_LinearClamp, xz * _TWBGrassCutST.xy + _TWBGrassCutST.zw, 0).r));
        return 1.0 - taken;
    }

    float PressAt(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_TWBGrassPress, sampler_LinearClamp, uv, 0).r; }

    // How far it is trodden down (0..1), and the way out of the feet.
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
        return press;
    }

    struct Plant { float3 positionWS; half3 normalWS; float2 pivotXZ; float rnd, rnd2, gust; };

    Plant Place(Attributes v)
    {
        Plant c;
        float3 pivot = TWBS_Pivot();
        float3 arm = TransformObjectToWorld(v.positionOS.xyz) - pivot;
        c.pivotXZ = pivot.xz;
        c.rnd = TWBS_Hash(pivot.xz * 3.17 + 1.7);
        c.rnd2 = TWBS_Hash(pivot.zx * 2.41 + 9.3);
        float standing = Standing(pivot.xz);
        arm *= standing;
        #if !defined(_LEAVES)
        float turn = (c.rnd2 - 0.5) * 1.5;
        float2 dir = float2(TWBS_WIND_DIR(_WindDir).x * cos(turn) - TWBS_WIND_DIR(_WindDir).y * sin(turn), TWBS_WIND_DIR(_WindDir).x * sin(turn) + TWBS_WIND_DIR(_WindDir).y * cos(turn));
        arm.xz += dir * (_Lean * (0.55 + 0.8 * v.colour.b) * v.colour.r * v.colour.r * standing);
        #endif

        c.gust = TWBS_Gust(pivot.xz, TWBS_WIND_DIR(_WindDir), _Time.y, _WindSpeed, _GustSize);
        float beat = _Time.y * (3.1 + 3.8 * c.rnd) + c.rnd2 * 6.2831853;
        float flutter = _Flutter * (0.35 + 0.8 * c.gust);
        float down = radians(_Sway * (c.gust + 0.20) + flutter * sin(beat));
        float across = radians(flutter * 0.7 * cos(beat));
        float h = max(arm.y, 0.0);
        arm.xz += TWBS_WIND_DIR(_WindDir) * (sin(down) * h) + float2(-TWBS_WIND_DIR(_WindDir).y, TWBS_WIND_DIR(_WindDir).x) * (sin(across) * h);
        arm.y -= h * (1.0 - cos(down) * cos(across));

        float2 away;
        float press = Trodden(pivot.xz, away);
        arm.xz += away * (press * 0.75 * h);
        arm.y *= 1.0 - 0.72 * press;
        arm *= 1.0 - smoothstep(0.62, 0.96, press);

        c.positionWS = pivot + arm;
        float3 n = TransformObjectToWorldNormal(v.normalOS);
        #if defined(_LEAVES)
        c.normalWS = n;
        #else
        // Blades are lit as the sward they make: mostly upward.
        c.normalWS = normalize(float3(n.x * 0.35, 1.0, n.z * 0.35));
        #endif
        return c;
    }

    Varyings UndergrowthVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        Plant p = Place(v);
        o.positionWS = p.positionWS;
        o.positionCS = TransformWorldToHClip(p.positionWS);
        o.normalWS = p.normalWS;
        o.uv = v.uv;
        half3 c;
        #if defined(_LEAVES)
        c = _LeafTint.rgb * lerp(half3(1.06h, 1.00h, 0.94h), half3(0.94h, 1.00h, 1.06h), p.rnd);
        c *= lerp(half3(0.30h, 0.36h, 0.46h), half3(1.45h, 1.38h, 1.14h), v.colour.r);
        c *= lerp(half3(0.84h, 0.88h, 0.92h), half3(1.14h, 1.12h, 1.06h), v.colour.b);
        c *= lerp(half3(0.68h, 0.78h, 0.88h), half3(1.34h, 1.24h, 0.98h), p.rnd2);
        #else
        half t = v.colour.r;
        c = lerp(lerp(_Root.rgb, _Body.rgb, smoothstep(0.0h, 0.46h, t)), _Tip.rgb, smoothstep(0.38h, 1.0h, t));
        c = lerp(c, _Head.rgb, v.colour.g) * _Gain;
        c *= lerp(half3(0.78h, 0.80h, 0.84h), half3(1.20h, 1.16h, 1.10h), v.colour.b);
        c *= lerp(half3(0.74h, 0.80h, 0.86h), half3(1.22h, 1.16h, 1.04h), p.rnd);
        // A gust turns the blades over: their pale side flashes as it passes.
        c *= lerp(half3(0.84h, 0.84h, 0.82h), half3(1.34h, 1.30h, 1.20h), p.gust);
        c = ToGameLight(c, _FitScale.rgb, _FitPower.rgb) * _Tint.rgb;
        #endif
        o.colour = half4(c, ComputeFogFactor(o.positionCS.z));
        return o;
    }

    half4 Leaf(Varyings i)
    {
        half4 c = 1.0h;
        #if defined(_LEAVES)
        c = SAMPLE_TEXTURE2D(_Atlas, sampler_Atlas, i.uv);
        clip(c.a - _Cutoff);
        #endif
        return c;
    }

    void Cut(Varyings i) { Leaf(i); }
    // The ground's decals (selection rings, contours, spell marks) are drawn over
    // it as over the terrain: it answers for the terrain's decal layer
    // (GroundDecals.TerrainDecalLayerBit), or a ring would vanish in it.
    #define CITADEL_LAYERS 2u
    #include "TWBCitadelPasses.hlsl"
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest+10" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex UndergrowthVertex
            #pragma fragment UndergrowthFragment
            #pragma shader_feature_local _LEAVES
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            void UndergrowthFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 leaf = Leaf(i);
                half3 c = i.colour.rgb;
                #if defined(_LEAVES)
                c = ToGameLight(leaf.rgb * c, _FitScale.rgb, _FitPower.rgb) * _Tint.rgb;
                #endif
                outColour = TWBS_Shade(i.positionWS, i.positionCS, i.normalWS, c, 0.05, _Backlight, i.colour.a);
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer() | CITADEL_LAYERS), 0, 0, 0);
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
            #pragma vertex UndergrowthVertex
            #pragma fragment CitadelDepthFragment
            #pragma shader_feature_local _LEAVES
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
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
            #pragma vertex UndergrowthVertex
            #pragma fragment CitadelDepthNormalsFragment
            #pragma shader_feature_local _LEAVES
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            ENDHLSL
        }
    }

    FallBack Off
}
