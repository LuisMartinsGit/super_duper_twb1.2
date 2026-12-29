// SettingsPanel.cs
// The Settings screen (SettingsMenu.unity). Two pages in one window: General - who
// you are, the picture, the sound, how a match is shown and steered, the language -
// and the keys (KeyBindingsTab).
//
// It shows the saved profile and writes it back on Apply. Two things do not wait
// for Apply: the language, and the keys.

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Rendering;
using TheWaningBorder.Audio;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus.Panels
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        /// <summary>How long the word that settings were applied stays up.</summary>
        const float StatusSeconds = 2.5f;

        MenuStage _stage;
        RectTransform _general;
        KeyBindingsTab _keys;
        SkinButton _generalTab, _keysTab, _apply;
        SkinButton[] _languages;
        TMP_InputField _playerName;
        SkinPicker _quality, _resolution, _healthBars, _dragPriority, _hudScale;
        SkinSwitch _fullscreen, _ink, _mist, _weather;
        SkinSlider _master, _music, _effects;

        Resolution[] _resolutions = Array.Empty<Resolution>();

        #region Boot

        /// <summary>
        /// Apply the saved profile before the player ever opens this screen.
        /// Static and independent of the scene, so it runs at boot whether or
        /// not Settings is ever shown.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplySavedSettingsOnBoot() => LoadAndApplySettings();

        /// <summary>Load persisted settings from PlayerProfile onto the Unity APIs.</summary>
        public static void LoadAndApplySettings()
        {
            // -1 means the player never chose, so the project default stands.
            if (PlayerProfile.GraphicsQuality >= 0)
            {
                int quality = Mathf.Clamp(PlayerProfile.GraphicsQuality,
                                          0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(quality, true);
            }

            int w = PlayerProfile.ResolutionWidth;
            int h = PlayerProfile.ResolutionHeight;
            bool fullscreen = PlayerProfile.Fullscreen >= 0
                ? PlayerProfile.Fullscreen == 1
                : Screen.fullScreen;

            if (w > 0 && h > 0) Screen.SetResolution(w, h, fullscreen);
            else Screen.fullScreen = fullscreen;

            // Gameplay preferences are read straight out of GameSettings by
            // the HUD and the input layer, so they have to be pushed there at
            // BOOT — not when the Settings screen happens to be visited.
            GameSettings.HealthBars = ClampHealthBars(PlayerProfile.HealthBars);
            GameSettings.DragPriority = ClampDragPriority(PlayerProfile.DragPriority);
            GameSettings.InkOutlines = PlayerProfile.InkOutlines < 0
                ? (bool?)null : PlayerProfile.InkOutlines == 1;
            GameSettings.Mist = PlayerProfile.Mist < 0 ? (bool?)null : PlayerProfile.Mist == 1;
            GameSettings.WeatherEffects = PlayerProfile.WeatherEffects < 0 ? (bool?)null : PlayerProfile.WeatherEffects == 1;
            GameSettings.HudScale = PlayerProfile.HudScale;

            AudioListener.volume = Mathf.Clamp01(PlayerProfile.MasterVolume / 100f);

            // MusicManager reads the profile in Awake; this covers the case
            // where it already exists and no-ops before that.
            MusicManager.SetVolume(Mathf.Clamp01(PlayerProfile.MusicVolume / 100f));
            GameSounds.SetVolume(Mathf.Clamp01(PlayerProfile.EffectsVolume / 100f));
        }

        /// <summary>Stored as an int, so a hand-edited or older settings.json
        /// cannot put the enum out of range.</summary>
        static HealthBarMode ClampHealthBars(int v)
            => (HealthBarMode)Mathf.Clamp(v, (int)HealthBarMode.Always, (int)HealthBarMode.None);

        static DragSelectionPriority ClampDragPriority(int v)
            => (DragSelectionPriority)Mathf.Clamp(v, (int)DragSelectionPriority.Economy,
                                                  (int)DragSelectionPriority.Off);

        /// <summary>Option labels, in enum order. Order IS the contract — the
        /// dropdown's index is cast straight back to the enum.</summary>
        static readonly string[] HealthBarLabels =
        {
            "Always", "Own", "Friendly", "Smart", "None",
        };

        static readonly string[] DragPriorityLabels =
        {
            "Economy", "Military", "Off",
        };

        /// <summary>HUD Scale choices; index-matched with their labels.</summary>
        static readonly float[] HudScaleValues = { 0.8f, 0.9f, 1.0f, 1.1f, 1.2f, 1.3f, 1.4f, 1.5f };

        static int HudScaleIndex(float v)
        {
            int best = 0;
            for (int i = 1; i < HudScaleValues.Length; i++)
                if (Mathf.Abs(HudScaleValues[i] - v) < Mathf.Abs(HudScaleValues[best] - v)) best = i;
            return best;
        }

        #endregion

        #region Lifecycle

        void Awake() => Build();

        void OnEnable() => LoadIntoPanel();

        void Build()
        {
            _stage = MenuStage.Raise(gameObject, 0.60f);
            _stage.Title(Loc.T("Settings"));
            _stage.Escape = Leave;
            _stage.Back(Loc.T("Main Menu"), Leave);
            _apply = Kit.Word(_stage.Middle, "ApplyButton", Loc.T("Apply"), MenuStage.Right - 300f, 40f, 300f, 52f, Apply, "main", 21f);

            const float x0 = MenuStage.Left, x1 = MenuStage.Right, tab = 196f;
            var win = _stage.Window("Window", null, x0, MenuStage.Low, x1, MenuStage.High - 44f);
            float w = x1 - x0, h = MenuStage.High - 44f - MenuStage.Low;
            // The two pages hang from the line under the title, over the window's edge.
            _generalTab = Kit.Word(_stage.Middle, "TabGeneral", Loc.T("General"), x0 + 34f, MenuStage.High - 30f, tab, 38f, () => Show(false), "btn", 16f);
            _keysTab = Kit.Word(_stage.Middle, "TabKeys", Loc.T("Keys"), x0 + 34f + tab + 10f, MenuStage.High - 30f, tab, 38f, () => Show(true), "btn", 16f);

            _general = Kit.Fill(win, "General");
            const float pad = 44f, gap = 72f;
            float col = (w - pad * 2f - gap) * 0.5f, right = pad + col + gap, top = h - 48f;

            float y = top;
            Head("You", pad, ref y, col);
            MenuStage.Caption(_general, "Name", "Shown to other players.", pad, y, col - 320f, LabelSize);
            _playerName = Kit.Input(_general, "PlayerName", pad + col - 300f, y - 20f, 300f, 40f, "", 24, 18f);
            y -= 86f;
            Head("Picture", pad, ref y, col);
            _quality = Choice("Quality", "Higher looks better and costs frames.", pad, ref y, col);
            _resolution = Choice("Resolution", "The one that fills your screen.", pad, ref y, col);
            _fullscreen = Toggle("Full screen", "Without a frame, or in a window.", pad, ref y, col);
            _ink = Toggle("Ink outlines", "Pencil lines drawn round the world.", pad, ref y, col);
            float beside = y, half = (col - 28f) * 0.5f;
            _mist = Toggle("Mist", "Over low ground and water.", pad, ref y, half);
            _weather = Toggle("Weather effects", "Rain, snow, and what the wind carries.", pad + half + 28f, ref beside, half);
            y -= 22f;
            Head("Language", pad, ref y, col);
            // Each in its own language on purpose: whoever is stuck in the wrong
            // one must find the way back without reading it.
            _languages = new[]
            {
                Kit.Word(_general, "English", "English", pad, y - 23f, (col - 14f) * 0.5f, 46f, () => SetLanguage(false), "btn", 18f),
                Kit.Word(_general, "Portuguese", "Português", pad + (col + 14f) * 0.5f, y - 23f, (col - 14f) * 0.5f, 46f, () => SetLanguage(true), "btn", 18f),
            };

            y = top;
            Head("Sound", right, ref y, col);
            _master = Volume("Everything", null, right, ref y, col);
            _music = Volume("Music", null, right, ref y, col);
            _effects = Volume("Effects", "Clicks, voices, weapons and the world.", right, ref y, col);
            y -= 22f;
            Head("In a match", right, ref y, col);
            _healthBars = Choice("Health bars", "Whose health you see without pointing at them.", right, ref y, col);
            _dragPriority = Choice("Drag selection", "What a box keeps when it catches soldiers and workers. Ctrl or Alt: everything.", right, ref y, col);
            _hudScale = Choice("Interface size", "How large the interface of a match is. From the next match on.", right, ref y, col);

            _keys = new KeyBindingsTab(Kit.Fill(win, "Keys"), w, h, (text, bad) => _stage.Say(text, bad, 5f));
            Show(false);
        }

        void Leave()
        {
            // Esc lets go of a key that is being chosen, and only then leaves.
            if (_keys.TakesEscape) return;
            SceneManager.LoadScene(TheWaningBorder.Core.SceneNames.Menu);
        }

        /// <summary>Opens it on the keys, for the editor's probe.</summary>
        public void ShowKeys() => Show(true);

        void Show(bool keys)
        {
            if (_general.gameObject.activeSelf == keys) _general.gameObject.SetActive(!keys);
            _keys.Show(keys);
            _generalTab.Chosen = !keys;
            _keysTab.Chosen = keys;
            // Keys are saved as they are chosen: there is nothing to apply.
            Kit.SetActive(_apply, !keys);
        }

        void Update() => _keys.Listen();

        #endregion

        #region Rows

        const float RowStep = 72f, ControlW = 270f, LabelSize = 18f;

        void Head(string text, float x, ref float y, float w)
        {
            MenuStage.Heading(_general, Loc.T(text), x, y, w);
            y -= 62f;
        }

        SkinPicker Choice(string label, string hint, float x, ref float y, float w)
        {
            MenuStage.Caption(_general, label, hint, x, y, w - ControlW - 22f, LabelSize);
            var p = Kit.Picker(_general, label + " Picker", x + w - ControlW, y - 20f, ControlW, 40f, 17f);
            y -= RowStep;
            return p;
        }

        SkinSwitch Toggle(string label, string hint, float x, ref float y, float w)
        {
            var s = Kit.Switch(_general, label + " Switch", null, x, y - 28f, w, 56f, 17f);
            MenuStage.Caption(s.transform, label, hint, 0f, 28f, w - 110f, LabelSize);
            y -= RowStep;
            return s;
        }

        SkinSlider Volume(string label, string hint, float x, ref float y, float w)
        {
            MenuStage.Caption(_general, label, hint, x, y, w - 400f, LabelSize);
            var s = Kit.Slider(_general, label + " Slider", x + w - 376f, y, 306f, 0f, 100f, "{0}%", 17f);
            y -= RowStep;
            return s;
        }

        #endregion

        #region Load / apply

        void LoadIntoPanel()
        {
            _playerName.text = PlayerProfile.PlayerName;

            var names = new string[QualitySettings.names.Length];
            for (int i = 0; i < names.Length; i++) names[i] = Loc.T(QualitySettings.names[i]);
            int level = PlayerProfile.GraphicsQuality >= 0
                ? PlayerProfile.GraphicsQuality : QualitySettings.GetQualityLevel();
            _quality.Options(names).Show(Mathf.Clamp(level, 0, names.Length - 1));

            BuildResolutionList();

            Fill(_healthBars, HealthBarLabels, PlayerProfile.HealthBars);
            Fill(_dragPriority, DragPriorityLabels, PlayerProfile.DragPriority);
            var scales = new string[HudScaleValues.Length];
            for (int i = 0; i < scales.Length; i++) scales[i] = $"{Mathf.RoundToInt(HudScaleValues[i] * 100f)}%";
            _hudScale.Options(scales).Show(HudScaleIndex(PlayerProfile.HudScale));

            _fullscreen.SetOn(PlayerProfile.Fullscreen >= 0
                ? PlayerProfile.Fullscreen == 1 : Screen.fullScreen);
            // Shows what is actually drawn, which before the player has chosen
            // is PencilOutline.asset's own switch.
            _ink.SetOn(PencilOutline.Active);
            _mist.SetOn(GroundMist.Active);
            _weather.SetOn(AirDrift.Active);

            _master.Set(PlayerProfile.MasterVolume);
            _music.Set(PlayerProfile.MusicVolume);
            _effects.Set(PlayerProfile.EffectsVolume);
            MarkLanguage();
        }

        void MarkLanguage()
        {
            bool pt = Loc.Language == Loc.Portuguese;
            _languages[0].Chosen = !pt;
            _languages[1].Chosen = pt;
        }

        /// <summary>
        /// Screen resolutions, de-duplicated on size (refresh rate ignored) and
        /// sorted largest first.
        /// </summary>
        void BuildResolutionList()
        {
            var seen = new HashSet<string>();
            var unique = new List<Resolution>();
            var all = Screen.resolutions;

            // Reverse, so the highest refresh rate wins for each size.
            for (int i = all.Length - 1; i >= 0; i--)
                if (seen.Add($"{all[i].width}x{all[i].height}"))
                    unique.Add(all[i]);

            unique.Sort((a, b) =>
            {
                int cmp = b.width.CompareTo(a.width);
                return cmp != 0 ? cmp : b.height.CompareTo(a.height);
            });

            _resolutions = unique.ToArray();
            var labels = new List<string>(_resolutions.Length);
            foreach (var r in _resolutions) labels.Add($"{r.width} × {r.height}   {Aspect(r)}");
            _resolution.Options(labels);

            int curW = PlayerProfile.ResolutionWidth > 0 ? PlayerProfile.ResolutionWidth : Screen.width;
            int curH = PlayerProfile.ResolutionHeight > 0 ? PlayerProfile.ResolutionHeight : Screen.height;
            _resolution.Show(IndexOf(curW, curH));
        }

        /// <summary>
        /// The marketing name for a mode's shape — "16:9", "32:9" — so a
        /// player on an ultrawide can find the one that fills their monitor
        /// instead of guessing from four-digit numbers.
        ///
        /// Nearest known ratio within a few percent, because the real
        /// fractions are unhelpful: 2560x1080 and 3440x1440 are both sold as
        /// 21:9 but reduce to 64:27 and 43:18. Anything unrecognised falls
        /// back to the reduced fraction, which is at least honest.
        /// </summary>
        static string Aspect(Resolution r)
        {
            if (r.height <= 0) return "?";

            float ratio = (float)r.width / r.height;
            (string name, float value)[] known =
            {
                ("5:4",   1.250f), ("4:3",   1.333f), ("3:2",  1.500f),
                ("16:10", 1.600f), ("16:9",  1.778f), ("21:9", 2.370f),
                ("32:9",  3.556f), ("48:9",  5.333f),
            };

            foreach (var (name, value) in known)
                if (Mathf.Abs(ratio - value) / value < 0.035f) return name;

            int a = r.width, b = r.height;
            while (b != 0) { int t = b; b = a % b; a = t; }
            return a > 0 ? $"{r.width / a}:{r.height / a}" : "?";
        }

        int IndexOf(int width, int height)
        {
            for (int i = 0; i < _resolutions.Length; i++)
                if (_resolutions[i].width == width && _resolutions[i].height == height)
                    return i;
            return 0;
        }

        static void Fill(SkinPicker picker, string[] labels, int current)
        {
            var shown = new string[labels.Length];
            for (int i = 0; i < labels.Length; i++) shown[i] = Loc.T(labels[i]);
            picker.Options(shown).Show(Mathf.Clamp(current, 0, labels.Length - 1));
        }

        void Apply()
        {
            PlayerProfile.HealthBars = _healthBars.Index;
            GameSettings.HealthBars = ClampHealthBars(_healthBars.Index);
            PlayerProfile.DragPriority = _dragPriority.Index;
            GameSettings.DragPriority = ClampDragPriority(_dragPriority.Index);

            float scale = HudScaleValues[Mathf.Clamp(_hudScale.Index, 0, HudScaleValues.Length - 1)];
            PlayerProfile.HudScale = scale;
            GameSettings.HudScale = scale;

            int level = Mathf.Clamp(_quality.Index, 0, QualitySettings.names.Length - 1);
            QualitySettings.SetQualityLevel(level, true);
            PlayerProfile.GraphicsQuality = level;

            bool fullscreen = _fullscreen.IsOn;
            if (_resolution.Index >= 0 && _resolution.Index < _resolutions.Length)
            {
                var res = _resolutions[_resolution.Index];
                Screen.SetResolution(res.width, res.height, fullscreen);
                PlayerProfile.ResolutionWidth = res.width;
                PlayerProfile.ResolutionHeight = res.height;
            }
            else
            {
                // The system named no resolutions: the switch still has to take
                // effect now, not only on the next launch.
                Screen.fullScreen = fullscreen;
            }
            PlayerProfile.Fullscreen = fullscreen ? 1 : 0;

            PlayerProfile.InkOutlines = _ink.IsOn ? 1 : 0;
            GameSettings.InkOutlines = _ink.IsOn;
            PlayerProfile.Mist = _mist.IsOn ? 1 : 0;
            GameSettings.Mist = _mist.IsOn;
            PlayerProfile.WeatherEffects = _weather.IsOn ? 1 : 0;
            GameSettings.WeatherEffects = _weather.IsOn;

            AudioListener.volume = Mathf.Clamp01(_master.Value / 100f);
            PlayerProfile.MasterVolume = _master.Value;
            MusicManager.SetVolume(Mathf.Clamp01(_music.Value / 100f));
            PlayerProfile.MusicVolume = _music.Value;
            GameSounds.SetVolume(Mathf.Clamp01(_effects.Value / 100f));
            PlayerProfile.EffectsVolume = _effects.Value;

            // The name writes through its own setter, so this one call covers
            // everything above it in a single file write.
            PlayerProfile.PlayerName = _playerName.text;

            _stage.Say(Loc.T("Settings applied!"), seconds: StatusSeconds);
        }

        void SetLanguage(bool portuguese)
        {
            string to = portuguese ? Loc.Portuguese : Loc.English;
            if (Loc.Language == to) return;
            Loc.Language = to;
            // The words on the screen are made once, so it is built again - with
            // whatever has been changed and not applied yet still in place.
            var name = _playerName.text;
            var lists = new[] { _quality, _resolution, _healthBars, _dragPriority, _hudScale };
            var chosen = Array.ConvertAll(lists, l => l.Index);
            bool full = _fullscreen.IsOn, ink = _ink.IsOn, mist = _mist.IsOn, weather = _weather.IsOn;
            float master = _master.Value, music = _music.Value, effects = _effects.Value;

            Destroy(_stage.gameObject);
            Build();
            LoadIntoPanel();
            _playerName.text = name;
            lists = new[] { _quality, _resolution, _healthBars, _dragPriority, _hudScale };
            for (int i = 0; i < lists.Length; i++) lists[i].Show(chosen[i]);
            _fullscreen.SetOn(full);
            _ink.SetOn(ink);
            _mist.SetOn(mist);
            _weather.SetOn(weather);
            _master.Set(master);
            _music.Set(music);
            _effects.Set(effects);
        }

        #endregion
    }
}
