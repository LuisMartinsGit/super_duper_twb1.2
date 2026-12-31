// ReligionPanelBinder.cs
// RELIGION in a match (docs/Design/Religion_Menu.md). Three things, one state:
//
//   ReligionPanelBinder.Menu.cs    the menu on the right edge (R): in words, what
//                                  the next point does, what every sect brings
//                                  next and in how many points, what can be done
//                                  now. It TRACKS; it casts nothing.
//   ReligionPanelBinder.CastBar.cs the column on the left edge, always there:
//                                  one row a sect, its powers to CAST.
//   ReligionPanelBinder.Choice.cs  the choice of a sect, a window of its own.
//
// This file: what they share - the state of the faction's religion, the clicks,
// the hotkeys and the tooltips. Every purchase and cast goes through
// CommandRouter, which re-validates on every lockstep peer; the menu only
// decides what to offer and what to say.
//
// LOCKED IN AGE 0 (2026-11-18): while the player's faction has no culture the
// tab on the right edge stands dimmed, and neither it nor R opens anything.
// From Age 1 it opens once the player has FINISHED a Temple of Ridan, and stays
// once a sect is adopted.
//
// Hotkeys: R shows / hides the menu, F1-F6 cast the first power of that row,
// Shift+F1-F6 the second, Ctrl+F1-F6 the strongest (digits are control groups,
// so the rows use the F keys).

