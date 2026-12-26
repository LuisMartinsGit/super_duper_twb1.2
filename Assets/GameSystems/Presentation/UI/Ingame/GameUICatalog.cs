// GameUICatalog.cs
// What the in-match interface needs from the asset database besides its looks
// (those are UISkinCatalog's): the picture of every entity. Loaded from
// Resources/GameUICatalog.
//
// Until 2026-12-26 this was the bridge to the artist-authored panel prefabs in
// GameData/Scenes/Menus/GameUI; the panels are built from the pieces of the
// current look now (docs/Design/UI_Skins.md) and those prefabs are not used.

using UnityEngine;

namespace TheWaningBorder.UI.Ingame
{
    [CreateAssetMenu(fileName = "GameUICatalog", menuName = "TWB/Game UI Catalog")]
    public sealed class GameUICatalog : ScriptableObject
    {
        public SymbolEntry[] entitySymbols;

        [System.Serializable]
        public sealed class SymbolEntry
        {
            public string key;
            public Sprite sprite;
        }
    }
}
