using System;
using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Feraldis
{
    /// <summary>One rank of a path: what it fits on the unit and what it costs the building.</summary>
    [Serializable]
    public sealed class RitualRank
    {
        /// <summary>Id in BoundBindings.asset.</summary>
        public string binding;
        public int iron;
        public int veilstone;
        public float seconds;
    }

    [Serializable]
    public sealed class RitualPath
    {
        public string displayName;
        public string description;
        public RitualRank[] ranks;
    }

    /// <summary>One ritual building and the great unit it draws. The unit's
    /// price and stats are its SO's.</summary>
    [Serializable]
    public sealed class RitualDef
    {
        public string building;
        public string unit;
        public int slaves;
        public float seconds;
        /// <summary>Glow a second it makes by itself, always.</summary>
        public float glowRegen;
        /// <summary>Glow a second while fighting, before any path.</summary>
        public float drain;
        public int claimWeight;
        /// <summary>Enemies a shot is loosed at besides its target.</summary>
        public int extraTargets;
        public int trampleDamage;
        /// <summary>Has no paths of its own: wears a relic, or a path owned elsewhere.</summary>
        public bool borrows;
        public string relic;
        public RitualPath[] paths;
    }

    /// <summary>
    /// Every number of the Feraldis rituals, their Glow income, the Blood Pool
    /// and the cursed Veilstone Mine (docs/Design/Age_1_Feraldis.md, amendment
    /// 2026-12-20). No field initialisers: the values are in Rituals.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Feraldis/Rituals", fileName = "Rituals")]
    public sealed class RitualsConfig : ScriptableObject, IComponentConfig
    {
        // ── Glow ─────────────────────────────────────────────────────────
        /// <summary>Health a great unit may spend, in all, on fighting with no
        /// Glow. It comes back at its own ritual building.</summary>
        public float burnHealthCap;

        // ── home ─────────────────────────────────────────────────────────
        /// <summary>Metres from its ritual building at which a unit is refitted and mended.</summary>
        public float homeRadius;
        /// <summary>Burned health restored a second at home.</summary>
        public float homeRestorePerSecond;
        /// <summary>Ordinary wounds mended a second at home.</summary>
        public float homeHealPerSecond;
        /// <summary>Blood (0..1) each sacrificed slave leaves at the building.</summary>
        public float sacrificeBlood;
        /// <summary>Sacrifices that revive a dead great unit, as a share of those that drew it.</summary>
        public float reviveShare;

        // ── trampling and auras ──────────────────────────────────────────
        public float trampleInterval;
        /// <summary>Metres past its own radius.</summary>
        public float trampleReach;
        public float trampleMinSpeed;
        public float tramplePush;
        public float auraInterval;

        // ── Blood Pool ───────────────────────────────────────────────────
        /// <summary>Sacrificed lives' worth of blood one pool holds.</summary>
        public float poolCapacity;
        public float poolDrawRadius;
        /// <summary>Share of the blood in its radius drawn in each second.</summary>
        public float poolDrawShare;
        /// <summary>Lives' worth stored from one draw over fully soaked ground.</summary>
        public float poolLivesPerBlood;
        /// <summary>Glow a second each FULL pool adds to every great unit of its faction.</summary>
        public float poolFullGlow;

        // ── cursed Veilstone Mine ────────────────────────────────────────
        /// <summary>Metres from a cursed outcrop within which a Feraldis Veilstone Mine may stand.</summary>
        public float curseMineRange;
        /// <summary>The curse leaves Feraldis slaves and Veilstone Mines alone.</summary>
        public bool curseSparesSlaves;

        public RitualDef[] rituals;
    }
}
