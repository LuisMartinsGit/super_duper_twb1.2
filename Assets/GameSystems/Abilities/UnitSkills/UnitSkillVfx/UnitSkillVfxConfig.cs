using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Rendering
{
    /// <summary>
    /// The look of the unit skills' small effects (<see cref="UnitSkillVfx"/>).
    /// The asset is UnitSkillVfx.asset, beside the class. Presentation only.
    ///
    /// They are meant to be QUIET: dozens run at once in a battle, so every
    /// one is a few faint particles. Raise <see cref="opacity"/> or
    /// <see cref="size"/> to make all of them louder at once.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Rendering/UnitSkillVfx", fileName = "UnitSkillVfx")]
    public sealed class UnitSkillVfxConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>Seconds between two looks at the units' skill state.</summary>
        public float interval;
        /// <summary>Every effect's alpha is multiplied by this.</summary>
        public float opacity;
        /// <summary>Every effect's size is multiplied by this.</summary>
        public float size;

        /// <summary>The dust a charging or galloping unit kicks up.</summary>
        public Color dust;
        /// <summary>The ring of a guard coming up: Shield Wall, Pavise, Siege Screens.</summary>
        public Color guard;
        /// <summary>The glint of a skill that makes a shot or a blow better:
        /// Parry, Double Shot, Charged Shot, Ranging Shot, Volleys.</summary>
        public Color glint;
        /// <summary>Reckless Attack's sweep.</summary>
        public Color sweep;
        /// <summary>The patch an Arrow Shower falls on.</summary>
        public Color shower;

        /// <summary>Metres across of a ring round one unit, before <see cref="size"/>.</summary>
        public float ringSize;
        /// <summary>Seconds a ring round a unit lasts.</summary>
        public float ringSeconds;
        /// <summary>Metres across of one dust puff, and how long it lasts.</summary>
        public float puffSize;
        public float puffSeconds;
        /// <summary>Metres across of one glint, and how long it lasts.</summary>
        public float glintSize;
        public float glintSeconds;
    }
}
