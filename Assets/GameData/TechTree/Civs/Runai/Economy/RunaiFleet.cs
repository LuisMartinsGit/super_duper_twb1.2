// RunaiFleet.cs
// The rules of the Runai fleet (docs/Design/Age_1_Runai.md §3.2-3.4): how many
// caravans there are, where they drive, what they carry, what a trip pays, and
// what a player can tell them. The simulation (RunaiTradeSystem), the computer
// player and the panels all ask here, so a card never shows another number than
// the one that is paid.

using System.Collections.Generic;
using TheWaningBorder.Core;
using TheWaningBorder.Data;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.World.Roads;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using UnityEngine;

namespace TheWaningBorder.Runai
{
    /// <summary>What a player tells a caravan or, at the Crossing, the fleet.
    /// Travels in a lockstep command: the numbers stay.</summary>
    public enum CaravanOp : byte
    {
        None = 0,
        Good = 1,        // actor: caravan, arg: CaravanGood it carries from the next loading
        Post = 2,        // actor: caravan, target: the post it drives to from now on
        OwnRoad = 3,     // actor: caravan: it looks for its own road again
        OneMore = 4,     // actor: Thessara's Crossing, arg: CaravanGood one more is to carry
        OneFewer = 5,    // actor: Thessara's Crossing, arg: CaravanGood one fewer is to carry
    }

    public static class RunaiFleet
    {
        private static RunaiTradeSystemConfig Cfg => RunaiTradeSystem.Cfg;

        // ── research ───────────────────────────────────────────────────

        private static readonly string[] CaravanTechs = { "Runai_Caravans1", "Runai_Caravans2", "Runai_Caravans3" };
        private static readonly string[] LoadTechs = { "Runai_Loads1", "Runai_Loads2", "Runai_Loads3" };
        private static readonly string[] EscortTechs = { "Runai_Escort1", "Runai_Escort2", "Runai_Escort3" };

        /// <summary>How many steps of a line the faction has (the highest one counts).</summary>
        private static int Step(Faction f, string[] line)
        {
            for (int k = line.Length - 1; k >= 0; k--)
                if (RunaiTradeSystem.Researched(f, line[k])) return k + 1;
            return 0;
        }

        /// <summary>How many caravans the faction keeps.</summary>
        public static int Size(Faction f)
        {
            var n = Cfg.fleetByLevel;
            return n == null || n.Length == 0 ? 0 : n[math.min(Step(f, CaravanTechs), n.Length - 1)];
        }

        /// <summary>What a load is worth: 1 without Bigger Loads.</summary>
        public static float LoadMultiplier(Faction f)
        {
            var m = Cfg.loadMultipliers;
            return m == null || m.Length == 0 ? 1f : m[math.min(Step(f, LoadTechs), m.Length - 1)];
        }

        /// <summary>The squad of one caravan: x guards, y archers, z riders.</summary>
        public static Vector3Int Squad(Faction f)
        {
            var s = Cfg.escortSquads;
            return s == null || s.Length == 0 ? default : s[math.min(Step(f, EscortTechs), s.Length - 1)];
        }

        /// <summary>Swift Wheels on a cart's own speed (each step a part of that, not of the last).</summary>
        public static float WheelsMultiplier(Faction f)
            => 1f + ((RunaiTradeSystem.Researched(f, "Runai_SwiftWheels") ? Cfg.swiftWheelsSpeedPct : 0f)
                     + (RunaiTradeSystem.Researched(f, "Runai_SwiftWheels2") ? Cfg.swiftWheels2SpeedPct : 0f)) / 100f;

        /// <summary>A caravan's speed on the open road, metres a second.</summary>
        public static float Speed(Faction f) => TechCatalog.Unit(RunaiCaravanUnit.Id).speed * WheelsMultiplier(f);

        // ── what a trip pays (§3.3) ────────────────────────────────────

        /// <summary>The road between a post and home. Home is always asked for as
        /// the goal: the road graph keeps one tree for each goal.</summary>
        public static float Road(float3 post, float3 home) => RoadGraphSystem.RoadDistance(post, home);

