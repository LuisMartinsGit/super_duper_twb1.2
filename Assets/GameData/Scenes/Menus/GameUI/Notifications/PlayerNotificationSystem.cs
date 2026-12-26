// PlayerNotificationSystem.cs
// Short notices at the top of the screen, under the clock: "Not enough iron",
// "Garrison level 2 finished", and the events that concern everybody.
//
// A notice is as wide as what it says. Three kinds, told apart by their colour
// and their size: a plain one, a refusal in red, an announcement in the look's
// own metal and its title face, which also stays longer.
//
// The class NAME, NAMESPACE and static API are unchanged on purpose: Notify and
// NotifyError are called from 57 places.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    /// <summary>Queues what the player must be told and shows it. Call
    /// <see cref="Notify"/> or <see cref="NotifyError"/> from anywhere.</summary>
    public sealed class PlayerNotificationSystem : MonoBehaviour
    {
        #region Tunables

        /// <summary>How long a notification stays up.</summary>
        const float DefaultDuration = 2.5f;

        /// <summary>How long an announcement (a match-level event) stays up.</summary>
        const float AnnounceDuration = 6f;

        /// <summary>Seconds of fade at the end of that life.</summary>
        const float FadeDuration = 0.5f;

        /// <summary>Most pills on screen at once; the oldest is dropped past this.</summary>
        const int MaxVisible = 5;

        // In screen points, from the top of the screen.
        const float Top = 115f, Gap = 5f;
        const float PlainH = 34f, PlainSize = 17f, AnnounceH = 46f, AnnounceSize = 23f;
        const float Margin = 30f, Narrowest = 170f, Widest = 860f;

        #endregion

        #region Static API

        /// <summary>
        /// Raised for every notification (message, isError), whether or not a
        /// stack exists to draw it.
        /// </summary>
        public static event System.Action<string, bool> Emitted;

        /// <summary>Show a warning notification.</summary>
        public static void Notify(string message)
        {
            Emitted?.Invoke(message, false);
            TheWaningBorder.Audio.GameSounds.Play(TheWaningBorder.Audio.Sfx.Notice);
            if (_instance != null) _instance.Add(message, Ink.Text);
        }

        /// <summary>Show an announcement: a match-level event (the Shardroot,
        /// territory), held longer than a notice.</summary>
        public static void Announce(string message)
        {
            Emitted?.Invoke(message, false);
            TheWaningBorder.Audio.GameSounds.Play(TheWaningBorder.Audio.Sfx.Message);
            if (_instance != null) _instance.Add(message, Ink.Accent, AnnounceDuration);
        }

        /// <summary>Show an error notification.</summary>
        public static void NotifyError(string message)
        {
            Emitted?.Invoke(message, true);
            TheWaningBorder.Audio.GameSounds.Play(TheWaningBorder.Audio.Sfx.UiRefused);
            if (_instance != null) _instance.Add(message, Ink.Bad);
        }

        #endregion

        sealed class Notice
        {
            public RectTransform Root;
            public TMP_Text Label;
            public SkinText Ink;
            public SkinTint Left, Right;
            public CanvasGroup Fade;
            public string Message;
            public float Remaining, Height;
        }

        static PlayerNotificationSystem _instance;

        readonly List<Notice> _live = new List<Notice>();
        readonly Stack<Notice> _pool = new Stack<Notice>();
        RectTransform _stack;

        #region Lifecycle

        void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(this); return; }
            _instance = this;
            _stack = Kit.Rect(transform, "Notices");
            _stack.anchorMin = _stack.anchorMax = _stack.pivot = new Vector2(0.5f, 1f);
            _stack.anchoredPosition = new Vector2(0f, -Top * Kit.U);
            _stack.sizeDelta = Vector2.zero;
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            bool gone = false;

            for (int i = _live.Count - 1; i >= 0; i--)
            {
                var n = _live[i];
                n.Remaining -= dt;
                if (n.Remaining <= 0f)
                {
                    Release(n);
                    _live.RemoveAt(i);
                    gone = true;
                    continue;
                }

                // Fade only over the last stretch of life, so a notice reads as
                // solid until it is on its way out.
                n.Fade.alpha = Mathf.Clamp01(n.Remaining / FadeDuration);
            }
            if (gone) Arrange();
        }

        #endregion

        #region Queue

        void Add(string message, Ink ink, float duration = DefaultDuration)
        {
            // The same message again keeps the notice already on screen alive
            // instead of stacking a second one.
            foreach (var live in _live)
                if (live.Message == message)
                {
                    live.Remaining = Mathf.Max(live.Remaining, duration);
                    return;
                }

            while (_live.Count >= MaxVisible)
            {
                Release(_live[0]);
                _live.RemoveAt(0);
            }

            bool loud = ink == Ink.Accent;
            var n = _pool.Count > 0 ? _pool.Pop() : Make();
            n.Message = message;
            n.Remaining = duration;
            n.Ink.Set(loud ? Face.Title : Face.Bold, ink, (loud ? AnnounceSize : PlainSize) * Kit.U);
            n.Label.text = message;
            n.Left.Set(ink, 0.9f);
            n.Right.Set(ink, 0.9f);
            n.Fade.alpha = 1f;
            n.Height = loud ? AnnounceH : PlainH;
            float w = Mathf.Clamp(n.Label.GetPreferredValues(message).x / Kit.U + 2f * Margin, Narrowest, Widest);
            n.Root.sizeDelta = new Vector2(w, n.Height) * Kit.U;
            n.Root.gameObject.SetActive(true);
            _live.Add(n);
            Arrange();
        }

        void Arrange()
        {
            float y = 0f;
            foreach (var n in _live)
            {
                n.Root.anchoredPosition = new Vector2(0f, -y * Kit.U);
                y += n.Height + Gap;
            }
        }

        Notice Make()
        {
            var root = Kit.Rect(_stack, "Notice");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
            Kit.Card(root);
            var label = Kit.Text(root, "Label", 0f, 0f, "", PlainSize, Ink.Text, Face.Bold, Side.Centre);
            var lr = label.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one; lr.pivot = new Vector2(0.5f, 0.5f);
            lr.offsetMin = new Vector2(Margin - 4f, 0f) * Kit.U; lr.offsetMax = new Vector2(4f - Margin, 0f) * Kit.U;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var n = new Notice
            {
                Root = root, Label = label, Ink = label.GetComponent<SkinText>(),
                Left = Mark(root, 0f), Right = Mark(root, 1f),
                Fade = root.gameObject.AddComponent<CanvasGroup>(),
            };
            // A notice never eats a click.
            n.Fade.blocksRaycasts = n.Fade.interactable = false;
            return n;
        }

        static SkinTint Mark(RectTransform root, float side)
        {
            var img = Kit.Shape(root, "Mark", "lozenge", Ink.Text, 0f, 0f, 8f, 8f);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(side, 0.5f);
            img.rectTransform.anchoredPosition = new Vector2(side < 0.5f ? 14f : -14f, 0f) * Kit.U;
            return img.GetComponent<SkinTint>();
        }

        void Release(Notice n)
        {
            n.Root.gameObject.SetActive(false);
            _pool.Push(n);
        }

        #endregion
    }
}
