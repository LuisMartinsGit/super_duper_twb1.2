// TWBCurseLook.shader
// THE CURSE LOOK: the one material - Resources/Curse.mat - that says what the
// curse looks like, on ground, water, rock and as standing crystal alike.
// CurseField.cs publishes its properties to every shader at match start, and
// every frame in the Editor, so edits show live in Play mode.
// docs/Design/Art_Direction.md § 6.6.
//
// PREVIEW: this shader draws what lies under the crystal layer (Shaders/Curse),
// over a plain ground lit like the terrain, with the edge down the middle: clean
// ground on the left, cursed on the right. Waning Border > Art > Ground Look
// Preview opens a scene with it on a big panel. The layer itself is real geometry
// and is only seen in a match. "Preview only" fields never reach one.
Shader "TWB/Terrain/Curse Look"
{
    Properties
    {
        [Header(The layer as a flat map)]
        [NoScaleOffset] _CurseCrustData("Crust Data (RG facet normal, B cut edges, A height)", 2D) = "grey" {}
        _CurseTiling("Preview only: Tile (m), 16 in the game", Float) = 16
        _CurseBend("How Far Facets Bend What Lies Beneath (m)", Range(0, 2)) = 0.55
        _CurseFacetLight("Light In The Cut Edges Within", Range(0, 1)) = 0.2
        _CurseFlash("Facet Flash In The Sun", Range(0, 2)) = 0.4
        [Header(Colour)]
        _CurseDeep("Deep: No Light Gets Here", Color) = (0.169, 0.122, 0.255, 1)
        _CurseBody("Body: Light In It", Color) = (0.576, 0.651, 0.388, 1)
        _CurseTip("Tips And Cut Edges", Color) = (0.933, 0.961, 0.788, 1)
        _CurseWorldShows("The World's Own Colour Left Inside", Range(0, 1)) = 0.3
        _CurseGlow("Glow", Color) = (0.767, 1, 0.584, 1)
        _CurseGlowStrength("Glow Strength", Range(0, 4)) = 1.4
        [Header(Edge)]
        _CurseEdgeWidth("Line Half Width (m)", Range(0.02, 0.5)) = 0.12
        _CurseEdgeStrength("Line Strength", Range(0, 3)) = 0.7
        _CurseEdgeSpill("Light Spilt On Clean Ground", Range(0, 1)) = 0.1
        _CurseEdgeShadow("Dark Contour Outside The Line", Range(0, 1)) = 0.85
        [Header(Preview only)]
        _PreviewGround("Preview Ground Colour", Color) = (0.36, 0.33, 0.24, 1)
        _PreviewSize("Preview Size (m)", Float) = 40
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Preview"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_CurseCrustData);  SAMPLER(sampler_CurseCrustData);
            CBUFFER_START(UnityPerMaterial)
                float4 _CurseDeep, _CurseBody, _CurseTip, _CurseGlow;
                float _CurseTiling, _CurseBend, _CurseFacetLight, _CurseFlash;
                float _CurseWorldShows, _CurseGlowStrength;
                float _CurseEdgeWidth, _CurseEdgeStrength, _CurseEdgeSpill, _CurseEdgeShadow;
                float4 _PreviewGround;
                float _PreviewSize;
            CBUFFER_END

            #define TWBC_UNIFORM static
            #include "../Curse/TWBCurseLook.hlsl"

            // The match reads these from CurseField's maps; here the edge runs down
            // the middle of the panel.
            #define TWBC_FIELD(xz) float4((xz).x - _PreviewSize * 0.5, 0.0, 1.0, 1.0)
            #define TWBC_CRUSTDATA(uv, dx, dy) SAMPLE_TEXTURE2D_GRAD(_CurseCrustData, sampler_CurseCrustData, uv, dx, dy)
            #include "../Curse/TWBCurseGround.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                _TWBCurseDeep = float4(_CurseDeep.rgb, _CurseWorldShows);
                _TWBCurseBody = _CurseBody;
                _TWBCurseTip = _CurseTip;
                _TWBCurseGlow = float4(_CurseGlow.rgb, _CurseGlowStrength);
                _TWBCurseEdge = float4(_CurseEdgeWidth, _CurseEdgeStrength, _CurseEdgeSpill, _CurseEdgeShadow);
                _TWBCurseGround = float4(_CurseTiling, _CurseFacetLight, _CurseBend, _CurseFlash);

                float3 at = float3(i.uv.x, 0.0, i.uv.y) * _PreviewSize;
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light sun = GetMainLight();
                TWBCShell shell = TWBC_Shell(at, float3(0.0, 1.0, 0.0), sun.direction, _Time.y, 0.0);
                float2 seen = at.xz + shell.bend;
                float3 albedo = _PreviewGround.rgb * lerp(0.75, 1.25, TWBC_Fbm(seen * 1.3));
                float smoothness = 0.15, metallic = 0.0, occlusion = 1.0;
                float3 emission;
                float3 facet = TWBC_FacetNormal(shell, float3(0.0, 1.0, 0.0));
                TWBC_Seal(shell, at, facet, sun.direction, view, _Time.y, albedo, smoothness, metallic, occlusion, emission);

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = facet;
                input.viewDirectionWS = view;
                input.bakedGI = SampleSH(input.normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surf = (SurfaceData)0;
                surf.albedo = albedo;
                surf.metallic = metallic;
                surf.smoothness = smoothness;
                surf.occlusion = occlusion;
                surf.emission = emission;
                surf.normalTS = half3(0, 0, 1);
                surf.alpha = 1;
                return UniversalFragmentPBR(input, surf);
            }
            ENDHLSL
        }
    }
}
