// SimpleAISystem.Queries.cs
// Shared entity-query helpers: counts, lookups, classification predicates.
// Partial of SimpleAISystem.cs -- split 2026-08-12 for readability.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Data;
using TheWaningBorder.Data.AI;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.World.FogOfWar;
using TheWaningBorder.World.Terrain;
using UnityEngine;

namespace TheWaningBorder.AI
{
    public partial class SimpleAISystem : SystemBase
    {
        #region Cached queries

        // CreateEntityQuery registers a new query with the world on EVERY
        // call; these run per think tick. See Core/CachedEntityQuery.cs.

        static readonly ComponentType[] QT_HallTagFactionTagFactionProgress =
        {
            ComponentType.ReadOnly<HallTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<FactionProgress>(),
        };
        static CachedEntityQuery QC_HallTagFactionTagFactionProgress;

        static readonly ComponentType[] QT_BuildingTagFactionTagUnderConstruction =
        {
            ComponentType.ReadOnly<BuildingTag>(),
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<UnderConstruction>(),
        };
        static CachedEntityQuery QC_BuildingTagFactionTagUnderConstruction;

        static readonly ComponentType[] QT_FactionTagProductionQueueItem =
        {
            ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<ProductionQueueItem>(),
        };
        static CachedEntityQuery QC_FactionTagProductionQueueItem;

        static readonly ComponentType[] QT_AIBrainFactionTag =
        {
            ComponentType.ReadOnly<AIBrain>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_AIBrainFactionTag;

        #endregion

        // ─────────────────────────────────────────────────────────────────
        // THINK-SCOPED MEMO (2026-09-25 AI perf pass)
        //
        // One think asked the same questions over and over — CountAliveMilitary
        // ~8 times, CountAliveWorkers 4, the building counts once per goal —
        // and each answer was a full copy of every unit or building out of the
        // world. The answers cannot change inside a think except through this
        // brain's own orders, so they are memoised against a STAMP that is
        // bumped when a think starts and again after every world-changing
        // order the brain issues (place / train / research / age-up). A memo
        // therefore never outlives the state it describes.
        //
        // Host-only, single-threaded, per-brain: the faction is part of every
        // key, so two brains never share an answer.
        // ─────────────────────────────────────────────────────────────────

        private struct IntMemo { public int Stamp; public Faction F; public int Value; }

        /// <summary>Bumped per think and per issued order. Starts at 1 so a
        /// default (Stamp 0) memo never matches.</summary>
        private static int _memoStamp = 1;

        /// <summary>Bumped per think only — for answers that depend on the
        /// ROSTER (who is alive, which trainers stand) rather than on queues
        /// or the bank.</summary>
        private static int _thinkStamp = 1;

        private static void BeginThinkMemo() { _memoStamp++; _thinkStamp++; }

        /// <summary>Call after any order that changes buildings, queues or
        /// the bank — every memoised answer is recomputed on next ask.</summary>
        private static void InvalidateThinkMemo() => _memoStamp++;

        private static bool MemoHit(ref IntMemo m, Faction f, out int v)
        {
            if (m.Stamp == _memoStamp && m.F == f) { v = m.Value; return true; }
            v = 0;
            return false;
        }

        private static int MemoSet(ref IntMemo m, Faction f, int v)
        {
            m.Stamp = _memoStamp; m.F = f; m.Value = v;
            return v;
        }

        private static IntMemo _mAliveMilitary, _mAliveWorkers, _mUnderConstruction;

        /// <summary>Per-tag memo slots (statics in a generic class are
        /// per-T, the AIQueryCache pattern).</summary>
        private static class TagMemo<T> where T : unmanaged, IComponentData
        {
            public static IntMemo Count, Finished, UnderConstruction, Saturated;
            public static int FirstStamp; public static Faction FirstF; public static Entity First;
        }

        /// <summary>UnitFactory.GetUnitClass by FixedString id, so the queue
        /// walk does not allocate a string per slot.</summary>
        private static readonly System.Collections.Generic.Dictionary<FixedString64Bytes, UnitClass>
            _classById = new System.Collections.Generic.Dictionary<FixedString64Bytes, UnitClass>();

        private static UnitClass ClassOf(in FixedString64Bytes id)
        {
            if (!_classById.TryGetValue(id, out var c))
                _classById[id] = c = UnitFactory.GetUnitClass(id.ToString());
            return c;
        }

        /// <summary>A unit id's population cost from its SO (at least 1), cached
        /// so the queue walk does not allocate a string per slot.</summary>
        private static readonly System.Collections.Generic.Dictionary<FixedString64Bytes, int>
            _popById = new System.Collections.Generic.Dictionary<FixedString64Bytes, int>();

        private static int PopulationOfId(in FixedString64Bytes id)
        {
            if (!_popById.TryGetValue(id, out int p))
            {
                p = TechCatalog.TryGetUnit(id.ToString(), out var def) && def != null
                    ? math.max(1, def.populationCost) : 1;
                _popById[id] = p;
            }
            return p;
        }

        /// <summary>The population these units take (decision 115): what an
        /// army, a wave and their bars are measured in.</summary>
        private static int PopulationOf(EntityManager em, System.Collections.Generic.List<Entity> units)
        {
            int pop = 0;
            for (int i = 0; i < units.Count; i++)
                pop += em.HasComponent<PopulationCost>(units[i])
                    ? math.max(1, em.GetComponentData<PopulationCost>(units[i]).Amount) : 1;
            return pop;
        }

        /// <summary>Least-queued completed trainer of the given tag — this is
        /// what makes multiple Barracks/Ranges train in PARALLEL (the old
        /// first-found lookup funneled every order into one building's
        /// 5-slot queue no matter how many stood idle).</summary>
        private static Entity FindLeastBusyTrainer<T>(EntityManager em, Faction faction)
            where T : unmanaged, IComponentData
        {
            var q = AIQueryCache.TagFaction<T>(em);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);

            Entity best = Entity.Null;
            int bestQueue = int.MaxValue;
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                if (em.HasComponent<UnderConstruction>(ents[i])) continue;
                if (!em.HasBuffer<ProductionQueueItem>(ents[i])) continue;
                // Whole queue, not just the units in it: a research ahead of
                // the next unit delays it exactly as another unit would.
                int len = em.GetBuffer<ProductionQueueItem>(ents[i]).Length;
                if (len < bestQueue) { bestQueue = len; best = ents[i]; }
            }
            return best;
        }

