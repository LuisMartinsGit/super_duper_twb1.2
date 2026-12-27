// SectQuery.cs
// Read API for sect-effect systems. Every system that wants to gate behaviour
// on a faction having adopted a sect at a given lever level goes through here
// (rather than poking SectAdoptionState directly), so the query path stays
// uniform and the SectAdoption / SectAdoptionState internals can evolve
// without touching every consumer.
//
// task-063 phase 2b.

using Unity.Collections;
using TheWaningBorder.Core;
using Unity.Entities;

namespace TheWaningBorder.Economy
{
    /// <summary>
    /// Static helpers for reading per-faction sect adoption state.
    /// Non-mutating — adoption / upgrade transitions go through SectAdoption.
    /// </summary>
    public static class SectQuery
    {

        #region Cached queries

        // Was a fresh CreateEntityQuery per call, never disposed. The old
        // EntityQueryDesc (All + None) is exactly what Exclude<> expresses in
        // the array form, so the shared cache handles it.
        // See Core/CachedEntityQuery.cs.
        static readonly ComponentType[] QT_StandingTemple =
        {
            ComponentType.ReadOnly<TempleOfRidanTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.Exclude<UnderConstruction>(),
        };
        static CachedEntityQuery QC_StandingTemple;

        #endregion

        #region Standing-building cache

        /// <summary>
        /// The ENTITY SET a standing-building query matches, kept until it can
        /// have changed (2026-10-15 perf pass). PassiveLive / Arrow Slits /
        /// the Treasury are asked per hit, per tower and per extractor, and
        /// every ask used to copy the whole query out with
        /// ToComponentDataArray.
        ///
        /// The set only changes on a STRUCTURAL change to an entity carrying
        /// the building tag (built, finished — UnderConstruction removed —,
        /// destroyed, Health / FactionTag added or removed), and every one of
        /// those bumps the tag's component ORDER version. So the set is
        /// re-read when that version moves, or when the world is a different
        /// one (a new match world). Faction and Health are VALUES and are read
        /// live on every ask, which keeps the answer exactly what the full
        /// query walk returned — no tick key, nothing that can go stale inside
        /// a tick or carry across matches.
        /// </summary>
        private sealed class StandingSet
        {
            private Unity.Entities.World _world;
            private int _version;
            private bool _valid;
            public readonly System.Collections.Generic.List<Entity> Entities
                = new System.Collections.Generic.List<Entity>(8);

            /// <summary>Re-read the set from <paramref name="q"/> when the
            /// tag's order version or the world changed.</summary>
            public void Refresh(EntityManager em, EntityQuery q, int orderVersion)
            {
                var world = em.World;
                if (_valid && ReferenceEquals(world, _world) && orderVersion == _version) return;
                Entities.Clear();
                using (var ents = q.ToEntityArray(Allocator.Temp))
                    for (int i = 0; i < ents.Length; i++) Entities.Add(ents[i]);
                _world = world;
                _version = orderVersion;
                _valid = true;
            }
        }

        static readonly StandingSet TempleSet = new StandingSet();

        #endregion