        /// <summary>Units a trip over a road this long is worth, before Bigger Loads.</summary>
        public static float Pay(float road)
        {
            float r = math.min(road, math.max(1f, Cfg.roadCap));
            return Cfg.payPerMetre * r * (1f + r / math.max(1f, Cfg.bonusLength));
        }

        /// <summary>The most a trip can pay: the longest road that counts, all research done.</summary>
        public static float BestTrip
        {
            get
            {
                var m = Cfg.loadMultipliers;
                return Pay(Cfg.roadCap) * (m == null || m.Length == 0 ? 1f : m[m.Length - 1]);
            }
        }

        /// <summary>Seconds from one loading to the next: the drive and the standing.</summary>
        public static float TripSeconds(float road, float speed)
            => road / math.max(0.1f, speed) + math.max(0f, Cfg.loadSeconds);

        /// <summary>What a caravan on such a road brings in a minute.</summary>
        public static float PerMinute(float road, float loadMultiplier, float speed)
            => Pay(road) * loadMultiplier * 60f / math.max(1f, TripSeconds(road, speed));

        public static Cost CostOf(CaravanGood good, int units) => new Cost
        {
            Supplies = good == CaravanGood.Supplies ? units : 0,
            Iron = good == CaravanGood.Iron ? units : 0,
            Veilstone = good == CaravanGood.Veilstone ? units : 0,
        };

        // ── the two ends of a road ─────────────────────────────────────

        static readonly ComponentType[] QT_Crossings = Finished(ComponentType.ReadOnly<ThessarasCrossingTag>());
        static readonly ComponentType[] QT_Halls = Finished(ComponentType.ReadOnly<HallTag>());
        static readonly ComponentType[] QT_Huts = Finished(ComponentType.ReadOnly<GathererHutTag>());
        static readonly ComponentType[] QT_Mines = Finished(ComponentType.ReadOnly<MineTag>());
        static readonly ComponentType[] QT_Sanctuaries = Finished(ComponentType.ReadOnly<RunaiSanctuaryTag>());
        static CachedEntityQuery QC_Crossings, QC_Halls, QC_Huts, QC_Mines, QC_Sanctuaries;

        private static ComponentType[] Finished(ComponentType what) => new[]
        {
            what, ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<Health>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.Exclude<UnderConstruction>(),
        };

        /// <summary>Where the faction's caravans live: Thessara's Crossing, and
        /// while that is down the Fortress. Null with neither.</summary>
        public static Entity HomeOf(EntityManager em, Faction f)
        {
            var e = First(em, QC_Crossings.Get(em, QT_Crossings), f);
            return e != Entity.Null ? e : First(em, QC_Halls.Get(em, QT_Halls), f);
        }

        private static Entity First(EntityManager em, EntityQuery q, Faction f)
        {
            if (q.IsEmptyIgnoreFilter) return Entity.Null;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            Entity best = Entity.Null;
            for (int i = 0; i < ents.Length; i++)
                if (facs[i].Value == f && hps[i].Value > 0
                    && (best == Entity.Null || StableOrder.KeyOf(em, ents[i]) < StableOrder.KeyOf(em, best)))
                    best = ents[i];
            return best;
        }

        /// <summary>Everything the faction's caravans can drive to, by network number:
        /// its finished Trading Posts, Mines and Sanctuaries, spent ones too.</summary>
        public static void PostsOf(EntityManager em, Faction f, List<Entity> into)
        {
            into.Clear();
            var all = new NativeList<Entity>(32, Allocator.Temp);
            Collect(QC_Huts.Get(em, QT_Huts), f, all);
            Collect(QC_Mines.Get(em, QT_Mines), f, all);
            Collect(QC_Sanctuaries.Get(em, QT_Sanctuaries), f, all);
            StableOrder.Sort(em, all);
            for (int i = 0; i < all.Length; i++) into.Add(all[i]);
            all.Dispose();
        }

        private static void Collect(EntityQuery q, Faction f, NativeList<Entity> into)
        {
            if (q.IsEmptyIgnoreFilter) return;
            using var ents = q.ToEntityArray(Allocator.Temp);
            using var facs = q.ToComponentDataArray<FactionTag>(Allocator.Temp);
            using var hps = q.ToComponentDataArray<Health>(Allocator.Temp);
            for (int i = 0; i < ents.Length; i++)
                if (facs[i].Value == f && hps[i].Value > 0) into.Add(ents[i]);
        }

