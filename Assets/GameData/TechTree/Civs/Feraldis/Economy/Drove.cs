// Drove.cs
// Moving the standing army of slaves (docs/Design/Age_1_Feraldis.md § Slaves):
// the crew a building should have, and one crew at a time to or from a whole
// resource. A slave at work is INSIDE its building (WallGarrison's places), so
// whoever is sent elsewhere steps out first. Runs on every peer through
// FeraldisOrders, so every pick is by distance and then by network number.

using System.Collections.Generic;
using TheWaningBorder.Core;
using TheWaningBorder.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    /// <summary>What an extractor brings in; the Forge brings none of them.</summary>
    public enum DroveResource : byte { None = 0, Supplies = 1, Iron = 2, Veilstone = 3 }

    public static class Drove
    {
        static readonly ComponentType[] QT_Crews =
        {
            ComponentType.ReadWrite<ExtractorCrew>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Crews;

        static readonly ComponentType[] QT_Slaves =
        {
            ComponentType.ReadOnly<SlaveTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Slaves;

        public static bool CanCrew(EntityManager em, Entity b)
            => em.Exists(b) && em.HasComponent<ExtractorCrew>(b) && !em.HasComponent<UnderConstruction>(b)
               && FeraldisEconomy.CrewSlots(em, b) > 0;

        /// <summary>
        /// Gives a crewed building a place for each slave of its crew, and takes
        /// the places away (whoever is inside steps out) when it has no use for
        /// one: a depleted Labor Camp, or one that is no longer Feraldis.
        /// Structural: call outside query iteration.
        /// </summary>
        internal static void EnsurePlaces(EntityManager em, Entity b, int places)
        {
            if (!em.HasBuffer<WallGarrisonSlot>(b))
            {
                if (places <= 0) return;
                em.AddBuffer<WallGarrisonSlot>(b);
            }
            else if (em.GetBuffer<WallGarrisonSlot>(b).Length == places) return;
            else if (places <= 0)
            {
                WallGarrison.EmptyModule(em, b);
                em.RemoveComponent<WallGarrisonSlot>(b);
                return;
            }
            var over = new List<Entity>();
            var slots = em.GetBuffer<WallGarrisonSlot>(b);
            for (int i = places; i < slots.Length; i++) if (slots[i].Occupant != Entity.Null) over.Add(slots[i].Occupant);
            WallGarrison.TakeOut(em, over);
            slots = em.GetBuffer<WallGarrisonSlot>(b);
            while (slots.Length > places) slots.RemoveAt(slots.Length - 1);
            while (slots.Length < places) slots.Add(new WallGarrisonSlot { Occupant = Entity.Null });
        }

        /// <summary>Is this slave inside the building it works at?</summary>
        internal static bool Inside(EntityManager em, Entity slave, Entity building)
            => em.HasComponent<WallGarrisonedIn>(slave) && em.GetComponentData<WallGarrisonedIn>(slave).Module == building;

        public static DroveResource ResourceOf(EntityManager em, Entity b)
            => em.HasComponent<GathererHutTag>(b) ? DroveResource.Supplies
             : em.HasComponent<VeilstoneMineTag>(b) ? DroveResource.Veilstone
             : em.HasComponent<MineTag>(b) ? DroveResource.Iron : DroveResource.None;

        /// <summary>The slaves wanted on a resource and the places it has.</summary>
        public static void Count(EntityManager em, Faction f, DroveResource r, out int wanted, out int slots)
        {
            wanted = slots = 0;
            using var ents = QC_Crews.Get(em, QT_Crews).ToEntityArray(Allocator.Temp);
            foreach (var b in ents)
            {
                if (em.GetComponentData<FactionTag>(b).Value != f || !CanCrew(em, b) || ResourceOf(em, b) != r) continue;
                var c = em.GetComponentData<ExtractorCrew>(b);
                wanted += c.Wanted;
                slots += c.Slots;
            }
        }

        /// <summary>An extractor of the resource, to name it in an order.</summary>
        public static Entity Any(EntityManager em, Faction f, DroveResource r)
        {
            using var ents = QC_Crews.Get(em, QT_Crews).ToEntityArray(Allocator.Temp);
            foreach (var b in ents) if (Works(em, b, f, r)) return b;
            return Entity.Null;
        }

        /// <summary>Slaves with nothing to do.</summary>
        public static int IdleCount(EntityManager em, Faction f)
        {
            int n = 0;
            using var ents = QC_Slaves.GetWithDisabled(em, QT_Slaves).ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
                if (em.GetComponentData<FactionTag>(e).Value == f && em.GetComponentData<Health>(e).Value > 0
                    && Rituals.Idle(em, e)) n++;
            return n;
        }

        /// <summary>The crew a building should have. Fewer than it has: the rest
        /// walk free at once. More: idle slaves come by themselves (FeraldisCrewSystem).</summary>
        public static void SetWanted(EntityManager em, Entity b, int wanted)
        {
            var c = em.GetComponentData<ExtractorCrew>(b);
            wanted = math.clamp(wanted, 0, FeraldisEconomy.CrewSlots(em, b));
            using var crew = CrewOf(em, b);
            var going = new List<Entity>();
            for (int i = crew.Length - 1; i >= wanted; i--) going.Add(crew[i]);
            foreach (var s in going) Free(em, s);
            WallGarrison.TakeOut(em, going);
            c.Wanted = wanted;
            c.Count = math.min(c.Count, wanted);
            em.SetComponentData(b, c);
        }

        /// <summary>Sends one crew to a resource, or takes one off it.</summary>
        public static void Shift(EntityManager em, Faction faction, DroveResource r, bool more)
        {
            if (r == DroveResource.None) return;
            using var ents = InOrder(em, QC_Crews.Get(em, QT_Crews));
            if (!more)
            {
                // The smallest crew goes first, so that the full ones stay full.
                Entity least = Entity.Null;
                int fewest = int.MaxValue;
                foreach (var b in ents)
                {
                    if (!Works(em, b, faction, r)) continue;
                    int w = em.GetComponentData<ExtractorCrew>(b).Wanted;
                    if (w <= 0 || w >= fewest) continue;
                    least = b;
                    fewest = w;
                }
                if (least != Entity.Null) SetWanted(em, least, 0);
                return;
            }

            // The nearest idle slaves; without any, the nearest from the
            // resource that has the most.
            using var hands = Gather(em, faction, ents, r);
            if (hands.Length == 0) return;

            // The building with room that has a hand nearest to it.
            Entity to = Entity.Null;
            float best = float.MaxValue;
            foreach (var b in ents)
            {
                if (!Works(em, b, faction, r)) continue;
                var c = em.GetComponentData<ExtractorCrew>(b);
                if (c.Wanted >= c.Slots) continue;
                float d = DistanceSq(em, Nearest(em, hands, b), b);
                if (d >= best) continue;
                best = d;
                to = b;
            }
            if (to == Entity.Null) return;
            var crew = em.GetComponentData<ExtractorCrew>(to);
            for (int room = crew.Slots - crew.Wanted; room > 0 && hands.Length > 0; room--)
            {
                var s = Nearest(em, hands, to);
                hands.RemoveAt(hands.IndexOf(s));
                FeraldisOrders.StartErrand(em, s, to, FeraldisErrandKind.Staff);
                crew.Wanted++;
            }
            em.SetComponentData(to, crew);
        }

        /// <summary>A slave sent to work elsewhere is no longer wanted where it was.</summary>
        internal static void Leave(EntityManager em, Entity slave, Entity goingTo)
        {
            var was = PlaceOf(em, slave);
            if (was == Entity.Null || was == goingTo) return;
            if (em.HasComponent<StaffAssignment>(slave)) em.RemoveComponent<StaffAssignment>(slave);
            if (!em.Exists(was) || !em.HasComponent<ExtractorCrew>(was)) return;
            var c = em.GetComponentData<ExtractorCrew>(was);
            c.Wanted = math.max(0, c.Wanted - 1);
            em.SetComponentData(was, c);
        }

        private static NativeList<Entity> InOrder(EntityManager em, EntityQuery q)
        {
            using var found = q.ToEntityArray(Allocator.Temp);
            var list = new NativeList<Entity>(found.Length, Allocator.Temp);
            list.AddRange(found);
            StableOrder.Sort(em, list);
            return list;
        }

        private static bool Works(EntityManager em, Entity b, Faction f, DroveResource r)
            => em.GetComponentData<FactionTag>(b).Value == f && em.GetComponentData<Health>(b).Value > 0
               && CanCrew(em, b) && ResourceOf(em, b) == r;

        /// <summary>Where a slave works or is walking to work; Null = nowhere.</summary>
        private static Entity PlaceOf(EntityManager em, Entity e)
        {
            if (em.HasComponent<FeraldisErrand>(e))
            {
                var errand = em.GetComponentData<FeraldisErrand>(e);
                return errand.Kind == FeraldisErrandKind.Staff ? errand.Building : Entity.Null;
            }
            return em.HasComponent<StaffAssignment>(e) ? em.GetComponentData<StaffAssignment>(e).Building : Entity.Null;
        }

        /// <summary>A building's crew: those at work first, then those on their way.</summary>
        private static NativeList<Entity> CrewOf(EntityManager em, Entity b)
        {
            var list = new NativeList<Entity>(Allocator.Temp);
            using var ents = InOrder(em, QC_Slaves.GetWithDisabled(em, QT_Slaves));
            for (int walking = 0; walking < 2; walking++)
                foreach (var e in ents)
                    if (PlaceOf(em, e) == b && em.HasComponent<FeraldisErrand>(e) == (walking == 1)) list.Add(e);
            return list;
        }

        private static void Free(EntityManager em, Entity slave)
        {
            if (em.HasComponent<StaffAssignment>(slave)) em.RemoveComponent<StaffAssignment>(slave);
            if (!em.HasComponent<FeraldisErrand>(slave)) return;
            em.RemoveComponent<FeraldisErrand>(slave);
            if (em.HasComponent<DesiredDestination>(slave)) em.SetComponentData(slave, new DesiredDestination { Has = 0 });
        }

        private static NativeList<Entity> Gather(EntityManager em, Faction f, NativeList<Entity> buildings, DroveResource to)
        {
            var list = new NativeList<Entity>(Allocator.Temp);
            using var slaves = InOrder(em, QC_Slaves.GetWithDisabled(em, QT_Slaves));
            foreach (var e in slaves)
                if (em.GetComponentData<FactionTag>(e).Value == f && em.GetComponentData<Health>(e).Value > 0
                    && Rituals.Idle(em, e)) list.Add(e);
            if (list.Length > 0) return list;

            var from = DroveResource.None;
            int most = 0;
            for (var r = DroveResource.Supplies; r <= DroveResource.Veilstone; r++)
            {
                if (r == to) continue;
                int n = 0;
                foreach (var b in buildings) if (Works(em, b, f, r)) n += em.GetComponentData<ExtractorCrew>(b).Wanted;
                if (n > most) { most = n; from = r; }
            }
            if (from == DroveResource.None) return list;
            foreach (var e in slaves)
            {
                var at = PlaceOf(em, e);
                if (at != Entity.Null && em.Exists(at) && em.GetComponentData<Health>(e).Value > 0
                    && em.HasComponent<Health>(at) && em.HasComponent<FactionTag>(at) && Works(em, at, f, from)) list.Add(e);
            }
            return list;
        }

        private static Entity Nearest(EntityManager em, NativeList<Entity> hands, Entity b)
        {
            var pick = hands[0];
            float best = float.MaxValue;
            foreach (var e in hands)
            {
                float d = DistanceSq(em, e, b);
                if (d < best) { best = d; pick = e; }
            }
            return pick;
        }

        private static float DistanceSq(EntityManager em, Entity a, Entity b)
            => math.distancesq(em.GetComponentData<LocalTransform>(a).Position.xz, em.GetComponentData<LocalTransform>(b).Position.xz);
    }
}
