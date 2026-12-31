// SelectionSystem.cs
// Handles entity selection (click, double-click, and box select)
// Part of: Input/

using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using Unity.Collections;
using EntityWorld = Unity.Entities.World;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.World;
using TheWaningBorder.UI.Data;
using TheWaningBorder.World.FogOfWar;
using TheWaningBorder.World.Terrain;

using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
namespace TheWaningBorder.Input
{
    /// <summary>
    /// Manages entity selection for the local player.
    /// Supports single-click, double-click (select all of same type), and drag box selection.
    /// Double-click selects all on-screen units identical to the clicked one (same unit type).
    /// Ctrl+double-click selects all units of that type map-wide.
    ///
    /// Static access: SelectionSystem.CurrentSelection
    /// </summary>
    public class SelectionSystem : MonoBehaviour
    {
        #region Configuration

        [SerializeField] private LayerMask clickMask = ~0;
        [SerializeField] private float minDragSize = 4f; // Minimum pixels for box select


        #endregion

        #region Static Access

        private static SelectionSystem _instance;

        /// <summary>
        /// Currently selected entities (owned by local player).
        /// </summary>
        public static List<Entity> CurrentSelection => _instance?._selection;

        /// <summary>
        /// Clear the current selection.
        /// </summary>
        public static void ClearSelection()
        {
            _instance?._selection.Clear();
        }

        /// <summary>
        /// Remove dead/destroyed entities from selection.
        /// </summary>
        public static void CleanSelection()
        {
            _instance?.CleanSelectionInternal();
        }

        /// <summary>
        /// Add an entity to the selection.
        /// </summary>
        public static void AddToSelection(Entity entity)
        {
            if (_instance != null && !_instance._selection.Contains(entity))
                _instance._selection.Add(entity);
        }

        /// <summary>
        /// Select the player's Litharch nearest the middle of the view. If it
        /// is off screen the camera goes to it.
        /// </summary>
        public static void SelectNearestLitharch()
        {
            if (_instance != null) _instance.SelectNearestLitharchInternal();
        }

        /// <summary>
        /// Select every military unit the player owns, anywhere on the map:
        /// every unit that can attack and is not a Worker or a Litharch.
        /// </summary>
        public static void SelectAllMilitary()
        {
            if (_instance != null) _instance.SelectAllMilitaryInternal();
        }

        /// <summary>
        /// Remove an entity from the selection.
        /// </summary>
        public static void RemoveFromSelection(Entity entity)
        {
            _instance?._selection.Remove(entity);
        }

        #endregion

        #region State

        private EntityWorld _world;
        private EntityManager _em;

        // Cached queries — CreateEntityQuery here leaked one query into the
        // world's registry on EVERY double-click (SelectAllOfType) and EVERY
        // box-select drag, which is the decay pattern Core/CachedEntityQuery
        // was written to kill.
        private static readonly ComponentType[] UnitSelectQueryTypes =
        {
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<UnitTag>(),
        };
        private static readonly ComponentType[] AnySelectQueryTypes =
        {
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        private TheWaningBorder.Core.CachedEntityQuery _unitSelectQuery;

        private static readonly ComponentType[] BuildingSelectQueryTypes =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<DisplayName>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        private TheWaningBorder.Core.CachedEntityQuery _buildingSelectQuery;
        private TheWaningBorder.Core.CachedEntityQuery _anySelectQuery;
        private readonly List<Entity> _selection = new();

        // Drag-select state (screen space, origin = bottom-left)
        private Vector3 _dragStartScreen;
        private bool _isDragging;
        private Rect _dragScreenRect;

        /// <summary>
        /// The drag rectangle in SCREEN space, and whether it is live. Published
        /// for SelectionBoxBinder to draw; this class no longer draws anything.
        /// </summary>
        public static Rect DragRect { get; private set; }
        public static bool DragActive { get; private set; }

        // GUI textures

        // Double-click detection

        private SelectionSystemConfig _cfg;
        private SelectionSystemConfig Cfg
            => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<SelectionSystemConfig>());
        private float _lastClickTime = -1f;
        // Units double-click by their TYPE ID ("Alanthor_Spearman"): identical
        // units, not every unit of the same broad class (2026-11-29).
        private Unity.Collections.FixedString64Bytes _lastClickedUnitType;
        private bool _lastClickWasUnit;
        // Buildings double-click by TYPE NAME, not by UnitClass — they have no
        // class, and DisplayName is stamped from the building id by
        // BuildingFactory.MakeDisplayName, so it is the same string for every
        // instance of a type and different for every type.
        private Unity.Collections.FixedString64Bytes _lastClickedBuilding;
        private bool _lastClickWasBuilding;