using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Sects;
using TheWaningBorder.UI.Skin;
using TheWaningBorder.UI.World;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ReligionPanelBinder : MonoBehaviour
    {
        private const float RefreshInterval = 0.25f;

        // ── Cached queries (never CreateEntityQuery on a repeating path) ────
        static readonly ComponentType[] QT_Buildings =
            { ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>() };
        static CachedEntityQuery QC_Buildings;
        static readonly ComponentType[] QT_Heroes =
            { ComponentType.ReadOnly<SectHeroTag>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<UnitTypeId>() };
        static CachedEntityQuery QC_Heroes;
        static readonly ComponentType[] QT_Temples =
            { ComponentType.ReadOnly<TempleOfRidanTag>(), ComponentType.ReadOnly<FactionTag>() };
        static CachedEntityQuery QC_Temples;

        // ── State ─────────────────────────────────────────────────────────
        private float _timer;
        /// <summary>The player wants the menu open (it slides out otherwise).</summary>
        private bool _shown = true;
        /// <summary>The faction is still in Age 0: the tab shows, locked.</summary>
        private bool _ageLocked;
        /// <summary>Age 1 or later, but no standing Temple and no sect
        /// adopted: the tab stands locked too (developer, 2026-11-18).</summary>
        private bool _templeLocked;
        /// <summary>Slide the menu open the first time it unlocks after Age 0.</summary>
        private bool _openOnUnlock;

        private EntityManager _em;
        private Faction _faction;
        private bool _templeStanding, _hasTemple;
        private bool _unlocked;   // a Temple has been finished (see Refresh)
        private Entity _temple;
        private int _rpBalance;
        private SectAdoptionState _state;
        private bool _hasState;
        private readonly string[] _rowSect = new string[SectConfig.MaxAdoptedSects];
        /// <summary>How many of the rows hold a sect.</summary>
        private int _adopted;
        private readonly HashSet<string> _hadBuilding = new HashSet<string>();

        private static ReligionPanelBinder _instance;

        // ── Unity ─────────────────────────────────────────────────────────

        private void Awake()
        {
            _instance = this;
            BuildCastBar();
            BuildMenu();
            BuildTab();
            BuildChoice();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            HandleHotkeys();
            AnimateSlide();
            UpdateCastBar();

            _timer += Time.unscaledDeltaTime;
            if (_timer < RefreshInterval) return;
            _timer = 0f;
            Refresh();
        }

        private void SetShown(bool shown)
        {
            if (shown != _shown) TheWaningBorder.Audio.GameSounds.Play(shown ? TheWaningBorder.Audio.Sfx.UiOpen : TheWaningBorder.Audio.Sfx.UiCancel);
            _shown = shown;
            if (!shown) CloseChoice();
        }

        // ── Refresh ───────────────────────────────────────────────────────

        private bool TryWorld()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return false;
            _em = world.EntityManager;
            _faction = GameSettings.LocalPlayerFaction;
            return true;
        }

        private void Refresh()
        {
            bool live = TryWorld() && !GameSettings.IsSpectating;
            if (live)
            {
                _hasTemple = TryGetTemple(out _temple);
                _templeStanding = SectQuery.HasStandingTemple(_em, _faction);
                _hasState = SectQuery.TryGetAdoptionState(_em, _faction, out _state);
            }
            _ageLocked = live && CultureConfig.GetCompletedCulture(_em, _faction) == Cultures.None;
            _unlocked = live && !_ageLocked && (_templeStanding || AnyAdopted());
            _templeLocked = live && !_ageLocked && !_unlocked;
            if (!_unlocked)
            {
                CloseChoice();
                HideCastBar();
                if (_ageLocked || _templeLocked)
                {
                    // It opens by itself the moment it can be used.
                    _shown = false;
                    _openOnUnlock = true;
                }
                RefreshMenu();
                return;
            }
            if (_openOnUnlock) { _openOnUnlock = false; _shown = true; }

            _rpBalance = FactionReligionPointsHelper.GetBalance(_em, _faction);
            // One row an adopted sect, in the table's order: the row is the F key.
            int r = 0;
            for (int i = 0; i < SectConfig.SectCount && _hasState; i++)
                if (_state.Get(i).IsAdopted && r < _rowSect.Length) _rowSect[r++] = SectConfig.IdAt(i);
            _adopted = r;
            for (; r < _rowSect.Length; r++) _rowSect[r] = null;

            RefreshMenu();
            RefreshChoice();
            RefreshCastBar();
        }

        private bool AnyAdopted() => _hasState && _state.AdoptedCount() > 0;

        /// <summary>Sects whose ladder still has steps: a point earned is shared
        /// by these, in equal parts (SectProgression.OnEarned).</summary>
        private int Growing()
        {
            int n = 0;
            for (int i = 0; i < _adopted; i++)
                if (!SectProgression.IsFinished(_state.Get(SectConfig.IndexOf(_rowSect[i])))) n++;
            return n;
        }

        /// <summary>Points the player must still EARN before this sect takes its
        /// next step, at the present sharing.</summary>
        private static int PointsToNextStep(in PerSectState sect, int growing, out int step)
        {
            SectProgression.StepProgress(sect, out step);
            if (step == 0) return 0;
            int rest = SectProgression.Threshold(step) - sect.Progress;
            return Mathf.Max(1, Mathf.CeilToInt(rest * Mathf.Max(1, growing) / (float)SectProgression.UnitsPerPoint));
        }

        /// <summary>The power a step of the ladder brings; 0 for a level.</summary>
        private static int SlotOfStep(int step) => step == 1 ? 1 : step == 2 ? 2 : step == 4 ? 3 : 0;

        private static string HotkeyLabel(int rowIndex, int slot)
            => (slot == 2 ? Loc.T("Shift") + " " : slot == 3 ? Loc.T("Ctrl") + " " : "") + "F" + (rowIndex + 1);

        private static string CostShort(Cost c)
        {
            var parts = new List<string>(4);
            if (c.Supplies > 0) parts.Add(c.Supplies + " S");
            if (c.Iron > 0) parts.Add(c.Iron + " I");
            if (c.Veilstone > 0) parts.Add(c.Veilstone + " V");
            return parts.Count == 0 ? "—" : string.Join(" · ", parts);
        }

        private string TitheLine()
            => string.Format(Loc.T("Buy 1 Religion Point for {0}."), CostShort(FactionReligionPointsHelper.TitheCost(_em, _faction)));

        // ── The sect building and hero chips ───────────────────────────────

        private enum SiteState : byte { None, Planned, Building, Standing, Destroyed }

        private SiteState BuildingState(string sectId, out Entity building, out float progress)
        {
            building = Entity.Null;
            progress = 0f;
            string id = SectConfig.BuildingIdFor(sectId);
            if (id == null) return SiteState.None;
            SiteState best = SiteState.None;
            var q = QC_Buildings.Get(_em, QT_Buildings);
            using (var ents = q.ToEntityArray(Allocator.Temp))
            using (var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp))
            {
                for (int i = 0; i < ents.Length; i++)
                {
                    if (facs[i].Value != _faction) continue;
                    if (BuildCosts.IdFromEntity(_em, ents[i]) != id) continue;
                    if (_em.HasComponent<Health>(ents[i]) && _em.GetComponentData<Health>(ents[i]).Value <= 0) continue;
                    if (_em.HasComponent<UnderConstruction>(ents[i]))
                    {
                        var uc = _em.GetComponentData<UnderConstruction>(ents[i]);
                        progress = uc.Total > 0f ? uc.Progress / uc.Total : 0f;
                        building = ents[i];
                        best = SiteState.Building;
                    }
                    else { building = ents[i]; best = SiteState.Standing; break; }
                }
            }
            if (best == SiteState.None && TheWaningBorder.Entities.PlannedBuildings.CountOf(_em, _faction, id) > 0)
                best = SiteState.Planned;
            if (best == SiteState.Standing || best == SiteState.Building) _hadBuilding.Add(sectId);
            else if (best == SiteState.None && _hadBuilding.Contains(sectId)) best = SiteState.Destroyed;
            return best;
        }

        /// <summary>The sect building's state, its unit count and its research, in one line (tooltip).</summary>
        private string BuildingCaption(string sectId)
        {
            var st = BuildingState(sectId, out _, out float progress);
            string unit = SectConfig.UnitIdFor(sectId);
            int units = unit != null ? SectHeroes.CountLiveOrQueued(_em, _faction, unit, 999) : 0;
            string unitName = unit != null && TechCatalog.TryGetUnit(unit, out var ud) ? Loc.T(ud.name) : "?";
            string bName = SectConfig.BuildingIdFor(sectId) is string bid && TechCatalog.TryGetBuilding(bid, out var bd) ? Loc.T(bd.name) : null;
            string research = ResearchIdFor(sectId);
            bool researched = research != null && FactionResearchState.Instance != null
                              && FactionResearchState.Instance.HasResearched(_faction, research);
            string stateWord = st switch
            {
                SiteState.Standing => bName,
                SiteState.Building => bName + " " + Mathf.RoundToInt(progress * 100f) + "%",
                SiteState.Planned => bName + " " + Loc.T("planned"),
                SiteState.Destroyed => Warn + bName + " " + Loc.T("destroyed") + "</color>",
                _ => bName != null ? bName + " " + Loc.T("not built") : null,
            };
            string limitText = SectHeroes.SectIdForLimitedUnit(unit) != null ? units + "/" + SectConfig.SectUnitLimit : units.ToString();
            return (stateWord != null ? stateWord + " · " : "") + unitName + " " + limitText
                + (research != null ? " · " + ResearchName(research) + (researched ? " (" + Loc.T("researched") + ")" : "") : "");
        }

        private Entity FindHero(string heroId, out int level)
        {
            level = 0;
            var id = new FixedString64Bytes(heroId);
            var q = QC_Heroes.Get(_em, QT_Heroes);
            using var ents = q.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (_em.GetComponentData<FactionTag>(ents[i]).Value != _faction) continue;
                if (_em.GetComponentData<UnitTypeId>(ents[i]).Value != id) continue;
                if (_em.HasComponent<Health>(ents[i]) && _em.GetComponentData<Health>(ents[i]).Value <= 0) continue;
                level = _em.HasComponent<HeroLevel>(ents[i]) ? _em.GetComponentData<HeroLevel>(ents[i]).Value : 1;
                return ents[i];
            }
            return Entity.Null;
        }

        private static string ResearchIdFor(string sectId)
        {
            string b = SectConfig.BuildingIdFor(sectId);
            if (b == null || !TechCatalog.TryGetBuilding(b, out var def) || def.research == null || def.research.Length == 0)
                return null;
            return def.research[0];
        }

        private static string ResearchName(string techId)
            => TechCatalog.TryGetTechnology(techId, out var t) && !string.IsNullOrEmpty(t.name) ? Loc.T(t.name) : techId;

        // ── Clicks ─────────────────────────────────────────────────────────
        private void BeginCast(string sectId, int slot)
        {
            if (!TryWorld()) return;
            if (!_templeStanding) { PlayerNotificationSystem.NotifyError(Loc.T("Rebuild the Temple to cast sect powers")); return; }
            if (!SectActivePowerHelper.CanFire(_em, _faction, sectId, slot))
            {
                PlayerNotificationSystem.Notify(Loc.T("Not ready yet"));
                return;
            }
            var spec = SectActivePowerHelper.CurrentSpec(_em, _faction, sectId, slot, out _);
            var faction = _faction;
            if (SectActivePowerHelper.IsUntargeted(spec.Kind))
            {
                float3 at = _hasTemple && _em.Exists(_temple) ? _em.GetComponentData<LocalTransform>(_temple).Position : float3.zero;
                CommandRouter.IssueSectPower(_em, faction, sectId, slot, at);
                return;
            }
            // A SINGLE-TARGET power is cast ON the unit or building itself:
            // the player clicks it, and the ground or the wrong kind is refused
            // before anything is spent. Fire re-runs the same CheckTarget on
            // every peer before the cooldown (docs/Design/Spells.md §6).
            if (spec.Target != TheWaningBorder.Abilities.CastTargetKind.None)
            {
                var kind = spec.Kind;
                var targetKind = spec.Target;
                EntityTargeting.Begin(targetKind,
                    // CheckTargetInSight: an enemy the caster cannot see is
                    // refused, exactly as Fire refuses it (Spells.md §6.1).
                    (em, target) => SectActivePowerHelper.CheckTargetInSight(em, faction, kind, targetKind, target, out var why)
                        ? null : TheWaningBorder.Abilities.CastTargetRules.Describe(why, targetKind),
                    target =>
                    {
                        var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                        if (w == null || !w.IsCreated) return;
                        var em = w.EntityManager;
                        if (!em.Exists(target)) return;
                        CommandRouter.IssueSectPower(em, faction, sectId, slot,
                            em.GetComponentData<LocalTransform>(target).Position,
                            CommandSource.LocalPlayer, target);
                    });
                return;
            }

            // Fortify / Plenty raise a building: placed like one
            // (ReligionPanelBinder.Placement.cs, Build_Grid.md).
            if (TryBeginRaisedPlacement(sectId, slot, spec, faction)) return;

            float radius = spec.Radius > 0f ? spec.Radius : SectRadii.Small;
            var aimKind = spec.Kind;
            GroundTargeting.Begin(radius, new Color(0.96f, 0.77f, 0.32f, 0.85f), target =>
            {
                var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                if (w == null || !w.IsCreated) return;
                CommandRouter.IssueSectPower(w.EntityManager, faction, sectId, slot, target);
            },
            // The centre must be in the caster's sight (Spells.md §6.1): the
            // ring reads the simulation's own test, so red here is exactly
            // what Fire would refuse.
            point =>
            {
                var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
                if (w == null || !w.IsCreated) return null;
                return SectActivePowerHelper.AimInSight(w.EntityManager, faction, aimKind, point)
                    ? null
                    : TheWaningBorder.Abilities.CastTargetRules.Describe(
                        TheWaningBorder.Abilities.CastTargetRefusal.NotInSight,
                        TheWaningBorder.Abilities.CastTargetKind.None);
            });
            // Revive is aimed by where the dead lie.
            if (aimKind == SectActivePowerKind.Revive) FallenMap.WhileAiming(faction);
        }

        private void ClickBuilding(int rowIndex)
        {
            string sectId = _rowSect[rowIndex];
            if (sectId == null || !TryWorld()) return;
            var st = BuildingState(sectId, out var building, out _);
            if (st == SiteState.Standing || st == SiteState.Building)
            {
                Select(building);
                return;
            }
            if (!_templeStanding) { PlayerNotificationSystem.NotifyError(Loc.T("Sect buildings need a standing Temple of Ridan")); return; }
            string id = SectConfig.BuildingIdFor(sectId);
            if (id != null) WorkerCommandPanel.TriggerBuildingPlacement(id);
        }

        private void ClickHero(int rowIndex)
        {
            string sectId = _rowSect[rowIndex];
            string hero = sectId != null ? SectConfig.HeroIdFor(sectId) : null;
            if (hero == null || !TryWorld()) return;
            var live = FindHero(hero, out _);
            if (live != Entity.Null) { Select(live); return; }
            // Recruited at the sect building: select it so its roster shows.
            var st = BuildingState(sectId, out var building, out _);
            if (st == SiteState.Standing) { Select(building); return; }
            PlayerNotificationSystem.NotifyError(string.Format(Loc.T("Raise the {0} first"),
                TechCatalog.TryGetBuilding(SectConfig.BuildingIdFor(sectId), out var bd) ? bd.name : Loc.T("sect building")));
        }

        private void FocusSectBuilding(int rowIndex)
        {
            string sectId = _rowSect[rowIndex];
            if (sectId == null || !TryWorld()) return;
            if (BuildingState(sectId, out var b, out _) is SiteState s && (s == SiteState.Standing || s == SiteState.Building))
                Select(b);
        }

        private void GoToTemple()
        {
            if (!TryWorld() || !TryGetTemple(out var t)) return;
            Select(t);
        }

        private void Select(Entity e)
        {
            if (e == Entity.Null || !_em.Exists(e)) return;
            TheWaningBorder.Input.SelectionSystem.ClearSelection();
            TheWaningBorder.Input.SelectionSystem.AddToSelection(e);
            if (_em.HasComponent<LocalTransform>(e))
                TheWaningBorder.CameraRig.CameraController.FocusOn(_em.GetComponentData<LocalTransform>(e).Position);
        }

        /// <summary>
        /// The banner's Rebuild: a fallen Temple is built again only on its
        /// rubble, from the button over it (decision 69) — so the camera goes
        /// there and the player is told how. With no rubble (none ever
        /// finished), the ordinary placement.
        /// </summary>
        private void RebuildTemple()
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w != null && w.IsCreated
                && TheWaningBorder.Entities.KeystoneRubbles.TryFind(w.EntityManager, _faction,
                       TheWaningBorder.Entities.KeystoneRubbles.TempleId, out float3 at, out _))
            {
                TheWaningBorder.CameraRig.CameraController.FocusOn(at);
                PlayerNotificationSystem.Notify(Loc.T("Select Workers and use the button over the Temple's rubble to rebuild it."));
                return;
            }
            WorkerCommandPanel.TriggerBuildingPlacement("TempleOfRidan");
        }

        // ── Hotkeys ────────────────────────────────────────────────────────
        private void HandleHotkeys()
        {
            if (GameSettings.IsSpectating) return;
            if (UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null
                && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.GetComponent<TMP_InputField>() != null)
                return;
            if (!_unlocked)
            {
                // R in Age 0 says why nothing opens.
                if ((_ageLocked || _templeLocked) && TheWaningBorder.Input.KeyBindings.Down(TheWaningBorder.Input.KeyAction.ReligionMenu))
                    PlayerNotificationSystem.Notify(_ageLocked
                        ? Loc.T("Religion unlocks in Age 1.")
                        : Loc.T("Build a Temple of Ridan to unlock religion."));
                return;
            }
            if (TheWaningBorder.Input.KeyBindings.Down(TheWaningBorder.Input.KeyAction.ReligionMenu)) SetShown(!_shown);
            bool shift = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
            bool ctrl = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl);
            for (int i = 0; i < SectConfig.MaxAdoptedSects; i++)
            {
                if (!UnityEngine.Input.GetKeyDown(KeyCode.F1 + i)) continue;
                string sectId = _rowSect[i];
                if (sectId == null) return;
                int slot = ctrl ? 3 : shift ? 2 : 1;
                if (TryWorld() && SectActivePowerHelper.IsSlotUnlocked(_em, _faction, sectId, slot))
                    BeginCast(sectId, slot);
                return;
            }
        }

        // Colours inside a text: those of the look that is on.
        private static string Tag(Ink ink) => SkinText.Tag(ink);
        private static string Dim => Tag(Ink.Dim);
        private static string Accent => Tag(Ink.Accent);
        private static string Warn => Tag(Ink.Bad);

        private static string PowerRank(int slot)
            => slot == 1 ? Loc.T("First power") : slot == 2 ? Loc.T("Second power") : Loc.T("Strongest power");

        // ── Tooltips ───────────────────────────────────────────────────────
        private string SectTooltip(int rowIndex)
        {
            string sectId = _rowSect[rowIndex];
            if (sectId == null) return "";
            return "<b>" + Loc.T("Sect of") + " " + SectInfo.ShortName(sectId) + "</b>\n" + SectInfo.Lore(sectId)
                 + "\n\n" + SectInfo.PassiveDescription(sectId);
        }

        private string LevelTooltip(int rowIndex)
        {
            string sectId = _rowSect[rowIndex];
            if (sectId == null || !TryWorld()) return "";
            int level = SectQuery.PowerLevelOf(_em, _faction, sectId);
            string s = string.Format(Loc.T("Sect level {0}. Every unlocked power of the sect is cast at this level."), SectInfo.Roman(level));
            if (SetPassives.ActiveSet(_em, _faction) == SectSet.Concord)
                s += "\n" + Loc.T("Concord: cast one level higher, up to III.");
            return s;
        }

        private string PowerTooltip(int rowIndex, int slot)
        {
            string sectId = _rowSect[rowIndex];
            if (sectId == null || !TryWorld()) return "";
            var spec = SectActivePowerHelper.CurrentSpec(_em, _faction, sectId, slot, out int level);
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(spec.Name != null ? Loc.T(spec.Name) : "?").Append("</b>  " + Dim)
              .Append(PowerRank(slot)).Append(" · ").Append(SectInfo.ShortName(sectId))
              .Append(" · ").Append(Loc.T("Level")).Append(' ').Append(SectInfo.Roman(level)).Append("</color>\n");
            if (spec.Description != null) sb.Append(Loc.T(spec.Description)).Append('\n');
            sb.Append(Dim).Append(Loc.T("Reach")).Append(": ").Append(SectRadii.Label(spec))
              .Append("   ").Append(Loc.T("Cooldown")).Append(": ")
              .Append(Mathf.RoundToInt(SectActivePowerHelper.EffectiveCooldown(_em, _faction, sectId, spec.Cooldown))).Append("s   ")
              .Append(Loc.T("Cast")).Append(": ").Append(SectActivePowerHelper.WindupFor(spec.Kind).ToString("0.#")).Append("s</color>");
            if (!SectActivePowerHelper.IsSlotUnlocked(_em, _faction, sectId, slot))
                sb.Append("\n" + Accent).Append(Loc.T("Not yet. It comes by itself with the points you earn.")).Append("</color>");
            else
                sb.Append("\n" + Accent).Append(HotkeyLabel(rowIndex, slot)).Append("</color>  " + Dim)
                  .Append(Loc.T("cast from the column on the left")).Append("</color>");
            return sb.ToString();
        }

        private string BuildingTooltip(int rowIndex)
        {
            string sectId = _rowSect[rowIndex];
            if (sectId == null) return "";
            string s = SectInfo.BuildingDescription(sectId);
            string unit = SectInfo.SectUnitText(sectId);
            string research = SectInfo.ResearchText(sectId);
            if (unit != null) s += "\n\n" + unit;
            if (research != null) s += "\n" + research;
            if (TryWorld()) s += "\n\n" + Dim + BuildingCaption(sectId) + "</color>";
            if (!_templeStanding) s += "\n" + Warn + Loc.T("Needs a standing Temple to build or rebuild.") + "</color>";
            return s;
        }

        private string HeroTooltip(int rowIndex)
        {
            string sectId = _rowSect[rowIndex];
            if (sectId == null) return "";
            string text = SectInfo.HeroText(sectId) ?? "";
            int rp = TryWorld() ? SectHeroes.RpDue(_em, _faction, sectId) : 0;
            if (_hasState && _state.Get(SectConfig.IndexOf(sectId)).PowerLevel < 2)
                text += "\n" + Accent + Loc.T("The hero comes with level II.") + "</color>";
            return text + "\n" + Dim + (rp > 0
                ? string.Format(Loc.T("Recruit at the sect building: {0} RP + resources. Unique."), rp)
                : Loc.T("Revive at the sect building for its resources. Unique.")) + "</color>";
        }

        // ── Lookups ────────────────────────────────────────────────────────
        private bool TryGetTemple(out Entity temple)
        {
            temple = Entity.Null;
            var q = QC_Temples.Get(_em, QT_Temples);
            using var ents = q.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
                if (_em.GetComponentData<FactionTag>(ents[i]).Value == _faction)
                { temple = ents[i]; return true; }
            return false;
        }
    }
}
