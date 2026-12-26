// ActionsPanelPrefabBinder.Slots.cs
// Making a cell out of the pieces of the look, filling it - picture, tint,
// tooltip, category - and the lookups that decide which of those an id gets.

using System.Collections.Generic;
using TMPro;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Skin;
using TheWaningBorder.UI.World;
using TheWaningBorder.UI.Data;

namespace TheWaningBorder.UI.Ingame
{
    public sealed partial class ActionsPanelPrefabBinder
    {
        private static readonly Color SweepShade = new Color(0.012f, 0.02f, 0.03f, 0.76f);

        /// <summary>A cell with its middle at x, y. kind: cell, round or hex (the button
        /// over a place in the world), k its scale; mark: an empty one leaves a small
        /// mark on the tray.</summary>
        private Slot MakeCell(Transform parent, string name, float x, float y, float k, bool mark, string kind = "cell")
        {
            var slot = new Slot { Kind = kind, Size = (kind == "cell" ? 50f : kind == "hex" ? 60f : 42f) * k };
            if (mark)
                slot.Empty = Kit.Shape(parent, name + "Empty", "lozenge", Ink.Accent, x, y, 5f, 5f, 0.22f).gameObject;
            var s = slot;
            slot.Face = Kit.Press(parent, name, kind + (kind == "hex" ? "_green" : "_dark"), x, y, k, () => s.Click?.Invoke());
            slot.Root = slot.Face.gameObject;
            slot.Button = slot.Face.Button;
            float half = slot.Face.Rect.sizeDelta.x / Kit.U * 0.5f, up = slot.Face.Rect.sizeDelta.y / Kit.U * 0.5f;

            slot.Icon = Kit.Icon(slot.Root.transform, "ICON", null, half, up, 44f * k);
            slot.CooldownFill = Kit.Piece(slot.Root.transform, "Sweep", kind == "cell" ? "box" : "disc");
            slot.CooldownFill.color = Kit.Seen(SweepShade);
            Kit.PlaceMiddle(slot.CooldownFill.rectTransform, half, up, slot.Size - 3f * k, slot.Size - 3f * k);
            slot.CooldownFill.type = Image.Type.Filled;
            slot.CooldownFill.fillMethod = Image.FillMethod.Radial360;
            slot.CooldownFill.fillOrigin = (int)Image.Origin360.Top;
            slot.CooldownFill.fillClockwise = false;
            slot.CooldownFill.fillAmount = 0f;

            slot.Caption = Kit.Text(slot.Root.transform, "Caption", half, up, "", 11f * k, Ink.Text, Face.Bold, Side.Centre, slot.Size - 6f * k);
            slot.Caption.rectTransform.sizeDelta = new Vector2(slot.Size - 6f * k, slot.Size - 6f * k) * Kit.U;
            slot.Caption.textWrappingMode = TextWrappingModes.Normal;
            slot.Caption.enableAutoSizing = true;
            slot.Caption.fontSizeMax = 11f * k * Kit.U;
            slot.Caption.fontSizeMin = 7f * k * Kit.U;

            var plate = Kit.Flat(slot.Root.transform, "Badge", new Color(0f, 0f, 0f, 0.66f));
            Kit.PlaceMiddle(plate.rectTransform, half, up - slot.Size * 0.5f + 9.5f * k, slot.Size - 8f * k, 13f * k);
            slot.BadgeRoot = plate.gameObject;
            slot.Badge = Kit.Text(plate.transform, "Text", (slot.Size - 8f * k) * 0.5f, 6.5f * k, "", 12f * k, Ink.Text, Face.Bold, Side.Centre, slot.Size - 9f * k).Shrink(0.6f);
            slot.BadgeRoot.SetActive(false);
            UITooltip.Bind(slot.Root, () => s.Tooltip);
            BlankSlot(slot);
            return slot;
        }

