// TWBWardWall.shader
// The wall of light that a Cleansing Ward holds against the curse, and that a
// Cleanse Pulse drives before it (docs/Design/Art_Direction.md § 6.8;
// TWBWardLook.hlsl draws it). It stands wherever the curse is in the ward's reach,
// right before the crystal: each column of the mesh (WardPulseVfx) looks for the
// curse's edge in its own direction from the ward and in those about it, as it is
// drawn at this moment (TWBCurseField.hlsl), so the wall gives way when the curse
// creeps on, and goes with it when a pulse pushes it back. It is one smooth line
// that goes from point to point of the crystal and bridges the gaps between them;
// patches of curse behind it do not stop it. No column stands where there is no
// curse, where nobody can walk, where no pulse has been yet, or where another ward
// stands nearer to the place.
Shader "TWB/Wards/Wall"
{
    Properties
    {
        [HideInInspector] _Kind("Which Ward", Float) = 0
        _Light("Its Light (linear)", Vector) = (1, 1, 1, 0)
        _Body("Its Colour (linear), How Much Snow Lies There", Vector) = (0.2, 0.2, 0.2, 0)
        _Place("Its Middle (world)", Vector) = (0, 0, 0, 0)
        _Shape("Radius, Half The Slab, How Bright The Edge Stands, How Much Of It Is There", Vector) = (15, 1, 0.2, 1)
        [HideInInspector] _Now("(of the pulse)", Vector) = (0.5, 0, 1, 0)
        _Push("Metres The Wave Runs On Past The Circle, Metres The Wall Has Come, How Hard It Pushes, How High It Rears Up", Vector) = (4, 15, 0, 0)
        _Wall("The Wall: Metres High Between Two Pulses, And Reared Up; Metres It Leans Out; How Bright It Stands Between Two Pulses", Vector) = (1.2, 3.4, 0.6, 0.6)
        _Far("Metres It Has Come At Most", Float) = 15
        [HideInInspector] _DrawOrder("Draw Order", Int) = 5
    }

    SubShader
    {
        // After the water, the crystal on it and the wave on that (WardPulseVfx puts it behind them).
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-16" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Wall"
            Tags { "LightMode" = "UniversalForward" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex WallVertex
            #pragma fragment WallFragment
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "TWBWardPulse.hlsl"

            struct Attributes
            {
                float2 place : POSITION;            // x: 0..1 once round the ward, y: 0 at the foot, 1 at the head
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 at         : TEXCOORD2;      // metres along it, over its foot, how high it stands here, how hard it pushes
                float2 there      : TEXCOORD3;      // how much of it there is, how high it has reared up
            };

            #define WALL_COLUMNS 384.0              // of the mesh
            #define WALL_STEP 0.8                   // metres from one look at the crystal to the next: between two of them the wall is straight
            #define WALL_ALL 22                     // looks for one such piece of it, its two ends in the middle:
            #define WALL_LEAST 16                   // so many remain when of seven side by side only the nearest counts,
            #define WALL_BRIDGED 10                 // and so many when of seven of those only the farthest does: gaps narrower than that are bridged
            #define WALL_BEFORE 6                   // so many when it has been kept before the points of the crystal
            #define WALL_HUGS 0.22                  // metres it gives way beside such a point, at the first look
            #define WALL_GAP 0.4                    // metres of clean ground to all sides: less is no gap

            float4 _TWBWardStands[16];              // the Cleansing Wards that stand (WardPulseVfx); xy: where, z: metres its wall has come at most
            float _TWBWardStandsMany;

            // Metres from the ward to the crystal in this direction: to the near side of what lies where the wall has come to, or else to the
            // next there is behind that. More than any wall where there is none.
            float Meets(float at)
            {
                float2 way;
                sincos(at * WARD_ROUND, way.y, way.x);
                float far = max(_Far, 0.3), end = WardWhole() + 1.4, r = min(far, end), step_ = 0.0, d = TWBC_EdgeAt(_Place.xz + way * r);
                float off = d > -0.05 ? min(WALL_GAP, 0.3 * far) : 0.0, last = d + off;
                bool in_ = off > 0.0, found = false;
                d = last;
                UNITY_LOOP
                for (int i = 0; i < 40; i++)
                {
                    step_ = clamp(abs(d) * 0.9, 0.12, 4.0);
                    r += in_ ? -step_ : step_;
                    if (r < 0.05 || r > end + 0.2) break;
                    last = d;
                    d = TWBC_EdgeAt(_Place.xz + way * r) + off;
                    if ((d > 0.0) != in_) { found = true; break; }
                }
                return found ? r + (in_ ? step_ : -step_) * d / (d - last) + off : end + 3.0;
            }

            // Another ward stands nearer to the place, and has its own wall there: 0.
            float Mine(float2 at, float r)
            {
                float mine = 1.0;
                int many = min(int(_TWBWardStandsMany + 0.5), 16);
                UNITY_LOOP
                for (int i = 0; i < many; i++)
                {
                    float4 other = _TWBWardStands[i];
                    float2 off = other.xy - _Place.xz;
                    if (dot(off, off) < 0.01) continue;
                    float its = distance(at, other.xy);
                    mine = min(mine, max(WardSoft(-0.4, 0.4, its - r + (off.x + off.y > 0.0 ? 0.01 : -0.01)), WardSoft(-0.2, 1.0, its - other.z)));
                }
                return mine;
            }

            Varyings WallVertex(Attributes v)
            {
                Varyings o = (Varyings)0;
                float whole = WardWhole(), most = whole + 3.4, want = WALL_STEP * WALL_COLUMNS / (WARD_ROUND * max(_Far, 1.0));
                float apart = want > 7.0 ? 8.0 : want > 5.0 ? 6.0 : want > 3.5 ? 4.0 : want > 2.5 ? 3.0 : want > 1.4 ? 2.0 : 1.0;      // columns, and a round of them comes out even
                float column = floor(v.place.x * WALL_COLUMNS + 0.5), first = floor(column / apart) * apart, between = (column - first) / apart;
                float looks[WALL_ALL], least[WALL_LEAST], bridged[WALL_BRIDGED], walks[WALL_BRIDGED], before[WALL_BEFORE];
                float2 way, side;
                int j, k;
                UNITY_LOOP
                for (j = 0; j < WALL_ALL; j++) looks[j] = Meets((first + (j - 10) * apart) / WALL_COLUMNS);
                UNITY_LOOP
                for (j = 0; j < WALL_LEAST; j++)
                {
                    float r = looks[j];
                    for (k = 1; k < 7; k++) r = min(r, looks[j + k]);
                    least[j] = r;
                }
                UNITY_LOOP
                for (j = 0; j < WALL_BRIDGED; j++)
                {
                    float r = least[j];
                    for (k = 1; k < 7; k++) r = max(r, least[j + k]);
                    bridged[j] = r;
                    sincos((first + (j - 4) * apart) / WALL_COLUMNS * WARD_ROUND, way.y, way.x);
                    walks[j] = r > most ? 0.0 : smoothstep(0.30, 0.70, TWBC_FieldAt(_Place.xz + way * (r - 0.2)).w);
                }
                UNITY_LOOP
                for (j = 0; j < WALL_BEFORE; j++)
                {
                    float r = 1000.0;
                    for (k = 0; k < 5; k++) r = min(r, bridged[j + k] + WALL_HUGS * (k - 2) * (k - 2));
                    before[j] = r;
                }

                float3 ends[2];                     // of this piece; x: how far out, y: metres it recedes for a metre along it, z: how much of it is there
                UNITY_LOOP
                for (j = 0; j < 2; j++)
                {
                    // Smoothed, but not over a leap.
                    float own = before[j + 2], sum = 0.0, all = 1e-4, off = 0.0, up = 0.0, wide_ = 1e-3, here = 0.0, most_ = 0.0;
                    for (k = 0; k < 5; k++)
                    {
                        float x = k - 2, w = exp(-0.25 * x * x) * (1.0 - WardSoft(3.0, 5.0, abs(before[j + k] - own)));
                        sum += w * before[j + k];
                        all += w;
                        off += w * x;
                        up += w * x * before[j + k];
                        wide_ += w * x * x;
                    }
                    float r = sum / all, middle = off / all, slope = (up - middle * sum) / max(wide_ - middle * off, 1e-3) / (apart / WALL_COLUMNS * WARD_ROUND * max(r, 0.5));
                    // Where it leaps to another place, or ends, it runs out into the ground, on both sides.
                    for (k = 0; k < 9; k++)
                    {
                        float x = k - 4, w = exp(-0.10 * x * x);
                        most_ += w;
                        here += w * walks[j + k] * (1.0 - WardSoft(3.0, 6.0, abs(bridged[j + k] - r)));
                    }
                    ends[j] = float3(r, slope, own > most ? 0.0 : WardSoft(0.50, 0.85, here / most_));
                }
                float3 at = lerp(ends[0], ends[1], between);
                float r = at.x - 0.10, slope = at.y;
                sincos(v.place.x * WARD_ROUND, way.y, way.x);
                side = float2(-way.y, way.x);
                float2 foot = _Place.xz + way * r;
                float there = at.z * (1.0 - WardSoft(6.0, 12.0, abs(slope))) * WardSoft(0.3, 1.3, r) * (1.0 - WardSoft(_Far + 0.2, _Far + 1.4, r)) * Mine(foot, r);
                float2 press = WardPress(r);
                float high = lerp(_Wall.x, _Wall.y, press.y) * there, h = v.place.y * (high * 1.10 + 0.10) - 0.08;
                float lean = _Wall.z * (0.30 + press.y) * v.place.y * v.place.y;

                o.positionWS = float3(foot.x + way.x * lean, max(TWBC_GroundAt(foot), _TWBCurseHeightSpan.z) + h, foot.y + way.y * lean);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = normalize(float3(way.x - side.x * slope, -2.0 * _Wall.z * (0.30 + press.y) * v.place.y / max(high, 0.5), way.y - side.y * slope));
                // Along it: metres on a circle of 12 or 24 m, there and back, so that its panes come out even where the round is full.
                float wide = whole < 19.0 ? 12.0 : 24.0;
                o.at = float4((0.5 - abs(v.place.x - 0.5)) * WARD_ROUND * wide, h, high, press.x);
                o.there = float2(there, press.y);
                return o;
            }

            half4 WallFragment(Varyings i) : SV_Target0
            {
                float3 world = i.positionWS, view = GetWorldSpaceNormalizeViewDir(world);
                float eye = LinearEyeDepth(world, UNITY_MATRIX_V), pixel = max(2.0 * eye / max(abs(UNITY_MATRIX_P._m11) * _ScreenSize.y, 1.0), 0.008), press = i.at.w;
                float2 s = WardWall(i.at.x, i.at.y, i.at.z, press, _Time.y, abs(dot(normalize(i.normalWS), view)), pixel);
                // Whatever leans on it lights up along the line where it does.
                float2 screen = i.positionCS.xy;
                TransformScreenUV(screen, _ScreenSize.y);
                float behind = LinearEyeDepth(LoadSceneDepth(screen), _ZBufferParams) - eye;
                s.x += (0.22 + 0.60 * press) * exp(-max(behind, 0.0) / 0.22);
                s *= lerp(_Wall.w, 1.0, saturate(max(press * 2.0, i.there.y))) * i.there.x * float2(1.0 - 0.4 * _Body.w, 1.0 + 0.8 * _Body.w);
                clip(max(s.x, s.y) - 0.004);
                // Its lines are the ward's light; what is between them has more of its colour.
                float3 light = lerp(_Light.rgb, _Body.rgb * 5.0, 0.6 * (1.0 - saturate(s.x - 0.5)));
                return WardPulseLit(s, light, float3(0.0, 1.0, 0.0), world, _Shape.w);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
