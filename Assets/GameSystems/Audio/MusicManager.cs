// MusicManager.cs
// The music: the menu theme outside a match and the match score inside one
// (docs/Design/Music.md).
//
// The match score is four loops at one tempo, started on the same sample and
// never restarted, so they stay in step for the whole match: the main theme in
// its peace and war forms, the ambience of a base, and the marching loop.
// Only their volumes move. Short stingers start on a beat of the main theme.
//
// This file is the MIXER: sources, fades, scheduling. What the match is doing
// (in combat, a base in view, an army marching, an event) is read by the other
// half of the class, MusicManager.Director.cs. Clips and tunables are on
// MusicManager.asset, beside this file. The menu theme is Resources/Audio/MenuTheme.

using TheWaningBorder.Core.Settings;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheWaningBorder.Audio
{
    /// <summary>The short pieces played over the score.</summary>
    public enum MusicStinger : byte
    {
        BattleWon = 0,
        BattleLost = 1,
        /// <summary>A territory taken, a landmark fallen, the age-up.</summary>
        NotableEvent = 2,
    }

    public partial class MusicManager : MonoBehaviour
    {
        private static MusicManager _instance;

        /// <summary>Legacy PlayerPrefs key. Kept only because
        /// PlayerProfile migrates from it on the run that creates
        /// settings.json; nothing reads or writes it any more.</summary>
        public const string VolumePrefKey = "music_volume";

        /// <summary>One looping source and the volume it is fading toward.</summary>
        private sealed class Layer
        {
            public AudioSource Source;
            /// <summary>0-1, where the fade is now.</summary>
            public float Gain;
            /// <summary>0-1, where the fade is going.</summary>
            public float Target;

            public void Step(float dt, float fadeSeconds)
            {
                Gain = fadeSeconds <= 0f
                    ? Target
                    : Mathf.MoveTowards(Gain, Target, dt / fadeSeconds);
            }
        }

        private MusicManagerConfig _cfg;
        private AudioClip _menuClip;

        private readonly Layer _menu = new Layer();
        private readonly Layer _peace = new Layer();
        private readonly Layer _war = new Layer();
        private readonly Layer _base = new Layer();
        private readonly Layer _march = new Layer();
        private Transform _marchAnchor;

        private readonly AudioSource[] _stingers = new AudioSource[2];
        private int _nextStinger;
        /// <summary>DSP time the last stinger ends: the loops stay ducked until then.</summary>
        private double _stingerEndsDsp;
        /// <summary>DSP time before which a notable-event stinger is dropped.</summary>
        private double _notableAllowedDsp;
        private float _duck;

        private float _masterVolume;
        private bool _inMatch;
        private bool _scoreRunning;

        // ═══════════════════════════════════════════════════════════════
        // LIFECYCLE
        // ═══════════════════════════════════════════════════════════════

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (_instance != null) return;
            // A headless run has nobody to hear it.
            if (Application.isBatchMode) return;

            var go = new GameObject("MusicManager");
            _instance = go.AddComponent<MusicManager>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            // settings.json beside the exe (PlayerProfile creates it with defaults).
            _masterVolume = Mathf.Clamp01(
                TheWaningBorder.Core.Config.PlayerProfile.MusicVolume / 100f);
            _duck = 1f;

            _cfg = ComponentConfig.Require<MusicManagerConfig>();
            _menuClip = Resources.Load<AudioClip>("Audio/MenuTheme");
            if (_menuClip == null) Debug.LogWarning("[Music] Missing Resources/Audio/MenuTheme audio clip");

            _menu.Source = NewLoop(gameObject, _menuClip);
            if (_cfg != null)
            {
                _peace.Source = NewLoop(gameObject, Clip("peaceClip", _cfg.peaceClip));
                _war.Source = NewLoop(gameObject, Clip("warClip", _cfg.warClip));
                _base.Source = NewLoop(gameObject, Clip("baseAmbienceClip", _cfg.baseAmbienceClip));

                // The marching loop is heard FROM the army: its own object, moved
                // to the formation's leader by the director.
                var anchor = new GameObject("[MarchSource]");
                anchor.transform.SetParent(transform, false);
                _marchAnchor = anchor.transform;
                _march.Source = NewLoop(anchor, Clip("marchClip", _cfg.marchClip));
                _march.Source.spatialBlend = Mathf.Clamp01(_cfg.marchSpatialBlend);
                _march.Source.rolloffMode = AudioRolloffMode.Linear;
                _march.Source.minDistance = _cfg.marchMinDistance;
                _march.Source.maxDistance = Mathf.Max(_cfg.marchMinDistance + 1f, _cfg.marchMaxDistance);
                _march.Source.dopplerLevel = 0f;

                for (int i = 0; i < _stingers.Length; i++)
                {
                    _stingers[i] = gameObject.AddComponent<AudioSource>();
                    _stingers[i].playOnAwake = false;
                    _stingers[i].spatialBlend = 0f;
                    _stingers[i].loop = false;
                }
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
            EnterScene(SceneManager.GetActiveScene().name);
        }

        private static AudioClip Clip(string field, AudioClip clip)
        {
            if (clip == null) Debug.LogError($"[Music] MusicManager.asset has no {field}");
            return clip;
        }

        private static AudioSource NewLoop(GameObject on, AudioClip clip)
        {
            var src = on.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            return src;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_instance == this) _instance = null;
        }

        // ═══════════════════════════════════════════════════════════════
        // SCENES
        // ═══════════════════════════════════════════════════════════════

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Edit mode: these hooks subscribe in Play and stay subscribed after it
            // (no domain reload on exit), so an editor scene load would run this.
            if (!Application.isPlaying) return;
            // A scene loaded on top of another changes the music only when it is a map.
            if (mode != LoadSceneMode.Single
                && !TheWaningBorder.Core.Maps.MapRegistry.IsGameplayScene(scene.name)) return;
            EnterScene(scene.name);
        }

        private void EnterScene(string sceneName)
        {
            _inMatch = _cfg != null
                && TheWaningBorder.Core.Maps.MapRegistry.IsGameplayScene(sceneName);
            if (_inMatch) StartScore();
        }

        /// <summary>Start the four loops on the same sample. Called once per match:
        /// after this only volumes change, which is what keeps them in step.</summary>
        private void StartScore()
        {
            double at = AudioSettings.dspTime + 0.25;
            StartLoop(_peace, at);
            StartLoop(_war, at);
            StartLoop(_base, at);
            StartLoop(_march, at);
            _scoreRunning = true;
            _stingerEndsDsp = 0;
            _notableAllowedDsp = 0;
            ResetDirector();
        }

        private static void StartLoop(Layer layer, double atDsp)
        {
            var src = layer.Source;
            layer.Gain = 0f;
            if (src == null || src.clip == null) return;
            src.Stop();
            src.volume = 0f;
            src.timeSamples = 0;
            src.PlayScheduled(atDsp);
        }

        private void StopScore()
        {
            _scoreRunning = false;
            StopLoop(_peace);
            StopLoop(_war);
            StopLoop(_base);
            StopLoop(_march);
        }

        private static void StopLoop(Layer layer)
        {
            layer.Gain = 0f;
            if (layer.Source != null) layer.Source.Stop();
        }

        // ═══════════════════════════════════════════════════════════════
        // THE MIX
        // ═══════════════════════════════════════════════════════════════

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_inMatch) Direct();

            // The menu theme.
            _menu.Target = _inMatch ? 0f : 1f;
            float sceneFade = _cfg != null ? _cfg.sceneFadeSeconds : 1.5f;
            _menu.Step(dt, sceneFade);
            var menu = _menu.Source;
            if (menu.clip != null)
            {
                if (_menu.Target > 0f && !menu.isPlaying) menu.Play();
                else if (_menu.Target <= 0f && _menu.Gain <= 0f && menu.isPlaying) menu.Stop();
                menu.volume = _menu.Gain * _masterVolume;
            }

            if (_cfg == null || !_scoreRunning) return;

            // The score. Out of a match every target is zero, and the loops stop
            // once they have faded.
            bool war = _inMatch && _inCombat;
            _peace.Target = _inMatch && !war ? 1f : 0f;
            _war.Target = war ? 1f : 0f;
            _base.Target = _inMatch && _baseInView ? (war ? _cfg.baseAmbienceCombatShare : 1f) : 0f;
            _march.Target = _inMatch && _marchOnScreen ? 1f : 0f;

            float themeFade = _inMatch ? _cfg.combatFadeSeconds : sceneFade;
            float layerFade = _inMatch ? _cfg.layerFadeSeconds : sceneFade;
            _peace.Step(dt, themeFade);
            _war.Step(dt, themeFade);
            _base.Step(dt, layerFade);
            _march.Step(dt, layerFade);

            bool stinging = AudioSettings.dspTime < _stingerEndsDsp;
            _duck = _cfg.duckFadeSeconds <= 0f
                ? (stinging ? _cfg.stingerDuck : 1f)
                : Mathf.MoveTowards(_duck, stinging ? _cfg.stingerDuck : 1f, dt / _cfg.duckFadeSeconds);

            float loops = _masterVolume * _duck;
            Apply(_peace, _cfg.peaceVolume * loops);
            Apply(_war, _cfg.warVolume * loops);
            Apply(_base, _cfg.baseAmbienceVolume * loops);
            Apply(_march, _cfg.marchVolume * loops);
            for (int i = 0; i < _stingers.Length; i++)
                _stingers[i].volume = _cfg.stingerVolume * _masterVolume;

            if (!_inMatch && _peace.Gain <= 0f && _war.Gain <= 0f && _base.Gain <= 0f && _march.Gain <= 0f)
                StopScore();
        }

        private static void Apply(Layer layer, float level)
        {
            if (layer.Source != null) layer.Source.volume = layer.Gain * level;
        }

        // ═══════════════════════════════════════════════════════════════
        // STINGERS
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Play a stinger over the score, on the next beat of the main
        /// theme. A battle's result always plays; a notable event is dropped when
        /// another stinger has only just sounded.</summary>
        public static void PlayStinger(MusicStinger kind)
        {
            if (_instance != null) _instance.Sting(kind);
        }

        private void Sting(MusicStinger kind)
        {
            if (_cfg == null || !_inMatch || !_scoreRunning) return;

            AudioClip clip;
            switch (kind)
            {
                case MusicStinger.BattleWon:  clip = _cfg.battleWonClip; break;
                case MusicStinger.BattleLost: clip = _cfg.battleLostClip; break;
                default:                      clip = _cfg.notableEventClip; break;
            }
            if (clip == null)
            {
                Debug.LogError($"[Music] {kind}: MusicManager.asset has no clip");
                return;
            }

            double now = AudioSettings.dspTime;
            if (kind == MusicStinger.NotableEvent && now < _notableAllowedDsp) return;

            double at = now + SecondsToNextBeat();
            var src = _stingers[_nextStinger];
            _nextStinger = (_nextStinger + 1) % _stingers.Length;
            src.Stop();
            src.clip = clip;
            src.volume = _cfg.stingerVolume * _masterVolume;
            src.PlayScheduled(at);

            double ends = at + clip.length;
            if (ends > _stingerEndsDsp) _stingerEndsDsp = ends;
            _notableAllowedDsp = at + _cfg.stingerMinGapSeconds;
            Debug.Log($"[Music] {kind}");
        }

        /// <summary>Seconds until the main theme's next beat, read off its play
        /// position, so it holds through a pause.</summary>
        private double SecondsToNextBeat()
        {
            var src = _peace.Source;
            if (src == null || src.clip == null || !src.isPlaying || _cfg.bpm <= 0f) return 0.05;
            double frequency = src.clip.frequency;
            double samplesPerBeat = frequency * 60.0 / _cfg.bpm;
            double intoBeat = src.timeSamples % samplesPerBeat;
            double wait = (samplesPerBeat - intoBeat) / frequency;
            // Too close to schedule cleanly: take the beat after.
            if (wait < 0.03) wait += samplesPerBeat / frequency;
            return wait;
        }

        // ═══════════════════════════════════════════════════════════════
        // VOLUME
        // ═══════════════════════════════════════════════════════════════

        /// <summary>Set the music volume (0-1). Called from the settings UI.</summary>
        public static void SetVolume(float volume)
        {
            if (_instance == null) return;
            _instance._masterVolume = Mathf.Clamp01(volume);
        }

        /// <summary>The music volume, 0-1.</summary>
        public static float GetVolume()
        {
            return _instance != null ? _instance._masterVolume : 0.5f;
        }
    }
}
