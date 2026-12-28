// VeilstingerShot.cs
// The Veilstinger's dart, and everybody who shoots one: a Veilstinger by itself
// (two of them), the point over a linked group (one with the strength of all) and
// the Godsplinter's prisms (docs/Design/Curse_And_Shardroot.md § "Links between the
// curse's creatures"). It always arrives, like every arrow (ProjectileSystem).

using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;

namespace TheWaningBorder.Border
{
    public static class VeilstingerShot
    {
        /// <summary>Flies at this speed where the SO names none.</summary>
        private const float DefaultSpeed = 21f;

        public static Entity Fire(EntityManager em, ref EntityCommandBuffer ecb, float3 from, Entity target, Entity shooter,
            Faction side, int damage, DamageType kind, float speed, float arc, float time)
        {
            // At a building the nearest side of it is what one shoots at.
            var body = TargetGeometry.Extent(em, target);
            float3 to = body.IsBox ? body.ApproachPoint(from, 0f) : body.Center;
            float3 way = math.normalizesafe(to - from, new float3(0f, 0f, 1f));

            var shot = ecb.CreateEntity();
            ecb.AddComponent(shot, new LocalTransform { Position = from, Rotation = quaternion.LookRotationSafe(way, math.up()), Scale = 1f });
            ecb.AddComponent(shot, new ArrowProjectile { Velocity = way, Gravity = 0f, Shooter = shooter, IsParabolic = true });
            ecb.AddComponent(shot, new Projectile
            {
                Start = from,
                End = to,
                StartTime = time,
                FlightTime = math.max(0.1f, math.distance(from, to) / (speed > 0f ? speed : DefaultSpeed)),
                Damage = damage,
                Target = target,
                Faction = side,
                DmgType = kind,
                KeepStartHeight = 1,
            });
            ecb.AddComponent(shot, new HighArcProjectile { ArcFraction = arc });
            ecb.AddComponent<VeilstingerProjectileTag>(shot);
            return shot;
        }

        /// <summary>A point given as right, up and ahead of somebody who looks at <paramref name="at"/>.</summary>
        public static float3 Muzzle(float3 pos, float3 at, float3 place)
        {
            float3 ahead = math.normalizesafe(new float3(at.x - pos.x, 0f, at.z - pos.z), new float3(0f, 0f, 1f));
            return pos + math.cross(math.up(), ahead) * place.x + math.up() * place.y + ahead * place.z;
        }
    }
}
