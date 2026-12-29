// GroundMist.cs
// Mist with a body (docs/Design/Sky_And_Weather.md § 5; the work is done in
// Shaders/Sky/TWBGroundMist.shader). Only the gameplay camera has it: two small passes
// before anything transparent is drawn make a picture of the mist, and a draw in the
// transparent queue lays it over the frame just before the fog of war, which covers it.
//
// Lives on the DayNightCycle's object, as long as that does. Presentation only.

using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World;

namespace TheWaningBorder.Rendering
{
    public sealed class GroundMist : MonoBehaviour
    {
        private const float Nothing = 0.004f;        // less of it than this is none

        private static readonly int ShapeId = Shader.PropertyToID("_MistShape"), BodyId = Shader.PropertyToID("_MistBody"), SpanId = Shader.PropertyToID("_MistSpan"), DriftId = Shader.PropertyToID("_MistDrift");
        private static readonly int SunId = Shader.PropertyToID("_MistSun"), SkyId = Shader.PropertyToID("_MistSky"), SizeId = Shader.PropertyToID("_MistSize"), MistId = Shader.PropertyToID("_TWBAirMist");

        private GroundMistConfig _cfg;
        private DayNightCycle _day;
        private Material _material;
        private MistPass _pass;
        private Vector2 _drifted;
        private bool _on;

        /// <summary>The player's choice, or the asset's while there is none.</summary>
        public static bool Active => GameSettings.Mist ?? (ComponentConfig.Require<GroundMistConfig>()?.enabled ?? false);
        private bool Wanted => GameSettings.Mist ?? _cfg.enabled;

        void Awake()
        {
            _cfg = ComponentConfig.Require<GroundMistConfig>();
            _day = GetComponent<DayNightCycle>();
            if (_cfg == null || _cfg.shader == null || _day == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) { enabled = false; return; }
            _material = CoreUtils.CreateEngineMaterial(_cfg.shader);
            _pass = new MistPass { material = _material };
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Before;

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Before;
            _on = false;
        }

        void OnDestroy()
        {
            _pass?.Release();
            CoreUtils.Destroy(_material);
        }

        void LateUpdate()
        {
            var light = _day.Light;
            var weather = _day.Weather;
            var climate = _day.Climate;
            var land = _day.Land;
            float much = climate != null ? climate.mist * light.mist * weather.Look.mist : 0f;
            var camera = PresentationState.MainCamera;
            _on = Wanted && much > Nothing && camera != null;
            if (!_on) return;

            _drifted += weather.Wind * (_cfg.drifts * weather.Force * Time.deltaTime);
            float thins = Mathf.Max(_cfg.thinsOver, 0.1f), stands = Mathf.Max(_cfg.standsOver, 0.1f), span = 4f * Mathf.Max(thins, stands);
            _material.SetVector(ShapeId, new Vector4(land.Low, 1f / thins, 1f / stands, climate.mistOver));
            _material.SetVector(BodyId, new Vector4(_cfg.thick * much, Mathf.Clamp01(_cfg.torn), land.Top + span, _cfg.reach));
            _material.SetVector(SpanId, new Vector4(span, land.Bottom, Mathf.Clamp(_cfg.mostHidden, 0.05f, 1f), 0f));
            _material.SetVector(DriftId, new Vector4(_drifted.x, _drifted.y, Mathf.Max(_cfg.largeShapes, 1f), Mathf.Max(_cfg.smallShapes, 1f)));
            Color sun = (light.mistLit * climate.mistTint).linear * _cfg.sunIn, sky = (light.mistShade * climate.mistTint).linear * _cfg.skyIn;
            _material.SetVector(SunId, new Vector4(sun.r, sun.g, sun.b, _cfg.againstLight));
            _material.SetVector(SkyId, new Vector4(sky.r, sky.g, sky.b, 0f));
            int coarser = Mathf.Clamp(_cfg.coarser, 1, 8), w = Mathf.Max(camera.pixelWidth / coarser, 1), h = Mathf.Max(camera.pixelHeight / coarser, 1);
            _pass.width = w;
            _pass.height = h;
            _material.SetVector(SizeId, new Vector4(w, h, 1f / w, 1f / h));

            var how = new RenderParams(_material)
            {
                camera = camera,
                worldBounds = new Bounds(camera.transform.position, Vector3.one * 2000f),
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off,
            };
            Graphics.RenderPrimitives(how, MeshTopology.Triangles, 3);
        }

        private void Before(ScriptableRenderContext context, Camera camera)
        {
            if (!_on || camera != PresentationState.MainCamera) return;
            camera.GetUniversalAdditionalCameraData()?.scriptableRenderer?.EnqueuePass(_pass);
        }

        private sealed class MistPass : ScriptableRenderPass
        {
            public Material material;
            public int width, height;
            private RTHandle _marched, _smooth;

            private sealed class PassData
            {
                public Material material;
                public int pass;
            }

            public MistPass()
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                profilingSampler = new ProfilingSampler("Ground Mist");
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public void Release()
            {
                _marched?.Release();
                _smooth?.Release();
                _marched = _smooth = null;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (material == null || !resources.cameraDepthTexture.IsValid()) return;
                var size = new RenderTextureDescriptor(width, height, GraphicsFormat.R16G16B16A16_SFloat, 0);
                RenderingUtils.ReAllocateHandleIfNeeded(ref _marched, size, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_TWBMistMarched");
                RenderingUtils.ReAllocateHandleIfNeeded(ref _smooth, size, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_TWBMistSmooth");
                TextureHandle marched = graph.ImportTexture(_marched), smooth = graph.ImportTexture(_smooth);
                Draw(graph, resources, 0, TextureHandle.nullHandle, marched);
                Draw(graph, resources, 1, marched, smooth);
            }

            private void Draw(RenderGraph graph, UniversalResourceData resources, int pass, TextureHandle from, TextureHandle to)
            {
                using var builder = graph.AddRasterRenderPass<PassData>(pass == 0 ? "Ground Mist: March" : "Ground Mist: Smooth", out var data, profilingSampler);
                data.material = material;
                data.pass = pass;
                builder.UseTexture(resources.cameraDepthTexture);
                if (from.IsValid()) builder.UseTexture(from);
                else if (resources.mainShadowsTexture.IsValid()) builder.UseTexture(resources.mainShadowsTexture);
                builder.SetRenderAttachment(to, 0, AccessFlags.WriteAll);
                builder.SetGlobalTextureAfterPass(to, MistId);
                builder.AllowPassCulling(false);
                builder.SetRenderFunc((PassData d, RasterGraphContext ctx) =>
                    ctx.cmd.DrawProcedural(Matrix4x4.identity, d.material, d.pass, MeshTopology.Triangles, 3, 1));
            }
        }
    }
}
