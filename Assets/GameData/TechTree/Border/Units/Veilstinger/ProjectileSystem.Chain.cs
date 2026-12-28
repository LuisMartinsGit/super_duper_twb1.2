// ProjectileSystem.Chain.cs
// The shot of linked Veilstingers leaps on (docs/Design/Curse_And_Shardroot.md
// § "Links between the curse's creatures"): from whom it hit to the nearest enemy that
// it has not hit yet, and so on, until it has hit as many as it may or nobody is
// near enough. Each of them takes a full hit through the same door as every other shot
// (ApplyDamage), so armour, shields, smoke and credit count as they always do.
//
// Partial of ProjectileSystem.cs; it lives with the creature whose shot it is.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;

namespace TheWaningBorder.Combat
{
    public partial struct ProjectileSystem
    {
        private static void LeapOn(EntityManager em, EntityCommandBuffer ecb, in Projectile shot, in ChainShot chain,
            float3 from, Entity shooter, double time, Entity projectileEntity, in AoeSnapshot near)
        {
            // Whoever it was aimed at counts, even if it was dead before the shot came: the
            // light goes on from there.
            var hit = new NativeList<Entity>(math.max(1, chain.Targets), Allocator.Temp) { shot.Target };
            bool hitsFlying = shooter != Entity.Null && em.Exists(shooter) && TargetingSystem.CanHitFlying(em, shooter);
            float reach2 = chain.Reach * chain.Reach, left = 1f;
            var one = shot;
            ChainLights.Post(from, from, 0);

            for (int n = 1; n < chain.Targets; n++)
            {
                int best = -1;
                float bestD = float.MaxValue;
                for (int i = 0; i < near.Entities.Length; i++)
                {
                    float3 p = near.Transforms[i].Position;
                    float dx = p.x - from.x, dz = p.z - from.z, d = dx * dx + dz * dz;
                    if (d > reach2 || d > bestD) continue;
                    var e = near.Entities[i];
                    if (!StableOrder.Nearer(em, d, e, bestD, best < 0 ? Entity.Null : near.Entities[best])) continue;
                    if (!MayLeapTo(em, e, near.Factions[i].Value, in shot, in chain, hitsFlying)) continue;
                    if (hit.Contains(e)) continue;
                    best = i;
                    bestD = d;
                }
                if (best < 0) break;

                var next = near.Entities[best];
                float3 to = near.Transforms[best].Position + new float3(0f, 1f, 0f);
                left *= chain.Keep;
                one.Damage = math.max(1, (int)math.round(shot.Damage * left));
                ApplyDamage(em, ecb, in one, next, true, shooter, time, projectileEntity);
                ChainLights.Post(from, to, n);
                hit.Add(next);
                from = to;
            }
            hit.Dispose();
        }

        /// <summary>The same enemies the curse goes for by itself; buildings only where the
        /// settings say so, for a group must not raze a village with one shot.</summary>
        private static bool MayLeapTo(EntityManager em, Entity e, Faction side, in Projectile shot, in ChainShot chain, bool hitsFlying)
        {
            if (!Alliances.AreHostile(shot.Faction, side)) return false;
            if (em.GetComponentData<Health>(e).Value <= 0) return false;
            bool building = em.HasComponent<BuildingTag>(e);
            if (building ? chain.Buildings == 0 : !em.HasComponent<UnitTag>(e)) return false;
            if (em.HasComponent<CurseSpared>(e)) return false;
            if (!hitsFlying && em.HasComponent<FlyingTag>(e)) return false;
            if (TransientState.Active<Invulnerable>(em, e)) return false;
            return !CombatDamageHelper.WallRuleBlocks(em, e, shot.DmgType);
        }
    }

    /// <summary>
    /// Where a shot leapt, for the light that shows it: the simulation only posts, and only
    /// while somebody is looking. Order 0 is where it landed.
    /// </summary>
    public static class ChainLights
    {
        public struct Leap
        {
            public float3 From, To;
            public int Order;
        }

        /// <summary>The view raises it. Without one (a headless match) nothing is kept.</summary>
        public static bool Listening;

        private const int Cap = 256;
        private static readonly System.Collections.Generic.List<Leap> _leaps = new();

        internal static void Post(float3 from, float3 to, int order)
        {
            if (Listening && _leaps.Count < Cap) _leaps.Add(new Leap { From = from, To = to, Order = order });
        }

        public static void Drain(System.Collections.Generic.List<Leap> into)
        {
            into.AddRange(_leaps);
            _leaps.Clear();
        }

        public static void Clear() => _leaps.Clear();
    }
}
