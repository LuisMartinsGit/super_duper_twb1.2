// What the Feraldis sect heroes did, told to whoever draws it (FeraldisSectsVfx).
// Nobody reads it back: presentation only.

using System.Collections.Generic;
using Unity.Entities;

namespace TheWaningBorder.Sects
{
    public static class FeraldisHeroSignals
    {
        public enum What : byte { Called, Risen, Breached, PaidBack }

        public struct Deed
        {
            public What What;
            public Entity On, By;
        }

        private static readonly Queue<Deed> _queue = new Queue<Deed>();
        private const int Cap = 256;   // nobody draining (headless): drop, never grow

        internal static void Post(What what, Entity on, Entity by)
        {
            if (_queue.Count >= Cap) _queue.Dequeue();
            _queue.Enqueue(new Deed { What = what, On = on, By = by });
        }

        public static bool TryTake(out Deed deed)
        {
            deed = default;
            if (_queue.Count == 0) return false;
            deed = _queue.Dequeue();
            return true;
        }

        public static void Clear() => _queue.Clear();
    }
}
