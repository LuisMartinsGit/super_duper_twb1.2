// RunaiTradeSystem.Caravans.cs
// How a caravan works (docs/Design/Age_1_Runai.md §3.2-3.3): it stands and is
// loaded, drives the road to the other end, is paid there, and is loaded again.
// It waits for its soldiers while they fight, but not for ever; Hunker Down stops
// it, Wagon Archers and the Caravan of Swords let it shoot, all without leaving
// the road.

using System.Collections.Generic;
using TheWaningBorder.Core;
using TheWaningBorder.Economy;
using TheWaningBorder.World.Roads;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Runai
{
    public partial class RunaiTradeSystem
    {
        // Engine-side: how long a wagon may make no headway before it leaves the road,
        // and how near and how long is as good as arrived where others stand in its place.
        private const float StallSeconds = 20f;
        private const float CrowdedSeconds = 4f;
        private const float CrowdedMetres = 6f;

        private readonly List<(Entity from, Entity at, int damage)> _shots = new();
        private readonly List<(Entity e, SpellBuff b)> _deferBuff = new();

        private void TickCaravan(EntityManager em, Faction f, int slot, Entity home, bool fights, float step)
        {
            var s = _slots[slot];
            var e = s.Caravan;
            var hp = _lkHealth[e];
            if (hp.Value <= 0) return;
            var c = _lkCaravan[e];
            var pos = _lkXf[e].Position;
            c.Armed = math.max(0f, c.Armed - step);
            c.ShotTimer = math.max(0f, c.ShotTimer - step);
            c.FightWait = fights ? c.FightWait + step : 0f;
            bool stands = Hunkers(e, ref c, hp, step) || (fights && c.FightWait <= Cfg.fightWaitSeconds);

            if (c.Leg == CaravanLeg.Loading)
            {
                if (c.Outbound != 0) LoadAtHome(em, f, slot, ref s, e, ref c, home, pos, stands, step);
                else LoadAtPost(em, s, e, ref c, home, pos, stands, step);
            }
            else if (c.Outbound != 0) DriveOut(em, f, slot, ref s, e, ref c, home, pos, stands, step);
            else if (home == Entity.Null || stands) Halt(e, ref c, pos);
            else if (Arrived(c, pos, home)) { Arrive(em, f, ref c, home); c.Outbound = 1; }
            else Drive(e, ref c, home, pos, step);

            // Which way it faces, for its soldiers' places.
            var dd = _lkDD[e];
            float2 ahead = dd.Position.xz - pos.xz;
            float far = math.length(ahead);
            if (dd.Has != 0 && far > 1.5f)
            {
                float2 h = math.lerp(c.Heading, ahead / far, 0.35f);
                if (math.lengthsq(h) > 1e-4f) c.Heading = math.normalize(h);
            }

            Shoot(em, e, ref c, pos);

            float speed = c.BaseSpeed * _flags.Wheels;
            if (Near(_waystations, pos.xz, Cfg.waystationRadius)) speed *= 1f + Cfg.waystationSpeedPct / 100f;
            if (Near(_masters, pos.xz, Cfg.caravanMasterRadius)) speed *= 1f + Cfg.caravanMasterSpeedPct / 100f;
            _lkSpeed[e] = new MoveSpeed { Value = speed };

            _lkCaravan[e] = c;
            _slots[slot] = s;
        }

        // ── the round ──────────────────────────────────────────────────

        private void LoadAtHome(EntityManager em, Faction f, int slot, ref RunaiFleetSlot s, Entity e, ref RunaiCaravan c,
                                Entity home, float3 pos, bool stands, float step)
        {
            if (home == Entity.Null) { Halt(e, ref c, pos); return; }
            ChooseRoad(em, f, slot, ref s, home);
            if (!Arrived(c, pos, home)) { if (stands) Halt(e, ref c, pos); else Drive(e, ref c, home, pos, step); return; }
            c.Waited += step;
            if (c.Waited < Cfg.loadSeconds || stands || s.Post == Entity.Null) return;
            c.Post = s.Post;
            Depart(ref c, s.Good, home, pos);
        }

        private void LoadAtPost(EntityManager em, in RunaiFleetSlot s, Entity e, ref RunaiCaravan c, Entity home,
                                float3 pos, bool stands, float step)
        {
            // The post is gone from under it: home, with nothing.
            if (!RunaiFleet.Stands(em, c.Post)) { TurnBack(ref c); return; }
            if (!Arrived(c, pos, c.Post)) { if (stands) Halt(e, ref c, pos); else Drive(e, ref c, c.Post, pos, step); return; }
            c.Waited += step;
            if (c.Waited < Cfg.loadSeconds || stands || home == Entity.Null) return;
            Depart(ref c, s.Good, home, pos);
        }

        private void DriveOut(EntityManager em, Faction f, int slot, ref RunaiFleetSlot s, Entity e, ref RunaiCaravan c,
                              Entity home, float3 pos, bool stands, float step)
        {
            bool gone = !RunaiFleet.Stands(em, c.Post);
            if (gone) ChooseRoad(em, f, slot, ref s, home);
            // Sent elsewhere on the way, or its post is gone: it turns there and is
            // paid for the road it was loaded for in the end.
            if (gone || (s.PostChosen != 0 && s.Post != c.Post && RunaiFleet.IsPost(em, s.Post, f)))
            {
                if (s.Post == Entity.Null) { TurnBack(ref c); return; }
                c.Post = s.Post;
                if (c.Load > 0) Settle(ref c, home);
            }
            if (stands) Halt(e, ref c, pos);
            else if (Arrived(c, pos, c.Post)) { Arrive(em, f, ref c, c.Post); c.Outbound = 0; }
            else Drive(e, ref c, c.Post, pos, step);
        }

        /// <summary>The slot's post: the one the player named while it stands, else what
        /// the caravan finds best.</summary>
        private void ChooseRoad(EntityManager em, Faction f, int slot, ref RunaiFleetSlot s, Entity home)
        {
            if (s.PostChosen != 0 && RunaiFleet.IsPost(em, s.Post, f)) return;
            s.PostChosen = 0;
            s.Post = RunaiFleet.AutoPost(em, f, _slots, slot, _posts, home);
        }

        /// <summary>It is loaded and leaves: what the trip pays is settled now.</summary>
        private void Depart(ref RunaiCaravan c, CaravanGood good, Entity home, float3 pos)
        {
            c.Good = good;
            c.LoadMult = _flags.Load * (Near(_masters, pos.xz, Cfg.caravanMasterRadius)
                                        ? 1f + Cfg.caravanMasterCapacityPct / 100f : 1f);
            Settle(ref c, home);
            c.Leg = CaravanLeg.Driving;
            c.Waited = 0f;
        }

        private void Settle(ref RunaiCaravan c, Entity home)
        {
            if (home == Entity.Null) return;
            c.Road = RunaiFleet.Road(_lkXf[c.Post].Position, _lkXf[home].Position);
            c.Load = (int)math.round(RunaiFleet.Pay(c.Road) * c.LoadMult);
        }

        /// <summary>Home with nothing on board.</summary>
        private static void TurnBack(ref RunaiCaravan c)
        {
            c.Leg = CaravanLeg.Driving; c.Outbound = 0; c.Waited = 0f;
            c.Load = 0; c.Good = CaravanGood.None;
        }

        private void Arrive(EntityManager em, Faction f, ref RunaiCaravan c, Entity at)
        {
            if (c.Load > 0)
            {
                var pay = RunaiFleet.CostOf(c.Good, c.Load);
                FactionEconomy.Add(em, f, pay, IncomeSource.Trade);
                SimSignals.Gain(_lkXf[at].Position, f, pay);   // the "+N" rises over the building
            }
            c.Load = 0; c.Good = CaravanGood.None;
            c.Leg = CaravanLeg.Loading;
            c.Waited = 0f;
        }

        // ── driving ────────────────────────────────────────────────────

        private bool Arrived(in RunaiCaravan c, float3 p, Entity building)
        {
            float d = DistanceToFootprint(p, building);
            return d <= Cfg.arriveSlack
                   || (c.To == building && c.Stall >= CrowdedSeconds && d <= Cfg.arriveSlack + CrowdedMetres);
        }

        /// <summary>It stands where it is, in mid-road.</summary>
        private void Halt(Entity e, ref RunaiCaravan c, float3 pos)
        {
            if (_lkDD[e].Has != 0 || c.Halted == 0) _lkDD[e] = new DesiredDestination { Position = pos, Has = 0 };
            c.Halted = 1;
        }

        /// <summary>On toward a building along the road graph; it stands just outside its footprint.</summary>
        private void Drive(Entity e, ref RunaiCaravan c, Entity building, float3 pos, float step)
        {
            if (c.To != building)
            {
                c.To = building;
                c.PathId = 0; c.PathIndex = 0;
                c.BestDist = float.MaxValue; c.Stall = 0f; c.OffRoad = 0;
            }
            float3 goal = ApproachPoint(building, pos);
            var dd = _lkDD[e];

            // WATCHDOG: a wagon that has not got nearer its goal for StallSeconds
            // leaves the road for the rest of this trip and goes there by the
            // ordinary pathfinder — it always delivers.
            float gd = math.distance(pos.xz, goal.xz);
            if (gd < c.BestDist - 1f) { c.BestDist = gd; c.Stall = 0f; }
            else c.Stall += step;
            if (c.Stall >= StallSeconds) c.OffRoad = 1;

            float3 to = goal;
            if (c.OffRoad == 0)
            {
                // The mover dropped the order short of the waypoint (unreachable,
                // stuck): pass that waypoint rather than ask for it again forever.
                // Not after a stop of its own.
                if (dd.Has == 0 && c.Halted == 0 && c.PathId != 0 && math.distancesq(dd.Position.xz, pos.xz) < 1f)
                    RoadGraphSystem.Skip(ref c.PathId, ref c.PathIndex);
                to = RoadGraphSystem.NextWaypoint(pos, goal, ref c.PathId, ref c.PathIndex);
            }
            c.Halted = 0;
            if (dd.Has == 0 || math.distancesq(dd.Position.xz, to.xz) >= 1f)
                _lkDD[e] = new DesiredDestination { Position = to, Has = 1 };
        }

        // ── Hunker Down (§7.2) ─────────────────────────────────────────

        /// <summary>At half its health it stops and is hard to hurt for a while: once,
        /// until it is mended above that again.</summary>
        private bool Hunkers(Entity e, ref RunaiCaravan c, Health hp, float step)
        {
            float frac = hp.Max > 0 ? (float)hp.Value / hp.Max : 1f;
            if (frac >= Cfg.hunkerHpFraction) c.HunkerSpent = 0;
            else if (c.HunkerSpent == 0 && _flags.HunkerDown)
            {
                c.HunkerSpent = 1;
                c.Hunker = Cfg.hunkerSeconds;
                var b = TransientState.Active(ref _lkBuff, e) ? _lkBuff[e] : default;
                b.ArmorPct = math.max(b.ArmorPct, Cfg.hunkerArmorPct);
                b.TimeRemaining = math.max(b.TimeRemaining, Cfg.hunkerSeconds);
                if (_lkBuff.HasComponent(e)) { _lkBuff[e] = b; _lkBuff.SetComponentEnabled(e, true); }
                else _deferBuff.Add((e, b));
            }
            if (c.Hunker <= 0f) return false;
            c.Hunker = math.max(0f, c.Hunker - step);
            return true;
        }

        // ── its own shots ──────────────────────────────────────────────

        /// <summary>Wagon Archers shoot back at who hit the wagon last; in a Caravan of
        /// Swords they shoot at any foe in reach.</summary>
        private void Shoot(EntityManager em, Entity e, ref RunaiCaravan c, float3 pos)
        {
            int damage = (int)(c.Armed > 0f ? Cfg.caravanOfSwordsDamage : _flags.WagonArchers ? Cfg.wagonArcherDamage : 0f);
            if (damage <= 0 || c.ShotTimer > 0f) return;
            float r = Cfg.wagonArcherRange;
            Entity at = IsFoe(em, c.Foe) && math.distance(_lkXf[c.Foe].Position.xz, pos.xz) <= r ? c.Foe : Entity.Null;
            if (at == Entity.Null && c.Armed > 0f)
            {
                float best = r * r;
                for (int i = 0; i < _foes.Count; i++)
                {
                    float d = math.distancesq(_foes[i].P, pos.xz);
                    if (d <= best && (at == Entity.Null || StableOrder.Nearer(em, d, _foes[i].E, best, at))) { best = d; at = _foes[i].E; }
                }
            }
            if (at == Entity.Null) return;
            c.ShotTimer = math.max(0.2f, Cfg.wagonArcherCooldown);
            _shots.Add((e, at, damage));
        }

        /// <summary>The arrow of a wagon's archer: a plain one, from the load.</summary>
        private static void CreateArrow(EntityManager em, Faction f, Entity from, Entity at, int damage, float time)
        {
            const float Speed = 30f, Above = 1.8f;   // engine-side: how a flat arrow flies
            float3 start = em.GetComponentData<LocalTransform>(from).Position;
            float3 to = em.GetComponentData<LocalTransform>(at).Position;
            start.y = TheWaningBorder.World.Terrain.TerrainUtility.GetHeight(start.x, start.z) + Above;
            float3 way = math.normalizesafe(to + new float3(0f, 1f, 0f) - start, new float3(0f, 0f, 1f));
            var arrow = em.CreateEntity();
            em.AddComponentData(arrow, new LocalTransform
            {
                Position = start, Rotation = quaternion.LookRotationSafe(way, new float3(0f, 1f, 0f)), Scale = 1f,
            });
            em.AddComponentData(arrow, new ArrowProjectile { Velocity = way * Speed, Gravity = 0f, Shooter = from, IsParabolic = false });
            em.AddComponentData(arrow, new Projectile
            {
                Start = start, End = to, StartTime = time, FlightTime = math.distance(start, to) / Speed,
                Damage = damage, Target = at, Faction = f, DmgType = DamageType.Ranged, KeepStartHeight = 1,
            });
        }

        /// <summary>What a pass wanted to add, remove or make new.</summary>
        private void ApplyDeferred(EntityManager em, Faction f)
        {
            for (int i = 0; i < _deferBuff.Count; i++) TransientState.Set(em, _deferBuff[i].e, _deferBuff[i].b);
            _deferBuff.Clear();
            for (int i = 0; i < _callEnds.Count; i++) EndCall(em, _callEnds[i]);
            _callEnds.Clear();
            float now = (float)SimCadence.MatchTimeOr(SystemAPI.Time.ElapsedTime);
            for (int i = 0; i < _shots.Count; i++) CreateArrow(em, f, _shots[i].from, _shots[i].at, _shots[i].damage, now);
            _shots.Clear();
        }

        // ── ability hooks (RunaiAbilities) ─────────────────────────────

        /// <summary>Caravan of Swords: arm every caravan of the faction.</summary>
        public static void ArmCaravans(EntityManager em, Faction f, float seconds)
        {
            var q = QC_Caravans.Get(em, QT_Caravans);
            using var ents = q.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                if (em.GetComponentData<FactionTag>(ents[i]).Value != f) continue;
                var c = em.GetComponentData<RunaiCaravan>(ents[i]);
                c.Armed = math.max(c.Armed, seconds);
                em.SetComponentData(ents[i], c);
                var b = TransientState.Active<SpellBuff>(em, ents[i]) ? em.GetComponentData<SpellBuff>(ents[i]) : default;
                b.DamageTakenMultiplier = Cfg.caravanOfSwordsDamageTaken;
                b.TimeRemaining = math.max(b.TimeRemaining, seconds);
                TransientState.Set(em, ents[i], b);
            }
        }

        /// <summary>Scatter (§6.6): every caravan within <paramref name="radius"/> makes for
        /// the nearer end of its road. One that comes back to where it loaded brings
        /// its cargo there and is not paid.</summary>
        public static void Scatter(EntityManager em, Faction f, float3 at, float radius)
        {
            var home = RunaiFleet.HomeOf(em, f);
            var q = QC_Caravans.Get(em, QT_Caravans);
            using var ents = q.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
            {
                var e = ents[i];
                if (!RunaiFleet.IsCaravan(em, e) || em.GetComponentData<FactionTag>(e).Value != f) continue;
                var p = em.GetComponentData<LocalTransform>(e).Position;
                if (math.distancesq(p.xz, at.xz) > radius * radius) continue;
                var c = em.GetComponentData<RunaiCaravan>(e);
                if (c.Leg != CaravanLeg.Driving) continue;
                var ahead = c.Outbound != 0 ? c.Post : home;
                var behind = c.Outbound != 0 ? home : c.Post;
                if (!RunaiFleet.Stands(em, behind)) continue;
                float back = math.distancesq(em.GetComponentData<LocalTransform>(behind).Position.xz, p.xz);
                if (RunaiFleet.Stands(em, ahead)
                    && math.distancesq(em.GetComponentData<LocalTransform>(ahead).Position.xz, p.xz) <= back) continue;
                c.Outbound = (byte)(c.Outbound != 0 ? 0 : 1);
                c.Load = 0; c.Good = CaravanGood.None;
                em.SetComponentData(e, c);
            }
        }
    }
}
