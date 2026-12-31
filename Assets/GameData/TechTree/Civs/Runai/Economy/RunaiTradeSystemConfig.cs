using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Runai
{
    /// <summary>
    /// Every number of the Runai caravans (docs/Design/Age_1_Runai.md §3, §7.2,
    /// §8.1): the fleet, what a trip pays, the soldiers and The Call. The asset is
    /// RunaiTradeSystem.asset beside <see cref="RunaiTradeSystem"/>. No field
    /// initialisers: the values live in the asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Runai/RunaiTradeSystem",
                     fileName = "RunaiTradeSystem")]
    public sealed class RunaiTradeSystemConfig : ScriptableObject, IComponentConfig
    {
        // ── Cadence ─────────────────────────────────────────────────────
        /// <summary>Seconds between two looks at a faction's caravans and soldiers.</summary>
        public float tickSeconds;

        // ── The fleet (§3.2) ────────────────────────────────────────────
        /// <summary>Caravans with none, one, two, three of the Caravans researches.</summary>
        public int[] fleetByLevel;
        /// <summary>Seconds until a lost caravan has a successor.</summary>
        public float respawnSeconds;
        /// <summary>Seconds a caravan stands at each end of its road to be loaded.</summary>
        public float loadSeconds;
        /// <summary>How close to a building's footprint counts as arrived.</summary>
        public float arriveSlack;
        /// <summary>The part of its cargo that whoever destroys a caravan gets.</summary>
        public float lootShare;
        /// <summary>A caravan that looks for its own road counts one less good by this for every other caravan on it.</summary>
        public float sharePenalty;

        // ── What a trip pays (§3.3) ─────────────────────────────────────
        /// <summary>Units a metre of road is worth on a very short trip.</summary>
        public float payPerMetre;
        /// <summary>A road this long pays twice as much a metre as a very short one.</summary>
        public float bonusLength;
        /// <summary>A road pays for no more metres than this.</summary>
        public float roadCap;
        /// <summary>What a load is worth with none, one, two, three of the Bigger Loads researches.</summary>
        public float[] loadMultipliers;
        /// <summary>Swift Wheels I and II: speed, percent of the cart's own.</summary>
        public float swiftWheelsSpeedPct;
        public float swiftWheels2SpeedPct;

        // ── Waystations (§4.3) ──────────────────────────────────────────
        /// <summary>Caravans within this distance of a Waystation are sped up.</summary>
        public float waystationRadius;
        /// <summary>The Waystation speed bonus, percent (Road March: every Runai unit).</summary>
        public float waystationSpeedPct;
        /// <summary>The computer player sets a new Waystation within this distance of a caravan's road.</summary>
        public float routeCorridorWidth;

        // ── The soldiers (§3.4) ─────────────────────────────────────────
        /// <summary>A caravan's squad with none, one, two, three of the Escort researches: x guards, y archers, z riders.</summary>
        public Vector3Int[] escortSquads;
        /// <summary>How far beside its caravan a soldier walks.</summary>
        public float escortOffset;
        /// <summary>They go for enemies that come this near to the caravan.</summary>
        public float guardRadius;
        /// <summary>They follow one who attacked them or the caravan this far from it.</summary>
        public float chaseRadius;
        /// <summary>The caravan waits for its fighting soldiers this long, then it drives on.</summary>
        public float fightWaitSeconds;

        // ── The Caravan Master (§6.6) ───────────────────────────────────
        public float caravanMasterRadius;
        /// <summary>Caravans near him: speed, and the worth of a load they leave with, percent.</summary>
        public float caravanMasterSpeedPct;
        public float caravanMasterCapacityPct;

        // ── Caravan of Swords (§8.2) ────────────────────────────────────
        /// <summary>Damage of an armed caravan's shot.</summary>
        public float caravanOfSwordsDamage;
        /// <summary>Incoming-damage multiplier while armed (0.5 = half).</summary>
        public float caravanOfSwordsDamageTaken;

        // ── Trade research (§7.2) ───────────────────────────────────────
        /// <summary>Wagon Archers: a caravan's shot at who attacks it.</summary>
        public float wagonArcherDamage;
        public float wagonArcherRange;
        public float wagonArcherCooldown;
        /// <summary>Hunker Down: below this HP fraction the caravan stops for hunkerSeconds with +hunkerArmorPct armour.</summary>
        public float hunkerHpFraction;
        public float hunkerSeconds;
        public float hunkerArmorPct;
    }
}