        /// <summary>The faction's completed culture (from its Hall's
        /// FactionProgress) — Cultures.None while still Age 0 or mid
        /// age-up research.</summary>
        private static byte FactionCultureOf(EntityManager em, Faction faction)
        {
            return CultureConfig.GetCompletedCulture(em, faction);
        }

        /// <summary>Under-construction foundations of a tag — the "in
        /// flight" count for pipeline-style building (Gatherer's Huts).</summary>
        private static int CountFactionBuildingsUnderConstruction<T>(EntityManager em, Faction faction)
            where T : unmanaged, IComponentData
        {
            if (MemoHit(ref TagMemo<T>.UnderConstruction, faction, out int memo)) return memo;
            return MemoSet(ref TagMemo<T>.UnderConstruction, faction, CountUnderConstructionLive<T>(em, faction));
        }

        private static int CountUnderConstructionLive<T>(EntityManager em, Faction faction)
            where T : unmanaged, IComponentData
        {
            var q = AIQueryCache.TagFactionUnderConstruction<T>(em);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            // Plans are sites that have not broken ground (Planned_Buildings.md).
            int n = TheWaningBorder.Entities.PlannedBuildings.CountOf(em, faction, TheWaningBorder.Entities.PlannedBuildings.IdsFor<T>());
            for (int i = 0; i < facs.Length; i++)
                if (facs[i].Value == faction) n++;
            return n;
        }

