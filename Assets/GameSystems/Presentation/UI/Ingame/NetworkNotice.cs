// NetworkNotice.cs
// A multiplayer match's word on its own network: whom it waits for, that a
// player is lost and when the match will end for it, that the two games have
// parted. Only while something is wrong; the numbers (ping, input delay) stand
// small beside the minimap.
//
// While this is up, NetworkStatusOverlay - the same words in plain IMGUI - keeps
// silent. That one stays for the case the interface never came up.

using TMPro;
using UnityEngine;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Multiplayer;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public sealed class NetworkNotice : MonoBehaviour
    {
        // In screen points.
        private const float Wide = 640f, FromTop = 250f, TextX = 92f;
        private const float RefreshInterval = 0.1f;

        private RectTransform _win;
        private SkinText _ink;
        private TMP_Text _says, _numbers;
        private SkinImage _picture;
        private float _next;

        private void Awake()
        {
            var foot = Kit.Stage(transform, "Foot", 1f, 0f);
            _numbers = Kit.Text(foot, "Numbers", Kit.ScreenW - 420f, 14f, "", 12.5f, Ink.Text, Face.Text, Side.Right, 260f).Halo();

            _win = Kit.Rect(transform, "Notice");
            _win.anchorMin = _win.anchorMax = new Vector2(0.5f, 1f);
            _win.pivot = new Vector2(0.5f, 1f);
            _win.anchoredPosition = new Vector2(0f, -FromTop) * Kit.U;
            Kit.Window(_win);
            _picture = Kit.Icon(_win, "Picture", "sandglass_1", 0f, 0f, 40f).GetComponent<SkinImage>();
            _says = Kit.Paragraph(_win, "Says", TextX, 0f, Wide - TextX - 34f, 40f, "", 18f, Ink.Text);
            _ink = _says.GetComponent<SkinText>();
            _win.gameObject.SetActive(false);
            NetworkStatusOverlay.Replaced = true;
        }

        private void OnDestroy() => NetworkStatusOverlay.Replaced = false;

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + RefreshInterval;

            var ls = LockstepManager.Instance;
            Kit.SetActive(_numbers, ls != null);
            if (ls == null) { Kit.SetActive(_win, false); return; }

            float ping = ls.WorstLatencyMs;
            _numbers.text = string.Format(Loc.T("{0} Hz  delay {1:0} ms  "), LockstepTiming.TicksPerSecond, LockstepTiming.InputDelayMs)
                + (ping > 0f ? $"ping {ping:0} ms" : "ping \u2014");

            string text = NetworkStatusOverlay.Trouble(ls, out bool over);
            Kit.SetActive(_win, text != null);
            if (text != null) Write(text, over ? "cancle" : "sandglass_1", over ? Ink.Bad : Ink.Text);
        }

        private void Write(string text, string picture, Ink ink)
        {
            _picture.Show(picture, true);
            _ink.Colour(ink);
            if (_says.text != text) _says.text = text;
            float w = Wide - TextX - 34f;
            float h = Kit.HeightOf(_says, text, w), high = Mathf.Max(92f, h + 48f);
            _win.sizeDelta = new Vector2(Wide, high) * Kit.U;
            Kit.PlaceMiddle(((Component)_picture).GetComponent<RectTransform>(), 52f, high * 0.5f, 40f, 40f);
            var rt = _says.rectTransform;
            rt.sizeDelta = new Vector2(w, h) * Kit.U;
            rt.anchoredPosition = new Vector2(TextX, high * 0.5f + h * 0.5f) * Kit.U;
        }
    }
}
