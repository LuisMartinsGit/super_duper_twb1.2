// CurseCreaturesConfig.cs
// The curse's three creatures as they are drawn (docs/Design/Art_Direction.md § 6.13): their
// models and motions, what they throw, and how strong the light about them is. The asset is
// CurseCreatures.asset, beside CurseCreatures.cs; CurseCreatureArtPass fills in the art. No
// field initialisers.

using System;
using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>In the order of CurseCreaturesConfig.kinds.</summary>
    public enum CurseCreatureKind : byte { Crystalling, Veilstinger, Godsplinter }

    [CreateAssetMenu(menuName = "Waning Border/Component Config/Curse Creatures", fileName = "CurseCreatures")]
    public sealed class CurseCreaturesConfig : ScriptableObject, IComponentConfig
    {
        [Serializable]
        public struct Kind
        {
            public Mesh mesh;
            public Material material;
            /// <summary>Its parts and motions (CurseCreatureMoves reads them).</summary>
            public TextAsset moves;
            /// <summary>While it only turns it steps as if it went so many metres a second for each radian a second.</summary>
            public float stepsTurning;
            /// <summary>How much comes up with it and breaks out of it, 1 for something as large as a man.</summary>
            public float big;
            /// <summary>Seconds into its end at which it comes apart.</summary>
            public float breaksAt;
            /// <summary>How much of the box round the mesh takes a click (across, up, along). The rest is air between
            /// its limbs, or wings it has folded, and what stands behind should be found there.</summary>
            public Vector3 click;
        }

        /// <summary>In the order of <see cref="CurseCreatureKind"/>.</summary>
        public Kind[] kinds;

        /// <summary>What they throw and what comes up where it lands: the dart, the Godsplinter's ball and the broken
        /// ring round it, a burst of crystals, a splinter.</summary>
        public Mesh dart, orb, ring, burst, chip;
        public Material dartPaint, greatPaint, burstPaint, chipPaint;
        /// <summary>The light in the air, and what of it lies on the ground (TWBCurseLight.shader).</summary>
        public Material light, ground;

        /// <summary>The colours of their light: most of it, the Godsplinter's and the depth of the others', where it is brightest.</summary>
        public Color ice, violet, pale;
        public Color dust;

        /// <summary>How strong the light between linked Crystallings is, and that of the lances that feed a point (0: none).</summary>
        public float threads, beams;
        /// <summary>How much dust they raise (0: none).</summary>
        public float dusty;
        /// <summary>Farther than this (m) from the eye the smallest light about them is left out.</summary>
        public float detailWithin;
        /// <summary>How hard the Godsplinter's blows shake the camera (0: not at all), and how far off one feels them (m).</summary>
        public float shake, shakeWithin;
    }
}
