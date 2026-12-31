// SelectionCard.cs
// Who is selected: the portrait in its ring, the name, health, and eight numbers.
// Nothing in here can be pressed, so nothing in here has a frame
// (docs/Design/UI_Skins.md).
//
// A mixed selection shows one kind of unit - the one whose coin is lit in tray A
// (UnitRosterFocus), a hero first, else the most numerous - and says how many of
// how many it is. The light running round the portrait is readiness: a unit's
// next blow, a building's work, a site's progress.
//
// A number above what the unit is trained with is green, one below it red. The
// base comes from the unit's own asset, never from here.
//
// What does not fight has no numbers and says in words what it is for: a node
// (with what is left of it), a monument, the Shardroot, a plan.

using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class SelectionCard : MonoBehaviour
    {
        private const float RefreshInterval = 0.1f;

        private sealed class Stat
        {
            public GameObject Root;
            public Image Icon;
            public SkinImage IconSkin;
            public TMP_Text Value, Name;
            public SkinText Ink;
        }

        private MatchDock _dock;
        private Dictionary<string, Sprite> _symbols;
        private CanvasGroup _group;
        private Image _portrait, _ready;
        private const float TitleWidth = 178f, TitleMost = 23f, TitleLeast = 15f;

        private TMP_Text _title, _sub, _health, _healthName, _more, _moreName;
        private string _titleOf;
        private UISkin _titleIn;
        private SkinBar _bar;
        private GameObject _healthRoot, _moreRoot, _leftRoot;
        private TMP_Text _left;
        private SkinBar _leftBar;
        private readonly TMP_Text[] _says = new TMP_Text[2];
        private readonly Stat[] _stats = new Stat[4];
        private readonly Stat[] _armour = new Stat[4];
        private SelectionChangeDetector _selection;
        private float _timer, _healthTarget, _readyTarget;
        private float _lastRemaining;
        private Entity _bound;
        private string _focus;
        private readonly Dictionary<string, UnitDef> _base = new Dictionary<string, UnitDef>();

        public void Build(MatchDock dock, Dictionary<string, Sprite> symbols)
        {
            _dock = dock;
            _symbols = symbols;
            _group = gameObject.AddComponent<CanvasGroup>();

            // The picture, cut round, with the shade of the glass over it.
            var round = Kit.Piece(transform, "Portrait", "disc");
            Kit.PlaceMiddle(round.rectTransform, MatchDock.PortraitX, MatchDock.PortraitY,
                2f * MatchDock.PortraitR + 1f, 2f * MatchDock.PortraitR + 1f);
            round.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var light = Kit.Piece(round.transform, "Light", "soft");
            light.color = Kit.Seen(new Color(1f, 1f, 1f, 0.12f));
            Kit.PlaceMiddle(light.rectTransform, 47f, 66f, 120f, 96f);
            _portrait = Kit.Flat(round.transform, "SPR_Screenshot", Color.white);
            _portrait.preserveAspect = true;
            var glass = Kit.Piece(transform, "Glass", "glass");
            Kit.PlaceMiddle(glass.rectTransform, MatchDock.PortraitX, MatchDock.PortraitY, 100f, 100f);

            _ready = Kit.Shape(transform, "Ready", "arc", Ink.Ready, MatchDock.PortraitX, MatchDock.PortraitY, 116f, 116f);
            _ready.type = Image.Type.Filled;
            _ready.fillMethod = Image.FillMethod.Radial360;
            _ready.fillOrigin = (int)Image.Origin360.Top;
            _ready.fillClockwise = true;

            _title = Kit.Text(transform, "Title", 268f, 219f, "", 23f, Ink.Accent, Face.Title, Side.Left, TitleWidth);
            _title.raycastTarget = true;
            UITooltip.Bind(_title.gameObject, TitleTip);
            _sub = Kit.Text(transform, "Sub", 268f, 195f, "", 15.5f, Ink.Dim, Face.Text, Side.Left, 178f).Shrink();

            var hp = Kit.Fill(transform, "Health");
            _healthRoot = hp.gameObject;
            _healthName = Kit.Text(hp, "Name", 268f, 166f, Loc.T("Health"), 15f, Ink.Dim, Face.Text, Side.Left, 70f);
            _health = Kit.Text(hp, "Value", 440f, 166f, "", 17f, Ink.Text, Face.Bold, Side.Right, 120f).Shrink();
            _bar = Kit.Bar(hp, "Bar", 268f, 149.5f, 172f, 5f, Color.red, Color.red).Health();

            var more = Kit.Fill(transform, "More");
            _moreRoot = more.gameObject;
            _moreName = Kit.Text(more, "Name", 268f, 129f, "", 15f, Ink.Dim, Face.Text, Side.Left, 110f).Shrink();
            _more = Kit.Text(more, "Value", 440f, 129f, "", 16f, Ink.Text, Face.Bold, Side.Right, 110f).Shrink();

            // What is left of a node, where the others have their health.
            var left = Kit.Fill(transform, "Left");
            _leftRoot = left.gameObject;
            Kit.Text(left, "Name", 268f, 166f, Loc.T("Left"), 15f, Ink.Dim, Face.Text, Side.Left, 60f);
            _left = Kit.Text(left, "Value", 440f, 166f, "", 17f, Ink.Text, Face.Bold, Side.Right, 128f).Shrink();
            _leftBar = Kit.Bar(left, "Bar", 268f, 149.5f, 172f, 5f, Color.white, Color.white);
            _leftRoot.SetActive(false);

            // Words, one text to each of the two rows of numbers.
            for (int i = 0; i < 2; i++)
            {
                _says[i] = Kit.Paragraph(transform, "Says" + i, 152f, i == 0 ? 102f : 51f, 290f, 46f, "", 14.5f, Ink.Text).Shrink(0.8f);
                _says[i].alignment = TextAlignmentOptions.Left;
                _says[i].gameObject.SetActive(false);
            }

            for (int i = 0; i < 4; i++) _stats[i] = MakeStat("Stat" + i, i, 79f);
            for (int i = 0; i < 4; i++) _armour[i] = MakeStat("Armour" + i, i, 28f);
            string[] vs = { "vs blades", "vs arrows", "vs siege", "vs magic" };
            string[] tips =
            {
                "Armour against blades: how much of a melee blow it turns.",
                "Armour against arrows: how much of a shot it turns.",
                "Armour against siege: how much of an engine's blow it turns.",
                "Armour against magic: how much of a spell or a power it turns.",
            };
            for (int i = 0; i < 4; i++)
            {
                _armour[i].IconSkin.Show("shield", true);
                _armour[i].Name.text = Loc.T(vs[i]);
                Tip(_armour[i], Loc.T(tips[i]));
            }
            SetVisible(false);
        }

        private Stat MakeStat(string name, int i, float y)
        {
            float x = 152f + i * 75f;
            var root = Kit.Box(transform, name, x - 2f, y - 21f, 75f, 42f);
            var hit = Kit.Flat(root, "HoverArea", Color.clear, ray: true);
            Kit.Place(hit.rectTransform, 0f, 0f, 75f, 42f);
            var icon = Kit.Icon(root, "Icon", "attack", 10f, 30f, 17f);
            var s = new Stat
            {
                Root = root.gameObject,
                Icon = icon,
                IconSkin = icon.GetComponent<SkinImage>(),
                Value = Kit.Text(root, "Value", 24f, 30f, "", 18f, Ink.Text, Face.Bold, Side.Left, 50f).Shrink(),
                Name = Kit.Text(root, "Name", 2f, 10f, "", 13.5f, Ink.Dim, Face.Text, Side.Left, 72f).Shrink(),
            };
            s.Ink = s.Value.GetComponent<SkinText>();
            return s;
        }

        private static void Tip(Stat s, string text) => UITooltip.Bind(s.Root, text);

        /// <summary>The name, in the look's title face - or in the narrower bold text
        /// face, when even the smallest title letters would not get it in whole.</summary>
        private void WriteTitle(string name)
        {
            if (name == _titleOf && _titleIn == UISkins.Current) return;
            _titleOf = name;
            _titleIn = UISkins.Current;
            Letters(Face.Title, TitleMost, TitleLeast);
            bool broad = _title.GetPreferredValues(name).x * (TitleLeast / TitleMost) > TitleWidth * Kit.U;
            if (broad) Letters(Face.Bold, 19f, 12f);
            _title.text = name;
        }

        private void Letters(Face face, float most, float least)
        {
            _title.GetComponent<SkinText>().Set(face, Ink.Accent, most * Kit.U);
            _title.enableAutoSizing = true;
            _title.fontSizeMax = most * Kit.U;
            _title.fontSizeMin = least * Kit.U;
        }

        private void SetVisible(bool on)
        {
            _dock.Who = on;
            if (_group.alpha > 0.5f == on) return;
            _group.alpha = on ? 1f : 0f;
            _group.blocksRaycasts = on;
        }

        private void Update()
        {
            _timer += Time.unscaledDeltaTime;
            bool changed = _selection.Poll();
            if (!ReferenceEquals(_focus, UnitRosterFocus.FocusedName)) { _focus = UnitRosterFocus.FocusedName; changed = true; }
            if (_timer >= RefreshInterval || changed) { _timer = 0f; Refresh(); }
            if (_group.alpha < 0.5f) return;
            float k = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            _bar.Value = Mathf.Lerp(_bar.Value, _healthTarget, k);
            _ready.fillAmount = Mathf.Lerp(_ready.fillAmount, _readyTarget, k);
        }

        // ── what is selected ──

        private void Refresh()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            var selection = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            if (world == null || !world.IsCreated || selection == null) { SetVisible(false); return; }
            var em = world.EntityManager;

            int count = 0;
            Entity first = Entity.Null;
            for (int i = 0; i < selection.Count; i++)
            {
                if (!em.Exists(selection[i])) continue;
                if (count++ == 0) first = selection[i];
            }
            if (count == 0) { SetVisible(false); _bound = Entity.Null; return; }

            var groups = UnitRosterFocus.BuildGroups(em);
            Entity shown = UnitRosterFocus.ResolveStatsUnit(em);
            string name;
            string sub;
            if (shown != Entity.Null)
            {
                name = UnitRosterFocus.ResolveFocusName(groups);
                int mine = 0;
                foreach (var g in groups) if (g.Name == name) mine = g.Count;
                sub = groups.Count > 1 ? string.Format(Loc.T("{0} of {1} selected"), mine, count)
                    : count > 1 ? string.Format(Loc.T("{0} selected"), count)
                    : OneUnit(em, shown);
            }
            else
            {
                shown = first;
                for (int i = 0; i < selection.Count; i++)
                    if (em.Exists(selection[i]) && em.HasComponent<BuildingTag>(selection[i])) { shown = selection[i]; break; }
                name = EntityInfoExtractor.GetSelectionDisplayName(shown, em);
                sub = count > 1 ? string.Format(Loc.T("{0} selected"), count) : null;
            }
            SetVisible(true);
            bool changed = shown != _bound;
            _bound = shown;

            // "House - Lvl 2" is a name and what is to be said about it.
            string title = Loc.T(name), tail = null;
            int cut = title.IndexOf(" - ", System.StringComparison.Ordinal);
            if (cut > 0) { tail = title.Substring(cut + 3); title = title.Substring(0, cut); }
            WriteTitle(title);
            string second = tail != null && sub != null ? tail + "  ·  " + sub : tail ?? sub ?? Owner(em, shown);
            if (em.HasComponent<UnderConstruction>(shown)) second = Loc.T("Under construction");
            else if (em.HasComponent<PlannedBuilding>(shown)) second = Loc.T("Planned");
            if (_sub.text != (second ?? "")) _sub.text = second ?? "";
            Picture(em, shown, name);

            bool building = em.HasComponent<BuildingTag>(shown);
            bool unseen = TheWaningBorder.Rendering.LastSeenBuildings.IsFrozen(shown);
            Health(em, shown, changed, unseen);
            if (unseen || !em.HasComponent<Health>(shown)) { Node(em, shown, unseen); return; }
            Left(default);
            Say(null, null);
            if (building) Building(em, shown, changed);
            else Unit(em, shown, changed);
        }

        private static string OneUnit(EntityManager em, Entity e)
        {
            if (em.HasComponent<HeroLevel>(e))
                return string.Format(Loc.T("Hero, level {0}"), em.GetComponentData<HeroLevel>(e).Value);
            string owner = Owner(em, e);
            if (owner != null) return owner;
            if (TheWaningBorder.Runai.RunaiFleet.TryDescribe(em, e, out var cart)) return CaravanView.Doing(cart);
            if (em.HasComponent<RunaiEscort>(e))
            {
                float left = em.GetComponentData<RunaiEscort>(e).Called;
                return left > 0f ? string.Format(Loc.T("Yours for {0} seconds"), Mathf.CeilToInt(left)) : Loc.T("Guards a caravan");
            }
            return Id(em, e) is string id && TechCatalog.TryGetUnit(id, out var def)
                ? Loc.T(EntityActionExtractor.UnitClassLabel(def)) : null;
        }

        /// <summary>Whose it is, when it is not the viewer's.</summary>
        private static string Owner(EntityManager em, Entity e)
        {
            if (!em.HasComponent<FactionTag>(e)) return null;
            var f = em.GetComponentData<FactionTag>(e).Value;
            if (f == GameSettings.ViewFactionOrLocal || (int)f >= 8) return null;
            return Loc.T(FactionColors.GetColorName(f));
        }

        private static string Id(EntityManager em, Entity e)
            => em.HasComponent<UnitTypeId>(e) ? em.GetComponentData<UnitTypeId>(e).Value.ToString() : null;

        private void Picture(EntityManager em, Entity e, string name)
        {
            bool unit = em.HasComponent<UnitTag>(e);
            Sprite face = unit ? Portraits.Unit(em, e) : em.HasComponent<BuildingTag>(e) ? Portraits.Building(em, e) : null;
            Sprite sign = null;
            if (face == null) sign = Thing(em, e);
            if (face == null && sign == null && _symbols != null && !_symbols.TryGetValue(name, out sign))
            {
                int cut = name.IndexOf(" - ", System.StringComparison.Ordinal);
                if (cut <= 0 || !_symbols.TryGetValue(name.Substring(0, cut), out sign))
                    _symbols.TryGetValue(unit ? "Unit" : "Building", out sign);
            }
            // A cart has no head to come close to: it is shown whole, like a building.
            bool near = unit && !TheWaningBorder.Runai.RunaiFleet.IsCaravan(em, e);
            Portraits.Seat(_portrait, face, sign, near, MatchDock.PortraitR + 0.5f, 2f * MatchDock.PortraitR);
        }

        /// <summary>What lies on the map shows what it holds or stands for.</summary>
        private static Sprite Thing(EntityManager em, Entity e)
            => em.HasComponent<IronMineTag>(e) ? UISkins.Piece("res_Iron")
             : em.HasComponent<VeilstoneOutcroppingTag>(e) ? UISkins.Piece("res_Veilstone")
             : em.HasComponent<SupplyNodeTag>(e) ? UISkins.Piece("res_Supplies")
             : em.HasComponent<ShardrootPickupTag>(e) ? UISkins.Icon("gem_4")
             : em.HasComponent<MonumentState>(e) ? UISkins.Icon("flag")
             : em.HasComponent<CountingHouseState>(e) ? UISkins.Icon("balance_scale")
             : TheWaningBorder.Runai.RunaiFleet.IsCaravan(em, e) ? UISkins.Icon("cart") : null;

        private void Health(EntityManager em, Entity e, bool changed, bool unseen)
        {
            bool has = !unseen && em.HasComponent<Health>(e);
            if (_healthRoot.activeSelf != has) _healthRoot.SetActive(has);
            if (!has) return;
            var h = em.GetComponentData<Health>(e);
            _healthTarget = h.Max > 0 ? Mathf.Clamp01((float)h.Value / h.Max) : 0f;
            if (changed) _bar.Value = _healthTarget;
            string text = (int)h.Value + " / " + (int)h.Max;
            if (EntityInfoExtractor.TryGetShield(em, e, out int shield, out _)) text += " <color=#8fd8ff>+" + shield + "</color>";
            if (_health.text != text) _health.text = text;
        }

        // ── a unit ──

        private void Unit(EntityManager em, Entity unit, bool changed)
        {
            string id = Id(em, unit);
            UnitDef def = null;
            if (id != null && !_base.TryGetValue(id, out def))
            {
                TechCatalog.TryGetUnit(id, out def);
                _base[id] = def;
            }

            // The light round the portrait: the next blow.
            if (em.HasComponent<AttackCooldown>(unit))
            {
                var cd = em.GetComponentData<AttackCooldown>(unit);
                float left = em.HasComponent<ArcherState>(unit) ? em.GetComponentData<ArcherState>(unit).CooldownTimer : cd.Timer;
                left = Mathf.Clamp(left, 0f, cd.Cooldown);
                _readyTarget = cd.Cooldown > 0f ? 1f - left / cd.Cooldown : 1f;
                if (changed || left > _lastRemaining + 0.001f) _ready.fillAmount = _readyTarget;
                _lastRemaining = left;
            }
            else _readyTarget = 0f;

            if (Caravan(em, unit, def)) return;

            var type = em.HasComponent<DamageTypeData>(unit) ? em.GetComponentData<DamageTypeData>(unit).Value : DamageType.Melee;
            float damage = em.HasComponent<Damage>(unit) ? em.GetComponentData<Damage>(unit).Value : 0f;
            float speed = em.HasComponent<MoveSpeed>(unit) ? em.GetComponentData<MoveSpeed>(unit).Value : 0f;
            float sight = em.HasComponent<LineOfSight>(unit) ? em.GetComponentData<LineOfSight>(unit).Radius : 0f;
            float range = em.HasComponent<ArcherState>(unit) ? em.GetComponentData<ArcherState>(unit).MaxRange
                : def != null ? def.attackRange : 0f;
            Show(_stats[0], damage > 0f, type switch { DamageType.Ranged => "bow", DamageType.Siege => "bomb_1", DamageType.Magic => "fire", _ => "attack" },
                Number(damage), Loc.T("Attack"), def != null ? damage - def.damage : 0f, AttackTip(em, unit, type));
            Show(_stats[1], damage > 0f, "arrowhead", Number(range), Loc.T("Range"), 0f, Loc.T("How far it strikes, in metres."));
            Show(_stats[2], speed > 0f, "Charge", Number(speed), Loc.T("Speed"), def != null ? speed - def.speed : 0f, Loc.T("How far it walks in a second, in metres."));
            Show(_stats[3], sight > 0f, "view_on", Number(sight), Loc.T("Sight"), def != null ? sight - def.lineOfSight : 0f, Loc.T("How far it sees, in metres."));
            Armour(em, unit, def != null ? def.defense : null);

            // A hero shows how far the next level is; everyone else what he costs in people.
            if (em.HasComponent<HeroLevel>(unit)) { More(null, null); return; }
            if (em.HasComponent<PopulationCost>(unit) && em.GetComponentData<PopulationCost>(unit).Amount > 1)
                More(Loc.T("People"), em.GetComponentData<PopulationCost>(unit).Amount.ToString());
            else More(null, null);
        }

        /// <summary>A Runai caravan of the viewer's shows its business: what it has on
        /// board, its road, its soldiers (docs/Design/Age_1_Runai.md §3.2-3.4).</summary>
        private bool Caravan(EntityManager em, Entity unit, UnitDef def)
        {
            if (Owner(em, unit) != null || !TheWaningBorder.Runai.RunaiFleet.TryDescribe(em, unit, out var c)) return false;
            string good = CaravanView.Name(c.Good), key = CaravanView.Key(c.Good);
            string tip = string.Format(c.Loading ? Loc.T("What this trip will pay on arrival, in {0}. It is being loaded.")
                                                 : Loc.T("What this trip pays on arrival, in {0}."), good)
                + "\n" + string.Format(Loc.T("About {0} a minute on this road."), Mathf.RoundToInt(c.PerMinute));
            if (c.Next != c.Good) tip += "\n" + string.Format(Loc.T("From its next loading on it carries {0}."), CaravanView.Name(c.Next));
            Show(_stats[0], true, null, "+" + c.Pays, good, 0f, tip);
            if (key != null) _stats[0].IconSkin.Show("res_" + key);
            Show(_stats[1], true, "compass_1", Mathf.RoundToInt(c.Road) + " m", Loc.T("Road"), 0f,
                Loc.T("The length of its road. The longer it is, the more a trip pays.") + "\n"
                + (c.PostChosen ? Loc.T("You gave it this road. Right-click your Crossing to let it choose again.")
                                : Loc.T("It chose this road itself. Right-click a Trading Post, a Mine or a Sanctuary to give it another.")));
            Show(_stats[2], true, "user", c.Soldiers + " / " + c.Squad, Loc.T("Soldiers"), 0f,
                (c.Called > 0 ? string.Format(Loc.T("{0} of them are called away."), c.Called) + "\n" : "")
                + Loc.T("The fallen are replaced when it is back at the Crossing."));
            float speed = em.HasComponent<MoveSpeed>(unit) ? em.GetComponentData<MoveSpeed>(unit).Value : 0f;
            Show(_stats[3], true, "Charge", Number(speed), Loc.T("Speed"), def != null ? speed - def.speed : 0f, Loc.T("How far it drives in a second, in metres."));
            Armour(em, unit, def != null ? def.defense : null);
            More(string.Format(c.Loading ? Loc.T("Next stop: {0}") : Loc.T("Drives to: {0}"), CaravanView.Where(em, c.To)), null);
            return true;
        }

        private static string AttackTip(EntityManager em, Entity unit, DamageType type)
        {
            var info = EntityInfoExtractor.GetDisplayInfo(unit, em);
            string kind = type switch
            {
                DamageType.Ranged => Loc.T("ranged"), DamageType.Siege => Loc.T("siege"),
                DamageType.Magic => Loc.T("magic"), DamageType.True => Loc.T("true"), _ => Loc.T("melee"),
            };
            string s = string.Format(Loc.T("Damage of a blow ({0})."), kind);
            if (info.AttackCooldown.HasValue && info.AttackCooldown.Value > 0f)
                s += "\n" + string.Format(Loc.T("One every {0} seconds."), info.AttackCooldown.Value.ToString("0.0"));
            if (!string.IsNullOrEmpty(info.BonusVsText)) s += "\n" + info.BonusVsText;
            return s;
        }

        private void Armour(EntityManager em, Entity e, DefenseBlock trained)
        {
            var d = em.HasComponent<Defense>(e) ? em.GetComponentData<Defense>(e) : default;
            Value(_armour[0], d.Melee, trained != null ? d.Melee - trained.melee : 0f);
            Value(_armour[1], d.Ranged, trained != null ? d.Ranged - trained.ranged : 0f);
            Value(_armour[2], d.Siege, trained != null ? d.Siege - trained.siege : 0f);
            Value(_armour[3], d.Magic, trained != null ? d.Magic - trained.magic : 0f);
            foreach (var a in _armour) if (!a.Root.activeSelf) a.Root.SetActive(true);
        }

        // ── a building ──

        private void Building(EntityManager em, Entity b, bool changed)
        {
            _readyTarget = 0f;
            if (em.HasComponent<UnderConstruction>(b))
            {
                var uc = em.GetComponentData<UnderConstruction>(b);
                _readyTarget = uc.Total > 0f ? Mathf.Clamp01(uc.Progress / uc.Total) : 0f;
                More(Loc.T("Built"), Mathf.RoundToInt(_readyTarget * 100f) + "%");
            }
            else
            {
                if (em.HasComponent<ProductionState>(b))
                {
                    var ps = em.GetComponentData<ProductionState>(b);
                    if (ps.Busy != 0 && ps.Total > 0f) _readyTarget = Mathf.Clamp01((ps.Total - ps.Remaining) / ps.Total);
                }
                else if (em.HasComponent<BuildingRangedAttack>(b))
                {
                    var atk = em.GetComponentData<BuildingRangedAttack>(b);
                    _readyTarget = atk.Cooldown > 0f ? 1f - Mathf.Clamp01(atk.Timer / atk.Cooldown) : 0f;
                }
                string wall = EntityInfoExtractor.WallTopLine(em, b);
                if (!string.IsNullOrEmpty(wall)) More(wall, null);
                else More(null, null);
            }
            if (changed) _ready.fillAmount = _readyTarget;

            int n = 0;
            if (em.HasComponent<BuildingRangedAttack>(b))
            {
                var atk = em.GetComponentData<BuildingRangedAttack>(b);
                Show(_stats[n++], true, "bow", Number(atk.Damage), Loc.T("Attack"), 0f, Loc.T("Damage of a shot."));
                Show(_stats[n++], true, "arrowhead", Number(atk.Range), Loc.T("Range"), 0f, Loc.T("How far it strikes, in metres."));
            }
            float sight = em.HasComponent<LineOfSight>(b) ? em.GetComponentData<LineOfSight>(b).Radius : 0f;
            if (sight > 0f) Show(_stats[n++], true, "view_on", Number(sight), Loc.T("Sight"), 0f, Loc.T("How far it sees, in metres."));
            if (em.HasComponent<PopulationProvider>(b))
                Show(_stats[n++], true, "home", "+" + em.GetComponentData<PopulationProvider>(b).Amount, Loc.T("Housing"), 0f, Loc.T("How many people it gives a home."));
            BuildingIncome(em, b, out float supplies, out float iron, out float veilstone);
            Income(ref n, supplies, "Supplies");
            Income(ref n, iron, "Iron");
            Income(ref n, veilstone, "Veilstone");
            // What the road from here is worth to a caravan.
            if (n < 4 && Owner(em, b) == null && CaravanView.TryRoad(em, b, out float road, out int trip, out int perMinute, out int carts))
                Show(_stats[n++], true, "compass_1", Mathf.RoundToInt(road) + " m", Loc.T("Road"), 0f,
                    string.Format(Loc.T("The road to your Crossing. A caravan's trip on it pays {0}, about {1} a minute."), trip, perMinute)
                    + "\n" + string.Format(Loc.T("Caravans on this road: {0}"), carts));
            for (; n < 4; n++) Hide(_stats[n]);
            Armour(em, b, null);
        }

        private void Income(ref int n, float perMinute, string res)
        {
            if (perMinute < 0.5f || n >= 4) return;
            var s = _stats[n++];
            Show(s, true, null, "+" + Mathf.RoundToInt(perMinute), Loc.T(res), 0f, string.Format(Loc.T("What it brings in a minute: {0}."), Loc.T(res)));
            s.IconSkin.Show("res_" + res);
        }

        /// <summary>What a building pays in a minute, by resource. The capital also
        /// pays what its own territory yields.</summary>
        private static void BuildingIncome(EntityManager em, Entity b, out float supplies, out float iron, out float veilstone)
        {
            supplies = em.HasComponent<SuppliesIncome>(b) && CapitalIncome.Pays(em, b) ? em.GetComponentData<SuppliesIncome>(b).PerMinute : 0f;
            iron = em.HasComponent<IronIncome>(b) ? em.GetComponentData<IronIncome>(b).PerMinute : 0f;
            veilstone = em.HasComponent<VeilstoneIncome>(b) ? em.GetComponentData<VeilstoneIncome>(b).PerMinute : 0f;
            if (em.HasComponent<FarmTag>(b)) supplies += TheWaningBorder.Entities.Farm.SuppliesPerMinute(em, b);
            if (TheWaningBorder.UI.Data.FeraldisActions.CrewYield(em, b, out string res, out float crewed))
            {
                if (res == "Supplies") supplies += crewed;
                else if (res == "Iron") iron += crewed;
                else veilstone += crewed;
            }
            if (!em.HasComponent<HallTag>(b) || !em.HasComponent<Unity.Transforms.LocalTransform>(b)) return;
            var at = em.GetComponentData<Unity.Transforms.LocalTransform>(b).Position;
            int territory = TheWaningBorder.World.Regions.RegionMap.RegionAt(at.x, at.z);
            if (territory == TheWaningBorder.World.Regions.RegionMap.None) return;
            var owner = em.HasComponent<FactionTag>(b) ? em.GetComponentData<FactionTag>(b).Value : GameSettings.LocalPlayerFaction;
            var ty = TheWaningBorder.World.TerritoryIncomeSystem.ComputeYieldForDisplay(em, territory, owner);
            supplies += ty.Supplies;
            iron += ty.Iron;
            veilstone += ty.Veilstone;
        }

        // ── anything else: a resource node, a monument, a building out of sight ──

        private void Node(EntityManager em, Entity e, bool unseen)
        {
            _readyTarget = 0f;
            _ready.fillAmount = 0f;
            foreach (var a in _armour) Hide(a);
            foreach (var s in _stats) Hide(s);
            More(null, null);
            if (unseen)
            {
                Left(default);
                Say(Loc.T("This is how one of yours last saw it. It may have changed since."), null);
                return;
            }
            if (em.HasComponent<PlannedBuilding>(e))
            {
                Left(default);
                Say(Loc.T("Only you can see it. It becomes a site when a Worker breaks ground."),
                    Loc.T("Delete cancels it and gives back the whole price."));
                return;
            }
            var info = EntityInfoExtractor.GetDisplayInfo(e, em);
            Left(info);
            var lines = new List<string>(info.Description.Split('\n'));
            // Whose it is, and its level, stand under the name already.
            if (em.HasComponent<MonumentState>(e)) lines.RemoveAt(0);
            else if (em.HasComponent<CountingHouseState>(e)) lines.RemoveRange(0, 2);
            string last = lines.Count > 1 ? lines[lines.Count - 1] : null;
            if (last != null) lines.RemoveAt(lines.Count - 1);
            Say(string.Join(" ", lines), last);
        }

        private void Left(EntityDisplayInfo info)
        {
            bool on = info.HasResourceInfo && info.ResourceMax > 0;
            if (_leftRoot.activeSelf != on) _leftRoot.SetActive(on);
            if (!on) return;
            _leftBar.Colour(default, TheWaningBorder.UI.World.NodeReserveBars.ColourOf(info.ResourceTypeName));
            _leftBar.Value = (float)info.ResourceRemaining / info.ResourceMax;
            string text = info.ResourceRemaining + " / " + info.ResourceMax;
            if (_left.text != text) _left.text = text;
        }

        private void Say(string first, string second)
        {
            for (int i = 0; i < 2; i++)
            {
                string text = i == 0 ? first : second;
                bool on = !string.IsNullOrEmpty(text);
                if (_says[i].gameObject.activeSelf != on) _says[i].gameObject.SetActive(on);
                if (on && _says[i].text != text) _says[i].text = text;
            }
        }

        // ── one cell ──

        private void More(string name, string value)
        {
            bool on = name != null;
            if (_moreRoot.activeSelf != on) _moreRoot.SetActive(on);
            if (!on) return;
            if (_moreName.text != name) _moreName.text = name;
            // A sentence without a value takes the whole line.
            float w = value == null ? 172f : 110f;
            if (!Mathf.Approximately(_moreName.rectTransform.sizeDelta.x, w * Kit.U))
                _moreName.rectTransform.sizeDelta = new Vector2(w * Kit.U, _moreName.rectTransform.sizeDelta.y);
            if (_more.text != (value ?? "")) _more.text = value ?? "";
        }

        private static void Hide(Stat s) { if (s.Root.activeSelf) s.Root.SetActive(false); }

        private static void Show(Stat s, bool on, string icon, string value, string name, float change, string tip)
        {
            if (s.Root.activeSelf != on) s.Root.SetActive(on);
            if (!on) return;
            if (icon != null) s.IconSkin.Show(icon, true);
            if (s.Value.text != value) s.Value.text = value;
            if (s.Name.text != name) s.Name.text = name;
            s.Ink.Colour(change > 0.05f ? Ink.Good : change < -0.05f ? Ink.Bad : Ink.Text);
            if (tip != null) UITooltip.Bind(s.Root, tip);
        }

        private static void Value(Stat s, float v, float change)
        {
            string t = Number(v);
            if (s.Value.text != t) s.Value.text = t;
            s.Ink.Colour(change > 0.05f ? Ink.Good : change < -0.05f ? Ink.Bad : Ink.Text);
        }

        private static string Number(float v)
        {
            float r = Mathf.Round(v * 10f) / 10f;
            return r >= 100f || Mathf.Approximately(r, Mathf.Round(r))
                ? Mathf.RoundToInt(r).ToString()
                : r.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        private string TitleTip()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || _bound == Entity.Null) return null;
            var em = world.EntityManager;
            if (!em.Exists(_bound)) return null;
            string d = EntityInfoExtractor.GetDisplayInfo(_bound, em).Description;
            return string.IsNullOrEmpty(d) ? null : "<b>" + _title.text + "</b>\n" + Loc.T(d);
        }
    }
}
