// GuildmasterSignals.cs
// What the Guildmaster's skills have just done, for whoever draws it (GuildmasterHero,
// GuildmasterGold): somebody has paid him, somebody has got something out of his vault,
// somebody has been bought. The throw needs no word here: its coins are there to be seen
// (CoinThrow). The simulation writes this and never reads it, like AbilityVfxSignals, so
// nothing about it can come back into a match.

using System.Collections.Generic;
using TheWaningBorder.Core;
using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Sects
{
    public static class GuildmasterSignals
    {
        public enum Kind : byte { Paid = 0, Restocked = 1, Seized = 2 }

        public struct Deed
        {
            public Kind What;
            public Entity Hero;
            /// <summary>The dead who paid, the one who was restocked, the one who was bought.</summary>
            public Entity Unit;
            /// <summary>Where that one is; the dead are gone by the time somebody looks.</summary>
            public float3 At;
            public Cost Amount;
        }

        private static readonly Queue<Deed> _queue = new Queue<Deed>();
        private const int Cap = 256;   // nobody draws (a server, a test): forget the oldest, never grow

        public static void Post(Kind what, Entity hero, Entity unit, float3 at, Cost amount = default)
        {
            if (_queue.Count >= Cap) _queue.Dequeue();
            _queue.Enqueue(new Deed { What = what, Hero = hero, Unit = unit, At = at, Amount = amount });
        }

        public static bool TryTake(out Deed deed)
        {
            if (_queue.Count > 0) { deed = _queue.Dequeue(); return true; }
            deed = default;
            return false;
        }

        public static int Count => _queue.Count;

        public static void Clear() => _queue.Clear();
    }
}
