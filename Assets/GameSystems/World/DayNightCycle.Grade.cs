// DayNightCycle.Grade.cs
// The grade a match is seen through (docs/Design/Art_Direction.md § 3): one global URP
// volume whose values are pushed from the config every frame, so editing the asset in Play
// mode is live — and persists, because it is an asset. It is the same at every hour and in
// every weather: colour belongs to the light.

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheWaningBorder.World
{
    public partial class DayNightCycle
    {
        // Cached override component refs — populated once in
        // EnsurePostProcessingVolume, then re-pushed every frame by
        // ApplyPostProcessingValues so the asset is live-tunable during Play
        // mode instead of being frozen at Awake-time values.
        private Vignette _vignetteOverride;
        private Bloom _bloomOverride;
        private ColorAdjustments _colorOverride;
        private ShadowsMidtonesHighlights _smhOverride;
        private Tonemapping _toneOverride;
        private ColorLookup _lutOverride;
        private FilmGrain _grainOverride;

        /// <summary>
        /// Build (or reuse) a global URP Volume and register every override
        /// component the scene uses. Values are NOT written here — call
        /// ApplyPostProcessingValues() to push the config into the
        /// overrides. This split lets the asset stay live at Play time
        /// without rebuilding the profile each frame.
        /// </summary>
        private void EnsurePostProcessingVolume()
        {
            _volume = GetComponent<Volume>();
            if (_volume == null)
                _volume = gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;
            _volume.weight = 1f;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "TWB_StaticAtmosphereProfile";

            _vignetteOverride = profile.Add<Vignette>(true);
            _bloomOverride    = profile.Add<Bloom>(true);
            _colorOverride    = profile.Add<ColorAdjustments>(true);
            _smhOverride      = profile.Add<ShadowsMidtonesHighlights>(true);
            _grainOverride    = profile.Add<FilmGrain>(true);

            // Tonemapping and the colour LUT now come FROM the asset, so the
            // look is tunable in Play mode like every other value here.
            _toneOverride = profile.Add<Tonemapping>(true);
            _lutOverride = profile.Add<ColorLookup>(true);

            // NOTE: WhiteBalance is deliberately not registered (one-tint
            // rule, file header).

            _volume.sharedProfile = profile;
        }

        /// <summary>
        /// Push current config values into the cached override components.
        /// Cheap — only float / Vector4 assignments. Called from Update so
        /// Play-mode asset tweaks take effect immediately.
        /// </summary>
        private void ApplyPostProcessingValues()
        {
            if (_vignetteOverride != null)
            {
                _vignetteOverride.intensity.Override(Cfg.vignetteIntensity);
                _vignetteOverride.color.Override(Cfg.vignetteColor);
                _vignetteOverride.smoothness.Override(Cfg.vignetteSmoothness);
                _vignetteOverride.rounded.Override(false);
            }

            if (_toneOverride != null)
            {
                var mode = Cfg.tonemapping switch
                {
                    2 => TonemappingMode.ACES,
                    1 => TonemappingMode.Neutral,
                    _ => TonemappingMode.None,
                };
                _toneOverride.mode.Override(mode);
            }

            if (_lutOverride != null)
            {
                // An unset texture leaves the override inactive rather than
                // applying an identity lookup nobody authored.
                _lutOverride.active = Cfg.lutTexture != null;
                if (Cfg.lutTexture != null)
                {
                    _lutOverride.texture.Override(Cfg.lutTexture);
                    _lutOverride.contribution.Override(Mathf.Clamp01(Cfg.lutContribution));
                }
            }

            if (_bloomOverride != null)
            {
                _bloomOverride.intensity.Override(Cfg.bloomIntensity);
                _bloomOverride.threshold.Override(Cfg.bloomThreshold);
                _bloomOverride.scatter.Override(Cfg.bloomScatter);
                // Bloom tint stays white (one-tint rule).
                _bloomOverride.tint.Override(Color.white);
            }

            if (_colorOverride != null)
            {
                _colorOverride.postExposure.Override(Cfg.postExposure);
                _colorOverride.saturation.Override(Cfg.saturation);
                _colorOverride.contrast.Override(Cfg.contrast);
                // colorFilter stays neutral (one-tint rule). Any tint here
                // multiplies every pixel — the fastest way to crush faction
                // reds / greens / blues.
                _colorOverride.colorFilter.Override(Color.white);
            }

            if (_smhOverride != null)
            {
                var s = Cfg.smhShadowsTint;
                var h = Cfg.smhHighlightsTint;
                _smhOverride.shadows.Override(new Vector4(s.r, s.g, s.b, 0f));
                _smhOverride.highlights.Override(new Vector4(h.r, h.g, h.b, 0f));
            }

            if (_grainOverride != null)
            {
                _grainOverride.intensity.Override(Cfg.filmGrainIntensity);
                _grainOverride.response.Override(Cfg.filmGrainResponse);
            }
        }
    }
}