        /// <summary>
        /// Does this faction have a STANDING (completed) Temple of Ridan?
        ///
        /// Design rule: a sect's PASSIVE lever is live only while the Temple
        /// stands — raze the Temple and every adopted sect's passive goes
        /// quiet until it is rebuilt. Actives and adoption itself are NOT
        /// gated this way, which is why the check sits on the Passive branch
        /// of LevelOf rather than on IsAdopted.
        /// </summary>
        public static bool HasStandingTemple(EntityManager em, Faction faction)
        {
            var q = QC_StandingTemple.Get(em, QT_StandingTemple);
            TempleSet.Refresh(em, q, em.GetComponentOrderVersion<TempleOfRidanTag>());
            var ents = TempleSet.Entities;
            for (int i = 0; i < ents.Count; i++)
            {
                if (em.GetComponentData<FactionTag>(ents[i]).Value != faction) continue;
                if (em.HasComponent<Health>(ents[i])
                    && em.GetComponentData<Health>(ents[i]).Value <= 0) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// True if <paramref name="faction"/> has <paramref name="sectId"/> adopted
        /// AND the given <paramref name="lever"/> is at <paramref name="minLevel"/> or higher.
        /// minLevel 1 is the default (any adopted sect grants Lv I on every lever).
        /// </summary>
        public static bool IsAdoptedAtLeast(
            EntityManager em, Faction faction, string sectId,
            SectLeverKind lever, byte minLevel = 1)
        {
            int idx = SectConfig.IndexOf(sectId);
            if (idx < 0) return false;
            if (!FactionEconomy.TryGetBank(em, faction, out var bank)) return false;
            if (!em.HasComponent<SectAdoptionState>(bank)) return false;

            var state = em.GetComponentData<SectAdoptionState>(bank);
            var sect  = state.Get(idx);
            if (!sect.IsAdopted) return false;

            if (sect.LevelOf(lever) < minLevel) return false;

            // A passive is its sect building's standing effect (Religion.md
            // §3.2). Checked LAST: it walks buildings, the rest is one read.
            return lever != SectLeverKind.Passive || PassiveLive(em, faction, sectId);
        }

        /// <summary>
        /// Is <paramref name="sectId"/>'s passive live for this faction? A
        /// sect with a sect building: while one stands (finished, HP > 0) —
        /// the passive is that building's standing effect (Religion.md §3.2,
        /// 2026-10-15). A sect with none yet (Runai / most Feraldis until
        /// their pass): while a Temple stands, the older rule.
        /// </summary>
        public static bool PassiveLive(EntityManager em, Faction faction, string sectId)
        {
            string building = SectConfig.BuildingIdFor(sectId);
            if (building == null) return HasStandingTemple(em, faction);
            return HasStandingSectBuilding(em, faction, building);
        }

        /// <summary>Does this faction have a finished, living
        /// <paramref name="buildingId"/> sect building?</summary>
        public static bool HasStandingSectBuilding(EntityManager em, Faction faction, string buildingId)
            => buildingId switch
            {
                "Sect_Reliquary"   => Standing<ReliquaryTag>.Any(em, faction),
                "Sect_MendingHall" => Standing<MendingHallTag>.Any(em, faction),
                "Sect_Stonehold"   => Standing<StoneholdTag>.Any(em, faction),
                "Sect_Treasury"    => Standing<TreasuryTag>.Any(em, faction),
                "Sect_MusterYard"  => Standing<MusterYardTag>.Any(em, faction),
                "Sect_AshPyre"  => Standing<AshPyreTag>.Any(em, faction),
                "Sect_Ruinworks"  => Standing<RuinworksTag>.Any(em, faction),
                "Sect_ChainAltar"  => Standing<ChainAltarTag>.Any(em, faction),
                _ => false,
            };

        /// <summary>The faction's finished, living sect building with tag
        /// <typeparamref name="T"/>, or Null.</summary>
        public static Entity StandingSectBuilding<T>(EntityManager em, Faction faction)
            where T : unmanaged, IComponentData => Standing<T>.Find(em, faction);

        /// <summary>One cached query per sect-building tag (statics in a
        /// generic class are per constructed type — see AIQueryCache).</summary>
        private static class Standing<T> where T : unmanaged, IComponentData
        {
            static readonly ComponentType[] QT =
            {
                ComponentType.ReadOnly<T>(),
                ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<Health>(),
                ComponentType.Exclude<UnderConstruction>(),
            };
            static CachedEntityQuery QC;
            static readonly StandingSet Set = new StandingSet();

            public static bool Any(EntityManager em, Faction faction) => Find(em, faction) != Entity.Null;

            public static Entity Find(EntityManager em, Faction faction)
            {
                var q = QC.Get(em, QT);
                Set.Refresh(em, q, em.GetComponentOrderVersion<T>());
                var ents = Set.Entities;
                for (int i = 0; i < ents.Count; i++)
                    if (em.GetComponentData<FactionTag>(ents[i]).Value == faction
                        && em.GetComponentData<Health>(ents[i]).Value > 0) return ents[i];
                return Entity.Null;
            }
        }

        /// <summary>
        /// Returns the level (0/1/2/3) of a sect's lever for a faction.
        /// 0 means either not adopted or lever not bought yet.
        /// </summary>
        public static byte LevelOf(
            EntityManager em, Faction faction, string sectId, SectLeverKind lever)
        {
            int idx = SectConfig.IndexOf(sectId);
            if (idx < 0) return 0;
            if (!FactionEconomy.TryGetBank(em, faction, out var bank)) return 0;
            if (!em.HasComponent<SectAdoptionState>(bank)) return 0;

            var state = em.GetComponentData<SectAdoptionState>(bank);
            byte level = state.Get(idx).LevelOf(lever);
            if (level == 0) return 0;

            // Passive gate LAST: it walks buildings, and was paid even for a
            // sect the faction never adopted. A passive is its sect
            // building's standing effect (Religion.md §3.2).
            if (lever == SectLeverKind.Passive && !PassiveLive(em, faction, sectId)) return 0;
            return level;
        }

        /// <summary>
        /// The faction's whole adoption record in one read, for systems that
        /// want every sect of a faction at once (SectUnitLeverSystem builds a
        /// faction x sect table from it once per tick instead of calling
        /// LevelOf per unit per sect). False if the faction has no bank or no
        /// adoption state.
        /// </summary>
        public static bool TryGetAdoptionState(EntityManager em, Faction faction, out SectAdoptionState state)
        {
            state = default;
            if (!FactionEconomy.TryGetBank(em, faction, out var bank)) return false;
            if (!em.HasComponent<SectAdoptionState>(bank)) return false;
            state = em.GetComponentData<SectAdoptionState>(bank);
            return true;
        }

        /// <summary>
        /// True if the faction has the sect adopted at all (any level on any lever).
        /// Cheap pre-filter for systems that want to skip the more expensive
        /// per-lever lookup on factions that haven't even adopted the sect.
        /// </summary>
        public static bool IsAdopted(EntityManager em, Faction faction, string sectId)
        {
            int idx = SectConfig.IndexOf(sectId);
            if (idx < 0) return false;
            if (!FactionEconomy.TryGetBank(em, faction, out var bank)) return false;
            if (!em.HasComponent<SectAdoptionState>(bank)) return false;

            return em.GetComponentData<SectAdoptionState>(bank).Get(idx).IsAdopted;
        }

        /// <summary>
        /// The highest level (0-3) among the faction's ADOPTED sects — the
        /// Temple's research level (decision 77): the Litharch's upgrade tiers
        /// unlock with it. 0 = no sect adopted.
        /// </summary>
        public static byte MaxAdoptedLevel(EntityManager em, Faction faction)
        {
            if (!FactionEconomy.TryGetBank(em, faction, out var bank)) return 0;
            if (!em.HasComponent<SectAdoptionState>(bank)) return 0;
            var st = em.GetComponentData<SectAdoptionState>(bank);
            byte best = 0;
            for (int i = 0; i < 12; i++)
            {
                var s = st.Get(i);
                if (!s.IsAdopted) continue;
                byte lv = s.PowerLevel < 1 ? (byte)1 : s.PowerLevel > 3 ? (byte)3 : s.PowerLevel;
                if (lv > best) best = lv;
            }
            return best;
        }

        /// <summary>
        /// The sect's POWER level (1/2/3) for this faction — what its three
        /// actives scale on. Earned by adoption timing, not bought: it counts
        /// the Temple upgrades that happened while the sect was already
        /// adopted (docs/Design/Sects.md section 3).
        ///
        /// Returns 1, not 0, for an adopted sect whose stored level is still
        /// zero. Saves written before the PowerLevel field existed load with a
        /// zero there, and a level-0 power would silently do nothing; treating
        /// it as Lv I degrades those sects rather than breaking them.
        /// </summary>
        public static byte PowerLevelOf(EntityManager em, Faction faction, string sectId)
        {
            int idx = SectConfig.IndexOf(sectId);
            if (idx < 0) return 0;
            if (!FactionEconomy.TryGetBank(em, faction, out var bank)) return 0;
            if (!em.HasComponent<SectAdoptionState>(bank)) return 0;

            var sect = em.GetComponentData<SectAdoptionState>(bank).Get(idx);
            if (!sect.IsAdopted) return 0;
            return sect.PowerLevel < 1 ? (byte)1 : sect.PowerLevel > 3 ? (byte)3 : sect.PowerLevel;
        }
    }
}
