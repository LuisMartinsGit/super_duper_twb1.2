// GuildmasterLargesse.cs
// The Guildmaster's level-1 skill, LARGESSE (docs/Design/Sects.md § Sect of Prosperity,
// decision 155): he throws a handful of coins. Enemies round the place where they fall
// drop what they are doing and go for them for the card's duration, then they go on
// with what they were told. Of two throws the last one counts.
//
// HOW THEY ARE LED. The coins are an entity of their own (CoinThrow) and keep the list
// of whom they have drawn (CoinChaser): nothing is added to the soldiers. Whoever is
// drawn walks by the game's own paths, with the coins for his destination and nobody
// for his target. He is told so twice a tick, because others have a say in it too:
//   CoinThrowSystem  before the paths are read. An order that has come in meanwhile is
//                    taken off him and kept for afterwards.
//   CoinHoldSystem   when targets have been looked for, before anybody strikes or shoots.
// So he neither fights nor obeys, and no other system has to know why.
//
// Range, radius, duration, wind-up and cooldown are on Largesse.asset, and as the
// effect's value the seconds the coins fly. Simulation state only. Where many places
// are added up it is done in whole centimetres: the sum of whole numbers is the same in
// whatever order the units lie in memory, and that is not the same on every machine.

using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;
using TheWaningBorder.Abilities;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Navigation;
using TheWaningBorder.World.Terrain;

/// <summary>A handful of coins, in the air or on the ground.</summary>
public struct CoinThrow : IComponentData
{
    public Entity Thrower;
    public Faction Owner;
    public float3 From, To;
    /// <summary>Seconds they still fly, and how many it is in all.</summary>
    public float Flies, Flight;
    /// <summary>Seconds they still draw whom they have drawn, once they have come down.</summary>
    public float Draws;
    public float Radius;
}

/// <summary>What somebody was doing when the coins came down beside him.</summary>
public enum CoinErrand : byte { None = 0, Walk = 1, Move = 2, AttackMove = 3, Attack = 4 }

/// <summary>Somebody on his way to the coins.</summary>
[InternalBufferCapacity(0)]
public struct CoinChaser : IBufferElementData
{
    public Entity Unit;
    /// <summary>What he goes back to afterwards: whom he was to attack, or where he was going.</summary>
    public CoinErrand Errand;
    public Entity Prey;
    public float3 Way;
    /// <summary>His guard point at the last look: every order moves it, a halt too.</summary>
    public float3 Post;
    /// <summary>1 = he is there.</summary>
    public byte There;
}

namespace TheWaningBorder.Sects
{
    public static class GuildmasterLargesse
    {
        /// <summary>By himself he throws only when so many would go.</summary>
        private const int Enough = 3;
        /// <summary>If the straight throw will not do, he tries further and further to both sides, by so many degrees.</summary>
        private const float Aside = 25f;
        private const int Tries = 7;
        /// <summary>He does not throw up or down a cliff.</summary>
        private const float Steepest = 4f;

        // ── his aim ───────────────────────────────────────────────────────

        /// <summary>
        /// Where he would throw by himself (HeroAutoCastSystem): over the heads of the enemies
        /// near him, away from his own side, so that they turn their backs on it. False when
        /// too few would go, or no open ground lies there.
        /// </summary>
        public static bool PickPoint(EntityManager em, Entity hero, AbilityCard card, out float3? aim)
        {
            aim = null;
            if (card.Range <= 0f || card.Radius <= 0f) return false;
            var me = em.GetComponentData<FactionTag>(hero).Value;
            var stands = em.GetComponentData<LocalTransform>(hero);
            float3 at = stands.Position;

            using var foes = SectHeroAbilities.UnitsNear(em, at, card.Range, me, hostile: true);
            if (!Middle(em, foes, soldiersOnly: true, out float2 them, out int many) || many < Enough) return false;
            using var friends = SectHeroAbilities.UnitsNear(em, at, card.Range, me, hostile: false);
            if (!Middle(em, friends, soldiersOnly: false, out float2 us, out _)) us = at.xz;

            float2 way = them - us;
            if (math.lengthsq(way) < 1f) way = them - at.xz;                       // they stand among one another
            if (math.lengthsq(way) < 0.25f) way = math.mul(stands.Rotation, math.forward()).xz;
            way = math.normalizesafe(way, new float2(0f, 1f));

            for (int i = 0; i < Tries; i++)
            {
                float turn = math.radians(Aside * ((i + 1) / 2) * ((i & 1) == 0 ? 1f : -1f));
                math.sincos(turn, out float s, out float c);
                float2 to = at.xz + new float2(way.x * c - way.y * s, way.x * s + way.y * c) * card.Range;
                var p = new float3(to.x, at.y, to.y);
                if (!NavGridQuery.IsWorldStandable(p)) continue;
                p.y = TerrainUtility.GetSurfaceHeight(p.x, p.z, at.y);
                if (math.abs(p.y - at.y) > Steepest) continue;
                if (!TheWaningBorder.World.FogOfWar.FactionSight.CanSee(em, me, p)) continue;
                using var drawn = SectHeroAbilities.UnitsNear(em, p, card.Radius, me, hostile: true);
                int go = 0;
                for (int k = 0; k < drawn.Length; k++) if (Fights(em, drawn[k]) && CanGo(em, drawn[k])) go++;
                if (go < Enough) continue;
                aim = p;
                return true;
            }
            return false;
        }

