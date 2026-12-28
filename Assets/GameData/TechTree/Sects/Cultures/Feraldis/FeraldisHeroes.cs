// FeraldisHeroes.cs
// What the heroes of the four Feraldis sects do (docs/Design/Sects.md § 6):
//
//   War    Drovemaster  Whip Hand, Come to Heel, Up Again, The Last Levy
//   Ash    Cinderwife   Coalbearer, Furrow, Kindle, The World Alight
//   Ruin   Wrecker      Loose Stones, Stay Down, Breach, Let It Fall
//   Wrath  Penitent     Open Wounds, Take It On, Give Back, The Full Account
//
// Cards hold the numbers. The level-1 passives are asked for where a blow, a fire
// or a building's armour is worked out; what lasts is ticked by FeraldisHeroSystem.
// Below level 10 each casts itself: Decide is HeroAutoCastSystem's rule for them.
// Replicated state only, and of equals the one with the lower network number (StableOrder):
// the same on every peer, and after a saved game.

using TheWaningBorder.Abilities;
using TheWaningBorder.Combat;
using TheWaningBorder.Core;
using TheWaningBorder.Core.Commands.Types;
using TheWaningBorder.Core.Localization;
using TheWaningBorder.Economy;
using TheWaningBorder.Entities;
using TheWaningBorder.Influence;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Transforms;

namespace TheWaningBorder.Sects
{
    public static class FeraldisHeroes
    {
        private static FeraldisSectsConfig Cfg => FeraldisSects.Cfg;

