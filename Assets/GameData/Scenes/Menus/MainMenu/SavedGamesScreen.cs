// SavedGamesScreen.cs
// The main menu's Load Game screen: saved games to go on with, and replays to
// watch. docs/Design/Replays_And_Saves.md
//
// It opens over the main menu, on a stage of its own. The cards are read with
// SavedGames.ReadInfo, which parses only the header and the file's last few
// kilobytes, so a long list opens instantly. A file from a different build is
// listed but cannot be played — a replay re-simulates the match, and a different
// simulation would play a different game.

using System.Collections.Generic;

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Replay;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus
{
    public sealed class SavedGamesScreen : MonoBehaviour
    {
        private const float CardH = 122f, Gap = 14f, Pad = 30f, Tab = 196f, Thumb = 102f;

        private static SavedGamesScreen _instance;

        private bool _showReplays;
        private MenuStage _stage;
        private RectTransform _list;
        private ScrollRect _scroll;
        private TMP_Text _empty;
        private SkinButton _tabSaves, _tabReplays;
        private float _cardW, _room;
        private string _armedDelete;
        /// <summary>Preview textures of the cards on screen, freed on every
        /// refresh and on close.</summary>
        private readonly List<Texture2D> _thumbs = new List<Texture2D>();

        public static bool IsOpen => _instance != null;

        /// <summary>Open the screen (on the replays tab when <paramref name="replays"/>).</summary>
        public static void Open(bool replays = false)
        {
            if (_instance == null) _instance = new GameObject("SavedGamesScreen").AddComponent<SavedGamesScreen>();
            _instance._showReplays = replays;
            _instance.Refresh();
        }

        public static void Close()
        {
            if (_instance != null) Destroy(_instance.gameObject);
            _instance = null;
        }

        private void Awake()
        {
            _stage = MenuStage.Raise(gameObject, 0.60f, order: 10);
            _stage.Title(Loc.T("Load Game"));
            _stage.Escape = Close;
            _stage.Back(Loc.T("Main Menu"), Close);
            Kit.Word(_stage.Middle, "Folder", Loc.T("Open Folder"), MenuStage.Right - 230f, 40f, 230f, 52f, OpenFolder, "btn", 18f);

            const float top = MenuStage.High - 44f;
            _tabSaves = Kit.Word(_stage.Middle, "TabSaves", Loc.T("Saved Games"), MenuStage.Left + 34f, MenuStage.High - 30f,
                Tab, 38f, () => Turn(false), "btn", 16f);
            _tabReplays = Kit.Word(_stage.Middle, "TabReplays", Loc.T("Replays"), MenuStage.Left + 44f + Tab, MenuStage.High - 30f,
                Tab, 38f, () => Turn(true), "btn", 16f);
            var win = _stage.Window("Files", null, MenuStage.Left, MenuStage.Low, MenuStage.Right, top);
            float w = MenuStage.Right - MenuStage.Left - Pad * 2f;
            _room = top - MenuStage.Low - Pad * 2f + 8f;
            _cardW = (w - 14f - Gap) * 0.5f;
            _scroll = Kit.Scroll(win, "Scroll", Pad, Pad - 4f, w, _room, out _list);
            _empty = Kit.Text(win, "Empty", Pad + w * 0.5f, Pad + _room * 0.5f, "", 19f, Ink.Dim, Face.Text, Side.Centre, w);
        }

        private void Turn(bool replays)
        {
            if (_showReplays == replays) return;
            _showReplays = replays;
            Refresh();
        }

        // ── Content ────────────────────────────────────────────────────────

        private void Refresh()
        {
            _stage.Say(null);
            _armedDelete = null;
            _tabSaves.Chosen = !_showReplays;
            _tabReplays.Chosen = _showReplays;

            FreeThumbs();
            Kit.Clear(_list);
            List<SavedGameInfo> items = _showReplays ? SavedGames.ListReplays() : SavedGames.ListSaves();
            _empty.text = items.Count > 0 ? ""
                : _showReplays
                    ? Loc.T("No replays yet. Every skirmish you play is recorded here.")
                    : Loc.T("No saved games. Save a match from the pause menu (Esc).");

            // Two beside each other, the newest first.
            int rows = (items.Count + 1) / 2;
            float tall = Mathf.Max(_room, rows * (CardH + Gap) - Gap);
            Kit.Tall(_list, tall);
            for (int i = 0; i < items.Count; i++)
                Card(items[i], i % 2 * (_cardW + Gap), tall - CardH - i / 2 * (CardH + Gap));
            _scroll.verticalNormalizedPosition = 1f;
        }

        private void Card(SavedGameInfo info, float x, float y)
        {
            var rt = Kit.Box(_list, "File", x, y, _cardW, CardH);
            Kit.Card(rt);
            Picture(rt, info);

            float left = Thumb + 26f, right = _cardW - 150f, w = right - left;
            var header = info.Header;
            string map = MapName(header?.Map);
            bool named = info.IsSave && !string.IsNullOrEmpty(info.Label);
            var fine = info.Compatible;
            var name = Kit.Text(rt, "Name", left, CardH - 27f, named ? info.Label : map, 20f, fine ? Ink.Accent : Ink.Dim,
                Face.Bold, Side.Left, w);
            name.richText = false;

            string detail = info.Written.ToString("yyyy-MM-dd HH:mm") + "  ·  " + Clock(info.Seconds);
            if (named) detail = map + "  ·  " + detail;
            if (header != null) detail += "  ·  " + header.TotalPlayers + " " + Loc.T("players");
            if (!info.IsSave && !string.IsNullOrEmpty(info.Outcome)) detail += "  ·  " + info.Outcome;
            Kit.Text(rt, "Detail", left, CardH - 53f, detail, 15f, fine ? Ink.Text : Ink.Dim, Face.Text, Side.Left, w).Shrink();

            if (fine) Players(rt, header, left, 27f, right);
            else
            {
                // Listed, faint, with the reason — never hidden (2026-10-19: an
                // old-format save used to vanish from the list).
                var why = Kit.Paragraph(rt, "Why", left, CardH - 68f, w, 42f, info.IncompatibleReason ?? "", 14f, Ink.Bad);
                why.overflowMode = TextOverflowModes.Ellipsis;
            }

            var play = Kit.Word(rt, "StartFile", Loc.T(info.IsSave ? "Load" : "Watch"), _cardW - 134f, CardH * 0.5f + 5f,
                120f, 42f, () => Play(info), "main", 17f);
            play.Faint = !fine;
            SkinButton del = null;
            del = Kit.Word(rt, "Delete", Loc.T("Delete"), _cardW - 134f, CardH * 0.5f - 45f, 120f, 36f, () =>
            {
                if (_armedDelete != info.Path)
                {
                    _armedDelete = info.Path;
                    del.Label.text = Loc.T("Sure?");
                    del.Kind = "red";
                    return;
                }
                SavedGames.Delete(info.Path);
                Refresh();
            }, "btn", 15f);
        }

        /// <summary>The save's minimap (2026-10-16); an empty frame for a replay
        /// or an older save that carries none.</summary>
        private void Picture(RectTransform card, SavedGameInfo info)
        {
            var frame = Kit.Box(card, "Thumb", 10f, 10f, Thumb, Thumb);
            Kit.Tray(frame);
            if (info.Preview == null || info.Preview.Length == 0)
            {
                Kit.Icon(frame, "None", info.IsSave ? "folder" : "play", Thumb * 0.5f, Thumb * 0.5f, 40f).color = Kit.Seen(new Color(1f, 1f, 1f, 0.5f));
                return;
            }

            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(info.Preview)) { Destroy(tex); return; }
            tex.wrapMode = TextureWrapMode.Clamp;
            _thumbs.Add(tex);

            var raw = new GameObject("Map", typeof(RectTransform), typeof(RawImage));
            raw.transform.SetParent(frame, false);
            var img = raw.GetComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            // Inside the square, in the map's own shape.
            float aspect = (float)tex.width / Mathf.Max(1, tex.height), side = Thumb - 8f;
            Kit.PlaceMiddle((RectTransform)raw.transform, Thumb * 0.5f, Thumb * 0.5f,
                aspect >= 1f ? side : side * aspect, aspect >= 1f ? side / aspect : side);
        }

        /// <summary>Everybody in the match, each with their colour; the local
        /// player's name stands out (2026-10-16).</summary>
        private static void Players(RectTransform card, ReplayHeader header, float x, float y, float right)
        {
            if (header?.Slots == null) return;
            foreach (var slot in header.Slots)
            {
                if (slot.Type != 1 && slot.Type != 2) continue;   // only Human (1) / AI (2) seats play
                if (header.ActiveSlots > 0 && slot.Index >= header.ActiveSlots) continue;

                bool local = slot.Faction == header.LocalFaction && slot.Type == 1;   // 1 = human seat
                string name = !string.IsNullOrEmpty(slot.Name) ? slot.Name : ColorName(slot.Color);
                var t = Kit.Text(card, "Player", x + 20f, y, name, 14.5f, local ? Ink.Accent : Ink.Dim,
                    local ? Face.Bold : Face.Text);
                t.richText = false;
                float w = Mathf.Min(120f, t.preferredWidth / Kit.U + 2f);
                if (x + 20f + w > right)
                {
                    // No room for the name: a last sign that there are more.
                    t.text = "…";
                    return;
                }
                t.overflowMode = TextOverflowModes.Ellipsis;
                t.rectTransform.sizeDelta = new Vector2(w * Kit.U, t.rectTransform.sizeDelta.y);
                var rim = Kit.Middle(card, "Rim", "disc", x + 7f, y);
                Kit.PlaceMiddle(rim.rectTransform, x + 7f, y, 14f, 14f);
                rim.color = Kit.Seen(new Color(0f, 0f, 0f, 0.8f));
                var chip = Kit.Middle(card, "Colour", "disc", x + 7f, y);
                Kit.PlaceMiddle(chip.rectTransform, x + 7f, y, 11.5f, 11.5f);
                chip.color = ColorOf(slot.Color);
                x += 20f + w + 16f;
            }
        }

        private static Color ColorOf(int idx)
            => idx >= 0 && idx < FactionColors.ColorPool.Length ? FactionColors.ColorPool[idx] : Color.gray;

        private static string ColorName(int idx)
            => idx >= 0 && idx < FactionColors.ColorNames.Length ? Loc.T(FactionColors.ColorNames[idx]) : "?";

        private void FreeThumbs()
        {
            foreach (var t in _thumbs) if (t != null) Destroy(t);
            _thumbs.Clear();
        }

        private void OnDestroy() => FreeThumbs();

        private void Play(SavedGameInfo info)
        {
            if (!info.Compatible)
            {
                _stage.Say(info.IncompatibleReason, bad: true);
                return;
            }
            var mode = info.IsSave ? ReplayMode.Resume : ReplayMode.Watch;
            if (!ReplaySession.Prepare(info.Path, mode, out string error))
            {
                _stage.Say(error, bad: true);
                return;
            }
            UnityEngine.Debug.Log($"[SavedGamesScreen] {(info.IsSave ? "Loading save" : "Watching replay")} " +
                $"{System.IO.Path.GetFileName(info.Path)} on {GameSettings.SelectedMapScene}.");
            Close();
            LoadingScreen.Show(GameSettings.SelectedMapScene);
        }

        private void OpenFolder()
        {
            string dir = _showReplays ? SavedGames.ReplaysDirectory : SavedGames.SavesDirectory;
            try { Application.OpenURL("file:///" + dir.Replace('\\', '/')); }
            catch (System.Exception e) { _stage.Say(e.Message, bad: true); }
        }

        private static string MapName(string scene)
        {
            if (string.IsNullOrEmpty(scene)) return "?";
            // GetEntry falls back to the default map for an unknown scene, so
            // only trust it when the scene actually matches.
            var entry = TheWaningBorder.Core.Maps.MapRegistry.GetEntry(scene);
            return entry.SceneName == scene && !string.IsNullOrEmpty(entry.DisplayName)
                ? entry.DisplayName : scene;
        }

        private static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return s >= 3600 ? $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}" : $"{s / 60}:{s % 60:00}";
        }
    }
}
