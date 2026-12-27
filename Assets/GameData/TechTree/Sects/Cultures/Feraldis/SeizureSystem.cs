// SeizureSystem.cs
// Ruin's Seizure (docs/Design/Sects.md § 6): an enemy building changes hands, and
// has to be held when it stands on ground that is not its new owner's.
//
// The building is made anew for its new owner rather than repainted: a factory
// gives it that owner's looks, level and orders, and nothing of the old one's
// is left in it. That destroys an entity, so it is done at the very start of a
// step, when no command buffer of the last one still names it.

using System.Collections.Generic;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Feraldis;
using TheWaningBorder.World.Regions;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Sects
{
    [UpdateInGroup(typeof(SimulationSystemGroup), OrderFirst = true)]
    [UpdateAfter(typeof(BeginSimulationEntityCommandBufferSystem))]
    public partial class SeizureSystem : SystemBase
    {
        private EntityQuery _orders, _held;

        protected override void OnCreate()
        {
            _orders = GetEntityQuery(ComponentType.ReadOnly<SeizureOrder>());
            _held = GetEntityQuery(ComponentType.ReadWrite<SeizedBuilding>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>());
        }

        protected override void OnUpdate()
        {
            var em = EntityManager;
            if (!_orders.IsEmptyIgnoreFilter)
            {
                using var ents = _orders.ToEntityArray(Allocator.Temp);
                foreach (var o in ents)
                {
                    var order = em.GetComponentData<SeizureOrder>(o);
                    em.DestroyEntity(o);
                    Take(em, order);
                }
            }
            if (!_held.IsEmptyIgnoreFilter) Hold(em, SystemAPI.Time.DeltaTime);
        }

        private static bool Mine(Faction f) => !GameSettings.IsSpectating && f == GameSettings.LocalPlayerFaction;

        private static void Take(EntityManager em, in SeizureOrder order)
        {
            var b = order.Building;
            if (!em.Exists(b) || !SectActivePowerHelper.CanBeSeized(em, b)) return;
            var hp = em.GetComponentData<Health>(b);
            var victim = em.GetComponentData<FactionTag>(b).Value;
            if (hp.Value <= 0 || !Alliances.AreHostile(order.Caster, victim)) return;

            string id = BuildingIds.Of(b, em);
            var at = em.GetComponentData<LocalTransform>(b);
            var worth = FeraldisRaidIncomeSystem.BuildingWorth(em, b, victim);
            if (em.HasBuffer<ProductionQueueItem>(b))
                for (int i = em.GetBuffer<ProductionQueueItem>(b).Length - 1; i >= 0; i--)
                    CancelProductionCommandHelper.Execute(em, b, i);
            WallGarrison.EmptyModule(em, b);
            em.DestroyEntity(b);

            var taken = BuildingFactory.Create(em, id, at.Position, order.Caster);
            if (em.HasComponent<UnderConstruction>(taken)) em.RemoveComponent<UnderConstruction>(taken);
            var xf = em.GetComponentData<LocalTransform>(taken);
            xf.Rotation = at.Rotation;
            em.SetComponentData(taken, xf);
            // The share of its health it had; a level that comes with the new owner keeps the share.
            var now = em.GetComponentData<Health>(taken);
            now.Value = math.clamp((int)math.round(now.Max * (hp.Value / (float)math.max(1, hp.Max))), 1, now.Max);
            em.SetComponentData(taken, now);

            bool own = TerritoryOwnership.OwnerAt(at.Position.x, at.Position.z) == (int)order.Caster;
            em.AddComponentData(taken, new SeizedBuilding
            {
                TimeLeft = own ? 0f : order.HoldSeconds,
                Foreign = (byte)(TheWaningBorder.Data.CultureGate.CanFactionBuild(id,
                    CultureConfig.GetCompletedCulture(em, order.Caster)) ? 0 : 1),
                Supplies = worth.Supplies, Iron = worth.Iron, Veilstone = worth.Veilstone,
            });

            string name = Loc.T(TechCatalog.Building(id).name);
            if (Mine(order.Caster))
                SimSignals.Notify(own ? string.Format(Loc.T("{0} seized"), name)
                    : string.Format(Loc.T("{0} seized. Claim its ground within {1} s or it falls"), name, (int)order.HoldSeconds));
            else if (Mine(victim)) SimSignals.NotifyError(string.Format(Loc.T("The enemy has seized your {0}"), name));
        }

        private void Hold(EntityManager em, float dt)
        {
            using var ents = _held.ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
            {
                var s = em.GetComponentData<SeizedBuilding>(e);
                if (s.TimeLeft <= 0f || em.GetComponentData<Health>(e).Value <= 0) continue;
                var owner = em.GetComponentData<FactionTag>(e).Value;
                var at = em.GetComponentData<LocalTransform>(e).Position;
                bool own = TerritoryOwnership.OwnerAt(at.x, at.z) == (int)owner;
                s.TimeLeft = own ? 0f : math.max(0f, s.TimeLeft - dt);
                em.SetComponentData(e, s);
                if (own || s.TimeLeft > 0f) continue;

                var bounty = FeraldisRaidIncomeSystem.Scale(
                    Cost.Of(supplies: s.Supplies, iron: s.Iron, veilstone: s.Veilstone), FeraldisEconomy.Cfg.razeBountyShare);
                if (!bounty.IsZero)
                {
                    FactionEconomy.Add(em, owner, bounty, IncomeSource.Loot);
                    SimSignals.Gain(at, owner, bounty);
                }
                FeraldisSacrifice.KillOwn(em, e);
                if (Mine(owner)) SimSignals.Notify(Loc.T("A seized building could not be held"));
            }
        }
    }
}
