// StartCultureOption.cs
// The lobby's START WITH CULTURE option (2026-10-14), shared by the skirmish
// and multiplayer lobbies. It replaced the STARTING AGE dropdown:
//
//   OFF  every faction starts in Age 0 and picks its culture in play.
//   ON   every seat of the roster shows a list of cultures — RUNAI / FERALDIS /
//        ALANTHOR / OPEN. A faction given a culture starts the match already
//        aged into it (StartAgePromoter, Age 1); OPEN starts in Age 0 as usual.
//
// ONE source for both screens, for the reason LobbyOptions gives.

using System.Collections.Generic;
using TheWaningBorder.Core.Config;

namespace TheWaningBorder.UI.Menus.Panels
{
    public static class StartCultureOption
    {
        /// <summary>The cultures a row may pick, in menu order, OPEN last.</summary>
        public static List<byte> Choices()
            => new List<byte> { Cultures.Runai, Cultures.Feraldis, Cultures.Alanthor, Cultures.None };

        public static string Label(byte culture) => culture switch
        {
            Cultures.Runai    => "RUNAI",
            Cultures.Feraldis => "FERALDIS",
            Cultures.Alanthor => "ALANTHOR",
            _                 => "OPEN",
        };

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
                    byte c = s.StartCulture;
                    GameSettings.FactionStartCulture[f] = c;
                    any |= c != Cultures.None;
                }
            GameSettings.PerFactionStartCulture = on && any;
            GameSettings.StartAge = on && any ? SkirmishStartAge.Age1 : SkirmishStartAge.Age0;
            GameSettings.StartCulture = Cultures.Alanthor;   // unused while per-faction is on
        }
    }
}
