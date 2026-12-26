// UISkinCatalog.cs
// The looks this build has, in Resources so that UISkins finds them. An edition
// without a culture ships without its look (Editor/EditionContent.cs).

using System.Collections.Generic;
using UnityEngine;

namespace TheWaningBorder.UI.Skin
{
    [CreateAssetMenu(fileName = "UISkinCatalog", menuName = "TWB/UI Skin Catalog")]
    public sealed class UISkinCatalog : ScriptableObject
    {
        public List<UISkin> skins = new List<UISkin>();

        /// <summary>What the menus wear while no match runs (Cultures.*).</summary>
        public byte menuCulture;
    }
}
