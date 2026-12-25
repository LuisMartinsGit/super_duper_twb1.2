// Renders floating health bars.
//
// A bar appears for three reasons: the entity is SELECTED (always), it is
// HOVERED (every mode but None), or GameSettings.HealthBars asks for it
// unprompted. That last pass is the setting the player controls — before it,
// the only way to see any unit's health was to point at it, which is fine for
// inspecting one unit and useless for reading a fight.
//
// Was IMGUI (OnGUI) — Unity draws IMGUI on top of every ScreenSpaceOverlay
// canvas, which put bars in front of the CEF web HUD. Now drives a pool of
// UGUI Image components on a dedicated Canvas at sortingOrder 50 so bars
// always sit BEHIND the HUD chrome (CEF canvas is at sortingOrder 100) and
// in front of the 3D scene.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Entities;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.Input;
using TheWaningBorder.World.FogOfWar;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Data;
using EntityWorld = Unity.Entities.World;

namespace TheWaningBorder.UI.Ingame
{
    /// <summary>
    /// Draws floating health bars above entities that are hovered or selected.
    /// </summary>
    [DefaultExecutionOrder(910)]
    public class FloatingHealthBars : MonoBehaviour
    {
        [SerializeField] private float barWidth = 60f;
        [SerializeField] private float barHeight = 6f;
        [SerializeField] private float barBorder = 1f;
        [SerializeField] private float yOffsetAboveEntity = 1.8f;
        [SerializeField] private float buildingYOffset = 3.2f;

        // CEF canvas is at sortingOrder 100. 50 puts bars under it but well
        // above the world (3D scene) and most other canvases.
        [SerializeField] private int canvasSortingOrder = 50;

        private EntityWorld _world;
        private EntityManager _em;
        private Camera _cachedCamera;

        // Bar chrome — sourced from WorldOverlayPalette so HP bars share the
        // jade panel palette.
        private static readonly Color BgColor = new Color(
            WorldOverlayPalette.PanelEdge.r, WorldOverlayPalette.PanelEdge.g,
            WorldOverlayPalette.PanelEdge.b, 0.85f);
        private static readonly Color BorderColor = WorldOverlayPalette.InlayShadow;

        // UGUI rendering — a pool of bar widgets reparented under a private
        // canvas. Each widget has three nested rect transforms: outer border,
        // background fill, foreground (ratio) fill.
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private readonly List<BarWidget> _pool = new();
        private int _activeCount;
        private readonly HashSet<Entity> _drawn = new();

        /// <summary>Ceiling on unprompted bars in one frame. A late-game map
        /// can hold many hundreds of units, and Always would otherwise put a
        /// UGUI widget over every one of them; selection and hover are drawn
        /// FIRST, so what a cap can cost is only the least interesting bars.</summary>
        private const int MaxUnpromptedBars = 220;

