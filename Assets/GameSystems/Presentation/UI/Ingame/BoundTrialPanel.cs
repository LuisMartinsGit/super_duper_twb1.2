// BoundTrialPanel.cs
// The panel of the Bound Trial scenario (docs/Design/Feraldis_The_Bound.md):
// the selected Barrow Reaver's health, Glow and three slots; what can be
// researched and fitted; its two orders; and the trial's own controls. Small
// Glow bars float over every Reaver.
//
// IMGUI and scenario-only, like SandboxPanel: mounted by BoundTrialDriver and
// nothing else. BoundBindings owns every rule; this only shows and asks.

using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Transforms;
using UnityEngine;
using TheWaningBorder.Core;
using TheWaningBorder.Economy;
using TheWaningBorder.Feraldis;
using TheWaningBorder.Input;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class BoundTrialPanel : MonoBehaviour
    {
        /// <summary>What the scenario does when asked; set by its driver.</summary>
        public Action<int> SendWave;
        public Action SpillBlood;
        public Action Restart;
        public Func<string> Report;
        public List<Entity> Reavers;

        private static BoundTrialPanel _instance;
        private Rect _screenRect;

        /// <summary>The mouse is on the panel, so clicks are not for the world.</summary>
        public static bool PointerOver
        {
            get
            {
                if (_instance == null) return false;
                var m = UnityEngine.Input.mousePosition;
                return _instance._screenRect.Contains(new Vector2(m.x, Screen.height - m.y));
            }
        }

        private const float W = 430f;      // in 1080p units
        private const float Top = 8f;
        private const float RefHeight = 1080f;

        private static readonly Color Bone = new Color(0.90f, 0.86f, 0.78f);
        private static readonly Color Dim = new Color(0.62f, 0.58f, 0.52f);
        private static readonly Color Blood = new Color(0.95f, 0.20f, 0.14f);
        private static readonly Color Ink = new Color(0.07f, 0.055f, 0.05f, 0.94f);

        private Entity _unit;
        private BoundSlot _slot;
        private string _message;
        private float _messageUntil;
        private float _height = 600f;
        private GUIStyle _text, _small, _line, _title, _button, _slotButton;

        private void Awake() => _instance = this;
        private void OnDestroy() { if (_instance == this) _instance = null; }

        private void OnGUI()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || Reavers == null || PresentationState.LoadingOverlayVisible) return;
            var em = world.EntityManager;
            Styles();

            float k = Screen.height / RefHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            FloatingBars(em, k);
            PickUnit(em);

            var area = new Rect(Screen.width / k - W - 8f, Top, W, _height);
            _screenRect = new Rect(area.x * k, area.y * k, area.width * k, area.height * k);
            Fill(area, Ink);
            Fill(new Rect(area.x, area.y, 3f, area.height), Blood);
            GUILayout.BeginArea(new Rect(area.x + 14f, area.y + 8f, W - 26f, RefHeight));
            float end = Body(em);
            GUILayout.EndArea();
            if (Event.current.type == EventType.Repaint) _height = end + 18f;
            GUI.matrix = Matrix4x4.identity;
        }

        private float Body(EntityManager em)
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < Reavers.Count; i++)
            {
                bool alive = Alive(em, Reavers[i]);
                GUI.enabled = alive;
                GUI.color = Reavers[i] == _unit ? Blood : Color.white;
                if (GUILayout.Button(alive ? "Reaver " + (i + 1) : "Fallen", _button)) Select(Reavers[i]);
                GUI.color = Color.white;
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            if (Alive(em, _unit)) Unit(em);
            else GUILayout.Label("No Reaver left. Restart the trial below.", _text);

            GUILayout.Space(8f);
            Trial(em);
            if (Time.unscaledTime < _messageUntil) Say(_message, Blood);
            GUILayout.Label(GUIContent.none, _small, GUILayout.Height(1f));
            return GUILayoutUtility.GetLastRect().yMax;
        }

        // ── the unit ──────────────────────────────────────────────────────

        private void Unit(EntityManager em)
        {
            var g = em.GetComponentData<BoundGlow>(_unit);
            var l = em.GetComponentData<BoundLoadout>(_unit);
            var t = em.GetComponentData<BoundTimers>(_unit);
            var hp = em.GetComponentData<Health>(_unit);
            var d = em.GetComponentData<Defense>(_unit);

            GUILayout.Label("Barrow Reaver", _title);
            Bar($"Health  {hp.Value} / {hp.Max}", hp.Value / (float)hp.Max, new Color(0.35f, 0.62f, 0.28f), g.Burned / hp.Max);
            Bar($"Glow  {g.Value:0} / {g.Max:0}", g.Value / g.Max, Blood, 0f);
            GUILayout.BeginHorizontal();
            Say(State(g), g.Stiff != 0 || g.Drinking != 0 || g.Burning != 0 ? Blood : Bone, _line);
            GUILayout.FlexibleSpace();
            Say($"+{g.Refill:0.0}  -{g.Drain:0.0} a second", Dim, _line);
            GUILayout.EndHorizontal();
            Say($"Armour {d.Melee} melee, {d.Ranged} ranged, {d.Siege} siege     Damage x{g.DamageMult:0.00}     Speed x{g.SpeedMult:0.00}", Dim);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button(g.Unravel != 0 ? "Burn own health: ON" : "Burn own health: off", _button, GUILayout.Width(196f)))
                BoundBindings.SetUnravel(em, _unit, g.Unravel == 0);
            var relic = BoundBindings.Get(l.Relic);
            if (relic != null && relic.castCooldown > 0f)
            {
                GUI.enabled = t.RelicCooldown <= 0f && g.Value >= relic.castGlow && g.Stiff == 0;
                string label = t.RelicActive > 0f ? $"{relic.displayName}: {t.RelicActive:0} s"
                    : t.RelicCooldown > 0f ? $"{relic.displayName} in {t.RelicCooldown:0} s"
                    : $"{relic.displayName} ({relic.castGlow:0} Glow)";
                if (GUILayout.Button(label, _button) && !BoundBindings.CastRelic(em, _unit, out string why)) Tell(why);
                GUI.enabled = true;
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 3; i++)
            {
                var slot = (BoundSlot)i;
                var worn = BoundBindings.Get(BoundBindings.In(l, slot));
                GUI.color = slot == _slot ? Blood : Color.white;
                if (GUILayout.Button($"{slot.ToString().ToUpperInvariant()}\n{(worn == null ? "empty" : worn.displayName)}",
                        _slotButton, GUILayout.Width((W - 34f) / 3f), GUILayout.Height(46f))) _slot = slot;
                GUI.color = Color.white;
            }
            GUILayout.EndHorizontal();
            Bindings(em, l);
        }

        private void Bindings(EntityManager em, in BoundLoadout l)
        {
            var f = em.GetComponentData<FactionTag>(_unit).Value;
            if (_slot == BoundSlot.Relic) Say("Wildcard: takes a relic or any other binding.", Dim);
            var list = BoundBindings.Cfg.bindings;
            for (int i = 0; i < list.Length; i++)
            {
                var b = list[i];
                byte id = (byte)(i + 1);
                if (!BoundBindings.Fits(b, _slot)) continue;
                bool worn = l.Arms == id || l.Armour == id || l.Relic == id;

                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                Say(b.displayName + (b.drain > 0f ? $"   -{b.drain:0.#} Glow/s" : ""), worn ? Blood : Bone);
                Say(b.description, Dim);
                GUILayout.EndVertical();

                var wide = GUILayout.Width(142f);
                float left = BoundBindings.ResearchLeft(em, f, id);
                if (worn) { GUI.enabled = false; GUILayout.Button("Worn", _button, wide); }
                else if (BoundBindings.Known(f, id))
                {
                    string no = BoundBindings.RefuseFit(em, _unit, _slot, id);
                    GUI.enabled = no == null;
                    if (GUILayout.Button(no == null ? $"Fit  {b.fitIron} I  {b.fitVeilstone} V" : no, _button, wide)
                        && !BoundBindings.Fit(em, _unit, _slot, id, out string why)) Tell(why);
                }
                else if (left > 0f) { GUI.enabled = false; GUILayout.Button($"Researching {left:0} s", _button, wide); }
                else if (GUILayout.Button($"Research  {b.researchIron} I  {b.researchVeilstone} V", _button, wide)
                         && !BoundBindings.Research(em, f, id, out string why)) Tell(why);
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Space(2f);
            }
        }

        private static string State(in BoundGlow g)
            => g.Drinking != 0 ? "Drinking blood" : g.Burning != 0 ? "Burning its own health"
             : g.Stiff != 0 ? "Stiffened" : g.Fighting > 0f ? "Fighting" : "At rest";

        // ── the trial ─────────────────────────────────────────────────────

        private void Trial(EntityManager em)
        {
            GUILayout.Label("The trial", _title);
            if (FactionEconomy.TryGetResources(em, Faction.Blue, out var r))
                Say($"Iron (I) {r.Iron}     Veilstone (V) {r.Veilstone}", Bone);
            Stepper("Veilstone territories held", ref BoundBindings.TrialVeilstoneTerritories, 0, BoundBindings.Cfg.veilstoneTerritoryCap);
            Stepper("Great Forge level", ref BoundBindings.TrialForgeLevel, 1, 3);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Swordsmen", _button)) SendWave?.Invoke(0);
            if (GUILayout.Button("Mixed army", _button)) SendWave?.Invoke(1);
            if (GUILayout.Button("Full assault", _button)) SendWave?.Invoke(2);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Spill blood", _button)) SpillBlood?.Invoke();
            if (GUILayout.Button("Restart", _button)) Restart?.Invoke();
            GUILayout.EndHorizontal();
            if (Report != null) Say(Report(), Dim);
        }

        private void Stepper(string label, ref int value, int min, int max)
        {
            GUILayout.BeginHorizontal();
            Say($"{label}: {value}", Bone, _line);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("-", _button, GUILayout.Width(34f))) value = Mathf.Max(min, value - 1);
            if (GUILayout.Button("+", _button, GUILayout.Width(34f))) value = Mathf.Min(max, value + 1);
            GUILayout.EndHorizontal();
        }

        // ── helpers ───────────────────────────────────────────────────────

        private void PickUnit(EntityManager em)
        {
            // Follow the game's own selection; keep the last Reaver otherwise.
            var sel = SelectionSystem.CurrentSelection;
            if (sel != null)
                foreach (var e in sel)
                    if (Alive(em, e)) { if (!sel.Contains(_unit) || !Alive(em, _unit)) _unit = e; return; }
            if (Alive(em, _unit)) return;
            foreach (var e in Reavers) if (Alive(em, e)) { _unit = e; return; }
        }

        public void Select(Entity e)
        {
            _unit = e;
            SelectionSystem.ClearSelection();
            SelectionSystem.AddToSelection(e);
        }

        /// <summary>Open a slot's list (the screenshot probe uses it too).</summary>
        public void ShowSlot(BoundSlot slot) => _slot = slot;

        private static bool Alive(EntityManager em, Entity e)
            => e != Entity.Null && em.Exists(e) && em.HasComponent<BoundGlow>(e) && em.GetComponentData<Health>(e).Value > 0;

        private void Tell(string why) { _message = why; _messageUntil = Time.unscaledTime + 3f; }

        private void FloatingBars(EntityManager em, float k)
        {
            var cam = PresentationState.GameplayCamera;
            if (cam == null || Event.current.type != EventType.Repaint) return;
            foreach (var e in Reavers)
            {
                if (!Alive(em, e)) continue;
                var g = em.GetComponentData<BoundGlow>(e);
                var p = cam.WorldToScreenPoint((Vector3)em.GetComponentData<LocalTransform>(e).Position + Vector3.up * 5f);
                if (p.z <= 0f) continue;
                var r = new Rect(p.x / k - 42f, (Screen.height - p.y) / k, 84f, 7f);
                Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(0f, 0f, 0f, 0.8f));
                Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(g.Value / g.Max), r.height), Blood);
                if (g.Stiff != 0 || g.Drinking != 0 || g.Burning != 0)
                {
                    GUI.color = Bone;
                    GUI.Label(new Rect(r.center.x - 100f, r.y - 22f, 200f, 20f), State(g), CentredSmall());
                    GUI.color = Color.white;
                }
            }
        }

        private GUIStyle _centred;
        private GUIStyle CentredSmall()
            => _centred ??= new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };

        private void Bar(string label, float fill, Color colour, float lost)
        {
            var r = GUILayoutUtility.GetRect(10f, 20f, GUILayout.ExpandWidth(true));
            Fill(r, new Color(0.16f, 0.13f, 0.12f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill), r.height), colour);
            if (lost > 0f) Fill(new Rect(r.xMax - r.width * lost, r.y, r.width * lost, r.height), new Color(0.35f, 0.06f, 0.05f));
            GUI.Label(new Rect(r.x + 6f, r.y, r.width, r.height), label, _small);
            GUILayout.Space(3f);
        }

        private void Say(string s, Color c, GUIStyle style = null)
        {
            GUI.contentColor = c;
            GUILayout.Label(s, style ?? _small);
            GUI.contentColor = Color.white;
        }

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
            _text = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, normal = { textColor = Bone } };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true, margin = new RectOffset(0, 0, 0, 0), padding = new RectOffset(0, 0, 1, 1), normal = { textColor = Color.white } };
            _line = new GUIStyle(_small) { wordWrap = false };
            _title = new GUIStyle(_text) { fontSize = 19, fontStyle = FontStyle.Bold };
            _button = new GUIStyle(GUI.skin.button) { fontSize = 13, wordWrap = false };
            _slotButton = new GUIStyle(_button) { fontSize = 12 };
        }
    }
}
