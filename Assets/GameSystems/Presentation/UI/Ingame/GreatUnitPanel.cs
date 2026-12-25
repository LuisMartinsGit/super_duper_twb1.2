// GreatUnitPanel.cs
// The Glow of the Feraldis great units (docs/Design/Age_1_Feraldis.md,
// amendment 2026-12-20): a small bar over each of the player's own, and one row
// per selected great unit with its Glow, what it is living on, its relic button
// and whether it may burn its own health. Orders go through CommandRouter.

using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Feraldis;
using TheWaningBorder.Input;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class GreatUnitPanel : MonoBehaviour
    {
        private const float RefHeight = 1080f;
        private const float RowHeight = 34f;
        private const float Width = 640f;
        /// <summary>Under the resource bar, in 1080p units.</summary>
        private const float Top = 74f;
        private const int MaxRows = 6;

        private static readonly Color Bone = new Color(0.90f, 0.86f, 0.78f);
        private static readonly Color Blood = new Color(0.95f, 0.20f, 0.14f);
        /// <summary>Glow. Not red: a red bar over a unit reads as an enemy's health.</summary>
        private static readonly Color Ember = new Color(1f, 0.56f, 0.10f);
        private static readonly Color Ink = new Color(0.07f, 0.055f, 0.05f, 0.90f);

        private static readonly ComponentType[] QT_Great =
            { ComponentType.ReadOnly<GreatUnit>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<BoundGlow>() };
        private static CachedEntityQuery QC_Great;

        private static GreatUnitPanel _instance;
        private Rect _screenRect;
        private readonly List<Entity> _rows = new List<Entity>();
        private GUIStyle _text, _centred, _button;

        /// <summary>The mouse is on the rows, so clicks are not for the world.</summary>
        public static bool PointerOver
        {
            get
            {
                if (_instance == null) return false;
                var m = UnityEngine.Input.mousePosition;
                return _instance._screenRect.Contains(new Vector2(m.x, Screen.height - m.y));
            }
        }

        private void Awake() => _instance = this;
        private void OnDestroy() { if (_instance == this) _instance = null; }

        private void OnGUI()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || PresentationState.LoadingOverlayVisible) return;
            var em = world.EntityManager;
            var q = QC_Great.Get(em, QT_Great);
            // Rows are fixed at Layout, so IMGUI sees the same controls in every event of a frame.
            if (Event.current.type == EventType.Layout)
            {
                _rows.Clear();
                var sel = SelectionSystem.CurrentSelection;
                if (sel != null && !q.IsEmptyIgnoreFilter)
                    foreach (var e in sel)
                        if (_rows.Count < MaxRows && Own(em, e)) _rows.Add(e);
                if (_rows.Count == 0) _screenRect = default;
            }
            if (q.IsEmptyIgnoreFilter) return;

            Styles();
            float k = Screen.height / RefHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            if (Event.current.type == EventType.Repaint) FloatingBars(em, q, k);
            if (_rows.Count > 0)
            {
                var area = new Rect((Screen.width / k - Width) * 0.5f, Top, Width, RowHeight * _rows.Count + 8f);
                _screenRect = new Rect(area.x * k, area.y * k, area.width * k, area.height * k);
                Fill(area, Ink);
                Fill(new Rect(area.x, area.y, 3f, area.height), Blood);
                for (int i = 0; i < _rows.Count; i++)
                    if (Own(em, _rows[i]))
                        Row(em, _rows[i], new Rect(area.x + 12f, area.y + 4f + i * RowHeight, Width - 20f, RowHeight - 6f));
            }
            GUI.matrix = Matrix4x4.identity;
        }

        private void Row(EntityManager em, Entity e, Rect r)
        {
            var g = em.GetComponentData<BoundGlow>(e);
            var l = em.GetComponentData<BoundLoadout>(e);
            var t = em.GetComponentData<BoundTimers>(e);
            string name = em.HasComponent<DisplayName>(e) ? em.GetComponentData<DisplayName>(e).Value.ToString() : "";
            GUI.Label(new Rect(r.x, r.y, 150f, r.height), Loc.T(name), _text);

            var bar = new Rect(r.x + 152f, r.y + 4f, 178f, r.height - 8f);
            Fill(bar, new Color(0.16f, 0.13f, 0.12f));
            Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(g.Value / g.Max), bar.height), Ember);
            string state = State(g);
            GUI.Label(bar, state ?? string.Format(Loc.T("Glow {0:0}/{1:0}  {2:+0.0;-0.0}"), g.Value, g.Max, g.Refill - g.Drain), _centred);

            var relic = BoundBindings.Get(l.Relic);
            if (relic != null && relic.castCooldown > 0f)
            {
                GUI.enabled = t.RelicCooldown <= 0f && g.Value >= relic.castGlow && g.Stiff == 0;
                string label = t.RelicActive > 0f ? string.Format("{0}: {1:0}", Loc.T(relic.displayName), t.RelicActive)
                    : t.RelicCooldown > 0f ? string.Format("{0} ({1:0})", Loc.T(relic.displayName), t.RelicCooldown)
                    : Loc.T(relic.displayName);
                if (GUI.Button(new Rect(r.x + 340f, r.y, 136f, r.height), label, _button))
                    CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, FeraldisOp.CastRelic);
                GUI.enabled = true;
            }
            bool burn = g.Unravel != 0;
            if (GUI.Button(new Rect(r.x + 482f, r.y, 136f, r.height), burn ? Loc.T("Burn health: on") : Loc.T("Burn health: off"), _button))
                CommandRouter.IssueFeraldisOrder(em, e, Entity.Null, FeraldisOp.Unravel, burn ? 0 : 1);
        }

        private void FloatingBars(EntityManager em, EntityQuery q, float k)
        {
            var cam = PresentationState.GameplayCamera;
            if (cam == null) return;
            using var ents = q.ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
            {
                if (!Own(em, e)) continue;
                var g = em.GetComponentData<BoundGlow>(e);
                var p = cam.WorldToScreenPoint((Vector3)em.GetComponentData<LocalTransform>(e).Position + Vector3.up * 5f);
                if (p.z <= 0f) continue;
                var r = new Rect(p.x / k - 36f, (Screen.height - p.y) / k, 72f, 6f);
                Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0f, 0f, 0f, 0.8f));
                Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(g.Value / g.Max), r.height), Ember);
                string state = State(g);
                if (state != null) GUI.Label(new Rect(r.center.x - 100f, r.y - 22f, 200f, 20f), state, _centred);
            }
        }

        private static string State(in BoundGlow g)
            => g.Drinking != 0 ? Loc.T("Drinking blood") : g.Burning != 0 ? Loc.T("Burning its own health")
             : g.Stiff != 0 ? Loc.T("Out of Glow: slow and weak") : null;

        private static bool Own(EntityManager em, Entity e)
            => em.Exists(e) && em.HasComponent<GreatUnit>(e) && em.GetComponentData<Health>(e).Value > 0
               && em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction;

        private static void Fill(Rect r, Color c)
        {
            var was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }

        private void Styles()
        {
            if (_text != null) return;
            _text = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleLeft, wordWrap = false, normal = { textColor = Bone } };
            _centred = new GUIStyle(_text) { fontSize = 13, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 13, wordWrap = false };
        }
    }
}
