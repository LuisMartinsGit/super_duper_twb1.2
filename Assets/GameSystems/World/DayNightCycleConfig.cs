using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.World
{
    /// <summary>
    /// Every tunable the match atmosphere uses: the length of the day, the light of
    /// every hour, what clouds take from it, the post-processing grade and the
    /// shadows. The asset is DayNightCycle.asset, beside DayNightCycle.cs; the rules
    /// are in docs/Design/Sky_And_Weather.md § 1, 2 and the grade's in
    /// docs/Design/Art_Direction.md § 3.2.
    ///
    /// There are DELIBERATELY no field initialisers here. The values live in
    /// the asset and nowhere else — a C# initialiser would be a second source
    /// of truth that silently wins whenever the asset is missing a value.
    ///
    /// DayNightCycle re-reads this every frame, so editing the asset in Play
    /// mode is live — and, because it is an asset, the edit PERSISTS when Play
    /// mode ends. That is the intended tuning loop: tune in Play, keep.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Day Night Cycle",
                     fileName = "DayNightCycle")]
    public sealed class DayNightCycleConfig : ScriptableObject, IComponentConfig
    {
        // ── The day ──
        /// <summary>Minutes of a match a whole day takes, and how much of it is between six and six.</summary>
        public float dayMinutes;
        public float daylightShare;
        /// <summary>The hour a match begins at.</summary>
        public float startHour;
        /// <summary>The hour the maps' pictures are taken at (PaintedMapKit.BakeLobby).</summary>
        public float pictureHour;

        // ── The way of sun and moon, degrees over the horizon ──
        public float sunLowest;
        public float sunHighest;
        public float moonLowest;
        public float moonHighest;

        /// <summary>The light of the day, by the hour; what lies between two of them is mixed.</summary>
        public LightOfHour[] hours;

        // ── What clouds do to it ──
        /// <summary>How much of the light a cloud's shadow takes.</summary>
        public float cloudShade;
        /// <summary>Under a closed sky: what is left of the shadows, how much greyer the light is by day and by night, and
        /// how much of what the clouds take from the lamp comes down from the whole sky instead.</summary>
        public float closedShadows;
        public float closedGrey;
        public float closedGreyByNight;
        public float closedSpreads;
        /// <summary>What the heaviest clouds take from the whole of it.</summary>
        public float heavyTakes;
        /// <summary>Metres over the ground the clouds go at, and metres their pattern repeats after.</summary>
        public float cloudHeight;
        public float cloudTile;
        /// <summary>Side of the picture of their shadows round the camera, in metres and in pixels.</summary>
        public float cloudShadowReach;
        public int cloudShadowPixels;

        // ── Past the edge of the map ──
        /// <summary>How far under the lowest of the map's border the sea of mist lies (m), how high its billows stand (m), and how large they are (m).</summary>
        public float mistSeaUnder;
        public float mistSeaBillows;
        public float mistSeaTile;
        /// <summary>How much of the horizon's colour it has at a kilometre.</summary>
        public float mistSeaFar;

        // ── Shaders and pictures; referenced here so they ship ──
        public Shader skyShader;
        public Shader cloudShadowShader;
        public Texture2D skyNoise;
        public Texture2DArray waterWaves;
        public Texture2D waterFoam;

        // ── Fog ──
        /// <summary>Exponential-squared density. 0 disables fog. 0.005 ate the
        /// map at RTS zoom-out (89% fog at 300 m); 0.0015 is 2% at 120 m and
        /// 12% at 300 m — a horizon fade only. Its colour is the hour's mist.</summary>
        public float fogDensity;

        /// <summary>Camera clear colour where there is no sky to draw (a build without its shader).</summary>
        public Color voidColor;

        // ── Post-processing grade ──
        /// <summary>
        /// The tonemapping curve. 0 None, 1 Neutral, 2 ACES.
        ///
        /// This used to be a hard-coded ACES in DayNightCycle, which is the
        /// single biggest thing a stylised look fights: ACES is a filmic curve
        /// built for photographic realism and it desaturates bright colours
        /// toward white. Saturation pushed below it is eaten in the
        /// highlights. Neutral keeps colour true, which is what a cartoon
        /// palette needs. docs/Design/Art_Direction.md § Stylised look.
        /// </summary>
        public int tonemapping;

        /// <summary>
        /// An authored colour LUT (a 1024 x 32 unrolled strip) and how much of
        /// it to apply. THE stylisation tool: one bake carries the hue shifts,
        /// the shadow lift and the saturation that would otherwise be a pile
        /// of separate grade tweaks, and swapping the texture A/Bs a whole
        /// look. Null = no lookup, the rest of the grade stands alone.
        /// </summary>
        public Texture lutTexture;
        public float lutContribution;

        public float vignetteIntensity;
        public Color vignetteColor;
        public float vignetteSmoothness;
        public float bloomIntensity;
        /// <summary>Only HDR (> 1) surfaces cross the threshold: the emissive
        /// ladder in Art_Direction.md §3.4 is the only thing that glows.</summary>
        public float bloomThreshold;
        public float bloomScatter;
        /// <summary>Never used to set mood — brightness comes from emissives
        /// and ambient, not exposure (§3.1).</summary>
        public float postExposure;
        public float saturation;
        public float contrast;
        public Color smhShadowsTint;
        public Color smhHighlightsTint;
        public float filmGrainIntensity;
        public float filmGrainResponse;

        // ── Shadows ──
        /// <summary>The AUTHORITY for shadow distance — pushed over the pipeline
        /// asset at startup, so tuning the asset alone does not stick.</summary>
        public float shadowDistance;
        public int shadowCascadeCount;

        /// <summary>The hour it is so many seconds into a match, 0..24.</summary>
        public float HourAt(double seconds)
        {
            double whole = Mathf.Max(dayMinutes, 0.1f) * 60d, day = whole * Mathf.Clamp(daylightShare, 0.1f, 0.9f), night = whole - day;
            double begun = startHour >= 6f && startHour < 18f
                ? (startHour - 6f) / 12d * day
                : day + Mathf.Repeat(startHour - 18f, 24f) / 12d * night;
            double at = (begun + System.Math.Max(seconds, 0d)) % whole;
            return at < day ? (float)(6d + 12d * at / day) : Mathf.Repeat((float)(18d + 12d * (at - day) / night), 24f);
        }

        /// <summary>The light at an hour: the two entries round it, mixed.</summary>
        public LightOfHour At(float hour)
        {
            if (hours == null || hours.Length == 0) return default;
            hour = Mathf.Repeat(hour, 24f);
            int next = 0;
            while (next < hours.Length && hours[next].hour <= hour) next++;
            var a = hours[(next + hours.Length - 1) % hours.Length];
            var b = hours[next % hours.Length];
            float span = Mathf.Repeat(b.hour - a.hour, 24f);
            return span <= 0f ? a : LightOfHour.Mix(a, b, Mathf.Repeat(hour - a.hour, 24f) / span);
        }

        /// <summary>Where the light of an hour comes from: the sun from six to six, the moon for the rest.</summary>
        public Quaternion Turn(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);
            bool sun = hour >= 6f && hour < 18f;
            float way = sun ? (hour - 6f) / 12f : Mathf.Repeat(hour - 18f, 24f) / 12f;
            float up = Mathf.Sin(way * Mathf.PI);
            return Quaternion.Euler(sun ? Mathf.Lerp(sunLowest, sunHighest, up) : Mathf.Lerp(moonLowest, moonHighest, up), way * 180f - 90f, 0f);
        }
    }

    /// <summary>What the light is like at one hour under a clear sky. Colours as one sees them; above 1 they shine.</summary>
    [System.Serializable]
    public struct LightOfHour
    {
        public float hour;

        /// <summary>Sun or moon: colour, strength, and how dark its shadows are.</summary>
        public Color light;
        public float strength;
        public float shadows;

        /// <summary>What comes from the sky itself: from above, from the sides, back from the ground.</summary>
        [ColorUsage(false, true)] public Color ambientSky;
        [ColorUsage(false, true)] public Color ambientEquator;
        [ColorUsage(false, true)] public Color ambientGround;

        /// <summary>The air: overhead, at the horizon, and how low the horizon's colour stays.</summary>
        [ColorUsage(false, true)] public Color zenith;
        [ColorUsage(false, true)] public Color horizon;
        public float horizonLow;
        /// <summary>The light round sun or moon, and how close it keeps to it.</summary>
        [ColorUsage(false, true)] public Color glow;
        public float glowClose;
        /// <summary>Sun or moon itself, and how strongly the stars shine.</summary>
        [ColorUsage(false, true)] public Color disc;
        public float stars;

        [ColorUsage(false, true)] public Color cloudLit;
        [ColorUsage(false, true)] public Color cloudShade;
        /// <summary>Mist, on the map and past its edge, in the light and in the shade.</summary>
        [ColorUsage(false, true)] public Color mistLit;
        [ColorUsage(false, true)] public Color mistShade;
        /// <summary>How much of the map's mist there is at this hour.</summary>
        public float mist;

        public static LightOfHour Mix(in LightOfHour a, in LightOfHour b, float t) => new LightOfHour
        {
            hour = Mathf.Lerp(a.hour, b.hour, t),
            light = Color.LerpUnclamped(a.light, b.light, t),
            strength = Mathf.Lerp(a.strength, b.strength, t),
            shadows = Mathf.Lerp(a.shadows, b.shadows, t),
            ambientSky = Color.LerpUnclamped(a.ambientSky, b.ambientSky, t),
            ambientEquator = Color.LerpUnclamped(a.ambientEquator, b.ambientEquator, t),
            ambientGround = Color.LerpUnclamped(a.ambientGround, b.ambientGround, t),
            zenith = Color.LerpUnclamped(a.zenith, b.zenith, t),
            horizon = Color.LerpUnclamped(a.horizon, b.horizon, t),
            horizonLow = Mathf.Lerp(a.horizonLow, b.horizonLow, t),
            glow = Color.LerpUnclamped(a.glow, b.glow, t),
            glowClose = Mathf.Lerp(a.glowClose, b.glowClose, t),
            disc = Color.LerpUnclamped(a.disc, b.disc, t),
            stars = Mathf.Lerp(a.stars, b.stars, t),
            cloudLit = Color.LerpUnclamped(a.cloudLit, b.cloudLit, t),
            cloudShade = Color.LerpUnclamped(a.cloudShade, b.cloudShade, t),
            mistLit = Color.LerpUnclamped(a.mistLit, b.mistLit, t),
            mistShade = Color.LerpUnclamped(a.mistShade, b.mistShade, t),
            mist = Mathf.Lerp(a.mist, b.mist, t),
        };
    }
}
