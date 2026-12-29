// IncendiaryShot.cs
// The Catapult's Incendiary Shot (docs/Design/Age_1_Alanthor.md § The Siege
// Yard's skills, decision 147): once researched, every stone leaves the ground
// where it bursts burning for a while. The fire is an ordinary BurningGround and
// keeps Fire.md's rule: it has no owner and burns whoever stands in it.
//
// The numbers are on IncendiaryShot.asset (effectsList), copied at the grant, and
// travel with the stone, so one that lands after its Catapult fell still burns.

using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.World.Terrain;

namespace TheWaningBorder.Abilities
{
    /// <summary>On a Catapult: it has the skill. On its stone: it will burn.</summary>
    public struct IncendiaryShot : IComponentData
    {
        public const string TechId = "IncendiaryShot";

        public float DamagePerSecond;
        public float Seconds;
        public float Radius;

        public static IncendiaryShot FromTech() => new IncendiaryShot
        {
            DamagePerSecond = TechCatalog.TechEffect(TechId, "BurnDamagePerSecond"),
            Seconds = TechCatalog.TechEffect(TechId, "BurnSeconds"),
            Radius = TechCatalog.TechEffect(TechId, "BurnRadius"),
        };

        /// <summary>What this shooter's next stone carries; empty without the skill or while it is switched off.</summary>
        public static IncendiaryShot On(EntityManager em, Entity shooter)
            => em.HasComponent<IncendiaryShot>(shooter) && UnitSkills.IsOn(em, shooter, UnitSkillId.IncendiaryShot)
                ? em.GetComponentData<IncendiaryShot>(shooter) : default;

        /// <summary>A stone has burst at <paramref name="at"/>.</summary>
        public static void Land(EntityManager em, EntityCommandBuffer ecb, Entity stone, float3 at, Faction source)
        {
            if (!em.HasComponent<IncendiaryShot>(stone)) return;
            var shot = em.GetComponentData<IncendiaryShot>(stone);
            var fire = ecb.CreateEntity();
            ecb.AddComponent(fire, new BurningGround { DPS = shot.DamagePerSecond, TimeRemaining = shot.Seconds, Radius = shot.Radius });
            ecb.AddComponent(fire, LocalTransform.FromPosition(new float3(at.x, TerrainUtility.GetHeight(at.x, at.z), at.z)));
            ecb.AddComponent(fire, new FactionTag { Value = source });   // whose kill it is, nothing else
        }
    }
}
