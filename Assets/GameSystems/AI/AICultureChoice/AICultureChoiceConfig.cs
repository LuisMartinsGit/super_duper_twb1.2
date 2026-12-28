using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.AI
{
    /// <summary>
    /// Tuning numbers for <see cref="AICultureChoice"/>. The asset is AICultureChoice.asset,
    /// beside AICultureChoice.cs.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/AI/AICultureChoice",
                     fileName = "AICultureChoice")]
    public sealed class AICultureChoiceConfig : ScriptableObject, IComponentConfig
    {
        static AICultureChoiceConfig _i;
        /// <summary>The one instance, for the static AI classes that read it.</summary>
        public static AICultureChoiceConfig I
            => _i != null ? _i : (_i = ComponentConfig.Require<AICultureChoiceConfig>());

        /// <summary>Enemy military strength that reads as "they are the
        /// stronger army". Scored toward Alanthor — fortify and survive.</summary>
        public float enemyStrengthPivot;

        public float enemyStrengthWeight;

        /// <summary>Each scouted enemy Hall beyond the first is another
        /// economy to raid. Scored toward Feraldis.</summary>
        public float enemyBaseWeight;

        /// <summary>Scouted enemy ECONOMY (workers, eco buildings) with little
        /// military cover is the classic raid invitation.</summary>
        public float exposedEconomyWeight;

        /// <summary>Being poor pushes toward the culture that STEALS its
        /// income rather than the one that gathers harder.</summary>
        public float povertyWeight;

        public int povertySuppliesFloor;

        /// <summary>Jitter amplitude, so identical situations still vary.</summary>
        public float seedJitter;

        /// <summary>The Runai band (2026-10-13): a final score within ±this of
        /// zero — no strong pull to raiding or to fortifying — picks the
        /// economy culture, Runai. The economy personalities sit inside it.
        /// docs/Design/Age_1_Runai.md §9.</summary>
        public float runaiBand;

        /// <summary>Whether the AI may choose Runai at all.</summary>
        public bool aiPicksRunai;

        /// <summary>Off while the AI cannot play the great-unit Feraldis
        /// (docs/Design/Age_1_Feraldis.md, amendment 2026-12-20).</summary>
        public bool aiPicksFeraldis;
    }
}
