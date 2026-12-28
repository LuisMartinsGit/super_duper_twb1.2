// CurseRising.cs
// A creature of the curse breaks out of the ground where it is made
// (docs/Design/Curse_And_Shardroot.md § "They break out of the ground"): until it is out it
// stands where it is, strikes nobody and feeds no point. It can be struck.
//
// The hold itself is Fortified, which every unit has; this only says why, and for how much
// longer, so that the view shows it at the same moment (CurseCreatureView).

using Unity.Entities;
using TheWaningBorder.Core;

/// <summary>On every creature of the curse from birth.</summary>
public struct CurseRising : IComponentData
{
    /// <summary>Seconds until it is out; 0 or less: it is.</summary>
    public float Left;
}

namespace TheWaningBorder.Border
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial struct CurseRisingSystem : ISystem
    {
        /// <summary>How long each takes: as long as the motion of it (tools/blender/curse/motion.py).</summary>
        public const float Crystalling = 1.2f, Veilstinger = 1.9f, Godsplinter = 2.7f;

        public void OnCreate(ref SystemState state) => state.RequireForUpdate<CurseRising>();

        public void OnUpdate(ref SystemState state)
        {
            float dt = SystemAPI.Time.DeltaTime;
            var em = state.EntityManager;
            foreach (var (rising, entity) in SystemAPI.Query<RefRW<CurseRising>>().WithEntityAccess())
            {
                if (rising.ValueRO.Left <= 0f) continue;
                rising.ValueRW.Left -= dt;
                // Whoever makes it may have cleared its transient components after the hold
                // (UnitFactory does, for every unit).
                if (rising.ValueRO.Left > 0f && !TransientState.Active<Fortified>(em, entity)) Keep(em, entity, rising.ValueRO.Left);
            }
        }

        /// <summary>What a factory does last, when the unit has its transient components.</summary>
        public static void Hold(EntityManager em, Entity e, float seconds)
        {
            em.AddComponentData(e, new CurseRising { Left = seconds });
            Keep(em, e, seconds);
        }

        private static void Keep(EntityManager em, Entity e, float seconds)
            => TransientState.Set(em, e, new Fortified { ArmorBonus = 0f, TimeRemaining = seconds });

        public static void Hold(EntityCommandBuffer ecb, Entity e, float seconds)
        {
            ecb.AddComponent(e, new CurseRising { Left = seconds });
            TransientState.Set(ecb, e, new Fortified { ArmorBonus = 0f, TimeRemaining = seconds });
        }
    }
}
