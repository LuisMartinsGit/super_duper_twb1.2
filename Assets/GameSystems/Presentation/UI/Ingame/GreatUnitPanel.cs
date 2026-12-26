// GreatUnitPanel.cs
// The Glow of the Feraldis great units (docs/Design/Age_1_Feraldis.md,
// amendment 2026-12-20): a small bar over each of the player's own, and over the
// bottom panel one line per selected great unit with its Glow, what it is living
// on, its relic and whether it may burn its own health. Orders go through
// CommandRouter.

using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Feraldis;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class GreatUnitPanel : MonoBehaviour
    {
        // In screen points. The lines stand on the bottom panel, over its trays.
        private const float Left = 466f, Low = MatchDock.Top + 26f, Wide = 616f, RowH = 36f, Pad = 9f;
        private const int MaxRows = 6;
        private const float RefreshInterval = 0.1f;
        // The bar over a unit, in pixels at 1080 lines.
        private const float BarW = 72f, BarH = 6f, OverHead = 5f;

        /// <summary>Glow. Not red: a red bar over a unit reads as an enemy's health.</summary>
        private static readonly Color Ember = new Color(1f, 0.56f, 0.10f);
        private static readonly Color EmberDeep = new Color(0.62f, 0.24f, 0.04f);

        private static readonly ComponentType[] QT_Great =
            { ComponentType.ReadOnly<GreatUnit>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<BoundGlow>() };
        private static CachedEntityQuery QC_Great;

        private sealed class Row
        {
            public RectTransform Root;
            public TMP_Text Name, Says;
            public SkinBar Glow;
            public SkinButton Relic;
            public SkinSwitch Burn;
            public Entity Unit;
        }

        private sealed class Float
        {
            public RectTransform Root;
            public WorldBar Bar;
            public TMP_Text Says;
        }

        private RectTransform _strip, _over;
        private readonly List<Row> _rows = new List<Row>();
        private readonly List<Float> _floats = new List<Float>();
        private readonly List<Entity> _chosen = new List<Entity>();
        private float _next;

        private void LateUpdate()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            bool on = world != null && world.IsCreated && !PresentationState.LoadingOverlayVisible;
            if (!on || QC_Great.Get(world.EntityManager, QT_Great).IsEmptyIgnoreFilter)
            {
                if (_strip == null) return;
                Kit.SetActive(_strip, false);
                HideFloats(0);
                return;
            }
            if (_strip == null) Build();
            var em = world.EntityManager;
            FloatBars(em, QC_Great.Get(em, QT_Great));
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + RefreshInterval;
            WriteRows(em);
        }

        // ── The lines ───────────────────────────────────────────────────────

        private void Build()
        {
            var root = Kit.Overlay(transform, "GreatUnits_Canvas", 98, out _);
            _strip = Kit.Rect(root, "GreatUnits");
            Kit.Card(_strip);

            // Bars over the units: a canvas of screen pixels, under the panels.
            var go = new GameObject("GreatUnitBars", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 52;
            go.GetComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            _over = (RectTransform)go.transform;
        }

        private Row MakeRow()
        {
            var r = new Row { Root = Kit.Rect(_strip, "Unit") };
            const float mid = RowH * 0.5f;
            r.Name = Kit.Text(r.Root, "Name", 6f, mid, "", 16f, Ink.Accent, Face.Bold, Side.Left, 128f).Shrink();
            r.Glow = Kit.Bar(r.Root, "Glow", 140f, 11f, 150f, 6f, EmberDeep, Ember);
            r.Says = Kit.Text(r.Root, "Says", 140f, 23f, "", 13f, Ink.Text, Face.Text, Side.Left, 150f).Shrink();
            r.Relic = Kit.Word(r.Root, "Relic", "", 300f, 4f, 124f, 28f, () => Cast(r), "btn", 13.5f);
            r.Burn = Kit.Switch(r.Root, "Burn", Loc.T("Burn health"), 436f, 4f, 158f, 28f, 14f, word: false);
            r.Burn.Changed += _ => Unravel(r);
            UITooltip.Bind(r.Burn.gameObject, Loc.T("When its Glow runs out it may live on its own health instead."));
            return r;
        }

        private void WriteRows(EntityManager em)
        {
            _chosen.Clear();
            var sel = SelectionSystem.CurrentSelection;
            if (sel != null)
                foreach (var e in sel)
                    if (_chosen.Count < MaxRows && Own(em, e)) _chosen.Add(e);

            Kit.SetActive(_strip, _chosen.Count > 0);
            if (_chosen.Count == 0) return;
            Kit.Place(_strip, Left, Low, Wide, RowH * _chosen.Count + Pad * 2f);
            while (_rows.Count < _chosen.Count) _rows.Add(MakeRow());
            for (int i = 0; i < _rows.Count; i++)
            {
                bool used = i < _chosen.Count;
                Kit.SetActive(_rows[i].Root, used);
                if (!used) continue;
                Kit.Place(_rows[i].Root, Pad, Pad + RowH * (_chosen.Count - 1 - i), Wide - Pad * 2f, RowH);
                Write(em, _rows[i], _chosen[i]);
            }
        }

        private static void Write(EntityManager em, Row r, Entity e)
        {
            r.Unit = e;
            var g = em.GetComponentData<BoundGlow>(e);
            var l = em.GetComponentData<BoundLoadout>(e);
            var t = em.GetComponentData<BoundTimers>(e);
            r.Name.text = em.HasComponent<DisplayName>(e) ? Loc.T(em.GetComponentData<DisplayName>(e).Value.ToString()) : "";
            r.Glow.Value = Mathf.Clamp01(g.Value / g.Max);
            r.Says.text = State(g) ?? string.Format(Loc.T("Glow {0:0}/{1:0}  {2:+0.0;-0.0}"), g.Value, g.Max, g.Refill - g.Drain);
            r.Burn.SetOn(g.Unravel != 0);

            var relic = BoundBindings.Get(l.Relic);
            bool casts = relic != null && relic.castCooldown > 0f;
            Kit.SetActive(r.Relic, casts);
            if (!casts) return;
            r.Relic.Usable = t.RelicCooldown <= 0f && g.Value >= relic.castGlow && g.Stiff == 0;
            r.Relic.Label.text = t.RelicActive > 0f ? string.Format("{0}: {1:0}", Loc.T(relic.displayName), t.RelicActive)
                : t.RelicCooldown > 0f ? string.Format("{0} ({1:0})", Loc.T(relic.displayName), t.RelicCooldown)
                : Loc.T(relic.displayName);
        }

        private static void Cast(Row r)
        {
            if (World(out var em) && Own(em, r.Unit))
                CommandRouter.IssueFeraldisOrder(em, r.Unit, Entity.Null, FeraldisOp.CastRelic);
        }

        private static void Unravel(Row r)
        {
            if (World(out var em) && Own(em, r.Unit))
                CommandRouter.IssueFeraldisOrder(em, r.Unit, Entity.Null, FeraldisOp.Unravel, r.Burn.IsOn ? 1 : 0);
        }

        // ── Over their heads ────────────────────────────────────────────────

        private void FloatBars(EntityManager em, EntityQuery q)
        {
            var cam = PresentationState.GameplayCamera;
            int n = 0;
            if (cam != null)
            {
                using var ents = q.ToEntityArray(Allocator.Temp);
                foreach (var e in ents)
                {
                    if (!Own(em, e)) continue;
                    var p = cam.WorldToScreenPoint((Vector3)em.GetComponentData<LocalTransform>(e).Position + Vector3.up * OverHead);
                    if (p.z <= 0f) continue;
                    var g = em.GetComponentData<BoundGlow>(e);
                    var f = FloatAt(n++);
                    f.Root.position = new Vector3(p.x, p.y, 0f);
                    f.Bar.Set(g.Value / g.Max, Ember);
                    string state = State(g);
                    Kit.SetActive(f.Says, state != null);
                    if (state != null) f.Says.text = state;
                }
            }
            HideFloats(n);
        }

        private Float FloatAt(int i)
        {
            while (_floats.Count <= i)
            {
                float k = Screen.height / 1080f;
                var root = Kit.Rect(_over, "Glow");
                root.anchorMin = root.anchorMax = Vector2.zero;
                root.sizeDelta = new Vector2(BarW, BarH) * k;
                var says = Kit.Floating(root, "Says", 13f);
                says.rectTransform.anchorMin = says.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                says.rectTransform.anchoredPosition = new Vector2(0f, 12f * k);
                says.color = SkinText.Of(Ink.Text);
                _floats.Add(new Float { Root = root, Bar = WorldBar.Make(root, "Bar", BarW * k, BarH * k).At(0f, 0f), Says = says });
            }
            Kit.SetActive(_floats[i].Root, true);
            return _floats[i];
        }

        private void HideFloats(int from)
        {
            for (int i = from; i < _floats.Count; i++) Kit.SetActive(_floats[i].Root, false);
        }

        // ── What it reads ───────────────────────────────────────────────────

        private static string State(in BoundGlow g)
            => g.Drinking != 0 ? Loc.T("Drinking blood") : g.Burning != 0 ? Loc.T("Burning its own health")
             : g.Stiff != 0 ? Loc.T("Out of Glow: slow and weak") : null;

        private static bool World(out EntityManager em)
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            bool ok = world != null && world.IsCreated;
            em = ok ? world.EntityManager : default;
            return ok;
        }

        private static bool Own(EntityManager em, Entity e)
            => em.Exists(e) && em.HasComponent<GreatUnit>(e) && em.GetComponentData<Health>(e).Value > 0
               && em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction;
    }
}
