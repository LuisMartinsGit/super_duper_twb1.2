// LobbyRoster.cs
// The seats of a lobby, one under the other, for both lobbies: whose colour, who
// it is, which side they are on, and for a computer player how it plays.
//
// Always eight rungs (docs/Design/Lobby_Setup.md): the seats that are taken, the
// next free one as the place to add somebody, and the rest faint. A rung is built
// once and then only told what to show, so nothing blinks when the lobby changes,
// and a list that is open stays open.
//
// It decides nothing. The panel that owns it says what each rung shows and is told
// what the player pressed.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Menus.Panels
{
    public enum Rung : byte
    {
        /// <summary>Not drawn at all.</summary>
        Hidden,
        /// <summary>The map has no such seat.</summary>
        None,
        /// <summary>The map has it, but it is not the next to fill.</summary>
        Empty,
        /// <summary>The next to fill: press it to add a player.</summary>
        Add,
        /// <summary>Part of the match.</summary>
        Taken,
    }

    /// <summary>What a rung shows. Texts are translated already.</summary>
    public struct RungState
    {
        public Rung Rung;
        public bool Chosen;
        public Color Colour;
        public bool ColourUsable;
        public string Name, Note;
        public bool Quiet;                     // nobody sits there yet
        public int Team;
        public bool Computer;                  // shows how it plays
        public int Strategy;
        public bool Seat;                      // shows the difficulty list
        public IReadOnlyList<string> Levels;
        public int Level;
        public bool Cultured;
        public byte Culture;
        public bool CultureUsable;
        public bool Usable;                    // team, strategy and difficulty are the player's to set
        public bool Removable;
    }

    public sealed class LobbyRoster
    {
        public const int Rungs = 8;

        private const float RowH = 60f, Pitch = 66f, PickH = 33f, Gap = 9f;
        private const float RemoveW = 34f, CultureW = 128f, LevelW = 132f, StrategyW = 148f, TeamW = 112f;

        public System.Action<int> Chosen, Removed, ColourPressed;
        public System.Action Added;
        public System.Action<int, int> TeamPicked, StrategyPicked, LevelPicked;
        public System.Action<int, byte> CulturePicked;

        private readonly Row[] _rows = new Row[Rungs];
        private readonly TMP_Text _teamHead, _strategyHead, _levelHead, _cultureHead;
        private readonly float _w;
        private readonly List<byte> _cultures;
        private bool _cultured;

        private sealed class Row
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public SkinTint Band, Edge;
            public Image Colour;
            public Button ColourButton;
            public RectTransform ColourRect;
            public TMP_Text Number, Name, Note, Plus;
            public SkinText NameInk;
            public SkinPicker Team, Strategy, Level, Culture;
            public GameObject Remove;
            public Button Hit;
            public bool In, Chosen, Pressable;
        }

        /// <summary>The rungs in a window, their upper edge at top (with a line of heads above it), x0..x1.</summary>
        public LobbyRoster(RectTransform win, float x0, float x1, float top)
        {
            _w = x1 - x0;
            var root = Kit.Box(win, "Roster", x0, top - Rungs * Pitch, _w, Rungs * Pitch + 26f);
            float y = Rungs * Pitch + 13f;
            Head(root, 14f, y, "Player");
            _teamHead = Head(root, 0f, y, "Team");
            _strategyHead = Head(root, 0f, y, "Strategy");
            _levelHead = Head(root, 0f, y, "Difficulty");
            _cultureHead = Head(root, 0f, y, "Culture");
            _cultures = StartCultureOption.Choices();
            var cultures = new List<string>(_cultures.Count);
            foreach (var c in _cultures) cultures.Add(MenuStage.Sentence(Loc.T(StartCultureOption.Label(c))));
            var teams = LobbyOptions.Shown(LobbyOptions.TeamNames);
            var styles = LobbyOptions.Shown(LobbyOptions.StrategyNames);
            for (int i = 0; i < Rungs; i++) _rows[i] = Make(root, i, (Rungs - 1 - i) * Pitch, teams, styles, cultures);
            Columns(false);
        }

        private static TMP_Text Head(RectTransform root, float x, float y, string text)
            => Kit.Text(root, "Head" + text, x, y, Loc.T(text), 13f, Ink.Dim);

        private Row Make(RectTransform root, int index, float y, IReadOnlyList<string> teams, IReadOnlyList<string> styles,
            IReadOnlyList<string> cultures)
        {
            float mid = RowH * 0.5f;
            var r = new Row { Root = Kit.Box(root, "Seat" + (index + 1), 0f, y + (Pitch - RowH), _w, RowH) };
            r.Group = r.Root.gameObject.AddComponent<CanvasGroup>();
            Kit.Tray(r.Root);
            var hit = Kit.Flat(r.Root, "Hit", Color.white, ray: true);
            Inset(hit.rectTransform, 2f);
            r.Band = hit.gameObject.AddComponent<SkinTint>().Set(Ink.Focus, 0f);
            r.Hit = hit.gameObject.AddComponent<Button>();
            r.Hit.transition = Selectable.Transition.None;
            r.Hit.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            r.Hit.targetGraphic = hit;
            r.Hit.onClick.AddListener(() => { if (r.Pressable) { if (r.Plus.gameObject.activeSelf) Added?.Invoke(); else Chosen?.Invoke(index); } });
            var relay = UITooltip.Relay(hit.gameObject);
            relay.OnEnter = () => { r.In = true; Dress(r); };
            relay.OnExit = () => { r.In = false; Dress(r); };
            var edge = Kit.Flat(r.Root, "Edge", Color.white);
            Kit.Place(edge.rectTransform, 2f, 5f, 2.4f, RowH - 10f);
            r.Edge = edge.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0f);

            // Whose colour. Pressed, it opens the twelve there are.
            var ring = Kit.Middle(r.Root, "Colour", "coin_0", 38f, mid, 1f, ray: true);
            r.ColourRect = ring.rectTransform;
            r.Colour = Kit.Piece(r.ColourRect, "Fill", "disc");
            var cr = r.Colour.rectTransform;
            cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 0.5f);
            cr.sizeDelta = Vector2.one * (34f * Kit.U);
            r.Number = Kit.Text(r.ColourRect, "Number", 0f, 0f, (index + 1).ToString(), 16f, Ink.Free, Face.Bold, Side.Centre).Halo(0.24f);
            var nr = r.Number.rectTransform;
            nr.anchorMin = nr.anchorMax = new Vector2(0.5f, 0.5f);
            nr.anchoredPosition = Vector2.zero;
            r.Number.color = Color.white;
            r.ColourButton = ring.gameObject.AddComponent<Button>();
            r.ColourButton.transition = Selectable.Transition.None;
            r.ColourButton.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            r.ColourButton.targetGraphic = ring;
            r.ColourButton.onClick.AddListener(() => ColourPressed?.Invoke(index));
            var face = ring.GetComponent<SkinImage>();
            var over = UITooltip.Relay(ring.gameObject);
            over.OnEnter = () => { if (r.ColourButton.interactable) face.Show("coin_1"); };
            over.OnExit = () => face.Show("coin_0");
            UITooltip.Bind(ring.gameObject, () => r.ColourButton.interactable ? Loc.T("Change the colour.") : null);

            r.Name = Kit.Text(r.Root, "Name", 72f, mid + 9f, "", 18f, Ink.Text, Face.Bold, Side.Left, 200f).Shrink(0.6f);
            r.Name.richText = false;          // other people's typing: letters only, no markup
            r.NameInk = r.Name.GetComponent<SkinText>();
            r.Note = Kit.Text(r.Root, "Note", 72f, mid - 12f, "", 13f, Ink.Dim, Face.Text, Side.Left, 200f).Shrink(0.7f);
            r.Plus = Kit.Text(r.Root, "Add", 24f, mid, "+   " + Loc.T("Add player"), 17f, Ink.Accent, Face.Bold, Side.Left, 300f);

            r.Team = Pick(r, "Team", TeamW, teams, v => TeamPicked?.Invoke(index, v));
            r.Strategy = Pick(r, "Strategy", StrategyW, styles, v => StrategyPicked?.Invoke(index, v));
            r.Level = Pick(r, "Difficulty", LevelW, null, v => LevelPicked?.Invoke(index, v));
            r.Culture = Pick(r, "Culture", CultureW, cultures, v => CulturePicked?.Invoke(index, _cultures[v]));
            var out_ = Kit.Box(r.Root, "Remove", _w - RemoveW - 4f, 0f, RemoveW, RowH);
            UITooltip.Bind(Kit.Close(out_, RemoveW * 0.5f, mid, 24f, () => Removed?.Invoke(index)), Loc.T("Take this player out."));
            r.Remove = out_.gameObject;
            return r;
        }

        private static SkinPicker Pick(Row r, string name, float w, IReadOnlyList<string> options, System.Action<int> picked)
        {
            var p = Kit.Picker(r.Root, name + "Picker", 0f, (RowH - PickH) * 0.5f, w, PickH);
            if (options != null) p.Options(options);
            p.Picked = picked;
            return p;
        }

        private static void Inset(RectTransform rt, float by)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.one * (by * Kit.U); rt.offsetMax = -rt.offsetMin;
        }

        /// <summary>Where each list stands: from the right, the culture's only while there is one to choose.</summary>
        private void Columns(bool cultured)
        {
            _cultured = cultured;
            float x = _w - RemoveW - 8f;
            float culture = cultured ? x -= CultureW : -1f;
            if (cultured) x -= Gap;
            float level = x -= LevelW;
            float style = x -= Gap + StrategyW;
            float team = x -= Gap + TeamW;
            void To(TMP_Text head, float at) => head.rectTransform.anchoredPosition =
                new Vector2(at + 4f, head.rectTransform.anchoredPosition.y / Kit.U) * Kit.U;
            To(_teamHead, team);
            To(_strategyHead, style);
            To(_levelHead, level);
            To(_cultureHead, Mathf.Max(0f, culture));
            Kit.SetActive(_cultureHead, cultured);
            float y = (RowH - PickH) * 0.5f, name = team - Gap - 72f;
            foreach (var r in _rows)
            {
                Kit.Place((RectTransform)r.Team.transform, team, y, TeamW, PickH);
                Kit.Place((RectTransform)r.Strategy.transform, style, y, StrategyW, PickH);
                Kit.Place((RectTransform)r.Level.transform, level, y, LevelW, PickH);
                if (cultured) Kit.Place((RectTransform)r.Culture.transform, culture, y, CultureW, PickH);
                r.Name.rectTransform.sizeDelta = new Vector2(name * Kit.U, r.Name.rectTransform.sizeDelta.y);
                r.Note.rectTransform.sizeDelta = new Vector2(name * Kit.U, r.Note.rectTransform.sizeDelta.y);
            }
        }

        /// <summary>Whether players choose the culture they start in: it needs a column.</summary>
        public bool Cultured
        {
            set { if (_cultured != value) Columns(value); }
        }

        /// <summary>The colour coin of a seat, for the list of colours to open beside.</summary>
        public RectTransform ColourOf(int index) => _rows[index].ColourRect;

        public void Show(int index, in RungState s)
        {
            var r = _rows[index];
            bool drawn = s.Rung != Rung.Hidden, taken = s.Rung == Rung.Taken;
            if (r.Root.gameObject.activeSelf != drawn) r.Root.gameObject.SetActive(drawn);
            if (!drawn) return;
            r.Group.alpha = taken || s.Rung == Rung.Add ? 1f : Kit.Seen(s.Rung == Rung.Empty ? 0.45f : 0.2f);
            r.Chosen = taken && s.Chosen;
            r.Pressable = s.Rung == Rung.Add || (taken && Chosen != null);
            r.Hit.interactable = r.Pressable;
            Dress(r);

            Kit.SetActive(r.ColourRect, taken);
            Kit.SetActive(r.Name, taken || s.Rung == Rung.Empty);
            Kit.SetActive(r.Note, taken && !string.IsNullOrEmpty(s.Note));
            Kit.SetActive(r.Plus, s.Rung == Rung.Add);
            Kit.SetActive(r.Team, taken);
            Kit.SetActive(r.Strategy, taken && s.Computer);
            Kit.SetActive(r.Level, taken && s.Seat);
            Kit.SetActive(r.Culture, taken && _cultured && s.Cultured);
            if (r.Remove.activeSelf != (taken && s.Removable)) r.Remove.SetActive(taken && s.Removable);

            float mid = RowH * 0.5f;
            bool two = taken && !string.IsNullOrEmpty(s.Note);
            var np = r.Name.rectTransform;
            np.anchoredPosition = new Vector2(taken ? 72f : 24f, two ? mid + 9f : mid) * Kit.U;
            r.Name.text = taken ? s.Name : MenuStage.Sentence(Loc.T("EMPTY"));
            r.NameInk.Colour(taken && !s.Quiet ? Ink.Text : Ink.Dim);
            if (!taken) return;

            r.Note.text = s.Note ?? "";
            r.Colour.color = s.Colour;
            r.ColourButton.interactable = s.ColourUsable;
            r.Team.Show(s.Team);
            r.Team.Usable = s.Usable;
            r.Strategy.Show(s.Strategy);
            r.Strategy.Usable = s.Usable;
            if (s.Seat && s.Levels != null) r.Level.Options(s.Levels).Show(s.Level);
            r.Level.Usable = s.Usable;
            r.Culture.Show(Mathf.Max(0, _cultures.IndexOf(StartCultureOption.Gated(s.Culture))));
            r.Culture.Usable = s.CultureUsable;
        }

        private static void Dress(Row r)
        {
            r.Band.Set(r.Chosen ? Ink.Accent : Ink.Focus, r.Chosen ? 0.13f : r.In && r.Pressable ? 0.07f : 0f);
            r.Edge.Set(Ink.Accent, r.Chosen ? 1f : 0f);
        }
    }
}
