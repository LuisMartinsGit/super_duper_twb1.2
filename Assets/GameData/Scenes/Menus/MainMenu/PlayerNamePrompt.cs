// PlayerNamePrompt.cs
// One-time "what should we call you?" card, shown on the very first run.

using TheWaningBorder.Bootstrap;
using TheWaningBorder.Core.Config;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Skin;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Menus
{
    /// <summary>
    /// Asks for the player's name once, the first time the game runs on this
    /// machine, and writes it to <see cref="PlayerProfile"/>.
    ///
    /// On its own canvas rather than the menu's: it does not depend on that
    /// screen, and lies over everything whatever is on it.
    ///
    /// Shown until the player has answered (PlayerProfile.NameConfirmed),
    /// which is persisted — so closing the game on the prompt asks again next
    /// launch, and answering it never asks again. Delete settings.json, or set
    /// its NameConfirmed to false, to test it.
    /// </summary>
    public sealed class PlayerNamePrompt : MonoBehaviour
    {
        private const int SortOrder = 5000;   // over the menu, under nothing

        private TMP_InputField _field;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Edit mode: these hooks subscribe in Play and stay subscribed after it
            // (no domain reload on exit), so an editor scene load would edit and
            // dirty the authored scene. Only ever act in Play / a player.
            if (!UnityEngine.Application.isPlaying) return;
            // Only at the menu: asking a player their name over a loading
            // screen or mid-match would be worse than not asking.
            if (scene.name != TheWaningBorder.Core.SceneNames.Menu) return;

            // NOT IsFirstRun. That means "this process created the settings
            // file" and stays true for the whole run, so every return to the
            // main menu re-ran this hook and asked again. NameConfirmed is
            // persisted and flips only when the player answers.
            if (PlayerProfile.NameConfirmed) return;

            Show();
        }

        private static void Show()
        {
            if (FindAnyObjectByType<PlayerNamePrompt>() != null) return;

            var rootGo = new GameObject("PlayerNamePrompt",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster),
                typeof(PlayerNamePrompt));
            DontDestroyOnLoad(rootGo);

            var canvas = rootGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SortOrder;

            MenuStage.Scale(rootGo.GetComponent<CanvasScaler>());

            var prompt = rootGo.GetComponent<PlayerNamePrompt>();
            prompt.Build((RectTransform)rootGo.transform);
        }

        private void Build(RectTransform canvasRt)
        {
            // Darkness that also swallows what is meant for the menu behind it.
            var night = Kit.Fill(canvasRt, "Night").gameObject.AddComponent<Image>();
            night.gameObject.AddComponent<SkinTint>().Set(Ink.Field, 0.80f);

            const float w = 600f, h = 330f;
            var middle = Kit.Rect(canvasRt, "Middle");
            middle.anchorMin = middle.anchorMax = middle.pivot = new Vector2(0.5f, 0.5f);
            middle.sizeDelta = new Vector2(w, h) * Kit.U;
            Kit.Window(middle);
            Kit.Text(middle, "Title", w * 0.5f, h - 58f, MenuStage.Sentence(Loc.T("WHAT SHOULD WE CALL YOU?")), 27f, Ink.Accent,
                Face.Title, Side.Centre, w - 60f).Shrink();
            var why = Kit.Paragraph(middle, "Why", 60f, h - 92f, w - 120f, 52f,
                Loc.T("Other players see this name in multiplayer. " +
                      "You can change it any time in Settings."), 16f, Ink.Dim);
            why.alignment = TextAlignmentOptions.Top;
            _field = Kit.Input(middle, "NameField", 110f, 118f, w - 220f, 46f, PlayerProfile.ChosenName, 24, 20f);
            _field.ActivateInputField();
            Kit.Word(middle, "Confirm", MenuStage.Sentence(Loc.T("CONTINUE")), w * 0.5f - 120f, 40f, 240f, 52f, Confirm, "main", 20f);
        }

        private void Update()
        {
            // Enter confirms. The field is focused on open, so a player who
            // just types and hits return never touches the mouse.
            if (_field != null && _field.isFocused &&
                (UnityEngine.Input.GetKeyDown(KeyCode.Return) ||
                 UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)))
                Confirm();
        }

        private void Confirm()
        {
            // An empty box keeps the suggested name rather than leaving the
            // player nameless, and the answer is recorded either way — one
            // write, so the name and "they have been asked" cannot disagree.
            PlayerProfile.ConfirmName(_field != null ? _field.text : null);

            Debug.Log($"[PlayerNamePrompt] Player name set to '{PlayerProfile.PlayerName}' " +
                      $"and saved to {PlayerProfile.Path}");
            Destroy(gameObject);
        }
    }
}
