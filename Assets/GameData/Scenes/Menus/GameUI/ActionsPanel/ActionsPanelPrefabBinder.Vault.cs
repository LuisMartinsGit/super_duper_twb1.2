// ActionsPanelPrefabBinder.Vault.cs
// THE VAULT OF ALMIÉRRA'S TWO PANELS (decision 60, 2026-11-15; rules in
// docs/Design/Age_0.md § Vault of Almiérra). Developer: "it should be made
// from two square panels: the buttons, in a 4x4 grid; each bar is dedicated to
// a different resource." They are the dock's two trays.
//
// TRAY A — the 4 x 4 grid of every building:
//
//            col 0 Iron       col 1 Veilstone   col 2 Supplies   col 3
//   row 0    [+ deposit]      [+ deposit]       [+ deposit]      [- withdraw all]
//   row 1    [iron +N/min]    [veil +N/min]     [sup +N/min]
//   row 2    [unlock the next bar]
//   row 3                                                 [level up]
//
// DECISION 85 (2026-11-19): the Vault stores iron or veilstone in any bar
// and supplies in the last bar only; a bar keeps the resource first paid into it, and pays
// its own trickle of that resource a minute (the level SOs'
// vaultBarIncomePerMinute), a share of it for every filled sub-bar (decision 149).
// A plus deposits a step of that resource; the resource icon under it deposits
// all that fits and shows what that resource's bars pay a minute now. Row 2 is
// the Coffer chain (it opens the next bar); the level-up raises what a bar pays.
//
// TRAY B — the four bars. Each row: the resource it holds, stored / capacity,
// what it pays a minute now, and the bar cut into sub-bars: a filled one is
// bright and pays, the one being filled is pale. The hint says what the bar pays
// when full and what the next sub-bar is short of. A locked bar is dim, and its
// hint names the research that opens it.
//
// Deposits and withdrawals go through CommandRouter.IssueVaultTransfer.
// Read-only on the simulation: VaultStorage, VaultBars and the bank.