        /// <summary>Can a caravan of this faction drive to that building?</summary>
        public static bool IsPost(EntityManager em, Entity e, Faction f)
            => Stands(em, e) && em.HasComponent<FactionTag>(e) && em.GetComponentData<FactionTag>(e).Value == f
               && (em.HasComponent<GathererHutTag>(e) || em.HasComponent<MineTag>(e) || em.HasComponent<RunaiSanctuaryTag>(e));

        /// <summary>A finished building that still stands.</summary>
        public static bool Stands(EntityManager em, Entity e)
            => e != Entity.Null && em.Exists(e) && em.HasComponent<LocalTransform>(e) && !em.HasComponent<UnderConstruction>(e)
               && em.HasComponent<Health>(e) && em.GetComponentData<Health>(e).Value > 0;

        // ── what it chooses by itself ──────────────────────────────────

        /// <summary>The road a caravan takes when nobody names one: what brings most
        /// in a minute, each other caravan on it making it a worse choice. So the long
        /// roads are taken one by one, and shared before a short one is taken.</summary>
        public static Entity AutoPost(EntityManager em, Faction f, List<RunaiFleetSlot> slots, int self,
                                      List<Entity> posts, Entity home)
        {
            if (home == Entity.Null) return Entity.Null;
            float3 hp = em.GetComponentData<LocalTransform>(home).Position;
            float speed = Speed(f);
            Entity best = Entity.Null;
            float bestScore = 0f;
            for (int p = 0; p < posts.Count; p++)
            {
                int others = 0;
                for (int i = 0; i < slots.Count; i++)
                    if (i != self && slots[i].Post == posts[p]) others++;
                float road = Road(em.GetComponentData<LocalTransform>(posts[p]).Position, hp);
                float score = PerMinute(road, 1f, speed) / (1f + Cfg.sharePenalty * others);
                if (best == Entity.Null || score > bestScore) { best = posts[p]; bestScore = score; }
            }
            return best;
        }

        /// <summary>What a new caravan carries until it is told: what the fewest
        /// others do, veilstone first.</summary>
        public static CaravanGood AutoGood(List<RunaiFleetSlot> slots, int self)
        {
            int s = 0, i = 0, v = 0;
            for (int k = 0; k < slots.Count; k++)
            {
                if (k == self) continue;
                if (slots[k].Good == CaravanGood.Supplies) s++;
                else if (slots[k].Good == CaravanGood.Iron) i++;
                else if (slots[k].Good == CaravanGood.Veilstone) v++;
            }
            return v <= s && v <= i ? CaravanGood.Veilstone : s <= i ? CaravanGood.Supplies : CaravanGood.Iron;
        }

        // ── the slots ──────────────────────────────────────────────────

        public static bool TryGetSlots(EntityManager em, Faction f, out DynamicBuffer<RunaiFleetSlot> slots)
        {
            slots = default;
            if (!FactionEconomy.TryGetBank(em, f, out var bank) || !em.HasBuffer<RunaiFleetSlot>(bank)) return false;
            slots = em.GetBuffer<RunaiFleetSlot>(bank);
            return true;
        }

        /// <summary>How many of the faction's caravans carry that good.</summary>
        public static int CountOf(EntityManager em, Faction f, CaravanGood good)
        {
            if (!TryGetSlots(em, f, out var slots)) return 0;
            int n = 0;
            for (int i = 0; i < slots.Length; i++) if (slots[i].Good == good) n++;
            return n;
        }

        // ── orders ─────────────────────────────────────────────────────

        public static bool IsCaravan(EntityManager em, Entity e)
            => e != Entity.Null && em.Exists(e) && em.HasComponent<RunaiCaravan>(e) && em.HasComponent<FactionTag>(e)
               && em.GetComponentData<Health>(e).Value > 0;