        #endregion

        #region Lifecycle

        void Awake()
        {
            // Publish the selection list DOWNWARD once. _selection is a
            // readonly List mutated in place, so the reference stays valid
            // for the life of the instance -- in-world displays can read it
            // without naming the input layer. Publishing from the property
            // getter instead would only work while something else happened
            // to be calling it.
            TheWaningBorder.Core.PresentationState.Selection = _selection;
            _instance = this;

            _world = EntityWorld.DefaultGameObjectInjectionWorld;
            _em = _world.EntityManager;

            // Create textures for selection box
        }

        void OnDestroy()
        {
            _instance = null;
        }

        void Update()
        {
            // Observer perspective: the view faction follows the selection's
            // owner every frame (null with nothing selected = see everything).
            // Runs even while selection input is UI-blocked so the view never
            // lapses while mousing over the HUD.
            UpdateObserverViewFaction();

            // Block selection during UI interactions
            if (ShouldBlockSelection())
            {
                _isDragging = false;
                DragActive = false;
                return;
            }

            CleanSelectionInternal();
            HandleSelection();
        }

        #endregion

        #region Input Blocking

        private bool ShouldBlockSelection()
        {
            // Block if suppressed by GUI
            if (WorkerCommandPanel.SuppressClicksThisFrame)
                return true;

            // Final game UI (uGUI): standard EventSystem hover check covers
            // every authored panel, current and future. It only stops a drag
            // from STARTING on the UI: a box already being dragged keeps
            // tracking when the cursor crosses a panel and completes on
            // release, instead of being dropped with its rectangle left
            // drawn on screen.
            if (!_isDragging
                && UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return true;

            // Old IMGUI panel guards (EntityInfoPanel / EntityActionPanel /
            // SpellPanel / CultureChoicePopup) removed with the old UI
            // (2026-07-17); the EventSystem check above covers the final uGUI.

            // Block during building placement
            if (TheWaningBorder.Core.PresentationState.PlacingBuilding)
                return true;

            // Block while a spell is aimed, and for the press that cast it:
            // the click that picks a spell's target must not also select it
            // (docs/Design/Spells.md §6).
            if (AimingInput.HoldsPointer)
                return true;

            return false;
        }

        #endregion

        #region Selection Handling

        private void HandleSelection()
        {
            // Start drag on left mouse down
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                _isDragging = true;
                _dragStartScreen = UnityEngine.Input.mousePosition;
                _dragScreenRect = new Rect(_dragStartScreen.x, _dragStartScreen.y, 0, 0);
                DragRect = _dragScreenRect;
                DragActive = false;
            }

            // A release this component never saw (focus lost mid-drag):
            // drop the box rather than leave it stuck to the cursor.
            if (_isDragging && !UnityEngine.Input.GetMouseButton(0)
                && !UnityEngine.Input.GetMouseButtonUp(0))
            {
                _isDragging = false;
                DragActive = false;
            }

            // Update drag rect while dragging
            if (_isDragging)
            {
                _dragScreenRect = MakeScreenRect(_dragStartScreen, UnityEngine.Input.mousePosition);
                DragRect = _dragScreenRect;
                DragActive = _isDragging
                    && (_dragScreenRect.width > minDragSize || _dragScreenRect.height > minDragSize);
            }

            // Complete selection on left mouse up
            if (_isDragging && UnityEngine.Input.GetMouseButtonUp(0))
            {
                _isDragging = false;
                DragActive = false;

                // Small drag = click select, large drag = box select
                if (_dragScreenRect.width < minDragSize || _dragScreenRect.height < minDragSize)
                {
                    ClickSelect();
                }
                else
                {
                    BoxSelect(_dragScreenRect);
                }
                PlaySelectionSound();
            }
        }

