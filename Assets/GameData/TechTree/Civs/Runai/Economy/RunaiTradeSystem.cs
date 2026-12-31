// RunaiTradeSystem.cs
// The Runai caravans (docs/Design/Age_1_Runai.md §3, decision 154).
//
//   * Thessara's Crossing keeps ONE FLEET (RunaiFleetSlot on the faction's bank
//     entity). Each caravan carries one good, chosen by the player, between the
//     Crossing and one post, is loaded at both ends and is paid when it arrives:
//     by the length of the road (RunaiFleet.Pay). While the Crossing is down the
//     Fortress is its home.
//   * Every caravan has its own squad: RunaiTradeSystem.Escorts.cs. The Call makes
//     it the player's for a while.
//   * The driving, the shots of Wagon Archers and Hunker Down:
//     RunaiTradeSystem.Caravans.cs. The rules a panel or the computer player asks
//     for too: RunaiFleet.cs.
//
// Lockstep: every decision reads simulation state only, and wherever the first of
// several wins or something new is made for each, they are walked by network number
// (StableOrder: a save changes the order in memory).
//
// STAGGERED BY FACTION (2026-10-15 perf). Each faction has its OWN tickSeconds
// clock, phased k/8 of a period apart at match start, and a pass works one
// faction whose clock fired: its fleet, its soldiers, its sites. Every rule a
// caravan or soldier reads is its own faction's, so nothing is lost by it.

