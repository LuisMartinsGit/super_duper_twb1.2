// DayNightCycle.cs
// The sky over a match (docs/Design/Sky_And_Weather.md): what hour it is, where sun and
// moon stand and what light they give, the clouds that cross it and their shadows, and
// the grade everything is seen through. What the weather is doing it asks Weather.cs.
//
// Hour and weather follow from the match's clock and its seed, so they are the same for
// everybody and in every replay. The simulation never asks here: it is only light.
//
// It says what there is to say once a frame, to the lamp, to RenderSettings and, by
// names that begin with _TWB, to every shader that wants to know (Shaders/Sky/). Every
// number lives in DayNightCycle.asset beside this file.
//
// The one-tint rule (Art_Direction.md §3.1), learned the hard way: an
// earlier "blue-volcanic" tuning stacked sun tint × bloom tint × colour
// filter × white balance × negative exposure into a near-black image.
// Colour temperature therefore comes from exactly two places — the light
// of the hour and the SMH shadows tint. Bloom tint and colour filter stay
// white, WhiteBalance is not registered, and postExposure is a knob that
// is expected to stay at 0.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.World
{
    public partial class DayNightCycle : MonoBehaviour
    {
        /// <summary>The one of the running match, or null.</summary>
        public static DayNightCycle Current { get; private set; }

        private DayNightCycleConfig _cfg;
        private DayNightCycleConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<DayNightCycleConfig>());
        private WeatherConfig _weatherCfg;
        private WeatherConfig WeatherCfg
            => _weatherCfg != null ? _weatherCfg : (_weatherCfg = ComponentConfig.Require<WeatherConfig>());

        // ── What it is now ──
        /// <summary>The hour, 0..24.</summary>
        public float Hour { get; private set; }
        /// <summary>How much of a night it is, 0..1.</summary>
        public float Night { get; private set; }
        /// <summary>The light as the clouds leave it.</summary>
        public LightOfHour Light { get; private set; }
        public WeatherNow Weather { get; private set; }
        public Climate Climate { get; private set; }
        /// <summary>The lie of the land, for what drifts and lies over it.</summary>
        public Land Land { get; private set; }
        /// <summary>Height the sea of mist past the map's edge ends at above.</summary>
        public float MistSea => Land.Edge - Cfg.mistSeaUnder;

        private static float? _heldHour;

        /// <summary>For pictures and tests: this hour and this sky, until Release.</summary>
        public static void Hold(float hour, SkyKind sky)
        {
            _heldHour = Mathf.Repeat(hour, 24f);
            World.Weather.Held = sky;
            if (Current != null) Current.Step(force: true);
        }

        public static void Release()
        {
            _heldHour = null;
            World.Weather.Held = null;
            if (Current != null) Current.Step(force: true);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Begin()
        {
            Current = null;
            _heldHour = null;
        }

        // ── Runtime ──
        private const float ClockCatchesUp = 4f;        // a second: the clock of the match steps, the sky must not
        private const float ClockJumps = 2f;            // seconds it may be off before it is set at once
        private const float AmbientEvery = 0.2f;        // seconds: every change of it is sent to every instance on the map

        private Light _sun;
        private UniversalAdditionalLightData _sunData;
        private Volume _volume;
        private Camera _mainCamera;
        /// <summary>Height of the ground the camera looks at.</summary>
        private float? _sight;
        private const int SightSteps = 32;
        private const float SightCatchesUp = 4f;
        private Material _skyMaterial;
        private Material _shadowMaterial;
        private RenderTexture _cloudShadow;
        private CommandBuffer _shadowCommands;
        private double _clock = -1d;
        private float _ambientDue;
        private Vector2 _walk;
        private UnityEngine.Terrain _terrain;

        void Awake()
        {
            Current = this;
            CreateOrFindSun();
            ConfigureShadows();
            EnsurePostProcessingVolume();
            ApplyPostProcessingValues();
            MakeSky();
            Step(force: true);
            gameObject.AddComponent<TheWaningBorder.Rendering.GroundMist>();
            gameObject.AddComponent<TheWaningBorder.Rendering.AirDrift>();
            gameObject.AddComponent<TheWaningBorder.Rendering.WorldEdge>();
            DynamicGI.UpdateEnvironment();          // once: what mirrors the surroundings mirrors this sky
            _mainCamera = PresentationState.GameplayCamera;
            ConfigureCamera(_mainCamera);
        }

        void Update()
        {
            // Push current asset values every frame so tuning at Play time takes
            // effect. Cheap — a handful of float / colour assignments.
            Step(force: false);
            ApplyPostProcessingValues();

            // The gameplay camera can appear on a later frame (lobby → game
            // transitions, scene reloads). Configure it when we first see it.
            var camera = PresentationState.GameplayCamera;
            if (camera != _mainCamera)
            {
                _mainCamera = camera;
                ConfigureCamera(_mainCamera);
            }
        }

        void LateUpdate()
        {
            FindTheGround();
            DrawCloudShadows();
        }

        // ════════════════════════════════════════════════════════════════
        // THE HOUR AND ITS LIGHT
        // ════════════════════════════════════════════════════════════════

        private void Step(bool force)
        {
            var cfg = Cfg;
            var weatherCfg = WeatherCfg;
            if (cfg == null || weatherCfg == null || _sun == null) return;

            Survey();
            double now = SimCadence.MatchTimeOr(SimClock.Elapsed), off = now - _clock;
            _clock = force || _clock < 0d || System.Math.Abs(off) > ClockJumps ? now : _clock + off * (1d - System.Math.Exp(-Time.deltaTime * ClockCatchesUp));

            Hour = _heldHour ?? cfg.HourAt(_clock);
            Climate = weatherCfg.ClimateOf(gameObject.scene.name == "DontDestroyOnLoad" || _terrain == null
                ? UnityEngine.SceneManagement.SceneManager.GetActiveScene().name : _terrain.gameObject.scene.name);
            Weather = World.Weather.At(weatherCfg, Climate, GameSettings.SpawnSeed, _clock);
            Night = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 7f, Mathf.Abs(Mathf.Repeat(Hour, 24f) - 12f)));
            Light = Dimmed(UnderClouds(cfg.At(Hour), Weather.Look, cfg), Mathf.Lerp(1f, Climate.night, Night));

            var light = Light;
            _sun.transform.SetPositionAndRotation(Vector3.zero, cfg.Turn(Hour));
            _sun.color = light.light;
            _sun.intensity = light.strength;
            _sun.shadowStrength = light.shadows;

            _ambientDue -= Time.unscaledDeltaTime;
            if (force || _ambientDue <= 0f)
            {
                _ambientDue = AmbientEvery;
                RenderSettings.ambientMode = AmbientMode.Custom;
                RenderSettings.ambientProbe = Trilight(light.ambientSky, light.ambientEquator, light.ambientGround);
                // What shines by mirroring its surroundings mirrors them as they were painted at the picture's hour.
                RenderSettings.reflectionIntensity = Mathf.Clamp01(Brightness(light.ambientSky) / Mathf.Max(Brightness(cfg.At(cfg.pictureHour).ambientSky), 0.01f));
            }

            // Enabled only when a density is actually set — this also OVERRIDES any
            // fog baked into the map scene's RenderSettings.
            RenderSettings.fog = cfg.fogDensity > 0f;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = light.mistShade;
            RenderSettings.fogDensity = cfg.fogDensity;

            Tell(cfg, weatherCfg, light);
        }

        /// <summary>What a sky full of clouds leaves of an hour's light.</summary>
        private static LightOfHour UnderClouds(LightOfHour l, in SkyLook sky, DayNightCycleConfig cfg)
        {
            float closed = sky.closed, dark = 1f - cfg.heavyTakes * sky.heavy;
            // A night under clouds stays blue.
            float grey = closed * Mathf.Lerp(cfg.closedGrey, cfg.closedGreyByNight, Mathf.Clamp01(l.stars));
            // What the clouds take from the lamp comes down from the whole sky instead, in part.
            Color spread = l.light.linear * (l.strength * cfg.cloudShade * closed * cfg.closedSpreads);
            l.ambientSky = Greyer((l.ambientSky.linear + spread).gamma, grey) * dark;
            l.ambientEquator = Greyer((l.ambientEquator.linear + spread * 0.6f).gamma, grey) * dark;
            l.ambientGround = Greyer((l.ambientGround.linear + spread * 0.35f).gamma, grey) * dark;
            l.strength *= (1f - cfg.cloudShade * closed) * dark;
            l.light = Greyer(l.light, grey);
            l.shadows *= Mathf.Lerp(1f, cfg.closedShadows, closed);
            l.glow *= 1f - closed;
            l.stars *= 1f - closed;
            l.cloudLit = Color.LerpUnclamped(l.cloudLit, l.cloudShade * 1.35f, closed * 0.6f) * dark;
            l.cloudShade *= dark;
            l.mistLit = Color.LerpUnclamped(l.mistLit, l.mistShade * 1.25f, closed * 0.7f) * dark;
            l.mistShade *= dark;
            return l;
        }

        private static LightOfHour Dimmed(LightOfHour l, float by)
        {
            l.strength *= by;
            l.ambientSky = (l.ambientSky.linear * by).gamma;
            l.ambientEquator = (l.ambientEquator.linear * by).gamma;
            l.ambientGround = (l.ambientGround.linear * by).gamma;
            return l;
        }

        /// <summary>The light that falls on level ground under an open sky, linear; high: the sine of how high the lamp stands.</summary>
        private static Color OnOpenGround(in LightOfHour l, float high) => l.light.linear * (l.strength * Mathf.Max(high, 0f)) + l.ambientSky.linear;

        private static float Brightness(Color c) => c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;

        private static Color Greyer(Color c, float t)
        {
            float g = Brightness(c);
            return Color.LerpUnclamped(c, new Color(g, g, g, c.a), t);
        }

        /// <summary>
        /// Three colours of light, from above, from the sides and from below, as the
        /// probe every lit surface asks. Unity makes one of its own out of the
        /// Trilight colours, but not while a match runs without being asked to
        /// rebuild its whole environment each time.
        /// </summary>
        public static SphericalHarmonicsL2 Trilight(Color sky, Color equator, Color ground)
        {
            var sh = new SphericalHarmonicsL2();
            Color s = sky.linear, e = equator.linear, g = ground.linear;
            for (int i = 0; i < 3; i++)
            {
                float a = e[i], b = (s[i] - g[i]) * 0.5f, c = (s[i] + g[i]) * 0.5f - e[i];
                sh[i, 0] = a + c / 3f;
                sh[i, 1] = b;
                sh[i, 6] = -c / 6f;
                sh[i, 8] = -c / 2f;
            }
            return sh;
        }

        // ════════════════════════════════════════════════════════════════
        // THE LAND UNDER IT
        // ════════════════════════════════════════════════════════════════

        private void Survey()
        {
            var terrain = TerrainUtility.GetActiveTerrain();
            if (terrain == _terrain && (terrain == null || Land.Data == terrain.terrainData)) return;
            _terrain = terrain;
            Land = Land.Of(terrain, WaterPlane.Instance);
            var data = Land.Data;
            Shader.SetGlobalTexture(Ids.Land, data != null ? (Texture)data.heightmapTexture : Texture2D.blackTexture);
            float n = data != null ? data.heightmapResolution : 1f;
            Vector2 size = Land.Rect.size, scale = new Vector2((n - 1f) / (n * Mathf.Max(size.x, 1f)), (n - 1f) / (n * Mathf.Max(size.y, 1f)));
            Shader.SetGlobalVector(Ids.LandST, new Vector4(scale.x, scale.y, 0.5f / n - Land.Rect.xMin * scale.x, 0.5f / n - Land.Rect.yMin * scale.y));
            Shader.SetGlobalVector(Ids.LandRect, new Vector4(Land.Rect.xMin, Land.Rect.yMin, size.x, size.y));
        }

        // ════════════════════════════════════════════════════════════════
        // THE SKY
        // ════════════════════════════════════════════════════════════════

        private static class Ids
        {
            public static readonly int Light = Shader.PropertyToID("_TWBSkyLight");
            public static readonly int Fill = Shader.PropertyToID("_TWBSkyFill");
            public static readonly int Zenith = Shader.PropertyToID("_TWBSkyZenith");
            public static readonly int Horizon = Shader.PropertyToID("_TWBSkyHorizon");
            public static readonly int Glow = Shader.PropertyToID("_TWBSkyGlow");
            public static readonly int Disc = Shader.PropertyToID("_TWBSkyDisc");
            public static readonly int CloudLit = Shader.PropertyToID("_TWBSkyCloudLit");
            public static readonly int CloudShade = Shader.PropertyToID("_TWBSkyCloudShade");
            public static readonly int Clouds = Shader.PropertyToID("_TWBSkyClouds");
            public static readonly int Drift = Shader.PropertyToID("_TWBSkyDrift");
            public static readonly int Mist = Shader.PropertyToID("_TWBSkyMist");
            public static readonly int MistShade = Shader.PropertyToID("_TWBSkyMistShade");
            public static readonly int Below = Shader.PropertyToID("_TWBSkyBelow");
            public static readonly int Noise = Shader.PropertyToID("_TWBSkyNoise");
            public static readonly int Wind = Shader.PropertyToID("_TWBWind");
            public static readonly int WindWalk = Shader.PropertyToID("_TWBWindWalk");
            public static readonly int Weather = Shader.PropertyToID("_TWBWeather");
            public static readonly int Daylight = Shader.PropertyToID("_TWBDaylight");
            public static readonly int Waves = Shader.PropertyToID("_TWBWaves");
            public static readonly int Foam = Shader.PropertyToID("_TWBFoam");
            public static readonly int Water = Shader.PropertyToID("_TWBWater");
            public static readonly int Land = Shader.PropertyToID("_TWBLand");
            public static readonly int LandST = Shader.PropertyToID("_TWBLandST");
            public static readonly int LandSpan = Shader.PropertyToID("_TWBLandSpan");
            public static readonly int LandRect = Shader.PropertyToID("_TWBLandRect");
            public static readonly int LightRight = Shader.PropertyToID("_LightRight");
            public static readonly int LightUp = Shader.PropertyToID("_LightUp");
            public static readonly int LightForward = Shader.PropertyToID("_LightForward");
            public static readonly int Window = Shader.PropertyToID("_Window");
        }

        private void MakeSky()
        {
            var cfg = Cfg;
            if (cfg == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            if (cfg.skyShader != null)
            {
                _skyMaterial = CoreUtils.CreateEngineMaterial(cfg.skyShader);
                RenderSettings.skybox = _skyMaterial;
            }
            if (cfg.cloudShadowShader != null)
            {
                _shadowMaterial = CoreUtils.CreateEngineMaterial(cfg.cloudShadowShader);
                _shadowCommands = new CommandBuffer { name = "Cloud Shadows" };
            }
            if (cfg.skyNoise != null) Shader.SetGlobalTexture(Ids.Noise, cfg.skyNoise);
            if (cfg.waterWaves != null) Shader.SetGlobalTexture(Ids.Waves, cfg.waterWaves);
            if (cfg.waterFoam != null) Shader.SetGlobalTexture(Ids.Foam, cfg.waterFoam);
        }

        private static Vector4 V(Color c, float w)
        {
            c = c.linear;
            return new Vector4(c.r, c.g, c.b, w);
        }

        private static Vector2 Heading(float degrees) => new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

        private void Tell(DayNightCycleConfig cfg, WeatherConfig weatherCfg, in LightOfHour l)
        {
            var sky = Weather.Look;
            Vector3 to = -_sun.transform.forward;
            bool day = Hour >= 6f && Hour < 18f;
            Shader.SetGlobalVector(Ids.Light, new Vector4(to.x, to.y, to.z, day ? 1f : 0f));
            Shader.SetGlobalVector(Ids.Fill, V(l.ambientSky, 1f));
            Shader.SetGlobalVector(Ids.Zenith, V(l.zenith, l.stars));
            Shader.SetGlobalVector(Ids.Horizon, V(l.horizon, l.horizonLow));
            Shader.SetGlobalVector(Ids.Glow, V(l.glow, l.glowClose));
            Shader.SetGlobalVector(Ids.Disc, V(l.disc, day ? 0.99985f : 0.9997f));
            Shader.SetGlobalVector(Ids.CloudLit, V(l.cloudLit, 1f));
            Shader.SetGlobalVector(Ids.CloudShade, V(l.cloudShade, sky.veils));
            Shader.SetGlobalVector(Ids.Clouds, new Vector4(sky.cover, Mathf.Max(sky.softness, 0.01f), Land.Low + cfg.cloudHeight, Mathf.Max(cfg.cloudTile, 1f)));

            // The clouds go their own steady way high above the wind on the ground, or they would not be the same for everybody.
            float seconds = (float)System.Math.Max(_clock, 0d), from = (GameSettings.SpawnSeed & 0xFFFF) * 0.37f;
            Vector2 heaps = Heading(Climate.windTo) * (weatherCfg.cloudSpeed * seconds) + new Vector2(from, -from * 0.61f);
            Vector2 veils = Heading(Climate.windTo + 24f) * (weatherCfg.veilSpeed * seconds);
            Shader.SetGlobalVector(Ids.Drift, new Vector4(heaps.x, heaps.y, veils.x, veils.y));

            var tint = Climate.mistTint;
            Shader.SetGlobalVector(Ids.Mist, V(l.mistLit * tint, cfg.mistSeaFar));
            Shader.SetGlobalVector(Ids.MistShade, V(l.mistShade * tint, 1f));
            Shader.SetGlobalVector(Ids.Below, new Vector4(MistSea, Mathf.Max(cfg.mistSeaBillows, 0.1f), Mathf.Max(cfg.mistSeaTile, 1f), 0f));

            _walk += Weather.Wind * (7.5f * Weather.Force * Time.deltaTime);
            Shader.SetGlobalVector(Ids.Wind, new Vector4(Weather.Wind.x, Weather.Wind.y, Weather.Force, 1f));
            Shader.SetGlobalVector(Ids.WindWalk, new Vector4(_walk.x, _walk.y, 0f, 0f));
            Shader.SetGlobalVector(Ids.Weather, new Vector4(Weather.Rain, Weather.Snow, Weather.Wet, Night));
            Color now = OnOpenGround(l, to.y), painted = OnOpenGround(cfg.At(cfg.pictureHour), -(cfg.Turn(cfg.pictureHour) * Vector3.forward).y);
            Shader.SetGlobalVector(Ids.Daylight, new Vector4(now.r / Mathf.Max(painted.r, 0.01f), now.g / Mathf.Max(painted.g, 0.01f), now.b / Mathf.Max(painted.b, 0.01f), 1f));
            Shader.SetGlobalVector(Ids.LandSpan, new Vector4(Land.Data != null ? Land.Data.size.y * 65535f / 32766f : 0f, Land.Ground, Land.Water, Land.Data != null ? 1f : 0f));
            Shader.SetGlobalVector(Ids.Water, new Vector4(cfg.waterWaves != null && cfg.waterFoam != null ? 1f : 0f, 0f, 0f, 0f));
        }

        /// <summary>Where the camera looks at on the ground: up on a plateau, on the plateau.</summary>
        public Vector3 Focus()
        {
            var cam = _mainCamera != null ? _mainCamera.transform : null;
            return cam != null ? Along(cam, _sight ?? Land.Low) : new Vector3(Land.Rect.center.x, Land.Low, Land.Rect.center.y);
        }

        /// <summary>Where the camera's sight comes down to a height.</summary>
        private static Vector3 Along(Transform cam, float height)
        {
            Vector3 p = cam.position, d = cam.forward;
            float away = d.y < -0.05f ? Mathf.Min((p.y - height) / -d.y, 300f) : 120f;
            return p + d * Mathf.Max(away, 0f);
        }

        /// <summary>
        /// How high the ground lies that the camera looks at. What drifts in the air drifts over
        /// that ground: measured from the map's low ground, it would be under every plateau. Over
        /// a cliff's edge it follows in a moment and not at once, so that nothing in the air jumps.
        /// </summary>
        private void FindTheGround()
        {
            if (_mainCamera == null) return;
            var cam = _mainCamera.transform;
            Vector3 from = cam.position, to = Along(cam, Land.Low);
            float height = Land.Low;
            for (int i = 1; i <= SightSteps; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, i / (float)SightSteps);
                float ground = Land.HeightAt(at.x, at.z);
                if (at.y > ground) continue;
                height = ground;
                break;
            }
            _sight = _sight is float last ? Mathf.Lerp(last, height, 1f - Mathf.Exp(-Time.unscaledDeltaTime * SightCatchesUp)) : height;
        }

        /// <summary>The clouds round the camera as the light sees the ground through them, hung before it as its cookie.</summary>
        private void DrawCloudShadows()
        {
            var cfg = Cfg;
            if (cfg == null || _shadowMaterial == null || _sun == null) return;
            int side = Mathf.Clamp(cfg.cloudShadowPixels, 64, 2048);
            if (_cloudShadow == null || _cloudShadow.width != side)
            {
                if (_cloudShadow != null) _cloudShadow.Release();
                _cloudShadow = new RenderTexture(side, side, 0, UnityEngine.Experimental.Rendering.GraphicsFormat.R8_UNorm)
                { name = "Cloud Shadows", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                _cloudShadow.Create();
            }
            float reach = Mathf.Max(cfg.cloudShadowReach, 50f), texel = reach / side;
            var lamp = _sun.transform;
            Vector3 focus = Focus();
            float x = Mathf.Round(Vector3.Dot(lamp.right, focus) / texel) * texel, y = Mathf.Round(Vector3.Dot(lamp.up, focus) / texel) * texel;
            _shadowMaterial.SetVector(Ids.LightRight, lamp.right);
            _shadowMaterial.SetVector(Ids.LightUp, lamp.up);
            _shadowMaterial.SetVector(Ids.LightForward, lamp.forward);
            // Under a closed sky the lamp itself is dimmed: then it is no shadow any more, and it reaches shaders that never heard of a cookie.
            _shadowMaterial.SetVector(Ids.Window, new Vector4(x, y, reach, cfg.cloudShade * (1f - Weather.Look.closed)));
            _shadowCommands.Clear();
            _shadowCommands.SetRenderTarget(_cloudShadow, RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
            _shadowCommands.DrawProcedural(Matrix4x4.identity, _shadowMaterial, 0, MeshTopology.Triangles, 3);
            Graphics.ExecuteCommandBuffer(_shadowCommands);
            _sun.cookie = _cloudShadow;
            _sunData.lightCookieSize = new Vector2(reach, reach);
            _sunData.lightCookieOffset = new Vector2(x, y);
        }

        // ════════════════════════════════════════════════════════════════
        // LAMP AND CAMERA
        // ════════════════════════════════════════════════════════════════

        private void CreateOrFindSun()
        {
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var l in lights)
            {
                if (l.type == LightType.Directional)
                {
                    _sun = l;
                    break;
                }
            }

            if (_sun == null)
            {
                var sunGO = new GameObject("Sun_DirectionalLight");
                _sun = sunGO.AddComponent<Light>();
                _sun.type = LightType.Directional;
            }

            _sun.shadows = LightShadows.Soft;
            _sun.shadowNormalBias = 0.4f;
            _sun.shadowBias = 0.05f;
            _sunData = _sun.GetUniversalAdditionalLightData();
        }

        private void ConfigureShadows()
        {
            QualitySettings.shadowDistance = Cfg.shadowDistance;

            var rpAsset = GraphicsSettings.currentRenderPipeline;
            if (rpAsset != null)
            {
                // The asset value is the AUTHORITY — pushed over the pipeline
                // asset via reflection, so tuning the pipeline asset alone does
                // not stick.
                var sdField = rpAsset.GetType().GetProperty("shadowDistance",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (sdField != null && sdField.CanWrite)
                    sdField.SetValue(rpAsset, Cfg.shadowDistance);

                // 4 -> 2 (2026-08-31 GPU pass): four cascades re-render the
                // scene's shadow casters up to four times for a camera that
                // never sees past ~120 m. Two splits cover that range with no
                // visible seam at RTS height.
                var cascadeField = rpAsset.GetType().GetProperty("shadowCascadeCount",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (cascadeField != null && cascadeField.CanWrite)
                    cascadeField.SetValue(rpAsset, Cfg.shadowCascadeCount);
            }
        }

        /// <summary>
        /// URP cameras default renderPostProcessing=false; without flipping
        /// this flag the global Volume is built but the camera silently
        /// ignores it. The camera is created at runtime in CameraController
        /// without ever touching this flag, so we enable it here from the
        /// canonical post-process owner — and give it the sky, since that is
        /// atmosphere too.
        /// </summary>
        private void ConfigureCamera(Camera cam)
        {
            if (cam == null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = true;
                // One invalid (NaN) pixel out of any shader becomes a glaring
                // ball of light in the bloom; stopped here it is a black dot.
                data.stopNaN = true;
                // Water shows what lies in it and mirrors what stands behind it.
                if (WaterPlane.Instance != null) data.requiresColorOption = CameraOverrideOption.On;
            }
            cam.clearFlags = _skyMaterial != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = Cfg.voidColor;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (_sun != null && _sun.cookie == _cloudShadow) _sun.cookie = null;
            if (_cloudShadow != null) { _cloudShadow.Release(); Destroy(_cloudShadow); }
            _shadowCommands?.Release();
            CoreUtils.Destroy(_skyMaterial);
            CoreUtils.Destroy(_shadowMaterial);
            if (_volume != null && _volume.sharedProfile != null) Destroy(_volume.sharedProfile);
            // Outside a match there is no weather, and water is a painting again.
            Shader.SetGlobalVector(Ids.Wind, Vector4.zero);
            Shader.SetGlobalVector(Ids.Weather, Vector4.zero);
            Shader.SetGlobalVector(Ids.Water, Vector4.zero);
            Shader.SetGlobalVector(Ids.LandSpan, Vector4.zero);
        }
    }
}
