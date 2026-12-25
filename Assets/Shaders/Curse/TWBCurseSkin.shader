// TWBCurseSkin.shader
// The crystal over things whose own shaders know nothing of the curse.
// CurseSkin.cs draws their meshes once more with this, laid on the first: the
// thing itself turns to crystal, face by face, and still shows inside it.
//
// _SkinKind: 0 the terrain's trees, bushes, boulders and cliffs, which the
// curse climbs whole; 1 buildings and whatever else stands still, sealed from
// the foot up, a little higher the deeper in the curse they stand, so that
// roofs, banners and the player's colour can always be read.
//
// Drawn last of the opaque things, before the ink (PencilOutline), so the ink
// lines of what is sealed stay on top.
// Look: TWBCurseLook.hlsl. docs/Design/Art_Direction.md § 6.6.
Shader "TWB/Curse/Skin"
{
    Properties
    {
        [HideInInspector] _SkinKind("Kind", Float) = 0
        _Grain("Size Of The Facets Within (times the layer's)", Range(0.2, 3)) = 1
        _ClimbOver("Trees And Cliffs: Climbed Over This Height (m)", Float) = 10
        _Sealed("Buildings: Sealed To (m) At The Edge, Deep Inside; Metres Inside Where That Starts, Ends", Vector) = (0.3, 2.5, 0.5, 8)
        _Thick("How Thick It Is: Trees And Cliffs, Buildings (m)", Vector) = (0.42, 0.34, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "AlphaTest+49" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ColorMask RGB 0
            ColorMask 0 1
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma editor_sync_compilation
            #pragma vertex SkinVertex
            #pragma fragment SkinFragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #define _SPECULARHIGHLIGHTS_OFF
            #define _ENVIRONMENTREFLECTIONS_OFF
            #include "../Savannah/TWBSavannahLit.hlsl"
            #include "TWBCurseField.hlsl"
            #include "TWBCurseLit.hlsl"
            #include "../Span/TWBSpanMist.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Sealed;
                float4 _Thick;
                float _SkinKind;
                float _Grain;
                float _ClimbOver;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fog          : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings SkinVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                // A tree well clear of the curse is folded away behind the camera.
                if (_SkinKind < 0.5 && TWBC_FieldAt(TWBS_Pivot().xz).x < -15.0) o.positionCS = float4(2.0, 2.0, 2.0, 1.0);
                return o;
            }

            // The shell's own rim runs up in points, as crystal does: 0..1 along a face.
            float Points(float u)
            {
                float a = u * 1.15, b = u * 0.62 + 0.37;
                float ha = TWBC_Hash(float2(floor(a), 3.7)), hb = TWBC_Hash(float2(floor(b), 9.1));
                float pa = (1.0 - abs(frac(a) - 0.5) * 2.0) * (0.35 + 0.65 * ha);
                float pb = (1.0 - abs(frac(b) - 0.5) * 2.0) * (0.45 + 0.55 * hb);
                return max(pa, pb);
            }

            half4 SkinFragment(Varyings i) : SV_Target0
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 p = i.positionWS;
                float3 view = GetWorldSpaceNormalizeViewDir(p);
                float px = max(length(ddx(p)), length(ddy(p)));

                // A tree or a cliff stands over more ground than its foot does: the shell closes
                // over what the curse has left free under it.
                float4 f = TWBC_FieldAt(p.xz);
                float reach = TWBC_ReachAt(p.xz);
                if (_SkinKind < 0.5)
                    reach = max(max(reach, max(TWBC_ReachAt(p.xz + float2(1.6, 0.0)), TWBC_ReachAt(p.xz - float2(1.6, 0.0)))),
                                max(TWBC_ReachAt(p.xz + float2(0.0, 1.6)), TWBC_ReachAt(p.xz - float2(0.0, 1.6))));
                clip(reach - 0.01);

                // Every face of the thing is one of the crystal's.
                float3 n = normalize(cross(ddy(p), ddx(p)));
                if (dot(n, view) < 0.0) n = -n;
                float3 a = abs(n);
                bool top = a.y > 0.62, side = !top && a.x > a.z;
                float above = p.y - TWBC_GroundAt(p.xz);
                float rise = Points(top ? p.x + p.z * 0.6 : side ? p.z : p.x);

                // Metres inside the shell's own rim, and how thick it is there.
                float in_, thick;
                if (_SkinKind > 0.5)
                {
                    float high = lerp(_Sealed.x, _Sealed.y, smoothstep(_Sealed.z, _Sealed.w, f.x));
                    in_ = min(high * (0.45 + 0.55 * rise) - above, f.x + 0.1);
                    if (top) in_ = min(in_, 1.0 - above);        // yards and steps, not roofs
                    thick = _Thick.y * (0.35 + 0.65 * saturate(in_ / max(high, 0.1)));
                }
                else
                {
                    in_ = (reach * 1.45 - saturate(above / max(_ClimbOver, 0.1)) * 0.62 - 0.45 + rise * 0.35) * 2.0;
                    thick = _Thick.x * (0.45 + 1.0 * TWBC_Noise(p.xz * 0.21 + p.y * 0.27));
                }
                float amount = smoothstep(-px, px, in_);
                clip(amount - 0.01);
                float rim = 1.0 - smoothstep(0.05, 0.05 + 2.0 * px, in_);

                // Facets within a face, and those deeper down, from the layer's picture.
                float per = 1.0 / (max(_TWBCurseGround.x, 1.0) * 2.0 * _Grain);
                float2 q = top ? p.xz : side ? p.zy : p.xy;
                float2 qdx = ddx(q) * per, qdy = ddy(q) * per;
                float4 near_ = TWBC_CRUSTDATA(q * per + 0.37, qdx, qdy);
                float2 cut = (near_.xy * 2.0 - 1.0) * 0.55;
                float3 facet = normalize(n + (side ? float3(0.0, 0.0, 1.0) : float3(1.0, 0.0, 0.0)) * cut.x
                                           + (top ? float3(0.0, 0.0, 1.0) : float3(0.0, 1.0, 0.0)) * cut.y);
                float3 ray = refract(-view, n, 0.66);
                float3 to = (ray - n * dot(ray, n)) * (0.5 / max(-dot(ray, n), 0.35));
                float3 inside = TWBC_CRUSTDATA((q + (top ? to.xz : side ? to.zy : to.xy)) * per * 0.7 + 0.11, qdx * 0.7, qdy * 0.7).xyz;

                float tone = TWBC_Hash(floor(n.xz * 4.0 + 0.5) + floor(n.y * 4.0 + 0.5) * 7.3);
                TWBCGlass g = TWBC_Glass(facet, _MainLightPosition.xyz, view, thick, thick, lerp(tone, near_.a, 0.5), 1.0,
                    1.0, px, TWBC_Breath(max(f.x, 0.0), p.xz, _Time.y), inside);
                g.albedo *= 1.0 + near_.z * _TWBCurseGround.y * 3.0 * saturate(0.06 / px);
                rim *= _SkinKind > 0.5 ? 0.85 : 0.45;          // (a crown has too many edges for bright ones)
                g.albedo = lerp(g.albedo, _TWBCurseTip.rgb, rim);
                g.emission += _TWBCurseGlow.rgb * (_TWBCurseGlow.a * rim * 0.12);
                float alpha = amount * max(g.alpha, rim) * (1.0 - TWBMist_Depth(p));      // lost in a sea of mist like the cliff under it
                float3 c = TWBC_Lit(p, i.positionCS, facet, g.albedo, 1.0) + g.emission;
                return half4(MixFog(c, InitializeInputDataFog(float4(p, 1.0), i.fog)), alpha);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
