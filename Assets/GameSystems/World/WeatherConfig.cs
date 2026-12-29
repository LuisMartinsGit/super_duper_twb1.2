using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.World
{
    /// <summary>
    /// What each kind of sky looks like, how long it lasts, and the climate of every
    /// map (docs/Design/Sky_And_Weather.md § 3, 4). The asset is Weather.asset, beside
    /// Weather.cs. No field initialisers: the asset is the only source.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Weather", fileName = "Weather")]
    public sealed class WeatherConfig : ScriptableObject, IComponentConfig
    {
        // ── The four kinds ──
        public SkyLook clear;
        public SkyLook cloudy;
        public SkyLook overcast;
        public SkyLook rain;

        // ── How they follow each other, in seconds of the match ──
        public float shortest;
        public float longest;
        /// <summary>How long one takes to turn into the next.</summary>
        public float turn;
        /// <summary>The overcast sky that stands at least before and after rain.</summary>
        public float leadIn;
        /// <summary>How far one clear or cloudy sky differs from another, as a share of the sky.</summary>
        public float unlike;
        /// <summary>Until everything is wet, and until it is dry again.</summary>
        public float wetsIn;
        public float driesIn;

        // ── Wind ──
        /// <summary>Degrees it turns to either side, and the seconds that takes there and back.</summary>
        public float windTurns;
        public float windSwing;
        /// <summary>How much it rises and falls by itself, as a share of its force.</summary>
        public float windBreathes;
        /// <summary>Metres a second the clouds go, and the high veils.</summary>
        public float cloudSpeed;
        public float veilSpeed;

        // ── Climates ──
        /// <summary>A map without a row of its own.</summary>
        public Climate anyOther;
        public Climate[] maps;

        public Climate ClimateOf(string scene)
        {
            if (maps != null)
                foreach (var row in maps)
                    if (row != null && row.scene == scene) return row;
            return anyOther;
        }

        public SkyLook LookOf(SkyKind kind) => kind switch
        {
            SkyKind.Clear => clear,
            SkyKind.Cloudy => cloudy,
            SkyKind.Overcast => overcast,
            _ => rain,
        };
    }

    /// <summary>One kind of sky.</summary>
    [System.Serializable]
    public struct SkyLook
    {
        /// <summary>Share of the sky the clouds take, and how soft they end.</summary>
        public float cover;
        public float softness;
        /// <summary>High veils over what is left of it.</summary>
        public float veils;
        /// <summary>0: the sun is out wherever no cloud stands before it; 1: it is shut out everywhere.</summary>
        public float closed;
        /// <summary>How dark the clouds are, 0..1.</summary>
        public float heavy;
        /// <summary>Times the map's own wind, and the map's own mist.</summary>
        public float wind;
        public float mist;

        public static SkyLook Lerp(in SkyLook a, in SkyLook b, float t) => new SkyLook
        {
            cover = Mathf.Lerp(a.cover, b.cover, t),
            softness = Mathf.Lerp(a.softness, b.softness, t),
            veils = Mathf.Lerp(a.veils, b.veils, t),
            closed = Mathf.Lerp(a.closed, b.closed, t),
            heavy = Mathf.Lerp(a.heavy, b.heavy, t),
            wind = Mathf.Lerp(a.wind, b.wind, t),
            mist = Mathf.Lerp(a.mist, b.mist, t),
        };
    }

    /// <summary>What the weather of one map is like.</summary>
    [System.Serializable]
    public sealed class Climate
    {
        /// <summary>Name of the map's scene.</summary>
        public string scene;

        // Chances: only how they compare to each other counts.
        public float clear;
        public float cloudy;
        public float overcast;
        public float rain;
        /// <summary>It snows where it would rain.</summary>
        public bool snows;

        /// <summary>Where the wind blows to, degrees from north (+Z) towards east, and how hard (1: as the plants were made for).</summary>
        public float windTo;
        public float wind;

        /// <summary>How much mist lies here; 0 none.</summary>
        public float mist;
        /// <summary>And how much of it over ground that is not low.</summary>
        public float mistOver;
        public Color mistTint;

        /// <summary>How light its nights are (1: as made). Pale ground throws back so much of the moon that it needs less.</summary>
        public float night;

        /// <summary>The rock the map breaks off in at its edge.</summary>
        public Color cliff;

        /// <summary>What the wind carries here: names of AirDrift.asset, and how much of each (1: as made).</summary>
        public Carried[] air;
    }

    [System.Serializable]
    public struct Carried
    {
        public string what;
        public float amount;
        /// <summary>The land it keeps to on a map that has two of them (PaintedGround): 1 the first, 2 the second; 0 both.</summary>
        public int land;
    }
}
