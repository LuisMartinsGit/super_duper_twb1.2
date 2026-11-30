// CommandRouter.LitharchServe.cs
// Partial class extension: a Litharch takes up a sect's service
// (docs/Design/Sects.md § The Litharch's ward, decision 125, 2026-11-29).
//
// The choice is for the Litharch's life and decides which ward it can plant,
// so it is simulation state: one LitharchServe lockstep command, the Litharch
// in EntityNetworkId and the sect's SectConfig index in TargetEntityId.
// LitharchServiceRules.Serve applies it on every peer and re-checks every rule.

using Unity.Entities;
using TheWaningBorder.Economy;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Sects;

namespace TheWaningBorder.Core.Commands
{
    public static partial class CommandRouter
    {
        public static void IssueLitharchServe(EntityManager em, Entity litharch, string sectId,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldDropCommand(source)) return;
            if (litharch == Entity.Null || !em.Exists(litharch)) return;
            if (IsBlockedByNotControllable(em, litharch, source)) return;
            int sect = SectConfig.IndexOf(sectId);
            if (sect < 0) return;

            if (ShouldQueueForLockstep(source))
            {
                int networkId = GetNetworkId(em, litharch);
                if (networkId > 0)
                {
                    LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                    {
                        Type = LockstepCommandType.LitharchServe,
                        EntityNetworkId = networkId,
                        TargetEntityId = sect,
                    });
                    return;
                }
                if (!MayExecuteLocally(em, litharch, "LitharchServe")) return;
            }
            LitharchServeDirect(em, litharch, sect);
        }

        /// <summary>The executor every peer runs.</summary>
        public static void LitharchServeDirect(EntityManager em, Entity litharch, int sectIndex)
        {
            if (litharch == Entity.Null || !em.Exists(litharch)) return;
            LitharchServiceRules.Serve(em, litharch, SectConfig.IdAt(sectIndex));
        }
    }
}
