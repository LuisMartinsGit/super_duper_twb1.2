using UnityEngine;
using TheWaningBorder.Core.Settings;

namespace TheWaningBorder.Input
{
    /// <summary>
    /// The key bindings. The asset is HotkeyInput.asset, beside HotkeyInput.cs.
    ///
    /// No field initialisers: the values live in the asset and nowhere else.
    ///
    /// The MODIFIERS (Shift to queue / add, Ctrl to assign) are deliberately
    /// not here. They are engine-side RTS convention rather than something a
    /// designer tunes, and they are read in three places — the queue-freeze in
    /// RTSInputManager, the waypoint path in WorldClickInput, and the control
    /// groups below — so a single owner for them would be a fourth thing to
    /// thread through everything for no gain.
    /// </summary>
    [CreateAssetMenu(menuName = "Waning Border/Component Config/Hotkey Input",
                     fileName = "HotkeyInput")]
    public sealed class HotkeyInputConfig : ScriptableObject, IComponentConfig
    {
        /// <summary>Arms attack-move: the next right-click moves and engages.</summary>
        public KeyCode attackMove;

        /// <summary>Arms patrol: the next right-click sets the patrol leg.</summary>
        public KeyCode patrol;

        /// <summary>Cycles the formation shape and re-slots the selection.</summary>
        public KeyCode cycleFormation;

        /// <summary>Stops the selection where it stands.</summary>
        public KeyCode stop;

        /// <summary>Hold Position stance — stay put, fight only what is in
        /// reach (docs/Design/Stances.md).</summary>
        public KeyCode holdPosition;

        /// <summary>Aggressive stance — engage anything in sight, long chase.</summary>
        public KeyCode aggressiveStance;

        /// <summary>Defensive stance (the default) — engage what is in reach
        /// or attacking, short chase.</summary>
        public KeyCode defensiveStance;

        /// <summary>Selects and centres on the next idle worker.</summary>
        public KeyCode cycleIdleWorkers;

        /// <summary>Toggles planning mode; pressed again it executes the plan.</summary>
        public KeyCode planningMode;

        /// <summary>Executes a planned batch without leaving planning mode.</summary>
        public KeyCode planningExecute;

        /// <summary>Opens the religion quick menu.</summary>
        public KeyCode religionMenu;

        /// <summary>Opens the full-screen religion tree.</summary>
        public KeyCode religionTree;

        /// <summary>Pans the camera.</summary>
        public KeyCode panUp;
        public KeyCode panDown;
        public KeyCode panLeft;
        public KeyCode panRight;

        /// <summary>Follow camera on / off: the camera stays on the selected
        /// unit (CameraController.Following).</summary>
        public KeyCode followCamera;

        /// <summary>Selects the player's Litharch nearest the middle of the view.</summary>
        public KeyCode selectNearestLitharch;

        /// <summary>Selects every military unit the player owns, map-wide.</summary>
        public KeyCode selectAllMilitary;

        /// <summary>Observer mode: shows / hides the budget of the AI whose
        /// unit or building is selected (AIBudgetWindow).</summary>
        public KeyCode aiBudgetWindow;

        /// <summary>First control-group key; the rest follow it in KeyCode order.</summary>
        public KeyCode controlGroupFirst;

        /// <summary>How many control groups those keys cover (ten: 1-9, then 0).</summary>
        public int controlGroupCount;
    }
}
