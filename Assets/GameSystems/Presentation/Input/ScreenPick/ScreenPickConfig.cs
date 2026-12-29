using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Input
{
    /// <summary>
    /// Tunables for the screen-to-entity pick. The asset is ScreenPick.asset,
    /// beside ScreenPick.cs.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Screen Pick",
                     fileName = "ScreenPick")]
    public sealed class ScreenPickConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>How far the pick ray reaches into the world, in metres.</summary>
        public float rayLength;

        /// <summary>Metres along the pick ray by which a resource node yields
        /// to a building behind it — the extractor standing on the node wins
        /// the click (ScreenPick.EntityUnderMouse).</summary>
        public float resourceNodeYield;

        /// <summary>Metres a building's shape counts as bigger than it is, so
        /// a click on its very edge still finds it (PaintedBuildingShape).</summary>
        public float buildingShapeSlack;

        /// <summary>How thick a unit's limbs and trunk count for the pointer, as a
        /// share of the height of its figure from the ankles to the neck
        /// (UnitBodyShape).</summary>
        public float unitBodyThickness;

        /// <summary>Metres the rigid parts of a unit (weapon, shield, engine)
        /// count as bigger than they are.</summary>
        public float unitPartSlack;
    }
}
