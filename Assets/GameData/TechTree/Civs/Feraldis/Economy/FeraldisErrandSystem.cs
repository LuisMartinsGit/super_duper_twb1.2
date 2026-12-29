// FeraldisErrandSystem.cs
// Finishes walk-to-and-act Feraldis orders: a slave reaching its extractor
// goes inside and becomes crew, a soldier reaching the Great Forge is melted, a slave reaching
// a ritual building or a Blood Pool dies for it. An errand whose unit stopped short (it was
// re-ordered, or got stuck) is dropped. docs/Design/Age_1_Feraldis.md §3-5.

using TheWaningBorder.Core;
using TheWaningBorder.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class FeraldisErrandSystem : SystemBase
    {
        private const float Interval = 0.25f;
        /// <summary>A unit idle this long short of its building has been re-ordered or is stuck.</summary>
        private const float GiveUpSeconds = 3f;
        /// <summary>Metres the walkable spot beside a building may lie from its edge.</summary>
        private const float SnapSlack = 4f;
        private SimCadence.Periodic _cadence;

        static readonly ComponentType[] QT_Errands =
        {
            ComponentType.ReadOnly<FeraldisErrand>(),
            ComponentType.ReadOnly<LocalTransform>(),
        };
        static CachedEntityQuery QC_Errands;

        protected override void OnUpdate()
        {
            if (!_cadence.Due(SystemAPI.Time.DeltaTime, Interval)) return;
            var em = EntityManager;
            float reach = FeraldisEconomy.Cfg.errandReach;

            var q = QC_Errands.Get(em, QT_Errands);
            using var ents = q.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                var unit = ents[i];
                if (!em.Exists(unit)) continue;
                var errand = em.GetComponentData<FeraldisErrand>(unit);
                var b = errand.Building;
                if (b == Entity.Null || !em.Exists(b)) { em.RemoveComponent<FeraldisErrand>(unit); continue; }

                var pos = em.GetComponentData<LocalTransform>(unit).Position;
                if (TargetGeometry.SurfaceDistXZ(em, pos, b) <= reach)
                {
                    em.RemoveComponent<FeraldisErrand>(unit);
                    switch (errand.Kind)
                    {
                        case FeraldisErrandKind.Staff:
                            // A crewed building is one the crew system has seen
                            // (once a second); a full one leaves him outside, idle.
                            if (!em.HasComponent<ExtractorCrew>(b))
                            {
                                errand.StuckSeconds += Interval;
                                if (errand.StuckSeconds < GiveUpSeconds) em.AddComponentData(unit, errand);
                                break;
                            }
                            Drove.EnsurePlaces(em, b, FeraldisEconomy.CrewSlots(em, b));
                            WallGarrison.Enter(em, unit, b);
                            if (!Drove.Inside(em, unit, b))
                            {
                                if (em.HasComponent<StaffAssignment>(unit)) em.RemoveComponent<StaffAssignment>(unit);
                                break;
                            }
                            var asg = new StaffAssignment { Building = b };
                            if (em.HasComponent<StaffAssignment>(unit)) em.SetComponentData(unit, asg);
                            else em.AddComponentData(unit, asg);
                            break;
                        case FeraldisErrandKind.MeltDown:  FeraldisSacrifice.MeltDown(em, unit, b); break;
                        case FeraldisErrandKind.Offer:     Rituals.Offer(em, unit, b); break;
                        case FeraldisErrandKind.Board:     WarRig.Board(em, unit, b); break;
                    }
                    continue;
                }

                // Still walking? A unit with no destination left has stopped.
                bool moving = em.HasComponent<DesiredDestination>(unit)
                              && em.GetComponentData<DesiredDestination>(unit).Has != 0;
                // Ordered somewhere else since: the errand is off, so a Thrall
                // called back does not die the next time it passes the building.
                // (Read from the guard point, which only orders set: a detour
                // round an obstacle changes the destination.)
                if (TransientState.Active<GuardPoint>(em, unit)
                    && TargetGeometry.SurfaceDistXZ(em, em.GetComponentData<GuardPoint>(unit).Position, b) > reach + SnapSlack)
                {
                    em.RemoveComponent<FeraldisErrand>(unit);
                    continue;
                }
                errand.StuckSeconds = moving ? 0f : errand.StuckSeconds + Interval;
                if (errand.StuckSeconds >= GiveUpSeconds) em.RemoveComponent<FeraldisErrand>(unit);
                else em.SetComponentData(unit, errand);
            }
        }
    }
}
