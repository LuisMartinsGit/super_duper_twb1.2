using System.Collections.Generic;
using UnityEngine;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Input;
using TheWaningBorder.UI.Ingame;
using TheWaningBorder.UI.Skin;
using TMPro;

/// <summary>
/// Planning mode (Z key). Orders are laid down on the ground, one after the
/// other, and carried out together on a second Z press or Enter; Esc drops them.
/// Every spot of the plan wears a coin with its order's picture and its place in
/// the row; how to go on is written beside the pointer (CursorHint).
/// </summary>
[DefaultExecutionOrder(950)]
public class PlanningModeOverlay : MonoBehaviour
{
    public struct PlanEntry
    {
        public Entity Unit;
        public QueuedCommandType Type;
        public float3 Position;
    }

    private static PlanningModeOverlay _instance;
    private static bool _isActive;
    private static List<PlanEntry> _plans = new List<PlanEntry>();

    public static bool IsActive => _isActive;

    private void Awake()
    {
        _instance = this;
        _isActive = false;
        Forget();
    }

    public static void Toggle()
    {
        _isActive = !_isActive;
        TheWaningBorder.Audio.GameSounds.Play(_isActive ? TheWaningBorder.Audio.Sfx.UiOpen : TheWaningBorder.Audio.Sfx.UiCancel);
        if (!_isActive)
            Forget();
    }

    public static void Cancel()
    {
        _isActive = false;
        Forget();
    }

    public static void AddPlan(Entity unit, QueuedCommandType type, float3 position)
    {
        _plans.Add(new PlanEntry { Unit = unit, Type = type, Position = position });
        int n = _spots.Count;
        if (n == 0 || _spots[n - 1].Type != type || math.distancesq(_spots[n - 1].Position, position) > 0.01f)
            _spots.Add(new Spot { Type = type, Position = position });
    }

    /// <summary>
    /// Execute all planned commands. First command per unit is issued directly,
    /// subsequent commands are queued via the command queue buffer.
    /// </summary>
    public static void ExecuteAll(EntityManager em)
    {
        // Group plans by unit
        var perUnit = new Dictionary<Entity, List<PlanEntry>>();
        foreach (var plan in _plans)
        {
            if (!em.Exists(plan.Unit)) continue;
            if (!perUnit.ContainsKey(plan.Unit))
                perUnit[plan.Unit] = new List<PlanEntry>();
            perUnit[plan.Unit].Add(plan);
        }

        foreach (var kvp in perUnit)
        {
            var unit = kvp.Key;
            var cmds = kvp.Value;
            if (cmds.Count == 0) continue;

            // Issue first command directly
            IssueCommand(em, unit, cmds[0]);

            // Queue the rest THROUGH THE ROUTER: a raw buffer append exists
            // only on this machine, so a committed plan's orders 2..N never
            // reached the other peer — its copy of the unit stopped after the
            // first order (2026-08-16 sweep, B7). IssueQueuedWaypoint
            // replicates each entry and activates the queue on every peer.
            for (int i = 1; i < cmds.Count; i++)
            {
                TheWaningBorder.Core.Commands.CommandRouter.IssueQueuedWaypoint(
                    em, unit, cmds[i].Type, cmds[i].Position, Entity.Null,
                    TheWaningBorder.Core.Commands.CommandSource.LocalPlayer);
            }
        }

        _isActive = false;
        Forget();
    }

    private static void IssueCommand(EntityManager em, Entity unit, PlanEntry plan)
    {
        switch (plan.Type)
        {
            case QueuedCommandType.Move:
                CommandRouter.IssueMove(em, unit, plan.Position, CommandSource.LocalPlayer);
                break;
            case QueuedCommandType.AttackMove:
                CommandRouter.IssueAttackMove(em, unit, plan.Position, CommandSource.LocalPlayer);
                break;
            case QueuedCommandType.Patrol:
                CommandRouter.IssuePatrol(em, unit, plan.Position, CommandSource.LocalPlayer);
                break;
        }
    }

    // ── What is seen of it ─────────────────────────────────────────────

    /// <summary>One spot of the plan: a click gives the same order to every unit
    /// selected, and that is one spot, not thirty.</summary>
    private struct Spot
    {
        public QueuedCommandType Type;
        public float3 Position;
    }

    private sealed class Mark
    {
        public RectTransform Root;
        public SkinImage Face, Picture;
        public TMP_Text Number;
        public QueuedCommandType Type;
    }

    private const float CoinSize = 36f;
    private static readonly List<Spot> _spots = new List<Spot>();
    private readonly List<Mark> _marks = new List<Mark>();

    private static void Forget()
    {
        _plans.Clear();
        _spots.Clear();
    }

    private void LateUpdate()
    {
        var cam = _isActive ? Camera.main : null;
        int shown = 0;
        for (int i = 0; cam != null && i < _spots.Count; i++)
        {
            var spot = _spots[i];
            Vector3 screen = cam.WorldToScreenPoint(
                new Vector3(spot.Position.x, spot.Position.y + 0.5f, spot.Position.z));
            // Behind the camera, WorldToScreenPoint mirrors x/y and would paint
            // a mark where the order is not.
            if (screen.z <= 0f) continue;
            var mark = MarkAt(shown++);
            mark.Root.position = new Vector3(screen.x, screen.y, 0f);
            mark.Number.text = (i + 1).ToString();
            if (mark.Type == spot.Type) continue;
            mark.Type = spot.Type;
            mark.Face.Show(FaceOf(spot.Type));
            mark.Picture.Show(PictureOf(spot.Type), true);
        }
        for (int i = shown; i < _marks.Count; i++) Kit.SetActive(_marks[i].Root, false);
        if (!_isActive) return;

        CursorHint.Say(string.Format(Loc.T("Planning: {0} orders"), _spots.Count), Ink.Accent, "flag");
        CursorHint.Say(string.Format(Loc.T("{0} carries them out, Esc drops them"),
            KeyBindings.NameOf(KeyBindings.Get(KeyAction.PlanningMode))), Ink.Dim);
    }

    private static string FaceOf(QueuedCommandType type) => type switch
    {
        QueuedCommandType.AttackMove => "round_red_1",
        QueuedCommandType.Patrol => "round_blue_1",
        _ => "round_green_1",
    };

    private static string PictureOf(QueuedCommandType type) => type switch
    {
        QueuedCommandType.AttackMove => "battle",
        QueuedCommandType.Patrol => "flag",
        _ => "move_spd",
    };

    private Mark MarkAt(int i)
    {
        while (_marks.Count <= i)
        {
            var root = Kit.Rect(transform, "Spot");
            root.sizeDelta = Vector2.zero;
            var face = Kit.Piece(root, "Face", FaceOf(QueuedCommandType.Move));
            Kit.PlaceMiddle(face.rectTransform, 0f, 0f, CoinSize, CoinSize);
            var picture = Kit.Icon(root, "Picture", PictureOf(QueuedCommandType.Move), 0f, 0f, CoinSize * 0.44f);
            _marks.Add(new Mark
            {
                Root = root,
                Face = face.GetComponent<SkinImage>(),
                Picture = picture.GetComponent<SkinImage>(),
                Number = Kit.Text(root, "Number", 0f, -CoinSize * 0.5f - 7f, "", 15f, Ink.Text, Face.Bold, Side.Centre).Halo(),
                Type = QueuedCommandType.Move,
            });
        }
        Kit.SetActive(_marks[i].Root, true);
        return _marks[i];
    }
}
