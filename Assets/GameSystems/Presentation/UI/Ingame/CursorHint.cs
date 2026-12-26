// CursorHint.cs
// What the pointer would do here, written beside it: the order that waits for
// its spot, why a target will not do, what a Farm would yield, how much a plan
// holds. One strip for all of them: they used to be five, drawn over each other.
//
// Whoever has something to say says it every frame; what is not said again is
// gone. Its canvas has no raycaster, so it can never take a click.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    [DefaultExecutionOrder(2000)]
    public sealed class CursorHint : MonoBehaviour
    {
        // In screen points.
        private const int Most = 6;
        private const float Size = 16f, Step = 22f, PadX = 13f, PadY = 8f, IconRoom = 24f;
        /// <summary>Clear of the pointer's own picture.</summary>
        private const float GapX = 20f, GapY = 22f;

        private struct Line
        {
            public string Text, Icon;
            public Color Colour;
        }

        private sealed class Row
        {
            public TMP_Text Label;
            public Image Icon;
            public SkinImage IconSkin;
        }

        private static readonly List<Line> _said = new List<Line>();
        private static int _saidAt = -1;
        private static CursorHint _instance;
        private static bool _quitting;

        private readonly List<Row> _rows = new List<Row>();
        private RectTransform _canvas, _root;

        /// <summary>A line for this frame, in one of the look's colours, with a picture before it or none.</summary>
        public static void Say(string text, Ink ink = Ink.Text, string icon = null) => Say(text, SkinText.Of(ink), icon);

        public static void Say(string text, Color colour, string icon = null)
        {
            if (_quitting || string.IsNullOrEmpty(text)) return;
            if (_saidAt != Time.frameCount) { _said.Clear(); _saidAt = Time.frameCount; }
            if (_said.Count >= Most) return;
            if (_instance == null) Make();
            _said.Add(new Line { Text = text, Colour = colour, Icon = icon });
        }

        private static void Make()
        {
            var go = new GameObject("GameUI_CursorHint", typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4990;   // under the tooltip, over the panels
            HudCanvas.Configure(go.GetComponent<CanvasScaler>(), HudCanvas.StagingReference);
            _instance = go.AddComponent<CursorHint>();
        }

        private void Awake()
        {
            _canvas = (RectTransform)transform;
            _root = Kit.Rect(transform, "Strip");
            _root.anchorMin = _root.anchorMax = Vector2.zero;
            Kit.Card(_root);
            _root.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            bool show = _said.Count > 0;
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
            if (!show) return;

            bool pictures = false;
            foreach (var line in _said) pictures |= line.Icon != null;
            float left = PadX + (pictures ? IconRoom : 0f), wide = 0f;
            float high = PadY * 2f + Step * _said.Count;
            for (int i = 0; i < _said.Count; i++)
            {
                var row = RowAt(i);
                var line = _said[i];
                float y = high - PadY - Step * (i + 0.5f);
                row.Label.text = line.Text;
                row.Label.color = line.Colour;
                Kit.Place(row.Label.rectTransform, left, y - Step * 0.5f, 600f, Step);
                wide = Mathf.Max(wide, row.Label.GetPreferredValues().x / Kit.U);
                Kit.SetActive(row.Icon, line.Icon != null);
                if (line.Icon == null) continue;
                row.IconSkin.Show(line.Icon, true);
                row.Icon.color = line.Colour;
                Kit.PlaceMiddle(row.Icon.rectTransform, PadX + 8f, y, 18f, 18f);
            }
            for (int i = _said.Count; i < _rows.Count; i++)
            {
                Kit.SetActive(_rows[i].Label, false);
                Kit.SetActive(_rows[i].Icon, false);
            }
            _said.Clear();
            Stand(left + wide + PadX, high);
        }

        private Row RowAt(int i)
        {
            while (_rows.Count <= i)
            {
                var icon = Kit.Icon(_root, "Picture", "info", 0f, 0f, 18f);
                _rows.Add(new Row
                {
                    Icon = icon,
                    IconSkin = icon.GetComponent<SkinImage>(),
                    Label = Kit.Text(_root, "Line", 0f, 0f, "", Size, Ink.Free, Face.Bold, Side.Left),
                });
            }
            Kit.SetActive(_rows[i].Label, true);
            return _rows[i];
        }

        /// <summary>Below the pointer and to its right; on the other side where the screen ends.</summary>
        private void Stand(float w, float h)
        {
            _root.sizeDelta = new Vector2(w, h) * Kit.U;
            Vector2 mouse = UnityEngine.Input.mousePosition;
            float k = _canvas.rect.width / Mathf.Max(1f, Screen.width);
            Vector2 at = mouse * k, size = _root.sizeDelta;
            bool flipX = at.x + GapX * Kit.U + size.x > _canvas.rect.width;
            bool flipY = at.y - GapY * Kit.U - size.y < 0f;
            _root.pivot = new Vector2(flipX ? 1f : 0f, flipY ? 0f : 1f);
            _root.anchoredPosition = at + new Vector2(flipX ? -GapX : GapX, flipY ? GapY : -GapY) * Kit.U;
        }

        private void OnApplicationQuit() => _quitting = true;

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
