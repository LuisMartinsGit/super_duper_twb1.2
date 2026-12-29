using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// Everything that falls or drifts in the air (docs/Design/Sky_And_Weather.md § 3, 4).
    /// The asset is AirDrift.asset, beside AirDrift.cs; no field initialisers. Which map has
    /// what of it is said by the map's climate (Weather.asset), by name.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Air Drift", fileName = "AirDrift")]
    public sealed class AirDriftConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>On, until the player says otherwise (Settings > Visuals > Weather Effects).</summary>
        public bool enabled;
        /// <summary>TWB/AirDrift and its pictures, 4 x 4 of them. Referenced here so they ship.</summary>
        public Shader shader;
        public Texture2D sprites;

        /// <summary>What falls when it rains, and when it snows: names out of kinds.</summary>
        public string[] inRain;
        public string[] inSnow;
        public AirKind[] kinds;
    }

    public enum AirShape { Puff, Streak, Card, Ring }

    [System.Serializable]
    public sealed class AirKind
    {
        public string name;
        public AirShape shape;
        /// <summary>How many there are when there is as much of it as there can be, in a box of so many metres round what the camera looks at.</summary>
        public int count;
        public Vector3 box;
        /// <summary>Seen from so near to so far away (m); 0 and 0: from everywhere.</summary>
        public float nearest;
        public float farthest;

        // ── How it goes, metres a second ──
        public float falls;
        /// <summary>Along the wind, at force 1.</summary>
        public float carried;
        /// <summary>How unlike each other their speeds are, 0..1.</summary>
        public float unlike;
        /// <summary>How far each strays from its way (m), how often a second, and how many turns a second it makes.</summary>
        public float strays;
        public float strayRate;
        public float turns;
        /// <summary>How much only the gusts lift it, 0..1.</summary>
        public float gusts;
        /// <summary>Keeps to the ground, so high over it (m). Otherwise it fills the box.</summary>
        public bool ground;
        public float from;
        public float to;

        // ── What one is like ──
        public float smallest;
        public float largest;
        /// <summary>Pixels it is never smaller than: the farther, the fainter instead.</summary>
        public float pixels;
        /// <summary>How many times longer than wide; a streak's own length in metres.</summary>
        public float longer;
        /// <summary>Metres over which it fades into what it meets.</summary>
        public float soft;
        public int picture;
        public int pictures;
        public Color one;
        public Color other;
        public float opacity;
        /// <summary>How much it only adds light, how much the light of the hour lights it, how much it flickers; 0..1.</summary>
        public float shines;
        public float lit;
        public float flickers;
        /// <summary>A soft blue shade round it, 0..1: what is white and falls on snow would not be seen.</summary>
        public float rim;

        // ── When ──
        public float byDay;
        public float byNight;
        /// <summary>How much rain washes it out of the air, 0..1.</summary>
        public float washedOut;

        // ── Where ──
        /// <summary>Only over what glows with lava, times this; 0: everywhere.</summary>
        public float overLava;
        /// <summary>How much of it there is over water, 0..1.</summary>
        public float overWater;
    }
}
