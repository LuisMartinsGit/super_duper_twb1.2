// PaintedSigns.cs
// WHAT A PAINTED BUILDING SHOWS OF ITS STATE. Some models carry numbered pieces ("signs", kit_fh.py), left out until the game
// asks for them: the path a hall follows, the fire on the throne of a dead Crowned, how full a Blood Pool is, which bays of a
// Great Forge are open and which of them run. Presentation only.

using Unity.Entities;
using UnityEngine;

namespace TheWaningBorder.Rendering
{
    public static class PaintedSigns
    {
        /// <summary>The levels of blood in the pool's model; the last one is the full, seething pool.</summary>
        private const int PoolLevels = 4;
        /// <summary>The Forge's mouths; a sign for each that it is open, then one for each that it glows.</summary>
        private const int Mouths = 4;

        /// <summary>The signs this building shows now, a bit for each. False: it is none that shows any.</summary>
        public static bool Of(EntityManager em, Entity building, out int shown)
        {
            shown = 0;
            if (em.HasComponent<RitualHall>(building))
            {
                var hall = em.GetComponentData<RitualHall>(building);
                if (em.HasComponent<FiendstoneKeepTag>(building)) shown = hall.Fallen != 0 ? 1 : 0;
                else shown = hall.Path > 0 ? 1 << (hall.Path - 1) : 0;
                return true;
            }
            if (em.HasComponent<BloodPoolState>(building))
            {
                float full = em.GetComponentData<BloodPoolState>(building).Stored / Mathf.Max(1f, TheWaningBorder.Feraldis.Rituals.Cfg.poolCapacity);
                if (full > 0f) shown = 1 << (full >= 1f ? PoolLevels - 1 : Mathf.Min(PoolLevels - 2, (int)(full * (PoolLevels - 1))));
                return true;
            }
            if (em.HasBuffer<ForgeBay>(building))
            {
                var bays = em.GetBuffer<ForgeBay>(building, true);
                for (int i = 0; i < bays.Length && i < Mouths; i++) shown |= bays[i].Recipe == ForgeRecipe.Hold ? 1 << i : (1 << i) | (1 << (Mouths + i));
                return true;
            }
            return false;
        }
    }
}
