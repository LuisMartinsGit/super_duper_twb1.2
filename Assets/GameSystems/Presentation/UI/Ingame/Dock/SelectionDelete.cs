// SelectionDelete.cs
// Taking down what is selected (docs/Design/Planned_Buildings.md): a plan or a
// site is cancelled and refunded, a building demolished, a unit killed. One
// place for the Delete key and for the two buttons that do the same.

using System.Collections.Generic;
using Unity.Entities;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;

namespace TheWaningBorder.UI.Ingame
{
    internal static class SelectionDelete
    {
        private static bool Look(EntityManager em, out bool plans, out bool sites, out bool buildings, out bool units)
        {
            plans = sites = buildings = units = false;
            var selection = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            if (selection == null || GameSettings.IsSpectating) return false;
            var me = GameSettings.LocalPlayerFaction;
            for (int i = 0; i < selection.Count; i++)
            {
                var e = selection[i];
                if (!CommandRouter.CanDelete(em, e)) continue;
                if (em.GetComponentData<FactionTag>(e).Value != me) continue;
                if (em.HasComponent<PlannedBuilding>(e)) plans = true;
                else if (em.HasComponent<UnderConstruction>(e)) sites = true;
                else if (em.HasComponent<BuildingTag>(e)) buildings = true;
                else units = true;
            }
            return plans || sites || buildings || units;
        }

        public static bool Possible(EntityManager em) => Look(em, out _, out _, out _, out _);

        public static string Tip()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated) return null;
            Look(world.EntityManager, out bool plans, out bool sites, out bool buildings, out bool units);
            var sb = new System.Text.StringBuilder("<b>").Append(Loc.T("Delete")).Append("</b>  [Del]");
            if (plans || sites) sb.Append('\n').Append(Loc.T("Cancel construction — everything paid is refunded"));
            if (buildings) sb.Append('\n').Append(Loc.T("Demolish the building — no refund"));
            if (units) sb.Append('\n').Append(Loc.T("Kill the unit"));
            return sb.ToString();
        }

        /// <summary>Everything selected that is ours to take down. One order an entity.</summary>
        public static void Run()
        {
            var world = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (world == null || !world.IsCreated || GameSettings.IsSpectating) return;
            var em = world.EntityManager;
            var selection = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            if (selection == null) return;
            var me = GameSettings.LocalPlayerFaction;
            var targets = new List<Entity>(selection.Count);
            for (int i = 0; i < selection.Count; i++) targets.Add(selection[i]);
            foreach (var e in targets)
            {
                if (!CommandRouter.CanDelete(em, e)) continue;
                if (em.GetComponentData<FactionTag>(e).Value != me) continue;
                CommandRouter.IssueDelete(em, e);
            }
        }
    }
}