        /// <summary>Checked where an order is given and again where it is carried out.</summary>
        public static bool IsValid(EntityManager em, Entity actor, Entity target, CaravanOp op, int arg)
        {
            if (actor == Entity.Null || !em.Exists(actor) || !em.HasComponent<FactionTag>(actor)) return false;
            bool aGood = arg >= (int)CaravanGood.Supplies && arg <= (int)CaravanGood.Veilstone;
            switch (op)
            {
                case CaravanOp.Good: return aGood && IsCaravan(em, actor);
                case CaravanOp.Post: return IsCaravan(em, actor) && IsPost(em, target, em.GetComponentData<FactionTag>(actor).Value);
                case CaravanOp.OwnRoad: return IsCaravan(em, actor);
                case CaravanOp.OneMore:
                case CaravanOp.OneFewer: return aGood && em.HasComponent<ThessarasCrossingTag>(actor) && Stands(em, actor);
                default: return false;
            }
        }

        /// <summary>Runs on every peer, from the lockstep command.</summary>
        public static void Execute(EntityManager em, Entity actor, Entity target, CaravanOp op, int arg)
        {
            if (!IsValid(em, actor, target, op, arg)) return;
            if (!TryGetSlots(em, em.GetComponentData<FactionTag>(actor).Value, out var slots)) return;
            var good = (CaravanGood)arg;
            if (op == CaravanOp.OneMore || op == CaravanOp.OneFewer)
            {
                var from = op == CaravanOp.OneMore ? MostCarried(slots, good) : good;
                var to = op == CaravanOp.OneMore ? good : FewestCarry(slots, good);
                int who = WhichOf(em, slots, from);
                if (who < 0) return;
                var changed = slots[who];
                changed.Good = to;
                slots[who] = changed;
                return;
            }
            int own = em.GetComponentData<RunaiCaravan>(actor).Slot;
            if (own < 0 || own >= slots.Length || slots[own].Caravan != actor) return;
            var s = slots[own];
            switch (op)
            {
                case CaravanOp.Good: s.Good = good; break;
                case CaravanOp.Post: s.Post = target; s.PostChosen = 1; break;
                case CaravanOp.OwnRoad: s.PostChosen = 0; break;
            }
            slots[own] = s;
        }

        private static int Count(DynamicBuffer<RunaiFleetSlot> slots, CaravanGood good)
        {
            int n = 0;
            for (int i = 0; i < slots.Length; i++) if (slots[i].Good == good) n++;
            return n;
        }

        private static CaravanGood MostCarried(DynamicBuffer<RunaiFleetSlot> slots, CaravanGood but)
        {
            var best = CaravanGood.None; int most = 0;
            for (var g = CaravanGood.Supplies; g <= CaravanGood.Veilstone; g++)
            {
                if (g == but) continue;
                int n = Count(slots, g);
                if (n > most) { most = n; best = g; }
            }
            return best;
        }

        private static CaravanGood FewestCarry(DynamicBuffer<RunaiFleetSlot> slots, CaravanGood but)
        {
            var best = CaravanGood.None; int fewest = int.MaxValue;
            // Veilstone first, as when a caravan chooses for itself.
            for (int k = 0; k < 3; k++)
            {
                var g = k == 0 ? CaravanGood.Veilstone : k == 1 ? CaravanGood.Supplies : CaravanGood.Iron;
                if (g == but) continue;
                int n = Count(slots, g);
                if (n < fewest) { fewest = n; best = g; }
            }
            return best;
        }

