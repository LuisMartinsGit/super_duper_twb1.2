// SectSigns.cs
// The pictogram of every sect and every power, by the names the sect tables use
// (SectConfig, SectActivePowerSpec.Name). They are the game's flat pictograms,
// worn in the metal of the look (UISkins.Icon). NO SIGN OF A REAL FAITH among
// them, ever (developer, 2026-12-26: "make sure there are no real life religious
// symbols"): no crosses, no stars of five, six, eight or nine points, no hands,
// no hammers on a cord. tools/ui_skins/icons.py leaves such shapes out. One
// place, so that the religion menu, the cast column, the choice of a sect and a
// Litharch's service all show the same sign for the same thing.

using System.Collections.Generic;

namespace TheWaningBorder.UI.Ingame
{
    internal static class SectSigns
    {
        private static readonly Dictionary<string, string> Sects = new Dictionary<string, string>
        {
            ["Antiquity"] = "book", ["Renewal"] = "tree", ["Fortitude"] = "fortress_2", ["Prosperity"] = "chest",
            ["Silence"] = "book_open", ["Justice"] = "balance_scale", ["Veneration"] = "candle", ["Witness"] = "view_on",
            ["War"] = "battle", ["Ash"] = "fire", ["Ruin"] = "hammer_2", ["Wrath"] = "fist",
        };

        private static readonly Dictionary<string, string> Powers = new Dictionary<string, string>
        {
            // House of Vaelith
            ["Embargo"] = "block", ["Trespass"] = "target_2", ["Friendly Fire"] = "skull_2",
            ["Heal"] = "heart_1", ["Heal Circle"] = "heart_1", ["Lifeline"] = "defense", ["Revive"] = "growth",
            ["Emergency Repairs"] = "fix", ["Ward Discharge"] = "FullGallopSprint", ["Fortify"] = "kingdom", ["Raise Anew"] = "kingdom",
            ["Overtime"] = "anvil", ["Bounty"] = "bag_1", ["Plenty"] = "shop",
            // Runai
            ["Hush"] = "lock", ["Entomb"] = "pillar", ["Whisper-Wind"] = "move_spd",
            ["Eye of the Law"] = "view", ["Sentence"] = "hammer_1", ["Writ of Blood"] = "dagger_1",
            ["Litany"] = "book_open", ["Crystal Communion"] = "globe", ["Ascend"] = "crown_1",
            ["Spy Network"] = "user", ["Blinding Glare"] = "blind", ["Nowhere to Hide"] = "target_3",
            // Feraldis
            ["Bloodfury"] = "axe_1", ["Blood Levy"] = "heart_1", ["Blood Rain"] = "ArrowShower",
            ["Ashen Veil"] = "smoke", ["Pyre"] = "bomb_1", ["Walk the Pyre"] = "fire",
            ["Sunder"] = "attack", ["Unmake"] = "pickaxe", ["Seizure"] = "flag",
            ["Final Hour"] = "skull_2", ["Spite"] = "target_1", ["One Chain"] = "lock",
        };

        /// <summary>What a sect is good at, in one line (the choice of a sect).</summary>
        private static readonly Dictionary<string, string> Roles = new Dictionary<string, string>
        {
            ["Antiquity"] = "Stops and confuses the enemy", ["Renewal"] = "Heals, and brings back the fallen",
            ["Fortitude"] = "Strengthens buildings and walls", ["Prosperity"] = "Works faster and earns more",
            ["Silence"] = "Stills enemy powers", ["Justice"] = "Marks those who kill, and punishes them",
            ["Veneration"] = "Makes every kill count for more", ["Witness"] = "Sees what others hide",
            ["War"] = "Keeps the great units on their feet", ["Ash"] = "Makes fire safe for you alone",
            ["Ruin"] = "Breaks buildings, or takes them", ["Wrath"] = "Grows stronger as your own fall",
        };

        public static string Role(string sectId)
            => sectId != null && Roles.TryGetValue(Key(sectId), out var s) ? TheWaningBorder.Core.Localization.Loc.T(s) : "";

        private static string Key(string sectId)
            => sectId.StartsWith("Sect_", System.StringComparison.Ordinal) ? sectId.Substring(5) : sectId;

        private static readonly Dictionary<string, UnityEngine.Sprite> Faces = new Dictionary<string, UnityEngine.Sprite>();

        /// <summary>The rendered picture of a unit; null when it has none.</summary>
        public static UnityEngine.Sprite UnitPicture(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            if (Faces.TryGetValue(unitId, out var s) && s != null) return s;
            var tex = TheWaningBorder.UI.Data.ActionIcons.Unit(unitId, 0);
            s = tex == null ? null : UnityEngine.Sprite.Create(tex,
                new UnityEngine.Rect(0f, 0f, tex.width, tex.height), new UnityEngine.Vector2(0.5f, 0.5f), 100f);
            Faces[unitId] = s;
            return s;
        }

        /// <summary>The sign of a sect, by its id ("Sect_Antiquity") or short name.</summary>
        public static string Emblem(string sectId)
        {
            if (string.IsNullOrEmpty(sectId)) return null;
            return Sects.TryGetValue(Key(sectId), out var s) ? s : "candle";
        }

        /// <summary>The sign of a power, by its name in the table; a power nobody has
        /// drawn yet shows the common one.</summary>
        public static string Power(string name)
            => name != null && Powers.TryGetValue(name, out var s) ? s : "candle";
    }
}
