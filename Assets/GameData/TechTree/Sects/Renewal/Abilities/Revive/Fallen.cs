// Fallen.cs
// Who of a faction has died since the match began, and how they come back:
// the Sect of Renewal's Revive (docs/Design/Sects.md § 4) and the Surgeon's
// The Great Rewind (docs/Design/Heroes.md § 3). Decision 158.
//
// The list lies on the faction's bank, so it belongs to the match: a saved game
// has it, and the next match does not. It used to lie on an entity that a system
// made for itself when it was created. A load keeps such an entity of its own
// world and drops the saved one, so whoever fell before the save was gone.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Multiplayer;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Navigation;
using TheWaningBorder.Research;
using TheWaningBorder.World.Terrain;

/// <summary>One unit of this faction that died and may be brought back, on the
/// faction's bank. The last to fall stands last; those of one step stand by
/// network number, because a step meets its dead in the order they lie in
/// memory, and a save changes that order.</summary>
[InternalBufferCapacity(0)]
public struct FallenUnit : IBufferElementData
{
    public FixedString64Bytes UnitId;
    /// <summary>Where it fell.</summary>
    public float3 Position;
    /// <summary>SimClock.Steps when it fell.</summary>
    public int Step;
    public int NetworkId;
    /// <summary>1 = it flew: it returns to the height it fell from.</summary>
    public byte Flew;
}

namespace TheWaningBorder.Sects
{
    public static class Fallen
    {
        /// <summary>Everybody but the heroes and the Caravan Master, of whom there is
        /// one each and who are trained again at the capital, and whoever was only
        /// lent or belongs to something else: a summons to its hour, a caravan and
        /// its soldiers to their post, an engine on a wall to its platform, a great
        /// unit to its ritual building.</summary>
        public static bool MayReturn(EntityManager em, Entity unit)
            => em.HasComponent<UnitTag>(unit) && em.HasComponent<UnitTypeId>(unit)
            && em.HasComponent<FactionTag>(unit) && em.HasComponent<LocalTransform>(unit)
            && !em.HasComponent<UniqueUnitTag>(unit) && !em.HasComponent<SectHeroTag>(unit)
            && !em.HasComponent<CaravanMasterTag>(unit)
            && !em.HasComponent<TemporarySummon>(unit) && !em.HasComponent<MirageRiderTag>(unit)
            && !em.HasComponent<CaravanTag>(unit) && !em.HasComponent<BazaarWagonTag>(unit)
            && !em.HasComponent<RunaiEscort>(unit) && !em.HasComponent<EmplacedEngineTag>(unit)
            && !em.HasComponent<GreatUnit>(unit);

        /// <summary>The units <paramref name="faction"/> has lost and may get back.
        /// False for a side without such a list: the curse.</summary>
        public static bool TryGet(EntityManager em, Faction faction, out DynamicBuffer<FallenUnit> list, bool isReadOnly = false)
        {
            list = default;
            if (!FactionEconomy.TryGetBank(em, faction, out var bank) || !em.HasBuffer<FallenUnit>(bank)) return false;
            list = em.GetBuffer<FallenUnit>(bank, isReadOnly);
            return true;
        }

        /// <summary>
        /// A unit has died. Called by DeathSystem for every unit it kills, at the
        /// one point that is after EVERY source of damage of the step: a list
        /// written anywhere earlier misses whoever is killed between the two, and
        /// has whoever is held at 1 HP in it although it lives.
        /// </summary>
        public static void Note(EntityManager em, Entity dead)
        {
            if (!MayReturn(em, dead)) return;
            if (!TryGet(em, em.GetComponentData<FactionTag>(dead).Value, out var list)) return;
            var fallen = new FallenUnit
            {
                UnitId = em.GetComponentData<UnitTypeId>(dead).Value,
                Position = em.GetComponentData<LocalTransform>(dead).Position,
                Step = (int)SimClock.Steps,
                NetworkId = em.HasComponent<NetworkedEntity>(dead) ? em.GetComponentData<NetworkedEntity>(dead).NetworkId : 0,
                Flew = (byte)(em.HasComponent<FlyingTag>(dead) ? 1 : 0),
            };
            int at = list.Length;
            while (at > 0 && list[at - 1].Step == fallen.Step && list[at - 1].NetworkId > fallen.NetworkId) at--;
            list.Insert(at, fallen);
        }

        /// <summary>
        /// Bring back up to <paramref name="most"/> of the faction's units that
        /// fell within <paramref name="radius"/> of <paramref name="center"/> since
        /// the match began, the last to fall first, at <paramref name="share"/> of
        /// their health. Each death can be undone once. Returns how many came back.
        /// </summary>
        public static int Raise(EntityManager em, Faction faction, float3 center, float radius, float share, int most)
        {
            if (!TryGet(em, faction, out var list)) return 0;

            // Taken out first: a unit made is a structural change, and the list is gone after it.
            var chosen = new NativeList<FallenUnit>(16, Allocator.Temp);
            float r2 = radius * radius;
            for (int i = list.Length - 1; i >= 0 && chosen.Length < most; i--)
            {
                if (math.distancesq(list[i].Position.xz, center.xz) > r2) continue;
                chosen.Add(list[i]);
                list.RemoveAt(i);
            }

            byte people = CultureConfig.GetCompletedCulture(em, faction);
            int returned = 0;
            for (int i = 0; i < chosen.Length; i++)
            {
                // It returns as its faction fields it now: a man of Age 0 in the
                // dress of his people, with everything researched since.
                string id = CultureGate.CultureVariant(chosen[i].UnitId.ToString(), people);
                var unit = UnitFactory.Create(em, id, PlaceOf(chosen[i]), faction);
                if (unit == Entity.Null || !em.HasComponent<Health>(unit)) continue;
                TechEffectSystem.ApplyCompletedTechEffects(em, unit, faction);
                var hp = em.GetComponentData<Health>(unit);
                hp.Value = math.max(1, (int)math.round(hp.Max * share));
                em.SetComponentData(unit, hp);
                returned++;
            }
            chosen.Dispose();
            return returned;
        }

        /// <summary>
        /// Where one returns: where it fell, on the bridge if it fell on one. What
        /// was built there since is not walked into: it stands on the open ground
        /// nearest to it. So does whoever fell on a wall-walk, which only its
        /// stairs and lifts lead up to.
        /// </summary>
        public static float3 PlaceOf(in FallenUnit fallen)
        {
            float3 p = fallen.Position;
            if (fallen.Flew != 0) return p;
            p.y = WallWalks.TryGetHeight(p.x, p.z, out _)
                ? TerrainUtility.GetHeight(p.x, p.z)
                : TerrainUtility.GetSurfaceHeight(p.x, p.z, p.y);
            if (!NavGridQuery.IsBuiltOver(p, out float3 beside)) return p;

            // Each keeps its place within the cell it fell on, or several of them
            // would stand on one point.
            float3 own = NavGridQuery.CellCenter(NavGridQuery.WorldToCellInt2(p));
            p.x = beside.x + (p.x - own.x) * 0.5f;
            p.z = beside.z + (p.z - own.z) * 0.5f;
            p.y = TerrainUtility.GetSurfaceHeight(p.x, p.z, p.y);
            return p;
        }
    }
}
