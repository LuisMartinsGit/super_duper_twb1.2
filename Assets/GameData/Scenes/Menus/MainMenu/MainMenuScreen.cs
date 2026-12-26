// MainMenuScreen.cs
// The first screen (MainMenu.unity): a banner that hangs from the upper edge of
// the screen, with the game's sign on it and under it the ways into the game.
// The foot of the banner says what the entry under the pointer is for.
//
// The entries keep the object names they always had (Menu_Item_Skirmish ...):
// the headless menu test presses them by name.
// Which of them a shipped build leaves out: ShipGateMenuTrim.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Diagnostics;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus
{
    public sealed class MainMenuScreen : MonoBehaviour
    {
        // The banner (tools/ui_skins/menuart.py): its width, the clear margin of its piece, its pointed foot.
        private const float BannerX = 128f, BannerW = 372f, BannerPad = 24f, BannerFoot = 168f;
        // The sign, and where its middle stands under the upper edge.
        private const float SignW = 464f, SignH = 312f, SignTop = 33f;
        private const float FirstEntry = 379f, Pitch = 48f, QuitGap = 12f, HintGap = 30f, HintH = 62f;
        private const float UnrollSeconds = 0.55f;

        private static bool _unrolled;

        private MenuStage _stage;
        private RectTransform _banner;
        private TMP_Text _hint;
        private readonly List<MenuEntry> _entries = new List<MenuEntry>();
        private float _length, _open;

        private void Awake()
        {
            _stage = MenuStage.Raise(gameObject, 0f);
            Build();
        }

        private void Build()
        {
            // Hung from the upper left corner of the screen, whatever its shape.
            var edge = Kit.Stage(_stage.Whole, "Banner", 0f, 1f);
            float axis = BannerX + BannerW * 0.5f, top = Kit.ScreenH;

            _banner = Kit.Rect(edge, "Cloth");
            var cloth = Kit.Piece(_banner, "Body", "banner");
            var line = Kit.Piece(_banner, "PlayerLine", "banner_pl");
            foreach (var img in new[] { cloth, line })
            {
                // Laid again and again, not drawn out: its edge has teeth.
                img.type = Image.Type.Tiled;
                var rt = img.rectTransform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            line.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0.85f);

            var pattern = Kit.Piece(edge, "Pattern", "pat");
            pattern.color = Kit.Seen(new Color(1f, 1f, 1f, 0.5f));
            Kit.PlaceMiddle(pattern.rectTransform, axis, top - 560f, 350f, 350f);

            var sign = Kit.Piece(edge, "Sign", "title");
            sign.preserveAspect = true;
            Kit.PlaceMiddle(sign.rectTransform, axis, top - SignTop - SignH * 0.5f, SignW, SignH);

            float y = top - FirstEntry;
            void Add(string item, string label, string hint, System.Action go, bool ready = true)
            {
                if (ShipGateMenuTrim.Hides(item)) return;
                var e = MenuEntry.Make(edge, item, Loc.T(label), axis, y, BannerW - 44f, Pitch, go, ready);
                e.Told = on => Tell(on ? hint : null, e);
                _entries.Add(e);
                y -= Pitch;
            }
            Add("Menu_Item_Campaign", "Campaign", "Not ready yet.", null, false);
            Add("Menu_Item_Skirmish", "Skirmish", "A match against the computer, on a map of your choice.",
                () => SceneManager.LoadScene(SceneNames.Skirmish));
            Add("Menu_Item_Tutorial", "Tutorial", "Learn the game, one mission after the other.",
                TutorialMenuItem.OpenTutorialsScreen);
            Add("Menu_Item_Multiplayer", "Multiplayer", "A match with other players on your network.",
                () => SceneManager.LoadScene(SceneNames.Multiplayer));
            Add("Menu_Item_Scenarios", "Scenarios", "Test scenes. The shipped game leaves this out.",
                () => SceneManager.LoadScene(SceneNames.Scenarios));
            Add("Menu_Item_LoadGame", "Load Game", "Go on with a saved match, or watch a replay.",
                () => SavedGamesScreen.Open());
            Add("Menu_Item_Settings", "Settings", "Picture, sound, language and keys.",
                () => SceneManager.LoadScene(SceneNames.Settings));
            y -= QuitGap;
            Kit.Rule(edge, axis - 96f, axis + 96f, y + Pitch * 0.5f + QuitGap * 0.5f);
            Add("Menu_Item_Quit", "Quit", "Leave the game.", Quit);

            // The hint lies in the wide part of the foot.
            float under = y + Pitch * 0.5f - HintGap;
            _hint = Kit.Text(edge, "Hint", axis, under - HintH * 0.5f, "", 15.5f, Ink.Dim, Face.Text, Side.Centre, 268f);
            _hint.textWrappingMode = TextWrappingModes.Normal;
            _hint.overflowMode = TextOverflowModes.Overflow;
            _hint.rectTransform.sizeDelta = new Vector2(268f, HintH) * Kit.U;

            // The cloth ends where its foot, pointed as it is, still clears the hint.
            float low = under - HintH - BannerFoot * 0.62f;
            _length = top - low;
            Kit.Place(_banner, BannerX - BannerPad, low, BannerW + BannerPad * 2f, _length);
            _open = _unrolled ? 1f : 0f;
            _unrolled = true;
            Unroll();

            var version = Kit.Text(Kit.Stage(_stage.Whole, "Corner", 1f, 0f), "Version", Kit.ScreenW - 18f, 17f,
                $"v{Application.version}  {BuildFingerprint.Short}", 13f, Ink.Dim, Face.Text, Side.Right).Halo();
            version.alpha = 0.8f;
        }

        private void Update()
        {
            if (_open < 1f)
            {
                _open = Mathf.Min(1f, _open + Mathf.Min(Time.unscaledDeltaTime, 0.05f) / UnrollSeconds);
                Unroll();
            }
            // The first arrow key takes hold of the menu where the pointer has not.
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject != null || SavedGamesScreen.IsOpen) return;
            if (UnityEngine.Input.GetKeyDown(KeyCode.DownArrow) || UnityEngine.Input.GetKeyDown(KeyCode.UpArrow))
                foreach (var e in _entries)
                    if (e.Ready) { es.SetSelectedGameObject(e.gameObject); break; }
        }

        /// <summary>The first time the game shows its menu the banner drops into place, and its entries come up
        /// one after the other.</summary>
        private void Unroll()
        {
            float t = 1f - Mathf.Pow(1f - _open, 3f);
            float length = Mathf.Lerp(FirstEntry, _length, t);
            Kit.Place(_banner, BannerX - BannerPad, Kit.ScreenH - length, BannerW + BannerPad * 2f, length);
            for (int i = 0; i < _entries.Count; i++)
                _entries[i].Alpha = Mathf.Clamp01((_open - 0.25f - 0.07f * i) / 0.22f);
        }

        private MenuEntry _telling;

        private void Tell(string hint, MenuEntry who)
        {
            if (hint == null)
            {
                if (_telling == who) _hint.text = "";
                return;
            }
            _telling = who;
            _hint.text = Loc.T(hint);
        }

        private static void Quit()
        {
            Debug.Log("[MainMenu] Quit requested.");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    /// <summary>
    /// One entry of the main menu: a word in the title face. Under the pointer, or
    /// chosen with the arrow keys, it is lit, a lozenge stands on either side of it
    /// and a line runs out from each.
    /// </summary>
    internal sealed class MenuEntry : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler
    {
        private const float Size = 25f, Room = 15f;

        private TMP_Text _word;
        private SkinText _ink;
        private CanvasGroup _marks, _group;
        private RectTransform _left, _right;
        private bool _lit;
        private float _glow;

        public System.Action<bool> Told;
        public bool Ready { get; private set; }

        public float Alpha { set => _group.alpha = value; }

        public static MenuEntry Make(RectTransform parent, string name, string text, float axis, float y, float w,
            float h, System.Action go, bool ready)
        {
            var rt = Kit.Box(parent, name, axis - w * 0.5f, y - h * 0.5f, w, h);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var e = rt.gameObject.AddComponent<MenuEntry>();
            e.Ready = ready;
            e._group = rt.gameObject.AddComponent<CanvasGroup>();
            e._word = Kit.Text(rt, "Label", w * 0.5f, h * 0.5f, text, Size, ready ? Ink.Text : Ink.Dim, Face.Title,
                Side.Centre, w - 90f).Shrink(0.6f);
            e._ink = e._word.GetComponent<SkinText>();

            var marks = Kit.Fill(rt, "Marks");
            e._marks = marks.gameObject.AddComponent<CanvasGroup>();
            e._marks.alpha = 0f;
            e._marks.blocksRaycasts = false;
            e._left = Mark(marks, "Left", h, -1f);
            e._right = Mark(marks, "Right", h, 1f);

            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.targetGraphic = hit;
            b.navigation = new UnityEngine.UI.Navigation
            {
                mode = ready ? UnityEngine.UI.Navigation.Mode.Vertical : UnityEngine.UI.Navigation.Mode.None,
            };
            b.interactable = ready;
            if (ready) b.onClick.AddListener(() => go());
            return e;
        }

        /// <summary>A lozenge, and the line that runs from it to the edge of the cloth.</summary>
        private static RectTransform Mark(RectTransform parent, string name, float h, float way)
        {
            var rt = Kit.Rect(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(way < 0f ? 1f : 0f, 0.5f);
            rt.sizeDelta = new Vector2(120f, h) * Kit.U;
            var tip = Kit.Shape(rt, "Lozenge", "lozenge", Ink.Accent, way < 0f ? 115f : 5f, h * 0.5f, 10f, 10f);
            tip.raycastTarget = false;
            var line = Kit.Shape(rt, "Line", "fade", Ink.Accent, way < 0f ? 58f : 62f, h * 0.5f, 104f, 1.3f, 0.75f);
            // The piece is full on its right.
            if (way > 0f) line.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            return rt;
        }

        // The entry under the pointer is the chosen one: the mouse and the arrow keys
        // move the same light.
        public void OnPointerEnter(PointerEventData e)
        {
            var es = EventSystem.current;
            if (es != null) es.SetSelectedGameObject(gameObject, e);
            else Light(true);
        }

        public void OnPointerExit(PointerEventData e)
        {
            var es = EventSystem.current;
            if (es == null) Light(false);
            else if (es.currentSelectedGameObject == gameObject) es.SetSelectedGameObject(null, e);
        }

        public void OnSelect(BaseEventData e) => Light(true);
        public void OnDeselect(BaseEventData e) => Light(false);
        private void OnDisable() => Light(false);

        internal void Light(bool on)
        {
            if (_lit == on) return;
            _lit = on;
            if (Ready) _ink.Colour(on ? Ink.Accent : Ink.Text);
            Told?.Invoke(on);
        }

        private void Update()
        {
            float to = _lit && Ready ? 1f : 0f;
            if (Mathf.Abs(_glow - to) < 0.002f) return;
            _glow = Mathf.Lerp(_glow, to, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 16f));
            if (Mathf.Abs(_glow - to) < 0.004f) _glow = to;
            _marks.alpha = _glow;
            // They stand close to the word, whatever its length, and slide in from outside.
            float off = _word.preferredWidth * 0.5f + (Room + (1f - _glow) * 16f) * Kit.U;
            off = Mathf.Min(off, ((RectTransform)transform).rect.width * 0.5f - 6f * Kit.U);
            _left.anchoredPosition = new Vector2(-off, 0f);
            _right.anchoredPosition = new Vector2(off, 0f);
            _word.rectTransform.localScale = Vector3.one * (1f + 0.045f * _glow);
        }
    }
}
