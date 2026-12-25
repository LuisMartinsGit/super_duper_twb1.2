using System;
using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Audio
{
    /// <summary>
    /// Clips and tunables for <see cref="GameSounds"/> (docs/Design/Sound_Effects.md).
    /// The asset is GameSounds.asset, beside GameSounds.cs. No field initialisers:
    /// the values live in the asset and nowhere else. The clips are in
    /// GameData/Audio/Alanthor/WAV/.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Game Sounds",
                     fileName = "GameSounds")]
    public sealed class GameSoundsConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>One sound of the game: the clips it picks from and how often it may play.</summary>
        [Serializable]
        public struct Cue
        {
            /// <summary>The name of a <see cref="Sfx"/> value.</summary>
            public string id;
            /// <summary>One is picked at random each time, never the same twice running.</summary>
            public AudioClip[] clips;
            /// <summary>0-1 (the levels below and the master volume apply on top).</summary>
            public float volume;
            /// <summary>The shortest gap between two plays of this cue, seconds.</summary>
            public float minGapSeconds;
        }

        public Cue[] cues;

        // ── levels, 0-1 ──

        /// <summary>Interface, selection, order and notification sounds.</summary>
        public float interfaceVolume;
        /// <summary>Sounds placed in the world.</summary>
        public float worldVolume;

        // ── sounds placed in the world ──

        /// <summary>How many world sounds may play at once; further ones are dropped.</summary>
        public int worldVoices;
        /// <summary>0 = heard the same everywhere, 1 = fully placed at its spot.</summary>
        public float worldSpatialBlend;
        /// <summary>Full volume within this distance of the camera, metres.</summary>
        public float worldMinDistance;
        /// <summary>Silent, and not played at all, beyond this distance of the camera, metres.</summary>
        public float worldMaxDistance;
        /// <summary>Each world sound's pitch is varied by up to this share either way.</summary>
        public float pitchJitter;

        // ── what the camera is over ──

        /// <summary>Sites, units and ambience are looked for within this distance of the
        /// point the camera looks at, metres.</summary>
        public float sceneRadius;
        /// <summary>Seconds between two looks at the sites and the moving units there.</summary>
        public float sceneIntervalSeconds;
        /// <summary>A unit that moved less than this between two looks is standing, metres.</summary>
        public float movedDistance;
        /// <summary>Units on foot moving together before their steps are heard.</summary>
        public int footstepsMinUnits;
        /// <summary>Riders moving together that make a cavalry body, not single horses.</summary>
        public int cavalryBodyMinUnits;

        /// <summary>Seconds between two village sounds over a base: least and most.</summary>
        public float villageMinSeconds;
        public float villageMaxSeconds;
        /// <summary>Seconds between two wildlife sounds away from any base: least and most.</summary>
        public float wildMinSeconds;
        public float wildMaxSeconds;

        /// <summary>Seconds of match before a completion may sound (a loaded game and a
        /// start-age promotion finish many things at once).</summary>
        public float eventGraceSeconds;
    }
}
