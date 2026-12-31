// FallenMap.cs
// Where one's dead lie whom a spell can bring back: how densely, painted on the
// ground and on the minimap (docs/Design/Sects.md § 4 Revive, Heroes.md § 3 The
// Great Rewind, Art_Direction.md § 6.3). Decision 158.
//
//   Revive           from the moment it is aimed until it is cast or dropped.
//   The Great Rewind is not aimed: for a few seconds from the cast, with those
//                    who return.
//
// Each of the dead gives a small soft patch, and patches add up. The scale is
// logarithmic and ends at the densest place there is, so that late in a match
// one man alone is still seen beside a field of hundreds.
//
// Presentation only. It reads the list on the faction's bank (Fallen.cs) and
// paints on a worker thread; the picture is shown when it is done.

using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Rendering;
using TheWaningBorder.Sects;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.UI.World
{
    public sealed class FallenMap : MonoBehaviour
    {
        /// <summary>How deep the projector reaches: every height of every map.</summary>
        private const float Depth = 400f;

        private static FallenMap _instance;
        private static FallenMapConfig _cfg;
        private static FallenMapConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<FallenMapConfig>());

        /// <summary>For the minimap: how much of it is seen (0 to 1), and its picture.</summary>
        public static float Shown => _instance != null && _instance._painted ? _instance._shown : 0f;
        public static Texture2D Small => _instance != null ? _instance._small : null;

        // What is shown: the aim it belongs to (0 = none), or until when.
        private int _aim;
        private float _until;
        private Faction _faction;

        private float _shown;
        private bool _painted;                 // there is a picture of what is shown
        private (int, int, int) _state;        // the list as it was painted
        private float _nextPaint;

        private DecalProjector _ground;
        private Texture2D _large, _small;
        private JobHandle _job;
        private bool _painting;
        private NativeArray<float2> _dead;

        #region Show

        /// <summary>
        /// Show where <paramref name="faction"/>'s dead lie while the ability that
        /// GroundTargeting has just begun to aim is aimed.
        /// </summary>
        public static void WhileAiming(Faction faction)
        {
            var map = Ensure();
            if (map == null) return;
            map._aim = GroundTargeting.Aim;
            map._until = 0f;
            map._faction = faction;
            map.FinishPainting(show: false);   // of what was shown before
            map._painted = false;
            map._state = default;
            map._nextPaint = 0f;
            map.PaintIfChanged();
        }

        /// <summary>The Great Rewind: those who fell here rise.</summary>
        public static void Rise(float3[] fell)
        {
            var map = Ensure();
            if (map == null || fell == null || fell.Length == 0) return;
            map._aim = 0;
            map._until = Time.unscaledTime + Cfg.rewindSeconds;
            map._painted = false;
            map.FinishPainting(show: false);
            map._dead = new NativeArray<float2>(fell.Length, Allocator.Persistent);
            for (int i = 0; i < fell.Length; i++) map._dead[i] = fell[i].xz;
            map.Paint();
        }

        private static FallenMap Ensure()
        {
            if (Cfg == null || !TerrainUtility.IsReady()) return null;
            // Of the match's scene, not kept: the next match has another ground.
            if (_instance == null) _instance = new GameObject("FallenMap").AddComponent<FallenMap>();
            _instance.enabled = true;
            return _instance;
        }

        private void Update()
        {
            bool aiming = _aim != 0 && GroundTargeting.IsActive && GroundTargeting.Aim == _aim;
            if (!aiming) _aim = 0;
            bool wanted = aiming || Time.unscaledTime < _until;

            if (_painting && _job.IsCompleted) FinishPainting(show: true);
            if (aiming) PaintIfChanged();

            // It fades in once there is a picture, and fades out with the last one.
            if (_painted || !wanted)
                _shown = Mathf.MoveTowards(_shown, wanted ? 1f : 0f,
                    Time.unscaledDeltaTime / Mathf.Max(0.01f, wanted ? Cfg.fadeInSeconds : Cfg.fadeOutSeconds));
            if (_ground != null) _ground.fadeFactor = _shown;
            if (!wanted && _shown <= 0f) Hide();
        }

        private void Hide()
        {
            FinishPainting(show: false);
            GroundDecals.Return(_ground);
            _ground = null;
            _painted = false;
            enabled = false;
        }

        private void OnDestroy()
        {
            FinishPainting(show: false);
            GroundDecals.Return(_ground);
            if (_large != null) Destroy(_large);
            if (_small != null) Destroy(_small);
            if (_instance == this) _instance = null;
        }

        #endregion

        #region Paint

        private void PaintIfChanged()
        {
            if (_painting || Time.unscaledTime < _nextPaint) return;
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated
                || !Fallen.TryGet(world.EntityManager, _faction, out var list, isReadOnly: true)) return;

            int n = list.Length;
            var state = n == 0 ? (0, 0, 0) : (n, list[n - 1].Step, list[n - 1].NetworkId);
            if (_painted && state == _state) return;
            _state = state;
            _dead = new NativeArray<float2>(n, Allocator.Persistent);
            for (int i = 0; i < n; i++) _dead[i] = list[i].Position.xz;
            Paint();
        }

        private void Paint()
        {
            var c = Cfg;
            _nextPaint = Time.unscaledTime + c.repaintSeconds;
            TerrainUtility.GetPlayableBounds(out var min, out var max);
            Vector2 span = max - min;
            float longer = Mathf.Max(1f, Mathf.Max(span.x, span.y));

            _job = Picture(ref _large, "FallenMap", c.groundTexels, min, span, c.reach, 0f);
            _job = JobHandle.CombineDependencies(_job,
                Picture(ref _small, "FallenMapSmall", c.minimapTexels, min, span,
                        Mathf.Max(c.reach, longer * c.minimapLeastShare), c.minimapVeil));
            JobHandle.ScheduleBatchedJobs();
            _painting = true;

            if (_ground == null) _ground = GroundDecals.Rent(GroundDecals.Band(), Color.clear);
            GroundDecals.SetPretinted(_ground, _large);
            GroundDecals.LightAsFlat(_ground.material);
            Vector2 mid = (min + max) * 0.5f;
            GroundDecals.Place(_ground, new Vector3(mid.x, TerrainUtility.GetHeight(mid.x, mid.y), mid.y), span.x, span.y);
            _ground.size = new Vector3(span.x, span.y, Depth);
            _ground.fadeFactor = _shown;
        }

        private JobHandle Picture(ref Texture2D tex, string name, int texels, Vector2 min, Vector2 span,
            float reach, float veil)
        {
            float perTexel = Mathf.Max(span.x, span.y) / Mathf.Max(16, texels);
            int w = Mathf.Max(1, Mathf.RoundToInt(span.x / perTexel)), h = Mathf.Max(1, Mathf.RoundToInt(span.y / perTexel));
            if (tex == null || tex.width != w || tex.height != h)
            {
                if (tex != null) Destroy(tex);
                tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
                { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            }
            var c = Cfg;
            return new Density
            {
                Dead = _dead,
                Min = min,
                Texel = new float2(span.x / w, span.y / h),
                W = w,
                H = h,
                Reach = Mathf.Max(0.1f, reach),
                Least = Mathf.Max(1f, c.leastTop),
                Faint = (Vector4)c.faint,
                Strong = (Vector4)c.strong,
                Edge = Mathf.Max(0.01f, c.softEdge),
                Veil = veil,
                Pixels = tex.GetPixelData<Color32>(0),
            }.Schedule();
        }

        private void FinishPainting(bool show)
        {
            if (_painting)
            {
                _job.Complete();
                _painting = false;
                if (show)
                {
                    _large.Apply(false, false);
                    _small.Apply(false, false);
                    _painted = true;
                }
            }
            if (_dead.IsCreated) _dead.Dispose();
        }

        /// <summary>The density of the dead, and its colours.</summary>
        [BurstCompile]
        private struct Density : IJob
        {
            [ReadOnly] public NativeArray<float2> Dead;
            public float2 Min, Texel;
            public int W, H;
            public float Reach, Least, Edge, Veil;
            public float4 Faint, Strong;
            [WriteOnly] public NativeArray<Color32> Pixels;

            public void Execute()
            {
                var sum = new NativeArray<float>(W * H, Allocator.Temp);
                float2 reach = Reach / Texel;
                for (int i = 0; i < Dead.Length; i++)
                {
                    float2 at = (Dead[i] - Min) / Texel - 0.5f;
                    int2 lo = math.max(0, (int2)math.ceil(at - reach));
                    int2 hi = math.min(new int2(W - 1, H - 1), (int2)math.floor(at + reach));
                    for (int y = lo.y; y <= hi.y; y++)
                    for (int x = lo.x; x <= hi.x; x++)
                    {
                        float q = 1f - math.lengthsq((new float2(x, y) - at) * Texel) / (Reach * Reach);
                        if (q > 0f) sum[y * W + x] += q * q;
                    }
                }

                float top = Least;
                for (int i = 0; i < sum.Length; i++) top = math.max(top, sum[i]);
                float scale = 1f / math.log(1f + top);

                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dead = sum[y * W + x];
                    float4 colour = math.lerp(Faint, Strong, math.log(1f + dead) * scale);
                    colour.w *= math.smoothstep(0f, Edge, dead);

                    // Over a veil of black, for the minimap.
                    float a = colour.w + Veil * (1f - colour.w);
                    if (a > 0f) colour.xyz *= colour.w / a;
                    Pixels[y * W + x] = new Color32((byte)(math.saturate(colour.x) * 255f), (byte)(math.saturate(colour.y) * 255f),
                                                    (byte)(math.saturate(colour.z) * 255f), (byte)(math.saturate(a) * 255f));
                }
                sum.Dispose();
            }
        }

        #endregion
    }
}
