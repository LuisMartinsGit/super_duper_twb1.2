// LobbyOptions.cs
// The match-option vocabulary both lobbies offer: starting resources, and the
// starting age / culture ladder.
//
// ONE source, deliberately. These lists used to live as private statics in
// SkirmishPanel, and the multiplayer lobby simply did not offer the options at
// all. Giving multiplayer its own copy would have set up exactly the failure
// SkirmishPanel's own comments warn about in capitals: an age label that
// promises one culture while the ship gate quietly starts another. That bug
// shipped once already, from a hard-coded "(FER)" suffix. The label and the
// behaviour now come from the same call for both screens.

using TheWaningBorder.Core.Config;

namespace TheWaningBorder.UI.Menus.Panels
{
    public static class LobbyOptions
    {
        /// <summary>Starting-resources levels, index-parallel with
        /// StartingResourcesLevel (2026-10-16: was NORMAL / MAX).</summary>
        public static readonly string[] ResourceNames = { "LOW", "NORMAL", "HIGH", "MAX" };

        /// <summary>Difficulty names, index-parallel with LobbyAIDifficulty.</summary>
        public static readonly string[] DifficultyNames =
            { "EASY", "STANDARD", "HARD", "EXPERT", "BEGINNER", "CHEATING" };

        /// <summary>The dropdown's order, gentlest first. Beginner and Cheating
        /// sit last in the enum so the other values keep indexing per-tier
        /// tables, hence <see cref="OptionOf"/> and <see cref="LevelOf"/>. Both
        /// lobbies read these, so a new tier reaches both.</summary>
        public static readonly string[] DifficultyOptions =
            { "BEGINNER", "EASY", "STANDARD", "HARD", "EXPERT", "CHEATING" };

        public static int OptionOf(LobbyAIDifficulty level)
            => level == LobbyAIDifficulty.Beginner ? 0
               : level == LobbyAIDifficulty.Cheating ? 5 : (int)level + 1;

        public static LobbyAIDifficulty LevelOf(int option)
            => option == 0 ? LobbyAIDifficulty.Beginner
               : option == 5 ? LobbyAIDifficulty.Cheating : (LobbyAIDifficulty)(option - 1);

        /// <summary>Team names: the dropdown value IS the team index.</summary>
        public static readonly string[] TeamNames = BuildTeamNames();

        private static string[] BuildTeamNames()
        {
            var names = new string[Alliances.MaxTeams + 1];
            names[Alliances.NoTeam] = "NO TEAM";
            for (int i = 1; i < names.Length; i++) names[i] = $"TEAM {i}";
            return names;
        }

        /// <summary>AI personalities, index-parallel with LobbyAIStrategy.</summary>
        public static readonly string[] StrategyNames =
            { "RANDOM", "ECONOMIST", "BALANCED", "TECHNOLOGIST", "AGGRESSOR", "TURTLE", "DEFENDER" };

        /// <summary>A table of names as the lists show it: translated, and not in capitals.</summary>
        public static string[] Shown(string[] names)
        {
            var shown = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
                shown[i] = MenuStage.Sentence(TheWaningBorder.Core.Localization.Loc.T(names[i]));
            return shown;
        }

        /// <summary>Culture each age entry starts every faction in, BEFORE the
        /// ship gate. Index-parallel with <see cref="AgeBaseNames"/>.</summary>
        private static readonly byte[] AgeCultures =
        {
            Cultures.None,      // AGE 0 — no promotion, culture chosen in play
            Cultures.Alanthor,
            Cultures.Alanthor,
            Cultures.Alanthor,
            Cultures.Feraldis,  // AGE 4 — top of the ladder, both verb gates open
        };

        private static readonly string[] AgeBaseNames =
            { "AGE 0", "AGE 1", "AGE 2", "AGE 3", "AGE 4" };

        /// <summary>
        /// Age entries as the player sees them. The culture suffix is DERIVED
        /// from the gated culture, never written by hand — see the file header.
        /// Declared after the arrays it reads: static field initialisers run in
        /// declaration order.
        /// </summary>
        public static readonly string[] AgeNames = BuildAgeNames();

        private static string[] BuildAgeNames()
        {
            var names = new string[AgeBaseNames.Length];
            for (int i = 0; i < names.Length; i++)
            {
                byte culture = i < AgeCultures.Length
                    ? CultureConfig.Playable(AgeCultures[i])
                    : Cultures.None;
                string suffix = CultureSuffix(culture);
                names[i] = suffix.Length == 0 ? AgeBaseNames[i] : $"{AgeBaseNames[i]} ({suffix})";
            }
            return names;
        }

        private static string CultureSuffix(byte culture) => culture switch
        {
            Cultures.Alanthor => "AL",
            Cultures.Feraldis => "FER",
            Cultures.Runai    => "RU",
            _                 => string.Empty,
        };

        /// <summary>
        /// Culture for a start age, read straight from AgeCultures and put
        /// through the ship gate — so what the dropdown promises is what the
        /// match actually starts in.
        ///
        /// DERIVED, never stored. An earlier version of the skirmish panel kept
        /// a _startCulture field updated from the dropdown's onValueChanged;
        /// SyncOptions restores the saved age with SetValueWithoutNotify, which
        /// by design does NOT fire that listener, so reopening the lobby on a
        /// saved "AGE 4 (FER)" left the age at 4 and the culture at its Alanthor
        /// default. That shipped exactly once and produced a match of four
        /// Alanthor players from an option labelled (FER).
        /// </summary>
        public static byte CultureForAge(SkirmishStartAge age)
        {
            int i = (int)age;
            byte culture = i >= 0 && i < AgeCultures.Length ? AgeCultures[i] : Cultures.Alanthor;
            return CultureConfig.Playable(culture);
        }
    }
}
