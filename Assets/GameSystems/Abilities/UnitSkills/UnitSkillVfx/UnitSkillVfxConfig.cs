using System;
using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// The look of the unit skills (<see cref="UnitSkillVfx"/>, docs/Design/
    /// Art_Direction.md § 6.11). The asset is UnitSkillVfx.asset, beside the
    /// class; its meshes and materials are in Art/. Presentation only.
    ///
    /// All of it is one neon blue. The colour is in the materials; how strong
    /// everything is at once is <see cref="strength"/>.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Rendering/UnitSkillVfx", fileName = "UnitSkillVfx")]
    public sealed class UnitSkillVfxConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>A mesh of light and what it is drawn with.</summary>
        [Serializable]
        public struct Shape
        {
            public Mesh mesh;
            public Material material;
        }

        /// <summary>Something a unit carries as long as a skill of its holds.</summary>
        [Serializable]
        public struct Guard
        {
            /// <summary>Metres from the unit's feet: to its right, up, ahead.</summary>
            public Vector3 at;
            public Vector3 size;
            /// <summary>Seconds it takes to form, to fade, and to fly apart.</summary>
            public float forms, fades, breaks;
            /// <summary>Seconds it is shown when it comes up, also when nobody fights.</summary>
            public float shown;
            /// <summary>How strong it is.</summary>
            public float strength;
        }

        /// <summary>A circle on the ground. The drawing is one of the four of Skill Marks.png.</summary>
        [Serializable]
        public struct Circle
        {
            public int drawing;
            /// <summary>Metres across.</summary>
            public float size;
            public float seconds;
            /// <summary>Degrees a second.</summary>
            public float turns;
            public float strength;
        }

        /// <summary>The burst of an engine's shot, as wide as it hurts. All sizes are for each metre of that.</summary>
        [Serializable]
        public struct Blast
        {
            /// <summary>A shot that hurts nobody but whom it hits still bursts so many metres wide.</summary>
            public float least;
            /// <summary>What breaks up out of the ground, and the ball of light in it; the seconds both last.</summary>
            public float flash, orb, seconds;
            /// <summary>How high the wave stands that runs out as far as it hurts, times one of a skill; seconds until a lower one follows it.</summary>
            public float wave, second;
            /// <summary>The mark on the ground; it fills in so many seconds.</summary>
            public Circle mark;
            public float fills;
            /// <summary>Splinters of light thrown out of it: how many, how fast at most, metres a second, and their size, times the light about an arrow.</summary>
            public int splinters;
            public float thrown;
            public Vector3 splinter;
            /// <summary>So much stronger is one with a Ranging Shot in it.</summary>
            public float ranging;
        }

        /// <summary>Seconds between two looks at the units' skills.</summary>
        public float interval;
        /// <summary>The strength of every effect is multiplied by this.</summary>
        public float strength;
        /// <summary>From so many of a kind on the screen on, each of them is thinner, so that an army is no fog.</summary>
        public int crowd;
        /// <summary>At twice that many, each is so strong.</summary>
        public float crowdStrength;
        /// <summary>Metres to its target within which a unit is taken to fight hand to hand.</summary>
        public float fightReach;
        /// <summary>Seconds a guard stays in sight after a blow or a shot has hit.</summary>
        public float fightSeconds;

        /// <summary>In the order of <see cref="SkillShape"/>.</summary>
        public Shape[] shapes;
        /// <summary>The circles on the ground (TWB/Skills/Ground).</summary>
        public Material ground;
        /// <summary>No more circles than this at once.</summary>
        public int circles;

        public Guard parry, charge, shieldWall, pavise, siegeScreens, prow;

        /// <summary>Reckless Attack: seconds the blade takes to go round.</summary>
        public float sweepSeconds;
        /// <summary>Metres above the ground.</summary>
        public float sweepHeight;

        /// <summary>A wave: seconds it runs, and how high it is as it starts, metres.</summary>
        public float waveSeconds, waveHeight;

        /// <summary>Where a bow is held, metres from the unit's feet: the light of a skill's shot bursts there, and that of
        /// a Charged Shot gathers there. How large it grows.</summary>
        public Vector3 gatherAt;
        public float gatherSize, orbSize, ringSize;

        /// <summary>What breaks out of a bow as a skill's arrow leaves it, metres; a charged shot; an engine.</summary>
        public float bowFlash, lanceFlash, engineFlash;
        public float flashSeconds;
        public Blast blast;
        /// <summary>Splinters where a ram strikes, and where a charge does.</summary>
        public int ramSplinters, chargeSplinters;
        /// <summary>Metres the wave runs that a charge sends out from whom it strikes.</summary>
        public float chargeWave;

        public Circle stakes, volley, volleys, sight, horn;

        /// <summary>Arrow Shower: the circle, as wide as the skill reaches (its size is not used).</summary>
        public Circle shower;
        /// <summary>How many arrows are seen to fall beside those that hit, in all, and how fast they do, metres a second.</summary>
        public int showerArrows;
        public float showerSpeed;
        /// <summary>From how high they come, and how far they lean, both in metres.</summary>
        public float showerHeight, showerLean;
        /// <summary>Seconds an arrow is left standing in the ground.</summary>
        public float showerStands;
    }
}
