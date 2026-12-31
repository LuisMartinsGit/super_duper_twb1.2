// ScoutDirectorSystem.Balloons.cs
// The Runai Scouts' balloons in the AI's hands (docs/Design/Age_1_Runai.md § 6.7,
// Game_AI.md § 7).
//
// A balloon flies straight on to the edge of the map and sees what lies on its way. A
// Scout that has one ready sends it the way where the most ground has not been seen for
// the longest, and keeps it while no way is worth one. What a balloon of the faction has
// passed, or hangs over, counts as seen, like the ground a Scout has stood on: no Scout
// has to walk there next.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Entities;

namespace TheWaningBorder.AI
{
    public partial class ScoutDirectorSystem
    {
        #region Cached queries

        static readonly ComponentType[] QT_Balloons =
        {
            ComponentType.ReadOnly<ScoutBalloon>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(),
            ComponentType.ReadOnly<LineOfSight>(),
        };
        static CachedEntityQuery QC_Balloons;

        #endregion

        /// <summary>Every zone whose middle one of the faction's balloons sees right now
        /// has been seen.</summary>
        private static void StampBalloons(EntityManager em, Faction owner, ZoneState zs,
            float2 worldMin, float2 worldSize, float now)
        {
            var q = QC_Balloons.Get(em, QT_Balloons);
            if (q.IsEmpty) return;
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var sights = q.ToComponentDataArray<LineOfSight>(Allocator.Temp);
            for (int i = 0; i < facs.Length; i++)
            {
                if (facs[i].Value != owner) continue;
                float sight = sights[i].Radius;
                for (int z = 0; z < zs.LastVisit.Length; z++)
                    if (math.distancesq(ZoneCenter(zs, worldMin, worldSize, z).xz, xfs[i].Position.xz) <= sight * sight)
                        zs.LastVisit[z] = now;
            }
        }

        /// <summary>Send this Scout's balloon off, if it has one ready and there is a way
        /// worth it. The Scout itself walks on.</summary>
        private static void TrySendBalloon(EntityManager em, Faction owner, Entity scout, float3 from,
            ZoneState zs, float2 worldMin, float2 worldSize, float now)
        {
            int slot = BalloonSlot(em, scout);
            if (slot < 0 || AbilityQuery.CooldownRemaining(em, scout, slot) > 0f) return;

            float sight = TechCatalog.Unit(RunaiScoutBalloon.Id).lineOfSight;
            int best = -1;
            float bestGain = Cfg.balloonMinUnseenSeconds;
            for (int z = 0; z < zs.LastVisit.Length; z++)
            {
                float gain = 0f;
                if (!TryWay(ZoneCenter(zs, worldMin, worldSize, z), from, out float2 way)) continue;
                for (int o = 0; o < zs.LastVisit.Length; o++)
                    if (OnTheWay(ZoneCenter(zs, worldMin, worldSize, o), from, way, sight))
                        gain += Unseen(zs, o, now);
                if (gain > bestGain) { bestGain = gain; best = z; }
            }
            if (best < 0) return;

            float3 aim = ZoneCenter(zs, worldMin, worldSize, best);
            if (!CommandRouter.IssueUnitAbilitySlot(em, scout, slot, Entity.Null, aim, CommandSource.AI)) return;

            // It will see those: the next balloon goes another way, and no Scout sets out
            // for one of them now.
            TryWay(aim, from, out float2 sent);
            for (int o = 0; o < zs.LastAssigned.Length; o++)
                if (OnTheWay(ZoneCenter(zs, worldMin, worldSize, o), from, sent, sight))
                    zs.LastAssigned[o] = now;
            AILogger.Log(owner, "SCOUT", $"balloon -> towards ({aim.x:0},{aim.z:0}), {bestGain:0} s of unseen ground on its way");
        }

        /// <summary>For how long a zone has gone unseen. One that a balloon or a Scout has
        /// been sent to counts from then on.</summary>
        private static float Unseen(ZoneState zs, int zone, float now)
        {
            float seen = math.max(zs.LastVisit[zone], zs.LastAssigned[zone]);
            return seen < 0f ? Cfg.neverVisitedBonus : now - seen;
        }

        /// <summary>The slot Send Balloon is in, or -1: only the Runai's Scouts have it.</summary>
        private static int BalloonSlot(EntityManager em, Entity scout)
        {
            if (!em.HasComponent<UnitAbilities>(scout)) return -1;
            var slots = em.GetComponentData<UnitAbilities>(scout);
            int wanted = AbilityCatalog.IndexOf(RunaiScout.SendBalloon);
            for (int s = 0; s < UnitAbilities.Count; s++)
                if (wanted >= 0 && slots.Get(s) == wanted) return s;
            return -1;
        }

        private static bool TryWay(float3 to, float3 from, out float2 way)
        {
            float2 d = to.xz - from.xz;
            float len = math.length(d);
            way = len > 0.01f ? d / len : default;
            return len > 0.01f;
        }

        /// <summary>Would one that flies that way see this spot?</summary>
        private static bool OnTheWay(float3 spot, float3 from, float2 way, float sight)
        {
            float2 d = spot.xz - from.xz;
            float ahead = math.dot(d, way);
            return ahead > 0f && math.lengthsq(d - way * ahead) <= sight * sight;
        }
    }
}
