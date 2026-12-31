using System;
using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// How shots look in flight (<see cref="ProjectileVisualSystem"/>, docs/Design/
    /// Art_Direction.md § 6.9): the arrow and the crossbow's bolt, the streak
    /// they throw on the ground, and the light on those shot with a skill or by an
    /// engine of the Siege Yard. The asset is ProjectileVisualSystem.asset, beside
    /// the class. Presentation only.
    ///
    /// How thick an arrow is drawn from afar is its material's (_Thin): it is the
    /// shader that knows how far away it is.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Rendering/ProjectileVisualSystem", fileName = "ProjectileVisualSystem")]
    public sealed class ProjectileVisualSystemConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>The light on a shot.</summary>
        [Serializable]
        public struct Shine
        {
            /// <summary>How long its trail stays in the air, seconds, and how wide it is, metres.</summary>
            public float seconds, width;
            /// <summary>The light about it, times the size it was made in (0.2 m across, 1.5 m long).</summary>
            public Vector3 glow;
            public float strength;
        }

        /// <summary>From a bow, and what a man shoots flat, a crossbow's; what they are painted with, and the large bolt of
        /// a ballista (BallistaBoltVisual).</summary>
        public Mesh arrow, bolt;
        public Material arrowPaint, boltPaint, ballistaPaint;
        /// <summary>An arrow that hits like an engine's shot (a tower's) is so many times as large.</summary>
        public float siegeScale;
        /// <summary>The stone from a Worker's sling: metres across, and at least such a share of the picture's height, that it
        /// is seen from afar as an arrow is.</summary>
        public float slingStone, slingSeen;

        /// <summary>The streak on the ground: metres wide at least, and so many times as wide as the arrow is drawn.</summary>
        public float shadowWidth, shadowTimes;
        /// <summary>Metres above the ground at which an arrow throws none any more.</summary>
        public float shadowFades;

        /// <summary>What every trail is drawn with (TWB/Skills/Energy, Trail).</summary>
        public Material trail;
        public Shine doubleShot, shower, charged, volley, ranging, engine;
        /// <summary>The camera sees so many metres from the top of the picture to the bottom where trails and lights are as
        /// wide as said above; from farther away they are wider.</summary>
        public float seenFrom;

        /// <summary>The ball of a Siege Yard's cannon: what it is painted with, and metres across.</summary>
        public Material cannonPaint;
        public float cannonBall;
        /// <summary>The light in it, and in a catapult's stone, metres from its middle.</summary>
        public float stoneLight;
        /// <summary>And so far behind it, for each length of the light about it, the middle of that lies.</summary>
        public float stoneTail;
    }
}
