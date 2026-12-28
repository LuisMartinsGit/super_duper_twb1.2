using Unity.Entities;
using Unity.Mathematics;
using static TheWaningBorder.Core.Config.BorderConstants;

namespace TheWaningBorder.Entities
{
    /// <summary>
    /// The Veilstinger: shoots from very far and breaks easily. Two darts by
    /// itself (VeilstingerCombatSystem); linked to others, one shot with the
    /// strength of all of them (VeilstingerLinkSystem). It has a state of its own
    /// instead of ArcherState. The curse pays no population.
    ///
    /// Fix #219: the two Create overloads share one generic CreateInternal via IEntityCreator.
    /// </summary>
    public static class Veilstinger
    {
        /// <summary>
        /// Create Veilstinger using EntityManager.
        /// </summary>
        public static Entity Create(EntityManager em, float3 position, Faction faction)
        {
            // Direct spawns (curse waves, blood curse, ritual backlash...)
            // bypass UnitFactory's dispatcher, so the transient pre-add has
            // to happen here or the enable-bit machinery hard-crashes the
            // player on the first order this unit receives (TransientState).
            var e = EntityBuild.Done(CreateInternal(new EmCreator(em), position, faction));
            TransientState.PreAddUnitSet(em, e);
            TheWaningBorder.Border.CurseRisingSystem.Hold(em, e, TheWaningBorder.Border.CurseRisingSystem.Veilstinger);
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
        /// Create Veilstinger using EntityCommandBuffer for deferred creation.
        /// </summary>
        public static Entity Create(EntityCommandBuffer ecb, float3 position, Faction faction)
        {
            var e = EntityBuild.Done(CreateInternal(new EcbCreator(ecb), position, faction));
            TransientState.PreAddUnitSet(ecb, e);
            TheWaningBorder.Border.CurseRisingSystem.Hold(ecb, e, TheWaningBorder.Border.CurseRisingSystem.Veilstinger);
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
            var def = TechCatalog.Unit("Veilstinger");

            // Not UnitSpine.Body: a curse unit has no population cost, and the
            // Veilstinger's cooldown lives on VeilstingerState, not AttackCooldown.
            var entity = UnitSpine.Identity(creator, def, VeilstingerPresentationID, position, faction, UnitClass.Ranged);
            creator.AddComponent<BorderTag>(entity);
            creator.AddComponent<BorderUnitTag>(entity);
            creator.AddComponent(entity, new Damage { Value = (int)def.damage });
            creator.AddComponent(entity, new Target { Value = Entity.Null });
            creator.AddComponent(entity, new VeilstoneWorth { BuildCost = def.cost != null ? def.cost.Veilstone : 0 });

            creator.AddComponent(entity, new VeilstingerState
            {
                AimTimeRequired = def.aimTime,
                MinRange = def.minAttackRange,
                MaxRange = def.attackRange,
                FireCooldown = def.attackCooldown,
                CooldownTimer = TheWaningBorder.Border.CurseRisingSystem.Veilstinger,   // not before it is out of the ground
            });
            creator.AddComponent(entity, default(VeilstingerLink));   // VeilstingerLinkSystem

            UnitSpine.CombatTypes(creator, entity, def, DamageType.Magic, ArmorType.Ranged);
            creator.AddComponent(entity, UnitSpine.DefenseFrom(def));
            creator.AddComponent(entity, new UnitTagsData { Mask = UnitTagParse.Mask(def.tags) });
            var bonusVs = UnitTagParse.Bonus(def.bonusVsTags);
            if (!bonusVs.IsEmpty) creator.AddComponent(entity, bonusVs);

            // Pre-allocate DesiredDestination — same race-fix as Crystalling.
            creator.AddComponent(entity, new DesiredDestination { Position = float3.zero, Has = 0 });

            // Veil Offering (Territory_Claims.md §6.9.5), from the SO's abilities.
            creator.AddComponent(entity, TheWaningBorder.Abilities.AbilityAssignment.Build(def.abilities));
            creator.AddComponent(entity, default(TheWaningBorder.Abilities.AbilityCooldowns));

            return entity;
        }
    }
}
