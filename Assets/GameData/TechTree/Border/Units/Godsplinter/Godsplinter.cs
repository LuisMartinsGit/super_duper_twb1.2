using Unity.Entities;
using Unity.Mathematics;
using static TheWaningBorder.Core.Config.BorderConstants;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// The Godsplinter: huge, slow, hard to bring down, and there for buildings.
    /// It throws a ball of light at them from afar and rams them from near, and
    /// its five prisms shoot the Veilstinger's darts at five targets meanwhile
    /// (GodsplinterCombatSystem). The curse pays no population.
    ///
    /// Fix #219: the two Create overloads share one generic CreateInternal via IEntityCreator.
    /// </summary>
    public static class Godsplinter
    {
        /// <summary>
        /// Create Godsplinter using EntityManager.
        /// </summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
        {
            // Direct spawns (curse waves, blood curse, ritual backlash...)
            // bypass UnitFactory's dispatcher, so the transient pre-add has
            // to happen here or the enable-bit machinery hard-crashes the
            // player on the first order this unit receives (TransientState).
            var e = EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));
            TransientState.PreAddUnitSet(em, e);
            TheWaningBorder.Border.CurseRisingSystem.Hold(em, e, TheWaningBorder.Border.CurseRisingSystem.Godsplinter);
            // NETWORKED (2026-09-04, MP harness catch #12): curse wave units
            // carried no NetworkedEntity, so the whole curse army was
            // invisible to the desync checksum AND the diagnostic traces — a
            // hidden population whose divergence only surfaced when one of
            // them damaged a networked unit, thousands of ticks later
            // (tick-15859 fork: a lone worker took Crystalling melee on one
            // peer only, with every scan blind to the attacker). Spawned
            // in-sim on every peer at the same tick, so the deterministic id
            // generator agrees across peers.
            em.AddComponentData(e, new TheWaningBorder.Core.Multiplayer.NetworkedEntity
            {
                NetworkId = TheWaningBorder.Core.Multiplayer.NetworkIdGenerator.GetNextId(),
                SpawnTick = TheWaningBorder.Core.Multiplayer.NetworkIdGenerator.CurrentTick,
            });
            return e;
        }

        /// <summary>
        /// Create Godsplinter using EntityCommandBuffer for deferred creation.
        /// </summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
        {
            var e = EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));
            TransientState.PreAddUnitSet(ecb, e);
            TheWaningBorder.Border.CurseRisingSystem.Hold(ecb, e, TheWaningBorder.Border.CurseRisingSystem.Godsplinter);
            // Same networking as the EntityManager overload above.
            ecb.AddComponent(e, new TheWaningBorder.Core.Multiplayer.NetworkedEntity
            {
                NetworkId = TheWaningBorder.Core.Multiplayer.NetworkIdGenerator.GetNextId(),
                SpawnTick = TheWaningBorder.Core.Multiplayer.NetworkIdGenerator.CurrentTick,
            });
            return e;
        }

        private static Entity CreateInternal<TCreator>(TCreator creator, float3 position, Faction faction)
            where TCreator : struct, IEntityCreator
        {
            var def = TechCatalog.Unit("Godsplinter");

            // Not UnitSpine.Body: a curse unit has no population cost, and the
            // Godsplinter's cooldowns live on GodsplinterState, not AttackCooldown.
            var entity = UnitSpine.Identity(creator, def, GodsplinterPresentationID, position, faction, UnitClass.Siege);
            creator.AddComponent<BorderTag>(entity);
            creator.AddComponent<BorderUnitTag>(entity);
            creator.AddComponent(entity, new Damage { Value = (int)def.damage });
            creator.AddComponent(entity, new Target { Value = Entity.Null });
            creator.AddComponent(entity, new VeilstoneWorth { BuildCost = def.cost != null ? def.cost.Veilstone : 0 });

            // The two big attacks are its own; the darts of its volley are the
            // Veilstinger's (multishotOf), whatever that one's SO says of them.
            var dart = TechCatalog.Unit(def.multishotOf);
            creator.AddComponent(entity, new GodsplinterState
            {
                // Nothing before it is out of the ground.
                BombardTimer = TheWaningBorder.Border.CurseRisingSystem.Godsplinter,
                RamTimer = TheWaningBorder.Border.CurseRisingSystem.Godsplinter,
                VolleyTimer = TheWaningBorder.Border.CurseRisingSystem.Godsplinter,
                BombardRange = def.attackRange,
                BombardCooldown = def.attackCooldown,
                BlastRadius = def.aoeRadius,
                ShellSpeed = def.projectileSpeed,
                RamRange = def.siegeRange,
                RamCooldown = def.siegeCooldown,
                VolleyTargets = (byte)def.multishotTargets,
                VolleyCooldown = def.multishotCooldown,
                VolleyRange = dart.attackRange,
                DartDamage = (int)dart.damage,
                DartSpeed = dart.projectileSpeed,
                DartType = CombatTypeParse.Damage(dart.damageType, DamageType.Ranged),
                DartBonus = UnitTagParse.Bonus(dart.bonusVsTags),
            });

            UnitSpine.CombatTypes(creator, entity, def, DamageType.Siege, ArmorType.InfantryHeavy);
            creator.AddComponent(entity, UnitSpine.DefenseFrom(def));
            creator.AddComponent(entity, new UnitTagsData { Mask = UnitTagParse.Mask(def.tags) });
            var bonusVs = UnitTagParse.Bonus(def.bonusVsTags);
            if (!bonusVs.IsEmpty) creator.AddComponent(entity, bonusVs);
            // Buildings first: a wave's spawner does not come through UnitFactory, which
            // stamps this on everybody else.
            var pref = UnitTagParse.Preference(def.preferTargets);
            if (!pref.IsEmpty) creator.AddComponent(entity, pref);

            // Pre-allocate DesiredDestination — same race-fix as Crystalling.
            creator.AddComponent(entity, new DesiredDestination { Position = float3.zero, Has = 0 });

            // Veil Offering (Territory_Claims.md §6.9.5), from the SO's abilities.
            creator.AddComponent(entity, TheWaningBorder.Abilities.AbilityAssignment.Build(def.abilities));
            creator.AddComponent(entity, default(TheWaningBorder.Abilities.AbilityCooldowns));

            return entity;
        }
    }
}