        /// <summary>Every open construction site this faction has, of any
        /// kind. The build gate caps concurrent sites against the crew size:
        /// workers only build, so the number of them IS how many foundations
        /// can be worked at once.</summary>
        private static int CountFactionBuildingsUnderConstruction(EntityManager em, Faction faction)
        {
            if (MemoHit(ref _mUnderConstruction, faction, out int memo)) return memo;
            var q = QC_BuildingTagFactionTagUnderConstruction.Get(em, QT_BuildingTagFactionTagUnderConstruction);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            int n = TheWaningBorder.Entities.PlannedBuildings.CountAll(em, faction);
            for (int i = 0; i < facs.Length; i++)
                if (facs[i].Value == faction) n++;
            return MemoSet(ref _mUnderConstruction, faction, n);
        }

        /// <summary>Faction buildings of a tag, INCLUDING under-construction
        /// foundations — growth targets must count them or the maintenance
        /// loop re-places the same building every tick until one finishes.</summary>
        private static int CountFactionBuildings<T>(EntityManager em, Faction faction)
            where T : unmanaged, IComponentData
        {
            if (MemoHit(ref TagMemo<T>.Count, faction, out int memo)) return memo;
            var q = AIQueryCache.TagFaction<T>(em);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            int n = TheWaningBorder.Entities.PlannedBuildings.CountOf(em, faction, TheWaningBorder.Entities.PlannedBuildings.IdsFor<T>());
            for (int i = 0; i < facs.Length; i++)
                if (facs[i].Value == faction) n++;
            return MemoSet(ref TagMemo<T>.Count, faction, n);
        }

        static readonly ComponentType[] QT_DepletedHuts =
        {
            ComponentType.ReadOnly<DepletedHutTag>(),
            ComponentType.ReadOnly<FactionTag>(),
        };
        static CachedEntityQuery QC_DepletedHuts;

        /// <summary>The faction's Gatherer's Huts that still WORK a supply
        /// node (sites and plans included): every hut minus the depleted ones,
        /// whose node collapsed under them (Territory_Claims.md § 11.3,
        /// 2026-10-19; decision 56). A depleted hut keeps standing, but it is
        /// not a working extractor, so it must not fill the hut cap and stop
        /// the AI founding huts on fresh nodes.</summary>
        private static int CountWorkingHuts(EntityManager em, Faction faction)
        {
            int n = CountFactionBuildings<GathererHutTag>(em, faction);
            var q = QC_DepletedHuts.Get(em, QT_DepletedHuts);
            if (q.IsEmptyIgnoreFilter) return n;
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            for (int i = 0; i < facs.Length; i++)
                if (facs[i].Value == faction) n--;
            return math.max(0, n);
        }

        /// <summary>How many finished trainers of this kind the faction has,
        /// and whether EVERY one of them has a full production queue.
        ///
        /// A FULL QUEUE IS A BUILD ORDER (2026-09-12, Game_AI.md 6c). This is
        /// the signal that a production line, not the wallet, is what caps the
        /// army: if every Barracks is backed up, the answer is another
        /// Barracks. Under-construction buildings are deliberately EXCLUDED
        /// from the saturation test (a foundation has no queue to fill and
        /// would read as "not saturated" forever) but the caller still counts
        /// them toward what it has, so the target does not re-order a
        /// building already on its way up.</summary>
        private static bool LineSaturated<T>(EntityManager em, Faction faction)
            where T : unmanaged, IComponentData
        {
            if (MemoHit(ref TagMemo<T>.Saturated, faction, out int memo)) return memo != 0;
            return MemoSet(ref TagMemo<T>.Saturated, faction,
                LineSaturatedLive<T>(em, faction) ? 1 : 0) != 0;
        }

        private static bool LineSaturatedLive<T>(EntityManager em, Faction faction)
            where T : unmanaged, IComponentData
        {
            var q = AIQueryCache.TagFaction<T>(em);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            int finished = 0;
            for (int i = 0; i < facs.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                if (em.HasComponent<UnderConstruction>(ents[i])) continue;
                finished++;
                // The tier's queue depth is its cap (Game_AI.md § 5h).
                if (!AtQueueCap(em, faction, ents[i]))
                    return false;      // one idle slot anywhere: not the cap
            }
            return finished > 0;
        }