        /// <summary>The sound of what was just selected (docs/Design/Sound_Effects.md):
        /// one unit answers by its kind, several as a group, a building with a
        /// click. Nothing for an empty click or somebody else's things.</summary>
        private void PlaySelectionSound()
        {
            if (_selection.Count == 0) return;
            var first = _selection[0];
            if (!_em.Exists(first) || !IsOwnedByPlayer(first)) return;

            var sound = TheWaningBorder.Audio.Sfx.UiClick;
            if (_em.HasComponent<UnitTag>(first))
            {
                uint mask = _em.HasComponent<UnitTagsData>(first)
                    ? _em.GetComponentData<UnitTagsData>(first).Mask : 0u;
                if (_selection.Count > 1) sound = TheWaningBorder.Audio.Sfx.SelectGroup;
                else if ((mask & (uint)UnitTagBits.Worker) != 0) sound = TheWaningBorder.Audio.Sfx.SelectWorker;
                else if ((mask & (uint)UnitTagBits.Religious) != 0) sound = TheWaningBorder.Audio.Sfx.SelectCaster;
                else if ((mask & (uint)UnitTagBits.Cavalry) != 0) sound = TheWaningBorder.Audio.Sfx.SelectCavalry;
                else if ((mask & (uint)UnitTagBits.Ranged) != 0) sound = TheWaningBorder.Audio.Sfx.SelectArcher;
                else sound = TheWaningBorder.Audio.Sfx.SelectInfantry;
            }
            TheWaningBorder.Audio.GameSounds.Play(sound);
        }

        #endregion

        #region Click Selection

        private System.Func<Entity, bool> _isBalloon;

        private void ClickSelect()
        {
            // A scouting balloon cannot be selected: the click is for what is below it.
            var e = ScreenPick.EntityUnderMouse(clickMask, _em, _isBalloon ??= x => _em.HasComponent<ScoutBalloon>(x));
            float now = Time.time;

            // Check for double-click on a unit of the same type
            bool dblClickSelectable = (e != Entity.Null && _em.Exists(e))
                && IsSelectableByPlayer(e);
            if (dblClickSelectable && _em.HasComponent<UnitTag>(e) && IsOwnedByPlayer(e))
            {
                var clickedType = UnitTypeOf(e);

                if (_lastClickWasUnit
                    && clickedType.Equals(_lastClickedUnitType)
                    && (now - _lastClickTime) < Cfg.doubleClickThreshold)
                {
                    // Double-click detected: select all identical units
                    bool mapWide = UnityEngine.Input.GetKey(KeyCode.LeftControl)
                                || UnityEngine.Input.GetKey(KeyCode.RightControl);
                    SelectAllOfType(clickedType, mapWide);

                    // Reset so a third click doesn't re-trigger
                    _lastClickWasUnit = false;
                    _lastClickWasBuilding = false;
                    _lastClickTime = -1f;
                    return;
                }

                // Record this click for potential double-click
                _lastClickTime = now;
                _lastClickedUnitType = clickedType;
                _lastClickWasUnit = true;
                _lastClickWasBuilding = false;
            }
            // Buildings get the same gesture (2026-09-07): double-clicking one
            // selects every building of that type, which is what makes a
            // train or upgrade order reach the whole set at once.
            else if (dblClickSelectable && _em.HasComponent<BuildingTag>(e)
                     && _em.HasComponent<DisplayName>(e) && IsOwnedByPlayer(e))
            {
                var clickedName = _em.GetComponentData<DisplayName>(e).Value;

                if (_lastClickWasBuilding
                    && clickedName.Equals(_lastClickedBuilding)
                    && (now - _lastClickTime) < Cfg.doubleClickThreshold)
                {
                    bool mapWide = UnityEngine.Input.GetKey(KeyCode.LeftControl)
                                || UnityEngine.Input.GetKey(KeyCode.RightControl);
                    SelectAllBuildingsOfType(clickedName, mapWide);

                    _lastClickWasBuilding = false;
                    _lastClickTime = -1f;
                    return;
                }

                _lastClickTime = now;
                _lastClickedBuilding = clickedName;
                _lastClickWasBuilding = true;
                _lastClickWasUnit = false;
            }
            else
            {
                // Clicked something that isn't an owned unit or building —
                // reset tracking
                _lastClickWasUnit = false;
                _lastClickWasBuilding = false;
                _lastClickTime = -1f;
            }

            // Normal single-click selection
            _selection.Clear();

            bool selectable = (e != Entity.Null && _em.Exists(e)) && IsSelectableByPlayer(e);
            if (selectable)
                _selection.Add(e);
        }

