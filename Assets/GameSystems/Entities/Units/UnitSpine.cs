// UnitSpine.cs
// The body every unit shares, built from its SO (CLAUDE.md "Factories hold no
// numbers"). A unit's own factory adds only what makes it that unit: its tag,
// its attack loop, its state. Until 2026-11-26 fifty factories each carried a
// copy of these fifteen components.

using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;

namespace TheWaningBorder.Entities
{
    public static class UnitSpine
    {
        /// <summary>
        /// The common body from <paramref name="def"/>: <see cref="Identity"/>,
        /// <see cref="Attack"/>, population, <see cref="CombatTypes"/> and
        /// <see cref="DefenseFrom"/>. A unit that lacks part of it (a worker
        /// does not attack) composes the pieces it has instead.
        /// </summary>
        public static Entity Body<TCreator>(TCreator c, UnitDef def, int presentationId,
            float3 position, Faction faction, UnitClass unitClass,
            DamageType defaultDamage, ArmorType defaultArmor)
            where TCreator : struct, IEntityCreator
        {
            var e = Identity(c, def, presentationId, position, faction, unitClass);
            Attack(c, e, def);
            Population(c, e, def);
            CombatTypes(c, e, def, defaultDamage, defaultArmor);
            c.AddComponent(e, DefenseFrom(def));
            return e;
        }

        /// <summary>Presentation, transform, faction, class, health, speed,
        /// line of sight and radius - what every unit has.</summary>
        public static Entity Identity<TCreator>(TCreator c, UnitDef def, int presentationId,
            float3 position, Faction faction, UnitClass unitClass)
            where TCreator : struct, IEntityCreator
        {
            var e = c.CreateEntity();
            c.AddComponent(e, new PresentationId { Id = presentationId });
            c.AddComponent(e, LocalTransform.FromPositionRotationScale(position, quaternion.identity, 1f));
            c.AddComponent(e, new FactionTag { Value = faction });
            c.AddComponent(e, new UnitTag { Class = unitClass });
            c.AddComponent(e, new Health { Value = (int)def.hp, Max = (int)def.hp });
            c.AddComponent(e, new MoveSpeed { Value = def.speed });
            c.AddComponent(e, new LineOfSight { Radius = def.lineOfSight });
            c.AddComponent(e, new Radius { Value = def.radius });
            return e;
        }

        /// <summary>Damage, target and attack cooldown from the SO.</summary>
        public static void Attack<TCreator>(TCreator c, Entity e, UnitDef def)
            where TCreator : struct, IEntityCreator
        {
            c.AddComponent(e, new Damage { Value = (int)def.damage });
            c.AddComponent(e, new Target { Value = Entity.Null });
            c.AddComponent(e, new AttackCooldown { Cooldown = def.attackCooldown, Timer = 0f });
        }

        public static void Population<TCreator>(TCreator c, Entity e, UnitDef def)
            where TCreator : struct, IEntityCreator
            => c.AddComponent(e, new PopulationCost { Amount = def.populationCost });

        /// <summary>Damage and armour type from the SO; the defaults apply only
        /// where the SO leaves the type empty.</summary>
        public static void CombatTypes<TCreator>(TCreator c, Entity e, UnitDef def,
            DamageType defaultDamage, ArmorType defaultArmor)
            where TCreator : struct, IEntityCreator
        {
            c.AddComponent(e, new DamageTypeData { Value = CombatTypeParse.Damage(def.damageType, defaultDamage) });
            c.AddComponent(e, new ArmorTypeData { Value = CombatTypeParse.Armor(def.armorType, defaultArmor) });
        }

        /// <summary>The SO's defence (zero where the SO has none).</summary>
        public static Defense DefenseFrom(UnitDef def)
        {
            var d = def.defense;
            return new Defense
            {
                Melee = d != null ? d.melee : 0,
                Ranged = d != null ? d.ranged : 0,
                Siege = d != null ? d.siege : 0,
                Magic = d != null ? d.magic : 0,
            };
        }

        /// <summary>The ranged attack loop (<see cref="ArcherTag"/> + <see cref="ArcherState"/>):
        /// range, aim time and cone from the SO, the projectile profile from
        /// <see cref="Shot"/> or as given.</summary>
        public static void Ranged<TCreator>(TCreator c, Entity e, UnitDef def, byte trajectory, float projectileSpeed)
            where TCreator : struct, IEntityCreator
        {
            c.AddComponent<ArcherTag>(e);
            c.AddComponent(e, RangedState(def, trajectory, projectileSpeed));
            if (def.fireCone > 0f) c.AddComponent(e, FiringCone.Of(def.fireCone));
        }

        /// <summary>The ranged attack loop with the SO's projectile profile
        /// (trajectory falls back to <paramref name="fallback"/> when the SO leaves it empty).</summary>
        public static void Ranged<TCreator>(TCreator c, Entity e, UnitDef def, byte fallback = ShotTrajectory.Low)
            where TCreator : struct, IEntityCreator
        {
            var (t, s) = Shot(def, fallback);
            Ranged(c, e, def, t, s);
        }

        /// <summary>An <see cref="ArcherState"/> at rest, for units that add their own tag.</summary>
        public static ArcherState RangedState(UnitDef def, byte trajectory, float projectileSpeed) => new ArcherState
        {
            Trajectory = trajectory,
            ProjectileSpeed = projectileSpeed,
            AimTimer = 0,
            AimTimeRequired = def.aimTime,
            CooldownTimer = 0,
            MinRange = def.minAttackRange,
            MaxRange = def.attackRange,
            IsRetreating = 0,
            IsFiring = 0,
        };

        /// <summary>The SO's projectile profile (design 2026-07-04).</summary>
        public static (byte trajectory, float speed) Shot(UnitDef def, byte fallback = ShotTrajectory.Low)
            => (string.IsNullOrEmpty(def.trajectory) ? fallback : ShotTrajectory.Parse(def.trajectory), def.projectileSpeed);

        /// <summary>Hero level 1 and no experience (Heroes.md §1).</summary>
        public static void HeroLevelOne<TCreator>(TCreator c, Entity e)
            where TCreator : struct, IEntityCreator
        {
            c.AddComponent(e, new HeroLevel { Value = HeroProgressionConfig.MinLevel });
            c.AddComponent(e, new HeroExperience { Xp = 0 });
        }
    }
}