        private void FillSlot(Slot slot, in ActionButton b, Category cat, string[] chainIds,
            System.Action click, EntityManager em)
        {
            bool locked = !b.Enabled || click == null;
            bool poor = b.Enabled && !b.CanAfford;

            slot.ActionId = b.Id;
            slot.ChainIds = chainIds;
            slot.Click = click;
            slot.Tooltip = ExpandTooltip(b, em);
            if (!slot.Root.activeSelf) slot.Root.SetActive(true);
            if (slot.Empty != null && slot.Empty.activeSelf) slot.Empty.SetActive(false);
            slot.Face.Kind = Tinted(slot, cat);
            slot.Face.Usable = !locked;
            slot.Face.Faint = poor;
            slot.Face.Chosen = false;

            var sprite = ResolveSprite(b, out bool chased);
            slot.Icon.enabled = sprite != null;
            if (sprite != null)
            {
                if (slot.Icon.sprite != sprite) slot.Icon.sprite = sprite;
                slot.Icon.color = locked ? Kit.Seen(new Color(0.72f, 0.72f, 0.72f, 0.42f))
                           : poor ? Kit.Seen(new Color(0.85f, 0.85f, 0.85f, 0.6f))
                           : Color.white;
                float size = slot.Size * (chased ? 0.62f : 0.9f) * Kit.U;
                slot.Icon.rectTransform.sizeDelta = new Vector2(size, size);
            }
            bool showCaption = sprite == null;
            if (slot.Caption.gameObject.activeSelf != showCaption)
                slot.Caption.gameObject.SetActive(showCaption);
            if (showCaption)
            {
                slot.Caption.text = b.Label;
                slot.Caption.color = locked ? GameUIKit.TextDim : GameUIKit.TextMain;
            }
            slot.CooldownFill.fillAmount = 0f;
            HideBadge(slot);
        }

        /// <summary>A short number over the bottom of the cell (2026-11-15).
        /// Call after FillSlot, which clears it.</summary>
        private static void SetBadge(Slot slot, string text, Color color)
        {
            if (slot.BadgeRoot == null) return;
            bool on = !string.IsNullOrEmpty(text);
            if (slot.BadgeRoot.activeSelf != on) slot.BadgeRoot.SetActive(on);
            if (!on) return;
            slot.Badge.text = text;
            slot.Badge.color = color;
        }

        private static void HideBadge(Slot slot)
        {
            if (slot.BadgeRoot != null && slot.BadgeRoot.activeSelf) slot.BadgeRoot.SetActive(false);
        }

        private void ClearSlot(Slot slot)
        {
            slot.ActionId = null;
            slot.ChainIds = null;
            slot.Click = null;
            slot.Tooltip = null;
            if (slot.Root.activeSelf) slot.Root.SetActive(false);
            if (slot.Empty != null && slot.Empty.activeSelf) slot.Empty.SetActive(false);
        }

        /// <summary>An empty cell that keeps its place: only its mark is left.</summary>
        private void BlankSlot(Slot slot)
        {
            slot.ActionId = null;
            slot.ChainIds = null;
            slot.Click = null;
            slot.Tooltip = null;
            HideBadge(slot);
            if (slot.Root.activeSelf) slot.Root.SetActive(false);
            if (slot.Empty != null && !slot.Empty.activeSelf) slot.Empty.SetActive(true);
        }

        /// <summary>The piece of a cell of this category, in the cell's own shape.</summary>
        private static string Tinted(Slot slot, Category cat)
        {
            int c = (int)cat;
            if (slot.Kind == "hex") return HexPieces[c];
            return slot.Kind == "round" ? RoundPieces[c] : CellPieces[c];
        }

        // In the order of Category: economy, defence, research, military, religion, Temple.
        private static readonly string[] CellPieces =
            { "cell_green", "cell_blue", "cell_brown", "cell_red", "cell_violet", "cell_gold" };
        private static readonly string[] RoundPieces =
            { "round_green", "round_blue", "round_brown", "round_red", "round_violet", "round_gold" };
        private static readonly string[] HexPieces =
            { "hex_green", "hex_blue", "hex_brown", "hex_red", "hex_violet", "hex_gold" };

        /// <summary>The data layer's tooltips end in a bare "Cost: " line
        /// (the IMGUI panel drew icons there); splice the amounts in.</summary>
        private string ExpandTooltip(in ActionButton b, EntityManager em)
        {
            string tip = b.Tooltip ?? b.Label;
            // The marker must be the SAME expression the tooltip composer
            // uses ("\n" + Loc.T("Cost: ")) so splitter and composer agree
            // in every language.
            string marker = "\n" + Loc.T("Cost: ");
            int idx = tip.IndexOf(marker, System.StringComparison.Ordinal);
            if (idx >= 0)
            {
                int after = idx + marker.Length;
                bool bare = after >= tip.Length || tip[after] == '\n';
                if (bare && !b.Cost.IsZero)
                {
                    var available = EntityActionExtractor
                        .GetFactionResourcesAsCostPublic(em, OwnFaction(em));
                    tip = tip.Insert(after, UIHelpers.FormatCostRich(b.Cost, available));
                }
            }
            return tip;
        }

