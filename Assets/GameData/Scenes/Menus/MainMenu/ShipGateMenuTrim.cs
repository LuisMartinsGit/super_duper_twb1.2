// ShipGateMenuTrim.cs
// Which entries of the main menu the shipped player leaves out, because what is
// behind them is not ready to put in front of a tester (docs/Design/Alpha_Build.md):
//
//   Campaign    not made yet
//   Scenarios   the developer's test scenes. MapRegistry.ShipScenarios == false
//               keeps their scenes out of the build, so the entry has to go with
//               them: a scene that is not there strands the player on the menu.
//
// Load Game is in since 2026-10-08 (docs/Design/Replays_And_Saves.md), Multiplayer
// since 2026-08-16 (docs/Multiplayer_Desync_Sweep_2026-08-16.md; discovery is LAN
// only). The editor keeps the whole menu.

namespace TheWaningBorder.UI.Menus
{
    public static class ShipGateMenuTrim
    {
        private static readonly string[] AlphaHiddenMenuItems =
        {
            "Menu_Item_Campaign",
            "Menu_Item_Scenarios",
        };

        /// <summary>
        /// Flip to true to see the shipped menu in the editor's Play mode, without a
        /// build. Not const on purpose: a constant folds into its `if` and the other
        /// branch warns that it is never reached (as MapRegistry.ShipScenarios).
        /// </summary>
        private static readonly bool PreviewAlphaTrimInEditor = false;

        /// <summary>Whether this build's main menu goes without an entry, by its object name.</summary>
        public static bool Hides(string item)
        {
#if UNITY_EDITOR
            if (!PreviewAlphaTrimInEditor) return false;
#endif
            return System.Array.IndexOf(AlphaHiddenMenuItems, item) >= 0;
        }
    }
}
