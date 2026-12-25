using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Audio
{
    /// <summary>
    /// Clips and tunables for <see cref="MusicManager"/>'s match score
    /// (docs/Design/Music.md). The asset is MusicManager.asset, beside
    /// MusicManager.cs. No field initialisers: the values live in the asset and
    /// nowhere else. The clips are in GameData/Audio/Music/.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Music Manager",
                     fileName = "MusicManager")]
    public sealed class MusicManagerConfig : ScriptableObject, IComponentConfig
    {
        // ── the four loops: same tempo, started on the same sample ──

        /// <summary>The main theme while the player is at peace.</summary>
        public AudioClip peaceClip;
        /// <summary>The main theme while the player is fighting. Same length as the peace clip.</summary>
        public AudioClip warClip;
        /// <summary>Ambience while the camera looks at a base.</summary>
        public AudioClip baseAmbienceClip;
        /// <summary>The marching loop, played from the leader of an army on screen.</summary>
        public AudioClip marchClip;

        // ── the stingers ──

        public AudioClip battleWonClip;
        public AudioClip battleLostClip;
        /// <summary>A territory taken, a landmark fallen, the age-up.</summary>
        public AudioClip notableEventClip;

        // ── levels, 0-1 (the music volume applies on top) ──

        public float peaceVolume;
        public float warVolume;
        public float baseAmbienceVolume;
        /// <summary>The share of the base ambience that stays while the war theme plays.</summary>
        public float baseAmbienceCombatShare;
        public float marchVolume;
        public float stingerVolume;
        /// <summary>The loops are multiplied by this while a stinger sounds.</summary>
        public float stingerDuck;

        // ── tempo: stingers start on a beat of the main theme ──

        public float bpm;

        // ── fades, seconds ──

        /// <summary>Menu theme to match score and back.</summary>
        public float sceneFadeSeconds;
        /// <summary>Peace theme to war theme and back.</summary>
        public float combatFadeSeconds;
        /// <summary>The base ambience and the marching loop coming and going.</summary>
        public float layerFadeSeconds;
        /// <summary>The loops dipping under a stinger and coming back.</summary>
        public float duckFadeSeconds;

        // ── combat ──

        /// <summary>Weapon hits given or taken by the local player, inside the window below, that start the war theme.</summary>
        public int combatEnterHits;
        public float combatEnterWindowSeconds;
        /// <summary>Seconds with no hit given or taken before the battle is over.</summary>
        public float combatExitQuietSeconds;

        // ── the battle's result ──

        /// <summary>Units killed plus units lost, under which a battle has no result stinger.</summary>
        public int battleMinCasualties;
        /// <summary>Won when kills reach losses times this; lost when losses reach kills times this.</summary>
        public float battleDecisiveRatio;

        // ── a base in view ──

        /// <summary>Buildings within this distance of the point the camera looks at are counted, metres.</summary>
        public float baseRadius;
        /// <summary>Buildings of one side (walls left out) that make a base.</summary>
        public int baseMinBuildings;

        // ── a marching army ──

        /// <summary>Soldiers marching in formation under one order that make an army.</summary>
        public int marchMinSoldiers;
        /// <summary>0 = heard the same everywhere, 1 = fully placed at the leader.</summary>
        public float marchSpatialBlend;
        /// <summary>Full volume within this distance of the listener, metres.</summary>
        public float marchMinDistance;
        /// <summary>Silent beyond this distance of the listener, metres.</summary>
        public float marchMaxDistance;

        // ── pacing ──

        /// <summary>Seconds between two looks at what is on screen.</summary>
        public float observeIntervalSeconds;
        /// <summary>The shortest gap between two notable-event stingers, seconds.</summary>
        public float stingerMinGapSeconds;
        /// <summary>Seconds of match before an event may sound (the opening claims and a
        /// start-age promotion are not events).</summary>
        public float eventGraceSeconds;
    }
}