        static readonly ComponentType[] QT_Heroes =
        {
            ComponentType.ReadOnly<SectHeroTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Heroes;

        static readonly ComponentType[] QT_Units =
        {
            ComponentType.ReadOnly<UnitTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Units;

        static readonly ComponentType[] QT_Buildings =
        {
            ComponentType.ReadOnly<BuildingTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Buildings;

        static readonly ComponentType[] QT_Giants =
        {
            ComponentType.ReadOnly<GreatUnit>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadWrite<Health>(),
        };
        static CachedEntityQuery QC_Giants;

        static readonly ComponentType[] QT_Accounts =
        {
            ComponentType.ReadWrite<AccountRow>(), ComponentType.ReadOnly<FactionTag>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Accounts;

        static readonly ComponentType[] QT_Slaves =
        {
            ComponentType.ReadOnly<SlaveTag>(), ComponentType.ReadOnly<FactionTag>(),
            ComponentType.ReadOnly<LocalTransform>(), ComponentType.ReadOnly<Health>(),
        };
        static CachedEntityQuery QC_Slaves;

        // ── what they are asked ───────────────────────────────────────────

        internal static float3 At(EntityManager em, Entity e) => em.GetComponentData<LocalTransform>(e).Position;
        internal static Faction Of(EntityManager em, Entity e) => em.GetComponentData<FactionTag>(e).Value;
        internal static bool Alive(EntityManager em, Entity e)
            => e != Entity.Null && em.Exists(e) && em.HasComponent<Health>(e) && em.GetComponentData<Health>(e).Value > 0
               && !TransientState.Active<DeathAnimationState>(em, e);

        /// <summary>The living heroes of one sect.</summary>
        internal static NativeList<Entity> Heroes(EntityManager em, string sect)
        {
            var found = new NativeList<Entity>(4, Allocator.Temp);
            var q = QC_Heroes.Get(em, QT_Heroes);
            if (q.IsEmptyIgnoreFilter) return found;
            int index = SectConfig.IndexOf(sect);
            using var ents = q.ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
                if (em.GetComponentData<SectHeroTag>(e).SectIndex == index && Alive(em, e)) found.Add(e);
            return found;
        }

        private static bool Near(EntityManager em, string sect, AbilityCard card, float3 at, Faction owner, bool hostile)
        {
            if (card == null) return false;
            using var heroes = Heroes(em, sect);
            foreach (var h in heroes)
            {
                var f = Of(em, h);
                if ((hostile ? Alliances.AreHostile(f, owner) : f == owner)
                    && math.distancesq(At(em, h).xz, at.xz) <= card.Radius * card.Radius) return true;
            }
            return false;
        }

        /// <summary>Whip Hand on a Thrall, Open Wounds on the Penitent: what their blow is worth.</summary>
        internal static float Strength(EntityManager em, Entity attacker, Faction faction)
        {
            if (em.HasComponent<ThrallTag>(attacker))
            {
                var whip = AbilityCatalog.Get("Whip Hand");
                return Near(em, SectConfig.War, whip, At(em, attacker), faction, hostile: false)
                    ? 1f + whip.EffectValue(AbilityEffectKind.WhipHand) / 100f : 1f;
            }
            if (!em.HasComponent<PenitentPain>(attacker)) return 1f;
            var hp = em.GetComponentData<Health>(attacker);
            var card = AbilityCatalog.Get("Open Wounds");
            return card == null || hp.Max <= 0 ? 1f
                : 1f + card.EffectValue(AbilityEffectKind.OpenWounds) / 100f * math.saturate(1f - hp.Value / (float)hp.Max);
        }

        /// <summary>Coalbearer: fire close to a Cinderwife does more to her enemies.</summary>
        internal static float FireShare(EntityManager em, Entity victim)
        {
            if (!em.HasComponent<FactionTag>(victim) || !em.HasComponent<LocalTransform>(victim)) return 1f;
            var card = AbilityCatalog.Get("Coalbearer");
            return Near(em, SectConfig.Ash, card, At(em, victim), Of(em, victim), hostile: true)
                ? 1f + card.EffectValue(AbilityEffectKind.Coalbearer) / 100f : 1f;
        }

        /// <summary>Loose Stones: what is left of a building's armour.</summary>
        public static int Armour(EntityManager em, Entity target, int armour)
            => armour > 0 && TransientState.Active<LooseStones>(em, target)
                ? (int)math.round(armour * em.GetComponentData<LooseStones>(target).ArmourLeft) : armour;

        /// <summary>Take It On: what a giant or hero still takes itself.</summary>
        public static float IncomingMultiplier(EntityManager em, Entity target)
        {
            if (!TransientState.Active<TakenOn>(em, target)) return 1f;
            var t = em.GetComponentData<TakenOn>(target);
            return Alive(em, t.Bearer) ? 1f - t.Share : 1f;
        }

        /// <summary>The Full Account: a blow or shot of an enemy is written down
        /// with every Penitent of the player it struck.</summary>
        public static void Note(EntityManager em, Entity attacker, Entity victim, int dealt)
        {
            var q = QC_Accounts.Get(em, QT_Accounts);
            if (dealt <= 0 || q.IsEmptyIgnoreFilter || attacker == Entity.Null || !em.Exists(attacker)
                || !em.HasComponent<FactionTag>(attacker) || !em.HasComponent<FactionTag>(victim)) return;
            var struck = Of(em, victim);
            if (!Alliances.AreHostile(struck, Of(em, attacker))) return;
            using var ents = q.ToEntityArray(Allocator.Temp);
            foreach (var p in ents)
            {
                if (Of(em, p) != struck || em.GetComponentData<Health>(p).Value <= 0) continue;
                var rows = em.GetBuffer<AccountRow>(p);
                int at = -1;
                for (int i = 0; i < rows.Length && at < 0; i++) if (rows[i].Debtor == attacker) at = i;
                if (at < 0)
                {
                    var made = new AccountRow { Debtor = attacker };
                    made.Parts.Add(dealt);
                    rows.Add(made);
                    continue;
                }
                var row = rows[at];
                if (row.Parts.Length == 0) row.Parts.Add(dealt); else row.Parts[0] += dealt;
                rows[at] = row;
            }
        }

        // ── when they cast by themselves ──────────────────────────────────

        /// <summary>One of these cards? Then <paramref name="cast"/> says whether now
        /// is the time for it (HeroAutoCastSystem).</summary>
        public static bool Decide(EntityManager em, Entity hero, AbilityCard card, bool enemies,
            out bool cast, out Entity target, out float3? aim)
        {
            target = Entity.Null;
            aim = null;
            cast = false;
            if (card.HasEffect(AbilityEffectKind.TheCall)) cast = enemies && HasCallable(em, hero);
            else if (card.HasEffect(AbilityEffectKind.UpAgain)) cast = false;   // answers a death, see RaiseFallen
            else if (card.HasEffect(AbilityEffectKind.Furrow)) cast = enemies && FindFurrow(em, hero, card, out aim);
            else if (card.HasEffect(AbilityEffectKind.Kindle)) cast = enemies && (target = KindleTarget(em, hero, card)) != Entity.Null;
            else if (card.HasEffect(AbilityEffectKind.StayDown)) cast = (target = BuildingToStop(em, hero, card)) != Entity.Null;
            else if (card.HasEffect(AbilityEffectKind.Breach)) cast = (target = WallToBreach(em, hero, card)) != Entity.Null;
            else if (card.HasEffect(AbilityEffectKind.TakeItOn)) cast = (target = OneInNeed(em, hero, card)) != Entity.Null;
            else if (card.HasEffect(AbilityEffectKind.GiveBack))
                cast = enemies && em.HasComponent<PenitentPain>(hero)
                       && em.GetComponentData<PenitentPain>(hero).Total >= Cfg.giveBackAfter
                       && (target = GiveBackTarget(em, hero)) != Entity.Null;
            else return false;
            return true;
        }

        /// <summary>A computer player's level-10 cast: is it worth it now?</summary>
        public static bool WorthCasting(EntityManager em, Entity hero, AbilityCard card)
        {
            if (card.HasEffect(AbilityEffectKind.TheLastLevy))
            {
                using var slaves = Slaves(em, Of(em, hero), At(em, hero));
                return slaves.Length >= Cfg.levyWorthSlaves;
            }
            if (!card.HasEffect(AbilityEffectKind.TheFullAccount) || !em.HasBuffer<AccountRow>(hero)) return true;
            int owed = 0;
            foreach (var row in em.GetBuffer<AccountRow>(hero, true)) owed += row.Total;
            return owed >= Cfg.accountWorthDamage;
        }

        // ── the casts ─────────────────────────────────────────────────────

        /// <summary>From AbilityEffectExecutor: true when the effect is one of these.</summary>
        public static bool Cast(EntityManager em, Entity hero, AbilityCard card, in AbilityEffect e, Entity target, float seconds)
        {
            switch (e.Kind)
            {
                case AbilityEffectKind.TheCall: CallThralls(em, hero, e.Value, seconds); break;
                case AbilityEffectKind.Furrow: DrawFurrow(em, hero, card, seconds); break;
                case AbilityEffectKind.Kindle:
                    if (target != Entity.Null && em.Exists(target))
                        BurnBlood(em, Of(em, hero), At(em, target).xz, card.Radius, card.Damage, seconds);
                    break;
                case AbilityEffectKind.StayDown:
                    if (CanStop(em, hero, target)) TransientState.Set(em, target, new StoodDown { TimeRemaining = seconds });
                    break;
                case AbilityEffectKind.Breach: PullDown(em, hero, target); break;
                case AbilityEffectKind.TakeItOn: TakeOn(em, hero, target, e.Value / 100f, seconds); break;
                case AbilityEffectKind.GiveBack: PayBack(em, hero, target, (int)e.Value); break;
                case AbilityEffectKind.TheLastLevy:
                    var order = em.CreateEntity(typeof(LevyOrder));
                    em.SetComponentData(order, new LevyOrder { Hero = hero, Most = (int)e.Value, Seconds = seconds });
                    Announce(em, hero, "{0} calls THE LAST LEVY: every Slave takes up arms!");
                    break;
                case AbilityEffectKind.TheWorldAlight: SetWorldAlight(em, hero, e.Value, seconds); break;
                case AbilityEffectKind.LetItFall: LetFall(em, hero, card, e.Value / 100f, seconds); break;
                case AbilityEffectKind.TheFullAccount: Settle(em, hero, (int)e.Value); break;
                case AbilityEffectKind.WhipHand:
                case AbilityEffectKind.UpAgain:
                case AbilityEffectKind.Coalbearer:
                case AbilityEffectKind.LooseStones:
                case AbilityEffectKind.OpenWounds:
                    break;   // always on, or its own answer to a death
                default: return false;
            }
            return true;
        }

        private static void Announce(EntityManager em, Entity hero, string text)
        {
            SimSignals.Announce(string.Format(Loc.T(text), Of(em, hero)));
            SimSignals.Ping(At(em, hero), SimPingKind.Combat, 20f, big: true);
        }

        // ── War ───────────────────────────────────────────────────────────

        /// <summary>Is this one of the hero's Thralls that Come to Heel would bring?</summary>
        private static bool Callable(EntityManager em, Entity e, Faction f, float3 at, float sight)
        {
            if (!em.HasComponent<ThrallTag>(e) || Of(em, e) != f || !Alive(em, e)) return false;
            float d = math.distancesq(At(em, e).xz, at.xz);
            return d <= sight * sight && d > Cfg.callFrom * Cfg.callFrom;
        }

        private static bool HasCallable(EntityManager em, Entity hero)
        {
            var f = Of(em, hero);
            var at = At(em, hero);
            float sight = em.GetComponentData<LineOfSight>(hero).Radius;
            using var ents = QC_Units.Get(em, QT_Units).ToEntityArray(Allocator.Temp);
            foreach (var e in ents) if (Callable(em, e, f, at, sight)) return true;
            return false;
        }

        private static void CallThralls(EntityManager em, Entity hero, float faster, float seconds)
        {
            var f = Of(em, hero);
            var at = At(em, hero);
            float sight = em.GetComponentData<LineOfSight>(hero).Radius;
            using var called = new NativeList<Entity>(32, Allocator.Temp);
            using (var ents = QC_Units.Get(em, QT_Units).ToEntityArray(Allocator.Temp))
                foreach (var e in ents) if (Callable(em, e, f, at, sight)) called.Add(e);
            // Who gets which place must not go by where they lie in memory.
            StableOrder.Sort(em, called);
            int n = 0;
            foreach (var e in called)
            {
                float a = n * 2.39996f, r = Cfg.callGather * math.sqrt((n + 1) / 10f);
                n++;
                // On the way they fight whoever they meet.
                AttackMoveCommandHelper.Execute(em, e, at + new float3(math.cos(a) * r, 0f, math.sin(a) * r));
                var b = TransientState.Active<SpellBuff>(em, e) ? em.GetComponentData<SpellBuff>(e) : default;
                if (b.DamageMultiplier <= 0f) b.DamageMultiplier = 1f;
                b.SpeedMultiplier = math.max(b.SpeedMultiplier, 1f + faster / 100f);
                b.TimeRemaining = math.max(b.TimeRemaining, seconds);
                TransientState.Set(em, e, b);
                FeraldisHeroSignals.Post(FeraldisHeroSignals.What.Called, e, hero);
            }
        }

        /// <summary>
        /// Up Again: a giant that has just lost its last health near a Drovemaster
        /// stands up instead. Asked for before anything takes note of its death. One
        /// that falls with its building stays down: nothing holds it any more.
        /// </summary>
        internal static void RaiseFallen(EntityManager em)
        {
            var q = QC_Giants.Get(em, QT_Giants);
            if (q.IsEmptyIgnoreFilter) return;
            using var fallen = new NativeList<Entity>(4, Allocator.Temp);
            using (var ents = q.ToEntityArray(Allocator.Temp))
                foreach (var g in ents)
                    if (em.GetComponentData<Health>(g).Value <= 0 && !TransientState.Active<DeathAnimationState>(em, g)
                        && Alive(em, em.GetComponentData<GreatUnit>(g).Home)) fallen.Add(g);
            if (fallen.Length == 0) return;
            // Two in one step, and only one can be raised: the one with the lower number.
            StableOrder.Sort(em, fallen);
            using var heroes = Heroes(em, SectConfig.War);
            foreach (var g in fallen)
            {
                var hp = em.GetComponentData<Health>(g);
                foreach (var h in heroes)
                {
                    if (Of(em, h) != Of(em, g) || !Ready(em, h, AbilityEffectKind.UpAgain, out int slot, out var card)
                        || math.distancesq(At(em, h).xz, At(em, g).xz) > card.Radius * card.Radius) continue;
                    hp.Value = math.max(1, (int)math.round(hp.Max * card.EffectValue(AbilityEffectKind.UpAgain) / 100f));
                    em.SetComponentData(g, hp);
                    var cd = em.GetComponentData<AbilityCooldowns>(h);
                    cd.Set(slot, card.EffectiveCooldown);
                    em.SetComponentData(h, cd);
                    FeraldisHeroSignals.Post(FeraldisHeroSignals.What.Risen, g, h);
                    if (Of(em, h) == GameSettings.LocalPlayerFaction && !GameSettings.IsSpectating)
                        SimSignals.Notify(string.Format(Loc.T("{0} is on its feet again"),
                            Loc.T(TechCatalog.Unit(em.GetComponentData<UnitTypeId>(g).Value.ToString()).name)));
                    break;
                }
            }
        }

        private static bool Ready(EntityManager em, Entity hero, AbilityEffectKind kind, out int slot, out AbilityCard card)
        {
            card = null;
            var slots = em.GetComponentData<UnitAbilities>(hero);
            for (slot = 0; slot < UnitAbilities.Count; slot++)
            {
                card = AbilityCatalog.Get(slots.Get(slot));
                if (card != null && card.HasEffect(kind))
                    return AbilityQuery.IsUnlocked(em, hero, card) && AbilityQuery.CooldownRemaining(em, hero, slot) <= 0f;
            }
            return false;
        }

        /// <summary>The faction's living Slaves, nearest to a point first.</summary>
        internal static NativeList<Entity> Slaves(EntityManager em, Faction f, float3 at)
        {
            var found = new NativeList<Entity>(64, Allocator.Temp);
            var far = new NativeList<float>(64, Allocator.Temp);
            using var ents = QC_Slaves.Get(em, QT_Slaves).ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
            {
                if (Of(em, e) != f || !Alive(em, e) || em.HasComponent<WallGarrisonedIn>(e)) continue;
                float d = math.distancesq(At(em, e).xz, at.xz);
                int i = found.Length;
                found.Add(e);
                far.Add(d);
                for (; i > 0 && StableOrder.Nearer(em, d, e, far[i - 1], found[i - 1]); i--) { found[i] = found[i - 1]; far[i] = far[i - 1]; }
                found[i] = e;
                far[i] = d;
            }
            far.Dispose();
            return found;
        }

        /// <summary>The Last Levy, at the start of a step: each Slave is taken off the
        /// map and a Warbreaker stands in its place until its time is up.</summary>
        internal static void Arm(EntityManager em, in LevyOrder order)
        {
            if (!em.Exists(order.Hero)) return;
            var f = Of(em, order.Hero);
            using var slaves = Slaves(em, f, At(em, order.Hero));
            for (int i = 0; i < slaves.Length && i < order.Most; i++)
            {
                var at = em.GetComponentData<LocalTransform>(slaves[i]);
                em.DestroyEntity(slaves[i]);
                var e = UnitFactory.Create(em, SectConfig.UnitIdFor(SectConfig.War), at.Position, f);
                if (e == Entity.Null) continue;
                var xf = em.GetComponentData<LocalTransform>(e);
                xf.Rotation = at.Rotation;
                em.SetComponentData(e, xf);
                em.AddComponentData(e, new TemporarySummon { TimeToLive = order.Seconds });
                FeraldisHeroSignals.Post(FeraldisHeroSignals.What.Called, e, order.Hero);
            }
        }

        // ── Ash ───────────────────────────────────────────────────────────

        /// <summary>
        /// Furrow: the line from her that catches the most enemies, none if it would
        /// catch too few or run over anyone of her own side.
        /// </summary>
        private static bool FindFurrow(EntityManager em, Entity hero, AbilityCard card, out float3? aim)
        {
            aim = null;
            var f = Of(em, hero);
            float2 from = At(em, hero).xz;
            float reach = card.Range + card.Radius * 2f;
            var foes = new NativeList<float3>(Allocator.Temp);    // x, z, radius
            var who = new NativeList<Entity>(Allocator.Temp);
            var own = new NativeList<float3>(Allocator.Temp);
            using (var ents = QC_Units.Get(em, QT_Units).ToEntityArray(Allocator.Temp))
                foreach (var e in ents)
                {
                    if (e == hero || em.GetComponentData<Health>(e).Value <= 0) continue;
                    float2 p = At(em, e).xz;
                    if (math.distancesq(p, from) > reach * reach) continue;
                    var man = new float3(p, em.HasComponent<Radius>(e) ? em.GetComponentData<Radius>(e).Value : 0.5f);
                    if (Alliances.AreHostile(f, Of(em, e))) { foes.Add(man); who.Add(e); } else own.Add(man);
                }
            int best = (int)card.EffectValue(AbilityEffectKind.Furrow) - 1;
            var through = Entity.Null;    // of two lines that catch as many, the one through the lower number
            for (int i = 0; i < foes.Length; i++)
            {
                float2 way = foes[i].xy - from;
                if (math.lengthsq(way) < 0.01f) continue;
                way = math.normalize(way);
                Line(from, way, card, out float2 a, out float2 b);
                int caught = 0;
                foreach (var foe in foes) if (Touches(foe, a, b, card.Radius)) caught++;
                if (!StableOrder.Nearer(em, -caught, who[i], -best, through)) continue;
                bool clear = true;
                for (int k = 0; k < own.Length && clear; k++) clear = !Touches(own[k], a, b, card.Radius);
                if (!clear) continue;
                best = caught;
                through = who[i];
                aim = new float3(b.x, 0f, b.y);
            }
            foes.Dispose();
            who.Dispose();
            own.Dispose();
            return aim.HasValue;
        }

        /// <summary>The middle line of a furrow: it starts a pace in front of her.</summary>
        private static void Line(float2 from, float2 way, AbilityCard card, out float2 a, out float2 b)
        {
            a = from + way * (card.Radius + 1f);
            b = a + way * math.max(0f, card.Range - card.Radius * 2f);
        }

        private static bool Touches(float3 man, float2 a, float2 b, float half)
        {
            float2 ab = b - a;
            float t = math.saturate(math.dot(man.xy - a, ab) / math.max(0.001f, math.lengthsq(ab)));
            float r = half + man.z;
            return math.distancesq(man.xy, a + ab * t) <= r * r;
        }

        private static void DrawFurrow(EntityManager em, Entity hero, AbilityCard card, float seconds)
        {
            if (!em.HasComponent<AbilityAimPoint>(hero)) return;
            float2 from = At(em, hero).xz, way = em.GetComponentData<AbilityAimPoint>(hero).Position.xz - from;
            if (math.lengthsq(way) < 0.01f) return;
            Line(from, math.normalize(way), card, out float2 a, out float2 b);
            int n = math.max(2, (int)math.ceil(math.distance(a, b) / card.Radius) + 1);
            for (int i = 0; i < n; i++)
                Fire(em, Of(em, hero), math.lerp(a, b, i / (n - 1f)), card.Radius, card.Damage, seconds, 0f);
        }

        private static void Fire(EntityManager em, Faction source, float2 at, float radius, float dps, float seconds, float blood)
        {
            var fire = em.CreateEntity(typeof(BurningGround), typeof(LocalTransform), typeof(FactionTag));
            em.SetComponentData(fire, FeraldisSects.Feed(source, new BurningGround { DPS = dps, TimeRemaining = seconds, Radius = radius }));
            em.SetComponentData(fire, LocalTransform.FromPosition(
                new float3(at.x, World.Terrain.TerrainUtility.GetHeight(at.x, at.y), at.y)));
            em.SetComponentData(fire, new FactionTag { Value = source });
            if (blood > 0f) em.AddComponentData(fire, new BurningBlood { Left = blood });
        }

        private static readonly System.Collections.Generic.List<UnityEngine.Vector3> _blood = new();

        /// <summary>All blood within reach of a point turns to fire, and only that.</summary>
        private static void BurnBlood(EntityManager em, Faction source, float2 at, float radius, float dps, float seconds)
        {
            _blood.Clear();
            float cell = BloodMap.TakeWithin(at.x, at.y, radius, Core.Config.FeraldisConstants.IgnitionBloodThreshold, _blood);
            foreach (var spot in _blood) Fire(em, source, new float2(spot.x, spot.z), cell, dps, seconds, spot.y);
        }

        private static bool InBlood(EntityManager em, Entity e)
        {
            var p = At(em, e);
            return BloodMap.SampleWorld(p.x, p.z) >= Core.Config.FeraldisConstants.IgnitionBloodThreshold;
        }

        /// <summary>Kindle: the enemy in blood with the most enemies round it, as long
        /// as more of them than of her own side would burn.</summary>
        private static Entity KindleTarget(EntityManager em, Entity hero, AbilityCard card)
        {
            var f = Of(em, hero);
            float2 at = At(em, hero).xz;
            float sight = em.GetComponentData<LineOfSight>(hero).Radius, r2 = card.Radius * card.Radius;
            using var ents = QC_Units.Get(em, QT_Units).ToEntityArray(Allocator.Temp);
            var best = Entity.Null;
            int most = 0;
            foreach (var e in ents)
            {
                if (em.GetComponentData<Health>(e).Value <= 0 || !Alliances.AreHostile(f, Of(em, e))
                    || math.distancesq(At(em, e).xz, at) > sight * sight || !InBlood(em, e)) continue;
                int worth = 0;
                foreach (var o in ents)
                    if (o != hero && em.GetComponentData<Health>(o).Value > 0
                        && math.distancesq(At(em, o).xz, At(em, e).xz) <= r2 && InBlood(em, o))
                        worth += Alliances.AreHostile(f, Of(em, o)) ? 1 : -1;
                if (!StableOrder.Nearer(em, -worth, e, -most, best)) continue;
                most = worth;
                best = e;
            }
            return best;
        }

        private static void SetWorldAlight(EntityManager em, Entity hero, float damage, float seconds)
        {
            var f = Of(em, hero);
            using var ents = QC_Units.Get(em, QT_Units).ToEntityArray(Allocator.Temp);
            foreach (var e in ents)
                if (Alive(em, e) && Alliances.AreHostile(f, Of(em, e)))
                    FeraldisSects.Alight(em, e, damage / math.max(1f, seconds), seconds, f);
            var kindle = AbilityCatalog.Get("Kindle");
            if (kindle != null) BurnBlood(em, f, At(em, hero).xz, float.MaxValue, kindle.Damage, kindle.Duration);
            Announce(em, hero, "{0} sets THE WORLD ALIGHT!");
        }

        // ── Ruin ──────────────────────────────────────────────────────────

        internal static NativeList<Entity> EnemyBuildings(EntityManager em, Faction f, float2 at, float reach)
        {
            var found = new NativeList<Entity>(16, Allocator.Temp);
            using var ents = QC_Buildings.Get(em, QT_Buildings).ToEntityArray(Allocator.Temp);
            foreach (var b in ents)
                if (em.GetComponentData<Health>(b).Value > 0 && Of(em, b) != Faction.Border
                    && Alliances.AreHostile(f, Of(em, b)) && !em.HasComponent<BuildingCollapseState>(b)
                    && FeraldisSects.FromWalls(at, At(em, b).xz, FeraldisSects.HalfSize(em, b)) <= reach) found.Add(b);
            return found;
        }

        /// <summary>Loose Stones, once a pulse.</summary>
        internal static void Loosen(EntityManager em, float holds)
        {
            var card = AbilityCatalog.Get("Loose Stones");
            if (card == null) return;
            using var heroes = Heroes(em, SectConfig.Ruin);
            foreach (var h in heroes)
            {
                using var near = EnemyBuildings(em, Of(em, h), At(em, h).xz, card.Radius);
                foreach (var b in near)
                    TransientState.Set(em, b, new LooseStones
                    {
                        TimeRemaining = holds, ArmourLeft = 1f - card.EffectValue(AbilityEffectKind.LooseStones) / 100f,
                    });
            }
        }

        /// <summary>A finished enemy building that shoots, trains or researches, and does so now.</summary>
        private static bool CanStop(EntityManager em, Entity hero, Entity b)
            => Alive(em, b) && em.HasComponent<BuildingTag>(b) && Alliances.AreHostile(Of(em, hero), Of(em, b))
               && !em.HasComponent<UnderConstruction>(b) && !TransientState.Active<StoodDown>(em, b)
               && (em.HasComponent<BuildingRangedAttack>(b) || em.HasBuffer<ProductionQueueItem>(b));

        private static Entity Nearest(EntityManager em, NativeList<Entity> near, float2 at)
        {
            var best = Entity.Null;
            float d = float.MaxValue;
            foreach (var b in near)
            {
                float here = FeraldisSects.FromWalls(at, At(em, b).xz, FeraldisSects.HalfSize(em, b));
                if (StableOrder.Nearer(em, here, b, d, best)) { d = here; best = b; }
            }
            return best;
        }

        private static Entity BuildingToStop(EntityManager em, Entity hero, AbilityCard card)
        {
            float2 at = At(em, hero).xz;
            using var near = EnemyBuildings(em, Of(em, hero), at, card.Range);
            for (int i = near.Length - 1; i >= 0; i--) if (!CanStop(em, hero, near[i])) near.RemoveAt(i);
            return Nearest(em, near, at);
        }

        private static Entity WallToBreach(EntityManager em, Entity hero, AbilityCard card)
        {
            float2 at = At(em, hero).xz;
            using var near = EnemyBuildings(em, Of(em, hero), at, card.Radius);
            for (int i = near.Length - 1; i >= 0; i--)
                if (!em.HasComponent<WallInstanceTag>(near[i]) || TransientState.Active<Invulnerable>(em, near[i])) near.RemoveAt(i);
            return Nearest(em, near, at);
        }

        /// <summary>Everything a building has left, whatever shields it.</summary>
        internal static void BreakDown(EntityManager em, Entity b, Faction by)
        {
            var hp = em.GetComponentData<Health>(b);
            DamageOverTime.Commit(em, b, ref hp, 1000000, true, by);
            em.SetComponentData(b, hp);
        }

        private static void PullDown(EntityManager em, Entity hero, Entity wall)
        {
            if (!Alive(em, wall) || !em.HasComponent<WallInstanceTag>(wall)) return;
            FeraldisHeroSignals.Post(FeraldisHeroSignals.What.Breached, wall, hero);
            BreakDown(em, wall, Of(em, hero));
        }

        /// <summary>Capital, landmark and Temple: they only lose part of what they have.</summary>
        private static bool OnlyHurt(EntityManager em, Entity b)
            => CastTargetRules.IsCapital(em, b) || KeystoneRubbles.KeystoneIdOf(em, b) != null;

        private static void LetFall(EntityManager em, Entity hero, AbilityCard card, float keystoneShare, float seconds)
        {
            var f = Of(em, hero);
            float3 at = em.HasComponent<AbilityAimPoint>(hero) ? em.GetComponentData<AbilityAimPoint>(hero).Position : At(em, hero);
            using var struck = EnemyBuildings(em, f, at.xz, card.Radius);
            foreach (var b in struck)
            {
                var c = new Crumbling
                {
                    TimeRemaining = seconds, Source = f,
                    PerSecond = OnlyHurt(em, b) ? em.GetComponentData<Health>(b).Value * keystoneShare / math.max(0.1f, seconds) : 0f,
                };
                if (em.HasComponent<Crumbling>(b)) em.SetComponentData(b, c);
                else em.AddComponentData(b, c);
            }
            Announce(em, hero, "{0} LETS IT FALL!");
            SimSignals.Ping(at, SimPingKind.Combat, card.Radius, big: true);
        }

        // ── Wrath ─────────────────────────────────────────────────────────

        private static bool CanTakeOn(EntityManager em, Entity hero, Entity e, float reach)
            => e != hero && Alive(em, e) && (em.HasComponent<GreatUnit>(e) || em.HasComponent<HeroLevel>(e))
               && Alliances.AreAllied(Of(em, hero), Of(em, e)) && !TransientState.Active<TakenOn>(em, e)
               && math.distancesq(At(em, e).xz, At(em, hero).xz) <= reach * reach;

        /// <summary>Take It On: the giant or hero near him that is worst off, below
        /// the mark. What it burned for Glow is no wound.</summary>
        private static Entity OneInNeed(EntityManager em, Entity hero, AbilityCard card)
        {
            using var ents = QC_Units.Get(em, QT_Units).ToEntityArray(Allocator.Temp);
            var best = Entity.Null;
            float least = Cfg.takeOnBelow;
            foreach (var e in ents)
            {
                if (!CanTakeOn(em, hero, e, card.Radius)) continue;
                var hp = em.GetComponentData<Health>(e);
                float left = hp.Value / math.max(1f, hp.Max - Burned(em, e));
                if (!StableOrder.Nearer(em, left, e, least, best)) continue;
                least = left;
                best = e;
            }
            return best;
        }

        internal static float Burned(EntityManager em, Entity e)
            => em.HasComponent<BoundGlow>(e) ? em.GetComponentData<BoundGlow>(e).Burned : 0f;

        private static void TakeOn(EntityManager em, Entity hero, Entity e, float share, float seconds)
        {
            if (!CanTakeOn(em, hero, e, float.MaxValue)) return;
            TransientState.Set(em, e, new TakenOn
            {
                Bearer = hero, TimeRemaining = seconds, Share = math.saturate(share),
                LastHealth = em.GetComponentData<Health>(e).Value, LastBurned = Burned(em, e),
            });
        }

        /// <summary>Give Back: whoever struck him last if he still sees it, else the enemy nearest to him.</summary>
        private static Entity GiveBackTarget(EntityManager em, Entity hero)
        {
            var f = Of(em, hero);
            float2 at = At(em, hero).xz;
            float sight = em.GetComponentData<LineOfSight>(hero).Radius;
            if (TransientState.Active<LastAttackerEntity>(em, hero))
            {
                var last = em.GetComponentData<LastAttackerEntity>(hero).Value;
                if (Alive(em, last) && em.HasComponent<UnitTag>(last) && Alliances.AreHostile(f, Of(em, last))
                    && math.distancesq(At(em, last).xz, at) <= sight * sight) return last;
            }
            using var ents = QC_Units.Get(em, QT_Units).ToEntityArray(Allocator.Temp);
            var best = Entity.Null;
            float d = sight * sight;
            foreach (var e in ents)
            {
                float here = math.distancesq(At(em, e).xz, at);
                if (here > d || !Alive(em, e) || !Alliances.AreHostile(f, Of(em, e)) || !StableOrder.Nearer(em, here, e, d, best)) continue;
                d = here;
                best = e;
            }
            return best;
        }

        private static void PayBack(EntityManager em, Entity hero, Entity target, int most)
        {
            if (!Alive(em, target) || !em.HasComponent<PenitentPain>(hero)) return;
            SpellDamage.Apply(em, target, math.min(most, em.GetComponentData<PenitentPain>(hero).Total), DamageType.True, Of(em, hero));
            FeraldisHeroSignals.Post(FeraldisHeroSignals.What.PaidBack, target, hero);
        }

        private static void Settle(EntityManager em, Entity hero, int most)
        {
            if (!em.HasBuffer<AccountRow>(hero)) return;
            var f = Of(em, hero);
            using var rows = em.GetBuffer<AccountRow>(hero).ToNativeArray(Allocator.Temp);
            em.GetBuffer<AccountRow>(hero).Clear();
            foreach (var row in rows)
                if (Alive(em, row.Debtor) && SpellDamage.Apply(em, row.Debtor, math.min(most, row.Total), DamageType.True, f) > 0)
                    FeraldisHeroSignals.Post(FeraldisHeroSignals.What.PaidBack, row.Debtor, Entity.Null);
            Announce(em, hero, "{0} presents THE FULL ACCOUNT!");
        }
    }
}