        /// <summary>Is THIS building id's production line saturated? The id
        /// form of LineSaturated, for the two gates that see a string rather
        /// than a tag: the savings hold and the budget reservation. A line
        /// whose every trainer is backed up is an essential purchase -- the
        /// army is capped by it, and saving up must never starve the thing
        /// the saving is for (Game_AI.md 6c).</summary>
        private static bool ProductionLineSaturated(
            EntityManager em, Faction faction, string buildingId)
        {
            switch (buildingId)
            {
                case "Barracks":               return LineSaturated<BarracksTag>(em, faction);
                case "ArcheryRange":           return LineSaturated<ArcheryRangeTag>(em, faction);
                case "Alanthor_RoyalStable":   return LineSaturated<RoyalStableTag>(em, faction);
                case "Feraldis_HallOfAxes":    return LineSaturated<HallOfAxesTag>(em, faction);
                case "Feraldis_Pasture":       return LineSaturated<PastureTag>(em, faction);
                case "Feraldis_SiegeYard":     return LineSaturated<FerSiegeYardTag>(em, faction);
                case "Alanthor_SiegeYard":     return LineSaturated<SiegeYardTag>(em, faction);
                default:                       return false;
            }
        }

        /// <summary>Finished military trainers the faction owns, across every
        /// line. Sizes how many training orders may be issued in one think
        /// tick, so a faction that raised twelve Barracks can actually fill
        /// twelve queues (Game_AI.md 6c).</summary>
        private static int CountMilitaryTrainers(EntityManager em, Faction faction)
        {
            int n = 0;
            n += CountFinished<BarracksTag>(em, faction);
            n += CountFinished<ArcheryRangeTag>(em, faction);
            n += CountFinished<RoyalStableTag>(em, faction);
            n += CountFinished<SiegeYardTag>(em, faction);
            return n;
        }

        private static int CountFinished<T>(EntityManager em, Faction faction)
            where T : unmanaged, IComponentData
        {
            if (MemoHit(ref TagMemo<T>.Finished, faction, out int memo)) return memo;
            return MemoSet(ref TagMemo<T>.Finished, faction, CountFinishedLive<T>(em, faction));
        }