using TMPro;
using Unity.Entities;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Data;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder
    {
        /// <summary>The most one click of a deposit plus pays in. A UI step, not balance.</summary>
        private const int VaultDepositStep = 500;

        /// <summary>Resource names by code (0 = none); English, translated at render.</summary>
        private static string VaultResName(int r) => Loc.T(VaultBars.ResourceNames[Mathf.Clamp(r, 0, 3)]);

        /// <summary>Resource colours, as NodeReserveBars draws the same three
        /// resources (veilstone cyan per Art_Direction.md).</summary>
        private static readonly Color[] VaultResColors =
        {
            new Color(0.60f, 0.60f, 0.60f),
            new Color(0.55f, 0.78f, 0.36f),
            new Color(0.70f, 0.74f, 0.80f),
            new Color(0.30f, 0.86f, 0.95f),
        };

        /// <summary>The Coffer research that opens bar i (bar 0 is open from the start).</summary>
        private static readonly string[] VaultBarTech =
            { null, VaultBars.SecondCoffer, VaultBars.ThirdCoffer, VaultBars.FourthCoffer };

        /// <summary>Cells the Vault's own two rows take on the 4-column grid.</summary>
        private const int VaultControlCells = 2 * PaletteCols;
        private const int VaultWithdrawCol = 3;

        // ── The bars, in screen points ──

        private const float VaultRowPitch = 51f;
        private const float VaultSegmentGap = 1.5f;

        private sealed class VaultBarRow
        {
            public Image Icon;
            public SkinImage IconSkin;
            public TMP_Text Value, Bonus;
            public RectTransform Track;
            public Image[] SegBg;
            public Image[] SegFill;
            public string Tooltip;
        }

        private RectTransform _vaultRoot;
        private VaultBarRow[] _vaultRows;

        // ── Tray A: the 4 x 4 grid ───────────────────────────────────────

        /// <summary>The whole Vault render: its two control rows, its research
        /// from row 2, its level-up, and the bars panel. Returns cells used.</summary>
        private int RenderVault(EntityManager em, in EntityActionInfo info)
        {
            int used = RenderVaultControls(em);
            if (used == 0) return 0;
            used += PaintRun(em, BuildResearchPlan(em), VaultControlCells);
            used += RenderUpgradeSlot(em);
            RenderProgress(em, info);
            _tray = TrayContent.Vault;
            return used;
        }

        private int RenderVaultControls(EntityManager em)
        {
            if (!em.HasComponent<VaultStorage>(_entity)) return 0;
            var vault = em.GetComponentData<VaultStorage>(_entity);
            var faction = OwnFaction(em);
            Entity entity = _entity;
            int level = VaultBars.LevelOf(em, entity);
            int open = VaultBars.OpenBars(faction);

            // Both rows are held in place; the cells used are filled below.
            for (int i = 0; i < VaultControlCells && i < _slots.Length; i++) BlankSlot(_slots[i]);

            FactionEconomy.TryGetResources(em, faction, out var bank);

            // Iron, veilstone, supplies (the last bar only).
            for (int col = 0; col < 3; col++)
            {
                int res = col == 0 ? 2 : col == 1 ? 3 : 1;
                string name = VaultResName(res);
                string key = VaultBars.ResourceNames[res];
                int have = res == 1 ? bank.Supplies : res == 2 ? bank.Iron : bank.Veilstone;
                int room = VaultBars.Room(vault, faction, level, res);
                int amt = System.Math.Min(VaultDepositStep, System.Math.Min(room, have));
                int all = System.Math.Min(room, have);
                int pay = res;
                string why = room > 0 ? (have > 0 ? null : string.Format(Loc.T("You have no {0}."), name))
                                      : VaultNoRoomReason(faction, res, open);
                string rule = string.Format(Loc.T("A bar stores iron or veilstone, whichever is first paid into it. It is cut into {0} parts, and every part you fill pays its share of the bar's income of that resource, every minute. Only the last bar also takes supplies. A withdrawal gives everything back and empties every bar."), VaultBars.SubBars);

                // [+ deposit a step]
                var dep = _slots[col];
                FillSlot(dep, new ActionButton
                {
                    Id = "Vault_Deposit_" + key,
                    Label = "+",
                    Icon = ActionIcons.Plus(),
                    Tooltip = "<b>" + (why ?? string.Format(Loc.T("Deposit {0} {1}"), amt, name)) + "</b>\n" + rule,
                    Enabled = amt > 0,
                    CanAfford = true,
                }, Category.Economy, null,
                    amt > 0 ? (System.Action)(() => VaultDeposit(entity, pay, all: false)) : null, em);
                SetBadge(dep, amt > 0 ? "+" + amt : "", GameUIKit.TextMain);

                // [resource  +N/min]: deposit all that fits
                int perMin = VaultBars.IncomePerMinute(vault, level, res);
                var fill = _slots[PaletteCols + col];
                FillSlot(fill, new ActionButton
                {
                    Id = "Vault_Fill_" + key,
                    Label = name,
                    Icon = ActionIcons.Resource(key),
                    Tooltip = "<b>" + (why ?? string.Format(Loc.T("Deposit all the {0} that fits ({1})"), name, all)) + "</b>\n"
                              + string.Format(Loc.T("The Vault's {0} bars pay {1} {0} a minute now."), name, perMin) + "\n" + rule,
                    Enabled = all > 0,
                    CanAfford = true,
                }, Category.Economy, null,
                    all > 0 ? (System.Action)(() => VaultDeposit(entity, pay, all: true)) : null, em);
                SetBadge(fill, "+" + perMin + "/m", perMin > 0 ? BadgeOn : GameUIKit.TextDim);
            }

            // [- withdraw all]
            var wd = _slots[VaultWithdrawCol];
            FillSlot(wd, new ActionButton
            {
                Id = "Vault_Withdraw",
                Label = "-",
                Icon = ActionIcons.Minus(),
                Tooltip = "<b>" + string.Format(Loc.T("Withdraw All ({0})"), vault.Paid) + "</b>\n"
                          + Loc.T("Gives back everything paid in. Every bar empties and stops paying."),
                Enabled = vault.Paid > 0,
                CanAfford = true,
            }, Category.Economy, null,
                vault.Paid > 0 ? (System.Action)(() => VaultAction(entity, 0, 0, deposit: false)) : null, em);
            SetBadge(wd, vault.Paid > 0 ? vault.Paid.ToString() : "", GameUIKit.TextMain);

            RenderVaultBars(vault, faction, open, level);
            return VaultControlCells;
        }

        /// <summary>Why a resource takes nothing: its bars and the empty ones
        /// are full, or the next bar is still locked.</summary>
        private static string VaultNoRoomReason(Faction faction, int res, int open)
        {
            if (res == 1)
                return open < VaultStorage.Bars
                    ? string.Format(Loc.T("Only bar {0} takes supplies. It is locked: research {1}"), VaultStorage.Bars,
                        VaultTechName(VaultBarTech[VaultBarTech.Length - 1]))
                    : string.Format(Loc.T("Bar {0} holds another resource, or is full"), VaultStorage.Bars);
            if (open < VaultStorage.Bars)
                return string.Format(Loc.T("No open bar takes {0}. Bar {1} is locked: research {2}"), VaultResName(res), open + 1,
                    VaultTechName(VaultBarTech[Mathf.Min(open, VaultBarTech.Length - 1)]));
            return string.Format(Loc.T("No bar takes more {0}"), VaultResName(res));
        }

        private static Cost VaultCost(int type, int amount) => type switch
        {
            1 => Cost.Of(supplies: amount),
            2 => Cost.Of(iron: amount),
            3 => Cost.Of(veilstone: amount),
            _ => default,
        };

        /// <summary>A deposit click, read at click time (the bank and the room
        /// move between refreshes): a step, or all that fits.</summary>
        private void VaultDeposit(Entity entity, int resourceType, bool all)
        {
            var em = EM(out bool ok);
            if (!ok || !em.Exists(entity) || !em.HasComponent<VaultStorage>(entity)) return;
            var faction = OwnFaction(em);
            var vault = em.GetComponentData<VaultStorage>(entity);
            int room = VaultBars.Room(vault, faction, VaultBars.LevelOf(em, entity), resourceType);
            if (!FactionEconomy.TryGetResources(em, faction, out var bank)) return;
            int have = resourceType == 1 ? bank.Supplies : resourceType == 2 ? bank.Iron : bank.Veilstone;
            int amt = System.Math.Min(room, have);
            if (!all) amt = System.Math.Min(amt, VaultDepositStep);
            if (amt <= 0) return;
            VaultAction(entity, resourceType, amt, deposit: true);
        }

        private void VaultAction(Entity entity, int resourceType, int amount, bool deposit)
        {
            var em = EM(out bool ok);
            if (!ok || !em.Exists(entity) || !em.HasComponent<VaultStorage>(entity)) return;
            var faction = OwnFaction(em);

            // Affordability CHECK only — the bank/VaultStorage move lives in
            // CommandRouter.VaultTransferDirect, which every peer executes.
            // docs/Multiplayer_Desync_Sweep_2026-08-16.md
            if (deposit && !FactionEconomy.CanAfford(em, faction, VaultCost(resourceType, amount)))
                return;

            CommandRouter.IssueVaultTransfer(em, entity, resourceType, amount, deposit, 1);
            _timer = RefreshInterval;
        }

        // ── Tray B: the four bars ──

        private void BuildVaultBars()
        {
            _vaultRoot = Kit.Fill(_trayB, "GameUI_VaultBarsPanel");
            _vaultRows = new VaultBarRow[VaultStorage.Bars];
            for (int i = 0; i < _vaultRows.Length; i++)
            {
                float y = MatchDock.AY + MatchDock.AH - 31f - i * VaultRowPitch;
                var row = _vaultRows[i] = new VaultBarRow();
                var hit = Kit.Flat(_vaultRoot, "Bar" + (i + 1), Color.clear, ray: true);
                Kit.Place(hit.rectTransform, MatchDock.BX + 6f, y - 24f, MatchDock.BW - 12f, 48f);
                UITooltip.Bind(hit.gameObject, () => row.Tooltip);
                row.Icon = Kit.Piece(_vaultRoot, "Icon" + i, "res_Iron");
                row.Icon.preserveAspect = true;
                row.IconSkin = row.Icon.GetComponent<SkinImage>();
                Kit.PlaceMiddle(row.Icon.rectTransform, MatchDock.BX + 19f, y + 9f, 21f, 21f);
                row.Value = Kit.Text(_vaultRoot, "Value" + i, MatchDock.BX + 34f, y + 9f, "", 15f, Ink.Text, Face.Bold, Side.Left, 78f).Shrink();
                row.Bonus = Kit.Text(_vaultRoot, "Bonus" + i, MatchDock.BX + MatchDock.BW - 11f, y + 9f, "", 14f, Ink.Dim, Face.Bold, Side.Right, 52f).Shrink();
                row.Track = Kit.Box(_vaultRoot, "Track" + i, MatchDock.BX + 11f, y - 13f, MatchDock.BW - 22f, 8f);
                BuildSegments(row, VaultBars.SubBars);
            }
        }

        private void RenderVaultBars(in VaultStorage vault, Faction faction, int open, int level)
        {
            int subs = VaultBars.SubBars;
            for (int i = 0; i < _vaultRows.Length; i++)
            {
                var row = _vaultRows[i];
                if (row.SegFill.Length != subs) BuildSegments(row, subs);

                int res = VaultBars.ResourceOf(vault, i);
                int cap = VaultBars.CapacityOf(i, level);
                int pays = VaultBars.IncomeOf(i, level);
                bool locked = i >= open;
                int fill = locked ? 0 : vault.Fill(i);
                int filled = locked ? 0 : VaultBars.FilledSubBars(vault, i, level);
                Color col = VaultResColors[res];
                string name = res != 0 ? VaultResName(res)
                    : i == VaultStorage.Bars - 1 ? Loc.T("Any resource") : Loc.T("Iron or veilstone");

                // Empty, it shows no resource: it takes whichever comes first.
                bool known = res != 0 && !locked;
                if (known) row.IconSkin.Show("res_" + VaultBars.ResourceNames[res]);
                else row.IconSkin.Show(locked ? "lock" : "chest", true);
                row.Icon.color = locked || !known ? Kit.Seen(new Color(1f, 1f, 1f, 0.55f)) : Color.white;

                if (locked)
                {
                    string tech = VaultTechName(VaultBarTech[Mathf.Min(i, VaultBarTech.Length - 1)]);
                    row.Value.text = Loc.T("Locked");
                    row.Value.color = GameUIKit.TextDim;
                    row.Bonus.text = "";
                    row.Tooltip = string.Format(Loc.T("Bar {0} is locked. Research {1} at the Vault to open it. It holds {2} iron or veilstone and pays {3} a minute when full."),
                        i + 1, tech, cap, pays);
                }
                else
                {
                    bool full = fill >= cap;
                    int now = VaultBars.IncomeWith(i, level, filled);
                    row.Value.text = fill + " / " + cap;
                    row.Value.color = full ? GameUIKit.Gold : GameUIKit.TextMain;
                    row.Bonus.text = "+" + now + "/m";
                    row.Bonus.color = now > 0 ? BadgeOn : GameUIKit.TextDim;
                    if (res == 0)
                        row.Tooltip = string.Format(Loc.T("Bar {0} is empty: it takes {1}, whichever is paid in first, up to {2}.\nFull, it pays {3} of it a minute. Each of its {4} parts pays its share, {5}, as soon as it is filled."), i + 1,
                            i == VaultStorage.Bars - 1 ? Loc.T("supplies, iron or veilstone") : Loc.T("iron or veilstone"), cap, pays, subs,
                            VaultBars.IncomeWith(i, level, 1));
                    else if (full)
                        row.Tooltip = string.Format(Loc.T("Bar {0} holds {1}: {2} / {3} stored.\nIt is full and pays {4} {1} a minute."), i + 1, name, fill, cap, now);
                    else
                        row.Tooltip = string.Format(Loc.T("Bar {0} holds {1}: {2} / {3} stored.\nIt pays {4} {1} a minute now, {5} when full.\n{6} more {1} fill the next part: +{7} a minute."),
                            i + 1, name, fill, cap, now, pays, VaultBars.ToNextSubBar(vault, i, level),
                            VaultBars.IncomeWith(i, level, filled + 1) - now);
                }

                float step = (float)cap / subs;
                for (int k = 0; k < subs; k++)
                {
                    float part = locked ? 0f : Mathf.Clamp01((fill - k * step) / step);
                    var f = row.SegFill[k];
                    f.rectTransform.anchorMax = new Vector2(part, 1f);
                    f.enabled = part > 0f;
                    // A part that is not full pays nothing yet: it is drawn paler.
                    var c = col;
                    if (k >= filled) c.a = 0.45f;
                    f.color = Kit.Seen(c);
                    row.SegBg[k].color = Kit.Seen(new Color(1f, 1f, 1f, locked ? 0.05f : 0.12f));
                }
            }
        }


        private static string VaultTechName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            return TechCatalog.TryGetTechnology(id, out var t) && t != null && !string.IsNullOrEmpty(t.name)
                ? Loc.T(t.name) : id;
        }

        private static void BuildSegments(VaultBarRow row, int subs)
        {
            if (row.SegBg != null)
                foreach (var bg in row.SegBg)
                    if (bg != null) Destroy(bg.gameObject);
            subs = Mathf.Max(1, subs);
            row.SegBg = new Image[subs];
            row.SegFill = new Image[subs];
            for (int k = 0; k < subs; k++)
            {
                var bg = Kit.Flat(row.Track, "seg" + k, Color.clear);
                var r = bg.rectTransform;
                r.anchorMin = new Vector2((float)k / subs, 0f);
                r.anchorMax = new Vector2((float)(k + 1) / subs, 1f);
                r.offsetMin = new Vector2(k == 0 ? 0f : VaultSegmentGap * 0.5f, 0f) * Kit.U;
                r.offsetMax = new Vector2(k == subs - 1 ? 0f : -VaultSegmentGap * 0.5f, 0f) * Kit.U;

                var fill = Kit.Flat(r, "fill", Color.white);
                var fr = fill.rectTransform;
                fr.anchorMin = Vector2.zero;
                fr.anchorMax = new Vector2(0f, 1f);
                fr.offsetMin = fr.offsetMax = Vector2.zero;
                row.SegBg[k] = bg;
                row.SegFill[k] = fill;
            }
        }
    }
}
