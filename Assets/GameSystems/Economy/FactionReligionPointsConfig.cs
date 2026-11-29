using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Economy
{
    /// <summary>
    /// Every number of the religion economy (docs/Design/Religion.md,
    /// 2026-09-29): what a curse kill pays, how many points make a Religion
    /// Point, what the Tithe sells one for, and what RP buys. The asset is
    /// FactionReligionPoints.asset, beside FactionReligionPoints.cs.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// Read by the lockstep executors, so every peer loads the same asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Faction Religion Points",
                     fileName = "FactionReligionPoints")]
    public sealed class FactionReligionPointsConfig : ScriptableObject, IComponentConfig
    {
        // ── Points per curse kill (§1) ──
        public int ptsCrystalling;
        public int ptsVeilstinger;
        public int ptsGodsplinter;

        /// <summary>Points for killing a unit of a hostile FACTION (§1.3):
        /// fighting pays, fighting the curse pays more - keep it below
        /// ptsCrystalling.</summary>
        public int ptsEnemyUnit;

        /// <summary>Cursed cells (one 2 m build cell each) a faction's
        /// cleansing must clear for one point (§1.2).</summary>
        public int cleanseCellsPerPoint;

        // ── The Temple's slow trickle (§2): one point every N seconds ──
        public int templeSecondsPerPoint;

        // ── A standing Temple boosts curse-kill points by this percent (§2) ──
        public int templeKillBonusPct;

        // ── Points per Religion Point: min(base + step x (n - 1), cap) ──
        public int ptsBase;
        public int ptsStep;
        public int ptsCap;

        // ── Tithe (§1.1): RP for resources, dearer each purchase ──
        public int titheSupplies;
        public int titheIron;
        public int titheVeilstone;
        public float titheStep;

        // ── What RP buys (§2-§4) ──
        public int templeRp;
        public int unlockSecondRp;
        public int unlockWildcardRp;
        public int chapelLevel2Rp;
        public int chapelLevel3Rp;
        public int heroRp;
        /// <summary>Religion points of a sect's share that each step of its
        /// ladder takes, in order (SectProgression, decision 63): first power,
        /// second power, level II, third power, level III.</summary>
        public int[] sectStepRp;
        /// <summary>RP each sect line unit costs, on top of its resources (Religion.md §4).</summary>
        public int sectUnitRp;

        /// <summary>False: no sect line unit or sect hero can be trained or
        /// summoned (the Petriarchy's Army included). Set off on 2026-11-17
        /// while the sect units still carry their pre-decision-71 stats.</summary>
        public bool sectUnitsEnabled;
        /// <summary>RP the AI keeps for chapels and levels before buying sect units.</summary>
        public int aiSectUnitRpReserve;

        // ── Monuments_And_Petriarchy.md §4-§6 ──
        /// <summary>Weapon damage a faction's sect units deal for one RP.</summary>
        public int sectDamagePerRp;
        /// <summary>What one RP buys from the Petriarchy, per resource.</summary>
        public int supportSupplies;
        public int supportIron;
        public int supportVeilstone;
        /// <summary>The Petriarchy's Army: price and size of the three calls.</summary>
        public int armySmallRp;
        public int armyMediumRp;
        public int armyLargeRp;
        public int armySmallUnits;
        public int armyMediumUnits;
        public int armyLargeUnits;
        /// <summary>Metres from the Temple the army forms, and between its rings.</summary>
        public float armyRingRadius;
        public float armyRingStep;
    }
}
