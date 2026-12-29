using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// The mist on the ground (docs/Design/Sky_And_Weather.md § 5). The asset is
    /// GroundMist.asset, beside GroundMist.cs; no field initialisers. How much of it
    /// a map has is its climate (Weather.asset), its colour the hour's (DayNightCycle.asset).
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Ground Mist", fileName = "GroundMist")]
    public sealed class GroundMistConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>On, until the player says otherwise (Settings > Visuals > Mist).</summary>
        public bool enabled;
        /// <summary>Hidden/TWB/GroundMist. Referenced here so it ships in the build.</summary>
        public Shader shader;

        /// <summary>How thick it is in low ground, per metre, where there is as much of it as a map has.</summary>
        public float thick;
        /// <summary>The most it hides of what stands in it, 0..1, however thick it is.</summary>
        public float mostHidden;
        /// <summary>Metres over the low ground it thins out by a third each, and the same over any other ground.</summary>
        public float thinsOver;
        public float standsOver;
        /// <summary>How torn it is, 0..1, and the metres of its large and its small shapes.</summary>
        public float torn;
        public float largeShapes;
        public float smallShapes;
        /// <summary>Metres a second it drifts in a wind of force 1.</summary>
        public float drifts;

        /// <summary>How strongly the sun and the sky shine in it, and how much more the sun does against the light.</summary>
        public float sunIn;
        public float skyIn;
        public float againstLight;

        /// <summary>Metres from the eye it is asked for, and how many times smaller than the screen its picture is.</summary>
        public float reach;
        public int coarser;
    }
}