        /// <summary>The middle of these units, or of the soldiers among them who could go for the coins.</summary>
        private static bool Middle(EntityManager em, NativeList<Entity> units, bool soldiersOnly, out float2 middle, out int many)
        {
            long x = 0, z = 0;
            many = 0;
            for (int i = 0; i < units.Length; i++)
            {
                if (soldiersOnly && !(Fights(em, units[i]) && CanGo(em, units[i]))) continue;
                float3 p = em.GetComponentData<LocalTransform>(units[i]).Position;
                x += (long)math.round(p.x * 100f);
                z += (long)math.round(p.z * 100f);
                many++;
            }
            middle = many > 0 ? new float2(x / (float)many, z / (float)many) * 0.01f : default;
            return many > 0;
        }

        private static bool Fights(EntityManager em, Entity unit)
        {
            var kind = em.GetComponentData<UnitTag>(unit).Class;
            return kind != UnitClass.Worker && kind != UnitClass.Economy && kind != UnitClass.Scout;
        }

        /// <summary>Can he walk to them at all? Not from the top of a wall, not from the engine he
        /// serves there, not out of the air. An Ascended hero cannot be led (Heroes.md § 4).</summary>
        public static bool CanGo(EntityManager em, Entity unit)
        {
            if (!em.HasComponent<Target>(unit) || em.HasComponent<BuildingTag>(unit)) return false;
            if (em.HasComponent<EmplacedEngineTag>(unit) || em.HasComponent<StationaryAutoFire>(unit)) return false;
            if (em.HasComponent<FlyingTag>(unit) || em.HasComponent<TheWaningBorder.Entities.Launched>(unit)) return false;
            if (em.HasComponent<TheWaningBorder.Entities.AscendedHero>(unit)) return false;
            if (em.HasComponent<LayerTraversalState>(unit) || em.HasComponent<ExitingBuilding>(unit)) return false;
            if (TransientState.Active<DeathAnimationState>(em, unit) || CombatDamageHelper.OnWallTop(em, unit)) return false;
            return !em.HasComponent<MoveSpeed>(unit) || em.GetComponentData<MoveSpeed>(unit).Value > 0f;
        }

        // ── the throw ─────────────────────────────────────────────────────

        /// <summary>The coins leave his hand (AbilityEffectExecutor, when the wind-up is over).</summary>
        public static void Throw(EntityManager em, Entity hero, AbilityCard card, float flight, float lasts)
        {
            if (!em.HasComponent<LocalTransform>(hero) || !em.HasComponent<FactionTag>(hero) || lasts <= 0f) return;
            var stands = em.GetComponentData<LocalTransform>(hero);
            float3 from = stands.Position;
            float3 to = em.HasComponent<AbilityAimPoint>(hero)
                ? em.GetComponentData<AbilityAimPoint>(hero).Position
                : from + math.mul(stands.Rotation, math.forward()) * card.Range;
            // He may have gone on since he took aim: they carry no further than they carry.
            float2 d = to.xz - from.xz;
            float far = math.length(d);
            if (card.Range > 0f && far > card.Range) to.xz = from.xz + d * (card.Range / far);
            to.y = TerrainUtility.GetSurfaceHeight(to.x, to.z, to.y);

            var coins = em.CreateEntity();
            em.AddComponentData(coins, new CoinThrow
            {
                Thrower = hero,
                Owner = em.GetComponentData<FactionTag>(hero).Value,
                From = from,
                To = to,
                Flies = math.max(0.01f, flight),
                Flight = math.max(0.01f, flight),
                Draws = lasts,
                Radius = card.Radius,
            });
            em.AddBuffer<CoinChaser>(coins);
        }

