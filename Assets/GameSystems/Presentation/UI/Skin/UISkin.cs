// UISkin.cs
// One look of the whole interface: Age 0, or one of the three cultures
// (docs/Design/UI_Skins.md). It holds the pieces the panels are built from, the
// pictograms chased in the look's own metal, its colours and its fonts - and no
// layout: every look puts everything in the same place, so a player who ages up
// finds each button where it was.
//
// The assets are generated, never hand edited: tools/ui_skins/ draws the pieces,
// cuts the sheets and writes this asset next to them
// (Assets/GameData/UISkins/<Look>/). UISkinCatalog lists the looks a build has.

using UnityEngine;

namespace TheWaningBorder.UI.Skin
{
    [CreateAssetMenu(fileName = "UISkin", menuName = "TWB/UI Skin")]
    public sealed class UISkin : ScriptableObject
    {
        public byte culture;                                // Cultures.None is Age 0
        public Color text = Color.white, dim = Color.grey, accent = Color.yellow,
                     good = Color.green, bad = Color.red, ready = Color.cyan,
                     health = Color.red, healthLight = Color.red,
                     field = Color.black, ink = Color.black, focus = Color.white;
        public Font titleFont, textFont, boldFont;
        public float titleScale = 1f;                       // evens out the height of the title fonts
        public float titleSpacing;                          // extra letter spacing, in em
        public Sprite[] pieces;                             // found by their names
        public Sprite[] icons;                              // pictograms, by the name of the flat original
    }
}
