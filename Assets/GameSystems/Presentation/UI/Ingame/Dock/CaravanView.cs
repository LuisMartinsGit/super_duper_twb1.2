// CaravanView.cs
// What the interface says and does about the Runai caravans
// (docs/Design/Age_1_Runai.md §3.2-3.4, §8.1), shared by the skill buttons, the
// caravan's own panel, the Crossing's columns and the selection card. The
// numbers are RunaiFleet's; nothing here changes the simulation but an order.

using System.Collections.Generic;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Input;
using TheWaningBorder.Runai;
using TheWaningBorder.UI.Data;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace TheWaningBorder.UI.Ingame
{
    internal static class CaravanView
    {
        // ── cargo ──────────────────────────────────────────────────────

        /// <summary>The resource's name as the stores and the pictures know it.</summary>
        public static string Key(CaravanGood good) => good switch
        {
            CaravanGood.Supplies => "Supplies",
            CaravanGood.Iron => "Iron",
            CaravanGood.Veilstone => "Veilstone",
            _ => null,
        };

        public static string Name(CaravanGood good) => good == CaravanGood.None ? "" : Loc.T(Key(good));

        /// <summary>What a caravan is about, in two words.</summary>
        public static string Doing(in RunaiFleet.Card card)
        {
            if (card.Loading) return string.Format(Loc.T("Loading {0}"), Name(card.Good).ToLower());
            return card.Pays > 0 ? string.Format(Loc.T("Carrying {0}"), Name(card.Good).ToLower()) : Loc.T("Nothing on board");
        }

        /// <summary>The name of the building it drives to, without its level.</summary>
        public static string Where(EntityManager em, Entity building)
        {
            if (building == Entity.Null || !em.Exists(building)) return Loc.T("nowhere yet");
            string name = EntityInfoExtractor.GetDisplayInfo(building, em).Name ?? "";
            int cut = name.IndexOf(" - ", System.StringComparison.Ordinal);
            return cut > 0 ? name.Substring(0, cut) : name;
        }

        /// <summary>What the road between a post and home is worth: its length, what a trip
        /// pays, about how much that is a minute, and how many caravans have it.</summary>
        public static bool TryRoad(EntityManager em, Entity post, out float road, out int trip, out int perMinute, out int carts)
        {
            road = 0f; trip = perMinute = carts = 0;
            if (!em.Exists(post) || !em.HasComponent<FactionTag>(post)) return false;
            var f = em.GetComponentData<FactionTag>(post).Value;
            if (!RunaiFleet.IsPost(em, post, f) || !RunaiFleet.TryGetSlots(em, f, out var slots)) return false;
            return RunaiFleet.TryDescribeRoad(em, f, post, out road, out trip, out perMinute) && Count(slots, post, out carts);
        }

        private static bool Count(DynamicBuffer<RunaiFleetSlot> slots, Entity post, out int carts)
        {
            carts = 0;
            for (int i = 0; i < slots.Length; i++) if (slots[i].Post == post) carts++;
            return true;
        }

        /// <summary>The caravans of the local player among these.</summary>
        public static void OwnCaravans(EntityManager em, List<Entity> among, List<Entity> into)
        {
            into.Clear();
            for (int i = 0; among != null && i < among.Count; i++)
            {
                var e = among[i];
                if (RunaiFleet.IsCaravan(em, e) && em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction)
                    into.Add(e);
            }
        }

        // ── The Call and Return to Wagons ──────────────────────────────

        /// <summary>What the two buttons say for this unit just now. False: this
        /// one has no button (nobody to send back). The badge is the same for the
        /// corner of a cell: how many would come, or how long they still stay.</summary>
        public static bool Offer(EntityManager em, Entity unit, AbilityCard card, out bool ready, out string state, out string badge, out string words)
        {
            ready = false; state = null; badge = null; words = null;
            var f = em.GetComponentData<FactionTag>(unit).Value;
            bool wagon = RunaiFleet.IsCaravan(em, unit);
            int alive = 0, called = 0; float left = 0f;
            if (wagon)
            {
                RunaiTradeSystem.CountSquad(em, f, em.GetComponentData<RunaiCaravan>(unit).Slot, out alive, out called);
                if (called > 0) left = SecondsOf(em, f, em.GetComponentData<RunaiCaravan>(unit).Slot);
            }
            else called = RunaiTradeSystem.CalledOf(em, f, out left);

            if (card.HasEffect(AbilityEffectKind.RunaiReturnToWagons))
            {
                bool soldier = em.HasComponent<RunaiEscort>(unit);
                // A soldier who is not called has nowhere to be sent back from.
                if (soldier && em.GetComponentData<RunaiEscort>(unit).Called <= 0f) return false;
                ready = called > 0;
                state = called > 0 ? string.Format(Loc.T("{0} seconds left"), Mathf.CeilToInt(left)) : Loc.T("nobody is called");
                badge = called > 0 ? Mathf.CeilToInt(left) + "s" : null;
                words = wagon ? Loc.T("Its soldiers walk back to the caravan before their time is up.")
                              : Loc.T("All called soldiers walk back to their caravans before their time is up.");
                return true;
            }

            int seconds = Mathf.RoundToInt(card.Duration);
            int near = wagon ? alive - called : RunaiTradeSystem.CallableBy(em, unit);
            ready = near > 0;
            state = near > 0 ? string.Format(Loc.T("{0} soldiers"), near)
                  : called > 0 ? Loc.T("called") : Loc.T("no soldiers near");
            badge = near > 0 || called == 0 ? near.ToString() : null;
            words = string.Format(wagon
                ? Loc.T("Its soldiers are yours to command for {0} seconds. The caravan drives on alone.")
                : Loc.T("The soldiers of your caravans in this territory and the ones around it come to the hero and are yours to command for {0} seconds. Their caravans drive on alone."),
                seconds);
            return true;
        }

        private static float SecondsOf(EntityManager em, Faction f, int slot)
        {
            float left = 0f;
            var q = QC_Escorts.Get(em, QT_Escorts);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var ess = q.ToComponentDataArray<RunaiEscort>(Allocator.Temp);
            for (int i = 0; i < ess.Length; i++)
                if (facs[i].Value == f && ess[i].Slot == slot) left = Mathf.Max(left, ess[i].Called);
            return left;
        }

        private static readonly ComponentType[] QT_Escorts =
        {
            ComponentType.ReadOnly<RunaiEscort>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<Health>(),
        };
        private static CachedEntityQuery QC_Escorts;
        private static readonly List<Entity> _carts = new List<Entity>(12);

        /// <summary>The button was pressed. A caravan's goes to every selected
        /// caravan; the soldiers that answer The Call are selected as soon as they do.</summary>
        public static void Press(Entity unit, int slot, bool call)
        {
            var w = Unity.Entities.World.DefaultGameObjectInjectionWorld;
            if (w == null || !w.IsCreated || !w.EntityManager.Exists(unit)) return;
            var em = w.EntityManager;
            _waitFor.Clear();
            if (RunaiFleet.IsCaravan(em, unit))
            {
                OwnCaravans(em, SelectionSystem.CurrentSelection, _carts);
                if (_carts.Count == 0) _carts.Add(unit);
                foreach (var cart in _carts)
                    if (CommandRouter.IssueUnitAbilitySlot(em, cart, slot) && call) _waitFor.Add(cart);
            }
            else if (CommandRouter.IssueUnitAbilitySlot(em, unit, slot) && call) _waitFor.Add(unit);
            _waitUntil = Time.unscaledTime + WaitSeconds;
        }

        /// <summary>An order runs a few ticks after it is given: how long to look for its soldiers.</summary>
        private const float WaitSeconds = 2f;
        private static readonly List<Entity> _waitFor = new List<Entity>(12);
        private static float _waitUntil;

        /// <summary>Every frame: once the called soldiers are the player's, they are
        /// what is selected. A caravan gives them its place, a hero stays with them.</summary>
        public static void Tick(EntityManager em)
        {
            if (_waitFor.Count == 0) return;
            if (Time.unscaledTime > _waitUntil) { _waitFor.Clear(); return; }
            var sel = SelectionSystem.CurrentSelection;
            if (sel == null) { _waitFor.Clear(); return; }
            for (int i = _waitFor.Count - 1; i >= 0; i--)
            {
                var caster = _waitFor[i];
                // Something else was selected meanwhile: the player has moved on.
                if (!em.Exists(caster) || !sel.Contains(caster)) { _waitFor.RemoveAt(i); continue; }
                bool wagon = RunaiFleet.IsCaravan(em, caster);
                var f = em.GetComponentData<FactionTag>(caster).Value;
                int slot = wagon ? em.GetComponentData<RunaiCaravan>(caster).Slot : -1;
                bool any = false;
                using (var ents = QC_Escorts.Get(em, QT_Escorts).ToEntityArray(Allocator.Temp))
                    foreach (var e in ents)
                    {
                        var es = em.GetComponentData<RunaiEscort>(e);
                        if (es.Called <= 0f || (wagon && es.Slot != slot) || em.GetComponentData<FactionTag>(e).Value != f
                            || em.GetComponentData<Health>(e).Value <= 0) continue;
                        any = true;
                        if (!sel.Contains(e)) SelectionSystem.AddToSelection(e);
                    }
                if (!any) continue;
                if (wagon) SelectionSystem.RemoveFromSelection(caster);
                _waitFor.RemoveAt(i);
            }
        }
    }
}
