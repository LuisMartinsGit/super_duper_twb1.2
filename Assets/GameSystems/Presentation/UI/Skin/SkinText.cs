// SkinText.cs
// A label that belongs to the look: which of its fonts it is set in, and which
// of its colours it wears. Code that needs another colour for a moment simply
// sets the label's; the look takes over again only from its own colour.

using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TheWaningBorder.UI.Skin
{
    public enum Ink : byte { Text, Dim, Accent, Good, Bad, Ready, Dark, Focus, Field, Free }
    public enum Face : byte { Text, Bold, Title }

    [DisallowMultipleComponent]
    public sealed class SkinText : MonoBehaviour
    {
        [SerializeField, HideInInspector] private Face _face;
        [SerializeField, HideInInspector] private Ink _ink = Ink.Free;
        [SerializeField, HideInInspector] private float _size;
        [SerializeField, HideInInspector] private float _halo;
        [SerializeField, HideInInspector] private TMP_Text _label;
        [SerializeField, HideInInspector] private UISkin _seen;

        /// <summary>The text face's own space is a sixth of its height: too tight at these
        /// sizes. In hundredths of the size, on top of it.</summary>
        private const float WordGap = 7f;

        public static Color Of(Ink ink, UISkin s = null)
        {
            s = s != null ? s : UISkins.Current;
            if (s == null) return Color.white;
            return ink switch
            {
                Ink.Dim => s.dim,
                Ink.Accent => s.accent,
                Ink.Good => s.good,
                Ink.Bad => s.bad,
                Ink.Ready => s.ready,
                Ink.Dark => s.ink,
                Ink.Focus => s.focus,
                Ink.Field => s.field,
                _ => s.text,
            };
        }

        /// <summary>The tag that opens a colour of the look, for words inside a text.</summary>
        public static string Tag(Ink ink) => "<color=#" + ColorUtility.ToHtmlStringRGB(Of(ink)) + ">";

        public SkinText Set(Face face, Ink ink, float size)
        {
            _face = face;
            _ink = ink;
            _size = size;
            _label = GetComponent<TMP_Text>();
            _seen = UISkins.Current;
            if (face != Face.Title)
            {
                if (size > 0f) _label.fontSize = size;
                _label.characterSpacing = 0f;
                _label.wordSpacing = WordGap;
            }
            Font();
            if (ink != Ink.Free) _label.color = Of(ink);
            return this;
        }

        /// <summary>A dark edge round the letters, for figures that stand on the world or
        /// over a picture. A share of the letter's stroke; it outlives a change of look.</summary>
        public SkinText Halo(float width)
        {
            _halo = width;
            Edge();
            return this;
        }

        private void Edge()
        {
            if (_halo <= 0f || _label == null) return;
            var m = Edged(_label.font, _halo);
            if (m == null || _label.fontSharedMaterial == m) return;
            _label.fontSharedMaterial = m;
            _label.UpdateMeshPadding();
        }

        /// <summary>One material for every label with this font and this edge, so that
        /// the figures over an army are drawn together and not one by one.</summary>
        private static Material Edged(TMP_FontAsset font, float width)
        {
            if (font == null || font.material == null) return null;
            var key = (font, Mathf.RoundToInt(width * 100f));
            if (_edged.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(font.material) { name = font.name + " edge", hideFlags = HideFlags.HideAndDontSave };
            m.EnableKeyword(ShaderUtilities.Keyword_Outline);
            m.SetFloat(ShaderUtilities.ID_FaceDilate, width * 0.5f);
            m.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            m.SetColor(ShaderUtilities.ID_OutlineColor, Kit.Seen(new Color(0f, 0f, 0f, 0.92f)));
            _edged[key] = m;
            return m;
        }

        private static readonly Dictionary<(TMP_FontAsset, int), Material> _edged
            = new Dictionary<(TMP_FontAsset, int), Material>();

        /// <summary>Another colour of the look.</summary>
        public void Colour(Ink ink)
        {
            if (_ink == ink) return;
            _ink = ink;
            if (_label != null && ink != Ink.Free) _label.color = Of(ink);
        }

        private void OnEnable()
        {
            UISkins.Changed += Dress;
            Dress();
        }

        private void OnDisable() => UISkins.Changed -= Dress;

        private void Dress()
        {
            if (_label == null) return;
            var old = _seen;
            _seen = UISkins.Current;
            Font();
            if (_ink != Ink.Free) { _label.color = Of(_ink); return; }
            // Its owner chose the colour: if it was one of the look it was made
            // in, it is the same one of the new look - also when the label slept
            // through the change.
            if (old == null || old == _seen) return;
            for (Ink i = Ink.Text; i < Ink.Free; i++)
                if (Same(_label.color, Of(i, old)))
                {
                    var c = Of(i);
                    c.a = _label.color.a;
                    _label.color = c;
                    return;
                }
        }

        private static bool Same(Color a, Color b)
            => Mathf.Abs(a.r - b.r) < 0.004f && Mathf.Abs(a.g - b.g) < 0.004f && Mathf.Abs(a.b - b.b) < 0.004f;

        private void Font()
        {
            var skin = UISkins.Current;
            var font = _face == Face.Title ? UISkins.TitleFont : _face == Face.Bold ? UISkins.BoldFont : UISkins.TextFont;
            if (font != null && _label.font != font) { _label.font = font; Edge(); }
            if (_face != Face.Title || skin == null) return;
            if (_size > 0f) _label.fontSize = _size * skin.titleScale;
            _label.characterSpacing = skin.titleSpacing * 100f;
        }
    }
}
