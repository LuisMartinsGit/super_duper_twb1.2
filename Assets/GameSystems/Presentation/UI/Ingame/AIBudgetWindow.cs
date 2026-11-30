// AIBudgetWindow.cs
// OBSERVER MODE: THE VIEWED AI'S BUDGET (developer, 2026-11-29: "a debug
// window for observer mode which shows the impersonated AI's decision
// budget").
//
// While spectating, selecting a unit or building of a faction makes that
// faction the one the screen is seen through (GameSettings.ObserverViewFaction).
// This window shows that faction's AIBudget: the plan and posture it is in, the
// weights its income is split by, what each of the three wallets holds and
// owes, measured income, the savings pot, the reservation, the army's reading
// and its last purchases.
//
// It only READS (AIBudget.FillView copies the state); nothing here can change
// what an AI does. The budget is host-side AI state, so there is none for a
// human player, and none while watching a replay (a replay plays recorded
// commands; the AI does not run).
//
// Toggled by its key (KeyAction.AiBudgetWindow, F8 by default). Open by default
// in the Editor and in development builds, closed in a release build.
// IMGUI, like the sandbox panel: a debug tool, drawn over everything, with no
// prefab to keep in step.

using System.Collections.Generic;
using System.Text;
using UnityEngine;
using EntityWorld = Unity.Entities.World;
using TheWaningBorder.AI;
using TheWaningBorder.Core;
using TheWaningBorder.Economy;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class AIBudgetWindow : MonoBehaviour
    {
        private const int WindowId = 0x41494257;      // any id no other IMGUI window uses
        private const float Width = 540f;
        private const float RefreshSeconds = 0.25f;
        // Column widths of the wallet table.
        private const float ColName = 96f, ColWeight = 52f, ColAmount = 100f;

        /// <summary>The cursor is over the open window: the click belongs to
        /// it, not to the world underneath (InputBlocking).</summary>
        public static bool PointerOver { get; private set; }

        private static readonly string[] WalletNames = { "Advancement", "Military", "Economy" };
        private static readonly string[] ResourceNames = { "supplies", "iron", "veilstone" };

        private readonly AIBudget.View _view = new AIBudget.View();
        private bool _open;
        private Rect _rect = new Rect(320f, 60f, Width, 100f);
        private float _nextRefresh;

        // What OnGUI draws, rebuilt a few times a second in Update so the
        // Layout and Repaint passes of one frame always see the same rows.
        private string _title = "AI budget";
        private string _message;                      // set: the window shows only this
        private readonly string[,] _cells = new string[5, 5];   // 3 wallets + bank + income
        private readonly List<string> _lines = new List<string>(16);
        private readonly List<string> _spends = new List<string>(8);

        private GUIStyle _label, _dim, _head, _num;

        /// <summary>Drawn at its authored size on a 1080-line screen and
        /// larger in proportion above that, so it stays readable at 1440p / 4K.</summary>
        private static float Scale => Mathf.Max(1f, Screen.height / 1080f * 1.15f);
        private static readonly Color Backdrop = new Color(0.05f, 0.07f, 0.10f, 0.94f);

        private void Awake() => _open = Debug.isDebugBuild;

        private void OnDisable() => PointerOver = false;

        private void Update()
        {
            if (!GameSettings.IsSpectating) { PointerOver = false; return; }
            if (TheWaningBorder.Input.KeyBindings.Down(TheWaningBorder.Input.KeyAction.AiBudgetWindow))
                _open = !_open;
            if (!_open) { PointerOver = false; return; }

            // The window is drawn scaled (Scale), so the cursor is too.
            var m = UnityEngine.Input.mousePosition;
            float k = Scale;
            PointerOver = _rect.Contains(new Vector2(m.x / k, (Screen.height - m.y) / k));

            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            Rebuild();
        }

        private void Rebuild()
        {
            _lines.Clear();
            _spends.Clear();
            _message = null;

            var viewed = GameSettings.ObserverViewFaction;
            if (viewed == null)
            {
                _title = "AI budget";
                _message = "Select a unit or building of an AI to see its budget.";
                return;
            }
            Faction faction = viewed.Value;
            _title = "AI budget - " + faction;

            if (GameSettings.WatchingReplay)
            {
                _message = "No AI budget in a replay: a replay plays the recorded orders, the AI does not run.";
                return;
            }
            if (!AIBudget.FillView(faction, _view))
            {
                _message = faction + " has no AI budget: it is a player, or its AI has not thought yet.";
                return;
            }

            var v = _view;
            if (v.HasContext)
                _title += "  (" + v.Difficulty + ", " + v.Personality + ")";
            _lines.Add((v.HasContext ? "Plan " + v.Plan + "   Posture " + v.Posture + "   " : "")
                       + (v.Age >= 0f ? "read " + v.Age.ToString("0.0") + " s ago" : ""));

            // The wallet table.
            float[] sum = new float[3];
            for (int c = 0; c < 3; c++)
            {
                _cells[c, 0] = WalletNames[c];
                _cells[c, 1] = (v.Weights[c] * 100f).ToString("0") + "%";
                for (int r = 0; r < 3; r++)
                {
                    sum[r] += v.Wallets[c, r];
                    string cell = ((int)v.Wallets[c, r]).ToString();
                    if (v.Owes[c, r] >= 1f) cell += " <color=#ff9a80>(owes " + (int)v.Owes[c, r] + ")</color>";
                    _cells[c, 2 + r] = cell;
                }
            }
            // The real bank beside the wallets' sum: they should agree, less the pot.
            _cells[3, 0] = "Bank";
            _cells[3, 1] = "";
            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            FactionResources res = default;
            bool haveBank = world != null && world.IsCreated
                            && FactionEconomy.TryGetResources(world.EntityManager, faction, out res);
            int[] bank = { res.Supplies, res.Iron, res.Veilstone };
            for (int r = 0; r < 3; r++) _cells[3, 2 + r] = haveBank ? bank[r].ToString() : "?";
            _cells[4, 0] = "Income /min";
            _cells[4, 1] = "";
            for (int r = 0; r < 3; r++) _cells[4, 2 + r] = (v.IncomePerSecond[r] * 60f).ToString("0");

            // Savings pot.
            if (v.SaveKey != null)
                _lines.Add("Savings pot for <b>" + v.SaveKey + "</b> (" + (v.SaveShare * 100f).ToString("0") + "% of income): "
                           + Progress(v.Saved, v.SaveGoal));
            else
                _lines.Add("<color=#9aa0a6>Savings pot: not saving</color>");

            // Reservation.
            if (v.HoldSecondsLeft > 0f && (v.Held[0] >= 1f || v.Held[1] >= 1f || v.Held[2] >= 1f))
                _lines.Add("Held back from every spender: " + Amounts(v.Held[0], v.Held[1], v.Held[2])
                           + "  (priority " + v.HoldPriority + ", " + v.HoldSecondsLeft.ToString("0") + " s left)");
            else if (v.HoldSecondsLeft > 0f)
                _lines.Add("<color=#9aa0a6>A hold is armed (priority " + v.HoldPriority + ", "
                           + v.HoldSecondsLeft.ToString("0") + " s left) but the bank has nothing spare to hold</color>");
            else
                _lines.Add("<color=#9aa0a6>Nothing held back</color>");

            // Army.
            if (v.ArmyKnown)
            {
                var sb = new StringBuilder();
                sb.Append("Army ").Append(v.ArmyAlive).Append(" / ").Append(v.ArmyDesired).Append(" wanted");
                if (!v.ArmyUnitCost.IsZero)
                    sb.Append("   next unit ").Append(Amounts(v.ArmyUnitCost.Supplies, v.ArmyUnitCost.Iron, v.ArmyUnitCost.Veilstone));
                if (!v.ArmyCanAbsorb) sb.Append("   <color=#ffd27a>cannot train more now (no trainer, queues full or population capped)</color>");
                if (v.RateDeficit) sb.Append("   <color=#ff9a80>behind its unit rate</color>");
                _lines.Add(sb.ToString());
            }
            else _lines.Add("<color=#9aa0a6>Army: no recent reading</color>");

            string shortOf = "";
            for (int r = 0; r < 3; r++)
                if (v.MilitaryShort[r]) shortOf += (shortOf.Length > 0 ? ", " : "") + ResourceNames[r];
            if (shortOf.Length > 0) _lines.Add("<color=#ff9a80>Army purchases refused for want of: " + shortOf + "</color>");

            _lines.Add(v.MilVeilClaim
                ? "Veilstone earmarked for the army: " + (int)v.MilVeilCredit
                : "<color=#9aa0a6>No veilstone earmarked for the army</color>");

            if (v.TrainersKnown)
                _lines.Add("Trainers " + v.Trainers + ", " + v.TrainersIdle + " below their queue depth"
                           + (v.UnitsFirst ? "   (units before economy)" : ""));

            // Purchases, newest first.
            float now = SimClock.Now;
            for (int i = v.Spends.Count - 1; i >= 0; i--)
            {
                var s = v.Spends[i];
                _spends.Add((now - s.At).ToString("0") + " s ago   " + WalletNames[(int)s.Category] + "   "
                            + Amounts(s.Cost.Supplies, s.Cost.Iron, s.Cost.Veilstone));
            }
        }

        private static string Amounts(float s, float i, float v)
            => (int)s + " supplies, " + (int)i + " iron, " + (int)v + " veilstone";

        private static string Progress(float[] saved, float[] goal)
        {
            var sb = new StringBuilder();
            for (int r = 0; r < 3; r++)
            {
                if (goal[r] <= 0f) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append((int)saved[r]).Append(" / ").Append((int)goal[r]).Append(' ').Append(ResourceNames[r]);
            }
            return sb.Length > 0 ? sb.ToString() : "nothing to save";
        }

        private void EnsureStyles()
        {
            if (_label != null) return;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 12, richText = true, wordWrap = true };
            _dim = new GUIStyle(_label) { fontSize = 11, normal = { textColor = new Color(0.62f, 0.65f, 0.68f) } };
            _head = new GUIStyle(_label) { fontStyle = FontStyle.Bold, fontSize = 11, alignment = TextAnchor.MiddleRight,
                                           normal = { textColor = new Color(0.62f, 0.65f, 0.68f) } };
            _num = new GUIStyle(_label) { alignment = TextAnchor.MiddleRight, wordWrap = false };
        }

        private void OnGUI()
        {
            if (!_open || !GameSettings.IsSpectating) return;
            EnsureStyles();
            float k = Scale;
            var was = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            _rect.width = Width;
            _rect.height = 0f;   // GUILayout.Window grows it to its content
            _rect = GUILayout.Window(WindowId, _rect, Draw, _title);
            // Kept on screen.
            _rect.x = Mathf.Clamp(_rect.x, 0f, Mathf.Max(0f, Screen.width / k - _rect.width));
            _rect.y = Mathf.Clamp(_rect.y, 0f, Mathf.Max(0f, Screen.height / k - 40f));
            GUI.matrix = was;
        }

        private void Draw(int id)
        {
            // An opaque ground: the stock window is see-through, and the map
            // behind it made the numbers hard to read.
            if (Event.current.type == EventType.Repaint)
            {
                var tint = GUI.color;
                GUI.color = Backdrop;
                GUI.DrawTexture(new Rect(1f, 18f, _rect.width - 2f, _rect.height - 19f), Texture2D.whiteTexture);
                GUI.color = tint;
            }
            if (_message != null)
            {
                GUILayout.Label(_message, _label);
            }
            else
            {
                if (_lines.Count > 0) GUILayout.Label(_lines[0], _dim);

                GUILayout.BeginHorizontal();
                GUILayout.Label("wallet", _dim, GUILayout.Width(ColName));
                GUILayout.Label("share", _head, GUILayout.Width(ColWeight));
                for (int r = 0; r < 3; r++) GUILayout.Label(ResourceNames[r], _head, GUILayout.Width(ColAmount + 20f));
                GUILayout.EndHorizontal();
                for (int row = 0; row < 5; row++)
                {
                    if (row == 3) GUILayout.Space(4f);
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(_cells[row, 0] ?? "", row < 3 ? _label : _dim, GUILayout.Width(ColName));
                    GUILayout.Label(_cells[row, 1] ?? "", _num, GUILayout.Width(ColWeight));
                    for (int r = 0; r < 3; r++)
                        GUILayout.Label(_cells[row, 2 + r] ?? "", _num, GUILayout.Width(ColAmount + 20f));
                    GUILayout.EndHorizontal();
                }
                GUILayout.Label("\"owes\": that wallet bought something it could not cover and borrowed the rest from the other two. " +
                                "It repays them out of its share of income.", _dim);
                GUILayout.Space(4f);

                for (int i = 1; i < _lines.Count; i++) GUILayout.Label(_lines[i], _label);

                GUILayout.Space(4f);
                GUILayout.Label(_spends.Count > 0 ? "Last purchases through the wallets" : "No purchases through the wallets yet", _dim);
                for (int i = 0; i < _spends.Count; i++) GUILayout.Label(_spends[i], _label);
            }
            GUILayout.Label(TheWaningBorder.Input.KeyBindings.Get(TheWaningBorder.Input.KeyAction.AiBudgetWindow)
                            + " hides this window. Drag it by its title.", _dim);
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
        }
    }
}