        private static int CountFinishedLive<T>(EntityManager em, Faction faction)
            where T : unmanaged, IComponentData
        {
            var q = AIQueryCache.TagFaction<T>(em);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < facs.Length; i++)
                if (facs[i].Value == faction && !em.HasComponent<UnderConstruction>(ents[i])) n++;
            return n;
        }

        private static bool TrainsUnit(EntityManager em, string buildingId, string unitId)
        {
            if (!TechCatalog.TryGetBuilding(buildingId, out var def) || def?.trains == null) return false;
            for (int i = 0; i < def.trains.Length; i++)
                if (def.trains[i] == unitId) return true;
            return false;
        }
        /// <summary>First faction building of the tag type that can accept a
        /// research order right now: completed, carries a ProductionQueueItem
        /// buffer, and its combined production queue has room.</summary>
        private static Entity FindResearchHost<TTag>(EntityManager em, Faction faction)
            where TTag : unmanaged, IComponentData
        {
            var query = AIQueryCache.TagFactionResearchQueue<TTag>(em);
            using var ents = query.ToEntityArray(Allocator.Temp);
            using var facs = query.ToComponentDataArray<FactionTag>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                if (em.HasComponent<UnderConstruction>(ents[i])) continue;
                if (TheWaningBorder.Core.Commands.CommandRouter.IsProductionQueueFull(em, ents[i])) continue;
                return ents[i];
            }
            return Entity.Null;
        }
        /// <summary>
        /// Count military units of <paramref name="faction"/>: combat-class
        /// UnitTag, battalion leader OR loose unit (skip members so a 4-man
        /// battalion still counts as 1 toward DesiredMilitary, matching the
        /// "1 Train step = 1 entry" bookkeeping).
        /// </summary>
        private static int CountAliveMilitary(EntityManager em, Faction faction)
        {
            if (MemoHit(ref _mAliveMilitary, faction, out int memo)) return memo;
            return MemoSet(ref _mAliveMilitary, faction, CountAliveMilitaryLive(em, faction));
        }

        private static int CountAliveMilitaryLive(EntityManager em, Faction faction)
        {
            var q = QC_UnitTagFactionTag.Get(em, QT_UnitTagFactionTag);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var tags = q.ToComponentDataArray<UnitTag>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);

            int n = 0;
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                if (!IsCombatClass(tags[i].Class)) continue;

                // FREE BODIES DO NOT COUNT AS AN ARMY. Conscripted Feraldis
                // Workers and Raider-Camp Plunderers are both combat-class
                // UnitTags, so they satisfied this floor and the AI stopped
                // training real soldiers entirely: the 2026-08-06 match had a
                // Feraldis AI finish on 18,629 supplies, 5,499 veilstone and
                // military 0, having trained ZERO units in 32 minutes while
                // recycling conscripted workers 38 times.
                //
                // They are still real fighters on the map — they just must not
                // be mistaken for the standing army the floor is sizing.
                if (em.HasComponent<ConscriptedTag>(ents[i])) continue;
                if (em.HasComponent<PlundererTag>(ents[i])) continue;
                // THE THIRD FREE BODY, missed when the other two were fixed.
                // Feraldis Houses spawn Raiders on construction AND on every
                // upgrade (BuildingConstructionSystem / BuildingUpgradeSystem
                // → FeraldisRaider.CreateUncontrolled). They are combat-class
                // UnitTags that nobody trained and nobody can command
                // (NotControllableTag), and they were satisfying this floor.
                //
                // Measured 2026-08-07, 46-minute match: the Feraldis AI
                // trained 7 Workers, 1 Scout and 10 Iconoclasts — and ZERO
                // combat units — while logging "floor blocked" exactly ONCE.
                // It was never blocked; the House raiders kept telling it the
                // army was already big enough. Its military went 5 → 6 → 4 →
                // 4 → 0 while the Alanthor AI on the same map climbed to 25.
                //
                // A raider is a real fighter on the map. It is just not the
                // standing army this floor is sizing, and it cannot be sent
                // anywhere, so it must not suppress recruitment.
                if (em.HasComponent<FeraldisRaiderTag>(ents[i])) continue;
                // THE FOURTH: a Runai caravan's escort (Age_1_Runai.md § 4) takes
                // no population, is never trained and goes back to its wagon. A
                // computer Runai with ten caravans counted 461 soldiers at 59
                // population, and stopped training for the rest of the match.
                if (em.HasComponent<RunaiEscort>(ents[i])) continue;
                // Nor is the culture ritualist a soldier: counting the
                // Scholar/Acolyte/Corruptor here would let a single 300-supply
                // caster satisfy part of the army floor.
                if (IsVerbUnit(em, ents[i])) continue;
                // THE ARMY IS COUNTED IN POPULATION (decision 115): a Catapult
                // is five of the army, a Spearman one - the same unit the
                // population cap, the army target and the wave bar are in.
                n += em.HasComponent<PopulationCost>(ents[i])
                    ? math.max(1, em.GetComponentData<PopulationCost>(ents[i]).Amount) : 1;
            }
            return n;
        }

        /// <summary>The largest army, in population, this faction could ever
        /// house (decision 115): its absolute population ceiling less the
        /// population its workers, support units and everything else that is
        /// not army already take. The army target is never above it.</summary>
        private static int HousableArmyPopulation(EntityManager em, Faction faction)
        {
            int ceiling = TheWaningBorder.Economy.FactionPopulation.AbsoluteMaxFor(faction);
            PopulationHelper.TryGetFactionPopulation(faction, out int used, out _);
            int notArmy = math.max(0, used - CountAliveMilitary(em, faction));
            return math.max(1, ceiling - notArmy);
        }

        /// <summary>
        /// Living workers. Counts CanBuild, NOT WorkerTag: Feraldis Workers
        /// have the mining half stripped at age-up, so a WorkerTag count read
        /// zero for them forever and the worker floor retrained endlessly —
        /// the 2026-08-05 match ended with a yard full of idle Feraldis
        /// workers and no army.
        /// </summary>
        private static int CountAliveWorkers(EntityManager em, Faction faction)
        {
            if (MemoHit(ref _mAliveWorkers, faction, out int memo)) return memo;
            var q = QC_CanBuildFactionTag.Get(em, QT_CanBuildFactionTag);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                // A conscripted Feraldis Worker is a soldier now, not a
                // worker — counting it kept the floor "satisfied" by troops
                // out on the map, so a faction that sent everyone to war
                // never rebuilt its build crew. Excluding them makes the
                // floor maintain exactly WorkerFloorFor() real workers.
                if (em.HasComponent<ConscriptedTag>(ents[i])) continue;
                n++;
            }
            return MemoSet(ref _mAliveWorkers, faction, n);
        }
        /// <summary>
        /// Count items in this faction's training queues that match either the
        /// combat-class predicate or the worker predicate. Either flag may be
        /// set; both unset returns 0. Avoids walking the queues twice for
        /// callers that need both counts.
        /// </summary>
        private static int CountQueuedByPredicate(
            EntityManager em, Faction faction, bool isCombat = false, bool isWorker = false)
        {
            if (!isCombat && !isWorker) return 0;

            var q = QC_FactionTagProductionQueueItem.Get(em, QT_FactionTagProductionQueueItem);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);

            int n = 0;
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != faction) continue;
                var buffer = em.GetBuffer<ProductionQueueItem>(ents[i]);
                for (int j = 0; j < buffer.Length; j++)
                {
                    if (buffer[j].Kind != ProductionKind.Train) continue;
                    UnitClass cls = ClassOf(buffer[j].Id);   // no string per slot
                    // Army in training counts in population, as the army does (decision 115).
                    if (isCombat && IsCombatClass(cls)) n += PopulationOfId(buffer[j].Id);
                    // The Worker trains as UnitClass.Economy. Without this
                    // branch a queued Worker would not count, and the AI
                    // would keep queuing past the worker rule.
                    else if (isWorker && (cls == UnitClass.Worker || cls == UnitClass.Economy)) n++;
                }
            }
            return n;
        }
        private static bool IsCombatClass(UnitClass c)
        {
            return c == UnitClass.Melee || c == UnitClass.Ranged
                || c == UnitClass.Siege || c == UnitClass.Magic;
        }

        /// <summary>
        /// RITUALISTS ARE NOT ARMY. The three culture verbs (Alanthor purify /
        /// Runai pacify / Feraldis destroy) are carried by units that are all
        /// combat-class UnitTags — Scholar and Acolyte are UnitClass.Magic,
        /// the Iconoclast/Corruptor is UnitClass.Melee — so every draft site in
        /// this file happily swept them into attack waves, and
        /// AttackMoveCommandHelper.Execute → CommandHelper.ClearAllCommands
        /// stripped the verb command off them.
        ///
        /// The channel times are 35 s (purify), 45 s (pacify) and 40 s
        /// (corrupt); ReinforceActiveWave re-commands every 10 s. That made
        /// well domination ARITHMETICALLY UNREACHABLE for an AI: the
        /// 2026-08-07 match logged 128 Corruptor dispatches at the same well
        /// over 22 minutes without a single one ever landing, because the wave
        /// sweep stole the unit before it could finish channelling.
        ///
        /// AIFeraldisEndgameSystem.CommitArmy already had this guard
        /// (`if (em.HasComponent&lt;CorruptorTag&gt;(u)) continue;`) — SimpleAISystem
        /// runs underneath it and never did.
        ///
        /// Covers both the unit identity (tags, so an idle ritualist walking
        /// home is still never drafted) and an in-flight order/channel on any
        /// unit, so future verb carriers are protected by the second half even
        /// if someone forgets to add their tag here.
        /// </summary>
        private static bool IsVerbUnit(EntityManager em, Entity e)
        {
            return em.HasComponent<ScholarTag>(e)
                || em.HasComponent<AcolyteTag>(e)
                || em.HasComponent<CorruptorTag>(e)
                || em.HasComponent<RitualState>(e)
                || em.HasComponent<PurifyCommand>(e)
                || em.HasComponent<ConvertNodeCommand>(e)
                || em.HasComponent<CorruptCommand>(e);
        }
        /// <summary>Living scouts of this faction (vision pipeline health check).</summary>
        private static int CountScouts(EntityManager em, Faction faction)
        {
            var q = QC_UnitTagFactionTag.Get(em, QT_UnitTagFactionTag);
            using var tags = q.ToComponentDataArray<UnitTag>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            int n = 0;
            for (int i = 0; i < tags.Length; i++)
                if (facs[i].Value == faction && tags[i].Class == UnitClass.Scout) n++;
            return n;
        }
        // ─────────────────────────────────────────────────────────────────
        // HELPERS
        // ─────────────────────────────────────────────────────────────────

        private static Entity FindFactionBuilding<TTag>(EntityManager em, Faction faction)
            where TTag : unmanaged, IComponentData
        {
            if (TagMemo<TTag>.FirstStamp == _memoStamp && TagMemo<TTag>.FirstF == faction
                && (TagMemo<TTag>.First == Entity.Null || em.Exists(TagMemo<TTag>.First)))
                return TagMemo<TTag>.First;
            Entity found = Entity.Null;
            var query = AIQueryCache.TagFaction<TTag>(em);
            using var entities = query.ToEntityArray(Allocator.Temp);
            using var factions = query.ToComponentDataArray<FactionTag>(Allocator.Temp);
            // THE HOME CAPITAL, not whichever capital the chunk order serves
            // first (2026-10-03). The AI now builds Fortresses in conquered
            // territories (Game_AI.md § Fortress expansion), and every one of
            // them carries HallTag — so "the Hall" (the anchor of the whole
            // base layout, research host, worker trainer) would otherwise jump
            // to whichever Fortress the archetype order lists first. The
            // starting capital has the lowest NetworkId its faction owns, the
            // same rule AIAlanthorEndgameSystem uses for its home anchor.
            bool capital = typeof(TTag) == typeof(HallTag);
            long bestNid = long.MaxValue;
            for (int i = 0; i < entities.Length; i++)
            {
                if (factions[i].Value != faction) continue;
                if (!capital) { found = entities[i]; break; }
                long nid = em.HasComponent<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(entities[i])
                    ? em.GetComponentData<TheWaningBorder.Core.Multiplayer.NetworkedEntity>(entities[i]).NetworkId
                    : long.MaxValue - 1;
                if (found != Entity.Null && nid >= bestNid) continue;
                bestNid = nid;
                found = entities[i];
            }
            TagMemo<TTag>.FirstStamp = _memoStamp;
            TagMemo<TTag>.FirstF = faction;
            TagMemo<TTag>.First = found;
            return found;
        }

        private static bool FactionHasChoiceBuilding(EntityManager em, Faction faction)
        {
            // Choice buildings carry ChoiceBuildingTag (set by BuildingFactory for
            // VaultOfAlmierra / FiendstoneKeep). The AI age-up
            // gate must require a COMPLETED choice building — the canonical
            // helper that excludes UnderConstruction is
            // GetCompletedFactionChoiceBuilding. (Player + AI gates were both
            // counting under-construction choice buildings before the fix.)
            // The Temple no longer counts: it is an Age 0 religion building
            // now, and the only choice buildings are the landmarks.
            return BuildingFactory.GetCompletedFactionChoiceBuilding(em, faction) != null;
        }

        private static Entity FindBrainEntity(EntityManager em, Faction faction)
        {
            var query = QC_AIBrainFactionTag.Get(em, QT_AIBrainFactionTag);
            using var entities = query.ToEntityArray(Allocator.Temp);
            using var factions = query.ToComponentDataArray<FactionTag>(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                if (factions[i].Value == faction) return entities[i];
            }
            return Entity.Null;
        }


    }
}
