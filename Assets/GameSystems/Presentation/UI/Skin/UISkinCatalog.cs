// UISkinCatalog.cs
// The looks the game has, in Resources so that UISkins finds them.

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