        private static Category BuildingCategory(string id)
        {
            if (RitualBuildings.Contains(id)) return Category.Religion;
            if (EconomyBuildings.Contains(id)) return Category.Economy;
            if (DefenseBuildings.Contains(id)) return Category.Defense;
            if (id == "TempleOfRidan") return Category.Temple;
            if (ReligionBuildings.Contains(id)) return Category.Religion;
            return Category.Military;
        }

        private static Category UnitCategory(string id)
        {
            switch (TheWaningBorder.Data.CultureGate.BaseUnit(id))
            {
                case "Worker":
                case "Ledger":
                case "BazaarPack":
                case "BazaarUnpack":
                    return Category.Economy;
                case "Litharch":
                    return Category.Religion;
            }
            if (id.StartsWith("Sect_", System.StringComparison.Ordinal)
                || id.StartsWith("Reliquary_", System.StringComparison.Ordinal))
                return Category.Religion;
            if (id.StartsWith("KeepWing_", System.StringComparison.Ordinal))
            {
                return id switch
                {
                    "KeepWing_Civic"      => Category.Economy,
                    "KeepWing_Economic"   => Category.Economy,
                    "KeepWing_Engineers"  => Category.Defense,
                    "KeepWing_Librarians" => Category.Research,
                    "KeepWing_Temple"     => Category.Religion,
                    _                     => Category.Military,
                };
            }
            return Category.Military;
        }

        /// <summary>Catalog symbol for a bare id (queue chips have no
        /// ActionButton to read a label or texture from).</summary>
        private Sprite ResolveSpriteById(string id)
        {
            if (_symbols == null || string.IsNullOrEmpty(id)) return null;
            if (_symbols.TryGetValue(id, out var byId) && byId != null) return byId;
            string name = TheWaningBorder.UI.Data.EntityInfoExtractor.GetUnitDisplayName(id);
            return !string.IsNullOrEmpty(name) && _symbols.TryGetValue(name, out var byName)
                ? byName : null;
        }

        /// <summary>The picture of an action. chased: a flat pictogram, worn in the
        /// look's own metal and drawn smaller than a rendered unit or building.</summary>
        private Sprite ResolveSprite(in ActionButton b, out bool chased)
        {
            chased = false;
            string resource = ResourcePiece(b.Icon);
            if (resource != null) return UISkins.Piece(resource);
            var s = PlainSprite(b);
            if (s != null && UISkins.TryIcon(s.name, out var own)) { chased = true; return own; }
            chased = s != null && s.name.StartsWith("Glyph_", System.StringComparison.Ordinal);
            return s;
        }

        /// <summary>A resource wears the picture the stores show for it (the file of
        /// veilstone has a white ground), or null for any other picture.</summary>
        private static string ResourcePiece(Texture2D icon) => icon == null ? null : icon.name switch
        {
            "Supplies" => "res_Supplies",
            "Iron" => "res_Iron",
            "Crystal" => "res_Veilstone",
            _ => null,
        };

        private Sprite PlainSprite(in ActionButton b)
        {
            // A button that brings its own picture (the build menu's rendered
            // building icons, 2026-11-02) shows it; the catalog's symbol
            // glyphs are the fallback for everything else.
            if (b.Icon != null)
            {
                if (!_spriteCache.TryGetValue(b.Icon, out var own) || own == null)
                {
                    own = Sprite.Create(b.Icon,
                        new Rect(0f, 0f, b.Icon.width, b.Icon.height),
                        new Vector2(0.5f, 0.5f), 100f);
                    own.name = b.Icon.name;
                    _spriteCache[b.Icon] = own;
                }
                return own;
            }
            if (_symbols != null)
            {
                if (b.Id != null && _symbols.TryGetValue(b.Id, out var byId) && byId != null)
                    return byId;
                string label = b.Label ?? "";
                int nl = label.IndexOf('\n');                                  // "Scry\n12s"
                if (nl > 0) label = label.Substring(0, nl);
                int lv = label.IndexOf("  (", System.StringComparison.Ordinal); // "Ledger  (Lv 2)"
                if (lv > 0) label = label.Substring(0, lv);
                if (_symbols.TryGetValue(label, out var byLabel) && byLabel != null)
                    return byLabel;
            }
            return null;
        }
    }
}
