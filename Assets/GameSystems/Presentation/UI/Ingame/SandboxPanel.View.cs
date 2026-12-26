// SandboxPanel.View.cs
// What the sandbox shows. On the left the palette: what is placed, painted, cast
// or researched, for whom, and how fast time runs. On the right the result of
// the fight. Both wear the look of the interface and stand between the clock
// and the bottom panel.
//
// The controls are made once; Arrange says which of them a page has and packs
// them from the top, the list takes the room that is left. The lists are written
// anew only when what they show has changed (_shown).

using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Skin;
using Entries = TheWaningBorder.Abilities.Vfx.AbilityShowcase;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class SandboxPanel
    {
        // In screen points.
        private const float Wide = 330f, ResultWide = 372f, FromEdge = 26f, In = 18f;
        /// <summary>Clear of the culture's crest in the upper left corner.</summary>
        private const float UnderCrest = 112f;
        private const float HeadHigh = 92f, FootHigh = 138f;
        private const float ViewInterval = 0.1f;

        private static readonly (PaletteMode Mode, string Name, string Icon)[] Pages =
        {
            (PaletteMode.Units, "Units", "attack"),
            (PaletteMode.Buildings, "Buildings", "fortress_1"),
            (PaletteMode.Terrain, "Terrain", "palette"),
            (PaletteMode.Abilities, "Abilities", "thunder"),
            (PaletteMode.Research, "Research", "scroll_1"),
        };

        private static readonly (float Scale, string Name)[] Speeds =
        {
            (0f, "||"), (0.25f, "\u00bc"), (0.5f, "\u00bd"), (0.75f, "\u00be"), (1f, "1"), (2f, "2"), (4f, "4"),
        };

        private static readonly (PaintLayer Layer, string Name, string Tip)[] Layers =
        {
            (PaintLayer.Blood, "Blood", "Blood catches fire all at once, and dries inside influence."),
            (PaintLayer.Curse, "Curse crust", "The crust grows and recedes by itself; where it is thick nobody passes."),
            (PaintLayer.Influence, "Player influence", "Ground of the side chosen above. It decays when nobody holds it."),
        };

        private Canvas _canvas;
        private RectTransform _win, _who, _count, _radiusRow, _strengthRow, _all, _find, _noteRow;
        private RectTransform _resultWin;
        private float _high;
        private SkinButton[] _pageButtons, _countButtons, _speedButtons;
        private Image[] _sides;
        private Image _sideRing;
        private TMP_Text _pageName, _note, _foot, _clockText;
        private TMP_InputField _findField;
        private SkinSlider _radius, _strength;
        private SkinSwitch _resultSwitch;
        private SkinList _list, _resultList;
        private string _arranged, _shown;
        private float _nextView, _nextResult;

        // ── Making it ───────────────────────────────────────────────────────

        private void BuildView()
        {
            var root = Kit.Overlay(transform, "Sandbox_Canvas", 90, out float high);
            _canvas = root.GetComponent<Canvas>();
            float low = Kit.Points(GameUIManager.ReservedBottomScreenHeight) + 12f;
            _high = Mathf.Max(420f, high - UnderCrest - low);

            _win = Kit.Rect(root, "Palette");
            Hang(_win, 0f, FromEdge, low, Wide, _high);
            Kit.Window(_win);
            Kit.Text(_win, "Title", In, _high - 30f, "Sandbox", 21f, Ink.Accent, Face.Title, Side.Left, 120f);
            _pageName = Kit.Text(_win, "Page", Wide - In, _high - 30f, "", 16f, Ink.Dim, Face.Bold, Side.Right, 150f);

            _pageButtons = new SkinButton[Pages.Length];
            for (int i = 0; i < Pages.Length; i++)
            {
                var page = Pages[i];
                var b = Kit.Press(_win, page.Name, "seg", In + 22f + i * 39.2f, _high - 70f, 0.98f, () => Turn(page.Mode));
                Kit.Icon(b.transform, "Icon", page.Icon, 22.5f, 23.5f, 21f);
                UITooltip.Bind(b.gameObject, page.Name);
                _pageButtons[i] = b;
            }

            // For whom: the colour one places as is the colour one casts as.
            _who = Row("Side", "Side");
            _sides = new Image[8];
            _sideRing = Kit.Shape(_who, "Ring", "coin_2", Ink.Free, 0f, 0f, 28f, 28f);
            for (int i = 0; i < 8; i++)
            {
                var side = (Faction)i;
                var dot = Kit.Middle(_who, side.ToString(), "disc", 88f + i * 28.5f, 17f, ray: true);
                Kit.PlaceMiddle(dot.rectTransform, 88f + i * 28.5f, 17f, 17f, 17f);
                dot.raycastPadding = new Vector4(-10f, -10f, -10f, -10f);
                UITooltip.Relay(dot.gameObject).OnLeftClick = () => _brushFaction = side;
                UITooltip.Bind(dot.gameObject, () => FactionColors.GetColorName(side));
                _sides[i] = dot;
            }

            _count = Row("Count", "Count");
            _countButtons = new SkinButton[BrushCounts.Length];
            for (int i = 0; i < BrushCounts.Length; i++)
            {
                int n = BrushCounts[i];
                _countButtons[i] = Kit.Word(_count, "x" + n, "\u00d7" + n, 76f + i * 59f, 3f, 54f, 28f, () => _brushCount = n, "btn", 14f);
            }

            _radiusRow = Row("Radius", "Radius");
            _radius = Kit.Slider(_radiusRow, "Slider", 78f, 17f, 176f, 2f, 60f, "{0} m", 14f);
            _radius.Set(_brushRadius);
            _radius.Changed += v => _brushRadius = v;
            _strengthRow = Row("Strength", "Strength");
            _strength = Kit.Slider(_strengthRow, "Slider", 78f, 17f, 176f, 5f, 100f, "{0}%", 14f);
            _strength.Set(_brushStrength * 100f);
            _strength.Changed += v => _brushStrength = v / 100f;

            _all = Row("All", null);
            float half = (Wide - In * 2f - 8f) * 0.5f;
            Kit.Word(_all, "On", "All listed on", In, 4f, half, 30f, () => SetResearchForVisible(true), "btn", 14f);
            Kit.Word(_all, "Off", "All listed off", In + half + 8f, 4f, half, 30f, () => SetResearchForVisible(false), "btn", 14f);

            _find = Row("Find", null);
            Kit.Icon(_find, "Glass", "search", In + 10f, 19f, 17f);
            _findField = Kit.Input(_find, "FindField", In + 26f, 4f, Wide - In * 2f - 54f, 30f, "", 40, 14f);
            _findField.onValueChanged.AddListener(Search);
            Kit.Close(_find, Wide - In - 10f, 19f, 19f, () => _findField.text = "");

            _noteRow = Row("Note", null);
            _note = Kit.Paragraph(_noteRow, "Text", In, 50f, Wide - In * 2f, 50f, "", 13.5f, Ink.Dim);
            _note.overflowMode = TextOverflowModes.Ellipsis;

            _list = SkinList.Make(_win, "List", In - 4f, FootHigh, Wide - In * 2f + 8f, _high - FootHigh - HeadHigh);

            // Time, the board and what an asset just changed.
            Kit.Rule(_win, In, Wide - In, FootHigh - 8f);
            Kit.Icon(_win, "Time", "time_1", In + 10f, 109f, 19f);
            _speedButtons = new SkinButton[Speeds.Length];
            for (int i = 0; i < Speeds.Length; i++)
            {
                float scale = Speeds[i].Scale;
                _speedButtons[i] = Kit.Word(_win, "Speed" + Speeds[i].Name, Speeds[i].Name, In + 28f + i * 38.4f, 95f, 35f, 28f,
                    () => Time.timeScale = scale, "btn", 14f);
            }
            Kit.Word(_win, "Respawn", "Respawn all", In, 58f, half, 30f, RespawnAll, "btn", 14f);
            Kit.Word(_win, "Clear", "Clear", In + half + 8f, 58f, half, 30f, ClearBoard, "btn", 14f);
            _resultSwitch = Kit.Switch(_win, "Result", "Show the result", In, 30f, Wide - In * 2f, 24f, 14f);
            _resultSwitch.SetOn(_showResults);
            _resultSwitch.Changed += on => _showResults = on;
            _foot = Kit.Text(_win, "Foot", In, 19f, "", 12.5f, Ink.Dim, Face.Text, Side.Left, Wide - In * 2f).Shrink(0.8f);

            float tall = Mathf.Min(430f, _high);
            _resultWin = Kit.Rect(root, "Result");
            Hang(_resultWin, 1f, FromEdge, low + _high - tall, ResultWide, tall);
            Kit.Window(_resultWin);
            Kit.Text(_resultWin, "Title", In, tall - 30f, "Result", 21f, Ink.Accent, Face.Title, Side.Left, 120f);
            _clockText = Kit.Text(_resultWin, "Clock", ResultWide - In, tall - 30f, "", 15f, Ink.Text, Face.Bold, Side.Right, 210f);
            _resultList = SkinList.Make(_resultWin, "List", In - 4f, 46f, ResultWide - In * 2f + 8f, tall - 46f - 54f);
            Kit.Paragraph(_resultWin, "Meaning", In, 42f, ResultWide - In * 2f, 32f,
                "Dealt is the damage every other side took; whose blow it was is not known.", 12.5f, Ink.Dim);
        }

        /// <summary>Hangs a window from the left (0) or the right (1) edge, low points up.</summary>
        private static void Hang(RectTransform rt, float edge, float off, float low, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(edge, 0f);
            rt.anchoredPosition = new Vector2(edge > 0f ? -off : off, low) * Kit.U;
            rt.sizeDelta = new Vector2(w, h) * Kit.U;
        }

        private RectTransform Row(string name, string label)
        {
            var rt = Kit.Rect(_win, name);
            if (label != null) Kit.Text(rt, "Label", In, 17f, label, 14.5f, Ink.Dim, Face.Text, Side.Left, 60f);
            return rt;
        }

        private void OnEnable()
        {
            if (_canvas != null) _canvas.gameObject.SetActive(true);
        }

        // ── Its pages ───────────────────────────────────────────────────────

        private void Turn(PaletteMode mode)
        {
            if (_mode == mode) return;
            _mode = mode;
            _armedId = null;       // an armed unit must not survive into Buildings mode
            _armedAbility = -1;    // nor an armed ability into a placement page
        }

        private void Search(string text)
        {
            if (_mode == PaletteMode.Abilities) _abilityFilter = text;
            else if (_mode == PaletteMode.Research) _techFilter = text;
            else _filter = text;
            _nextView = 0f;
        }

        private string Searched => (_mode == PaletteMode.Abilities ? _abilityFilter
            : _mode == PaletteMode.Research ? _techFilter : _filter) ?? "";

        /// <summary>Which rows this page has, one under the other; the list takes the rest.</summary>
        private void Arrange()
        {
            string key = _mode + "/" + _layer + "/" + _erase;
            if (key == _arranged) return;
            _arranged = key;

            bool terrain = _mode == PaletteMode.Terrain;
            float y = _high - HeadHigh;
            void Put(RectTransform row, float high, bool on)
            {
                Kit.SetActive(row, on);
                if (!on) return;
                y -= high;
                Kit.Place(row, 0f, y, Wide, high);
            }
            Put(_who, 34f, !terrain || _layer == PaintLayer.Influence);
            Put(_count, 34f, _mode == PaletteMode.Units);
            Put(_radiusRow, 34f, terrain);
            Put(_strengthRow, 34f, terrain && !_erase);
            Put(_all, 38f, _mode == PaletteMode.Research);
            Put(_find, 38f, !terrain);
            Put(_noteRow, 54f, true);
            Kit.Place((RectTransform)_list.transform, In - 4f, FootHigh, Wide - In * 2f + 8f, y - FootHigh - 2f);

            for (int i = 0; i < Pages.Length; i++)
            {
                bool here = Pages[i].Mode == _mode;
                _pageButtons[i].Chosen = here;
                if (here) _pageName.text = Pages[i].Name;
            }
            _findField.SetTextWithoutNotify(Searched);
        }

        private void DrawView()
        {
            if (Time.unscaledTime < _nextView) return;
            _nextView = Time.unscaledTime + ViewInterval;

            RefreshFilter();
            Arrange();

            for (int i = 0; i < _sides.Length; i++)
            {
                _sides[i].color = FactionColors.Get((Faction)i);
                if (i != (int)_brushFaction) continue;
                _sideRing.color = Color.white;
                Kit.PlaceMiddle(_sideRing.rectTransform, 88f + i * 28.5f, 17f, 30f, 30f);
            }
            for (int i = 0; i < _countButtons.Length; i++) _countButtons[i].Chosen = _brushCount == BrushCounts[i];
            for (int i = 0; i < _speedButtons.Length; i++)
                _speedButtons[i].Chosen = Mathf.Approximately(Time.timeScale, Speeds[i].Scale);
            _foot.text = Time.unscaledTime - _lastResyncNoteAt < 2.5f
                ? "Applied: " + _lastResyncNote
                : "Changes to a unit's or building's asset apply at once.";
            _note.text = Note();
            WriteList();

            Kit.SetActive(_resultWin, _showResults);
            if (_showResults && Time.unscaledTime >= _nextResult)
            {
                _nextResult = Time.unscaledTime + 0.25f;
                WriteResult();
            }
        }

        private string Note()
        {
            const string letGo = "Right-click or Esc lets go; with Ctrl it is done once.";
            switch (_mode)
            {
                case PaletteMode.Terrain:
                    if (!string.IsNullOrEmpty(_paintNote)) return _paintNote;
                    foreach (var l in Layers)
                        if (l.Layer == _layer) return "Hold the left button on the map to paint. " + l.Tip;
                    return "";
                case PaletteMode.Abilities:
                    if (Time.unscaledTime - _castNoteAt < 4f && !string.IsNullOrEmpty(_castNote)) return _castNote;
                    bool armed = _armedAbility >= 0 && _armedAbility < Entries.Entries.Count;
                    return armed
                        ? "<b>" + Entries.Entries[_armedAbility].Label + "</b>: click the ground. " + letGo + "\n" + Entries.Entries[_armedAbility].Detail
                        : Entries.Entries.Count + " abilities, every sect power at every level. Pick one, then click the ground.";
                case PaletteMode.Research:
                    if (Time.unscaledTime - _techNoteAt < 4f && !string.IsNullOrEmpty(_techNote)) return _techNote;
                    var research = FactionResearchState.Instance;
                    return (research != null ? research.GetCompletedCount(_brushFaction) : 0) + " of " + _techRows.Count
                        + " researched. On reaches the units already placed; off builds the board anew.";
                default:
                    return _armedId != null
                        ? "<b>" + Label(_armedId, _armedIsBuilding) + "</b>: click the ground. " + letGo
                        : "Pick something, then click the ground.";
            }
        }

        // ── The list ────────────────────────────────────────────────────────

        /// <summary>What the list shows now, as one word: the same again is not written again.</summary>
        private string ListKey()
        {
            string key = _mode + "|" + Searched + "|";
            switch (_mode)
            {
                case PaletteMode.Terrain: return key + _layer + _erase;
                case PaletteMode.Abilities: return key + _armedAbility;
                case PaletteMode.Research:
                    var research = FactionResearchState.Instance;
                    return key + _brushFaction + (research != null ? research.GetCompletedCount(_brushFaction) : 0) + _techNoteAt;
                default:
                    key += _armedId;
                    for (int c = 0; c < CatCount; c++) key += _expanded[c] ? "+" : "-";
                    return key;
            }
        }

        private void WriteList()
        {
            string key = ListKey();
            if (key == _shown) return;
            _shown = key;
            _list.Begin();
            switch (_mode)
            {
                case PaletteMode.Terrain: WriteLayers(); break;
                case PaletteMode.Abilities: WriteAbilities(); break;
                case PaletteMode.Research: WriteResearch(); break;
                default: WriteRoster(); break;
            }
            _list.End();
        }

        private void WriteRoster()
        {
            bool buildings = _mode == PaletteMode.Buildings, any = false;
            for (int c = 0; c < CatCount; c++)
            {
                var items = _filtered[c];
                if (items.Count == 0) continue;   // empty branches never show a heading
                any = true;
                int group = c;
                _list.Head(CategoryNames[c] + "  (" + items.Count + ")", () => _expanded[group] = !_expanded[group], _expanded[c]);
                for (int i = 0; _expanded[c] && i < items.Count; i++)
                {
                    string id = items[i];
                    bool armed = id == _armedId;
                    _list.Line(Label(id, buildings), () =>
                    {
                        _armedId = armed ? null : id;
                        _armedIsBuilding = buildings;
                    }, armed ? SkinList.Mark.Chosen : SkinList.Mark.None);
                }
            }
            if (!any) _list.Line("Nothing is called that.", ink: Ink.Dim);
        }

        private void WriteAbilities()
        {
            string group = null;
            foreach (int hit in _abilityHits)
            {
                int i = hit;
                var e = Entries.Entries[i];
                if (e.Group != group) _list.Head(group = e.Group);
                bool armed = i == _armedAbility;
                _list.Line(e.Label, () => _armedAbility = armed ? -1 : i, armed ? SkinList.Mark.Chosen : SkinList.Mark.None);
            }
            if (_abilityHits.Count == 0) _list.Line("Nothing is called that.", ink: Ink.Dim);
        }

        private void WriteResearch()
        {
            var research = FactionResearchState.Instance;
            string group = null;
            foreach (int hit in _techHits)
            {
                var row = _techRows[hit];
                if (row.Group != group) _list.Head(group = row.Group);
                bool on = research != null && research.HasResearched(_brushFaction, row.Id);
                _list.Line(row.Label, () => SetResearch(row.Id, !on), on ? SkinList.Mark.On : SkinList.Mark.Off);
            }
            if (_techHits.Count == 0) _list.Line("Nothing is called that.", ink: Ink.Dim);
        }

        private void WriteLayers()
        {
            _list.Head("Layer");
            foreach (var l in Layers)
            {
                var layer = l.Layer;
                _list.Line(l.Name, () => _layer = layer, _layer == layer ? SkinList.Mark.Chosen : SkinList.Mark.None);
            }
            _list.Head("Brush");
            _list.Line("Paint", () => _erase = false, _erase ? SkinList.Mark.None : SkinList.Mark.Chosen);
            _list.Line("Erase", () => _erase = true, _erase ? SkinList.Mark.Chosen : SkinList.Mark.None);
        }

        // ── The result ──────────────────────────────────────────────────────

        private void WriteResult()
        {
            _clockText.text = _resolvedAt >= 0f ? $"decided in {_resolvedAt:0.0} s" : _boardRunning ? $"{_boardClock:0.0} s" : "";
            _resultList.Begin();
            if (_tallyOrder.Count == 0) _resultList.Line("Nothing is placed yet.", ink: Ink.Dim);

            // Damage DEALT by a side is the damage every other side took, which is
            // the one cross-attribution a health-delta ledger can make honestly.
            long all = 0;
            foreach (var key in _tallyOrder) all += _tallies[key].DamageTaken;
            for (int side = 0; side < 8; side++)
            {
                var f = (Faction)side;
                int alive = 0, spawned = 0;
                long taken = 0;
                foreach (var key in _tallyOrder)
                {
                    if (FactionOf(key) != f) continue;
                    var t = _tallies[key];
                    alive += t.Alive;
                    spawned += t.Spawned;
                    taken += t.DamageTaken;
                }
                if (spawned == 0) continue;
                _resultList.Head($"{FactionColors.GetColorName(f)}   {alive} of {spawned} alive   dealt {all - taken}   took {taken}",
                    colour: Color.Lerp(FactionColors.Get(f), Color.white, 0.25f));
                foreach (var key in _tallyOrder)
                {
                    if (FactionOf(key) != f) continue;
                    var t = _tallies[key];
                    string id = key.Substring(key.IndexOf('|') + 1);
                    string name = Label(id, t.IsBuilding);
                    int more = name.IndexOf("  (", System.StringComparison.Ordinal);   // the asset's own name after the shown one
                    _resultList.Line($"{t.Alive} / {t.Spawned}   {(more > 0 ? name.Substring(0, more) : name)}",
                        right: $"took {t.DamageTaken}" + (t.HealingTaken > 0 ? $", healed {t.HealingTaken}" : ""),
                        ink: t.Alive > 0 ? Ink.Text : Ink.Dim);
                }
            }
            _resultList.End();
        }

        private static Faction FactionOf(string tallyKey)
            => (Faction)int.Parse(tallyKey.Substring(0, tallyKey.IndexOf('|')));

        /// <summary>Over the sandbox or any other panel: the click is not the board's.</summary>
        private static bool IsPointerOverPanel()
            => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
