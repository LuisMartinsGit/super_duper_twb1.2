using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// How the engines of the Siege Yard move, and how their light behaves
    /// (<see cref="AetherEngine"/>, docs/Design/Art_Direction.md § 6.10). The
    /// asset is AetherEngine.asset, beside the class. Which part of a model does
    /// what is on its prefab. Presentation only.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Rendering/AetherEngine", fileName = "AetherEngine")]
    public sealed class AetherEngineConfig : ScriptableObject, IComponentConfig
    {
        // ── The light ──
        /// <summary>How much light an engine holds that has nothing to do (1: gathered for a shot).</summary>
        public float rests;
        /// <summary>And with a Ranging Shot in it.</summary>
        public float ranging;
        /// <summary>How fast that changes, a second.</summary>
        public float gathers;
        /// <summary>Seconds it flares when it has shot.</summary>
        public float flashSeconds;
        /// <summary>What floats turns so many times as fast when the light is gathered, and as it shoots.</summary>
        public float turnsGathered, turnsShot;
        /// <summary>The haze about its heart: metres from its middle, how strong at rest and gathered.</summary>
        public float haze, hazeRests, hazeGathered;

        // ── The cannon ──
        /// <summary>Degrees its barrel is raised when it is loaded; the share of the reload after which it
        /// begins to rise; how fast it follows, seconds from bottom to top.</summary>
        public float barrelRises, barrelRisesFrom, riseSeconds;
        /// <summary>A shot: metres the barrel is thrown back, degrees its muzzle jumps, seconds until it is forward again.</summary>
        public float barrelBack, barrelJumps, backSeconds;
        /// <summary>And its carriage: metres, degrees.</summary>
        public float carriageBack, carriageRocks;
        public float cannonFlash;
        /// <summary>How bright its Shrapnel breaks out.</summary>
        public float shrapnelFlash;
        /// <summary>The light that gathers before a Rapid Fire: how wide, metres; how often a second it draws in;
        /// how far apart its rings stand, metres.</summary>
        public float warnSize, warnDraws, warnApart;

        // ── The catapult ──
        /// <summary>Degrees the arm goes over, and in how many seconds.</summary>
        public float armThrows, armSeconds;
        /// <summary>Seconds it rests against the bar; the share of the reload it takes to be drawn back.</summary>
        public float armRests, armDrawnBack;
        public float catapultFlash;

        // ── The ram ──
        /// <summary>Metres the beam is drawn back before a blow, seconds that takes; metres and seconds of the blow; seconds until it hangs still again.</summary>
        public float beamBack, beamBackSeconds, beamOut, beamOutSeconds, beamSettles;
        /// <summary>It floats: metres up and down, times a second.</summary>
        public float beamFloats, beamFloatsAt;
        public float ramFlash;
    }
}
