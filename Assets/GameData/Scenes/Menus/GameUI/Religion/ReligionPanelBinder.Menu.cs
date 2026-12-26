// ReligionPanelBinder.Menu.cs
// The menu on the right edge (docs/Design/Religion_Menu.md § 1, 2026-12-26). It
// says in words what the numbers mean, because the reserve and its vessels had
// to be explained to be read (developer: "the religion points menu is confusing
// and needs to be thought through"):
//
//   the next point  how far it is, who shares it, a point to buy
//   one row a sect  its five steps as five coins - the ones it has are gold, the
//                   next one is ringed - and under them what comes next and in
//                   how many points; at the end the one thing to do now
//   adopt a sect    while a slot is free
//   the set         the bonus for sects of one culture, and what is missing
//
// It hangs from the top right corner, below the scores, and never reaches the
// minimap. Nothing is cast from it.

using System.Collections.Generic;
using TMPro;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Sects;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ReligionPanelBinder
    {
        // Screen points. X0 is the menu's left edge, TopY its upper one.
        private const float X0 = 1570f, TopY = 976f, Wide = 338f;
        private const float HeadH = 108f, RowH = 74f, AdoptH = 66f, SetH = 46f;
        private const float RightX = X0 + Wide - 16f;
        private const float SlideSeconds = 0.18f;

        private sealed class SectRow
        {
            public RectTransform Root;
            public Image Emblem;
            public TMP_Text Key, Name, Next;
            public readonly SkinImage[] Coins = new SkinImage[SectProgression.Steps];
            public readonly SkinImage[] Pictures = new SkinImage[SectProgression.Steps];
            public readonly TMP_Text[] Levels = new TMP_Text[SectProgression.Steps];
            public readonly RectTransform[] Links = new RectTransform[SectProgression.Steps - 1];
            public SkinButton Do;
            public RectTransform Hero;
            public Image HeroFace;
            public TMP_Text HeroLevel;
        }

        private RectTransform _stage, _menu;
        private float _slide = 1f;             // 0 = on screen, 1 = slid away
        private float _lift, _size = 1f;       // how far it has risen, and how small it is
        private TMP_Text _percent, _shared;
        private SkinBar _pointBar;
        private SkinButton _tithe;
        private readonly List<SectRow> _rows = new List<SectRow>();
        private SkinButton _adopt;
        private TMP_Text _adoptSlots, _adoptNote;
        private RectTransform _set;
        private TMP_Text _setName, _setNote;
        private readonly SkinImage[] _setMarks = new SkinImage[6];
        private SectSet _setShown;

        private RectTransform _tab;
        private Image _tabIcon;
        private TMP_Text _tabPoints, _tabNote;

        /// <summary>Screen points the religion menu or its tab takes at the right
        /// edge of the screen; the score list steps aside for it.</summary>
        public static float CoveredRight
            => _instance == null || !_instance.isActiveAndEnabled ? 0f
             : _instance._stage.gameObject.activeSelf ? (Wide + 24f) * _instance._size * (1f - _instance._slide)
             : _instance._tab.gameObject.activeSelf ? 72f : 0f;

        /// <summary>The menu has risen into the corner of the score list.</summary>
        public static bool InCorner
            => _instance != null && _instance.isActiveAndEnabled && _instance._lift > 0f && _instance._stage.gameObject.activeSelf;

        private void BuildMenu()
        {
            _stage = Kit.Stage(transform, "Menu", 1f, 1f);
            _menu = Kit.Box(_stage, "Window", X0, TopY - 300f, Wide, 300f);
            Kit.Window(_menu);

            Kit.Text(_stage, "Title", X0 + 20f, TopY - 25f, Loc.T("Religion"), 23f, Ink.Accent, Face.Title);
            var temple = Kit.Icon(_stage, "TempleIcon", "pillar", X0 + Wide - 56f, TopY - 25f, 16f);
            UITooltip.Bind(Kit.Touch(_stage, "Temple", temple, X0 + Wide - 56f, TopY - 25f, 28f, GoToTemple),
                Loc.T("Go to the Temple of Ridan"));
            UITooltip.Bind(Kit.Close(_stage, X0 + Wide - 26f, TopY - 25f, 25f, () => SetShown(false)),
                Loc.T("Hide the religion menu (R)"));

            Kit.Text(_stage, "NextPoint", X0 + 20f, TopY - 57f, Loc.T("Next point"), 15.5f, Ink.Dim);
            _percent = Kit.Text(_stage, "Percent", X0 + 196f, TopY - 57f, "", 16f, Ink.Text, Face.Bold, Side.Right, 90f);
            _pointBar = Kit.Bar(_stage, "PointBar", X0 + 20f, TopY - 72f, 176f, 7f, Color.white, SkinText.Of(Ink.Accent));
            _pointBar.Tint(Ink.Accent);
            _shared = Kit.Text(_stage, "Shared", X0 + 20f, TopY - 91f, "", 15f, Ink.Dim, Face.Text, Side.Left, 300f);
            var point = Kit.Flat(_stage, "PointArea", Color.clear, ray: true);
            Kit.Place(point.rectTransform, X0 + 14f, TopY - 102f, 190f, 58f);
            UITooltip.Bind(point.gameObject, () => "<b>" + Loc.T("Next point") + "</b>\n"
                + Loc.T("Earned by killing curse units and other players' units, clearing cursed ground, sect units' damage, monuments and a standing Temple. Every point you earn makes your sects grow, in equal parts. The same points are also yours to spend, on sect units, heroes and trades at the Temple; spending never takes anything from a sect."));
            _tithe = Kit.Word(_stage, "Tithe", "", X0 + 214f, TopY - 79f, 108f, 26f, OnTithe, "pill", 15f);
            UITooltip.Bind(_tithe.gameObject, () => _templeStanding
                ? TitheLine() + "\n" + Loc.T("The price rises each time. Needs a standing Temple.")
                : Loc.T("The Temple of Ridan has fallen. Rebuild it to cast sect powers and raise sect buildings."));

            for (int i = 0; i < SectConfig.MaxAdoptedSects; i++) _rows.Add(MakeRow(i));

            // One more sect.
            var box = Kit.Box(_stage, "Adopt", X0 + 16f, 0f, Wide - 32f, 54f);
            _adopt = Kit.Word(box, "", OpenChoice, "btn", 17f);
            _adopt.Label.gameObject.SetActive(false);
            Kit.Text(box, "Plus", 22f, 27f, "+", 28f, Ink.Accent, Face.Text, Side.Centre);
            Kit.Text(box, "Title", 44f, 36f, Loc.T("Adopt a sect"), 17.5f, Ink.Accent, Face.Bold);
            _adoptSlots = Kit.Text(box, "Slots", Wide - 44f, 36f, "", 15f, Ink.Dim, Face.Text, Side.Right, 90f);
            _adoptNote = Kit.Text(box, "Note", 44f, 16f, "", 14.5f, Ink.Dim, Face.Text, Side.Left, 250f).Shrink();
            UITooltip.Bind(box.gameObject, () => _templeStanding
                ? Loc.T("Adopt a sect. Free; a sect cannot be given up.")
                : Loc.T("Build a Temple of Ridan to adopt sects"));

            // The bonus of a set.
            _set = Kit.Box(_stage, "Set", X0 + 14f, 0f, Wide - 28f, SetH);
            Kit.Flat(_set, "Area", Color.clear, ray: true).rectTransform.sizeDelta = _set.sizeDelta;
            _setName = Kit.Text(_set, "Name", 6f, 31f, "", 15.5f, Ink.Text, Face.Bold, Side.Left, 210f);
            _setNote = Kit.Text(_set, "Note", 6f, 13f, "", 15f, Ink.Dim, Face.Text, Side.Left, 296f).Shrink();
            for (int k = 0; k < _setMarks.Length; k++)
                _setMarks[k] = Kit.Shape(_set, "Mark" + k, "lozenge_o", Ink.Accent, Wide - 40f - 13f * k, 31f, 10f, 10f)
                    .GetComponent<SkinImage>();
            UITooltip.Bind(_set.gameObject, SetTooltip);

            _stage.gameObject.SetActive(false);
        }

        private SectRow MakeRow(int index)
        {
            var row = new SectRow { Root = Kit.Box(_stage, "Sect" + index, X0, TopY - HeadH - RowH * (index + 1), Wide, RowH) };
            var root = row.Root;
            Kit.Rule(root, 14f, Wide - 14f, RowH).color = Kit.Seen(new Color(1f, 1f, 1f, 0.55f));

            var face = Kit.Press(root, "Emblem", "round_dark", 39f, RowH - 33f, 0.92f, () => FocusSectBuilding(index));
            UITooltip.Bind(face.gameObject, () => SectTooltip(index) + "\n\n" + BuildingTooltip(index));
            row.Emblem = Kit.Icon(root, "Sign", null, 39f, RowH - 33f, 24f);
            row.Emblem.gameObject.AddComponent<SkinImage>();
            row.Key = Kit.Text(root, "Key", 39f, RowH - 64f, "F" + (index + 1), 13f, Ink.Dim, Face.Bold, Side.Centre);
            row.Name = Kit.Text(root, "Name", 70f, RowH - 18f, "", 18.5f, Ink.Text, Face.Bold, Side.Left, 240f);
            row.Next = Kit.Text(root, "Next", 70f, RowH - 63f, "", 15f, Ink.Dim, Face.Text, Side.Left, Wide - 84f).Shrink();

            for (int j = 0; j < SectProgression.Steps; j++)
            {
                int step = j + 1;
                float x = 81f + 58f * j, y = RowH - 41f;
                if (j > 0)
                {
                    var link = Kit.Flat(root, "Link" + j, new Color(1f, 1f, 1f, 0.14f)).rectTransform;
                    Kit.Place(link, x - 46f, y - 1.5f, 34f, 3f);
                    row.Links[j - 1] = Kit.Flat(link, "Gone", Color.white).rectTransform;
                    row.Links[j - 1].gameObject.AddComponent<SkinTint>().Set(Ink.Accent);
                    row.Links[j - 1].anchorMin = Vector2.zero;
                    row.Links[j - 1].offsetMin = row.Links[j - 1].offsetMax = Vector2.zero;
                }
                var coin = Kit.Middle(root, "Step" + step, "step_2", x, y, 1f, ray: true);
                row.Coins[j] = coin.GetComponent<SkinImage>();
                int slot = SlotOfStep(step);
                if (slot > 0)
                {
                    var pic = Kit.Icon(root, "Picture" + step, null, x, y, 15f);
                    row.Pictures[j] = pic.gameObject.AddComponent<SkinImage>();
                    UITooltip.Bind(coin.gameObject, () => PowerTooltip(index, slot));
                }
                else
                {
                    row.Levels[j] = Kit.Text(root, "Level" + step, x, y, step == 3 ? "II" : "III", step == 3 ? 13.5f : 12f, Ink.Dim, Face.Bold, Side.Centre);
                    UITooltip.Bind(coin.gameObject, () => LevelTooltip(index)
                        + (step == 3 ? "\n\n" + HeroTooltip(index) : ""));
                }
            }

            row.Do = Kit.Word(root, "Do", "", 0f, RowH - 30f, 100f, 24f, () => DoNow(index), "pill", 14.5f);
            UITooltip.Bind(row.Do.gameObject, () => DoesHero(index) ? HeroTooltip(index) : BuildingTooltip(index));

            row.Hero = Kit.Box(root, "Hero", Wide - 54f, RowH - 32f, 32f, 32f);
            var ring = Kit.Middle(row.Hero, "Ring", "coin_0", 16f, 16f, 0.68f, ray: true);
            var well = Kit.Piece(row.Hero, "Well", "disc");
            Kit.PlaceMiddle(well.rectTransform, 16f, 16f, 25f, 25f);
            well.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            row.HeroFace = Kit.Flat(well.transform, "Face", Color.white);
            row.HeroFace.preserveAspect = true;
            Kit.PlaceMiddle(row.HeroFace.rectTransform, 12.5f, 13f, 27f, 27f);
            row.HeroLevel = Kit.Text(row.Hero, "Level", 36f, 5f, "", 14.5f, Ink.Text, Face.Bold, Side.Right);
            var relay = UITooltip.Relay(ring.gameObject);
            relay.OnLeftClick = () => ClickHero(index);
            UITooltip.Bind(ring.gameObject, () => HeroTooltip(index));
            return row;
        }

        private void BuildTab()
        {
            var stage = Kit.Stage(transform, "TabStage", 1f, 1f);
            _tab = Kit.Box(stage, "Tab", 1862f, TopY - 84f, 50f, 84f);
            Kit.Card(_tab, ray: true);
            _tabIcon = Kit.Icon(_tab, "Icon", "pillar", 25f, 62f, 21f);
            _tabPoints = Kit.Text(_tab, "Points", 25f, 38f, "", 19f, Ink.Accent, Face.Bold, Side.Centre, 48f).Shrink(0.5f);
            _tabNote = Kit.Text(_tab, "Note", 25f, 17f, "", 13.5f, Ink.Dim, Face.Bold, Side.Centre, 48f).Shrink(0.5f);
            var relay = UITooltip.Relay(_tab.gameObject);
            relay.OnLeftClick = () => { if (_unlocked) SetShown(true); };
            UITooltip.Bind(_tab.gameObject, () => _ageLocked
                ? Loc.T("Religion (R)") + "\n" + Loc.T("Unlocks in Age 1.")
                : _templeLocked
                    ? Loc.T("Religion (R)") + "\n" + Loc.T("Build a Temple of Ridan to unlock it.")
                    : Loc.T("Religion (R)") + "\n" + string.Format(Loc.T("{0} points to spend"), _rpBalance));
            _tab.gameObject.SetActive(false);
        }

        private void AnimateSlide()
        {
            float target = _unlocked && _shown ? 0f : 1f;
            if (!Mathf.Approximately(_slide, target))
            {
                _slide = Mathf.MoveTowards(_slide, target, Time.unscaledDeltaTime / SlideSeconds);
                Slide();
            }
            bool on = _slide < 1f;
            if (_stage.gameObject.activeSelf != on) _stage.gameObject.SetActive(on);
            bool tab = !on && (_unlocked || _ageLocked || _templeLocked);
            if (_tab.gameObject.activeSelf != tab) _tab.gameObject.SetActive(tab);
        }

        private void Slide()
        {
            float t = _slide * _slide * (3f - 2f * _slide);
            _stage.anchoredPosition = new Vector2(t * (Wide + 44f), _lift) * Kit.U;
        }

        /// <summary>The menu never lies on the minimap. When the sects outgrow the room
        /// between the score list and the map, it first rises into the corner (the score
        /// list steps aside), then draws itself smaller.</summary>
        private void Fit(float tall)
        {
            const float above = Kit.ScreenH - TopY;
            float room = ((RectTransform)transform).rect.height / Kit.U - above - MinimapPanelBinder.Top - 6f;
            _lift = Mathf.Clamp(tall - room, 0f, above - 16f);
            _size = Mathf.Clamp((room + _lift) / tall, 0.7f, 1f);
            _stage.localScale = new Vector3(_size, _size, 1f);
            Slide();
        }

        // ── What it says now ──────────────────────────────────────────────

        private void RefreshMenu()
        {
            _tabIcon.color = _unlocked ? Color.white : Kit.Seen(new Color(1f, 1f, 1f, 0.4f));
            _tabPoints.text = _unlocked ? _rpBalance.ToString() : "R";
            _tabPoints.GetComponent<SkinText>().Colour(_unlocked ? Ink.Accent : Ink.Dim);
            _tabNote.text = _ageLocked ? Loc.T("Age 1") : _templeLocked ? Loc.T("Temple") : "R";
            if (!_unlocked) return;

            var (have, need) = FactionReligionPointsHelper.PtsProgress(_em, _faction);
            float toPoint = need > 0 ? Mathf.Clamp01((float)have / need) : 0f;
            _percent.text = Mathf.FloorToInt(toPoint * 100f) + "%";
            _pointBar.Value = toPoint;
            int growing = Growing();
            _shared.text = _adopted == 0 ? Loc.T("Adopt a sect, and your points make it grow")
                : growing == 0 ? Loc.T("Your sects have all they can have")
                : growing == 1 ? Loc.T("All of it goes to one sect")
                : string.Format(Loc.T("Shared by {0} sects"), growing);

            // Without a Temple nothing can be bought or cast: the button says so.
            _tithe.Label.text = _templeStanding ? Loc.T("Buy a point") : Loc.T("Rebuild Temple");
            _tithe.Faint = _templeStanding && !ReligionPurchases.CanBuy(_em, _faction, ReligionPurchaseKind.Tithe, null, out _);
            _tithe.Label.GetComponent<SkinText>().Colour(!_templeStanding ? Ink.Bad : _tithe.Faint ? Ink.Dim : Ink.Accent);

            for (int i = 0; i < _rows.Count; i++)
            {
                Kit.SetActive(_rows[i].Root, i < _adopted);
                if (i < _adopted) RefreshRow(_rows[i], i, _rowSect[i], growing);
            }
            float y = TopY - HeadH - RowH * _adopted;

            bool free = _adopted < SectConfig.MaxAdoptedSects;
            Kit.SetActive(_adopt, free);
            if (free)
            {
                Kit.Place(_adopt.Rect, X0 + 16f, y - 60f, Wide - 32f, 54f);
                _adopt.Faint = !_templeStanding;
                _adoptSlots.text = string.Format(Loc.T("{0} of {1}"), _adopted, SectConfig.MaxAdoptedSects);
                _adoptNote.text = growing == 0 ? Loc.T("Free and final.")
                    : string.Format(Loc.T("Free and final. Points are then shared by {0}."), growing + 1);
                y -= AdoptH;
            }
            RefreshSet();
            Kit.Place(_set, X0 + 14f, y - SetH, Wide - 28f, SetH);
            Kit.SetActive(_set, _setShown != SectSet.None);
            if (_setShown != SectSet.None) y -= SetH;
            y -= 14f;
            Kit.Place(_menu, X0, y, Wide, TopY - y);
            Fit(TopY - y);
        }

        private void RefreshRow(SectRow row, int index, string sectId, int growing)
        {
            var sect = _state.Get(SectConfig.IndexOf(sectId));
            row.Emblem.GetComponent<SkinImage>().Show(SectSigns.Emblem(sectId), true);
            int level = Mathf.Max(1, (int)sect.PowerLevel);
            row.Name.text = SectInfo.ShortName(sectId) + "  <size=80%>" + Dim + "<font-weight=500>"
                + string.Format(Loc.T("level {0}"), SectInfo.Roman(level)) + "</font-weight></color></size>";

            int points = PointsToNextStep(sect, growing, out int next);
            float part = SectProgression.StepProgress(sect, out _);
            for (int j = 0; j < SectProgression.Steps; j++)
            {
                int step = j + 1, slot = SlotOfStep(step);
                bool done = next == 0 || step < next, coming = step == next;
                row.Coins[j].Show(done ? "step_0" : coming ? "step_1" : "step_2");
                var ink = done ? Ink.Dark : coming ? Ink.Accent : Ink.Dim;
                if (slot > 0)
                {
                    var name = SectActivePowerHelper.CurrentSpec(_em, _faction, sectId, slot, out _).Name;
                    row.Pictures[j].Show(SectSigns.Power(name), true);
                    row.Pictures[j].Image.color = done ? SkinText.Of(Ink.Dark) : coming ? Color.white : Kit.Seen(new Color(0.75f, 0.75f, 0.75f, 0.55f));
                }
                else row.Levels[j].GetComponent<SkinText>().Colour(ink);
                if (j == 0) continue;
                // The link before a coin fills as the sect goes toward it.
                float share = done ? 1f : coming ? part : 0f;
                row.Links[j - 1].anchorMax = new Vector2(share, 1f);
                row.Links[j - 1].offsetMax = Vector2.zero;
            }

            row.Next.text = next == 0 ? Loc.T("It has everything it can have")
                : "<b>" + Tag(Ink.Text) + StepName(sectId, next) + "</color></b> "
                    + (points == 1 ? Loc.T("in 1 point") : string.Format(Loc.T("in {0} points"), points));

            // The one thing to do now.
            string text = NowText(sectId, out bool red, out Entity hero, out int heroLevel);
            Kit.SetActive(row.Hero, hero != Entity.Null);
            Kit.SetActive(row.Do, text != null);
            if (hero != Entity.Null)
            {
                row.HeroLevel.text = heroLevel.ToString();
                string id = SectConfig.HeroIdFor(sectId);
                if (row.HeroFace.name != id) { row.HeroFace.name = id; row.HeroFace.sprite = SectSigns.UnitPicture(id); }
                row.HeroFace.enabled = row.HeroFace.sprite != null;
            }
            if (text == null) return;
            row.Do.Label.text = text;
            row.Do.Label.GetComponent<SkinText>().Colour(red ? Ink.Bad : Ink.Accent);
            // As wide as its words, as far as the name leaves room.
            float room = Wide - 16f - (70f + row.Name.preferredWidth / Kit.U + 8f);
            float w = Mathf.Clamp(row.Do.Label.GetPreferredValues(text).x / Kit.U + 24f, 60f, Mathf.Max(70f, room));
            Kit.Place(row.Do.Rect, Wide - 16f - w, RowH - 30f, w, 24f);
        }

        private string StepName(string sectId, int step)
        {
            int slot = SlotOfStep(step);
            if (slot > 0)
            {
                string name = SectActivePowerHelper.CurrentSpec(_em, _faction, sectId, slot, out _).Name;
                return name != null ? Loc.T(name) : PowerRank(slot);
            }
            if (step == 5) return Loc.T("Level III");
            string hero = SectConfig.HeroIdFor(sectId);
            return hero != null && TechCatalog.TryGetUnit(hero, out var def)
                ? string.Format(Loc.T("Level II and {0}"), Loc.T(def.name)) : Loc.T("Level II");
        }

        /// <summary>Whether the button of a row is about the hero (else the building).</summary>
        private bool DoesHero(int index)
            => _rowSect[index] is string id && TryWorld() && BuildingState(id, out _, out _) == SiteState.Standing;

        /// <summary>The next thing the player can do for a sect: raise its building,
        /// then bring its hero; null when there is nothing. A living hero is shown
        /// instead, with their level.</summary>
        private string NowText(string sectId, out bool red, out Entity hero, out int level)
        {
            red = false;
            hero = Entity.Null;
            level = 0;
            string heroId = SectConfig.HeroIdFor(sectId);
            if (heroId != null) hero = FindHero(heroId, out level);

            string id = SectConfig.BuildingIdFor(sectId);
            if (id == null) return null;
            string building = TechCatalog.TryGetBuilding(id, out var bd) ? Loc.T(bd.name) : "";
            switch (BuildingState(sectId, out _, out float progress))
            {
                case SiteState.None:
                    return hero == Entity.Null && _templeStanding ? string.Format(Loc.T("Build {0}"), building) : null;
                case SiteState.Destroyed:
                    red = true;
                    return hero == Entity.Null && _templeStanding ? string.Format(Loc.T("Rebuild {0}"), building) : null;
                case SiteState.Planned:
                    return hero == Entity.Null ? building + " " + Loc.T("planned") : null;
                case SiteState.Building:
                    return hero == Entity.Null ? building + " " + Mathf.RoundToInt(progress * 100f) + "%" : null;
            }
            if (heroId == null || hero != Entity.Null) return null;
            var sect = _state.Get(SectConfig.IndexOf(sectId));
            if (sect.PowerLevel < 2) return null;
            string name = TechCatalog.TryGetUnit(heroId, out var ud) ? Loc.T(ud.name) : "";
            if (SectHeroes.HasLiveOrQueued(_em, _faction, heroId)) return string.Format(Loc.T("{0} is coming"), name);
            red = sect.HeroRecruited != 0;
            return string.Format(red ? Loc.T("Revive {0}") : Loc.T("Recruit {0}"), name);
        }

        private void DoNow(int index)
        {
            string sectId = _rowSect[index];
            if (sectId == null || !TryWorld()) return;
            if (BuildingState(sectId, out _, out _) == SiteState.Standing) ClickHero(index);
            else ClickBuilding(index);
        }

        private void OnTithe()
        {
            if (!TryWorld()) return;
            if (!_templeStanding) { RebuildTemple(); return; }
            if (!ReligionPurchases.CanBuy(_em, _faction, ReligionPurchaseKind.Tithe, null, out _))
            {
                PlayerNotificationSystem.NotifyError(Loc.T("Not enough resources for the Tithe"));
                return;
            }
            if (!TheWaningBorder.Core.Commands.CommandRouter.IssueReligionPurchase(_em, _faction, ReligionPurchaseKind.Tithe, null))
                PlayerNotificationSystem.NotifyError(Loc.T("That purchase is no longer available"));
        }

        // ── The set ───────────────────────────────────────────────────────

        private static int SetSize(SectSet set) => set == SectSet.Concord ? 6 : 4;

        private static int SetCount(int3 counts, SectSet set) => set switch
        {
            SectSet.Alanthor => counts.x,
            SectSet.Runai => counts.y,
            SectSet.Feraldis => counts.z,
            _ => math.min(counts.x, 2) + math.min(counts.y, 2) + math.min(counts.z, 2),
        };

        /// <summary>The set the faction has, or the one it is nearest to and can
        /// still reach; its own culture's first where two are as near.</summary>
        private void RefreshSet()
        {
            var counts = _hasState ? SetPassives.ClusterCounts(_state) : default;
            var active = SetPassives.SetOf(counts);
            byte culture = CultureConfig.GetCompletedCulture(_em, _faction);
            var own = culture == Cultures.Alanthor ? SectSet.Alanthor : culture == Cultures.Runai ? SectSet.Runai : SectSet.Feraldis;
            _setShown = active;
            float best = -1f;
            for (int i = 1; i <= 4 && active == SectSet.None; i++)
            {
                var set = (SectSet)i;
                if (!SetPassives.InEdition(set) || !SetPassives.StillReachable(counts, set)) continue;
                float near = SetCount(counts, set) / (float)SetSize(set) + (set == own ? 0.01f : 0f);
                if (near > best) { best = near; _setShown = set; }
            }
            if (_setShown == SectSet.None) return;

            int size = SetSize(_setShown), n = SetCount(counts, _setShown);
            _setName.text = Loc.T(SetPassives.Name(_setShown));
            _setName.GetComponent<SkinText>().Colour(active != SectSet.None ? Ink.Accent : Ink.Text);
            for (int k = 0; k < _setMarks.Length; k++)
            {
                Kit.SetActive(_setMarks[k], k < size);
                _setMarks[k].Show(size - 1 - k < n ? "lozenge" : "lozenge_o");
            }
            _setNote.text = active != SectSet.None ? Loc.T(SetPassives.Description(_setShown)) : MissingText(counts, size - n);
        }

        private string MissingText(int3 counts, int missing)
        {
            if (missing > 1 || _setShown == SectSet.Concord)
                return string.Format(Loc.T("Adopt {0} more of these sects to complete it"), missing);
            for (int i = 0; i < SectConfig.SectCount; i++)
            {
                var c = SectConfig.ClusterOf(SectConfig.IdAt(i));
                bool belongs = _setShown == SectSet.Alanthor ? c == SectCluster.Alanthor
                    : _setShown == SectSet.Runai ? c == SectCluster.Runaii : c == SectCluster.Feraldis;
                if (belongs && !_state.Get(i).IsAdopted)
                    return string.Format(Loc.T("Adopt {0} to complete the set"), SectInfo.ShortName(SectConfig.IdAt(i)));
            }
            return "";
        }

        private string SetTooltip()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 1; i <= 4; i++)
            {
                var set = (SectSet)i;
                if (!SetPassives.InEdition(set)) continue;
                if (sb.Length > 0) sb.Append("\n\n");
                sb.Append("<b>").Append(Loc.T(SetPassives.Name(set))).Append("</b>  ").Append(Dim)
                  .Append(set == SectSet.Concord ? Loc.T("two sects of each culture") : Loc.T("four sects of one culture"))
                  .Append("</color>\n").Append(Loc.T(SetPassives.Description(set)));
            }
            return sb.ToString();
        }
    }
}