using System.Collections.Generic;
using TheWaningBorder.Abilities;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Settings;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Runai
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class RunaiTradeSystem : SystemBase
    {
        private static RunaiTradeSystemConfig _cfg;
        public static RunaiTradeSystemConfig Cfg =>
            _cfg != null ? _cfg : (_cfg = ComponentConfig.Require<RunaiTradeSystemConfig>());

        // ── queries ────────────────────────────────────────────────────

        /// <summary>Who may have The Call (§8.1): heroes and the Caravan Master.</summary>
        private EntityQuery _callers;

        static readonly ComponentType[] QT_Caravans =
        {
            ComponentType.ReadWrite<RunaiCaravan>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Caravans;

        static readonly ComponentType[] QT_Escorts =
        {
            ComponentType.ReadWrite<RunaiEscort>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Escorts;

        static readonly ComponentType[] QT_Masters =
        {
            ComponentType.ReadOnly<CaravanMasterTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Masters;

        static readonly ComponentType[] QT_Waystations =
        {
            ComponentType.ReadOnly<HutTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
            ComponentType.Exclude<GathererHutTag>(), ComponentType.Exclude<UnderConstruction>(),
        };
        static CachedEntityQuery QC_Waystations;

        // ── lookups for the per-entity passes ──────────────────────────
        // Refreshed after every structural change (spawns), so a lookup never
        // outlives one; what a pass wants to add or remove waits until its end.
        private ComponentLookup<Health> _lkHealth;
        private ComponentLookup<RunaiCaravan> _lkCaravan;
        private ComponentLookup<RunaiEscort> _lkEscort;
        private ComponentLookup<DesiredDestination> _lkDD;
        private ComponentLookup<MoveSpeed> _lkSpeed;
        private ComponentLookup<FormationSpeedOverride> _lkPace;
        private ComponentLookup<SpellBuff> _lkBuff;
        private ComponentLookup<Target> _lkTarget;
        private ComponentLookup<LastAttackerEntity> _lkAttacker;
        private ComponentLookup<LocalTransform> _lkXf;
        private ComponentLookup<BuildingSize> _lkSize;
        private ComponentLookup<Radius> _lkRadius;

        protected override void OnCreate()
        {
            base.OnCreate();
            _callers = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>() },
                Any = new[] { ComponentType.ReadOnly<HeroLevel>(), ComponentType.ReadOnly<CaravanMasterTag>() },
            });
            _lkHealth   = GetComponentLookup<Health>();
            _lkCaravan  = GetComponentLookup<RunaiCaravan>();
            _lkEscort   = GetComponentLookup<RunaiEscort>();
            _lkDD       = GetComponentLookup<DesiredDestination>();
            _lkSpeed    = GetComponentLookup<MoveSpeed>();
            _lkPace     = GetComponentLookup<FormationSpeedOverride>();
            _lkBuff     = GetComponentLookup<SpellBuff>();
            _lkTarget   = GetComponentLookup<Target>();
            _lkAttacker = GetComponentLookup<LastAttackerEntity>(true);
            _lkXf       = GetComponentLookup<LocalTransform>(true);
            _lkSize     = GetComponentLookup<BuildingSize>(true);
            _lkRadius   = GetComponentLookup<Radius>(true);
        }

        private void RefreshLookups()
        {
            CompleteDependency();
            _lkHealth.Update(this); _lkCaravan.Update(this); _lkEscort.Update(this);
            _lkDD.Update(this); _lkSpeed.Update(this); _lkPace.Update(this);
            _lkBuff.Update(this); _lkTarget.Update(this); _lkAttacker.Update(this);
            _lkXf.Update(this); _lkSize.Update(this); _lkRadius.Update(this);
        }

        // ── the clocks ─────────────────────────────────────────────────

        // Per-faction trade clocks (player factions 0..7) — see the header.
        private const int ClockFactions = 8;
        private readonly float[] _clockAcc = new float[ClockFactions];
        private readonly float[] _clockStep = new float[ClockFactions];
        private readonly bool[] _due = new bool[ClockFactions];
        private int _clockEpoch = -1;
        private SimCadence.Periodic _callTick;
        private SimCadence.Periodic _logTick;

        // ── research and culture ───────────────────────────────────────

        /// <summary>Each faction's completed culture, read once per update.</summary>
        private static readonly byte[] _cultureOf = new byte[32];

        private static bool IsRunaiNow(Faction f)
        {
            int i = (int)f;
            return i >= 0 && i < _cultureOf.Length && _cultureOf[i] == Cultures.Runai;
        }

        /// <summary>True when the faction has COMPLETED its age-up into Runai.</summary>
        public static bool IsRunai(EntityManager em, Faction f)
            => CultureConfig.GetCompletedCulture(em, f) == Cultures.Runai;

        public static bool Researched(Faction f, string tech)
        {
            var r = FactionResearchState.Instance;
            return r != null && r.HasResearched(f, tech);
        }

        /// <summary>The research a pass asks about for every caravan, read once for it.</summary>
        private struct Flags { public bool WagonArchers, HunkerDown; public float Wheels, Load; public byte CurseTier; }
        private Flags _flags;

        // ── footprint geometry: arrive NEAR a building, never inside ───

        private float HalfExtent(Entity building)
        {
            if (_lkSize.TryGetComponent(building, out var s))
                return math.max(s.Width, s.Height) * BuildGrid.CellSize * 0.5f;
            return _lkRadius.TryGetComponent(building, out var r) ? r.Value : 2f;
        }

        /// <summary>The point just outside the footprint nearest <paramref name="from"/>,
        /// where a caravan stands to be loaded.</summary>
        private float3 ApproachPoint(Entity building, float3 from)
        {
            float3 c = _lkXf[building].Position;
            float h = HalfExtent(building) + math.max(0.5f, Cfg.arriveSlack * 0.5f);
            float3 d = from - c; d.y = 0f;
            float m = math.max(math.abs(d.x), math.abs(d.z));
            if (m < 0.01f) d = new float3(1f, 0f, 0f); else d /= m;    // onto the unit square
            return new float3(c.x + d.x * h, c.y, c.z + d.z * h);
        }

        private float DistanceToFootprint(float3 p, Entity building)
        {
            var c = _lkXf[building].Position;
            float h = HalfExtent(building);
            float dx = math.max(0f, math.abs(p.x - c.x) - h);
            float dz = math.max(0f, math.abs(p.z - c.z) - h);
            return math.sqrt(dx * dx + dz * dz);
        }

        private static bool Standable(float3 p)
        {
            var cell = TheWaningBorder.Navigation.NavGridQuery.WorldToCellInt2(p);
            return cell.x == int.MinValue || TheWaningBorder.Navigation.NavGridQuery.IsCellPassable(cell);
        }

        /// <summary>A place beside a building where something new can stand: round it by
        /// the golden angle, the first one that is free ground.</summary>
        private float3 PlaceBeside(Entity building, int ordinal)
        {
            var c = _lkXf[building].Position;
            float3 p = c;
            for (int k = 0; k < 16; k++)
            {
                float a = (ordinal + k) * 2.39996f;
                p = ApproachPoint(building, c + new float3(math.cos(a), 0f, math.sin(a)) * 10f);
                if (Standable(p)) break;
            }
            p.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(p.x, p.z);
            return p;
        }

        // ═════════════════════════════ the tick ═════════════════════════════

        private readonly List<float2> _waystations = new();
        private readonly List<float2> _masters = new();
        private readonly List<RunaiFleetSlot> _slots = new();
        private readonly List<Entity> _posts = new();

        protected override void OnUpdate()
        {
            var em = EntityManager;
            float dt = SystemAPI.Time.DeltaTime;
            CultureConfig.GetCompletedCultures(em, _cultureOf);

            if (_callTick.Due(dt, 1f)) GrantTheCall(em);
            if (_logTick.Due(dt, 60f)) LogTrade(em);

            // Per-faction clocks, reset-style (as DueStep), phased k/8 apart.
            float interval = math.max(0.05f, Cfg.tickSeconds);
            if (_clockEpoch != SimCadence.Epoch)
            {
                _clockEpoch = SimCadence.Epoch;
                for (int f = 0; f < ClockFactions; f++) _clockAcc[f] = interval * f / ClockFactions;
            }
            bool anyDue = false;
            for (int f = 0; f < ClockFactions; f++)
            {
                _clockAcc[f] += dt;
                _due[f] = false;
                if (_clockAcc[f] < interval) continue;
                _clockStep[f] = _clockAcc[f];
                _clockAcc[f] = 0f;
                _due[f] = true;
                anyDue = true;
            }
            if (!anyDue) return;

            for (int f = 0; f < ClockFactions; f++)
                if (_due[f]) FleetPass(em, (Faction)f, _clockStep[f]);
        }

        /// <summary>One faction's caravans and soldiers.</summary>
        private void FleetPass(EntityManager em, Faction f, float step)
        {
            if (!FactionEconomy.TryGetBank(em, f, out var bank)) return;
            bool runai = IsRunaiNow(f);
            if (!em.HasBuffer<RunaiFleetSlot>(bank))
            {
                if (!runai) return;
                em.AddBuffer<RunaiFleetSlot>(bank);
            }
            _slots.Clear();
            {
                var buf = em.GetBuffer<RunaiFleetSlot>(bank, true);
                for (int i = 0; i < buf.Length; i++) _slots.Add(buf[i]);
            }
            var home = RunaiFleet.HomeOf(em, f);
            RunaiFleet.PostsOf(em, f, _posts);
            _flags = new Flags
            {
                WagonArchers = Researched(f, "Runai_WagonArchers"), HunkerDown = Researched(f, "Runai_HunkerDown"),
                Wheels = RunaiFleet.WheelsMultiplier(f), Load = RunaiFleet.LoadMultiplier(f), CurseTier = RunaiVeil.TierOf(f),
            };
            RefreshLookups();

            // The fleet has its size, and every lost wagon a successor.
            if (runai) for (int want = RunaiFleet.Size(f); _slots.Count < want;) _slots.Add(default);
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                if (s.Good == CaravanGood.None) s.Good = RunaiFleet.AutoGood(_slots, i);
                if (s.Caravan != Entity.Null && !RunaiFleet.IsCaravan(em, s.Caravan))
                {
                    s.Caravan = Entity.Null;
                    s.Timer = Cfg.respawnSeconds;
                    if (f == GameSettings.LocalPlayerFaction)
                        SimSignals.Notify(TheWaningBorder.Core.Localization.Loc.T("A caravan is lost. Another one is made ready."));
                }
                if (s.Caravan == Entity.Null && runai)
                {
                    s.Timer = math.max(0f, s.Timer - step);
                    if (s.Timer <= 0f && home != Entity.Null) s.Caravan = SpawnCaravan(em, f, home, i);
                }
                _slots[i] = s;
            }

            GatherSquads(em, f);
            for (int i = 0; i < _slots.Count; i++) FillSquad(em, f, i, home);

            CollectSites(em, f);
            GatherFoes(em, f);
            for (int i = 0; i < _slots.Count; i++)
            {
                bool fights = TickSquad(em, i, _slots[i].Caravan, home, step);
                if (_slots[i].Caravan != Entity.Null) TickCaravan(em, f, i, home, fights, step);
            }
            ApplyDeferred(em, f);

            var back = em.GetBuffer<RunaiFleetSlot>(bank);
            back.ResizeUninitialized(_slots.Count);
            for (int i = 0; i < _slots.Count; i++) back[i] = _slots[i];
        }

        private void CollectSites(EntityManager em, Faction f)
        {
            _waystations.Clear(); _masters.Clear();
            if (IsRunaiNow(f)) Places(QC_Waystations.Get(em, QT_Waystations), f, _waystations);
            Places(QC_Masters.Get(em, QT_Masters), f, _masters);
        }

        private static void Places(EntityQuery q, Faction f, List<float2> into)
        {
            if (q.IsEmptyIgnoreFilter) return;
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < facs.Length; i++)
                if (facs[i].Value == f && hps[i].Value > 0) into.Add(xfs[i].Position.xz);
        }

        private static bool Near(List<float2> places, float2 p, float radius)
        {
            for (int i = 0; i < places.Count; i++)
                if (math.distancesq(places[i], p) <= radius * radius) return true;
            return false;
        }

        // ── making new ones ────────────────────────────────────────────

        private Entity SpawnCaravan(EntityManager em, Faction f, Entity home, int slot)
        {
            var e = UnitFactory.Create(em, RunaiCaravanUnit.Id, PlaceBeside(home, slot), f);
            var c = em.GetComponentData<RunaiCaravan>(e);
            c.Slot = slot;
            c.Leg = CaravanLeg.Loading;
            c.Outbound = 1;
            c.BaseSpeed = em.GetComponentData<MoveSpeed>(e).Value;
            c.LastHp = em.GetComponentData<Health>(e).Value;
            c.Heading = new float2(0f, 1f);
            em.SetComponentData(e, c);
            RefreshLookups();
            return e;
        }

        /// <summary>Once a minute, per Runai faction: its caravans, what they carry and
        /// what they do. Observation only — recorded matches read it.</summary>
        private static void LogTrade(EntityManager em)
        {
            for (int fi = 0; fi < ClockFactions; fi++)
            {
                var f = (Faction)fi;
                if (!IsRunaiNow(f) || !RunaiFleet.TryGetSlots(em, f, out var slots)) continue;
                var sb = new System.Text.StringBuilder();
                int out_ = 0, load = 0, drive = 0, soldiers = 0;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (!RunaiFleet.TryDescribe(em, slots[i].Caravan, out var card)) { out_++; continue; }
                    if (card.Loading) load++; else drive++;
                    soldiers += card.Soldiers;
                    var p = em.GetComponentData<LocalTransform>(slots[i].Caravan).Position;
                    sb.Append($" [{card.Good} {card.Road:F0}m pays {card.Pays} {(card.Outbound ? "out" : "home")} @{p.x:F0},{p.z:F0} men {card.Soldiers}/{card.Squad}]");
                }
                RunaiFleet.ExpectedPerMinute(em, f, out float s, out float ir, out float v);
                UnityEngine.Debug.Log($"[RunaiTrade] {f}: caravans loading {load} driving {drive} lost {out_} soldiers {soldiers}"
                                      + $" a minute {s:F0}/{ir:F0}/{v:F0} |{sb}");
            }
        }

        /// <summary>The Call (§8.1) on every hero of an aged-up Runai faction and on the
        /// Caravan Master. Granted, not authored on the hero SOs: a hero of a sect can
        /// serve any culture.</summary>
        private void GrantTheCall(EntityManager em)
        {
            int idx = AbilityCatalog.IndexOf("The Call");
            if (idx < 0 || _callers.IsEmptyIgnoreFilter) return;
            using var ents = _callers.ToEntityArray(Allocator.Temp);
            using var facs = _callers.ToComponentDataArray<FactionTag>(Allocator.Temp);
            var add = new NativeList<Entity>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (!IsRunaiNow(facs[i].Value)) continue;   // the cheapest test first
                if (em.HasComponent<UnitAbilities>(ents[i]) && em.GetComponentData<UnitAbilities>(ents[i]).Has(idx)) continue;
                add.Add(ents[i]);
            }
            StableOrder.Sort(em, add);
            for (int i = 0; i < add.Length; i++) AbilityAssignment.AddAbility(em, add[i], idx);
            add.Dispose();
        }
    }
}
