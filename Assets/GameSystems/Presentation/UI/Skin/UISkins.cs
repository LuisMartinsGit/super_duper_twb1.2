// UISkins.cs
// Which look the interface wears now, and where its pieces come from.
//
//   UISkins.Use(culture)  - the director calls it when the viewed side ages up
//   UISkins.Piece("win")  - a piece of the current look
//   UISkins.Changed       - everything already on screen dresses again
//
// A look that lacks a piece borrows it from Age 0, and says so once in the log:
// a missing piece is a data error, never an invisible panel.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace TheWaningBorder.UI.Skin
{
    public static class UISkins
    {
        public const string CatalogPath = "UISkinCatalog";

        /// <summary>The look changed.</summary>
        public static event System.Action Changed;

        private sealed class Loaded
        {
            public UISkin Skin;
            public readonly Dictionary<string, Sprite> Pieces =
                new Dictionary<string, Sprite>(System.StringComparer.OrdinalIgnoreCase);
            public readonly Dictionary<string, Sprite> Icons =
                new Dictionary<string, Sprite>(System.StringComparer.OrdinalIgnoreCase);
        }

        private static readonly List<Loaded> _looks = new List<Loaded>();
        private static readonly HashSet<string> _missing = new HashSet<string>();
        private static readonly Dictionary<Font, TMP_FontAsset> _fonts = new Dictionary<Font, TMP_FontAsset>();
        private static Loaded _current, _base;
        private static bool _tried;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Changed = null;
            _looks.Clear();
            _missing.Clear();
            _fonts.Clear();
            _current = _base = null;
            _tried = false;
        }

        /// <summary>The look worn now. Null only when the build has no looks at all.</summary>
        public static UISkin Current { get { Load(); return _current?.Skin; } }

        /// <summary>The look the menus wear while no match runs.</summary>
        public static byte MenuCulture { get; private set; }

        public static bool Ready { get { Load(); return _current != null; } }

        private static void Load()
        {
            if (_tried) return;
            _tried = true;
            var catalog = Resources.Load<UISkinCatalog>(CatalogPath);
            if (catalog == null)
            {
                Debug.LogError("[UISkins] Resources/" + CatalogPath + ".asset is missing - the interface has no look.");
                return;
            }
            foreach (var skin in catalog.skins)
            {
                if (skin == null) continue;
                var l = new Loaded { Skin = skin };
                Index(skin.pieces, l.Pieces);
                Index(skin.icons, l.Icons);
                _looks.Add(l);
                if (skin.culture == Cultures.None) _base = l;
            }
            if (_looks.Count == 0)
            {
                Debug.LogError("[UISkins] The skin catalog is empty - the interface has no look.");
                return;
            }
            _base ??= _looks[0];
            MenuCulture = catalog.menuCulture;
            _current = _base;
            foreach (var l in _looks)
                if (l.Skin.culture == MenuCulture) _current = l;
        }

        private static void Index(Sprite[] sprites, Dictionary<string, Sprite> into)
        {
            if (sprites == null) return;
            foreach (var s in sprites)
                if (s != null) into[s.name] = s;
        }

        /// <summary>Puts on the look of a culture. An unknown one (another
        /// edition's) leaves Age 0 on.</summary>
        public static void Use(byte culture)
        {
            Load();
            if (_looks.Count == 0) return;
            var next = _base;
            foreach (var l in _looks)
                if (l.Skin.culture == culture) { next = l; break; }
            if (next == _current) return;
            _current = next;
            Changed?.Invoke();
        }

        public static Sprite Piece(string name)
        {
            Load();
            if (_current == null || string.IsNullOrEmpty(name)) return null;
            if (_current.Pieces.TryGetValue(name, out var s)) return s;
            if (_missing.Add(_current.Skin.name + "/" + name))
                Debug.LogError("[UISkins] " + _current.Skin.name + " has no piece \"" + name + "\".");
            return _base != null && _base.Pieces.TryGetValue(name, out s) ? s : null;
        }

        /// <summary>A pictogram in the look's own metal, by the name of the flat
        /// original; false when this one was never chased (a rendered picture).</summary>
        public static bool TryIcon(string name, out Sprite sprite)
        {
            Load();
            sprite = null;
            return _current != null && !string.IsNullOrEmpty(name)
                && (_current.Icons.TryGetValue(name, out sprite)
                    || (_base != null && _base.Icons.TryGetValue(name, out sprite)));
        }

        public static Sprite Icon(string name) => TryIcon(name, out var s) ? s : null;

        // ── fonts ──
        // Built from the font files when first needed: the files are the one
        // source, and no generated atlas has to be kept in step with them.

        private const string Letters =
            " ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789.,:;!?'\"()[]/%+-–—·…×áàâãçéêíóôõúüÁÀÂÃÇÉÊÍÓÔÕÚ";

        public static TMP_FontAsset TitleFont => Font(Current != null ? Current.titleFont : null);
        public static TMP_FontAsset TextFont => Font(Current != null ? Current.textFont : null);
        public static TMP_FontAsset BoldFont => Font(Current != null ? Current.boldFont : null);

        private static TMP_FontAsset Font(Font file)
        {
            if (file == null) return TMP_Settings.defaultFontAsset;
            if (_fonts.TryGetValue(file, out var ready) && ready != null) return ready;
            var fa = TMP_FontAsset.CreateFontAsset(file, 80, 8, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            if (fa == null)
            {
                if (_missing.Add("font/" + file.name))
                    Debug.LogError("[UISkins] No font asset could be made from " + file.name + " - include its font data.");
                fa = TMP_Settings.defaultFontAsset;
            }
            else
            {
                fa.name = file.name + " (skin)";
                fa.TryAddCharacters(Letters, out _);
                if (TMP_Settings.defaultFontAsset != null)
                {
                    fa.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                    fa.fallbackFontAssetTable.Add(TMP_Settings.defaultFontAsset);
                }
            }
            _fonts[file] = fa;
            // <b> and FontStyles.Bold in the text face draw the real bold cut, not a
            // fattened medium; <font-weight=500> in the bold face draws the medium.
            var skin = Current;
            if (skin == null || skin.boldFont == null || skin.textFont == null || skin.boldFont == skin.textFont) return fa;
            if (file == skin.textFont) fa.fontWeightTable[7].regularTypeface = Font(skin.boldFont);
            else if (file == skin.boldFont) fa.fontWeightTable[5].regularTypeface = Font(skin.textFont);
            return fa;
        }
    }
}
