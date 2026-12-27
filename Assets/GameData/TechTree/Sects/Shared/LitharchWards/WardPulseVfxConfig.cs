using System;
using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// Tunables for <see cref="WardPulseVfx"/>: how the pulse of a Litharch's ward
    /// looks (docs/Design/Art_Direction.md § 6.8). The asset is WardPulseVfx.asset,
    /// beside WardPulseVfx.cs. No field initialisers: the values live in the asset
    /// and nowhere else. How often a ward pulses, what it does and how wide its
    /// circle is, are the simulation's (CleanseWardSystem, HealingWardSystem and
    /// SectWardSystem.asset, and the cards).
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Sects/WardPulseVfx",
                     fileName = "WardPulseVfx")]
    public sealed class WardPulseVfxConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>One kind of ward.</summary>
        [Serializable]
        public struct Look
        {
            public string ward;
            /// <summary>The light of its crystal, and its colour in daylight: linear red, green, blue. The light shows on dark ground, the
            /// colour on snow and bright sand.</summary>
            public Vector3 light, body;
            /// <summary>How much of that light the small crystals carry that it throws up: a share of it. Clear ones carry the most.</summary>
            public float crystals;
            /// <summary>Metres over the ground: where its crystal begins and ends (light climbs from one to the other), and where that is
            /// from which it throws something up: its lens, its clamp.</summary>
            public float foot, head, source;
        }

        /// <summary>TWB/Wards/Pulse, a decal.</summary>
        public Material wave;
        /// <summary>TWB/Wards/Pulse On Water: the same, where water covers that.</summary>
        public Material water;
        /// <summary>TWB/Wards/Wall: the wall of light where a Cleansing Ward's wave meets the curse.</summary>
        public Material wall;
        /// <summary>TWB/Wards/Shards.</summary>
        public Material shards;

        /// <summary>Cleansing, Healing, Lookout, Bounty, Repair, Drum, Ember, Rust, Grudge: the order is the shaders'.</summary>
        public Look[] looks;

        // ── the wave ──
        /// <summary>Seconds from the pulse until the wave is at the edge of the circle.</summary>
        public float waveSeconds;
        /// <summary>How strong it is, 0..1: of a common pulse, which comes every two seconds as long as the ward stands and must not get in
        /// the way; of the one when a ward has been raised or has paid; and of a Cleanse Pulse.</summary>
        public float commonPulse, greatPulse, cleansePulse;
        /// <summary>How bright the edge of the circle stands between two pulses.</summary>
        public float ring;
        /// <summary>Seconds the circle takes to appear, and to go when the ward falls.</summary>
        public float fadeSeconds;

        // ── the wall of light, where it meets the curse ──
        /// <summary>Metres it stands high between two pulses, and at most when a pulse drives it on.</summary>
        public float wallLow, wallHigh;
        /// <summary>Metres its head leans out over the curse then.</summary>
        public float wallLean;
        /// <summary>How bright it stands between two pulses, as a share.</summary>
        public float wallHolds;
        /// <summary>How hard it pushes, 0..1 (its light, its height, what it does to the crystal): at a common pulse of the Cleansing Ward,
        /// at the one when it has been raised, and at a Cleanse Pulse.</summary>
        public float commonPush, greatPush, cleansePush;
        /// <summary>So many seconds it is on its way, and so many more for every metre of it.</summary>
        public float pushSeconds, pushSecondsPerMetre;
        /// <summary>It sets out so many metres inside the ward's circle of before, for so far the curse may have crept back.</summary>
        public float wallBehind;
        /// <summary>The crystal before it: metres it is shoved on; how much higher it is heaped up (1: twice as high); metres ahead it is
        /// felt.</summary>
        public float shoved, heaped, shoveReach;

        // ── the sculpture ──
        /// <summary>It draws its light together for so many seconds before a pulse is due, and holds it for so many if the pulse is late.</summary>
        public float gatherSeconds, waitSeconds;
        /// <summary>How far it draws together with it: a share of the way it opens.</summary>
        public float squeeze;
        /// <summary>Seconds it takes to open, and to have closed again by two thirds.</summary>
        public float openSeconds, closeSeconds;
        /// <summary>The light that climbs: half as high as it is, metres, and how strong.</summary>
        public float band, climb;
        /// <summary>The light when it goes off: how strong, and seconds until a third of it is left.</summary>
        public float flare, flareSeconds;
        /// <summary>How much brighter its signs and the light at its foot are then.</summary>
        public float glow;

        // ── raising, paying ──
        /// <summary>Seconds a ward takes to grow out of the ground. The raising sounds are made for it: the sect's voice comes in then.</summary>
        public float raiseSeconds;
        /// <summary>One that comes into sight later than so many seconds after it was raised just stands there.</summary>
        public float raiseMissedSeconds;
        /// <summary>A Bounty Ward that pays again within so many seconds shows it once.</summary>
        public float paidGapSeconds;

        /// <summary>Seconds between two looks for wards that came or went without a word (a loaded game, a fall).</summary>
        public float pollSeconds;
    }
}