        // ── whom they have drawn ──────────────────────────────────────────

        static readonly ComponentType[] QT_Coins = { ComponentType.ReadWrite<CoinThrow>(), ComponentType.ReadWrite<CoinChaser>() };
        static CachedEntityQuery QC_Coins;

        /// <summary>They have come down: every enemy near them goes for them from now on.</summary>
        internal static void ComeDown(EntityManager em, Entity coins, in CoinThrow t)
        {
            using var near = SectHeroAbilities.UnitsNear(em, t.To, t.Radius, t.Owner, hostile: true);
            var drawn = new NativeList<CoinChaser>(near.Length, Allocator.Temp);
            for (int i = 0; i < near.Length; i++)
            {
                var unit = near[i];
                if (!CanGo(em, unit)) continue;
                if (!em.HasComponent<DesiredDestination>(unit)) em.AddComponent<DesiredDestination>(unit);   // he has never walked
                // Who is after other coins leaves them, and what he was told goes with him.
                if (!TakeFrom(em, unit, out var c))
                {
                    c = new CoinChaser { Unit = unit };
                    Heed(em, ref c, t.To, first: true);
                    TransientState.Clear<AbilityCastState>(em, unit);     // a cast is broken as by any new order
                }
                c.There = 0;
                drawn.Add(c);
            }
            em.GetBuffer<CoinChaser>(coins).AddRange(drawn.AsArray());
            drawn.Dispose();
        }

        /// <summary>Before the paths are read: on to the coins, whatever he has been told since.</summary>
        internal static void Lead(EntityManager em, Entity coins, in CoinThrow t)
        {
            var men = new NativeList<CoinChaser>(em.GetBuffer<CoinChaser>(coins).Length, Allocator.Temp);
            men.AddRange(em.GetBuffer<CoinChaser>(coins).AsNativeArray());
            int kept = 0;
            for (int i = 0; i < men.Length; i++)
            {
                var c = men[i];
                if (!Follows(em, c.Unit, t.Owner)) continue;
                Heed(em, ref c, t.To, first: false);
                Point(em, c, t.To);
                men[kept++] = c;
            }
            men.ResizeUninitialized(kept);
            var list = em.GetBuffer<CoinChaser>(coins);
            list.Clear();
            list.AddRange(men.AsArray());
            men.Dispose();
        }

        /// <summary>When targets have been looked for: he takes none. And whom the step has brought there has come.</summary>
        internal static void Hold(EntityManager em, Entity coins, in CoinThrow t)
        {
            using var men = em.GetBuffer<CoinChaser>(coins).ToNativeArray(Allocator.Temp);
            for (int i = 0; i < men.Length; i++)
            {
                var c = men[i];
                if (!Follows(em, c.Unit, t.Owner)) continue;
                if (c.There == 0 && em.GetComponentData<DesiredDestination>(c.Unit).Has == 0)
                {
                    c.There = 1;
                    var list = em.GetBuffer<CoinChaser>(coins);
                    list[i] = c;
                }
                Point(em, c, t.To);
            }
        }

        /// <summary>It is over: everybody goes back to what he was told.</summary>
        internal static void LetGo(EntityManager em, Entity coins, in CoinThrow t)
        {
            using var men = em.GetBuffer<CoinChaser>(coins).ToNativeArray(Allocator.Temp);
            for (int i = 0; i < men.Length; i++)
                if (Follows(em, men[i].Unit, t.Owner)) Resume(em, men[i]);
        }

        /// <summary>One man is no longer after any coins. <paramref name="resume"/>: he goes back to
        /// what he was told; without it he just stands (he has changed sides).</summary>
        public static bool Free(EntityManager em, Entity unit, bool resume)
        {
            if (!TakeFrom(em, unit, out var c)) return false;
            if (resume) Resume(em, c);
            return true;
        }

