// PaintedBuildingArtConfig.cs
// What the painted buildings share: their materials, and when they break
// (docs/Design/Art_Direction.md § 6.8). The asset is PaintedBuildingArt.asset,
// beside PaintedBuildingArt.cs. No field initialisers: the values live in the
// asset and nowhere else. Made by Waning Border > Art > Painted Buildings.

using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Painted Building Art", fileName = "PaintedBuildingArt")]
    public sealed class PaintedBuildingArtConfig : ScriptableObject, IComponentConfig
    {
        [Header("Materials (TWBPaintedBuilding.shader, one for each way a building can be)")]
        public Material standing;
        public Material falling, cloth, rising;
        [Header("Fire, smoke, and the ground round the foot")]
        public Material flame;
        public Material smoke, footing;

        [Header("Damage")]
        /// <summary>Below this share of its health a building breaks the first time: fires, a tower down.</summary>
        public float damagedBelow;
        /// <summary>Below this share it is nearly gone.</summary>
        public float criticalBelow;
        /// <summary>So much above a limit it has to be repaired before that breakdown is undone.</summary>
        public float repairedAbove;
        /// <summary>How many times faster it breaks when it has more than one breakdown to catch up with.</summary>
        public float catchUp;

        [Header("Rubble")]
        /// <summary>Seconds the rubble of a building that is no keystone stays, and the seconds it takes to sink. A keystone's stays
        /// until it is rebuilt (KeystoneRubble).</summary>
        public float rubbleStays;
        public float rubbleSinks;

        [Header("Light on the ground")]
        /// <summary>At most so many of a building's lamps shine on the terrain; on itself all of them do.</summary>
        public int lampsOnGround;
        /// <summary>Lamps weaker than this on the ground under them stay off.</summary>
        public float faintest;
    }
}
