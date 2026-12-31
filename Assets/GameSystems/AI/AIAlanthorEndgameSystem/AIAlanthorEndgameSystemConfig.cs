using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.AI
{
    /// <summary>
    /// Tuning numbers for <see cref="AIAlanthorEndgameSystem"/>. The asset is AIAlanthorEndgameSystem.asset,
    /// beside AIAlanthorEndgameSystem.cs.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/AI/AIAlanthorEndgameSystem",
                     fileName = "AIAlanthorEndgameSystem")]
    public sealed class AIAlanthorEndgameSystemConfig : ScriptableObject, IComponentConfig
    {
        static AIAlanthorEndgameSystemConfig _i;
        /// <summary>The one instance, for the static AI classes that read it.</summary>
        public static AIAlanthorEndgameSystemConfig I
            => _i != null ? _i : (_i = ComponentConfig.Require<AIAlanthorEndgameSystemConfig>());

        /// <summary>Endgame housing target: 8 Huts. They auto-level to House
        /// L1 under culture (BuildingCultureAutoLevelSystem); the
        /// AIBuildingUpgradeSystem rotation takes them on to L3.</summary>
        public int houseTarget;

        // Worker flee tuning. Workers run home if any enemy
        // unit is within FleeRadius. Throttled per worker so we don't
        // spam MoveCommands every tick once a threat is committed.
        public float fleeRadius;

        /// <summary>Alive-or-queued cap per sect for the chapel unit
        /// (docs/Design/Sect_Units.md) — elite specialists, not a line.</summary>
        public int sectUnitCap;

        /// <summary>
        /// How many of one sect's buildings the AI aims for. The hard cap is 5
        /// (SectBuilding.CapPerFaction); two is what the AI actually wants --
        /// one is a single point of failure for the sect's unit and research,
        /// five is an economy the AI cannot afford alongside its army.
        /// </summary>
        public int sectBuildingTarget;

        // Own towers may never stand closer than this — 1.6× the 15 m
        // influence radius, so their build-space circles TILE new ground
        // instead of stacking (the old ring placement produced 4-in-a-row).
        public float minTowerSpacing;

        // A corridor narrower than this along the enemy approach counts as
        // a chokepoint worth fortifying.
        public float chokeWidthThreshold;

        /// <summary>Nearest resource node (veilstone or iron) within
        /// <see cref="UnprotectedNodeRadius"/> of the hall whose ground this
        /// faction's influence does NOT yet cover — the next tower anchor.</summary>
        public float unprotectedNodeRadius;

        /// <summary>A Gatherer's Hut counts as tower-covered when a friendly
        /// Watch Tower stands within this range.</summary>
        public float hutCoverageRadius;

        /// <summary>Hard cap on doctrine-built wall hubs per faction —
        /// sized for a full max-extent perimeter (4 x 124 m / 12.5 m).</summary>
        public int maxWallHubs;

        /// <summary>Hard cap on stone wall pieces (hubs + 3 m curtain
        /// modules — what Metrics_Buildings counts as Alanthor_Wall) the
        /// doctrine lets stand in ONE walled territory. Past it the doctrine
        /// adds no hub and no curtain there; gate/tower conversions still
        /// run. A backstop: the doctrine already stops once a territory's
        /// ring is closed (docs/Design/Game_AI.md § Walls).</summary>
        public int maxWallPiecesPerTerritory;

        /// <summary>Times one plan slot's hub — or its link to the next slot
        /// — is rebuilt after being LOST. Past it the slot is left dead (or
        /// the link open): a wall on a contested line is not re-bought every
        /// half minute.</summary>
        public int maxWallSlotRebuilds;

        /// <summary>Seconds (simulated) between repeats of one faction's
        /// wall-doctrine hold notes (yielding to the army, piece cap
        /// reached).</summary>
        public float wallLogInterval;

        /// <summary>Hub / instance self-build time — mirrors
        /// WorkerCommandPanel.WallExtendBuildSeconds (30 s, AutoConstructTag,
        /// no worker dispatched).</summary>
        public float wallHubBuildSeconds;

        /// <summary>A plan slot with a friendly hub within this range counts
        /// as filled. Must exceed the largest placement nudge (perp * 5 m) or
        /// a hub that dodged a rock stops counting as its own slot's
        /// occupant: the doctrine then re-places it forever and the
        /// gap-closing pass below never sees the slot as filled. Plan
        /// spacing is 30 m, so 7 m cannot claim a neighbour's slot.</summary>
        public float wallSlotOccupiedRadius;

        // Tick interval — slow strategic loop.
        public float thinkInterval;

        // Train-queue cap per Stable / SiegeYard. Mirrors SimpleAISystem.
        public int maxTrainQueue;

        /// <summary>Sect powers (decision 45): a unit locked on a hostile unit within
        /// this many metres marks a fight site there.</summary>
        public float combatSiteReach;

        /// <summary>Revive is cast where at least this share of the most it can
        /// bring back lies in one circle (Game_AI.md § 6e).</summary>
        public float reviveFullShare;
        /// <summary>How many places are weighed for it, the last to fall first.</summary>
        public int reviveSpots;

        /// <summary>Cell size (m) wall losses are remembered by across plan
        /// redraws, so the rebuild cap survives a redraw (Game_AI.md 2e).</summary>
        public float wallLossCellMeters;
    }
}
