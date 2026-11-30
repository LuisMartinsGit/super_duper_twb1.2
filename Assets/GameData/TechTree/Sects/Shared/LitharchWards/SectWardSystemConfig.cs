using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Buildings
{
    /// <summary>
    /// The numbers of the Celestar Lookout, the Bounty Ward and the Repair Ward
    /// (SectWards.cs, SectWardSystem.cs; docs/Design/Sects.md § The Litharch's
    /// ward). The asset is SectWardSystem.asset, beside this file. No field
    /// initialisers: the values live in the asset and nowhere else. A ward's
    /// circle and cooldown are its CARD's; its HP, armour and sight are its
    /// building SO's. (The Healing Ward keeps HealingWardSystem.asset.)
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Sects/SectWardSystem",
                     fileName = "SectWardSystem")]
    public sealed class SectWardSystemConfig : ScriptableObject, IComponentConfig
    {
        static SectWardSystemConfig _i;
        public static SectWardSystemConfig I
            => _i != null ? _i : (_i = ComponentConfig.Require<SectWardSystemConfig>());

        /// <summary>Seconds between pulses (the Repair Ward's repair, the Lookout's look).</summary>
        public float pulseSeconds;

        /// <summary>Most wards OF ONE KIND a team may have standing (0 = no cap).</summary>
        public int capPerTeam;
        /// <summary>Least distance (m) between two of the team's wards of one kind.</summary>
        public float minSpacingMetres;

        /// <summary>Repair Ward: HP each pulse gives every damaged allied building in its circle.</summary>
        public int repairPerPulse;

        /// <summary>Bounty Ward: percent of an allied unit's price its owner
        /// gets back when it dies inside the circle.</summary>
        public int bountySharePct;

        /// <summary>Celestar Lookout: percent chance, each pulse, that a
        /// hostile unit in a bordering territory is revealed.</summary>
        public int lookoutRevealChancePct;
    }
}
