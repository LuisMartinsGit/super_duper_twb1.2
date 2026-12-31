// SimSignalPump.cs
// Drains SimSignals into the HUD, once per frame.
//
// The presentation half of the seam described in Core/SimSignals.cs. The
// simulation enqueues notices and pings without knowing this exists; this is
// the only place that turns them into something on screen.
//
// It lives HERE, in UI, on purpose: the arrow points one way. Core owns the
// queue and the vocabulary (SimPingKind); UI owns the colours, the toast and
// the minimap. Moving any of that back down would rebuild the dependency the
// seam exists to remove.

using TheWaningBorder.Core;
using TheWaningBorder.Core.Replay;
using TheWaningBorder.Audio;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.World;
using TheWaningBorder.UI.Data;
using UnityEngine;

namespace TheWaningBorder.UI.Common
{
    /// <summary>
    /// Pumps queued simulation signals into the HUD. Self-installing, so no
    /// scene wiring can forget it and quietly swallow every notice.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class SimSignalPump : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<SimSignalPump>() != null) return;
            var go = new GameObject("[SimSignalPump]");
            go.AddComponent<SimSignalPump>();
            DontDestroyOnLoad(go);
        }

        /// <summary>
        /// Trauma a single BIG event contributes. Deliberately modest — it is
        /// additive, so a cluster of events builds into something bigger on its
        /// own, and a value that reads well alone is far too much in a volley.
        /// </summary>
        private const float BigPingTrauma = 0.35f;

        private void Update()
        {
            // Bounded per frame. A flood should show up as a slightly delayed
            // toast, never as a frame spent draining a queue.
            const int MaxPerFrame = 16;

            for (int i = 0; i < MaxPerFrame && SimSignals.TryDrainNotice(out var n); i++)
            {
                if (n.IsError)      PlayerNotificationSystem.NotifyError(n.Text);
                else if (n.IsMajor) PlayerNotificationSystem.Announce(n.Text);
                else                PlayerNotificationSystem.Notify(n.Text);
            }

            for (int i = 0; i < MaxPerFrame && SimSignals.TryDrainPing(out var p); i++)
            {
                MinimapPings.Post(p.Position, ColourOf(p.Kind), p.Seconds, p.Big);

                // BIG pings shake the camera. Driven off the flag the sim
                // already sets rather than a new event channel: "big" is
                // exactly the sim saying this one matters, and routing shake
                // through SimSignals keeps the one-way boundary intact — the
                // simulation never learns a camera exists.
                //
                // Faded by distance (ShakeAt), so a well falling on the far
                // side of the map does not jolt a player watching their own
                // base. Ordinary pings are silent; a shake on every minimap
                // blip would be unbearable.
                if (p.Big)
                    TheWaningBorder.CameraRig.CameraController.ShakeAt(p.Position, BigPingTrauma);
            }

            while (SimSignals.TryDrainShake(out var shake))
                TheWaningBorder.CameraRig.CameraController.ShakeAt(shake.Position, shake.How, shake.Within);

            // A replay seek re-runs the match in an instant: drop its sounds. The horn
            // is the player's own, so a spectator never hears it.
            bool silent = ReplaySession.FastForwarding;
            while (SimSignals.TryDrainAlert(out var alert))
                if (!silent) AlertSounds.MapEvent(alert);
            while (SimSignals.TryDrainUnderAttack(out var hit))
                if (!silent && !GameSettings.IsSpectating) AlertSounds.UnderAttack(hit.Position, hit.Building);

            // The Great Rewind: where the viewer's dead rise.
            if (SimSignals.TryDrainRising(out var rising) && !silent && rising.Faction == GameSettings.ViewFactionOrLocal)
                FallenMap.Rise(rising.Fell);

            if (SimSignals.TryDrainMatchEnd(out var end))
                ShowMatchEnd(end);
        }

        /// <summary>
        /// The end-of-match screen, or the toast-and-timer when no HUD is up.
        /// Choosing between them is a presentation decision, which is why it
        /// lives here rather than in VictoryConditionSystem -- that system used
        /// to branch on whether the panel had appeared.
        /// </summary>
        private void ShowMatchEnd(SimMatchEnd end)
        {
            // Only a decided match gets the fanfare: a dropped connection or a replay
            // that simply stops reaches this same screen.
            if (MatchLifecycle.MatchDecided)
                AlertSounds.MatchEnd(end.LocalWon || GameSettings.IsSpectating);

            if (VictoryPanel.TryShow(end.Title, end.Subtitle, end.LocalWon)) return;

            PlayerNotificationSystem.Notify(end.Title + " — " + end.Subtitle);
            StartCoroutine(ReturnToMenuAfter(ReturnToMenuDelay));
        }

        /// <summary>Seconds between the outcome banner and the return to the
        /// main menu — long enough to read how it ended.</summary>
        private const float ReturnToMenuDelay = 10f;

        private System.Collections.IEnumerator ReturnToMenuAfter(float seconds)
        {
            // Unscaled: the match may have ended with the sim paused.
            float t = 0f;
            while (t < seconds) { t += Time.unscaledDeltaTime; yield return null; }
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                TheWaningBorder.Core.SceneNames.Menu);
        }

        /// <summary>Meaning -> colour. The simulation says what happened; the
        /// HUD decides how it looks.</summary>
        private static Color32 ColourOf(SimPingKind kind)
        {
            switch (kind)
            {
                case SimPingKind.Curse:     return MinimapPings.Curse;
                case SimPingKind.Combat:    return MinimapPings.Damage;
                case SimPingKind.Discovery: return MinimapPings.Power;
                default:                    return MinimapPings.Power;
            }
        }
    }
}
