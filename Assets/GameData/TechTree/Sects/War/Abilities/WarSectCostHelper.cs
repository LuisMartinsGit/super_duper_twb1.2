// WarSectCostHelper.cs
// Scales a unit's price by the multiplier it was CHARGED at (a fallen hero's
// surcharge), so a cancelled order refunds exactly what was taken.

using Unity.Entities;
using TheWaningBorder.Core;

namespace TheWaningBorder.Economy
{
    /// <summary>
    /// The price multiplier a queue item records. Stateless.
    /// </summary>
    public static class WarSectCostHelper
    {
        /// <summary>
        /// Scale an already-discounted cost by a recorded multiplier. Used by
        /// the cancel path, which must refund exactly what was charged.
        /// </summary>
        public static Cost ApplyPaidMultiplier(in Cost c, float multiplier)
            => multiplier <= 0f || multiplier >= 1f ? c : Scale(c, multiplier);

        private static Cost Scale(in Cost c, float mult)
        {
            return new Cost
            {
                Supplies  = (int)(c.Supplies  * mult),
                Iron      = (int)(c.Iron      * mult),
                Veilstone   = (int)(c.Veilstone   * mult),
            };
        }
    }
}
