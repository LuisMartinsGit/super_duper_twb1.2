// StakeTrap.cs
// Deploy Stakes (decision 123, 2026-11-29): the stake a Longbowman plants in
// front of himself once he has stood still - a real thing on the ground, so a
// formation of longbowmen has a row of stakes between each rank and the next.
// An enemy ground unit that walks onto a stake is hurt, in proportion to its
// speed (a galloping rider far more than a spearman); it is hurt once per
// crossing. The bowman pulls his stake up when he walks off, and it goes with
// him when he dies.
//
// StakeTrapSystem plants, removes and triggers; StakesVfx draws. The numbers
// are DeployStakes.asset's, carried on StakesState and copied onto the stake.

using Unity.Entities;

namespace TheWaningBorder.Abilities
{
    /// <summary>A planted stake. Position is its LocalTransform.</summary>
    public struct StakeTrap : IComponentData
    {
        public Entity Owner;
        public Faction Faction;
        public float DamagePerSpeed;
        public float Radius;
    }

    /// <summary>The enemy units standing on the stake now - each was hurt
    /// when it came on, and is not hurt again until it has left.</summary>
    [InternalBufferCapacity(4)]
    public struct StakeTrapInside : IBufferElementData
    {
        public Entity Value;
    }
}