        public static bool IsDrawn(EntityManager em, Entity unit)
        {
            var q = QC_Coins.Get(em, QT_Coins);
            if (q.IsEmptyIgnoreFilter) return false;
            using var all = q.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < all.Length; i++)
            {
                var men = em.GetBuffer<CoinChaser>(all[i], true);
                for (int k = 0; k < men.Length; k++) if (men[k].Unit == unit) return true;
            }
            return false;
        }

        private static bool TakeFrom(EntityManager em, Entity unit, out CoinChaser c)
        {
            c = default;
            var q = QC_Coins.Get(em, QT_Coins);
            if (q.IsEmptyIgnoreFilter) return false;
            using var all = q.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < all.Length; i++)
            {
                var men = em.GetBuffer<CoinChaser>(all[i]);
                for (int k = 0; k < men.Length; k++)
                {
                    if (men[k].Unit != unit) continue;
                    c = men[k];
                    men.RemoveAt(k);
                    return true;
                }
            }
            return false;
        }

        private static bool Follows(EntityManager em, Entity unit, Faction thrower)
            => em.Exists(unit) && em.HasComponent<Health>(unit) && em.GetComponentData<Health>(unit).Value > 0
               && !TransientState.Active<DeathAnimationState>(em, unit)
               && em.HasComponent<DesiredDestination>(unit) && em.HasComponent<Target>(unit)
               && Alliances.AreHostile(thrower, em.GetComponentData<FactionTag>(unit).Value);

        private static void Point(EntityManager em, in CoinChaser c, float3 coins)
        {
            em.SetComponentData(c.Unit, new Target { Value = Entity.Null });
            var to = new DesiredDestination { Position = coins, Has = 1 };
            if (c.There != 0)
            {
                // Standing there he looks as if his order were done. If more are waiting in his
                // queue the next one would come up: so to the queue he is still on his way.
                to.Position = em.GetComponentData<LocalTransform>(c.Unit).Position;
                to.Has = (byte)(TransientState.Active<CommandQueueActive>(em, c.Unit) ? 1 : 0);
            }
            em.SetComponentData(c.Unit, to);
        }

        /// <summary>
        /// Takes his orders off him and notes them. The first time it is what he was doing when
        /// the coins came down, afterwards only what has been added since. In a formation he
        /// cannot stay: it would lead him along.
        /// </summary>
        private static void Heed(EntityManager em, ref CoinChaser c, float3 coins, bool first)
        {
            var unit = c.Unit;
            bool posted = TransientState.Active<GuardPoint>(em, unit) && em.GetComponentData<GuardPoint>(unit).Has != 0;
            float3 post = posted ? em.GetComponentData<GuardPoint>(unit).Position : default;
            var dest = em.GetComponentData<DesiredDestination>(unit);
            bool goes = dest.Has != 0 && math.distancesq(dest.Position.xz, coins.xz) > 0.01f;

            if (TransientState.Active<AttackCommand>(em, unit))
            {
                c.Errand = CoinErrand.Attack;
                c.Prey = em.GetComponentData<AttackCommand>(unit).Target;
            }
            else if (TransientState.Active<MoveCommand>(em, unit))
            {
                c.Errand = CoinErrand.Move;
                c.Way = em.GetComponentData<MoveCommand>(unit).Destination;
            }
            else if (TransientState.Active<AttackMoveCommand>(em, unit))
            {
                c.Errand = CoinErrand.AttackMove;
                c.Way = em.GetComponentData<AttackMoveCommand>(unit).Destination;
            }
            else if (TransientState.Active<UserMoveOrder>(em, unit) && (goes || posted))
            {
                c.Errand = CoinErrand.Move;
                c.Way = goes ? dest.Position : post;
            }
            else if (TransientState.Active<AttackMoveTag>(em, unit) && (goes || posted))
            {
                c.Errand = CoinErrand.AttackMove;
                c.Way = posted ? post : dest.Position;      // he may be chasing somebody beside his road
            }
            else if (first)
            {
                // Nobody has sent him: a Worker on his way, somebody going back to his post.
                c.Errand = goes && em.GetComponentData<Target>(unit).Value == Entity.Null ? CoinErrand.Walk : CoinErrand.None;
                c.Way = dest.Position;
            }
            else if (math.distancesq(post.xz, c.Post.xz) > 0.01f) c.Errand = CoinErrand.None;     // he has been told to halt

            c.Post = post;
            TransientState.Clear<AttackCommand>(em, unit);
            TransientState.Clear<MoveCommand>(em, unit);
            TransientState.Clear<AttackMoveCommand>(em, unit);
            TransientState.Clear<UserMoveOrder>(em, unit);
            TransientState.Clear<AttackMoveTag>(em, unit);
            TransientState.Clear<FormationMemberState>(em, unit);
            TransientState.Clear<FormationSpeedOverride>(em, unit);
        }

        private static void Resume(EntityManager em, in CoinChaser c)
        {
            var unit = c.Unit;
            em.SetComponentData(unit, new Target { Value = Entity.Null });
            em.SetComponentData(unit, new DesiredDestination { Position = c.Way, Has = (byte)(c.Errand == CoinErrand.None || c.Errand == CoinErrand.Attack ? 0 : 1) });
            switch (c.Errand)
            {
                case CoinErrand.Move: TransientState.SetFlag<UserMoveOrder>(em, unit); break;
                case CoinErrand.AttackMove: TransientState.SetFlag<AttackMoveTag>(em, unit); break;
                case CoinErrand.Attack:
                    if (em.Exists(c.Prey) && em.HasComponent<Health>(c.Prey) && em.GetComponentData<Health>(c.Prey).Value > 0
                        && AttackCommandHelper.CanExecute(em, unit, c.Prey))
                        AttackCommandHelper.Execute(em, unit, c.Prey);
                    break;
            }
        }
    }

    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateBefore(typeof(GoalFlowFieldSystem))]
    public partial class CoinThrowSystem : SystemBase
    {
        private EntityQuery _coins;

        protected override void OnCreate()
            => _coins = GetEntityQuery(ComponentType.ReadWrite<CoinThrow>(), ComponentType.ReadWrite<CoinChaser>());

        protected override void OnUpdate()
        {
            if (_coins.IsEmptyIgnoreFilter) return;
            float dt = SystemAPI.Time.DeltaTime;
            if (dt <= 0f) return;
            var em = EntityManager;
            using var all = InOrder(em, _coins);
            for (int i = 0; i < all.Length; i++)
            {
                var coins = all[i];
                var t = em.GetComponentData<CoinThrow>(coins);
                bool fly = t.Flies > 0f;
                if (fly) t.Flies -= dt; else t.Draws -= dt;
                em.SetComponentData(coins, t);
                if (t.Flies > 0f) continue;
                if (fly) GuildmasterLargesse.ComeDown(em, coins, t);
                else if (t.Draws <= 0f)
                {
                    GuildmasterLargesse.LetGo(em, coins, t);
                    em.DestroyEntity(coins);
                    continue;
                }
                GuildmasterLargesse.Lead(em, coins, t);
            }
        }

        /// <summary>By the number of who threw them: if two handfuls come down in one tick, everybody's machine has the same one last.</summary>
        internal static NativeList<Entity> InOrder(EntityManager em, EntityQuery query)
        {
            var all = new NativeList<Entity>(4, Allocator.Temp);
            using var found = query.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < found.Length; i++)
            {
                long key = StableOrder.KeyOf(em, em.GetComponentData<CoinThrow>(found[i]).Thrower);
                int at = all.Length;
                while (at > 0 && StableOrder.KeyOf(em, em.GetComponentData<CoinThrow>(all[at - 1]).Thrower) > key) at--;
                all.Add(default);
                for (int k = all.Length - 1; k > at; k--) all[k] = all[k - 1];
                all[at] = found[i];
            }
            return all;
        }
    }

    [UpdateInGroup(typeof(SimulationSystemGroup))]
    [UpdateAfter(typeof(TargetingSystem))]
    [UpdateBefore(typeof(MeleeCombatSystem))]
    [UpdateBefore(typeof(RangedCombatSystem))]
    public partial class CoinHoldSystem : SystemBase
    {
        private EntityQuery _coins;

        protected override void OnCreate()
            => _coins = GetEntityQuery(ComponentType.ReadWrite<CoinThrow>(), ComponentType.ReadWrite<CoinChaser>());

        protected override void OnUpdate()
        {
            if (_coins.IsEmptyIgnoreFilter) return;
            var em = EntityManager;
            using var all = _coins.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < all.Length; i++)
            {
                var t = em.GetComponentData<CoinThrow>(all[i]);
                if (t.Flies <= 0f) GuildmasterLargesse.Hold(em, all[i], t);
            }
        }
    }
}
