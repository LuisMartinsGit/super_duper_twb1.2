// WorldOverlayPalette.cs
// The colours of everything drawn over the world: health bars, income numbers,
// garrison badges, placement outlines. Its grounds, letters and accent are those
// of the look the interface wears (UI/Skin, docs/Design/UI_Skins.md), so they
// change with the culture; what a colour MEANS (friend, foe, healthy, dying,
// veilstone) is the same in every look. Read them when they are used - a copy in
// a static field is the old look's after an age-up.

using UnityEngine;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Common
{
    public static class WorldOverlayPalette
    {
        // ─── The look's own ──────────────────────────────────────────────
        private static Color Field => UISkins.Current != null ? UISkins.Current.field : new Color(0.04f, 0.05f, 0.06f);
        private static Color Mix(Color c, float k, float alpha) => new Color(c.r * k, c.g * k, c.b * k, alpha);

        /// <summary>The ground of a badge or a plate.</summary>
        public static Color PanelDeep => Mix(Field, 0.7f, 0.95f);
        /// <summary>The groove a bar runs in.</summary>
        public static Color PanelEdge => Mix(Field, 0.35f, 1f);
        /// <summary>The dark line round a small thing.</summary>
        public static Color InlayShadow => Mix(Field, 0.15f, 1f);
        public static Color Inlay => SkinText.Of(Ink.Text);
        public static Color InlayDim => SkinText.Of(Ink.Dim);
        public static Color Accent => SkinText.Of(Ink.Accent);
        public static Color AccentSoft => Mix(Accent, 0.6f, 1f);

        // ─── Meanings, the same in every look ─────────────────────────────
        /// <summary>Healthy bar — used by FloatingHealthBars on units at full HP.</summary>
        public static readonly Color HealthFull   = new Color(0.247f, 0.749f, 0.604f, 1.0f);
        /// <summary>Wounded bar — used at &gt;30% &lt;100% HP.</summary>
        public static readonly Color HealthMid    = new Color(0.910f, 0.722f, 0.290f, 1.0f);
        /// <summary>Critical bar — used at &lt;30% HP.</summary>
        public static readonly Color HealthLow    = new Color(0.910f, 0.290f, 0.220f, 1.0f); // red
        /// <summary>Shield segment on the floating HP bar — veilstone cyan
        /// (Art_Direction.md: cyan = veilstone; the shield is the Veilstone
        /// equipment tier's). Drawn after the HP fill, because shield points
        /// are hit points spent first (Combat_Pacing.md).</summary>
        public static readonly Color Shield       = new Color(0.400f, 0.850f, 0.950f, 1.0f); // veilstone cyan

        /// <summary>
        /// Resource depletion bar — amber, used by FloatingHealthBars for iron
        /// deposits and veilstone outcroppings in place of the green health bar
        /// (task-108 Phase 5). Matches the panel-side `.sel-bar-resource__fill`
        /// gradient anchor (#d97a2e) so the world-space bar and the selection
        /// panel bar read as the same channel of information.
        /// </summary>
        public static readonly Color32 ResourceDepletion = new Color32(0xd9, 0x7a, 0x2e, 0xff);

        // ─── Friend / foe color tints for overlay markers ─────────────────
        /// <summary>Allied tint for unit indicator rings, rally points, etc.</summary>
        public static readonly Color AlliedTint = new Color(0.247f, 0.749f, 0.604f, 1.0f);
        /// <summary>Hostile tint.</summary>
        public static readonly Color HostileTint = new Color(0.910f, 0.290f, 0.220f, 1.0f);
        /// <summary>Neutral tint.</summary>
        public static readonly Color NeutralTint = new Color(0.812f, 0.839f, 0.827f, 1.0f);
    }
}
