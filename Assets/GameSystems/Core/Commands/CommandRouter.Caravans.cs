// CommandRouter.Caravans.cs
// What a Runai player tells the caravans (docs/Design/Age_1_Runai.md § 3.2,
// decision 154): the good one carries, the post it drives to, and at Thessara's
// Crossing one more or one fewer of a good. A lockstep command,
// LockstepCommandType.CaravanOrder: the caravan or the Crossing in
// EntityNetworkId, the post in TargetEntityId (0 = none), the CaravanOp in the low
// byte of SecondaryTargetId and its argument above it. The executor, run on every
// peer, is RunaiFleet.Execute.

using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Runai;
using Unity.Entities;

namespace TheWaningBorder.Core.Commands
{
    public static partial class CommandRouter
    {
        /// <summary>False when the order makes no sense now (or may not be given here).
        /// A caravan takes no move or attack orders, but it takes these.</summary>
        public static bool IssueCaravanOrder(EntityManager em, Entity actor, Entity post, CaravanOp op, int arg = 0,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldDropCommand(source)) return false;
            if (!RunaiFleet.IsValid(em, actor, post, op, arg)) return false;

            if (ShouldQueueForLockstep(source))
            {
                int id = GetNetworkId(em, actor);
                int postId = post == Entity.Null ? 0 : GetNetworkId(em, post);
                if (id <= 0 || (post != Entity.Null && postId <= 0))
                {
                    if (!MayExecuteLocally(em, actor, "CaravanOrder")) return false;
                    RunaiFleet.Execute(em, actor, post, op, arg);
                    return true;
                }
                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.CaravanOrder,
                    EntityNetworkId = id,
                    TargetEntityId = postId,
                    SecondaryTargetId = (int)op | arg << 8,
                });
                return true;
            }
            RunaiFleet.Execute(em, actor, post, op, arg);
            return true;
        }

        /// <summary>Executor, on every peer. <paramref name="opAndArg"/> is the
        /// command's SecondaryTargetId.</summary>
        public static void CaravanOrderDirect(EntityManager em, Entity actor, Entity post, int opAndArg)
            => RunaiFleet.Execute(em, actor, post, (CaravanOp)(opAndArg & 0xFF), opAndArg >> 8);
    }
}
