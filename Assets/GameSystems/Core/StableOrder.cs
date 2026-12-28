// StableOrder.cs
// Where things lie in memory is an accident: a saved game changes it (its copy of
// the world passes through the running one), and so would anything outside the
// simulation that adds a component on one machine only. Whoever walks over units or
// buildings and lets the first one win, or makes something new for each of them
// (which takes its network number from the order it is made in), walks in this order
// instead: by network number.
//
// Found 2026-12-28 with the Replay Check (Editor/ReplayCheck.cs): two workers
// finished a building together, the first in memory went on to the next site and the
// other stood down, and the replay of a match that had been saved sent the other
// one. A fight still goes by the order in memory (who strikes first), so a replay
// also does at the same tick what a save does (ReplayFile.Saves).
// docs/Design/Replays_And_Saves.md § 2

using System;
using Unity.Collections;
using Unity.Entities;
using TheWaningBorder.Core.Multiplayer;

namespace TheWaningBorder.Core
{
    public static class StableOrder
    {
        /// <summary>The network number, or for a thing without one (it exists outside
        /// a match only) its place in memory, past every number there can be.</summary>
        public static long KeyOf(EntityManager em, Entity e)
            => em.HasComponent<NetworkedEntity>(e)
                ? em.GetComponentData<NetworkedEntity>(e).NetworkId
                : (1L << 40) + e.Index;

        /// <summary>Is this one nearer than the best so far? Of two equally near it is
        /// the one with the lower number.</summary>
        public static bool Nearer(EntityManager em, float d, Entity e, float bestD, Entity best)
            => d < bestD || (d == bestD && best != Entity.Null && KeyOf(em, e) < KeyOf(em, best));

        public static void Sort(EntityManager em, NativeList<Entity> things)
        {
            if (things.Length < 2) return;
            // Each number is looked up once, not at every comparison.
            using var numbered = new NativeArray<Numbered>(things.Length, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            var all = numbered;
            for (int i = 0; i < all.Length; i++) all[i] = new Numbered { Number = KeyOf(em, things[i]), Thing = things[i] };
            all.Sort();
            for (int i = 0; i < all.Length; i++) things[i] = all[i].Thing;
        }

        private struct Numbered : IComparable<Numbered>
        {
            public long Number;
            public Entity Thing;
            public int CompareTo(Numbered other) => Number.CompareTo(other.Number);
        }
    }
}
