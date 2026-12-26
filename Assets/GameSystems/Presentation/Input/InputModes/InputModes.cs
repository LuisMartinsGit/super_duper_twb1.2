// InputModes.cs
// The armed aiming modes (attack-move / patrol) — the state the hotkey layer
// writes, the click layer consumes, and the pointer shows.
// Part of: Input/ — split out of RTSInputManager.

using TheWaningBorder.Core.Localization;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.Skin;

namespace TheWaningBorder.Input
{
    /// <summary>
    /// Attack-move and patrol are ARMED by a key and SPENT by the next
    /// right-click, so the two halves of the input layer have to share them.
    /// They live here rather than on either side: putting them on the hotkey
    /// class would make the click layer reach into the keyboard, and vice
    /// versa.
    ///
    /// Mutually exclusive by construction — arming one disarms the other,
    /// which is why these are methods and not two public bools.
    ///
    /// What is armed is written beside the pointer (CursorHint) for as long as it
    /// waits for its click.
    /// </summary>
    public sealed class InputModes
    {
        /// <summary>A + right-click: move, engaging anything on the way.</summary>
        public bool AttackMove { get; private set; }

        /// <summary>P + right-click: patrol between here and there.</summary>
        public bool Patrol { get; private set; }

        /// <summary>True while either mode is waiting for its click.</summary>
        public bool AnyArmed => AttackMove || Patrol;

        public void ArmAttackMove() { AttackMove = true; Patrol = false; }

        public void ArmPatrol() { Patrol = true; AttackMove = false; }

        /// <summary>
        /// Drop both modes. Returns true when something was actually armed —
        /// the Esc cascade uses that to decide whether Esc was consumed here
        /// or should fall through to clearing the selection.
        /// </summary>
        public bool Disarm()
        {
            if (!AnyArmed) return false;
            AttackMove = false;
            Patrol = false;
            return true;
        }

        /// <summary>Says which order is armed; called every frame.</summary>
        public void Say()
        {
            if (!AnyArmed) return;
            CursorHint.Say(Loc.T(AttackMove ? "Attack-move" : "Patrol"), Ink.Accent, AttackMove ? "battle" : "flag");
        }
    }
}
