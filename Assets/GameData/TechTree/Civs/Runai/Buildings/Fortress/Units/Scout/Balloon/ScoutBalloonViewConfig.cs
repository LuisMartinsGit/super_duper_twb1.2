using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// How a scouting balloon moves before one's eyes. The asset is ScoutBalloonView.asset
    /// beside <see cref="ScoutBalloonView"/>. How high it floats is a rule and stands on
    /// ScoutBalloonSystem.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Runai/ScoutBalloonView",
                     fileName = "ScoutBalloonView")]
    public sealed class ScoutBalloonViewConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>Seconds a new one takes to fill and go up.</summary>
        public float riseSeconds;
        /// <summary>It sways by so many degrees, once in so many seconds.</summary>
        public float swayDegrees;
        public float swaySeconds;
        /// <summary>One that flies leans forward by so much.</summary>
        public float leanDegrees;
        /// <summary>It looks so many metres ahead for higher ground, and takes about so many seconds to get over it.</summary>
        public float aheadMetres;
        public float climbSeconds;
        /// <summary>Shot down, it is on the ground after so many seconds.</summary>
        public float fallSeconds;
        /// <summary>At its end it floats so many metres up and away.</summary>
        public float driftMetres;
    }
}
