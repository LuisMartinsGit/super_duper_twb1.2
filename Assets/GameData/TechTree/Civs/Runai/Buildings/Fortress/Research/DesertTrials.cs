// DesertTrials.cs
// Desert Trials (docs/Design/Age_1_Runai.md § 7.1): the Runai's Workers get a sling.
//
// The numbers are the tech's own (DesertTrials.asset: health, damage, time between
// shots, reach), written onto the Worker by TechEffectSystem like those of any other
// tech. What is here is the one thing a number cannot say: that the Worker shoots at
// all. WHEN it shoots is decided with everybody else's targets, in TargetingSystem
// ("the armed Worker" there): what it is told to, and while it has nothing to do
// whatever comes within reach of where it stands.

using Unity.Collections;
using Unity.Entities;
using TheWaningBorder.Core;
using TheWaningBorder.Data;

namespace TheWaningBorder.Entities
{
    public static class DesertTrials
    {
        public const string Tech = "Runai_DesertTrials";

        #region Cached queries

        static readonly ComponentType[] QT_Unarmed =
        {
            ComponentType.ReadOnly<WorkerTag>(),
            ComponentType.ReadOnly<UnitTypeId>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.Exclude<ArcherTag>(),
        };
        static CachedEntityQuery QC_Unarmed;

        #endregion

        // What makes a shooter of a Worker, in one structural change. (AttackCooldown
        // is on every unit that has lived a tick, and Target on one that was ever told
        // to attack: adding what is there changes nothing.)
        static readonly ComponentType[] Sling =
        {
            ComponentType.ReadWrite<ArcherTag>(),
            ComponentType.ReadWrite<ArcherState>(),
            ComponentType.ReadWrite<AttackCooldown>(),
            ComponentType.ReadWrite<Target>(),
        };

        /// <summary>Arm every Worker the faction has: the tech is done.</summary>
        public static void ArmFaction(EntityManager em, Faction faction)
        {
            var query = QC_Unarmed.Get(em, QT_Unarmed);
            using var all = query.ToEntityArray(Allocator.Temp);
            var mine = new NativeList<Entity>(all.Length, Allocator.Temp);
            for (int i = 0; i < all.Length; i++)
                if (em.GetComponentData<FactionTag>(all[i]).Value == faction) mine.Add(all[i]);
            StableOrder.Sort(em, mine);
            for (int i = 0; i < mine.Length; i++) Arm(em, mine[i]);
            mine.Dispose();
        }

        /// <summary>Put the sling in a Runai Worker's hand. Nothing happens to any other
        /// unit, or to a Worker that has one.</summary>
        public static void Arm(EntityManager em, Entity worker)
        {
            if (em.HasComponent<ArcherTag>(worker) || !em.HasComponent<UnitTypeId>(worker)
                || em.GetComponentData<UnitTypeId>(worker).Value.ToString() != RunaiWorker.Id) return;

            bool fought = em.HasComponent<Target>(worker);
            var def = TechCatalog.Unit(RunaiWorker.Id);
            var (trajectory, speed) = UnitSpine.Shot(def);

            em.AddComponent(worker, new ComponentTypeSet(Sling));
            em.SetComponentData(worker, UnitSpine.RangedState(def, trajectory, speed));
            em.SetComponentData(worker, new AttackCooldown { Cooldown = def.attackCooldown, Timer = 0f });
            if (!fought) em.SetComponentData(worker, new Target { Value = Entity.Null });
            // Its stones are met by the armour against arrows, not against blades.
            em.SetComponentData(worker, new DamageTypeData { Value = DamageType.Ranged });
        }
    }
}
