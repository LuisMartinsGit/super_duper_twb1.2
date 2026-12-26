// SkinTint.cs
// Two small colours that are not the look's own drawing: a flat shape in one of
// its colours, and the line of the player's colour in every edge.

using UnityEngine;
using UnityEngine.UI;

namespace TheWaningBorder.UI.Skin
{
    [DisallowMultipleComponent]
    public sealed class SkinTint : MonoBehaviour
    {
        [SerializeField, HideInInspector] private Ink _ink;
        [SerializeField, HideInInspector] private float _alpha = 1f;
        [SerializeField, HideInInspector] private bool _player;
        private Graphic _graphic;
        private Color _worn;

        public SkinTint Set(Ink ink, float alpha = 1f)
        {
            _ink = ink; _alpha = alpha; _player = false;
            Dress();
            return this;
        }

        public SkinTint Player()
        {
            _player = true;
            Dress();
            return this;
        }

        private void OnEnable() { UISkins.Changed += Dress; Dress(); }
        private void OnDisable() => UISkins.Changed -= Dress;

        private void Update()
        {
            // A spectator changes sides, a lobby changes colours.
            if (_player && PlayerColour() != _worn) Dress();
        }

        private static Color PlayerColour()
        {
            var c = FactionColors.Get(GameSettings.ViewFactionOrLocal);
            c.a = 1f;
            return c;
        }

        private void Dress()
        {
            if (_graphic == null) _graphic = GetComponent<Graphic>();
            if (_graphic == null) return;
            if (_player) { _worn = PlayerColour(); _graphic.color = _worn; return; }
            var c = SkinText.Of(_ink);
            c.a *= _alpha;
            _graphic.color = Kit.Seen(c);
        }
    }
}