        /// <summary>The caravan with that good that changes soonest: one that stands
        /// loading or is not on the road at all, then the first.</summary>
        private static int WhichOf(EntityManager em, DynamicBuffer<RunaiFleetSlot> slots, CaravanGood good)
        {
            if (good == CaravanGood.None) return -1;
            int first = -1;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].Good != good) continue;
                bool soon = !IsCaravan(em, slots[i].Caravan)
                            || em.GetComponentData<RunaiCaravan>(slots[i].Caravan).Leg == CaravanLeg.Loading;
                if (soon) return i;
                if (first < 0) first = i;
            }
            return first;
        }

        // ── what the panels show ───────────────────────────────────────

        /// <summary>A caravan as its card shows it.</summary>
        public struct Card
        {
            /// <summary>On board, or what it is being loaded with.</summary>
            public CaravanGood Good;
            /// <summary>What it takes from the next loading on.</summary>
            public CaravanGood Next;
            public bool Loading, Outbound, PostChosen;
            /// <summary>Where it drives (or will, once loaded), and the post at the far end of its road.</summary>
            public Entity To, Post;
            /// <summary>What this trip pays when it arrives; 0 = it carries nothing.</summary>
            public int Pays;
            public float Road, PerMinute;
            public int Soldiers, Called, Squad;
            /// <summary>0..1 while it is loaded.</summary>
            public float Loaded;
        }

        /// <summary>Presentation only.</summary>
        public static bool TryDescribe(EntityManager em, Entity caravan, out Card card)
        {
            card = default;
            if (!IsCaravan(em, caravan)) return false;
            var f = em.GetComponentData<FactionTag>(caravan).Value;
            var c = em.GetComponentData<RunaiCaravan>(caravan);
            if (!TryGetSlots(em, f, out var slots) || c.Slot < 0 || c.Slot >= slots.Length) return false;
            var s = slots[c.Slot];
            var home = HomeOf(em, f);
            card.Loading = c.Leg == CaravanLeg.Loading;
            card.Outbound = c.Outbound != 0;
            card.PostChosen = s.PostChosen != 0;
            card.Next = s.Good;
            card.Good = card.Loading ? s.Good : c.Good;
            card.Post = card.Outbound && card.Loading ? s.Post : c.Post;
            card.To = card.Outbound ? card.Post : home;
            card.Loaded = card.Loading ? math.saturate(c.Waited / math.max(0.1f, Cfg.loadSeconds)) : 1f;
            float load = LoadMultiplier(f);
            if (card.Loading)
            {
                if (Stands(em, card.Post) && home != Entity.Null)
                    card.Road = Road(em.GetComponentData<LocalTransform>(card.Post).Position,
                                     em.GetComponentData<LocalTransform>(home).Position);
                card.Pays = (int)math.round(Pay(card.Road) * load);
            }
            else { card.Road = c.Road; card.Pays = c.Load; }
            card.PerMinute = PerMinute(card.Road, load, Speed(f));
            var squad = Squad(f);
            card.Squad = squad.x + squad.y + squad.z;
            RunaiTradeSystem.CountSquad(em, f, c.Slot, out card.Soldiers, out card.Called);
            return true;
        }

        /// <summary>What a post's road is worth to a caravan now. Presentation only.</summary>
        public static bool TryDescribeRoad(EntityManager em, Faction f, Entity post, out float road, out int trip, out int perMinute)
        {
            road = 0f; trip = perMinute = 0;
            var home = HomeOf(em, f);
            if (home == Entity.Null || !IsPost(em, post, f)) return false;
            road = Road(em.GetComponentData<LocalTransform>(post).Position, em.GetComponentData<LocalTransform>(home).Position);
            float load = LoadMultiplier(f);
            trip = (int)math.round(Pay(road) * load);
            perMinute = (int)math.round(PerMinute(road, load, Speed(f)));
            return true;
        }

        /// <summary>What the faction's caravans bring in a minute on the roads they have
        /// now, if nobody stops them. Presentation and the computer player's plans.</summary>
        public static void ExpectedPerMinute(EntityManager em, Faction f, out float supplies, out float iron, out float veilstone)
        {
            supplies = iron = veilstone = 0f;
            if (!TryGetSlots(em, f, out var slots) || slots.Length == 0) return;
            var home = HomeOf(em, f);
            if (home == Entity.Null) return;
            float3 hp = em.GetComponentData<LocalTransform>(home).Position;
            float load = LoadMultiplier(f), speed = Speed(f);
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i];
                if (!IsCaravan(em, s.Caravan) || !Stands(em, s.Post)) continue;
                float rate = PerMinute(Road(em.GetComponentData<LocalTransform>(s.Post).Position, hp), load, speed);
                if (s.Good == CaravanGood.Supplies) supplies += rate;
                else if (s.Good == CaravanGood.Iron) iron += rate;
                else if (s.Good == CaravanGood.Veilstone) veilstone += rate;
            }
        }
    }
}
