// GameClockHUD.cs
// Small match-time readout, top-centre of the screen (user request
// 2026-08-04: track AI pacing/wave timing accurately while spectating).
// Shows SIMULATION time (the ECS world's ElapsedTime — the clock every AI
// gate, wave interval and escalation curve runs on), not wall time, so what
// you read is exactly what the systems see. It has a HUD canvas of its own,
// under the panels; mounted by GameBootstrap.

using TMPro;
using UnityEngine;
using UnityEngine.UI;
using EntityWorld = Unity.Entities.World;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Common;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.UI.Ingame
{
    public class GameClockHUD : MonoBehaviour
    {
        private const float UpdateInterval = 0.25f;
        private const int CanvasSortingOrder = 60; // above bars (50), below web HUD (100)

        /// <summary>Screen points the clock takes at top-centre, top edge down.</summary>
        private const float Reserved = 72f;

        /// <summary>
        /// SCREEN PIXELS the clock reserves at top-centre, top edge down.
        /// Anything else that pins top-centre must clear this; the clock lies on
        /// a HUD canvas, so it grows with the screen like the other panels.
        /// </summary>
        public static float ReservedScreenHeight
            => Reserved * Kit.U * HudCanvas.ScaleFactor(HudCanvas.StagingReference);

        /// <summary>Where a countdown starts, either side of the middle of the clock.</summary>
        private const float CountdownInset = 112f;
        private const float CountdownWidth = 420f;

        private TMP_Text _label;
        /// <summary>TIMED VICTORIES (2026-10-19): up to two countdowns -- the
        /// Sanctum dominion and the Shardroot ascension -- one either side of
        /// the clock, on the clock's own row, so they never push into the
        /// culture pill / special-building cluster pinned below it.</summary>
        private TMP_Text _right, _left;
        private UnityEngine.UI.Image _shadeRight, _shadeLeft;
        private float _nextUpdate;
        private readonly System.Collections.Generic.List<string> _countdowns =
            new System.Collections.Generic.List<string>(2);

        private void Start()
        {
            var canvasGo = new GameObject("[Game Clock Canvas]", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasSortingOrder;
            HudCanvas.Configure(canvasGo.GetComponent<CanvasScaler>(), HudCanvas.StagingReference);

            const float x = Kit.ScreenW * 0.5f;
            var stage = Kit.Stage(canvasGo.transform, "Clock", 0.5f, 1f);
            // The clock stands on the world: a soft shade behind it and an edge round
            // the letters keep it readable on snow and on a pale roof alike.
            _shadeRight = Shade(stage);
            _shadeLeft = Shade(stage);
            Kit.PlaceMiddle(Shade(stage).rectTransform, x, 1066f, 440f, 170f);
            Kit.At(stage, "Rule", "clock", 860f, 1010f);
            _label = Kit.Text(stage, "ClockText", x, 1052f, "", 26f, Ink.Text, Face.Bold, Side.Centre).Halo(0.18f);
            _right = Kit.Text(stage, "CountdownRight", x + CountdownInset, 1052f, "", 20f, Ink.Text, Face.Bold, Side.Left, CountdownWidth).Halo(0.18f);
            _left = Kit.Text(stage, "CountdownLeft", x - CountdownInset, 1052f, "", 20f, Ink.Text, Face.Bold, Side.Right, CountdownWidth).Halo(0.18f);
            SeatShades();
        }

        private static UnityEngine.UI.Image Shade(Transform stage)
        {
            var shade = Kit.Piece(stage, "Shade", "dusk");
            shade.color = Kit.Seen(new Color(0.02f, 0.03f, 0.04f, 0.72f));
            return shade;
        }

        /// <summary>Each countdown has a shade as wide as what it says.</summary>
        private void SeatShades()
        {
            const float x = Kit.ScreenW * 0.5f;
            Seat(_shadeRight, _right, x + CountdownInset, 1f);
            Seat(_shadeLeft, _left, x - CountdownInset, -1f);
        }

        private static void Seat(UnityEngine.UI.Image shade, TMP_Text text, float from, float way)
        {
            bool on = text.text.Length > 0;
            Kit.SetActive(shade, on);
            if (!on) return;
            float w = Mathf.Min(CountdownWidth, text.GetPreferredValues().x / Kit.U);
            Kit.PlaceMiddle(shade.rectTransform, from + way * w * 0.5f, 1053f, w + 190f, 96f);
        }

        private void Update()
        {
            if (_label == null || Time.unscaledTime < _nextUpdate) return;
            _nextUpdate = Time.unscaledTime + UpdateInterval;

            var world = EntityWorld.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated)
            {
                _label.text = string.Empty; _right.text = string.Empty; _left.text = string.Empty;
                SeatShades();
                return;
            }

            // SimClock, NOT world.Time.ElapsedTime. The ECS world is created
            // at process start and keeps running through the whole main menu,
            // so its elapsed time is "how long the game has been open" — a
            // player who browsed the menus for six minutes started their match
            // at 06:00 on the clock.
            //
            // SimClock is reset when the match spawns and only advances inside
            // SimulationSystemGroup, which is held until the loading screen is
            // gone (timeScale in single-player, the world-ready gate under
            // lockstep). So it counts exactly the time the player has been
            // playing, and reads identically on every peer.
            double t = TheWaningBorder.Core.SimClock.Elapsed;
            int hours = (int)(t / 3600.0);
            int minutes = (int)(t / 60.0) % 60;
            int seconds = (int)t % 60;
            string clock = hours > 0
                ? $"{hours}:{minutes:00}:{seconds:00}"
                : $"{minutes:00}:{seconds:00}";
            // TIMED VICTORIES (2026-10-19): while one side holds every
            // Sanctum (Territory_Claims.md § 11.4) or a Temple enshrines the
            // Shardroot (Curse_And_Shardroot.md § 3.1c), every player and
            // spectator sees whose countdown it is and the time left. Both
            // are read from the sim's own ECS state (sim time), so replays,
            // spectators and loaded saves show exactly what the sim holds.
            _countdowns.Clear();
            var em = world.EntityManager;
            if (TheWaningBorder.Economy.SanctumSystem.TryCountdown(em, out var holder, out float left))
                _countdowns.Add(CountdownLine(holder, left, sanctum: true));
            if (TheWaningBorder.Border.ShardrootSystem.TryAscensionCountdown(em, out var temple, out float aLeft))
                _countdowns.Add(CountdownLine(temple, aLeft, sanctum: false));
            _right.text = _countdowns.Count > 0 ? _countdowns[0] : string.Empty;
            _left.text = _countdowns.Count > 1 ? _countdowns[1] : string.Empty;
            _label.text = clock;
            SeatShades();
        }

        /// <summary>
        /// One countdown: "Your dominion: 07:32" in the allied tint for the
        /// local player's side, "Blue — Sanctum dominion 07:32" with the
        /// winner's name in its colour and the rest in the hostile tint for an
        /// opponent, the coloured name and plain text for a spectator.
        /// </summary>
        private static string CountdownLine(Faction winner, float secondsLeft, bool sanctum)
        {
            string time = CountdownWarnings.Clock(secondsLeft);
            var side = CountdownWarnings.SideOf(winner);
            if (side == CountdownSide.Own)
            {
                string own = sanctum ? Loc.T("Your dominion: {0}") : Loc.T("Your ascension: {0}");
                return Tint(string.Format(own, time), WorldOverlayPalette.AlliedTint);
            }
            string name = Tint(Loc.T(FactionColors.GetColorName(winner)), FactionColors.Get(winner));
            string kind = sanctum ? Loc.T("Sanctum dominion {0}") : Loc.T("Shardroot ascension {0}");
            string rest = " \u2014 " + string.Format(kind, time);
            return side == CountdownSide.Hostile
                ? name + Tint(rest, WorldOverlayPalette.HostileTint)
                : name + rest;
        }

        private static string Tint(string text, Color c) =>
            "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + text + "</color>";
    }
}
