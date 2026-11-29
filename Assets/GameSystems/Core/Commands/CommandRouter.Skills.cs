// CommandRouter.Skills.cs
// Partial class extension: a unit's automatic skills switched on or off
// (TheWaningBorder.Abilities.UnitSkills, 2026-11-29).
//
// The switch decides whether a unit charges, parries, plants its stakes or
// casts its volley by itself, so it is simulation state: one SetSkillAutoCast
// lockstep command per unit, carrying the UnitSkillId in the low byte of
// TargetEntityId and the new state in bit 8.

using Unity.Entities;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core.Multiplayer;

namespace TheWaningBorder.Core.Commands
{
    public static partial class CommandRouter
    {
        /// <summary>Switch one automatic skill of a unit on or off.</summary>
        public static void IssueSkillAutoCast(EntityManager em, Entity unit, UnitSkillId skill, bool on,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldDropCommand(source)) return;
            if (unit == Entity.Null || !em.Exists(unit)) return;
            if (IsBlockedByNotControllable(em, unit, source)) return;
            if (!em.HasComponent<UnitTag>(unit) || em.HasComponent<BuildingTag>(unit)) return;

            if (ShouldQueueForLockstep(source))
            {
                int networkId = GetNetworkId(em, unit);
                if (networkId > 0)
                {
                    LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                    {
                        Type = LockstepCommandType.SetSkillAutoCast,
                        EntityNetworkId = networkId,
                        TargetEntityId = (int)(byte)skill | (on ? 0x100 : 0),
                    });
                    return;
                }
                if (!MayExecuteLocally(em, unit, "SetSkillAutoCast")) return;
            }

            SkillAutoCastDirect(em, unit, skill, on);
        }

        /// <summary>The executor every peer runs.</summary>
        public static void SkillAutoCastDirect(EntityManager em, Entity unit, UnitSkillId skill, bool on)
        {
            if (unit == Entity.Null || !em.Exists(unit)) return;
            if (!em.HasComponent<UnitTag>(unit) || em.HasComponent<BuildingTag>(unit)) return;
            UnitSkills.Set(em, unit, skill, on);
        }
    }
}
