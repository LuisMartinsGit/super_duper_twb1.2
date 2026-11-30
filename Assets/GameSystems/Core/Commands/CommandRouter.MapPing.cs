// CommandRouter.MapPing.cs
// Partial class extension: a player's map ping (developer, 2026-11-29).
//
// A player marks a spot for their team - attack here, defend here, or simply
// "look here". It changes nothing in the simulation, but it has to reach the
// other players at the same moment and be in the replay, so it travels as a
// lockstep command like any order: MapPing, the pinging FACTION in
// EntityNetworkId, the MapPingKind in TargetEntityId, the spot in
// TargetPosition. The executor only posts it to the presentation
// (SimSignals.MapPing); UI/World/MapPings decides who sees it (the sender,
// their allies, spectators).

using Unity.Entities;
using Unity.Mathematics;
using TheWaningBorder.Core.Multiplayer;

namespace TheWaningBorder.Core.Commands
{
    public static partial class CommandRouter
    {
        public static void IssueMapPing(EntityManager em, Faction faction, MapPingKind kind, float3 position,
            CommandSource source = CommandSource.LocalPlayer)
        {
            if (ShouldDropCommand(source)) return;
            if (ShouldQueueForLockstep(source))
            {
                LockstepServiceLocator.Instance.QueueCommand(new LockstepCommand
                {
                    Type = LockstepCommandType.MapPing,
                    EntityNetworkId = (int)faction,   // no entity - the faction pings
                    TargetEntityId = (int)kind,
                    TargetPosition = position,
                });
                return;
            }
            MapPingDirect(faction, kind, position);
        }

        /// <summary>The executor every peer runs. Presentation only.</summary>
        public static void MapPingDirect(Faction faction, MapPingKind kind, float3 position)
        {
            if ((int)kind < 0 || (int)kind > (int)MapPingKind.Defend) return;
            SimSignals.MapPing(faction, kind, position);
        }
    }
}
