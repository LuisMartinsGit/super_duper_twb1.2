// StartCultureOption.cs
// The lobby's START WITH CULTURE option (2026-10-14), shared by the skirmish
// and multiplayer lobbies. It replaced the STARTING AGE dropdown:
//
//   OFF  every faction starts in Age 0 and picks its culture in play.
//   ON   every seat of the roster shows a list of cultures — RUNAI / FERALDIS /
//        ALANTHOR / OPEN. A faction given a culture starts the match already
//        aged into it (StartAgePromoter, Age 1); OPEN starts in Age 0 as usual.
//
// The choices are filtered through the edition (GameEdition.Allows), so a
// lobby never offers a culture the build cannot play. ONE source for both
// screens, for the reason LobbyOptions gives.

using System.Collections.Generic;
using TheWaningBorder.Core.Config;

namespace TheWaningBorder.UI.Menus.Panels
{
    public static class StartCultureOption
    {
        /// <summary>The cultures a row may pick, in menu order, OPEN last.
        /// Built per call: the edition can change in the editor.</summary>
        public static List<byte> Choices()
        {
            var list = new List<byte>(4);
            foreach (var c in new[] { Cultures.Runai, Cultures.Feraldis, Cultures.Alanthor })
                if (GameEdition.Allows(c)) list.Add(c);
            list.Add(Cultures.None);
            return list;
        }

        public static string Label(byte culture) => culture switch
        {
            Cultures.Runai    => "RUNAI",
            Cultures.Feraldis => "FERALDIS",
            Cultures.Alanthor => "ALANTHOR",
            _                 => "OPEN",
        };

        /// <summary>A slot's stored culture, put through the edition gate:
        /// a culture this build cannot play reads as OPEN.</summary>
        public static byte Gated(byte culture)
            => culture == Cultures.None || !GameEdition.Allows(culture) ? Cultures.None : culture;

        /// <summary>
        /// Publish the option into GameSettings at match start. ON with at
        /// least one cultured slot promotes those factions (StartAge Age1);
        /// every other case is an ordinary Age 0 start.
        /// </summary>
        public static void Apply(bool on)
        {
            System.Array.Clear(GameSettings.FactionStartCulture, 0, GameSettings.FactionStartCulture.Length);
            bool any = false;
            if (on)
                for (int i = 0; i < LobbyConfig.ActiveSlotCount; i++)
                {
                    var s = LobbyConfig.Slots[i];
                    if (s == null || s.Type == SlotType.Empty) continue;
                    int f = (int)s.Faction;
                    if (f < 0 || f >= GameSettings.FactionStartCulture.Length) continue;
                    byte c = Gated(s.StartCulture);
                    GameSettings.FactionStartCulture[f] = c;
                    any |= c != Cultures.None;
                }
            GameSettings.PerFactionStartCulture = on && any;
            GameSettings.StartAge = on && any ? SkirmishStartAge.Age1 : SkirmishStartAge.Age0;
            GameSettings.StartCulture = Cultures.Alanthor;   // unused while per-faction is on
        }
    }
}