        #endregion

        #region Double-click Select All of Type

        /// <summary>
        /// Selects every player-owned building whose DisplayName matches —
        /// i.e. every building of the double-clicked TYPE. On-screen only
        /// unless <paramref name="mapWide"/> (Ctrl), matching the unit gesture.
        /// </summary>
        private void SelectAllBuildingsOfType(Unity.Collections.FixedString64Bytes typeName, bool mapWide)
        {
            var cam = TheWaningBorder.Core.PresentationState.GameplayCamera;
            if (!cam && !mapWide) return;

            _selection.Clear();

            var query = _buildingSelectQuery.Get(_em, BuildingSelectQueryTypes);
            using var ents = query.ToEntityArray(Allocator.Temp);

            float screenW = Screen.width;
            float screenH = Screen.height;

            for (int i = 0; i < ents.Length; i++)
            {
                var e = ents[i];
                if (!_em.Exists(e)) continue;
                if (!IsOwnedByPlayer(e)) continue;
                if (!_em.GetComponentData<DisplayName>(e).Value.Equals(typeName)) continue;

                if (!mapWide)
                {
                    var pos = _em.GetComponentData<LocalTransform>(e).Position;
                    Vector3 screenPos = cam.WorldToScreenPoint(new Vector3(pos.x, pos.y, pos.z));
                    if (screenPos.z < 0f) continue;
                    if (screenPos.x < 0f || screenPos.x > screenW) continue;
                    if (screenPos.y < 0f || screenPos.y > screenH) continue;
                }

                _selection.Add(e);
            }
        }

        /// <summary>A unit's type id; a unit without one (none should
        /// exist) is its own type.</summary>
        private Unity.Collections.FixedString64Bytes UnitTypeOf(Entity e)
            => _em.HasComponent<UnitTypeId>(e) ? _em.GetComponentData<UnitTypeId>(e).Value
                                               : new Unity.Collections.FixedString64Bytes("#" + e.Index);

        private void SelectNearestLitharchInternal()
        {
            var cam = TheWaningBorder.Core.PresentationState.GameplayCamera;
            // "Nearest" is measured from the ground point in the middle of the view.
            Vector3 centre = TheWaningBorder.CameraRig.CameraController.FocusPoint;

            var query = _unitSelectQuery.Get(_em, UnitSelectQueryTypes);
            using var ents = query.ToEntityArray(Allocator.Temp);
            Entity best = Entity.Null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < ents.Length; i++)
            {
                var e = ents[i];
                if (!IsOwnedByPlayer(e) || !_em.HasComponent<UnitTypeId>(e)) continue;
                if (!TheWaningBorder.Data.CultureGate.Is(
                        _em.GetComponentData<UnitTypeId>(e).Value.ToString(), "Litharch")) continue;
                if (_em.HasComponent<Health>(e) && _em.GetComponentData<Health>(e).Value <= 0) continue;
                var p = _em.GetComponentData<LocalTransform>(e).Position;
                float dx = p.x - centre.x, dz = p.z - centre.z;
                float d = dx * dx + dz * dz;
                if (d < bestSq) { bestSq = d; best = e; }
            }
            if (best == Entity.Null)
            {
                TheWaningBorder.Core.SimSignals.NotifyError(
                    TheWaningBorder.Core.Localization.Loc.T("You have no Litharch"));
                return;
            }

