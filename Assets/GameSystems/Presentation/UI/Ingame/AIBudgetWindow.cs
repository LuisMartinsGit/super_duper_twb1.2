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
// in the Editor and in development builds, closed in a release build. It can be
// taken by its title and put elsewhere.

using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EntityWorld = Unity.Entities.World;
using TheWaningBorder.AI;
using TheWaningBorder.Core;
using TheWaningBorder.Economy;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class AIBudgetWindow : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;

        // In screen points.
        private const float Wide = 560f, In = 24f, RowH = 26f;
        private const float ShareX = 150f, ShareW = 62f, FirstCol = 330f, ColW = 102f;
        private const int MostLines = 8, MostSpends = 8;

        private static readonly string[] WalletNames = { "Advancement", "Military", "Economy" };
        private static readonly string[] ResourceNames = { "supplies", "iron", "veilstone" };

        private readonly AIBudget.View _view = new AIBudget.View();
        private bool _open;
        private float _nextRefresh;
        private int _madeAt;

        // What the window says, put together a few times a second.
        private string _title = "AI budget";
        private string _under = "";                   // difficulty, personality, plan, posture
        private string _message;                      // set: the window shows only this
        private readonly string[,] _cells = new string[5, 5];   // 3 wallets + bank + income
        private readonly float[] _shares = new float[3];
        private readonly List<string> _lines = new List<string>(16);
        private readonly List<string> _spends = new List<string>(8);

        // The window.
        private RectTransform _win, _table;
        private TMP_Text _titleText, _underText, _messageText, _spendsText;
        private readonly TMP_Text[,] _cellTexts = new TMP_Text[5, 5];
        private readonly SkinBar[] _shareBars = new SkinBar[3];
        private readonly List<TMP_Text> _lineTexts = new List<TMP_Text>();
        private readonly List<TMP_Text> _spendTexts = new List<TMP_Text>();

        private void Awake() => _open = Debug.isDebugBuild;

        private void Update()
        {
            if (GameSettings.IsSpectating && KeyBindings.Down(KeyAction.AiBudgetWindow)) _open = !_open;
            bool show = _open && GameSettings.IsSpectating;
            if (show && _win == null) Build();
            if (_win != null) Kit.SetActive(_win, show);
            if (!show || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            Rebuild();
            Write();
        }

        private void OnDisable()
        {
            if (_win != null) Kit.SetActive(_win, false);
        }

        private void Rebuild()
        {
            _lines.Clear();
            _spends.Clear();
            _message = null;
            _under = "";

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
            _under = (v.HasContext ? v.Difficulty + ", " + v.Personality + "     plan " + v.Plan + "     posture " + v.Posture + "     " : "")
                     + (v.Age >= 0f ? "read " + v.Age.ToString("0.0") + " s ago" : "");

            // The wallet table.
            float[] sum = new float[3];
            bool owes = false;
            for (int c = 0; c < 3; c++)
            {
                _cells[c, 0] = WalletNames[c];
                _cells[c, 1] = (v.Weights[c] * 100f).ToString("0") + "%";
                _shares[c] = v.Weights[c];
                for (int r = 0; r < 3; r++)
                {
                    sum[r] += v.Wallets[c, r];
                    string cell = ((int)v.Wallets[c, r]).ToString();
                    if (v.Owes[c, r] >= 1f)
                    {
                        cell += " <color=#ff9a80>-" + (int)v.Owes[c, r] + "</color>";
                        owes = true;
                    }   // borrowed from the other two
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

            if (owes) _lines.Add("<color=#ff9a80>Red</color><color=#9aa0a6>: borrowed from the other two wallets for something it could not cover, "
                                 + "and repaid out of its share of income</color>");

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

        // ── The window ──────────────────────────────────────────────────────

        private void Build()
        {
            _madeAt = Time.frameCount;
            var root = Kit.Overlay(transform, "AIBudget_Canvas", 95, out float high);
            _win = Kit.Rect(root, "AIBudget");
            _win.anchorMin = _win.anchorMax = Vector2.zero;
            _win.pivot = new Vector2(0f, 1f);
            _win.anchoredPosition = new Vector2(130f, high - 74f) * Kit.U;
            _win.sizeDelta = new Vector2(Wide, 420f) * Kit.U;
            Kit.Window(_win);

            // The whole head is its handle.
            var handle = Kit.Flat(_win, "Handle", Color.clear, ray: true).rectTransform;
            FromTop(handle, 0f, 0f, Wide, 56f);
            handle.gameObject.AddComponent<SkinDrag>().Window = _win;
            _titleText = Line(_win, "Title", In, 30f, 21f, Ink.Accent, Face.Title, Side.Left, 400f);
            var hint = Line(_win, "Hint", Wide - In, 30f, 13f, Ink.Dim, Face.Text, Side.Right, 120f);
            hint.text = KeyBindings.NameOf(KeyBindings.Get(KeyAction.AiBudgetWindow)) + " hides it";
            _underText = Line(_win, "Under", In, 56f, 14f, Ink.Dim, Face.Text, Side.Left, Wide - In * 2f).Shrink();
            _messageText = Wrapped(_win, "Message", 15f, Ink.Text);

            _table = Kit.Rect(_win, "Table");
            FromTop(_table, 0f, 72f, Wide, 176f);
            string[] heads = { "res_Supplies", "res_Iron", "res_Veilstone" };
            for (int c = 0; c < 3; c++)
            {
                var icon = Kit.Piece(_table, "Resource", heads[c]);
                icon.preserveAspect = true;
                FromTop(icon.rectTransform, FirstCol + c * ColW - 26f, 0f, 24f, 24f);
            }
            for (int row = 0; row < 5; row++)
            {
                float y = 38f + row * RowH + (row >= 3 ? 10f : 0f);
                var ink = row < 3 ? Ink.Text : Ink.Dim;
                _cellTexts[row, 0] = Line(_table, "Name", In, y, 15f, ink, row < 3 ? Face.Bold : Face.Text, Side.Left, 122f);
                _cellTexts[row, 1] = Line(_table, "Share", ShareX + ShareW + 48f, y, 14.5f, ink, Face.Text, Side.Right, 44f);
                for (int c = 0; c < 3; c++)
                    _cellTexts[row, 2 + c] = Line(_table, "Amount", FirstCol + c * ColW, y, 15f, ink, Face.Text, Side.Right, ColW - 6f).Shrink();
                if (row >= 3) continue;
                _shareBars[row] = Kit.Bar(_table, "Bar", ShareX, 0f, ShareW, 6f, Color.white, Color.white).Tint(Ink.Accent);
                FromTop((RectTransform)_shareBars[row].transform, ShareX, y - 3f, ShareW, 6f);
            }
            var rule = Kit.Rule(_table, 0f, 1f, 0f).rectTransform;
            FromTop(rule, In - 5f, 38f + 2.5f * RowH - 1f, Wide - In * 2f + 10f, 12f);
            _spendsText = Line(_win, "Purchases", In, 0f, 14f, Ink.Accent, Face.Bold, Side.Left, Wide - In * 2f);
        }

        /// <summary>Places something by how far its upper edge is from the window's.</summary>
        private static void FromTop(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y) * Kit.U;
            rt.sizeDelta = new Vector2(w, h) * Kit.U;
        }

        private static TMP_Text Line(Transform parent, string name, float x, float y, float size, Ink ink, Face face, Side side, float w)
        {
            var t = Kit.Text(parent, name, 0f, 0f, "", size, ink, face, side, w);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0f, 1f);
            t.rectTransform.anchoredPosition = new Vector2(x, -y) * Kit.U;
            return t;
        }

        private static TMP_Text Wrapped(Transform parent, string name, float size, Ink ink)
        {
            var t = Kit.Paragraph(parent, name, 0f, 0f, Wide - In * 2f, 20f, "", size, ink);
            FromTop(t.rectTransform, In, 0f, Wide - In * 2f, 20f);
            return t;
        }

        /// <summary>Writes what Rebuild found and packs it from the top; the
        /// window is as high as what it has to say.</summary>
        private void Write()
        {
            bool full = _message == null;
            _titleText.text = _title;
            _underText.text = _under;
            Kit.SetActive(_messageText, !full);
            Kit.SetActive(_table, full);
            Kit.SetActive(_spendsText, full);
            float y = 72f;
            if (!full)
            {
                _messageText.text = _message;
                y = Under(_messageText, 62f) + 8f;
            }
            else
            {
                for (int row = 0; row < 5; row++)
                    for (int c = 0; c < 5; c++) _cellTexts[row, c].text = _cells[row, c] ?? "";
                for (int c = 0; c < 3; c++) _shareBars[c].Value = Mathf.Clamp01(_shares[c]);
                y += 184f;
            }
            Fill(_lineTexts, _lines, full, MostLines, ref y, Ink.Text);
            if (full)
            {
                y += 14f;
                _spendsText.text = _spends.Count > 0 ? "Last purchases through the wallets" : "No purchases through the wallets yet";
                _spendsText.rectTransform.anchoredPosition = new Vector2(In, -y) * Kit.U;
                y += 14f;
            }
            Fill(_spendTexts, _spends, full, MostSpends, ref y, Ink.Dim);
            _win.sizeDelta = new Vector2(Wide, y + 22f) * Kit.U;
            if (Time.frameCount > _madeAt + 1) SkinDrag.Hold(_win);   // a new canvas does not know its size yet
        }

        private void Fill(List<TMP_Text> texts, List<string> says, bool on, int most, ref float y, Ink ink)
        {
            int n = on ? Mathf.Min(says.Count, most) : 0;
            while (texts.Count < n) texts.Add(Wrapped(_win, "Says", 14f, ink));
            for (int i = 0; i < texts.Count; i++)
            {
                Kit.SetActive(texts[i], i < n);
                if (i >= n) continue;
                texts[i].text = says[i];
                y = Under(texts[i], y) + 3f;
            }
        }

        /// <summary>Puts wrapped text at y; gives where it ends.</summary>
        private static float Under(TMP_Text t, float y)
        {
            float h = Kit.HeightOf(t, t.text, Wide - In * 2f);
            FromTop(t.rectTransform, In, y, Wide - In * 2f, h);
            return y + h;
        }
    }
}
