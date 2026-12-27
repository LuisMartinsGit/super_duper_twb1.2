// RitualSystem.cs
// The clocks of the Feraldis rituals (docs/Design/Age_1_Feraldis.md, amendment
// 2026-12-20): slaves walking in, the ritual, path add-ons, refitting at home,
// the faction's Glow income, the bond that kills a unit with its building, the
// Huts' free slaves, the Blood Pool and Veilstone Mines beside the curse.
// BloodMap is main-thread managed state, hence SystemBase.

using TheWaningBorder.Buildings;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Influence;
using TheWaningBorder.Training;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Feraldis
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(BoundGlowSystem))]
    public partial class RitualSystem : SystemBase
    {
        private const float Interval = 0.5f;
        private SimCadence.Periodic _cadence;
        private EntityQuery _buildings, _great, _huts, _pools, _mines, _unsparedSlaves, _unsparedMines, _curseUnits;

        protected override void OnCreate()
        {
            var built = ComponentType.Exclude<UnderConstruction>();
            _buildings = GetEntityQuery(ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<ProductionState>(), ComponentType.ReadOnly<Health>(), built);
            _great = GetEntityQuery(ComponentType.ReadWrite<GreatUnit>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadWrite<Health>());
            _huts = GetEntityQuery(ComponentType.ReadOnly<HutTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<Health>(), built);
            _pools = GetEntityQuery(ComponentType.ReadWrite<BloodPoolState>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>(), built);
            _mines = GetEntityQuery(ComponentType.ReadOnly<VeilstoneMineTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.ReadOnly<LocalTransform>(), built);
            _curseUnits = GetEntityQuery(ComponentType.ReadOnly<BorderUnitTag>(), ComponentType.ReadWrite<Target>());
            _unsparedSlaves = GetEntityQuery(ComponentType.ReadOnly<SlaveTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.Exclude<CurseSpared>());
            _unsparedMines = GetEntityQuery(ComponentType.ReadOnly<VeilstoneMineTag>(), ComponentType.ReadOnly<FactionTag>(),
                ComponentType.Exclude<CurseSpared>());
        }

        /// <summary>The curse takes no notice of slaves or of the mines they
        /// work, sites included.</summary>
        private void Spare(EntityManager em, EntityQuery q)
        {
            if (q.IsEmptyIgnoreFilter) return;
            bool any = false;
            using var ents = q.ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
                if (FeraldisEconomy.IsFeraldis(em, em.GetComponentData<FactionTag>(e).Value))
                {
                    em.AddComponent<CurseSpared>(e);
                    any = true;
                }
            if (!any) return;

            // One that had already caught a guard's eye is let go.
            using var curse = _curseUnits.ToEntityArray(Allocator.Temp);
            foreach (var u in curse)
            {
                var t = em.GetComponentData<Target>(u).Value;
                if (t == Entity.Null || !em.HasComponent<CurseSpared>(t)) continue;
                em.SetComponentData(u, new Target { Value = Entity.Null });
                if (TransientState.Active<AttackCommand>(em, u)) TransientState.Clear<AttackCommand>(em, u);
            }
        }

        protected override void OnUpdate()
        {
            // Feraldis is not in every edition (docs/Design/Alpha_Build.md §4).
            if (!GameEdition.Allows(Cultures.Feraldis)) return;
            if (!_cadence.Due(SystemAPI.Time.DeltaTime, Interval)) return;
            CompleteDependency();
            var em = EntityManager;
            if (Rituals.Cfg.curseSparesSlaves)
            {
                Spare(em, _unsparedSlaves);
                Spare(em, _unsparedMines);
            }
            TickBuildings(em);
            TickGreatUnits(em);
            TickHuts(em);
            TickPools(em);

            using var mines = _mines.ToEntityArray(Allocator.Temp);
            foreach (var m in mines)
            {
                var f = em.GetComponentData<FactionTag>(m).Value;
                if (FeraldisEconomy.IsFeraldis(em, f)) CurseMines.Tick(em, m, f, Interval);
            }
        }

        private static bool Mine(EntityManager em, Entity e)
            => em.GetComponentData<FactionTag>(e).Value == GameSettings.LocalPlayerFaction;

        private void TickBuildings(EntityManager em)
        {
            using var ents = _buildings.ToEntityArray(Allocator.Temp);
            foreach (var b in ents)
            {
                var d = Rituals.DefOf(em, b);
                if (d == null || em.GetComponentData<Health>(b).Value <= 0) continue;
                if (!em.HasComponent<RitualHall>(b)) em.AddComponentData(b, default(RitualHall));
                var s = em.GetComponentData<RitualHall>(b);

                if (s.RankPath != 0 && (s.RankLeft -= Interval) <= 0f)
                {
                    s.Path = s.RankPath;
                    s.Rank++;
                    s.RankPath = 0;
                }
                // Its unit died in the field: the building keeps what it was and
                // waits for lives to bring it back.
                if (s.Unit != Entity.Null && !Rituals.UnitAlive(em, s))
                {
                    s.Unit = Entity.Null;
                    s.Fallen = 1;
                    s.Given = 0;
                    if (Mine(em, b)) SimSignals.NotifyError(string.Format(
                        Loc.T("{0} has fallen. Sacrifice at its building to revive it"), Loc.T(TechCatalog.Unit(d.unit).name)));
                }
                // The Second Life: the fallen unit's rune pays for the ritual, once per cooldown.
                s.SecondLife = math.max(0f, s.SecondLife - Interval);
                if (s.RebornIn > 0f && s.Unit == Entity.Null && s.Stage != RitualStage.Ritual)
                {
                    s.Stage = RitualStage.Ritual;
                    s.Left = s.RebornIn;
                    s.RebornIn = 0f;
                    if (Mine(em, b)) SimSignals.Notify(string.Format(
                        Loc.T("{0} will rise again by its rune"), Loc.T(TechCatalog.Unit(d.unit).name)));
                }
                // Blood in store pays first: whole lives out of the faction's pools.
                if (s.Stage == RitualStage.Gathering)
                {
                    int needed = Rituals.Needed(em, b, d, s);
                    s.Given += TakeFromPools(em, em.GetComponentData<FactionTag>(b).Value, needed - s.Given);
                    if (s.Given >= needed) { s.Stage = RitualStage.Ritual; s.Left = d.seconds; }
                }
                bool risen = s.Stage == RitualStage.Ritual && (s.Left -= Interval) <= 0f;
                if (risen)
                {
                    s.Stage = RitualStage.Idle;
                    s.Given = 0;
                    s.Fallen = 0;
                    s.Unit = TrainingSystem.SpawnUnit(em, b, d.unit);
                }
                s.Reserved = Rituals.Reserve(em, d, s);
                em.SetComponentData(b, s);

                if (risen)
                {
                    var g = em.GetComponentData<GreatUnit>(s.Unit);
                    g.Home = b;
                    em.SetComponentData(s.Unit, g);
                    // A unit the Second Life brought back wears the runes it fell with.
                    var worn = Rituals.Loadout(em, b);
                    worn.Utility = s.RuneUtility;
                    worn.Attack = s.RuneAttack;
                    worn.Wildcard = s.RuneWildcard;
                    em.SetComponentData(s.Unit, worn);
                    s.RuneUtility = s.RuneAttack = s.RuneWildcard = 0;
                    em.SetComponentData(b, s);
                    if (Mine(em, b)) SimSignals.Notify(string.Format(Loc.T("{0} rises"), Loc.T(TechCatalog.Unit(d.unit).name)));
                }
                else if (s.Stage == RitualStage.Gathering)
                {
                    int missing = Rituals.Needed(em, b, d, s) - s.Given - Rituals.Coming(em, b);
                    if (missing > 0) Rituals.CallSlaves(em, b, missing);
                }
            }
        }

        /// <summary>Takes up to <paramref name="want"/> whole lives out of the
        /// faction's Blood Pools; returns how many it got.</summary>
        private int TakeFromPools(EntityManager em, Faction f, int want)
        {
            int got = 0;
            if (want <= 0 || _pools.IsEmptyIgnoreFilter) return got;
            using var pools = _pools.ToEntityArray(Allocator.Temp);
            foreach (var p in pools)
            {
                if (got >= want) break;
                if (em.GetComponentData<FactionTag>(p).Value != f) continue;
                var s = em.GetComponentData<BloodPoolState>(p);
                int take = math.min(want - got, (int)(s.Stored + 0.001f));
                if (take <= 0) continue;
                s.Stored = math.max(0f, s.Stored - take);
                em.SetComponentData(p, s);
                got += take;
            }
            return got;
        }

        /// <summary>Glow a second the faction's full Blood Pools add to each of its great units.</summary>
        private float FullPoolGlow(EntityManager em, Faction f)
        {
            float glow = 0f;
            if (_pools.IsEmptyIgnoreFilter) return glow;
            using var pools = _pools.ToEntityArray(Allocator.Temp);
            foreach (var p in pools)
                if (em.GetComponentData<FactionTag>(p).Value == f && Rituals.PoolFull(em.GetComponentData<BloodPoolState>(p)))
                    glow += Rituals.Cfg.poolFullGlow;
            return glow;
        }

        /// <summary>A great unit falls with its building, earns its Glow, and is
        /// refitted and mended at home when it is not fighting.</summary>
        private void TickGreatUnits(EntityManager em)
        {
            if (_great.IsEmptyIgnoreFilter) return;
            var c = Rituals.Cfg;
            using var ents = _great.ToEntityArray(Allocator.Temp);
            foreach (var u in ents)
            {
                var hp = em.GetComponentData<Health>(u);
                if (hp.Value <= 0) continue;
                var f = em.GetComponentData<FactionTag>(u).Value;
                var g = em.GetComponentData<GreatUnit>(u);
                if (!em.Exists(g.Home) || !em.HasComponent<Health>(g.Home) || em.GetComponentData<Health>(g.Home).Value <= 0)
                {
                    if (Mine(em, u)) SimSignals.NotifyError(Loc.T("A ritual building has fallen, and its great unit with it"));
                    FeraldisSacrifice.KillOwn(em, u);
                    continue;
                }

                var ritual = Rituals.DefOfUnit(em.GetComponentData<UnitTypeId>(u).Value.ToString());
                g.Refill = (ritual?.glowRegen ?? 0f) + FullPoolGlow(em, f) + Held(f, "Feraldis_SlowBurn", "GlowRegen");
                g.GlowStore = Held(f, "Feraldis_DeepVeins", "GlowStore");
                g.BloodShare = 1f + Held(f, "Feraldis_OldThirst", "GlowFromBlood") / 100f;
                g.DrinkReach = Held(f, "Feraldis_LongReach", "DrinkReach");
                g.BurnCap = math.max(c.burnHealthCap, Held(f, "Feraldis_StubbornDead", "BurnHealth"));
                g.AtHome = (byte)(TargetGeometry.SurfaceDistXZ(em, em.GetComponentData<LocalTransform>(u).Position, g.Home)
                                  <= c.homeRadius ? 1 : 0);
                em.SetComponentData(u, g);

                var glow = em.GetComponentData<BoundGlow>(u);
                if (g.AtHome == 0 || glow.Fighting > 0f) continue;
                // The path follows the building; the runes are the unit's own.
                var wears = em.GetComponentData<BoundLoadout>(u);
                var want = Rituals.Loadout(em, g.Home);
                want.Utility = wears.Utility;
                want.Attack = wears.Attack;
                want.Wildcard = wears.Wildcard;
                if (!want.Equals(wears)) em.SetComponentData(u, want);
                int cap = math.max(1, hp.Max - (int)glow.Burned);
                if (hp.Value >= cap) continue;
                hp.Value = math.min(cap, hp.Value + (int)math.ceil(c.homeHealPerSecond * HomeMend(f) * Interval));
                em.SetComponentData(u, hp);
            }
        }

        /// <summary>A number of one of the Keep's techs once the faction holds it, else 0.</summary>
        private static float Held(Faction f, string tech, string stat)
            => FeraldisCombat.Researched(f, tech) ? TechCatalog.TechEffect(tech, stat) : 0f;

        /// <summary>How much faster great units mend at home (Bonesetters).</summary>
        internal static float HomeMend(Faction f) => 1f + Held(f, "Feraldis_Bonesetters", "HomeMend") / 100f;

        private void TickHuts(EntityManager em)
        {
            float need = FeraldisEconomy.Cfg.hutSlaveSeconds;
            if (need <= 0f || _huts.IsEmptyIgnoreFilter) return;
            int pop = TechCatalog.Unit(FeraldisEconomy.SlaveId).populationCost;
            using var born = new NativeHashMap<int, int>(8, Allocator.Temp);
            var counts = born;
            using var owned = new NativeHashMap<int, int>(8, Allocator.Temp);
            var slaves = owned;
            using var ents = _huts.ToEntityArray(Allocator.Temp);
            foreach (var hut in ents)
            {
                var f = em.GetComponentData<FactionTag>(hut).Value;
                if (em.GetComponentData<Health>(hut).Value <= 0 || !FeraldisEconomy.IsFeraldis(em, f)) continue;
                if (!em.HasComponent<HutSlaveClock>(hut)) em.AddComponentData(hut, default(HutSlaveClock));
                var clock = em.GetComponentData<HutSlaveClock>(hut);
                // At full population, or with all the slaves it may own, the clock waits at the mark.
                clock.Seconds = math.min(need, clock.Seconds + Interval);
                counts.TryGetValue((int)f, out int already);
                if (clock.Seconds >= need && !slaves.ContainsKey((int)f))
                    slaves[(int)f] = FeraldisEconomy.CountLiveOrQueued(em, f, FeraldisEconomy.SlaveId);
                if (clock.Seconds >= need && slaves[(int)f] < FeraldisEconomy.Cfg.slaveCap && TrainingSystem.HasPopulationCapacity(em, f, pop, already))
                {
                    counts[(int)f] = already + pop;
                    slaves[(int)f]++;
                    clock.Seconds = 0f;
                    TrainingSystem.SpawnUnit(em, hut, FeraldisEconomy.SlaveId);
                }
                em.SetComponentData(hut, clock);
            }
        }

        /// <summary>Draws the blood spilled around it into its store.</summary>
        private void TickPools(EntityManager em)
        {
            if (_pools.IsEmptyIgnoreFilter || !BloodMap.Ready) return;
            var c = Rituals.Cfg;
            using var pools = _pools.ToEntityArray(Allocator.Temp);
            foreach (var p in pools)
            {
                var s = em.GetComponentData<BloodPoolState>(p);
                if (s.Stored >= c.poolCapacity) continue;
                var at = em.GetComponentData<LocalTransform>(p).Position;
                s.Stored = math.min(c.poolCapacity, s.Stored
                    + BloodMap.Consume(at.x, at.z, c.poolDrawRadius, c.poolDrawShare * Interval) * c.poolLivesPerBlood);
                em.SetComponentData(p, s);
            }
        }
    }
}
