// HeroBarWidget.cs
// The small bar every hero wears (docs/Design/Heroes.md §2): their level on a
// coin, their health in their side's colour, and under it a thread of gold for
// the way to the next level. In pixels of a 1080-line screen, like the plain
// health bars.

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class HeroBarWidget : MonoBehaviour
    {
        private const float Width = 58f, Coin = 19f, HealthH = 7f, XpH = 3f;

        private WorldBar _health, _xp;
        private TMP_Text _level;
        private int _shown = -1;

        public static HeroBarWidget Make(RectTransform canvas)
        {
            var root = Kit.Rect(canvas, "HeroBar");
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(Width, Coin);
            var w = root.gameObject.AddComponent<HeroBarWidget>();

            w._health = WorldBar.Make(root, "Health", Width - Coin + 4f, HealthH);
            w._health.At(Coin - 4f, 3.5f);
            w._xp = WorldBar.Make(root, "Experience", Width - Coin + 2f, XpH);
            w._xp.At(Coin - 5f, -2.5f);
            w._xp.Fill.gameObject.AddComponent<SkinTint>().Set(Ink.Accent);

            var coin = Kit.Piece(root, "Coin", "coin_0");
            var cr = coin.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(0f, 0.5f);
            cr.pivot = new Vector2(0.5f, 0.5f);
            cr.anchoredPosition = new Vector2(Coin * 0.5f - 1f, 0f);
            cr.sizeDelta = Vector2.one * (Coin + 5f);
            w._level = GameUIKit.Text(root, "Level", "", 12f, Color.white, TextAlignmentOptions.Center, wrap: false);
            w._level.fontStyle = FontStyles.Bold;
            var lr = w._level.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0f, 0.5f);
            lr.pivot = new Vector2(0.5f, 0.5f);
            lr.anchoredPosition = cr.anchoredPosition;
            lr.sizeDelta = Vector2.one * 30f;
            return w;
        }

        public void Place(Vector2 screen, float scale)
        {
            var r = (RectTransform)transform;
            if (r.anchoredPosition != screen) r.anchoredPosition = screen;
            if (r.localScale.x != scale) r.localScale = Vector3.one * scale;
        }

        public void Show(float hp, float xp, int level, Color owner)
        {
            _health.Set(hp, owner);
            _xp.Set(xp);
            if (level != _shown) { _shown = level; _level.text = level.ToString(); }
            if (!gameObject.activeSelf) gameObject.SetActive(true);
        }

        public void Hide()
        {
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