            _selection.Clear();
            _selection.Add(best);
            _lastClickWasUnit = false;

            var pos = _em.GetComponentData<LocalTransform>(best).Position;
            bool onScreen = false;
            if (cam)
            {
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(pos.x, pos.y, pos.z));
                onScreen = sp.z > 0f && sp.x >= 0f && sp.x <= Screen.width && sp.y >= 0f && sp.y <= Screen.height;
            }
            if (!onScreen)
                TheWaningBorder.CameraRig.CameraController.FocusOn(new Vector3(pos.x, pos.y, pos.z));
        }

        private void SelectAllMilitaryInternal()
        {
            var query = _unitSelectQuery.Get(_em, UnitSelectQueryTypes);
            using var ents = query.ToEntityArray(Allocator.Temp);
            _selection.Clear();
            _lastClickWasUnit = false;
            for (int i = 0; i < ents.Length; i++)
            {
                var e = ents[i];
                if (!IsOwnedByPlayer(e)) continue;
                if (_em.HasComponent<WorkerTag>(e)) continue;
                if (!_em.HasComponent<Damage>(e) || _em.GetComponentData<Damage>(e).Value <= 0) continue;
                if (_em.HasComponent<Health>(e) && _em.GetComponentData<Health>(e).Value <= 0) continue;
                if (_em.HasComponent<UnitTypeId>(e) && TheWaningBorder.Data.CultureGate.Is(
                        _em.GetComponentData<UnitTypeId>(e).Value.ToString(), "Litharch")) continue;
                _selection.Add(e);
            }
            if (_selection.Count == 0)
                TheWaningBorder.Core.SimSignals.NotifyError(
                    TheWaningBorder.Core.Localization.Loc.T("You have no military units"));
        }

        /// <summary>
        /// Selects all player-owned units IDENTICAL to the double-clicked one
        /// (the same unit type id), not every unit of its broad class.
        /// If mapWide is false, only units currently visible on screen are selected.
        /// If mapWide is true (Ctrl+double-click), all units of that type are selected regardless of screen position.
        /// </summary>
        private void SelectAllOfType(Unity.Collections.FixedString64Bytes unitType, bool mapWide)
        {
            var cam = TheWaningBorder.Core.PresentationState.GameplayCamera;
            if (!cam && !mapWide) return;

            _selection.Clear();

            var query = _unitSelectQuery.Get(_em, UnitSelectQueryTypes);
            var ents = query.ToEntityArray(Allocator.Temp);

            float screenW = Screen.width;
            float screenH = Screen.height;

            for (int i = 0; i < ents.Length; i++)
            {
                var e = ents[i];
                if (!_em.Exists(e)) continue;
                if (!IsOwnedByPlayer(e)) continue;
                if (!UnitTypeOf(e).Equals(unitType)) continue;

                if (!mapWide)
                {
                    // Check that the unit is on screen
                    var pos = _em.GetComponentData<LocalTransform>(e).Position;
                    Vector3 screenPos = cam.WorldToScreenPoint(new Vector3(pos.x, pos.y, pos.z));

                    // Behind camera or outside viewport
                    if (screenPos.z <= 0f) continue;
                    if (screenPos.x < 0f || screenPos.x > screenW) continue;
                    if (screenPos.y < 0f || screenPos.y > screenH) continue;
                }

                _selection.Add(e);
            }

            ents.Dispose();
        }

        #endregion

        #region Box Selection

        private void BoxSelect(Rect screenRect)
        {
            var cam = TheWaningBorder.Core.PresentationState.GameplayCamera;
            if (!cam) return;

            _selection.Clear();

            var query = _anySelectQuery.Get(_em, AnySelectQueryTypes);
            var ents = query.ToEntityArray(Allocator.Temp);

            for (int i = 0; i < ents.Length; i++)
            {
                var e = ents[i];
                if (!_em.Exists(e)) continue;
                if (!IsOwnedByPlayer(e)) continue; // Box select only own units

                // Skip uncontrollable units (caravans, trade patrols, Feraldis Raiders)
                if (_em.HasComponent<NotControllableTag>(e)) continue;

                // Project entity bounds to screen
                Bounds worldBounds = ComputeEntityWorldBounds(e);
                Rect screenBounds = ProjectWorldBoundsToScreenRect(cam, worldBounds);

                if (screenBounds.width <= 0f || screenBounds.height <= 0f)
                    continue;

                // Check overlap
                if (screenRect.Overlaps(screenBounds, true))
                {
                    _selection.Add(e);
                }
            }

            ents.Dispose();

            // Post-filter: prioritize units over buildings, military over economic
            FilterBoxSelection();
        }

        /// <summary>
        /// Filter box selection results:
        /// 1. If mix of units and buildings → keep only units
        /// 2. If mix of military and economic units → keep only military
        /// </summary>
        private void FilterBoxSelection()
        {
            if (_selection.Count <= 1) return;

            var units = new List<Entity>();
            var buildings = new List<Entity>();

            foreach (var e in _selection)
            {
                if (_em.HasComponent<UnitTag>(e)) units.Add(e);
                else if (_em.HasComponent<BuildingTag>(e)) buildings.Add(e);
            }

            // Prioritize units over buildings
            if (units.Count > 0 && buildings.Count > 0)
            {
                _selection.Clear();
                _selection.AddRange(units);
            }

            // Among units, prioritize military over economic — gated on the
            // SmartMilitaryDrag toggle. When OFF, mixed-unit drags keep
            // every entity the rectangle covered.
            // Ctrl (or Alt) held = "select literally everything in the box",
            // the genre convention. The military-wins rule is right by default
            // — you drag over your base to grab the army, not the workers — but
            // it had NO override, so a player who wanted the workers simply
            // could not get them whenever a single soldier stood in the
            // rectangle. That is the reported bug: the rule itself is fine,
            // the absence of an escape hatch was not.
            bool selectEverything =
                UnityEngine.Input.GetKey(KeyCode.LeftControl)
                || UnityEngine.Input.GetKey(KeyCode.RightControl)
                || UnityEngine.Input.GetKey(KeyCode.LeftAlt)
                || UnityEngine.Input.GetKey(KeyCode.RightAlt);

            var priority = GameSettings.DragPriority;
            if (units.Count > 1 && priority != DragSelectionPriority.Off && !selectEverything)
            {
                var military = new List<Entity>();
                var economic = new List<Entity>();

                foreach (var e in _selection)
                {
                    if (!_em.HasComponent<UnitTag>(e)) continue;
                    var cls = _em.GetComponentData<UnitTag>(e).Class;
                    // The original code was missing an `else` here, so every
                    // economic unit was also added to `military` and the
                    // priority filter never dropped them. (task-060 F-1
                    // claimed a fix that didn't actually land — fixed now.)
                    if (cls == UnitClass.Economy || cls == UnitClass.Worker)
                        economic.Add(e);
                    else
                        military.Add(e);
                }

                // Only ever filter a MIXED box. If the rectangle caught only
                // workers, a Military preference must not hand back an empty
                // selection — the player clearly meant those workers.
                if (military.Count > 0 && economic.Count > 0)
                {
                    var keep = priority == DragSelectionPriority.Economy ? economic : military;
                    _selection.Clear();
                    _selection.AddRange(keep);
                }
            }
        }

        #endregion

        #region Selection Validation

        private bool IsSelectableByPlayer(Entity e)
        {
            if (!_em.Exists(e)) return false;

            // Resource deposits are always selectable
            if (_em.HasComponent<IronMineTag>(e) || _em.HasComponent<VeilstoneOutcroppingTag>(e))
                return true;

            // The Shardroot on the ground: selectable for its info panel. It
            // is neither a unit nor a building (and its FactionTag is the
            // neutral Border), so the tests below would refuse it. Owned by
            // nobody, so it never takes an order.
            if (_em.HasComponent<ShardrootPickupTag>(e))
                return !TheWaningBorder.Entities.ShardrootPickup.HiddenFromView(_em, e);

            // A monument, held or not: its panel shows its owner and its buff.
            if (_em.HasComponent<MonumentTag>(e))
                return true;

            // A Counting House (Sect of Prosperity, Plenty): same as a monument.
            if (_em.HasComponent<CountingHouseTag>(e))
                return true;

            // Must have faction tag
            if (!_em.HasComponent<FactionTag>(e))
                return false;

            // Your own PLAN is selectable, so it can be cancelled
            // (docs/Design/Planned_Buildings.md); nobody else ever sees one.
            if (_em.HasComponent<PlannedBuilding>(e))
                return _em.GetComponentData<FactionTag>(e).Value == GameSettings.ViewFactionOrLocal;

            // Must be a unit or building
            if (!_em.HasComponent<UnitTag>(e) && !_em.HasComponent<BuildingTag>(e))
                return false;

            // A dying/dead unit is a corpse for the rest of its death animation:
            // it can't be (re)selected. DeathSystem tags it with DeathAnimationState
            // and zeroes its movement on death; the navigation integrator already
            // excludes DeathAnimationState so it never moves again.
            if (_em.HasComponent<UnitTag>(e) && IsDeadOrDying(e))
                return false;

            // If the raycast hit the entity's GameObject, it is visible on screen
            // (FogVisibilitySyncSystem already hides invisible entities by deactivating GOs).
            // No need for a redundant fog check here — the raycast itself is the visibility proof.
            // Fix #237: removed unreachable `return false` that followed this line.
            return true;
        }

        private bool IsOwnedByPlayer(Entity e)
        {
            if (!_em.HasComponent<FactionTag>(e))
                return false;
            // ViewFactionOrLocal == LocalPlayerFaction in normal play. For an
            // observer it is the faction being viewed, so box-select and
            // select-all-of-type operate on that player's units.
            if (_em.GetComponentData<FactionTag>(e).Value != GameSettings.ViewFactionOrLocal)
                return false;
            if (!_em.HasComponent<UnitTag>(e) && !_em.HasComponent<BuildingTag>(e)
                && !_em.HasComponent<PlannedBuilding>(e))
                return false;
            return true;
        }

        /// <summary>
        /// Observer mode only: publish the owner of the current selection as
        /// the faction whose perspective the fog, minimap and HUD render.
        /// Null (nothing owned selected) = the observer sees everything.
        /// </summary>
        private void UpdateObserverViewFaction()
        {
            if (!GameSettings.IsSpectating) return;
            Faction? view = null;
            for (int i = 0; i < _selection.Count; i++)
            {
                var e = _selection[i];
                if (!_em.Exists(e) || !_em.HasComponent<FactionTag>(e)) continue;
                if (!_em.HasComponent<UnitTag>(e) && !_em.HasComponent<BuildingTag>(e)) continue;
                view = _em.GetComponentData<FactionTag>(e).Value;
                break;
            }
            GameSettings.ObserverViewFaction = view;
        }

        private void CleanSelectionInternal()
        {
            for (int i = _selection.Count - 1; i >= 0; i--)
            {
                var sel = _selection[i];
                // Drop entities that are gone, or units that have just died — a
                // dying unit lingers ~2 s while its death animation plays, and a
                // corpse must not stay selected (so it can't receive commands).
                // A DISABLED unit is inside a building (a garrisoned tower,
                // 2026-10-20): it has no body to select, so it leaves the
                // selection the moment it goes in (a control-group recall
                // that brings it back is dropped here the same frame).
                if (!_em.Exists(sel) ||
                    _em.HasComponent<Disabled>(sel) ||
                    (_em.HasComponent<UnitTag>(sel) && IsDeadOrDying(sel)))
                    _selection.RemoveAt(i);
            }
        }

        /// <summary>
        /// True once a unit has died: it has a running death animation
        /// (<see cref="DeathAnimationState"/>) or its health has hit zero. Used to
        /// keep corpses unselectable and out of the active selection.
        /// </summary>
        private bool IsDeadOrDying(Entity e)
        {
            if (_em.HasComponent<DeathAnimationState>(e)
                && _em.IsComponentEnabled<DeathAnimationState>(e)) return true;
            if (_em.HasComponent<Health>(e) && _em.GetComponentData<Health>(e).Value <= 0)
                return true;
            return false;
        }

        #endregion

        #region Bounds Calculation

        private Bounds ComputeEntityWorldBounds(Entity e)
        {
            if (!_em.HasComponent<LocalTransform>(e))
                return new Bounds(Vector3.zero, Vector3.zero);

            var pos = _em.GetComponentData<LocalTransform>(e).Position;
            float radius = 0.5f;

            if (_em.HasComponent<Radius>(e))
                radius = _em.GetComponentData<Radius>(e).Value;

            // The visual stands on the surface under the unit (synced by
            // PresentationSpawnSystem.SyncTransforms), so bounds must match: the
            // terrain, or the deck of the bridge it is on.
            float terrainY = TerrainUtility.GetSurfaceHeight(pos.x, pos.z, pos.y);
            Vector3 center = new Vector3(pos.x, terrainY, pos.z);
            Vector3 size = new Vector3(radius * 2, radius * 2, radius * 2);

            return new Bounds(center, size);
        }

        private Rect ProjectWorldBoundsToScreenRect(Camera cam, Bounds wb)
        {
            // Get 8 corners of the bounding box
            Vector3 c = wb.center;
            Vector3 e = wb.extents;

            Vector3[] corners = new Vector3[8]
            {
                c + new Vector3(-e.x, -e.y, -e.z),
                c + new Vector3( e.x, -e.y, -e.z),
                c + new Vector3(-e.x,  e.y, -e.z),
                c + new Vector3( e.x,  e.y, -e.z),
                c + new Vector3(-e.x, -e.y,  e.z),
                c + new Vector3( e.x, -e.y,  e.z),
                c + new Vector3(-e.x,  e.y,  e.z),
                c + new Vector3( e.x,  e.y,  e.z),
            };

            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;

            for (int i = 0; i < 8; i++)
            {
                Vector3 sp = cam.WorldToScreenPoint(corners[i]);
                if (sp.z < 0) continue; // Behind camera

                minX = Mathf.Min(minX, sp.x);
                maxX = Mathf.Max(maxX, sp.x);
                minY = Mathf.Min(minY, sp.y);
                maxY = Mathf.Max(maxY, sp.y);
            }

            if (minX > maxX || minY > maxY)
                return new Rect(0, 0, 0, 0);

            return new Rect(minX, minY, maxX - minX, maxY - minY);
        }

        #endregion

        #region Raycasting


        #endregion

        #region Utility Methods

        /// <summary>
        /// Create a screen-space rect from two points (handles any drag direction).
        /// </summary>
        private Rect MakeScreenRect(Vector3 start, Vector3 end)
        {
            float x = Mathf.Min(start.x, end.x);
            float y = Mathf.Min(start.y, end.y);
            float w = Mathf.Abs(end.x - start.x);
            float h = Mathf.Abs(end.y - start.y);
            return new Rect(x, y, w, h);
        }


        #endregion

    }
}