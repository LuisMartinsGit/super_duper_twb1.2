// SimpleAISystem.LitharchService.cs
// The AI's Litharchs take up a sect's service (docs/Design/Sects.md § The
// Litharch's ward, decision 125): a Litharch that serves none yet, in a faction
// that has adopted a sect with a ward, is given one - through the same lockstep
// command a player's choice sends.
//
// WHICH SECT: Renewal when it is adopted, because the Healing Ward is the one
// ward the tactics layer knows how to place (AITacticsMicroSystem); otherwise
// the first sect on offer. One Litharch a think, so a batch trained together
// does not flood the command queue.

using System.Collections.Generic;
using Unity.Entities;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Economy;
using TheWaningBorder.Sects;

namespace TheWaningBorder.AI
{
    public partial class SimpleAISystem
    {
        private readonly List<string> _serviceChoices = new List<string>(4);

        private void TickLitharchService(EntityManager em, Faction faction, List<Entity> healers)
        {
            for (int i = 0; i < healers.Count; i++)
            {
                var e = healers[i];
                if (!em.Exists(e) || !em.HasComponent<LitharchTag>(e)) continue;
                LitharchServiceRules.Choices(em, e, _serviceChoices);
                if (_serviceChoices.Count == 0) continue;
                string pick = _serviceChoices.Contains(SectConfig.Renewal) ? SectConfig.Renewal : _serviceChoices[0];
                CommandRouter.IssueLitharchServe(em, e, pick, CommandSource.AI);
                AILogger.Log(faction, "SUPPORT", $"a Litharch takes up the service of {pick}");
                return;
            }
        }
    }
}
