// TWBCurseLayer.shader
// The crystal the curse lays over the ground: one continuous sheet of real
// facets, tiles of it (Curse Layer.fbx) drawn side by side by
// CurseLayer.cs. Each corner is set on the ground here, as high as the layer has
// grown there: nothing at the edge, full a step behind it, lower round units'
// feet and round resource nodes. Every face is lit by the way it really lies.
//
// It is glass over the ground, not paint on it: what lies inside was drawn first,
// drained and bent by the terrain's and the water's own shaders, and shows
// through wherever the layer is thin.
//
// Before a wall of light that a ward drives at it (TWBC_PushAt) the sheet is shoved
// together: its facets slide on, crowd and rise, stand up right against the wall,
// and shine in its light.
//
// _LayerWet: 0 on land, drawn with the solid things so that depth, decals and
// ink know it; 1 on water, drawn right after the water it seals.
//
// The mesh carries: colour r the face's tone, g how much sky a corner sees; UV0
// and UV1.x metres to the face's three cut edges; UV1.y the face's mean height.
// Look: TWBCurseLook.hlsl. docs/Design/Art_Direction.md § 6.6.
Shader "TWB/Curse/Layer"
{
    Properties
    {
        _Height("Height (times the mesh's)", Range(0.2, 2.5)) = 1
        _OnWater("Height On Water (times that on land)", Range(0.2, 1)) = 0.45
        _Trodden("Height Left Round Units' Feet And Nodes", Range(0, 1)) = 0.3
        _Grows("Metres From The Edge To Full Height", Range(0.3, 4)) = 0.95
        [HideInInspector] _LayerWet("Wet", Float) = 0
    }

    HLSLINCLUDE
    #include "../Savannah/TWBSavannahLit.hlsl"
    #include "TWBCurseField.hlsl"
    #include "TWBCurseLit.hlsl"
    #include "../Span/TWBSpanMist.hlsl"

    // Round units' feet, and round resource nodes (TallGrassMask).
    TEXTURE2D(_TWBGrassPress);
    TEXTURE2D(_TWBGrassCut);
    float4 _TWBGrassCutST;
    float _TWBGrassPressOn;
    float _TWBGrassCutOn;

    CBUFFER_START(UnityPerMaterial)
        float _Height;
        float _OnWater;
        float _Trodden;
        float _Grows;
        float _LayerWet;
    CBUFFER_END

    struct Attributes
    {
        float4 positionOS : POSITION;
        float4 colour     : COLOR;
        float2 cutsA      : TEXCOORD0;
        float2 cutsB      : TEXCOORD1;
        UNITY_VERTEX_INPUT_INSTANCE_ID
    };

    struct Varyings
    {
        float4 positionCS : SV_POSITION;
        float3 positionWS : TEXCOORD0;
        float4 face       : TEXCOORD1;    // tone, sky seen, metres of crystal here, the face's mean
        float3 cuts       : TEXCOORD2;    // metres to its cut edges
        float3 place      : TEXCOORD3;    // depth of water over the ground, fog, on the map
        float3 wall       : TEXCOORD4;    // the way to the wall of light, how much of that falls here
        UNITY_VERTEX_INPUT_INSTANCE_ID
        UNITY_VERTEX_OUTPUT_STEREO
    };

    Varyings LayerVertex(Attributes v)
    {
        Varyings o = (Varyings)0;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        float3 flatWS = TransformObjectToWorld(v.positionOS.xyz);
        float4 push = TWBC_PushAt(flatWS.xz);
        float2 xz = flatWS.xz + push.xy;

        float4 f = TWBC_FieldAt(xz);
        float ground = TWBC_GroundAt(xz);
        const float e = 1.5;
        float2 slope = float2(TWBC_GroundAt(xz + float2(e, 0.0)) - TWBC_GroundAt(xz - float2(e, 0.0)),
                              TWBC_GroundAt(xz + float2(0.0, e)) - TWBC_GroundAt(xz - float2(0.0, e))) / (2.0 * e);
        float lies = TWBC_Lies(1.0 / sqrt(1.0 + dot(slope, slope)));
        float deep = _TWBCurseHeightSpan.z - ground;
        lies = lerp(lies, 1.0, step(0.0, deep));
        float grown = lerp(smoothstep(0.30, 0.65, f.y), smoothstep(-0.10, lerp(_Grows, 0.30, saturate(push.z)), f.x), smoothstep(0.30, 0.70, f.w)) * lies;
        float times = _Height * (1.0 + push.z) * TWBC_Drift(flatWS.xz) * lies * lerp(1.0, _OnWater, smoothstep(0.0, 0.3, deep));
        float2 maskUv = xz * _TWBGrassCutST.xy + _TWBGrassCutST.zw;
        float low = _TWBGrassPressOn > 0.5 ? smoothstep(0.05, 0.75, SAMPLE_TEXTURE2D_LOD(_TWBGrassPress, sampler_LinearClamp, maskUv, 0).r) : 0.0;
        if (_TWBGrassCutOn > 0.5) low = max(low, SAMPLE_TEXTURE2D_LOD(_TWBGrassCut, sampler_LinearClamp, maskUv, 0).g);
        times *= lerp(1.0, _Trodden, low);
        float up = lerp(-0.10, 0.035 + v.positionOS.y * times, grown);

        o.positionWS = float3(xz.x, max(ground, _TWBCurseHeightSpan.z) + up, xz.y);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        // The terrain is drawn coarser far off and may bulge past its own heights:
        // the layer is weighed as if it lay a little nearer the eye.
        float3 toEye = GetCameraPositionWS() - o.positionWS;
        float far_ = length(toEye);
        float4 nearer = TransformWorldToHClip(o.positionWS + toEye / max(far_, 0.01) * min(0.02 + 0.002 * far_, 0.25));
        o.positionCS.z = nearer.z / nearer.w * o.positionCS.w;

        o.face = float4(v.colour.r, v.colour.g, up, v.cutsB.y * times * grown + 0.035);
        o.cuts = float3(v.cutsA, v.cutsB.x) * length(TransformObjectToWorldDir(float3(1.0, 0.0, 0.0), false));
        float2 on = abs(xz * _TWBCurseHeightST.xy + _TWBCurseHeightST.zw - 0.5);
        o.place = float3(deep, ComputeFogFactor(o.positionCS.z), 0.5 - max(on.x, on.y));
        o.wall = float3(-push.xy / max(length(push.xy), 1e-4), push.w);
        // Well clear of all curse there is or was: folded away behind the camera.
        if (f.x < -2.5 && f.y < 0.05 && TWBC_EverAt(xz) < -2.5) o.positionCS = float4(2.0, 2.0, 2.0, 1.0);
        return o;
    }

    // Leaves only what is sealed, on this side of the waterline; returns the field.
    float4 Sealed(Varyings i, out float d, out float walk)
    {
        float4 f = TWBC_FieldAt(i.positionWS.xz);
        walk = smoothstep(0.30, 0.70, f.w);
        d = f.x + TWBC_Chip(i.positionWS.xz);
        clip(i.place.z);
        clip(_LayerWet > 0.5 ? i.place.x : -i.place.x);
        clip(walk > 0.5 ? d : f.y - 0.28);
        return f;
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest+30" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend 0 One OneMinusSrcAlpha
            Blend 1 One Zero
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex LayerVertex
            #pragma fragment LayerFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            void LayerFragment(Varyings i
                , out half4 outColour : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS;
                float3 n = normalize(cross(ddy(p), ddx(p)));
                if (n.y < 0.0) n = -n;
                float px = length(fwidth(p.xz)) * 0.7;
                float d, walk;
                float4 f = Sealed(i, d, walk);

                float3 toSun = _MainLightPosition.xyz;
                float3 view = GetWorldSpaceNormalizeViewDir(p);
                // (The picture is two tiles wide; laid a little smaller it is never seen to be the surface's own.)
                float per = 0.71 / (2.0 * max(_TWBCurseGround.x, 1.0));
                float3 inside = TWBC_CRUSTDATA((p.xz + TWBC_Into(n, view, 0.60)) * per, ddx(p.xz) * per, ddy(p.xz) * per).xyz;
                TWBCGlass g = TWBC_Glass(n, toSun, view, max(i.face.z, 0.0), i.face.w, i.face.x, i.face.y,
                    min(i.cuts.x, min(i.cuts.y, i.cuts.z)), px, TWBC_Breath(d, p.xz, _Time.y), inside);

                // The rim: solid, full of light, and the bright line where it is cut.
                TWBCEdge edge = TWBC_EdgeAt(d, px, walk * smoothstep(0.035, 0.14, f.z), i.face.x, p.xz, _Time.y);
                g.albedo = lerp(g.albedo, TWBC_Rim(i.face.x) * g.light, edge.guide * 0.85);
                g.albedo = lerp(g.albedo, _TWBCurseTip.rgb, edge.seam * 0.85);
                g.alpha = max(g.alpha, max(edge.guide * 0.95, edge.seam));
                g.emission += _TWBCurseGlow.rgb * (_TWBCurseGlow.a * (edge.seam * _TWBCurseEdge.y + edge.guide * 0.03)) + TWBC_WallLight(n, i.wall);

                float3 c = TWBC_Lit(p, i.positionCS, n, g.albedo, 1.0) * g.alpha + g.emission;
            #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                float clear = ComputeFogIntensity(InitializeInputDataFog(float4(p, 1.0), i.place.y));
                c = c * clear + unity_FogColor.rgb * ((1.0 - clear) * g.alpha);
            #endif
                outColour = half4(c, g.alpha) * (1.0 - TWBMist_Depth(p));      // lost in a sea of mist like the slope under it
            #ifdef _WRITE_RENDERING_LAYERS
                // The ground's decals (rings, borders, spell marks) lie on it.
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex LayerVertex
            #pragma fragment LayerDepthFragment
            #pragma multi_compile_instancing

            half LayerDepthFragment(Varyings i) : SV_Target
            {
                float d, walk;
                Sealed(i, d, walk);
                return i.positionCS.z;
            }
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
            #pragma vertex LayerVertex
            #pragma fragment LayerDepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #pragma multi_compile_instancing

            void LayerDepthNormalsFragment(Varyings i
                , out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float d, walk;
                Sealed(i, d, walk);
                // It answers as ground: inked face by face (PencilOutline reads these
                // normals) it would be a scribble under every unit.
                outNormalWS = TWBS_PackNormal(half3(0.0, 1.0, 0.0));
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = float4(EncodeMeshRenderingLayer(GetMeshRenderingLayer() | 2u), 0, 0, 0);
            #endif
            }
            ENDHLSL
        }
    }

    FallBack Off
}
