// CrystallingLink.cs
// What a link between Crystallings does (docs/Design/Curse_And_Shardroot.md
// § "Links between the curse's creatures"). The more of them stand together, the
// harder each one hits, and what strikes one of them is divided among them.
//
// Both are worked out where the damage is: a blow asks Strengthen
// (MeleeCombatSystem), and everything that hurts goes through
// ShieldDamage.Absorb, which asks Divide. The linked ones do not lose their
// health there and then: whoever deals the damage may hold a copy of it (a
// blast that hits all of them does). They owe it, and CrystallingLinkSystem
// collects before anybody is declared dead.
//
// Whole numbers: nothing is lost and nothing comes on top. The one that was
// struck keeps the larger part of what does not divide, so a hit of one point
// still hurts it.
//
// Numbers live on BorderSettings.asset (crystallingLink*), not here.

using Unity.Entities;
using Unity.Mathematics;

namespace TheWaningBorder.Border
{
    public static class CrystallingLink
    {
        /// <summary>What <paramref name="attacker"/>'s blow of <paramref name="damage"/> comes to
        /// with its links. Any other unit's stays as it is.</summary>
        public static int Strengthen(EntityManager em, Entity attacker, int damage)
        {
            if (damage <= 0 || !em.HasComponent<CrystallingLinks>(attacker)) return damage;
            var links = em.GetComponentData<CrystallingLinks>(attacker);
            if (links.Count == 0) return damage;

            links.Earned += damage * links.Count * Data.Border.BorderSettings.Get().crystallingLinkDamage;
            // The hair on top is for sums like 3 x 1/3 that come out just short of one.
            int more = (int)math.floor(links.Earned + 1e-3f);
            links.Earned -= more;
            em.SetComponentData(attacker, links);
            return damage + more;
        }

        /// <summary>
        /// Divides a hit among <paramref name="victim"/> and the ones it is linked to: they
        /// take over their even part of it, all together at most crystallingLinkShare.
        /// Returns what is left for the victim. A share is never divided again.
        /// </summary>
        public static int Divide(EntityManager em, Entity victim, int damage)
        {
            var links = em.GetComponentData<CrystallingLinks>(victim);
            int n = 0;
            for (int i = 0; i < links.Count; i++)
                if (Alive(em, links[i])) n++;
            if (n == 0) return damage;

            float share = math.min(n / (n + 1f), math.saturate(Data.Border.BorderSettings.Get().crystallingLinkShare));
            int given = (int)math.floor(damage * share + 1e-3f);
            if (given <= 0) return damage;

            int each = given / n, over = given % n;
            for (int i = 0; i < links.Count; i++)
            {
                var other = links[i];
                if (!Alive(em, other)) continue;
                int part = each + (over > 0 ? 1 : 0);
                if (over > 0) over--;
                if (part <= 0) break;
                var o = em.GetComponentData<CrystallingLinks>(other);
                o.Owed += part;
                o.OwedFor = victim;
                em.SetComponentData(other, o);
            }
            return damage - given;
        }

        /// <summary>Can it still take something over? One that already owes more than it has
        /// left cannot.</summary>
        static bool Alive(EntityManager em, Entity e)
            => e != Entity.Null && em.Exists(e) && em.HasComponent<CrystallingLinks>(e) && em.HasComponent<Health>(e)
               && em.GetComponentData<Health>(e).Value > em.GetComponentData<CrystallingLinks>(e).Owed;
    }
}
