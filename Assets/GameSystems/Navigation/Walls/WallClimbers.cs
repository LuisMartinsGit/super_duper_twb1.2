// WallClimbers.cs
// Who may stand on the walk of a level 3 wall (docs/Design/Age_1_Alanthor.md
// § The wall-walk): foot soldiers. Riders, siege, workers, scouts and heroes stay
// on the ground. The orders already see to that (SelectionOrders.CanGarrisonWall),
// but whoever is after somebody up there is given his place as a goal: such a
// goal leads them to the wall's foot. Asked by the makers and by the readers of
// the flow fields alike, or they would disagree on the field.

using Unity.Collections;
using Unity.Entities;

namespace TheWaningBorder.Navigation
{
    public struct WallClimbers
    {
        [ReadOnly] private ComponentLookup<UnitTag> _units;
        [ReadOnly] private ComponentLookup<CavalryTag> _riders;
        [ReadOnly] private ComponentLookup<WorkerTag> _workers;
        [ReadOnly] private ComponentLookup<CanBuild> _builders;
        [ReadOnly] private ComponentLookup<HeroLevel> _heroes;

        public WallClimbers(ref SystemState state)
        {
            _units = state.GetComponentLookup<UnitTag>(true);
            _riders = state.GetComponentLookup<CavalryTag>(true);
            _workers = state.GetComponentLookup<WorkerTag>(true);
            _builders = state.GetComponentLookup<CanBuild>(true);
            _heroes = state.GetComponentLookup<HeroLevel>(true);
        }

        public void Update(ref SystemState state)
        {
            _units.Update(ref state);
            _riders.Update(ref state);
            _workers.Update(ref state);
            _builders.Update(ref state);
            _heroes.Update(ref state);
        }

        public bool May(Entity unit)
        {
            if (!_units.TryGetComponent(unit, out var tag) || tag.Class == UnitClass.Siege || tag.Class == UnitClass.Scout) return false;
            return !_riders.HasComponent(unit) && !_workers.HasComponent(unit) && !_builders.HasComponent(unit) && !_heroes.HasComponent(unit);
        }
    }
}
