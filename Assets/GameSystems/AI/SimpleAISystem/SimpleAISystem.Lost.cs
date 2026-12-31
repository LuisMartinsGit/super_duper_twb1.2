// SimpleAISystem.Lost.cs
// Soldiers who are somebody else's now: bought by an enemy's Guildmaster (Seize,
// docs/Design/Sects.md § Sect of Prosperity) or taken by the curse. An army strikes its
// dead off its lists where it looks through them; whoever has changed sides is alive, and
// his old master would go on leading him. He leaves every duty here, before a think
// begins and again before the armies' part of it.
//
// Host only, like all of the AI: nothing here is simulation state.

using System.Collections.Generic;
using Unity.Entities;

namespace TheWaningBorder.AI
{
    public partial class SimpleAISystem
    {
        private void ForgetLost(EntityManager em, Faction faction)
        {
            int gone = 0;
            foreach (var m in MissionsFor(faction)) gone += StrikeLost(em, faction, m.Members) + StrikeLost(em, faction, m.Flankers);
            foreach (var s in ClaimSquadsOf((int)faction)) gone += StrikeLost(em, faction, s.Members);
            foreach (var a in SanctumArmiesOf(faction)) gone += StrikeLost(em, faction, a.Members);
            foreach (var r in EconResponsesOf((int)faction)) gone += StrikeLost(em, faction, r.Members);
            if (_monumentSquads.TryGetValue((int)faction, out var squad)) gone += StrikeLost(em, faction, squad.Members);
            gone += StrikeLost(em, faction, ShardrootFor(faction).Roster);
            if (gone > 0) AILogger.Log(faction, "MILITARY", $"{gone} soldier(s) have changed sides and leave the army's lists");
        }

        private int StrikeLost(EntityManager em, Faction faction, List<Entity> list)
        {
            int gone = 0;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var e = list[i];
                if (!em.Exists(e) || !em.HasComponent<FactionTag>(e) || em.GetComponentData<FactionTag>(e).Value == faction) continue;
                list.RemoveAt(i);
                gone++;
                // Whoever leads him now may find work for him.
                _claimSquadMembers.Remove(e);
                _sanctumGuards.Remove(e);
                _econResponders.Remove(e);
            }
            return gone;
        }
    }
}
