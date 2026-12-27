using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Sects
{
    /// <summary>
    /// Every number of the four Feraldis sects' buildings, research and unit
    /// traits (docs/Design/Sects.md § 6). No field initialisers: the values are
    /// in FeraldisSects.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Feraldis/Sects", fileName = "FeraldisSects")]
    public sealed class FeraldisSectsConfig : ScriptableObject, IComponentConfig
    {
        // ── the buildings, while they stand ──────────────────────────────
        /// <summary>Muster Yard: lives a ritual or revival costs, times this, rounded up.</summary>
        public float musterLivesShare;
        /// <summary>Ash Pyre: fire damage its owner's units take, times this.</summary>
        public float pyreFireShare;
        /// <summary>Ash Pyre: metres from its walls its heat reaches.</summary>
        public float pyreHeatReach;
        public float pyreHeatPerSecond;
        /// <summary>Ruinworks: damage of its owner's units to buildings, times this.</summary>
        public float ruinworksBuildingDamage;
        /// <summary>Chain Altar: army damage each of its owner's fallen adds.</summary>
        public float altarDamagePerDeath;
        public float altarMaxDamage;
        /// <summary>Chain Altar: seconds after the last death until all is lost.</summary>
        public float altarMemorySeconds;

        // ── research ─────────────────────────────────────────────────────
        /// <summary>Everburning: how long its owner's fires burn, times this.</summary>
        public float everburningTime;
        public float everburningDamage;
        /// <summary>Debris: metres from the fallen building's walls.</summary>
        public float debrisReach;
        public int debrisUnitDamage;
        /// <summary>Debris: share of the fallen building's full health done to other enemy buildings.</summary>
        public float debrisBuildingShare;
        /// <summary>Blood Debt: metres from the fallen unit in which the wounded are mended.</summary>
        public float bloodDebtRadius;

        // ── unit traits ──────────────────────────────────────────────────
        public float warbreakerRadius;
        public float warbreakerDamagePerAlly;
        public float warbreakerMaxDamage;
        public float ashbladeBurnPerSecond;
        public float ashbladeBurnSeconds;
        /// <summary>Nullblade: damage it does to buildings on top, past their armour.</summary>
        public int nullbladeBuildingDamage;
        public float chaincasterRootSeconds;
        public float chaincasterRootCooldown;
        /// <summary>Chaincaster: share of its damage that passes on.</summary>
        public float chaincasterShare;
        public int chaincasterTargets;
        /// <summary>Chaincaster: metres from its target in which others are chained.</summary>
        public float chaincasterReach;

        // ── powers: what their spec has no room for ──────────────────────
        /// <summary>Final Hour: whoever has less of its health than this when it ends dies.</summary>
        public float finalHourMercy;
        /// <summary>Final Hour: metres its bursts reach.</summary>
        public float finalHourBurstRadius;
        /// <summary>Final Hour III: blood a burst leaves (1 = a full splat).</summary>
        public float finalHourBlood;
    }
}
