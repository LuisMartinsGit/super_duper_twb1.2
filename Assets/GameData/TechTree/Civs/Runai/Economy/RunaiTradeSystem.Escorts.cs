// RunaiTradeSystem.Escorts.cs
// The soldiers of the caravans (docs/Design/Age_1_Runai.md §3.4) and The Call (§8.1).
//
// A squad walks round its wagon. It goes for enemy soldiers and creatures of the
// curse that come within guardRadius of it, not for Workers, Scouts or buildings.
// Whoever attacked them or the wagon is followed as far as chaseRadius from it.
// Then they turn round and take on nobody new before they are back.
//
// They are driven from here alone (TradeDriven): the targeting system gives them
// no targets and does not walk them to a guard point. A target written here counts
// as an order for the combat systems, so they go after it at any stance. While The
// Call holds them they are ordinary units of the player's.

using System.Collections.Generic;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands;
using TheWaningBorder.Entities;
using TheWaningBorder.World.Regions;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.Runai
{
    public partial class RunaiTradeSystem
    {
        // Engine-side: how the squad keeps up with a rolling wagon. Each is sent to a
        // point ahead of its place, and gets a new one only when that has moved on, so
        // the path fields are not rebuilt every tick.
        private const float LeadMetres = 6f;
        private const float RetargetMetres = 4f;
        // Engine-side: how much further than its radius a foe may step before it is let go.
        private const float Slack = 2f;

        private struct Soldier { public Entity E; public int Slot; public EscortKind Kind; public long Number; }
        private struct Foe { public Entity E; public float2 P; public bool Flies; }

        /// <summary>Per slot, its living soldiers by kind, then network number.</summary>
        private readonly List<List<Soldier>> _squads = new();
        private readonly List<Soldier> _soldiers = new();
        private readonly List<Foe> _foes = new();
        private readonly List<Foe> _near = new();
        private readonly List<Entity> _angry = new();
        private readonly List<Entity> _callEnds = new();

        // ── who there is ───────────────────────────────────────────────

        private void GatherSquads(EntityManager em, Faction f)
        {
            while (_squads.Count < _slots.Count) _squads.Add(new List<Soldier>());
            for (int i = 0; i < _squads.Count; i++) _squads[i].Clear();
            _soldiers.Clear();
            var q = QC_Escorts.Get(em, QT_Escorts);
            if (q.IsEmptyIgnoreFilter) return;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            using var ess = q.ToComponentDataArray<RunaiEscort>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
                if (facs[i].Value == f && hps[i].Value > 0 && ess[i].Slot >= 0 && ess[i].Slot < _slots.Count)
                    _soldiers.Add(new Soldier { E = ents[i], Slot = ess[i].Slot, Kind = ess[i].Kind, Number = StableOrder.KeyOf(em, ents[i]) });
            _soldiers.Sort((a, b) => a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : a.Number.CompareTo(b.Number));
            for (int i = 0; i < _soldiers.Count; i++) _squads[_soldiers[i].Slot].Add(_soldiers[i]);
        }

        /// <summary>While the wagon stands at home its fallen soldiers are replaced, and
        /// what research has added joins it.</summary>
        private void FillSquad(EntityManager em, Faction f, int slot, Entity home)
        {
            var wagon = _slots[slot].Caravan;
            if (wagon == Entity.Null || home == Entity.Null) return;
            var c = _lkCaravan[wagon];
            var at = _lkXf[wagon].Position;
            if (c.Leg != CaravanLeg.Loading || c.Outbound == 0 || !Arrived(c, at, home)) return;
            var want = RunaiFleet.Squad(f);
            int made = 0;
            for (var kind = EscortKind.Guard; kind <= EscortKind.Rider; kind++)
            {
                int have = 0;
                var squad = _squads[slot];
                for (int i = 0; i < squad.Count; i++) if (squad[i].Kind == kind) have++;
                int need = kind == EscortKind.Guard ? want.x : kind == EscortKind.Archer ? want.y : want.z;
                for (; have < need; have++) SpawnSoldier(em, f, slot, kind, at, made++);
            }
            if (made == 0) return;
            RefreshLookups();
            GatherSquads(em, f);
        }

        private static void SpawnSoldier(EntityManager em, Faction f, int slot, EscortKind kind, float3 wagon, int ordinal)
        {
            float a = (slot * 8 + ordinal) * 2.39996f;   // golden angle: spread, the same on every machine
            var p = wagon + new float3(math.cos(a), 0f, math.sin(a)) * Cfg.escortOffset;
            if (!Standable(p)) p = wagon;
            p.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(p.x, p.z);
            string id = kind == EscortKind.Guard ? RunaiEscortUnits.GuardId
                      : kind == EscortKind.Archer ? RunaiEscortUnits.ArcherId : RunaiEscortUnits.RiderId;
            var e = UnitFactory.Create(em, id, p, f);
            var es = em.GetComponentData<RunaiEscort>(e);
            es.Slot = slot; es.Kind = kind;
            es.LastHp = em.GetComponentData<Health>(e).Value;
            em.SetComponentData(e, es);
        }

        // ── whom they fight ────────────────────────────────────────────

        static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
            ComponentType.Exclude<WorkerTag>(), ComponentType.Exclude<CaravanTag>(),
        };
        static CachedEntityQuery QC_Units;

        private readonly bool[] _hostile = new bool[256];
        private Faction _side;

        /// <summary>The soldiers they would go for, anywhere on the map: read once for
        /// all the caravans of a pass.</summary>
        private void GatherFoes(EntityManager em, Faction f)
        {
            _foes.Clear();
            _side = f;
            if (_soldiers.Count == 0 && !AnyWagon()) return;
            for (int i = 0; i < _hostile.Length; i++) _hostile[i] = Alliances.AreHostile(f, (Faction)i);
            var q = QC_Units.Get(em, QT_Units);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var tags = q.ToComponentDataArray<UnitTag>(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            // Veiled Pilgrims (§5.2): the curse leaves the caravans alone, and they it.
            bool curseToo = _flags.CurseTier < RunaiVeil.VeiledPilgrims;
            for (int i = 0; i < ents.Length; i++)
            {
                var side = facs[i].Value;
                if (hps[i].Value <= 0 || !_hostile[(byte)side] || (side == Faction.Border && !curseToo)) continue;
                var cls = tags[i].Class;
                if (cls == UnitClass.Economy || cls == UnitClass.Worker || cls == UnitClass.Scout) continue;
                if (IsHidden(em, ents[i])) continue;
                _foes.Add(new Foe { E = ents[i], P = xfs[i].Position.xz, Flies = em.HasComponent<FlyingTag>(ents[i]) });
            }
        }

        private bool AnyWagon()
        {
            for (int i = 0; i < _slots.Count; i++) if (_slots[i].Caravan != Entity.Null) return true;
            return false;
        }

        private static bool IsHidden(EntityManager em, Entity e)
            => TransientState.Active<SectVeiled>(em, e)
               || (TransientState.Active<StealthTag>(em, e) && !TransientState.Active<StealthRevealed>(em, e));

        /// <summary>A unit they may fight: alive, hostile, to be seen. Whoever attacks
        /// them is one whatever its trade; a building never is.</summary>
        private bool IsFoe(EntityManager em, Entity e)
            => e != Entity.Null && em.Exists(e) && em.HasComponent<UnitTag>(e) && em.HasComponent<FactionTag>(e)
               && em.HasComponent<LocalTransform>(e) && em.HasComponent<Health>(e) && em.GetComponentData<Health>(e).Value > 0
               && Alliances.AreHostile(_side, em.GetComponentData<FactionTag>(e).Value) && !IsHidden(em, e);

        /// <summary>Has it lost health since the last look, and to whom? Noted for the
        /// squad if that one is near enough to be followed.</summary>
        private Entity WhoHit(EntityManager em, Entity e, int before, int now, float2 wagon)
        {
            if (now >= before || !TransientState.Active(ref _lkAttacker, e)) return Entity.Null;
            var a = _lkAttacker[e].Value;
            if (!IsFoe(em, a)) return Entity.Null;
            if (math.distance(_lkXf[a].Position.xz, wagon) <= Cfg.chaseRadius && !_angry.Contains(a)) _angry.Add(a);
            return a;
        }

        // ── the squad ──────────────────────────────────────────────────

        /// <summary>One squad's look round. True while any of them fights: the wagon waits.</summary>
        private bool TickSquad(EntityManager em, int slot, Entity wagon, Entity home, float step)
        {
            var squad = _squads[slot];
            bool led = wagon != Entity.Null && _lkHealth[wagon].Value > 0;
            var c = led ? _lkCaravan[wagon] : default;
            float3 at = led ? _lkXf[wagon].Position : default;

            // 1. Who attacked them since the last look?
            _angry.Clear();
            if (led)
            {
                int hp = _lkHealth[wagon].Value;
                var who = WhoHit(em, wagon, c.LastHp, hp, at.xz);
                if (who != Entity.Null) c.Foe = who;
                c.LastHp = hp;
                _lkCaravan[wagon] = c;
            }
            for (int i = 0; i < squad.Count; i++)
            {
                var e = squad[i].E;
                var es = _lkEscort[e];
                int hp = _lkHealth[e].Value;
                if (es.Called > 0f)
                {
                    es.Called = math.max(0f, es.Called - step);
                    if (es.Called <= 0f) _callEnds.Add(e);
                }
                else WhoHit(em, e, es.LastHp, hp, led ? at.xz : _lkXf[e].Position.xz);
                es.LastHp = hp;
                _lkEscort[e] = es;
            }

            // 2. Who has come too near?
            _near.Clear();
            if (led)
                for (int i = 0; i < _foes.Count; i++)
                    if (math.distancesq(_foes[i].P, at.xz) <= Cfg.guardRadius * Cfg.guardRadius) _near.Add(_foes[i]);

            // 3. What does each of them do?
            bool fights = false;
            var ordinal = new int3(0, 0, 0);
            bool rolls = led && c.Leg == CaravanLeg.Driving && c.Halted == 0 && _lkDD[wagon].Has != 0;
            float pace = led ? _lkSpeed[wagon].Value : 0f;
            for (int i = 0; i < squad.Count; i++)
            {
                var e = squad[i].E;
                int kind = (int)squad[i].Kind;
                int place = ordinal[kind]; ordinal[kind] = place + 1;   // a called one's place stays free
                var es = _lkEscort[e];
                if (es.Called > 0f || _callEnds.Contains(e)) continue;
                var p = _lkXf[e].Position;
                float3 back = led ? at : home != Entity.Null ? ApproachPoint(home, p) : p;
                float2 from = led ? at.xz : p.xz;

                var foe = _lkTarget[e].Value;
                if (foe != Entity.Null)
                {
                    if (!IsFoe(em, foe)) { foe = Entity.Null; es.Pursuing = 0; }
                    else
                    {
                        if (_angry.Contains(foe)) es.Pursuing = 1;
                        float reach = es.Pursuing != 0 ? Cfg.chaseRadius : Cfg.guardRadius;
                        if (math.distance(_lkXf[foe].Position.xz, from) > reach + Slack)
                        { foe = Entity.Null; es.Pursuing = 0; es.Returning = 1; }
                    }
                }
                if (es.Returning != 0 && math.distance(p.xz, back.xz) <= Cfg.escortOffset * 2f + Slack) es.Returning = 0;
                if (foe == Entity.Null && es.Returning == 0) foe = Pick(em, e, p.xz, out es.Pursuing);

                if (_lkTarget[e].Value != foe) _lkTarget[e] = new Target { Value = foe };
                _lkEscort[e] = es;
                if (foe != Entity.Null) { fights = true; OwnPace(e); continue; }
                if (led) KeepPlace(e, p, at, c.Heading, squad[i].Kind, place, rolls, pace);
                else if (home != Entity.Null) GoTo(e, p, back, 2f);
            }
            return fights;
        }

        /// <summary>Whom a free soldier takes on: the nearest of those who attacked them,
        /// else the nearest who has come too near.</summary>
        private Entity Pick(EntityManager em, Entity e, float2 p, out byte pursuing)
        {
            pursuing = 0;
            if (_angry.Count == 0 && _near.Count == 0) return Entity.Null;
            bool hitsAir = TargetingSystem.CanHitFlying(em, e);
            Entity best = Entity.Null;
            float bestD = float.MaxValue;
            for (int i = 0; i < _angry.Count; i++)
            {
                if (!hitsAir && em.HasComponent<FlyingTag>(_angry[i])) continue;
                float d = math.distancesq(_lkXf[_angry[i]].Position.xz, p);
                if (StableOrder.Nearer(em, d, _angry[i], bestD, best)) { best = _angry[i]; bestD = d; }
            }
            if (best != Entity.Null) { pursuing = 1; return best; }
            for (int i = 0; i < _near.Count; i++)
            {
                if (!hitsAir && _near[i].Flies) continue;
                float d = math.distancesq(_near[i].P, p);
                if (StableOrder.Nearer(em, d, _near[i].E, bestD, best)) { best = _near[i].E; bestD = d; }
            }
            return best;
        }

        // ── beside the wagon ───────────────────────────────────────────

        /// <summary>Where a soldier walks, in escortOffsets: x to the right of the wagon,
        /// y ahead. Guards before it, archers behind, riders wide.</summary>
        private static float2 PlaceOf(EscortKind kind, int ordinal)
        {
            float side = (ordinal & 1) == 0 ? -1f : 1f;
            int row = ordinal / 2;
            switch (kind)
            {
                case EscortKind.Guard: return ordinal == 2 ? new float2(0f, 1.9f) : new float2(side, 0.8f + row);
                case EscortKind.Archer: return ordinal == 2 ? new float2(0f, -1.9f) : new float2(side, -0.9f - row);
                default: return new float2(side * 2f, -row);
            }
        }

        private void KeepPlace(Entity e, float3 p, float3 wagon, float2 heading, EscortKind kind, int ordinal, bool rolls, float pace)
        {
            float2 off = PlaceOf(kind, ordinal) * Cfg.escortOffset;
            float2 d = new float2(heading.y, -heading.x) * off.x + heading * off.y;
            var place = new float3(wagon.x + d.x, wagon.y, wagon.z + d.y);
            if (!Standable(place)) place = new float3(wagon.x - d.x, wagon.y, wagon.z - d.y);
            if (!Standable(place)) place = wagon;
            if (!rolls) { OwnPace(e); GoTo(e, p, place, 1.5f); return; }

            // At the wagon's pace while it is about in its place, faster behind, slower ahead.
            float behind = math.dot(place.xz - p.xz, heading);
            if (math.distance(place.xz, p.xz) <= LeadMetres && _lkPace.HasComponent(e))
            {
                _lkPace[e] = new FormationSpeedOverride { Value = math.max(0.5f, pace * math.clamp(1f + behind * 0.15f, 0.6f, 1.5f)) };
                _lkPace.SetComponentEnabled(e, true);
            }
            else OwnPace(e);
            var goal = new float3(place.x + heading.x * LeadMetres, place.y, place.z + heading.y * LeadMetres);
            if (!Standable(goal)) goal = place;
            GoTo(e, p, goal, 0f);
        }

        private void OwnPace(Entity e)
        {
            if (TransientState.Active(ref _lkPace, e)) _lkPace.SetComponentEnabled(e, false);
        }

        /// <summary>A new goal only when the old one is no longer good enough.</summary>
        private void GoTo(Entity e, float3 p, float3 goal, float nearEnough)
        {
            var dd = _lkDD[e];
            if (dd.Has != 0 && math.distancesq(dd.Position.xz, goal.xz) <= RetargetMetres * RetargetMetres) return;
            if (dd.Has == 0 && math.distancesq(p.xz, goal.xz) <= nearEnough * nearEnough) return;
            _lkDD[e] = new DesiredDestination { Position = goal, Has = 1 };
        }

        // ── The Call (§8.1) ────────────────────────────────────────────

        /// <summary>
        /// Soldiers of the caravans become the player's for some seconds. Cast by a
        /// caravan it is its own squad, where it stands. Cast by a hero or the Caravan
        /// Master it is every squad of the faction in the caster's territory and the
        /// ones that border it, and they appear beside the caster. The caravans drive on
        /// without them.
        /// </summary>
        public static int Call(EntityManager em, Entity caster, float seconds)
        {
            if (!em.HasComponent<LocalTransform>(caster) || !em.HasComponent<FactionTag>(caster)) return 0;
            var f = em.GetComponentData<FactionTag>(caster).Value;
            var at = em.GetComponentData<LocalTransform>(caster).Position;
            bool wagon = em.HasComponent<RunaiCaravan>(caster);
            using var who = Callable(em, f, at, wagon ? em.GetComponentData<RunaiCaravan>(caster).Slot : -1);
            for (int n = 0; n < who.Length; n++)
            {
                var e = who[n];
                if (!wagon)
                {
                    float a = n * 2.39996f;
                    float r = 3f + (n / 8) * 2f;
                    var to = new float3(at.x + math.cos(a) * r, 0f, at.z + math.sin(a) * r);
                    if (!Standable(to)) to = at;
                    to.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(to.x, to.z);
                    var xf = em.GetComponentData<LocalTransform>(e); xf.Position = to;
                    em.SetComponentData(e, xf);
                }
                var here = em.GetComponentData<LocalTransform>(e).Position;
                em.SetComponentData(e, new DesiredDestination { Position = here, Has = 0 });
                em.SetComponentData(e, new Target { Value = Entity.Null });
                TransientState.Clear<FormationSpeedOverride>(em, e);
                // Where they stand is what they go back to after a fight now.
                TransientState.Set(em, e, new GuardPoint { Position = here, Has = 1 });
                if (em.HasComponent<NotControllableTag>(e)) em.RemoveComponent<NotControllableTag>(e);
                if (em.HasComponent<TradeDriven>(e)) em.RemoveComponent<TradeDriven>(e);
                var es = em.GetComponentData<RunaiEscort>(e);
                es.Called = math.max(1f, seconds); es.Returning = 0; es.Pursuing = 0;
                em.SetComponentData(e, es);
            }
            return who.Length;
        }

        /// <summary>The soldiers The Call would bring, by network number: those of one
        /// caravan (its slot), or with -1 those near enough to that place.</summary>
        private static NativeList<Entity> Callable(EntityManager em, Faction f, float3 at, int slot)
        {
            var list = new NativeList<Entity>(16, Allocator.Temp);
            bool wagon = slot >= 0;
            int home = wagon ? RegionMap.None : RegionMap.RegionAt(at.x, at.z);
            if (!wagon && home == RegionMap.None) return list;
            var q = QC_Escorts.Get(em, QT_Escorts);
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            using var ess = q.ToComponentDataArray<RunaiEscort>(Allocator.Temp);
            using var xfs = q.ToComponentDataArray<LocalTransform>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (facs[i].Value != f || hps[i].Value <= 0 || ess[i].Called > 0f) continue;
                if (wagon) { if (ess[i].Slot != slot) continue; }
                else
                {
                    int t = RegionMap.RegionAt(xfs[i].Position.x, xfs[i].Position.z);
                    if (t != home && (t == RegionMap.None || !RegionMap.AreAdjacent(home, t))) continue;
                }
                list.Add(ents[i]);
            }
            StableOrder.Sort(em, list);
            return list;
        }

        /// <summary>How many soldiers The Call would bring this caster now.</summary>
        public static int CallableBy(EntityManager em, Entity caster)
        {
            if (!em.Exists(caster) || !em.HasComponent<LocalTransform>(caster) || !em.HasComponent<FactionTag>(caster)) return 0;
            using var who = Callable(em, em.GetComponentData<FactionTag>(caster).Value,
                em.GetComponentData<LocalTransform>(caster).Position,
                em.HasComponent<RunaiCaravan>(caster) ? em.GetComponentData<RunaiCaravan>(caster).Slot : -1);
            return who.Length;
        }

        /// <summary>How many a hero standing there would get.</summary>
        public static int CallableAt(EntityManager em, Faction f, float3 at)
        {
            using var who = Callable(em, f, at, -1);
            return who.Length;
        }

        /// <summary>Back to the wagons before their time: from a caravan its own squad,
        /// from anyone else every called soldier of the faction.</summary>
        public static void Dismiss(EntityManager em, Entity caster)
        {
            if (!em.HasComponent<FactionTag>(caster)) return;
            var f = em.GetComponentData<FactionTag>(caster).Value;
            int slot = em.HasComponent<RunaiCaravan>(caster) ? em.GetComponentData<RunaiCaravan>(caster).Slot : -1;
            var q = QC_Escorts.Get(em, QT_Escorts);
            using var ents = q.ToEntityArray(Allocator.Temp);
            var list = new NativeList<Entity>(16, Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                var es = em.GetComponentData<RunaiEscort>(ents[i]);
                if (es.Called > 0f && (slot < 0 || es.Slot == slot) && em.GetComponentData<FactionTag>(ents[i]).Value == f)
                    list.Add(ents[i]);
            }
            StableOrder.Sort(em, list);
            for (int i = 0; i < list.Length; i++) EndCall(em, list[i]);
            list.Dispose();
        }

        /// <summary>The Call is over for this one: it drops what it was told and walks back.</summary>
        private static void EndCall(EntityManager em, Entity e)
        {
            if (!em.Exists(e) || !em.HasComponent<RunaiEscort>(e)) return;
            CommandHelper.ClearAllCommands(em, e);
            em.SetComponentData(e, new Target { Value = Entity.Null });
            if (!em.HasComponent<NotControllableTag>(e)) em.AddComponent<NotControllableTag>(e);
            if (!em.HasComponent<TradeDriven>(e)) em.AddComponent<TradeDriven>(e);
            var es = em.GetComponentData<RunaiEscort>(e);
            es.Called = 0f; es.Returning = 1; es.Pursuing = 0;
            em.SetComponentData(e, es);
        }

        /// <summary>How many of a caravan's soldiers live, and how many of those are called away.</summary>
        public static void CountSquad(EntityManager em, Faction f, int slot, out int alive, out int called)
        {
            alive = called = 0;
            var q = QC_Escorts.Get(em, QT_Escorts);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            using var ess = q.ToComponentDataArray<RunaiEscort>(Allocator.Temp);
            for (int i = 0; i < ess.Length; i++)
            {
                if (facs[i].Value != f || ess[i].Slot != slot || hps[i].Value <= 0) continue;
                alive++;
                if (ess[i].Called > 0f) called++;
            }
        }

        /// <summary>How many soldiers of the faction the player commands just now, and for how long still.</summary>
        public static int CalledOf(EntityManager em, Faction f, out float seconds)
        {
            seconds = 0f;
            int n = 0;
            var q = QC_Escorts.Get(em, QT_Escorts);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var ess = q.ToComponentDataArray<RunaiEscort>(Allocator.Temp);
            for (int i = 0; i < ess.Length; i++)
                if (facs[i].Value == f && ess[i].Called > 0f) { n++; seconds = math.max(seconds, ess[i].Called); }
            return n;
        }
    }
}
