// ReligionPanelBinder.Choice.cs
// THE CHOICE OF A SECT (docs/Design/Religion_Menu.md § 2, 2026-12-26): a window
// over the match, because it is the one decision religion asks for and it is
// for good. One card a sect, in a column a culture: what it is good at, and the
// three powers it brings, in the order it brings them. A click adopts - free,
// final, no second question (developer: one-click purchases).

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Economy;
using TheWaningBorder.Sects;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ReligionPanelBinder
    {
        private const float CardW = 390f, CardH = 112f, CardGapX = 14f, CardGapY = 9f;

        private sealed class SectCard
        {
            public string Sect;
            public RectTransform Root;
            public CanvasGroup Group;
            public Image Glow;
            public SkinImage Coin;
            public TMP_Text State;
            public bool Can;
        }

        private RectTransform _choice;
        private TMP_Text _choiceHow, _choiceCount;
        private readonly TMP_Text[] _choiceOwn = new TMP_Text[3];
        private readonly List<SectCard> _cards = new List<SectCard>();

        /// <summary>Esc closes the choice of a sect, if it is open.</summary>
        public static bool CloseIfChoosing()
        {
            if (_instance == null || _instance._choice == null || !_instance._choice.gameObject.activeSelf) return false;
            _instance.CloseChoice();
            return true;
        }

        private void BuildChoice()
        {
            // The cultures of this edition: with one, its four sects stand two by two.
            var clusters = new List<int>(3);
            for (int c = 0; c < 3; c++) if (SectConfig.ClusterInEdition((SectCluster)c)) clusters.Add(c);
            bool single = clusters.Count == 1;
            int columns = single ? 2 : Mathf.Max(1, clusters.Count), lines = single ? 2 : 4;
            float w = 56f + columns * CardW + (columns - 1) * CardGapX;
            float h = 178f + lines * CardH + (lines - 1) * CardGapY;

            _choice = Kit.Fill(transform, "Choice");
            var scrim = Kit.Flat(_choice, "Scrim", new Color(0.02f, 0.03f, 0.04f, 0.62f), ray: true);
            GameUIKit.Stretch(scrim.rectTransform);
            UITooltip.Relay(scrim.gameObject).OnLeftClick = CloseChoice;

            var win = Kit.Rect(_choice, "Window");
            win.anchorMin = win.anchorMax = win.pivot = new Vector2(0.5f, 0.5f);
            win.anchoredPosition = new Vector2(0f, 12f * Kit.U);
            win.sizeDelta = new Vector2(w, h) * Kit.U;
            Kit.Window(win);

            Kit.Text(win, "Title", 30f, h - 36f, Loc.T("Adopt a sect"), 32f, Ink.Accent, Face.Title);
            _choiceHow = Kit.Text(win, "How", 30f, h - 70f, "", 17f, Ink.Dim, Face.Text, Side.Left, w - 210f).Shrink();
            _choiceCount = Kit.Text(win, "Count", w - 32f, h - 70f, "", 16.5f, Ink.Text, Face.Bold, Side.Right, 160f);
            Kit.Close(win, w - 38f, h - 36f, 31f, CloseChoice);
            Kit.Rule(win, 24f, w - 24f, h - 93f);

            float top = h - 128f;                 // upper edge of the first card
            for (int k = 0; k < clusters.Count; k++)
            {
                int c = clusters[k];
                float x = 28f + k * (CardW + CardGapX);
                Kit.Text(win, "Culture" + c, x + 4f, top + 17f, Loc.T(SectConfig.ClusterDisplayName((SectCluster)c)), 18.5f, Ink.Text, Face.Bold);
                _choiceOwn[c] = Kit.Text(win, "Own" + c, x + (single ? w - 60f : CardW - 4f), top + 17f, "", 15.5f, Ink.Accent, Face.Bold, Side.Right, 160f);
                int n = 0;
                for (int i = 0; i < SectConfig.SectCount; i++)
                {
                    string sect = SectConfig.IdAt(i);
                    if ((int)SectConfig.ClusterOf(sect) != c) continue;
                    float cx = single ? 28f + (n % 2) * (CardW + CardGapX) : x;
                    float cy = top - (single ? n / 2 : n) * (CardH + CardGapY) - CardH;
                    _cards.Add(MakeCard(win, sect, cx, cy));
                    n++;
                }
            }
            Kit.Text(win, "Order", 30f, 26f, Loc.T("Every sect grows in the same order: first power, second power, level II and its hero, strongest power, level III."),
                15.5f, Ink.Dim, Face.Text, Side.Left, w - 60f).Shrink(0.6f);
            _choice.gameObject.SetActive(false);
        }

        private SectCard MakeCard(RectTransform win, string sectId, float x, float y)
        {
            var card = new SectCard { Sect = sectId, Root = Kit.Box(win, SectInfo.ShortName(sectId), x, y, CardW, CardH) };
            var root = card.Root;
            card.Group = root.gameObject.AddComponent<CanvasGroup>();
            Kit.Tray(root, ray: true);
            card.Glow = Kit.Piece(root, "Glow", "box");
            card.Glow.type = Image.Type.Sliced;
            var gr = card.Glow.rectTransform;
            gr.anchorMin = Vector2.zero; gr.anchorMax = Vector2.one;
            gr.offsetMin = Vector2.one * 3f; gr.offsetMax = -Vector2.one * 3f;
            card.Glow.gameObject.AddComponent<SkinTint>().Set(Ink.Accent, 0f);

            card.Coin = Kit.Middle(root, "Coin", "round_dark_0", 36f, CardH - 37f, 1f).GetComponent<SkinImage>();
            Kit.Icon(root, "Sign", SectSigns.Emblem(sectId), 36f, CardH - 37f, 28f);
            Kit.Text(root, "Name", 68f, CardH - 26f, SectInfo.ShortName(sectId), 20.5f, Ink.Text, Face.Bold, Side.Left, 180f);
            Kit.Text(root, "Role", 68f, CardH - 48f, SectSigns.Role(sectId), 15.5f, Ink.Dim, Face.Text, Side.Left, CardW - 84f).Shrink();
            card.State = Kit.Text(root, "State", CardW - 16f, CardH - 26f, "", 15f, Ink.Accent, Face.Bold, Side.Right, 200f).Shrink();

            float at = 18f;
            for (int s = 1; s <= 3;)
            {
                string name = SectLeverEffects.ActiveOf(sectId, s, 1).Name;
                int to = s;                                  // one power that only grows stronger is named once
                while (to < 3 && SectLeverEffects.ActiveOf(sectId, to + 1, 1).Name == name) to++;
                if (name != null)
                {
                    var no = Kit.Text(root, "No" + s, at, 22f, to > s ? s + "\u2013" + to : s.ToString(), 15.5f, Ink.Accent, Face.Bold);
                    float wide = no.GetPreferredValues().x / Kit.U + 5f;
                    var t = Kit.Text(root, "Power" + s, at + wide, 22f, Loc.T(name), 15.5f, Ink.Text, Face.Bold);
                    at += wide + t.GetPreferredValues().x / Kit.U + 18f;
                }
                s = to + 1;
            }
            if (at - 18f > CardW - 34f) Squeeze(root, (CardW - 34f) / (at - 18f));

            var relay = UITooltip.Relay(root.gameObject);
            relay.OnLeftClick = () => Adopt(card);
            relay.OnEnter = () => card.Glow.GetComponent<SkinTint>().Set(Ink.Accent, card.Can ? 0.16f : 0f);
            relay.OnExit = () => PaintCard(card);
            UITooltip.Bind(root.gameObject, () => AdoptTooltip(sectId));
            return card;
        }

        private static void Squeeze(RectTransform card, float k)
        {
            foreach (RectTransform t in card)
            {
                if (!t.name.StartsWith("No", System.StringComparison.Ordinal) && !t.name.StartsWith("Power", System.StringComparison.Ordinal)) continue;
                t.anchoredPosition = new Vector2(18f * Kit.U + (t.anchoredPosition.x - 18f * Kit.U) * k, t.anchoredPosition.y);
                t.localScale = new Vector3(k, k, 1f);
            }
        }

        private void OpenChoice()
        {
            if (!TryWorld()) return;
            if (!_templeStanding) { PlayerNotificationSystem.NotifyError(Loc.T("Build a Temple of Ridan to adopt sects")); return; }
            TheWaningBorder.Audio.GameSounds.Play(TheWaningBorder.Audio.Sfx.UiOpen);
            transform.SetAsLastSibling();         // over the other panels, under the pause menu's own canvas order
            _choice.SetAsLastSibling();
            _choice.gameObject.SetActive(true);
            RefreshChoice();
        }

        private void CloseChoice()
        {
            if (_choice != null && _choice.gameObject.activeSelf) _choice.gameObject.SetActive(false);
        }

        private void RefreshChoice()
        {
            if (_choice == null || !_choice.gameObject.activeSelf) return;
            if (_adopted >= SectConfig.MaxAdoptedSects) { CloseChoice(); return; }
            int growing = Growing();
            _choiceHow.text = Loc.T("It is free, and it is for good.") + " " + (growing == 0
                ? Loc.T("Every point you earn makes it grow.")
                : string.Format(Loc.T("Each point you earn is shared by {0} sects; with one more, by {1}."), growing, growing + 1));
            _choiceCount.text = string.Format(Loc.T("{0} of {1} adopted"), _adopted, SectConfig.MaxAdoptedSects);

            byte culture = CultureConfig.GetCompletedCulture(_em, _faction);
            for (int c = 0; c < 3; c++)
                if (_choiceOwn[c] != null)
                    _choiceOwn[c].text = culture != Cultures.None && SectConfig.ClusterFromCulture(culture) == (SectCluster)c
                        ? Loc.T("your culture") : "";

            var counts = _hasState ? SetPassives.ClusterCounts(_state) : default;
            var before = SetPassives.SetOf(counts);
            foreach (var card in _cards)
            {
                var check = SectAdoption.CanAdopt(_em, _faction, card.Sect, out _);
                bool adopted = check == SectAdoptionResult.AlreadyAdopted;
                card.Can = check == SectAdoptionResult.Ok;
                card.Group.alpha = card.Can ? 1f : Kit.Seen(0.45f);

                // A choice that completes a set says so.
                string completes = null;
                if (card.Can)
                {
                    var after = counts;
                    switch (SectConfig.ClusterOf(card.Sect))
                    {
                        case SectCluster.Alanthor: after.x++; break;
                        case SectCluster.Runaii: after.y++; break;
                        case SectCluster.Feraldis: after.z++; break;
                    }
                    var set = SetPassives.SetOf(after);
                    if (set != SectSet.None && set != before)
                        completes = string.Format(Loc.T("completes {0}"), Loc.T(SetPassives.Name(set)));
                }
                card.State.text = adopted ? Loc.T("adopted") : completes ?? "";
                card.State.GetComponent<SkinText>().Colour(adopted ? Ink.Dim : Ink.Accent);
                card.Coin.Show(completes != null ? "round_gold_0" : "round_dark_0");
                PaintCard(card);
            }
        }

        private static void PaintCard(SectCard card)
            => card.Glow.GetComponent<SkinTint>().Set(Ink.Accent, card.Coin.Piece == "round_gold_0" ? 0.10f : 0f);

        private void Adopt(SectCard card)
        {
            if (!TryWorld() || !TryGetTemple(out var temple)) return;
            var result = SectAdoption.ValidateAdoption(_em, _faction, card.Sect);
            if (result == SectAdoptionResult.Ok)
            {
                CommandRouter.IssueSectAdoption(_em, temple, card.Sect);
                CloseChoice();
                return;
            }
            PlayerNotificationSystem.NotifyError(result switch
            {
                SectAdoptionResult.NotEnoughRP => Loc.T("Not enough Religion Points"),
                SectAdoptionResult.SlotsFull => Loc.T("All six sect slots are used"),
                SectAdoptionResult.AlreadyAdopted => Loc.T("Sect already adopted"),
                SectAdoptionResult.TempleMissing => Loc.T("Build a Temple of Ridan to adopt sects"),
                _ => Loc.T("Cannot adopt this sect"),
            });
        }

        /// <summary>The reference facts of a sect before it is adopted.</summary>
        private static string AdoptTooltip(string sectId)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<b>").Append(Loc.T("Sect of")).Append(' ').Append(SectInfo.ShortName(sectId)).Append("</b>\n")
              .Append(SectInfo.Lore(sectId)).Append("\n\n");
            for (int s = 1; s <= 3; s++)
            {
                var spec = SectLeverEffects.ActiveOf(sectId, s, 1);
                if (spec.Name == null) continue;
                sb.Append(Accent).Append(s).Append("</color> <b>").Append(Loc.T(spec.Name)).Append("</b>");
                if (spec.Description != null) sb.Append(": ").Append(Loc.T(spec.Description));
                sb.Append('\n');
            }
            sb.Append('\n').Append(SectInfo.PassiveDescription(sectId));
            string unit = SectInfo.SectUnitText(sectId), hero = SectInfo.HeroText(sectId);
            if (unit != null) sb.Append("\n").Append(unit);
            if (hero != null) sb.Append("\n").Append(hero);
            return sb.ToString();
        }
    }
}
