// UnitRosterFocus.cs
// Which kind of soldier the bottom panel speaks of when several are selected.
//
// The skills tray shows a coin a kind (ActionsPanelPrefabBinder.Skills). A click
// on one puts that kind on the card - its name, health and numbers - and lights
// its column; a second click lets go. While nothing has been clicked it is
// automatic: a hero (UniqueUnitTag, e.g. King Lexor) first, otherwise the kind
// with the most men.

using System.Collections.Generic;
using Unity.Entities;
using UnityEngine;
using TheWaningBorder.UI.Data;

namespace TheWaningBorder.UI.Ingame
{
    /// <summary>
    /// Which unit of the current selection the stats UI describes.
    /// FocusedName is the type whose coin the player clicked (null = automatic:
    /// hero first, then the most-numerous type). Reset whenever the
    /// selection itself changes.
    /// </summary>
    public static class UnitRosterFocus
    {
        /// <summary>Display name of the roster entry the player clicked;
        /// null = automatic (hero, else majority type).</summary>
        public static string FocusedName;

        public struct Group
        {
            public string Name;
            public Entity First;   // representative (first selected of the type)
            public Entity Hero;    // first UniqueUnitTag member, or Null
            public int Count;
        }

        /// <summary>
        /// Distinct unit types of the current selection in first-appearance
        /// order (units only: UnitTag + Health). Returns the shared scratch
        /// list — consume it before the next call, do not store it.
        /// </summary>
        public static List<Group> BuildGroups(EntityManager em)
        {
            _groups.Clear();
            var selection = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            if (selection == null) return _groups;

            for (int i = 0; i < selection.Count; i++)
            {
                var e = selection[i];
                if (!em.Exists(e) || !em.HasComponent<UnitTag>(e) || !em.HasComponent<Health>(e))
                    continue;

                string name = EntityInfoExtractor.GetSelectionDisplayName(e, em);
                bool isHero = em.HasComponent<TheWaningBorder.Abilities.UniqueUnitTag>(e);

                int idx = -1;
                for (int g = 0; g < _groups.Count; g++)
                    if (_groups[g].Name == name) { idx = g; break; }

                if (idx < 0)
                {
                    _groups.Add(new Group
                    {
                        Name = name,
                        First = e,
                        Hero = isHero ? e : Entity.Null,
                        Count = 1
                    });
                }
                else
                {
                    var grp = _groups[idx];
                    grp.Count++;
                    if (grp.Hero == Entity.Null && isHero) grp.Hero = e;
                    _groups[idx] = grp;
                }
            }
            return _groups;
        }

        /// <summary>Name of the group the stats UI should describe: the
        /// clicked roster entry if still selected, else a hero's type, else
        /// the most-numerous type.</summary>
        public static string ResolveFocusName(List<Group> groups)
        {
            if (groups.Count == 0) return null;

            if (FocusedName != null)
            {
                for (int i = 0; i < groups.Count; i++)
                    if (groups[i].Name == FocusedName) return FocusedName;
                FocusedName = null; // focused type left the selection
            }

            // Hero overrides the majority rule (e.g. King Lexor).
            for (int i = 0; i < groups.Count; i++)
                if (groups[i].Hero != Entity.Null) return groups[i].Name;

            int best = 0;
            for (int i = 1; i < groups.Count; i++)
                if (groups[i].Count > groups[best].Count) best = i;
            return groups[best].Name;
        }

        /// <summary>The unit whose stats the UI shows for the current
        /// selection (Entity.Null when no unit is selected).</summary>
        public static Entity ResolveStatsUnit(EntityManager em)
        {
            var groups = BuildGroups(em);
            string name = ResolveFocusName(groups);
            if (name == null) return Entity.Null;
            for (int i = 0; i < groups.Count; i++)
            {
                if (groups[i].Name != name) continue;
                return groups[i].Hero != Entity.Null ? groups[i].Hero : groups[i].First;
            }
            return Entity.Null;
        }

        private static readonly List<Group> _groups = new List<Group>();
    }

    /// <summary>
    /// Cheap per-frame "did the selection change?" poll shared by every
    /// selection-driven panel. Each panel refreshes on its own slow cadence
    /// for live data (HP, cooldowns), but ALL of them must react on the very
    /// frame the selection changes — otherwise the panels pop in staggered
    /// by up to their individual refresh intervals.
    /// </summary>
    internal struct SelectionChangeDetector
    {
        private int _signature;

        /// <summary>True exactly once per selection change. Call every frame.</summary>
        public bool Poll()
        {
            int sig = 17;
            var selection = TheWaningBorder.Input.SelectionSystem.CurrentSelection;
            if (selection != null)
            {
                for (int i = 0; i < selection.Count; i++)
                {
                    sig = sig * 31 + selection[i].Index;
                    sig = sig * 31 + selection[i].Version;
                }
            }
            if (sig == _signature) return false;
            _signature = sig;
            return true;
        }
    }
}
