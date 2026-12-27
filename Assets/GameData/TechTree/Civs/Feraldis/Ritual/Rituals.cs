// Rituals.cs
// The rules of the Feraldis ritual buildings (docs/Design/Age_1_Feraldis.md,
// amendment 2026-12-20). Each draws ONE great unit by sacrificing slaves; its
// path is an add-on built onto the building; the unit dies with the building.
// Orders arrive through FeraldisOrders (lockstep), the clocks are RitualSystem,
// what the units do in a fight is GreatUnitCombat, the numbers are Rituals.asset.

using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Influence;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    public static class Rituals
    {
        private static RitualsConfig _cfg;
        public static RitualsConfig Cfg => _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<RitualsConfig>());

        public const string BloodPoolId = "Feraldis_BloodPool";

        static readonly ComponentType[] QT_Rituals =
            { ComponentType.ReadOnly<RitualHall>(), ComponentType.ReadOnly<FactionTag>() };
        static CachedEntityQuery QC_Rituals;

        static readonly ComponentType[] QT_Slaves =
        {
            ComponentType.ReadOnly<SlaveTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Slaves;

        static readonly ComponentType[] QT_Pools =
            { ComponentType.ReadOnly<BloodPoolState>(), ComponentType.ReadOnly<FactionTag>() };
        static CachedEntityQuery QC_Pools;

        static readonly ComponentType[] QT_Errands = { ComponentType.ReadOnly<FeraldisErrand>() };
        static CachedEntityQuery QC_Errands;

        // ── lookup ────────────────────────────────────────────────────────

        public static RitualDef Def(string buildingId)
        {
            foreach (var d in Cfg.rituals) if (d.building == buildingId) return d;
            return null;
        }

        public static RitualDef DefOfUnit(string unitId)
        {
            foreach (var d in Cfg.rituals) if (d.unit == unitId) return d;
            return null;
        }

        public static bool IsRitualBuilding(string buildingId)
            => GameEdition.Allows(Cultures.Feraldis) && Def(buildingId) != null;

        private static string BuildingIdOf(EntityManager em, Entity e)
            => em.HasComponent<BarracksTag>(e) ? "Barracks"
             : em.HasComponent<HallOfAxesTag>(e) ? "Feraldis_HallOfAxes"
             : em.HasComponent<PastureTag>(e) ? "Feraldis_Pasture"
             : em.HasComponent<FerSiegeYardTag>(e) ? "Feraldis_SiegeYard"
             : em.HasComponent<FiendstoneKeepTag>(e) ? "FiendstoneKeep" : null;

        /// <summary>The ritual of a finished Feraldis building; null when it has none.</summary>
        public static RitualDef DefOf(EntityManager em, Entity e)
        {
            if (!GameEdition.Allows(Cultures.Feraldis)) return null;
            if (e == Entity.Null || !em.Exists(e) || !em.HasComponent<BuildingTag>(e)
                || em.HasComponent<UnderConstruction>(e)) return null;
            string id = BuildingIdOf(em, e);
            return id == null || !FeraldisEconomy.IsFeraldisOwned(em, e) ? null : Def(id);
        }

        public static Cost DrawCost(RitualDef d) => UnitCosts.Get(d.unit);

        public static Cost RankCost(RitualRank r) => Cost.Of(iron: r.iron, veilstone: r.veilstone);

        /// <summary>The population a great unit takes.</summary>
        public static int Population(RitualDef d) => TechCatalog.Unit(d.unit).populationCost;

        /// <summary>What the building must hold open now: its unit's place from the
        /// moment it is paid for until it stands, and while it lies dead.</summary>
        public static int Reserve(EntityManager em, RitualDef d, in RitualHall s)
            => (s.Stage != RitualStage.Idle || s.Fallen != 0) && !UnitAlive(em, s) ? Population(d) : 0;

        public static bool UnitAlive(EntityManager em, in RitualHall s)
            => s.Unit != Entity.Null && em.Exists(s.Unit) && em.HasComponent<Health>(s.Unit)
               && em.GetComponentData<Health>(s.Unit).Value > 0;

        /// <summary>Lives this building's unit costs now: the full number to draw
        /// it, reviveShare of it to bring it back, fewer of both with a Muster Yard.</summary>
        public static int Needed(EntityManager em, Entity building, RitualDef d, in RitualHall s)
            => TheWaningBorder.Sects.FeraldisSects.Lives(em, Owner(em, building),
                s.Fallen == 0 ? d.slaves : math.max(1, (int)math.ceil(d.slaves * Cfg.reviveShare)));

        /// <summary>Slaves and Thralls may be sacrificed.</summary>
        public static bool CanBeOffered(EntityManager em, Entity e)
            => em.HasComponent<SlaveTag>(e)
               || em.HasComponent<ThrallTag>(e);

        private static Faction Owner(EntityManager em, Entity e) => em.GetComponentData<FactionTag>(e).Value;

        // ── paths ─────────────────────────────────────────────────────────

        /// <summary>The borrower's choice as a byte: which building's which path.</summary>
        public static byte Borrow(int ritual, int path) => (byte)(ritual * 8 + path + 1);

        /// <summary>The path a byte names on this building; null = its relic, or none.</summary>
        public static RitualPath PathOf(RitualDef d, byte path, out RitualDef from)
        {
            from = d;
            if (path == 0) return null;
            int i = path - 1;
            if (d.borrows)
            {
                if (i / 8 >= Cfg.rituals.Length) return null;
                from = Cfg.rituals[i / 8];
                i %= 8;
            }
            return from.paths != null && i < from.paths.Length ? from.paths[i] : null;
        }

        /// <summary>Highest rank of a path the faction has built anywhere; 0 = none.</summary>
        public static byte RankOwned(EntityManager em, Faction f, RitualDef of, int path)
        {
            byte best = 0;
            var q = QC_Rituals.Get(em, QT_Rituals);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var states = q.ToComponentDataArray<RitualHall>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
                if (states[i].Path == path + 1 && states[i].Rank > best
                    && Owner(em, ents[i]) == f && DefOf(em, ents[i]) == of)
                    best = states[i].Rank;
            return best;
        }

        /// <summary>Why this path (a byte as in RitualHall) cannot be taken now; null when it can.</summary>
        public static string RefusePath(EntityManager em, Entity building, byte path)
        {
            var d = DefOf(em, building);
            if (d == null || !em.HasComponent<RitualHall>(building)) return "Not a ritual building";
            var s = em.GetComponentData<RitualHall>(building);
            var p = PathOf(d, path, out var from);
            if (d.borrows)
            {
                if (s.Stage != RitualStage.Idle || UnitAlive(em, s)) return "Fixed while its giant stands";
                if (path == s.Path) return "Chosen";
                if (path == 0) return null;
                if (p == null || from.borrows) return "No such path";
                return RankOwned(em, Owner(em, building), from, (path - 1) % 8) > 0
                    ? null : "Build this path onto its own ritual building first";
            }
            if (p == null) return "No such path";
            if (s.RankPath != 0) return "Already building";
            if (s.Path != 0 && s.Path != path) return "This building follows another path. Demolish it to change";
            if (s.Rank >= p.ranks.Length) return "Complete";
            return FactionEconomy.CanAfford(em, Owner(em, building), RankCost(p.ranks[s.Rank])) ? null : "Not enough resources";
        }

        public static void TakePath(EntityManager em, Entity building, byte path)
        {
            if (RefusePath(em, building, path) != null) return;
            var d = DefOf(em, building);
            var s = em.GetComponentData<RitualHall>(building);
            if (d.borrows) s.Path = path;
            else
            {
                var r = PathOf(d, path, out _).ranks[s.Rank];
                if (!FactionEconomy.Spend(em, Owner(em, building), RankCost(r))) return;
                s.RankPath = path;
                s.RankLeft = r.seconds;
            }
            em.SetComponentData(building, s);
        }

        /// <summary>What the building's unit should wear now.</summary>
        public static BoundLoadout Loadout(EntityManager em, Entity building)
        {
            var l = default(BoundLoadout);
            var d = DefOf(em, building);
            if (d == null) return l;
            var s = em.GetComponentData<RitualHall>(building);
            var p = PathOf(d, s.Path, out var from);
            int rank = p == null ? 0 : !d.borrows ? s.Rank : RankOwned(em, Owner(em, building), from, (s.Path - 1) % 8);
            if (rank > 0) l.Arms = BoundBindings.IndexOf(p.ranks[rank - 1].binding);
            else if (d.borrows && !string.IsNullOrEmpty(d.relic)) l.Relic = BoundBindings.IndexOf(d.relic);
            return l;
        }

        // ── drawing ───────────────────────────────────────────────────────

        public static string RefuseDraw(EntityManager em, Entity building)
        {
            var d = DefOf(em, building);
            if (d == null || !em.HasComponent<RitualHall>(building)) return "Not a ritual building";
            var s = em.GetComponentData<RitualHall>(building);
            if (s.Stage != RitualStage.Idle) return "The ritual has begun";
            if (UnitAlive(em, s)) return "Its great unit still stands";
            if (s.Fallen != 0) return null;   // reviving is paid in lives alone
            if (!TheWaningBorder.Training.TrainingSystem.HasPopulationCapacity(em, Owner(em, building), Population(d), 0))
                return "Not enough room in the population for its great unit";
            return FactionEconomy.CanAfford(em, Owner(em, building), DrawCost(d)) ? null : "Not enough resources";
        }

        public static void Draw(EntityManager em, Entity building)
        {
            if (RefuseDraw(em, building) != null) return;
            var s = em.GetComponentData<RitualHall>(building);
            if (s.Fallen == 0)
            {
                if (!FactionEconomy.Spend(em, Owner(em, building), DrawCost(DefOf(em, building)))) return;
                s.Given = 0;
            }
            s.Stage = RitualStage.Gathering;
            s.Unit = Entity.Null;
            int held = s.Reserved;
            s.Reserved = Population(DefOf(em, building));
            em.SetComponentData(building, s);
            // Counted at once, so that a second order of the same tick sees it.
            Hold(em, Owner(em, building), s.Reserved - held);
        }

        private static void Hold(EntityManager em, Faction f, int more)
        {
            if (more == 0 || !FactionEconomy.TryGetBank(em, f, out var bank) || !em.HasComponent<FactionPopulation>(bank)) return;
            var pop = em.GetComponentData<FactionPopulation>(bank);
            pop.Current += more;
            em.SetComponentData(bank, pop);
        }

        /// <summary>Calls it off: the price comes back, the dead do not. A revival
        /// cost nothing but lives: it stops calling slaves and keeps those given.</summary>
        public static void Cancel(EntityManager em, Entity building)
        {
            var d = DefOf(em, building);
            if (d == null || !em.HasComponent<RitualHall>(building)) return;
            var s = em.GetComponentData<RitualHall>(building);
            if (s.Stage == RitualStage.Idle || s.Fallen != 0 && s.Stage == RitualStage.Ritual) return;
            s.Stage = RitualStage.Idle;
            if (s.Fallen == 0)
            {
                FactionEconomy.Add(em, Owner(em, building), DrawCost(d), IncomeSource.Refund);
                s.Given = 0;
                Hold(em, Owner(em, building), -s.Reserved);
                s.Reserved = 0;
            }
            em.SetComponentData(building, s);
        }

        // ── sacrifices ────────────────────────────────────────────────────────

        /// <summary>True when a slave or Thrall sent here would be put to use. A
        /// building whose unit is dead takes them without being asked to revive it.</summary>
        public static bool TakesOfferings(EntityManager em, Entity building)
        {
            if (!em.Exists(building) || em.HasComponent<UnderConstruction>(building)) return false;
            if (em.HasComponent<BloodPoolState>(building)) return true;
            if (!em.HasComponent<RitualHall>(building) || DefOf(em, building) == null) return false;
            var s = em.GetComponentData<RitualHall>(building);
            return s.Stage == RitualStage.Gathering || s.Stage == RitualStage.Idle && s.Fallen != 0;
        }

        /// <summary>A slave or Thrall reached the building: it dies there and its blood is put to use.</summary>
        public static void Offer(EntityManager em, Entity slave, Entity building)
        {
            if (!TakesOfferings(em, building) || !CanBeOffered(em, slave)) return;
            if (em.HasComponent<BloodPoolState>(building))
            {
                var p = em.GetComponentData<BloodPoolState>(building);
                if (p.Stored >= Cfg.poolCapacity) return;
                p.Stored = math.min(Cfg.poolCapacity, p.Stored + 1f);
                em.SetComponentData(building, p);
            }
            else
            {
                var d = DefOf(em, building);
                var s = em.GetComponentData<RitualHall>(building);
                if (++s.Given >= Needed(em, building, d, s)) { s.Stage = RitualStage.Ritual; s.Left = d.seconds; }
                em.SetComponentData(building, s);
            }
            BloodMap.AddBlood(em.GetComponentData<LocalTransform>(slave).Position, Cfg.sacrificeBlood);
            FeraldisSacrifice.KillOwn(em, slave);
        }

        /// <summary>Whole lives of blood in the faction's Blood Pools: what a
        /// ritual can take the moment it is begun.</summary>
        public static int BloodHeld(EntityManager em, Faction f)
        {
            int lives = 0;
            var q = QC_Pools.Get(em, QT_Pools);
            using var pools = q.ToComponentDataArray<BloodPoolState>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            for (int i = 0; i < pools.Length; i++)
                if (facs[i].Value == f) lives += (int)(pools[i].Stored + 0.001f);
            return lives;
        }

        /// <summary>A pool holding all it can: it feeds every great unit's Glow.</summary>
        public static bool PoolFull(in BloodPoolState p) => p.Stored >= Cfg.poolCapacity - 0.001f;

        /// <summary>Slaves and Thralls already walking here.</summary>
        public static int Coming(EntityManager em, Entity building)
        {
            int n = 0;
            using var errands = QC_Errands.Get(em, QT_Errands).ToComponentDataArray<FeraldisErrand>(Allocator.Temp);
            foreach (var e in errands) if (e.Building == building) n++;
            return n;
        }

        /// <summary>Calls up to <paramref name="want"/> idle slaves, nearest first.</summary>
        public static void CallSlaves(EntityManager em, Entity building, int want,
            FeraldisErrandKind errand = FeraldisErrandKind.Offer)
        {
            var f = Owner(em, building);
            var at = em.GetComponentData<LocalTransform>(building).Position;
            var q = QC_Slaves.Get(em, QT_Slaves);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            for (; want > 0; want--)
            {
                int best = -1;
                float bestD = float.MaxValue;
                for (int i = 0; i < ents.Length; i++)
                {
                    if (facs[i].Value != f || hps[i].Value <= 0) continue;
                    float d = math.distancesq(xfs[i].Position.xz, at.xz);
                    // A slave just called has its errand, so Idle drops it here.
                    if (d >= bestD || !Idle(em, ents[i])) continue;
                    best = i;
                    bestD = d;
                }
                if (best < 0) return;
                FeraldisOrders.StartErrand(em, ents[best], building, errand);
            }
        }

        internal static bool Idle(EntityManager em, Entity e)
            => !em.HasComponent<FeraldisErrand>(e) && !em.HasComponent<StaffAssignment>(e)
               && !TransientState.Active<BuildCommand>(em, e) && !TransientState.Active<BuildOrder>(em, e)
               && !TransientState.Active<RepairOrder>(em, e)
               && !(em.HasBuffer<QueuedBuildSite>(e) && em.GetBuffer<QueuedBuildSite>(e, true).Length > 0)
               && !(em.HasComponent<DesiredDestination>(e) && em.GetComponentData<DesiredDestination>(e).Has != 0);
    }
}
