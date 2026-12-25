// SeeThroughWorks.cs
// Great works that stand over ground units fight on open up where they would
// hide one. First used by the lava aqueducts of Trine Hollow v2, which cross
// the three saddles high enough to march under: from the default camera they
// cover up to half of a saddle. Since 2026-12-25 the high bridges of Stillspan
// too, which pass over the veilstone islands.
//
// The works are LINES: long, narrow things, each running along its own z. For
// every unit the player can see (and the building being placed) the sight line
// to the camera is followed through the line's width; where stone is in the
// way, that stretch of the line opens, and closes again when the unit has gone.
// The works' shaders read how far each stretch stands open from one small
// texture (Veil, in TWBVolcanoLook.hlsl and TWBSpanLook.hlsl) and give up that share of their pixels,
// in a fine lattice; their shadows and the feet of their piers stay whole.
//
// Purely visual: it reads the simulation and changes nothing in it. A unit in
// the fog opens nothing: that would give it away.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Rendering;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.World.Terrain;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.CameraRig
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(940)]   // after the rig has moved and the views have followed the fog
    public sealed class SeeThroughWorks : MonoBehaviour
    {
        /// <summary>An arch one sees through anyway: where along the line, half its span, where it springs, its rise.</summary>
        [System.Serializable]
        public struct Opening { public float at, half, spring, rise; }

        /// <summary>The lines, all of one shape, an even part of a turn apart (the shader tells them by their turn).</summary>
        public Transform[] lines = new Transform[0];

        /// <summary>How many of them make the full round: what the works' shader counts with.</summary>
        public int round = 3;

        /// <summary>Whoever stands higher than this (metres) is on the works, not under them: he opens nothing.</summary>
        public float above = 1000f;

        /// <summary>The shape of a line in its own space, metres.</summary>
        public float from = -157f, to = -57f, middle = 4.6f, halfWidth = 2.5f, top = 28f;
        public Opening[] openings =
        {
            new Opening { at = -116.4f, half = 8.5f, spring = 15f, rise = 8.5f },
            new Opening { at = -101.25f, half = 4.05f, spring = 19.55f, rise = 4.05f },
            new Opening { at = -131.55f, half = 4.05f, spring = 19.55f, rise = 4.05f },
        };

        /// <summary>Metres that open to each side of a unit, and how long that takes.</summary>
        public float margin = 2.6f, openSeconds = 0.25f, closeSeconds = 0.6f, holdSeconds = 0.35f;

        private const int Stretches = 64;
        private const float LookEvery = 1f / 20f;

        private static readonly int VeilId = Shader.PropertyToID("_TWBVeil");
        private static readonly int VeilOnId = Shader.PropertyToID("_TWBVeilOn");
        private static readonly int VeilLineId = Shader.PropertyToID("_TWBVeilLine");

        private static readonly ComponentType[] UnitTypes =
        {
            ComponentType.ReadOnly<PresentationId>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<UnitTag>(),
        };
        private CachedEntityQuery _units;

        private Texture2D _veil;
        private byte[] _texels;
        private float[] _open, _until;
        private float4[] _turns;                          // to a line's own space: cos, sin, x, z
        private int[] _rows;
        private int _count;
        private float _nextLook;

        private void OnEnable()
        {
            int rows = Mathf.Max(round, 1);
            if (_veil != null && _veil.height != rows) Destroy(_veil);
            if (_veil == null || _veil.height != rows)
                _veil = new Texture2D(Stretches, rows, TextureFormat.R8, false, true) { name = "See Through Works", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            _texels = new byte[rows * Stretches];
            _open = new float[rows * Stretches];
            _until = new float[rows * Stretches];
            _turns = new float4[rows];
            _rows = new int[rows];
            _veil.SetPixelData(_texels, 0);
            _veil.Apply(false, false);

            _count = 0;
            foreach (var line in lines)
            {
                if (line == null || _count == rows) continue;
                float turn = line.eulerAngles.y;
                float a = math.radians(turn);
                _turns[_count] = new float4(math.cos(a), math.sin(a), line.position.x, line.position.z);
                _rows[_count++] = Mathf.RoundToInt(Mathf.Repeat(turn / 360f, 1f) * rows) % rows;
            }
            Shader.SetGlobalTexture(VeilId, _veil);
            Shader.SetGlobalVector(VeilLineId, new Vector4(from, 1f / Mathf.Max(to - from, 1f), 0f, 0f));
            Shader.SetGlobalFloat(VeilOnId, 1f);
        }

        private void OnDisable() => Shader.SetGlobalFloat(VeilOnId, 0f);

        private void OnDestroy()
        {
            if (_veil != null) Destroy(_veil);
        }

        private void LateUpdate()
        {
            var cam = PresentationState.GameplayCamera;
            if (cam == null || _count == 0) return;

            // Unscaled time throughout: the camera moves while the game is paused.
            float now = Time.unscaledTime;
            if (now >= _nextLook)
            {
                _nextLook = now + LookEvery;
                Look(cam, now + holdSeconds);
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool changed = false;
            for (int i = 0; i < _open.Length; i++)
            {
                _open[i] = Mathf.MoveTowards(_open[i], _until[i] > now ? 1f : 0f, dt / Mathf.Max(_until[i] > now ? openSeconds : closeSeconds, 0.01f));
                byte v = (byte)(Mathf.SmoothStep(0f, 1f, _open[i]) * 255f + 0.5f);
                if (_texels[i] == v) continue;
                _texels[i] = v;
                changed = true;
            }
            if (!changed) return;
            _veil.SetPixelData(_texels, 0);
            _veil.Apply(false, false);
        }

        /// <summary>Whom do the works hide? Their stretches stay open until the given time.</summary>
        private void Look(Camera cam, float until)
        {
            float3 eye = cam.transform.position;
            if (WorkerCommandPanel.IsPlacingBuilding && GroundUnderPointer(cam, out float3 ghost)) Open(ghost, eye, null, until);

            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            var views = EntityViewManager.Instance;
            if (world == null || !world.IsCreated || views == null) return;
            var em = world.EntityManager;
            var query = _units.Get(em, UnitTypes);
            query.CompleteDependency();
            var entityHandle = em.GetEntityTypeHandle();
            var transformHandle = em.GetComponentTypeHandle<LocalTransform>(true);
            using var chunks = query.ToArchetypeChunkArray(Allocator.Temp);
            for (int c = 0; c < chunks.Length; c++)
            {
                var entities = chunks[c].GetNativeArray(entityHandle);
                var transforms = chunks[c].GetNativeArray(ref transformHandle);
                for (int i = 0; i < entities.Length; i++)
                {
                    float3 at = transforms[i].Position;
                    if (!ProceduralRigCulling.Visible(at, 2f)) continue;
                    Open(at, eye, (views, entities[i]), until);
                }
            }
        }

        /// <summary>Open what stands between a point on the ground and the eye. unit: only if this one is shown to the player.</summary>
        private void Open(float3 at, float3 eye, (EntityViewManager views, Entity entity)? unit, float until)
        {
            at.y += 0.6f;                                 // the middle of a soldier, not his feet
            if (at.y > above) return;
            for (int l = 0; l < _count; l++)
            {
                float3 p = Local(_turns[l], at), d = Local(_turns[l], eye) - p;
                p.x -= middle;
                if (math.abs(p.x) > 60f || p.z < from - 60f || p.z > to + 60f || d.y <= 0.01f) continue;

                // The part of the sight line that runs inside the line's width and below its top.
                float t0 = 0f, t1 = math.min(1f, (top - p.y) / d.y);
                if (math.abs(d.x) < 1e-3f) { if (math.abs(p.x) > halfWidth) continue; }
                else
                {
                    float a = (-halfWidth - p.x) / d.x, b = (halfWidth - p.x) / d.x;
                    t0 = math.max(t0, math.min(a, b));
                    t1 = math.min(t1, math.max(a, b));
                }
                if (t0 >= t1) continue;

                // Stone in the way? An arch it passes through is none.
                float lo = float.MaxValue, hi = float.MinValue;
                const int samples = 6;
                for (int s = 0; s <= samples; s++)
                {
                    float3 q = p + d * math.lerp(t0, t1, s / (float)samples);
                    if (q.z < from || q.z > to || Through(q)) continue;
                    lo = math.min(lo, q.z);
                    hi = math.max(hi, q.z);
                }
                if (lo > hi) continue;
                if (unit is { } u && (!u.views.TryGetView(u.entity, out var view) || view == null || !view.activeInHierarchy)) return;

                float perMetre = Stretches / (to - from);
                int i0 = math.max(0, (int)math.floor((lo - margin - from) * perMetre)), i1 = math.min(Stretches - 1, (int)math.floor((hi + margin - from) * perMetre));
                for (int i = i0; i <= i1; i++) _until[_rows[l] * Stretches + i] = until;
            }
        }

        private static float3 Local(float4 turn, float3 world)
        {
            float x = world.x - turn.z, z = world.z - turn.w;
            return new float3(x * turn.x - z * turn.y, world.y, x * turn.y + z * turn.x);
        }

        private bool Through(float3 q)
        {
            foreach (var o in openings)
            {
                float d = math.abs(q.z - o.at);
                if (d >= o.half) continue;
                if (q.y < o.spring) return true;
                float h = (q.y - o.spring) / o.rise;
                if (h < 1f && d < o.half * math.sqrt(1f - h * h)) return true;
            }
            return false;
        }

        /// <summary>Where the pointer's ray meets the terrain: the building being placed is there.</summary>
        private static bool GroundUnderPointer(Camera cam, out float3 at)
        {
            at = default;
            if (!TerrainUtility.IsReady(out UnityEngine.Terrain terrain)) return false;
            var ground = terrain.GetComponent<TerrainCollider>();
            if (ground == null || !ground.Raycast(cam.ScreenPointToRay(UnityEngine.Input.mousePosition), out var hit, 1000f)) return false;
            at = hit.point;
            return true;
        }
    }
}