        // Never CreateEntityQuery on a repeating path — see
        // Core/CachedEntityQuery.cs and the rule in CLAUDE.md.
        private static readonly ComponentType[] QT_Healthy =
        {
            ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        private static CachedEntityQuery QC_Healthy;

        void Awake()
        {
            _world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (_world != null && _world.IsCreated)
                _em = _world.EntityManager;
            EnsureCanvas();
        }

        void EnsureCanvas()
        {
            if (_canvas != null) return;
            var go = new GameObject("FloatingHealthBars-Canvas",
                typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = canvasSortingOrder;
            _canvasRect = (RectTransform)go.transform;

            // Constant-pixel-size scaling — bar dimensions are in screen
            // pixels (matches the legacy IMGUI behaviour). If the rest of
            // the HUD ever moves to ScaleWithScreenSize at a reference res,
            // mirror it here for consistent sizing.
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        }

        void Update()
        {
            if (_world == null || !_world.IsCreated)
            {
                _world = EntityWorld.DefaultGameObjectInjectionWorld;
                if (_world != null && _world.IsCreated) _em = _world.EntityManager;
            }
            if (_em.Equals(default(EntityManager))) { HideAll(); return; }

            var cam = _cachedCamera != null ? _cachedCamera : (_cachedCamera = Camera.main);
            if (cam == null) { HideAll(); return; }

            _activeCount = 0;
            _drawn.Clear();

            var mode = GameSettings.HealthBars;

            // None means "only what I have selected", so pointing at something
            // deliberately is not enough there.
            var hovered = mode == HealthBarMode.None
                ? Entity.Null
                : TheWaningBorder.Input.RTSInputManager.HoveredEntity;
            if (hovered != Entity.Null && _em.Exists(hovered) && HasDrawableBar(hovered)
                && !_em.HasComponent<HeroLevel>(hovered))
            {
                if (ShouldShowBar(hovered))
                {
                    DrawBarForEntity(cam, hovered, isHovered: true);
                    _drawn.Add(hovered);
                }
            }

            var selection = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            if (selection != null)
            {
                for (int i = 0; i < selection.Count; i++)
                {
                    var e = selection[i];
                    if (_drawn.Contains(e) || _em.HasComponent<HeroLevel>(e)) continue;
                    if (!_em.Exists(e)) continue;
                    if (_em.HasComponent<Disabled>(e)) continue;   // inside a building
                    if (!HasDrawableBar(e)) continue;

                    DrawBarForEntity(cam, e, isSelected: true);
                    _drawn.Add(e);
                }
            }

            DrawUnpromptedBars(cam, mode);
            DrawHeroBars(cam);

            // Hide pool items that weren't claimed this frame.
            for (int i = _activeCount; i < _pool.Count; i++)
                _pool[i].SetActive(false);

        }

        // ── Hero bars (docs/Design/Heroes.md §2) ───────────────────────────
        // Every hero the viewer can see, friend or foe, whatever the setting:
        // its own small authored bar with health, XP and level, instead of the
        // plain one.
        private static readonly ComponentType[] QT_Heroes =
        {
            ComponentType.ReadOnly<HeroLevel>(), ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<FactionTag>(),
        };
        private static CachedEntityQuery QC_Heroes;
        private readonly List<HeroBarWidget> _heroBars = new();
        private GameObject _heroBarPrefab;
        private bool _heroBarLooked;

        private void DrawHeroBars(Camera cam)
        {
            if (!_heroBarLooked)
            {
                _heroBarLooked = true;
                var catalog = Resources.Load<GameUICatalog>("GameUICatalog");
                _heroBarPrefab = catalog != null ? catalog.heroBar : null;
                if (_heroBarPrefab == null) Debug.LogError("[GameUI] GameUICatalog.heroBar is unassigned - heroes have no bar.");
            }
            int used = 0;
            if (_heroBarPrefab != null)
            {
                var q = QC_Heroes.Get(_em, QT_Heroes);
                using var ents = q.ToEntityArray(Unity.Collections.Allocator.Temp);
                using var hps = q.ToComponentDataArray<Health>(Unity.Collections.Allocator.Temp);
                using var xfs = q.ToComponentDataArray<LocalTransform>(Unity.Collections.Allocator.Temp);
                using var lvls = q.ToComponentDataArray<HeroLevel>(Unity.Collections.Allocator.Temp);
                using var facs = q.ToComponentDataArray<FactionTag>(Unity.Collections.Allocator.Temp);
                for (int i = 0; i < ents.Length; i++)
                {
                    if (hps[i].Max <= 0 || hps[i].Value <= 0 || !IsVisible(ents[i])) continue;
                    var wp = xfs[i].Position;
                    float barY = wp.y + yOffsetAboveEntity * TheWaningBorder.Rendering.UnitWorldScale.Value;
                    // The Ledger stands more than twice as tall as a man.
                    if (TheWaningBorder.Rendering.EntityViewManager.Instance.TryGetView(ents[i], out var view)
                        && view.TryGetComponent<TheWaningBorder.Rendering.LedgerHero>(out var ledger)) barY = ledger.BarHeight;
                    Vector3 sp = cam.WorldToScreenPoint(new Vector3(wp.x, barY, wp.z));
                    if (sp.z < 0f) continue;
                    while (_heroBars.Count <= used)
                        _heroBars.Add(Instantiate(_heroBarPrefab, _canvasRect, false).GetComponent<HeroBarWidget>());
                    int level = lvls[i].Value;
                    int floor = TheWaningBorder.Economy.HeroProgressionConfig.XpToReach(level);
                    int next = TheWaningBorder.Economy.HeroProgressionConfig.XpToReach(level + 1);
                    int xp = _em.HasComponent<HeroExperience>(ents[i]) ? _em.GetComponentData<HeroExperience>(ents[i]).Xp : floor;
                    float progress = next > floor ? Mathf.Clamp01((xp - floor) / (float)(next - floor)) : 1f;
                    var bar = _heroBars[used++];
                    bar.Place(new Vector2(sp.x, sp.y));
                    bar.Show(Mathf.Clamp01((float)hps[i].Value / hps[i].Max), progress, level,
                        FactionColors.Get(facs[i].Value));
                }
            }
            for (int i = used; i < _heroBars.Count; i++) _heroBars[i].Hide();
        }

        /// <summary>
        /// The bars nobody asked for: whatever GameSettings.HealthBars wants
        /// on screen at all times.
        ///
        /// Buildings are deliberately NOT included in Always / Own / Friendly —
        /// a bar over every structure on the map is noise, and a building's
        /// health is something you go and look at. Smart is the exception: a
        /// building losing HP is exactly the thing a player must not miss.
        /// </summary>
        private void DrawUnpromptedBars(Camera cam, HealthBarMode mode)
        {
            if (mode == HealthBarMode.None) return;

            // ViewFaction is nullable: an OBSERVER is watching nobody's
            // side. Own/Friendly then have no meaning, so they fall back to
            // the nominal local faction rather than drawing nothing at all;
            // Always and Smart are unaffected and are the sane observer modes.
            var local = GameSettings.ViewFaction ?? GameSettings.LocalPlayerFaction;
            var q = QC_Healthy.Get(_em, QT_Healthy);

            // Screen rect with a margin, so a bar whose anchor is just off the
            // edge still draws. Off-screen candidates used to be drawn (and
            // then clipped) and to eat the MaxUnpromptedBars budget, so a big
            // off-screen army could starve the bars the player was looking at.
            float margin = barWidth + 8f;
            float sw = Screen.width, sh = Screen.height;

            // CHUNK WALK (2026-10-15, 3,000-unit pass): this copied four
            // arrays over every entity with Health each frame and paid
            // HasComponent BuildingTag / UnitTag / ShieldBar (+ Exists) per
            // entity. Those are per-ARCHETYPE facts, read once per chunk here;
            // same entity order, so the budget picks the same bars.
            q.CompleteDependency();
            var entityHandle = _em.GetEntityTypeHandle();
            var hpHandle = _em.GetComponentTypeHandle<Health>(true);
            var facHandle = _em.GetComponentTypeHandle<FactionTag>(true);
            var xfHandle = _em.GetComponentTypeHandle<LocalTransform>(true);
            var shieldHandle = _em.GetComponentTypeHandle<ShieldBar>(true);
            var buildingHandle = _em.GetComponentTypeHandle<BuildingTag>(true);
            var unitHandle = _em.GetComponentTypeHandle<UnitTag>(true);
            // A Farm's low stone wall piece (Age_1_Alanthor.md § The level-3
            // wall) is not a building but shows its bar as one: when damaged.
            var farmWallHandle = _em.GetComponentTypeHandle<FarmWallPiece>(true);

            int budget = MaxUnpromptedBars;
            using var chunks = q.ToArchetypeChunkArray(Unity.Collections.Allocator.Temp);
            for (int c = 0; c < chunks.Length && budget > 0; c++)
            {
                var chunk = chunks[c];
                bool isBuilding = chunk.Has(ref buildingHandle) || chunk.Has(ref farmWallHandle);
                if (mode != HealthBarMode.Smart && isBuilding) continue;
                if (!isBuilding && !chunk.Has(ref unitHandle)) continue;

                var ents = chunk.GetNativeArray(entityHandle);
                var hps = chunk.GetNativeArray(ref hpHandle);
                var facs = chunk.GetNativeArray(ref facHandle);
                var xfs = chunk.GetNativeArray(ref xfHandle);
                bool hasShield = chunk.Has(ref shieldHandle);
                var shields = hasShield ? chunk.GetNativeArray(ref shieldHandle) : default;

                for (int i = 0; i < ents.Length && budget > 0; i++)
                {
                    var e = ents[i];

                    var hp = hps[i];
                    if (hp.Max <= 0 || hp.Value <= 0) continue;
                    // Heroes wear their own bar (DrawHeroBars).
                    if (_em.HasComponent<HeroLevel>(e)) continue;

                    // A spent shield is lost hit points too (Combat_Pacing.md).
                    // Same test as EntityInfoExtractor.TryGetShield.
                    bool damaged = hp.Value < hp.Max;
                    if (!damaged && hasShield)
                    {
                        var sb = shields[i];
                        if (sb.Max > 0)
                        {
                            int cur = sb.Current < 0 ? 0 : (sb.Current > sb.Max ? sb.Max : sb.Current);
                            damaged = cur < sb.Max;
                        }
                    }

                    var faction = facs[i].Value;
                    bool mine = faction == local;
                    bool friendly = mine || !Alliances.AreHostile(local, faction);

                    bool want = mode switch
                    {
                        HealthBarMode.Always   => true,
                        HealthBarMode.Own      => mine,
                        HealthBarMode.Friendly => friendly,
                        // "Visible" is already guaranteed by IsVisible below, so
                        // what Smart adds is the hurt test: a full-strength army
                        // stays clean and the eye goes to whatever is taking fire.
                        HealthBarMode.Smart    => damaged,
                        _ => false,
                    };
                    if (!want) continue;
                    if (_drawn.Contains(e)) continue;

                    var wp = xfs[i].Position;
                    var anchor = new Vector3(wp.x,
                        wp.y + (isBuilding ? buildingYOffset : yOffsetAboveEntity * TheWaningBorder.Rendering.UnitWorldScale.Value), wp.z);
                    // Managed frustum pre-test (padded well past the pixel
                    // margin) before the native WorldToScreenPoint.
                    if (!TheWaningBorder.Rendering.ProceduralRigCulling.Visible(anchor, FrustumPrePad))
                        continue;
                    Vector3 sp = cam.WorldToScreenPoint(anchor);
                    if (sp.z < 0f || sp.x < -margin || sp.x > sw + margin
                        || sp.y < -margin || sp.y > sh + margin) continue;

                    if (!IsVisible(e)) continue;

                    DrawBarForEntity(cam, e);
                    _drawn.Add(e);
                    budget--;
                }
            }
        }

        /// <summary>World-space pad (m) for the frustum pre-test; generous so
        /// it never rejects a bar the pixel-margin test would have kept.</summary>
        private const float FrustumPrePad = 6f;

        /// <summary>
        /// Can the player actually see this entity right now?
        ///
        /// FogVisibilitySyncSystem deactivates the view GameObject of anything
        /// out of vision, so asking the view is the same question the renderer
        /// already answered — and it costs nothing to ask. An entity with no
        /// view yet (spawned this frame) is treated as not visible rather than
        /// drawing a bar over empty ground.
        /// </summary>
        private bool IsVisible(Entity e)
        {
            var mgr = TheWaningBorder.Rendering.EntityViewManager.Instance;
            if (mgr == null) return false;
            // A building shown from memory has no live health to draw.
            if (TheWaningBorder.Rendering.LastSeenBuildings.IsFrozen(e)) return false;
            return mgr.TryGetView(e, out var go) && go != null && go.activeInHierarchy;
        }

        private void HideAll()
        {
            for (int i = 0; i < _pool.Count; i++) _pool[i].SetActive(false);
        }

        private bool ShouldShowBar(Entity e)
        {
            // FogVisibilitySyncSystem deactivates invisible entities, so any
            // hover-raycast hit is visible by construction.
            return _em.Exists(e);
        }

        private bool HasDrawableBar(Entity e)
        {
            // Resource nodes carry no Health: what is left in them is drawn
            // by NodeReserveBars, over every visible node (2026-10-18).
            return _em.HasComponent<Health>(e);
        }

        private void DrawBarForEntity(Camera cam, Entity e, bool isSelected = false, bool isHovered = false)
        {
            if (!_em.HasComponent<LocalTransform>(e)) return;

            var hp = _em.GetComponentData<Health>(e);
            if (hp.Max <= 0) return;

            var pos = _em.GetComponentData<LocalTransform>(e).Position;
            bool isBuilding = _em.HasComponent<BuildingTag>(e);
            float yOff = isBuilding ? buildingYOffset : yOffsetAboveEntity * TheWaningBorder.Rendering.UnitWorldScale.Value;

            Vector3 worldPos = new Vector3(pos.x, pos.y + yOff, pos.z);
            Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
            if (screenPos.z < 0) return;  // behind camera

            float ratio = Mathf.Clamp01((float)hp.Value / hp.Max);
            // The OWNER's colour, at every HP (2026-10-16): the bar says whose
            // it is; its length says how hurt. It used to run green / gold /
            // red with the HP ratio, so a bar told you nothing about the owner.
            Color fillColor = _em.HasComponent<FactionTag>(e)
                ? FactionColors.Get(_em.GetComponentData<FactionTag>(e).Value)
                : WorldOverlayPalette.HealthFull;

            // Shield points are hit points spent first (Combat_Pacing.md), so
            // the shield is drawn as a cyan segment continuing the HP fill.
            // When HP + shield exceeds max HP the whole bar rescales to that
            // total, so the two always read as one pool.
            float hpFill = ratio, shieldFill = 0f;
            if (EntityInfoExtractor.TryGetShield(_em, e, out int shCur, out _) && shCur > 0)
            {
                float total = Mathf.Max(hp.Max, Mathf.Max(0, hp.Value) + shCur);
                hpFill = Mathf.Clamp01(Mathf.Max(0, hp.Value) / total);
                shieldFill = Mathf.Clamp01(shCur / total);
            }

            var bar = GetOrAllocate(_activeCount++);
            // UGUI uses bottom-left origin in screen space (matches WorldToScreenPoint).
            bar.SetGeometry(screenPos.x, screenPos.y, barWidth, barHeight, barBorder);
            bar.SetColors(BgColor, BorderColor, fillColor);
            bar.SetFill(hpFill);
            bar.SetShield(hpFill, shieldFill);
            bar.SetActive(true);

            // Action progress bar — buildings that are producing anything:
            // a unit, a technology or a level-up, which are one queue. White
            // bar directly under the HP bar so the player reads "this
            // building is producing something" from across the map.
            // BuildingUpgrading mirrors the same timer, so either read is the
            // same number; it is checked first only because it also exists
            // on buildings promoted from outside the queue.
            if (isBuilding)
            {
                float progress = -1f;
                if (TransientState.Active<BuildingUpgrading>(_em, e))
                {
                    var up = _em.GetComponentData<BuildingUpgrading>(e);
                    if (up.Total > 0f)
                        progress = Mathf.Clamp01(up.Progress / up.Total);
                }
                else if (_em.HasComponent<ProductionState>(e))
                {
                    var ps = _em.GetComponentData<ProductionState>(e);
                    if (ps.Busy == 1 && ps.Total > 0f)
                        progress = Mathf.Clamp01((ps.Total - ps.Remaining) / ps.Total);
                }

                if (progress >= 0f)
                {
                    float gap = 2f;
                    float py = screenPos.y - barHeight - gap;
                    var pbar = GetOrAllocate(_activeCount++);
                    pbar.SetGeometry(screenPos.x, py, barWidth, barHeight, barBorder);
                    pbar.SetColors(BgColor, BorderColor, Color.white);
                    pbar.SetFill(progress);
                    pbar.SetShield(0f, 0f);
                    pbar.SetActive(true);
                }
            }
            // Channel progress — a ritualist working a well. Same slot as the
            // building production bar, directly under the HP bar, because it
            // answers the same question: is this thing making progress on
            // something, and how far in is it.
            //
            // A ritual is a 35-45 s commitment that can be cancelled by
            // dragging the ritualist off the node, and until now it was
            // completely invisible: the only feedback was the beam, which says
            // "channelling" but never "how much longer". Coloured per verb so a
            // contested well reads at a glance.
            else if (_em.HasComponent<RitualState>(e))
            {
                var ritual = _em.GetComponentData<RitualState>(e);
                if (ritual.TotalDuration > 0f)
                {
                    float gap = 2f;
                    float py = screenPos.y - barHeight - gap;
                    var rbar = GetOrAllocate(_activeCount++);
                    rbar.SetGeometry(screenPos.x, py, barWidth, barHeight, barBorder);
                    rbar.SetColors(BgColor, BorderColor, RitualFillColor(ritual.Kind));
                    rbar.SetFill(Mathf.Clamp01(ritual.Progress / ritual.TotalDuration));
                    rbar.SetShield(0f, 0f);
                    rbar.SetActive(true);
                }
            }
        }

        /// <summary>
        /// The channel bar's colour, per verb — the same three-way split the
        /// curse design uses for destroy / pacify / purify, so the bar says
        /// WHICH ritual is running as well as how far along it is.
        /// </summary>
        private static Color RitualFillColor(RitualKind kind) => kind switch
        {
            RitualKind.Purification      => WorldOverlayPalette.HealthFull, // Alanthor
            RitualKind.ViolentExtraction => WorldOverlayPalette.HealthLow,  // Feraldis
            _                            => WorldOverlayPalette.HealthMid,  // Runai
        };

        private BarWidget GetOrAllocate(int index)
        {
            while (_pool.Count <= index)
            {
                _pool.Add(BarWidget.Create(_canvasRect));
            }
            return _pool[index];
        }

        /// <summary>
        /// A single floating bar — three nested UGUI Images: border, bg, fill.
        /// All positioned in screen-space (anchorMin=anchorMax=(0,0)) so the
        /// pixel-accurate IMGUI placement carries over unchanged.
        /// </summary>
        private sealed class BarWidget
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Border, Bg, Fill, Shield;

            public static BarWidget Create(RectTransform parent)
            {
                var go = new GameObject("HpBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                go.transform.SetParent(parent, false);
                var w = new BarWidget
                {
                    Root = go,
                    Rect = (RectTransform)go.transform,
                    Border = go.GetComponent<Image>(),
                };
                AnchorBottomLeft(w.Rect);
                w.Border.raycastTarget = false;

                var bg = NewChild(go.transform, "Bg");
                w.Bg = bg.AddComponent<Image>();
                w.Bg.raycastTarget = false;

                var fill = NewChild(go.transform, "Fill");
                w.Fill = fill.AddComponent<Image>();
                w.Fill.raycastTarget = false;

                // Created after Fill so it draws on top of the track.
                var shield = NewChild(go.transform, "Shield");
                w.Shield = shield.AddComponent<Image>();
                w.Shield.raycastTarget = false;
                w.Shield.color = WorldOverlayPalette.Shield;
                w.Shield.enabled = false;

                return w;
            }

            private static GameObject NewChild(Transform parent, string name)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
                go.transform.SetParent(parent, false);
                AnchorBottomLeft((RectTransform)go.transform);
                return go;
            }

            private static void AnchorBottomLeft(RectTransform r)
            {
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.zero;
                r.pivot = Vector2.zero;
            }

            public void SetActive(bool on) { if (Root.activeSelf != on) Root.SetActive(on); }

            // Last values written (2026-09-25). A pooled bar is re-claimed
            // every frame, usually by the same entity at the same spot; each
            // RectTransform write dirties the canvas for a rebuild, so only
            // what actually changed is written.
            private Vector2 _lastPos = new Vector2(float.NaN, float.NaN);
            private Vector3 _lastSize = new Vector3(float.NaN, float.NaN, float.NaN);
            private float _lastRatio = float.NaN;
            private float _lastInnerWidth;
            private float _lastBorder;
            private float _lastShieldStart = float.NaN, _lastShieldWidth = float.NaN;

            public void SetGeometry(float screenX, float screenY, float w, float h, float border)
            {
                // Screen-space pixel position; bar is centred on (screenX, screenY).
                float bx = screenX - w * 0.5f - border;
                float by = screenY - h * 0.5f - border;
                var pos = new Vector2(bx, by);
                if (pos != _lastPos)
                {
                    Rect.anchoredPosition = pos;
                    _lastPos = pos;
                }

                var size = new Vector3(w, h, border);
                if (size == _lastSize) return;
                _lastSize = size;
                Rect.sizeDelta = new Vector2(w + border * 2, h + border * 2);

                ((RectTransform)Bg.transform).anchoredPosition  = new Vector2(border, border);
                ((RectTransform)Bg.transform).sizeDelta         = new Vector2(w, h);

                ((RectTransform)Fill.transform).anchoredPosition = new Vector2(border, border);
                ((RectTransform)Fill.transform).sizeDelta        = new Vector2(w, h);
                ((RectTransform)Shield.transform).sizeDelta      = new Vector2(0f, h);
                _lastInnerWidth = w;
                _lastBorder = border;
                _lastRatio = float.NaN;   // the fill width was just reset
                _lastShieldStart = _lastShieldWidth = float.NaN;
            }

            public void SetColors(Color bg, Color border, Color fill)
            {
                // Graphic.color early-outs on an equal value itself.
                Border.color = border;
                Bg.color = bg;
                Fill.color = fill;
            }

            public void SetFill(float ratio)
            {
                if (ratio == _lastRatio) return;
                _lastRatio = ratio;
                var s = ((RectTransform)Fill.transform).sizeDelta;
                ((RectTransform)Fill.transform).sizeDelta = new Vector2(_lastInnerWidth * ratio, s.y);
            }

            /// <summary>Shield segment: starts at <paramref name="start"/> of
            /// the inner width (where the HP fill ends) and spans
            /// <paramref name="width"/> of it. 0 width hides it.</summary>
            public void SetShield(float start, float width)
            {
                bool on = width > 0f;
                if (Shield.enabled != on) Shield.enabled = on;
                if (!on) return;
                if (start == _lastShieldStart && width == _lastShieldWidth) return;
                _lastShieldStart = start;
                _lastShieldWidth = width;
                var r = (RectTransform)Shield.transform;
                r.anchoredPosition = new Vector2(_lastBorder + _lastInnerWidth * start, _lastBorder);
                r.sizeDelta = new Vector2(_lastInnerWidth * width, r.sizeDelta.y);
            }
        }
    }
}
